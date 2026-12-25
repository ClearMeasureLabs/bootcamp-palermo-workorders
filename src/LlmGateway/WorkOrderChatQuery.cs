using ClearMeasure.Bootcamp.Core;
using ClearMeasure.Bootcamp.Core.Queries;
using MediatR;

namespace ClearMeasure.Bootcamp.LlmGateway;

/// <summary>
/// Remotable work-order chat turn. Returns a plain DTO so Blazor WASM remoting
/// does not deserialize <c>Microsoft.Extensions.AI.ChatResponse</c> (TypeLoadException).
/// Passes the work-order number (a plain string) instead of the full domain entity
/// so the request stays safely serializable across the remoting boundary.
/// </summary>
public record WorkOrderChatQuery(
    [property: ExcludeFromBusActivity] string Prompt,
    string WorkOrderNumber)
    : IRequest<WorkOrderChatResult>, IRemotableRequest;