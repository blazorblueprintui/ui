using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using System.Collections.Generic;
using System.Linq.Expressions;
using BlazorBlueprint.Primitives.Services;

namespace BlazorBlueprint.Components;

/// <summary>
/// A multi-select component that allows users to select multiple options from a searchable dropdown.
/// </summary>
/// <typeparam name="TValue">The type of the selected values.</typeparam>
public partial class BbMultiSelect<TValue> : ComponentBase, IAsyncDisposable
{
    /// <summary>Marks this selection as required for assistive technology. Use model validation to enforce a nonempty selection.</summary>
    [Parameter] public bool Required { get; set; }

    /// <summary>The accessible name of the control.</summary>
    [Parameter] public string? AriaLabel { get; set; }


    [Inject]
    private IJSRuntime JSRuntime { get; set; } = default!;

    [Inject]
    private IBbLocalizer Localizer { get; set; } = default!;

    private FieldIdentifier _fieldIdentifier;
    private EditContext? _editContext;
    private IJSObjectReference? _multiSelectModule;
    private DotNetObjectReference<BbMultiSelect<TValue>>? _dotNetRef;
    private ElementReference _searchInputRef;
    private bool _jsSetupDone;

    // ShouldRender tracking fields
    private bool _parametersChanged;
    private IEnumerable<SelectOption<TValue>>? _lastOptions;
    private IEnumerable<TValue>? _lastValues;
    private bool _lastIsOpen;
    private string _lastSearchQuery = string.Empty;
    private bool _lastDisabled;
    private bool _lastInvalid;

    // Cached event handlers to avoid allocations on every render
    // CS8714 suppressed: Option values used as keys are always non-null in practice
#pragma warning disable CS8714
    private readonly Dictionary<TValue, Func<Task>> _toggleHandlerCache = new(EqualityComparer<TValue>.Default);
    private readonly Dictionary<TValue, Func<Task>> _removeHandlerCache = new(EqualityComparer<TValue>.Default);
#pragma warning restore CS8714

    // Cached CSS class strings to avoid recomputation on every render
    // TriggerCssClass caching fields removed - ClassNames.cn handles this

    /// <summary>
    /// Item text registry for compositional mode display text lookup and EffectiveOptions.
    /// </summary>
#pragma warning disable CS8714 // TValue may be null but dictionary keys are non-null in practice
    private readonly Dictionary<TValue, string> _itemTextRegistry = new(EqualityComparer<TValue>.Default);

    /// <summary>
    /// Cache of display text for selected values. Survives Options array changes during
    /// async filtering so badge text remains correct when the selected item is no longer
    /// in the current Options page.
    /// </summary>
    private readonly Dictionary<TValue, string> _displayTextCache = new(EqualityComparer<TValue>.Default);
#pragma warning restore CS8714

    /// <summary>
    /// Gets or sets the cascaded EditContext from a parent EditForm.
    /// </summary>
    [CascadingParameter]
    private EditContext? CascadedEditContext { get; set; }

    /// <summary>
    /// Gets or sets the collection of options to display in the multiselect.
    /// When provided, uses Options mode (data-driven). When null, uses Compositional mode (ChildContent).
    /// </summary>
    [Parameter]
    public IEnumerable<SelectOption<TValue>>? Options { get; set; }

    /// <summary>
    /// Gets or sets the child content for compositional mode.
    /// Use MultiSelectItem components as children for rich item rendering.
    /// Only used when Options is null.
    /// </summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// Gets or sets the currently selected values.
    /// </summary>
    [Parameter]
    public IEnumerable<TValue>? Values { get; set; }

    /// <summary>
    /// Gets or sets the callback that is invoked when the selected values change.
    /// </summary>
    [Parameter]
    public EventCallback<IEnumerable<TValue>?> ValuesChanged { get; set; }

    /// <summary>
    /// Gets or sets the placeholder text shown when no items are selected.
    /// </summary>
    [Parameter]
    public string? Placeholder { get; set; }

    /// <summary>
    /// Gets or sets the placeholder text shown in the search input.
    /// </summary>
    [Parameter]
    public string? SearchPlaceholder { get; set; }

    /// <summary>
    /// Gets or sets the message displayed when no items match the search.
    /// </summary>
    [Parameter]
    public string? EmptyMessage { get; set; }

