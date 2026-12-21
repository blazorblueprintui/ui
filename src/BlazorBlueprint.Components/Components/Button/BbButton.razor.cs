using BlazorBlueprint.Primitives.Utilities;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace BlazorBlueprint.Components;

/// <summary>
/// A button component that follows the shadcn/ui design system.
/// </summary>
/// <remarks>
/// <para>
/// The Button component provides a customizable button that supports
/// multiple visual variants, sizes, and states. It includes ARIA attributes
/// and keyboard support, and integrates with Blazor's event system.
/// </para>
/// <para>
/// Features:
/// - 6 visual variants (Default, Destructive, Outline, Secondary, Ghost, Link)
/// - 4 size options (Small, Default, Large, Icon)
/// - Disabled state support
/// - Keyboard support (Tab, Enter, Space)
/// - Includes ARIA attributes
/// - RTL (Right-to-Left) support
/// - Dark mode compatible via CSS variables
/// </para>
/// </remarks>
/// <example>
/// <code>
/// &lt;Button Variant="ButtonVariant.Default" Size="ButtonSize.Default" OnClick="HandleClick"&gt;
///     Click me
/// &lt;/Button&gt;
/// </code>
/// </example>
public partial class BbButton : ComponentBase
{
    /// <summary>
    /// Gets or sets the visual style variant of the button.
    /// </summary>
    /// <remarks>
    /// Controls the color scheme and visual appearance using CSS custom properties.
    /// Default value is <see cref="ButtonVariant.Default"/>.
    /// </remarks>
    [Parameter]
    public ButtonVariant Variant { get; set; } = ButtonVariant.Default;

    /// <summary>
    /// Gets or sets the size of the button.
    /// </summary>
    /// <remarks>
    /// Controls padding, font size, and overall dimensions.
    /// Default value is <see cref="ButtonSize.Default"/>.
    /// All sizes maintain minimum touch target sizes (44x44px) for accessibility.
    /// </remarks>
    [Parameter]
    public ButtonSize Size { get; set; } = ButtonSize.Default;

    /// <summary>
    /// Gets or sets the HTML button type attribute.
    /// </summary>
    /// <remarks>
    /// Controls form submission behavior when button is inside a form.
    /// Default value is <see cref="ButtonType.Button"/> to prevent accidental form submissions.
    /// </remarks>
    [Parameter]
    public ButtonType Type { get; set; } = ButtonType.Button;

    /// <summary>
    /// Gets or sets whether the button is disabled.
    /// </summary>
    /// <remarks>
    /// When disabled:
    /// - Button cannot be clicked or focused
    /// - Opacity is reduced (via disabled:opacity-50 Tailwind class)
    /// - Cursor changes to not-allowed (via disabled:cursor-not-allowed)
    /// - aria-disabled attribute is set to true
    /// </remarks>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>
    /// Gets or sets additional CSS classes to apply to the button.
    /// </summary>
    /// <remarks>
    /// Custom classes are appended after the component's base classes,
    /// allowing for style overrides and extensions.
    /// </remarks>
    [Parameter]
    public string? Class { get; set; }

    /// <summary>
    /// Gets or sets the callback invoked when the button is clicked.
    /// </summary>
    /// <remarks>
    /// The event handler receives a <see cref="MouseEventArgs"/> parameter with click details.
    /// If the button is disabled, this callback will not be invoked.
    /// </remarks>
    [Parameter]
    public EventCallback<MouseEventArgs> OnClick { get; set; }

    /// <summary>
    /// Gets or sets the content to be rendered inside the button.
    /// </summary>
    /// <remarks>
    /// Can contain text, icons, or any other Blazor markup.
    /// For icon-only buttons, use <see cref="ButtonSize.Icon"/> and provide an aria-label.
    /// </remarks>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// Gets or sets the ARIA label for the button.
    /// </summary>
    /// <remarks>
    /// Required for icon-only buttons to provide accessible text for screen readers.
    /// Optional for buttons with text content.
    /// </remarks>
    [Parameter]
    public string? AriaLabel { get; set; }

    /// <summary>
    /// Gets or sets the icon to display in the button.
    /// </summary>
    /// <remarks>
    /// Can be any RenderFragment (SVG, icon font, image).
    /// Position is controlled by <see cref="IconPosition"/>.
    /// Automatically adds RTL-aware spacing between icon and text.
    /// </remarks>
    [Parameter]
    public RenderFragment? Icon { get; set; }

    /// <summary>
    /// Gets or sets the position of the icon relative to the button text.
    /// </summary>
    /// <remarks>
    /// Default value is <see cref="IconPosition.Start"/> (before text in LTR).
    /// Automatically adapts to RTL layouts using Tailwind directional utilities.
    /// </remarks>
    [Parameter]
    public IconPosition IconPosition { get; set; } = IconPosition.Start;

