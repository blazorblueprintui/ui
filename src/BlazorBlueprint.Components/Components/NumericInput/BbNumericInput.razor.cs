using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using System.Globalization;
using System.Linq.Expressions;
using System.Numerics;
using BlazorBlueprint.Primitives.Services;

namespace BlazorBlueprint.Components;

/// <summary>
/// A generic numeric input component supporting int, double, decimal, float, long, and short.
/// </summary>
/// <typeparam name="TValue">The numeric type (must implement INumber&lt;TValue&gt;).</typeparam>
public partial class BbNumericInput<TValue> : ComponentBase where TValue : struct, INumber<TValue>
{
    private ElementReference inputRef;
    private IJSObjectReference? jsModule;
    private DotNetObjectReference<BbNumericInput<TValue>>? dotNetRef;
    private string instanceId = Guid.NewGuid().ToString("N");
    private string? generatedId;
    private bool jsInitialized;
    private bool lastWheelStepEnabled;
    private bool disposed;
    private string editingValue = string.Empty;
    private bool isEditing;
    private readonly InputValidationBehavior validation = new();

    /// <summary>
    /// Gets or sets the cascaded EditContext from a parent EditForm.
    /// </summary>
    [CascadingParameter]
    private EditContext? CascadedEditContext { get; set; }

    [CascadingParameter(Name = "FieldIsInvalid")]
    private bool? FieldIsInvalid { get; set; }

    /// <summary>
    /// Gets or sets the current value.
    /// </summary>
    [Parameter]
    public TValue Value { get; set; }

    /// <summary>
    /// Gets or sets the callback invoked when the value changes.
    /// </summary>
    [Parameter]
    public EventCallback<TValue> ValueChanged { get; set; }

    /// <summary>
    /// Gets or sets the minimum allowed value.
    /// </summary>
    [Parameter]
    public TValue? Min { get; set; }

    /// <summary>
    /// Gets or sets the maximum allowed value.
    /// </summary>
    [Parameter]
    public TValue? Max { get; set; }

    /// <summary>
    /// Gets or sets the step increment for arrow key/button changes.
    /// </summary>
    [Parameter]
    public TValue? Step { get; set; }

    /// <summary>
    /// Gets or sets the number of decimal places to display (for decimal/double/float types).
    /// </summary>
    [Parameter]
    public int? DecimalPlaces { get; set; }