    /// <summary>
    /// Gets or sets the text in the search box. Use with <see cref="SearchQueryChanged"/>
    /// (<c>@bind-SearchQuery</c>) to read what the user typed and to set or clear it from code.
    /// A new value replaces what the user typed; rendering again with the same value does not.
    /// </summary>
    [Parameter]
    public string SearchQuery { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the callback invoked when the search query changes.
    /// Use for server-side filtering or loading external data. When set, the component
    /// bypasses its internal text filter and trusts the consumer to control the displayed items.
    /// </summary>
    [Parameter]
    public EventCallback<string> SearchQueryChanged { get; set; }

    /// <summary>
    /// Gets or sets the label for the Select All option.
    /// </summary>
    [Parameter]
    public string? SelectAllLabel { get; set; }

    /// <summary>
    /// Gets or sets whether to show the Select All option.
    /// </summary>
    [Parameter]
    public bool ShowSelectAll { get; set; } = true;

    /// <summary>
    /// Gets or sets the label for the Clear button.
    /// </summary>
    [Parameter]
    public string? ClearLabel { get; set; }

    /// <summary>
    /// Gets or sets the label for the Close button.
    /// </summary>
    [Parameter]
    public string? CloseLabel { get; set; }

    private string EffectivePlaceholder => Placeholder ?? Localizer["MultiSelect.Placeholder"];
    private string EffectiveSearchPlaceholder => SearchPlaceholder ?? Localizer["MultiSelect.SearchPlaceholder"];
    private string EffectiveEmptyMessage => EmptyMessage ?? Localizer["MultiSelect.EmptyMessage"];
    private string EffectiveSelectAllLabel => SelectAllLabel ?? Localizer["MultiSelect.SelectAll"];
    private string EffectiveClearLabel => ClearLabel ?? Localizer["MultiSelect.Clear"];
    private string EffectiveCloseLabel => CloseLabel ?? Localizer["MultiSelect.Close"];

    /// <summary>
    /// Gets or sets additional CSS classes to apply to the multiselect container.
    /// </summary>
    [Parameter]
    public string? Class { get; set; }

    /// <summary>
    /// Gets or sets additional HTML attributes to apply to the root element.
    /// Use <see cref="TriggerAttributes"/> for attributes that belong on the trigger button.
    /// </summary>
    [Parameter(CaptureUnmatchedValues = true)]
    public Dictionary<string, object>? AdditionalAttributes { get; set; }

    /// <summary>
    /// Gets or sets the <c>id</c> of the trigger button, so a <c>&lt;label for&gt;</c> can point at it.
    /// Focus returns to this element when the dropdown closes. When unset, an id is generated.
    /// </summary>
    [Parameter]
    public string? TriggerId { get; set; }

    /// <summary>
    /// Gets or sets additional HTML attributes to apply to the trigger button, such as
    /// <c>data-testid</c> or <c>aria-*</c>. They are applied last, so they override the
    /// component's own attributes of the same name. <see cref="TriggerId"/> wins over an
    /// <c>id</c> given here.
    /// </summary>
    [Parameter]
    public Dictionary<string, object>? TriggerAttributes { get; set; }

    /// <summary>
    /// Gets or sets whether the trigger is marked invalid with <c>aria-invalid="true"</c>.
    /// When unset, follows the field's validation state in a parent <c>EditForm</c>.
    /// </summary>
    [Parameter]
    public bool? IsInvalid { get; set; }

    /// <summary>
    /// Gets or sets whether the multiselect is disabled.
    /// </summary>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>
    /// Gets or sets the ID(s) of the element(s) that describe this multiselect for accessibility.
    /// </summary>
    [Parameter]
    public string? AriaDescribedBy { get; set; }

    /// <summary>
    /// Gets or sets the maximum number of tags to display before showing "+N more".
    /// </summary>
    [Parameter]
    public int MaxDisplayTags { get; set; } = 3;

    /// <summary>
    /// When <c>true</c>, the trigger stays a single row at a fixed height: selected tags that
    /// don't fit are clipped, while the "+N more" indicator and chevron remain pinned and visible.
    /// When <c>false</c> (the default), tags wrap onto additional rows and the trigger grows to fit.
    /// </summary>
    [Parameter]
    public bool SingleLine { get; set; }

    /// <summary>
    /// Gets or sets the width of the popover content.
    /// Ignored when MatchTriggerWidth is true.
    /// </summary>
    [Parameter]
    public string PopoverWidth { get; set; } = "bb:w-[300px]";

    /// <summary>
    /// Gets or sets whether to match the dropdown width to the trigger element width.
    /// When true, PopoverWidth is ignored.
    /// </summary>
    [Parameter]
    public bool MatchTriggerWidth { get; set; } = false;

    /// <summary>
    /// Gets or sets CSS classes applied to the trigger when the dropdown is open.
    /// Default is <c>"bg-accent text-accent-foreground"</c>.
    /// Set to <c>null</c> or empty to disable the active style.
    /// </summary>
    [Parameter]
    public string? ActiveClass { get; set; } = "bb:bg-accent bb:text-accent-foreground";

    /// <summary>
    /// Gets or sets whether clicking outside the dropdown should close it.
    /// When true, the dropdown will close and the search query will be cleared.
    /// Default is true.
    /// </summary>
    [Parameter]
    public bool AutoClose { get; set; } = true;

    /// <summary>
    /// Gets or sets the callback invoked when the user scrolls near the bottom of the dropdown list.
    /// Use this to load additional items for infinite scroll scenarios.
    /// </summary>
    [Parameter]
    public EventCallback OnLoadMore { get; set; }

    /// <summary>
    /// Gets or sets whether additional items are currently being loaded.
    /// When true, a loading spinner is shown at the bottom of the list and
    /// <see cref="OnLoadMore"/> is suppressed until loading completes.
    /// </summary>
    [Parameter]
    public bool IsLoading { get; set; }

    /// <summary>
    /// Gets or sets a message displayed at the bottom of the list when all items have been loaded.
    /// Only shown when <see cref="IsLoading"/> is false. Set to <c>null</c> or empty to hide.
    /// </summary>
    [Parameter]
    public string? EndOfListMessage { get; set; }

    /// <summary>
    /// Gets or sets an expression that identifies the bound values.
    /// Used for form validation integration.
    /// </summary>
    [Parameter]
    public Expression<Func<IEnumerable<TValue>?>>? ValuesExpression { get; set; }

    private ElementReference _listboxScrollRef;
    private DotNetObjectReference<BbMultiSelect<TValue>>? _nearBottomRef;
    private int _nearBottomObserver;

    /// <summary>
    /// Tracks whether the popover is currently open.
    /// </summary>
    private bool _isOpen { get; set; }

    /// <summary>
    /// Whether the next close should return focus to the trigger. True for intentional
    /// dismissals (Escape, the Close button); false for click-outside (focus stays where the
    /// user clicked). Bound to the popover's RestoreFocusOnClose.
    /// </summary>
    private bool _restoreFocusOnClose;

    /// <summary>
    /// Tracks the current search query for filtering.
    /// </summary>
    private string _searchQuery = string.Empty;

    /// <summary>
    /// The last <see cref="SearchQuery"/> the parent supplied. Only a value that differs from it is
    /// applied, so a parent that never sets the parameter does not wipe the search on its renders.
    /// </summary>
    private string lastSearchQueryParameter = string.Empty;

    /// <summary>
    /// Gets a unique identifier for this multiselect instance.
    /// </summary>
    private string Id { get; set; } = $"multiselect-{Guid.NewGuid():N}";

    /// <summary>
    /// Gets the list of currently selected values.
    /// </summary>
    private List<TValue> SelectedValues => Values?.ToList() ?? new List<TValue>();

    /// <summary>
    /// Gets the number of selected items that exceed MaxDisplayTags.
    /// </summary>
    private int OverflowCount => Math.Max(0, SelectedValues.Count - MaxDisplayTags);

    /// <summary>
    /// Gets whether any items are selected.
    /// </summary>
    private bool HasSelectedItems => SelectedValues.Count > 0;

    /// <summary>
    /// Gets whether the component is in compositional mode (ChildContent with MultiSelectItem children).
    /// </summary>
    private bool IsCompositionalMode => Options is null;

    /// <summary>
    /// Gets the effective options for the current mode.
    /// In Options mode, returns Options. In Compositional mode, returns registered items as SelectOptions.
    /// </summary>
    private IEnumerable<SelectOption<TValue>> EffectiveOptions =>
        Options ?? _itemTextRegistry.Select(kvp => new SelectOption<TValue>(kvp.Key, kvp.Value));

    /// <summary>
    /// Gets the filtered options based on current search query.
    /// </summary>
    private IEnumerable<SelectOption<TValue>> FilteredOptions => GetFilteredOptions();

    /// <summary>
    /// Gets whether there are any options visible after filtering.
    /// </summary>
    private bool HasFilteredItems => FilteredOptions.Any();

    /// <summary>
    /// Gets the options that match the current search query.
    /// When <see cref="SearchQueryChanged"/> has a delegate, bypasses internal filtering
    /// (the consumer controls the items externally).
    /// </summary>
    private IEnumerable<SelectOption<TValue>> GetFilteredOptions()
    {
        var options = EffectiveOptions;

        // When external filtering is active, trust the consumer's item list
        if (SearchQueryChanged.HasDelegate)
        {
            return options;
        }

        if (string.IsNullOrWhiteSpace(_searchQuery))
        {
            return options;
        }

        return options.Where(o =>
            o.Text.Contains(_searchQuery, StringComparison.OrdinalIgnoreCase));
    }

    private async Task HandleSearchQueryChangedAsync()
    {
        if (SearchQueryChanged.HasDelegate)
        {
            await SearchQueryChanged.InvokeAsync(_searchQuery);
        }
    }

    /// <summary>
    /// Gets whether the bound field has validation messages in the parent EditContext.
    /// </summary>
    private bool HasValidationMessages
    {
        get
        {
            if (_editContext != null && ValuesExpression != null && _fieldIdentifier.FieldName != null)
            {
                return _editContext.GetValidationMessages(_fieldIdentifier).Any();
            }
            return false;
        }
    }

    /// <summary>
    /// Gets whether the trigger renders <c>aria-invalid="true"</c>: <see cref="IsInvalid"/> when set,
    /// otherwise <see cref="HasValidationMessages"/>.
    /// </summary>
    private bool EffectiveInvalid => IsInvalid ?? HasValidationMessages;

    /// <summary>
    /// <see cref="TriggerAttributes"/> with <see cref="TriggerId"/> folded in as <c>id</c>.
    /// </summary>
    private Dictionary<string, object>? triggerButtonAttributes;

    /// <summary>
    /// Validates required parameters.
    /// </summary>
    protected override void OnParametersSet()
    {
        _parametersChanged = true;
        base.OnParametersSet();

        var searchQueryParameter = SearchQuery ?? string.Empty;
        if (!string.Equals(searchQueryParameter, lastSearchQueryParameter, StringComparison.Ordinal))
        {
            lastSearchQueryParameter = searchQueryParameter;
            _searchQuery = searchQueryParameter;
        }

        // Filter out null options for safety (Options mode only)
        Options = Options?.Where(o => o != null);

        // Clear handler caches when Options reference changes to avoid stale delegates
        if (!ReferenceEquals(_lastOptions, Options))
        {
            _toggleHandlerCache.Clear();
        }

        // Initialize EditContext integration if available
        if (CascadedEditContext != null && ValuesExpression != null)
        {
            SubscribeTo(CascadedEditContext);
            _fieldIdentifier = FieldIdentifier.Create(ValuesExpression);
        }
        else
        {
            // No bound field any more: forget the old one so its messages stop marking the trigger invalid.
            SubscribeTo(null);
            _fieldIdentifier = default;
        }

        triggerButtonAttributes = TriggerButtonAttributes.Merge(TriggerAttributes, TriggerId);
    }

    /// <summary>
    /// Moves the validation-state subscription to <paramref name="editContext"/>, so the trigger's
    /// <c>aria-invalid</c> follows validation that runs after render, without a parent render.
    /// </summary>
    private void SubscribeTo(EditContext? editContext)
    {
        if (ReferenceEquals(_editContext, editContext))
        {
            return;
        }

        _editContext?.OnValidationStateChanged -= HandleValidationStateChanged;
        _editContext = editContext;
        _editContext?.OnValidationStateChanged += HandleValidationStateChanged;
    }

    private void HandleValidationStateChanged(object? sender, ValidationStateChangedEventArgs args) =>
        _ = InvokeAsync(StateHasChanged);

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        // Setup JS when popover opens
        if (_isOpen && !_jsSetupDone)
        {
            _jsSetupDone = true;

            try
            {
                _multiSelectModule = await JsModules.GetAsync(JSRuntime, "./_content/BlazorBlueprint.Components/js/multiselect.js");

                _dotNetRef = DotNetObjectReference.Create(this);

                await _multiSelectModule.InvokeVoidAsync(
                    "setupMultiSelectInput",
                    _searchInputRef,
                    _dotNetRef,
                    $"{Id}-search",
                    $"{Id}-listbox");

                // No @onscroll on the listbox — see BbCommandList. The browser watches it and
                // calls back once per arrival at the bottom.
                if (OnLoadMore.HasDelegate)
                {
                    _ = ObserveNearBottomAsync();
                }
            }
            catch (Exception ex) when (ex is JSDisconnectedException or TaskCanceledException or ObjectDisposedException)
            {
                // Expected during circuit disconnect
                _jsSetupDone = false;
                _dotNetRef?.Dispose();
                _dotNetRef = null;
            }
            catch (InvalidOperationException)
            {
                // JS interop not available during prerendering
                _jsSetupDone = false;
                _dotNetRef?.Dispose();
                _dotNetRef = null;
            }
        }
        // Cleanup JS when popover closes
        else if (!_isOpen && _jsSetupDone)
        {
            await CleanupJsAsync();
        }
    }

