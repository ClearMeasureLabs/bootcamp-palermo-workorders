using ClearMeasure.Bootcamp.Core.Model;
using ClearMeasure.Bootcamp.Core.Model.StateCommands;
using ClearMeasure.Bootcamp.DataAccess.Mappings;
using MediatR;

namespace ClearMeasure.Bootcamp.DataAccess.Handlers;

public class AddAttachmentMetadataCommandHandler(DataContext dbContext, TimeProvider time)
    : IRequestHandler<AddAttachmentMetadataCommand, WorkOrderAttachment>
{
    public async Task<WorkOrderAttachment> Handle(AddAttachmentMetadataCommand request,
        CancellationToken cancellationToken = default)
    {
        var attachment = request.CreateAttachment(time.GetUtcNow().DateTime);
        dbContext.Add(attachment);
        await dbContext.SaveChangesAsync(cancellationToken);
        return attachment;
    }
}
