using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.Core.Services.Impl;
using ClearMeasure.Bootcamp.UI.Shared.Models;
using Microsoft.AspNetCore.Components;
using Palermo.BlazorMvc;
using Microsoft.JSInterop;
using System.Globalization;
using Toolbelt.Blazor.SpeechRecognition;
using Toolbelt.Blazor.SpeechSynthesis;

namespace ClearMeasure.Bootcamp.UI.Shared.Pages;

[Route("/workorder/manage/{id?}")]
public partial class WorkOrderManage : AppComponentBase, IAsyncDisposable
{
    private WorkOrder? _workOrder;
    private WorkOrder? _lastNotifiedWorkOrder;
    private WorkOrderAttachment[] _attachments = [];
    private string _preferredLanguage = "en-US";
    private DictationTarget _dictationTarget = DictationTarget.None;
    [Inject] public IWorkOrderBuilder? WorkOrderBuilder { get; set; }
    [Inject] public IUserSession? UserSession { get; set; }
    [Inject] private NavigationManager? NavigationManager { get; set; }
    [Inject] public ITranslationService? TranslationService { get; set; }
    [Inject] public SpeechSynthesis? SpeechSynthesis { get; set; }
    [Inject] public SpeechRecognition? SpeechRecognition { get; set; }
    [Inject] public TimeProvider Clock { get; set; } = TimeProvider.System;

    private DueDateUrgency CurrentDueDateUrgency =>
        _workOrder == null
            ? DueDateUrgency.None
            : DueDateUrgencyCalculator.Calculate(Model.DueDateInput, _workOrder.Status, Clock);

    private string CurrentDueDateCssClass =>
        DueDateUrgencyCalculator.CssClass(CurrentDueDateUrgency);

    private string? CurrentDueDateUrgencyText =>
        DueDateUrgencyCalculator.ScreenReaderText(CurrentDueDateUrgency);

    public WorkOrderManageModel Model { get; set; } = new();
    private List<SelectListItem> UserOptions { get; set; } = new();
    private IEnumerable<IStateCommand> ValidCommands { get; set; } = new List<IStateCommand>();
    private string? SelectedCommand { get; set; }

    private string _lastLoadedId = string.Empty;
    private int _loadAttempts;

    [Parameter] public string? Id { get; set; }

    [SupplyParameterFromQuery] public string? Mode { get; set; }
    private EditMode CurrentMode => Mode?.ToLowerInvariant() == "edit" ? EditMode.Edit : EditMode.New;

    protected override async Task OnInitializedAsync()
    {
        if (SpeechRecognition != null)
        {
            SpeechRecognition.Result += OnSpeechResult;
            SpeechRecognition.End += OnSpeechEnd;
        }

        await LoadUserOptions();
        _lastLoadedId = Id ?? string.Empty;
        _loadAttempts = 0;
        await LoadWorkOrder();
    }

    protected override async Task OnParametersSetAsync()
    {
        // OnParametersSetAsync fires after OnInitializedAsync on initial render,
        // and fires again on subsequent parameter changes. Guard against double-load
        // by comparing the incoming Id against the last loaded Id.
        if (Id == _lastLoadedId)
            return;

        _lastLoadedId = Id ?? string.Empty;
        _loadAttempts = 0;
        await LoadWorkOrder();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_workOrder is null)
        {
            await EnsureWorkOrderLoadedAsync();
        }

        // Notify only when the loaded work order actually changes identity (e.g. after
        // LoadWorkOrder() completes for a new navigation), not on every render. Notifying
        // unconditionally on every render forced listeners of WorkOrderSelectedEvent (such as
        // WorkOrderChat) to reset their in-progress chat input/history and re-render after every
        // keystroke-driven re-render of this page, which is unnecessary churn and can interleave
        // with in-flight rendering of sibling components during rapid form edits.
        if (_workOrder != null && !ReferenceEquals(_workOrder, _lastNotifiedWorkOrder))
        {
            _lastNotifiedWorkOrder = _workOrder;
            EventBus.Notify(new WorkOrderSelectedEvent(_workOrder));
        }

