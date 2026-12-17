using System.Globalization;
using System.Text.RegularExpressions;

namespace BlazorBlueprint.Components;

/// <summary>
/// The number formats a chart passes to the browser, which formats with <c>Intl.NumberFormat</c>
/// in the app's culture (#666). ECharts formats in the browser, so .NET can't format the values
/// itself: they are worked out there, from the data and the axis scale.
/// </summary>
internal static partial class ChartValueFormat
{
    /// <summary>
    /// The format if it is one the browser understands (N, P or C, with optional digits), or null.
    /// </summary>
    public static string? Normalize(string? format) =>
        format is not null && SupportedFormat().IsMatch(format) ? format.ToUpperInvariant() : null;

    /// <summary>A culture, as the browser should format numbers in it.</summary>
    public static ChartNumberFormat For(CultureInfo culture)
    {
        // The invariant culture formats as en-US does.
        var name = string.IsNullOrEmpty(culture.Name) ? "en-US" : culture.Name;
        return new ChartNumberFormat(name, CurrencyOf(culture));
    }

    private static string? CurrencyOf(CultureInfo culture)
    {
        if (culture.IsNeutralCulture || string.IsNullOrEmpty(culture.Name))
        {
            return null;
        }

        try
        {
            return new RegionInfo(culture.Name).ISOCurrencySymbol;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    [GeneratedRegex("^[NnPpCc][0-9]{0,2}$")]
    private static partial Regex SupportedFormat();
}
