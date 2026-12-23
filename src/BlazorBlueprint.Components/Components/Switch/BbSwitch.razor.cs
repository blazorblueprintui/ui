using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using System.Linq.Expressions;

namespace BlazorBlueprint.Components;

/// <summary>
/// Size variants for the Switch component.
/// </summary>
public enum SwitchSize
{
    /// <summary>
    /// Small size switch (h-5 w-9, thumb h-4 w-4).
    /// </summary>
    Small,

    /// <summary>
    /// Medium size switch (default) (h-6 w-11, thumb h-5 w-5).
    /// </summary>
    Medium,

    /// <summary>
    /// Large size switch (h-7 w-14, thumb h-6 w-6).
    /// </summary>
    Large
}

/// <summary>
/// A switch component that follows the shadcn/ui design system.
/// </summary>
/// <remarks>
/// <para>
/// The Switch component provides a customizable toggle control that supports
/// two-way data binding, form validation, and disabled states. It includes ARIA attributes
/// and keyboard support, and integrates with Blazor's event and form systems.
/// </para>
/// <para>
/// Features:
/// - Two-way binding support with @bind-Checked
/// - Form validation integration (EditContext)
/// - Multiple size variants (Small, Medium, Large)
/// - Disabled state support
/// - Keyboard support (Space/Enter to toggle)
/// - Includes ARIA attributes
/// - Dark mode compatible via CSS variables
/// </para>
/// </remarks>
/// <example>
/// <code>
/// &lt;Switch @bind-Checked="isEnabled" Size="SwitchSize.Medium"&gt;
/// &lt;/Switch&gt;
/// </code>
/// </example>
public partial class BbSwitch : ComponentBase
{
    private FieldIdentifier _fieldIdentifier;
    private EditContext? _editContext;

    /// <summary>
    /// Gets or sets the cascaded EditContext from a parent EditForm.
    /// </summary>
    [CascadingParameter]
    private EditContext? CascadedEditContext { get; set; }

    /// <summary>
    /// Gets or sets whether the switch is checked (on).
    /// </summary>
    /// <remarks>
    /// This property supports two-way binding using the @bind-Checked directive.
    /// Changes to this property trigger the CheckedChanged event callback.
    /// </remarks>
    [Parameter]
    public bool Checked { get; set; }

    /// <summary>
    /// Gets or sets the callback invoked when the checked state changes.
    /// </summary>
    /// <remarks>
    /// This event callback enables two-way binding with @bind-Checked.
    /// It is invoked whenever the user toggles the switch state.
    /// </remarks>
    [Parameter]
    public EventCallback<bool> CheckedChanged { get; set; }

    /// <summary>
    /// Gets or sets whether the switch is disabled.
    /// </summary>
    /// <remarks>
    /// When disabled:
    /// - Switch cannot be clicked or focused
    /// - Opacity is reduced
    /// - Pointer events are disabled
    /// - aria-disabled attribute is set to true
    /// </remarks>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>
    /// Gets or sets the size variant of the switch.
    /// </summary>
    /// <remarks>
    /// Available sizes:
    /// - Small: Compact switch for dense layouts
    /// - Medium: Default size (recommended)
    /// - Large: Prominent switch for primary actions
    /// </remarks>
    [Parameter]
    public SwitchSize Size { get; set; } = SwitchSize.Medium;

    /// <summary>
    /// Gets or sets additional CSS classes to apply to the switch.
    /// </summary>
    /// <remarks>
    /// Custom classes are appended after the component's base classes,
    /// allowing for style overrides and extensions.
    /// </remarks>
    [Parameter]
    public string? Class { get; set; }

    /// <summary>
    /// Gets or sets additional HTML attributes to apply to the root element.
    /// </summary>
    [Parameter(CaptureUnmatchedValues = true)]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    /// <summary>
    /// Gets or sets additional CSS classes to apply to the switch thumb.
    /// </summary>
    [Parameter]
    public string? ThumbClass { get; set; }

    /// <summary>
    /// Gets or sets additional CSS classes applied to the thumb when checked.
    /// </summary>
    [Parameter]
    public string? ThumbCheckedClass { get; set; }

    /// <summary>
    /// Gets or sets additional CSS classes applied to the thumb when unchecked.
    /// </summary>
    [Parameter]
    public string? ThumbUncheckedClass { get; set; }

    /// <summary>
    /// Gets or sets custom content to render inside the switch thumb.
    /// The context parameter is a bool indicating the checked state.
    /// </summary>
    [Parameter]
    public RenderFragment<bool>? ThumbContent { get; set; }

    /// <summary>
    /// Gets or sets the ARIA label for the switch.
    /// </summary>
    /// <remarks>
    /// Provides accessible text for screen readers when the switch
    /// doesn't have associated label text.
    /// </remarks>
    [Parameter]
    public string? AriaLabel { get; set; }

    /// <summary>
    /// Gets or sets the ID attribute for the switch element.
    /// </summary>
    /// <remarks>
    /// Used for associating the switch with label elements via htmlFor attribute.
    /// </remarks>
    [Parameter]
    public string? Id { get; set; }

