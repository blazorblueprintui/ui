using System.Collections.Specialized;
using System.Linq.Expressions;
using BlazorBlueprint.Primitives;
using BlazorBlueprint.Primitives.DataGrid;
using BlazorBlueprint.Primitives.Filtering;
using BlazorBlueprint.Primitives.Table;
using BlazorBlueprint.Primitives.Utilities;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using BlazorBlueprint.Primitives.Services;

namespace BlazorBlueprint.Components;

/// <summary>
/// Enterprise-grade DataGrid component with multi-column sorting, pagination, selection,
/// row virtualization, and IQueryable/ItemsProvider data sources.
/// Built on the headless DataGrid primitives with Tailwind CSS styling.
/// </summary>
/// <typeparam name="TData">The type of data items in the grid.</typeparam>
public partial class BbDataGrid<TData> : ComponentBase, IAsyncDisposable where TData : class
{
    private DataGridState<TData> _gridState = new();

    // Columns in the order their components registered, which is the order they initialize in.
    // _columns is derived from this by RebuildColumnOrder and is the display order everything
    // else reads.
    private readonly List<IDataGridColumn<TData>> _registeredColumns = new();
    private readonly List<IDataGridColumn<TData>> _columns = new();
    private IEnumerable<TData> _processedData = Array.Empty<TData>();
    private IEnumerable<TData> _allSortedData = Array.Empty<TData>();

    /// <summary>
    /// Every row that survives the current filters, search and sort, across all pages. Null when
    /// the grid never saw the full set — with an <see cref="ItemsProvider"/> it only holds the
    /// page it fetched.
    /// </summary>
    private IReadOnlyList<TData>? _exportRows;

    // A paged query need not fetch every row until the user actually exports it.
    private IQueryable<TData>? exportQuery;

    private IJSObjectReference? downloadModule;

    private TData? _editingItem;

    private DataGridRowSnapshot<TData>? _editSnapshot;

    private EditContext? _editContext;

    // Held rather than built per render: a fresh lambda each time would make the primitive grid
    // see a changed parameter on every render of a grid that is not even editable.
    private readonly Func<Task> _commitEditFromRow;

    private readonly Func<Task> _cancelEditFromRow;

    private readonly Func<TData, bool> _isRowEditing;

    private readonly EventCallback<DataGridState<TData>> _handlePrimitiveStateChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="BbDataGrid{TData}"/> class.
    /// </summary>
    public BbDataGrid()
    {
        _commitEditFromRow = async () => await CommitEditAsync();
        _cancelEditFromRow = CancelEditAsync;
        _isRowEditing = IsEditing;
        _handlePrimitiveStateChanged = EventCallback.Factory.Create<DataGridState<TData>>(this, HandlePrimitiveStateChanged);
    }

    /// <summary>
    /// Receives the primitive grid's state changes (selection, sort, page) and re-renders.
    /// </summary>
    /// <remarks>
    /// The primitive leaves the render to this grid when it is bound like this (see its
    /// <c>ParentDrivesRender</c>). Each context action also reaches a handler here that re-renders
    /// on its own, but the version is bumped regardless so <see cref="ShouldRender"/> can never
    /// swallow a state change: a plain <c>@bind-State</c> assignment changed nothing it checks.
    /// </remarks>
    private void HandlePrimitiveStateChanged(DataGridState<TData> state)
    {
        _gridState = state;
        _stateVersion++;
    }

    private bool warnedAboutProviderExportScope;
    private IEnumerable<TData>? _lastProcessedData;
    private List<TData>? _processedDataList;
    private CancellationTokenSource? _loadCts;
    private bool _selectAllDropdownOpen;
    // Bumped to close any open header popup (filter popover, column menu) after an action taken
    // from it. The popups hold their own open state: see DataGridPopupScope.
    private int headerPopupCloseVersion;
    private bool _needsDataRefresh = true;
    private bool columnStateInitialized;
    private int columnStateSyncedVersion = -1;

    // Grouping/hierarchy state
    private List<DataGridRenderItem<TData>>? _groupedRenderItems;
    private List<DataGridRenderItem<TData>>? _groupedRenderItemsList;
    private List<DataGridRenderItem<TData>>? _lastGroupedRenderItems;
    private Func<TData, object?>? _groupByAccessor;
    private string? _groupByColumnId;
    private string? _groupByColumnTitle;
    private bool _groupsCollapsedByDefault;
    private RenderFragment<DataGridGroupContext<TData>>? _groupColumnHeaderTemplate;
    private Expression<Func<TData, object>>? _lastGroupBy;
    /// <summary>
    /// Every group path in the tree the last pass built, at every level. Used by collapse-all.
    /// </summary>
    private List<GroupPath>? _allGroupPaths;
    private int _lastGroupingVersion;
    private bool _virtualGroupingWarned;

    // Live collection tracking for Items sources implementing INotifyCollectionChanged
    private INotifyCollectionChanged? _observedItems;

    // Hierarchy state
    private HierarchyManager<TData>? _hierarchyManager;
    private LazyChildLoader<TData>? _lazyChildLoader;
    private HashSet<string> _expandedNodes = new();
    private Dictionary<string, int> _childPageIndexes = new();
    private bool _hierarchyInitialized;
    private bool _defaultExpansionApplied;
    private IDataGridColumn<TData>? _hierarchyColumn;
    private HashSet<string>? _preFilterExpandedNodes;
    private int _filterVersion;
    private int _lastAppliedFilterVersion;

    // Cached per-render visible column data to avoid recomputing per row
    private List<IDataGridColumn<TData>> _cachedVisibleColumns = new();
    private string? _cachedLastLeftId;
    private string? _cachedFirstRightId;

    // Cell and row classes that do not depend on the row, merged once per render rather than once
    // per cell. ClassNames.cn() validates and merges every token it is given, and running it for
    // every cell of a 100-row page was a large share of a page change in WebAssembly (#655).
    private readonly Dictionary<IDataGridColumn<TData>, string> cellClassCache = new(ReferenceEqualityComparer.Instance);

    // Pinned (sticky) offsets per column for the current render. Each pinned cell otherwise walks
    // every visible column to sum the widths before it.
    private readonly Dictionary<IDataGridColumn<TData>, string?> pinnedStyleCache = new(ReferenceEqualityComparer.Instance);
    private string? rowClassCache;

    // Expand column reference for detail rows
    private BbDataGridExpandColumn<TData>? _expandColumn;

    // JS interop state
    private IJSObjectReference? columnsModule;
    private DotNetObjectReference<BbDataGrid<TData>>? selfRef;
    private ElementReference containerRef;
    private readonly string gridId = Guid.NewGuid().ToString("N");
    private bool jsInitialized;

    // Search state. The debounce itself lives in the browser (see HandleSearchInput), so there is
    // no cancellation token to hold here.
    private string? _searchInputValue;

    // Virtualized provider state
    private Microsoft.AspNetCore.Components.Web.Virtualization.Virtualize<TData>? _virtualizeRef;

    // Context menu state
    private BbContextMenu? rowContextMenu;
    private TData? contextMenuItem;
    private IJSObjectReference? clipboardModule;

    // ItemKey tracking
    private Func<TData, object>? _lastItemKey;

    // The last SelectedItems parameter value applied, to tell a new collection from a re-render.
    private IReadOnlyCollection<TData>? lastSelectedItemsParameter;

    // ShouldRender tracking
    private bool _parametersChanged;
    private IEnumerable<TData>? _lastItems;
    private Func<TData, bool>? _lastItemFilter;
    private HierarchyFilterMode _lastHierarchyFilterMode;
    private bool _lastIsLoading;
    private int _columnsVersion;
    private int _lastColumnsVersion;
    private int _stateVersion;
    private int _lastStateVersion;
    private int _lastGridStateVersion;

    /// <summary>
    /// Whether the grid is in server-side virtual scroll mode
    /// (both Virtualize and ItemsProvider set with a valid ItemSize).
    /// </summary>
    private bool IsVirtualizedProvider => Virtualize && ItemSize > 0 && ItemsProvider != null;

    [Inject]
    private IJSRuntime Js { get; set; } = null!;

    [Inject]
    private ILogger<BbDataGrid<TData>> Logger { get; set; } = null!;

    /// <summary>
    /// The data source for the grid. Can be IQueryable&lt;TData&gt; or IEnumerable&lt;TData&gt;.
    /// Mutually exclusive with <see cref="ItemsProvider"/>.
    /// </summary>
    /// <remarks>
    /// The grid detects a new data set by reference, so assigning a different collection
    /// instance re-renders automatically. Mutating the same collection in place (for example
    /// <c>List&lt;T&gt;.Add</c>) is not detectable by reference, so it does not re-render on its own —
    /// either call <see cref="RefreshDataAsync"/> afterwards, or pass a collection implementing
    /// <see cref="INotifyCollectionChanged"/> (such as <c>ObservableCollection&lt;T&gt;</c>), which
    /// the grid subscribes to and refreshes from automatically.
    /// </remarks>
    [Parameter]
    public IEnumerable<TData>? Items { get; set; }

    /// <summary>
    /// Async data provider for server-side data fetching.
    /// Mutually exclusive with <see cref="Items"/>.
    /// </summary>
    [Parameter]
    public DataGridItemsProvider<TData>? ItemsProvider { get; set; }

    /// <summary>
    /// Declarative column definitions (PropertyColumn, TemplateColumn, SelectColumn).
    /// </summary>
    [Parameter]
    public RenderFragment? Columns { get; set; }

    /// <summary>
    /// External grid state for controlled mode. Use with @bind-State.
    /// </summary>
    [Parameter]
    public DataGridState<TData>? State { get; set; }

    /// <summary>
    /// Event callback for controlled state changes.
    /// </summary>
    [Parameter]
    public EventCallback<DataGridState<TData>> StateChanged { get; set; }

    /// <summary>
    /// Selection mode: None, Single, or Multiple.
    /// </summary>
    [Parameter]
    public DataTableSelectionMode SelectionMode { get; set; } = DataTableSelectionMode.None;

    /// <summary>
    /// How clicking a row changes the selection.
    /// Default is <see cref="DataGridSelectionBehavior.Toggle"/>, which is the long-standing
    /// behaviour: each click flips one row and modifier keys are ignored.
    /// </summary>
    /// <remarks>
    /// Set <see cref="DataGridSelectionBehavior.Replace"/> for the conventions a user brings from
    /// a file explorer or a spreadsheet: a plain click selects only the clicked row, Shift+Click
    /// selects the range from the anchor row, and Ctrl+Click (Cmd+Click on macOS) adds or removes
    /// one row. Clicking the only selected row clears the selection.
    /// <para>
    /// Range and additive selection need <see cref="DataTableSelectionMode.Multiple"/>; under
    /// <see cref="DataTableSelectionMode.Single"/> every click is a plain click. A Shift+Click
    /// range covers the rows on the current page, because those are the rows the user can see.
    /// </para>
    /// <para>
    /// Two things deliberately keep toggle semantics under either behaviour: the checkboxes in a
    /// <see cref="BbDataGridSelectColumn{TData}"/>, which would be unusable if ticking one cleared
    /// the rest, and the Space and Enter keys on a focused row, which act as that row's checkbox.
    /// </para>
    /// </remarks>
    [Parameter]
    public DataGridSelectionBehavior SelectionBehavior { get; set; } = DataGridSelectionBehavior.Toggle;

    /// <summary>
    /// The selected rows. Use <c>@bind-SelectedItems</c> for two-way binding.
    /// </summary>
    /// <remarks>
    /// Assign a new collection to change the selection from code: the grid replaces its selection
    /// with those rows, matching them by <see cref="ItemKey"/> when one is set, and does not raise
    /// <see cref="SelectedItemsChanged"/> for it. Changing the contents of the same collection
    /// instance is not noticed. Leave it <c>null</c> (the default) to let the grid keep its own
    /// selection.
    /// </remarks>
    [Parameter]
    public IReadOnlyCollection<TData>? SelectedItems { get; set; }

    /// <summary>
    /// Event callback for selection changes.
    /// </summary>
    [Parameter]
    public EventCallback<IReadOnlyCollection<TData>> SelectedItemsChanged { get; set; }

    /// <summary>
    /// Whether to show the pagination footer. Default is true.
    /// </summary>
    [Parameter]
    public bool ShowPagination { get; set; } = true;

    /// <summary>
    /// Initial page size. Default is 10.
    /// </summary>
    [Parameter]
    public int InitialPageSize { get; set; } = 10;

    /// <summary>
    /// Available page sizes for the pagination selector.
    /// </summary>
    [Parameter]
    public int[] PageSizes { get; set; } = { 5, 10, 20, 50, 100 };

    /// <summary>
    /// Whether the grid is loading data.
    /// </summary>
    [Parameter]
    public bool IsLoading { get; set; }

    /// <summary>
    /// Custom loading template.
    /// </summary>
    [Parameter]
    public RenderFragment? LoadingTemplate { get; set; }

    /// <summary>
    /// Custom empty state template.
    /// </summary>
    [Parameter]
    public RenderFragment? EmptyTemplate { get; set; }

    /// <summary>
    /// Enable row virtualization for large datasets. Default is false.
    /// </summary>
    [Parameter]
    public bool Virtualize { get; set; }

    /// <summary>
    /// Row height in pixels for virtualization. Default is 48.
    /// </summary>
    [Parameter]
    public float ItemSize { get; set; } = 48f;

    /// <summary>
    /// Keep the header row visible while scrolling. Useful with virtualized grids
    /// inside a fixed-height scroll container. Default is false.
    /// </summary>
    [Parameter]
    public bool StickyHeader { get; set; }

    /// <summary>
    /// Enable keyboard navigation for rows. Default is true.
    /// </summary>
    [Parameter]
    public bool EnableKeyboardNavigation { get; set; } = true;

    /// <summary>
    /// ARIA label for the grid.
    /// </summary>
    [Parameter]
    public string? AriaLabel { get; set; }

    /// <summary>
    /// Additional CSS classes applied to the root container.
    /// </summary>
    [Parameter]
    public string? Class { get; set; }

    /// <summary>
    /// Optional callback for applying custom CSS classes to data rows.
    /// Receives the row's data item and returns additional CSS classes, or null.
    /// </summary>
    [Parameter]
    public Func<TData, string?>? RowClass { get; set; }

    /// <summary>
    /// When <c>true</c>, applies alternating row background colors using <see cref="StripeClass"/>.
    /// Composes with <see cref="RowClass"/> — user-provided classes take precedence for conflicts.
    /// </summary>
    [Parameter]
    public bool Striped { get; set; }

    /// <summary>
    /// CSS classes applied to even rows when <see cref="Striped"/> is <c>true</c>.
    /// Defaults to <c>"bb:even:bg-muted/30 bb:even:hover:bg-muted/70"</c>.
    /// </summary>
    [Parameter]
    public string StripeClass { get; set; } = "bb:even:bg-muted/30 bb:even:hover:bg-muted/70";

    /// <summary>
    /// Number of extra items rendered outside the visible area when <see cref="Virtualize"/>
    /// is <c>true</c>. Higher values reduce blank flashes during fast scrolling at the cost
    /// of more DOM nodes. Default is 5.
    /// </summary>
    [Parameter]
    public int OverscanCount { get; set; } = 5;

    /// <summary>
    /// CSS height for the scroll container when using virtualized server-side mode
    /// (both <see cref="Virtualize"/> and <see cref="ItemsProvider"/> are set).
    /// Required in this mode to give the Virtualize component a bounded scroll area.
    /// Accepts any CSS length value. Default is <c>"400px"</c>.
    /// </summary>
    [Parameter]
    public string VirtualScrollHeight { get; set; } = "400px";

    /// <summary>
    /// Additional CSS classes applied to the inner scrollable container that wraps the
    /// <c>&lt;table&gt;</c> element. Use this to control border radius, borders, max-height, etc.
    /// </summary>
    [Parameter]
    public string? TableContainerClass { get; set; }

    /// <summary>
    /// How the grid lays out its rows below <see cref="MobileBreakpoint"/>.
    /// Default is <see cref="DataGridMobileLayout.None"/>, which keeps the table at every width.
    /// </summary>
    /// <remarks>
    /// <see cref="DataGridMobileLayout.Stacked"/> turns each row into a card, with each cell's
    /// label beside its value. The label is the column's <c>MobileLabel</c>, or its title when
    /// that is not set. The grid writes the labels into the page itself, and the switch is done
    /// in CSS with a media query, so it needs no JavaScript and works before the page is
    /// interactive. The header row is hidden in the stacked layout, so its sort, filter and
    /// select-all controls are not shown there.
    /// </remarks>
    [Parameter]
    public DataGridMobileLayout MobileLayout { get; set; } = DataGridMobileLayout.None;

    /// <summary>
    /// The screen width below which <see cref="MobileLayout"/> applies.
    /// Default is <see cref="DataGridBreakpoint.Sm"/> (below 640px).
    /// </summary>
    [Parameter]
    public DataGridBreakpoint MobileBreakpoint { get; set; } = DataGridBreakpoint.Sm;

    /// <summary>
    /// Whether to show the active-filter indicator bar below the header.
    /// When shown, it displays a count of active filters and a "Clear all" button.
    /// Default is true.
    /// </summary>
    [Parameter]
    public bool ShowFilterBar { get; set; } = true;

    /// <summary>
    /// Additional CSS classes applied to the active-filter indicator bar.
    /// </summary>
    [Parameter]
    public string? FilterBarClass { get; set; }

    /// <summary>
    /// Additional HTML attributes.
    /// </summary>
    [Parameter(CaptureUnmatchedValues = true)]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    /// <summary>
    /// When <c>true</c>, renders a built-in search input above the grid.
    /// Filters across all columns with <c>Filterable=true</c> (client-side)
    /// or passes <see cref="SearchText"/> to the <see cref="ItemsProvider"/> via
    /// <see cref="DataGridRequest.SearchText"/> (server-side).
    /// </summary>
    [Parameter]
    public bool ShowSearch { get; set; }

    /// <summary>
    /// How the grid lets a user edit rows in place.
    /// Default is <see cref="DataGridEditMode.None"/>.
    /// </summary>
    /// <remarks>
    /// Set <see cref="DataGridEditMode.Row"/> and give the columns the user may change an
    /// <c>EditTemplate</c>. A row goes into edit through
    /// <see cref="BbDataGridEditColumn{TData}"/>, through <see cref="EditOnRowClick"/>, or
    /// through <see cref="StartEditAsync"/>. Enter commits and Escape cancels.
    /// </remarks>
    [Parameter]
    public DataGridEditMode EditMode { get; set; } = DataGridEditMode.None;

