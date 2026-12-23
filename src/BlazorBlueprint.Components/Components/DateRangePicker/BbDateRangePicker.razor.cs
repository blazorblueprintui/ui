using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace BlazorBlueprint.Components;

/// <summary>
/// A date range picker component with two-month calendar view.
/// </summary>
public partial class BbDateRangePicker : ComponentBase
{
    /// <summary>The accessible name of the control.</summary>
    [Parameter] public string? AriaLabel { get; set; }


    [Inject] private IBbLocalizer Localizer { get; set; } = default!;

    private bool _isOpen;
    private DateTime _displayMonth1;
    private DateTime _displayMonth2;
    private DateTime? _selectionStart;
    private DateTime? _selectionEnd;

    // OnParametersSet guard
    private DateRange? _previousValue;

    // The preset the user picked. Two presets can resolve to the same dates (Last 30 days and
    // This month on 30 September), so the dates alone can't say which one to highlight.
    private int? chosenPresetIndex;

    // Caching fields
    private CultureInfo _resolvedCulture = CultureInfo.CurrentCulture;
    private DayOfWeek _cachedFirstDayOfWeek;
    private List<List<DateTime?>>? _cachedWeeksMonth1;
    private List<List<DateTime?>>? _cachedWeeksMonth2;

    // ShouldRender tracking fields
    private bool _parametersChanged;
    private bool _lastIsOpen;
    private DateTime _lastDisplayMonth1;
    private DateTime _lastDisplayMonth2;
    private DateTime? _lastSelectionStart;
    private DateTime? _lastSelectionEnd;
    private int? lastChosenPresetIndex;
    private DateRange? _lastValue;
    private DateTime? _lastMinDate;
    private DateTime? _lastMaxDate;
    private bool _lastShowTwoMonths;
    private bool _lastShowPresets;
    private bool _lastShowButtons;
    private bool _lastAutoApply;
    private bool _lastDisabled;
    private IReadOnlyList<DateRangeQuickPick>? _lastPresets;

    /// <summary>
    /// The selected date range.
    /// </summary>
    [Parameter]
    public DateRange? Value { get; set; }

    /// <summary>
    /// Callback when the date range changes.
    /// </summary>
    [Parameter]
    public EventCallback<DateRange?> ValueChanged { get; set; }

    /// <summary>
    /// The minimum selectable date.
    /// </summary>
    [Parameter]
    public DateTime? MinDate { get; set; }

    /// <summary>
    /// The maximum selectable date.
    /// </summary>
    [Parameter]
    public DateTime? MaxDate { get; set; }

    /// <summary>
    /// Function to determine if a date is disabled.
    /// </summary>
    [Parameter]
    public Func<DateTime, bool>? DisabledDates { get; set; }

    /// <summary>
    /// Function returning additional CSS classes for a specific day button in the
    /// calendars, composed with the built-in day classes.
    /// </summary>
    [Parameter]
    public Func<DateTime, string?>? DayClassFunc { get; set; }

    /// <summary>
    /// Optional template for rendering custom content inside each calendar day button.
    /// The context includes range state via <see cref="CalendarDayContext.IsInRange"/>.
    /// When null, the day number is rendered.
    /// </summary>
    [Parameter]
    public RenderFragment<CalendarDayContext>? DayTemplate { get; set; }

    /// <summary>
    /// The minimum number of days that must be selected.
    /// </summary>
    [Parameter]
    public int? MinDays { get; set; }

    /// <summary>
    /// The maximum number of days that can be selected.
    /// </summary>
    [Parameter]
    public int? MaxDays { get; set; }

    /// <summary>
    /// Whether to show two months side by side.
    /// </summary>
    [Parameter]
    public bool ShowTwoMonths { get; set; } = true;

    /// <summary>
    /// Whether to show preset date ranges.
    /// </summary>
    [Parameter]
    public bool ShowPresets { get; set; } = true;

