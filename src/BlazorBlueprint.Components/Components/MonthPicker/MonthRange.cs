namespace BlazorBlueprint.Components;

/// <summary>
/// The months a picker allows. Months are counted from year zero (<c>year * 12 + month - 1</c>), so
/// moving between them is plain arithmetic that can't overflow <see cref="DateOnly"/>.
/// </summary>
internal readonly record struct MonthRange
{
    private const int First = 12;
    private const int Last = (9999 * 12) + 11;

    private readonly Func<DateOnly, bool>? disabledMonths;

    public MonthRange(DateOnly? min, DateOnly? max, Func<DateOnly, bool>? disabledMonths)
    {
        Min = min is { } first ? IndexOf(first) : First;
        Max = max is { } last ? IndexOf(last) : Last;
        this.disabledMonths = disabledMonths;
    }

    public int Min { get; }

    public int Max { get; }

    public static int IndexOf(DateOnly date) => (date.Year * 12) + date.Month - 1;

    public static DateOnly MonthAt(int index) => new(index / 12, (index % 12) + 1, 1);

    /// <summary>The first day of the date's month.</summary>
    public static DateOnly? Normalize(DateOnly? date) => date is { } day ? new DateOnly(day.Year, day.Month, 1) : null;

    public bool Contains(int index) => index >= Min && index <= Max;

    /// <summary>Whether any month of the year is inside the limits.</summary>
    public bool ContainsYear(int year) => Min <= Max && year >= Min / 12 && year <= Max / 12;

    public bool IsSelectable(int index) => Contains(index) && disabledMonths?.Invoke(MonthAt(index)) != true;

    /// <summary>The nearest month inside the limits.</summary>
    public int Clamp(int index) => Min <= Max ? Math.Clamp(index, Min, Max) : Math.Clamp(index, First, Last);

    /// <summary>The month to start on: the picked one, else the current one or the nearest allowed.</summary>
    public int InitialMonth(DateOnly? value, DateOnly today) => value is { } picked ? IndexOf(picked) : Clamp(IndexOf(today));
}
