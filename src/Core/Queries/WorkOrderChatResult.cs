namespace ClearMeasure.Bootcamp.Core.Queries;

/// <summary>
/// Serializable work-order chat reply for the WASM remoting boundary
/// (lives in Core — no AI package deps, mirrors <see cref="ApplicationChatResult"/>).
/// </summary>
public record WorkOrderChatResult(string Text);