    private async Task CleanupJsAsync()
    {
        await UnobserveNearBottomAsync();

        if (_multiSelectModule != null)
        {
            try
            {
                await _multiSelectModule.InvokeVoidAsync("removeMultiSelectInput", $"{Id}-search");
            }
            catch (Exception ex) when (ex is JSDisconnectedException or JSException or TaskCanceledException or ObjectDisposedException)
            {
                // Module may already be disposed or circuit disconnected
            }
        }
        _jsSetupDone = false;
    }

    /// <summary>
    /// Handles the open state change of the popover.
    /// Resets focus tracking when the popover closes.
    /// </summary>
    /// <param name="isOpen">Whether the popover is now open.</param>
    private void HandleOpenChanged(bool isOpen)
    {
        _isOpen = isOpen;
        if (!isOpen)
        {
        }
    }

    /// <summary>
    /// Opens the dropdown.
    /// </summary>
    private void Open()
    {
        if (Disabled)
        {
            return;
        }

        _restoreFocusOnClose = false; // reset; intentional closes opt back in
        _isOpen = true;
    }

    /// <summary>
    /// Closes the dropdown as an intentional dismissal (Escape, Close button), returning focus
    /// to the trigger so keyboard navigation continues from the right place.
    /// </summary>
    private Task Close() => CloseCore(restoreFocus: true);