    /// <summary>
    /// Custom list of quick-pick presets. When null, the default built-in presets are shown.
    /// Supports both built-in presets (via <see cref="DateRangeQuickPick.FromPreset"/> or implicit conversion
    /// from <see cref="DateRangePreset"/>) and fully custom entries (via <see cref="DateRangeQuickPick.Custom"/>).
    /// </summary>
    [Parameter]
    public IReadOnlyList<DateRangeQuickPick>? Presets { get; set; }

    private static readonly IReadOnlyList<DateRangeQuickPick> DefaultPresets = new List<DateRangeQuickPick>
    {
        DateRangePreset.Today,
        DateRangePreset.Yesterday,
        DateRangePreset.Last7Days,
        DateRangePreset.Last30Days,
        DateRangePreset.ThisMonth,
        DateRangePreset.LastMonth
    };

    private IReadOnlyList<DateRangeQuickPick> EffectivePresets => Presets ?? DefaultPresets;

    // Lets tests pin the date the presets resolve against; apps always read the system clock.
    internal Func<DateTime> TodayProvider { get; set; } = static () => DateTime.Today;

    private DateTime Today => TodayProvider();

    /// <summary>
    /// The first day of the week. Defaults to the current culture's first day of week.
    /// </summary>
    [Parameter]
    public DayOfWeek? FirstDayOfWeek { get; set; }

    private DayOfWeek EffectiveFirstDayOfWeek => FirstDayOfWeek ?? _resolvedCulture.DateTimeFormat.FirstDayOfWeek;

    /// <summary>
    /// The date format for display. Defaults to "d" (culture-aware short date).
    /// </summary>
    [Parameter]
    public string DateFormat { get; set; } = "d";

    /// <summary>
    /// Placeholder text when no range is selected.
    /// </summary>
    [Parameter]
    public string? Placeholder { get; set; }

    private string EffectivePlaceholder => Placeholder ?? Localizer["DateRangePicker.Placeholder"];

    /// <summary>
    /// Custom month names to override culture defaults. Must be 12 elements.
    /// </summary>
    [Parameter]
    public string[]? MonthNames { get; set; }

    /// <summary>
    /// Custom abbreviated day names to override culture defaults. Must be 7 elements starting from Sunday.
    /// </summary>
    [Parameter]
    public string[]? CustomDayNames { get; set; }

    /// <summary>
    /// Whether the picker is disabled.
    /// </summary>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>
    /// Additional CSS classes for the trigger button.
    /// </summary>
    [Parameter]
    public string? Class { get; set; }

    /// <summary>
    /// Whether to show the Clear and Apply buttons in the popover footer.
    /// When <c>false</c>, a completed selection is applied automatically (as if <see cref="AutoApply"/>
    /// were <c>true</c>), since no Apply button is available. Defaults to <c>true</c>.
    /// </summary>
    [Parameter]
    public bool ShowButtons { get; set; } = true;

    /// <summary>
    /// Whether to apply the selection automatically once a complete valid range is selected,
    /// without requiring the Apply button. When a range is auto-applied the popover closes.
    /// Auto-apply is always active when <see cref="ShowButtons"/> is <c>false</c>. Defaults to <c>false</c>.
    /// </summary>
    [Parameter]
    public bool AutoApply { get; set; }

    /// <summary>
    /// Gets or sets additional HTML attributes to apply to the root element.
    /// </summary>
    [Parameter(CaptureUnmatchedValues = true)]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    private string[] DayNames => BuildDayNames();

    private string[] BuildDayNames()
    {
        if (CustomDayNames is { Length: 7 })
        {
            var start = (int)EffectiveFirstDayOfWeek;
            var result = new string[7];
            for (var i = 0; i < 7; i++)
            {
                result[i] = CustomDayNames[(start + i) % 7];
            }
            return result;
        }

        var cultureNames = _resolvedCulture.DateTimeFormat.AbbreviatedDayNames;
        var startIdx = (int)EffectiveFirstDayOfWeek;
        var cultureDays = new string[7];
        for (var i = 0; i < 7; i++)
        {
            cultureDays[i] = cultureNames[(startIdx + i) % 7];
        }
        return cultureDays;
    }

