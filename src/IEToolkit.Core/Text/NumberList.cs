using System.Globalization;
using System.Text.RegularExpressions;

namespace IEToolkit.Core.Text;

/// <summary>Reads a list of numbers typed or pasted by a person.</summary>
public static partial class NumberList
{
    /// <summary>
    /// Parses numbers separated by spaces, tabs, new lines, semicolons, or a comma followed by a space.
    /// Decimals can use a dot or a comma (12.5 or 12,5), so a column pasted from Turkish or English Excel works.
    /// Input that could mean two different things, such as 1,2,3 or 1.234,5, is rejected with a message
    /// instead of being guessed. A wrong number is worse than an error.
    /// </summary>
    public static List<double> Parse(string? text)
    {
        var result = new List<double>();
        if (string.IsNullOrWhiteSpace(text)) return result;

        foreach (var raw in Separators().Split(text))
        {
            // A comma touching a space ("1, 2" or "1 ,2") is a separator, not a decimal mark.
            var token = raw.Trim(',');
            if (token.Length == 0) continue;

            int commas = token.Count(c => c == ','), dots = token.Count(c => c == '.');
            if (commas + dots > 1)
                throw new ArgumentException(
                    $"\"{token}\" is ambiguous. Write decimals as 12.5 or 12,5, without thousands separators, " +
                    "and separate values with spaces, new lines or semicolons.");

            if (!double.TryParse(token.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
                || double.IsNaN(value) || double.IsInfinity(value))
                throw new ArgumentException($"\"{token}\" isn't a number.");

            result.Add(value);
        }
        return result;
    }

    [GeneratedRegex(@"[\s;]+")]
    private static partial Regex Separators();
}