    /// <summary>Replaces the default clear/close footer, outside the scrolling option list.</summary>
    [Parameter]
    public RenderFragment? FooterContent { get; set; }

    /// <summary>Closes the list, clears the search and restores trigger focus on the renderer dispatcher.</summary>
    public Task CloseAsync() => InvokeAsync(async () =>
    {
        if (!_isOpen) { return; }
        try
        {
            await Close();
        }
        finally
        {
            StateHasChanged();
        }
    });

    /// <summary>
    /// Closes the dropdown. <paramref name="restoreFocus"/> controls whether focus returns to the
    /// trigger — true for intentional dismissals, false for click-outside (leave focus where clicked).
    /// </summary>
    private async Task CloseCore(bool restoreFocus)
    {
        _restoreFocusOnClose = restoreFocus;
        _isOpen = false;
        _searchQuery = string.Empty;

        // Notify consumer so they can reload the default dataset for the next open
        if (SearchQueryChanged.HasDelegate)
        {
            await SearchQueryChanged.InvokeAsync(string.Empty);
        }
    }

    /// <summary>
    /// Gets the click-outside event handler based on AutoClose setting.
    /// Returns an empty EventCallback when AutoClose is false.
    /// </summary>
    private EventCallback GetClickOutsideHandler()
    {
        return AutoClose
            ? EventCallback.Factory.Create(this, HandleClickOutside)
            : default;
    }