    /// <summary>
    /// Gets or sets whether negative values are allowed.
    /// </summary>
    [Parameter]
    public bool AllowNegative { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to show increment/decrement buttons.
    /// </summary>
    [Parameter]
    public bool ShowButtons { get; set; }

    /// <summary>
    /// Gets or sets the placeholder text.
    /// </summary>
    [Parameter]
    public string? Placeholder { get; set; }

    /// <summary>
    /// Gets or sets whether the input is disabled.
    /// </summary>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>
    /// Gets or sets whether the input is required.
    /// </summary>
    [Parameter]
    public bool Required { get; set; }

    /// <summary>
    /// Gets or sets additional CSS classes.
    /// </summary>
    [Parameter]
    public string? Class { get; set; }

    /// <summary>
    /// Gets or sets additional HTML attributes to apply to the root element.
    /// </summary>
    [Parameter(CaptureUnmatchedValues = true)]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    /// <summary>
    /// Gets or sets the HTML id attribute.
    /// </summary>
    [Parameter]
    public string? Id { get; set; }

    /// <summary>
    /// Gets or sets the ARIA label.
    /// </summary>
    [Parameter]
    public string? AriaLabel { get; set; }

    /// <summary>
    /// Gets or sets the ID of the element that describes the input.
    /// </summary>
    [Parameter]
    public string? AriaDescribedBy { get; set; }

    /// <summary>
    /// Gets or sets whether the input value is invalid.
    /// </summary>
    [Parameter]
    public bool? AriaInvalid { get; set; }

    /// <summary>
    /// Gets or sets the HTML name attribute for the input element.
    /// </summary>
    /// <remarks>
    /// When inside an EditForm and not explicitly set, the name is automatically
    /// derived from the ValueExpression (FieldIdentifier) to support SSR form postback.
    /// </remarks>
    [Parameter]
    public string? Name { get; set; }

    /// <summary>
    /// Gets or sets an expression that identifies the bound value.
    /// </summary>
    [Parameter]
    public Expression<Func<TValue>>? ValueExpression { get; set; }

    /// <summary>
    /// Gets the effective aria-invalid value combining manual AriaInvalid and EditContext validation.
    /// </summary>
    private string? EffectiveAriaInvalid => validation.GetEffectiveAriaInvalid(AriaInvalid, FieldIsInvalid);

    /// <summary>
    /// Gets the effective name attribute, falling back to the FieldIdentifier name when inside an EditForm.
    /// </summary>
    private string? EffectiveName => validation.GetEffectiveName(Name);

    private string EffectiveId => Id ?? (generatedId ??= $"numeric-{Guid.NewGuid().ToString("N")[..8]}");

    /// <summary>
    /// Gets or sets the format string for displaying the value.
    /// </summary>
    [Parameter]
    public string? Format { get; set; }

    /// <summary>
    /// Gets or sets the culture the value is shown, typed and pasted in.
    /// </summary>
    /// <remarks>
    /// <para>
    /// When set, the value is written with the culture's separators (with <see cref="Format"/>
    /// too), edited with its decimal separator, and a pasted number is read in it: in
    /// <c>nl-NL</c> or <c>de-DE</c>, "1.234,5" is 1234.5. Either "." or "," typed on its own
    /// still gives the decimal separator, as a keypad's decimal key may send either.
    /// </para>
    /// <para>
    /// When null (the default), the input works in invariant notation, as before 4.3: a full
    /// stop for decimals, whatever the app's culture. Pass <see cref="CultureInfo.CurrentCulture"/>
    /// to follow the app's culture. <c>aria-valuenow</c> and the other ARIA values stay invariant.
    /// </para>
    /// </remarks>
    [Parameter]
    public CultureInfo? Culture { get; set; }

    /// <summary>The culture the value is written and read in: <see cref="Culture"/>, or invariant.</summary>
    private CultureInfo EffectiveCulture => Culture ?? CultureInfo.InvariantCulture;

    /// <summary>The value as edited: no grouping, the culture's decimal separator.</summary>
    private string EditText(TValue value) => value.ToString(null, EffectiveCulture);

    /// <summary>
    /// Gets or sets whether debounce is disabled. When false (default), <see cref="ValueChanged"/> is debounced during typing.
    /// </summary>
    [Parameter]
    public bool DisableDebounce { get; set; }

    /// <summary>
    /// Gets or sets the debounce delay in milliseconds. Default is 500 ms.
    /// </summary>
    [Parameter]
    public int DebounceInterval { get; set; } = 500;

    /// <summary>
    /// Gets or sets whether scrolling the mouse wheel over the focused input steps the value.
    /// Defaults to <c>false</c>: stepping has to call <c>preventDefault</c> on the wheel event,
    /// which takes the scroll away from the page, so a long form would stop scrolling — and
    /// silently change a number instead — whenever the pointer passed over a focused input.
    /// Enable it where that trade is worth making, such as a compact numeric-only editor.
    /// </summary>
    [Parameter]
    public bool EnableWheelStep { get; set; }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        base.OnParametersSet();

        validation.Update(CascadedEditContext, ValueExpression);
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            try
            {
                jsModule = await JsModules.GetAsync(JSRuntime, "./_content/BlazorBlueprint.Components/js/numeric-input.js");
                dotNetRef = DotNetObjectReference.Create(this);
                lastWheelStepEnabled = EnableWheelStep;
                lastJsConfig = GetJsConfig();
                await jsModule.InvokeVoidAsync("initialize", inputRef, dotNetRef, instanceId, lastJsConfig);
                jsInitialized = true;
            }
            catch (Exception ex) when (ex is JSDisconnectedException or TaskCanceledException or ObjectDisposedException)
            {
                // Expected during circuit disconnect
            }
            catch (InvalidOperationException)
            {
                // JS interop not available during prerendering
            }
        }
        else if (jsInitialized && jsModule != null)
        {
            // Keep the browser side in step when a parameter that shapes its behaviour changes
            // after the first render. The module has always exposed updateConfig and nothing
            // called it, so the decimal, sign and debounce rules were fixed at whatever they were
            // when the input first rendered.
            var config = GetJsConfig();

            if (!config.Equals(lastJsConfig))
            {
                lastJsConfig = config;

                try
                {
                    await jsModule.InvokeVoidAsync("updateConfig", instanceId, config);
                }
                catch (Exception ex) when (ex is JSDisconnectedException or TaskCanceledException or ObjectDisposedException)
                {
                    // Expected during circuit disconnect
                }
                catch (InvalidOperationException)
                {
                    // JS interop not available
                }
            }

            if (lastWheelStepEnabled == EnableWheelStep)
            {
                return;
            }

            // Keep wheel stepping in sync when the parameter changes after the first render
            lastWheelStepEnabled = EnableWheelStep;

            try
            {
                await jsModule.InvokeVoidAsync("setWheelStepEnabled", instanceId, EnableWheelStep);
            }
            catch (Exception ex) when (ex is JSDisconnectedException or TaskCanceledException or ObjectDisposedException)
            {
                // Expected during circuit disconnect
            }
            catch (InvalidOperationException)
            {
                // JS interop not available
            }
        }
    }

    /// <summary>
    /// The configuration last sent to the browser, so a change can be recognised. Anonymous types
    /// compare by value, which is all this needs.
    /// </summary>
    private object? lastJsConfig;

    /// <summary>
    /// Builds the JS configuration object from current parameters.
    /// </summary>
    private object GetJsConfig() => new
    {
        disableDebounce = DisableDebounce,
        debounceMs = DebounceInterval,
        stepKeys = new[] { "ArrowUp", "ArrowDown", "PageUp", "PageDown", "Home", "End" },
        allowDecimal = IsFloatingPoint,
        allowNegative = AllowNegative,
        decimalSeparator = EffectiveCulture.NumberFormat.NumberDecimalSeparator,
        // Only sent when a culture is set: a pasted number is then read in it (#666).
        groupSeparator = Culture?.NumberFormat.NumberGroupSeparator,
        enableWheelStep = EnableWheelStep
    };

    private void NotifyFieldChanged() => validation.NotifyFieldChanged();

    private TValue StepValue => Step ?? TValue.One;

    private bool IsAtMax => Max.HasValue && Value >= Max.Value;
    private bool IsAtMin => Min.HasValue && Value <= Min.Value;

    private string DisplayValue
    {
        get
        {
            if (isEditing)
            {
                return editingValue;
            }

            if (Format != null)
            {
                return string.Format(EffectiveCulture, $"{{0:{Format}}}", Value);
            }

            if (DecimalPlaces.HasValue && IsFloatingPoint)
            {
                return string.Format(EffectiveCulture, $"{{0:F{DecimalPlaces.Value}}}", Value);
            }

            return EditText(Value);
        }
    }

    private static string? AriaValue(TValue? value) =>
        value?.ToString(null, CultureInfo.InvariantCulture);

    private static bool IsFloatingPoint =>
        typeof(TValue) == typeof(double) ||
        typeof(TValue) == typeof(float) ||
        typeof(TValue) == typeof(decimal);

    private static string InputMode => IsFloatingPoint ? "decimal" : "numeric";

    private string ContainerClass => ClassNames.cn(
        // items-stretch, not items-center: the stepper column sizes itself from the row rather than
        // from a height of its own, so it tracks whatever the input resolves to.
        "bb:flex bb:items-stretch",
        ShowButtons ? "bb:rounded-md bb:shadow-xs" : null
    );

    private string CssClass => ClassNames.cn(
        "bb:flex bb:h-10 bb:w-full bb:border bb:border-input bb:bg-transparent bb:dark:bg-input/30 bb:px-3 bb:py-2 bb:text-base",
        "bb:placeholder:text-muted-foreground",
        ShowButtons ? "bb:rounded-s-md" : "bb:rounded-md bb:shadow-xs",
        "bb:focus-visible:outline-none bb:focus-visible:ring-2 bb:focus-visible:ring-ring",
        "bb:disabled:cursor-not-allowed bb:disabled:opacity-50",
        "bb:aria-[invalid=true]:border-destructive",
        "bb:transition-colors",
        "bb:md:text-sm",
        ShowButtons ? "bb:pe-8 bb:border-e-0" : null,
        Class
    );

    /// <summary>
    /// Classes for the increment/decrement buttons.
    /// </summary>
    /// <remarks>
    /// Each button takes half the stepper column via <c>flex-1</c> rather than a fixed height. It was
    /// <c>h-5</c>, which summed across the two buttons to exactly the input's default <c>h-10</c> — so
    /// they lined up until something changed the input's height, and sizing is done entirely through
    /// <see cref="Class"/> since there is no size parameter. A consumer passing <c>h-8</c> got a 40px
    /// stepper beside a 32px field, overhanging it at both ends with the rounded corners no longer
    /// meeting the input's border. <c>min-h-0</c> lets them shrink past the icon's intrinsic height.
    /// </remarks>
    private static string ButtonClass => ClassNames.cn(
        "bb:flex bb:flex-1 bb:min-h-0 bb:items-center bb:justify-center bb:w-8 bb:border bb:border-input bb:bg-transparent bb:dark:bg-input/30",
        "bb:hover:bg-accent bb:hover:text-accent-foreground bb:dark:hover:bg-input/50",
        "bb:focus-visible:outline-none bb:focus-visible:ring-2 bb:focus-visible:ring-ring",
        "bb:disabled:cursor-not-allowed bb:disabled:opacity-50",
        "bb:first:border-b-0",
        "bb:first:rounded-se-md bb:last:rounded-ee-md",
        "bb:transition-colors"
    );

    /// <summary>
    /// Called from JavaScript during typing. JS has already handled debounce if enabled.
    /// </summary>
    [JSInvokable]
    public async Task JsOnInput(string? value)
    {
        if (disposed) { return; }

        var inputValue = value ?? string.Empty;
        editingValue = inputValue;
        isEditing = true;

        if (TryParseValue(inputValue, out var parsedValue))
        {
            var clampedValue = ClampValue(parsedValue);
            if (!clampedValue.Equals(Value))
            {
                Value = clampedValue;
                await ValueChanged.InvokeAsync(clampedValue);
                NotifyFieldChanged();
            }
        }

        StateHasChanged();
    }

    /// <summary>
    /// Called from JavaScript on blur. Commits the current value.
    /// </summary>
    [JSInvokable]
    public async Task JsOnBlur(string? value)
    {
        if (disposed) { return; }

        var inputValue = value ?? string.Empty;
        isEditing = false;

        if (TryParseValue(inputValue, out var parsedValue))
        {
            var clampedValue = ClampValue(parsedValue);
            if (!clampedValue.Equals(Value))
            {
                Value = clampedValue;
            }
            // Always fire on blur to ensure parent is in sync
            await ValueChanged.InvokeAsync(clampedValue);
            NotifyFieldChanged();
        }

        StateHasChanged();
    }

    /// <summary>
    /// Called from JavaScript on focus.
    /// </summary>
    [JSInvokable]
    public void JsOnFocus()
    {
        if (disposed) { return; }

        editingValue = EditText(Value);
        isEditing = true;
        StateHasChanged();
    }

    /// <summary>
    /// Called from JavaScript when a step key is pressed (ArrowUp/Down, PageUp/Down, Home/End).
    /// JS has already called preventDefault().
    /// </summary>
    [JSInvokable]
    public async Task JsOnKeyDown(string key)
    {
        if (disposed || Disabled) { return; }

        switch (key)
        {
            case "ArrowUp":
                await Increment();
                break;
            case "ArrowDown":
                await Decrement();
                break;
            case "PageUp":
                await IncrementBy(TValue.CreateChecked(10) * StepValue);
                break;
            case "PageDown":
                await DecrementBy(TValue.CreateChecked(10) * StepValue);
                break;
            case "Home":
                if (Min.HasValue)
                {
                    await SetValue(Min.Value);
                }
                break;
            case "End":
                if (Max.HasValue)
                {
                    await SetValue(Max.Value);
                }
                break;
        }

        StateHasChanged();
    }

    private async Task Increment()
    {
        if (Disabled || IsAtMax)
        {
            return;
        }

        await SetValue(Offset(StepValue));
    }

    private async Task Decrement()
    {
        if (Disabled || IsAtMin)
        {
            return;
        }

        await SetValue(Offset(-StepValue));
    }

    private async Task IncrementBy(TValue amount)
    {
        if (Disabled)
        {
            return;
        }

        await SetValue(Offset(amount));
    }

    private async Task DecrementBy(TValue amount)
    {
        if (Disabled)
        {
            return;
        }

        await SetValue(Offset(-amount));
    }

    /// <summary>
    /// Adds <paramref name="amount"/> to the current value without wrapping round the end of the
    /// type's range.
    /// </summary>
    /// <remarks>
    /// The addition used to be unchecked, so one ArrowUp on an <c>int</c> already at
    /// <see cref="int.MaxValue"/> produced a large negative number — and <c>ClampValue</c>, seeing
    /// a value below the minimum, pulled it up to <c>Min</c>. A single key press reset the field
    /// from its largest value to its smallest. On overflow the value now pins to the configured
    /// bound, or stays where it is when there is none.
    /// </remarks>
    private TValue Offset(TValue amount)
    {
        try
        {
            return checked(Value + amount);
        }
        catch (OverflowException)
        {
            if (amount > TValue.Zero)
            {
                return Max ?? Value;
            }

            return Min ?? Value;
        }
    }

    private async Task SetValue(TValue value)
    {
        var clampedValue = ClampValue(value);

        if (!clampedValue.Equals(Value))
        {
            Value = clampedValue;
            editingValue = EditText(clampedValue);
            await ValueChanged.InvokeAsync(clampedValue);
            NotifyFieldChanged();
        }
    }

    private TValue ClampValue(TValue value)
    {
        if (!AllowNegative && value < TValue.Zero)
        {
            value = TValue.Zero;
        }

        if (Min.HasValue && value < Min.Value)
        {
            value = Min.Value;
        }

        if (Max.HasValue && value > Max.Value)
        {
            value = Max.Value;
        }

        return value;
    }

    private bool TryParseValue(string? input, out TValue result)
    {
        result = default;

        if (string.IsNullOrWhiteSpace(input))
        {
            result = TValue.Zero;
            return true;
        }

        input = input.Trim();
        var format = EffectiveCulture.NumberFormat;

        // Remove any thousand separators. Without a culture a comma is one; with a culture, its
        // own group separator is (the script has already read a pasted number in the culture).
        input = Culture is null
            ? input.Replace(",", "", StringComparison.Ordinal)
            : RemoveGroupSeparators(input, format);

        // Handle negative sign
        if (!AllowNegative && input.StartsWith('-'))
        {
            return false;
        }

        return TValue.TryParse(input, EffectiveCulture, out result);
    }

    private static string RemoveGroupSeparators(string input, NumberFormatInfo format)
    {
        var group = format.NumberGroupSeparator;
        if (string.IsNullOrEmpty(group) || group == format.NumberDecimalSeparator)
        {
            return input;
        }

        // A culture that groups with a space may write it as a no-break or narrow no-break
        // space, and a user may type a plain one: drop them all.
        return string.IsNullOrWhiteSpace(group)
            ? string.Concat(input.Where(c => !char.IsWhiteSpace(c)))
            : input.Replace(group, "", StringComparison.Ordinal);
    }

    /// <summary>
    /// Gets the underlying input element reference, e.g. for JS interop.
    /// </summary>
    public ElementReference Element => inputRef;

    /// <summary>
    /// Sets focus to the underlying input element.
    /// </summary>
    public ValueTask FocusAsync() => inputRef.FocusAsync();

    public async ValueTask DisposeAsync()
    {
        disposed = true;

        if (jsModule != null && jsInitialized)
        {
            try
            {
                await jsModule.InvokeVoidAsync("dispose", instanceId);
            }
            catch (Exception ex) when (ex is JSDisconnectedException or JSException or TaskCanceledException or ObjectDisposedException)
            {
                // Expected during circuit disconnect
            }
            catch (InvalidOperationException)
            {
                // JS interop not available
            }
        }

        dotNetRef?.Dispose();
        GC.SuppressFinalize(this);
    }
}
