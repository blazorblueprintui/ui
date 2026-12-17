using System.Globalization;
using System.Linq.Expressions;
using BlazorBlueprint.Primitives;
using BlazorBlueprint.Primitives.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace BlazorBlueprint.Components;

/// <summary>
/// Picks a month and year, with no day: a button showing the month, opening a popover with a grid
/// of months and a way to change the year.
/// </summary>
/// <remarks>
/// The month version of <see cref="BbDatePicker"/>, with the same trigger, so the two look alike side
/// by side in a form. Month names, their order and the year follow <see cref="CultureInfo.CurrentCulture"/>.
/// </remarks>
/// <example>
/// <code>
/// &lt;BbMonthPicker @bind-Value="from" AriaLabel="From" /&gt;
/// &lt;BbMonthPicker @bind-Value="to" AriaLabel="To" MinMonth="from" /&gt;
/// </code>
/// </example>
public partial class BbMonthPicker : ComponentBase, IDisposable
{
    private readonly string _panelId = $"month-picker-{Guid.NewGuid():N}";

    private BbButton? _button;
    private BbDatePickerInput? _input;
    private string? _keyboardElementId;

    private bool _isOpen;
    private int _openCount;
    private int _initialMonth;
    private DateOnly? _value;
    private CultureInfo _culture = CultureInfo.CurrentCulture;
    private string? _inputText;
    private string? _valueText;

    private EditContext? _editContext;
    private FieldIdentifier _fieldIdentifier;
    private Expression<Func<DateOnly?>>? _fieldExpression;

    [Inject]
    private IBbLocalizer Localizer { get; set; } = null!;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    [CascadingParameter]
    private EditContext? CascadedEditContext { get; set; }

    [CascadingParameter]
    private DirectionContext? Direction { get; set; }

    /// <summary>
    /// The picked month, always as its first day. A value with another day is read as its month.
    /// </summary>
    [Parameter]
    public DateOnly? Value { get; set; }

    /// <summary>
    /// Callback when the picked month changes.
    /// </summary>
    [Parameter]
    public EventCallback<DateOnly?> ValueChanged { get; set; }

    /// <summary>
    /// Gets or sets an expression that identifies the bound value.
    /// </summary>
    [Parameter]
    public Expression<Func<DateOnly?>>? ValueExpression { get; set; }

    /// <summary>
    /// The first month that can be picked. The day is ignored.
    /// </summary>
    [Parameter]
    public DateOnly? MinMonth { get; set; }

    /// <summary>
    /// The last month that can be picked. The day is ignored.
    /// </summary>
    [Parameter]
    public DateOnly? MaxMonth { get; set; }

    /// <summary>
    /// Function to determine if a month is disabled, such as a closed period. It is given the
    /// first day of the month.
    /// </summary>
    [Parameter]
    public Func<DateOnly, bool>? DisabledMonths { get; set; }

    /// <summary>
    /// The format the month is shown in, in the current culture. The default, <c>"MMM yyyy"</c>,
    /// follows the culture's own order, so it shows "Dec 2026" in English and "2026年12月" in
    /// Japanese. Any other format is used as it is.
    /// </summary>
    [Parameter]
    public string DisplayFormat { get; set; } = MonthText.DefaultFormat;

    /// <summary>
    /// Placeholder text when no month is picked. When null, the localized "Pick a month" is used.
    /// </summary>
    [Parameter]
    public string? Placeholder { get; set; }

    /// <summary>
    /// Whether the value may be emptied. When false, Clear is hidden and, in
    /// <see cref="Editable"/> mode, emptying the text brings the month back.
    /// </summary>
    [Parameter]
    public bool Clearable { get; set; } = true;

    /// <summary>
    /// Whether to show the button that picks the current month.
    /// </summary>
    [Parameter]
    public bool ShowThisMonth { get; set; } = true;

    /// <summary>
    /// The current date, for the outlined month and <see cref="ShowThisMonth"/>. Set it to respect
    /// the user's time zone or a test clock. When null, the system date is used.
    /// </summary>
    [Parameter]
    public DateOnly? Today { get; set; }

