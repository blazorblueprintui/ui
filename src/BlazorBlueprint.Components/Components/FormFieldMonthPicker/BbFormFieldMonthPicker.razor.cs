using System.Linq.Expressions;
using Microsoft.AspNetCore.Components;

namespace BlazorBlueprint.Components;

/// <summary>
/// A form field wrapper for <see cref="BbMonthPicker"/> that provides
/// automatic label, helper text, and error message display.
/// </summary>
/// <remarks>
/// For full control over layout and error display, use <see cref="BbMonthPicker"/> directly
/// with the <see cref="BbField"/> component system.
/// </remarks>
/// <example>
/// <code>
/// &lt;BbFormFieldMonthPicker @bind-Value="period"
///                         Label="Pay period"
///                         HelperText="The month to run payroll for" /&gt;
/// </code>
/// </example>
public partial class BbFormFieldMonthPicker : FormFieldBase
{
    /// <summary>
    /// Gets or sets the picked month, always as its first day.
    /// </summary>
    [Parameter]
    public DateOnly? Value { get; set; }

    /// <summary>
    /// Gets or sets the callback invoked when the picked month changes.
    /// </summary>
    [Parameter]
    public EventCallback<DateOnly?> ValueChanged { get; set; }

    /// <summary>
    /// Gets or sets an expression that identifies the bound value for EditForm integration.
    /// Automatically provided by <c>@bind-Value</c>.
    /// </summary>
    [Parameter]
    public Expression<Func<DateOnly?>>? ValueExpression { get; set; }

    /// <summary>
    /// Gets or sets the format the month is shown in. See <see cref="BbMonthPicker.DisplayFormat"/>.
    /// </summary>
    [Parameter]
    public string DisplayFormat { get; set; } = MonthText.DefaultFormat;

    /// <summary>
    /// Gets or sets the placeholder text when no month is picked.
    /// </summary>
    [Parameter]
    public string? Placeholder { get; set; }

    /// <summary>
    /// Gets or sets the first month that can be picked. The day is ignored.
    /// </summary>
    [Parameter]
    public DateOnly? MinMonth { get; set; }

    /// <summary>
    /// Gets or sets the last month that can be picked. The day is ignored.
    /// </summary>
    [Parameter]
    public DateOnly? MaxMonth { get; set; }

    /// <summary>
    /// Gets or sets a function to determine if a month is disabled.
    /// </summary>
    [Parameter]
    public Func<DateOnly, bool>? DisabledMonths { get; set; }

    /// <summary>
    /// Gets or sets whether the value may be emptied. See <see cref="BbMonthPicker.Clearable"/>.
    /// </summary>
    [Parameter]
    public bool Clearable { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to show the button that picks the current month.
    /// </summary>
    [Parameter]
    public bool ShowThisMonth { get; set; } = true;

    /// <summary>
    /// Gets or sets the current date. When null, the system date is used.
    /// </summary>
    [Parameter]
    public DateOnly? Today { get; set; }

    /// <summary>
    /// When true, the month can be typed. See <see cref="BbMonthPicker.Editable"/>.
    /// </summary>
    [Parameter]
    public bool Editable { get; set; }

    /// <summary>
    /// The formats accepted when typing; <c>yyyy-MM</c> is always accepted. See <see cref="BbMonthPicker.InputFormats"/>.
    /// </summary>
    [Parameter]
    public string[]? InputFormats { get; set; }

    /// <summary>
    /// Gets or sets whether the month picker is disabled.
    /// </summary>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>
    /// Gets or sets whether the month picker is required.
    /// </summary>
    [Parameter]
    public bool Required { get; set; }

    /// <summary>
    /// Gets or sets additional CSS classes applied to the inner month picker trigger.
    /// </summary>
    [Parameter]
    public string? InputClass { get; set; }

    /// <inheritdoc />
    protected override LambdaExpression? GetFieldExpression() => ValueExpression;

    // The inner picker tells the EditContext, as it has the same ValueExpression.
    private async Task HandleValueChanged(DateOnly? value)
    {
        Value = value;
        await ValueChanged.InvokeAsync(value);
    }
}