    // Pre-computed CSS class constants — eliminates ~168 ClassNames.cn()/TailwindMerge calls per render
    private const string CellEmpty = "bb:h-9 bb:w-9 bb:flex-1 bb:text-center bb:text-sm bb:p-0";
    private const string CellDefault = "bb:h-9 bb:w-9 bb:flex-1 bb:text-center bb:text-sm bb:p-0 bb:relative";
    private const string CellInRange = "bb-selected bb:h-9 bb:w-9 bb:flex-1 bb:text-center bb:text-sm bb:p-0 bb:relative bb:bg-accent";
    private const string CellRangeStart = "bb-selected bb:h-9 bb:w-9 bb:flex-1 bb:text-center bb:text-sm bb:p-0 bb:relative bb:rounded-s-md bb:bg-accent";
    private const string CellRangeEnd = "bb-selected bb:h-9 bb:w-9 bb:flex-1 bb:text-center bb:text-sm bb:p-0 bb:relative bb:rounded-e-md bb:bg-accent";

    private const string DayBase = "bb:inline-flex bb:h-9 bb:w-full bb:items-center bb:justify-center bb:rounded-md bb:text-sm bb:font-normal bb:ring-offset-background bb:transition-colors bb:focus-visible:outline-none bb:focus-visible:ring-2 bb:focus-visible:ring-ring bb:focus-visible:ring-offset-2 bb:disabled:pointer-events-none bb:disabled:opacity-50";
    private const string DayDefault = DayBase + " bb:hover:bg-accent bb:hover:text-accent-foreground";
    private const string DayDisabled = DayBase + " bb:text-muted-foreground bb:opacity-50";
    private const string DayRangeEndpoint = DayBase + " bb:bg-primary bb:text-primary-foreground bb:hover:bg-primary bb:hover:text-primary-foreground";
    private const string DayInRange = DayBase + " bb:bg-accent bb:text-accent-foreground";
    private const string DayToday = DayBase + " bb:bg-accent bb:text-accent-foreground";

    private bool CanApply => _selectionStart.HasValue && _selectionEnd.HasValue;

    protected override void OnInitialized()
    {
        _resolvedCulture = CultureInfo.CurrentCulture;
        InitializeDisplayMonths();
        if (Value != null)
        {
            _selectionStart = Value.Start;
            _selectionEnd = Value.End;
        }
        _previousValue = Value;
    }

    protected override void OnParametersSet()
    {
        _parametersChanged = true;

        // Only sync when Value actually changes from external source
        if (Value != _previousValue)
        {
            _previousValue = Value;
            _selectionStart = Value?.Start;
            _selectionEnd = Value?.End;

            // An applied preset comes back here through the binding; keep it only if the new
            // value is still that preset's range.
            if (chosenPresetIndex is int chosen && !IsSelectedPreset(chosen))
            {
                chosenPresetIndex = null;
            }
        }

        // Capture culture at parameter-set time so it's stable across render cycles
        var currentCulture = CultureInfo.CurrentCulture;
        if (!ReferenceEquals(_resolvedCulture, currentCulture) && _resolvedCulture.Name != currentCulture.Name)
        {
            _resolvedCulture = currentCulture;
            _cachedWeeksMonth1 = null;
            _cachedWeeksMonth2 = null;
        }

        // Invalidate caches when FirstDayOfWeek changes
        if (_cachedFirstDayOfWeek != EffectiveFirstDayOfWeek)
        {
            _cachedFirstDayOfWeek = EffectiveFirstDayOfWeek;
            _cachedWeeksMonth1 = null;
            _cachedWeeksMonth2 = null;
        }
    }