    /// <summary>
    /// When true, the trigger is a text input with a calendar button alongside, so the month can be
    /// typed. Text is read on blur or Enter against <see cref="InputFormats"/> (or
    /// <see cref="DisplayFormat"/> when unset); <c>yyyy-MM</c> is always accepted. Text that can't be
    /// read, or a month that can't be picked, goes back to the current value.
    /// </summary>
    [Parameter]
    public bool Editable { get; set; }

    /// <summary>
    /// The formats accepted when typing in <see cref="Editable"/> mode (e.g.
    /// <c>new[] { "MM/yyyy", "M/yy" }</c>), read with the current culture. When null,
    /// <see cref="DisplayFormat"/> is used. <c>yyyy-MM</c> is always accepted as well.
    /// </summary>
    [Parameter]
    public string[]? InputFormats { get; set; }

    /// <summary>
    /// Whether the month picker is disabled.
    /// </summary>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>
    /// Gets or sets whether the month picker is required.
    /// </summary>
    [Parameter]
    public bool Required { get; set; }

    /// <summary>
    /// Marks the control as invalid, in addition to EditForm validation.
    /// </summary>
    [Parameter]
    public bool IsInvalid { get; set; }

    /// <summary>
    /// The accessible name of the control. Leave it null when a label points at <see cref="Id"/>.
    /// </summary>
    [Parameter]
    public string? AriaLabel { get; set; }

    /// <summary>
    /// The id of the element describing this control, for <c>aria-describedby</c>.
    /// </summary>
    [Parameter]
    public string? AriaDescribedBy { get; set; }

    /// <summary>
    /// The id of the trigger button, or of the text input in <see cref="Editable"/> mode, so a
    /// <c>&lt;label for&gt;</c> can point at it.
    /// </summary>
    [Parameter]
    public string? Id { get; set; }

    /// <summary>
    /// Additional CSS classes to apply to the trigger.
    /// </summary>
    [Parameter]
    public string? Class { get; set; }

    /// <summary>
    /// Additional attributes to apply to the trigger: the button, or the element around the text
    /// input in <see cref="Editable"/> mode.
    /// </summary>
    [Parameter(CaptureUnmatchedValues = true)]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    private string EffectivePlaceholder => Placeholder ?? Localizer["MonthPicker.Placeholder"];

    private DateOnly EffectiveToday => Today ?? DateOnly.FromDateTime(DateTime.Today);

    private MonthRange Range => new(MinMonth, MaxMonth, DisabledMonths);

    private bool EffectiveInvalid => IsInvalid || (_editContext is not null && _fieldExpression is not null
        && _editContext.GetValidationMessages(_fieldIdentifier).Any());

    // A combobox takes its name from a label and its value from its content, so without any label
    // it needs a name of its own.
    private string? EffectiveAriaLabel => AriaLabel
        ?? (Id is null && AdditionalAttributes?.ContainsKey("aria-labelledby") != true ? Localizer["MonthPicker.Placeholder"] : null);