    /// <summary>
    /// Handles click-outside events when AutoClose is enabled.
    /// </summary>
    private async Task HandleClickOutside() => await CloseCore(restoreFocus: false);

    /// <summary>
    /// Handles option toggle (selection/deselection).
    /// </summary>
    private async Task HandleToggle(SelectOption<TValue> option)
    {
        var currentValues = SelectedValues;

        if (!currentValues.Remove(option.Value))
        {
            currentValues.Add(option.Value);
            // Cache display text so it survives Options array changes during async filtering
            if (option.Value is not null)
            {
                _displayTextCache[option.Value] = option.Text;
            }
        }
        else if (option.Value is not null)
        {
            _displayTextCache.Remove(option.Value);
        }

        await UpdateValues(currentValues);
    }

    /// <summary>
    /// Gets a cached toggle handler for the specified option to avoid delegate allocations.
    /// </summary>
    private Func<Task> GetToggleHandler(SelectOption<TValue> option)
    {
        var key = option.Value;
        if (!_toggleHandlerCache.TryGetValue(key, out var handler))
        {
            handler = () => HandleToggle(option);
            _toggleHandlerCache[key] = handler;
        }
        return handler;
    }

    /// <summary>
    /// Gets a cached remove handler for the specified value to avoid delegate allocations.
    /// </summary>
    private Func<Task> GetRemoveHandler(TValue value)
    {
        if (!_removeHandlerCache.TryGetValue(value, out var handler))
        {
            handler = () => RemoveValue(value);
            _removeHandlerCache[value] = handler;
        }
        return handler;
    }