    /// <summary>
    /// Gets or sets whether the button is in a loading state.
    /// </summary>
    /// <remarks>
    /// When true, the button is disabled, a spinner is shown (or <see cref="LoadingTemplate"/> if provided),
    /// and <see cref="LoadingText"/> replaces the button text if specified.
    /// </remarks>
    [Parameter]
    public bool Loading { get; set; }

    /// <summary>
    /// Gets or sets the text to display while the button is loading.
    /// </summary>
    /// <remarks>
    /// When set and <see cref="Loading"/> is true, this text replaces <see cref="ChildContent"/>.
    /// </remarks>
    [Parameter]
    public string? LoadingText { get; set; }

    /// <summary>
    /// Gets or sets a custom loading indicator template.
    /// </summary>
    /// <remarks>
    /// When set and <see cref="Loading"/> is true, this template is rendered instead of the default spinner.
    /// </remarks>
    [Parameter]
    public RenderFragment? LoadingTemplate { get; set; }

    /// <summary>
    /// Gets or sets the URL to navigate to. When set, the component renders as an &lt;a&gt; element instead of &lt;button&gt;.
    /// </summary>
    [Parameter]
    public string? Href { get; set; }

    /// <summary>
    /// Gets or sets the anchor target attribute (e.g., "_blank"). Only applies when <see cref="Href"/> is set.
    /// </summary>
    [Parameter]
    public string? Target { get; set; }

    /// <summary>
    /// Gets or sets additional HTML attributes to apply to the button element.
    /// </summary>
    /// <remarks>
    /// Captures any unmatched attributes and passes them through to the underlying button element.
    /// Useful for attributes like title, data-*, etc.
    /// </remarks>
    [Parameter(CaptureUnmatchedValues = true)]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    /// <summary>
    /// Gets the trigger context from a parent trigger component when using AsChild pattern.
    /// </summary>
    /// <remarks>
    /// When a Button is used as a child of a trigger component with AsChild=true,
    /// it automatically receives this context to handle trigger behavior (click to toggle,
    /// aria attributes, etc.).
    /// </remarks>
    [CascadingParameter(Name = "TriggerContext")]
    public TriggerContext? TriggerContext { get; set; }

    /// <summary>
    /// Reference to the button element for positioning support when used with AsChild.
    /// </summary>
    private ElementReference _buttonRef;

    /// <summary>
    /// The rendered button, for a component that builds its trigger from one.
    /// </summary>
    internal ElementReference Element => _buttonRef;

    /// <summary>
    /// Gets whether the button is effectively disabled (explicitly disabled or loading).
    /// </summary>
    private bool IsDisabled => Disabled || Loading;

    /// <summary>
    /// Gets whether the component should render as an anchor element.
    /// </summary>
    private bool HasHref => !string.IsNullOrEmpty(Href);

    /// <summary>
    /// Gets the rel attribute value. Returns "noopener noreferrer" when Target is "_blank" for security.
    /// </summary>
    private string? Rel => Target == "_blank" ? "noopener noreferrer" : null;

    /// <summary>
    /// Gets the computed CSS classes for the button element.
    /// </summary>
    /// <remarks>
    /// Combines:
    /// - Base button styles (positioning, transitions, focus states)
    /// - Variant-specific classes (colors, backgrounds, borders)
    /// - Size-specific classes (padding, font size, height)
    /// - Custom classes from the Class parameter
    /// Uses the cn() utility for intelligent class merging and Tailwind conflict resolution.
    /// </remarks>
    private string CssClass => ClassNames.cn(
        // Base button styles (from shadcn/ui)
        "bb:inline-flex bb:items-center bb:justify-center bb:gap-2 bb:rounded-md bb:text-sm bb:font-medium",
        "bb:transition-colors bb:focus-visible:outline-none bb:focus-visible:ring-2",
        "bb:focus-visible:ring-ring bb:focus-visible:ring-offset-2",
        "bb:cursor-pointer bb:disabled:opacity-50 bb:disabled:cursor-not-allowed",
        // Variant-specific styles
        Variant switch
        {
            ButtonVariant.Default => "bb:bg-primary bb:text-primary-foreground bb:hover:bg-primary/90",
            ButtonVariant.Destructive => "bb:bg-destructive bb:text-destructive-foreground bb:hover:bg-destructive/90",
            // shadcn's outline fill. bg-background/100 draws the same colour as bg-background, but
            // PdfViewer's stylesheet, which loads later, repeats .bb:bg-background, and that copy would
            // override dark:bg-input/30. It is still a plain background colour, so cn drops it when Class
            // sets its own (e.g. bb:bg-primary).
            ButtonVariant.Outline => "bb:border bb:border-input bb:bg-background/100 bb:shadow-xs bb:hover:bg-accent bb:hover:text-accent-foreground bb:dark:bg-input/30 bb:dark:border-input bb:dark:hover:bg-input/50",
            ButtonVariant.Secondary => "bb:bg-secondary bb:text-secondary-foreground bb:hover:bg-secondary/80",
            ButtonVariant.Ghost => "bb:hover:bg-accent bb:hover:text-accent-foreground",
            ButtonVariant.Link => "bb:text-primary bb:underline-offset-4 bb:hover:underline",
            _ => "bb:bg-primary bb:text-primary-foreground bb:hover:bg-primary/90"
        },
        // Size-specific styles
        Size switch
        {
            ButtonSize.Small => "bb:h-9 bb:rounded-md bb:px-3 bb:text-xs",
            ButtonSize.Default => "bb:h-10 bb:px-4 bb:py-2",
            ButtonSize.Large => "bb:h-11 bb:rounded-md bb:px-8",
            ButtonSize.Icon => "bb:h-10 bb:w-10",
            ButtonSize.IconSmall => "bb:h-9 bb:w-9",
            ButtonSize.IconLarge => "bb:h-11 bb:w-11",
            _ => "bb:h-10 bb:px-4 bb:py-2"
        },
        // Disabled anchor styles (`:disabled` pseudo-class doesn't work on `<a>` elements)
        HasHref && IsDisabled ? "bb:pointer-events-none bb:cursor-not-allowed bb:opacity-50" : null,
        // AsChild trigger guard: while the overlay is open, ignore pointer events so a
        // single click can't close it via click-outside and re-open it via this button
        TriggerContext is { IsOpen: true, SuppressPointerEventsWhenOpen: true } ? "bb:pointer-events-none" : null,
        // Custom classes (if provided)
        Class
    );