        await base.OnAfterRenderAsync(firstRender);
    }

    /// <summary>
    /// Hard navigation prerenders before localStorage can be read. Retry until the
    /// restored session can load the work order, then refresh the view.
    /// A transient failure during the InteractiveAuto hand-off must not escape
    /// OnAfterRenderAsync, or Blazor shows the unhandled-error banner and stops rendering.
    /// </summary>
    private async Task EnsureWorkOrderLoadedAsync()
    {
        // Retry inside this callback. A later render is not guaranteed if the
        // InteractiveAuto hand-off finishes after the first interactive paint.
        for (var attempt = 0; attempt < 100 && _workOrder is null; attempt++)
        {
            _loadAttempts = attempt + 1;
            await TryLoadWorkOrderAsync();
            if (_workOrder is null)
            {
                await Task.Delay(250);
            }
        }

        if (_workOrder is not null)
        {
            await InvokeAsync(StateHasChanged);
        }
    }

    private async Task TryLoadWorkOrderAsync()
    {
        try
        {
            await LoadWorkOrder();
        }
        catch (Exception)
        {
            // Session restore and the WASM hand-off can fail briefly. Retry.
        }
    }

    private async Task LoadWorkOrder()
    {
        try
        {
            await LoadWorkOrderCore();
        }
        catch (Exception)
        {
            // Prerender, session restore, and the InteractiveAuto hand-off can throw
            // before the browser session and bus are ready. The after-render retry loads again.
        }
    }

    private async Task LoadWorkOrderCore()
    {
        var currentUser = await UserSession!.GetCurrentUserAsync();
        if (currentUser is null)
        {
            // Prerender has no browser session yet. Interactive render retries after login restore.
            return;
        }

        _preferredLanguage = currentUser.PreferredLanguage;
        var workOrder = await ResolveWorkOrderAsync(currentUser);
        if (workOrder?.Creator is null)
        {
            return;
        }

        await ApplyLoadedWorkOrderAsync(workOrder, currentUser);
    }

    private async Task<WorkOrder?> ResolveWorkOrderAsync(Employee currentUser)
    {
        if (CurrentMode != EditMode.New)
        {
            return await Bus.Send(new WorkOrderByNumberQuery(Id!));
        }

        var workOrder = WorkOrderBuilder!.CreateNewWorkOrder(currentUser);
        if (!string.IsNullOrEmpty(Id))
        {
            workOrder.Number = Id;
        }

        return workOrder;
    }

    private async Task ApplyLoadedWorkOrderAsync(WorkOrder workOrder, Employee currentUser)
    {
        Model = CreateViewModel(CurrentMode, workOrder);
        var commandList = new StateCommandList();
        Model.IsReadOnly = !commandList.GetValidStateCommands(workOrder, currentUser).Any();
        ValidCommands = commandList.GetValidStateCommands(workOrder, currentUser);
        _workOrder = workOrder;

        if (workOrder.Id != Guid.Empty)
        {
            _attachments = await Bus.Send(new WorkOrderAttachmentsQuery(workOrder.Id));
        }
    }

    private WorkOrderManageModel CreateViewModel(EditMode mode, WorkOrder workOrder)
    {
        return new WorkOrderManageModel
        {
            WorkOrder = workOrder,
            Mode = mode,
            WorkOrderNumber = workOrder.Number,
            Status = workOrder.Status.FriendlyName,
            CreatorFullName = workOrder.Creator!.GetFullName(),
            AssignedToUserName = workOrder.Assignee?.UserName,
            CustomerRep = workOrder.CustomerRep,
            Title = workOrder.Title,
            Description = workOrder.Description,
            Instructions = workOrder.Instructions,
            RoomNumber = workOrder.RoomNumber,
            CreatedDate = workOrder.CreatedDate?.ToString("G", CultureInfo.CurrentCulture),
            AssignedDate = workOrder.AssignedDate?.ToString("G", CultureInfo.CurrentCulture),
            CompletedDate = workOrder.CompletedDate?.ToString("G", CultureInfo.CurrentCulture),
            DueDateInput = workOrder.DueDate,
            DueDateDisplay = FormatDueDateDisplay(workOrder.DueDate)
        };
    }

    private static string? FormatDueDateDisplay(DateOnly? dueDate) =>
        dueDate?.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);

    private async Task LoadUserOptions()
    {
        var employees = await Bus.Send(new EmployeeGetAllQuery());
        var items = employees.Select(e => new SelectListItem(e.UserName, e.GetFullName())).ToList();
        items.Insert(0, new SelectListItem("", ""));
        UserOptions = items;
    }

    private async Task HandleSubmit()
    {
        var currentUser = (await UserSession!.GetCurrentUserAsync())!;
        WorkOrder workOrder;

        if (Model.Mode == EditMode.New)
        {
            workOrder = WorkOrderBuilder!.CreateNewWorkOrder(currentUser);
        }
        else
        {
            workOrder = (await Bus.Send(new WorkOrderByNumberQuery(Model.WorkOrderNumber!)))!;
        }

        Employee? assignee = null;
        if (Model.AssignedToUserName != null)
        {
            assignee = await Bus.Send(new EmployeeByUserNameQuery(Model.AssignedToUserName));
        }

        workOrder.Number = Model.WorkOrderNumber;
        workOrder.Assignee = assignee;
        workOrder.CustomerRep = Model.CustomerRep;
        workOrder.Title = Model.Title;
        workOrder.Description = Model.Description;
        workOrder.Instructions = Model.Instructions;
        workOrder.RoomNumber = Model.RoomNumber;
        workOrder.DueDate = Model.DueDateInput;

        var matchingCommand = new StateCommandList()
            .GetMatchingCommand(workOrder, currentUser, SelectedCommand!);

        var result = await Bus.Send(matchingCommand);
        EventBus.Notify(new WorkOrderChangedEvent(result));

        NavigationManager!.NavigateTo("/workorder/search");
    }

    private async Task SpeakTitleAsync()
    {
        await SpeakTextAsync(Model.Title);
    }

    private async Task SpeakDescriptionAsync()
    {
        await SpeakTextAsync(Model.Description);
    }

    private async Task SpeakTextAsync(string? text)
    {
        if (!CanSpeak(text))
        {
            return;
        }

        var translatedText = await TranslationService!.TranslateAsync(text!, _preferredLanguage);
        await SpeakTranslatedTextAsync(translatedText);
    }

    private bool CanSpeak(string? text) =>
        !string.IsNullOrEmpty(text) && SpeechSynthesis != null && TranslationService != null;

    private async Task SpeakTranslatedTextAsync(string translatedText)
    {
        try
        {
            var voices = await SpeechSynthesis!.GetVoicesAsync();
            var utterance = WorkOrderSpeechHelper.CreateUtterance(translatedText, _preferredLanguage, voices);
            await SpeechSynthesis.SpeakAsync(utterance);
        }
        catch
        {
            // Speech synthesis may not be available in all environments
        }
    }

    private async Task DictateTitleAsync()
    {
        await ToggleDictationAsync(DictationTarget.Title);
    }

    private async Task DictateDescriptionAsync()
    {
        await ToggleDictationAsync(DictationTarget.Description);
    }

    private async Task ToggleDictationAsync(DictationTarget target)
    {
        if (SpeechRecognition == null)
        {
            return;
        }

        if (_dictationTarget == target)
        {
            _dictationTarget = DictationTarget.None;
            try
            {
                await SpeechRecognition.StopAsync();
            }
            catch
            {
                // Speech recognition may not be available in all environments
            }
            return;
        }

        SpeechRecognition.Lang = _preferredLanguage;
        SpeechRecognition.Continuous = false;
        SpeechRecognition.InterimResults = false;
        _dictationTarget = target;

        try
        {
            await SpeechRecognition.StartAsync();
        }
        catch
        {
            // Speech recognition may not be available in all environments
            _dictationTarget = DictationTarget.None;
        }
    }

    private void OnSpeechResult(object? sender, SpeechRecognitionEventArgs args)
    {
        var transcripts = (args.Results ?? [])
            .Skip(args.ResultIndex)
            .Where(result => result.IsFinal)
            .Select(result => result.Items?.FirstOrDefault()?.Transcript?.Trim())
            .Where(transcript => !string.IsNullOrEmpty(transcript));
        var transcript = string.Join(" ", transcripts);

        if (string.IsNullOrEmpty(transcript))
        {
            return;
        }

        if (_dictationTarget == DictationTarget.Title)
        {
            Model.Title = AppendTranscript(Model.Title, transcript);
        }
        else if (_dictationTarget == DictationTarget.Description)
        {
            Model.Description = AppendTranscript(Model.Description, transcript);
        }

        InvokeAsync(StateHasChanged);
    }

    private void OnSpeechEnd(object? sender, EventArgs e)
    {
        _dictationTarget = DictationTarget.None;
        InvokeAsync(StateHasChanged);
    }

    private static string AppendTranscript(string? existingText, string transcript)
    {
        return string.IsNullOrEmpty(existingText) ? transcript : $"{existingText} {transcript}";
    }

    private string DictateButtonClass(DictationTarget target)
    {
        return _dictationTarget == target ? "btn btn-sm btn-danger" : "btn btn-sm btn-outline-secondary";
    }

    private string DictateAriaPressed(DictationTarget target)
    {
        return _dictationTarget == target ? "true" : "false";
    }

    public async ValueTask DisposeAsync()
    {
        if (SpeechRecognition == null)
        {
            return;
        }

        SpeechRecognition.Result -= OnSpeechResult;
        SpeechRecognition.End -= OnSpeechEnd;

        try
        {
            if (_dictationTarget != DictationTarget.None)
            {
                await SpeechRecognition.StopAsync();
            }

            await SpeechRecognition.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
        }
    }

    private enum DictationTarget
    {
        None,
        Title,
        Description
    }
}

public record WorkOrderChangedEvent(StateCommandResult Result) : IUiBusEvent;
