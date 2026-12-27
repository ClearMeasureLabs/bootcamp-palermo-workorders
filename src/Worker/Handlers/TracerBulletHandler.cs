using ClearMeasure.Bootcamp.Core.Model.Messages;

namespace Worker.Handlers;

/// <summary>
/// Handles <see cref="TracerBulletCommand"/> by replying with a <see cref="TracerBulletReplyMessage"/>.
/// This proves the NServiceBus Send/Reply pipeline works end-to-end between the
/// originating endpoint and the Worker ("WorkOrderProcessing") endpoint.
/// </summary>
public class TracerBulletHandler(ILogger<TracerBulletHandler> logger) : IHandleMessages<TracerBulletCommand>
{
    public async Task Handle(TracerBulletCommand message, IMessageHandlerContext context)
    {
        logger.LogInformation("TracerBullet received: {CorrelationId}. Sending reply.", message.CorrelationId);
        await context.Reply(new TracerBulletReplyMessage(message.CorrelationId));
    }
}