    /// <summary>
    /// When <c>true</c>, clicking a row puts it into edit. Default is false.
    /// </summary>
    /// <remarks>
    /// Leave this off when the grid also selects on row click, or a click would do both.
    /// </remarks>
    [Parameter]
    public bool EditOnRowClick { get; set; }

    /// <summary>
    /// Called when a row's edits are committed, before the row closes.
    /// </summary>
    /// <remarks>
    /// The item already carries the user's changes. Set
    /// <see cref="DataGridRowCommitContext{TData}.Cancel"/> to keep the row in edit — for
    /// instance when a save is rejected by the server — so the user keeps their typing.
    /// </remarks>
    [Parameter]
    public EventCallback<DataGridRowCommitContext<TData>> OnRowCommit { get; set; }

    /// <summary>
    /// Called when a row's edits are discarded, after the old values are put back.
    /// </summary>
    [Parameter]
    public EventCallback<TData> OnRowCancel { get; set; }

    /// <summary>
    /// When <c>true</c>, renders an Export button above the grid that downloads the rows as CSV.
    /// Default is false.
    /// </summary>
    /// <remarks>
    /// The button appears in the same toolbar row as <see cref="ShowSearch"/> and
    /// <see cref="Toolbar"/>. Call <see cref="ExportToCsvAsync"/> on a grid reference instead to
    /// export from a button of your own.
    /// </remarks>
    [Parameter]
    public bool ShowExport { get; set; }

    /// <summary>
    /// When <c>true</c>, shows a breadcrumb of the active grouping levels above the grid, with a
    /// control on each to remove it or move it outward. Default is true.
    /// </summary>
    /// <remarks>
    /// The breadcrumb only appears while something is grouped. It is the practical way to see and
    /// change a nested grouping: past two levels, reading the order out of the per-column menus
    /// stops working. Set it false when the grouping is fixed by the page and the user should not
    /// change it.
    /// </remarks>
    [Parameter]
    public bool ShowGroupingBreadcrumb { get; set; } = true;

    /// <summary>
    /// The file name offered for the CSV download. Default is <c>export.csv</c>.
    /// </summary>
    /// <remarks>
    /// A <c>.csv</c> extension is appended when the name has none.
    /// </remarks>
    [Parameter]
    public string ExportFileName { get; set; } = "export.csv";

    /// <summary>
    /// The field delimiter written between CSV values. Default is a comma.
    /// </summary>
    /// <remarks>
    /// Set this to <c>";"</c> for locales where a spreadsheet expects a semicolon, which is the
    /// usual reason a CSV opens with every row crammed into one column.
    /// </remarks>
    [Parameter]
    public string ExportDelimiter { get; set; } = ",";

    /// <summary>
    /// Which rows the export writes. Default is
    /// <see cref="DataGridExportScope.FilteredRows"/>.
    /// </summary>
    [Parameter]
    public DataGridExportScope ExportScope { get; set; } = DataGridExportScope.FilteredRows;

    /// <summary>
    /// Called after an export completes, with the CSV text that was downloaded.
    /// </summary>
    /// <remarks>
    /// Use it to log the export or to send the same text somewhere else. The download happens
    /// either way.
    /// </remarks>
    [Parameter]
    public EventCallback<string> OnExport { get; set; }

    /// <summary>
    /// The current global search text. Use with <c>@bind-SearchText</c> for two-way binding.
    /// </summary>
    [Parameter]
    public string? SearchText { get; set; }

    /// <summary>
    /// Callback invoked when the search text changes (after debounce).
    /// </summary>
    [Parameter]
    public EventCallback<string?> SearchTextChanged { get; set; }

    /// <summary>
    /// Placeholder text for the search input.
    /// Defaults to the localized <c>"DataGrid.SearchPlaceholder"</c> string.
    /// </summary>
    [Parameter]
    public string? SearchPlaceholder { get; set; }

    /// <summary>
    /// Debounce delay in milliseconds for the search input. Default is 300.
    /// </summary>
    [Parameter]
    public int SearchDebounceMs { get; set; } = 300;

    /// <summary>
    /// Toolbar content rendered above the grid. Use for column visibility toggles,
    /// search inputs, or other controls that need grid context.
    /// </summary>
    [Parameter]
    public RenderFragment? Toolbar { get; set; }

    /// <summary>
    /// Template for expanded row detail content. When set with an expand column,
    /// clicking the expand chevron reveals this content beneath the row.
    /// </summary>
    [Parameter]
    public RenderFragment<TData>? DetailTemplate { get; set; }

    /// <summary>
    /// Event callback invoked when a row is expanded.
    /// </summary>
    [Parameter]
    public EventCallback<TData> OnRowExpand { get; set; }

    /// <summary>
    /// Event callback invoked when a row is collapsed.
    /// </summary>
    [Parameter]
    public EventCallback<TData> OnRowCollapse { get; set; }

    /// <summary>
    /// Event callback invoked when a row is clicked.
    /// </summary>
    [Parameter]
    public EventCallback<TData> OnRowClick { get; set; }

    /// <summary>
    /// Render fragment for the row context menu. When set, right-clicking a row opens
    /// a context menu with the provided content. Receives a <see cref="DataGridRowMenuContext{TData}"/>
    /// with the clicked item and a clipboard helper.
    /// </summary>
    [Parameter]
    public RenderFragment<DataGridRowMenuContext<TData>>? RowContextMenu { get; set; }

    /// <summary>
    /// Event callback invoked when sorting changes.
    /// </summary>
    [Parameter]
    public EventCallback<IReadOnlyList<SortDefinition>> OnSort { get; set; }

    /// <summary>
    /// Event callback invoked when column filters change.
    /// Receives the active filters keyed by column ID.
    /// </summary>
    [Parameter]
    public EventCallback<IReadOnlyDictionary<string, FilterCondition>> OnFilter { get; set; }

    /// <summary>
    /// Enable column resizing by dragging header cell borders. Default is false.
    /// </summary>
    [Parameter]
    public bool Resizable { get; set; }

    /// <summary>
    /// Minimum column width in pixels when resizing. Default is 50.
    /// </summary>
    [Parameter]
    public int MinColumnWidth { get; set; } = 50;

    /// <summary>
    /// Event callback invoked when a column is resized.
    /// </summary>
    [Parameter]
    public EventCallback<(string ColumnId, string Width)> OnColumnResize { get; set; }

    /// <summary>
    /// Enable column reordering by dragging header cells. Default is false.
    /// </summary>
    [Parameter]
    public bool Reorderable { get; set; }

    /// <summary>
    /// Event callback invoked when a column is reordered.
    /// </summary>
    [Parameter]
    public EventCallback<(string ColumnId, int NewIndex)> OnColumnReorder { get; set; }

    /// <summary>
    /// A function that returns a stable identity key for each data item
    /// (e.g., <c>item =&gt; item.Id</c>). When set, selection and expansion state
    /// is tracked by key instead of reference equality, so state survives data re-fetches.
    /// Also forwarded to the Virtualize component when virtualization is enabled.
    /// </summary>
    [Parameter]
    public Func<TData, object>? ItemKey { get; set; }

    /// <summary>
    /// Expression to group rows by. When set, rows are grouped by the value of this expression
    /// and group headers are rendered between groups.
    /// </summary>
    [Parameter]
    public Expression<Func<TData, object>>? GroupBy { get; set; }

    /// <summary>
    /// Custom template for group header rows. If not set, a default header is rendered
    /// showing the group key, item count, and aggregates.
    /// </summary>
    [Parameter]
    public RenderFragment<DataGridGroupContext<TData>>? GroupHeaderTemplate { get; set; }

    /// <summary>
    /// Event callback invoked when a group is expanded.
    /// </summary>
    [Parameter]
    public EventCallback<DataGridGroupRow<TData>> OnGroupExpand { get; set; }

    /// <summary>
    /// Event callback invoked when a group is collapsed.
    /// </summary>
    [Parameter]
    public EventCallback<DataGridGroupRow<TData>> OnGroupCollapse { get; set; }

    /// <summary>
    /// Whether groups should be collapsed by default. Default is false.
    /// </summary>
    [Parameter]
    public bool GroupsCollapsedByDefault { get; set; }

    /// <summary>
    /// Async grouped data provider for server-side grouped data fetching.
    /// When set and grouping is active, this provider is called instead of <see cref="ItemsProvider"/>.
    /// </summary>
    [Parameter]
    public DataGridGroupedItemsProvider<TData>? GroupedItemsProvider { get; set; }

    // --- Hierarchy parameters ---

    /// <summary>
    /// Function that returns the children of an item for nested hierarchical data.
    /// Mutually exclusive with <see cref="ParentValueSelector"/>.
    /// </summary>
    [Parameter]
    public Func<TData, IEnumerable<TData>?>? ChildrenSelector { get; set; }

    /// <summary>
    /// Function that returns the parent's value for self-referencing (flat) hierarchical data.
    /// Mutually exclusive with <see cref="ChildrenSelector"/>.
    /// </summary>
    [Parameter]
    public Func<TData, string?>? ParentValueSelector { get; set; }

    /// <summary>
    /// Function that extracts a unique string identifier from each item.
    /// Required when using hierarchy features.
    /// </summary>
    [Parameter]
    public Func<TData, string>? ItemValueSelector { get; set; }

    /// <summary>
    /// Optional predicate to determine if an item has children before they are loaded.
    /// Used for lazy loading where children may not be indexed yet.
    /// </summary>
    [Parameter]
    public Func<TData, bool>? HasChildrenPredicate { get; set; }

    /// <summary>
    /// Optional external filter predicate for hierarchy mode. In hierarchy mode, matching items
    /// and their ancestors are shown (ancestors at reduced opacity as context). How descendants
    /// of matching items are handled depends on <see cref="HierarchyFilterMode"/>.
    /// This is combined with any active column filters.
    /// </summary>
    [Parameter]
    public Func<TData, bool>? ItemFilter { get; set; }

    /// <summary>
    /// Controls how hierarchy filtering treats descendants of matching nodes.
    /// <see cref="Primitives.Utilities.HierarchyFilterMode.ShowMatchedSubtree"/> (default) shows the entire
    /// subtree of matching parents. <see cref="Primitives.Utilities.HierarchyFilterMode.ShowMatchedOnly"/>
    /// only shows items that independently match the filter.
    /// When the total item count exceeds <see cref="HierarchyLargeDatasetThreshold"/>,
    /// ShowMatchedSubtree is automatically downgraded to ShowMatchedOnly during filtering
    /// to prevent performance issues with large trees.
    /// </summary>
    [Parameter]
    public HierarchyFilterMode HierarchyFilterMode { get; set; } = HierarchyFilterMode.ShowMatchedSubtree;

    /// <summary>
    /// Item count threshold above which hierarchy filtering automatically uses
    /// <see cref="Primitives.Utilities.HierarchyFilterMode.ShowMatchedOnly"/> instead of
    /// <see cref="Primitives.Utilities.HierarchyFilterMode.ShowMatchedSubtree"/> to prevent
    /// rendering thousands of subtree context rows. Default is 500.
    /// Set to 0 to disable automatic downgrade.
    /// </summary>
    [Parameter]
    public int HierarchyLargeDatasetThreshold { get; set; } = 500;

    /// <summary>
    /// Async callback to load all children for a node on demand (lazy loading - full).
    /// </summary>
    [Parameter]
    public Func<TData, Task<IEnumerable<TData>>>? LoadChildren { get; set; }

    /// <summary>
    /// Async callback to load a page of children for a node (lazy loading - paged).
    /// Parameters: parent item, skip count, take count.
    /// </summary>
    [Parameter]
    public Func<TData, int, int, Task<ChildPageResult<TData>>>? LoadChildrenPaged { get; set; }

    /// <summary>
    /// The set of expanded node values in hierarchy mode. Use with @bind-ExpandedNodes for controlled state.
    /// </summary>
    [Parameter]
    public HashSet<string>? ExpandedNodes { get; set; }

    /// <summary>
    /// Event callback for controlled expansion state changes.
    /// </summary>
    [Parameter]
    public EventCallback<HashSet<string>> ExpandedNodesChanged { get; set; }

    /// <summary>
    /// Whether all hierarchy nodes should be expanded by default. Default is false.
    /// </summary>
    [Parameter]
    public bool DefaultExpandAll { get; set; }

    /// <summary>
    /// Maximum depth to expand by default (exclusive). For example, 1 expands only root nodes.
    /// </summary>
    [Parameter]
    public int? DefaultExpandDepth { get; set; }

    /// <summary>
    /// Event callback invoked when a hierarchy node is expanded.
    /// </summary>
    [Parameter]
    public EventCallback<TData> OnNodeExpand { get; set; }

    /// <summary>
    /// Event callback invoked when a hierarchy node is collapsed.
    /// </summary>
    [Parameter]
    public EventCallback<TData> OnNodeCollapse { get; set; }

    /// <summary>
    /// Whether to show a built-in expand/collapse all toggle button in the hierarchy column header.
    /// Default is false.
    /// </summary>
    [Parameter]
    public bool ShowExpandAll { get; set; }

    /// <summary>
    /// Event callback invoked when expand all is triggered (via the built-in toggle or <see cref="ExpandAllAsync"/>).
    /// </summary>
    [Parameter]
    public EventCallback OnExpandAll { get; set; }

    /// <summary>
    /// Event callback invoked when collapse all is triggered (via the built-in toggle or <see cref="CollapseAllAsync"/>).
    /// </summary>
    [Parameter]
    public EventCallback OnCollapseAll { get; set; }

    /// <summary>
    /// Page size for child-level pagination in hierarchy mode.
    /// When set, each expanded node shows at most this many children with a compact pager.
    /// Set to null to show all children inline. Default is null (no child pagination).
    /// </summary>
    [Parameter]
    public int? ChildPageSize { get; set; }

    /// <summary>
    /// Controls how row selection interacts with the hierarchy.
    /// <see cref="HierarchySelectionMode.Independent"/> (default) treats each row independently.
    /// <see cref="HierarchySelectionMode.Cascade"/> cascades selection to descendants and shows
    /// an indeterminate state on parents with partially selected children.
    /// Only applies when <see cref="SelectionMode"/> is <see cref="DataTableSelectionMode.Multiple"/>
    /// and hierarchy mode is active.
    /// </summary>
    [Parameter]
    public HierarchySelectionMode HierarchySelectionMode { get; set; } = HierarchySelectionMode.Independent;

    internal DataGridState<TData> EffectiveState => State ?? _gridState;

    protected override void OnInitialized()
    {
        _gridState.Pagination.PageSize = InitialPageSize;
        _gridState.Selection.Mode = GetPrimitiveSelectionMode();
        ApplyItemKeyComparer();
    }

    protected override async Task OnParametersSetAsync()
    {
        _parametersChanged = true;

        if (State != null)
        {
            _gridState = State;
        }

        _gridState.Selection.Mode = GetPrimitiveSelectionMode();

        if (!ReferenceEquals(_lastItemKey, ItemKey))
        {
            ApplyItemKeyComparer();
        }

        ApplySelectedItemsParameter();

        // Detect external state mutations (e.g., Restore() or Reset() called from outside)
        var externalStateChanged = _gridState.Version != _lastGridStateVersion;
        if (externalStateChanged)
        {
            _lastGridStateVersion = _gridState.Version;
            // Reset() clears column entries — re-initialize on next access.
            // Restore() repopulates entries with saved order — skip re-init to preserve it.
            if (_gridState.Columns.Entries.Count == 0)
            {
                columnStateInitialized = false;
            }
        }

        // Apply GroupBy parameter (GroupColumn takes precedence if both are set)
        if (GroupBy != null && _groupByAccessor == null)
        {
            InitializeGroupBy();
        }
        else if (GroupBy != null && !ReferenceEquals(GroupBy, _lastGroupBy))
        {
            // Expression instances are recreated on every parent render, so compare
            // the string representation to detect actual logical changes.
            if (GroupBy.ToString() != _lastGroupBy?.ToString())
            {
                InitializeGroupBy();
            }
            else
            {
                _lastGroupBy = GroupBy;
            }
        }
        else if (GroupBy == null && _groupByAccessor != null && _groupColumnHeaderTemplate == null)
        {
            // GroupBy was removed and no GroupColumn is active
            _groupByAccessor = null;
            _groupByColumnId = null;
            _groupByColumnTitle = null;
            ApplyGroupDefinition(null);
        }

        // Initialize hierarchy when hierarchy params are set
        if (IsHierarchyMode && !_hierarchyInitialized)
        {
            InitializeHierarchy();
        }

        // Sync controlled expansion state
        if (ExpandedNodes != null)
        {
            _expandedNodes = ExpandedNodes;
        }

        // Detect ItemFilter changes
        var itemFilterChanged = !ReferenceEquals(_lastItemFilter, ItemFilter);
        if (itemFilterChanged)
        {
            _lastItemFilter = ItemFilter;
            _filterVersion++;
        }

        // Detect HierarchyFilterMode changes
        var filterModeChanged = _lastHierarchyFilterMode != HierarchyFilterMode;
        if (filterModeChanged)
        {
            _lastHierarchyFilterMode = HierarchyFilterMode;
        }

        // Detect grouping changes applied directly to the state object, e.g. by Restore()
        // or by a consumer calling State.Grouping.SetGroup(...).
        var groupingChanged = _gridState.Grouping.Version != _lastGroupingVersion;
        if (groupingChanged)
        {
            _lastGroupingVersion = _gridState.Grouping.Version;
        }

        UpdateItemsSubscription();

        // Only reprocess data when something meaningful changed
        var itemsChanged = !ReferenceEquals(_lastItems, Items);
        if (itemsChanged || itemFilterChanged || filterModeChanged || groupingChanged
            || _needsDataRefresh || externalStateChanged)
        {
            _needsDataRefresh = false;
            await ProcessDataAsync();
        }
    }

    /// <summary>
    /// Subscribes to the current <see cref="Items"/> collection when it supports change
    /// notification, so in-place mutations refresh the grid without a reference swap.
    /// Unsubscribes from any previously observed collection.
    /// </summary>
    private void UpdateItemsSubscription()
    {
        var incoming = Items as INotifyCollectionChanged;
        if (ReferenceEquals(_observedItems, incoming))
        {
            return;
        }

        _observedItems?.CollectionChanged -= HandleItemsCollectionChanged;

        _observedItems = incoming;

        _observedItems?.CollectionChanged += HandleItemsCollectionChanged;
    }

