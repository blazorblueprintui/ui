using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using System.Globalization;
using System.Linq.Expressions;
using BlazorBlueprint.Primitives.Services;

namespace BlazorBlueprint.Components;

/// <summary>
/// A currency input component with locale-aware formatting.
/// </summary>
public partial class BbCurrencyInput : ComponentBase
{
    private ElementReference inputRef;
    private IJSObjectReference? jsModule;
    private DotNetObjectReference<BbCurrencyInput>? dotNetRef;
    private string instanceId = Guid.NewGuid().ToString("N");
    private string? generatedId;
    private bool jsInitialized;
    private bool lastWheelStepEnabled;
    private bool disposed;
    private string editingValue = string.Empty;
    private bool isEditing;
    private CurrencyDefinition? currency;
    private CultureInfo? cultureInfo;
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
    public decimal Value { get; set; }

    /// <summary>
    /// Gets or sets the callback invoked when the value changes.
    /// </summary>
    [Parameter]
    public EventCallback<decimal> ValueChanged { get; set; }

    /// <summary>
    /// Gets or sets the ISO 4217 currency code.
    /// </summary>
    [Parameter]
    public string CurrencyCode { get; set; } = "USD";

    /// <summary>
    /// Gets or sets whether to show the currency symbol.
    /// </summary>
    [Parameter]
    public bool ShowSymbol { get; set; } = true;

    /// <summary>
    /// Gets or sets the minimum allowed value.
    /// </summary>
    [Parameter]
    public decimal? Min { get; set; }

    /// <summary>
    /// Gets or sets the maximum allowed value.
    /// </summary>
    [Parameter]
    public decimal? Max { get; set; }

    /// <summary>
    /// Gets or sets whether negative values are allowed.
    /// </summary>
    [Parameter]
    public bool AllowNegative { get; set; } = true;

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
    public Expression<Func<decimal>>? ValueExpression { get; set; }

    private string? EffectiveAriaInvalid => validation.GetEffectiveAriaInvalid(AriaInvalid, FieldIsInvalid);

    /// <summary>
    /// Gets the effective name attribute, falling back to the FieldIdentifier name when inside an EditForm.
    /// </summary>
    private string? EffectiveName => validation.GetEffectiveName(Name);

    private string EffectiveId => Id ?? (generatedId ??= $"currency-{Guid.NewGuid().ToString("N")[..8]}");

    /// <summary>
    /// Gets or sets whether to use thousand separators in display mode.
    /// </summary>
    [Parameter]
    public bool UseThousandSeparator { get; set; } = true;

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
    /// silently change an amount instead — whenever the pointer passed over a focused input.
    /// Enable it where that trade is worth making, such as a compact numeric-only editor.
    /// </summary>
    [Parameter]
    public bool EnableWheelStep { get; set; }

    /// <summary>
    /// Gets or sets the culture the amount is written, typed and pasted in.
    /// </summary>
    /// <remarks>
    /// <para>
    /// When set, the amount uses the culture's separators and the symbol sits where the culture
    /// puts it, while the currency still decides the symbol and the number of decimals: euros in
    /// an <c>en-IE</c> app read "€1,234.50", in <c>nl-NL</c> "€ 1.234,50" and in <c>fr-FR</c>
    /// "1 234,50 €".
    /// </para>
    /// <para>
    /// When null (the default), the amount is written as in the currency's home culture, as
    /// before 4.3: every euro amount as in <c>de-DE</c>. Pass
    /// <see cref="System.Globalization.CultureInfo.CurrentCulture"/> to follow the app's culture.
    /// </para>
    /// </remarks>
    [Parameter]
    public CultureInfo? Culture { get; set; }

    private CurrencyDefinition Currency => currency ??= CurrencyCatalog.GetCurrency(CurrencyCode);

    /// <summary>
    /// Whether the symbol comes before the amount: as the <see cref="Culture"/> writes currency
    /// when one is set, otherwise as the currency's catalogue entry says.
    /// </summary>
    private bool SymbolBefore => Culture is null
        ? Currency.SymbolBefore
        : Culture.NumberFormat.CurrencyPositivePattern is 0 or 2;

    private CultureInfo CultureInfo
    {
        get
        {
            if (Culture is not null)
            {
                return Culture;
            }

            if (cultureInfo == null || cultureInfo.Name != Currency.CultureName)
            {
                try
                {
                    cultureInfo = new CultureInfo(Currency.CultureName);
                }
                catch
                {
                    cultureInfo = CultureInfo.InvariantCulture;
                }
            }
            return cultureInfo;
        }
    }

