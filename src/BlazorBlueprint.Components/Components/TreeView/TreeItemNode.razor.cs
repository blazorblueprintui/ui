using BlazorBlueprint.Primitives.TreeView;
using Microsoft.AspNetCore.Components;

namespace BlazorBlueprint.Components;

/// <summary>
/// Recursively renders a data-driven tree item. Normally created by BbTreeView; public for advanced composition.
/// </summary>
public partial class TreeItemNode<TItem> : ComponentBase
{
    [Parameter, EditorRequired]
    public TItem Item { get; set; } = default!;

    [Parameter, EditorRequired]
    public Func<TItem, string> TextField { get; set; } = null!;

    [Parameter, EditorRequired]
    public Func<TItem, string> ValueField { get; set; } = null!;

    [Parameter]
    public Func<TItem, string?>? IconField { get; set; }

    [Parameter, EditorRequired]
    public Func<TItem, IEnumerable<TItem>> ChildrenAccessor { get; set; } = null!;

    [Parameter, EditorRequired]
    public Func<TItem, bool> HasChildrenAccessor { get; set; } = null!;

    [Parameter, EditorRequired]
    public Func<TItem, bool> IsFilteredOut { get; set; } = null!;

    [Parameter]
    public bool IsMatchHighlighted { get; set; }

    [Parameter]
    public string? SearchText { get; set; }

    [Parameter]
    public bool ShowIcons { get; set; } = true;

    [Parameter]
    public bool Checkable { get; set; }

    [Parameter]
    public bool Draggable { get; set; }

    [Parameter]
    public Func<TItem, bool>? AllowDrag { get; set; }

    [Parameter]
    public HashSet<string> LoadingNodes { get; set; } = new();

    [Parameter]
    public HashSet<string> ErrorNodes { get; set; } = new();

    [Parameter]
    public EventCallback<string> OnRetryLoad { get; set; }

    /// <summary>
    /// Gets or sets additional HTML attributes to apply to the root element.
    /// </summary>
    [Parameter(CaptureUnmatchedValues = true)]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    [CascadingParameter]
    public TreeViewContext? TreeContext { get; set; }

    [CascadingParameter]
    public BlazorBlueprint.Primitives.TreeView.BbTreeItem? ParentPrimitiveItem { get; set; }

    private string NodeValue => ValueField(Item);

    private string LabelValue => TextField(Item);

    private string? IconValue => IconField?.Invoke(Item);

    private bool HasChildren => HasChildrenAccessor(Item);

    private bool IsLoading => LoadingNodes.Contains(NodeValue);

    private bool HasError => ErrorNodes.Contains(NodeValue);

    private bool IsExpanded => TreeContext?.IsExpanded(NodeValue) ?? false;

    private bool IsSelected => TreeContext?.IsSelected(NodeValue) ?? false;

    private bool IsChecked => TreeContext?.IsChecked(NodeValue) ?? false;

    private bool IsIndeterminate => TreeContext?.IsIndeterminate(NodeValue) ?? false;

    private bool IsDraggable => Draggable && (AllowDrag == null || AllowDrag(Item));

    private int Depth => (ParentPrimitiveItem?.Depth + 1) ?? 0;

    private IEnumerable<TItem> Children => ChildrenAccessor(Item);

    // Every node renders these on each tree update, and they depend only on one flag, so
    // merge each variant once rather than per node per render (#622).
    private static readonly string SelectedNodeCssClass = BuildNodeCssClass(true);
    private static readonly string UnselectedNodeCssClass = BuildNodeCssClass(false);
    private static readonly string ExpandedChevronCssClass = BuildChevronCssClass(true);
    private static readonly string CollapsedChevronCssClass = BuildChevronCssClass(false);

    private string NodeCssClass => IsSelected ? SelectedNodeCssClass : UnselectedNodeCssClass;

    private static string BuildNodeCssClass(bool selected) => ClassNames.cn(
        "bb:group/treeitem bb:flex bb:items-center bb:gap-1.5 bb:py-1 bb:px-2 bb:rounded-md bb:cursor-pointer bb:select-none",
        "bb:hover:bg-accent/50 bb:transition-colors",
        selected ? "bb-selected bb:bg-accent bb:text-accent-foreground" : "bb:text-foreground"
    );

    private string NodeStyle => FormattableString.Invariant($"padding-left: {(Depth * 1.25) + 0.5}rem;");

    private string ChildNodeStyle => FormattableString.Invariant($"padding-left: {((Depth + 1) * 1.25) + 0.5}rem;");

    private string ChevronCssClass => IsExpanded ? ExpandedChevronCssClass : CollapsedChevronCssClass;

    private static string BuildChevronCssClass(bool expanded) => ClassNames.cn(
        "bb:h-4 bb:w-4 bb:shrink-0 bb:text-muted-foreground bb:transition-transform bb:duration-200",
        expanded ? "bb:rotate-90" : null
    );

    private RenderFragment HighlightedLabel => builder =>
    {
        var text = LabelValue;
        if (string.IsNullOrEmpty(SearchText))
        {
            builder.OpenElement(0, "span");
            builder.AddAttribute(1, "class", "bb:truncate");
            builder.AddContent(2, text);
            builder.CloseElement();
            return;
        }

        var index = text.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase);
        if (index < 0)
        {
            builder.OpenElement(0, "span");
            builder.AddAttribute(1, "class", "bb:truncate");
            builder.AddContent(2, text);
            builder.CloseElement();
            return;
        }

        builder.OpenElement(0, "span");
        builder.AddAttribute(1, "class", "bb:truncate");

        if (index > 0)
        {
            builder.AddContent(2, text[..index]);
        }

        builder.OpenElement(3, "mark");
        builder.AddAttribute(4, "class", "bb:bg-yellow-200 bb:dark:bg-yellow-900/50 bb:rounded-sm");
        builder.AddContent(5, text.Substring(index, SearchText.Length));
        builder.CloseElement();

        if (index + SearchText.Length < text.Length)
        {
            builder.AddContent(6, text[(index + SearchText.Length)..]);
        }

        builder.CloseElement();
    };

    private async Task HandleRetry()
    {
        if (OnRetryLoad.HasDelegate)
        {
            await OnRetryLoad.InvokeAsync(NodeValue);
        }
    }
}