    private void HandleItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) =>
        _ = RefreshFromCollectionChangedAsync();

    /// <summary>
    /// Refreshes in response to a collection-changed notification. The notification may be
    /// raised off the renderer's synchronization context, so the refresh is marshalled onto it.
    /// </summary>
    private async Task RefreshFromCollectionChangedAsync()
    {
        try
        {
            await InvokeAsync(RefreshDataAsync);
        }
        catch (ObjectDisposedException)
        {
            // The grid was disposed while a collection change was in flight.
        }
        catch (Exception ex)
        {
            await DispatchExceptionAsync(ex);
        }
    }

    /// <summary>
    /// Attaches the row key and click handlers once, for the whole grid.
    /// </summary>
    /// <remarks>
    /// Each row used to register its own, which cost one interop call — and so one circuit round
    /// trip on Blazor Server — per row, plus another per row to dispose them. A 465-row grid sent
    /// 240 client-to-server messages on load against 23 for a page with no grid, and the count
    /// tracked the row count. Rows now opt in with a data attribute, which costs nothing, and the
    /// listeners find the row from the event target.
    /// </remarks>
    private async Task DelegateRowBehaviourAsync()
    {
        try
        {
            var navModule = await PrimitiveModules.GetAsync(Js);
            await navModule.InvokeVoidAsync("tableRowNav.delegateRowBehaviour", containerRef);
        }
        catch (Exception ex) when (ex is JSDisconnectedException or JSException
                                      or TaskCanceledException or ObjectDisposedException
                                      or InvalidOperationException)
        {
            // Circuit gone, or prerendering. Rows stay keyboard-accessible through Blazor's own
            // handlers; what is lost is only the scroll suppression and the interactive-child
            // guard, and the next render re-attaches.
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_needsDataRefresh)
        {
            _needsDataRefresh = false;
            await ProcessDataAsync();
            StateHasChanged();
        }

        if (firstRender)
        {
            await DelegateRowBehaviourAsync();
        }

        await FocusCellEditorAsync();

        if (!Resizable && !Reorderable)
        {
            return;
        }

        try
        {
            if (!jsInitialized)
            {
                columnsModule = await JsModules.GetAsync(Js, "./_content/BlazorBlueprint.Components/js/table-columns.js");
                selfRef = DotNetObjectReference.Create(this);
                jsInitialized = true;

                if (Resizable)
                {
                    await columnsModule.InvokeVoidAsync("initColumnResize", containerRef, selfRef, gridId, MinColumnWidth);
                }

                if (Reorderable)
                {
                    await columnsModule.InvokeVoidAsync("initColumnReorder", containerRef, selfRef, gridId);
                }
            }

            if (jsInitialized)
            {
                if (Resizable)
                {
                    await columnsModule!.InvokeVoidAsync("setupResizeHandles", gridId);
                }

                if (Reorderable)
                {
                    var reorderableIds = GetVisibleColumns()
                        .Where(c => c.Reorderable)
                        .Select(c => c.ColumnId)
                        .ToArray();
                    await columnsModule!.InvokeVoidAsync("setupDraggableHeaders", gridId, reorderableIds);
                }
            }
        }
        catch (Exception ex) when (ex is JSDisconnectedException or TaskCanceledException or ObjectDisposedException)
        {
            // Expected during circuit disconnect in Blazor Server
        }
        catch (InvalidOperationException)
        {
            // JS interop not available during prerendering
        }
    }

    /// <summary>
    /// Registers a column definition from a child column component.
    /// Called during the child's OnInitialized.
    /// </summary>
    internal void RegisterColumn<TProp>(BbDataGridPropertyColumn<TData, TProp> column) => AddColumn(column);

    /// <summary>
    /// Registers a template column.
    /// </summary>
    internal void RegisterColumn(BbDataGridTemplateColumn<TData> column) => AddColumn(column);

    /// <summary>
    /// Registers an edit column.
    /// </summary>
    internal void RegisterColumn(BbDataGridEditColumn<TData> column) => AddColumn(column);

    /// <summary>
    /// Registers a select column. Always laid out first, ahead of every data column.
    /// </summary>
    internal void RegisterColumn(BbDataGridSelectColumn<TData> column) => AddColumn(column);

    /// <summary>
    /// Registers a hierarchy column (which also acts as a property column with expand/collapse).
    /// </summary>
    internal void RegisterHierarchyColumnDef(IDataGridColumn<TData> column) => AddColumn(column);

    /// <summary>
    /// Registers an expand column. Laid out after the select column (if present),
    /// or first when there is none.
    /// </summary>
    internal void RegisterColumn(BbDataGridExpandColumn<TData> column)
    {
        _expandColumn = column;
        AddColumn(column);

        if (column.DetailRows != null)
        {
            StateHasChanged();
        }
    }

    /// <summary>
    /// Records a column in registration order and recomputes the display order.
    /// </summary>
    private void AddColumn(IDataGridColumn<TData> column)
    {
        _registeredColumns.Add(column);
        RebuildColumnOrder();
        OnColumnRegistered();
    }

    /// <summary>
    /// Recomputes <see cref="_columns"/> (the display order) from the registration order.
    /// </summary>
    /// <remarks>
    /// Columns that leave <c>Order</c> unset keep their registration order, so a grid where no
    /// column sets it is laid out exactly as it was before <c>Order</c> existed. Columns that do
    /// set it are then inserted at that index, lowest value first, with ties falling back to
    /// registration order. The select and expand columns hold fixed leading positions and take
    /// no part in the index.
    /// </remarks>
    private void RebuildColumnOrder()
    {
        BbDataGridSelectColumn<TData>? selectColumn = null;
        BbDataGridExpandColumn<TData>? expandColumn = null;
        var result = new List<IDataGridColumn<TData>>(_registeredColumns.Count);
        List<IDataGridColumn<TData>>? ordered = null;

        foreach (var column in _registeredColumns)
        {
            if (column is BbDataGridSelectColumn<TData> select && selectColumn == null)
            {
                selectColumn = select;
                continue;
            }

            if (column is BbDataGridExpandColumn<TData> expand && expandColumn == null)
            {
                expandColumn = expand;
                continue;
            }

            if (column.Order == null)
            {
                result.Add(column);
            }
            else
            {
                ordered ??= new List<IDataGridColumn<TData>>();
                ordered.Add(column);
            }
        }

        if (ordered != null)
        {
            // OrderBy is stable, so columns sharing an Order stay in registration order. Each
            // insert is forced past the previous one so the second of a tied pair lands after
            // the first rather than displacing it.
            var lastIndex = -1;
            foreach (var column in ordered.OrderBy(c => c.Order!.Value))
            {
                var index = Math.Clamp(column.Order!.Value, 0, result.Count);
                if (index <= lastIndex)
                {
                    index = Math.Min(lastIndex + 1, result.Count);
                }

                result.Insert(index, column);
                lastIndex = index;
            }
        }

        if (expandColumn != null)
        {
            result.Insert(0, expandColumn);
        }

        if (selectColumn != null)
        {
            result.Insert(0, selectColumn);
        }

        _columns.Clear();
        _columns.AddRange(result);
    }

    private void OnColumnRegistered()
    {
        _columnsVersion++;

        // Initial sorting is applied before child columns register their value accessors.
        // Reprocess once they exist so the first rows agree with the sort indicators.
        if (_gridState.Sorting.HasSorting)
        {
            _needsDataRefresh = true;
        }

        // Columns register during render, after data was processed. When grouping is active
        // that leaves two things stale: a group definition targeting a column that had not
        // registered yet resolves to nothing, and aggregates computed without every column
        // come out empty. Reprocess so the newly registered column is accounted for.
        if (_gridState.Grouping.ActiveGroup != null
            && (_groupedRenderItems == null || _columns.Any(c => c.Aggregate != AggregateFunction.None)))
        {
            _needsDataRefresh = true;
        }

        StateHasChanged();
    }

    /// <summary>
    /// Configures grouping from a <see cref="BbDataGridGroupColumn{TData,TProperty}"/> child component.
    /// </summary>
    internal void SetGrouping<TProperty>(BbDataGridGroupColumn<TData, TProperty> groupColumn)
    {
        _groupByAccessor = groupColumn.GetValueAccessor();
        _groupByColumnId = groupColumn.GetColumnId();
        _groupByColumnTitle = groupColumn.GetTitle();
        _groupsCollapsedByDefault = groupColumn.CollapsedByDefault;
        _groupColumnHeaderTemplate = groupColumn.HeaderTemplate;

        ApplyGroupDefinition(new GroupDefinition
        {
            ColumnId = _groupByColumnId,
            GroupSortDirection = groupColumn.GroupSortDirection
        });
    }

    /// <summary>
    /// Describes the resolved grouping for a data pass: how to compute each row's group key,
    /// and how to label the resulting group header rows.
    /// </summary>
    private readonly record struct GroupResolution(
        Func<TData, object?> Accessor,
        string ColumnId,
        string? Title);

    /// <summary>
    /// Resolves the active group definition into an accessor for computing group keys.
    /// <see cref="DataGridGroupState.ActiveGroup"/> is the source of truth, so grouping chosen
    /// at runtime or restored from a snapshot resolves against the registered columns rather
    /// than only against a markup-configured expression.
    /// Returns null when no grouping is active or the target column is not registered.
    /// </summary>
    /// <summary>
    /// Resolves every active group level into an accessor, outermost first.
    /// Returns an empty list when no grouping is active.
    /// </summary>
    /// <remarks>
    /// A level whose column is not registered is dropped rather than failing the pass, and every
    /// level after it is dropped too: grouping by A then C when B is missing would silently mean
    /// something different from what the state says.
    /// </remarks>
    private IReadOnlyList<GroupResolution> ResolveGroupings()
    {
        var activeGroups = _gridState.Grouping.ActiveGroups;
        if (activeGroups.Count == 0)
        {
            return Array.Empty<GroupResolution>();
        }

        var resolved = new List<GroupResolution>(activeGroups.Count);

        foreach (var activeGroup in activeGroups)
        {
            var level = ResolveGroupLevel(activeGroup);
            if (level == null)
            {
                break;
            }

            resolved.Add(level.Value);
        }

        return resolved;
    }

    private GroupResolution? ResolveGroupLevel(GroupDefinition activeGroup)
    {
        // GroupBy / BbDataGridGroupColumn supply their own accessor, which may group by an
        // arbitrary expression that has no corresponding column.
        if (_groupByAccessor != null && activeGroup.ColumnId == _groupByColumnId)
        {
            return new GroupResolution(_groupByAccessor, activeGroup.ColumnId, _groupByColumnTitle);
        }

        foreach (var column in _columns)
        {
            if (column.ColumnId == activeGroup.ColumnId)
            {
                return new GroupResolution(column.GetSortAndFilterValue, column.ColumnId, column.Title);
            }
        }

        return null;
    }

    /// <summary>
    /// Applies a group definition to the grid state, keeping the observed grouping version in
    /// sync so the grid's own changes are not re-detected as external ones on the next pass.
    /// </summary>
    /// <param name="definition">The definition to apply, or null to clear grouping.</param>
    private void ApplyGroupDefinition(GroupDefinition? definition)
    {
        if (definition == null)
        {
            _gridState.Grouping.ClearGroup();
        }
        else
        {
            _gridState.Grouping.SetGroup(definition);
        }

        MarkGroupingApplied();
    }

    /// <summary>
    /// Records that the grid itself changed the grouping, so the next pass does not re-detect it
    /// as a change made from outside, and drops the render list built for the old shape.
    /// </summary>
    private void MarkGroupingApplied()
    {
        _lastGroupingVersion = _gridState.Grouping.Version;
        _groupedRenderItems = null;
        _needsDataRefresh = true;
    }

    /// <summary>
    /// Whether grouping can be applied in the grid's current data mode. Virtualized provider
    /// mode cannot group client-side, so the header menu's group action is suppressed there
    /// unless a <see cref="GroupedItemsProvider"/> supplies groups from the server.
    /// </summary>
    private bool SupportsGrouping => !IsVirtualizedProvider || GroupedItemsProvider != null;

    private bool CanGroupColumn(IDataGridColumn<TData> column) => column.Groupable && SupportsGrouping;

    private bool IsGroupedBy(string columnId) => _gridState.Grouping.IsGroupedBy(columnId);

    /// <summary>
    /// Gets the label for a grouping level: the column's title, or the column id when the column
    /// is not registered — which happens when grouping was restored from a snapshot taken against
    /// a different set of columns.
    /// </summary>
    private string GetGroupLevelTitle(string columnId)
    {
        if (_groupByColumnId == columnId && !string.IsNullOrEmpty(_groupByColumnTitle))
        {
            return _groupByColumnTitle;
        }

        foreach (var column in _columns)
        {
            if (column.ColumnId == columnId)
            {
                return column.Title ?? columnId;
            }
        }

        return columnId;
    }

    /// <summary>
    /// Wraps a header popup in a <see cref="DataGridPopupScope"/>, which holds its open state so
    /// opening it re-renders the scope rather than the grid. Built here rather than as a tag in
    /// markup because the scope is internal, and Razor only resolves public component tags.
    /// </summary>
    private RenderFragment PopupScope(RenderFragment<DataGridPopupState> popup) => builder =>
    {
        builder.OpenComponent<DataGridPopupScope>(0);
        builder.AddComponentParameter(1, nameof(DataGridPopupScope.CloseVersion), headerPopupCloseVersion);
        builder.AddComponentParameter(2, nameof(DataGridPopupScope.ChildContent), popup);
        builder.CloseComponent();
    };

    private async Task HandleGroupByColumnAsync(string columnId)
    {
        headerPopupCloseVersion++;
        await GroupByColumnAsync(columnId);
    }

    private async Task HandleUngroupColumnAsync(string columnId)
    {
        headerPopupCloseVersion++;
        await RemoveGroupByColumnAsync(columnId);
    }

    private async Task HandleAddGroupColumnAsync(string columnId)
    {
        headerPopupCloseVersion++;
        await AddGroupByColumnAsync(columnId);
    }

    /// <summary>
    /// Gets all registered columns (for child components like column visibility toggle).
    /// </summary>
    internal IReadOnlyList<IDataGridColumn<TData>> GetAllColumns() => _columns.AsReadOnly();

    private List<IDataGridColumn<TData>> GetVisibleColumns()
    {
        // Column components register in OnInitialized (during render), which runs
        // after ProcessDataAsync in OnParametersSetAsync. Ensure the column state
        // is initialized once columns have registered.
        InitializeColumnState();

        if (!columnStateInitialized)
        {
            var visible = _columns.Where(c => c.Visible).ToList();
            return PartitionByPinning(visible);
        }

        var visibleIds = _gridState.Columns.GetVisibleColumnIds();
        var columnMap = new Dictionary<string, IDataGridColumn<TData>>(_columns.Count);
        foreach (var col in _columns)
        {
            columnMap[col.ColumnId] = col;
        }

        var result = new List<IDataGridColumn<TData>>(visibleIds.Count);
        foreach (var id in visibleIds)
        {
            if (columnMap.TryGetValue(id, out var column))
            {
                result.Add(column);
            }
        }

        return PartitionByPinning(result);
    }

    /// <summary>
    /// Refreshes the cached visible columns, pin boundary IDs. Called once per render
    /// pass so that row rendering can reuse the result without recomputing per row.
    /// </summary>
    private void RefreshVisibleColumnsCache()
    {
        _cachedVisibleColumns = GetVisibleColumns();
        cellClassCache.Clear();
        pinnedStyleCache.Clear();
        rowClassCache = null;
        _cachedLastLeftId = _cachedVisibleColumns.LastOrDefault(c => c.Pinned == ColumnPinning.Left)?.ColumnId;
        _cachedFirstRightId = _cachedVisibleColumns.FirstOrDefault(c => c.Pinned == ColumnPinning.Right)?.ColumnId;
    }

    /// <summary>
    /// Reorders a list of columns so left-pinned come first, unpinned in the middle,
    /// and right-pinned come last. Preserves relative order within each group.
    /// </summary>
    private static List<IDataGridColumn<TData>> PartitionByPinning(List<IDataGridColumn<TData>> columns)
    {
        if (!columns.Any(c => c.Pinned != ColumnPinning.None))
        {
            return columns;
        }

        var leftPinned = new List<IDataGridColumn<TData>>();
        var unpinned = new List<IDataGridColumn<TData>>();
        var rightPinned = new List<IDataGridColumn<TData>>();

        foreach (var col in columns)
        {
            switch (col.Pinned)
            {
                case ColumnPinning.Left:
                    leftPinned.Add(col);
                    break;
                case ColumnPinning.Right:
                    rightPinned.Add(col);
                    break;
                default:
                    unpinned.Add(col);
                    break;
            }
        }

        var result = new List<IDataGridColumn<TData>>(columns.Count);
        result.AddRange(leftPinned);
        result.AddRange(unpinned);
        result.AddRange(rightPinned);
        return result;
    }

    private void InitializeGroupBy()
    {
        var compiled = GroupBy!.Compile();
        _groupByAccessor = item => compiled(item);

        // Unwrap boxing conversions (e.g., value-type member to object) so we can
        // reliably detect the underlying MemberExpression.
        var body = (Expression)GroupBy.Body;
        if (body is UnaryExpression unary &&
            (unary.NodeType == ExpressionType.Convert || unary.NodeType == ExpressionType.ConvertChecked))
        {
            body = unary.Operand;
        }

        if (body is MemberExpression member)
        {
            _groupByColumnId = member.Member.Name.ToLowerInvariant();
            _groupByColumnTitle = member.Member.Name;
        }
        else
        {
            _groupByColumnId = "group";
            _groupByColumnTitle = "Group";
        }

        _groupsCollapsedByDefault = GroupsCollapsedByDefault;
        _lastGroupBy = GroupBy;

        ApplyGroupDefinition(new GroupDefinition
        {
            ColumnId = _groupByColumnId,
            GroupSortDirection = SortDirection.Ascending
        });
    }

    /// <summary>
    /// Instructs the grid to re-read its data source and re-render.
    /// </summary>
    /// <remarks>
    /// Call this after mutating the <see cref="Items"/> collection in place — for example
    /// <c>List&lt;T&gt;.Add</c> or <c>Remove</c> — which the grid cannot detect by reference,
    /// or to force an <see cref="ItemsProvider"/> re-fetch. Collections implementing
    /// <see cref="INotifyCollectionChanged"/> are refreshed automatically and do not need this.
    /// </remarks>
    public async Task RefreshDataAsync()
    {
        _needsDataRefresh = false;
        await ProcessDataAsync();
        StateHasChanged();
    }

    /// <summary>
    /// Groups rows by the specified column, replacing any currently active grouping.
    /// </summary>
    /// <param name="columnId">The <see cref="IDataGridColumn{TData}.ColumnId"/> to group by.</param>
    /// <param name="direction">The direction group keys are ordered in. Default is ascending.</param>
    public async Task GroupByColumnAsync(string columnId, SortDirection direction = SortDirection.Ascending)
    {
        ArgumentException.ThrowIfNullOrEmpty(columnId);

        ApplyGroupDefinition(new GroupDefinition
        {
            ColumnId = columnId,
            GroupSortDirection = direction
        });

        await RefreshDataAsync();
        await NotifyStateChangedAsync();
    }

    /// <summary>
    /// Adds a grouping level inside the levels already active, so rows group by the existing
    /// columns first and then by this one.
    /// </summary>
    /// <remarks>
    /// Does nothing when the column already groups at some level. Collapsed state is cleared,
    /// because every path is now one level short of identifying a group.
    /// </remarks>
    /// <param name="columnId">The column to group by.</param>
    /// <param name="direction">The order the new level's groups appear in.</param>
    public async Task AddGroupByColumnAsync(string columnId, SortDirection direction = SortDirection.Ascending)
    {
        ArgumentException.ThrowIfNullOrEmpty(columnId);

        if (!_gridState.Grouping.AddGroup(new GroupDefinition
        {
            ColumnId = columnId,
            GroupSortDirection = direction
        }))
        {
            return;
        }

        MarkGroupingApplied();
        await RefreshDataAsync();
        await NotifyStateChangedAsync();
    }

    /// <summary>
    /// Removes one grouping level, leaving the others in order.
    /// </summary>
    /// <param name="columnId">The column to stop grouping by.</param>
    public async Task RemoveGroupByColumnAsync(string columnId)
    {
        ArgumentException.ThrowIfNullOrEmpty(columnId);

        if (!_gridState.Grouping.RemoveGroup(columnId))
        {
            return;
        }

        MarkGroupingApplied();
        await RefreshDataAsync();
        await NotifyStateChangedAsync();
    }

    /// <summary>
    /// Moves a grouping level to a different position, changing which column groups outermost.
    /// </summary>
    /// <param name="columnId">The column whose level should move.</param>
    /// <param name="newIndex">The zero-based position among the remaining levels.</param>
    public async Task MoveGroupByColumnAsync(string columnId, int newIndex)
    {
        ArgumentException.ThrowIfNullOrEmpty(columnId);

        if (!_gridState.Grouping.MoveGroup(columnId, newIndex))
        {
            return;
        }

        MarkGroupingApplied();
        await RefreshDataAsync();
        await NotifyStateChangedAsync();
    }

    /// <summary>
    /// Replaces every grouping level at once, outermost first.
    /// </summary>
    /// <param name="columnIds">The columns to group by, outermost first. Empty clears grouping.</param>
    /// <param name="direction">The order every level's groups appear in.</param>
    public async Task SetGroupingAsync(
        IEnumerable<string> columnIds, SortDirection direction = SortDirection.Ascending)
    {
        ArgumentNullException.ThrowIfNull(columnIds);

        _gridState.Grouping.SetGroups(columnIds.Select(id => new GroupDefinition
        {
            ColumnId = id,
            GroupSortDirection = direction
        }));

        MarkGroupingApplied();
        await RefreshDataAsync();
        await NotifyStateChangedAsync();
    }

    /// <summary>
    /// Clears any active grouping, returning the grid to flat rows.
    /// </summary>
    public async Task ClearGroupingAsync()
    {
        ApplyGroupDefinition(null);
        await RefreshDataAsync();
        await NotifyStateChangedAsync();
    }

    /// <summary>
    /// Keeps the column state's entry list in step with the registered columns.
    /// </summary>
    /// <remarks>
    /// Columns register from their own <c>OnInitialized</c>, and a column produced indirectly —
    /// by a wrapper component, or a fragment that only renders after an await — registers in a
    /// later render pass than the columns declared alongside it. The first pass to see any column
    /// initializes the state, and because
    /// <see cref="GetVisibleColumns"/> renders strictly what the state lists, every column
    /// arriving after that used to be dropped from the grid without a warning. Anything that
    /// arrives late is therefore merged into the existing state rather than ignored.
    /// </remarks>
    private void InitializeColumnState()
    {
        if (_columns.Count == 0)
        {
            return;
        }

        if (!columnStateInitialized)
        {
            _gridState.Columns.Initialize(_columns.Select(c => (c.ColumnId, c.Visible)));
            columnStateInitialized = true;
            columnStateSyncedVersion = _columnsVersion;
            return;
        }

        if (columnStateSyncedVersion == _columnsVersion)
        {
            return;
        }

        columnStateSyncedVersion = _columnsVersion;
        _gridState.Columns.SyncColumns(_columns.Select(c => (c.ColumnId, c.Visible)));
    }

    private async Task ProcessDataAsync()
    {
        InitializeColumnState();
        exportQuery = null;

        if (ItemsProvider != null)
        {
            // The provider only returns the requested page, so there is no full set to export.
            _exportRows = null;
            await LoadFromProviderAsync();
        }
        else if (Items != null)
        {
            ProcessInMemoryData();
        }
        else
        {
            _processedData = Array.Empty<TData>();
            _processedDataList = null;
            _exportRows = Array.Empty<TData>();
        }

        _stateVersion++;
    }

    private void ProcessInMemoryData()
    {
        var data = Items ?? Array.Empty<TData>();
        var columns = _columns.AsReadOnly();

        // Hierarchy mode: build index and flatten with per-level sort/filter
        if (IsHierarchyMode && _hierarchyManager != null)
        {
            ProcessHierarchicalData(data);
            return;
        }

        if (data is IQueryable<TData> queryable)
        {
            var filtered = ApplyColumnFilters(queryable);
            var sorted = filtered.ApplyMultiSort(
                _gridState.Sorting.Definitions, columns);

            var queryableGroupings = ResolveGroupings();

            // Search matches formatted display values and grouping needs the complete set.
            // Otherwise keep Count/Skip/Take on the provider (e.g. SQL), not on a List.
            if (!Virtualize && string.IsNullOrWhiteSpace(SearchText) && queryableGroupings.Count == 0)
            {
                _groupedRenderItems = null;
                _gridState.Pagination.TotalItems = filtered.Count();
                _processedData = sorted
                    .Skip(_gridState.Pagination.StartIndex)
                    .Take(_gridState.Pagination.PageSize)
                    .ToList();
                _allSortedData = Array.Empty<TData>();
                _exportRows = null;
                exportQuery = sorted;
                UpdateVirtualizationList();
                return;
            }

            var sortedList = ApplyGlobalSearch(sorted).ToList();

            if (queryableGroupings.Count > 0)
            {
                ProcessGroupedData(sortedList, queryableGroupings);
                return;
            }

            _groupedRenderItems = null;
            _gridState.Pagination.TotalItems = sortedList.Count;

            if (Virtualize)
            {
                _processedData = sortedList;
            }
            else
            {
                _processedData = sortedList
                    .Skip(_gridState.Pagination.StartIndex)
                    .Take(_gridState.Pagination.PageSize)
                    .ToList();
            }

            _allSortedData = Array.Empty<TData>();
            _exportRows = sortedList;
        }
        else
        {
            var filtered = ApplyColumnFilters(data);
            var sorted = filtered.ApplyMultiSort(
                _gridState.Sorting.Definitions, columns);

            var searched = ApplyGlobalSearch(sorted);
            var list = searched as IList<TData> ?? searched.ToList();

            if (ResolveGroupings() is { Count: > 0 } groupings)
            {
                ProcessGroupedData(list, groupings);
                return;
            }

            _groupedRenderItems = null;
            _allSortedData = list;
            _exportRows = list as IReadOnlyList<TData> ?? list.ToList();
            _gridState.Pagination.TotalItems = list.Count;

            if (Virtualize)
            {
                _processedData = list;
            }
            else
            {
                var start = Math.Min(_gridState.Pagination.StartIndex, list.Count);
                var take = Math.Min(_gridState.Pagination.PageSize, list.Count - start);

                if (list is List<TData> typedList && take > 0)
                {
                    _processedData = typedList.GetRange(start, take);
                }
                else if (take > 0)
                {
                    var result = new TData[take];
                    for (var i = 0; i < take; i++)
                    {
                        result[i] = list[start + i];
                    }

                    _processedData = result;
                }
                else
                {
                    _processedData = Array.Empty<TData>();
                }
            }
        }

        UpdateVirtualizationList();
    }

    /// <summary>
    /// Groups the rows into a tree, one level per active group definition, and flattens the part
    /// of that tree the current page shows.
    /// </summary>
    /// <remarks>
    /// A page boundary can land part-way through a subtree. Every open ancestor of the first row
    /// on a page is re-emitted at the top of that page, so a row never appears without the headers
    /// that say what it belongs to.
    /// </remarks>
    private void ProcessGroupedData(IList<TData> sortedData, IReadOnlyList<GroupResolution> groupings)
    {
        var levels = _gridState.Grouping.ActiveGroups;

        // Collapse-by-default only applies the first time, and only to the outermost level:
        // collapsing every level would hide the nesting the user just asked for.
        var isFirstProcess = _gridState.Grouping.CollapsedPaths.Count == 0
            && _groupsCollapsedByDefault
            && _groupedRenderItems == null;

        var roots = BuildGroupTree(sortedData, groupings, levels, GroupPath.Root, 0, isFirstProcess);

        _allSortedData = sortedData;
        _exportRows = sortedData as IReadOnlyList<TData> ?? sortedData.ToList();
        _allGroupPaths = CollectGroupPaths(roots);

        _gridState.Pagination.TotalItems = CountVisibleDataRows(roots);

        var window = Virtualize
            ? new GroupPageWindow(0, int.MaxValue)
            : new GroupPageWindow(
                _gridState.Pagination.StartIndex,
                // Saturating add: a page size large enough to mean "everything" would otherwise
                // overflow to a negative end and render no rows at all.
                (int)Math.Min(
                    int.MaxValue,
                    (long)_gridState.Pagination.StartIndex + _gridState.Pagination.PageSize));

        EmitGroups(roots, new List<DataGridGroupRow<TData>>(), window);

        _groupedRenderItems = window.RenderItems;
        _processedData = window.DataItems;

        UpdateVirtualizationList();
    }

    /// <summary>
    /// Builds one level of the group tree and recurses into the next, so each group carries every
    /// item beneath it and its aggregates roll up rather than counting only the leaf level.
    /// </summary>
    private List<DataGridGroupRow<TData>> BuildGroupTree(
        IList<TData> items,
        IReadOnlyList<GroupResolution> groupings,
        IReadOnlyList<GroupDefinition> levels,
        GroupPath parentPath,
        int depth,
        bool collapseOutermostByDefault)
    {
        var grouping = groupings[depth];
        var accessor = grouping.Accessor;

        var grouped = items.GroupBy(item => accessor(item)).ToList();

        grouped = depth < levels.Count && levels[depth].GroupSortDirection == SortDirection.Descending
            ? grouped.OrderByDescending(g => g.Key).ToList()
            : grouped.OrderBy(g => g.Key).ToList();

        var rows = new List<DataGridGroupRow<TData>>(grouped.Count);

        foreach (var group in grouped)
        {
            var groupItems = group.ToList();
            var groupKey = group.Key ?? "(empty)";
            var path = parentPath.Append(groupKey);

            if (collapseOutermostByDefault && depth == 0)
            {
                _gridState.Grouping.CollapseAll(new[] { path });
            }

            var children = depth + 1 < groupings.Count
                ? BuildGroupTree(groupItems, groupings, levels, path, depth + 1, false)
                : new List<DataGridGroupRow<TData>>();

            rows.Add(new DataGridGroupRow<TData>
            {
                Key = groupKey,
                Path = path,
                Depth = depth,
                ColumnId = grouping.ColumnId,
                ColumnTitle = grouping.Title,
                ItemCount = groupItems.Count,
                Items = groupItems,
                Children = children,
                Aggregates = ComputeAggregates(groupItems, _columns)
            });
        }

        return rows;
    }

    /// <summary>
    /// Counts the data rows a fully rendered grid would show. A collapsed group contributes none,
    /// including every group nested inside it.
    /// </summary>
    private int CountVisibleDataRows(IReadOnlyList<DataGridGroupRow<TData>> groups)
    {
        var total = 0;

        foreach (var group in groups)
        {
            if (_gridState.Grouping.IsCollapsed(group.Path))
            {
                continue;
            }

            total += group.Children.Count > 0
                ? CountVisibleDataRows(group.Children)
                : group.ItemCount;
        }

        return total;
    }

    /// <summary>
    /// Collects every group path in the tree, used by expand-all and collapse-all.
    /// </summary>
    private static List<GroupPath> CollectGroupPaths(IReadOnlyList<DataGridGroupRow<TData>> groups)
    {
        var paths = new List<GroupPath>();
        Collect(groups);
        return paths;

        void Collect(IReadOnlyList<DataGridGroupRow<TData>> level)
        {
            foreach (var group in level)
            {
                paths.Add(group.Path);
                Collect(group.Children);
            }
        }
    }

    /// <summary>
    /// The slice of data rows a page shows, and the render list being built for it.
    /// </summary>
    private sealed class GroupPageWindow
    {
        public GroupPageWindow(int pageStart, int pageEnd)
        {
            PageStart = pageStart;
            PageEnd = pageEnd;
        }

        public int PageStart { get; }

        public int PageEnd { get; }

        /// <summary>
        /// How many data rows the walk has passed, counting rows on earlier pages.
        /// </summary>
        public int DataIndex { get; set; }

        public List<DataGridRenderItem<TData>> RenderItems { get; } = new();

        public List<TData> DataItems { get; } = new();

        /// <summary>
        /// The group headers already written to this page, so an ancestor re-emitted for one row
        /// is not written again for the next.
        /// </summary>
        public HashSet<GroupPath> EmittedHeaders { get; } = new();
    }

    /// <summary>
    /// Walks the group tree in render order and writes the part of it that falls on the page.
    /// </summary>
    private void EmitGroups(
        IReadOnlyList<DataGridGroupRow<TData>> groups,
        List<DataGridGroupRow<TData>> chain,
        GroupPageWindow window)
    {
        foreach (var group in groups)
        {
            if (window.DataIndex >= window.PageEnd)
            {
                // Everything from here on is on a later page. Headers for it are re-emitted there.
                return;
            }

            chain.Add(group);

            if (_gridState.Grouping.IsCollapsed(group.Path))
            {
                // A collapsed group shows no rows, so it sits at the position of the row that
                // would have come next and does not advance the count.
                if (window.DataIndex >= window.PageStart && window.DataIndex < window.PageEnd)
                {
                    EmitChain(chain, window);
                }
            }
            else if (group.Children.Count > 0)
            {
                // The header is written by whichever descendant first lands on the page, which is
                // what re-emits it after a page break.
                EmitGroups(group.Children, chain, window);
            }
            else
            {
                EmitLeafGroup(group, chain, window);
            }

            chain.RemoveAt(chain.Count - 1);
        }
    }

    /// <summary>
    /// Writes the rows of an innermost group that fall on the page, preceded by its headers.
    /// </summary>
    private static void EmitLeafGroup(
        DataGridGroupRow<TData> group,
        List<DataGridGroupRow<TData>> chain,
        GroupPageWindow window)
    {
        var skip = Math.Max(0, window.PageStart - window.DataIndex);
        var take = Math.Min(group.ItemCount - skip, window.PageEnd - (window.DataIndex + skip));

        if (take > 0)
        {
            EmitChain(chain, window);

            for (var i = skip; i < skip + take; i++)
            {
                window.RenderItems.Add(
                    DataGridRenderItem<TData>.ForGroupedData(group.Items[i], group.Depth + 1));
                window.DataItems.Add(group.Items[i]);
            }
        }

        window.DataIndex += group.ItemCount;
    }

    /// <summary>
    /// Writes any header in the ancestor chain that this page has not shown yet.
    /// </summary>
    private static void EmitChain(List<DataGridGroupRow<TData>> chain, GroupPageWindow window)
    {
        foreach (var ancestor in chain)
        {
            if (window.EmittedHeaders.Add(ancestor.Path))
            {
                window.RenderItems.Add(DataGridRenderItem<TData>.ForGroup(ancestor));
            }
        }
    }

    private static Dictionary<string, AggregateResult> ComputeAggregates(
        IReadOnlyList<TData> items, IReadOnlyList<IDataGridColumn<TData>> columns)
    {
        var results = new Dictionary<string, AggregateResult>();

        foreach (var column in columns)
        {
            if (column.Aggregate == AggregateFunction.None)
            {
                continue;
            }

            var value = ComputeAggregate(items, column, column.Aggregate);
            var format = column.AggregateFormat;
            results[column.ColumnId] = new AggregateResult
            {
                Function = column.Aggregate,
                Value = value,
                ColumnId = column.ColumnId,
                Format = format
            };
        }

        return results;
    }

    private static object? ComputeAggregate(
        IReadOnlyList<TData> items, IDataGridColumn<TData> column, AggregateFunction function)
    {
        if (items.Count == 0)
        {
            return null;
        }

        if (function == AggregateFunction.Count)
        {
            return items.Count;
        }

        var values = new List<double>();
        foreach (var item in items)
        {
            var raw = column.GetRawValue(item);
            if (raw != null && TryConvertToDouble(raw, out var numericValue))
            {
                values.Add(numericValue);
            }
        }

        if (values.Count == 0)
        {
            return null;
        }

        return function switch
        {
            AggregateFunction.Sum => values.Sum(),
            AggregateFunction.Average => values.Average(),
            AggregateFunction.Min => values.Min(),
            AggregateFunction.Max => values.Max(),
            _ => null
        };
    }

    private static bool TryConvertToDouble(object value, out double result)
    {
        try
        {
            result = Convert.ToDouble(value, System.Globalization.CultureInfo.InvariantCulture);
            return true;
        }
        catch
        {
            result = 0;
            return false;
        }
    }

    /// <summary>
    /// Bridge between Blazor's <see cref="Microsoft.AspNetCore.Components.Web.Virtualization.ItemsProviderRequest"/>
    /// and BlazorBlueprint's <see cref="DataGridRequest"/>. Called by the Virtualize component as the user scrolls.
    /// </summary>
    private async ValueTask<Microsoft.AspNetCore.Components.Web.Virtualization.ItemsProviderResult<TData>> VirtualItemsProviderAsync(
        Microsoft.AspNetCore.Components.Web.Virtualization.ItemsProviderRequest request)
    {
        // Grouping is not supported in virtualized provider mode without a GroupedItemsProvider.
        // With one, this path is not used at all: the grid renders from _groupedRenderItems.
        if (_gridState.Grouping.ActiveGroup != null && GroupedItemsProvider == null)
        {
            if (!_virtualGroupingWarned)
            {
                _virtualGroupingWarned = true;
                DataGridLog.GroupingUnsupportedInVirtualizedProvider(
                    Logger, _gridState.Grouping.ActiveGroup.ColumnId);
            }

            return new Microsoft.AspNetCore.Components.Web.Virtualization.ItemsProviderResult<TData>(
                Array.Empty<TData>(), 0);
        }

        var aggregateColumns = _columns
            .Where(c => c.Aggregate != AggregateFunction.None)
            .Select(c => c.ColumnId)
            .ToList();

        var dataGridRequest = new DataGridRequest
        {
            SortDefinitions = _gridState.Sorting.Definitions,
            StartIndex = request.StartIndex,
            Count = request.Count,
            CancellationToken = request.CancellationToken,
            Filters = _gridState.Filtering.Filters,
            GroupDefinition = _gridState.Grouping.ActiveGroup,
            AggregateColumns = aggregateColumns.Count > 0 ? aggregateColumns : null,
            SearchText = SearchText
        };

        var result = await ItemsProvider!(dataGridRequest);

        // Update pagination total for info display (e.g., "Showing X of Y")
        _gridState.Pagination.TotalItems = result.TotalItemCount;

        return new Microsoft.AspNetCore.Components.Web.Virtualization.ItemsProviderResult<TData>(
            result.Items, result.TotalItemCount);
    }

    private void UpdateVirtualizationList()
    {
        if (Virtualize)
        {
            if (_processedDataList == null || !ReferenceEquals(_lastProcessedData, _processedData))
            {
                _processedDataList = _processedData as List<TData> ?? _processedData.ToList();
                _lastProcessedData = _processedData;
            }

            if (_groupedRenderItems != null)
            {
                if (_groupedRenderItemsList == null || !ReferenceEquals(_lastGroupedRenderItems, _groupedRenderItems))
                {
                    _groupedRenderItemsList = _groupedRenderItems;
                    _lastGroupedRenderItems = _groupedRenderItems;
                }
            }
            else
            {
                _groupedRenderItemsList = null;
                _lastGroupedRenderItems = null;
            }
        }
        else
        {
            _processedDataList = null;
            _lastProcessedData = null;
            _groupedRenderItemsList = null;
            _lastGroupedRenderItems = null;
        }
    }

    // --- Hierarchy support ---

    private bool IsHierarchyMode =>
        ItemValueSelector != null && (ChildrenSelector != null || ParentValueSelector != null);

    private void InitializeHierarchy()
    {
        if (ItemValueSelector == null)
        {
            return;
        }

        _hierarchyManager = new HierarchyManager<TData>(ItemValueSelector, Logger);

        if (LoadChildren != null || LoadChildrenPaged != null)
        {
            _lazyChildLoader = new LazyChildLoader<TData>();
        }

        _hierarchyInitialized = true;
    }

    private void ProcessHierarchicalData(IEnumerable<TData> data)
    {
        var manager = _hierarchyManager!;

        // Build the index from data
        if (ChildrenSelector != null)
        {
            manager.BuildFromNested(data, ChildrenSelector);
        }
        else if (ParentValueSelector != null)
        {
            manager.BuildFromFlat(data, ParentValueSelector);
        }

        // Add lazily loaded children back into the index
        if (_lazyChildLoader != null)
        {
            foreach (var rootItem in manager.GetRootItems())
            {
                ReIndexLazyChildren(manager, rootItem);
            }
        }

        // Apply default expansion only on first process
        if (!_defaultExpansionApplied && ExpandedNodes == null)
        {
            _defaultExpansionApplied = true;
            if (DefaultExpandAll)
            {
                _expandedNodes = manager.GetExpandAllValues();
            }
            else if (DefaultExpandDepth.HasValue)
            {
                _expandedNodes = manager.GetExpandToDepthValues(DefaultExpandDepth.Value);
            }
        }

        // Build sort comparator from active sort definitions
        Comparison<TData>? sortComparison = null;
        if (_gridState.Sorting.Definitions.Count > 0)
        {
            sortComparison = BuildSortComparison();
        }

        // Build filter predicate from active column filters and/or external ItemFilter
        Func<TData, bool>? filterPredicate = null;
        var columnFilter = _gridState.Filtering.HasFilters ? BuildFilterPredicate() : null;

        if (columnFilter != null && ItemFilter != null)
        {
            filterPredicate = item => columnFilter(item) && ItemFilter(item);
        }
        else
        {
            filterPredicate = columnFilter ?? ItemFilter;
        }

        // Only auto-expand ancestors when the filter actually changes,
        // not on every reprocess (which would override manual collapse).
        var filterChanged = _filterVersion != _lastAppliedFilterVersion;
        _lastAppliedFilterVersion = _filterVersion;

        if (filterPredicate != null && filterChanged)
        {
            // Count matches first — if the filter matches everything (e.g., an incomplete
            // FilterBuilder condition with no value entered yet), it's effectively a no-op
            // and we should not auto-expand the entire tree.
            var totalCount = manager.Count;
            var matchCount = 0;
            var matchingItems = new List<(TData item, string value)>();

            foreach (var item in GetAllIndexedItems(manager))
            {
                if (filterPredicate(item))
                {
                    matchCount++;
                    matchingItems.Add((item, ItemValueSelector!(item)));
                }
            }

            var isSelectiveFilter = matchCount < totalCount;

            if (isSelectiveFilter)
            {
                // Save pre-filter state on first filter application
                if (_preFilterExpandedNodes == null)
                {
                    _preFilterExpandedNodes = new HashSet<string>(_expandedNodes);
                }

                // Reset to pre-filter state before expanding for new filter
                _expandedNodes = new HashSet<string>(_preFilterExpandedNodes);

                // Auto-expand ancestors of matching items so results are visible
                foreach (var (_, value) in matchingItems)
                {
                    manager.ExpandAncestorsOf(value, _expandedNodes);
                }
            }
            else if (_preFilterExpandedNodes != null)
            {
                // Filter matches everything — restore pre-filter state
                _expandedNodes = _preFilterExpandedNodes;
                _preFilterExpandedNodes = null;
            }
        }
        else if (filterPredicate == null && _preFilterExpandedNodes != null)
        {
            // Restore pre-filter expansion state when filter is cleared
            _expandedNodes = _preFilterExpandedNodes;
            _preFilterExpandedNodes = null;
        }

        // For large datasets, auto-switch to ShowMatchedOnly when filtering
        // to prevent ShowMatchedSubtree from exploding the visible row count
        // (e.g., matching a VP would expose their entire org subtree).
        var effectiveFilterMode = HierarchyFilterMode;
        if (filterPredicate != null
            && effectiveFilterMode == HierarchyFilterMode.ShowMatchedSubtree
            && HierarchyLargeDatasetThreshold > 0
            && manager.Count > HierarchyLargeDatasetThreshold)
        {
            effectiveFilterMode = HierarchyFilterMode.ShowMatchedOnly;
        }

        // Flatten the hierarchy
        var flatResult = manager.Flatten(
            _expandedNodes,
            sortComparison,
            filterPredicate,
            ChildPageSize,
            _childPageIndexes,
            HasChildrenPredicate,
            effectiveFilterMode);

        // Every visible data row across all pages, in the order the tree renders them. Child pager
        // rows are not data, so they are left out of the export.
        _exportRows = flatResult
            .Where(r => !r.IsChildPagerRow)
            .Select(r => r.Item)
            .ToList();

        // Build render items with hierarchy metadata, applying pagination.
        // When a filter is active, paginate by total visible rows to prevent
        // a single root with thousands of expanded descendants from rendering
        // on one page. Without a filter, paginate by root items as before.
        var renderItems = new List<DataGridRenderItem<TData>>(flatResult.Count);
        var pageStart = _gridState.Pagination.StartIndex;
        var pageSize = _gridState.Pagination.PageSize;
        var paginateByVisibleRows = filterPredicate != null;

        if (paginateByVisibleRows)
        {
            // Count total visible data rows (excluding child pager rows)
            var totalVisibleRows = 0;
            foreach (var r in flatResult)
            {
                if (!r.IsChildPagerRow)
                {
                    totalVisibleRows++;
                }
            }
            _gridState.Pagination.TotalItems = totalVisibleRows;

            // Slice the flat list by visible row index
            var visibleIndex = 0;
            foreach (var r in flatResult)
            {
                if (r.IsChildPagerRow)
                {
                    // Include child pager rows if the surrounding rows are in range
                    if (renderItems.Count > 0 && visibleIndex > pageStart)
                    {
                        renderItems.Add(DataGridRenderItem<TData>.ForChildPager(
                            r.Depth, r.ParentValue!, r.ChildPageIndex, r.TotalChildren));
                    }
                    continue;
                }

                if (visibleIndex >= pageStart && visibleIndex < pageStart + pageSize)
                {
                    renderItems.Add(DataGridRenderItem<TData>.ForHierarchyData(
                        r.Item, r.Depth, r.HasChildren, r.IsExpanded, r.MatchesFilter));
                }

                visibleIndex++;

                if (visibleIndex >= pageStart + pageSize)
                {
                    break;
                }
            }
        }
        else
        {
            // Normal mode: paginate by root items, including all their descendants
            var rootCount = 0;
            foreach (var r in flatResult)
            {
                if (r.Depth == 0 && !r.IsChildPagerRow)
                {
                    rootCount++;
                }
            }
            _gridState.Pagination.TotalItems = rootCount;

            var rootIndex = 0;
            var includeDescendants = false;

            foreach (var r in flatResult)
            {
                if (r.Depth == 0 && !r.IsChildPagerRow)
                {
                    includeDescendants = rootIndex >= pageStart && rootIndex < pageStart + pageSize;
                    rootIndex++;
                }

                if (!includeDescendants)
                {
                    continue;
                }

                if (r.IsChildPagerRow)
                {
                    renderItems.Add(DataGridRenderItem<TData>.ForChildPager(
                        r.Depth, r.ParentValue!, r.ChildPageIndex, r.TotalChildren));
                }
                else
                {
                    renderItems.Add(DataGridRenderItem<TData>.ForHierarchyData(
                        r.Item, r.Depth, r.HasChildren, r.IsExpanded, r.MatchesFilter));
                }
            }
        }

        _groupedRenderItems = renderItems;
        _processedData = renderItems
            .Where(ri => ri.IsDataRow && ri.Item != null)
            .Select(ri => ri.Item!)
            .ToList();

        UpdateVirtualizationList();
    }

    private void ReIndexLazyChildren(HierarchyManager<TData> manager, TData item)
    {
        var value = ItemValueSelector!(item);
        var cached = _lazyChildLoader!.GetCachedChildren(value);
        if (cached != null)
        {
            manager.AddChildren(value, cached, ChildrenSelector);

            // Recurse into loaded children
            foreach (var child in cached)
            {
                ReIndexLazyChildren(manager, child);
            }
        }
    }

    private static IEnumerable<TData> GetAllIndexedItems(HierarchyManager<TData> manager) =>
        manager.GetAllItems();

    private Comparison<TData> BuildSortComparison()
    {
        var definitions = _gridState.Sorting.Definitions;
        var columns = _columns.AsReadOnly();

        return (a, b) =>
        {
            foreach (var def in definitions)
            {
                var column = columns.FirstOrDefault(c => c.ColumnId == def.ColumnId);
                if (column == null)
                {
                    continue;
                }

                var comparison = column.Compare(a, b);
                if (def.Direction == SortDirection.Descending)
                {
                    comparison = -comparison;
                }

                if (comparison != 0)
                {
                    return comparison;
                }
            }
            return 0;
        };
    }

    private Func<TData, bool>? BuildFilterPredicate()
    {
        var filters = _gridState.Filtering.Filters;
        if (filters.Count == 0)
        {
            return null;
        }

        var columnFilters = new List<(IDataGridColumn<TData> Column, FilterCondition Condition)>();
        foreach (var (columnId, condition) in filters)
        {
            var column = _columns.FirstOrDefault(c => c.ColumnId == columnId);
            if (column != null)
            {
                columnFilters.Add((column, condition));
            }
        }

        if (columnFilters.Count == 0)
        {
            return null;
        }

        return item =>
        {
            foreach (var (column, condition) in columnFilters)
            {
                var value = column.GetSortAndFilterValue(item);
                if (!EvaluateFilter(value, condition))
                {
                    return false;
                }
            }
            return true;
        };
    }

    private static bool EvaluateFilter(object? value, FilterCondition condition)
    {
        var valueStr = value?.ToString() ?? "";
        var filterValueStr = condition.Value?.ToString() ?? "";

        return condition.Operator switch
        {
            FilterOperator.Contains => valueStr.Contains(filterValueStr, StringComparison.OrdinalIgnoreCase),
            FilterOperator.NotContains => !valueStr.Contains(filterValueStr, StringComparison.OrdinalIgnoreCase),
            FilterOperator.Equals => valueStr.Equals(filterValueStr, StringComparison.OrdinalIgnoreCase),
            FilterOperator.NotEquals => !valueStr.Equals(filterValueStr, StringComparison.OrdinalIgnoreCase),
            FilterOperator.StartsWith => valueStr.StartsWith(filterValueStr, StringComparison.OrdinalIgnoreCase),
            FilterOperator.EndsWith => valueStr.EndsWith(filterValueStr, StringComparison.OrdinalIgnoreCase),
            FilterOperator.GreaterThan => CompareValues(value, condition.Value) > 0,
            FilterOperator.GreaterOrEqual => CompareValues(value, condition.Value) >= 0,
            FilterOperator.LessThan => CompareValues(value, condition.Value) < 0,
            FilterOperator.LessOrEqual => CompareValues(value, condition.Value) <= 0,
            FilterOperator.IsEmpty => string.IsNullOrEmpty(valueStr),
            FilterOperator.IsNotEmpty => !string.IsNullOrEmpty(valueStr),
            FilterOperator.In => EvaluateIn(value, condition.Value, true),
            FilterOperator.NotIn => EvaluateIn(value, condition.Value, false),
            _ => true
        };
    }

    private static bool EvaluateIn(object? rawValue, object? filterValue, bool contains)
    {
        if (filterValue is not IEnumerable<string> values)
        {
            return contains;
        }

        var valueList = values as IList<string> ?? values.ToList();
        if (valueList.Count == 0)
        {
            return contains;
        }

        var itemValue = rawValue?.ToString() ?? "";
        var isIn = valueList.Any(v => string.Equals(v, itemValue, StringComparison.OrdinalIgnoreCase));
        return contains ? isIn : !isIn;
    }

    private static int CompareValues(object? a, object? b)
    {
        if (a == null && b == null)
        {
            return 0;
        }
        if (a == null)
        {
            return -1;
        }
        if (b == null)
        {
            return 1;
        }

        if (a is IComparable comparableA)
        {
            if (a.GetType() == b.GetType())
            {
                return comparableA.CompareTo(b);
            }

            if (b is string bStr && a is not string)
            {
                try
                {
                    var converted = Convert.ChangeType(bStr, a.GetType(), System.Globalization.CultureInfo.InvariantCulture);
                    return comparableA.CompareTo(converted);
                }
                catch (Exception ex) when (ex is InvalidCastException or FormatException or OverflowException)
                {
                    return string.Compare(a.ToString(), b.ToString(), StringComparison.OrdinalIgnoreCase);
                }
            }

            try
            {
                return comparableA.CompareTo(b);
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidCastException)
            {
                return string.Compare(a.ToString(), b.ToString(), StringComparison.OrdinalIgnoreCase);
            }
        }

        return string.Compare(a.ToString(), b.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    internal async Task HandleHierarchyNodeToggle(TData item)
    {
        if (ItemValueSelector == null)
        {
            return;
        }

        var value = ItemValueSelector(item);

        if (_expandedNodes.Remove(value))
        {
            // Collapsed
            await OnNodeCollapse.InvokeAsync(item);
        }
        else
        {
            // Expand
            _expandedNodes.Add(value);

            // Lazy load children if needed
            if (_lazyChildLoader != null && _hierarchyManager != null &&
                !_hierarchyManager.HasChildren(value))
            {
                if (LoadChildren != null)
                {
                    try
                    {
                        var children = await _lazyChildLoader.LoadAsync(value, item, LoadChildren);
                        _hierarchyManager.AddChildren(value, children, ChildrenSelector);
                    }
                    catch
                    {
                        // Error state is tracked by LazyChildLoader
                    }
                }
                else if (LoadChildrenPaged != null && ChildPageSize.HasValue)
                {
                    try
                    {
                        var pageResult = await _lazyChildLoader.LoadPageAsync(
                            value, item, 0, ChildPageSize.Value, LoadChildrenPaged);
                        _hierarchyManager.AddChildren(value, pageResult.Items, ChildrenSelector);
                    }
                    catch
                    {
                        // Error state is tracked by LazyChildLoader
                    }
                }
            }

            await OnNodeExpand.InvokeAsync(item);
        }

        // Notify controlled state
        if (ExpandedNodesChanged.HasDelegate)
        {
            await ExpandedNodesChanged.InvokeAsync(_expandedNodes);
        }

        _needsDataRefresh = true;
        await ProcessDataAsync();
        StateHasChanged();
    }

    internal async Task HandleChildPageChange(string parentValue, int newPageIndex)
    {
        _childPageIndexes[parentValue] = newPageIndex;

        // For paged lazy loading, load the new page
        if (LoadChildrenPaged != null && ChildPageSize.HasValue && _lazyChildLoader != null && _hierarchyManager != null)
        {
            var parentItem = _hierarchyManager.GetItemByValue(parentValue);
            if (parentItem != null)
            {
                try
                {
                    var skip = newPageIndex * ChildPageSize.Value;
                    var pageResult = await _lazyChildLoader.LoadPageAsync(
                        parentValue, parentItem, skip, ChildPageSize.Value, LoadChildrenPaged);
                    _hierarchyManager.AddChildren(parentValue, pageResult.Items, ChildrenSelector);
                }
                catch
                {
                    // Error state tracked by LazyChildLoader
                }
            }
        }

        _needsDataRefresh = true;
        await ProcessDataAsync();
        StateHasChanged();
    }

    /// <summary>
    /// Gets whether the grid is currently in hierarchy mode.
    /// </summary>
    internal bool IsInHierarchyMode => IsHierarchyMode;

    /// <summary>
    /// Gets the hierarchy column registered with the grid.
    /// </summary>
    internal IDataGridColumn<TData>? HierarchyColumn => _hierarchyColumn;

    /// <summary>
    /// Gets whether the expand column has detail rows configured.
    /// </summary>
    internal bool HasDetailRows => _expandColumn?.DetailRows != null;

    /// <summary>
    /// Gets the detail rows template from the expand column.
    /// </summary>
    internal RenderFragment<TData>? ExpandColumnDetailRows => _expandColumn?.DetailRows;

    /// <summary>
    /// Gets the cached visible columns for detail row rendering.
    /// </summary>
    internal IReadOnlyList<IDataGridColumn<TData>> VisibleColumnsForDetailRow => _cachedVisibleColumns;

    /// <summary>
    /// Computes the CSS class for a detail row cell.
    /// </summary>
    internal string ComputeDetailCellClass(IDataGridColumn<TData> column)
    {
        var isSelectColumn = column.ColumnId == "__select";
        var isExpandColumn = column.ColumnId == "__expand";
        var isLastLeft = column.ColumnId == _cachedLastLeftId;
        var isFirstRight = column.ColumnId == _cachedFirstRightId;
        return GetCellClass(column, isSelectColumn, isExpandColumn, isLastLeft, isFirstRight);
    }

    /// <summary>
    /// Computes the pinned style for a detail row cell.
    /// </summary>
    internal string? ComputeDetailPinnedStyle(IDataGridColumn<TData> column) =>
        GetPinnedStyle(column, _cachedVisibleColumns);

    /// <summary>
    /// Computes the stacked-layout label for a detail row cell.
    /// </summary>
    internal string? ComputeDetailMobileLabel(IDataGridColumn<TData> column) => GetMobileLabel(column);

    /// <summary>
    /// Computes whether a detail row cell is hidden in the stacked layout.
    /// </summary>
    internal string? ComputeDetailHideOnMobile(IDataGridColumn<TData> column) => GetHideOnMobileAttribute(column);

    /// <summary>
    /// Registers a column as the hierarchy toggle column.
    /// </summary>
    internal void RegisterHierarchyColumn(IDataGridColumn<TData> column)
    {
        if (_hierarchyColumn != null)
        {
            throw new InvalidOperationException(
                "Only one BbDataGridHierarchyColumn is allowed per DataGrid.");
        }
        _hierarchyColumn = column;
        StateHasChanged();
    }

    /// <summary>
    /// Gets the lazy child loader for checking loading/error state.
    /// </summary>
    internal LazyChildLoader<TData>? LazyLoader => _lazyChildLoader;

    /// <summary>
    /// Gets whether all expandable nodes are currently expanded.
    /// </summary>
    public bool IsAllExpanded =>
        _hierarchyManager != null &&
        _expandedNodes.Count > 0 &&
        _expandedNodes.IsSupersetOf(_hierarchyManager.GetExpandAllValues());

    /// <summary>
    /// Expands all hierarchy nodes programmatically.
    /// </summary>
    public async Task ExpandAllAsync()
    {
        if (_hierarchyManager == null)
        {
            return;
        }

        _expandedNodes = _hierarchyManager.GetExpandAllValues();

        if (OnExpandAll.HasDelegate)
        {
            await OnExpandAll.InvokeAsync();
        }

        if (ExpandedNodesChanged.HasDelegate)
        {
            await ExpandedNodesChanged.InvokeAsync(_expandedNodes);
        }

        _needsDataRefresh = true;
        await ProcessDataAsync();
        StateHasChanged();
    }

    /// <summary>
    /// Collapses all hierarchy nodes programmatically.
    /// </summary>
    public async Task CollapseAllAsync()
    {
        _expandedNodes.Clear();

        if (OnCollapseAll.HasDelegate)
        {
            await OnCollapseAll.InvokeAsync();
        }

        if (ExpandedNodesChanged.HasDelegate)
        {
            await ExpandedNodesChanged.InvokeAsync(_expandedNodes);
        }

        _needsDataRefresh = true;
        await ProcessDataAsync();
        StateHasChanged();
    }

    internal async Task ToggleExpandAllAsync()
    {
        if (IsAllExpanded)
        {
            await CollapseAllAsync();
        }
        else
        {
            await ExpandAllAsync();
        }
    }

    private async Task LoadFromProviderAsync()
    {
        var groupings = ResolveGroupings();

        // Grouping served from the server is the one case where a virtualized provider grid does
        // not let Virtualize drive loading: those rows come from GroupedItemsProvider and render
        // from _groupedRenderItems, which only the code below fills. Returning early for every
        // virtualized grid is what left a grouped one completely empty — VirtualItemsProviderAsync
        // refuses to serve a grouped request, and nothing else ever ran.
        var serverGrouped = groupings.Count > 0 && GroupedItemsProvider != null;

        // In virtualized provider mode, the Virtualize component drives data loading.
        // Refresh it so it re-queries with the current sort/filter state.
        if (IsVirtualizedProvider && !serverGrouped)
        {
            // Ungrouping has to drop the render list built for the grouped shape, or the grid
            // keeps showing the old group headers.
            _groupedRenderItems = null;
            _groupedRenderItemsList = null;
            _lastGroupedRenderItems = null;

            if (_virtualizeRef != null)
            {
                await _virtualizeRef.RefreshDataAsync();
            }

            return;
        }

        var oldCts = _loadCts;
        oldCts?.Cancel();
        oldCts?.Dispose();
        _loadCts = new CancellationTokenSource();
        var token = _loadCts.Token;

        try
        {
            var aggregateColumns = _columns
                .Where(c => c.Aggregate != AggregateFunction.None)
                .Select(c => c.ColumnId)
                .ToList();

            var providerGroupings = groupings;

            // When grouping client-side from a flat provider, fetch all items so
            // ProcessGroupedData can correctly paginate across groups.
            var isClientSideGrouping = providerGroupings.Count > 0 && GroupedItemsProvider == null;

            var request = new DataGridRequest
            {
                SortDefinitions = _gridState.Sorting.Definitions,
                StartIndex = (Virtualize || isClientSideGrouping) ? 0 : _gridState.Pagination.StartIndex,
                Count = (Virtualize || isClientSideGrouping) ? null : _gridState.Pagination.PageSize,
                CancellationToken = token,
                Filters = _gridState.Filtering.Filters,
                GroupDefinition = _gridState.Grouping.ActiveGroup,
                GroupDefinitions = _gridState.Grouping.ActiveGroups,
                AggregateColumns = aggregateColumns.Count > 0 ? aggregateColumns : null,
                SearchText = SearchText
            };

            // Use grouped provider when grouping is active and provider is available
            if (providerGroupings.Count > 0 && GroupedItemsProvider != null)
            {
                var groupedResult = await GroupedItemsProvider(request);

                if (!token.IsCancellationRequested)
                {
                    BuildRenderItemsFromGroupedResult(groupedResult, providerGroupings);
                }
            }
            else
            {
                var result = await ItemsProvider!(request);

                if (!token.IsCancellationRequested)
                {
                    if (providerGroupings.Count > 0)
                    {
                        // Group client-side from flat provider results
                        var items = result.Items as IList<TData> ?? result.Items.ToList();
                        ProcessGroupedData(items, providerGroupings);
                    }
                    else
                    {
                        _groupedRenderItems = null;
                        _processedData = result.Items;
                        _gridState.Pagination.TotalItems = result.TotalItemCount;
                        UpdateVirtualizationList();
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Expected when a new request supersedes the previous
        }
    }

    /// <summary>
    /// Turns a server-grouped result into the render list.
    /// </summary>
    /// <remarks>
    /// The wire shape stays flat: one entry per innermost group, each carrying its full key path.
    /// That is what <c>GROUP BY a, b</c> already returns, so a provider projects straight from a
    /// query instead of reshaping the result into a tree. The ancestor headers are rebuilt here
    /// from the paths, and a header is written once however many innermost groups sit under it.
    /// <para>
    /// The server has already paged, so the result is rendered whole rather than sliced again.
    /// </para>
    /// </remarks>
    private void BuildRenderItemsFromGroupedResult(
        DataGridGroupedResult<TData> groupedResult, IReadOnlyList<GroupResolution> groupings)
    {
        var allRenderItems = new List<DataGridRenderItem<TData>>();
        var allDataItems = new List<TData>();
        var emittedHeaders = new HashSet<GroupPath>();
        var allPaths = new List<GroupPath>();

        foreach (var group in groupedResult.Groups)
        {
            var items = group.Items.ToList();
            var keys = ResolveGroupKeyPath(group);

            // Write any ancestor header this result has not shown yet, outermost first.
            var path = GroupPath.Root;
            var hiddenByCollapse = false;

            for (var depth = 0; depth < keys.Count; depth++)
            {
                path = path.Append(keys[depth]);

                if (hiddenByCollapse)
                {
                    continue;
                }

                if (emittedHeaders.Add(path))
                {
                    allPaths.Add(path);

                    var level = depth < groupings.Count ? groupings[depth] : groupings[^1];
                    allRenderItems.Add(DataGridRenderItem<TData>.ForGroup(new DataGridGroupRow<TData>
                    {
                        Key = keys[depth],
                        Path = path,
                        Depth = depth,
                        ColumnId = level.ColumnId,
                        ColumnTitle = level.Title,
                        ItemCount = depth == keys.Count - 1
                            ? (group.ItemCount > 0 ? group.ItemCount : items.Count)
                            : items.Count,
                        Items = items,
                        Aggregates = depth == keys.Count - 1
                            ? group.Aggregates ?? new Dictionary<string, AggregateResult>()
                            : new Dictionary<string, AggregateResult>()
                    }));
                }

                if (_gridState.Grouping.IsCollapsed(path))
                {
                    hiddenByCollapse = true;
                }
            }

            if (hiddenByCollapse)
            {
                continue;
            }

            foreach (var item in items)
            {
                allRenderItems.Add(DataGridRenderItem<TData>.ForGroupedData(item, keys.Count));
                allDataItems.Add(item);
            }
        }

        _allGroupPaths = allPaths;
        _gridState.Pagination.TotalItems = groupedResult.TotalItemCount;
        _groupedRenderItems = allRenderItems;
        _processedData = allDataItems;
        _exportRows = null;
        UpdateVirtualizationList();
    }

    /// <summary>
    /// Gets the ordered keys for a server-supplied group, falling back to its single
    /// <see cref="DataGridGroupResult{TData}.Key"/> when no path was given.
    /// </summary>
    private static IReadOnlyList<object?> ResolveGroupKeyPath(DataGridGroupResult<TData> group)
    {
        if (group.KeyPath is { Count: > 0 } path)
        {
            return path.Select(k => k ?? "(empty)").ToList();
        }

        return new object?[] { group.Key ?? "(empty)" };
    }

    private async Task NotifyStateChangedAsync()
    {
        if (StateChanged.HasDelegate)
        {
            await StateChanged.InvokeAsync(EffectiveState);
        }
    }

    private async Task HandleSortChange(IReadOnlyList<SortDefinition> definitions)
    {
        await ProcessDataAsync();

        if (OnSort.HasDelegate)
        {
            await OnSort.InvokeAsync(definitions);
        }

        await NotifyStateChangedAsync();
        StateHasChanged();
    }

    /// <summary>
    /// Handles a column filter being applied or cleared.
    /// Updates state, resets pagination, reprocesses data, and fires OnFilter.
    /// </summary>
    internal async Task HandleColumnFilterChanged(string columnId, FilterCondition? condition)
    {
        headerPopupCloseVersion++;
        _filterVersion++;
        _gridState.Filtering.SetFilter(columnId, condition);
        _gridState.Pagination.GoToPage(1);
        await ProcessDataAsync();

        if (OnFilter.HasDelegate)
        {
            await OnFilter.InvokeAsync(_gridState.Filtering.Filters);
        }

        await NotifyStateChangedAsync();
        StateHasChanged();
    }

    /// <summary>
    /// Clears all column filters, reprocesses data, and fires OnFilter.
    /// </summary>
    public async Task ClearAllFiltersAsync()
    {
        _filterVersion++;
        _gridState.Filtering.ClearAll();
        _gridState.Pagination.GoToPage(1);
        await ProcessDataAsync();

        if (OnFilter.HasDelegate)
        {
            await OnFilter.InvokeAsync(_gridState.Filtering.Filters);
        }

        await NotifyStateChangedAsync();
        StateHasChanged();
    }

    private IQueryable<TData> ApplyColumnFilters(IQueryable<TData> queryable)
    {
        if (!_gridState.Filtering.HasFilters)
        {
            return queryable;
        }

        var columnMap = new Dictionary<string, IDataGridColumn<TData>>(_columns.Count);
        foreach (var col in _columns)
        {
            columnMap[col.ColumnId] = col;
        }

        foreach (var (columnId, condition) in _gridState.Filtering.Filters)
        {
            if (!columnMap.TryGetValue(columnId, out var column) || !column.Filterable)
            {
                continue;
            }

            // A column with its own sort/filter selector filters on the value it displays, so the
            // predicate is built from that projection rather than from the column's property.
            var selector = column.GetSortAndFilterExpression();
            if (selector != null)
            {
                queryable = queryable.Where(
                    condition.ToExpressionForSelector<TData>(selector, GetFilterFieldTypeForColumn(column)));
                continue;
            }

            var field = GetFilterFieldForColumn(column);
            if (field == null)
            {
                continue;
            }

            var filterDef = new FilterDefinition
            {
                Conditions = new List<FilterCondition> { condition }
            };

            var expression = filterDef.ToExpression<TData>(new[] { field });
            queryable = queryable.Where(expression);
        }

        return queryable;
    }

    /// <summary>
    /// Applies a search term the input has already debounced.
    /// </summary>
    /// <remarks>
    /// The delay lives in the browser, not here: the search <see cref="BbInput"/> runs in
    /// <see cref="UpdateTiming.Debounced"/> mode with <see cref="SearchDebounceMs"/> as its
    /// interval, so this is called once per typing pause with the settled text. It used to hold
    /// its own <c>Task.Delay</c>, which never ran on time because the input was left in the
    /// default OnChange mode and so only reported on blur or Enter (#543).
    /// </remarks>
    private async Task HandleSearchInput(string? value)
    {
        _searchInputValue = value;

        SearchText = string.IsNullOrWhiteSpace(value) ? null : value;
        await SearchTextChanged.InvokeAsync(SearchText);

        _gridState.Pagination.CurrentPage = 1;
        await ProcessDataAsync();
        StateHasChanged();
    }

    private IEnumerable<TData> ApplyGlobalSearch(IEnumerable<TData> data)
    {
        if (string.IsNullOrWhiteSpace(SearchText))
        {
            return data;
        }

        var searchText = SearchText.Trim();
        var searchableColumns = _columns.Where(c => c.Filterable).ToList();

        if (searchableColumns.Count == 0)
        {
            return data;
        }

        return data.Where(item =>
        {
            foreach (var column in searchableColumns)
            {
                // Check formatted value (e.g., "$113,876")
                var value = column.GetValue(item);
                if (value != null)
                {
                    var str = value.ToString();
                    if (str != null && str.Contains(searchText, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }

                // Also check raw value (e.g., 113876) for numeric/date columns with formatting
                var rawValue = column.GetRawValue(item);
                if (rawValue != null && !ReferenceEquals(rawValue, value))
                {
                    var rawStr = rawValue.ToString();
                    if (rawStr != null && rawStr.Contains(searchText, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }

                // And the sort/filter value, which for a template column is the label the user
                // actually reads — searching for it should find the row.
                if (column.GetSortAndFilterExpression() != null)
                {
                    var displayValue = column.GetSortAndFilterValue(item);
                    var displayStr = displayValue?.ToString();
                    if (displayStr != null && displayStr.Contains(searchText, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }

            return false;
        });
    }

    private IEnumerable<TData> ApplyColumnFilters(IEnumerable<TData> data)
    {
        if (!_gridState.Filtering.HasFilters)
        {
            return data;
        }

        var columnMap = new Dictionary<string, IDataGridColumn<TData>>(_columns.Count);
        foreach (var col in _columns)
        {
            columnMap[col.ColumnId] = col;
        }

        foreach (var (columnId, condition) in _gridState.Filtering.Filters)
        {
            if (!columnMap.TryGetValue(columnId, out var column) || !column.Filterable)
            {
                continue;
            }

            // A column with its own sort/filter selector filters on the value it displays, so the
            // condition is tested against that projection rather than against a reflected property.
            if (column.GetSortAndFilterExpression() != null)
            {
                var selectorColumn = column;
                var selectorCondition = condition;
                var selectorFieldType = GetFilterFieldTypeForColumn(column);
                data = data.Where(item =>
                    selectorCondition.MatchesValue(selectorColumn.GetSortAndFilterValue(item), selectorFieldType));
                continue;
            }

            var field = GetFilterFieldForColumn(column);
            if (field == null)
            {
                continue;
            }

            var filterDef = new FilterDefinition
            {
                Conditions = new List<FilterCondition> { condition }
            };

            var predicate = filterDef.ToFunc<TData>(new[] { field });
            data = data.Where(predicate);
        }

        return data;
    }

    /// <summary>
    /// Gets the filter field type for a column, or null when the column does not declare one.
    /// Used to pick whole-day semantics for date comparisons.
    /// </summary>
    private static FilterFieldType? GetFilterFieldTypeForColumn(IDataGridColumn<TData> column) =>
        column is IFilterableColumn filterable ? filterable.GetFilterFieldType() : null;

    private static FilterField? GetFilterFieldForColumn(IDataGridColumn<TData> column)
    {
        if (column is not IFilterableColumn filterable)
        {
            return null;
        }

        return new FilterField
        {
            Name = filterable.GetFilterFieldName(),
            Label = column.Title ?? column.ColumnId,
            Type = filterable.GetFilterFieldType(),
            Options = filterable.GetFilterOptions()
        };
    }

    private async Task HandleSelectionChange(IReadOnlyCollection<TData> selectedItems)
    {
        _stateVersion++;

        if (SelectedItemsChanged.HasDelegate)
        {
            await SelectedItemsChanged.InvokeAsync(selectedItems);
        }

        await NotifyStateChangedAsync();
        StateHasChanged();
    }

    private async Task HandleSelectAllChanged(bool isChecked)
    {
        if (!isChecked)
        {
            // In current-page scope the header only governs the current page, so unchecking it
            // deselects this page's rows and leaves selections on other pages intact.
            if (SelectAllScope == DataGridSelectAllScope.CurrentPage)
            {
                await HandleDeselectCurrentPage();
            }
            else
            {
                await HandleClearSelection();
            }
            return;
        }

        if (ShouldShowSelectAllPrompt())
        {
            _selectAllDropdownOpen = true;
            StateHasChanged();
            return;
        }

        await HandleSelectAllOnCurrentPage();
    }

    private async Task HandleDeselectCurrentPage()
    {
        _gridState.Selection.DeselectAll(_processedData);
        _selectAllDropdownOpen = false;
        _stateVersion++;

        if (SelectedItemsChanged.HasDelegate)
        {
            await SelectedItemsChanged.InvokeAsync(_gridState.Selection.SelectedItems);
        }

        await NotifyStateChangedAsync();
        StateHasChanged();
    }

    private async Task HandleSelectAllOnCurrentPage()
    {
        foreach (var item in _processedData)
        {
            _gridState.Selection.Select(item);
        }

        _selectAllDropdownOpen = false;
        _stateVersion++;

        if (SelectedItemsChanged.HasDelegate)
        {
            await SelectedItemsChanged.InvokeAsync(_gridState.Selection.SelectedItems);
        }

        await NotifyStateChangedAsync();
        StateHasChanged();
    }

    private async Task HandleSelectOnlyCurrentPage()
    {
        // From the multi-page menu, "select all on this page" is an exclusive choice: it replaces the
        // entire selection (including rows on other pages) with just the current page's rows. This is
        // distinct from the additive current-page header checkbox used by DataGridSelectAllScope.CurrentPage.
        _gridState.Selection.Clear();
        _gridState.Selection.SelectAll(_processedData);

        _selectAllDropdownOpen = false;
        _stateVersion++;

        if (SelectedItemsChanged.HasDelegate)
        {
            await SelectedItemsChanged.InvokeAsync(_gridState.Selection.SelectedItems);
        }

        await NotifyStateChangedAsync();
        StateHasChanged();
    }

    private async Task HandleSelectAllItems()
    {
        foreach (var item in _allSortedData)
        {
            _gridState.Selection.Select(item);
        }

        _selectAllDropdownOpen = false;
        _stateVersion++;

        if (SelectedItemsChanged.HasDelegate)
        {
            await SelectedItemsChanged.InvokeAsync(_gridState.Selection.SelectedItems);
        }

        await NotifyStateChangedAsync();
        StateHasChanged();
    }

    private async Task HandleClearSelection()
    {
        _gridState.Selection.Clear();
        _selectAllDropdownOpen = false;
        _stateVersion++;

        if (SelectedItemsChanged.HasDelegate)
        {
            await SelectedItemsChanged.InvokeAsync(_gridState.Selection.SelectedItems);
        }

        await NotifyStateChangedAsync();
        StateHasChanged();
    }

    /// <summary>
    /// Handles column visibility change from the toggle component.
    /// </summary>
    internal async Task HandleColumnVisibilityChangedAsync(string columnId, bool visible)
    {
        _gridState.Columns.SetVisibility(columnId, visible);
        _stateVersion++;
        await NotifyStateChangedAsync();
        StateHasChanged();
    }

    /// <summary>
    /// Called from JS when a column resize drag completes.
    /// Receives all column widths to commit to state at once.
    /// </summary>
    /// <param name="resizedColumnId">The column the user dragged.</param>
    /// <param name="widths">Every width the drag settled on, keyed by column ID.</param>
    /// <remarks>
    /// A reported width that is not a width is refused rather than stored: no drag can mean "zero
    /// wide", and storing the zero left the column drawn at zero pixels across a reload. Refusing
    /// it leaves the column as it was, which is what repairs state that already carries one.
    /// </remarks>
    [JSInvokable]
    public async Task OnResizeCompleted(string resizedColumnId, Dictionary<string, double> widths)
    {
        foreach (var (colId, widthPx) in widths)
        {
            if (!DataGridColumnWidth.IsUsablePixels(widthPx))
            {
                continue;
            }

            _gridState.Columns.SetWidth(colId, DataGridColumnWidth.FormatPixels(widthPx));
        }

        _stateVersion++;

        if (OnColumnResize.HasDelegate)
        {
            // What the state accepted, not what the drag reported: a refused width must not reach
            // a consumer that persists it.
            await OnColumnResize.InvokeAsync(
                (resizedColumnId, _gridState.Columns.GetWidth(resizedColumnId) ?? string.Empty));
        }

        await NotifyStateChangedAsync();
        StateHasChanged();
    }

    /// <summary>
    /// Called from JS when a column is dropped onto another header cell during a reorder drag.
    /// </summary>
    /// <param name="columnId">The column being dragged.</param>
    /// <param name="targetColumnId">The column whose header cell received the drop.</param>
    /// <param name="placeAfter">
    /// True when the pointer was released on the right half of the target (drop after it),
    /// false for the left half (drop before it).
    /// </param>
    /// <remarks>
    /// <para>
    /// This method is the single owner of the conversion from a drop gesture into a
    /// <see cref="DataGridColumnState"/> position. Keep it that way: the JS layer deliberately
    /// reports only <em>which</em> column was dropped on and on <em>which side</em> of it, never a
    /// positional index. A header-cell index cannot be translated safely, because the header row is
    /// not a one-to-one view of the column order — hidden columns have no header cell at all, and
    /// pinned columns are re-partitioned to the edges of the row by
    /// <c>PartitionByPinning</c> regardless of their stored order.
    /// </para>
    /// <para>
    /// <see cref="DataGridColumnState.ReorderColumn"/> has remove-then-insert semantics: the dragged
    /// column is lifted out of the order first, and its <c>newIndex</c> argument is the insertion
    /// point in what remains. The index is therefore resolved here against the entry list with the
    /// dragged column already excluded. Resolving it against a list that still contained the dragged
    /// column is what made rightward drags land one position too far to the right (issue #434).
    /// </para>
    /// </remarks>
    [JSInvokable]
    public async Task OnColumnReordered(string columnId, string targetColumnId, bool placeAfter)
    {
        if (string.IsNullOrEmpty(columnId) || columnId == targetColumnId)
        {
            return;
        }

        // The order the columns will be in once the dragged one is lifted out.
        var remaining = _gridState.Columns.Entries
            .Where(e => e.ColumnId != columnId)
            .OrderBy(e => e.Order)
            .Select(e => e.ColumnId)
            .ToList();

        var targetIndex = remaining.IndexOf(targetColumnId);
        if (targetIndex < 0)
        {
            return;
        }

        var newIndex = placeAfter ? targetIndex + 1 : targetIndex;

        _gridState.Columns.ReorderColumn(columnId, newIndex);
        _stateVersion++;

        if (OnColumnReorder.HasDelegate)
        {
            await OnColumnReorder.InvokeAsync((columnId, newIndex));
        }

        await NotifyStateChangedAsync();
        StateHasChanged();
    }

    private DataGridSelectAllScope SelectAllScope =>
        _columns.OfType<BbDataGridSelectColumn<TData>>().FirstOrDefault()?.SelectAllScope
            ?? DataGridSelectAllScope.Prompt;

    private bool ShouldShowSelectAllPrompt() =>
        SelectAllScope == DataGridSelectAllScope.Prompt
        && _allSortedData.Any()
        && _gridState.Pagination.TotalItems > _processedData.Count();

    private async Task HandleRowSelectionChanged(TData item, bool isChecked)
    {
        if (isChecked)
        {
            _gridState.Selection.Select(item);
        }
        else
        {
            _gridState.Selection.Deselect(item);
        }

        // A checkbox click moves the anchor, so a following Shift+Click extends from the row the
        // user last acted on rather than from wherever the anchor happened to be.
        _gridState.Selection.Anchor = item;

        if (HierarchySelectionMode == HierarchySelectionMode.Cascade
            && IsHierarchyMode && _hierarchyManager != null && ItemValueSelector != null)
        {
            var value = ItemValueSelector(item);
            CascadeSelectionToDescendants(value, isChecked);
            UpdateAncestorSelection(value);
        }

        _stateVersion++;

        if (SelectedItemsChanged.HasDelegate)
        {
            await SelectedItemsChanged.InvokeAsync(_gridState.Selection.SelectedItems);
        }

        await NotifyStateChangedAsync();
        StateHasChanged();
    }

    private void CascadeSelectionToDescendants(string value, bool select)
    {
        if (_hierarchyManager == null)
        {
            return;
        }

        var descendantValues = _hierarchyManager.GetAllDescendantValues(value);
        foreach (var dv in descendantValues)
        {
            var descendant = _hierarchyManager.GetItemByValue(dv);
            if (descendant != null)
            {
                if (select)
                {
                    _gridState.Selection.Select(descendant);
                }
                else
                {
                    _gridState.Selection.Deselect(descendant);
                }
            }
        }
    }

    private void UpdateAncestorSelection(string value)
    {
        if (_hierarchyManager == null)
        {
            return;
        }

        var ancestors = _hierarchyManager.GetAncestorValues(value);
        foreach (var ancestorValue in ancestors)
        {
            var ancestor = _hierarchyManager.GetItemByValue(ancestorValue);
            if (ancestor == null)
            {
                continue;
            }

            var childValues = _hierarchyManager.GetDirectChildValues(ancestorValue);
            var allSelected = childValues.Count > 0 && childValues.All(cv =>
            {
                var child = _hierarchyManager.GetItemByValue(cv);
                return child != null && _gridState.Selection.IsSelected(child);
            });

            if (allSelected)
            {
                _gridState.Selection.Select(ancestor);
            }
            else
            {
                _gridState.Selection.Deselect(ancestor);
            }
        }
    }

    private bool IsHierarchyItemIndeterminate(TData item)
    {
        if (HierarchySelectionMode != HierarchySelectionMode.Cascade
            || _hierarchyManager == null || ItemValueSelector == null)
        {
            return false;
        }

        var value = ItemValueSelector(item);
        if (!_hierarchyManager.HasChildren(value))
        {
            return false;
        }

        if (_gridState.Selection.IsSelected(item))
        {
            return false;
        }

        var descendantValues = _hierarchyManager.GetAllDescendantValues(value);
        return descendantValues.Any(dv =>
        {
            var desc = _hierarchyManager.GetItemByValue(dv);
            return desc != null && _gridState.Selection.IsSelected(desc);
        });
    }

    internal async Task HandleGroupToggle(DataGridGroupRow<TData> groupRow)
    {
        // Keyed by the full path, so collapsing "Active" under Sales leaves "Active" under
        // Support alone.
        var path = groupRow.Path;
        var wasCollapsed = _gridState.Grouping.IsCollapsed(path);
        _gridState.Grouping.Toggle(path);

        // Reprocess to rebuild the flattened render items
        await ProcessDataAsync();

        if (wasCollapsed)
        {
            if (OnGroupExpand.HasDelegate)
            {
                await OnGroupExpand.InvokeAsync(groupRow);
            }
        }
        else
        {
            if (OnGroupCollapse.HasDelegate)
            {
                await OnGroupCollapse.InvokeAsync(groupRow);
            }
        }

        _stateVersion++;
        await NotifyStateChangedAsync();
        StateHasChanged();
    }

    /// <summary>
    /// Expands all groups, showing their data rows.
    /// </summary>
    public async Task ExpandAllGroups()
    {
        _gridState.Grouping.ExpandAll();
        await ProcessDataAsync();
        StateHasChanged();
    }

    /// <summary>
    /// Collapses all groups, hiding their data rows.
    /// </summary>
    public async Task CollapseAllGroups()
    {
        if (_allGroupPaths == null || _allGroupPaths.Count == 0)
        {
            return;
        }

        _gridState.Grouping.CollapseAll(_allGroupPaths);
        await ProcessDataAsync();
        StateHasChanged();
    }

    internal async Task HandleRowExpandToggle(TData item)
    {
        var wasExpanded = _gridState.Expanded.IsExpanded(item);
        _gridState.Expanded.Toggle(item);
        _stateVersion++;

        if (wasExpanded)
        {
            if (OnRowCollapse.HasDelegate)
            {
                await OnRowCollapse.InvokeAsync(item);
            }
        }
        else
        {
            if (OnRowExpand.HasDelegate)
            {
                await OnRowExpand.InvokeAsync(item);
            }
        }

        await NotifyStateChangedAsync();
        StateHasChanged();
    }

    /// <summary>
    /// Gets the visible columns that hold data, dropping the select, expand and edit columns.
    /// Those three are controls, so they have nothing to export and nothing to group by.
    /// </summary>
    private List<IDataGridColumn<TData>> GetVisibleDataColumns() =>
        GetVisibleColumns()
            .Where(c => c.ColumnId is not ("__select" or "__expand" or BbDataGridEditColumn<TData>.EditColumnId))
            .ToList();

    private async Task HandleRowClick(TData item)
    {
        if (OnRowClick.HasDelegate)
        {
            await OnRowClick.InvokeAsync(item);
        }

        if (EditOnRowClick && EditMode != DataGridEditMode.None && !IsEditing(item))
        {
            await StartEditAsync(item);
        }
    }

    private async Task HandleRowContextMenu((TData Item, double ClientX, double ClientY) args)
    {
        contextMenuItem = args.Item;

        if (rowContextMenu != null)
        {
            await rowContextMenu.OpenAt(args.ClientX, args.ClientY);
        }
    }

    /// <summary>
    /// Gets the item currently being edited, or null when no row is in edit.
    /// </summary>
    public TData? EditingItem => _editingItem;

    /// <summary>
    /// Gets whether a given row is the one currently being edited.
    /// </summary>
    /// <param name="item">The row to check.</param>
    /// <returns>True when that row is in edit.</returns>
    public bool IsEditing(TData item) => _editingItem != null && SameRow(_editingItem, item);

    /// <summary>
    /// Compares two rows the way the rest of the grid does: by <see cref="ItemKey"/> when one is
    /// supplied, so a row re-materialized by a data refresh is still recognised, and by reference
    /// otherwise.
    /// </summary>
    private bool SameRow(TData left, TData right)
    {
        if (ReferenceEquals(left, right))
        {
            return true;
        }

        return ItemKey != null && Equals(ItemKey(left), ItemKey(right));
    }

    /// <summary>
    /// Puts a row into edit, committing any row already being edited.
    /// </summary>
    /// <remarks>
    /// Does nothing when <see cref="EditMode"/> is <see cref="DataGridEditMode.None"/>. The item's
    /// current values are recorded first, so <see cref="CancelEditAsync"/> can put them back.
    /// </remarks>
    /// <param name="item">The row to edit.</param>
    public async Task StartEditAsync(TData item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (UsesEditBuffer)
        {
            var column = _columns.Find(c => c.Visible && c.EditTemplate != null);
            if (column != null)
            {
                await StartCellEditAsync(item, column.ColumnId);
            }
            return;
        }

        if (EditMode == DataGridEditMode.None)
        {
            return;
        }

        if (_editingItem != null)
        {
            // Moving to another row commits the one being left, which is what a user who clicks
            // straight onto the next row means. A failed commit keeps them where they were.
            if (!await CommitEditAsync())
            {
                return;
            }
        }

        _editingItem = item;
        _editSnapshot = DataGridRowSnapshot<TData>.Capture(item);
        _editContext = new EditContext(item);
        _stateVersion++;
        StateHasChanged();
    }

    /// <summary>
    /// Commits the row being edited and closes it.
    /// </summary>
    /// <remarks>
    /// Validates the item first through its own <see cref="EditContext"/>, so
    /// <c>DataAnnotations</c> on the model apply unchanged. A row that fails validation stays open.
    /// <see cref="OnRowCommit"/> can also keep it open by setting
    /// <see cref="DataGridRowCommitContext{TData}.Cancel"/>.
    /// </remarks>
    /// <returns>True when the row closed.</returns>
    public async Task<bool> CommitEditAsync()
    {
        if (UsesEditBuffer)
        {
            return await CommitBufferedCellAsync();
        }

        if (_editingItem == null)
        {
            return true;
        }

        if (_editContext != null && !_editContext.Validate())
        {
            StateHasChanged();
            return false;
        }

        var item = _editingItem;

        if (OnRowCommit.HasDelegate)
        {
            var context = new DataGridRowCommitContext<TData> { Item = item };
            await OnRowCommit.InvokeAsync(context);

            if (context.Cancel)
            {
                StateHasChanged();
                return false;
            }
        }

        ClearEditState();

        // The edited values may change where the row sorts, which group it belongs to, or whether
        // it still passes the filters, so the pass is redone rather than only re-rendered.
        await RefreshDataAsync();
        StateHasChanged();
        return true;
    }

    /// <summary>
    /// Discards the row's edits, putting the values it held when editing started back on it, and
    /// closes the row.
    /// </summary>
    public async Task CancelEditAsync()
    {
        if (savingEdits)
        {
            return;
        }

        if (_editingItem == null)
        {
            return;
        }

        var item = _editingItem;
        if (UsesEditBuffer)
        {
            if (EditMode == DataGridEditMode.Cell || !cellHadDraft)
            {
                editBuffer?.Discard(item);
            }
            else if (cellCheckpoint != null && editModel != null)
            {
                DataGridRowSnapshot<TData>.Capture(cellCheckpoint).ApplyTo(editModel);
            }
        }
        else
        {
            _editSnapshot?.Restore();
        }
        ClearEditState();

        if (OnRowCancel.HasDelegate)
        {
            await OnRowCancel.InvokeAsync(item);
        }

        await RefreshDataAsync();
        StateHasChanged();
    }

    private void ClearEditState()
    {
        pendingFocusId = returnFocusId;
        returnFocusId = null;
        editValidation?.Dispose();
        editValidation = null;
        editModel = null;
        cellCheckpoint = null;
        editingColumnId = null;
        editError = null;
        _editingItem = null;
        _editSnapshot = null;
        _editContext = null;
        _stateVersion++;
    }

    /// <summary>
    /// Gets whether a cell should render its edit template rather than its value.
    /// </summary>
    private bool ShouldRenderEditor(IDataGridColumn<TData> column, TData item) =>
        EditMode != DataGridEditMode.None && column.EditTemplate != null && IsEditing(item)
        && (!UsesEditBuffer || editingColumnId == column.ColumnId);

    /// <summary>
    /// Builds the CSV for the current rows and downloads it in the browser.
    /// </summary>
    /// <remarks>
    /// Exports what the user sees: the rows that survive the current filters, search and sort,
    /// in the visible columns, in their current order, using each column's display value. A
    /// column with a sort-and-filter selector exports that value, so a cell showing <c>Active</c>
    /// exports <c>Active</c> and not the key behind it.
    /// <para>
    /// <see cref="ExportScope"/> chooses between every filtered row and just the page on screen.
    /// A paged <see cref="IQueryable{T}"/> source is queried for all matching rows when the
    /// export is requested; keep its query provider alive until then. An <see cref="ItemsProvider"/>
    /// only holds the page it fetched, so it exports that page and logs a warning the first time.
    /// </para>
    /// </remarks>
    /// <returns>The CSV text that was downloaded.</returns>
    public async Task<string> ExportToCsvAsync()
    {
        var csv = BuildCsv();
        await DownloadCsvAsync(csv);

        if (OnExport.HasDelegate)
        {
            await OnExport.InvokeAsync(csv);
        }

        return csv;
    }

    /// <summary>
    /// Builds the CSV for the current rows without downloading it.
    /// </summary>
    /// <remarks>
    /// Use this to write the file somewhere other than the browser — a server-side store, an
    /// email attachment — or to assert on the output in a test.
    /// </remarks>
    /// <returns>The CSV text.</returns>
    public string BuildCsv() =>
        DataGridCsvWriter.Write(GetExportRows(), GetExportColumns(), ExportDelimiter);

    /// <summary>
    /// Gets the columns the export writes: the visible data columns in their current order,
    /// without the select and expand columns, which hold no data.
    /// </summary>
    private List<IDataGridColumn<TData>> GetExportColumns() => GetVisibleDataColumns();

    /// <summary>
    /// Gets the rows the export writes.
    /// </summary>
    private IReadOnlyList<TData> GetExportRows()
    {
        if (ExportScope == DataGridExportScope.CurrentPage)
        {
            return CurrentPageRows();
        }

        if (_exportRows != null)
        {
            return _exportRows;
        }

        if (exportQuery != null)
        {
            return exportQuery.ToList();
        }

        // An ItemsProvider only returned the page that was asked for, so that is all there is to
        // export. Say so once rather than silently handing back a short file.
        if (ItemsProvider != null && !warnedAboutProviderExportScope)
        {
            warnedAboutProviderExportScope = true;
            DataGridLog.ExportLimitedToLoadedPage(Logger);
        }

        return CurrentPageRows();
    }

    private IReadOnlyList<TData> CurrentPageRows() =>
        _processedData as IReadOnlyList<TData> ?? _processedData.ToList();

    private async Task DownloadCsvAsync(string csv)
    {
        var fileName = ExportFileName;
        if (string.IsNullOrWhiteSpace(fileName))
        {
            fileName = "export.csv";
        }
        else if (!fileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
        {
            fileName += ".csv";
        }

        try
        {
            downloadModule ??= await JsModules.GetAsync(Js, "./_content/BlazorBlueprint.Components/js/file-download.js");

            // The byte-order mark is what makes Excel read the file as UTF-8 rather than as the
            // local codepage, which is why accented names arrive mangled without it.
            await downloadModule.InvokeVoidAsync(
                "downloadText", fileName, "\uFEFF" + csv, "text/csv;charset=utf-8");
        }
        catch (Exception ex) when (ex is JSDisconnectedException or JSException or TaskCanceledException or ObjectDisposedException)
        {
            // No browser to download into — prerendering, or a circuit that has gone away.
        }
    }

    private async Task<bool> CopyToClipboardAsync(string text)
    {
        try
        {
            clipboardModule ??= await JsModules.GetAsync(Js, "./_content/BlazorBlueprint.Components/js/clipboard.js");
            return await clipboardModule.InvokeAsync<bool>("copyToClipboard", text);
        }
        catch
        {
            return false;
        }
    }

    private async Task HandlePageChanged(int page)
    {
        _gridState.Pagination.GoToPage(page);
        await ProcessDataAsync();
        await NotifyStateChangedAsync();
        StateHasChanged();
    }

    private async Task HandlePageSizeChanged(int pageSize)
    {
        _gridState.Pagination.PageSize = pageSize;
        await ProcessDataAsync();
        await NotifyStateChangedAsync();
        StateHasChanged();
    }

    private bool IsAllSelected() =>
        _processedData.Any() && _gridState.Selection.AreAllSelected(_processedData);

    private bool IsSomeSelected() =>
        _gridState.Selection.AreSomeSelected(_processedData);

    /// <summary>
    /// Replaces the selection when the <see cref="SelectedItems"/> parameter holds a collection
    /// the grid has not seen. The grid reports its own selection as one live collection, so a
    /// bound parent hands that same instance back and nothing is replaced.
    /// </summary>
    private void ApplySelectedItemsParameter()
    {
        if (ReferenceEquals(SelectedItems, lastSelectedItemsParameter))
        {
            return;
        }

        lastSelectedItemsParameter = SelectedItems;

        var selection = _gridState.Selection;
        if (SelectedItems == null || ReferenceEquals(SelectedItems, selection.SelectedItems))
        {
            return;
        }

        var incoming = SelectedItems.Where(item => item != null).ToList();
        var anchor = selection.Anchor;

        selection.Clear();
        foreach (var item in incoming)
        {
            selection.Select(item);
        }

        if (anchor != null && selection.IsSelected(anchor))
        {
            selection.Anchor = anchor;
        }

        _stateVersion++;
    }

    private void ApplyItemKeyComparer()
    {
        _lastItemKey = ItemKey;
        EffectiveState.SetItemKey(ItemKey);
    }

    private SelectionMode GetPrimitiveSelectionMode() => SelectionMode switch
    {
        DataTableSelectionMode.Single => Primitives.Table.SelectionMode.Single,
        DataTableSelectionMode.Multiple => Primitives.Table.SelectionMode.Multiple,
        _ => Primitives.Table.SelectionMode.None
    };

    private bool HasTableFixed() =>
        Resizable || _columns.Any(c => c.Pinned != ColumnPinning.None);

    /// <summary>
    /// Computes the accessible name for a column's header cell, returning null when the cell
    /// should keep being named from its own rendered content.
    /// </summary>
    /// <remarks>
    /// A header cell has no <c>aria-label</c> by default, so assistive technology names it from
    /// its content — which is exactly right for the default header, where the content is the
    /// column's title text. A <c>HeaderTemplate</c> replaces that text with arbitrary markup, and
    /// the case the template exists to serve — an icon on its own — contributes no text at all,
    /// leaving the column silently unnamed. So the title is supplied as an explicit label only
    /// when a template is in play and a title is actually available to fall back to.
    /// <para>
    /// Because <c>aria-label</c> overrides content rather than adding to it, a template that does
    /// render its own text is announced as <c>Title</c> rather than as that text. That is
    /// deliberate: <c>Title</c> is already the canonical name for the column everywhere else in
    /// the grid — the column chooser, the column menu, the filter and group-by labels — so the
    /// header now agrees with them instead of drifting. It also means a template that already
    /// carries hand-written screen-reader-only text is announced once, not twice.
    /// </para>
    /// </remarks>
    private static string? GetHeaderAriaLabel(IDataGridColumn<TData> column) =>
        column.HeaderTemplate != null && !string.IsNullOrWhiteSpace(column.Title)
            ? column.Title
            : null;

    private string GetHeaderCellClass(IDataGridColumn<TData> column, bool isSelectColumn,
        bool isExpandColumn, bool isLastLeft, bool isFirstRight)
    {
        var baseClass = "bb:h-12 bb:px-4 bb:text-start bb:align-middle bb:font-medium bb:text-muted-foreground";

        var pinnedClass = "";
        if (column.Pinned != ColumnPinning.None)
        {
            var zClass = StickyHeader ? "bb:z-30" : "bb:z-10";
            pinnedClass = zClass;
        }

        var separatorClass = "";
        if (isLastLeft)
        {
            separatorClass = "bb:border-e bb:border-border";
        }
        else if (isFirstRight)
        {
            separatorClass = "bb:border-s bb:border-border";
        }

        if (isSelectColumn || isExpandColumn)
        {
            // column.HeaderClass last so callers can override the baked-in width/padding
            // (e.g. compact select column). cn() is tailwind-merge, so later classes win.
            return ClassNames.cn(baseClass, "bb:w-12", pinnedClass, separatorClass, column.HeaderClass);
        }

        var needsGroup = column.Sortable || column.Filterable || (Reorderable && column.Reorderable);
        var sortClass = column.Sortable ? "bb:cursor-pointer bb:select-none" : "";
        var groupClass = needsGroup ? "bb:group/header" : "";
        var needsRelative = (Resizable && column.Resizable) || (Reorderable && column.Reorderable);
        var positionClass = needsRelative ? "bb:relative" : "";
        var overflowClass = HasTableFixed() ? "bb:overflow-hidden" : "";

        return ClassNames.cn(baseClass, sortClass, groupClass, positionClass, overflowClass,
            pinnedClass, separatorClass, column.HeaderClass);
    }

    /// <summary>
    /// Gets the columns that have aggregate results for a given group, in visible order.
    /// Used to render per-column aggregate cells in the group header row.
    /// </summary>
    private IReadOnlyList<IDataGridColumn<TData>> GetGroupAggregateColumns(DataGridGroupRow<TData> group)
    {
        if (group.Aggregates.Count == 0)
        {
            return Array.Empty<IDataGridColumn<TData>>();
        }

        return _cachedVisibleColumns
            .Where(c => group.Aggregates.ContainsKey(c.ColumnId))
            .ToList();
    }

    /// <summary>
    /// Computes how many columns the group label cell should span — all visible columns
    /// minus those occupied by per-column aggregate cells.
    /// </summary>
    private int GetGroupLabelColSpan(DataGridGroupRow<TData> group)
    {
        var aggregateColumnCount = group.Aggregates.Count == 0
            ? 0
            : _cachedVisibleColumns.Count(c => group.Aggregates.ContainsKey(c.ColumnId));

        return Math.Max(1, _cachedVisibleColumns.Count - aggregateColumnCount);
    }

    /// <summary>
    /// The class for a body cell. Everything but <c>CellClassFunc</c> is the same for every row of
    /// a column, so that part is merged once per render and reused; only a cell whose
    /// <c>CellClassFunc</c> returns a class for its row is merged on its own.
    /// </summary>
    private string GetCellClass(IDataGridColumn<TData> column, bool isSelectColumn,
        bool isExpandColumn, bool isLastLeft, bool isFirstRight, TData? item = null)
    {
        if (!isSelectColumn && !isExpandColumn && item != null && column.CellClassFunc != null)
        {
            var perItemClass = column.CellClassFunc(item);
            if (!string.IsNullOrWhiteSpace(perItemClass))
            {
                return BuildCellClass(column, isSelectColumn, isExpandColumn, isLastLeft, isFirstRight, perItemClass);
            }
        }

        if (!cellClassCache.TryGetValue(column, out var cached))
        {
            cached = BuildCellClass(column, isSelectColumn, isExpandColumn, isLastLeft, isFirstRight, null);
            cellClassCache[column] = cached;
        }

        return cached;
    }

    private string BuildCellClass(IDataGridColumn<TData> column, bool isSelectColumn,
        bool isExpandColumn, bool isLastLeft, bool isFirstRight, string? perItemClass)
    {
        var baseClass = "bb:p-4 bb:align-middle bb:transition-colors";

        var pinnedClass = "";
        if (column.Pinned != ColumnPinning.None)
        {
            pinnedClass = "bb:z-10";
        }

        var separatorClass = "";
        if (isLastLeft)
        {
            separatorClass = "bb:border-e bb:border-border";
        }
        else if (isFirstRight)
        {
            separatorClass = "bb:border-s bb:border-border";
        }

        if (isSelectColumn || isExpandColumn)
        {
            // column.CellClass last so callers can override the baked-in width/padding
            // (e.g. CellClass="p-1" for a compact select column). cn() is tailwind-merge.
            return ClassNames.cn(baseClass, "bb:w-12", pinnedClass, separatorClass, column.CellClass);
        }

        var cellClass = column.CellClass;

        var overflowClass = HasTableFixed() ? "bb:overflow-hidden" : "";
        var noWrapClass = column.NoWrap ? "bb:whitespace-nowrap bb:overflow-hidden bb:text-ellipsis" : "";

        return ClassNames.cn(baseClass, cellClass, perItemClass, overflowClass, noWrapClass, pinnedClass, separatorClass);
    }

    /// <summary>
    /// The class for a data row. Without a <c>RowClass</c> callback or an edit in progress it is the
    /// same for every row, so it is merged once per render.
    /// </summary>
    private string GetRowClass(TData item)
    {
        var perItemClass = RowClass?.Invoke(item);
        var editing = IsEditing(item);
        if (!string.IsNullOrWhiteSpace(perItemClass) || editing)
        {
            return ClassNames.cn("bb:group/row bb:bg-surface", Striped ? StripeClass : null, perItemClass, editing ? "bb:bg-muted/40" : null);
        }

        return rowClassCache ??= ClassNames.cn("bb:group/row bb:bg-surface", Striped ? StripeClass : null);
    }

    private bool IsStacked => MobileLayout == DataGridMobileLayout.Stacked;

    /// <summary>
    /// The breakpoint the stacked-layout CSS keys on, or null when the grid never stacks, so a
    /// grid left at <see cref="DataGridMobileLayout.None"/> renders exactly as it did before.
    /// </summary>
    private string? GetMobileBreakpointAttribute() => !IsStacked ? null : MobileBreakpoint switch
    {
        DataGridBreakpoint.Md => "md",
        DataGridBreakpoint.Lg => "lg",
        _ => "sm"
    };

    /// <summary>
    /// The label a body cell shows in the stacked layout: the column's MobileLabel, else its
    /// title. Null when the grid does not stack or the label is blank, which leaves the cell
    /// with no <c>data-label</c> and so no label at all.
    /// </summary>
    private string? GetMobileLabel(IDataGridColumn<TData> column)
    {
        if (!IsStacked)
        {
            return null;
        }

        var label = column.MobileLabel ?? column.Title;

        return string.IsNullOrWhiteSpace(label) ? null : label;
    }

    private string? GetHideOnMobileAttribute(IDataGridColumn<TData> column) =>
        IsStacked && column.HideOnMobile ? "true" : null;

    /// <summary>
    /// Resolves the width a column renders at: the width the state holds, or the column's
    /// declared Width when the state has none to offer.
    /// </summary>
    /// <param name="column">The column to resolve.</param>
    /// <returns>The width value, or null when neither the state nor the column declares one.</returns>
    /// <remarks>
    /// Every reader of a width goes through here, so the rendered style and the sticky offset
    /// maths cannot disagree about how wide a column is. A state width that is not a width is
    /// treated as unset; a declared width is never second-guessed.
    /// </remarks>
    private string? ResolveColumnWidth(IDataGridColumn<TData> column)
    {
        var stateWidth = columnStateInitialized ? _gridState.Columns.GetWidth(column.ColumnId) : null;

        return DataGridColumnWidth.IsRenderable(stateWidth) ? stateWidth : column.Width;
    }

    private string? GetColumnWidthStyle(IDataGridColumn<TData> column)
    {
        var width = ResolveColumnWidth(column);
        return width != null ? $"width: {width}" : null;
    }

    /// <summary>
    /// Resolves a column's effective pixel width from state (post-resize) or the column's
    /// declared Width parameter, for the sticky offset maths, which needs a number.
    /// </summary>
    /// <remarks>
    /// Falls back to 150px for a width it cannot measure against. A declared <c>0px</c> is
    /// measured as zero, since that is what the column renders as, but a negative or non-finite
    /// declaration is no guide at all — the browser drops an invalid width rather than honouring
    /// it — and offsetting a column backwards would be worse than assuming the usual fallback.
    /// </remarks>
    private double GetEffectiveWidthPx(IDataGridColumn<TData> column)
    {
        var width = ResolveColumnWidth(column);

        return DataGridColumnWidth.TryParsePixels(width, out var px) && double.IsFinite(px) && px >= 0 ? px : 150.0;
    }

    /// <summary>
    /// Computes the CSS style string for a pinned column (position: sticky + left/right offset).
    /// Returns null for unpinned columns.
    /// </summary>
    private string? GetPinnedStyle(IDataGridColumn<TData> column,
        IReadOnlyList<IDataGridColumn<TData>> visibleColumns)
    {
        if (column.Pinned == ColumnPinning.None)
        {
            return null;
        }

        if (!ReferenceEquals(visibleColumns, _cachedVisibleColumns))
        {
            return BuildPinnedStyle(column, visibleColumns);
        }

        if (!pinnedStyleCache.TryGetValue(column, out var style))
        {
            style = BuildPinnedStyle(column, visibleColumns);
            pinnedStyleCache[column] = style;
        }

        return style;
    }

    private string BuildPinnedStyle(IDataGridColumn<TData> column,
        IReadOnlyList<IDataGridColumn<TData>> visibleColumns)
    {
        var offset = 0.0;

        if (column.Pinned == ColumnPinning.Left)
        {
            foreach (var col in visibleColumns)
            {
                if (col.ColumnId == column.ColumnId)
                {
                    break;
                }

                if (col.Pinned == ColumnPinning.Left)
                {
                    offset += GetEffectiveWidthPx(col);
                }
            }

            return $"position: sticky; left: {offset.ToString(System.Globalization.CultureInfo.InvariantCulture)}px";
        }
        else
        {
            for (var i = visibleColumns.Count - 1; i >= 0; i--)
            {
                var col = visibleColumns[i];
                if (col.ColumnId == column.ColumnId)
                {
                    break;
                }

                if (col.Pinned == ColumnPinning.Right)
                {
                    offset += GetEffectiveWidthPx(col);
                }
            }

            return $"position: sticky; right: {offset.ToString(System.Globalization.CultureInfo.InvariantCulture)}px";
        }
    }

    /// <summary>
    /// Merges the column width style and pinned style into a single style string.
    /// </summary>
    private string? GetColumnStyle(IDataGridColumn<TData> column,
        IReadOnlyList<IDataGridColumn<TData>> visibleColumns)
    {
        var widthStyle = GetColumnWidthStyle(column);
        var pinnedStyle = GetPinnedStyle(column, visibleColumns);

        if (pinnedStyle != null && widthStyle != null)
        {
            return $"{widthStyle}; {pinnedStyle}";
        }

        return pinnedStyle ?? widthStyle;
    }

    protected override bool ShouldRender()
    {
        if (_parametersChanged)
        {
            _parametersChanged = false;
            _lastItems = Items;
            _lastIsLoading = IsLoading;
            _lastColumnsVersion = _columnsVersion;
            _lastStateVersion = _stateVersion;
            _lastGridStateVersion = _gridState.Version;
            return true;
        }

        var itemsChanged = !ReferenceEquals(_lastItems, Items);
        var loadingChanged = _lastIsLoading != IsLoading;
        var columnsChanged = _lastColumnsVersion != _columnsVersion;
        var stateChanged = _lastStateVersion != _stateVersion;
        var externalStateChanged = _gridState.Version != _lastGridStateVersion;

        if (itemsChanged || loadingChanged || columnsChanged || stateChanged || externalStateChanged)
        {
            _lastItems = Items;
            _lastIsLoading = IsLoading;
            _lastColumnsVersion = _columnsVersion;
            _lastStateVersion = _stateVersion;
            _lastGridStateVersion = _gridState.Version;
            return true;
        }

        return false;
    }

    public async ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        editValidation?.Dispose();
        editBuffer?.Clear();

        _observedItems?.CollectionChanged -= HandleItemsCollectionChanged;
        _observedItems = null;

        _loadCts?.Cancel();
        _loadCts?.Dispose();

        if (columnsModule != null && jsInitialized)
        {
            try
            {
                await columnsModule.InvokeVoidAsync("dispose", gridId);
            }
            catch
            {
                // Cleanup may already be disposed
            }

            try
            {
            }
            catch (Exception ex) when (ex is JSDisconnectedException or JSException or TaskCanceledException or ObjectDisposedException)
            {
                // Expected during circuit disconnect
            }
        }

        selfRef?.Dispose();


    }
}