    private void InitializeDisplayMonths()
    {
        if (Value != null)
        {
            _displayMonth1 = new DateTime(Value.Start.Year, Value.Start.Month, 1);
        }
        else
        {
            _displayMonth1 = new DateTime(Today.Year, Today.Month, 1);
        }
        _displayMonth2 = _displayMonth1.AddMonths(1);
    }

    private string FormatRange(DateRange range) =>
        $"{range.Start.ToString(DateFormat, _resolvedCulture)} - {range.End.ToString(DateFormat, _resolvedCulture)}";

    private void PreviousMonth()
    {
        _displayMonth1 = _displayMonth1.AddMonths(-1);
        _displayMonth2 = _displayMonth2.AddMonths(-1);
        _cachedWeeksMonth1 = null;
        _cachedWeeksMonth2 = null;
    }

    private void NextMonth()
    {
        _displayMonth1 = _displayMonth1.AddMonths(1);
        _displayMonth2 = _displayMonth2.AddMonths(1);
        _cachedWeeksMonth1 = null;
        _cachedWeeksMonth2 = null;
    }

    private async Task SelectDate(DateTime date)
    {
        if (IsDateDisabled(date))
        {
            return;
        }

        chosenPresetIndex = null;

        if (!_selectionStart.HasValue || (_selectionStart.HasValue && _selectionEnd.HasValue))
        {
            // Start new selection
            _selectionStart = date;
            _selectionEnd = null;
        }
        else
        {
            // Complete selection
            _selectionEnd = date;

            // Ensure start is before end
            if (_selectionEnd < _selectionStart)
            {
                (_selectionStart, _selectionEnd) = (_selectionEnd, _selectionStart);
            }

            // Validate range constraints
            var days = (_selectionEnd.Value - _selectionStart.Value).Days + 1;
            if (MinDays.HasValue && days < MinDays.Value)
            {
                // Reset selection
                _selectionStart = date;
                _selectionEnd = null;
                return;
            }
            if (MaxDays.HasValue && days > MaxDays.Value)
            {
                // Reset selection
                _selectionStart = date;
                _selectionEnd = null;
                return;
            }

            // Auto-apply the completed range (always when buttons are hidden, since
            // there is no Apply button to confirm with)
            if (AutoApply || !ShowButtons)
            {
                await Apply();
            }
        }
    }

    private async Task Apply()
    {
        if (_selectionStart.HasValue && _selectionEnd.HasValue)
        {
            var range = DateRange.Create(_selectionStart.Value, _selectionEnd.Value);
            Value = range;
            await ValueChanged.InvokeAsync(range);
            _isOpen = false;
        }
    }

    /// <summary>
    /// Clear selection of the dates.
    /// </summary>
    public async Task Clear()
    {
        _selectionStart = null;
        _selectionEnd = null;
        chosenPresetIndex = null;
        Value = null;
        await ValueChanged.InvokeAsync(null);
        StateHasChanged();
    }

    // The one preset to highlight, in both the sidebar and the native select.
    // The calendar draft is the source of truth, including before Apply is pressed.
    // A nullable index lets the native select show Custom/empty instead of selecting index zero.
    private int? SelectedPresetIndex
    {
        get
        {
            // The picked preset wins while the draft is still its range; otherwise (a value from
            // outside, or the picked range has gone stale) fall back to the first preset that matches.
            if (chosenPresetIndex is int chosen && IsSelectedPreset(chosen))
            {
                return chosen;
            }

            for (var i = 0; i < EffectivePresets.Count; i++)
            {
                if (IsSelectedPreset(i))
                {
                    return i;
                }
            }
            return null;
        }
    }

    private async Task OnPresetSelectChanged(int? index)
    {
        // Reconcile the native select even if constraints reject the requested preset.
        _parametersChanged = true;
        if (index is int selected)
        {
            await ApplyPreset(selected);
        }
    }