    /// <summary>
    /// Handles Select All toggle. Only affects filtered/visible items.
    /// </summary>
    private async Task HandleSelectAllToggle()
    {
        var filteredOptions = FilteredOptions.ToList();
        var filteredValues = filteredOptions.Select(o => o.Value).ToList();
        var currentValues = SelectedValues;

        // Check if all FILTERED items are selected
        var allFilteredSelected = filteredValues.All(v => currentValues.Contains(v));

        if (allFilteredSelected)
        {
            // Deselect only the filtered items
            currentValues.RemoveAll(v => filteredValues.Contains(v));
            foreach (var v in filteredValues.Where(v => v is not null))
            {
                _displayTextCache.Remove(v);
            }
        }
        else
        {
            // Select all filtered items (add to existing selection)
            foreach (var option in filteredOptions.Where(o => !currentValues.Contains(o.Value)))
            {
                currentValues.Add(option.Value);
                if (option.Value is not null)
                {
                    _displayTextCache[option.Value] = option.Text;
                }
            }
        }

        await UpdateValues(currentValues);
    }

    /// <summary>
    /// Removes a value from the selection.
    /// </summary>
    private async Task RemoveValue(TValue value)
    {
        var currentValues = SelectedValues;
        currentValues.Remove(value);
        if (value is not null)
        {
            _displayTextCache.Remove(value);
        }
        await UpdateValues(currentValues);
    }

    /// <summary>
    /// Clears all selections.
    /// </summary>
    private async Task ClearAll()
    {
        _displayTextCache.Clear();
        await UpdateValues(new List<TValue>());
    }

    /// <summary>
    /// Updates the selected values and notifies parent.
    /// </summary>
    private async Task UpdateValues(List<TValue> values)
    {
        Values = values.Count > 0 ? values : null;
        await ValuesChanged.InvokeAsync(Values);

        // Notify EditContext of field change for validation
        if (_editContext != null && ValuesExpression != null && _fieldIdentifier.FieldName != null)
        {
            _editContext.NotifyFieldChanged(_fieldIdentifier);
        }
    }

    /// <summary>
    /// Checks if an option is currently selected.
    /// </summary>
    private bool IsSelected(SelectOption<TValue> option) =>
        SelectedValues.Contains(option.Value);

    /// <summary>
    /// Gets the Select All state based on filtered options.
    /// </summary>
    private SelectAllState GetSelectAllState()
    {
        var filteredValues = new HashSet<TValue>(FilteredOptions.Select(o => o.Value), EqualityComparer<TValue>.Default);
        var selectedFilteredCount = SelectedValues.Count(v => filteredValues.Contains(v));

        if (selectedFilteredCount == 0)
        {
            return SelectAllState.None;
        }

        if (selectedFilteredCount == filteredValues.Count)
        {
            return SelectAllState.All;
        }

        return SelectAllState.Indeterminate;
    }

    /// <summary>
    /// Gets the display text for a value.
    /// Checks Options first, then the item text registry (Compositional mode).
    /// </summary>
    private string GetDisplayText(TValue value)
    {
        var option = Options?.FirstOrDefault(o => EqualityComparer<TValue>.Default.Equals(o.Value, value));
        if (option is not null)
        {
            return option.Text;
        }

        if (value is not null && _itemTextRegistry.TryGetValue(value, out var registeredText))
        {
            return registeredText;
        }

        // Fallback: cached display text from when the item was selected.
        // Survives Options array changes during async filtering.
        if (value is not null && _displayTextCache.TryGetValue(value, out var cachedText))
        {
            return cachedText;
        }

        return value?.ToString() ?? "";
    }

    // JSInvokable callbacks for keyboard navigation
    [JSInvokable]
    public void HandleSpace()
    {
        // Space toggles checkbox - item click already handled by JS
        // No additional action needed, dropdown stays open
    }

    [JSInvokable]
    public async Task HandleEnter()
    {
        // Enter closes the dropdown after item toggle
        await Close();
        StateHasChanged();
    }

    [JSInvokable]
    public async Task HandleEscape()
    {
        // Escape closes the dropdown
        await Close();
        StateHasChanged();
    }

