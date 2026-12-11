using ClearMeasure.Bootcamp.Core.FeatureFlags;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Queries;
using ClearMeasure.Bootcamp.Core.Services;
using ClearMeasure.Bootcamp.UI.Shared.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace ClearMeasure.Bootcamp.UI.Shared.Pages;

[Route("/workorder/print/{id}")]
public partial class WorkOrderPrint : AppComponentBase
{
    public enum Elements
    {
        WorkOrderNumber,
        Status,
        Title,
        Description,
        RoomNumber,
        Creator,
        Assignee,
        CreatedDate,
        AssignedDate,
        CompletedDate,
        QrCode,
        SignatureLine,
        PrintButton
    }

    [Parameter] public string? Id { get; set; }

    [Inject] private IJSRuntime? JSRuntime { get; set; }
    [Inject] private NavigationManager NavigationManager { get; set; } = null!;
    [Inject] private FeatureFlagService FeatureFlags { get; set; } = null!;

    private WorkOrder? _workOrder;
    private string? _qrCodeSvg;

    protected override async Task OnInitializedAsync()
    {
        if (Id != null)
        {
            _workOrder = await Bus.Send(new WorkOrderByNumberQuery(Id));
            BuildQrCodeIfEnabled();
        }
    }

    private void BuildQrCodeIfEnabled()
    {
        if (_workOrder is null || string.IsNullOrWhiteSpace(_workOrder.Number))
        {
            return;
        }

        if (!FeatureFlags.IsEnabled(FeatureFlagNames.QrCodes))
        {
            return;
        }

        var deepLink = NavigationManager.ToAbsoluteUri(
            $"/workorder/manage/{Uri.EscapeDataString(_workOrder.Number)}?mode=Edit");
        _qrCodeSvg = QrCodeSvgGenerator.GenerateSvg(deepLink.ToString());
    }

    private async Task PrintPage()
    {
        if (JSRuntime != null)
        {
            await JSRuntime.InvokeVoidAsync("window.print");
        }
    }
}