    private async Task ApplyPreset(int index)
    {
        if (index < 0 || index >= EffectivePresets.Count)
        {
            return;
        }

        var range = ResolveRange(EffectivePresets[index]);
        if (range != null && CountSelectedDays(range.Start, range.End) > 0)
        {
            chosenPresetIndex = index;
            _selectionStart = range.Start;
            _selectionEnd = range.End;
            _displayMonth1 = new DateTime(range.Start.Year, range.Start.Month, 1);
            _displayMonth2 = _displayMonth1.AddMonths(1);
            _cachedWeeksMonth1 = null;
            _cachedWeeksMonth2 = null;

            // Auto-apply the preset range (always when buttons are hidden, since
            // there is no Apply button to confirm with)
            if (AutoApply || !ShowButtons)
            {
                await Apply();
            }
        }
    }

    private DateRange? ResolveRange(DateRangeQuickPick quickPick) =>
        quickPick.Preset.HasValue ? GetPresetRange(quickPick.Preset.Value) : quickPick.RangeFactory?.Invoke();

    private string ResolveLabel(DateRangeQuickPick quickPick) =>
        quickPick.Preset.HasValue ? GetPresetLabel(quickPick.Preset.Value) : quickPick.Label ?? string.Empty;

    private DateRange? GetPresetRange(DateRangePreset preset)
    {
        var today = Today;
        return preset switch
        {
            DateRangePreset.Today => new DateRange(today, today),
            DateRangePreset.Yesterday => new DateRange(today.AddDays(-1), today.AddDays(-1)),
            DateRangePreset.Last7Days => new DateRange(today.AddDays(-6), today),
            DateRangePreset.Last30Days => new DateRange(today.AddDays(-29), today),
            DateRangePreset.ThisMonth => new DateRange(new DateTime(today.Year, today.Month, 1),
                                                        new DateTime(today.Year, today.Month, 1).AddMonths(1).AddDays(-1)),
            DateRangePreset.LastMonth => new DateRange(new DateTime(today.Year, today.Month, 1).AddMonths(-1),
                                                        new DateTime(today.Year, today.Month, 1).AddDays(-1)),
            DateRangePreset.ThisYear => new DateRange(new DateTime(today.Year, 1, 1),
                                                       new DateTime(today.Year, 12, 31)),
            _ => null
        };
    }

    private string GetPresetLabel(DateRangePreset preset) => preset switch
    {
        DateRangePreset.Today => Localizer["DateRangePicker.Today"],
        DateRangePreset.Yesterday => Localizer["DateRangePicker.Yesterday"],
        DateRangePreset.Last7Days => Localizer["DateRangePicker.Last7Days"],
        DateRangePreset.Last30Days => Localizer["DateRangePicker.Last30Days"],
        DateRangePreset.ThisMonth => Localizer["DateRangePicker.ThisMonth"],
        DateRangePreset.LastMonth => Localizer["DateRangePicker.LastMonth"],
        DateRangePreset.ThisYear => Localizer["DateRangePicker.ThisYear"],
        _ => Localizer["DateRangePicker.Custom"]
    };

    private bool IsDateDisabled(DateTime date)
    {
        if (MinDate.HasValue && date < MinDate.Value.Date)
        {
            return true;
        }

        if (MaxDate.HasValue && date > MaxDate.Value.Date)
        {
            return true;
        }

        if (DisabledDates != null && DisabledDates(date))
        {
            return true;
        }

        return false;
    }

    private int CountSelectedDays(DateTime start, DateTime end)
    {
        var s = start.Date <= end.Date ? start.Date : end.Date;
        var e = start.Date > end.Date ? start.Date : end.Date;

        // Fast path: no disabled dates callback — use O(1) arithmetic
        if (DisabledDates == null && !MinDate.HasValue && !MaxDate.HasValue)
        {
            return (e - s).Days + 1;
        }

        var count = 0;
        var current = s;
        while (current <= e)
        {
            if (!IsDateDisabled(current))
            {
                count++;
            }
            current = current.AddDays(1);
        }
        return count;
    }