    private async Task ObserveNearBottomAsync()
    {
        try
        {
            var module = await PrimitiveModules.GetAsync(JSRuntime);
            _nearBottomRef ??= DotNetObjectReference.Create(this);
            _nearBottomObserver = await module.InvokeAsync<int>(
                "elementUtils.observeNearBottom", _listboxScrollRef, _nearBottomRef, nameof(JsOnNearBottom), 80.0);
        }
        catch (Exception ex) when (ex is JSDisconnectedException or JSException or TaskCanceledException or ObjectDisposedException or InvalidOperationException)
        {
            // Circuit gone, prerendering, or the listbox already torn down. Load-more is a courtesy.
        }
    }

    private async Task UnobserveNearBottomAsync()
    {
        if (_nearBottomObserver == 0 || !PrimitiveModules.TryGetLoaded(JSRuntime, out var module))
        {
            return;
        }

        var id = _nearBottomObserver;
        _nearBottomObserver = 0;

        try
        {
            await module.InvokeVoidAsync("elementUtils.unobserveNearBottom", id);
        }
        catch (Exception ex) when (ex is JSDisconnectedException or JSException or TaskCanceledException or ObjectDisposedException)
        {
            // Circuit gone — the listener went with the document.
        }
    }

    /// <summary>
    /// Called from JavaScript when the listbox scrolls near its bottom.
    /// </summary>
    [JSInvokable]
    public async Task JsOnNearBottom()
    {
        if (!OnLoadMore.HasDelegate || IsLoading)
        {
            return;
        }

        await OnLoadMore.InvokeAsync();
    }

    public async ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        SubscribeTo(null);
        await CleanupJsAsync();

