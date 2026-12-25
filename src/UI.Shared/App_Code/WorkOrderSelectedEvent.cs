using ClearMeasure.Bootcamp.Core.Model;

namespace ClearMeasure.Bootcamp.UI.Shared;

/// <summary>
/// Raised when a work order is selected for editing or viewing.
/// </summary>
public record WorkOrderSelectedEvent(WorkOrder CurrentWorkOrder);