    private bool IsInRange(DateTime date)
    {
        if (!_selectionStart.HasValue)
        {
            return false;
        }

        if (_selectionEnd.HasValue)
        {
            var start = _selectionStart.Value < _selectionEnd.Value ? _selectionStart.Value : _selectionEnd.Value;
            var end = _selectionStart.Value > _selectionEnd.Value ? _selectionStart.Value : _selectionEnd.Value;
            return date.Date >= start.Date && date.Date <= end.Date;
        }

        return date.Date == _selectionStart.Value.Date;
    }

    private bool IsRangeStart(DateTime date)
    {
        if (!_selectionStart.HasValue)
        {
            return false;
        }

        if (!_selectionEnd.HasValue)
        {
            return date.Date == _selectionStart.Value.Date;
        }

        var start = _selectionStart.Value < _selectionEnd.Value ? _selectionStart.Value : _selectionEnd.Value;
        return date.Date == start.Date;
    }

    private bool IsRangeEnd(DateTime date)
    {
        if (!_selectionEnd.HasValue)
        {
            return false;
        }

        var end = _selectionStart!.Value > _selectionEnd.Value ? _selectionStart.Value : _selectionEnd.Value;
        return date.Date == end.Date;
    }

    private List<List<DateTime?>> GetWeeksInMonth1() =>
        _cachedWeeksMonth1 ??= BuildWeeksInMonth(_displayMonth1);

    private List<List<DateTime?>> GetWeeksInMonth2() =>
        _cachedWeeksMonth2 ??= BuildWeeksInMonth(_displayMonth2);

    private List<List<DateTime?>> BuildWeeksInMonth(DateTime monthDate)
    {
        var weeks = new List<List<DateTime?>>();
        var firstOfMonth = new DateTime(monthDate.Year, monthDate.Month, 1);
        var lastOfMonth = firstOfMonth.AddMonths(1).AddDays(-1);

        var startDate = firstOfMonth;
        while (startDate.DayOfWeek != EffectiveFirstDayOfWeek)
        {
            startDate = startDate.AddDays(-1);
        }

        var currentDate = startDate;
        while (currentDate <= lastOfMonth || weeks.Count < 6)
        {
            var week = new List<DateTime?>();
            for (var i = 0; i < 7; i++)
            {
                if (currentDate.Month == monthDate.Month)
                {
                    week.Add(currentDate);
                }
                else
                {
                    week.Add(null);
                }
                currentDate = currentDate.AddDays(1);
            }
            weeks.Add(week);

            if (currentDate.Month != monthDate.Month && weeks.Count >= 5)
            {
                break;
            }
        }

        return weeks;
    }

    private string GetMonthName(int month) => MonthNames is { Length: 12 }
        ? MonthNames[month - 1]
        : _resolvedCulture.DateTimeFormat.GetMonthName(month);

    private string ButtonCssClass => ClassNames.cn(
        ShowTwoMonths ? "bb:w-[300px]" : "bb:w-[240px]",
        "bb:justify-start bb:text-start bb:font-normal",
        Value == null ? "bb:text-muted-foreground" : null,
        Disabled ? "bb:opacity-50 bb:pointer-events-none" : null,
        Class
    );

    // Whether the preset's range equals the current selection. Several presets can match at once;
    // SelectedPresetIndex decides which one is highlighted.
    private bool IsSelectedPreset(int index)
    {
        if (!_selectionStart.HasValue || !_selectionEnd.HasValue || index < 0 || index >= EffectivePresets.Count)
        {
            return false;
        }
        var range = ResolveRange(EffectivePresets[index]);
        return range != null && range.Start.Date == _selectionStart.Value.Date &&
               range.End.Date == _selectionEnd.Value.Date;
    }