        _dotNetRef?.Dispose();
        _dotNetRef = null;
        _nearBottomRef?.Dispose();
        _nearBottomRef = null;
    }

    /// <summary>
    /// Determines whether the component should re-render based on tracked state changes.
    /// This optimization reduces unnecessary render cycles.
    /// </summary>
    protected override bool ShouldRender()
    {
        // Validation can change without a parameter change (see HandleValidationStateChanged),
        // so the trigger's invalid state is tracked like the rest.
        var invalid = EffectiveInvalid;

        if (_parametersChanged)
        {
            _parametersChanged = false;
            _lastOptions = Options;
            _lastValues = Values;
            _lastIsOpen = _isOpen;
            _lastSearchQuery = _searchQuery;
            _lastDisabled = Disabled;
            _lastInvalid = invalid;
            return true;
        }

        var optionsChanged = !ReferenceEquals(_lastOptions, Options);
        var valuesChanged = !ReferenceEquals(_lastValues, Values);
        var openChanged = _lastIsOpen != _isOpen;
        var searchChanged = _lastSearchQuery != _searchQuery;
        var disabledChanged = _lastDisabled != Disabled;
        var invalidChanged = _lastInvalid != invalid;

        if (optionsChanged || valuesChanged || openChanged || searchChanged || disabledChanged || invalidChanged)
        {
            _lastOptions = Options;
            _lastValues = Values;
            _lastIsOpen = _isOpen;
            _lastSearchQuery = _searchQuery;
            _lastDisabled = Disabled;
            _lastInvalid = invalid;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Gets the CSS class for the multiselect container.
    /// </summary>
    private static string ContainerClass => "bb:relative";

    /// <summary>
    /// Gets the CSS class for the trigger button.
    /// Uses caching to avoid recomputation on every render.
    /// </summary>
    private string TriggerCssClass => ClassNames.cn(
        "bb:relative bb:has-[:disabled]:opacity-50",
        "bb:inline-flex bb:items-center bb:justify-between bb:rounded-md bb:text-sm bb:font-medium",
        "bb:transition-colors bb:focus-visible:outline-none bb:focus-visible:ring-2 bb:focus-visible:ring-ring",
        "bb:disabled:opacity-50 bb:disabled:pointer-events-none",
        "bb:border bb:border-input bb:bg-transparent bb:dark:bg-input/30 bb:shadow-xs bb:hover:bg-accent bb:hover:text-accent-foreground bb:dark:hover:bg-input/50",
        "bb:aria-[invalid=true]:border-destructive",
        _isOpen ? ActiveClass : null,
        // Single-line keeps a fixed height so wrapping tags can't grow the trigger; the default
        // uses a min-height so the trigger expands to fit tags that wrap onto further rows.
        SingleLine ? "bb:h-10 bb:px-3 bb:py-1.5" : "bb:min-h-10 bb:px-3 bb:py-1.5",
        PopoverWidth,
        Class
    );

    /// <summary>
    /// CSS for the tag list container. Single-line clips overflowing tags on one row; the default
    /// wraps them onto additional rows.
    /// </summary>
    private string TagListClass => SingleLine
        ? "bb:flex bb:flex-nowrap bb:items-center bb:gap-1 bb:flex-1 bb:min-w-0 bb:overflow-hidden"
        : "bb:flex bb:flex-wrap bb:items-center bb:gap-1 bb:flex-1 bb:min-w-0";

    /// <summary>
    /// CSS for each selected tag badge. In single-line mode tags keep their size (and clip) rather
    /// than shrinking to fit.
    /// </summary>
    private string TagBadgeClass => SingleLine ? "bb:gap-1 bb:shrink-0" : "bb:gap-1";

    /// <summary>
    /// Gets the CSS class for the tag remove button.
    /// </summary>
    private static string TagRemoveButtonCssClass =>
        "bb:ms-0.5 bb:rounded-full bb:outline-none bb:hover:bg-secondary-foreground/20 bb:focus-visible:outline-none bb:focus-visible:ring-2 bb:focus-visible:ring-ring";

    /// <summary>
    /// Gets the CSS class for the dropdown item.
    /// </summary>
    internal static string ItemCssClass =>
        "bb:relative bb:flex bb:cursor-pointer bb:select-none bb:items-center bb:gap-2 bb:rounded-sm bb:px-2 bb:py-1.5 bb:text-sm bb:outline-none " +
        "bb:data-[focused=true]:bg-accent bb:data-[focused=true]:text-accent-foreground " +
        "bb:data-[disabled=true]:pointer-events-none bb:data-[disabled=true]:opacity-50";

    /// <summary>
    /// Gets the CSS class for the checkbox.
    /// Uses data-state attribute from Checkbox primitive for checked/unchecked/indeterminate styling.
    /// </summary>
    internal static string CheckboxCssClass =>
        "bb:h-4 bb:w-4 bb:shrink-0 bb:rounded-sm bb:border bb:border-primary bb:flex bb:items-center bb:justify-center " +
        "bb:focus-visible:outline-none " +
        "bb:disabled:cursor-not-allowed bb:disabled:opacity-50 " +
        "bb:data-[state=checked]:bg-primary bb:data-[state=checked]:text-primary-foreground " +
        "bb:data-[state=indeterminate]:bg-primary bb:data-[state=indeterminate]:text-primary-foreground " +
        "bb:data-[state=unchecked]:bg-background";

    // ── Compositional mode support (used by MultiSelectItem) ───────────

    /// <summary>
    /// Gets the current search query for item visibility filtering.
    /// </summary>
    internal string CurrentSearchQuery => _searchQuery;

    /// <summary>
    /// Whether external filtering is active (consumer handles search via SearchQueryChanged).
    /// </summary>
    internal bool IsExternalFiltering => SearchQueryChanged.HasDelegate;

    /// <summary>
    /// Registers an item's value and display text for badge display and EffectiveOptions.
    /// Called by MultiSelectItem on initialization.
    /// </summary>
    internal void RegisterItem(TValue value, string text)
    {
        if (value is not null)
        {
            _itemTextRegistry[value] = text;
        }
    }

    /// <summary>
    /// Unregisters an item's value from the text registry.
    /// Called by MultiSelectItem on disposal.
    /// </summary>
    internal void UnregisterItem(TValue value)
    {
        if (value is not null)
        {
            _itemTextRegistry.Remove(value);
        }
    }

    /// <summary>
    /// Checks if a value is currently selected.
    /// Used by MultiSelectItem to render the checkbox state.
    /// </summary>
    internal bool IsValueSelected(TValue value) =>
        SelectedValues.Contains(value);

    /// <summary>
    /// Toggles a value's selection state.
    /// Used by MultiSelectItem on click.
    /// </summary>
    internal async Task ToggleItemValue(TValue value)
    {
        var currentValues = SelectedValues;

        if (!currentValues.Remove(value))
        {
            currentValues.Add(value);
            // Cache display text so it survives item re-renders during async filtering
            if (value is not null && _itemTextRegistry.TryGetValue(value, out var text))
            {
                _displayTextCache[value] = text;
            }
        }
        else if (value is not null)
        {
            _displayTextCache.Remove(value);
        }

        await UpdateValues(currentValues);
    }
}

/// <summary>
/// Represents the state of the Select All checkbox.
/// </summary>
public enum SelectAllState
{
    /// <summary>No items are selected.</summary>
    None,
    /// <summary>Some items are selected.</summary>
    Indeterminate,
    /// <summary>All items are selected.</summary>
    All
}