    protected override void OnParametersSet()
    {
        // Reset currency cache if currency code changed
        if (currency != null && !string.Equals(currency.Code, CurrencyCode, StringComparison.OrdinalIgnoreCase))
        {
            currency = null;
            cultureInfo = null;
        }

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
    /// <remarks>
    /// The separator handed to the JS sanitiser must be the one <see cref="TryParseValue"/> will read
    /// back, which is the <em>currency's</em> — see <see cref="CultureInfo"/>. Using the ambient culture
    /// here made the two disagree whenever they differed, and on Blazor Server the ambient culture is
    /// the server's rather than the user's, so they differed for everyone.
    /// </remarks>
    private object GetJsConfig() => new
    {
        disableDebounce = DisableDebounce,
        debounceMs = DebounceInterval,
        stepKeys = new[] { "ArrowUp", "ArrowDown" },
        allowDecimal = true,
        allowNegative = AllowNegative,
        decimalSeparator = CultureInfo.NumberFormat.NumberDecimalSeparator,
        // A pasted amount is read in the same culture (#666), so "1.234,50" pasted into a euro
        // input is 1234.50, not 1.2345.
        groupSeparator = CultureInfo.NumberFormat.NumberGroupSeparator,
        enableWheelStep = EnableWheelStep
    };

    private void NotifyFieldChanged() => validation.NotifyFieldChanged();

    private string DisplayValue
    {
        get
        {
            if (isEditing)
            {
                return editingValue;
            }

            return FormatCurrency(Value);
        }
    }

    private string FormatCurrency(decimal value)
    {
        var format = UseThousandSeparator ? "N" : "F";
        return value.ToString($"{format}{Currency.DecimalPlaces}", CultureInfo);
    }

    private string ContainerClass => ClassNames.cn(
        "bb:flex bb:items-center bb:rounded-md bb:overflow-hidden bb:shadow-xs",
        Disabled ? "bb:opacity-50" : null
    );

    private string CssClass => ClassNames.cn(
        "bb:flex bb:h-10 bb:w-full bb:border bb:border-input bb:bg-transparent bb:dark:bg-input/30 bb:px-3 bb:py-2 bb:text-base",
        "bb:placeholder:text-muted-foreground",
        "bb:focus-visible:outline-none bb:focus-visible:ring-2 bb:focus-visible:ring-ring",
        "bb:disabled:cursor-not-allowed bb:disabled:opacity-50",
        "bb:aria-[invalid=true]:border-destructive",
        "bb:transition-colors",
        "bb:md:text-sm",
        "bb:text-end bb:tabular-nums",
        ShowSymbol && Currency.SymbolBefore ? "bb:border-s-0" : "bb:rounded-s-md",
        ShowSymbol && !Currency.SymbolBefore ? "bb:border-e-0" : "bb:rounded-e-md",
        Class
    );

    private string SymbolClass => ClassNames.cn(
        "bb:flex bb:h-10 bb:items-center bb:justify-center bb:px-3 bb:border bb:border-input bb:bg-muted bb:text-muted-foreground bb:text-sm",
        Currency.SymbolBefore ? "bb:border-e-0" : "bb:border-s-0",
        Disabled ? "bb:opacity-50" : null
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
            if (clampedValue != Value)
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
            if (clampedValue != Value)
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

        // Show the raw number without group separators for easier editing. Formatted through the
        // currency's culture, not the invariant one: TryParseValue reads this string back through
        // that same culture on blur, so an invariant "999.99" against a de-DE parse would have its
        // dot stripped as a group separator and come back as 99999.
        editingValue = Value.ToString($"F{Currency.DecimalPlaces}", CultureInfo);
        isEditing = true;
        StateHasChanged();
    }

    /// <summary>
    /// Called from JavaScript when a step key is pressed (ArrowUp/Down).
    /// JS has already called preventDefault().
    /// </summary>
    [JSInvokable]
    public async Task JsOnKeyDown(string key)
    {
        if (disposed || Disabled) { return; }

        var step = (decimal)Math.Pow(10, -Currency.DecimalPlaces);

        switch (key)
        {
            case "ArrowUp":
                await SetValue(Value + step);
                break;
            case "ArrowDown":
                await SetValue(Value - step);
                break;
        }

        StateHasChanged();
    }

    private async Task SetValue(decimal value)
    {
        var clampedValue = ClampValue(value);

        if (clampedValue != Value)
        {
            Value = clampedValue;
            editingValue = clampedValue.ToString($"F{Currency.DecimalPlaces}", CultureInfo);
            await ValueChanged.InvokeAsync(clampedValue);
            NotifyFieldChanged();
        }
    }

    private decimal ClampValue(decimal value)
    {
        // Round to currency's decimal places
        value = Math.Round(value, Currency.DecimalPlaces);

        if (!AllowNegative && value < 0)
        {
            value = 0;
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

    private bool TryParseValue(string? input, out decimal result)
    {
        result = 0;

        if (string.IsNullOrWhiteSpace(input))
        {
            return true;
        }

        // Remove currency symbols, thousand separators, and whitespace
        input = input
            .Replace(Currency.Symbol, "")
            .Replace(" ", "")
            .Trim();

        // Handle locale-specific decimal separators
        var decimalSeparator = CultureInfo.NumberFormat.NumberDecimalSeparator;
        var groupSeparator = CultureInfo.NumberFormat.NumberGroupSeparator;

        // Remove thousand separators. A culture that groups with a space may write a no-break
        // or narrow no-break space.
        input = string.IsNullOrWhiteSpace(groupSeparator)
            ? string.Concat(input.Where(c => !char.IsWhiteSpace(c)))
            : input.Replace(groupSeparator, "", StringComparison.Ordinal);

        // Normalize decimal separator to invariant culture
        if (decimalSeparator != ".")
        {
            input = input.Replace(decimalSeparator, ".");
        }

        // Handle negative sign
        if (!AllowNegative && input.StartsWith('-'))
        {
            return false;
        }

        return decimal.TryParse(input, NumberStyles.Number, CultureInfo.InvariantCulture, out result);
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