    /// <summary>
    /// Gets the HTML button type attribute value.
    /// </summary>
    private string HtmlType => Type switch
    {
        ButtonType.Submit => "submit",
        ButtonType.Reset => "reset",
        ButtonType.Button => "button",
        _ => "button"
    };

    /// <summary>
    /// Handles the button click event.
    /// </summary>
    /// <param name="args">The mouse event arguments.</param>
    /// <remarks>
    /// This method is invoked when the button is clicked and not disabled.
    /// If a TriggerContext is present (from AsChild pattern), it invokes Toggle or Close.
    /// It also triggers the OnClick callback if one is registered.
    /// </remarks>
    private async Task HandleClick(MouseEventArgs args)
    {
        if (IsDisabled)
        {
            return;
        }

        // Handle trigger context behavior (from AsChild pattern)
        if (TriggerContext != null)
        {
            // For close buttons (no Toggle, only Close)
            if (TriggerContext.Toggle == null && TriggerContext.Close != null)
            {
                TriggerContext.Close?.Invoke();
            }
            // For trigger buttons (have Toggle)
            else
            {
                TriggerContext.Toggle?.Invoke();
            }
        }

        // Invoke the OnClick callback
        if (OnClick.HasDelegate)
        {
            await OnClick.InvokeAsync(args);
        }
    }

    /// <summary>
    /// Handles keyboard events for trigger context (dropdown menu arrow keys, etc.).
    /// </summary>
    private async Task HandleKeyDown(KeyboardEventArgs args)
    {
        if (IsDisabled)
        {
            return;
        }

        if (TriggerContext?.OnKeyDown != null)
        {
            await TriggerContext.OnKeyDown.Invoke(args);
        }
    }

    /// <summary>
    /// Handles mouse enter events for hover-triggered components (Tooltip, HoverCard).
    /// </summary>
    private void HandleMouseEnter() =>
        TriggerContext?.OnMouseEnter?.Invoke();

    /// <summary>
    /// Handles mouse leave events for hover-triggered components.
    /// </summary>
    private void HandleMouseLeave() =>
        TriggerContext?.OnMouseLeave?.Invoke();

    /// <summary>
    /// Handles focus events for focus-triggered components.
    /// </summary>
    private void HandleFocus() =>
        TriggerContext?.OnFocus?.Invoke();

    /// <summary>
    /// Handles blur events for focus-triggered components.
    /// </summary>
    private void HandleBlur() =>
        TriggerContext?.OnBlur?.Invoke();

    /// <summary>
    /// Tracks the previous TriggerContext to detect when it changes.
    /// </summary>
    private TriggerContext? _previousTriggerContext;

    /// <summary>
    /// Registers the button element reference with the trigger context for positioning.
    /// Re-registers when TriggerContext changes (e.g. parent re-renders inside Dialog/Sheet).
    /// </summary>
    protected override void OnAfterRender(bool firstRender)
    {
        if (TriggerContext?.SetTriggerElement != null &&
            (firstRender || TriggerContext != _previousTriggerContext))
        {
            TriggerContext.SetTriggerElement.Invoke(_buttonRef);
            _previousTriggerContext = TriggerContext;
        }
    }
}
