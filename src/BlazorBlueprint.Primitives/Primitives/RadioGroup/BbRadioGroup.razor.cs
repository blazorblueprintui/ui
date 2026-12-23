using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace BlazorBlueprint.Primitives.RadioGroup;

/// <summary>
/// A headless radio group primitive that provides behavior and accessibility without styling.
/// </summary>
/// <typeparam name="TValue">The type of the value associated with radio group items.</typeparam>
/// <remarks>
/// <para>
/// The RadioGroup component is a headless primitive that handles all radio group behavior,
/// keyboard navigation (arrow keys), and accessibility features. It provides no default styling.
/// </para>
/// <para>
/// This primitive manages a group of mutually exclusive radio options, where only one option
/// can be selected at a time. It provides context to child RadioGroupItem components
/// via Blazor's CascadingValue mechanism.
/// </para>
/// <para>
/// Included accessibility features:
/// <list type="bullet">
/// <item>Semantic radiogroup role</item>
/// <item>Arrow key navigation (Up/Down, Left/Right)</item>
/// <item>aria-disabled attribute for disabled state</item>
/// <item>aria-label for assistive technology context</item>
/// <item>Automatic focus management during navigation</item>
/// </list>
/// </para>
/// </remarks>
/// <example>
/// Basic headless radio group:
/// <code>
/// &lt;RadioGroup @bind-Value="selectedOption"&gt;
///     &lt;RadioGroupItem Value="@("option1")" /&gt;
///     &lt;RadioGroupItem Value="@("option2")" /&gt;
/// &lt;/RadioGroup&gt;
/// </code>
/// </example>
public partial class BbRadioGroup<TValue> : ComponentBase
{
    private RadioGroupContext<TValue> context = new();

    /// <summary>
    /// Gets or sets the currently selected value.
    /// </summary>
    /// <remarks>
    /// This property supports two-way binding using the @bind-Value directive.
    /// Changes to this property trigger the ValueChanged event callback.
    /// </remarks>
    [Parameter]
    public TValue? Value { get; set; }

    /// <summary>
    /// Gets or sets the callback invoked when the selected value changes.
    /// </summary>
    /// <remarks>
    /// This event callback enables two-way binding with @bind-Value.
    /// It is invoked whenever a radio button is selected.
    /// </remarks>
    [Parameter]
    public EventCallback<TValue> ValueChanged { get; set; }

    /// <summary>
    /// Gets or sets whether the entire radio group is disabled.
    /// </summary>
    /// <remarks>
    /// When disabled, all radio items in the group cannot be selected.
    /// </remarks>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>
    /// Gets or sets whether the radio group is required in a form context.
    /// When true, sets aria-required="true" for screen readers.
    /// </summary>
    [Parameter]
    public bool Required { get; set; }

    /// <summary>
    /// Gets or sets the ARIA label for the radio group.
    /// </summary>
    /// <remarks>
    /// Provides accessible text for screen readers to describe the purpose of the radio group.
    /// </remarks>
    [Parameter]
    public string? AriaLabel { get; set; }

    /// <summary>
    /// Gets or sets the content to be rendered inside the radio group.
    /// </summary>
    /// <remarks>
    /// Should contain RadioGroupItem components.
    /// </remarks>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// Gets or sets default CSS classes to apply to all RadioGroupItem children.
    /// Items merge this with their own class attribute.
    /// </summary>
    [Parameter]
    public string? ItemClass { get; set; }

    /// <summary>
    /// Gets or sets additional attributes to be applied to the container element.
    /// </summary>
    [Parameter(CaptureUnmatchedValues = true)]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    /// <summary>
    /// Selects a value and notifies listeners.
    /// </summary>
    /// <param name="value">The value to select.</param>
    private async Task SelectValueAsync(TValue value)
    {
        if (Disabled)
        {
            return;
        }

        Value = value;
        await ValueChanged.InvokeAsync(value);
    }

    /// <summary>
    /// Checks if the given value is the currently selected value.
    /// </summary>
    /// <param name="value">The value to check.</param>
    /// <returns>True if the value is selected, false otherwise.</returns>
    private bool IsSelected(TValue? value)
    {
        if (Value == null && value == null)
        {
            return true;
        }

        if (Value == null || value == null)
        {
            return false;
        }

        return EqualityComparer<TValue>.Default.Equals(Value, value);
    }

    /// <summary>
    /// Whether the next key-down on the group should have its default action suppressed.
    /// <para>
    /// This was previously hard-coded to <c>true</c>, which suppressed every key — including Tab,
    /// so focus could never leave the radio group by keyboard, and including the Space and Enter
    /// that select an item.
    /// </para>
    /// </summary>
    private bool shouldPreventDefault;

    /// <summary>The writing direction, when a BbDirectionProvider supplies one.</summary>
    [CascadingParameter]
    private DirectionContext? Direction { get; set; }

