using Microsoft.AspNetCore.Components;

namespace BlazorBlueprint.Components;

/// <summary>
/// A styled content component that displays collapsible content controlled by a CollapsibleTrigger.
/// </summary>
/// <remarks>
/// <para>
/// The CollapsibleContent component is a styled wrapper around the primitive CollapsibleContent
/// that applies shadcn/ui styling while maintaining all the behavior and accessibility.
/// </para>
/// <para>
/// This component must be used as a child of a <see cref="BbCollapsible"/> component.
/// </para>
/// <para>
/// Included accessibility features:
/// <list type="bullet">
/// <item>Semantic region role</item>
/// <item>aria-hidden attribute for content visibility</item>
/// <item>Conditional rendering (not just hidden with CSS)</item>
/// <item>Smooth animations via CSS transitions (when styled)</item>
/// </list>
/// </para>
/// </remarks>
/// <example>
/// Basic collapsible content:
/// <code>
/// &lt;Collapsible&gt;
///     &lt;CollapsibleTrigger&gt;
///         &lt;Button&gt;Show Content&lt;/Button&gt;
///     &lt;/CollapsibleTrigger&gt;
///     &lt;CollapsibleContent&gt;
///         &lt;p&gt;This content can be expanded or collapsed.&lt;/p&gt;
///     &lt;/CollapsibleContent&gt;
/// &lt;/Collapsible&gt;
/// </code>
///
/// Styled content with padding:
/// <code>
/// &lt;CollapsibleContent Class="p-4 border-t"&gt;
///     &lt;div class="space-y-2"&gt;
///         &lt;p&gt;Paragraph 1&lt;/p&gt;
///         &lt;p&gt;Paragraph 2&lt;/p&gt;
///     &lt;/div&gt;
/// &lt;/CollapsibleContent&gt;
/// </code>
///
/// Animated content with transitions:
/// <code>
/// &lt;CollapsibleContent Class="transition-all duration-300 ease-in-out overflow-hidden"&gt;
///     &lt;div class="p-4"&gt;
///         &lt;p&gt;Content with smooth slide animation&lt;/p&gt;
///     &lt;/div&gt;
/// &lt;/CollapsibleContent&gt;
/// </code>
/// </example>
public partial class BbCollapsibleContent : ComponentBase
{
    /// <summary>
    /// Whether to force mount the content even when closed.
    /// When true (default), enables smooth CSS animations.
    /// When false, content unmounts when closed (no animation, lower memory).
    /// </summary>
    [Parameter]
    public bool ForceMount { get; set; } = true;

    /// <summary>
    /// Gets or sets additional CSS classes to apply to the content container element.
    /// </summary>
    /// <value>
    /// A string containing one or more CSS class names, or <c>null</c>.
    /// </value>
    /// <remarks>
    /// Use this parameter to style the content area and add animations.
    /// Common Tailwind utilities include:
    /// <list type="bullet">
    /// <item>Padding: <c>p-4</c>, <c>px-6 py-4</c></item>
    /// <item>Borders: <c>border-t</c>, <c>border-x</c></item>
    /// <item>Background: <c>bg-muted</c>, <c>bg-card</c></item>
    /// <item>Transitions: <c>transition-all duration-300</c></item>
    /// <item>Animation: <c>animate-in slide-in-from-top</c></item>
    /// <item>Overflow: <c>overflow-hidden</c> (for smooth height transitions)</item>
    /// </list>
    /// </remarks>
    [Parameter]
    public string? Class { get; set; }

    /// <summary>
    /// Gets or sets additional HTML attributes to apply to the root element.
    /// </summary>
    [Parameter(CaptureUnmatchedValues = true)]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    /// <summary>
    /// Gets or sets the content to be rendered when the collapsible is expanded.
    /// </summary>
    /// <value>
    /// A <see cref="RenderFragment"/> containing the collapsible content, or <c>null</c>.
    /// </value>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// Gets the CSS classes for the grid container (for animation).
    /// </summary>
    /// <remarks>
    /// These classes are applied to the outer container to enable smooth height transitions.
    /// User's custom classes are applied to an inner wrapper to avoid padding affecting the grid collapse.
    /// </remarks>
    private string? CssClass => ClassNames.cn(Class);

    private static string GridCssClass =>
        "bb:grid bb:grid-rows-[0fr] bb:transition-[grid-template-rows] bb:duration-200 bb:ease-out bb:data-[state=open]:grid-rows-[1fr] " +
        // Zero height alone leaves the closed content focusable and readable. Only the closed state is
        // set, since visibility: visible on an open panel would show it through a closed parent.
        // Visibility is animated only while closing, so content can take focus as soon as it opens.
        "bb:data-[state=closed]:invisible bb:data-[state=closed]:transition-[grid-template-rows,visibility]";
}
