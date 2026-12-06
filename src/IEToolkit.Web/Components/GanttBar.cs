namespace IEToolkit.Web.Components;

/// <summary>One block on a Gantt chart.</summary>
/// <param name="Row">Row label, e.g. "Machine" or "M2".</param>
/// <param name="JobId">Job shown inside the block.</param>
/// <param name="Start">Start time.</param>
/// <param name="End">End time.</param>
/// <param name="Late">Draws the block with a red outline when true.</param>
public sealed record GanttBar(string Row, string JobId, double Start, double End, bool Late = false);