    // Built rather than written in the markup: passing a null id or aria attribute through BbButton
    // would remove the one it renders itself.
    private Dictionary<string, object> ButtonAttributes
    {
        get
        {
            var attributes = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase)
            {
                // role="button" allows neither aria-required nor aria-invalid, and a label would
                // hide the month from screen readers. A combobox has a name and a value.
                ["role"] = "combobox",
                ["aria-haspopup"] = "dialog",
                ["onkeydown"] = EventCallback.Factory.Create<KeyboardEventArgs>(this, HandleTriggerKeyDown)
            };

            if (Id is not null)
            {
                attributes["id"] = Id;
            }

            if (Required)
            {
                attributes["aria-required"] = "true";
            }

            if (EffectiveInvalid)
            {
                attributes["aria-invalid"] = "true";
            }

            if (AriaDescribedBy is not null)
            {
                attributes["aria-describedby"] = AriaDescribedBy;
            }

            foreach (var (name, value) in AdditionalAttributes ?? [])
            {
                attributes[name] = value;
            }

            return attributes;
        }
    }

    private string ButtonCssClass => ClassNames.cn(
        "bb:w-[280px] bb:justify-start bb:text-start bb:font-normal",
        "bb:aria-[invalid=true]:border-destructive",
        Class);

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (!ReferenceEquals(_editContext, CascadedEditContext))
        {
            _editContext?.OnValidationStateChanged -= HandleValidationStateChanged;
            _editContext = CascadedEditContext;
            _editContext?.OnValidationStateChanged += HandleValidationStateChanged;
        }

        if (!ReferenceEquals(_fieldExpression, ValueExpression))
        {
            _fieldExpression = ValueExpression;
            _fieldIdentifier = ValueExpression is null ? default : FieldIdentifier.Create(ValueExpression);
        }

        _value = MonthRange.Normalize(Value);
        _culture = MonthText.ResolveCulture(CultureInfo.CurrentCulture);

        // Follows the value, format and culture, but leaves half-typed text alone on any other render.
        var text = CurrentText;
        if (text != _valueText)
        {
            _valueText = _inputText = text;
        }

        if (Disabled)
        {
            _isOpen = false;
        }

        if (!_isOpen)
        {
            _initialMonth = Range.InitialMonth(_value, EffectiveToday);
        }
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        // Down opens the picker, so it must not scroll the page too.
        var element = Editable ? _input?.ToggleElement : _button?.Element;
        if (element is not { Id: not null } trigger || trigger.Id == _keyboardElementId)
        {
            return;
        }

        _keyboardElementId = trigger.Id;

        try
        {
            var module = await PrimitiveModules.GetAsync(JS);
            await module.InvokeVoidAsync("keyboardNav.setupKeyboardNav", trigger);
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or InvalidOperationException or OperationCanceledException)
        {
            // Only the scroll is left unprevented.
        }
    }

    private string? CurrentText => _value is { } month ? MonthText.Display(month, DisplayFormat, _culture) : null;

    private void HandleOpenChanged(bool isOpen)
    {
        if (isOpen == _isOpen)
        {
            return;
        }

        if (isOpen)
        {
            Open();
        }
        else
        {
            _isOpen = false;
        }
    }

    private void Open()
    {
        if (Disabled)
        {
            return;
        }

        // A new key gives every open a fresh panel, on the month view of the right year.
        _openCount++;
        _initialMonth = Range.InitialMonth(_value, EffectiveToday);
        _isOpen = true;
    }

    private void HandleTriggerKeyDown(KeyboardEventArgs args)
    {
        if (args.Key == "ArrowDown" && !_isOpen)
        {
            Open();
        }
    }

    private async Task HandlePick(DateOnly? month)
    {
        _isOpen = false;
        await SetValueAsync(month);
    }

    private async Task SetValueAsync(DateOnly? month)
    {
        _value = month;
        _valueText = _inputText = CurrentText;

        if (Value == month)
        {
            return;
        }

        Value = month;
        await ValueChanged.InvokeAsync(month);

        if (_editContext is not null && _fieldExpression is not null)
        {
            _editContext.NotifyFieldChanged(_fieldIdentifier);
        }
    }

    private async Task HandleInputCommit(string? text)
    {
        // Put the typed text in the render tree first. Otherwise, when the result is the text it
        // already holds, there is no difference to render and the typed text stays on screen.
        _inputText = text;
        StateHasChanged();
        await Task.Yield();

        var trimmed = text?.Trim();
        if (string.IsNullOrEmpty(trimmed) && Clearable)
        {
            await SetValueAsync(null);
        }
        else if (!string.IsNullOrEmpty(trimmed)
            && MonthText.TryParse(trimmed, InputFormats, DisplayFormat, _culture, out var month)
            && Range.IsSelectable(MonthRange.IndexOf(month)))
        {
            await SetValueAsync(month);
        }
        else
        {
            _inputText = CurrentText;
        }
    }

    private void HandleValidationStateChanged(object? sender, ValidationStateChangedEventArgs args) =>
        _ = InvokeAsync(StateHasChanged);

    /// <inheritdoc />
    public void Dispose()
    {
        _editContext?.OnValidationStateChanged -= HandleValidationStateChanged;
        GC.SuppressFinalize(this);
    }
}