    private bool IsRtl => DirectionContext.Resolve(Direction);

    /// <summary>
    /// Handles keyboard navigation for the radio group.
    /// </summary>
    /// <param name="args">The keyboard event arguments.</param>
    /// <remarks>
    /// Keyboard interaction support:
    /// - Arrow Down: Navigate to next radio item; Arrow Up: previous
    /// - Arrow Right/Left: Navigate along the reading direction, so they swap in a
    ///   right-to-left layout
    /// - Automatically selects the navigated item and focuses it
    /// - Prevents default browser scroll behavior for arrow keys only
    /// </remarks>
    private async Task HandleKeyDown(KeyboardEventArgs args)
    {
        if (Disabled)
        {
            return;
        }

        var enabledItems = GetEnabledItems();
        if (enabledItems.Count == 0)
        {
            return;
        }

        switch (args.Key)
        {
            case "ArrowDown":
                shouldPreventDefault = true;
                await NavigateNext(enabledItems);
                break;

            // The horizontal arrows follow the reading direction; Up and Down never flip.
            case "ArrowRight":
                shouldPreventDefault = true;
                await (IsRtl ? NavigatePrevious(enabledItems) : NavigateNext(enabledItems));
                break;

            case "ArrowLeft":
                shouldPreventDefault = true;
                await (IsRtl ? NavigateNext(enabledItems) : NavigatePrevious(enabledItems));
                break;

            case "ArrowUp":
                shouldPreventDefault = true;
                await NavigatePrevious(enabledItems);
                break;

            default:
                shouldPreventDefault = false;
                break;
        }
    }

    /// <summary>
    /// Releases the suppression as soon as the arrow key is let go.
    /// </summary>
    /// <remarks>
    /// Blazor evaluates <c>@onkeydown:preventDefault</c> when the element renders, not when the
    /// event fires, so the flag always describes the previous keystroke. Left set, the Tab that
    /// follows an arrow key is swallowed and the user cannot leave the group; cleared on key-up,
    /// the flag is only ever true while an arrow key is actually held, which is exactly when the
    /// page would otherwise scroll.
    /// </remarks>
    private void HandleKeyUp() => shouldPreventDefault = false;

    /// <summary>
    /// Gets the list of enabled items.
    /// </summary>
    private List<BbRadioGroupItem<TValue>> GetEnabledItems() =>
        context.Items.Where(i => !i.Disabled).ToList();

    /// <summary>
    /// The item the arrow keys move from: the checked one, or the tab stop, which holds focus
    /// while nothing is checked.
    /// </summary>
    private int GetCurrentIndex(List<BbRadioGroupItem<TValue>> enabledItems)
    {
        var index = enabledItems.FindIndex(i => IsSelected(i.Value));
        return index >= 0 || context.FallbackTabStop is null
            ? index
            : enabledItems.IndexOf(context.FallbackTabStop);
    }

    /// <summary>
    /// Keeps the group reachable with Tab when no enabled item is checked.
    /// </summary>
    private void UpdateTabStop()
    {
        var enabledItems = GetEnabledItems();
        var fallback = enabledItems.Exists(i => IsSelected(i.Value)) ? null : enabledItems.FirstOrDefault();
        if (!ReferenceEquals(fallback, context.FallbackTabStop))
        {
            context.FallbackTabStop = fallback;
            StateHasChanged();
        }
    }

    /// <inheritdoc />
    protected override void OnAfterRender(bool firstRender) => UpdateTabStop();

    /// <summary>
    /// Navigates to the next radio item.
    /// </summary>
    private async Task NavigateNext(List<BbRadioGroupItem<TValue>> enabledItems)
    {
        if (enabledItems.Count == 0)
        {
            return;
        }

        var currentIndex = GetCurrentIndex(enabledItems);
        var nextIndex = (currentIndex + 1) % enabledItems.Count;

        var nextItem = enabledItems[nextIndex];
        if (nextItem.Value != null)
        {
            await SelectValueAsync(nextItem.Value);
            await nextItem.FocusAsync();
        }
    }

    /// <summary>
    /// Navigates to the previous radio item.
    /// </summary>
    private async Task NavigatePrevious(List<BbRadioGroupItem<TValue>> enabledItems)
    {
        if (enabledItems.Count == 0)
        {
            return;
        }

        var currentIndex = GetCurrentIndex(enabledItems);
        var prevIndex = currentIndex <= 0 ? enabledItems.Count - 1 : currentIndex - 1;

        var prevItem = enabledItems[prevIndex];
        if (prevItem.Value != null)
        {
            await SelectValueAsync(prevItem.Value);
            await prevItem.FocusAsync();
        }
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        base.OnParametersSet();

        // Update context with current state
        context.Value = Value;
        context.Disabled = Disabled;
        context.SelectValue = SelectValueAsync;
        context.ItemClass = ItemClass;
        context.UpdateTabStop = UpdateTabStop;
    }
}
