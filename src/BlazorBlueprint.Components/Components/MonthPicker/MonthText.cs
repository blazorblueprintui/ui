using System.Globalization;

namespace BlazorBlueprint.Components;

/// <summary>
/// Writes and reads months the way a culture does.
/// </summary>
internal static class MonthText
{
    /// <summary>The default display format: abbreviated month and year, in the culture's own order.</summary>
    public const string DefaultFormat = "MMM yyyy";

    private const string IsoFormat = "yyyy-MM";

    /// <summary>
    /// The culture to write months in: the given one, unless its calendar divides the year
    /// differently. A picked month is a Gregorian one, so under the Hijri or Persian calendar two
    /// cells could carry the same name; those cultures keep their language but use Gregorian months.
    /// The Thai Buddhist and Korean calendars only number the years differently, so they stay.
    /// </summary>
    public static CultureInfo ResolveCulture(CultureInfo culture)
    {
        if (culture.DateTimeFormat.Calendar is GregorianCalendar or ThaiBuddhistCalendar or KoreanCalendar)
        {
            return culture;
        }

        var gregorian = culture.OptionalCalendars.OfType<GregorianCalendar>().FirstOrDefault();
        if (gregorian is null)
        {
            return CultureInfo.InvariantCulture;
        }

        var resolved = (CultureInfo)culture.Clone();
        resolved.DateTimeFormat.Calendar = gregorian;
        return resolved;
    }

    /// <summary>The month as the field shows it, e.g. "Dec 2026" or "2026年12月".</summary>
    public static string Display(DateOnly month, string format, CultureInfo culture) =>
        month.ToString(DisplayPattern(format, culture), culture);

    /// <summary>The month in full, e.g. "December 2026", for screen readers.</summary>
    public static string Full(DateOnly month, CultureInfo culture) =>
        month.ToString(IsInvariant(culture) ? "MMMM yyyy" : culture.DateTimeFormat.YearMonthPattern, culture);

    /// <summary>The short month name, e.g. "Dec".</summary>
    public static string ShortName(DateOnly month, CultureInfo culture) => month.ToString("MMM", culture);

    /// <summary>The year as the culture numbers it, e.g. "2026", or "2569" in Thai.</summary>
    public static string Year(int year, CultureInfo culture) => new DateOnly(year, 1, 1).ToString("yyyy", culture);

    /// <summary>
    /// Reads typed text against the given formats, then the display format when there are none, then
    /// <c>yyyy-MM</c>, which is always accepted.
    /// </summary>
    public static bool TryParse(string text, string[]? inputFormats, string displayFormat, CultureInfo culture, out DateOnly month)
    {
        var formats = inputFormats is { Length: > 0 }
            ? inputFormats
            : [DisplayPattern(displayFormat, culture), displayFormat];

        if (DateTime.TryParseExact(text, formats, culture, DateTimeStyles.AllowWhiteSpaces, out var date)
            || DateTime.TryParseExact(text, IsoFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
        {
            month = new DateOnly(date.Year, date.Month, 1);
            return true;
        }

        month = default;
        return false;
    }

    // "MMM yyyy" is right for most cultures but not for those that put the year first: Japanese
    // would read "12月 2026" where "2026年12月" is meant. Those use the culture's own pattern.
    private static string DisplayPattern(string format, CultureInfo culture)
    {
        if (format != DefaultFormat || IsInvariant(culture))
        {
            return format;
        }

        var pattern = culture.DateTimeFormat.YearMonthPattern;
        return pattern.StartsWith('y')
            ? pattern.Replace("MMMM", "MMM", StringComparison.Ordinal)
            : format;
    }

    private static bool IsInvariant(CultureInfo culture) => culture.Name.Length == 0;
}