    private static string GetPresetButtonClass(bool isSelected)
    {
        return ClassNames.cn(
            "bb:whitespace-nowrap bb:shrink-0 bb:justify-start",
            isSelected ? "bb-selected bb:bg-primary bb:text-primary-foreground bb:hover:bg-primary bb:hover:text-primary-foreground" : null
        );
    }

    private static string GetCellClass(DateTime? day, bool isInRange, bool isRangeStart, bool isRangeEnd)
    {
        if (!day.HasValue)
        {
            return CellEmpty;
        }

        if (isRangeStart)
        {
            return CellRangeStart;
        }

        if (isRangeEnd)
        {
            return CellRangeEnd;
        }

        if (isInRange)
        {
            return CellInRange;
        }

        return CellDefault;
    }

    private string GetDayClass(DateTime date, bool isDisabled, bool isInRange, bool isRangeStart, bool isRangeEnd, bool isToday)
    {
        string baseClass;
        if (isDisabled)
        {
            baseClass = DayDisabled;
        }
        else if (isRangeStart || isRangeEnd)
        {
            baseClass = DayRangeEndpoint;
        }
        else if (isInRange)
        {
            baseClass = DayInRange;
        }
        else if (isToday)
        {
            baseClass = DayToday;
        }
        else
        {
            baseClass = DayDefault;
        }

        var customClass = DayClassFunc?.Invoke(date);
        return string.IsNullOrEmpty(customClass) ? baseClass : ClassNames.cn(baseClass, customClass);
    }

    /// <summary>
    /// Determines whether the component should re-render based on tracked state changes.
    /// This optimization reduces unnecessary render cycles.
    /// </summary>
    protected override bool ShouldRender()
    {
        if (_parametersChanged)
        {
            _parametersChanged = false;
            _lastIsOpen = _isOpen;
            _lastDisplayMonth1 = _displayMonth1;
            _lastDisplayMonth2 = _displayMonth2;
            _lastSelectionStart = _selectionStart;
            _lastSelectionEnd = _selectionEnd;
            lastChosenPresetIndex = chosenPresetIndex;
            _lastValue = Value;
            _lastMinDate = MinDate;
            _lastMaxDate = MaxDate;
            _lastShowTwoMonths = ShowTwoMonths;
            _lastShowPresets = ShowPresets;
            _lastShowButtons = ShowButtons;
            _lastAutoApply = AutoApply;
            _lastDisabled = Disabled;
            _lastPresets = Presets;
            return true;
        }

        // A preset with the same dates as the current one changes only chosenPresetIndex.
        var changed = _lastIsOpen != _isOpen
            || _lastDisplayMonth1 != _displayMonth1
            || _lastDisplayMonth2 != _displayMonth2
            || _lastSelectionStart != _selectionStart
            || _lastSelectionEnd != _selectionEnd
            || lastChosenPresetIndex != chosenPresetIndex
            || _lastValue != Value
            || _lastMinDate != MinDate
            || _lastMaxDate != MaxDate
            || _lastShowTwoMonths != ShowTwoMonths
            || _lastShowPresets != ShowPresets
            || _lastShowButtons != ShowButtons
            || _lastAutoApply != AutoApply
            || _lastDisabled != Disabled
            || !ReferenceEquals(_lastPresets, Presets);

        if (changed)
        {
            _lastIsOpen = _isOpen;
            _lastDisplayMonth1 = _displayMonth1;
            _lastDisplayMonth2 = _displayMonth2;
            _lastSelectionStart = _selectionStart;
            _lastSelectionEnd = _selectionEnd;
            lastChosenPresetIndex = chosenPresetIndex;
            _lastValue = Value;
            _lastMinDate = MinDate;
            _lastMaxDate = MaxDate;
            _lastShowTwoMonths = ShowTwoMonths;
            _lastShowPresets = ShowPresets;
            _lastShowButtons = ShowButtons;
            _lastAutoApply = AutoApply;
            _lastDisabled = Disabled;
            _lastPresets = Presets;
            return true;
        }

        return false;
    }
}
