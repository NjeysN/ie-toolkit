using System.Globalization;

namespace IEToolkit.Web.Components;

/// <summary>A point on a line chart. A null Y leaves a gap.</summary>
public readonly record struct ChartPoint(double X, double? Y);

/// <summary>One line on a <see cref="LineChart"/>.</summary>
public sealed record ChartSeries(string Name, IReadOnlyList<ChartPoint> Points, bool Dashed = false, bool ShowDots = false);

public static class InputParsing
{
    /// <summary>
    /// Reads numbers separated by spaces, commas, semicolons, tabs or new lines, so a column
    /// pasted from Excel works. A comma counts as a separator, not a decimal mark.
    /// </summary>
    public static List<double> Numbers(string text)
    {
        var parts = text.Split([' ', ',', ';', '\t', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries);
        var result = new List<double>();
        foreach (var part in parts)
        {
            if (!double.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out var v))
                throw new ArgumentException($"\"{part}\" isn't a number. Use a dot for decimals.");
            result.Add(v);
        }
        return result;
    }

    /// <summary>Splits "A, B C" into ids.</summary>
    public static string[] Ids(string text) =>
        text.Split([' ', ',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
