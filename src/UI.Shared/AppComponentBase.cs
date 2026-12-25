using ClearMeasure.Bootcamp.Core;
using Microsoft.AspNetCore.Components;

namespace ClearMeasure.Bootcamp.UI.Shared;

/// <summary>
/// Base class for shared UI components. Inherits <see cref="ComponentBase"/> directly
/// (ARCH2: replaces the former Palermo.BlazorMvc MvcComponentBase dependency) and exposes
/// the application <see cref="IBus"/> for sending queries/commands and publishing events.
/// </summary>
public class AppComponentBase : ComponentBase
{
    [Inject] public IBus Bus { get; set; } = null!;
}