    /// <summary>
    /// Gets or sets the IDs of elements that describe the switch, for accessibility.
    /// </summary>
    [Parameter]
    public string? AriaDescribedBy { get; set; }

    /// <summary>
    /// Gets or sets an expression that identifies the bound value.
    /// </summary>
    /// <remarks>
    /// Used for form validation integration. When provided, the switch
    /// registers with the EditContext and participates in form validation.
    /// </remarks>
    [Parameter]
    public Expression<Func<bool>>? CheckedExpression { get; set; }

    /// <summary>
    /// Gets whether the switch is in an invalid state (for validation).
    /// </summary>
    private bool IsInvalid
    {
        get
        {
            if (_editContext != null && CheckedExpression != null && _fieldIdentifier.FieldName != null)
            {
                return _editContext.GetValidationMessages(_fieldIdentifier).Any();
            }
            return false;
        }
    }

    /// <summary>
    /// Gets the computed CSS classes for the switch track element.
    /// </summary>
    /// <remarks>
    /// Combines:
    /// - Base switch track styles (rounded, transitions)
    /// - Size-specific dimensions
    /// - State-specific classes (checked, disabled)
    /// - Focus ring for keyboard navigation
    /// - Custom classes from the Class parameter
    /// Uses the cn() utility for intelligent class merging and Tailwind conflict resolution.
    /// </remarks>
    private string CssClass => ClassNames.cn(
        // Base switch styles (from shadcn/ui)
        "bb:peer bb:inline-flex bb:shrink-0 bb:cursor-pointer bb:items-center bb:rounded-full bb:border-2 bb:border-transparent",
        "bb:transition-colors bb:focus-visible:outline-none bb:focus-visible:ring-2",
        "bb:focus-visible:ring-ring bb:focus-visible:ring-offset-2 bb:focus-visible:ring-offset-background",
        "bb:disabled:cursor-not-allowed bb:disabled:opacity-50",
        // Size variants
        Size switch
        {
            SwitchSize.Small => "bb:h-5 bb:w-9",
            SwitchSize.Medium => "bb:h-6 bb:w-11",
            SwitchSize.Large => "bb:h-7 bb:w-14",
            _ => "bb:h-6 bb:w-11"
        },
        // Checked state styling
        Checked ? "bb:bg-primary bb:forced-colors:bg-[Highlight]!" : "bb:bg-input",
        // Custom classes (if provided)
        Class
    );

    /// <summary>
    /// Gets the computed CSS classes for the switch thumb element.
    /// </summary>
    /// <remarks>
    /// Combines:
    /// - Base thumb styles (rounded circle, background)
    /// - Size-specific dimensions
    /// - Translation based on checked state
    /// - Smooth transitions
    /// Uses the cn() utility for intelligent class merging and Tailwind conflict resolution.
    /// </remarks>
    private string ThumbCssClass
    {
        get
        {
            // Size variants and translations. A transform has no logical form, so the checked
            // offset is negated under dir="rtl" — otherwise the thumb travels away from the
            // trailing edge and lands outside the track.
            var (thumbSize, translateX) = Size switch
            {
                SwitchSize.Small => ("bb:h-4 bb:w-4", Checked ? "bb:translate-x-4 bb:rtl:-translate-x-4" : "bb:translate-x-0"),
                SwitchSize.Medium => ("bb:h-5 bb:w-5", Checked ? "bb:translate-x-5 bb:rtl:-translate-x-5" : "bb:translate-x-0"),
                SwitchSize.Large => ("bb:h-6 bb:w-6", Checked ? "bb:translate-x-7 bb:rtl:-translate-x-7" : "bb:translate-x-0"),
                _ => ("bb:h-5 bb:w-5", Checked ? "bb:translate-x-5 bb:rtl:-translate-x-5" : "bb:translate-x-0")
            };

            return ClassNames.cn(
                // Base thumb styles
                "bb:pointer-events-none bb:block bb:rounded-full bb:bg-background bb:shadow-lg bb:ring-0 bb:transition-transform",
                Checked ? "bb:forced-colors:bg-[HighlightText]!" : "bb:forced-colors:bg-[CanvasText]!",
                // Size and translation
                thumbSize,
                translateX,
                // Flex centering when ThumbContent is provided
                ThumbContent is not null ? "bb:flex bb:items-center bb:justify-center" : null,
                // Custom classes (if provided)
                ThumbClass,
                // State-dependent classes
                Checked ? ThumbCheckedClass : ThumbUncheckedClass
            );
        }
    }

    /// <summary>
    /// Handles the checked state change from the primitive and wraps form validation.
    /// </summary>
    private async Task HandleCheckedChanged(bool value)
    {
        Checked = value;
        await CheckedChanged.InvokeAsync(Checked);

        // Notify EditContext of field change for validation
        if (_editContext != null && CheckedExpression != null && _fieldIdentifier.FieldName != null)
        {
            _editContext.NotifyFieldChanged(_fieldIdentifier);
        }
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        base.OnParametersSet();

        // Initialize EditContext integration if available
        if (CascadedEditContext != null && CheckedExpression != null)
        {
            _editContext = CascadedEditContext;
            _fieldIdentifier = FieldIdentifier.Create(CheckedExpression);
        }
    }
}
