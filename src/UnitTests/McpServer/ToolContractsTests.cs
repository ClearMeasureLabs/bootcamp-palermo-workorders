using ClearMeasure.Bootcamp.McpServer.Contracts;
using ClearMeasure.Bootcamp.McpServer.Resources;
using ClearMeasure.Bootcamp.UI.Api.MinimalApi;
using Shouldly;

namespace ClearMeasure.Bootcamp.UnitTests.McpServer;

[TestFixture]
public class ToolContractsTests
{
    [Test]
    public void ShouldExposeWorkOrderSummaryContract()
    {
        var dto = new WorkOrderSummaryDto
        {
            Number = "WO1",
            Title = "Title",
            Status = "Draft",
            Creator = "Creator",
            Assignee = "Assignee",
            DueDate = "2026-12-26"
        };

        dto.Number.ShouldBe("WO1");
        dto.Title.ShouldBe("Title");
        dto.Status.ShouldBe("Draft");
        dto.Creator.ShouldBe("Creator");
        dto.Assignee.ShouldBe("Assignee");
        dto.DueDate.ShouldBe("2026-12-26");
    }

    [Test]
    public void ShouldExposeWorkOrderDetailContract()
    {
        var dto = new WorkOrderDetailDto
        {
            Number = "WO1",
            Title = "Title",
            Description = "Description",
            Instructions = "Instructions",
            Status = "Draft",
            RoomNumber = "101",
            Creator = "Creator",
            CreatorUsername = "creator",
            Assignee = "Assignee",
            AssigneeUsername = "assignee",
            CreatedDate = new DateTime(2026, 12, 26, 0, 0, 0, DateTimeKind.Utc),
            AssignedDate = new DateTime(2026, 12, 26, 1, 0, 0, DateTimeKind.Utc),
            CompletedDate = new DateTime(2026, 12, 26, 2, 0, 0, DateTimeKind.Utc),
            DueDate = "due"
        };

        dto.Number.ShouldBe("WO1");
        dto.Title.ShouldBe("Title");
        dto.Description.ShouldBe("Description");
        dto.Instructions.ShouldBe("Instructions");
        dto.Status.ShouldBe("Draft");
        dto.RoomNumber.ShouldBe("101");
        dto.Creator.ShouldBe("Creator");
        dto.CreatorUsername.ShouldBe("creator");
        dto.Assignee.ShouldBe("Assignee");
        dto.AssigneeUsername.ShouldBe("assignee");
        dto.CreatedDate!.Value.Hour.ShouldBe(0);
        dto.AssignedDate!.Value.Hour.ShouldBe(1);
        dto.CompletedDate!.Value.Hour.ShouldBe(2);
        dto.DueDate.ShouldBe("due");
    }

    [Test]
    public void ShouldExposeAttachmentAndEmployeeContracts()
    {
        var attachment = new WorkOrderAttachmentDto
        {
            Id = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"),
            FileName = "file.txt",
            ContentType = "text/plain",
            FileSize = 12,
            UploadedBy = "Uploader",
            UploadedByUsername = "uploader",
            UploadedDate = new DateTime(2026, 12, 26, 0, 0, 0, DateTimeKind.Utc)
        };
        var role = new EmployeeRoleDto
        {
            Name = "admin",
            CanCreateWorkOrder = true,
            CanFulfillWorkOrder = true
        };
        var employee = new EmployeeDto
        {
            UserName = "tlovejoy",
            FirstName = "Timothy",
            MiddleName = "Q",
            LastName = "Lovejoy",
            EmailAddress = "t@example.com",
            Roles = [role]
        };
        var created = new DatedWorkOrdersCreatedDto
        {
            CreatedCount = 1,
            WorkOrders = [new DatedWorkOrderItemDto { Number = "WO1", DueDate = "2026-12-26" }]
        };

        attachment.Id.ShouldNotBe(Guid.Empty);
        attachment.FileName.ShouldBe("file.txt");
        attachment.ContentType.ShouldBe("text/plain");
        attachment.FileSize.ShouldBe(12);
        attachment.UploadedBy.ShouldBe("Uploader");
        attachment.UploadedByUsername.ShouldBe("uploader");
        attachment.UploadedDate.Year.ShouldBe(2026);
        employee.UserName.ShouldBe("tlovejoy");
        employee.FirstName.ShouldBe("Timothy");
        employee.MiddleName.ShouldBe("Q");
        employee.LastName.ShouldBe("Lovejoy");
        employee.EmailAddress.ShouldBe("t@example.com");
        employee.Roles.ShouldHaveSingleItem().Name.ShouldBe("admin");
        role.CanCreateWorkOrder.ShouldBeTrue();
        role.CanFulfillWorkOrder.ShouldBeTrue();
        created.CreatedCount.ShouldBe(1);
        created.WorkOrders.ShouldHaveSingleItem().Number.ShouldBe("WO1");
        created.WorkOrders[0].DueDate.ShouldBe("2026-12-26");
    }

    [Test]
    public void ShouldExposeReferenceResourceContracts()
    {
        var status = new ClearMeasure.Bootcamp.McpServer.Resources.WorkOrderStatusDto
        {
            Code = "DRT",
            Key = "Draft",
            FriendlyName = "Draft"
        };
        var transition = new StatusTransitionDto { Command = "Assign", TargetStatus = "Assigned" };
        var transitions = new StatusTransitionsDto
        {
            Draft = [transition],
            Assigned = [transition],
            InProgress = [transition],
            Complete = [transition]
        };
        var apiStatus = new ClearMeasure.Bootcamp.UI.Api.MinimalApi.WorkOrderStatusDto("DRT", "Draft", "Draft", 1);

        status.Code.ShouldBe("DRT");
        status.Key.ShouldBe("Draft");
        status.FriendlyName.ShouldBe("Draft");
        transitions.Draft.ShouldHaveSingleItem().Command.ShouldBe("Assign");
        transitions.Assigned.ShouldHaveSingleItem().TargetStatus.ShouldBe("Assigned");
        transitions.InProgress.Count.ShouldBe(1);
        transitions.Complete.Count.ShouldBe(1);
        apiStatus.Code.ShouldBe("DRT");
        apiStatus.Key.ShouldBe("Draft");
        apiStatus.FriendlyName.ShouldBe("Draft");
        apiStatus.SortBy.ShouldBe((byte)1);
    }
}
