namespace IEToolkit.Web.Components;

/// <summary>A point on a line chart. A null Y leaves a gap.</summary>
public readonly record struct ChartPoint(double X, double? Y);

/// <summary>One line on a <see cref="LineChart"/>.</summary>
public sealed record ChartSeries(string Name, IReadOnlyList<ChartPoint> Points, bool Dashed = false, bool ShowDots = false);

public static class InputParsing
{
    /// <summary>Splits "A, B C" into ids.</summary>
    public static string[] Ids(string text) =>
        text.Split([' ', ',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
