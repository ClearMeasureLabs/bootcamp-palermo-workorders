using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.McpServer.Contracts;
using ModelContextProtocol.Server;

namespace ClearMeasure.Bootcamp.McpServer.Resources;

[McpServerResourceType]
public class ReferenceResources
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    [McpServerResource(UriTemplate = "churchbulletin://reference/work-order-statuses", Name = "work-order-statuses"),
     Description("All valid work order statuses with their code, key, and friendly name.")]
    public static string GetWorkOrderStatuses()
    {
        var statuses = WorkOrderStatus.GetAllItems()
            .Select(s => new WorkOrderStatusDto { Code = s.Code, Key = s.Key, FriendlyName = s.FriendlyName })
            .ToArray();

        return JsonSerializer.Serialize(statuses, JsonOptions);
    }

    [McpServerResource(UriTemplate = "churchbulletin://reference/roles", Name = "roles"),
     Description("All defined roles with their permissions.")]
    public static string GetRoles()
    {
        var roles = new[]
        {
            new EmployeeRoleDto { Name = "Manager", CanCreateWorkOrder = true, CanFulfillWorkOrder = false },
            new EmployeeRoleDto { Name = "Worker", CanCreateWorkOrder = false, CanFulfillWorkOrder = true },
            new EmployeeRoleDto { Name = "Admin", CanCreateWorkOrder = true, CanFulfillWorkOrder = true }
        };

        return JsonSerializer.Serialize(roles, JsonOptions);
    }

    [McpServerResource(UriTemplate = "churchbulletin://reference/status-transitions", Name = "status-transitions"),
     Description("Valid state transitions for work orders. Maps each status to the commands that can be executed and their target status.")]
    public static string GetStatusTransitions()
    {
        var transitions = new StatusTransitionsDto
        {
            Draft =
            [
                new StatusTransitionDto { Command = "SaveDraftCommand", TargetStatus = "Draft" },
                new StatusTransitionDto { Command = "DraftToAssignedCommand", TargetStatus = "Assigned" }
            ],
            Assigned =
            [
                new StatusTransitionDto { Command = "AssignedToInProgressCommand", TargetStatus = "InProgress" }
            ],
            InProgress =
            [
                new StatusTransitionDto { Command = "InProgressToCompleteCommand", TargetStatus = "Complete" }
            ],
            Complete = []
        };

        return JsonSerializer.Serialize(transitions, JsonOptions);
    }
}

/// <summary>
/// A work order status entry exposed by the reference resource.
/// </summary>
public record WorkOrderStatusDto
{
    [JsonPropertyName("Code")]
    public string Code { get; init; } = string.Empty;

    [JsonPropertyName("Key")]
    public string Key { get; init; } = string.Empty;

    [JsonPropertyName("FriendlyName")]
    public string FriendlyName { get; init; } = string.Empty;
}

/// <summary>
/// One executable transition between work order statuses.
/// </summary>
public record StatusTransitionDto
{
    [JsonPropertyName("Command")]
    public string Command { get; init; } = string.Empty;

    [JsonPropertyName("TargetStatus")]
    public string TargetStatus { get; init; } = string.Empty;
}

/// <summary>
/// Status transitions grouped by source status.
/// </summary>
public record StatusTransitionsDto
{
    [JsonPropertyName("Draft")]
    public IReadOnlyList<StatusTransitionDto> Draft { get; init; } = [];

    [JsonPropertyName("Assigned")]
    public IReadOnlyList<StatusTransitionDto> Assigned { get; init; } = [];

    [JsonPropertyName("InProgress")]
    public IReadOnlyList<StatusTransitionDto> InProgress { get; init; } = [];

    [JsonPropertyName("Complete")]
    public IReadOnlyList<StatusTransitionDto> Complete { get; init; } = [];
}