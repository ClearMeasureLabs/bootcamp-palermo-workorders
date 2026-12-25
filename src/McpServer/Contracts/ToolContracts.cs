using System.Globalization;
using System.Text.Json.Serialization;
using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;

namespace ClearMeasure.Bootcamp.McpServer.Contracts;

/// <summary>
/// Typed tool result contracts for the MCP surface. Property names are pinned with
/// <see cref="JsonPropertyNameAttribute"/> so the wire format stays stable.
/// </summary>
public record WorkOrderSummaryDto
{
    [JsonPropertyName("Number")]
    public string? Number { get; init; }

    [JsonPropertyName("Title")]
    public string? Title { get; init; }

    [JsonPropertyName("Status")]
    public string Status { get; init; } = string.Empty;

    [JsonPropertyName("Creator")]
    public string? Creator { get; init; }

    [JsonPropertyName("Assignee")]
    public string? Assignee { get; init; }

    [JsonPropertyName("DueDate")]
    public string? DueDate { get; init; }

    internal static WorkOrderSummaryDto FromWorkOrder(WorkOrder wo) => new()
    {
        Number = wo.Number,
        Title = wo.Title,
        Status = wo.Status.FriendlyName,
        Creator = wo.Creator?.GetFullName(),
        Assignee = wo.Assignee?.GetFullName(),
        DueDate = wo.DueDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
    };
}

/// <summary>
/// Full work-order detail returned by get-work-order, create-work-order,
/// save-work-order, and execute-work-order-command.
/// </summary>
public record WorkOrderDetailDto
{
    [JsonPropertyName("Number")]
    public string? Number { get; init; }

    [JsonPropertyName("Title")]
    public string? Title { get; init; }

    [JsonPropertyName("Description")]
    public string? Description { get; init; }

    [JsonPropertyName("Instructions")]
    public string Instructions { get; init; } = string.Empty;

    [JsonPropertyName("Status")]
    public string Status { get; init; } = string.Empty;

    [JsonPropertyName("RoomNumber")]
    public string? RoomNumber { get; init; }

    [JsonPropertyName("Creator")]
    public string? Creator { get; init; }

    [JsonPropertyName("CreatorUsername")]
    public string? CreatorUsername { get; init; }

    [JsonPropertyName("Assignee")]
    public string? Assignee { get; init; }

    [JsonPropertyName("AssigneeUsername")]
    public string? AssigneeUsername { get; init; }

    [JsonPropertyName("CreatedDate")]
    public DateTime? CreatedDate { get; init; }

    [JsonPropertyName("AssignedDate")]
    public DateTime? AssignedDate { get; init; }

    [JsonPropertyName("CompletedDate")]
    public DateTime? CompletedDate { get; init; }

    [JsonPropertyName("DueDate")]
    public string? DueDate { get; init; }

    internal static WorkOrderDetailDto FromWorkOrder(WorkOrder wo) => new()
    {
        Number = wo.Number,
        Title = wo.Title,
        Description = wo.Description,
        Instructions = wo.Instructions ?? string.Empty,
        Status = wo.Status.FriendlyName,
        RoomNumber = wo.RoomNumber,
        Creator = wo.Creator?.GetFullName(),
        CreatorUsername = wo.Creator?.UserName,
        Assignee = wo.Assignee?.GetFullName(),
        AssigneeUsername = wo.Assignee?.UserName,
        CreatedDate = wo.CreatedDate,
        AssignedDate = wo.AssignedDate,
        CompletedDate = wo.CompletedDate,
        DueDate = wo.DueDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
    };
}

/// <summary>
/// Attachment metadata returned by list-work-order-attachments.
/// </summary>
public record WorkOrderAttachmentDto
{
    [JsonPropertyName("Id")]
    public Guid Id { get; init; }

    [JsonPropertyName("FileName")]
    public string FileName { get; init; } = string.Empty;

    [JsonPropertyName("ContentType")]
    public string ContentType { get; init; } = string.Empty;

    [JsonPropertyName("FileSize")]
    public long FileSize { get; init; }

    [JsonPropertyName("UploadedBy")]
    public string? UploadedBy { get; init; }

    [JsonPropertyName("UploadedByUsername")]
    public string? UploadedByUsername { get; init; }

    [JsonPropertyName("UploadedDate")]
    public DateTime UploadedDate { get; init; }

    internal static WorkOrderAttachmentDto FromAttachment(WorkOrderAttachment attachment) => new()
    {
        Id = attachment.Id,
        FileName = attachment.FileName,
        ContentType = attachment.ContentType,
        FileSize = attachment.FileSize,
        UploadedBy = attachment.UploadedBy?.GetFullName(),
        UploadedByUsername = attachment.UploadedBy?.UserName,
        UploadedDate = attachment.UploadedDate
    };
}

/// <summary>
/// Result of create-dated-work-orders: how many orders were created plus each
/// order's number and due date (yyyy-MM-dd).
/// </summary>
public record DatedWorkOrdersCreatedDto
{
    [JsonPropertyName("CreatedCount")]
    public int CreatedCount { get; init; }

    [JsonPropertyName("WorkOrders")]
    public IReadOnlyList<DatedWorkOrderItemDto> WorkOrders { get; init; } = [];

    internal static DatedWorkOrdersCreatedDto FromResult(CreateDatedWorkOrdersResult result) => new()
    {
        CreatedCount = result.WorkOrders.Count,
        WorkOrders =
        [
            .. result.WorkOrders.Select(item => new DatedWorkOrderItemDto
            {
                Number = item.Number,
                DueDate = item.DueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            })
        ]
    };
}

/// <summary>
/// One work order created by create-dated-work-orders.
/// </summary>
public record DatedWorkOrderItemDto
{
    [JsonPropertyName("Number")]
    public string Number { get; init; } = string.Empty;

    [JsonPropertyName("DueDate")]
    public string DueDate { get; init; } = string.Empty;
}

/// <summary>
/// Employee returned by list-employees and get-employee.
/// </summary>
public record EmployeeDto
{
    [JsonPropertyName("UserName")]
    public string UserName { get; init; } = string.Empty;

    [JsonPropertyName("FirstName")]
    public string FirstName { get; init; } = string.Empty;

    [JsonPropertyName("MiddleName")]
    public string? MiddleName { get; init; }

    [JsonPropertyName("LastName")]
    public string LastName { get; init; } = string.Empty;

    [JsonPropertyName("EmailAddress")]
    public string EmailAddress { get; init; } = string.Empty;

    [JsonPropertyName("Roles")]
    public IReadOnlyList<EmployeeRoleDto> Roles { get; init; } = [];

    internal static EmployeeDto FromEmployee(Employee emp) => new()
    {
        UserName = emp.UserName,
        FirstName = emp.FirstName,
        MiddleName = emp.MiddleName,
        LastName = emp.LastName,
        EmailAddress = emp.EmailAddress,
        Roles =
        [
            .. emp.Roles.Select(r => new EmployeeRoleDto
            {
                Name = r.Name,
                CanCreateWorkOrder = r.CanCreateWorkOrder,
                CanFulfillWorkOrder = r.CanFulfillWorkOrder
            })
        ]
    };
}

/// <summary>
/// Role permissions carried on an employee.
/// </summary>
public record EmployeeRoleDto
{
    [JsonPropertyName("Name")]
    public string Name { get; init; } = string.Empty;

    [JsonPropertyName("CanCreateWorkOrder")]
    public bool CanCreateWorkOrder { get; init; }

    [JsonPropertyName("CanFulfillWorkOrder")]
    public bool CanFulfillWorkOrder { get; init; }
}