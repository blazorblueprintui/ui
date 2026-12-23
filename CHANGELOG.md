# Changelog

All notable changes to Blazor Blueprint are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

---


## Unreleased (v4.4.0)

A first round of accessibility fixes, aimed at WCAG 2.2 AA (#686). Most need no change in your app, but several alter markup or behaviour, so read the upgrade notes first.

### Upgrade notes

- **Icons without a name are hidden from screen readers.** Lucide, Heroicons, Feather and Font Awesome icons render `aria-hidden="true"` and no `role="img"`, unless they have an `AriaLabel`, `aria-label`, `aria-labelledby` or `title`. Give an icon that stands alone, such as the only content of a button, a name on the icon or the button. Tests that find icons by the `img` role need another selector. The warning sign for a missing icon is no longer a `role="alert"`; its message is in the `title`.
- **An open modal hides the page behind it.** While a Dialog, AlertDialog, Sheet, Drawer or `DialogService` dialog is open, the rest of the page is `aria-hidden`, except `aria-live` regions and popups opened from the modal. Tests that look up page content by role while a modal is open will no longer find it. `TrapFocus="false"` and non-modal sheets leave the page as it was.
- **Closing a modal returns focus.** Focus goes back to where it was before the modal opened, or to the menu button if a menu item opened it. It stays put if the user has already moved it or the page is changing. Code that restored focus by hand can go.
- **Tooltips stay for at least 300 ms after the pointer leaves**, even with `HideDelay="0"`, so the pointer can move onto them. Escape closes an open tooltip before the dialog around it, so closing that dialog takes a second Escape.
- **`BbFieldError` is a `role="alert"`.** Screen readers read an error out when it appears. Pass `role="status"` for a quieter announcement, and remove any live region of your own around it, or errors are read twice.
- **Closed Accordion and Collapsible content is `visibility: hidden`** instead of only having no height, so Tab skips the controls inside. Scripts that focus or measure visible content in a closed panel have to open it first.
- **`transitionend` no longer fires with reduced motion.** With `prefers-reduced-motion: reduce` or `bb-no-animate`, transitions now last `0s` instead of `0.01ms`. This covers your own elements too, so don't rely on the event to finish work in those modes.
- **High Contrast mode adds outlines.** With `forced-colors: active`, every element with keyboard focus gets a 2px outline in the system highlight colour, your own elements included. An unlayered `outline` rule in your app can replace it.

### Added

- **Slider, Progress**: `AriaLabel` and `AriaLabelledBy`, on the components and the primitives. The name goes on the element with the role; an `aria-label` on `BbSlider` landed on a wrapper that screen readers ignore.
- **Focus**: `IFocusManager.ReleaseTrap(trap, returnFocus, fallbackElement)` ends a focus trap and can put focus back. It has a default implementation, so existing implementers still compile.
- **High Contrast mode**: focus, the highlighted option, and selected, pressed and current states are visible with `forced-colors: active`. Switch thumbs, radio dots, slider and progress bars, carousel dots and notification dots are drawn in system colours, and selected table rows get a highlighted edge.

### Fixed

- **Dialog, AlertDialog, Sheet, Drawer**: closing one puts focus back where it was, including for nested dialogs and dialogs opened from a menu or from code. A keyboard user was left at the top of the page before.
- **Drawer**: named by its `BbDrawerTitle` and described by its `BbDrawerDescription`. An `aria-label` on `BbDrawerContent` wins over the title.
- **DropdownMenu, Select, Combobox**: take focus when they open with reduced motion or `bb-no-animate`. The keyboard did not work in them before.
- **Forms**: errors are announced once when they appear, including those from FileUpload and the RichTextEditor link dialog. With `ShowValidationSummary`, `BbDynamicForm` announces only the summary. A slider in a `BbDynamicForm` is named by its field label.
- **RadioGroup**: a group with nothing selected, or only a disabled item selected, can be reached with Tab. Focus lands on the first enabled item and the arrow keys move on from it.
- **Tooltip**: Escape hides it, the pointer can move onto it, and coming back to the trigger during `HideDelay` keeps it open.
- **DataGrid, DashboardGrid, TreeView**: column filter and menu buttons, the widget remove button and tree item actions appear on keyboard focus, not only on hover.

## 2026-12-17 (v4.3.0)

### Upgrade notes

- **Charts format numbers in the app's culture.** Value-axis labels, tooltip values and bar and line labels are formatted with the chart's new `Culture`, which defaults to `CultureInfo.CurrentCulture`. Before, ECharts wrote every number as en-US, so a de-DE app now shows `1.234,5` where it showed `1,234.5`. Set `Culture="CultureInfo.InvariantCulture"` to keep the old output (#666).
- **Line chart dots** are rings filled with the surface the chart sits on (`--bb-surface`) instead of a fixed white, so they match a dark card or theme (#670).
- **BbPdfViewer's zoom level** is written as the current culture writes a percentage (`125 %` in French). It stays `125%` under the invariant culture (#666).

### Added

- **MonthPicker**: `BbMonthPicker` and `BbFormFieldMonthPicker`, a month and year picker with no day, matching `BbDatePicker`'s trigger. `Value` is `DateOnly?` (the first of the month); `MinMonth`, `MaxMonth` and `DisabledMonths` limit it through every way in, including typing with `Editable`. It has a year view, This month and Clear, full keyboard support, and month names, order and era from the current culture (including Thai years and right-to-left).
- **DataMatrix**: `BbDataMatrix` draws a Data Matrix (ECC 200) code as SVG, with a dependency-free encoder in Primitives (`DataMatrixEncoder`, `DataMatrixSymbol`, `Gs1ElementString`) (#652):
  - All six encodation modes, with `Auto` picking the cheapest mix.
  - All 24 square, 6 rectangular and 18 DMRE (ISO/IEC 21471) sizes; a fixed `SymbolSize` overrides `Shape`.
  - Text beyond Latin-1 as UTF-8 behind ECI 26.
  - GS1 DataMatrix (`IsGs1`), from printed `(AI)` notation or an element string, checked for the GS1 character set, fixed lengths, real dates and GTIN, GLN and SSCC check digits.
  - A value that cannot be encoded renders a localized alert instead of throwing; `DataMatrixFormatException.Error` and `Arguments` say why.
- **Charts**:
  - `IsLoading` on every chart covers it with a skeleton at its own size: an outline of the chart type (`ChartLoadingVariant.Shape`, the default), one block (`Block`) or your own `LoadingTemplate` (#662).
  - `Culture` on every chart, `ValueFormat` on `BbXAxis`, `BbYAxis` and `BbChartTooltip`, and `LabelValueFormat` on `BbBar`, taking .NET-style `N`, `P` and `C` formats (#666).
  - `BbReferenceLine`, a target or marker line across a line, bar, area or composite chart, on the value or category axis, with a label, colour, dash and width (#667).
  - `BbChartLegend.Align` places a top or bottom legend at the start, centre or end. A left or right legend reserves room in the grid, sized from the longest series name or set with `Width` (#669).
  - `FillOpacity`, `BorderWidth`, `BorderColor` and `HoverFillOpacity` on `BbBar`. `Hidden` on bar, line, area, scatter and radial bar series and `HiddenNames` on `BbPie` and `BbRose` hide series from code, as the legend does. Tooltips carry the `bb-chart-tooltip` class and bar charts `data-orientation`, for styling (#670).
- **NumericInput**: `Culture` on `BbNumericInput` and `BbFormFieldNumericInput` shows, edits and reads pasted numbers in that culture: `1.234,5` pasted under nl-NL is 1234.5. Without it the input stays in invariant notation, as before (#666).
- **CurrencyInput**: `Culture` on `BbCurrencyInput` and `BbFormFieldCurrencyInput` writes the amount with the culture's separators and symbol position while the currency keeps its symbol and decimals: euros read `€ 1.234,50` in nl-NL and `1 234,50 €` in fr-FR. Without it, amounts are written as in the currency's home culture, as before (#666).
- **DatePicker**: `BbDatePickerInput` gains `InputId` and `AriaDescribedBy`.
- **Localization**: `Chart.Loading`, the nine `MonthPicker.*` keys and the thirteen `DataMatrix.*` keys.

### Fixed

- **CurrencyInput**: a pasted amount is read in the input's culture, so `1.234,50` is 1234.50 rather than 1.2345, and space-grouped cultures accept no-break spaces (#666).
- **DatePicker**: in `Editable` mode, focus returns to the calendar button when the popover closes. It had nowhere to go before. The calendar icons are now `aria-hidden`.

## 2026-12-17 (v4.2.1)

Packages: `BlazorBlueprint.Components` 4.2.1, `BlazorBlueprint.Primitives` 4.2.2 and `BlazorBlueprint.PdfViewer` 1.0.1. Primitives has no 4.2.1; it went straight from 4.2.0 to 4.2.2.

### Upgrade notes

- **DataGrid `SelectedItems`.** `BbDataGrid` has a new `SelectedItems` parameter. A page that wrote `SelectedItems="..."` or `@bind-SelectedItems` before had its value ignored; the grid now selects those rows (#659).
- **`SearchQuery` on MultiSelect, FormFieldMultiSelect and CommandDialog.** `BbMultiSelect`, `BbFormFieldMultiSelect` and `BbCommandDialog` have a new `SearchQuery` parameter. A page that wrote `SearchQuery="..."` or `@bind-SearchQuery` on one of them before had its value ignored; the component now shows that text in its search box. `BbCommandDialog` also invokes `SearchQueryChanged` with an empty string when it closes with a search typed in, as the multi select and combobox already did, and its `Shortcut` now invokes `OpenChanged`, so a bound `Open` follows the toggle. Without that, a parent binding both `Open` and the search re-opened the dialog the moment the shortcut closed it (#659).
- **DataGrid primitive event order.** In `DataGridContext`, sorting and paging (`ToggleSort`, `SetSort`, `GoToPage`, `NextPage`, `PreviousPage`, `ChangePageSize`) now run the sort or page callback before raising the state-changed notification, so a subscriber sees the state after the callback has run (#655).
- **ASP.NET Core floor is 10.0.16.** The libraries now reference `Microsoft.AspNetCore.Components.Web` 10.0.16, the first version without the denial-of-service vulnerability CVE-2026-136568 ([GHSA-rqwp-67g9-2w53](https://github.com/advisories/GHSA-rqwp-67g9-2w53)) in `Microsoft.Extensions.Validation`, which 10.0.14 pulled in.
- **Charts use the page's font.** Chart text (axes, legend, title, tooltip) now uses the font of the element the chart sits in, as every other component does, instead of ECharts' default. A chart that should use another font gets it from CSS `font-family` on the chart or its parent, or from `textStyle.fontFamily` in the option (#668).

### Fixed

- **DataGrid performance** (#655):
  - A page change or sort renders each row once. Before, a page change rendered every row twice and a sort click three or four times, whether or not `State` was bound.
  - Opening or closing a column's filter popover or column menu no longer re-renders the rows. At 100 rows, opening a filter went from 42 ms to 9 ms.
  - Body cells render as plain `<td>` elements, and row and cell classes, pinned-column offsets and column IDs are computed once per render instead of once per cell.
  - A property or template column with a cell template no longer reads and formats the cell's value only for the template to ignore it.
  - In a published WebAssembly build at 100 rows, a page change on a fully featured grid takes about 34 ms and a sort about 53 ms.
- **`ClassNames.cn()`** caches its results, so components that build the same classes on every render skip the Tailwind merge. Class name validation no longer uses a regular expression, and it rejects the same names as before.
- **Text inputs lost typed characters on a slow connection.** On Blazor Server, `BbInput`, `BbInputField`, `BbTextarea`, `BbInputGroupInput` and `BbInputGroupTextarea` with `UpdateTiming.Immediate` or `Debounced` replaced the text with an older value when the server's answer arrived after more had been typed. The typed text is now kept, and a value the server sets (cleared, replaced or reformatted) is applied once the server has caught up with the typing (#663).
- **DataGrid**: `@bind-SelectedItems` now works in both directions. The grid had no `SelectedItems` parameter, so a selection set from code was ignored without an error. Assigning a new collection replaces the selection, matching rows by `ItemKey` when one is set (#659).
- **MultiSelect, FormFieldMultiSelect, CommandDialog**: `@bind-SearchQuery` now works in both directions. Like the grid, they had a `SearchQueryChanged` callback but no `SearchQuery` parameter, so search text set or cleared from code was ignored. A test now fails the build if a component has an `XChanged` callback without an `X` parameter (#659).
- **DashboardGrid**: an idle grid in .NET MAUI Blazor Hybrid no longer asks its script to compact the layout about 250 times a second. A compact that moves no widget also no longer re-renders the grid or raises `OnLayoutChanged` (#658).
- **Keyboard shortcuts**: a `keydown` with no `key`, which Chrome and Edge fire when a value is picked from the autofill list, no longer throws on every page that loads a Blueprint component (#661).
- **Select**: Escape closes the list straight after it is opened with the mouse in Safari, where it was ignored until the list had taken focus (#649).
- **TreeView**: dragging a node shows where it will land again. The drop line used `hsl(var(--primary))`, which is invalid with the oklch theme colours, and a drop inside a node had no style. The line, the target row and the dragged node are now styled in the stylesheet (`.bb-tree-drop-indicator`, `.bb-tree-drop-target`, `[data-dragging]`), so a theme can restyle them, and the line for a drop after an expanded node is drawn below its children (#671).
- **Charts**: text is no longer drawn in ECharts' default font (Microsoft YaHei on Windows) beside a page in the app's own font (#668).
- **Select**: the open list keeps its own compositing layer, for Safari on iPhone, which could leave it unpainted until something forced a repaint (#660).
- **Text inputs**: typing into the middle of the text with `UpdateTiming.Immediate` on a slow connection no longer moves the caret to the end (#665, fixed with #663).

## 2026-11-07 (v4.2.0)

### Upgrade notes

- **Default text parameters are now `null`.** Text parameters that used to default to English now default to `null` and fall back to `IBbLocalizer`, so the rendered English is unchanged. This covers `BbFormFieldCombobox`, `BbFormFieldMultiSelect`, `BbCheckboxGroup.SelectAllLabel`, `BbTimePicker.Placeholder`, `BbCommandInput.Placeholder`, `BbTreeView.SearchPlaceholder`, `BbDynamicForm.SubmitText`, and the `DialogService` option texts (`DialogOptions.ConfirmText`/`CancelText`, `AlertDialogOptions.ButtonText`). Code that *reads* one of these before setting it now gets `null` (#637).
- **`GanttBuilder` throws `GanttBuildException`.** It derives from `ArgumentException`, so `catch (ArgumentException)` still works, but a check for that exact type no longer matches (#637).
- **Input fields use shadcn v4's fill.** Field boxes are now `bg-transparent dark:bg-input/30` with `shadow-xs`, so a theme's `--input` colour shows in dark mode (#611).
- **Floating content stacks above its trigger's layer.** Popovers, dropdowns and selects now take a z-index above any raised container their trigger sits in, instead of a fixed 50 (#609).
- **ASP.NET Core floor is 10.0.14.** The libraries now reference `Microsoft.AspNetCore.Components.Web` 10.0.14 (#639).

### Added

- **BlazorBlueprint.PdfViewer**, a new opt-in package: `BbPdfViewer`, built on PDF.js, with paging, zoom, fit-to-width and download, loading from a URL or from bytes and streams (`LoadDataAsync`). It is in its own package because PDF.js is over 2 MB. The legacy PDF.js build and its image decoders ship with it, so older browsers and scanned documents work (#570).
- **Dialog**: `Position` (`DialogPosition`, nine placements), plus enter and exit animations (`EnterPreset`, `ExitPreset`, `EnterKeyframes`, `ExitKeyframes`, `AnimationDuration`) on `BbDialog` and `DialogOpenOptions`. A closing dialog stays mounted until its exit animation ends, and reduced motion skips the animations (#612, #613).
- **Sheet**: non-modal mode. `BbSheetContent.ShowOverlay="false"` renders no overlay, sets `aria-modal="false"`, doesn't trap focus or lock scroll, and leaves the page usable. `CloseOnInteractOutside` closes it on a pointer-down outside (#626).
- **Overlays**: modal overlays carry `data-slot` (`sheet-overlay`, `dialog-overlay`, `alert-dialog-overlay`, `drawer-overlay`), so they can be styled without relying on generated ids (#626).
- **DataGrid**:
  - `MobileLayout="Stacked"` turns rows into cards below `MobileBreakpoint`. Columns take `MobileLabel` and `HideOnMobile` (#616).
  - `HeaderClass` and `CellClass` on the expand and edit columns (#597).
- **Toast**:
  - `ToastService.Show<TComponent>()` shows a component in a toast. `IToastReference.DismissAsync()` lets it close itself.
  - `ToastData.Icon`, `Content` and `Actions` slots.
  - A toast with `Content` or `Actions` stops auto-dismissing once the user presses or moves focus inside it.
- **Combobox, MultiSelect**: `TriggerId`, `TriggerAttributes` and `IsInvalid`, so a `<label for>` can point at the trigger and the invalid state is announced (#574).
- **ColorPicker**: `ActionButtons` stages the change until Apply, or discards it on Cancel (#600).
- **Keyboard shortcuts**: `RegisterAsync(..., allowInEditable: true)` lets a shortcut fire inside inputs. `BbMenubarItem` and `BbCommandDialog` gain `AllowShortcutInEditable` (#632).
- **Localization**:
  - `DefaultBbLocalizer.EnglishDefaults` lists every key with its English text, and the Localization guide's key table is generated from it (#638).
  - About 90 new keys cover text that was hard-coded English, including barcode, Gantt and form validation messages (#637).
  - `BarcodeFormatException.Error`/`Arguments` (`BarcodeFormatError`) and `GanttBuildException` (`GanttBuildError`) give each failure a machine-readable reason.
- **Theme switcher**: each radius button previews its own corner radius (#601).

### Fixed

- **Overlays**:
  - Overlays can be closed on plain-HTTP sites, where `crypto.randomUUID` is missing (#575).
  - Tooltips and overlays hide when the close render arrives late on Blazor Server (#608).
- **Comma-decimal cultures (cs-CZ, de-DE)**: CSS, SVG, ARIA and `data-*` numbers are written invariantly. This fixes TreeView indentation, Progress, context menu position, icon stroke widths and Rating, and NumericInput keeps its decimals (#577).
- **TreeView**: selection stays fast with thousands of siblings (#622).
- **Toast**:
  - Toasts already showing time out after navigating to a page with another layout (#621).
  - Only error toasts interrupt screen readers; the rest are announced politely through a live region (#630).
- **Text inputs**:
  - `BbInput` and the other text inputs no longer raise `ValueChanged` again on blur with the value typing already raised (#605).
  - `UpdateTiming` and `DebounceInterval` changes apply after the first render.
- **Menus**:
  - The Menubar has a single Tab stop (#634).
  - Clicks inside a portaled submenu keep the Menubar open (#633).
  - Menubar item shortcuts update when parameters change (#635).
  - Keyboard-focused menu items scroll into view (#636).
- **Keyboard shortcuts**:
  - Disposing an older handle no longer removes a newer registration for the same key (#629).
  - Shortcuts ignore IME composition (#631).
- **Forms**: FormFieldSelect, FormFieldCombobox and FormFieldMultiSelect labels point at the trigger, and their invalid state reaches `aria-invalid` (#574). Combobox `aria-controls` names the list that actually opens.
- **DataGrid**:
  - Sticky headers and rows use the surface they sit on (new `--bb-surface` token), so a grid in a dark card no longer shows a darker box.
  - A column width is never stored as zero.
  - Wide `BbDataTable`s scroll inside their border (#617).
- **Other components**:
  - Gauge colours the progress arc with `Color` and `ProgressColor` (#625).
  - DateRangePicker highlights only the picked preset when presets share a range (#582).
  - InputGroup draws one focus ring (#585).
  - MultiSelect's Escape closes only the list inside a dialog.
  - ColorPicker presets label spacing (#598).

## 2026-09-22

### Fixed

- The mobile DateRangePicker preset dropdown reflects the selected dates instead of defaulting to Today. Unmatched or partial selections show Custom; an empty selection shows Select date range.
- Radar tooltips escape data-derived text, preventing HTML injection through labels or series names.
- Signature stroke restoration waits for the drawn pad to mount and initialize, including repeated switches from typed mode.
- Pivot parent headings and Gantt non-working-day bands redraw when their visible metadata changes. Initial Gantt build errors appear immediately.
- ListBox, Slider and Checkbox keyboard navigation preserves Tab behavior; ListBox uses its visible label as its accessible name.
- Chart click callbacks can be added, removed or replaced after initialization without remounting the chart.
- Swipe cancellation discards queued movement updates. Explicitly setting FileUpload's bound `Files` to null clears the selection and releases removed file resources.

## 2026-09-21

### Added

- Accessible names on picker, selection, OTP and upload controls; configurable
  `BbSectionHeader.HeadingLevel`; EditForm expression support for checkbox groups,
  date ranges and file-upload wrappers; and translatable sortable announcements.


- **`BbMapChart` and `BbMap`**: a world choropleth for visitors, sales, and other
  country-level datasets. Bind ISO country codes or English names to numeric
  values, use the automatic color scale or customize it with `BbVisualMap`, and
  enable pan/zoom with `Roam`. Missing values use a separate fill; country clicks
  retain the source dataset index. Natural Earth boundaries ship as a lazy-loaded
  static asset. Includes a website-visitors demo at `/charts/map`.

- **`AsChildDiagnostics.WarnIfUnconsumed<TTrigger>` and `AsChildTriggerDescription`**
  (`BlazorBlueprint.Primitives.Utilities`). The warning every AsChild trigger in the library now
  logs, public so a trigger built outside the library can log it too. Call it from
  `OnAfterRender` on the first render, with the `TriggerContext` the render cascaded. It is public
  because the drawer's triggers live in Components and needed it; the other route, opening
  Primitives' internals to Components, would break at runtime for an app that pairs Components
  with a newer Primitives.

- **`BarcodeFormatException`, in `BlazorBlueprint.Primitives.Barcode`.** An `ArgumentException`, so
  existing catch blocks are unaffected, whose message is safe to put in front of whoever typed the
  value. Every refusal from `BarcodeEncoder` is now one of these.

### Fixed

- Responsive tab adding/reordering, conditional step order, required-chip dismissal,
  runtime upload paste options, custom calendar day names, toggle navigation after
  disabling items, pagination template updates, and signature empty-state reporting.
- Date/time restrictions now also apply to Now and empty-value time stepping.
  `MinuteStep` outside 1–59 and missing/duplicate dock panel IDs fail early.
- Primitive menus now support the documented keyboard and controlled-state behavior.
  Dialog/Sheet close buttons activate once per native keyboard click. Dialog/Popover
  `Modal` now gates outside/Escape dismissal as documented; its legacy name does not
  change focus trapping. Dropdown `Dir` overrides reach portaled content; null inherits.
- Tinted bubble contrast, message alignment, editable-date invalid semantics,
  attachment names, decorative image fallbacks and external-link announcements.
- ScrollToTop observes changing options and late targets, preserves keyboard focus,
  and reports completion after reaching the top. Motion visibility changes respect
  the selected trigger. Map, heatmap and candlestick series honor explicit fills/colors.
- Upload text/errors, AM/PM labels and MultiSelect removal/count labels are localizable.


- **`BbDrawer` reports `OpenChanged` when it is left to itself.** Without `Open` bound, the drawer
  opened and closed but never raised `OpenChanged`, so a page that listened to it without binding
  `Open` never heard anything. `BbDialog` and `BbSheet` report in both modes, and a page cannot tell
  which kind of overlay it is listening to. The drawer now reports too, and only when its state
  actually changed: closing a drawer that is already closed is not reported. Bound drawers are
  unchanged.

- **A trigger in AsChild mode now says so when nothing inside it can use it.** Eleven triggers
  default `AsChild` to `true`: collapsible, popover, dialog, dialog close, sheet, sheet close,
  dropdown menu, hover card, and the alert dialog trigger, action and cancel. In that mode the
  trigger renders no element and no handlers, and passes its behaviour to a child that reads it —
  `BbButton` does. Text, an icon or a plain `<span>` cannot, so the trigger did nothing, its `Class`
  went nowhere, and nothing said why. `<BbCollapsibleTrigger Class="flex gap-1"><LucideIcon ... />
  Details</BbCollapsibleTrigger>` looks right and cannot be clicked.

  The default stays `true`, because the library and existing apps rely on it to put a `BbButton`
  inside without nesting one button in another. What changed is that the mistake is now visible:
  in the Development environment, every one of these triggers logs a warning through `ILogger`
  when nothing read its context. The warning says to set `AsChild="false"` or to put a `BbButton`
  inside, and names any class or attributes the trigger was given, since AsChild mode has no
  element to put them on. Tooltip and hover card already had this warning; all of them now share
  one. `BbDrawerTrigger` and `BbDrawerClose` default to `false`, and warn the same way when
  `AsChild="true"` is set on them. Nothing is logged outside Development.

  The `BbCollapsibleTrigger` XML docs taught the broken form in both of their examples, and so did
  six Dialog code samples on the demo site and the Getting Started page. All of them are fixed.

- **`OnBuilt` no longer rebuilds forever when the page that declares the chart handles it.**
  `BbGantt` and `BbPivotDataGrid` both guarded the callback on a reference comparison against the
  previous build, and both build a brand new object every time — so the guard was never once true.
  `EventCallback.InvokeAsync` calls `StateHasChanged` on whoever handles it; where that is the page
  the chart is written on, its re-render sets the chart's parameters again, which marks it stale,
  which rebuilds, which reports again. Nothing in that circle stopped it, and it hung the circuit
  on Server and the tab on WebAssembly.

  Both now compare what was built. The Gantt walks its rows, the pivot checks its headings and then
  its cells, and both stop at the first difference — one more pass over something the rebuild has
  just worked out, rather than a second build. Compared exactly rather than through a hash, because
  a hash costs the same and brings a small chance of calling two different charts the same: a
  missed report is a silent wrong answer where an extra one is only wasted work.

  The Gantt demo's first example now uses `OnBuilt`, which is both the missing demonstration of the
  parameter and the exact arrangement that used to hang.

- **`BbGantt` no longer wires up JavaScript against an element that is not there.** The chart is
  built in `OnAfterRender`, so on the pass that builds it the document still shows whatever came
  before — on the very first pass, the empty message, which has no chart element in it at all.
  JavaScript setup ran anyway and was handed something that was not an element, which is the red
  error banner that appeared under the charts. The charts still drew, because the gesture handlers
  are attached later.

  Setup now waits for the render after a rebuild, and refuses to run at all while a spinner, an
  empty message or an error is what is actually on screen. Checking only that a chart had been
  built was the mistake: a chart can exist in C# while the markup shows something else entirely.

  **And then it asks the element reference itself**, because every one of those checks only
  *infers* that the element exists. A `BbGanttColumn` registers during the chart's own render and
  invalidates it afterwards, so with columns declared a further pass can land between the build and
  the draw — an interleaving no amount of state-reading can see. An `ElementReference` that no
  render has assigned has a null `Id`, and that is a direct test which cannot be raced. It defers
  rather than disables: the next render wires everything up, and a test holds both halves of that
  so a future guard cannot quietly turn the gestures off instead of fixing them.

  The JavaScript setup also now catches `JSException`. A wiring problem should leave a chart with
  degraded gestures and a readable plan, not a red banner over a chart that drew perfectly well.

- **A Gantt's tree column shows the task name again when the chart declares its own `Columns`.**
  Seven of nine charts on the docs page had a completely empty first column — expander, indent and
  bars all correct, no text. Only the two that declared no columns at all were right, because the
  built-in default column sets `IsTree` on itself.

  The column was reading its own `IsTree` parameter to decide whether to fall back to the task's
  name. But which column carries the tree is the *chart's* decision: with `IsTree` unset on every
  column the first declared one gets the job, and the markup drew its expander and indent while the
  column itself still believed it was an ordinary column. The render call site already knew the
  answer, so it now passes it in.

  Only the tree column falls back. A declared column with nothing to read stays empty, or every
  unconfigured column would print the task's name — a test holds that half too. Sorting was never
  affected; it had the right fallback already.

- **A Gantt's column resize handles are wired on the first mount.** They were drawn but never
  connected on eight of nine charts, so a column edge simply did not drag; changing the zoom, or
  anything else that rebuilt the chart, wired that one up and it worked from then on. No console
  error, no banner — the failure was silent, which is why the element fix above looked complete.

  The redraw signal was being consumed before the element check could run. A pass that bailed out
  waiting for the element threw the flag away, and the pass that finally had an element no longer
  knew a full wiring was owed. Bar drag, resize and progress were unaffected because `initialize`
  is not gated on that flag. The flag is now cleared only once the setup has actually used it, so
  no bail-out can lose it — and the first mount rides the same flag rather than a separate one.

  It still wires only after a redraw. Doing it on every render would trade a silent bug for a slow
  one: on Blazor Server each of those calls is a circuit round trip. Both halves are held by tests,
  so neither can be traded away by accident.

- **`BbBarcode` no longer prints `Arg_ParamName_Name` instead of an error on WebAssembly.** It
  showed `ArgumentException.Message` with the parameter-name suffix stripped off by searching for
  the English wording of that suffix. The wording comes from a framework resource string, and on
  WebAssembly those are routinely trimmed away — what comes back in their place is the resource
  key, the search misses it, and the key lands on the page.

  The encoder now throws `BarcodeFormatException`, whose `Message` is the sentence it was given and
  nothing else, so there is no framework text involved at any point. The parameter name is still on
  `ParamName` for anything that wants it; it is only kept out of what a reader sees. A null value is
  still an `ArgumentNullException`, because that is a mistake in the calling code rather than
  something to show anyone.

---

## 2026-09-20

### Added

- **`BbGantt`, a plan drawn against a timeline: a task list down the side, a bar for every task
  across from it, and arrows for what has to happen first.** The task list and the timeline are one
  table, not two panes kept in step. A Gantt is read across the row — this name, that bar — and two
  scrolling panes can only ever agree about where a row is by measuring each other; sharing the row
  means they cannot disagree. Every position is worked out in C# from the column widths and the slot
  width, so the chart draws the same on Server, on WebAssembly and in print, and nothing has to be
  measured in the browser.

  **Positions are counted in slots, not in days.** Every minor slot is drawn the same width whatever
  it holds, so February and March are the same size at month zoom and a bar's position is worked out
  *inside* its slot. That is what lets one multiplication place a bar at any of the six zoom levels —
  hours under days, days under months, weeks under months, months under years, quarters under years,
  and years on their own — and what lets the grid lines be a repeating gradient rather than one
  element per boundary, which an hour zoom over a quarter would turn into thousands of empty divs.

  **A task with children is a summary and takes its dates and its progress from them.** Progress is
  weighted by how long each child runs, so a fortnight half done outweighs an afternoon finished; a
  summary of nothing but milestones has no length to weigh, so they count equally. It is drawn as a
  bracket rather than a bar, because a summary is the span of what is under it and not a task in its
  own right. A task with no length is a milestone, and so is one whose end is before its start —
  which is a marker rather than a bar running backwards. `RollUpSummaries` turns the lot off where a
  summary carries a baseline agreed separately from the work beneath it.

  **A dependency is drawn, not enforced.** All four types are there — finish to start, start to
  start, finish to finish and start to finish, each named for the two ends it ties — but moving a
  task does not move what depends on it, because rescheduling a plan is a decision about float,
  calendars and who is free rather than something a chart should do behind the reader's back. An
  arrow reaching a task whose row has been folded away is re-tied to the summary now standing in for
  it, and one whose two ends fold into the same row is dropped rather than drawn as a loop. Where the
  two ends face each other the route is three segments; where they do not it goes around the row in
  five, clear of the row's own border line, since drawing the long run on top of the border makes the
  arrow read as going nowhere.

  **Every gesture asks rather than writes.** `AllowDrag` moves a bar, `AllowResize` pulls its edges
  and `AllowProgressDrag` puts a grip on the fill for how far along a task is; all three come back
  through one `OnTaskChange` with `Kind` saying which, carrying all four values so a handler stores
  them the same way whichever fired. `Cancel` snaps the bar straight back. The gesture itself stays
  in the browser, because a pointermove per frame over a Blazor Server circuit is a bar that lags
  behind the pointer; only the finished drag crosses. `SnapToSlot` keeps a plan agreed in days from
  coming back with a start at 09:47.

  **`AllowLinking` draws a dependency by dragging between two bars.** A dot at each end of a bar,
  and the two ends the gesture touched decide the type — leave from the end, drop on a start, and
  that is a finish to start. There is no menu asking which of the four was meant, because the
  gesture has already said it. `OnDependencyCreate` can refuse, which is where a plan puts its loop
  detection; clicking an arrow raises `OnDependencyClick`, which is how one gets deleted. The arrow
  only becomes clickable while linking is on, because an arrow nobody can change is an arrow nobody
  should be able to hit by accident — and a one-and-a-half pixel line is not a target, so a wide
  transparent twin is what the pointer actually finds.

  **The chart says what its shapes mean.** A filled bar is a task, the solid part being what is
  done. A summary is a bracket — a thin line with a leg hanging at each end — because a summary is
  the span of what is under it rather than a task in its own right, and a slightly thinner bar was a
  difference nobody noticed. A milestone is a diamond. `ShowLegend` names them under the chart and
  lists only what that chart actually draws: no milestone entry where there are none, no shading
  entry where nothing is shaded. `ShowTooltip` puts a card on every bar with its dates, its length
  and how far along it is, `TooltipTemplate` replaces the lines. The card is plain markup shown by
  CSS rather than a floating overlay, because a plan can hold hundreds of bars and on Blazor Server
  asking the circuit what to show on every pointer-over is a card that arrives after the pointer has
  moved on.

  **`AllowRowDrag` reorders the task list, and re-parents with the same gesture.** Drop between two
  rows and the task becomes their sibling; drop onto the middle of one and it becomes that task's
  child. `OnTaskMove` carries the target, the position and the `NewParentId` already worked out, so
  a handler that only stores a parent identifier does not have to reason about the two cases. A task
  dropped into its own branch is refused by the chart rather than handed back as a tree that is no
  longer a tree.

  **Adding, deleting and renaming need nothing from the chart.** A column's content is the caller's
  markup over the caller's own task, and the tree column hands the template its whole cell rather
  than wrapping it in a truncating span — so the name can be an input and the last column can be a
  delete button. The chart draws whatever the collection says on the next render.

  **Time runs the way the page reads.** In a right-to-left page the task list moves to the right,
  the timeline starts at the right edge, and the bars, the shading, the today line and the arrows
  all turn round with it. Nothing is configured: everything is placed with logical offsets, which
  mirror on their own. Two things cannot and are handled off `[dir="rtl"]` in the stylesheet — a
  repeating gradient needs a physical direction, and an SVG coordinate system does not flip with the
  page, so an arrow that still pointed right would be pointing backwards in time. A drag reads the
  direction at the moment of the gesture, so dragging towards the right edge moves a task earlier.

  A `BbGanttColumn` carries a width in pixels rather than a share of the space, because the chart
  has to know how wide the task list is before it can place the first bar. `Value` reads the task and is what a sort
  compares — sorting reorders siblings and never moves a child out of its branch — while a column's
  content reads the row, which is the task after roll-up, so a date in the list agrees with the bar
  beside it. `CollapsedIds` names the closed set rather than the open one, unlike `BbDataGrid`'s
  `ExpandedNodes`: a plan is read open, so empty is the state a reader wants first.

  `GanttBuilder` in `BlazorBlueprint.Primitives` is the engine on its own — the tree, the roll-up,
  the timeline and the resolved arrows, with no markup — for drawing a plan somewhere that is not a
  screen.

- **`BbPivotDataGrid`, a cross-tabulation: one field down the side, another across the top, and a
  worked-out value where they cross.** This is the one grid whose columns come from the data rather
  than from a declaration, which is the whole difference between it and grouping in `BbDataGrid` —
  a grouped grid still has the columns you wrote down, where a pivot grows a column for every value
  it finds. A `BbPivotField` goes in `Rows` or `Columns` and a `BbPivotValue` in `Values`, and which
  axis a field belongs to comes from the fragment it is written in, so moving a field between them
  is moving it in the markup.

  **A total is worked out from every item under it, not from the cells it covers.** Items are
  bucketed in one pass and each bucket keeps its items, so a subtotal or a grand total re-runs the
  aggregate over everything beneath it. For a sum the two answers agree and nobody notices; for an
  average they do not, and an average of averages is wrong in a way that is invisible until someone
  checks. The same mechanism is what lets a custom `Aggregate` report a rate or a median for a
  total — it is handed the items, not the numbers above it.

  **Totals read as totals *of* the thing named.** `RowTotals` is a column at the end of every row,
  `ColumnTotals` is a row at the bottom, and the two subtotal flags do the same one level in. These
  meanings are spelled out in the parameter docs and on the demo page.

  `Label` turns a group's value into its heading, so a field can be bucketed or formatted while
  still grouping — and therefore sorting — on the real value: the difference between Jan, Feb, Mar
  and Apr, Aug, Dec. `OnCellClick` makes the cells buttons and hands over the items behind one,
  including behind a total. `ShowFieldPicker` turns declared fields and values on and off without
  the markup changing, and refuses to remove the last value, because a pivot with nothing in its
  cells is not a table. Paging counts outermost row groups rather than rows, so a group is never
  split across a boundary and its subtotal always lands with it.

  `PivotBuilder` in `BlazorBlueprint.Primitives` is the engine on its own — two trees of headings
  and the values where they cross, with no markup — for rendering somewhere that is not a screen.

- **`BbBarcode`, fourteen linear symbologies drawn as SVG, on encoders written from scratch in C#.**
  Code 128, Code 39, EAN-13, EAN-8, UPC-A, Interleaved 2 of 5, Codabar, ISBN, ISSN, MSI, Telepen,
  Pharmacode, POSTNET and the Royal Mail 4-state code. No JavaScript, no image request, no
  dependency: the symbol is part of the rendered markup, which matters more here than for a QR code
  because a barcode is usually printed and a vector stays sharp at whatever size the label turns
  out to be.

  **Checked twice, against two independent implementations.** Every symbol matches zint bar for
  bar — position, width and height, in modules — and every symbology a reader library supports was
  decoded back to its original text by zxing-cpp. That found four real errors along the way: two
  wrong Code 39 punctuation patterns, a reversed two-of-four table in the Royal Mail code, and both
  the start and the stop pattern of MSI. Telepen was nearly dropped, because its bit-to-bar rule
  resisted a confident reading; it went in once each character turned out to be a context-free
  block of sixteen modules, which made the table derivable and then verifiable.

  **The value is a rule, not a string.** Each symbology has its own alphabet, its own length rule
  and its own check digit, and the encoder enforces all three rather than producing a symbol no
  reader will accept. Give EAN-13 twelve digits and the check digit is worked out; give it thirteen
  and it is verified. `BarcodeSymbol.Value` reports what was actually encoded, which is what a
  scanner will report back. `BarcodeEncoder` in `BlazorBlueprint.Primitives` is the encoders on
  their own, handing back bar geometry rather than pixels, for printing somewhere that is not a
  screen. A value that breaks a rule renders a message naming the problem
  character or the expected length, rather than throwing — which on Blazor Server would take the
  circuit down.

  **Two of them carry their data in the bar heights.** POSTNET and the Royal Mail code put every
  bar on the same pitch and vary the shape instead, which survives a sorting conveyor far better.
  The practical consequence is that squashing one destroys the data rather than just making it
  harder to aim at, so `IsHeightModulated` says which you are holding.

  **The printed line is HTML, not SVG text.** The bars stretch freely, because a barcode's width
  comes from its data while its height is a free choice — and stretching SVG text along with them
  turned the digits into unreadable slivers. As HTML the line stays legible at any shape, and it is
  selectable, which is what someone does when the scan fails and they have to key the number in.
  On the retail codes its position either side of the guard bars is part of the standard.
  `GetSvg()` returns a different document for a file: fixed proportions, text drawn inside, colours
  baked in.

  The colours are dark on white in both themes, and there is less room to play than with a QR code:
  a scanner measures the contrast between a bar and the space beside it, and an inverted symbol
  reads as no symbol at all on most hardware. `AddChecksum` adds the optional check character on
  Code 39, ITF, Codabar and MSI, off by default because a reader that is not expecting one reports
  it as data; `ShowChecksum` decides whether it also appears in the printed line. `QuietZone`
  defaults to whatever the symbology asks for, because too little margin is the most common reason
  a printed barcode will not read.

- **`BbQrCode`, a scannable code drawn as SVG, on a QR encoder written from scratch in C#.** No
  JavaScript, no image request, no dependency: the code is part of the rendered markup, so it
  scales, prints and copies like any other vector, and it works the same on Server, WASM and Auto.
  `QrEncoder` in `BlazorBlueprint.Primitives` is the whole of ISO/IEC 18004 — every version from 1
  to 40, all four error correction levels, numeric, alphanumeric and UTF-8 byte modes, Reed-Solomon
  over GF(256), block interleaving, and the eight mask patterns scored by the specification's own
  penalty rules.

  **It was checked against an independent implementation and then against a real reader.** Every
  module of every test vector matches matrices produced by segno — which turned out to pad a
  spurious byte when the bit stream already ends on a codeword boundary, so the reference had that
  one line corrected. Then 161 codes spanning versions 1 to 40 were rasterised and decoded back to
  their original text, and the demo page is checked the same way in a browser: each rendered SVG is
  drawn to a canvas and read back through `BarcodeDetector`. The tests carry the reference matrices
  so a future change that breaks a corner of the spec fails loudly.

  **The colours do not follow the theme, and that is the point.** A reader expects a dark code on a
  light field, and enough of them refuse an inverted one that tracking a dark theme would trade a
  working code for a tidier page. The default is therefore dark on white in both themes, with
  `Foreground` and `Background` there for when that trade is worth making.

  **A QR code is text only a camera can read, so there are two ways to reach it without one.**
  `ShowValue` writes the value out as selectable text; `AriaLabel` says what scanning the code does
  and defaults to the value where the value is short enough to read aloud. Someone using a screen
  reader cannot point a phone at their own screen.

  `ModuleShape` draws rounded or dotted modules, and keeps the three finder squares solid whichever
  shape is chosen, because a reader finds those before it reads anything else. `Image` puts a logo
  in the middle and raises the error correction level to Quartile on its own, since the image is
  damage the code has to absorb; `ImageSize` is clamped to 30% of the width. `GetSvg()` hands back
  the rendered markup as a standalone document with an intrinsic pixel size, which is all a
  download needs. A value past the version 40 capacity renders a message rather than throwing,
  which on Blazor Server would take the circuit down. `OnEncoded` reports the finished grid —
  `Matrix` is also there, but a parent builds its markup before its children re-render, so reading
  it from markup gives the previous grid.

- **`BbPickList`, two lists and the buttons that move options between them.** Pick rows and press
  a button rather than dragging. On a list long enough to need a scrollbar that is the difference
  between a usable control and a frustrating one — and unlike a drag, it works from the keyboard.
  Each pane is a `BbListBox`, so the whole listbox keyboard pattern comes with it: arrows, `Space`,
  `Shift` to extend a range, `Ctrl+A`, typeahead.

  **One binding, not two.** `Options` holds every option and `@bind-Values` holds the ones picked;
  the available pane is whatever is left. Two bound collections — a `Source` and a `Target`, as
  most pick lists take — can drift out of step with each other, putting an option in both panes or
  in neither, and nothing can be asked to reconcile that afterwards. The picked order is kept as
  moved rather than as listed, because a pick list is usually building an ordered thing: a set of
  columns, a playlist, a sequence of steps.

  **The move-everything buttons move what a search has left visible, not the hidden rest.** That
  needed `BbListBox` to expose its search term, which it now does through a bindable `SearchText`,
  so the pick list can tell what is actually on screen rather than guessing. Both sides share one
  definition of what a search matches, because two copies of that rule would drift and the symptom
  would be a button quietly moving rows nobody could see. A button that would do nothing is
  disabled rather than silently inert.

  `OptionDisabled` marks an option that cannot move, and the move-everything buttons leave it
  where it is — which is how a required column stays put. `Orientation` stacks the panes with up
  and down arrows for a narrow screen; the horizontal layout already stacks on small screens and
  turns its button column into a row when it does. `OnMove` reports which values moved and which
  way.

- **`BbListBox`, an always-visible list of options.** No trigger, no popover: the choices stay on
  screen, which is what a settings panel, a transfer list or a filter pane wants. `SelectionMode`
  picks between one (`@bind-Value`) and many (`@bind-Values`), and it takes the same
  `SelectOption<TValue>` that `BbSelect` and `BbMultiSelect` already take, so options move between
  them unchanged.

  **The list is the keyboard control the popover ones are not.** The list inside `BbSelect` and
  `BbMultiSelect` has no arrow-key handling of its own — it does not need any, because the popover
  owns focus. A listbox has no popover, so it carries the whole ARIA pattern itself: one tab stop
  rather than one per option, an active option tracked through `aria-activedescendant` and scrolled
  into view as it moves, arrows, `Home`/`End`, `PageUp`/`PageDown`, `Space` to toggle, `Shift` with
  an arrow or a click to extend a range from the last option touched, `Ctrl+A` to take everything,
  and typeahead — where pressing one letter repeatedly walks through the options starting with it
  rather than searching for "ccc" and finding nothing. Single selection selects as it moves, the
  way a native list does; multiple selection moves without selecting until you say so.

  **Select-all sits above the list, not inside it,** because an option that selects the other
  options gets announced as one of the choices and takes a place in the arrow-key order. It covers
  what the search box has left visible rather than the hidden rest — a control that quietly
  selected rows the person could not see would be worse than no shortcut at all. The per-option
  indicator is a drawn box rather than a real checkbox for the same class of reason: a focusable
  control inside every option would be a second tab stop and a second thing to announce, when
  `aria-selected` already carries the state.

  `OptionDisabled` takes the whole option rather than a value, so the rule can read either; the
  arrow keys step over a disabled row instead of stopping dead on it. `ItemTemplate` owns the row
  content while the indicator is still drawn. `ShowSearch`, `Height`, `EmptyMessage`, `Label`,
  `AriaLabel` and `Disabled` round it out, and `ValueExpression`/`ValuesExpression` wire it to
  `EditForm` validation.

- **`BbSignature`, a signing field, on the new `BbSignaturePad` primitive.** Sign by drawing or by
  typing a name. `@bind-Value` gives back a `SignatureValue` carrying `Kind` (`Drawn` or `Typed`),
  the signature as `Svg`, and the typed `Text`. `GetPngAsync` and `GetStrokesAsync` pull the other
  two forms on demand, because neither belongs in an event that fires on every stroke.

  **The typed route is on by default and it is the accessible one.** A drawn signature cannot be
  given with a keyboard, a switch or a screen reader. `AllowTyped="false"` removes it, and the demo
  says plainly what that costs: only do it where a drawn mark is a legal requirement and another
  route exists outside the field. No font is bundled for the typed signature — it uses the
  handwriting families that ship with the common systems, ending in the generic `cursive`.

  **The ink engine is ours, about 300 lines, no new dependency.** A signature drawn as straight
  lines between pointer samples looks like a mouse scribble. Two things make it read as ink: the
  path is a cubic Bezier through the samples rather than a polyline, and the stroke thins as the
  pen speeds up. `MinWidth`, `MaxWidth` and `VelocityWeight` tune the second. All of it runs in the
  browser — C# hears one call when a stroke finishes and nothing while one is being drawn, so a
  Blazor Server circuit carries a handful of messages per signature rather than one per pointer
  move. Pointer events are coalesced where the browser offers them, so a high-rate pen produces a
  smooth curve rather than a faceted one.

  **Only geometry is stored, so the ink follows the theme.** Colour is resolved from the element at
  render time and the pad repaints when the theme changes, rather than leaving a white signature on
  a page that just went light. The samples are kept in CSS pixels and replayed after a resize or a
  move between monitors, which is also how `UndoAsync` and `SetStrokesAsync` work.

  **The three output forms differ in what they can defer.** SVG is the one to store: one path per
  curve rather than the thousands of dots the canvas draws, so it stays small and keeps the taper,
  and its ink is `currentColor`, so the same markup renders dark on paper and light on a dark page.
  It carries an intrinsic width and height for an `<img>` tag and a PDF, plus `max-width:100%`, so
  dropping a signature drawn on a wide pad into a narrow column shrinks it instead of cutting it
  off. PNG has nowhere to defer the colour to, so it is redrawn at an explicit colour — defaulting
  to black, deliberately not to the theme's ink, because exporting a dark theme's near-white stroke
  onto the white background a PDF wants produces a blank page. `GetPngBytesAsync` returns the same
  image without the data-URL padding, for saving and uploading. The raw samples are the smallest
  form and the only replayable one, and they carry the timings, which is what a later check of how
  a signature was written needs.

  **Every export is streamed rather than returned.** A Blazor Server circuit caps an incoming hub
  message at 32KB by default, and a real signature clears that on all three forms at once — a
  300-sample scrawl is roughly 22KB of SVG and 41KB of PNG. Returning one tore the circuit down
  mid-call, so the component never got its answer and the page stopped responding with nothing on
  screen to say why. Streams are chunked by the framework and are not subject to the cap, so no
  host has to raise a limit it could not have known about.

- **`BbSwipeArea`, a headless swipe gesture primitive.** Wrap any content and hear about swipes
  across it: `OnSwipe` reports a completed gesture with its `Direction`, `DeltaX`, `DeltaY`,
  `Distance` and `Velocity`; `OnSwipeMove` follows the pointer while it is down; `OnSwipeCancel`
  fires when a gesture that reported movement ends without committing, which is the signal to
  spring back whatever `OnSwipeMove` was drawing. `CancelAsync()` abandons a gesture when something
  else takes over mid-swipe.

  **The gesture maths stays in the browser.** A swipe costs one call into C#, not one per pointer
  move, which on Blazor Server is the difference between a handful of circuit messages and a
  message per mouse move for the length of the drag. `OnSwipeMove` is the exception and it is
  opt-in twice over: with no handler attached the browser sends nothing at all, and with one it
  sends at most a call every 50ms with a single call in flight, so a slow circuit drops
  intermediate positions rather than queueing them behind the finger.

  **A swipe commits on distance or on speed.** `Threshold` (50px) is the distance; `MinVelocity`
  (0.5 px/ms) lets a shorter flick through, because a quick 30px flick reads as a swipe to the
  person making it and a distance-only test throws it away. The velocity path carries a 16px floor
  of its own: a 3px tap wobble over 5ms computes to 0.6 px/ms and would otherwise clear any
  velocity bar worth setting. Velocity is measured over the last 100ms of travel rather than the
  whole gesture, so a drag that stalls before the finger lifts does not report the speed it started
  with. Set `MinVelocity` to `double.PositiveInfinity` to judge on distance alone.

  **`TouchAction` maps to the CSS `touch-action` property** — `Auto`, `PanX`, `PanY` or `None` —
  rather than calling `preventDefault` on pointer events. It is the difference between telling the
  browser which directions it may scroll before the gesture starts and asking it to undo a scroll
  it has already handed to the compositor, which arrives too late and is ignored outright on a
  passive listener. A horizontal swipe in a page that scrolls vertically wants `PanY`.

  `Axis` (`Both`, `Horizontal`, `Vertical`) decides which directions are reported, so a
  mostly-vertical drag on a horizontal area is judged on how far it went sideways rather than
  firing something unintended. Directions are physical — `Left` means the pointer moved left — and
  do not flip in a right-to-left layout; a component that means "forward" maps that itself, next to
  the thing being navigated. The gesture takes pointer capture, so a swipe that runs off the edge
  of the element still counts.

  **A swipe is never reachable by keyboard.** Whatever the gesture does needs a second, visible
  route as well. The demo page says so where it cannot be missed.

### Changed

- **`BbTabsList` can now add, close, rename and reorder its tabs.** Four flags — `Addable`,
  `Closable`, `Renamable` and `Reorderable` — each paired with a callback. Every one is off by
  default, and a flag without its callback draws nothing at all: an affordance that does nothing
  when it is used is worse than no affordance. `BbTabsTrigger` can override any of the three
  per-tab flags for itself, which is how one tab stays pinned while the rest close.

  **None of the four changes the tabs.** Each asks, and the caller changes the collection the tabs
  are written from — the same bargain `BbGantt` makes, and for the same reason: the order and the
  names live wherever the caller keeps them, and a component that wrote to its own markup would be
  guessing. `OnMove` therefore has no `Cancel` flag, because nothing has moved to put back;
  declining to apply it is the refusal. `OnRename` does have one, because there *is* something to
  undo — a refused rename reopens the editor with what was typed still in it, rather than making
  someone retype a long name because one character clashed.

  **Every gesture has a keyboard route**, which decided the markup. The close affordance is an
  `aria-hidden` span rather than a nested button, because a `role="tab"` element must not contain
  another interactive element; the keyboard closes with `Delete` instead, announced on the tab
  itself rather than as a second stop inside it. The add button sits *beside* the tablist rather
  than in it, so it is its own tab stop and never reports itself as a tab. `F2` renames, `Enter`
  commits, `Escape` cancels, and an empty box is a cancel rather than a request for a nameless tab.
  `Ctrl` with an arrow key moves a tab one place and does not wrap at either end — a tab that
  jumped from last place to first would read as a bug whichever way the move was meant.

  **A move reads its position from the DOM, not from the component tree.** Reordering a keyed list
  changes no parameter, so Blazor moves the existing components without running any child
  lifecycle: an order held in C# from registration time is wrong from the first move onwards. One
  interop call per keypress is the price of an index that cannot drift, and a keypress is not a
  per-frame event.

  The wrapper element these need is only rendered when one of the behaviours is actually on, so a
  plain tab list keeps exactly the markup it has always had.

- **`datagrid-columns.js` is now `table-columns.js`, shared by `BbDataGrid` and `BbGantt`.** It was
  already generic — it works off `data-column-id`, a `colgroup` and one callback — and only the name
  said otherwise. Two things had to give for a second caller: columns are matched to their `<col>` by
  identifier rather than by position, because a Gantt's `colgroup` also holds one entry per timeline
  slot and those are not columns anyone can drag; and the table's locked width is seeded from what
  the table actually measures rather than from the sum of the draggable columns, so a table with
  columns this file does not manage is not squashed down to the ones it does. No public API changed.

---

## 2026-09-19

### Added

- **The last two chart gaps: a rose and a sankey.**

  `BbRoseChart` draws a pie whose sectors vary in radius as well as angle, so a set of categories
  ranks by length instead of by an angle the eye is bad at judging. `BbRose` derives from `BbPie`
  rather than repeating it, so the donut hole, the labels, the leader lines and a child
  `BbCenterLabel` all work here unchanged — and a fix to the pie's label handling reaches the rose
  as well. `Mode` is the one addition: `RoseMode.Radius` keeps the pie's proportional angles and
  adds radius on top, so a sector carries the value twice and a small one stays visible;
  `RoseMode.Area` gives every sector the same angle and varies the radius alone, which is the honest
  choice for a fixed set of categories — twelve months, seven days — rather than parts of a whole.

  `BbSankeyChart` shows how a quantity splits and recombines as it moves between stages. Bind a
  collection of **links** rather than of nodes: `BbSankey` reads a source name, a target name and a
  value from each row, and derives the node list from the names in the order they are first seen,
  which is also the order they take their colours from the chart palette. Hovering a node dims
  everything it is not connected to, which is the reason to draw a sankey rather than a bar chart.

  **A sankey is a directed acyclic graph.** ECharts throws out of its layout when the links form a
  cycle, and a thrown layout blanks the whole chart rather than dropping the one bad ribbon — so a
  link that would close a cycle, including a link from a node to itself, is left out in C# and the
  rest of the diagram is drawn. A row missing either name is dropped because a link needs both ends,
  and a row whose value is not a number is dropped rather than coerced to zero, because a
  zero-width ribbon reads as a real flow that happens to be tiny.

  A node in the outermost column points its label at the edge of the canvas, where ECharts draws it
  and lets it overflow — the reason a sankey so often ends in a clipped `B` where `Bounced` should
  be. Those nodes are given the opposite `LabelPosition`, so the text turns inwards and stays
  readable however long the name is. `SankeyNodeAlign` names a physical side, not a reading-order
  one: ECharts computes the layout and does not mirror it under `dir="rtl"`. `Draggable` is off by
  default, unlike ECharts itself, because a dragged node stays where it was dropped with no way back
  short of a reload.

- **Five new components for links, search highlighting, image fallbacks, scroll-to-top navigation, and unsaved-change prompts.**

  `BbLink` is the inline counterpart to `BbButton`. A button with `ButtonVariant.Link` looks like a link but keeps a button's height and padding, so it breaks the rhythm of a paragraph; this renders a bare anchor on the text baseline. Four colour treatments including one that inherits the surrounding text, underline always / on hover / never, and a focus ring that follows the text rather than a box, so a link that wraps mid-sentence reads as one link. `Target="_blank"` adds `rel="noopener noreferrer"` for you, and `ShowExternalIcon` appends an icon with a screen-reader note.

  `BbHighlighter` marks the parts of a string that match a search term, so a result list can show why each row matched. Matched runs render as `<mark>`, which browsers and screen readers already treat as "relevant to a search", so the highlight is not colour alone. One term or many; overlapping matches merge into one run rather than nesting. `WholeWord` stops a short term marking a fragment inside every other word. The text renders as text, so a term from a search box cannot inject an element.

  `BbImage` shows something sensible when a source cannot be loaded: your own content, a second URL, or a neutral placeholder. A bare `<img>` with a dead URL leaves a broken-icon box and the alt text, which reads as a bug rather than missing data. The fallback keeps the image's accessible name and inherits your classes, so a round thumbnail stays round. `OnError` fires as well, so a dead URL can be logged. Lazy by default; turn it off above the fold.

  `BbScrollToTop` is a floating button that appears once a container is scrolled and returns it to the top. It renders nothing below the threshold, so it costs no tab stop on a short page. Point it at a scrolling panel with `Selector` or leave it watching the document. Built on `BbFab`, so placement, shape and safe-area handling match, and the scroll is animated only when the visitor has not asked for reduced motion.

  `BbExitPrompt` holds a navigation while there is unsaved work. A navigation inside the application is refused and the component's own `BbAlertDialog` asks, so the wording and buttons match the rest of the interface; closing the tab or reloading arms the browser's own prompt, which shows its own wording because that cannot be set from script. The handler refuses first and reissues the navigation from the button rather than from inside the router's pipeline — navigating from inside it moved the URL without rendering the destination.

- **Right-to-left support.** `BbDirectionProvider` sets the writing direction for everything inside it, so the library mirrors for Arabic or Hebrew. Wrap the layout in it, including the overlay hosts. It renders no box of its own — `display: contents` — so adding it changes no layout; it writes a `dir` attribute and cascades a `DirectionContext`. `TextDirection.Auto`, the default, follows `CultureInfo.CurrentCulture`, which is what every component did before the provider existed, so nothing changes until you ask for it.

  Layout mirrors through CSS rather than through C#: every spacing, border, radius and alignment utility the library ships is now logical — `margin-inline-start`, not `margin-left` — across 110 files. A convention test keeps it that way, and carries the list of files where a physical side is genuinely correct, each with its reason. Overlays are covered too: a popover, menu or dialog copies the direction from the element that opened it as it opens, the same mechanism that already carried a local theme across the portal boundary, so the provider works even when `BbPortalHost` sits outside it. Alignment needed no change — `PopoverAlign.Start` and `End` already resolve against the writing direction.

  Arrow keys follow the reading direction in tabs, toggle groups, radio groups, menus and the tree: Right moves the way the items are drawn rather than the way the key points, while Up and Down never flip. In the tree it is ArrowLeft that opens a node.

  **Geometry mirrors too.** The components that place content with pixel or percentage maths read the direction at the moment of the gesture, so the maths agrees with the paint. `BbSlider` and `BbRangeSlider` fill from the reading edge and treat a click there as the minimum; their horizontal arrows swap while Up and Down keep their meaning. `BbCarousel` already flipped its own translation and keyboard — its arrows now sit outside the leading and trailing edges. `BbScheduler` places events past the time gutter on the reading side, and its drag preview clears the gutter on the correct side. `BbEventCalendar` multi-day bars run the other way and square off at the correct join. `BbDashboardGrid` drags and resizes along the reading direction, with each widget's handles on its logical edges. `BbDock` mirrors its drop zones, tab order and drop indicator together, so a drop lands where the indicator says. `BbResizable` grows the leading panel when the handle moves towards the leading edge.

  **What does not mirror, by design.** A parameter that names a physical side keeps its promise: `SheetSide`, `DrawerDirection`, `SidebarSide`, `ToastPosition`, `BadgeDotPosition`, and the `PopoverSide` an overlay reports. Pass the other value if you want the other side. See the Right-to-Left guide.

- **`BbChip` and `BbChipSet`.** A chip is the interactive counterpart to a badge: it carries a selected state, a dismiss button, or both. Five variants and three sizes, each variant with its own selected treatment, plus an `Icon` fragment that takes an avatar as readily as an icon. A chip renders as a plain span until something makes it interactive, so a static chip is not announced as a button; a selectable one carries `aria-pressed`, and the dismiss button gets its own accessible name from `DismissLabel` or the localized `Chip.Dismiss`.

  `BbChipSet<TValue>` owns the selection for its chips — `None`, `Single` or `Multiple` — and supplies their default variant, size, dismiss button and check mark. Chips stay non-generic and carry their value as `object`, so a set needs one `TValue` rather than one per chip; the set unboxes on every operation, and a chip with no value, or a value of the wrong type, falls out of the selection rather than throwing. `Required` keeps at least one chip selected. Dismissing a chip inside a set drops its value from the selection first and then reports it, so a filter cannot stay selected after its chip has gone. `ShowCheckMark` is off by default because the mark widens the chip as it appears, which reflows a wrapped row.

- **`BbFab`.** A floating action button: raised, pinned to a corner, carrying the one main action of a screen. It is built on `BbButton`, so it works as an `AsChild` trigger — that is how a speed dial is composed, with the button opening a `BbDropdownMenu` instead of running an action. Five placements written in logical properties, so the corner follows the reading direction, pinned to the viewport or to the nearest positioned ancestor through `Fixed`. It sits above a bottom navigation bar and below the overlay layer, and clears the device safe area so a home indicator cannot cover it. Supplying `ChildContent` widens the button with a label. Corners follow the theme's radius by default — the same `rounded-md` every other component uses — and `Shape="FabShape.Circle"` makes it a full circle instead, or a pill once it carries a label. An icon-only button needs `AriaLabel` — it has no text of its own.

- **`BbStepper` and `BbStep`.** A progress indicator for a sequence of steps, horizontal or vertical, with optional per-step content rendered only while that step is active. It is deliberately not a form: it holds no `EditContext`, validates nothing and renders no navigation buttons, which is what separates it from `BbFormWizard`. State is derived from position — behind the active step is complete, ahead is pending — and `BbStep.State` overrides that, which is how an error or a skipped step is shown. `Clickable` turns each marker into a button, and a `Disabled` step refuses activation. The indicator is an ordered list, the active step carries `aria-current="step"`, and each step adds hidden text with its position and its state, so a state is never colour alone.

- **Active hours.** `ActiveHours` names the part of each weekday the schedule is about, and everything outside it is muted. A day with no range is muted end to end, so weekends need no entry; two ranges for one day mute the gap between them, which is how you get a lunch break. Times are wall times in the display zone, so a day that gains or loses an hour keeps the same clock boundaries. Start is inclusive and End exclusive; `TimeOnly` cannot express 24:00, so `TimeOnly.MinValue` as the End runs to the end of the day. Muted slots say so to a screen reader rather than relying on the tint. An empty list — the default — mutes nothing.

  `BlockOutsideActiveHours` turns muting into refusal: the slots are disabled, their context menu is suppressed, and any drag or resize landing outside is rejected. In Month, which has no time axis, it closes only the days with no range at all. It guards the pointer and keyboard surfaces — it does not validate the `Events` you supply, and `CreateEvent` stays open as the programmatic escape hatch.

- **Name your own time zones.** The editor listed every IANA zone the host supports — roughly 600 of them, labelled by identifier, so `Australia/Sydney` read as "Australia/Sydney". `TimeZones` takes a list of `SchedulerTimeZone(Id, Title)` and shows only those, under your names. IDs are validated when the parameter is set, so you cannot rename your way into a zone that does not exist. An event already stored in a zone you did not list is still offered, so opening it cannot quietly move it to whichever zone happened to sort first. Leaving `TimeZones` empty keeps the old full list.

- **Your own fields in the event editor.** `SchedulerEvent` is no longer sealed: derive from it to carry a description, an agenda, a customer ID. `Clone()` is virtual and a protected `CopyTo()` handles every field the base type owns, so an override only writes its own. `NewEventFactory` decides the type of a newly created event — without it a new event is the base type and your fields have nowhere to live. `EditorContent` then renders your fields in the editor; render `@context.DefaultContent` to keep the built-in ones and add around them, or leave it out to replace them. The context carries `Draft`, `IsNew`, `Scope` and `DefaultContent`.

  **Forgetting the `Clone()` override drops your fields on the first edit, drag or resize.** `CopyTo` narrows that risk; it does not remove it.

- **`BbScheduler` gains a Month view.** `SchedulerView.Month` renders six week rows — always six, so the grid height does not change between months — with multi-day events drawn as bars across the days they cover and single-day events as chips. Previous and Next step a calendar month rather than six weeks. `MaxEventsPerDay` caps each cell; a bar spends that budget in every day it covers, so a day carrying one shows fewer chips and counts the difference into its own "+x more". Resources act as a filter here rather than lanes, because a month cell cannot carry a column per resource. `AllowDrag` and `AllowResize` are ignored in Month: the pointer code derives times from the time grid's fixed 40px-per-slot lane geometry, which a month cell does not have.

- **All-day events.** Set `SchedulerEvent.IsAllDay` and the event draws as a bar in a band above the time grid instead of a block inside it. The band does not scroll with the day, and its columns are pinned to the lane columns below. `Start` and `End` are then read as dates in the event's `TimeZoneId` and their time components are ignored, so flipping the flag on existing timed data is safe. **`End` is exclusive** — a single all-day event on the 14th runs from the 14th to the 15th — which matches iCalendar's `DTEND` and keeps the existing half-open range checks unchanged; the editor asks for the last day the event covers and converts.

  Recurrence for an all-day event is measured in **whole local days**, never a fixed `TimeSpan`. A day that gains or loses an hour to daylight saving is 23 or 25 hours long, so a stored 24-hour duration drifts and lands the bar on the wrong day. Zones that advance the clock at midnight start the day at the first valid wall minute. `MaxAllDayRows` caps the band and reports the rest through the same "+x more" the month cells use.

- **Multi-day all-day events are one bar, not a chip per day.** Runs that overlap stack into rows, longest at the top; runs that never touch share a row. A run leaving the visible range is squared off at the join, and both halves carry the whole event's dates in their `aria-label` rather than their own segment's. With two or more resources visible the band groups by resource — one row per resource, one column per day — rather than mirroring the day-major lane order below it: lanes run Mon/Room A, Mon/Room B, Tue/Room A, so one room's two-day event occupies non-adjacent columns and no single bar could span them. The band then stops lining up column-for-column with the grid, which is the price of drawing the bar correctly. Narrowing `VisibleResourceIds` to one resource restores the alignment.

- **Choose which resources to show.** `VisibleResourceIds` is a two-way bindable list of resource IDs: null shows every resource, an empty list shows none and says so, and the empty string selects the Unassigned lane. `ShowResourceFilter` draws a `BbMultiSelect` in the toolbar bound to the same property, so a built-in picker and an application's own UI cannot disagree. Off by default, so existing schedules are unchanged.

- **Context menus on slots and events.** Right-click an empty slot for New event; right-click an appointment for Edit event and Delete event. Delete confirms without opening the editor first. Both menus are replaceable through `SlotContextMenuContent` and `EventContextMenuContent`: render the context's `DefaultItems` to keep the built-in entries and add your own around them, or leave it out to replace the menu entirely. The slot context carries `Start`, `End` and `Resource`; the event context carries the `SchedulerOccurrence`.

- **`BbScheduler.ToolbarContent`.** The toolbar is rendered inside the component, so there was no way to restyle or rearrange it. Render `@context.DefaultContent` to keep the built-in toolbar and add around it, or leave it out to replace it. The context carries read state plus the three commands that cannot be expressed from outside: `Navigate` knows the step size for the current view (one day, seven days, one month), and `GoToToday` resolves today in the schedule's time zone rather than the server's. `Date`, `View`, `FirstDayOfWeek` and `VisibleResourceIds` stay ordinary bindable parameters.

### Changed

- **Quill 2.0.3 now ships inside the package, so `BbRichTextEditor` needs no setup.** The host page no longer needs a `<script>` and a `<link>` for Quill — until this change, forgetting them left the editor dead with nothing but a console error to say why, which was the one component in the library that did not just work on install. The interop loads `lib/quill/quill.js` and `lib/quill/quill.core.css` from the package's own static assets on first use, with the same lazy single-flight shape the ECharts renderer already uses: nothing is fetched on a page with no editor, and fourteen editors on one page still fetch once. Quill's dist build is UMD rather than ESM, so it is loaded through a `<script>` tag rather than a dynamic `import()`, which is the only way the two loaders differ. A host that wants a different Quill build keeps full control: `window.Quill` is checked first, so loading your own copy before the first editor renders leaves the bundled one untouched. The stylesheet is injected unlayered, exactly where a host's own `<link>` put it, so the themed overrides in `blazorblueprint.css` — which are `!important` inside `@layer components` — still win as before. Quill's BSD 3-Clause notice is in `THIRD-PARTY-NOTICES.txt` alongside the ECharts and Tailwind ones. This adds roughly 214 KB of static assets to the package.

- **Clicking a scheduler event highlights it instead of opening the editor.** Double-click it, press Enter while it is focused, or use the context menu's Edit event. This matches what an empty slot already does, and it stops a stray click on the way to a drag throwing the editor in your face. Highlighting is exclusive: selecting an event clears a highlighted slot or day, and vice versa. Two occurrences of one series highlight independently.

- **Month view creates and edits like the other views.** Double-click anywhere in a day cell — not only the day number — to open the editor for a new event at `StartHour`. Double-click an event to edit it. Right-click empty space for New event, or an event for Edit and Delete.

- **Clicking an empty scheduler slot highlights it instead of opening the editor.** Double-click it, or press Enter while it is focused, to create an event; Space highlights without creating. Enter created an event before this change and still does, so keyboard users lose nothing. The highlight is exactly one slot tall, is keyed to the lane as well as the time so the same hour in two resource lanes stays distinct, and clears on navigation, a view change or a resource-filter change. A drag that finishes over an empty slot creates nothing.

### Added

- **A themed reconnection dialog for Blazor Server.** Give the host page an element with
  `id="components-reconnect-modal"` and the framework drives it rather than building its own overlay
  and injecting its own stylesheet — the plain white box most Server applications ship with. The
  styling is in `blazorblueprint.css` and every colour is a theme variable, so the dialog matches the
  application in light and dark with nothing to configure, including a customised theme.

  It cannot be a Blazor component: the dialog exists because the circuit is down, so nothing can
  render. What ships is CSS plus a block of markup to paste, covering all seven states the framework
  sets — reconnecting, counting down to the next attempt, paused, reconnected, failed, resume-failed
  and rejected — with the attempt counter, a spinner while it is still trying, and Try again and
  Reload buttons only where they can actually help. One block of markup serves every state through
  `data-when`.

  The rules sit in the `components` cascade layer rather than `bb`, deliberately: the markup belongs
  to the consumer's host page, so their own utilities are above it and win without `!important`.
  Writing different markup, or pointing Blazor at another element through
  `reconnectionOptions.dialogId`, both work as well. See the Reconnection guide.

### Fixed

- **`dark:` utilities followed the operating system instead of the dark-mode toggle.** Dark mode is
  switched by putting `.dark` on `<html>` — `theme-init.js` before first paint, `theme.js` on every
  later change — but the library's Tailwind build never declared a dark variant, so v4's default
  applied and every `bb:dark:` utility compiled into `@media (prefers-color-scheme: dark)`. Nine
  utilities across `BbBadge`, `BbTextarea`, `BbBubble` and `BbTreeView` therefore ignored the toggle:
  on a machine set to light, a dark-themed application kept light badges and input backgrounds.
  Components that colour themselves from CSS custom properties were never affected, which is why it
  went unnoticed. `@custom-variant dark (&:where(.dark, .dark *))` settles it against the class.

  The same trap catches an application running its own Tailwind build, and that is where it was
  reported from ([#348](https://github.com/blazorblueprintui/ui/discussions/348)): your `dark:`
  classes need the same one-line variant or they key off the operating system too. Documented in
  [THEMING.md](THEMING.md) and the [v4 migration guide](V4-MIGRATION-GUIDE.md), beside the default
  border-colour rule — it is the same shape of problem ([#559](https://github.com/blazorblueprintui/ui/issues/559)).

- **The radial chart's centre label sat off-centre, and its chart title vanished.** The label in the
  middle of the donut was drawn half its own size up and to the left. The title carried
  `left: "center"` and `top: "middle"` to place the block, and `textAlign`/`textVerticalAlign` as
  well; ECharts treats those as alternatives, not as a pair, and given an explicit `textAlign` it
  skips the shift that compensates for the anchor. Line alignment inside the block moves to
  `textStyle.align`, which is what the two-line value-and-title label actually needed.

  Separately, a radial bar borrows the chart title to draw that centre text, because a polar bar
  series has no centre label of its own — so a chart that set both `Title` and a `BbCenterLabel`
  silently kept only whichever was written last. ECharts accepts an array of titles, so both now fit.

- **Radial bar labels no longer overwrite each other.** `ShowLabels` placed each label at the angular
  midpoint of its own bar, so bars carrying similar values put their labels in the same wedge and the
  names piled up illegibly however large the chart was drawn. Each label now sits at the start of its
  own ring, where the rings are a bar-width apart and the names stack instead of colliding.

- **DataGrid cell editors no longer cover Save and Cancel, or wreck a checkbox.** The editor slot reset every direct-child `button`, which was wrong in both directions. A combobox and a multi select wrap their trigger in a container, so the reset never reached it and the trigger kept its own default width — 200px and 300px — inside a narrower cell, overflowing the slot and painting straight over the addon holding Save and Cancel. Both buttons stayed in the DOM, visible and reachable by keyboard, so nothing short of a hit test showed the problem. Meanwhile a checkbox, switch or toggle editor *is* a plain button, so the same reset stretched it to the full cell and stripped its border, leaving an unchecked cell looking empty.

  The reset now targets popup triggers by `aria-haspopup`, which reaches a wrapped trigger and never touches a checkbox or a multi select's tag chips. The slot clips its overflow and the addon owns its own stacking context, so no editor can cover the buttons that commit or cancel the edit whatever it renders. Reported against `4.0.0-beta.9` with measurements.

- **Month view no longer claims no resources are selected when one is.** The empty state inferred emptiness from the lane count, and Month builds no lanes at all, so filtering to a single resource and switching to Month replaced the grid with "No resources are selected". It now asks the filter directly.

- **The scheduler's date heading no longer jumps above the navigation on a narrow container.** The heading carried an ungated `row-start-1` while its neighbouring `col-start-2` was gated at the `@4xl` container breakpoint (896px). Below that width the toolbar grid collapses to one column, and grid places explicitly positioned items first, so the heading claimed row 1 and pushed the previous/today/next buttons and the view controls into rows 2 and 3. Reported from the documentation site.

- **The scheduler's time-zone label no longer reads as part of the view button group.** It shared a `gap-2` flex row with the week-start select and the Day/Week/Work week buttons, so the 8px beside it was the same 8px that separates the buttons from each other. The three view buttons now form their own group, which also stops them splitting across a wrap boundary mid-group.

- **A context menu opened near a viewport edge no longer falls off screen.** `BbContextMenuContent` positioned itself at the raw pointer coordinates and never measured against the viewport. It now flips back across the pointer when it does not fit, the way a native context menu does, and clamps when it fits on neither side. Not new, and not specific to the scheduler, but a tall scrolling scheduler is where it showed up.

- **`TagInputTrigger.Blur`.** `BbTagInput` could only commit a tag on a keystroke — Enter, comma, space, tab or semicolon — so text the user had typed but not confirmed was thrown away when they clicked elsewhere. Add `Blur` to `AddTrigger` and leaving the input commits it. It is the only trigger that is not a key, and it is off by default, so nothing changes unless you ask for it.

  It commits the text that was typed, not a highlighted suggestion: leaving the field is not a way to accept a suggestion nobody confirmed. The commit rides the delay that already defers closing the suggestion list, so clicking a suggestion adds that suggestion and cancels the blur, and returning focus cancels it too — neither path can add a tag twice. Tab needs no special case: when Tab is also a trigger it commits on the keystroke and clears the text, so the blur behind it finds nothing. Text that fails `Validate`, `MaxTags`, `MaxTagLength` or the duplicate check stays in the input and is reported through `OnTagRejected`, exactly as on Enter.

### Changed

- **A multi-day event in `BbEventCalendar` is one bar, not a chip in every day it covers.** An event running Thursday to Saturday drew three identical chips, so it read as three separate events that happened to share a title — the other half of [#544](https://github.com/blazorblueprintui/ui/issues/544). It is now a single bar across the days it covers, in both the month and the week view. Runs that overlap stack into lanes, longest at the top; runs that never touch share a line. An event crossing a week boundary becomes one bar per row, squared off at the join so the two halves read as one event, and both halves carry the whole event's dates in their `aria-label` rather than their own segment's. Bars are positioned with a `calc()` over the seven-column grid, so they stay on the column boundaries at any width with no measuring and no JavaScript.

  **What changes for you.** Tab order: a three-day event was three buttons and is now one, or one per week row when it wraps. `MaxEventsPerDay`: a bar spends that day's budget in every day it covers, so a day carrying a bar shows fewer chips and counts the difference into its "+x more"; bars past the budget are dropped into the same overflow rather than growing the row. The week view has no such limit — it is one tall row — so every bar is drawn there. The agenda view is unchanged: it is a chronological list, and listing each day separately is the point of it. `EventClass` and `EventTemplate` apply to bars exactly as they did to chips.

### Documentation

- **Running your own Tailwind build needs one rule in your own stylesheet: the default border colour.** Tailwind's preflight sets `border: 0 solid`, and that shorthand resets `border-color` to `currentColor`. Both stylesheets write their preflight into the shared `base` layer at the same specificity, so whichever loads last wins — and that is the application's. Without the rule an application's own `border`, `border-b` and so on render in the text colour rather than the theme's grey; library components are unaffected, because they carry their own colour on a `bb:`-prefixed utility. Not new in v4 — the default has sat in `@layer base` since at least 3.17.0 — but v4 is the release that makes running your own Tailwind build alongside the library safe, so more people do it, and upgrading is when you rebuild your CSS and notice. Documented in the [v4 migration guide](V4-MIGRATION-GUIDE.md#3-every-utility-in-blazorblueprintcss-is-prefixed-bb) and [THEMING.md](THEMING.md), and the migration checklist no longer claims there is nothing to do.

### Fixed

- **The calendar's day grid is centred instead of hanging to the left.** The seven day cells are a fixed `w-9` each — 252px — while the table is as wide as the month and year selects above it, which is wider. The rows were left-aligned, so the difference showed as dead space to the right of the dates. It appeared when the year select was widened from 80px to 100px (`b39be911`) to stop the year truncating, which is why it looked like it came from nowhere. The header row and every week row now centre their cells, so the day names stay over their columns and the space falls evenly on both sides. `BbDatePicker`, `BbDateRangePicker` and `BbDateTimePicker` embed the same calendar and pick the fix up with it.

---

## 2026-09-18

### Added — Component expansion

- **DateInput and TimeInput** with culture-aware segments, keyboard navigation/increments, nullable drafts, inclusive bounds, read-only/disabled behavior, optional pickers and EditContext validation.
- **Sortable keyboard interaction and menu composition.** Sortable supports pickup/reorder/drop/cancel, connected-list transfer with Control+Left/Right, typed move/drop predicates, a reusable handle and custom inert drag previews. DropdownMenu, ContextMenu and Menubar gain shared submenu and radio-item families; ContextMenu also gains checkbox items.
- **Theme presets and scoped appearance.** Density, font family, surface and menu options persist with existing colors and radius. ThemeScope carries local settings into floating overlays; ThemeSwitcher can expose design settings. Applications supply font assets.
- **DataView selection, grouping and list virtualization.** Stable keys preserve selections after item reloads; group headings remain mounted. Virtualization covers loaded list rows, while provider fetching stays page/batch based. MobileToolbar places sorting and FilterContent in a bottom sheet. Local data is no longer truncated when pagination is hidden.
- **Practical form controls.** MultiSelect adds FooterContent and CloseAsync. FilterBuilder adds saved presets, searchable fields and per-field value editor templates. Select gains a bottom-sheet presentation with shared option behavior and near-bottom loading.
- **Mobile components.** AppBar, BottomNav/BottomNavItem, NotificationBadge, QuantityStepper and SectionHeader, plus Drawer viewport snap points with pointer/keyboard resizing and optional drag dismissal.
- **Reusable motion.** Motion presets/custom keyframes and viewport/hover/press/manual triggers; HeightAnimation for expansion and resizing; SelectionIndicator; PageTransition, ScreenTransition and RenderStateProvider. Animations honor reduced motion, cancel stale work, and retain usable prerendered content. Screen/page transitions animate incoming content; they do not retain outgoing routes.
- **Carousel and navigation.** Carousel adds autoplay with pause/resume, drag navigation, measured responsive slide bounds, visible slide counts, gaps, indicators and index/change callbacks. Sidebar gains a Pill collapsed mode, compact navigation, inset spacing and a shared selection indicator.
- **Small controls.** Semantic/soft Badge variants and BadgeIcon, ToggleGroup Required/Scrollable options, and solid/dashed/dotted Separator patterns. Required toggle groups retain the last selection; applications supply the initial value.
- **Discoverable component inventory.** Document all 42 new styled components and six supporting headless menu components in README. The component homepage, sidebar and command search share the same grouped demo-page catalog, with one destination per actual demo. Standalone mobile and motion components have focused pages; composition helpers stay in their owning component's examples and API references. Sidebar and homepage badges identify new components only; API-reference badges mark specific v4 additions against the v3.17 release.
- Permanent live examples, copyable snippets and API reference entries accompany each addition.
- **Browser regression coverage.** Add a Playwright suite for Server, WebAssembly and Interactive Auto in Chromium and WebKit, covering keyboard navigation, mobile overlays, scoped themes, scheduler editing and Auto's transition to WebAssembly.

### Breaking Changes

Every breaking change in v4 is documented in one place — the **[v4 migration guide](V4-MIGRATION-GUIDE.md)**. Its
checklist is the complete list; each row links to the section explaining what to change and why.
They are summarised here only so this entry is not silent about them.

| # | Breaking change | Severity |
|---|---|---|
| [0](V4-MIGRATION-GUIDE.md#net-10-minimum) | v4 requires .NET 10 or later; .NET 8 and .NET 9 cannot consume it | **High** |
| [1](V4-MIGRATION-GUIDE.md#1-bbdrawertrigger-and-bbdrawerclose-render-a-real-button) | `BbDrawerTrigger` and `BbDrawerClose` render a real `<button>` | **Medium** |
| [2](V4-MIGRATION-GUIDE.md#2-bbtooltiptriggeraschild-now-defaults-to-false) | `BbTooltipTrigger.AsChild` now defaults to `false` | **Medium** |
| [3](V4-MIGRATION-GUIDE.md#3-every-utility-in-blazorblueprintcss-is-prefixed-bb) | Every utility in `blazorblueprint.css` is prefixed `bb:` | **Low**–**Medium** |
| [4](V4-MIGRATION-GUIDE.md#4-portal-host-components-moved-to-blazorblueprintprimitives) | The portal host components moved to the `BlazorBlueprint.Primitives` namespace | **Low** |
| [5](V4-MIGRATION-GUIDE.md#5-navigationmenucontext-trigger-registration-is-keyed-by-the-trigger) | `NavigationMenuContext` trigger registration is keyed by the trigger | **Low** |
| [6](V4-MIGRATION-GUIDE.md#6-parameters-that-never-did-anything-are-gone) | Parameters that never did anything are gone — `BbCalendar.Mode`, `CalendarMode`, `BbCommand.CloseOnSelect`, and `Stacked`/`StackGroup` on the six series that cannot stack | **Low** |

`CalendarMode` and the members in row 6 are the only public API removed in v4. Row 4 is the only
type that moved. Everything else in the surface is additive.

### Added

- **DataGrid cell and batch editing.** `DataGridEditMode.Cell` saves each accepted cell independently; `DataGridEditMode.Batch` stages changes until the batch is committed. Drafts are isolated through `EditItemFactory`, validated before saving, and retained when persistence rejects a change. Applications provide deep-copy factories and atomic batch persistence. Editors support keyboard save/cancel and custom text, numeric, date, select and checkbox controls; accepted changes reapply the active sorting.
- **`BbScheduler` for time-slot scheduling.** Day, Week and WorkWeek views include resource lanes, overlapping appointments, a Bb component event editor, and delete confirmation. Week view offers a bindable Monday/Sunday start through `FirstDayOfWeek`/`FirstDayOfWeekChanged`. WorkWeek always shows Monday–Friday, navigates in seven-day steps, and preserves the full-week start preference.
- **Scheduler drag, resize and slot sizes.** Drag events to move them between times and resource lanes, or extend the top/bottom borders to change start/end times. Gestures snap to `SlotMinutes`, including 15, 30 and 60 minutes, and use the same persistence/rejection callbacks as editor saves. `AllowDrag`, `AllowResize` and `ReadOnly` control interaction.
- **Scheduler recurrence and time zones.** Daily, weekly, monthly and yearly rules support editing one occurrence or an entire series, with independent event/display IANA time zones and validation of skipped or repeated daylight-saving times. `EnableTimeZones="false"` hides zone controls and uses `TimeZoneId` for display and editing while preserving stored instants and recurrence zones.
- **Form field wrappers for the five new bindable controls.** `BbFormFieldDateInput`, `BbFormFieldTimeInput`, `BbFormFieldTreeSelect`, `BbFormFieldCascader` and `BbFormFieldQuantityStepper` complete the set: every control in the library that exposes a `ValueExpression` now has a wrapper that supplies the label, helper text and validation message. Each was already built for `EditContext`; only the surrounding field was missing. `BbFormFieldTreeSelect` reads `ValuesExpression` in `Multiple` mode and `ValueExpression` otherwise, so the validation message follows whichever one you bind. `BbCascader` gains the `Required` parameter `BbTreeSelect` already had, and `BbCascader`, `BbTreeSelect` and `BbQuantityStepper` gain `AriaDescribedBy` — without it a wrapper had no way to point the control at its own error text.

- **`BbTreeSelect` and `BbCascader`.** Searchable hierarchy pickers with stable keys, form bindings, clear/disabled states and leaf-only selection. TreeSelect supports single/multiple selection with cascading parent checkboxes and indeterminate states. Cascader provides column navigation, full-path search, optional branch selection and keyboard/RTL navigation; opening a selected path or expanding a branch reveals the newest column.
- **FileUpload transport lifecycle.** Optional `UploadHandler` callbacks receive a size-limited browser stream and cancellation token, report progress, and support cancellation and retry. Browser file references survive subsequent selections; retry starts a fresh attempt from zero. Applications supply the upload destination.
- **`BbEventCalendar.ContainerClass`.** Styles the view container — the month grid, the week grid or the agenda list — rather than the root, which also wraps the toolbar and so could not be used to size the calendar itself. The same classes apply in every view, so a height survives a switch between Month, Week and Agenda. Pair `Class="flex h-full flex-col"` with `ContainerClass="grow overflow-auto"` to fill the space a page gives you. Requested in [#544](https://github.com/blazorblueprintui/ui/issues/544).
- **`BbDataView.SearchDebounceMs`.** The toolbar search now waits out a typing pause before it filters, with the same 300 ms default as `BbDataGrid` ([#543](https://github.com/blazorblueprintui/ui/issues/543)).

### Fixed

- **Card and other borders no longer render near-black in an application that runs its own Tailwind build.** The default border colour was a bare `* { border-color: var(--border) }` in the shared `base` cascade layer. A consumer's own Tailwind writes its preflight into that same layer, and preflight's `border: 0 solid` resets the colour to `currentColor` — two `*` selectors, one layer, identical specificity, so whichever stylesheet the page links second won. Link `blazorblueprint.css` first, which is what the prefixed-utility fix for [#496](https://github.com/blazorblueprintui/ui/issues/496) encourages, and every library border turned the foreground colour. The rule now matches on the class attribute instead, which settles it on specificity rather than link order, and stays in `base` so a consumer's own `border-*` utilities still win. Scoped to the library's own prefixed classes, so it never touches consumer markup ([#527](https://github.com/blazorblueprintui/ui/issues/527)).
- **`BbDataGrid` global search honours `SearchDebounceMs` again.** The search field was left on `BbInput`'s `UpdateTiming.OnChange` default, which reports only on blur or Enter — so the grid's own `Task.Delay` debounce never started, an `ItemsProvider` was not called while typing, and clearing the box did not reload until the field lost focus. The input now debounces in the browser at `SearchDebounceMs`, so a run of keystrokes costs one provider call rather than one per key, which matters most on Blazor Server. `BbDataView`'s toolbar search had the same defect and takes the same fix ([#543](https://github.com/blazorblueprintui/ui/issues/543)).
- **A live `<BbPortalHost />` no longer reports itself missing.** Registration was a boolean, and two hosts overlap more often than that allows: `BbPortalHost` is itself two category hosts, and a layout swap initialises the incoming page's host before the outgoing layout's host disposes. Whichever disposed first cleared the flag for the host still rendering. It is a count now, clamped so an unbalanced dispose cannot poison a later registration ([#545](https://github.com/blazorblueprintui/ui/issues/545)).
- **Extra HTML attributes no longer crash a render.** `BbDialog`, `BbSheet`, `BbPopover`, `BbHoverCard`, `BbAlertDialog`, `BbAlertDialogPortal` and `BbDataGridColumnVisibility` forwarded captured attributes to a component that could not accept them, so a single `data-testid` threw `InvalidOperationException`. `BbColorPicker`, `BbDateRangePicker`, `BbTimePicker`, `BbThemeSwitcher` and `BbResponsiveNavContent` now render those attributes on their trigger instead of losing them; the context-only roots accept them and log once that they have nowhere to go.
- **Attributes that were accepted and then dropped.** `BbTextarea`, `BbDatePicker` and `BbInputGroupButton` now render them. `BbFormFieldCheckbox` applies them in every orientation, `BbFormSection` whether or not it collapses, and `BbFormFieldTimePicker` on the picker rather than the surrounding field.
- **Dangling `aria-describedby`.** `BbFieldDescription` and `BbFieldError` took an `Id` and never rendered it, so every `BbFormField*` control pointed its `aria-describedby` at an element that did not exist.
- **ARIA state attributes bound to booleans.** `aria-expanded`, `aria-hidden`, `aria-selected`, `aria-checked`, `aria-disabled` and `aria-current` rendered with an empty value when true and vanished when false across Collapsible, Tabs, Menubar, DataGrid, Sidebar, Rating, Calendar and RangeSlider. They now render `"true"` and `"false"`.
- **Keyboard traps and double activations.** RadioGroup suppressed the default action of every key, so Tab could not leave the group. The Switch toggled twice per Space press, and a DropdownMenu trigger using `AsChild` opened and closed again on one Enter.
- **ToggleGroup semantics and focus.** Single-select groups are a `radiogroup` of `radio` items reporting `aria-checked`, not buttons reporting `aria-pressed`. Arrow keys move from the item that actually holds focus, and items remove themselves from the group when they are removed from the page.
- **HoverCard.** Moving the pointer from the trigger onto the card no longer closes it, and `data-side` is written in lower case so the slide-in animation matches.
- **NavigationMenu triggers** each register their own slot; every one of them previously overwrote the last.
- **Parameters that did nothing** now work: `BbSelect.Open`/`OpenChanged`, `BbCommand.Disabled`, `BbCommandVirtualizedGroup.LazyLoadBatchSize`, `BbSlider.Orientation` and `BbRangeSlider.Orientation`, `BbResizablePanel.Collapsible`, `BbToastProvider.MaxToasts`, `BbDataGridHierarchyColumn.IndentSize`, `BbRadialBarChart.EndAngle`, `Color` on `BbPie` and `BbFunnel`, `BbSidebarMenuAction.ShowOnHover`, the `--sidebar-width-mobile` token, and `BbFill` inside `BbLine` and `BbRadar`. Text and numeric inputs now push configuration changes to the browser after the first render.
- **`BbNativeSelect` with an enum.** Choosing an option reported the enum's default, because the conversion went through `Convert.ChangeType`. A `Value` set before the user picked anything is also shown as selected.
- **Charts sharing one colour.** `ChartConfig.GetColor` returned `--chart-1` for any key the config did not name, so a partially configured chart drew every remaining series the same colour. It returns `null` now and the chart palette cycles.
- **DataGrid grouping with `Virtualize` and an `ItemsProvider`** renders rows when a `GroupedItemsProvider` is supplied, instead of nothing at all.
- **Inline styles are merged, not replaced.** A consumer `style` attribute on `BbScrollArea`, `BbAspectRatio`, `BbSkeleton` and the Command group/separator overwrote the component's own positioning and sizing.
- **`BbQuantityStepper` and `BbNumericInput`** no longer wrap past the end of the numeric range: ArrowUp at `int.MaxValue` used to land on `Min`.
- **Native `<dialog>` without `showModal()`** falls back to the JavaScript strategy rather than rendering a dialog with no modal behaviour.
- **Overlay options survive either registration order.** `AddBlazorBlueprintPrimitives(configureOverlays)` before `AddBlazorBlueprintComponents()` silently lost the configuration; `AddBlazorBlueprintComponents` also takes `configureOverlays` directly now.
- **Hard-coded English** in the Sortable announcements, the DataGrid column-visibility menu and filter buttons, and the FilterBuilder Apply/Clear buttons and group labels now goes through `IBbLocalizer`.
- **Primitives on their own.** `primitives.css` defines the utility classes the primitives render, so a Primitives-only app no longer shows Sortable's screen-reader text as body copy or gets a Menubar overlay with no size.
- **Escape cancels a DashboardGrid pointer drag**, which it had only ever done for a keyboard drag.
- **Resizable panels can be resized from the keyboard.** Each handle is a `role="separator"` with `aria-orientation`, `aria-controls` and `aria-value*` reporting the panel in front of it, a localized `aria-label` (`Resizable.ResizeHandle`, overridable per handle with `AriaLabel`) and a tab stop. Arrows move 5%, Page Up/Down 20%, Home/End go to the minimum and maximum. It was a plain `div` with a pointer handler, while the documentation described all of the above.
- **`InputConverter<T>` parses enums.** It went through `Convert.ChangeType`, which cannot produce one, so an enum-typed input fell through to "no converter registered".
- **The Dialog and Sheet primitive roots unsubscribe from their context.** Both had a `Dispose()` the component never declared `IDisposable` for, so Blazor never called it.
- **NavigationMenu triggers unregister.** The trigger list is keyed by the trigger rather than by a position, so a trigger removed from the page leaves with its entry and arrow-key navigation stops stepping onto a button that is no longer there.
- **More inline styles merged rather than replaced.** `BbResizablePanelGroup`, `BbResizablePanel`, `BbChartBase`, `BbDashboardGrid`, `BbDropdownMenuContent`, and the Menubar content and DashboardWidget primitives let a consumer `style` overwrite their flex sizing, grid template or `display: none`.
- **Documentation corrections.** `BbTooltipTrigger.AsChild` is documented as defaulting to `false`; the Tooltip, Dialog, Message, DataView, MultiSelect, CopyText and Carousel snippets compile and do what they claim; every localization example uses `localizer.Set(...)` rather than an options object that does not exist; candlestick click values are documented as `[index, open, close, low, high]`; the Resizable demo describes the accessibility it has rather than the accessibility it does not; `THEMING.md` explains that `:root { --font-sans }` overrides `ThemeFont`; and the WebAssembly demo host loads `themes.css` like the other two.
- **Modal keyboard containment.** Tab and Shift+Tab enter the trapped controls when initial focus is on a container or non-tabbable listbox, preventing WebKit from moving focus behind a Select bottom sheet. Empty modals retain focus on their container.
- **Drawer focus restoration.** Closing a drawer with Escape, its close button, the backdrop or a dismiss gesture returns focus to the trigger that opened it, including composed triggers. Navigating away does not restore focus into the departing page.
- **Menu demo documentation.** Remove empty secondary API headings from Dropdown Menu, Context Menu and Menubar; their references remain in the final API section.
- **Scheduler vertical scrolling.** Demo schedules now include all 24 hours and initially scroll to 8 AM, instead of omitting hours outside short example ranges. The scroll region fits the viewport, retains sticky day headings and can receive keyboard focus. `InitialScrollHour` sets the initial display-zone hour without changing the rendered range or resetting scrolling on later renders.
- **Cached core scripts.** Revise both the core JavaScript entry URL and its relative dependency URLs so stale sidebar exports cannot disable an upgraded demo circuit.
- **Demo sidebar sizing.** Restore the standard sidebar width and align v4 badges at the trailing edge of each component row. Every badge sits on one vertical line, in the sidebar's own right gutter: a sub-menu insets both edges and a nested one insets again, so the right inset is dropped at each level. Long labels stay on one line and end in an ellipsis, with the full name on the row's `title`.
- **Mobile Shop recipe and focused component demos.** Move the combined shopping experience into Recipes with separate product browsing, cart editing and account screens. App Bar, Bottom Navigation, Notification Badge, Quantity Stepper and Section Header each have their own demo. Motion, Height Animation, Selection Indicator, Page Transition, Screen Transition and Render State Provider also have separate pages. The previous mobile-controls URL remains a recipe alias.
- **Scheduler repeat editor.** Daily, monthly and yearly choices no longer ask for an interval. Weekly events offer labelled weekday checkboxes, restore saved selections and require at least one day. Monthly/yearly repeats use the start date. Replace the raw custom-rule input with plain-language preservation of existing advanced schedules, which are kept until explicitly replaced. Optional occurrence limits remain available.
- **Demo documentation review.** Restore the original main-menu order while keeping Components and related pages alphabetized. Standardize accessibility and keyboard guidance across component demos, fill missing API references, consolidate stray API cards beneath one heading, and correct stale Tooltip placement and FieldError collection types. New APIs carry `v4` badges; established components such as Sortable do not gain a new-component sidebar badge.
- **TimeInput selectors.** Use `BbSelect` for AM/PM both inline and in the clock popup, and for the popup’s numeric choices. Preselected values display correctly, and period changes preserve minutes and obey read-only/disabled state.
- **Scheduler navigation and editor.** Center the date heading and group Previous, Today and Next together. Today navigates to the current date in the schedule's time zone while preserving the view and week-start choice. Clicking the editor backdrop keeps the draft open.
- **Sidebar demo organization.** Place floating pill navigation and animated selection examples alongside the collapse/navigation examples, each with its code snippet. Keep accessibility guidance after the examples and the new component APIs in the final API reference.
- **TreeSelect keyboard actions.** Space expands/collapses the focused branch without selecting it. Enter selects and closes in single mode, including the current selection; in checkbox mode, it checks/unchecks the item while keeping the popup open. LeafOnly selection rules and standalone TreeView keyboard behavior are preserved. Revised the primitive bundle and tree-keyboard asset URLs so cached scripts do not retain the previous key mapping.
- Generate Tailwind CSS before static asset discovery, fingerprinting and compression, including CSS missing on a clean checkout. This prevents stale asset metadata and empty compressed stylesheet responses in the demo hosts. Added a check for all hosts and optional live HTTP delivery.
- **DataGrid editors preserve column widths.** Inline `BbInputGroup` save/cancel actions fit inside the existing cell without widening the column or moving neighbouring columns.
- **Hierarchy pickers match the standard Bb controls.** TreeSelect and Cascader use consistent chevrons, search rows and focus styling. Parent selection reaches collapsed/filtered descendants, and closing a TreeSelect preserves its search through the exit animation to avoid flicker.
- **Scheduler event layout and scrolling.** Appointment content is top aligned with spacing between overlapping events. Native component scrollbars follow the light/dark theme.
- **Picker focus and overlay dismissal.** Date pickers restore focus after selection, Enter opens a Select without a second native click closing it, and overlay exit waits ignore unrelated child animations.
- **A vertical slider now lays out vertically.** Both `BbSlider` and `BbRangeSlider` put the track in a row container, and the track carries `grow`, which follows the flex main axis — so a slider asked for vertically stretched its 8px track across the full width of its container instead. Vertical sliders stack on the cross axis, and the fill is pinned to the bottom edge it grows from. `BbSlider.Orientation` was read nowhere at all: the value reached the primitive, which already handled vertical, but the styled layer drew the result horizontally either way. `BbRangeSlider` shows its value tooltips to the right of a vertical track and its tick marks to the left, so the two cannot overlap. Give the container a height; the slider fills it.
- **Consumer `group-*` and `peer-*` variants reach the library again.** Tailwind resolves those variants against a literal marker class, and a consumer's own build emits `:where(.group)` — never `:where(.bb\:group)`, because it never sees the `bb` prefix. Every marker the library shipped carried the prefix alone, across 30 components, so anything a consumer hooked onto one silently matched nothing: a collapsed `BbSidebar` kept the labels and chevrons `group-data-[collapsible=icon]:hidden` was meant to hide, a label next to a disabled `BbCheckbox` or `BbSwitch` never dimmed, and a `BbCollapsibleTrigger` chevron never rotated — all visible in the demo's own pages. `ClassNames.cn` now carries the bare twin of any marker it keeps, named ones (`peer/menu-button`) included; a `group-*` *variant* is an ordinary utility and still ships prefixed only, which is what [#496](https://github.com/blazorblueprintui/ui/issues/496) was about. A marker handed straight to a component's `Class` parameter is the one path the merge cannot see, because a primitive concatenates `Class` verbatim — `BbDataGrid`'s header row did exactly that, and a convention test now fails on it.

### Documentation and Packaging

- **The `BbPortalHost` setup snippets carry their `@using`, and the missing-host warning checks it first.** An unresolved Razor tag is not a build error, so a missing using turned `<BbPortalHost />` into a literal `<bbportalhost>` element and every overlay silently stopped rendering. Alongside the namespace move above, both READMEs now show the using in the layout snippet and name the symptom, and the warning walks through the `@using` check — including the v3 namespace — before anything about render modes ([#545](https://github.com/blazorblueprintui/ui/issues/545)).
- **Getting Started dialog snippets name components that exist.** The page showed `<Dialog>`, `<DialogTrigger>` and the rest under `@using BlazorBlueprint.Components.BbDialog`, which is not a namespace — every tag was `Bb`-prefixed and the using is `BlazorBlueprint.Components`. The primitive snippet mixed a fully qualified root with unqualified children; it now shows one `@using` and notes that primitives and components share type names, so a file imports one namespace or fully qualifies the tags. Two Next Steps links pointed at routes that no longer exist.
- **Previous/next component navigation in the demo header.** Two buttons beside the sidebar trigger step through `ComponentCatalog.DemoPages`, the same flattened list the sidebar, the component homepage and the command search already walk, so "next" always means the next row the reader can see. They disable at the ends and render nothing off that list — on the homepage, a guide or a primitive page there is no meaningful neighbour to offer.
- Slider gains a vertical example with a live demo, a copyable snippet and an `Orientation` API reference entry. The Controlled Sidebar demo wraps its menu labels in a `span`, which is what icon mode hides.
- **More snippets naming components that do not exist.** The Lucide, Heroicons, Feather and Font Awesome pages showed `<Button>` where the live example beside them used `<BbButton>`, and a CopyText note asked for `<PortalHost />` rather than `<BbPortalHost />`.
- **Dead demo links and a broken image.** The Primitives index advertised a Combobox primitive; there is no such primitive, only the styled `BbCombobox`. The Sidebar demo's avatar `Source` was relative to the page rather than the base path, so it 404'd and always fell back to the initial. The ResponsiveNav demo's `/docs` and `/login` links now use the `#` placeholder the rest of that file already uses.
- Add permanent DataGrid editing, Scheduler, TreeSelect, Cascader and upload lifecycle demos with code examples, accessibility notes and API references. New pages appear in the sidebar, command search and component catalog; editing demos cover several input types, validation recovery and ordering after saves. See [PR #536](https://github.com/blazorblueprintui/ui/pull/536).
- Complete README acknowledgments and include library licenses and upstream notices in all six NuGet packages. Bundle browser-library notices as static assets, restore Floating UI and tw-animate-css license headers, and retain ECharts subcomponent notices.
- Correct Lucide and Font Awesome package license expressions to account for their embedded artwork, while retaining MIT for their C# wrappers.

### Performance

- **Paged DataGrid queries fetch the requested page.** For `IQueryable` sources without client-side search, grouping, hierarchy or row virtualization, counting and `Skip`/`Take` stay on the query provider. Full-data CSV exports run the filtered, sorted query on demand; keep its provider alive until export. `ItemsProvider` remains the asynchronous option for remote data, and formatted search and grouping retain their full-data behavior.
- **Command search shares filtered results and an item-index lookup.** Visible items no longer each rebuild and scan the whole filtered list. Search, filter and item changes invalidate the cache; callback-only changes do not.
- **Slider, RangeSlider and ColorPicker drag feedback is immediate in the browser.** Live .NET updates are coalesced to the latest distinct value, normally no more than every 50 ms, with one callback in flight. Release and cancellation flush the final value. RangeSlider captures pointers locally; Rating hover updates on entering an icon instead of every mouse move. Public component parameters are unchanged.
- **TreeView search indexes parents and visible nodes.** Matching siblings share ancestor lookups, rendering no longer repeats descendant searches, and cached lazy children remain searchable after parent renders.

---

## 2026-09-16

### Added

- **Tables in `BbRichTextEditor`** — The `Full` toolbar gains a table button. Outside a table it opens a size picker (up to 6 × 6); with the caret inside a table the same button offers insert row above/below, insert column left/right, delete row, delete column and delete table. The same actions are on the component reference: `InsertTableAsync(rows, columns)`, `InsertRowAboveAsync`, `InsertRowBelowAsync`, `InsertColumnLeftAsync`, `InsertColumnRightAsync`, `DeleteRowAsync`, `DeleteColumnAsync` and `DeleteTableAsync`. This is Quill 2's own built-in table module, so there is no new script to load; the HTML output is a plain `<table>`, cell borders follow `--border`, and the module's Tab, Enter and Backspace behaviour inside cells applies. Cell merging and column resizing are not part of Quill's module and are not offered. New `RichTextEditor.Table*`, `InsertRow*`, `InsertColumn*` and `Delete*` localizer keys carry the labels.

- **Undo/redo, checklist, inline code, alignment, text colour, highlight and images in `BbRichTextEditor`.** `Standard` gains undo/redo buttons (Quill's history module, `userOnly` so a programmatic `Value` update is never undoable; the buttons grey out when there is nothing to do, and `TextChangeEventArgs` reports `CanUndo`/`CanRedo`) and a checklist toggle. `Full` also gains inline code, an alignment menu, text colour and highlight palettes, and an image button. Alignment uses Quill's style attributor so the output carries `text-align` inline rather than `ql-align-*` classes that mean nothing outside Quill's stylesheet; colour and highlight are inline styles too. Checklist state round-trips: Quill writes `<li data-list="checked">` but only reads `data-checked` on the list back in, so the interop adds a clipboard matcher for the item and the sanitizer keeps `data-list`. Images go through the new `ImageUploader` parameter — every picked, dropped or pasted file is streamed to it and it returns the URL to embed, or `null` to reject; `MaxImageSize` (10 MB) caps what is sent. Without a handler, images embed as data URLs, as Quill does on its own, and the sanitizer now lets `data:image/*` through on `<img src>` only. `UndoAsync`, `RedoAsync` and `InsertImageAsync(url)` join the public methods; `EditorImageUpload` is the new public type.

### Changed

- **`table`, `code`, `align`, `color`, `background` and `image` are now registered formats in `BbRichTextEditor`.** Pasted or bound HTML that carries them keeps them, where it used to flatten to plain paragraphs and text. `HtmlSanitizer`'s defaults already allow the table elements and the inline styles involved.

- **Quill is pinned to 2.0.3 in the demo and setup notes** (`quill@2.0.3` instead of the floating `quill@2` tag), and the interop no longer carries Quill 1 fallbacks for `getSemanticHTML`. The editor has required Quill 2 since it was rewritten for it; the fallbacks only hid a wrong script version behind subtly different HTML.

- **BREAKING — every Tailwind utility in `blazorblueprint.css` is now prefixed `bb:`** — [#501](https://github.com/blazorblueprintui/ui/issues/501), fixing [#496](https://github.com/blazorblueprintui/ui/issues/496). The prebuilt stylesheet wrote its utilities into Tailwind's `utilities` cascade layer, the same layer a consumer's own build writes into. Layer names are global to the document, so two builds emitting the same class name were ordered by which `<link>` came second, not by Tailwind's sort order. A consumer's `sm:grid-cols-2 md:grid-cols-4` collapsed when the library loaded after their stylesheet; the library's own `hidden sm:flex` collapsed when it loaded before. No load order fixed both, and the demo had been shipping in the broken arrangement.

  The library's utilities now emit as `.bb\:flex`, `.bb\:sm\:hidden` and so on, into a `bb-utilities` layer of their own, so the two builds can never produce the same selector. `ClassNames.cn` strips the prefix for the merge and puts it back on the survivors, so a consumer `Class="p-6"` still replaces the component's `bb:p-4` exactly as before; the merge no longer depends on load order either. Around 2,000 class strings across Components and Primitives were rewritten mechanically against the set of tokens the previous build emitted, and the rewrite was verified by diffing the emitted CSS: every utility gained the prefix and nothing else changed.

  **What consumers do.** With your own Tailwind build: nothing in markup; drop any `@source` pointing at the library, which now finds only prefixed tokens and emits nothing. Without one: `class="flex gap-4"` in your own pages no longer matches anything in the library's file — it never officially did — so add a Tailwind build or write `class="bb:flex bb:gap-4"`. The safelisted `shimmer` and `scroll-fade-x` utilities are now `bb:shimmer` and `bb:scroll-fade-x`. Full detail in `V4-MIGRATION-GUIDE.md`.

  **Guarded.** New convention tests read the built stylesheet and fail if any utility in `bb-utilities` is unprefixed or anything is written into the shared `utilities` layer, and read the sources and fail on an unprefixed token in a `class` attribute or a `cn(…)` literal — under a prefixed build that token would not collide, it would silently emit nothing. The demo no longer `@source`s the library and is a real consumer, which is how #496 gets caught next time.

  Migration guide: [V4-MIGRATION-GUIDE.md §3](V4-MIGRATION-GUIDE.md#3-every-utility-in-blazorblueprintcss-is-prefixed-bb). Every v4 breaking change is listed there.

### Fixed

- **Navigating away from an open overlay no longer logs `overlay: close callback failed`.** Clicking a link while a select, popover or menu was open closed the overlay and unloaded the page in the same gesture. The close asked the browser for a `JsOnClosed` callback once the exit animation finished; the navigation disposed the component before the animation ended, and because the portal already counted itself closed, disposal skipped its own close call and released the .NET reference the callback was about to use. Nothing broke — the callback only unregisters content that disposal had already unregistered — but every such navigation put a `System.ArgumentException: There is no tracked object` in the console. The portal now remembers that a callback is outstanding and sends one more close on disposal, which cancels the pending one on the browser side before the reference goes away. Introduced with the one-round-trip close in 4.0.0-beta.1.

---

## 2026-09-15

### Added

- **`JsModules.TryGetLoaded`** and **`PrimitiveModules.TryGetLoaded`** — get an already-imported module without awaiting. For callers that must issue interop from a synchronous pass, where awaiting the import would put the call a round trip behind the render it needs to travel with. Returning `false` is "not yet", not an error: the caller falls back to the awaited path, which pays one round trip and warms the cache for every call after it.

- **`BbFloatingPortal.SideElementId`** — names the element that carries the resolved `data-side`, written by JS as soon as the overlay is positioned and kept current when a scroll flips it.

- **`BbFloatingPortal.Keyboard`** (`FloatingKeyboardOptions`, `FloatingKeyboardKind`) — declares listbox or menu key handling to be wired inside the open call and released inside the close.

- **`BbFloatingPortal.ScrollToCurrentIn`** and **`ScrollToCurrentSelector`**, surfaced on both layers of `BbPopoverContent` as **`ScrollToSelected`** and **`ScrollToSelectedSelector`** — scroll the chosen item into view each time the overlay opens, before it is revealed.

### Changed

- **Moving the pointer over a command or combobox list no longer talks to the server per pixel.** Every `BbCommandItem` bound `@onmouseenter` and `@onmousemove`, so on Blazor Server every pixel of pointer travel was a circuit message and every item crossed re-rendered the whole list. The `mousemove` existed only to tell a real hover from the list scrolling under a stationary pointer during keyboard navigation. The browser now answers that itself: one delegated listener per list (`elementUtils.observeHover`) and one call to .NET per item the pointer genuinely moves onto. Measured across five combobox items at one pixel a step: **157 pointer steps → 11 messages**, where it was one per step. `BbCommandItem` also gains a `ShouldRender`, so a focus move re-renders the two items it touches rather than all of them.

- **Scrolling an infinite-scroll list no longer costs a round trip per scroll event.** `BbCommandList`, `BbSelectContent`, `BbMultiSelect` and `BbDataView` bound `@onscroll` and then awaited `isNearBottom` in JS — around sixty circuit messages a second while the wheel turned, each waiting a further round trip for the answer. `elementUtils.observeNearBottom` watches the element in the browser and calls .NET exactly once when the scroll position enters the near-bottom zone, re-arming when it leaves or when the content grows.

- **Focus happens inside the open and close calls, not a round trip after.** `BbCombobox` and `BbMultiSelect` focused their search box from the popover's ready callback — a round trip after the content rendered, then a 50ms sleep, then another round trip for `FocusAsync`. The new `BbPopoverContent.AutoFocusId` (and `BbFloatingPortal.AutoFocusId`) focuses the element one frame after the reveal, inside the call that positions the overlay. `BbCommandInput` gains an `Id` so an owner can name it. On the way out, Select, Popover and DropdownMenu awaited `FocusManager.RestoreFocus` after their close render on every Escape and every selection; `RestoreFocusToId` and `RestoreFocusOnClose` ride along with `overlay.close` and the browser puts focus back on the trigger itself. `BbNavigationMenuTrigger`'s ArrowDown no longer sleeps 50ms before focusing the first item.

- **`BbPopoverContent` only asks for the portal's ready callback when a consumer set `OnContentReady`.** Nothing in the library listens to `Context.OnContentReady`, so the callback — ack-gated, and a re-render of its receiver — was a round trip spent notifying no one.

- **An overlay opens in one circuit round trip, and closes in one.** Measured on a real deployment at a ~90ms round trip, opening a `BbSelect` on 3.14.1 cost **11** sequential round trips — 1.6 seconds, and 5.5 seconds on a 500ms circuit. 4.0.0-beta.1 cut that to **5**. It is now **1**, and the arrow keys and hover cost **none at all**.

  Server time per event was 4–48ms throughout. None of this was ever the server being slow; it was round-trip count multiplied by latency, and the count was the only variable worth attacking.

  **What was actually costing the round trips.** On Blazor Server, `OnAfterRenderAsync` runs only once the browser has acknowledged the render batch — so anything done there starts a round trip behind the render, and anything awaited there starts another behind that. Opening an overlay was five of those, chained: render the trigger's open state, wait for the ack, register the portal content and wait for *its* ack, await `overlay.open`, re-render for the resolved placement, await `select.openListbox`.

  **What replaced it.** `BbFloatingPortal` now does both halves of an open from `OnParametersSet` — synchronously, inside the render cycle the click started. Registering the portal marks the host dirty in time to join the same render batch, and the interop call is dispatched with `InvokeVoidAsync` and never awaited, so it rides out in the same flush as that batch. The server sends both and waits for neither.

  The price is that the interop message reaches the browser *before* the render batch carrying the content, because the server sent it first — so C# can no longer hand over an `ElementReference` for an element that does not exist yet. The content is named instead, by a `data-bb-portal` attribute, and `overlay.js` waits for it with a `MutationObserver`. That wait is client-side, costs nothing, and is over within a frame.

  Client-to-server round trips at a 20ms emulated round trip, `/components/select`:

  | interaction | 3.14.1 | 4.0.0-beta.1 | now |
  |---|---|---|---|
  | open | 11 | 5 | **1** |
  | arrow key | 1 | 1 | **0** |
  | hover an option | 1 | 1 | **0** |
  | close | 16 | 3 | **1** |

- **JavaScript owns the overlay's position, its side, and a listbox's highlight.** These were all C#-rendered, and each one was a render batch — a round trip — to record a measurement the browser had already made.

  `BbFloatingPortal` renders a single parked style that never changes, so Blazor emits no diff for it and never fights the values JS writes. `data-side` is written by JS through the new `SideElementId` parameter. `data-focused` and `aria-activedescendant` are written by `select.js`, which now also owns hover: a `@onmouseenter` on each option used to call back into C# to set the focused index, re-rendering every item, so the pointer crossing a ten-item list cost ten round trips.

  Having two writers was not merely redundant, it was wrong. Blazor diffs an attribute against what it last *rendered*, not against the DOM, so C# rendering "no `data-focused`" over an item JS had highlighted produced no diff and left the highlight in place — moving the highlight with the keyboard and then the mouse lit up two items at once.

- **Keyboard wiring happens inside the call that opens the overlay.** The new `FloatingKeyboardOptions` covers both a listbox and a menu; `BbFloatingPortal` attaches the handlers on the way open and releases them on the way closed, in the same calls that position and hide the element. `BbSelectContent` and `BbDropdownMenuContent` declare what they need rather than wiring it from a ready callback, which used to leave the overlay on screen and deaf to the arrow keys for a further round trip.

  A listbox is focused strictly *after* the reveal. `focus()` on a `visibility: hidden` element is a no-op that throws nothing, so focusing any earlier leaves the listbox unfocused, every arrow key going to the server as a trigger keydown, and the highlight never moving.

- **The command search box shows focus as a band, not a box inside a box.** `BbCommandInput` drew a focus ring around the `<input>`, which sat inside a bordered row, which sat inside a bordered popover — three nested outlines with gaps between them. It was not an occasional look either: a combobox focuses its search field every time it opens, so the ring was on screen the whole time the dropdown was, marking the only element that could possibly have focus.

  The ring moves to the row, on `focus-within`, and inset so it stays inside the popover's border rather than bleeding over it. The row is rounded at the top to match: an inset ring is an inset box-shadow, and an inset shadow follows its own element's radius rather than an ancestor's, so a square-cornered row drew square corners straight across the popover's rounded ones. The bottom border goes transparent while it shows, so the divider between the search box and the list is the ring itself rather than a 2px ring stacked on a 1px line. The focus indicator is no weaker — it is larger — so the accessibility fix it came from still holds. `BbCommand` used on its own gets the same treatment.

- **`BbDropdownMenuContent` no longer calls `matchTriggerWidth`.** `MatchAnchorWidth` already asks Floating UI's size middleware for the same width on every position pass, and `autoUpdate` re-runs that on resize. The separate call was a second writer of one style, bought with an awaited interop call that also allocated a JS object reference to dispose later.

- **`BbTooltipContent` and `BbHoverCardContent` no longer ask for the portal's ready callback.** Both handlers were empty, and on Server the callback is ack-gated, so asking for it cost a round trip to do nothing.

### Fixed

- **No `async void` handler can take the circuit down.** Eight fire-and-forget handlers — close timers, debounce, state-change and location-change subscribers — caught one or two exceptions and let the rest escape. Nothing awaits an `async void` method, so an escaping exception has no caller to reach and Blazor Server treats it as fatal. The sidebar's scroll-to-top was one of these. Every one now catches everything; each does best-effort work and none of it is worth a dead circuit.

- **A stale cached JavaScript module fails loudly, and a new release is a new URL.** A consumer behind a CDN with a long browser-cache TTL deployed a new build and got a four-hour-old `sidebar.js` under the new bundle; `sidebar.initialize` was not a function and every circuit died with nothing to say why. The C# import of each bundle now carries the library version as a query (`PrimitiveModules.ModuleUrl`, the new `ComponentModules.CoreUrl`, built by `JsModules.Versioned`), so a cached entry file is never a valid answer for a new release. And each bundle asserts one export it depends on from every module it imports, at load, throwing an error that names the stale file and says what to do — the import rejects, consumers catch it and degrade, and the console says which file is old.

- **Navigating between pages no longer kills the circuit.** `BbSidebarInset` scrolls the main area to the top on every navigation, and it called `scrollToTop` — the name the function had before the five common modules were bundled into `bb-components-core.js`. The bundle re-exports each module under its file name in camelCase, so the bare identifier resolved to nothing and every client-side navigation threw `Could not find 'scrollToTop'`. The handler is `async void`, so the exception had nowhere to go and took the connection down with it; a reload fixed it until the next link click.

  The call is now `sidebarInset.scrollToTop`. `JSException` joins the exceptions the handler swallows, because scrolling a new page to the top is a courtesy and no failure of it is worth a dead circuit. Present in 4.0.0-beta.1.

- **A closing overlay no longer blinks back into view before it disappears.** The dropdown faded out, snapped back to full opacity for a fifth of a second, and only then vanished.

  The close waits for the exit animation before writing the hidden style, and it was waiting on the wrong animation. `getAnimations({ subtree: true })` returns everything running inside the overlay, including a loading spinner — `animate-spin`, `animate-pulse` and `animate-bounce` are all infinite, and an infinite animation never finishes. So the wait fell through to its one-second backstop while the exit animation completed in 150ms, and a CSS animation reverts to its un-animated style the moment it ends: the fade handed the element back at full opacity and left it there. An infinite-scroll combobox showing its spinner reproduced it every time.

  Infinite animations are now excluded from the wait. The hidden style lands on the same frame the fade ends.

- **`BbCombobox` reopens scrolled to the chosen item.** Pick a country a long way down the list, close the combobox, open it again, and it came back at the top of the list with the selection out of sight. `BbSelect` has always scrolled to its selection; the combobox never had the behaviour at all.

  It could not simply copy the select, because the two read `aria-selected` differently: on a command item it means "keyboard-focused", not "this is the chosen value". The chosen item is therefore marked with `data-bb-current` — in both modes, by `BbCombobox` for `Options` and by `BbComboboxItem` for compositional children — and that marker is named through the new `BbPopoverContent.ScrollToSelected` and `ScrollToSelectedSelector`.

  The scroll runs inside the interop call that positions the popover, before it is revealed — so it costs no round trip, and the list is already in the right place the first frame it is on screen rather than jumping once the user can see it.

- **`BbCombobox` no longer discards a paged list when it closes.** Closing it told the consumer the search had been cleared even when nothing had been typed, which a paged list correctly reads as "reload your first page". Scroll in seven pages, pick an item from the last of them, and closing threw all seven away: reopening showed page one, and the chosen item was no longer in the list at all. The notification now fires only when there is a search to clear.

- **A closing overlay's exit animation is no longer cut short by its own unmount.** Content that is unmounted on close (`ForceMount="false"`) has to survive long enough to animate, so the unmount can no longer share the close's render. JS reports back once the animation has finished and the element is hidden, and the unmount happens then — one round trip later, behind an overlay the user already cannot see. Content that stays mounted needs no callback at all.

### Known

- **Popover and dropdown menu still open in two round trips**, not one. The second is a portal-host flush: the content's registration and its root's unconditional re-render both reach the host in the same render batch, and the host — unable to tell a same-batch refresh from a genuine mid-cycle update (#418) — defers a flush that lands one round trip after the overlay is already on screen. Removing the content's own open-side `StateHasChanged` did not clear it. The fix needs the host to know where a render batch ends, which Blazor does not expose; parked with that analysis.

---

## 2026-09-14

### Added

- **`BbCopyText` can take an asynchronous value** — [#466](https://github.com/blazorblueprintui/ui/issues/466), the deferred half of [#453](https://github.com/blazorblueprintui/ui/issues/453). `ValueFuncAsync` is for text that has to be fetched or computed. `Value` still wins when non-empty, then `ValueFunc`, then this.

  **Getting this to work in Safari took three attempts, and the first two are worth recording because they look correct.**

  A clipboard write needs transient user activation. The obvious fix — resolve the text, then write — spends that activation on the await and the write is refused, while the component cheerfully showed its copied state and the clipboard stayed empty. The documented answer is to hand the *promise* to `ClipboardItem` so the browser holds the activation across it. That fixed Chrome. **Safari still refused it.** Adding a resolve-then-write fallback for Safari also refused.

  What both attempts missed is that Safari objects to *when* the write is made, not what is in it. A Blazor click travels C# → SignalR → JS, so by the time the write happens the gesture window has closed. A literal `Value` copies fine there only because that hop is fast enough to slip through; anything slower does not.

  So JavaScript now owns the copy gesture. A listener on the element calls `clipboard.write()` immediately, inside the real gesture, and calls back into .NET for the text from *inside* the `ClipboardItem` — so the callback can take as long as it likes. The Blazor click and keydown handlers stand down while JS is in charge, and take over again if the module fails to load or during prerendering, so the component still copies either way.

- **`BbCopyText` reports a failed copy** — `OnCopyFailed` carries a `CopyTextFailure` of `Refused` (the browser rejected the write) or `NoValue` (nothing to copy). Failure used to be entirely invisible, which is exactly what let the bug above go unnoticed for so long.

### Changed

- **Theme and sidebar start up in one call each.** `ThemeService.InitializeAsync` made two to four separate calls — read localStorage, maybe clear a stale entry, maybe ask the OS for its dark-mode preference, apply the result — and `BbSidebarProvider` made two. Every one was a circuit round trip, on every page load, before the page could settle into the right state. None of the decisions between them need the server: they are reads of a cookie, localStorage and a media query.

  `theme.initialize` and `sidebar.initialize` do the lot and return what they applied. The valid colour names travel with the theme config, so a corrupted or outdated entry in localStorage falls back to the configured default in the browser exactly as `ParseEnum` would in C#, rather than being applied and corrected a round trip later.

  The `PersistToLocalStorage` guard from [#481](https://github.com/blazorblueprintui/ui/issues/481) moved with it. Its unit tests now assert the configuration C# hands over — which is what C# still owns — and the storage behaviour itself is verified by driving the demo.

- **The five modules that load on nearly every page ship as one file.** `bb-components-core.js` re-exports `theme`, `sidebar`, `sidebar-inset`, `text-input` and `composition-guard`, addressed as `textInput.initialize` in the same style as the primitives bundle.

  Only those five. Measured cold across eight demo pages, `theme.js`, `sidebar.js` and `sidebar-inset.js` load on **every** one, and `text-input.js` with `composition-guard.js` on every page carrying a form control — three to five round trips before anyone clicks. The other twenty-five stay lazy on purpose: bundling all of them would be 56 KB gzipped, so an app showing one `BbInput` would download the dashboard grid, the dock, the markdown editor and the ECharts adapter to get it. These five are 8 KB and a page has already paid for them.

  Distinct Components-layer imports per page load drop from three-to-six to one-to-three. Combined with the per-circuit cache, client-to-server messages during load on `/components/input` go **92 → 54**.

- **A data grid attaches its row key and click handlers once, not once per row.** Every `BbDataGridRow` registered its own listeners in its `OnAfterRenderAsync`, and disposed them one by one on teardown — one interop call, and so one circuit round trip, per row in each direction. The cost scaled with row count, which is why a large grid felt slow and a demo page never did.

  The listeners now live on the grid container and find the row from the event target. Rows opt in by rendering `data-bb-row-keys` and `data-bb-row-click`, which reproduces the previous per-row gating exactly — a grouping row, which wanted neither, still gets neither — without anyone calling into JavaScript. `BbDataGridRow` no longer implements `IAsyncDisposable`; it has nothing left to release.

  Client-to-server messages during page load at a 20ms round trip:

  | page | rows | before | after |
  |---|---|---|---|
  | `/components/datagrid` | 465 | 240 | **111** |
  | `/recipes/filterable-datagrid` | 21 | 54 | **42** |
  | `/components/button` | 0 | 36 | 36 |

  `BbTableRow` gets the same treatment: `BbTable` now holds a reference to its `<table>` and delegates for every row in it, and `BbTableRow` no longer implements `IAsyncDisposable`.

- **A component's JavaScript module is imported once per circuit, not once per component.** Every component cached its module reference in an *instance* field, so thirteen `BbInput`s on a page issued thirteen `import` calls for the same already-loaded file — and on Blazor Server each one is a network round trip. The cost scaled with how many controls a page had, which is why it showed up on dense admin forms and not in a demo.

  `JsModules.GetAsync(jsRuntime, path)` caches per `IJSRuntime` — per circuit on Server, per application on WebAssembly — and hands the same reference to every caller. All 38 import sites across the two libraries now go through it. The reference is non-owning, so a component tearing itself down cannot take the module away from the ones still using it.

  Measured in Chromium against the demo Server host at a 20ms round trip, client-to-server messages during page load:

  | page | text inputs | before | after all of this |
  |---|---|---|---|
  | `/components/input` | 13 | 92 | **48** |
  | `/components/form-field-input` | 9 | 65 | **37** |
  | `/components/button` | 0 | 40 | **31** |
  | `/components/separator` | 0 | 39 | **32** |

  Roughly four extra messages per input becomes two. What is left is each control's own `initialize` call, which is genuinely per-instance — it registers listeners on that element.

- **A select prepares its listbox in one call.** Scrolling the selected option into view and attaching the keyboard handler were two separately awaited calls, so two more circuit round trips on every open, while the user waited for the list to become usable. `select.openListbox` does both.

  The scroll still happens first, and now strictly first — it is the first thing in that JavaScript task, so it lands ahead of the `requestAnimationFrame` that reveals the portal. A listbox has to appear already scrolled to the selection rather than scroll afterwards, which is what the ordering was always protecting.

  Client-to-server messages for a select open, at a 20ms round trip: **21 before any of this work, 11 now** on a reopen.

- **Opening an overlay costs one interop call, not five.** Every `InvokeAsync` from C# on Blazor Server is a message the server posts to the browser and then awaits, so it costs a network round trip — paid on every open, forever, not just the first.

  Opening a `BbSelect` spent them like this: import `positioning.js`, import Floating UI from inside the first `computePosition`, compute the position, re-render for the resolved placement, apply the position and reveal the element, start the scroll/resize watcher, then import `click-outside.js`. Two of those landed *before* the element was visible, and the placement re-render sat between computing the position and showing it.

  Four changes. The 17 primitive modules now ship as one bundle, `js/primitives/bb-primitives.js`, re-exported under a namespace each, so C# addresses them as `clickOutside.onClickOutsideByIds`. Floating UI became a **static** top-level import in `positioning.js` — it was an `await import(...)` buried inside the first `computePosition`, a second wait nothing on the C# side could see. `PrimitiveModules` caches one module reference per circuit and the portal host acquires it while the page renders, so the first open costs the same as a reopen. And `BbFloatingPortal` now positions, reveals and starts auto-update in a single `overlay.open` call, with the placement re-render moved to *after* the element is on screen; closing is a single `overlay.close` in place of disposing the watcher and then hiding.

  Measured in Chromium against the demo Server host, warm cache, fresh document per sample, 20ms emulated round trip, opening the first `BbSelect` on `/components/select`. Median of 6, in ms from pointerdown:

  | | before | after |
  |---|---|---|
  | **first open** — portal inserted | 53 | 53 |
  | **first open** — visible | **147** | **82** |
  | **reopen** — portal inserted | 55 | 53 |
  | **reopen** — visible | **115** | **82** |
  | inserted → visible, reopen | 61 | **33** |
  | module fetches, first open | 3 | **0** |

  First open and reopen are now the same cost, and inserted → visible is one round trip plus the frame the reveal is deferred to. At the 150–300ms round trip a user on mobile or behind a corporate proxy sees, the removed hops were the difference between an overlay that opens and one that hangs.

  The dismissal listeners moved into that same call. `BbFloatingPortal` gains a `Dismiss` parameter and an `OnDismiss` callback; Popover and Select declare which gestures they want instead of registering their own listeners after the overlay appears. That was not only two more round trips — it was a window, two round trips wide, in which the overlay was on screen and ignored a click outside it. On a 300ms link that window was over half a second.

  `BbDropdownMenuContent` moved over too, and that fixes two latent bugs rather than only saving a round trip. It used the element-based `onClickOutside`, which captured the content node once at registration — a Blazor re-render that replaced the node left `contains` testing a detached element, so every click read as outside. It also had no exemption for nested portals: a portal-based component placed inside a menu renders at body level, outside the menu's DOM subtree, so clicking a `BbSelect` inside a dropdown closed the dropdown underneath it. The id-based listener re-resolves both elements per event and tracks which portal an interaction started in. `onClickOutside` now has no callers in the library.

  Verified in a browser for all three: a click outside closes, a click *inside* does not, choosing an item closes, the trigger toggles without instantly reopening, Escape closes, and arrow-key navigation still works.

- **Breaking — `JsOnClickOutside` and `JsOnEscapeKey` are gone from `BbPopoverContent`, `BbSelectContent` and `BbDropdownMenuContent`.** Both were `[JSInvokable]` and `[EditorBrowsable(Never)]` — callable only from the library's own JavaScript. Dismissal now arrives through `BbFloatingPortal.OnDismiss`.

- **Escape dismisses the topmost overlay, not every open one.** A popover opened inside a dialog used to close the dialog on the first press — sometimes both at once — because each overlay registered its own document-level `keydown` listener and none of them knew about the others.

  `escape-keydown.js` already kept a stack behind a single listener so that dialogs, sheets and drawers took turns. Everything that watches Escape at the document now joins that stack: a floating overlay registers through `overlay.open`, and the topmost entry is the only one that hears the key. Overlays whose content holds focus — Select, Dropdown Menu, Context Menu, Menubar — keep handling Escape on their own container and now stop it propagating, so they take precedence over whatever is underneath without needing a place on the stack.

  Escape now peels one layer per press: popover, then dialog. A convention test fails the build if another module starts watching Escape at the document.

- **Removed — `onClickOutside` and `onEscapeKey` in `click-outside.js`.** Both are superseded and both caused a bug fixed in this release: the first went stale when Blazor replaced the element and had no exemption for nested portals, the second was the second document listener that broke Escape ordering. Neither has a caller left. Use `onClickOutsideByIds` and `escapeKeydown.initialize`.

- **`BbFloatingPortal` no longer gives up on the portal host after 500ms.** `MountPortalAsync` raced the host's render signal against a `Task.Delay(500)`. The signal is never lost — it arrives exactly one network round trip after the portal registers, because the host only reaches `OnAfterRenderAsync` once the browser has acknowledged the render batch. Measured, the wait tracks round-trip time 1:1: 104ms at a 100ms round trip, 305ms at 300ms, 488ms at 480ms, and at 600ms every single open times out. That is what produced the stray `PortalRenderTimeout` warnings — not a lost signal, a fixed budget for a variable cost.

  The one case the deadline genuinely guarded is a missing host, and `PortalService.HasHost` answers that synchronously, before the wait. The wait is now unbounded and cancelled when the portal closes or the component is disposed, and `PortalRenderTimeout` is gone.

- **The `execCommand` clipboard fallback no longer runs for every failure** — it ran whenever `navigator.clipboard.writeText` threw, which meant an expired user activation quietly fell through to a path that cannot rescue one either, and success was reported regardless. It now runs only for the insecure-context case it was written for, where the Clipboard API is absent altogether.

  Verified in **Chrome** and **Safari**: a `ValueFuncAsync` taking a deliberate 1.5 seconds copies successfully and `OnCopied` reports the value. The demo is slow on purpose — an immediately-resolved task passes everywhere and proves nothing. The plain literal-value copy was re-checked in both as well, since the click path changed for every usage, not just the async one.

## 2026-09-13

### Changed

- **BREAKING — `BbTooltipTrigger.AsChild` now defaults to `false`** — [#428](https://github.com/blazorblueprintui/ui/issues/428), the deferred half of [#425](https://github.com/blazorblueprintui/ui/issues/425). It defaulted to `true`, where the trigger renders no element and no handlers and only cascades a `TriggerContext` for the child to consume. `BbButton` consumes it; `LucideIcon` and plain markup do not. So the most natural thing a consumer writes — a bare icon in a trigger — silently did nothing, and the usage that worked required knowing about an opt-out. That is the wrong way round for a component library, and it was reported from the field.

  v3 moved trigger `AsChild` defaults to `true` across the family. For tooltip specifically that was the wrong call and this reverses it. The other triggers are deliberately **unchanged**: popover, dialog, sheet, dropdown menu, hover card and collapsible all render a `<button>` in their non-`AsChild` branch and open on **click**, which any focusable child already delivers by bubbling. Tooltip opens on **hover and focus**, which do not bubble usefully, so a trigger rendering nothing genuinely has nothing listening. The asymmetry is in the interaction, not the API.

  **What to change.** Add `AsChild="true"` wherever the child consumes the context itself, such as a `BbButton`. A bare icon, plain text or arbitrary markup needs no change and now works.

  **What changes in the DOM.** With `AsChild="false"` the trigger wraps its content in two nested `<span>` elements: a styled wrapper with `display: contents`, which generates no layout box, and inside it the primitive trigger — an ordinary inline span carrying the id, `tabindex` and the hover/focus handlers. In flow layout the inner span is usually invisible; inside a flex or grid container it becomes the item, so set `Class` on the trigger to give that wrapper the layout you need. Anything walking the DOM is affected either way: `:first-child` selectors, `querySelector` paths and test hooks that assume the child is a direct descendant.

  Only the styled wrapper changed; `Primitives.Tooltip.BbTooltipTrigger` already defaulted to `false`, so this removes a divergence between the layers rather than introducing one.

  Worth knowing: **the API surface snapshot cannot catch this.** It records `AsChild : Boolean`, not its default, so the test suite stays green across a change that alters every consumer's rendering. Verified in the running demo instead — a bare icon and plain text both open a tooltip with no opt-in, and a `BbButton` under `AsChild="true"` still does.

  Migration guide: [V4-MIGRATION-GUIDE.md §2](V4-MIGRATION-GUIDE.md#2-bbtooltiptriggeraschild-now-defaults-to-false). Every v4 breaking change is listed there.

### Added

- **Charts report clicks** — [#480](https://github.com/blazorblueprintui/ui/issues/480), requested by [@netclectic](https://github.com/netclectic) for drilling down into the underlying data. Every chart type gains `OnDataPointClick` and `OnChartClick` through `BbChartBase`, so bar, line, area, pie, scatter, candlestick and the rest all get them at once.

  `OnDataPointClick` carries a `ChartClickEventArgs` with `SeriesName`, `SeriesIndex`, `DataIndex`, `Name`, `ComponentType` and the value. **`DataIndex` is the field a drill-down keys on** — it maps straight back to the position in the collection you bound.

  The value is split rather than surfaced raw. ECharts reports it as whatever the series put there: a number for a bar or line, an array for scatter or candlestick, sometimes an object. `Value` carries the scalar case and `Values` the array case, so the two common shapes arrive typed instead of as a `JsonElement` the consumer has to unpick; when neither applies both are null and `Name` with `DataIndex` still identify the point.

  `OnChartClick` fires when the click landed away from any data point, which is what a "clear the selection" handler wants. The two never both fire for one click.

  **Detecting a blank click is the part worth recording.** The obvious approach — asking `chart.containPixel('grid', point)` whether the click was inside the plot — is wrong, and was written and then measured in the browser before being replaced: `containPixel` is true anywhere inside the grid, *including the gaps between bars*, so it suppressed nearly every blank click. What ships checks zrender's `event.target`, which is set only when a click lands on a rendered shape.

  No interop is set up unless one of the two callbacks has a handler, so a chart with neither costs nothing extra and has no `DotNetObjectReference` to dispose.

  Verified in the running demo: clicking a bar reports `Desktop · 2024-04-05 · 373 (index 4)`, and a click on empty space above the bars clears it.

- **`BbFileUpload` accepts pasted files** — [#485](https://github.com/blazorblueprintui/ui/issues/485), requested by [@HugoVG](https://github.com/HugoVG), whose point was that not everyone wants to drag onto a dropzone. Copy a file in your file manager, or take a screenshot to the clipboard, focus the upload and press Ctrl+V.

  `AllowPaste` is on by default and can be turned off where the page handles paste itself.

  **The listener is on `document`, not on the dropzone**, and that is not laziness. A `paste` event fires at the focused element only when that element is editable; a file input is not, so a listener on the zone would never see one. Scoping is done instead by checking that focus is inside the zone — which means a paste aimed at something else on the page is left alone, and two uploads on one page cannot both claim the same paste. Pasted text is ignored, because `clipboardData.files` is empty for it.

  Files are handed over exactly the way a drop already hands them over: assigned to the hidden `<input type="file">` and followed by a `change` event. So validation, the size and count limits, `OnValidationError` and the rest all run through the single existing path rather than a second copy that could drift from it. A paste into a single-file upload takes the first file only, matching what the input would accept.

  Verified in the running demo both ways: with focus inside the upload a pasted file reaches the input **and** appears in the rendered file list, which is what proves the whole pipeline ran; with focus elsewhere on the page the same paste is ignored.

- **A way to apply the saved theme before the first paint** — [#477](https://github.com/blazorblueprintui/ui/issues/477), reported by [@andrewbabbittdev](https://github.com/andrewbabbittdev). The theme lives in `localStorage`, so a prerendered or statically rendered page cannot know it: the server renders the default and the saved theme is applied once Blazor has started. A user who chose dark mode got a flash of light first, on every load. There was no built-in answer, and there is no C#-only one — the preference is not available to the server at render time.

  `js/theme-init.js` reads the saved theme and writes it to `<html>` before anything paints. Add it to `<head>`, after your stylesheets:

  ```html
  <script src="_content/BlazorBlueprint.Components/js/theme-init.js"></script>
  ```

  **It has to be a classic, blocking script.** `type="module"` is deferred until after the document is parsed — which is after the paint it exists to prevent — so shipping this as part of the existing theme module was never an option. It is a separate file rather than inline so that a strict Content-Security-Policy needs no `'unsafe-inline'`.

  `data-default-dark="true"` or `"false"` sets what to use when nothing is saved; the fallback otherwise is `prefers-color-scheme`, matching the theme service. `data-storage="false"` skips `localStorage` entirely, and should be paired with `PersistToLocalStorage = false` — without it a theme saved before persistence was turned off would still be applied on load, which is the same trap [#481](https://github.com/blazorblueprintui/ui/issues/481) fixed on the C# side.

  It deliberately duplicates the handful of DOM writes in `theme.js` rather than importing them, because importing reintroduces the defer. The cost is that the attribute names now live in two files; a comment in each says so.

  Added to all three demo hosts, `README.md` and `THEMING.md`. Verified in the running app: with a dark theme saved, `<html>` carries `dark`, `data-base-color`, `data-primary-color` and `--radius` on arrival, and the script sits in `<head>` ahead of both `<body>` and `blazor.web.js` in the served document.

---

### Fixed

- **The last components showing the browser's own focus outline** — final tranche of [#459](https://github.com/blazorblueprintui/ui/issues/459) on `develop`. `BbCarouselNext`, `BbCarouselPrevious`, `BbRating`, `BbMarker`, `BbSidebarRail` and `BbFileUpload`.

  All six take the ring **without an offset**, each for its own reason. The carousel arrows are 32px circles sitting over slide images, so whatever is 4px outside them is the photograph rather than the page background. `BbRating`'s radiogroup is the tab stop and its stars sit at `gap-1`, so an offset ring reaches past the outer stars. `BbMarker` repeats down a list where an offset ring lands on the rows either side. `BbSidebarRail` is the clearest case: it is 16px wide and its visible part is a 2px `::after` line, so an offset ring would be wider than the control it marks.

  `BbFileUpload` was a different defect. Its focus target is the `<input type="file">` laid over the dropzone at `opacity-0`, so focusing it changed nothing a user could see. The ring now goes on the dropzone via `focus-within`, which is the box they are actually looking at.

- **`BbInputGroupAddon` no longer has a click handler that does nothing** — found while finishing [#459](https://github.com/blazorblueprintui/ui/issues/459). The addon rendered `@onclick="HandleClick"`, and the handler was a stub: a comment reading *"In a real implementation, we'd use ElementReference and JSInterop"* followed by `await Task.CompletedTask`. Its documentation claimed it focused the sibling input like a native label. It never did.

  Removed. The addon is a presentational wrapper for an icon or a suffix such as `@company.com`, which is exactly how the demos use it, and a `<div>` that captures clicks and discards them is worse than one that does not. This is also why it needs no focus ring: it is not, and should not be, a tab stop. If click-to-focus is wanted later, `<label for>` is the right tool and a label is still not a tab stop.

  **[#459](https://github.com/blazorblueprintui/ui/issues/459) is now complete on `develop`.** Of the 27 components it listed, 21 carry a themed ring. The remaining six are deliberate: `BbInputGroupAddon`, `BbDataTableToolbar` and `BbDashboardGrid` are containers whose focusable children carry their own indicators; `BbTablePagination` exists only in `BlazorBlueprint.Primitives`, which is headless by design and must not be themed; and `BbDrawerTrigger` and `BbDrawerClose` gained theirs on the `v4` branch, where [#507](https://github.com/blazorblueprintui/ui/issues/507) made them focusable in the first place.

- **Four more components showed the browser's own focus outline** — third tranche of [#459](https://github.com/blazorblueprintui/ui/issues/459). `BbDateTimePicker`, `BbFormWizard`, `BbThemeSwitcher` and `BbColorPicker`.

  The ring is split by how much room the control has, not applied uniformly. `BbDateTimePicker`'s field trigger is a standalone control and takes the offset ring; its hour and minute scroll buttons stack directly on each other, so they take the ring without an offset — otherwise each ring overlaps its neighbour. The same reasoning covers `BbThemeSwitcher`'s three option buttons inside a tight panel grid, and `BbColorPicker`'s 24px preset swatches in a wrapped `gap-1` flex, where an offset ring would sit on top of the next swatch. `BbFormWizard`'s step buttons have real gaps between them and take the offset ring with `rounded-md`, so it follows the marker rather than boxing the label.

  Verified in the running demo: on a real Tab onto the date-time trigger the computed `box-shadow` is the themed ring and `outline-style` is `none`.

  **[#459](https://github.com/blazorblueprintui/ui/issues/459) stays open**, at 15 of 27. Two findings from this pass are worth recording rather than quietly skipping:

  - `BbTablePagination` exists **only** in `BlazorBlueprint.Primitives` and describes itself as a headless structure. Primitives set no classes by design, so a ring there would contradict the layer split rather than fix anything. It needs either a styled Components wrapper or a decision that consumers style it themselves.
  - `BbInputGroupAddon` is a `<div @onclick>` with no `tabindex`, so there is nothing to draw a ring on — the same shape as [#507](https://github.com/blazorblueprintui/ui/issues/507). Whether it should be focusable at all is a separate question from this issue; the controls placed inside it carry their own indicators today.

---

## 2026-09-12

### Changed

- **BREAKING — `BbDrawerTrigger` and `BbDrawerClose` now render a real `<button>`** — [#507](https://github.com/blazorblueprintui/ui/issues/507), found while working [#459](https://github.com/blazorblueprintui/ui/issues/459). Both were a bare `<div @onclick>` with no `tabindex`, no `role` and no keyboard handler. They worked when the child happened to be focusable — which is what the demos did, wrapping a `BbButton`, so the common path was fine and this went unreported. Pass anything that is not itself focusable, which the API placed no constraint on, and the trigger was unreachable by keyboard and not exposed as a control at all: a WCAG 2.1.1 failure in a shape the component invited, failing silently and passing any mouse test.

  Drawer was the only one like this. `BbDialogTrigger`, `BbSheetTrigger`, `BbPopoverTrigger` and `BbDialogClose` all render a `<button>` in their default branch and cascade a `TriggerContext` under `AsChild`; `BbDialogClose` even carries its own `@onkeydown`. Drawer simply never followed the pattern it was surrounded by.

  **What breaks.** If you wrap a control — `<BbDrawerTrigger><BbButton>…</BbButton></BbDrawerTrigger>` — you now get a `<button>` inside a `<button>`, which is invalid HTML and which no browser renders reliably. Add `AsChild="true"` to those, exactly as you already would for a dialog or sheet trigger:

  ```razor
  <BbDrawerTrigger AsChild="true">
      <BbButton Variant="ButtonVariant.Outline">Open</BbButton>
  </BbDrawerTrigger>
  ```

  Plain content needs no change and now works by keyboard for the first time. The demos are updated, and there is a new section on the Drawer page showing both forms side by side.

  The alternative — keeping the `<div>` and adding `tabindex`, `role="button"` and a key handler — was considered and rejected. It breaks nobody, but around an already-focusable child it produces two tab stops and a button nested inside a `role="button"`, which trades one accessibility fault for a quieter one rather than fixing it.

  Both also gain the themed focus ring, which unblocks the last two components on [#459](https://github.com/blazorblueprintui/ui/issues/459) — there was previously nothing focusable to draw a ring on.

  Migration guide: [V4-MIGRATION-GUIDE.md §1](V4-MIGRATION-GUIDE.md#1-bbdrawertrigger-and-bbdrawerclose-render-a-real-button). Every v4 breaking change is listed there.

### Fixed

- **`BbCopyText`'s tooltip reappeared and stuck when you came back to the browser tab** — [#506](https://github.com/blazorblueprintui/ui/issues/506), reported by [@garrenf](https://github.com/garrenf) with a video. The last `BbCopyText` you clicked would show its tooltip again on returning to the tab, and nothing dismissed it: hovering the text and leaving again was the only way out.

  Returning to a background tab makes the browser restore focus to whatever held it. That fires `focus` on the `<span role="button" tabindex="0">`, which called `ShowTooltip()`. No `mouseleave` ever followed, because the pointer had never been there — so it stayed up.

  This is the same defect as [#504](https://github.com/blazorblueprintui/ui/issues/504) in a second place, and it is fixed with the same helper: the tooltip opens on focus only when a `Tab` keydown landed just before it. Deliberately not `:focus-visible` — Chrome reports that as true for a programmatic focus move, which is measured in the #504 entry.

  Reported as appearing "with the new update", and that reads correctly. The focus path was always wrong, but until 3.16.0 the tooltip was a transparent copy sitting in the layout; moving it through `BbFloatingPortal` means it is now mounted only when open, so the same mistaken open became a visible tooltip rather than an invisible one.

  Verified three ways in the running demo: hover still opens it, a real Tab still opens it, and a programmatic `.focus()` no longer does.

- **Five more components showed the browser's own focus outline, and the focus-indicator allowlist is now empty** — second tranche of [#459](https://github.com/blazorblueprintui/ui/issues/459), after [#508](https://github.com/blazorblueprintui/ui/pull/508). `BbBreadcrumbLink`, `BbAttachmentTrigger`, `BbCommandInput`, `BbCopyText` and `BbResponsiveNavItems`.

  Two of these were the more serious variety. `BbAttachmentTrigger` and `BbCommandInput` set `outline-none` and drew nothing in its place, so focus was **invisible** rather than merely off-theme — a WCAG 2.4.7 failure. Both were carried as named exemptions in `FocusIndicatorTests`; those entries are now deleted, and the allowlist holds nothing but genuine container exemptions.

  The ring is not uniform, because the shape of the control decides it. `BbAttachmentTrigger` is an `absolute inset-0` overlay across a whole attachment card, so an offset ring would have sat outside the card it belongs to — it takes `rounded-[inherit]` and no offset. `BbCommandInput` sits flush inside the command panel, where an offset ring clips against the panel border, so it takes no offset either. `BbBreadcrumbLink` and `BbCopyText` are inline and usually mid-sentence, so both take `rounded-sm` to keep the ring on the text rather than boxing the whole line.

  Verified in the running demo rather than by reading classes — a class in the markup proves nothing if Tailwind never emitted the rule. On a real Tab the computed `box-shadow` is the themed ring and `outline-style` is `none`.

  **[#459](https://github.com/blazorblueprintui/ui/issues/459) stays open**, at 10 of 27. Of the rest, eight need a visual judgement the issue already flags — `BbSidebarRail` is a thin drag strip where a 2px ring is most of the control, `BbCarouselNext`/`Previous` sit over slide images so contrast depends on the photo, and `BbMarker`/`BbRating` are small repeated elements where an offset ring collides with neighbours. Two, `BbDrawerTrigger` and `BbDrawerClose`, are blocked on [#507](https://github.com/blazorblueprintui/ui/issues/507): they render a bare `<div>` with `@onclick` and no `tabindex`, so there is nothing focusable to draw a ring on.

---

## 2026-09-09

### Fixed

- **`BbAlertDialogTrigger` showed the browser's own focus outline instead of the theme's ring** — the last of [#459](https://github.com/blazorblueprintui/ui/issues/459)'s "Overlay triggers" group; [#508](https://github.com/blazorblueprintui/ui/pull/508) fixed `BbCollapsibleTrigger`, `BbAccordionTrigger`, `BbDialogTrigger`, `BbSheetTrigger` and `BbPopoverTrigger` in the same group but missed this one. Same defect as the rest: no focus style at all, neither `outline-none` nor a replacement, so the ring on the input above a confirm dialog's trigger button changed style as you tabbed past it.

  Now carries `focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2`, the same standalone-control treatment and the same placement #508 used: the **Components** layer passes it as `class` into the primitive it wraps, which applies it to the `<button>` the primitive renders when `AsChild` is false. An `AsChild` trigger is unaffected, since the child supplies its own focus styling in that mode.

  Added a source-text regression test (`AlertDialogTriggerFocusRingTests`) alongside the existing `FocusIndicatorTests` convention guard — that guard only fires once a component removes the outline, so it does not catch a component that never sets any focus style, which was the actual defect here and throughout #459.

  **#459 stays open.** This closes the "Overlay triggers" group entirely; the mechanical remainder, the components needing a visual judgement call, and the two blocked on [#507](https://github.com/blazorblueprintui/ui/issues/507) are unchanged.

---

## 2026-09-04

### Added

- **Dialogs, sheets and drawers can choose what gets focus when they open** — [#504](https://github.com/blazorblueprintui/ui/issues/504), reported externally against 3.15.0 and confirmed by decompiling the shipped package. The focus trap ended with an unconditional `focusableElements[0].focus()` and took no argument, so any dialog whose first tabbable descendant does something *on focus* — opening a dropdown, running a search — fired that side effect the moment the dialog opened. The only workaround available to a consumer was injecting a dummy `tabindex="0"` element, which adds a phantom tab stop.

  `InitialFocus` on `BbDialogContent`, `BbSheetContent` and `BbDrawerContent` takes `FocusTrapInitialFocus.FirstFocusable` (the default, unchanged), `Container` to focus the panel itself as Radix does, or `None` to move nothing. `InitialFocusElement` names an element outright. The resolution order is explicit element, then `[data-autofocus]`, then the mode, then the first tabbable descendant.

  `[data-autofocus]` was chosen rather than a new convention because the library **already** honours it — `portal.js` focuses it on a `blazorblueprint:visible` event, and `BbDropdownMenuContent` relies on that. The two mechanisms could previously both fire inside a dialog and race, with the winner decided by event ordering; they now agree on the same target.

  `IFocusManager.TrapFocus` gained an overload rather than extra parameters, with a default interface implementation delegating to the original. Widening the existing signature would have broken anyone implementing the interface, which is not something a bug fix should cost. A custom `IFocusManager` keeps working unchanged, and opts into the new behaviour by overriding the overload.

### Fixed

- **Five overlay and disclosure triggers showed the browser's own focus outline instead of the theme's ring** — first tranche of [#459](https://github.com/blazorblueprintui/ui/issues/459). `BbCollapsibleTrigger`, `BbAccordionTrigger`, `BbDialogTrigger`, `BbSheetTrigger` and `BbPopoverTrigger` set no focus style at all, so Chrome painted its blue rectangle while the input above showed `ring-ring`. Focus stayed visible, so this passed WCAG 2.4.7 — it simply looked as though focus changed style as you tabbed down the page. The collapsible trigger is what the docs site's own "View Code" toggle uses, so the site showed it too.

  All five now carry `focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2`, the standalone-control treatment [#458](https://github.com/blazorblueprintui/ui/issues/458) settled on.

  The ring goes in the **Components** layer, not Primitives — the primitives are headless and set no classes, which is the whole point of the split. For Dialog, Sheet and Popover the styled wrapper passes it as `class` into the primitive, which splats it onto the `<button>` it owns. That branch only renders when `AsChild` is false, so an `AsChild` trigger keeps its child's own focus styling rather than gaining a second ring.

  Verified in the running demo rather than only by reading classes: on a real Tab the computed `box-shadow` is the themed ring and `outline-style` is `none`. A class in the markup proves nothing on its own if Tailwind never emitted the rule.

  **[#459](https://github.com/blazorblueprintui/ui/issues/459) stays open** — 27 components were affected and 5 are done. Twelve of the rest are the same mechanical treatment; eight need a visual judgement the issue already flags, such as `BbSidebarRail` being a thin drag strip where a 2px ring is most of the control. The last two, `BbDrawerTrigger` and `BbDrawerClose`, are blocked on [#507](https://github.com/blazorblueprintui/ui/issues/507): they render a bare `<div>` with `@onclick` and no `tabindex`, so there is nothing to draw a focus ring on until they become focusable.

- **`BbHoverCardTrigger` opened on any focus, including focus moved programmatically** — the other half of [#504](https://github.com/blazorblueprintui/ui/issues/504). Opening on focus is correct and required — WCAG 1.4.13 means a hover card must be keyboard reachable — but the handler could not tell a deliberate Tab from a focus trap or an explicit `.focus()`, so an unrelated dialog opening nearby popped the card open with no user intent behind it. Both the `AsChild` and `AsChild="false"` paths behaved this way.

  **The obvious fix does not work, and the measurement is the useful part of this entry.** Gating on `:focus-visible` was implemented and tested in the running demo: Chrome reports it as **true** for a programmatic `.focus()` on the trigger's `div[tabindex="0"]`, including directly after a real mouse click. The card still opened. `BbTableRow.razor:58` had already recorded the same limitation from the other direction.

  What ships instead keys off `Tab`: `element-utils.js` records the last `Tab` keydown at the document in the capture phase, and the trigger opens on focus only when a Tab landed within 500 ms — or when the focused element is a text field, where the intent is unambiguous. Tab is how a keyboard user reaches a trigger, and nothing moves focus programmatically *in response to* Tab, so it separates the two cases the selector cannot. Verified both ways in a real browser: a programmatic `.focus()` no longer opens the card, and a genuine Tab still does.

  The check returns true whenever it cannot run — during prerendering, or with the JS module unavailable — because a keyboard user silently losing the card is a worse outcome than the bug being fixed.

  `OpenDelay` still does **not** apply to the focus path, deliberately, and the report asking for it is the one place this diverges. The delay exists because a pointer sweeps across elements incidentally; Tab does not, so landing on a trigger is already deliberate. `OpenDelay` defaults to 700 ms, and making a keyboard user wait that long for what a mouse user gets by holding still is a straight accessibility regression.

---

## 2026-08-29

### Added

- **Every component accepts arbitrary HTML attributes** — [#486](https://github.com/blazorblueprintui/ui/issues/486), contributed by [@HugoVG](https://github.com/HugoVG) in [#490](https://github.com/blazorblueprintui/ui/pull/490). Passing an attribute a component did not declare used to throw at runtime — *"does not have a property matching the name 'data-testid'"* — which meant a test hook, an `aria-*` correction or a newer HTML attribute was simply unavailable unless the library had thought of it first. 216 components gained `AdditionalAttributes`; 291 already had it. Coverage is now essentially complete, and anything valid in HTML reaches the rendered element.

  The issue asked specifically for `data-testid`, and it would have been easy to add that one parameter. Capturing unmatched attributes instead costs the same and answers every future variation of the same request, which is why it is worth 299 files rather than one.

  Consumer `Class` values are unaffected — they still merge through `ClassNames.cn` as before. A `class` supplied through the attribute splat is a different route and **replaces** the component's own classes rather than merging with them; prefer `Class` unless you specifically want to take the styling over.

  **Not a breaking change**, despite the size. The API surface diff is 231 lines added and none removed or changed: nothing is renamed, retyped or dropped, and a component that previously threw on an unknown attribute now accepts it, which is strictly more permissive. It ships in a minor rather than waiting for a major.

  Two related requests are **not** closed by this. [#480](https://github.com/blazorblueprintui/ui/issues/480) (chart click events) needs real event plumbing, not attribute passthrough, and [#485](https://github.com/blazorblueprintui/ui/issues/485) (`OnPaste` on `BbFileUpload`) is now buildable by a consumer but is not shipped. API Reference entries for the new parameters are still outstanding and are tracked as a separate documentation sweep.

---

## 2026-08-27

### Added

- **DataGrid: a column can sort and filter on a value it does not display** — [#463](https://github.com/blazorblueprintui/ui/issues/463), split out of [#427](https://github.com/blazorblueprintui/ui/issues/427), which had asked for a built-in lookup column. A column whose `CellTemplate` resolves a key to a label still sorted and filtered on the raw property: the user saw `Active / Cancelled / Pending`, clicked the header, and the rows reordered by `StatusId`. That reads as a broken grid rather than as a template limitation, which is why it is worth fixing generally instead of adding a column type for the one shape it was reported in.

  `BbDataGridPropertyColumn.SortAndFilterBy` projects the value the column sorts, filters, searches, groups and exports on. Deliberately **one** parameter rather than separate `SortBy`/`FilterBy` — two selectors can disagree, and a grid that orders by one value while filtering on another is hard to explain and harder to debug. Splitting it later stays possible; merging two into one afterwards does not.

  It is an `Expression`, not a `Func`, so a server-side `ItemsProvider` over `IQueryable` can translate it into the query rather than being restricted to client-side data. That decision was left open in the plan and is settled here in favour of the expression: documenting the parameter as client-only would have made the most common server-backed grid the one case it does not serve. The cost is that the body must stay translatable by the provider, which the parameter documentation says plainly, along with the alternative — join the label into the query and point `Property` at it. A lambda declared to return `object` wraps a value type in a boxing `Convert` node, and that node is stripped before `OrderBy`, because EF Core cannot emit `ORDER BY` for `object` and in-memory sorting would otherwise compare boxed references rather than values.

  Filtering needed a second route rather than a parameter. The existing path resolves a property **by name** through reflection, which a projection has no equivalent for — there is no property called "the status name". `FilterCondition` gains `MatchesValue`, which evaluates a condition against a value already read from the item, and `ToExpressionForSelector`, its `IQueryable` counterpart, which inlines the selector into the predicate so a provider still translates it. The condition-building helpers underneath now take any `Expression` rather than only a `MemberExpression`; they never used anything a `MemberExpression` alone provides, so this is a widening rather than a rewrite. Both are public, because a filter over a computed value is not a DataGrid-specific need.

  `BbDataGridTemplateColumn` is untouched: it already carries its own `SortBy` and `FilterBy`, and its existing behaviour is unchanged.

- **DataGrid: file-explorer row selection** — Requested in [#456](https://github.com/blazorblueprintui/ui/issues/456) by [@SimonLiebers-Dev](https://github.com/SimonLiebers-Dev). Row click toggled one row and ignored every convention a user brings from their file manager, their mail client and their spreadsheet.

  `SelectionBehavior="DataGridSelectionBehavior.Replace"` gives those conventions: a plain click selects only the clicked row, Shift+Click selects the range from the anchor row, and Ctrl+Click — Cmd+Click on macOS, where Ctrl+Click opens the context menu instead — adds or removes one row without disturbing the rest. Clicking the row that was already the only selection clears it. `Toggle` remains the default and is bit-for-bit the previous behaviour, so no existing grid changes.

  Agreed on the issue as an enum rather than a pluggable strategy, and shipped that way. A public extension point in the middle of selection, hit-testing and keyboard navigation would have constrained the nested-grouping work landing alongside it, and it is close to permanent once anyone implements one.

  The part worth stating is the **anchor**. A range extends from the last anchor, not from the last selected row, and the two differ the moment a Ctrl+Click happens: select row 1, Ctrl+Click row 3, Shift+Click row 5, and the correct result is rows 3–5 rather than 1–5. Getting that wrong is what makes range selection feel subtly wrong rather than plainly broken, so the anchor is an explicit field on `SelectionState` rather than something inferred, moved by a plain click and by a Ctrl+Click, left alone by a Shift+Click so repeated Shift+Clicks grow and shrink the same range instead of walking it along. An anchor that has gone — a page change, a filter — falls back to selecting the clicked row alone rather than selecting nothing or throwing.

  Two things keep toggle semantics under either behaviour: the checkboxes in a `BbDataGridSelectColumn`, which would be unusable if ticking one cleared the rest, and the Space and Enter keys on a focused row, which act as that row's checkbox.

- **DataGrid: export the visible rows to CSV** — [#498](https://github.com/blazorblueprintui/ui/issues/498), raised from the DataGrid plan. `ShowExport` renders an Export button in the toolbar; `ExportToCsvAsync()` downloads from a button of your own, and `BuildCsv()` returns the text without downloading, for a server-side store, a mail attachment, or an assertion in a test.

  It exports what the user is looking at: the rows that survive the current search, filters and sort, **across every page**, in the visible columns, in their current order, using each column's display value — so a `Format` is applied and a `SortAndFilterBy` label wins over the key behind it. That is the whole reason `#463` went first. Select, expand and edit columns are dropped; they are controls, not data. `ExportScope` narrows it to the page on screen for anyone who wants that, and `ExportDelimiter` covers the locales whose spreadsheet expects a semicolon, which is the usual reason a CSV opens with every row crammed into one column. The file is written with a byte-order mark, which is what makes Excel read it as UTF-8 rather than as the local codepage.

  **CSV injection is handled, and it is a security measure rather than a formatting one.** A cell beginning `=`, `+`, `-`, `@`, a tab or a carriage return is executed as a formula when the file is opened in Excel or Sheets, so anyone who can get text into a row can get code run on the machine of whoever exports and opens it. Those cells are prefixed with an apostrophe. A value that parses as a number is left alone, so a negative amount still exports as a number rather than as text — the naive rule would have quarantined every negative currency column in the library. There is a test per trigger character, deliberately, because this is exactly the kind of code that reads as cosmetic to whoever refactors it next.

  The issue asked for the server-side case to be decided rather than defaulted. A grid backed by an `ItemsProvider` only ever holds the page it fetched, so it exports that page and logs a warning naming `ExportScope`. Quietly fetching everything behind the user's back to make the export look complete is worse than a short file that says why it is short. Excel and PDF stay out of scope: both need a dependency and neither has been asked for.

- **DataGrid: nested multi-level grouping** — [#412](https://github.com/blazorblueprintui/ui/issues/412). Grouping now nests to any depth. This is a re-architecture of group state rather than an increment, and every obstacle the issue listed was real.

  `DataGridGroupState` holds an ordered list of levels instead of a single `GroupDefinition`, with the single-level members kept as shims so existing grids and snapshots keep working. Grouping is recursive, and each group carries every row beneath it rather than only its own level, so **aggregates roll up** — a department header sums all its rows, not just the ones not in a sub-group.

  Collapsed state is keyed by a new `GroupPath` with value equality, not by a raw key. A raw key is ambiguous the moment grouping nests: a group keyed `Active` exists under every department, and a flat key set collapses all of them together. Whether an ancestor is collapsed is computed by walking **up** at render rather than by materialising descendants — the number of ancestors is the nesting depth and small, the number of descendants is unbounded. A group inside a collapsed parent is hidden but not itself collapsed, which is what lets a subtree remember its own expansion while the parent is shut.

  Pagination was the hard part, as expected. It counts data rows, not headers. When a page boundary lands part-way through a subtree, every open ancestor of the first row on a page is re-emitted at the top of that page, so a row is never shown without the headers that say what it belongs to. Verified against a three-page grouping in the running app rather than only in unit tests, because this is where the subtle faults were always going to be.

  Past two levels a per-column menu stops being a usable way to see or change the grouping, so a breadcrumb above the grid lists the active levels in order with a control on each to drop it or move it outward (`ShowGroupingBreadcrumb`, on by default, off for a page that fixes the grouping itself). The column menu offers "Then group by" once something is already grouped, and stays a single "Group by" before that so a first-time user is not asked to choose between two actions that do the same thing. `AddGroupByColumnAsync`, `RemoveGroupByColumnAsync`, `MoveGroupByColumnAsync` and `SetGroupingAsync` cover it from code.

  The server contract stays **flat** — one row per innermost group carrying its full `KeyPath` — which is what `GROUP BY a, b` already returns, so a provider projects straight from a query instead of reshaping the result into a tree. The grid rebuilds the header tree from those paths. `DataGridRequest` carries every level in `GroupDefinitions` alongside the existing single `GroupDefinition`. Snapshots write both the new list and the old single field, so state saved here still restores in a build that only knows one level, and state saved by that build still restores here.

  The known `Virtualize` + `ItemsProvider` gap folded into this issue is **not** fixed. Grouping client-side needs every row, which is the thing virtualization exists to avoid, so [#411](https://github.com/blazorblueprintui/ui/issues/411)'s behaviour stands: the action is suppressed and the reason is logged. A `GroupedItemsProvider` remains the answer there, and it now understands nested levels. Changing the grouping also does not reset the page, matching the existing single-level behaviour.

- **DataGrid: inline row editing with validation** — [#497](https://github.com/blazorblueprintui/ui/issues/497).

  `EditMode="DataGridEditMode.Row"` puts a whole row into edit at once: every column with an `EditTemplate` becomes an input and the changes commit or discard together. `BbDataGridEditColumn` renders Edit on a row at rest and Save and Cancel on the row being edited; `EditOnRowClick` and `StartEditAsync` are the alternatives. A column without an edit template keeps showing its normal cell, which is what an id or a computed total should do.

  The template binds straight to the item, so an ordinary `@bind-Value` is all it takes and nothing needs copying by hand. `DataGridRowSnapshot` records the row's public writable properties when editing starts and restores them **in place** on cancel — onto the same instance, so anything else holding that row sees the values revert too. Validation runs through the row's own `EditContext`, cascaded rather than wrapped in an `EditForm`, because a `<form>` element is not valid inside a table row and the validator only needs the context; `DataAnnotations` on the model apply unchanged and a row that fails stays open. `OnRowCommit` can refuse a save and keep the row open with the user's typing intact, which is what a server rejection or a conflict needs. Committing re-runs the sort, filter and grouping pass, so a row edited out of its current position moves where it now belongs.

  Scoped to `Row` mode, as the plan allowed. `Cell` mode is where most of the complexity is — cell-to-cell Tab, hit-testing against the row context menu, an editor scrolled out of a virtualized viewport — and shipping an enum value that does nothing is worse than not shipping it. Row editing applies to flat and grouped rows; hierarchy rows render through their own fragment and are documented as unsupported rather than half-wired. This likely also retires [#464](https://github.com/blazorblueprintui/ui/issues/464), whose reporter wants a JS-free `BbNumericInput` because they are hand-building an editable grid out of 200 numeric inputs — worth revisiting with them before building both.

### Fixed

- **A row's keyboard interceptor silently blocked every Blazor keyboard handler inside that row** — Found while wiring up row editing, and the reason Enter and Escape did nothing there. `table-row-nav.js` calls `stopPropagation()` in the bubble phase for any keydown originating from an interactive child, so that the row's own Space and Enter shortcuts do not fire while someone is typing in a cell. That is the right intent, but Blazor listens for events at the **document**, not at the element, so stopping propagation at the `<tr>` prevents Blazor from dispatching *any* `@onkeydown` in the entire row — not merely the row's own. A handler on the cell, on a wrapper div, or on the input itself would all have been equally dead, which is what made this read as a binding mistake rather than as interception.

  A row being edited now lets Enter and Escape through, and the row's own handler gives those two keys to the editor instead of to its selection and expansion shortcuts. Every other key, and every row not being edited, behaves exactly as before. Worth recording because the failure is invisible: nothing errors, nothing logs, the handler simply never runs.

- **Committing a row edit with Enter dropped whatever had just been typed into the focused field** — Also found while wiring up row editing. `BbInput` defaults to `UpdateTiming.OnChange`, which writes its value back on blur or on Enter — and the browser fires that `change` event *after* the keydown handlers have run. Committing straight from the keydown handler therefore read the model before the field the user was still in had handed anything over, so the last thing they typed was silently discarded, and pressing Escape immediately afterwards would have looked identical. The row now blurs the focused field before committing, which forces the pending change through. Enter is reliable regardless of an edit template's update timing rather than only when the consumer remembered to set `Immediate`; Shift+Enter is still left alone so a multi-line editor works.

---

## 2026-08-26

### Fixed

- **The missing-PortalHost warning told people to add a `BbPortalHost` they already had** — Reported in [#479](https://github.com/blazorblueprintui/ui/issues/479) by [@manuel-rw](https://github.com/manuel-rw), migrating from `InteractiveServer` to `InteractiveWebAssembly`. Reproduced exactly: with interactivity applied per page rather than globally, `MainLayout` renders statically, so the `BbPortalHost` inside it never runs in the runtime the components live in. Two `PortalService` instances exist, in two scopes, and the one the components resolve has no host. The warning is correct that no host is reachable and wrong about what to do — `Add <BbPortalHost /> to your MainLayout.razor` is unhelpful advice for someone looking at a layout that already contains one. It now says a host is not registered *in this render context*, distinguishes the genuinely-missing case from the wrong-context case, and names the fixes: global `@rendermode` on `<Routes />`, or the chrome as interactive islands. It also states the WebAssembly-specific constraint, which is what makes the migration in the report break — the host must live in an assembly the client project loads, and a layout in the server project cannot run in the browser however it is marked.

  The second half was volume. Every `BbFloatingPortal` logged its own timeout while waiting for a host that was never coming, so a page of tooltips produced 24 near-identical warnings and buried the one message explaining them. That timeout is now only reported when a host *is* registered, which is the case where it means something — a slow or blocked render rather than a missing host — and its wording says so. On the reproduction, 24 warnings became one.

  The Render Modes guide gains a matching entry for the Server-to-WebAssembly case. The warning deliberately links nowhere: the guide exists in this repository and is reachable when the demo runs locally, but no equivalent page is published on the documentation site under any URL — checked against its full sidebar — so `https://blazorblueprintui.com/guides/render-modes` returns 404 and a link would only send someone from one dead end to another. The advice is spelled out in the message instead. The same dead URL in `README.md` is left alone; it is what [#477](https://github.com/blazorblueprintui/ui/issues/477) reports, and it wants fixing on the site rather than by pointing somewhere else.

- **Overlay exit animations never ran** — Found while confirming a suspected `BbHoverCard` bug that turned out not to be one. `data-[state=closed]:animate-out`, `fade-out-0`, `zoom-out-95` and the sheet's four `slide-out-to-*` classes are declared across the styled layer and had never once been seen, for two independent reasons.

  `BbHoverCardContent` and `BbTooltipContent` hardcoded `data-state="open"` in their markup, so the attribute their own exit classes select on could not change. It is now bound to the context's open state, like `BbPopoverContent` and `BbDropdownMenuContent` already were.

  The second reason applied even where the attribute was correct. `BbFloatingPortal` renders the closed state before `OnAfterRenderAsync` runs, and the rendered style hides the element outright — so by the time the hide executed there was nothing left on screen for an animation to act on. The portal now recognises the window between the open state going false and the exit animation finishing, and keeps the element positioned and visible across it; `hidePosition` waits for the animation to end before writing the hidden style. Pointer events are still killed immediately, so an overlay on its way out cannot swallow a click, and a reopen during the animation is detected and cancels the pending hide rather than blanking content the user just asked for. A one-second cap means an animation that never ends cannot strand an overlay on screen.

  `BbDialogContent` and `BbSheetContent` are deliberately untouched: both wrap their entire markup in `@if (Context.IsOpen)`, so the element is removed on close and `data-state="closed"` is unreachable — the hardcoded `"open"` is accurate there. `BbPopover`, `BbDropdownMenu` and `BbSelect` default to `ForceMount="false"` and unmount their content for the same reason. Animating those out needs the content held in the DOM until the animation completes, which is a change to every overlay's mount lifecycle and a public default, so it is not folded in here. `BbHoverCard` and `BbTooltip` keep their content mounted and are fixed by this change today — verified by watching an `exit` animation start and finish, which had not previously happened at all.

- **DataGrid: a column filter dismissed by clicking outside could never be reopened** — Reported in [#437](https://github.com/blazorblueprintui/ui/issues/437) by [@djb-fnz](https://github.com/djb-fnz). Deterministic once you know the trigger: open any column's filter popover, click anywhere outside it, and that filter button is dead for the rest of the session, rendering `aria-expanded="true"` with `pointer-events: none` over content that is no longer in the DOM.

  Two faults compounding, and the reported "multiple filter dialogs" is the same state seen from a second column rather than a separate bug — stale triggers accumulate, each still claiming to be open.

  The first is in `BbDataGrid`. `SetFilterPopoverOpen` mutated `_filterPopoverOpen` without touching any of the version counters `ShouldRender` gates on, so the grid skipped the re-render that would have carried the new value down. `BbPopover` therefore never received fresh parameters after the popover opened, and `_state.ControlledValue` — refreshed only in `OnParametersSet` — stayed at its initial `false`.

  The second is in `BbPopover`, and is the one that made it permanent. `HandleContextStateChanged` compared the context's new state against `_state.Value`, which in controlled mode *is* that stale `ControlledValue`. On the dismissal the comparison came out equal, so `OpenChanged` never fired and the grid's own flag stayed `true` — permanently disagreeing with the context. Worse, the single `if` also wrapped `StateHasChanged()`, so the popover's subtree never repainted and the trigger kept the markup it had while open. Any later grid re-render then pushed `Open=true` back through `OnParametersSet`, which called `_context.Open()` with no trigger element — leaving the popover open, unrenderable, and its trigger unclickable, which is the exact state observed on the issue.

  Both are fixed. The grid's two open-state setters (filter popover and header menu — `BbDropdownMenu` is controlled the same way) now bump `_stateVersion`. In the primitives, the notify guard compares against the state last actually reported to the consumer rather than a value the consumer has to re-render to refresh, and `StateHasChanged()` moved out of that guard entirely: whether the content is mounted, and the trigger's `aria-expanded` and pointer-events, all derive from context state, so the subtree must repaint whenever that state moves regardless of what the consumer thinks. Applied to all five overlay roots sharing the pattern — `BbPopover`, `BbDropdownMenu`, `BbHoverCard`, `BbDialog` and `BbSheet` — since any consumer overriding `ShouldRender` could reach it, and the failure is silent and unrecoverable.

  Worth recording for anyone reading the earlier investigation on the issue: the `TriggerElement` overwrite noted there is real and worth correcting on its own terms, but it was not the cause, which is why guarding it did not help. The trigger reference was never lost — the trigger simply never re-rendered.

- **BbScrollArea: the vertical scrollbar never appeared, even with `ScrollAreaType.Always`** — Reported in [#483](https://github.com/blazorblueprintui/ui/issues/483) by [@DCarlson12](https://github.com/DCarlson12). Neither scrollbar was taken out of flow. The root is `position: relative; overflow: hidden` and the viewport is sized `width: 100%; height: 100%`, so a scrollbar rendered as the viewport's sibling was laid out *after* it — past the bottom edge for the vertical bar, past the right edge for the horizontal one — and then clipped away by the root's `overflow: hidden`. Nothing was wrong with the JS: it sized and positioned the thumb correctly the whole time, against an element the browser was never going to paint. `Type` made no difference because the failure is in layout rather than visibility, which is why `Always` looked as broken as `Hover`. Both scrollbars are now pinned to their edge with `absolute` and given a `z-10` so content cannot paint over them. The horizontal case was reported as working, and was: its demo lets the root grow rather than constraining it, so there was nothing below the viewport to clip against — the same defect, hidden by the example. A demo for `ScrollAreaType.Always` has been added, since its absence is why this went unnoticed, and the API reference's `Type` default is corrected from `Auto` to `Hover`, which is what the component has always used.

- **Theme: `PersistToLocalStorage = false` still read the theme from `localStorage`** — Reported in [#481](https://github.com/blazorblueprintui/ui/issues/481) by [@garrenf](https://github.com/garrenf). `ThemeService.InitializeAsync` consulted the option before *writing* but not before *reading*, so it called `loadTheme` unconditionally and a stored theme overrode every `Default*` value configured in `Program.cs`. The trap is that persistence has to have been enabled at some point for the entry to exist — so the sequence that produces it is running once with the default `true`, then turning it off, at which point the configuration appears to be ignored entirely and the only escape is clearing site data by hand. The option now gates the read as well as the write, and initializing with persistence off removes any entry an earlier run left behind, so a consumer who already has one is fixed by upgrading rather than by asking their users to clear storage. With persistence enabled nothing changes. Regression tests cover both directions.

- **Calendar: the selected year was truncated in the year dropdown** — Reported in [#484](https://github.com/blazorblueprintui/ui/issues/484) by [@garrenf](https://github.com/garrenf), affecting `BbDatePicker` and `BbDateTimePicker`, which both compose `BbCalendar`. The dropdown takes its width from its trigger, and the trigger was `w-[80px]`. Inside that, each item spends 16px on horizontal padding and the list itself takes a scrollbar; the *selected* item additionally renders a 16px check icon, which pushed four digits past the remaining space and clipped `2026` to `20…`. Only the selected row was affected, which is what made it read as a rendering glitch rather than a sizing one — every other year in the list has no check icon and fit. The year select is now `w-[100px]`.

---

## 2026-08-13

### Added

- **Native `<dialog>` rendering strategy for `BbDialog`** — A new opt-in rendering path that drives the browser's built-in `<dialog>` element instead of the portal + Floating UI handshake. It is the first step of the phased plan in [#376](https://github.com/blazorblueprintui/ui/discussions/376), and it directly fixes [#479](https://github.com/blazorblueprintui/ui/issues/479): portaled overlays stop working when `BbPortalHost` and the interactive content that opens them live in different render-mode scopes (e.g. a static layout hosting an `InteractiveWebAssembly` island), because each scope gets its own scoped `PortalService`. A native `<dialog>` lives in the browser's top layer regardless of DOM position and supplies its own focus trap, Escape handling and `::backdrop`, so `BbDialogPortal` renders inline and no shared scoped service or portal host is needed at all — the dialog simply works across render-mode boundaries. It is additive and non-breaking: the default remains the existing JS path.
    - Choose per-component with `BbDialog RenderingStrategy="OverlayRenderingStrategy.Native"`, or opt the whole app in by passing a configure action to `AddBlazorBlueprintPrimitives(o => o.DefaultStrategy = OverlayRenderingStrategy.Native)`.
    - A new scoped `INativeOverlayService` resolves the effective strategy and drives the `<dialog>`; `native-dialog.js` detects `showModal()` support (cached) so an unsupported browser degrades safely rather than breaking.
    - When native is active, `BbDialogContent` skips the JS focus-trap / scroll-lock / escape-key modules and `BbDialogOverlay` renders nothing (the `::backdrop` is the scrim). `CloseOnEscape`, `CloseOnOverlayClick` and `OnEscapeKeyDown` are honoured through native `cancel`/`close`/backdrop events.
    - The styled components-layer `BbDialogContent` keeps the same fixed, centred presentation as the JS path (so the design is identical) while the native `<dialog>` additionally enters the top layer via `showModal()`; `dialog`/`::backdrop` CSS provides the scrim and sizing resets. A `dialog[data-state]` reset lives in the low-priority `components` layer so the component's own Tailwind utilities (padding, max-width, border, background, shadow) win over it. The reset pins `border-color` to `var(--border)` — without it the UA/`currentColor` fallback renders a far-too-bright border on dark backgrounds.
    - AlertDialog, Sheet and the positioned overlays (Popover, Tooltip, Select, etc.) still use the portal path and are the follow-on phases of #376.
    - `native-dialog.js` avoids top-level `let`/`const`/`class` bindings: Blazor WebAssembly's dynamic `import()` can re-evaluate an ES module in a shared scope, and top-level lexical bindings then collide with "Identifier has already been declared" (which surfaced in WASM as the dialog rendering but never entering the top layer). It uses `function` declarations and `globalThis`-cached state instead, which survive that re-evaluation.
    - The Dialog demo page gains two examples: the inline `RenderingStrategy="Native"` dialog, and a programmatic `DialogService.OpenAsync<T>()` example whose content component closes via the cascaded `IDialogReference.CloseAsync(...)` (noting that `BbDialogClose` does not close a programmatic dialog — there is no `DialogContext` in the `OpenAsync` path).

---

## 2026-08-07

### Added

- **`BbResizablePanelGroup.OnResizeEnd`** — Split out of [#473](https://github.com/blazorblueprintui/ui/issues/473) as [#475](https://github.com/blazorblueprintui/ui/issues/475). The sizes a user dragged to were unobservable from C#, so there was no way to persist a layout across sessions, react to a panel crossing a threshold, or even read the current split. Removing the per-frame round trip made this matter more rather than less: component state is now deliberately stale for the duration of a drag and committed once on release, so there is a defined sync point and still nothing watching it. The callback carries a `PanelResizeEventArgs` whose `Sizes` are percentages in declared order, already clamped to each panel's `MinSize`/`MaxSize` — the values the panels are actually rendered at, not the raw drag result. Named `OnResizeEnd` rather than `OnResize`, following `BbDashboardGrid.OnWidgetResizeEnd` for the same event shape, and because a name implying continuous firing would invite exactly the per-frame expectation that #473 exists to remove. It fires once per drag and only when something moved: pressing a handle and releasing it without moving is not a resize and raises nothing. The fallback interop path reports per frame as before but still raises the event exactly once, so consumers cannot tell the two paths apart. Implemented as a second `[JSInvokable]` — `CommitPanelSizes` — rather than a flag on `UpdatePanelSizes`, which keeps the existing signature untouched.

### Fixed

- **BbResizablePanelGroup: dragging a handle lagged further behind the cursor the longer the drag went on** — Reported in [#473](https://github.com/blazorblueprintui/ui/issues/473) by [@SimonLiebers-Dev](https://github.com/SimonLiebers-Dev), with the mechanism already correctly identified. `resizable.js` did the resize arithmetic in the browser but wrote nothing to the DOM: every `pointermove` called back into C# via `UpdatePanelSizes`, which set the sizes and re-rendered the group. Because the group's `ChildContent` belongs to the *consuming* page, that re-render re-set the parameters of every component inside every panel — and Blazor treats any non-primitive parameter as possibly-changed, so nothing was skipped unless the consumer had written `ShouldRender`. The handle was therefore always one full round trip plus one whole-subtree diff behind the pointer. On Blazor Server that is fatal rather than merely wasteful: interop is dispatched serially on the circuit's synchronisation context, so moves arriving faster than the server can service them **queue**, and the deficit compounds across the drag instead of settling at a fixed offset. The demo page hid it, because its panels hold a few words of static text and the per-frame diff is nearly free — the cost scales with panel content, which is why it looked fine to us and unusable to everyone with a real layout. The drag loop now owns the DOM: it writes `flex-basis` directly to the two adjacent panels and calls into C# exactly **once**, on pointerup. Measured on the demo page over a 40-move drag, that is 1 interop call where there were previously 40. Panels are addressed through new `data-bb-resizable-panel` / `data-bb-resizable-group` attributes, scoped by group id rather than by descendant position so that a nested group's panels are not picked up by its parent. Moves are coalesced with `requestAnimationFrame`, since `pointermove` fires well above the display refresh rate. Component state is now deliberately stale for the duration of the drag, which is safe for the same reason the `BbCopyText` tooltip bug was *not*: Blazor diffs against what it last rendered rather than against the DOM, so while the rendered size is unchanged an unrelated re-render leaves our `flex-basis` alone. Sizes are rounded to two decimals in JS so the value C# formats on commit is exactly the one already on screen and the panels do not snap by a sub-pixel when the drag ends. If the panel elements cannot be resolved the old per-frame path still runs, behind a console warning, so the component degrades rather than dying. Verified on both the Server and WebAssembly hosts, including nested groups, where dragging an inner handle leaves the outer panels untouched.
- **BbResizablePanelGroup: a fast drag stopped short of a panel's `MinSize`/`MaxSize` instead of pinning to it** — Found while fixing the above. The move handler tested the candidate sizes against the limits and discarded the *entire* move when either fell outside, so an overshooting frame left the handle wherever the last in-range frame had happened to land. With small pointer deltas this was invisible; with a quick drag the handle stuck visibly short of the boundary and refused to close the gap. The delta is now clamped to the range both adjacent panels can satisfy, so the drag pins exactly at the limit and releases again as soon as the pointer comes back within range.

---

## 2026-08-05

### Added

- **`BbXAxis.Scale`** — `BbYAxis` has carried `Scale` for some time; the X axis had no equivalent, which went unnoticed while no chart in the library used a numeric X axis. Plotting the first genuine one surfaced it immediately: a value axis includes zero by default, so heights of 160-190 occupied the last sixth of the plot and the correlation they were meant to show was squeezed into a corner. Set it to scale the axis to the data range instead. It is deliberately opt-in on both axes — suppressing zero exaggerates small differences, so it should be a decision rather than a default, and it is the wrong choice wherever the distance from zero is part of what the reader should take away.

- **`BbCopyText.ValueFunc`** — Requested in [#453](https://github.com/blazorblueprintui/ui/issues/453) by [@DCarlson12](https://github.com/DCarlson12): some text is only known at copy time, derived from state that moves or expensive enough that computing it for every render is wasted. `Value` had to be a string already in hand, so the only way to get a fresh one was to recompute it on every render and hold it in a field. `ValueFunc` is a `Func<string?>` evaluated when the user actually copies. Naming follows the convention the library already uses for this shape — `CellClassFunc`, `DayClassFunc`. `Value` still wins when set, and the precedence test is deliberately **emptiness rather than null**: `Value` is a `string`, and a bound-but-unset one reaches the empty string naturally, which under a literal first-non-null reading would win and silently copy nothing. `Value` also loses its `[EditorRequired]` attribute, since supplying only a func is now a complete configuration and the analyzer would otherwise nag everyone who does. The value is resolved once per click rather than per render, so an expensive func is not called speculatively and `OnCopied` cannot report a different string from the one placed on the clipboard. The asynchronous counterpart is deliberately **not** part of this: awaiting a consumer's task before writing spends the transient user activation clipboard writes require, and several browsers — Safari most strictly — then reject the write, which the existing fallback silently swallows. That needs a JS-layer change handing the promise to `ClipboardItem`, tracked in [#466](https://github.com/blazorblueprintui/ui/issues/466).

### Changed

- **`HtmlSanitizer` moved from the 9.1 prerelease line to stable 9.1.982** — The beta pin was deliberate but always temporary, and it is now unnecessary. The reason for being on 9.1 at all has not changed: the 9.0.x stable line hard-pins `AngleSharp` to exactly `[0.17.1]`, which carries [GHSA-pgww-w46g-26qg](https://github.com/advisories/GHSA-pgww-w46g-26qg), and because the pin is exact the transitive cannot be lifted from here without `NU1608` — a hard error under this repo's `TreatWarningsAsErrors`. What has changed is that 9.1 now has a stable release, so that fix no longer costs us a prerelease. `HtmlSanitizer` and `AngleSharp.Css` were both prerelease transitive dependencies of a package published to NuGet, which resolves fine for consumers but can trip supply-chain policies that ban prereleases outright. The resolved graph is now `HtmlSanitizer` 9.1.982, `AngleSharp` 1.7.0 and `AngleSharp.Css` 1.0.1 — no prerelease anywhere, and no vulnerable package. Sanitiser output was compared across the same 41 inputs used to verify the original move — XSS vectors, Quill rich-text markup, Markdig output, malformed and non-ASCII HTML — and is byte-identical between 9.1.949-beta and 9.1.982, with no executable vector surviving either. The comment above the `PackageReference` has been rewritten: it existed to stop someone reverting to 9.0.x by mistake, which is still worth preventing, but it no longer describes a beta pin that no longer exists.

### Fixed

- **BbPopover: Escape did nothing, and the trigger could not be clicked to recover** — Opening a popover and pressing Escape left it open. Worse than a no-op, because `BbPopoverTrigger` sets `pointer-events: none` on itself while open — a deliberate guard against double-toggling — so the trigger could not be clicked either. The only way out was to click somewhere else on the page, and for anyone working from the keyboard there was no way out at all. `CloseOnEscape` has always defaulted to `true` and the handler behind it was correct; it simply never ran. It is bound with `@onkeydown` on the content element, which only observes the key once focus is inside the popover — and opening one does not move focus. Focus stays on the trigger, which lives in an entirely different part of the DOM now that content renders through the portal, so the keydown bubbled nowhere near the handler. `BbPopoverContent` now watches for Escape at the document while open, using the `onEscapeKey` helper that has been sitting unused in `click-outside.js`, alongside the click-outside listener it already registers there and torn down with it. The element-level handler stays: the document listener fires on bubble, so when focus genuinely is inside the popover the original handler still runs first and the new one finds the popover already closed. `BbSelect` was never affected — it routes Escape through its keyboard-navigation module, which is document-level for the same reason.
- **BbCopyText: tooltips stayed on screen once shown, accumulating one per hover** — Hovering a copyable value left its tooltip behind permanently; hovering several left several, and because each sits at the coordinates it was given, a subsequent scroll scattered them across unrelated text. The cause sits at the boundary between Blazor's rendering and JS's. `BbFloatingPortal` shows floating content by calling into `positioning.js`, which writes `visibility`, `opacity` and `pointer-events` straight onto the element with `!important` — the style attribute is JS's from that moment on. Blazor, though, diffs against what it last *rendered*, not against what the DOM actually holds. Its markup for a closed portal is byte-identical to the markup it rendered before the portal opened, so on close it correctly concludes nothing changed and emits no style update at all. The element keeps the visible values JS left on it. Nothing was broken in the close path itself: `isHovered` reached `false`, the component re-rendered, `data-state` duly flipped to `"closed"`, the auto-update subscription was disposed, and a `MutationObserver` recorded no further writes. The style simply had no owner willing to reset it. Hiding is now explicit and symmetric with showing: a new `IPositioningService.HidePositionAsync` writes the off-screen hidden state back through the same JS path, mirroring `GetInitialStyle()`. Components whose markup changes elsewhere while open — `BbTooltip` among them — were never affected, because any other difference gives Blazor a reason to re-emit the attribute; that is why this looked component-specific rather than structural.
- **BbCurrencyInput multiplied its value by 100 every time the field was focused** — Reported in [#438](https://github.com/blazorblueprintui/ui/issues/438) against `CurrencyCode="EUR"`: focus the field, leave it, and `999,99` came back as `99.999,00`, compounding on every visit. The component was reading three different cultures for one value. `FormatCurrency` and `TryParseValue` used the **currency's** culture — `EUR` maps to `de-DE`, so comma decimal and dot group separator. `JsOnFocus` swapped the display to an **invariant** string for editing, producing `999.99` with a dot. `GetJsConfig` then handed the JS sanitiser the **ambient** culture's separator, which on Blazor Server is the *server's* rather than the user's — so on the docs site it was a dot for everyone regardless of their locale, and the sanitiser happily left the dot in place. On blur, `TryParseValue` read that `999.99` back through `de-DE`, stripped the dot as a *group* separator, and parsed `99999`. Nothing was wrong with any single step; they simply disagreed about what a dot meant. All three now resolve through the currency's culture, so the string written on focus is the string the parser expects on blur. The reporter's own diagnosis — a thousands separator being misread — turned out to be exactly right, just one layer further down than the parse routine they suspected. Note this was never locale-specific to the reporter: any currency whose culture disagrees with the server's on the decimal separator was affected, which on a `de-DE`-backed `EUR` field is every user of a default-configured Blazor Server app. Verified across USD, EUR, JPY (no decimal places) and a currency using the Arabic decimal separator `٫`, each stable across repeated focus/blur cycles.
- **BbNumericInput: the stepper buttons kept a fixed height when the field was resized** — Reported as part of [#328](https://github.com/blazorblueprintui/ui/issues/328) and split out as [#465](https://github.com/blazorblueprintui/ui/issues/465). `ButtonClass` was a **static** member, so it could not observe anything about the instance — including `Class`, which is the only way to size this component since it has no size parameter. Each button was `h-5`, and two of them summed to exactly the input's default `h-10`; the pieces lined up by coincidence rather than by construction, which is why the mismatch only appeared once a consumer changed the height. Passing `Class="h-8"` shrank the field to 32px through TailwindMerge while the stepper stayed at 40px, overhanging the field at both ends with its rounded corners no longer meeting the input's border. The buttons now take half the stepper column via `flex-1` instead of a fixed height, and the row is `items-stretch` rather than `items-center`, so the column sizes itself from the field rather than from a height of its own — whatever sets that height. `min-h-0` lets them shrink past the chevron's intrinsic height for genuinely small fields. `BbCurrencyInput` was checked for the same shape and is unaffected: it renders a currency symbol rather than stepper buttons.
- **Scatter, line and area series could not plot against a real X value** — Reported in [#439](https://github.com/blazorblueprintui/ui/issues/439), where every scatter example on the docs site appeared to compare a Y value against another Y value rather than X against Y. It did, and the cause was not the demo data. `BbScatter`, `BbLine` and `BbArea` emitted a flat list of Y values, which leaves ECharts to derive each point's X from its *index*. That is right for a category axis, and it is why the ordinary categorical chart has always looked correct. It is wrong for a value axis: an axis of `Type="AxisType.Value"` ignores the `data` it is given, so the X values passed to `BbXAxis` via `DataKey` were dropped and the points were plotted against ordinal position regardless. The two halves failed in a way that hid each other — the axis looked configured, the labels came from the right property, and the plot was a Y-over-position chart wearing X's labels. There was no arrangement of the existing parameters that produced a genuine X:Y plot, which also made the answer to the reporter's follow-up question "you can't", and made the example in `BbScatter`'s own XML documentation — which advertised exactly that arrangement — wrong. The three series now take **`XDataKey`**, naming the property that holds each point's X value, and emit explicit `[x, y]` pairs. Leave it unset and nothing changes: the flat list is still emitted, categorical charts are untouched, and the composite bar-plus-scatter overlay keeps working as before. Rows missing either coordinate become a null entry rather than a partial pair, which ECharts would otherwise render against a coerced zero; the returned list stays parallel to the source data rather than being compacted, because `SymbolSizeKey` zips against it by index and a compacted list would have silently misassigned every bubble size after the first gap.

---

## 2026-08-03

### Added

- **BbSidebarProvider: `Open`, `OpenChanged`, `OpenMobile` and `OpenMobileChanged`** — The sidebar was the one stateful component in the library offering the uncontrolled half of the open-state contract without the controlled half. Twelve components — `BbDialog`, `BbSheet`, `BbPopover`, `BbTooltip`, `BbDrawer`, `BbCollapsible`, `BbDropdownMenu`, `BbHoverCard`, `BbContextMenu`, `BbAlertDialog`, `BbCommandDialog` and `BbSelectValue` — expose `Open` alongside `OpenChanged`, and none expose one without the other, so anyone reaching for `@bind-Open` on a sidebar was applying a convention the rest of the library had taught them and finding only `DefaultOpen`. The sidebar even consumed the pattern internally, rendering its mobile drawer as a `BbSheet` with `Open`/`OpenChanged` bound. Driving it from outside meant taking the cascaded `SidebarContext` as a `[CascadingParameter]`, subscribing to `StateChanged` and calling `InvokeAsync(StateHasChanged)` by hand — workable, and still supported for read-only access, but a lot of ceremony next to a binding. The provider now takes **`Open`** (`bool?`) with **`OpenChanged`**, following the same nullable discriminator as its siblings: leave it null and nothing changes — the provider owns the state, seeded from `DefaultOpen` and persisted through `CookieKey` exactly as before — bind it and the consumer's value becomes the source of truth, with the trigger, the rail and the Ctrl/Cmd + B shortcut all raising the callback instead of changing state behind the binding. Because the sidebar carries **two** independent states, `Open` is the *desktop* one, matching what `DefaultOpen` has always meant and what the cookie has always stored; the mobile drawer gets its own **`OpenMobile`**/**`OpenMobileChanged`** pair, and either may be controlled without the other. Binding `Open` **turns cookie persistence off**, both the read on startup and the write on change: with the value owned outside the component the cookie would compete with the binding on reload rather than restore it, and a consumer who has taken ownership of the state is the one who should decide where it lives. The whole addition is opt-in and non-breaking — an existing `BbSidebarProvider` that sets neither parameter behaves identically. Prompted by [@muheebthewizard](https://github.com/muheebthewizard) going looking for parameters that should have been there. ([#442](https://github.com/blazorblueprintui/ui/issues/442))

### Fixed

- **BbColorPicker: the picker was unusable in locales that write decimals with a comma** — The component built its inline styles by interpolating raw `double` values straight into the style string, and Razor renders a bare `@someDouble` through the *current* culture. Under `fr-FR`, `de-DE`, `es-ES`, `pt-BR` and every other comma-decimal locale, the saturation/brightness gradient came out as `hsl(200,5, 100%, 50%)` and the thumb positions as `left: 33,333333333333336%` — the extra comma turns each into a syntax error, so the browser discarded the declaration outright. The result was a color area with no hue gradient and hue, saturation and alpha handles all pinned to the left edge: the picker rendered, took clicks, and simply never reflected the color. Nothing logged, because invalid CSS is dropped silently. All five style interpolations, plus the alpha term in `ToRgbString` and `ToHslString`, now format through `CultureInfo.InvariantCulture` so the separator is a dot regardless of the ambient culture. The parsing side was already invariant — `ParseHex` reads through `NumberStyles.HexNumber` with `InvariantCulture` — so only output was affected. Hue additionally formats as `"0.##"` rather than the default `"G"`, which switches to scientific notation below 1e-5 and would emit `hsl(9.9E-06, …)`, invalid for the same reason. Contributed by [@CholmesFr](https://github.com/CholmesFr). ([#436](https://github.com/blazorblueprintui/ui/pull/436))
- **Sidebar docs: the API reference was incomplete where it mattered most, and wrong in four places** — Someone reaching for `Open`/`OpenChanged` on `BbSidebar` found the parameters absent from the component and absent from the source, with nothing on the page explaining what to use instead. Open state is owned by `BbSidebarProvider` and reached through the cascaded `SidebarContext`, but the context was not documented at all — neither were `BbSidebar` itself nor `BbSidebarTrigger`, the component that answers the question. The reference now covers all three, including the context's full control surface (`IsOpen`, `Open`, `OpenMobile`, `IsMobile`, `Side`, `ToggleSidebar()`, `SetOpen(bool)`, `SetOpenMobile(bool)` and the `StateChanged` event), with a note on why `IsOpen` is the one to read: it resolves to the mobile drawer state below the mobile breakpoint and the desktop state above it, so code that reads `Open` directly is subtly wrong on a phone. A new "Controlling the Sidebar" section and code example show the three routes — `DefaultOpen` for the initial value, `BbSidebarTrigger` from markup, and the cascaded context from your own component, including the `StateChanged` subscription needed if your own markup reflects the open state. Separately, four of the five documented `BbSidebarMenuButton` parameters had the wrong type: `Size`, `Variant` and `AsChild` were listed as `string` with lowercase string defaults when all three are enums (`SidebarMenuButtonSize`, `SidebarMenuButtonVariant`, `SidebarMenuButtonElement`), so following the docs produced a compile error rather than a wrong result; `IsActive` was listed as `bool` when it is `bool?`, where leaving it null is meaningful because active state is then derived from `Href` and `Match`. Those are corrected, and the undocumented `Href`, `Match` and `OnClick` added. ([#442](https://github.com/blazorblueprintui/ui/issues/442))
- **Inputs had no visible focus indicator at all** — The text-input family set `focus-visible:outline-none` (or `focus:outline-none`) and drew nothing in its place, so the browser's native focus ring was removed and never replaced: a focused input looked exactly like an unfocused one. That is a plain [WCAG 2.4.7](https://www.w3.org/WAI/WCAG21/Understanding/focus-visible.html) failure for anyone navigating by keyboard, and three people in [discussion #355](https://github.com/blazorblueprintui/ui/discussions/355) reported it as the reason they chose a different library. It was an omission rather than a design decision — `BbButton`, `BbCheckbox`, `BbSwitch`, `BbTabs`, `BbToggle`, `BbSlider`, `BbCalendar`, `BbRadioGroupItem` and `BbPaginationLink` had all along used `focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2`, and the input family simply never got it. Inputs now use the same ring **without** `ring-offset-2`: the library's form rows leave only a 3px gap between a label and its control, and an offset ring extends 4px, so the offset version overlapped the label by a pixel on every labelled field. Hugging the border keeps the ring clear of the label and, on a bordered control, reads better than a detached halo — buttons and the other standalone controls keep their offset, the same split shadcn/ui makes. The ring is applied to `BbInput`, `BbInputField`, `BbInputGroupInput`, `BbInputGroupTextarea`, `BbNumericInput` (both the field and its stepper buttons), `BbCurrencyInput`, `BbMaskedInput`, `BbCombobox`, `BbMultiSelect` (both the trigger and the tag-remove button), `BbSelectTrigger`, `BbNativeSelect` and `BbInputOTP`. `BbTextarea` was a third case — it did indicate focus, but by tinting the border via `focus-visible:border-ring`, so the library gave three different answers to the same question; it now matches everything else. `BbDrawerItem`, `BbDatePickerInput` and `BbResponsiveNavTrigger` had the ring but were missing `ring-offset-2`, and are brought in line too. Deliberate variations are left alone: the sidebar components ring in `ring-sidebar-ring`, their own theme token, and omit the offset because it would bleed into adjacent rows; the event-calendar chips and day numbers likewise skip the offset for density; `BbBubbleContent` keeps its softer inline treatment for links and buttons inside a chat bubble; and overlay containers and roving-focus menu items keep `outline-none` on purpose, since they are focused programmatically or indicate selection through `data-[highlighted]` styling instead. Reported by [@eldo-xy](https://github.com/eldo-xy), [@JaweedSaleem](https://github.com/JaweedSaleem) and [@HugoVG](https://github.com/HugoVG). ([#457](https://github.com/blazorblueprintui/ui/issues/457))
- **BbCopyText: the tooltip was clipped inside scrollable containers** — The component rendered its tooltip as a nested, absolutely-positioned `span` rather than through the portal every other overlay in the library uses. Absolute positioning is still subject to the overflow of its containing block — `z-index` does not exempt it from clipping, only from stacking — so any ancestor with `overflow: hidden` or `overflow: auto` cut the tooltip off at its edge, which in practice meant a copyable id inside a scrolling table or panel showed a sliver of a tooltip or none at all. It now renders through `BbFloatingPortal`, the same infrastructure behind `BbTooltip`, so it escapes the container entirely and behaves the way the reporter reasonably expected it to. Positioning uses the fixed strategy: the portal wrapper is itself `position: fixed`, so an absolute (document-relative) coordinate would be applied as though it were viewport-relative and place the tooltip off-screen by the page's scroll offset — a difference invisible on an unscrolled page and obvious on a scrolled one. The show/hide triggers, the copied state and the localized strings are unchanged; the opacity-and-translate transition went away with the old markup, since the portal mounts the tooltip on open rather than keeping a transparent copy in the layout. Note that this brings `BbCopyText` under the same requirement as the library's other overlays: `<PortalHost />` must be present in the root layout. The demo page gains a scrollable-container example covering the reported case. Reported by [@SimonLiebers-Dev](https://github.com/SimonLiebers-Dev). ([#452](https://github.com/blazorblueprintui/ui/issues/452))
- **BbSelect, BbPopover and BbDropdownMenu: closing one as its page was torn down could kill the Blazor Server circuit** — `CleanupAsync` in each of these primitives has two callers: the context state-change handler that runs when the overlay closes, and `DisposeAsync`. A close racing a teardown — navigating away from a page with an open select, or a conditional render removing one — puts both in flight at once, and each block checked its field for null, awaited, and then dereferenced the *field* again on the far side of that await. The second caller ran to completion while the first was suspended and nulled the field, so the first resumed and dereferenced null. The resulting `NullReferenceException` matched none of the `JSDisconnectedException`/`JSException`/`TaskCanceledException`/`ObjectDisposedException` filters guarding those calls, so it escaped `CleanupAsync`, escaped an unguarded `await CleanupAsync()` in `DisposeAsync`, and surfaced inside the renderer's disposal queue — where an unhandled exception is not a logged error but a dead circuit, giving every user on that page the reconnect banner. It was rare and non-deterministic by nature, needing the two calls to interleave on a live circuit: one production app saw 16 occurrences across 10 users in four months. Each cleanup block now takes ownership of what it is about to release, clearing the field *before* the first await, so a second caller finds nothing to do instead of racing for the same reference; `DisposeAsync` additionally guards its cleanup call and returns early if already disposed, so a teardown-time failure can no longer reach the renderer whatever its cause. `BbDropdownMenuContent` also read `Context.ContentId` through a cascading parameter declared non-null that is genuinely absent once its provider is gone — a second route to the same crash, now read defensively. Reported with a production stack trace by [@cscaminaci](https://github.com/cscaminaci). ([#441](https://github.com/blazorblueprintui/ui/issues/441))
- **BbRangeSlider: tick marks collapsed onto the left edge in the same comma-decimal locales** — The identical bug, in the one place in the slider that had been missed: `StartPercentageValue`, `EndPercentageValue` and `RangePercentageValue` already formatted through `CultureInfo.InvariantCulture`, but the tick-mark loop interpolated its computed percentage directly, so a tick at one third rendered `left: 33,333333333333336%` and every tick stacked at position zero while the thumbs and the active range — which went through the invariant properties — sat correctly. Only sliders that set `TickValues` with `ShowTickMarks` were affected, which is why it survived alongside code that had already been fixed. The tick percentage now formats through `InvariantCulture`. The three existing percentage properties are also switched from the default `"G"` format to `"0.##"`: they were never affected by the separator, but `G` emits scientific notation below 1e-5, so a thumb resting just above `Min` on a wide range (`Min="0" Max="1000000000"`, value `1`) rendered `left: 1E-07%` — invalid CSS by a different route. A sweep of the component and primitive layers found no other raw numeric interpolation into a style attribute. ([#443](https://github.com/blazorblueprintui/ui/issues/443))
- **BbDashboardGrid: stale JS→.NET callbacks to disposed grids flooded the browser console on Blazor Server** — Every navigation away from a page hosting a grid, every circuit reconnect, and every grid re-initialisation logged a burst of `JsOnBreakpointChanged failed` / `JsOnCompactComplete failed` errors — `There is no tracked object with id 'N'. Perhaps the DotNetObjectReference instance was already disposed.` Three compounding causes in `dashboard-grid.js`. The breakpoint `ResizeObserver` watched `document.body` rather than the grid, so it survived the grid's removal from the page and kept invoking the (now disposed) reference on any subsequent body resize, anywhere in the app. `initializeDashboardGrid` overwrote the instance map entry for an id without tearing the previous instance down, stacking a second pair of observers on the stale reference whenever a grid re-initialised. And every callback site logged every rejection with `console.error`, so each of these expected disposal races surfaced as an error even though nothing was actually wrong. Re-initialisation now disposes the existing instance first — `disposeDashboardGrid` already did exactly the right teardown, it was just never called on that path. Both observers now self-dispose once the grid element is no longer connected to the document, which is what actually stops the stale breakpoint callbacks after navigation; the observer deliberately still watches `document.body`, since recalculating breakpoints on body resizes that do not originate from the grid (a sidebar collapse, say) is current behaviour consumers may rely on — only the orphaned-after-disposal case is removed. And the eight `invokeMethodAsync` call sites now go through a shared `invokeSafely` helper that drops disposed-reference and `JSDisconnectedException` rejections silently while logging everything else exactly as before, so a genuine JS→.NET failure stays visible. Contributed by [@netclectic](https://github.com/netclectic). ([#440](https://github.com/blazorblueprintui/ui/issues/440))

---

## 2026-07-21

### Added

- **BbDataGridPropertyColumn: `HeaderTemplate`** — The property column explicitly returned `null` for the column interface's header-template slot, so its header was locked to plain text from `Title` (or the name inferred from `Property`). Wanting an icon in the header — or any markup at all — meant abandoning the property column for a `BbDataGridTemplateColumn` and hand-rolling `SortBy`, `FilterBy` and the cell rendering that the property expression had been providing for free. `HeaderTemplate` now fills that slot. It replaces the **title text only**, not the whole header cell: the grid keeps rendering the sort indicator, filter icon, pin icon, `Groupable` ellipsis menu and resize handle around the supplied content, so a `Sortable`/`Groupable` column with an icon header still sorts on click, still shows its arrow and priority badge, and still offers "Group by" with nothing extra from the consumer. The parameter matches `BbDataGridTemplateColumn.HeaderTemplate` in both shape (`RenderFragment`) and behaviour, so the two column types stay consistent. For icon-only headers, keep `Title` set — the column chooser, the column menu's labels and (as of [#432](https://github.com/blazorblueprintui/ui/issues/432), below) the header cell's own accessible name all read from it. ([#423](https://github.com/blazorblueprintui/ui/issues/423))
- **BbNumericInput / BbCurrencyInput: `EnableWheelStep`** — Scrolling the mouse wheel over a focused numeric input can now step its value. The wheel is mapped onto `ArrowUp`/`ArrowDown` and pushed through the same `JsOnKeyDown` path the arrow keys already use, so `Min`, `Max`, `Step` and every clamping rule stay in one place in C# rather than being reimplemented in JS. It is **opt-in and off by default**, because stepping can only work by calling `preventDefault()` on the wheel event, which takes the scroll away from the page: a long form whose pointer happens to cross a focused numeric input would otherwise stop scrolling and quietly change a number instead, with nothing on screen to explain it. With `EnableWheelStep` unset no wheel listener is attached at all — not an attached listener that returns early — so scrolling is exactly what it was for everyone who does not opt in. That follows the opt-out precedent set by `BbSidebarProvider.EnableToggleShortcut` in [#403](https://github.com/blazorblueprintui/ui/pull/403), and matches it on reactivity too: changing the parameter after the first render attaches or removes the listener instead of only applying at startup. Wheel distance is **accumulated** rather than counted one step per event, because a trackpad emits dozens of momentum events for a single flick — a measured 25-event macOS momentum burst (`deltaY` tapering −12 → −1, 163px in total) stepped the value 25 times, which on a Blazor Server circuit was also 25 `invokeMethodAsync` round-trips for one gesture; it now steps once, for one round-trip. The threshold is 100px, one detent on a standard mouse wheel in Chrome, Edge and Safari and normalised from Firefox's line and page delta modes, so a discrete wheel notch still steps once and does so immediately; the remainder is carried between events, and the accumulator resets after a 200ms idle gap so two deliberate flicks are not summed into one step. The parameter is available on `BbNumericInput`, `BbCurrencyInput`, `BbFormFieldNumericInput` and `BbFormFieldCurrencyInput`. Contributed by [@whis](https://github.com/whis). ([#421](https://github.com/blazorblueprintui/ui/pull/421))

### Fixed

- **BbTooltipTrigger: an `AsChild` child that ignores the trigger context now says so** — `BbTooltipTrigger.AsChild` defaults to `true` in the Components layer, and in that mode the trigger renders *no element and no handlers at all* — only a cascading `TriggerContext` that the child is expected to consume and wire the hover/focus behaviour up from. `BbButton` does exactly that, which is why the documented `<BbTooltipTrigger><BbButton>…</BbButton></BbTooltipTrigger>` composition works. Anything that does not — plain markup, text, or a bare `<LucideIcon />`, which is the natural thing to reach for in a table cell or beside a field label — produced a trigger with nothing listening for hover, so the tooltip could never open. No exception, no console error, no visual clue: the markup looked right and simply did nothing, and every example on the demo page either set `AsChild="false"` or wrapped a `BbButton`, so nothing on the page contradicted it. The trigger now reports the case: on first render, an `AsChild` trigger whose context was never touched by any child logs a warning through `ILogger` naming both ways out (`AsChild="false"`, or a child that consumes the context). Consumption is recorded by the context itself — reading any of its members marks it, which covers every child that applies the id or aria attributes as it renders, and a custom child that only touches the context inside event handlers can call the new `TriggerContext.NotifyConsumed()` to acknowledge it — so legitimate compositions, including a tooltip trigger nested inside a dialog or popover trigger, stay silent. The warning is gated on the host application reporting the `Development` environment (resolved once, by name, from whichever environment abstraction the render mode registers), so it costs a cached boolean read in production and never reaches anyone's telemetry. The default is deliberately left at `true` for now: flipping it would add a wrapping `span` to every existing correct usage, which is a breaking change held for the next major. ([#425](https://github.com/blazorblueprintui/ui/issues/425))
- **BbHoverCardTrigger: the same silent `AsChild` no-op now warns as well** — `BbHoverCardTrigger` has exactly the shape [#425](https://github.com/blazorblueprintui/ui/issues/425) described for the tooltip, and exactly the same failure. `AsChild` defaults to `true` in the Components layer, and in that mode the trigger renders *no element and no handlers at all* — only a cascading `TriggerContext` that the child is expected to consume and wire the hover, focus and element-reference callbacks up from. `BbButton` does that, which is why `<BbHoverCardTrigger><BbButton>…</BbButton></BbHoverCardTrigger>` works. Anything that does not — an avatar image, a `@username` span, a bare `<LucideIcon />` next to a name — left the hover card with nothing listening for `mouseenter`, so it could never open, and said nothing about it: no exception, no console error, no visual clue, just markup that looked correct and did nothing on hover. The trigger now reports it, using the machinery [#425](https://github.com/blazorblueprintui/ui/issues/425) already put in place: on first render, an `AsChild` trigger whose cascaded context was never touched by any child logs a warning through `ILogger` naming both ways out (`AsChild="false"` for plain content, or a child that consumes the context). Consumption is recorded by the context itself — reading any of its members marks it, which covers every child that applies the trigger id or aria attributes as it renders, and a custom child that only touches the context from inside event handlers can call `TriggerContext.NotifyConsumed()` to acknowledge it — so correct compositions stay silent, including a hover card trigger nested inside a dialog, popover or dropdown trigger, where reading the parent context to merge its click and aria behaviour marks that parent consumed too. The warning is gated on the host application reporting the `Development` environment, resolved once by name from whichever environment abstraction the render mode registers, so it costs a cached boolean read in production and never reaches anyone's telemetry. The `AsChild` default is deliberately left at `true`: flipping it would add a wrapping `div` to every existing correct usage, and that breaking change is tracked separately for the next major. The hover card demo page gains a plain-content and icon section covering the case, and the `AsChild` documentation in both layers now spells the contract out instead of describing it as merely "passing trigger behavior to child components". ([#433](https://github.com/blazorblueprintui/ui/issues/433))
- **BbDataGrid: a column produced indirectly moved to the end, or vanished from the grid entirely** — Columns register themselves with the grid from their own `OnInitialized`, and the grid appended each one to a list, so column order was really *component-initialisation* order. On an interactive circuit that stops matching declaration order the moment a column is produced indirectly: a column rendered by a wrapper component initialises a render pass later than the columns declared beside it, and so drifted to the end of the grid. (Deriving the column from `BbDataGridPropertyColumn` with `@inherits` was never affected — only wrapping.) Worse, the grid initialises its column state — the ordered, per-column visibility record that the header and body are rendered from — from whichever columns had registered by the first render pass to see any, and then latched. Every column arriving after that point was missing from that record and was therefore dropped from the grid: no header, no cells, no console error, no exception. A column behind an `await` — a wrapper that loads lookup data before rendering its inner column, say — reliably disappeared, and prerender and the interactive circuit disagreed about the columns, so the grid visibly reshuffled as the page came alive. Late registrations are now merged into the existing column state instead of ignored, each one placed next to its neighbours rather than appended, so it appears where it belongs; a user's own reordering and visibility choices are left untouched. Alongside that, `BbDataGridPropertyColumn`, `BbDataGridTemplateColumn` and `BbDataGridHierarchyColumn` gain an **`Order`** parameter that positions a column explicitly, as a zero-based index among the data columns, for cases where initialisation order cannot match declaration order. Columns that leave `Order` unset keep their existing registration order and each column that sets it is inserted at that index — so a grid that sets `Order` nowhere is laid out exactly as before — and the select and expand columns keep their fixed leading positions regardless. ([#424](https://github.com/blazorblueprintui/ui/issues/424))
- **BbDataGrid: an icon-only `HeaderTemplate` left the column unnamed for screen readers** — `BbDataGridHeaderCell` set `aria-sort` on the `<th>` but never `aria-label`, so the cell's accessible name came entirely from its own content. That is exactly right for the default header, whose content *is* the title text — but a `HeaderTemplate` replaces that text with arbitrary markup, and the case the template exists to serve, an icon on its own, contributes no text at all. `Title` was already sitting on the column and was already being used for the column chooser, the column menu, the filter button and the "Group by" item, yet it never reached the header cell, so the column announced as empty and the only clue was that there was none: nothing in the UI hints that a column has no name. The documented workaround was to hand-write an `sr-only` span inside every such template, which worked but put the burden on the consumer for something the grid already knew and failed silently the first time anyone forgot. The grid now supplies the name itself: while a `HeaderTemplate` is in play and `Title` is non-empty, the header cell is labelled with the title, so an icon-only header is announced correctly with nothing extra from the consumer. The rule is deliberately narrow, because `aria-label` *replaces* an element's content as its accessible name rather than adding to it — a plain text header is left untouched and keeps being announced from its own text, gaining neither a redundant nor a conflicting label, and a column with a template but no title is left alone too. Where a template renders its own text, the title now wins the announcement; that is the intended trade, since `Title` is already the canonical name for the column everywhere else in the grid and the header agreeing with the column chooser and the column menu is worth more than echoing decorative header markup. It also means the existing `sr-only` workaround degrades gracefully instead of double-announcing — a template that already carries screen-reader text is announced once, by title, so nobody has to go and unpick theirs. This applies identically to `BbDataGridPropertyColumn.HeaderTemplate` and `BbDataGridTemplateColumn.HeaderTemplate`, which have the same shape and the same exposure. Underneath, the Primitives-layer `BbDataGridHeaderCell` gains an **`AriaLabel`** parameter carrying the same guidance, so a grid assembled directly from the primitives — where a checkbox-only or icon-only header cell hits the identical gap — can name its header cells too; leaving it unset preserves naming from content, so no existing markup changes. `aria-sort`, keyboard sorting and the header's click behaviour are unaffected. ([#432](https://github.com/blazorblueprintui/ui/issues/432))
- **BbDataGrid: dragging a column rightwards dropped it one position too far** — Dragging a header cell to the right overshot the drop indicator by exactly one column: dropping `Name` onto the right half of `Department` in a `Name, Email, Department, Role, Salary` grid landed it *after* `Role`, and dropping onto the last column pushed it to the very end regardless of which half of the cell was released over. Dragging leftwards was correct, which is what made the fault look so arbitrary in use. The two halves of the reorder had disagreed about whether the dragged column was still in the list. The `drop` handler in `datagrid-columns.js` took the target's index across the rendered header cells — a list that still contains the column being dragged — while `DataGridColumnState.ReorderColumn` lifts that column out *first* and treats the index it is given as an insertion point into what remains. Moving rightwards, the removal shifts everything after the old position down by one, so the index arrived one too high. The clamp inside `ReorderColumn` masked the symptom in exactly one case, the drop past the final column, which is why the grid appeared to behave at the right-hand edge. The JS layer now reports the drop as the gesture it actually is — *which* column received it and *which side* of that column the pointer was released over — and `BbDataGrid.OnColumnReordered` resolves that to a position against the entry list with the dragged column already excluded. Naming a column instead of a slot also removes a second, quieter mismatch: the header row is not a one-to-one view of the column order, because hidden columns have no header cell at all and pinned columns are re-partitioned to the edges of the row irrespective of their stored order, so a header-cell index was never safely translatable in the first place. A grid carrying a right-pinned column now places a drop at the end of the unpinned run correctly rather than parking the column behind the pinned one. Pinned, select and expand columns are untouched by any of this: they remain undraggable and refuse drops, and `ReorderColumn` itself is unchanged, so the programmatic reordering used by `DataGridContext.ReorderColumn` keeps its existing semantics — now spelled out on the method, since the remove-then-insert convention is the thing that was easy to get wrong. The DataGrid demo gains a reordering example that combines pinned columns with a selection column, so the component-level drag path is exercised alongside the positional special cases rather than only in isolation. ([#434](https://github.com/blazorblueprintui/ui/issues/434))

---

## 2026-07-20

### Fixed

- **AngleSharp vulnerability inherited through HtmlSanitizer (GHSA-pgww-w46g-26qg)** — Assemblies referencing `BlazorBlueprint.Components` with NuGet audit enabled had begun to fail their builds. `HtmlSanitizer` 9.0.892 hard-pins `AngleSharp` to exactly `[0.17.1]` (and `AngleSharp.Css` to `[0.17.0]`), which the advisory flags as Moderate. Because the pin is exact, the transitive `AngleSharp` cannot be lifted out with a direct `PackageReference` — attempting it raises `NU1608` against both `HtmlSanitizer` and `AngleSharp.Css`, and leaves 9.0.892 running against an `AngleSharp` major version it was never compiled for. 9.0.892 is also the newest release on the stable line, so no stable version resolves the advisory. `HtmlSanitizer` is therefore bumped to **9.1.949-beta**, whose dependency chain resolves `AngleSharp` 1.5.1 — past the 1.0.0 fix — clearing the advisory. The library's only use of the package is `new HtmlSanitizer()` and `Sanitize(string)` in `BbRichTextEditor` and `BbMarkdownEditor`; sanitizer output was compared across 41 inputs (XSS vectors, Quill rich-text markup, Markdig output, malformed and non-ASCII HTML) and is byte-identical between the two versions, so no behavioural change is expected. Note that this makes `HtmlSanitizer` — and `AngleSharp.Css` 1.0.0-beta.216 — a **prerelease** transitive dependency of Components; it will be moved back to the 9.1.x stable line as soon as one is published, tracked in [#426](https://github.com/blazorblueprintui/ui/issues/426). ([#422](https://github.com/blazorblueprintui/ui/pull/422))

---

## 2026-07-19

### Added

- **BbFileUpload: `Id`** — The underlying `<input type="file">` has always carried a generated id, but it was private, so there was no way to point a `<label for="...">` at it. Setting `Id` makes the input targetable, letting any control on the page open the file dialog — including when the dropzone itself is hidden, as in a chat composer that wants its own attach button. When `Id` is not set a unique id is still generated (now lazily, on first use), so existing usage is unchanged. ([#406](https://github.com/blazorblueprintui/ui/pull/406))
- **BbFileUpload: unmatched attributes now reach the file input** — The component captured no unmatched values, so passing a stray attribute threw at render time instead of landing anywhere useful. `AdditionalAttributes` is now captured and splatted onto the `<input type="file">` rather than the container, so form and accessibility attributes such as `name` or `aria-label` reach the element that actually holds the files. `Class` continues to style the container. ([#406](https://github.com/blazorblueprintui/ui/pull/406))

---

## 2026-07-18

### Fixed

- **Blazor Server: Dialog/Sheet inner content froze on fast async updates** — On the Server circuit, a `BbDialog`/`BbSheet` rendered through the default portal could permanently freeze its inner content (e.g. a spinner that never resolved to the loaded view) when an owner-driven state change completed faster than one SignalR render-batch acknowledgement. `BbCategoryPortalHost` guards render re-entrancy with an `_isRendering` flag that stays set from `BuildRenderTree` until `OnAfterRenderAsync`; on Server that span covers a full client→server ACK round-trip. A portal **content-only** notification (`RefreshPortal` — same portal id, as raised by `BbDialogPortal.OnParametersSet` on every owner re-render) that landed inside that window was dropped, and the post-render catch-up only re-rendered when the portal **key set** changed — so a content-only drop was never recovered and the portaled DOM stayed on stale content until some unrelated event forced a render. WebAssembly/prerender were unaffected because there the render batch is applied in-process and the window is only microseconds. This was a regression of the #118/#119 class, reintroduced when [#122](https://github.com/blazorblueprintui/ui/pull/122) replaced the old `_pendingRerender` recovery with a key-set-only check. The host now records a deferred re-render for content-only drops and flushes it through a coalesced, yield-deferred pass — recovering the update without re-entering the render synchronously (a synchronous re-render here stack-overflows on WebAssembly when a nested same-category portal, e.g. a Select inside a Popover, re-raises `RefreshPortal` on every render), and suppressing refreshes raised by the flush's own render so nested overlays cannot loop. ([#418](https://github.com/blazorblueprintui/ui/issues/418), [#419](https://github.com/blazorblueprintui/ui/pull/419))

---

## 2026-07-16

### Fixed

- **IME composition was corrupted across every input that updates per keystroke** — Nothing in the library tracked composition, so typing `안녕` with a Korean IME produced `ㅇ안안ㄴ녕`. Assigning `element.value` mid-composition resets the IME's composition buffer *even when the assigned string matches what the element already holds*, and Blazor's renderer assigns `element.value` whenever a bound field changes — diffing against the previous render tree, never reading the DOM. So any per-keystroke C# round-trip corrupted composition. `UpdateTiming.OnChange`/`Debounced` escaped it only by making no interop call during typing. Affects `BbInput`, `BbTextarea`, `BbInputField`, `BbInputGroupInput`/`Textarea`, `BbNumericInput`, `BbCurrencyInput`, `BbTagInput`, `BbMarkdownEditor`, `BbMaskedInput`, `BbCombobox`/`BbFormFieldCombobox`, and `BbMultiSelect`/`BbFormFieldMultiSelect`. A new shared `composition-guard.js` holds interop back while composing and flushes once on `compositionend`; an interrupted composition resets on blur rather than wedging the field. `BbDatePickerInput` (binds `@onchange`) and `BbRichTextEditor` (Quill owns its DOM) were never affected. ([#415](https://github.com/blazorblueprintui/ui/pull/415))
- **Enter, Space and Arrow keys were hijacked from the IME** — Separate from the value corruption above, and unfixed by it: Enter commits a composition and Space/Arrows drive the candidate list, but handlers bound to those keys fired while the IME still owned the keystroke. `BbCombobox` selected the focused item and closed the popover on the Enter that merely confirmed a syllable; `BbTagInput` committed a half-composed tag; `BbMarkdownEditor` continued a list; and `BbMultiSelect` was worst — a capture-phase handler with an unconditional `preventDefault` that **blocked the IME commit outright**, with Space (the Japanese conversion key) toggling a checkbox instead. All key handling now stands down while composing. ([#415](https://github.com/blazorblueprintui/ui/pull/415))
- **BbNumericInput / BbCurrencyInput: full-width digits were silently deleted** — Input sanitizing tested digits with an ASCII range check (`ch >= '0' && ch <= '9'`), and full-width digits (`１` = U+FF11) sort above `'9'`, so a Japanese IME in 全角 mode had legitimate numeric input erased keystroke by keystroke. Reproduces without any IME composition involved. Full-width digits, decimal point and minus now fold to their ASCII equivalents (`１２３` → `123`, `－１２．５` → `-12.5`); genuine garbage is still stripped. ([#415](https://github.com/blazorblueprintui/ui/pull/415))

### Changed

- **BbMaskedInput: the mask is applied when the IME commits, not per keystroke** — Masking rewrites the field, which is precisely what resets a composition buffer, so a guard that skips the write is not enough — the mask itself has to wait. Raw text now sits unmasked while the IME composes and is masked once on commit. `'A'` and `'*'` mask positions accept CJK (both map to `char.IsLetter`/`char.IsLetterOrDigit`, and CJK characters are Unicode category `Lo`), so this is reachable with masks like `AAA-9999`. ASCII typing is unchanged and still masks on every keystroke. ([#415](https://github.com/blazorblueprintui/ui/pull/415))

---

## 2026-07-15

### Added

- **BbDataGrid: runtime grouping (`Groupable`)** — Property and template columns accept `Groupable`; when set, an ellipsis menu appears in the column header offering "Group by X" / "Remove grouping", and the grid regroups without a page refresh. Opt-in, matching `Sortable`/`Filterable` (template columns require `SortBy`, since the group key is read from it). Also exposed imperatively as `GroupByColumnAsync(columnId, direction)` and `ClearGroupingAsync()`. Single-level only — grouping by another column replaces the current grouping. ([#411](https://github.com/blazorblueprintui/ui/pull/411))
- **BbDataGrid: RefreshDataAsync() & ObservableCollection support** — The grid detects a new data set by reference, so mutating the `Items` collection in place never re-rendered. New public `RefreshDataAsync()` re-reads the data source (and forces an `ItemsProvider` re-fetch), and an `Items` collection implementing `INotifyCollectionChanged` — such as `ObservableCollection<T>` — is now subscribed to and refreshed automatically. The reference-swap contract is documented on the parameter. ([#411](https://github.com/blazorblueprintui/ui/pull/411))
- **BbSidebarProvider: EnableToggleShortcut** — `Ctrl`/`Cmd` + `B` was registered unconditionally, with no way out for apps whose content wants those keys — a rich-text editor's bold command being the obvious clash. The new `EnableToggleShortcut` parameter defaults to `true`, so existing usage is unchanged. The handler bails before `preventDefault()`, so disabling genuinely releases the key to the page rather than swallowing it, and the parameter is reactive: changes after the first render sync to JS instead of only applying at startup. ([#403](https://github.com/blazorblueprintui/ui/pull/403))

### Fixed

- **All `border-*` colour utilities were dead since 3.10.1** — The shadcn-style `* { border-color: var(--border) }` reset sat inside `@layer bb`, which is declared last and therefore wins; because cascade-layer priority beats specificity unconditionally, that universal selector defeated every `.border-*` class in the plain `utilities` layer. Harmless while Tailwind's utilities were imported into `bb` too (same layer, so specificity decided), it became a bug in 3.10.1 when the #318 grid fix dropped `layer(bb)` from the import and left the hand-authored reset behind. Alert variants losing their colours was the visible symptom rather than the scope. ([#407](https://github.com/blazorblueprintui/ui/pull/407))
- **Theme was lost whenever Blazor re-merged the document** — `ThemeService` applies the theme to `<html>` from JS only, since the preference lives in localStorage and is unknown server-side. Blazor's enhanced page refresh merges the freshly server-rendered document into the live DOM and syncs `<html>`'s attributes, stripping the theme. Under `dotnet watch` that fires on every hot reload, and because the document is not reloaded the circuit survives — so `OnAfterRenderAsync(firstRender)` never runs again and nothing put the theme back. ([#408](https://github.com/blazorblueprintui/ui/pull/408))
- **BbSidebarProvider: multiple providers on a page shared JS state** — ES modules are singletons, so the module-level handler and .NET reference in `sidebar.js` were shared by every provider on the page. Only the last one to initialise responded to the toggle shortcut — receiving one invocation per provider — only it received `OnMobileChange`, and `cleanup()` removed just that one listener, leaking the rest on dispose. State now lives keyed by an instance id, with one shared keydown listener and `ResizeObserver` fanning out to registered instances. Mostly latent in real apps, which wrap everything in a single provider. ([#403](https://github.com/blazorblueprintui/ui/pull/403))
- **BbDataGrid: grouping state was not the source of truth** — Grouping was computed from a private compiled delegate set only by the `GroupBy` parameter or `BbDataGridGroupColumn`; `GroupDefinition.ColumnId` was never resolved back to a column. Any grouping applied outside markup silently diverged — the snapshot, `HasGrouping` and `DataGridRequest.GroupDefinition` reported a grouping while the grid rendered flat rows. Most visibly, **`Save()`/`Restore()` never round-tripped grouping**, and `State.Grouping.SetGroup(...)` was inert. `DataGridGroupState.ActiveGroup` is now the source of truth, resolved against registered columns, with the markup-configured accessor kept as an override. `DataGridGroupState` also gained a `Version` counter so changes made directly against the state object are detected, and a group definition targeting a not-yet-registered column now reprocesses once that column registers instead of resolving to nothing forever. ([#411](https://github.com/blazorblueprintui/ui/pull/411))
- **BbDataGrid: in-place Items mutations rendered stale rows** — Reprocessing was gated on a reference comparison while rendering was not, so adding or removing an item without reassigning the collection repainted the grid with the previously processed rows and a stale total — wrong, but indistinguishable from correctly wired. See `RefreshDataAsync()` above. ([#411](https://github.com/blazorblueprintui/ui/pull/411))
- **BbDataGrid: grouping with a virtualized provider failed silently** — Grouping combined with `Virtualize` and an `ItemsProvider` renders an empty grid (unsupported without a `GroupedItemsProvider`). Still unsupported, but the column header menu now suppresses the group action in that mode, and the empty result logs a warning naming the column and the ways out rather than rendering nothing with no explanation. ([#411](https://github.com/blazorblueprintui/ui/pull/411))

### Changed

- **BbDataGrid: `DataGridState.Reset()` now clears grouping applied via `GroupBy`** — `Reset()` cleared the active group definition while the grid carried on grouping by its stale internal accessor. It now genuinely ungroups, consistent with how `Reset()` already clears sorting and filters. ([#411](https://github.com/blazorblueprintui/ui/pull/411))

---

## 2026-07-02

### Added

- **BbDatePicker: manual date entry (`Editable`)** — The trigger can render as a text input with a calendar toggle alongside, so dates can be typed directly. Text parses on blur or Enter against the new `InputFormats` parameter (e.g. `dd/MM/yyyy`, `MM/dd/yyyy`; falls back to `DateFormat`), and ISO `yyyy-MM-dd` is always accepted; invalid or out-of-range text reverts. Typing a date navigates the open calendar to that month. Forwarded by `BbFormFieldDatePicker`. ([#394](https://github.com/blazorblueprintui/ui/pull/394))
- **BbEventCalendar** — New `BbEventCalendar<TEvent>` component with Month, Week, and Agenda views, generic over the consumer's event model (`EventStart`/`EventEnd`/`EventTitle` delegates). Supports `@bind-View` and `@bind-CurrentDate`, per-event styling (`EventClass`) and templates (`EventTemplate`), "+x more" day overflow into the agenda, `OnEventClick`/`OnDateClick`/`OnViewRangeChanged` callbacks, grid ARIA semantics, and localization. ([#392](https://github.com/blazorblueprintui/ui/pull/392))
- **BbDateTimePicker & BbFormFieldDateTimePicker** — New combined date + time picker: calendar on top, time panel below with 12/24h (`TimeFormat`), optional seconds (`ShowSeconds`), `MinuteStep`, and Now/Clear actions. Date clicks keep the time portion and vice versa. Carries the calendar pass-throughs (`MinDate`/`MaxDate`/`DisabledDates`/`FirstDayOfWeek`/`DayTemplate`/`DayClassFunc`) and full EditForm integration. ([#391](https://github.com/blazorblueprintui/ui/pull/391))
- **BbDock** — New IDE-style docking control (`BbDock`, `BbDockPanel`): drag-and-drop panels between regions, pinning, maximize, close/reopen, pop-out floating panels, tab-strip overflow menu, and WAI-ARIA tabs keyboard navigation. Contributed by @djb-fnz. ([#358](https://github.com/blazorblueprintui/ui/pull/358))
- **Chat / AI components: BbMessage, BbBubble, BbAttachment, BbMarker** — New component families for AI-chat surfaces: message rows with role alignment, message bubbles with reactions, file-attachment chips with upload states, and inline status markers with a new `shimmer` utility (plus `scroll-fade-x`). Contributed by @HugoVG. ([#380](https://github.com/blazorblueprintui/ui/pull/380))
- **BbCopyText** — New click-to-copy text component with hover/focus tooltip, copied-state feedback, keyboard activation, `AriaLabel`, and an `OnCopied` callback. Contributed by @garrenf. ([#377](https://github.com/blazorblueprintui/ui/pull/377))
- **BbCalendar, BbDatePicker, BbDateRangePicker: per-day customization** — New `DayTemplate` (`RenderFragment<CalendarDayContext>` exposing `Date`, `IsSelected`, `IsDisabled`, `IsOutsideMonth`, `IsToday`, `IsInRange`) renders custom day-cell content (e.g. event dots), and `DayClassFunc` (`Func<DateTime, string?>`) applies per-date classes alongside the uniform `DayClass`. ([#387](https://github.com/blazorblueprintui/ui/pull/387))
- **BbDateRangePicker: ShowButtons & AutoApply** — `ShowButtons="false"` hides the Clear/Apply footer and `AutoApply` commits the range as soon as both dates are picked (also closing the popover); hiding the buttons implies auto-apply so a selection can always be committed. Both are forwarded by `BbFormFieldDateRangePicker`. Contributed by @Yoannnn. ([#244](https://github.com/blazorblueprintui/ui/pull/244))
- **BbDataGrid: CellClassFunc** — Property, template, and hierarchy columns accept `CellClassFunc` (`Func<TData, string?>`) computing extra cell classes from the row item, composed with the static `CellClass` — conditional formatting without replacing cell content. ([#383](https://github.com/blazorblueprintui/ui/pull/383))
- **Input components: FocusAsync() and Element** — `BbInput`, `BbTextarea`, `BbInputField`, `BbInputGroupInput`/`Textarea`, `BbNumericInput`, `BbCurrencyInput`, `BbMaskedInput`, and `BbTagInput` expose a public `FocusAsync()` method and the underlying `Element` reference; `BbFormFieldInput`/`BbFormFieldTextarea` forward `FocusAsync()`. No more hand-rolled JS interop to focus an input. ([#385](https://github.com/blazorblueprintui/ui/pull/385))
- **BbThemeSwitcher: independent base & primary color sections** — Base and primary colors are now separate sections with independent selection indicators, and picking a base color no longer resets the primary color; a "Default" chip restores the base palette's accent. The legacy combined grid remains available via `ColorLayout="ThemeSwitcherColorLayout.Combined"`. ([#390](https://github.com/blazorblueprintui/ui/pull/390))

### Fixed

- **Form components: SSR/enhanced form posts didn't bind the model** — Inputs derived their `name` attribute from the leaf property name (`Username`) instead of the full model path (`Input.Username`) that `[SupplyParameterFromForm]` needs, and `BbCheckbox` (a button element) posted no value at all. Names now use the full `ValueExpression` member path, and the checkbox renders a hidden native input mirroring its state (with a new `Name` parameter on `BbCheckbox`/`BbFormFieldCheckbox`). ([#388](https://github.com/blazorblueprintui/ui/pull/388))
- **BbFloatingPortal: invalid CSS position under decimal-comma cultures** — Popover/tooltip/dropdown positions interpolated `double` coordinates with the current culture, producing values like `left: 123,45px` under e.g. German or Spanish locales (only when coordinates were fractional — typically at non-integer zoom/display scaling) and pinning floating content to the viewport edge. Positions are now always rendered with the invariant culture. ([#382](https://github.com/blazorblueprintui/ui/pull/382))
- **BbDatePicker / BbDateRangePicker: popover could flicker open/closed on click (Blazor Server)** — The `AsChild` popover trigger path was missing the `pointer-events: none` guard the plain trigger button applies while open, so one click could close the popover via click-outside detection and immediately re-open it via the trigger. `BbButton` now applies the guard via `TriggerContext.SuppressPointerEventsWhenOpen`. ([#389](https://github.com/blazorblueprintui/ui/pull/389))
- **BbSidebarMenuButton: OnClick never fired for navigation items** — The anchor render branch (used whenever `Href` is set) didn't wire the click handler, so `OnClick` silently never fired — breaking patterns like closing the mobile sidebar after tapping a nav link. ([#386](https://github.com/blazorblueprintui/ui/pull/386))
- **WebView2: JSException crash on page reload** — Component disposal during a WebView2 page reload throws `JSException` ("JS object instance with ID N does not exist") rather than Server's `JSDisconnectedException`. All JS-interop dispose paths in Components (and four missed in Primitives) now include `JSException` in their catch filters, following the pattern established in #232. Reported by @SimonDD7. ([#384](https://github.com/blazorblueprintui/ui/pull/384))

### Changed

- **README refreshed** — Component catalog updated with the new additions (Dock, Event Calendar, Date Time Picker, Copy Text, the Chat & AI family, Theme Switcher) and corrected counts (110 styled components, 260+ localizable strings). ([#395](https://github.com/blazorblueprintui/ui/pull/395))

---

## 2026-06-17

### Added

- **BbCalendar: selectable previous/next-month days** — "Outside" days shown for the adjacent months were rendered disabled purely for belonging to another month; they now keep their muted styling but are selectable. Clicking one selects that date and moves the view to its month. Dates disabled via `MinDate`/`MaxDate`/`DisabledDates` stay non-interactive. ([#370](https://github.com/blazorblueprintui/ui/pull/370))
- **BbCalendar: `AutoFocus` parameter + `FocusActiveDayAsync()`** — New opt-in `AutoFocus` parameter moves focus to the active day on first render so arrow-key navigation works immediately (ideal for inline/revealed calendars), plus a public `FocusActiveDayAsync()` method for overlays that position their content asynchronously. ([#370](https://github.com/blazorblueprintui/ui/pull/370))

### Fixed

- **BbDatePicker: keyboard navigation didn't work when the calendar opened** — The calendar grid's key handler only runs once a day has focus, but opening the date-picker popover left focus on the trigger, so arrow keys scrolled the page instead of moving between days. The date picker now focuses the active day once the popover is positioned (via the calendar's new `FocusActiveDayAsync()`), re-focusing on each open. ([#370](https://github.com/blazorblueprintui/ui/pull/370))

---

## 2026-06-14

### Added

- **BbAccordionTrigger: custom icon** — New `Icon` parameter (`RenderFragment<bool>`) renders a custom icon in place of the default chevron; the `bool` context exposes the open state for animation, and it falls back to the chevron when unset. ([#347](https://github.com/blazorblueprintui/ui/pull/347))
- **BbThemeSwitcher: Variant parameter** — The trigger button was hard-coded to `Outline`; a new `Variant` parameter (default `Outline`) lets it match the surrounding UI. ([#363](https://github.com/blazorblueprintui/ui/pull/363))
- **BbCombobox & BbMultiSelect: consistent trigger height + MultiSelect single-line mode** — Combobox and MultiSelect triggers now use the `h-10` (40px) house height to align with `BbSelect`/`BbInput`/`BbButton` (were `h-9`/`min-h-9`). `BbMultiSelect` also gains a `SingleLine` option that keeps the trigger on one fixed-height row — overflowing tags clip while "+N more" and the chevron stay pinned. ([#366](https://github.com/blazorblueprintui/ui/pull/366))
- **BbDataGridSelectColumn: SelectAllScope** — New `SelectAllScope` parameter; `CurrentPage` removes the cross-page select-all menu so the header checkbox toggles only the current page, leaving other pages' selections intact. ([#367](https://github.com/blazorblueprintui/ui/pull/367))

### Fixed

- **BbInputOTP: OnComplete never fired when typing** — The completion check was gated on `!newValue.Contains("")`, which is always false, so `OnComplete` never fired on manual entry (paste worked). It now fires once every slot is filled. ([#362](https://github.com/blazorblueprintui/ui/pull/362))
- **BbDialog: ShowClose ignored for programmatic dialogs** — Dialogs opened via `DialogService.OpenAsync<T>` never rendered a close button, so `DialogOpenOptions.ShowClose` had no effect. They now render a close (×) button honoring `ShowClose`. ([#364](https://github.com/blazorblueprintui/ui/pull/364))
- **BbSidebarMenuButton & BbSidebarMenuSubButton: stuck active with `Href="/"`** — Active state was `IsActive || location-match`, so an explicit `IsActive="false"` could never deactivate an item whose `Href` matched the URL (most visibly `Href="/"`). `IsActive` is now `bool?` — an explicit value wins; `null` keeps automatic location matching. ([#365](https://github.com/blazorblueprintui/ui/pull/365))
- **BbDataGrid: "select all on this page" was additive** — In the paginated select-all menu, "select all on this page" now replaces the whole selection with just the current page instead of leaving other pages selected. ([#367](https://github.com/blazorblueprintui/ui/pull/367))

---

## 2026-06-08

### Fixed

- **BbCombobox & BbMultiSelect: keyboard focus lost after selecting** — Selecting an item in `BbCombobox`, or closing `BbMultiSelect` via Escape or its Close button, left keyboard focus on the now-unmounted popover content, so focus fell back to the page root and the next Tab resumed from the top of the page. Focus is now returned to the trigger on these intentional closes — extending the behavior added for Select/DropdownMenu/Popover — while click-outside still leaves focus where the user clicked. A new `RestoreFocusOnClose` parameter on `BbPopover` carries the consumer's focus-restore intent. ([#349](https://github.com/blazorblueprintui/ui/pull/349))
- **BbCollapsible & BbDropdownMenu: Space/Enter double-toggled the trigger** — Pressing Space or Enter on a `BbCollapsibleTrigger` (e.g. the docs "View Code" toggles) or a `BbDropdownMenuTrigger` opened then immediately closed it in a single press. The triggers render native `<button>` elements, which the browser already activates on Space/Enter by firing a click, but they also toggled in a keydown handler — so each press fired twice. The redundant keydown toggle was removed (Collapsible) or scoped to arrow keys only (DropdownMenu), so one press now performs exactly one toggle. ([#350](https://github.com/blazorblueprintui/ui/pull/350))

---

## 2026-06-06

### Added

- **BbCommandVirtualizedGroup: ItemsProvider for server-side lazy loading** — New `ItemsProvider` parameter (`CommandItemsProvider<TItem>`) lets the virtualized command group fetch only the slice currently in view on demand — with the active search delegated to the provider — instead of materializing the entire collection, so `EnableLazyLoading` now supports true server-side data. `Items` is no longer required when a provider is supplied. A demo example was added. ([#338](https://github.com/blazorblueprintui/ui/pull/338))
- **BbDataGridSelectColumn: CellClass and HeaderClass** — The selection (checkbox) column now accepts `CellClass` and `HeaderClass`, matching property columns, so it can adopt compact padding (e.g. `CellClass="p-1"`) instead of forcing a taller row than the rest of the grid. A "Compact Rows" demo example was added. ([#332](https://github.com/blazorblueprintui/ui/pull/332))
- **Render Modes guide** — New documentation guide, "Render Modes & Interactive Layouts," explaining why interactive components in a layout require an interactive render mode and how to combine per-page interactivity islands with static `HttpContext`-dependent pages, plus a README setup note. ([#339](https://github.com/blazorblueprintui/ui/pull/339))

### Fixed

- **BbCombobox: trigger showed placeholder for pre-bound values** — In compositional mode, when `Value` was bound before the dropdown was first opened, the combobox trigger displayed the placeholder instead of the selected item's text, because the item's text was only registered once the item mounted. The trigger now resolves its display text from a caller-supplied `SelectedItemText` parameter and from item registration, so pre-selected values render correctly on first paint. ([#337](https://github.com/blazorblueprintui/ui/pull/337))
- **Select, DropdownMenu, Popover: keyboard focus lost after closing** — Closing one of these overlays by an intentional action (pressing Escape or selecting an item) left keyboard focus on the now-unmounted content, so focus fell back to the page root and a subsequent Tab resumed from the top of the page. Focus is now returned to the trigger on intentional close; external dismissals (click-outside, Tab) deliberately leave focus where the user moved it. ([#336](https://github.com/blazorblueprintui/ui/issues/336))
- **BbCombobox: pre-bound value blank in compositional mode until opened** — Building on [#337](https://github.com/blazorblueprintui/ui/pull/337), compositional `BbComboboxItem` children now register their display text on initial render (via a hidden registration pass), so a value bound before the dropdown is first opened shows its label immediately on refresh instead of staying blank until the dropdown is opened and closed. ([#340](https://github.com/blazorblueprintui/ui/pull/340))
- **Nested overlays froze the page** — The body scroll lock shared by Dialog, Sheet, Drawer, and AlertDialog was not reference-counted, so closing a nested overlay could re-apply a stale "locked" state and leave the page unscrollable until a refresh. The lock is now reference-counted — the original scroll state is captured once on the first lock and restored only when the last overlay closes (with a guard against double-release). ([#329](https://github.com/blazorblueprintui/ui/pull/329))

---

## 2026-05-28

### Added

- **Font Awesome icon pack** — New `BlazorBlueprint.Icons.FontAwesome` package, joining the existing Lucide, Heroicons, and Feather icon packs. (PR [#333](https://github.com/blazorblueprintui/ui/pull/333), community contribution by [@djb-fnz](https://github.com/djb-fnz))

---

## 2026-05-27

### Added

- **BbDataView: ItemsProvider for on-demand data loading** — New `ItemsProvider` parameter (`DataViewItemsProvider<TItem>`) lets `BbDataView` fetch items asynchronously on demand — returning a `DataViewResult` for each requested range — instead of binding an entire in-memory collection, enabling server-side paging, filtering, and sorting. A demo example was added. (PR [#306](https://github.com/blazorblueprintui/ui/pull/306), community contribution by [@djb-fnz](https://github.com/djb-fnz))

---

## 2026-05-21

### Fixed

- **BbSidebarMenuButton: active item not highlighted on navigation** — When a sidebar menu button or sub-button used `Href` for routing, its `data-active` attribute stayed bound to the static `IsActive` parameter and never updated on navigation, so the active item received only `aria-current="page"` and not the accent background. `BbSidebarMenuButton` and `BbSidebarMenuSubButton` now detect the active route themselves — using the same matching rules as the `Match` parameter always implied — and drive `data-active`, `aria-current`, and styling from a single resolved state. ([#331](https://github.com/blazorblueprintui/ui/issues/331))
- **bb-no-animate: spinners frozen** — The global `bb-no-animate` switch disabled *all* CSS animations, including loading spinners — freezing them mid-rotation so they no longer conveyed ongoing work. The kill rule now exempts looping status indicators: `.animate-spin` (spinners) and `.animate-pulse` (skeletons) keep animating, while transitions and decorative entrance/exit animations (dropdowns, sheets, modals) are still disabled. Add the new `.bb-animate-keep` class to exempt any other element. ([#330](https://github.com/blazorblueprintui/ui/issues/330))

---

## 2026-05-14

### Added

- **BbFilterBuilder: full localization** — The `WHERE` label, the AND/OR logical operators, and all filter operator labels now resolve through `IBbLocalizer`, so they can be customized the same way as the rest of the component. New keys: `FilterBuilder.Where`, `FilterBuilder.OperatorAnd`/`OperatorOr`, `FilterBuilder.Operator{Name}` (e.g. `FilterBuilder.OperatorEquals`), and `OperatorGreaterThanDate`/`OperatorLessThanDate` for date-field variants. ([#319](https://github.com/blazorblueprintui/ui/issues/319))

### Fixed

- **BbToastProvider: empty container blocking clicks** — The toast container `<div>` is always rendered, even with zero toasts. As a fixed-position, full-height element pinned to the bottom-right corner, it silently blocked all mouse interaction in that region. Added `pointer-events-none` to the container so clicks pass through; individual toasts retain `pointer-events-auto` and stay fully interactive. ([#316](https://github.com/blazorblueprintui/ui/issues/316))

### Changed

- **Component CSS cascade layer** — Component CSS is now wrapped in a dedicated `@layer bb` cascade layer, declared as the strongest layer so authored component styles win against a consumer's `app.css` regardless of `<link>` order. The layer is scoped to BlazorBlueprint's *authored* styles only — Tailwind's bulk utility output stays in its native layers — so consumer Tailwind utilities (`grid-cols-*`, `col-span-*`, etc.) cascade normally and are not overridden. ([#308](https://github.com/blazorblueprintui/ui/issues/308), [#318](https://github.com/blazorblueprintui/ui/issues/318), [#314](https://github.com/blazorblueprintui/ui/issues/314))

---

## 2026-05-02

### Fixed

- **BbFilterBuilder: condition rows not wrapping on small screens** — Condition rows now wrap on narrow viewports instead of overflowing horizontally. ([#311](https://github.com/blazorblueprintui/ui/issues/311))
- **BbDataTable: unfinished column-filter placeholder** — Removed the non-functional Phase 2 column-filter placeholder from the DataTable toolbar. ([#309](https://github.com/blazorblueprintui/ui/issues/309))

---

## 2026-04-18

### Fixed

- **BbTabs: AdditionalAttributes not forwarded** — `BbTabs` now forwards `AdditionalAttributes` to the primitive root element, so attributes like `class`, `id`, and `data-*` applied to the component reach the rendered DOM. ([#293](https://github.com/blazorblueprintui/ui/issues/293))

---

## 2026-04-10

### Fixed

- **BbFormFieldCombobox: search filter bypassed with wrapper** — When `BbFormFieldCombobox` wrapped `BbCombobox`, the form-field wrapper always wired a `SearchQueryChanged` handler, flipping the combobox into external-filtering mode and bypassing its internal text filter. The wrapper now only forwards search handling when the consumer opts into external filtering. ([#296](https://github.com/blazorblueprintui/ui/issues/296))

---

## 2026-04-07

### Added

- **BbComboboxGroup: grouped items support** — New `BbComboboxGroup` component for organizing combobox items under labeled sections in compositional mode. Groups automatically hide when search filters out all their items. Label styling is customizable via `LabelClass` parameter.

---

## 2026-04-06

### Fixed

- **README: missing setup code** — Added missing out-of-box setup code to README. (PR [#290](https://github.com/blazorblueprintui/ui/pull/290), community contribution by [@mxmissile](https://github.com/mxmissile))

---

## 2026-04-03

### Added

- **BbCommandDialog: SearchQueryChanged and FilterFunction parameters** — Forwarded `SearchQueryChanged` and `FilterFunction` from the inner `BbCommand` to `BbCommandDialog`, allowing dialog consumers to react to search query changes and provide custom filtering logic.

---

## 2026-04-01

### Fixed

- **BbFormFieldSelect: label click opening dropdown** — The `For` attribute on the field label created a native HTML `<label for>` → `<button id>` association that forwarded clicks to the select trigger, causing the dropdown to open on label click and select-all on a second click. Removed the association to match `BbFormFieldCombobox` and `BbFormFieldMultiSelect` behavior.
- **BbSelect: dropdown not scrolling to active item** — `scrollIntoContainerView` was setting `scrollTop` on the listbox container (`overflow-hidden`) instead of the actual scrollable inner div (`overflow-auto`). Added scroll parent resolution so scroll operations target the correct element. Affects all components using Select: Calendar month/year pickers, FormFieldSelect, DataGridColumnFilter, FilterBuilder, PaginationPageSizeSelector, and TabsList.
- **BbResizablePanel, BbAspectRatio: culture-sensitive decimal separator breaking CSS** — Locales using `,` as the decimal separator (e.g., `it-IT`) produced invalid CSS values like `33,3%` instead of `33.3%`. All double-to-CSS formatting now uses `CultureInfo.InvariantCulture`. ([#276](https://github.com/blazorblueprintui/ui/issues/276))
- **Border-radius: calculation inconsistency with shadcn/ui docs** — Switched `--radius-md` and `--radius-sm` from subtraction-based (`- 2px` / `- 4px`) to factor-based (`* 0.8` / `* 0.6`) calculation, matching the official shadcn/ui Tailwind v4 documentation. ([#275](https://github.com/blazorblueprintui/ui/issues/275))

---

## 2026-03-31

### Fixed

- **BbTagInput: stale UI after tag removal** — `ShouldRender()` did not track tag collection changes, so removing a tag only updated the bound state without re-rendering. The component now tracks tag count to trigger re-renders correctly. ([#279](https://github.com/blazorblueprintui/ui/issues/279))

---

## 2026-03-30

### Changed

- **Lucide Icons: updated icon set** — Updated from 1,665 to 1,753 icons (88 new icons added).

---

## 2026-03-26

### Added

- **Required parameter expansion** — Added `Required` parameter to 10 base components (`BbSelect`, `BbNativeSelect`, `BbCombobox`, `BbDatePicker`, `BbTimePicker`, `BbInputOTP`, `BbColorPicker`, `BbFileUpload`, `BbCheckbox`, `BbRadioGroup`) and 9 FormField wrappers (`BbFormFieldSelect`, `BbFormFieldCombobox`, `BbFormFieldDatePicker`, `BbFormFieldTimePicker`, `BbFormFieldInputOTP`, `BbFormFieldCheckbox`, `BbFormFieldRadioGroup`, `BbFormFieldFileUpload`, `BbFormFieldNativeSelect`). Native elements use the HTML `required` attribute; ARIA-based triggers use `aria-required`; `BbCheckbox` and `BbRadioGroup` pass `Required` through to their Primitives.
- **Select Primitive: Required parameter** — Added `Required` parameter to the headless `BbSelect` Primitive, flowing through `SelectContext` to render `aria-required` on `BbSelectTrigger`. The Components layer `BbSelect` now passes `Required` to the Primitive instead of setting `aria-required` manually.

### Changed

- **BbCheckbox: explicit Required parameter** — `BbCheckbox` no longer infers `aria-required` from `CheckedExpression` binding. Consumers must set `Required="true"` explicitly.

---

## 2026-03-25

### Added

- **Sidebar: CSS custom property theming** — Replaced hardcoded Tailwind layout classes with ~70 CSS custom properties across 12 sidebar components (`BbSidebarMenuButton`, `BbSidebarGroup`, `BbSidebarGroupLabel`, `BbSidebarMenu`, `BbSidebarHeader`, `BbSidebarFooter`, `BbSidebarContent`, `BbSidebarHeaderContent`, `BbSidebarMenuSubButton`, `BbSidebarMenuBadge`, `BbSidebarMenuItem`, `BbSidebarMenuSub`). Consumers can now theme sidebar padding, gap, font-size, line-height, border-radius, height, icon-size, active state styling, and badge appearance by setting variables on `:root` — no `!important` or specificity battles needed. Added `data-sidebar` attributes to 10 components that were missing them, and `data-size` attributes to `BbSidebarMenuButton` and `BbSidebarMenuSubButton` for size variant CSS targeting. Collapsible icon-mode overrides preserved via CSS rules. Zero breaking changes — all defaults match previous hardcoded values.
- **BbSidebarMenuButton: `OnClick` EventCallback** — New `OnClick` parameter for custom click handling (e.g. programmatic sidebar toggle). Fires after the existing collapsible toggle logic.

### Fixed

- **Sidebar: `data-active` attribute rendering** — Fixed boolean `IsActive` rendering as `"True"` (capital T from C# `bool.ToString()`) instead of `"true"` (lowercase), which caused CSS `[data-active="true"]` selectors to never match. Affected `BbSidebarMenuButton` and `BbSidebarMenuSubButton`.
- **Sidebar: size variant classes not applying** — Fixed `BbSidebarMenuButton` size switch checking `"small"`/`"large"` strings while `ToValue()` returns `"sm"`/`"lg"`. Size variants now work correctly via CSS variable rules keyed on `data-size`.

---

## 2026-03-23

### Added

- **Theme system: ThemeService, BbThemeSwitcher, and BbDarkModeToggle** — Added a complete, opt-in theme system to the Components library. `ThemeService` manages dark mode, base color (Zinc, Slate, Stone, Gray, Neutral), primary accent color (17 options), and border radius — with localStorage persistence and OS color scheme detection. `BbThemeSwitcher` is a popover panel with a color grid, radius picker, and light/dark mode toggle matching the shadcn/ui website design. `BbDarkModeToggle` is a standalone button that toggles dark mode with customizable icons (via `LightIcon`/`DarkIcon` RenderFragments), optional label, and configurable button variant/size. Both components auto-initialize on first render — no manual setup needed. Ships `themes.css` with 5 base color palettes and 17 primary color overrides using data-attribute selectors, and a CSP-compliant JS module (no `eval`). Theme options configurable via `AddBlazorBlueprintComponents(configureTheme: ...)`.
- **ChartTooltip: AppendToBody parameter** — Added `AppendToBody` parameter to `BbChartTooltip` that maps to ECharts' `tooltip.appendToBody`, preventing tooltip clipping by parent elements with `overflow: hidden`.
- **DataView: GridColumnMinWidth parameter** — Added `GridColumnMinWidth` parameter to `BbDataView` for adaptive auto-fill grid layouts using CSS `repeat(auto-fill, minmax(value, 1fr))` instead of fixed breakpoint columns.
- **DataGrid enhancements** — Added `OverscanCount` parameter (configurable virtualization buffer, was hardcoded to 5), `Striped` and `StripeClass` parameters for alternating row backgrounds, `TableContainerClass` for styling the inner scrollable container, and mobile-responsive pagination (page size selector and first/last buttons hidden on small screens).
- **Menubar and NavigationMenu headless primitives** — Extracted headless primitive layers into `BlazorBlueprint.Primitives.Menubar` (8 components: BbMenubar, BbMenubarMenu, BbMenubarTrigger, BbMenubarContent, BbMenubarItem, BbMenubarCheckboxItem, BbMenubarLabel, BbMenubarSeparator) and `BlazorBlueprint.Primitives.NavigationMenu` (6 components: BbNavigationMenu, BbNavigationMenuItem, BbNavigationMenuTrigger, BbNavigationMenuContent, BbNavigationMenuList, BbNavigationMenuLink). Components layer refactored to wrap primitives with Tailwind styling. Added demo pages for both primitives with sidebar and index page entries.
- **DataGrid: server-side virtual scroll** — When both `Virtualize="true"` and `ItemsProvider` are set, Blazor's native `<Virtualize>` component drives data requests on demand as the user scrolls, fetching only the visible rows plus overscan from the server. Adds `VirtualScrollHeight` parameter (default `"400px"`) for the scroll container. Pagination is automatically hidden in this mode. Sort and filter changes trigger a full refresh via `RefreshDataAsync()`. Grouped/hierarchy mode is not supported with virtual provider.
- **DataGrid: global search** — Added `ShowSearch` parameter that renders a debounced search input above the grid, filtering across all columns with `Filterable=true` using case-insensitive string matching. Searches both formatted values (e.g., `$113,876`) and raw values (e.g., `113876`). For server-side grids, search text is passed via `DataGridRequest.SearchText`. Additional parameters: `SearchText` (two-way bindable), `SearchTextChanged`, `SearchPlaceholder`, and `SearchDebounceMs` (default 300ms). Search resets pagination to page 1.

### Fixed

- **Menubar: focus behaviour** — Reverted `initialFocus` to `"first"` for correct keyboard navigation.

---

## 2026-03-22

### Added

- **DataGrid: detail rows with column-aligned expansion** — Added `DetailRows` RenderFragment on `BbDataGridExpandColumn` for rendering expanded child items as proper table rows that align with the parent grid's column structure. New `BbDataGridDetailRow` component renders each child item using the grid's column templates, and `BbDataGridDetailHeader` renders an optional section label. Both accept a `Class` parameter for custom styling.

### Fixed

- **FilterBuilder: DateTime field comparisons ignoring time component** — Fixed `FilterFieldType.DateTime` (and `Date`) comparison operators (Equals, NotEquals, GreaterThan, LessThan, Between) treating the selected date as an exact midnight timestamp instead of the entire day. Entries with non-midnight times were incorrectly included or excluded.

---

## 2026-03-21

### Added

- **Infinite scroll for selection components** — Added `OnLoadMore`, `IsLoading`, and `EndOfListMessage` parameters to `BbCombobox`, `BbSelect`, `BbMultiSelect`, and their FormField variants (`BbFormFieldCombobox`, `BbFormFieldSelect`, `BbFormFieldMultiSelect`). Enables loading large datasets in batches as the user scrolls, with a loading spinner and optional end-of-list message. Works with both Options mode and compositional (ChildContent) mode.
- **`SearchQueryChanged` for MultiSelect** — Added `SearchQueryChanged` callback to `BbMultiSelect` and `BbFormFieldMultiSelect` for external/async search filtering (same pattern as Combobox). When set, bypasses internal text filter so the consumer controls displayed items.
- **Missing parameter passthrough on FormFieldCombobox** — Added `SearchQuery`, `SearchQueryChanged`, `OnLoadMore`, `IsLoading`, `EndOfListMessage`, and `ActiveClass` parameters that were not being passed through to the inner Combobox.
- **Infinite scroll demos** — Added Options and Compositional mode demos with country flag listings (loading 20 at a time) to Combobox, Select, MultiSelect, FormFieldCombobox, FormFieldSelect, and FormFieldMultiSelect demo pages, with matching code example files.
- **DataGrid: virtualization for hierarchy mode** — When `Virtualize="true"`, hierarchy and grouped render items now use the `<Virtualize>` component, so only visible rows are in the DOM regardless of total count.
- **DataGrid: `HierarchyLargeDatasetThreshold` parameter** — Item count threshold (default 500) above which hierarchy filtering automatically uses `ShowMatchedOnly` instead of `ShowMatchedSubtree` to prevent rendering thousands of subtree context rows. Set to 0 to disable.
- **`HierarchyManager.Count` and `GetAllItems()`** — New public members for efficient item count and iteration without a full tree flatten.
- **Virtualized large org chart demo** — 4,200-employee hierarchy demo with DiceBear avatars, FilterBuilder, and virtualization enabled.

### Fixed

- **FormFieldCombobox: search input clearing on type** — Fixed a bug where typing in the search input of `BbFormFieldCombobox` would clear after each keystroke. The `SearchQueryChanged` callback was passed directly to the inner Combobox, so when the consumer's handler triggered a re-render, FormFieldCombobox pushed its stale empty `SearchQuery` back down.
- **Combobox/MultiSelect: "No results found" not showing with external filtering** — Fixed `CommandContext.HasVisibleItems()` incorrectly returning `true` when external filtering was active and no items matched. Also fixed `CommandContext.UnregisterItem()` not calling `NotifyStateChanged()`, preventing `BbCommandEmpty` from re-evaluating after items were removed.
- **MultiSelect: space key blocked in search input** — Fixed the JS keyboard handler intercepting the space key even when no list item was focused, preventing users from typing spaces in the search input.
- **MultiSelect: selected item badges showing ID instead of display text** — Added a display text cache so badge text survives when the selected item is no longer in the current Options page after async filtering reloads.
- **Select: infinite scroll not triggering** — Fixed the `@onscroll` handler being on the inner padding div while scrolling occurred on the outer Primitives div. Restructured so the inner div owns both the scroll handler and the `overflow-auto` style.
- **DataGrid: hierarchy filter expanding entire tree with no-op filters** — Fixed auto-expansion logic running when the filter predicate matches every item (e.g., incomplete FilterBuilder condition with no value entered). Now skips expansion when the filter is non-selective.
- **DataGrid: filtered hierarchy pagination rendering thousands of rows on one page** — When filtering in hierarchy mode, pagination now counts visible rows instead of only root items, preventing a single root with thousands of expanded descendants from all rendering on one page.

### Changed

- **Moved `isNearBottom` JS utility to Primitives** — Moved the scroll-near-bottom detection function from `Components/js/data-view.js` to `Primitives/js/primitives/element-utils.js` so it's available at the Primitives layer for reuse across Select, Combobox, and MultiSelect. Deleted the now-empty `data-view.js`.

---

## 2026-03-20

### Fixed

- **FormFieldSelect: dropdown reopening on second trigger click** — Fixed a bug where clicking the `BbFormFieldSelect` trigger a second time (to close the dropdown) caused it to close and immediately reopen in a degraded state (all items highlighted, dropdown narrower than trigger). The root cause was the custom `id` attribute (used for label association) overriding the context-generated trigger ID, causing the click-outside handler to not recognize the trigger as an excluded element.

---

## 2026-03-19

### Added

- **BbFileUpload: ClearFiles() method** (#249) — Added a public `ClearFiles()` method to `BbFileUpload` and `BbFormFieldFileUpload` that programmatically clears all selected files, validation errors, and resets the native file input. Consumers capture a `@ref` and call `ClearFiles()` from any trigger.

### Changed

- **TailwindMerge: replaced custom implementation with TailwindMerge.NET** — Removed the 1,287-line custom `TailwindMerge` class and adopted the [TailwindMerge.NET](https://github.com/nicoll-douglas/tailwind-merge-net) v1.3.0 NuGet package. This eliminates ongoing maintenance burden, provides better arbitrary value handling (fixing issue #253 where arbitrary font sizes like `text-[.5rem]` incorrectly conflicted with text color utilities), and supports Tailwind CSS v4 through v4.2. CSS injection validation is preserved as defense-in-depth.

### Fixed

- **TailwindMerge: arbitrary non-color values no longer conflict with text color** (#253) — Arbitrary values like `text-[.5rem]`, `text-[calc(1rem+2px)]` are correctly recognized as font-size (not color), so they no longer strip `text-white` or other color classes.

---

## 2026-03-17

### Added

- **BbSortable Primitive** (`BlazorBlueprint.Primitives.Sortable`) — New headless drag-and-drop sortable primitive powered by SortableJS. Handles all JS interop lifecycle (init, destroy, re-init on parameter changes), ARIA live announcements, `@key`-based Blazor diffing, and `IAsyncDisposable` cleanup. Supports within-list reorder, connected multi-list transfers, drag handles, and configurable group/pull/put/sort/filter options.
- **BbSortable Component** (`BlazorBlueprint.Components`) — Styled wrapper over the Sortable primitive adding `SortableLayout` enum (`List`/`Grid`) with pre-built Tailwind CSS layout classes and `Class` parameter for customization.
- **Sortable demo pages** — Component demo at `/components/sortable` (basic list, drag handle, connected lists, grid, Kanban board) and Primitive demo at `/primitives/sortable` (basic, handle, connected lists).
- **FormField wrappers (12 new components)** — High-level form field components that compose underlying controls with `BbField`, `BbFieldLabel`, `BbFieldDescription`, and `BbFieldError` for ready-to-use form fields with label association, helper text, error messages, and EditForm integration:
  - `BbFormFieldTextarea`, `BbFormFieldDatePicker`, `BbFormFieldTimePicker`, `BbFormFieldNumericInput`, `BbFormFieldNativeSelect` (full ARIA/EditForm wiring)
  - `BbFormFieldCurrencyInput`, `BbFormFieldMaskedInput`, `BbFormFieldInputOTP`, `BbFormFieldTagInput` (EditForm wiring via ValueExpression/TagsExpression)
  - `BbFormFieldDateRangePicker`, `BbFormFieldCheckboxGroup`, `BbFormFieldFileUpload` (label/helper/error layout with manual ErrorText validation)
- **FormField demo pages** — Demo pages with interactive examples, code snippets, and API references for all 12 new FormField components, plus sidebar navigation entries.

---

## 2026-03-12

### Added

- **BbDateRangePicker: Customizable Presets** — New `Presets` parameter accepts `IReadOnlyList<DateRangeQuickPick>` to override the default quick-pick list. Supports built-in presets (with automatic localization via implicit conversion from `DateRangePreset`) and fully custom entries via `DateRangeQuickPick.Custom(label, rangeFactory)`. Desktop sidebar scrolls when many presets are provided. Mobile view uses a native select dropdown instead of a horizontal scroll strip.

### Fixed

- **BbNativeSelect** — Fix placeholder not displaying for value types and chevron icon not rendering. Moved SVG chevron from Tailwind arbitrary-value classes to CSS for Tailwind v4 compatibility. Fixed `Convert.ChangeType` failing silently for nullable `TValue` types.
- **BbSidebarProvider** — Add missing `bg-sidebar` background class to the provider wrapper when using the `Inset` variant, so the inset content area renders with proper visual contrast. (#239)

---

## 2026-03-11

### Added

- **Localization: IBbLocalizer Interface** — New `IBbLocalizer` interface and `DefaultBbLocalizer` with English defaults for all 189 component chrome strings. Components use string-key lookup (e.g., `Localizer["DataGrid.Loading"]`) with `string.Format` for parameterized strings. Consumers can subclass `DefaultBbLocalizer` to integrate with `IStringLocalizer<T>` and `.resx` resource files. Calendar, DatePicker, DateRangePicker, and NumericInput automatically adapt to `CultureInfo.CurrentCulture`.
- **BbDateRangePicker** — Changed visibility of the `Clear` method to public. (#216)

### Fixed

- **DataGrid** — Fix column filtering for nullable types and empty result visibility. (#204)
- **Textarea** — Correct `UpdateTiming.OnChange` documentation to not mention Enter key. (#231)
- **InputOtp** — Prevent invalid characters based on `InputMode`. (#223)

---

## 2026-03-10

### Added

- **DataGrid: Hierarchical Tree Data** — Support for hierarchical/tree data rendering in the DataGrid with cascading hierarchy selection and file explorer demo. (#221, #224)
- **Filtering: InLast/InNext Date Filters** — Added Hours, Minutes, and Seconds period options to InLast/InNext date filters. (#227)

### Fixed

- **DataGrid** — Yield keyboard navigation to interactive children inside grid cells. (#226)
- **Components** — Allow parent re-renders to cascade through remaining optimized components. (#225)

---

## 2026-03-09

### Fixed

- **TailwindMerge** — Comprehensive rewrite of class conflict resolution. Adds variant-scoped conflicts (e.g., `md:p-4` and `lg:p-4` no longer conflict), shorthand-to-longhand resolution (`p-4` removed when `px-2 py-2` follow), semantic color support (`text-muted-foreground`, `bg-primary/90`), important modifier (`!`) priority, negative values, arbitrary values (`p-[14px]`), 40+ new utility groups, O(1) color prefix lookups, data-driven non-color value disambiguation, bounded cache with eviction, and dictionary-based ungrouped class deduplication.

---

## 2026-03-08

### Added

- **DialogService: Alert, Prompt & Custom Component Dialogs** — New dialog types via `DialogService` with `AlertAsync()`, `PromptAsync()`, and `OpenAsync<T>()` methods. Includes `DialogData<TResult>` base class for strongly-typed results, `DialogOptions`/`DialogOpenOptions` for sizing and behavior, escape key handling, focus trapping, scroll lock, and proper ARIA roles (`alertdialog`/`dialog`). (#207)
- **7 New Headless Primitives** — Added Separator, Toggle, ToggleGroup, Progress, AlertDialog, Slider, and ContextMenu primitives with full accessibility, keyboard navigation, and ARIA support. Refactored 18 component files to delegate behavior to the new primitives layer. (#217)

### Fixed

- **Primitives** — Checkbox spacebar toggle regression, context menu re-open positioning, context menu keyboard nav on re-open, toggle group focus visibility, select displaying value instead of text on initial load. (#217)
- **Primitives** — Popover role changed to `dialog`, HoverCard trigger keyboard focusability, DropdownMenu aria-labelledby, Switch Enter key removed per WAI-ARIA, Checkbox/RadioGroup Required parameter added. (#217)

---

## 2026-03-07

### Fixed

- **BbDataGrid** — Respect initial `Visible` property on columns during initialization. (#205)

---

## 2026-03-06

### Fixed

- **BbDashboardGrid** — Ensure proper widget position updates during compact mode.
- **BbDashboardGrid** — Grid layout fixes and fixed cell size support.
- **Container Components** — Allow parent re-renders to cascade through container components.

---

## 2026-03-05

### Added

- **BbDataGrid: Row Grouping** — Collapsible row groups with aggregate functions (Count, Sum, Average, Min, Max) and custom group header templates. Groups by column via `GroupBy` parameter with `GroupHeaderTemplate` for full customization.
- **BbDashboardGrid** — Drag-and-drop, resizable widget layout for composing dashboards. Built on CSS Grid with responsive breakpoints, state persistence, and full keyboard accessibility.
  - Drag widgets to reorder with collision detection and local displacement.
  - Resize from all corners and edges with configurable min/max span constraints.
  - Responsive breakpoints at `MediumBreakpoint` (1024px) and `SmallBreakpoint` (768px) with independent column counts.
  - CSS mask-based `Squares` background pattern that auto-hides when `Editable` is `false`.
  - State persistence via `@bind-State` with `Save()`/`Restore()` and `GetConfig()` for full layout serialization.
  - Loading state with `BbSkeleton`, empty state with `BbEmpty` and optional `OnAddWidget` callback.
  - Remove widget button (trash icon) visible on hover in edit mode via `OnRemove` callback.
  - `BbDashboardWidgetHeader`, `BbDashboardWidgetContent` sub-components for custom widget styling.
  - Keyboard navigation: arrow keys to move, Shift+arrows to resize, Escape to cancel.
  - Comprehensive demo page with 14 interactive examples and View Code sections.

### Fixed

- **BbDataGrid: Cell border rendering** — Fixed two issues preventing user-applied borders (e.g. `CellClass="border-r border-border"`) from rendering:
  - `TailwindMerge` incorrectly classified bare border-side utilities like `border-r` as border-color, dropping them during class merging.
  - `position: relative` permanently set on body `<tr>` rows triggered a Chromium bug that hides cell borders under `border-collapse: collapse`. Moved to `:focus`-only.

---

## 2026-03-04

### Added

- **BbDataGrid: Per-Column Filtering** — Filter icon on column headers opens a popover with operator dropdown and type-aware value inputs (text, number, date range, enum multi-select, boolean). Auto-infers filter type from `PropertyColumn<TProp>`; `TemplateColumn` supports explicit `FilterBy`/`FilterType`. Works with `IQueryable`, `IEnumerable`, and `ItemsProvider` data sources.
- **BbDataGrid: Row Click & Context Menu** — `OnRowClick` callback and `RowContextMenu` render fragment. Capture-phase click interceptor prevents interactive elements (buttons, links, inputs) inside cells from triggering row click/selection.
- **BbDataGrid: ItemKey** — `ItemKey` parameter for stable row identity tracking.
- **BbFilterBuilder: Customizable Button Text** — `ApplyButtonText` and `ClearButtonText` parameters for localizable filter builder buttons.

### Fixed

- **BbColorPicker**: WASM drag jitter — moved pointer event handling to native JS interop (`color-picker.js`) with `setPointerCapture`, eliminating dropped events during fast cursor movement.
- **BbSidebarProvider**: WASM sluggishness — set `IsFixed="true"` on `CascadingValue` to prevent unnecessary parameter tree walks.
- **BbCollapsible**: Added `ShouldRender` guard to prevent unchanged collapsible sections from re-rendering when a sibling toggles.
- **BbCombobox**: Set `IsFixed="true"` on `CascadingValue` elements and added `ShouldRender` guard to skip redundant re-renders.
- **BbMultiSelect**: Set `IsFixed="true"` on `CascadingValue` elements to eliminate unnecessary parameter tree walks.
- **BbDropdownMenuContent** (Primitives): Set `IsFixed="true"` on `CascadingValue` elements.
- **BbDropdownMenuContent** (Components): Changed `ForceMount` default from `true` to `false` so menu content only exists in the DOM when open.
- **BbPopoverContent**: Exposed `ForceMount` parameter (was hardcoded `true`), default `false`.
- **BbTimePicker**: Added `ShouldRender` guard and made `ScrollButtonClass` static.
- **BbTreeItem** (Primitives): Set `IsFixed="true"` on `CascadingValue`.

---

## 2026-03-02

### Added

- **BbDynamicForm** — Schema-driven form rendering component that generates forms from JSON Schema definitions.
  - `Text`, `Number`, `Date`, `DateTime`, `Boolean`, `Enum`, and `File` field types with automatic input rendering.
  - Inline validation with per-field error display.
  - Horizontal, inline, and vertical layouts with configurable `LabelWidth`.
  - Hidden field values are automatically cleared when fields become invisible.
  - Text/value pairs via JSON Schema `oneOf` for select-style fields.
  - Demo page with field type gallery and interactive examples.
- **BbDataGrid: Expandable Rows** — `BbDataGridExpandColumn` and `DetailTemplate` for parent-child row expansion via chevron toggle button (non-virtualized path only).
  - New `ExpandedRowState<TData>` primitive for HashSet-based expansion tracking, integrated into `DataGridState` (transient, not persisted).
  - `OnRowExpand` and `OnRowCollapse` event callbacks.
  - Demo sections for basic expandable rows and nested subtask table pattern.
- **BbDataGrid: CascadingTypeParameter** — `TData` now cascades from `BbDataGrid` so single-type-param children (`SelectColumn`, `ExpandColumn`, `TemplateColumn`) can omit the type parameter.

### Fixed

- **BbSelect**: Performance — set `ForceMount=false` on portal so items only exist in the DOM when the dropdown is open; set `IsFixed=true` on cascading context to eliminate redundant notifications; added `ShouldRender` gate and cached attributes/CSS constants on `BbSelectItem`.
- **BbSelect**: Checkmark overlapping text in narrow dropdowns — replaced absolute-positioned checkmark with flex layout so text truncates gracefully.
- **BbCalendar**: Year picker now respects `MinDate`/`MaxDate` as year range bounds.
- **BbDateRangePicker**: Performance — added `ShouldRender`, cached week/day-name collections and pre-computed CSS constants, guarded `OnParametersSet` against redundant syncs.
- **BbTreeView**: Optimized `TreeViewContext` with parent-to-children index reducing `GetPosInSet`/`GetSetSize`/`HasChildren` from O(N²) to O(N) lookups.
- **BbTreeView**: Fixed roving tabindex — focused node now tracked in context so keyboard navigation and re-renders preserve correct focus.
- **BbTreeView**: `OnCheckedChanged` callback was declared but never fired — now routed through `CheckedValuesChanged` handler.
- **BbTreeView**: Interactive elements (buttons, links, inputs) inside `ActionsTemplate` are no longer intercepted by tree keyboard/click handlers.
- **BbTreeView**: Stale `.bb-tree-drop-target` CSS classes during drag-and-drop are now cleared at the start of each indicator update.
- **BbDataGrid**: Z-index stacking conflict when `StickyHeader` + pinned columns caused row checkboxes to render above the header checkbox.
- **BbDataGrid**: Selected row background not rendering on select/expand column cells.
- **BbDataGrid**: Text overflow in pinned column grids — `overflow-hidden` now applied to all cells when `table-fixed` layout is active, not only when `Resizable` is set.

---

## 2026-03-01

### Added

- **BbFilterBuilder** — Visual query builder for constructing data filter expressions with AND/OR logic, nested groups, and type-aware value inputs.
  - `Text`, `Number`, `Date`, `DateTime`, `Boolean`, and `Enum` field types with automatic operator selection and value input rendering (text input, numeric input, date picker, date range picker, multi-select, etc.).
  - Filter evaluation via `ToFunc<T>()` for client-side LINQ-to-Objects, `ToExpression<T>()` for server-side EF Core/IQueryable queries, and `ToJson()`/`FromJson()` for serialization.
  - Configurable `MaxDepth`, `MaxConditions`, `ShowApplyButton` with debounced auto-apply, and `Compact` layout mode.
  - Demo page with 7 interactive examples and View Code blocks.
- **BbFormWizard** — Multi-step form wizard component with `BbWizardStep` composition for defining steps.
  - Horizontal and vertical step indicator layouts with visual step states (pending, active, completed, invalid).
  - Per-step validation via `FieldNames` (EditContext integration) or custom `Validator` callbacks.
  - `RetainStepState` parameter (default `true`) — when `false`, navigating backward clears forward step state and resets model data via reflection.
  - Optional/skippable steps with a built-in Skip button for steps marked `IsOptional`.
  - Disabled step support — disabled steps are skipped during navigation.
  - Controlled (`@bind-CurrentStep`) and uncontrolled usage modes.
  - Custom navigation via `NavigationTemplate`, or customizable button labels (`BackLabel`, `NextLabel`, `CompleteLabel`).
  - `OnComplete` and `OnStepChanged` event callbacks.
  - Demo page with 8 interactive examples and View Code blocks.
- **BbDataGrid** — Enterprise-grade DataGrid component (headless primitives + styled layer) with full feature set.
  - `BbDataGridPropertyColumn`, `BbDataGridTemplateColumn`, `BbDataGridSelectColumn` for declarative column definitions.
  - Multi-column sorting with 3-state cycle (ascending → descending → none) and IQueryable LINQ expression composition.
  - Pagination with configurable page sizes and page navigation.
  - Row selection (None, Single, Multiple) with select-all/clear-all dropdown.
  - Row virtualization via `Virtualize` parameter for large datasets.
  - Async data loading via `ItemsProvider` delegate.
  - Column resize (drag handles), reorder (drag-and-drop), and visibility toggle (`BbDataGridColumnVisibility`).
  - Declarative column pinning (`ColumnPinning.Left`/`Right`) with CSS `position: sticky`.
  - `HeaderTemplate` on `TemplateColumn` for custom header rendering.
  - `CellClass`, `HeaderClass`, `RowClass` parameters for per-column and per-row conditional styling.
  - `NoWrap` column property for text truncation with ellipsis on overflow.
  - State persistence via `DataGridState<T>.Save()`/`Restore()`/`Reset()` with version tracking.
  - `@bind-State` two-way binding for controlled state management.
  - Full keyboard navigation and ARIA attributes.
  - Demo page with 16 interactive examples.
- **BbTreeView** — Hierarchical data display component (`BbTreeView` + `BbTreeItem`) with keyboard navigation and ARIA attributes.
  - Three data binding modes: declarative markup, nested objects via `ChildrenProperty`, and flat data with `ParentField`.
  - Primitives layer: headless tree with context-based state management, expand/collapse, single/multi selection, and keyboard navigation via JS interop.
  - Components layer: styled tree with Tailwind CSS, Lucide icons, badges, search/filter with auto-expand, lazy loading with caching, tri-state checkboxes with parent/child cascade, and drag-and-drop reordering.
  - `ExpandOnClick` parameter — toggles expand/collapse when clicking a parent node, not just the chevron.
  - ARIA roles (`tree`/`treeitem`), `aria-expanded`, `aria-selected`, `aria-checked` attributes.
  - Demo page with 12+ interactive examples covering all features.
- **BbInputOTP** — Added `Mask` parameter to hide entered values with asterisks (`*`), and `InputOTPInputMode` enum (`Numbers`, `Letters`, `LettersAndNumbers`) via the `InputMode` parameter to control accepted character types.

### Changed

- **BbDataView** — Refined `ListTemplate`/`GridTemplate` split, 3-state sort cycle, `ToolbarActions` slot, `GridClass`/`ListClass` customization. Removed `BbDataViewHeader` and `BbDataViewFooter` in favor of direct composition.

### Fixed

- **BbDataGrid**: Pinned column hover bleed-through fixed with opaque `bg-muted` background.
- **BbDataGrid**: Pinned columns now receive selection background highlight.
- **BbDataGrid**: `ShouldRender` now tracks `IsLoading` parameter changes.

---

## 2026-02-28

### Added

- **6 new ECharts chart types** with full declarative composition API:
  - `BbChart` (Composite) — mix any series types (line, bar, area, etc.) in a single chart.
  - `BbScatterChart` + `BbScatter` — scatter/bubble plots with optional variable symbol sizes via `SymbolSizeKey`.
  - `BbCandlestickChart` + `BbCandlestick` — financial OHLC candlestick charts with configurable `BullColor`/`BearColor`.
  - `BbHeatmapChart` + `BbHeatmap` + `BbVisualMap` — color-coded grid visualizations with gradient mapping.
  - `BbGaugeChart` + `BbGauge` — speedometer-style gauges with progress arcs, pointers, and value display.
  - `BbFunnelChart` + `BbFunnel` — funnel/pipeline visualizations with sort, alignment, and gap controls.
- `DataKey` and `Scale` parameters on `BbYAxis` — enables category axis data binding and auto-fitted value ranges.

### Fixed

- `BbDropdownMenu`, `BbMenubar`, and `BbNavigationMenuLink`: keyboard navigation now correctly highlights individual items instead of the parent container when using `Href` links. Removed the overly broad `[role="menu"] div:has(> a:focus)` CSS rule and added a `focusMenuItem` helper in `menu-keyboard.js` with a tabindex fallback for reliable anchor focus (#162).
- `BbDialogContent` and `BbSheetContent`: clicking the backdrop overlay could not be disabled — added `CloseOnOverlayClick` parameter (default: `true`) to surface control that was already present on the underlying `BbDialogOverlay`/`BbSheetOverlay` primitives but never wired up (#165).
- `BbAlertDialogContent`: clicking the backdrop overlay incorrectly closed the dialog despite `role="alertdialog"` semantics requiring explicit acknowledgement via an action button. `CloseOnClick="false"` is now hardcoded on the overlay (#165).
- `BbSheet`: the `Modal` parameter was declared and documented but never stored in `SheetContext`, so setting `Modal="false"` had no effect — the sheet always closed on overlay click and Escape key press. `Modal` is now synced into context and respected by both `BbSheetOverlay` (overlay click) and `BbSheetContent` (Escape key).

---

## 2026-02-26

### Added

- New **`BbDataView`** component — flexible data presentation with list/grid layout toggle, column definitions via `BbDataViewColumn`, custom templates via `BbDataViewListTemplate` and `BbDataViewGridTemplate`, built-in filtering and sorting, pagination, infinite scroll, a `ToolbarActions` slot for custom toolbar content, and a `ScrollHeight` parameter for fixed-height viewports (#161).
- `SearchQuery` and `SearchQueryChanged` parameters on `BbCombobox` — exposes the current search string as a two-way bindable parameter, enabling external async filtering so consumers can reload options from an API on each keystroke (#159).
- Paste support on `BbInputOTP` — clipboard paste now fills OTP slots via JS interop (`input-otp.js`) using a `[JSInvokable]` `OnPasteJs` handler (#156).

---

## 2026-02-22

### Internal

- Added `CONTRIBUTING.md` with contributor guidelines.

---

## 2026-02-20

### Added

- Component animations powered by **tw-animate-css** — smooth enter/exit animations for 17 overlay and interactive components using `data-state` attribute toggling and Tailwind utility classes (`animate-in`, `animate-out`, `fade-in-0`, `zoom-in-95`, `slide-in-from-*`, etc.).
- `bb-no-animate` global CSS class — add to `<html>` to disable all animations and transitions site-wide, including portaled content.
- `prefers-reduced-motion` accessibility support — all animations and transitions are automatically suppressed when the user has "Reduce motion" enabled in their OS settings.
- `ForceMount` parameter on `BbPopoverContent` and `BbDropdownMenuContent` (Components layer, default: `true`) — keeps content mounted in the DOM when closed so CSS exit animations can play before removal.
- `ForceMount` parameter on Primitives `BbPopoverContent` and `BbDropdownMenuContent` (default: `false`) — opt-in mount persistence at the headless layer.
- `ForceMount` parameter on `BbCollapsibleContent` (Components layer, default: `true`) — exposed for developer control; previously hardcoded.
- `data-state="open"` attribute on `BbToast` — enables CSS animation classes on toast notifications.
- `AutoDismissAfter` parameter on `BbAlert` — timed alert dismissal with CSS animation countdown and `Task.Delay`/`TaskCompletionSource`-based precise timing.
- `PauseOnHover` parameter on `BbAlert` (default: `true`) — pauses auto-dismiss countdown on mouse hover.
- `ShowCountdown` parameter on `BbAlert` (default: `true` when `AutoDismissAfter` is set) — visual countdown progress bar.
- `Actions` RenderFragment on `BbAlert` — slot for inline action buttons below alert content.
- Animation toggle component in demo site header — toggles `bb-no-animate` on `<html>` with localStorage persistence.
- Animations guide page (`/guides/animations`) with live interactive examples for all 5 animation types: fade+zoom, slide from edge, fade+zoom+directional slide, slide in (toast), and expand/collapse.
- "Guides" collapsible sidebar section in demo site navigation.
- `ShowCountdown` parameter on `BbToastProvider` (default: `false`) — visual countdown progress bar on all toasts. Individual toasts can override via `ToastData.ShowCountdown`.
- `ShowCountdown` property on `ToastData` (`bool?`) — per-toast countdown bar control. When `null`, uses the provider's `ShowCountdown` setting.
- Visual countdown progress bar on `BbToast` — reuses the `bb-alert-countdown` CSS keyframe animation shared with `BbAlert`. Pauses on hover via `animation-play-state`.
- `bb-alert-countdown` CSS `@keyframes` animation — shared countdown bar animation (width: 100% to 0%) used by both `BbAlert` and `BbToast`.
- New **`BbTagInput`** component — inline chip/tag input for entering and managing free-form lists of string values. Features configurable trigger keys (Enter, Comma, Space, Tab, Semicolon), `MaxTags`/`MaxTagLength` limits, duplicate prevention, custom validation with `OnTagRejected` callback, paste support with delimiter splitting, static and async suggestions with debouncing, three visual variants (Default, Outline, Secondary), `Clearable` clear-all button, `TagTemplate` for custom tag rendering, and `EditForm` integration via `TagsExpression`.

### Changed

- `BbAlert` auto-dismiss refactored from `PeriodicTimer` polling to `Task.Delay` + `TaskCompletionSource` — eliminates polling overhead and provides exact dismiss timing matching the CSS countdown animation.
- `BbToastProvider` auto-dismiss refactored from centralized `System.Timers.Timer` polling to per-toast `Task.Delay` + `TaskCompletionSource` — eliminates up to 250ms polling latency for exact dismiss timing.

### Fixed

- Dialog and AlertDialog animations simplified to fade+zoom only — removed slide animation that caused visual inconsistency with centered overlays.
- Corrected misnamed `Separator` component tag in `InputOTPDemo.razor` demo page (#148).

### Internal

- Added Tailwind CSS build target for Linux in `BlazorBlueprint.Demo.Shared` project, enabling cross-platform demo builds (#149).

---

## 2026-02-19

### Fixed

- `BbTooltipTrigger` and `BbHoverCardTrigger` now merge parent `TriggerContext` (e.g., from `BbDialogTrigger`) so click, ARIA, and keyboard behavior is preserved alongside hover/focus behavior (#131).
- `DisposeAsync` across all components now catches `JSDisconnectedException`, `TaskCanceledException`, and `ObjectDisposedException` independently per JS module, so one disposal failure doesn't prevent cleanup of others (#77).
- File inputs in `BbInputGroupInput` and `BbInputField` no longer attempt value binding, preventing `InvalidStateError` on file selection (#132).

### Internal

- Icon generation scripts (Lucide, Heroicons, Feather) centralized into `tools/icon-generation/` with a unified `build-icons.sh` runner. Added Node.js Lucide generator to replace the PowerShell script.
- Primitives and Components README files updated with correct `Bb`-prefixed component names, 45+ missing components, setup steps, and services documentation.

---

## 2026-02-17

### Added

- `ToastVariant.Success`, `ToastVariant.Info`, `ToastVariant.Warning` — 3 new semantic toast variants with themed colors matching the Alert component's CSS custom properties (`alert-success`, `alert-info`, `alert-warning`).
- `ToastSize` enum (`Default`, `Compact`) — compact size reduces padding (`p-3` vs `p-6`) and font sizes (`text-xs` vs `text-sm`) for dialog-friendly toasts.
- Auto variant icons on `BbToast` — semantic variants automatically display LucideIcons: Success → `circle-check`, Info → `info`, Warning → `triangle-alert`, Destructive → `circle-x`. Default variant has no icon. Opt-out via `ToastData.ShowIcon = false`.
- `PauseOnHover` parameter on `BbToastProvider` (default: `true`) — pauses the auto-dismiss timer when the mouse hovers over a toast, resumes with correct remaining duration on mouse leave.
- `ToastData.Position` (`ToastPosition?`) — per-toast position override. Toasts with a custom position render in a separate positioned container from the main toast stack.
- `ToastService.Info(description, title?)` and `ToastService.Warning(description, title?)` factory methods.
- Auto-generated `id` attributes for all input components — `BbInput`, `BbTextarea`, `BbNumericInput<TValue>`, `BbCurrencyInput`, `BbMaskedInput`, `BbInputField<TValue>`, `BbInputGroupInput`, `BbInputGroupTextarea`, `BbCheckbox`, `BbInputOTP`, and `BbNativeSelect<TValue>` now always render with an `id` attribute. A stable 8-character Guid-based ID (e.g., `input-a3f7c2d4`) is generated on first render when no `Id` parameter is provided. User-supplied `Id` always takes precedence.
- `Id` parameter on `BbInputOTP` and `BbNativeSelect<TValue>` — these components previously had no `Id` parameter.
- `FillContainer` parameter on `BbScrollArea` (default: `false`) — when true, automatically fills remaining vertical space in a flex column parent container using CSS `flex-1 min-h-0`, excluding sibling elements. Eliminates manual `Height`/`MaxHeight` calculations for header/content/footer layouts.
- `ResetScrollOnNavigation` parameter on `BbSidebarInset` (default: `true`) — automatically scrolls the inset content area to the top when the route changes via `NavigationManager.LocationChanged`. Improves SPA navigation UX.

### Changed

- `ToastService.Success()` now uses `ToastVariant.Success` (green accent + icon) instead of `ToastVariant.Default` (neutral). To restore old neutral behavior, use `ToastService.Show()` directly.
- `BbToastProvider` changed from `IDisposable` to `IAsyncDisposable`. Auto-dismiss timer now tracks elapsed time per toast (supporting pause-on-hover) instead of comparing `CreatedAt` timestamps.
- `BbSidebarInset` changed from inline `@code` to code-behind with `IAsyncDisposable` for `NavigationManager.LocationChanged` subscription and JS interop support.

### Performance

- `BbDropdownMenuContent`, `BbContextMenuContent`, and `BbMenubarContent` keyboard navigation moved from C# `@onkeydown` to JavaScript — arrow keys, Home, End, Enter, and Space are handled entirely in JS with zero C# interop, eliminating unnecessary round-trips and re-renders during menu navigation. Only Escape key and Menubar ArrowLeft/ArrowRight trigger C# callbacks.

### Fixed

- `autoUpdate` callback in `positioning.js` now guards against stale DOM elements — FloatingUI's `autoUpdate` listeners (scroll, resize, intersection) could fire after Blazor removes elements from the DOM but before cleanup runs, causing non-fatal "Reference element is not ready" errors. The callback now silently bails out via `isElementReady` check.

### Internal

- Created `InputValidationBehavior` internal composition class — centralizes EditContext validation logic (`IsInvalid`, `EffectiveAriaInvalid`, `EffectiveName`, `NotifyFieldChanged`, `Update`) shared by all input components. Refactored 8 components to use it: `BbInput`, `BbTextarea`, `BbCurrencyInput`, `BbNumericInput<TValue>`, `BbMaskedInput`, `BbInputGroupInput`, `BbInputGroupTextarea`, `BbInputField<TValue>`. No public API changes.
- Created `menu-keyboard.js` shared module in `BlazorBlueprint.Primitives` — handles keyboard events for all menu containers (`[role="menu"]`). Supports `"vertical"` mode (DropdownMenu, ContextMenu) and `"menubar"` mode (Menubar). Uses DOM-based item navigation via `[role="menuitem"]`/`[role="menuitemcheckbox"]`/`[role="menuitemradio"]` queries and `aria-disabled` filtering. Removed C# item registration/tracking (`RegisterMenuItem`, `UnregisterMenuItem`, `FocusedIndex`, `SetFocusedIndex`) from `BbContextMenu`, `BbMenubarMenu`, and `BbDropdownMenuContent`.

---

## 2026-02-16

### Changed

> **Breaking Change** — the following change requires updates to all component references.

- **BREAKING:** All Razor components across both `BlazorBlueprint.Components` (~300+ components) and `BlazorBlueprint.Primitives` (~65 components) now use a `Bb` prefix — e.g., `<Button>` → `<BbButton>`, `<Dialog>` → `<BbDialog>`, `<Select>` → `<BbSelect>`. The prefix prevents naming collisions with standard HTML elements, user-defined components, and third-party libraries. Non-component types (enums, context classes, services, helper classes, interfaces, event args) are unchanged. See [V3-MIGRATION-GUIDE.md](V3-MIGRATION-GUIDE.md#component-bb-prefix) for full migration instructions.
- **BREAKING:** `IPortalService` redesigned with Two-Layer Portal Architecture — portals are now split into `PortalCategory.Container` (Dialog, Sheet, AlertDialog) and `PortalCategory.Overlay` (Popover, Select, Dropdown, Tooltip, HoverCard) categories. `RegisterPortal(id, content)` replaced by `RegisterPortal(id, content, category)`; `GetPortals()` replaced by `GetPortals(PortalCategory)` returning insertion-ordered results; `OnPortalsChanged` replaced by `OnPortalsCategoryChanged`. Each category has its own host, so opening a tooltip no longer causes Dialog/Sheet portals to re-render. See [V3-MIGRATION-GUIDE.md](V3-MIGRATION-GUIDE.md#iportalservice-two-layer-portal-architecture) for full migration instructions.

### Added

- `ForceMount` parameter on `BbFloatingPortal` (default: `true`) — portal content stays registered in the DOM when closed. Content is hidden via CSS and repositioned on re-open. Eliminates re-mount overhead on every open/close cycle.
- `data-state` attribute (`"open"` / `"closed"`) on `BbFloatingPortal` content div — enables CSS animations based on open/closed state (e.g., `data-[state=closed]:animate-out`).
- `PortalCategory` enum (`Overlay`, `Container`) in `BlazorBlueprint.Primitives` — categorizes portal content for scoped rendering.
- `BbCategoryPortalHost` component — core category-scoped portal host that subscribes only to its own category's change events.
- `BbContainerPortalHost` component — thin wrapper rendering only Container portals (Dialog, Sheet, AlertDialog).
- `BbOverlayPortalHost` component — thin wrapper rendering only Overlay portals (Popover, Select, Dropdown, Tooltip, HoverCard).
- Insertion order tracking in `PortalService` via `Interlocked.Increment` — ensures parent portals render before children regardless of registration timing.
- `escape-keydown.js` module in `BlazorBlueprint.Primitives` — element-scoped Escape key detection shared by Dialog, Sheet, and Drawer.

### Removed

- Hidden cache-seeding render hack (`<div style="display:none">`) from Primitives `BbSelectContent` — items are always mounted in the portal via ForceMount.
- `displayTextCache` dictionary, `GetCachedDisplayText()`, and `ClearItems()` from `SelectContext` — no longer needed since items stay registered across open/close cycles with ForceMount.

### Performance

- `BbFloatingPortal` defaults to keeping content mounted (`ForceMount=true`). All floating overlay consumers (Select, Popover, Tooltip, HoverCard, DropdownMenu) benefit from zero re-mount overhead on open/close.
- `BbDialogContent`, `BbSheetContent`, and `BbDrawerContent` keyboard handling moved from C# `@onkeydown` to JavaScript — only Escape key triggers C# interop, eliminating unnecessary round-trips and re-renders for every other keystroke typed inside dialogs, sheets, and drawers.

---

## 2026-02-15

### Changed

> **Breaking Changes** — the following changes require updates to existing chart code.

- **BREAKING:** Chart components completely rebuilt on [Apache ECharts](https://echarts.apache.org/), replacing [Blazor-ApexCharts](https://github.com/apexcharts/Blazor-ApexCharts). The new implementation uses a Recharts-inspired declarative composition API where charts are composed from child components (`<XAxis>`, `<YAxis>`, `<ChartTooltip>`, `<Line>`, `<Bar>`, etc.) instead of configuring variants and `<ApexPointSeries>`. Every chart in consumer applications must be rewritten — there is no compatibility layer. See [V3-MIGRATION-GUIDE.md](V3-MIGRATION-GUIDE.md#chart-components-apexcharts--echarts) for full migration instructions.
- **BREAKING:** `ChartBase<TItem>` replaced by non-generic `ChartBase` — charts no longer require a `TItem` type parameter. Data is passed via `object? Data` and properties are referenced by name via `DataKey` strings using reflection-based extraction.
- **BREAKING:** `RadialChart` renamed to `RadialBarChart` — all references must be updated.
- **BREAKING:** All chart variant enums removed — `AreaChartVariant`, `BarChartVariant`, `LineChartVariant`, `PieChartVariant`, `RadarChartVariant`, `RadialChartVariant`. Chart behavior is now configured via child components and series parameters (e.g., `Curve="CurveType.Smooth"`, `Stacked="true"`, `Horizontal="true"`).
- **BREAKING:** `@using ApexCharts` no longer needed — remove from `_Imports.razor` and all `.razor` files.
- **BREAKING:** `Blazor-ApexCharts` NuGet dependency removed from `BlazorBlueprint.Components.csproj`.

### Added
- Declarative chart composition API with child component registration via `CascadingValue` and `IChartComponent.ApplyTo(EChartsOption)` pattern.
- `ChartBase.razor` / `ChartBase.razor.cs` — base chart component with JS interop lifecycle (`OnAfterRenderAsync`), child registration, `BuildOption()` orchestration, and `IAsyncDisposable` cleanup.
- `DataExtractor` — reflection-based data extraction with `ConcurrentDictionary` property accessor cache for extracting values from any `IEnumerable` via string property names.
- `IChartComponent`, `IChartSeries`, `IFillComponent` interfaces for the component registration pattern.
- Composable chart components: `XAxis` (category axis with `DataKey`, `Type`, `ShowGrid`, `LabelInside`, `BoundaryGap`, etc.), `YAxis` (value axis with `ShowGrid`, `GridColor`, `GridType`, etc.), `Grid` (chart area margins with `ContainLabel`), `ChartTooltip` (hover tooltip with `Indicator`, `BackgroundColor`, `BorderColor`, `TextColor`), `ChartLegend` (series legend with `Position`, `TextColor`, `ItemGap`).
- Series components inheriting from `SeriesBase` (shared `DataKey`, `Name`, `Color`, `Stacked`, `StackGroup`): `Line` (`Curve`, `StrokeWidth`, `ShowDots`, `DotSize`, `Dashed`), `Bar` (`BorderRadius`, `BarWidth`, `ShowLabel`, `LabelPosition`, `LabelFormatter`, `LabelColor`, `LabelFontSize`, `FillKey`), `Area` (`Curve`, `StrokeWidth`, `FillOpacity`, `ShowDots`), `Pie` (`NameKey`, `OuterRadius`, `InnerRadius`, `PaddingAngle`, `ShowLabels`, `LabelPosition`, `LabelFormatter`, `ShowLabelLine`, `ActiveIndex`), `Radar` (`FillOpacity`, `ShowDots`, `DotSize`, `StrokeWidth`), `RadialBar` (`NameKey`, `RoundCap`, `ShowLabels`, `ShowBackground`).
- `CenterLabel` component — center text for donut and radial charts with `Title`, `Value`, `Text`, `FontSize`, `FontWeight`.
- Fill system: `Fill`, `LinearGradient` (`Direction`), `GradientStop` (`Offset`, `Color`, `Opacity`) — nestable inside any series for custom gradient fills.
- Chart type components: `LineChart`, `BarChart` (`Horizontal`), `AreaChart`, `PieChart`, `RadarChart` (`Shape`, `IndicatorKey`, `Indicators`, `MaxValue`, `ShowAxisLines`, `ShowGridLines`, `GridFill`), `RadialBarChart` (`StartAngle`, `EndAngle`, `InnerRadius`, `OuterRadius`).
- ECharts model classes for JSON serialization: `EChartsOption`, `EChartsAxis`, `EChartsSeries`, `EChartsGrid`, `EChartsTooltip`, `EChartsLegend`, `EChartsGradient`, `EChartsRadar`.
- New enums: `AxisType` (Category, Value, Time, Log), `CurveType` (Linear, Smooth, Step, StepBefore, StepAfter), `GradientDirection` (Vertical, Horizontal), `LabelPosition` (Top, Bottom, Left, Right, Inside, InsideLeft, InsideRight, InsideTop, InsideBottom, Outside, Center, Middle), `LineStyleType` (Solid, Dashed, Dotted), `RadarShape` (Polygon, Circle).
- `echarts-renderer.js` — ECharts instance lifecycle management (initialize, update, dispose) with `ResizeObserver` per chart, SVG renderer, and theme change callback integration.
- `chart-theme.js` — recursive CSS `var()` resolution via `getComputedStyle()`, OKLCH-to-hex conversion using canvas 2D context, and `MutationObserver` on `<html>` for automatic dark/light theme detection and chart re-rendering.
- Apache ECharts v5.5.x bundled as static web asset (`wwwroot/lib/echarts/echarts.min.js`) — no CDN or external NuGet dependency.
- All 6 chart demo pages rewritten with the new composition API, including interactive variants with code examples.
- Code example `.txt` files for all chart variants (55 files across AreaChart, BarChart, LineChart, PieChart, RadarChart, RadialChart directories).
- Chart README updated to document the new ECharts-based architecture, composition pattern, and complete parameter reference.

### Removed
- `Blazor-ApexCharts` (v4.0.0) NuGet dependency.
- `AreaChartVariant`, `BarChartVariant`, `LineChartVariant`, `PieChartVariant`, `RadarChartVariant`, `RadialChartVariant` enum types.
- `ChartBase.cs` (generic `ChartBase<TItem>` abstract class).
- `RadialChart.razor` / `RadialChart.razor.cs` (renamed to `RadialBarChart`).
- Old chart type `.razor` / `.razor.cs` files (replaced by `.cs`-only implementations inheriting from `ChartBase`).
- ApexCharts tooltip and legend CSS overrides from `blazorblueprint-input.css`.

---

## 2026-02-14

### Fixed
- `DialogContent` and `SheetContent` used `Task.Run` for JS cleanup, bypassing the Blazor synchronization context — replaced with `InvokeAsync()` to stay on the sync context and prevent race conditions.
- `DropdownMenuContent`, `PopoverContent`, `SidebarProvider`, and `ResponsiveNavProvider` `async void` event handlers lacked exception guards — wrapped in `try/catch (ObjectDisposedException)` to prevent process crashes during disposal.
- `DialogContent`, `SheetContent`, `DropdownMenuContent`, `PopoverContent`, `FocusManager`, and `PositioningService` `DisposeAsync` methods missing `JSDisconnectedException` guards — added `try/catch` around all JS module disposal calls for Blazor Server circuit disconnect safety.
- `FocusManager.GetModuleAsync()` was not thread-safe — added `SemaphoreSlim` with double-check locking to prevent concurrent JS module imports (e.g., nested dialogs).
- `Slider`, `ResizablePanelGroup`, and `ContextMenu` `[JSInvokable]` methods lacked `_disposed` guards — added `_disposed` flag and early-return checks to prevent JS callbacks after component disposal.
- Broad `catch (Exception)` blocks in `DialogContent`, `SheetContent`, `DrawerContent`, `DropdownMenuContent`, `PopoverContent`, `Slider`, and `ResizablePanelGroup` replaced with specific `catch (JSDisconnectedException)` + `catch (InvalidOperationException)` for proper SSR/prerendering handling.
- `SidebarProvider` cookie deserialization failed with `InvokeAsync<bool?>` when JS returned `null` — changed to `InvokeAsync<JsonElement>` with `ValueKind` switch for robust handling of boolean and null JSON values.
- `FloatingPortal` `Console.WriteLine` calls replaced with structured `ILogger` using `LoggerMessage.Define` static fields — diagnostic messages now appear in the standard ASP.NET Core logging pipeline.
- `DialogOverlay` and `SheetOverlay` had unused `IJSRuntime` injection and empty `IAsyncDisposable` implementation — removed dead code.
- `ContextMenu` had unused `@inject IJSRuntime JS` — removed.

### Changed
- Drawer demo direction buttons changed from text labels to arrow icon buttons (`arrow-up`, `arrow-right`, `arrow-down`, `arrow-left`).

---

## 2026-02-13

### Added
- `Shortcut` parameter on `MenubarItem` — when set (e.g., `Shortcut="Ctrl+Shift+T"`), automatically registers a global keyboard shortcut via `IKeyboardShortcutService` that invokes the item's `OnClick` callback. The shortcut is registered on first render and disposed automatically. Eliminates manual `@inject IKeyboardShortcutService`, field management, `OnAfterRenderAsync` registration, and `DisposeAsync` boilerplate per shortcut.
- `Field` cascading `IsInvalid` to child inputs — `Field` now wraps `@ChildContent` with a named `CascadingValue` (`FieldIsInvalid`) that propagates its `IsInvalid` state to child input components. Supported inputs: `Input`, `Textarea`, `InputGroupInput`, `InputGroupTextarea`, `NumericInput`, `CurrencyInput`, `MaskedInput`. Eliminates the need to manually set `AriaInvalid` or `Class="border-destructive"` on each input inside an invalid `Field`. Priority chain: explicit `AriaInvalid` parameter (user override) > cascaded `FieldIsInvalid` from parent `Field` > `IsInvalid` from EditContext validation.
- `NavItemDefinition` model — data class with `Text`, `Href`, `Children`, `Description`, and `Match` properties for defining navigation items once and rendering them in both desktop and mobile contexts.
- `ResponsiveNavItems` component — renders both a desktop `NavigationMenu` (hidden on mobile via CSS) and a mobile `ResponsiveNavContent` (Sheet) from a single `NavItemDefinition` collection. Parameters: `Items`, `DesktopClass`, `MobileClass`, `MobileHeader`, `MobileFooter`, `Side`. Eliminates duplicate navigation link definitions between desktop and mobile views.

### Fixed
- `MenubarContent` changed from conditional rendering (`@if (Menu?.IsOpen == true)`) to always rendering `@ChildContent` with `display:none` when closed — ensures `MenubarItem` components exist in the DOM from page load so their `Shortcut` registrations fire in `OnAfterRenderAsync`. Previously, items inside conditionally rendered content never had `firstRender` trigger because they were not in the DOM until the menu opened.

---

## 2026-02-12

### Changed

> **Breaking Changes** — the following changes may require updates to existing code.

- **BREAKING:** All `BlazorBlueprint.Components.*` sub-namespaces (77 total) consolidated into the root `BlazorBlueprint.Components` namespace — consumers now need only `@using BlazorBlueprint.Components` instead of 10+ sub-namespace imports. Remove all `@using BlazorBlueprint.Components.Button`, `@using BlazorBlueprint.Components.Dialog`, etc. lines from `_Imports.razor` and individual `.razor` files. Replace `using BlazorBlueprint.Components.Extensions` with `using BlazorBlueprint.Components` in `.cs` files.
- **BREAKING:** 8 consumer-facing types moved from `BlazorBlueprint.Primitives.*` sub-namespaces to the root `BlazorBlueprint.Primitives` namespace — `AccordionType`, `SheetSide`, `SortDirection`, `PaginationState`, `PopoverSide`, `PopoverAlign`, `PopoverPlacement`, `PositioningStrategy`. Replace `@using BlazorBlueprint.Primitives.Services` with `@using BlazorBlueprint.Primitives` in consumer `_Imports.razor`.

### Added
- `Loading`, `LoadingText`, and `LoadingTemplate` parameters on `Button` — when `Loading` is true, the button is disabled and shows a spinner (or custom `LoadingTemplate`). `LoadingText` replaces the button label during loading. Eliminates the manual `@if` block + spinner icon + `disabled` + `StateHasChanged()` boilerplate that every loading button previously required.
- `Dismissible` and `OnDismiss` parameters on `Alert` — when `Dismissible` is true, a close button (X icon) is rendered in the top-right corner. `OnDismiss` callback is invoked on click. Eliminates ~6 lines of manual close button markup per dismissible alert.
- `ShowCharacterCount` parameter on `Textarea` — when true and `MaxLength` is set, displays a `{current}/{max}` counter below the textarea. When `MaxLength` is not set, displays only the current count. Eliminates the manual `@(text?.Length ?? 0)/200` expression pattern.
- `TrackClass` and `ThumbClass` parameters on `Slider` — additional CSS classes applied to the slider track and thumb via `ClassNames.cn()`. Replaces the `[&_.bg-primary]:bg-emerald-500 [&_div[class*='border-primary']]:border-emerald-500` CSS hack pattern for custom slider styling.
- `InputClass` parameter on `InputOTP` — additional CSS classes applied to each individual OTP input box via `ClassNames.cn()`. Replaces the `Class="[&_input]:border-primary/50 [&_input]:bg-primary/5"` arbitrary variant hack for styling OTP slots.
- `ShowLabel` and `LabelFormat` parameters on `Progress` — when `ShowLabel` is true, displays a percentage label next to the progress bar. `LabelFormat` (default: `"{0}%"`) allows custom format strings where `{0}` is replaced with the integer percentage. Eliminates the manual `<div>` label wrapper above every progress bar.
- `Width` and `Height` parameters on `Skeleton` — explicit sizing via inline styles (e.g., `Width="200px"` or `Width="50%"`). Provides an alternative to Tailwind arbitrary values like `Class="h-[200px] w-[250px]"` for dynamic or non-standard sizes.
- `MinHeight` parameter on `MarkdownEditor` — sets the minimum height for the textarea and preview areas via inline style (e.g., `MinHeight="200px"`). Replaces the `class="min-h-[200px]"` CSS hack that every usage previously required. When not set, defaults to `150px`.
- `DefaultValue` parameter on `ColorPicker` — initial color value for uncontrolled usage. When set and `Value` is not externally bound, the picker starts at the specified color. Eliminates the need for wrapper components or explicit `@bind-Value` just to set an initial color.
- `Label` parameter on `RadioGroupItem` — renders a wrapper `<div>` with an associated `<label>` element, automatic `for`/`id` wiring, and `peer-disabled` styling. Eliminates ~4 lines of boilerplate per radio option. When `Label` is null, rendering is unchanged (backwards compatible). Auto-generates an `Id` if none is provided.
- `ShowArrow` parameter on `TooltipContent` — when true, renders a CSS arrow (rotated square) pointing toward the trigger element, positioned automatically based on the tooltip's `Side` (Top, Bottom, Left, Right). Eliminates the `overflow-visible after:content-[''] after:absolute ...` CSS pseudo-element hack that the arrow pattern previously required.
- `Icon` parameter on `DropdownMenuItem`, `ContextMenuItem`, and `CommandItem` — renders an icon before the item content with automatic `mr-2 h-4 w-4` sizing. Eliminates the `class="mr-2 h-4 w-4"` repeated on every menu item icon.
- `AutoSeparator` parameter on `BreadcrumbList` — when true, automatically inserts `BreadcrumbSeparator` between each `BreadcrumbItem`. `SeparatorContent` allows a custom separator (e.g., `/` instead of the default chevron). Eliminates manual `<BreadcrumbSeparator />` placement between every item.
- `Title`, `Time`, and `Description` shorthand parameters on `TimelineItem` — when `Title` is set and `ChildContent` is null, auto-renders the full sub-component tree (`TimelineContent` > `TimelineHeader` > `TimelineTitle` + `TimelineDescription`). Eliminates 7 nested sub-components per item for simple entries.
- `CommandDialog` component — wraps `Dialog` + `Command` with a `Shortcut` parameter for automatic keyboard shortcut registration/disposal via `IKeyboardShortcutService`. Supports `@bind-Open`, `OnValueChange`, and `CloseOnSelect` (default: true). Eliminates ~20 lines of manual dialog/command/shortcut boilerplate.
- `TotalPages` and `CurrentPage` parameters on `Pagination` — when `TotalPages` is set and `ChildContent` is null, auto-renders the standard prev/pages/next layout with ellipsis for large page counts. Supports `@bind-CurrentPage` two-way binding. Eliminates ~17 lines of nested `PaginationContent`/`PaginationItem`/`PaginationLink` markup.
- `TriggerClass` parameter on `Menubar` — additional CSS classes cascaded to all `MenubarTrigger` components within the menubar. Eliminates the need to repeat the same `Class` on every trigger.
- Runtime warning when `<PortalHost />` is missing from layout — `PortalService` now logs a structured `LogLevel.Warning` on the first `RegisterPortal()` call if no `PortalHost` has been registered, telling the developer exactly what to add and where. Previously, portal-based components (Dialog, Select, Popover, Combobox, DropdownMenu, Tooltip, Sheet) silently failed with no diagnostic.
- `IPortalService.HasHost` property — indicates whether a `PortalHost` is currently registered.
- `IPortalService.RegisterHost()` / `UnregisterHost()` methods — called by `PortalHost` during initialization and disposal to track host presence.
- `AddBlazorBlueprintComponents()` extension method on `IServiceCollection` — single-call DI registration for all BlazorBlueprint services (Primitives + Components). Calls `AddBlazorBlueprintPrimitives()` internally and registers `ToastService` and `DialogService`.
- `SelectOption<TValue>` record — value/label pair for use with the `Options` parameter on `Select`, `Combobox`, and `MultiSelect`. Factory method `SelectOption.FromValue<TValue>()` derives display text from `ToString()`.
- `SelectOptionExtensions` with `GetText<TValue>()` and `GetTexts<TValue>()` extension methods — look up display text from a `SelectOption<TValue>` collection, eliminating the need for per-collection helper functions.
- `Options` parameter on `Select<TValue>` — auto-generates trigger, value display, and dropdown content from a collection of `SelectOption<TValue>`. Takes priority over `ChildContent`.
- `Options` parameter on `Combobox<TValue>` — auto-generates searchable dropdown items from a collection of `SelectOption<TValue>`. Takes priority over `ChildContent`.
- `Options` parameter on `MultiSelect<TValue>` — auto-generates checkbox items from a collection of `SelectOption<TValue>`. Takes priority over `ChildContent`.
- `ComboboxItem<TValue>` component — compositional mode child for `Combobox` that supports rich item rendering (icons, avatars) with `Value`, `Text`, `Disabled`, and `ChildContent` parameters.
- `MultiSelectItem<TValue>` component — compositional mode child for `MultiSelect` that supports rich item rendering with `Value`, `Text`, `Disabled`, and `ChildContent` parameters.
- `Placeholder` parameter on `Select<TValue>` — displayed when no value is selected in data-binding mode (`Options`).
- `Options` parameter on `FormFieldSelect<TValue>` — same data-binding mode as `Select`, auto-generates `SelectItem` children from the collection.
- `Options` parameter on `FormFieldCombobox<TValue>` — same data-binding mode as `Combobox`, auto-generates items from the collection.
- `ChildContent` parameter on `FormFieldCombobox<TValue>` — supports compositional mode with `ComboboxItem` children.
- `Options` parameter on `FormFieldMultiSelect<TValue>` — same data-binding mode as `MultiSelect`, auto-generates items from the collection.
- `ChildContent` parameter on `FormFieldMultiSelect<TValue>` — supports compositional mode with `MultiSelectItem` children.
- `SelectValue.ChildContent` now accepts `RenderFragment<string>` — the template receives the display text as `context`, enabling rich trigger display (e.g. icons, avatars alongside text).
- `ISelectDisplayContext` interface — non-generic display-only contract (`DisplayText` + `OnStateChanged`) for components that need selected text without knowing `TValue`.
- `PositioningStrategy` enum (`Absolute`, `Fixed`) — replaces string-based positioning strategy.
- `SwitchThumb` sub-component for primitive `Switch` — automatically syncs `data-state` attribute from the parent `Switch` via `CascadingParameter`. Eliminates the manual `data-state="@(isChecked ? "checked" : "unchecked")"` that consumers had to set on their thumb `<span>` element. The styled `Switch` component now uses `<SwitchThumb>` internally instead of a manual span.
- `CheckboxIndicator` sub-component for primitive `Checkbox` — automatically renders the appropriate check (polyline) or indeterminate (line) SVG icon based on the parent `Checkbox` state via `CascadingParameter`. Supports custom content via `ChildContent`, and configurable `Size` (default: 14) and `StrokeWidth` (default: 3) for the default icons. Eliminates the manual `@if (isChecked) { <svg>...</svg> }` pattern. The styled `Checkbox` component now uses `<CheckboxIndicator />` internally.
- `ItemClass` parameter on primitive `DropdownMenu` — default CSS classes cascaded to all `DropdownMenuItem` children via `DropdownMenuContext`. Items merge `ItemClass` with their own `class` attribute. Eliminates repeating the same styling classes on every menu item. The styled `DropdownMenu` component passes this through.
- `ItemClass` parameter on primitive `RadioGroup<TValue>` — default CSS classes cascaded to all `RadioGroupItem` children via `RadioGroupContext`. Items merge `ItemClass` with their own `class` attribute. Same pattern as `DropdownMenu`.
- `ItemClass` parameter on primitive `Select<TValue>` — default CSS classes cascaded to all `SelectItem` children via `SelectContext`. Items merge `ItemClass` with their own `class` attribute. Same pattern as `DropdownMenu` and `RadioGroup`.
- `Href` and `Target` parameters on primitive `DropdownMenuItem` — when `Href` is set, the item renders as an `<a>` element instead of a `<div>`, with proper `rel="noopener noreferrer"` when `Target="_blank"`. When disabled, `href` is nullified and `aria-disabled` is set. The styled `DropdownMenuItem` component passes these through.
- `CascadingTypeParameter` attribute added to primitive `Select<TValue>` — child components (`SelectTrigger`, `SelectContent`, `SelectItem`, etc.) can now infer `TValue` from the parent `Select`, eliminating the need to repeat `TValue="string"` on every child component.
- Persistent display text cache added to `SelectContext<TValue>` — the context now maintains a `Dictionary<TValue, string>` cache that survives open/close cycles. Previously, display text was lost when the dropdown closed (items unregister on close). `SelectContent` now performs a one-time hidden render on first mount to seed the cache, so pre-selected values show display text in the trigger without requiring the dropdown to be opened first.
- Primitive `SelectItem.TextValue` renamed to `SelectItem.Text` — aligns naming with the Components layer `SelectItem.Text` and the `Combobox`/`MultiSelect` `Text` pattern.
- `ShowDot` and `DotClass` parameters on `Avatar` — when `ShowDot` is true, renders a small circular indicator positioned bottom-right. Dot appearance is controlled via `DotClass` (e.g., `DotClass="bg-green-500"` for online, `"bg-yellow-500"` for away). Dot size scales with the `Size` parameter. Eliminates the manual wrapper div + absolute-positioned span workaround.
- `AvatarGroup` component — renders child `Avatar` components with overlapping negative spacing (`-space-x-3`) and automatically adds a `border-2 border-background` ring to each avatar via cascading context. Eliminates the manual `-space-x-4` + `ring-2 ring-background` pattern.
- `ShowDot`, `DotPosition`, and `DotClass` parameters on `Badge` — when `ShowDot` is true, renders a notification dot on the badge. `DotPosition` (`BadgeDotPosition` enum: `TopRight`, `TopLeft`, `BottomRight`, `BottomLeft`) controls placement. `DotClass` overrides the dot color (defaults to `bg-primary`). Eliminates ~9 manual utility classes for badge notification dots.
- `BadgeDotPosition` enum — `TopRight`, `TopLeft`, `BottomRight`, `BottomLeft` values for controlling notification dot placement on `Badge`.
- `DrawerItem` component — styled action button for use inside `DrawerContent`. Supports `Icon` render fragment, `ChildContent`, `Disabled`, `OnClick`, and `CloseOnClick` (default: true, auto-closes the parent Drawer). Renders as a `<button>` with hover/focus/disabled styling. Eliminates the raw `<button>` with manual CSS pattern for mobile action sheets.
- `CheckboxGroup<TValue>` component — parent component managing a collection of checkboxes with `@bind-Values` two-way binding. Supports `ShowSelectAll` for an automatic select-all checkbox with indeterminate state calculation, `SelectAllLabel` for custom label text, and `Disabled` to disable the entire group. Uses `CheckboxGroupContext<TValue>` for item registration and state management.
- `CheckboxGroupItem<TValue>` component — individual checkbox within a `CheckboxGroup`. Supports `Value` (required), `Label`, `Disabled` (per-item), `ChildContent` for custom rendering, and auto-generated `Id` for label wiring. Items register/unregister with the parent via cascading context. Implements `IDisposable` for cleanup.
- `DialogService` — programmatic confirm dialog service registered as scoped via `AddBlazorBlueprintComponents()`. `DialogService.Confirm(title, description?, options?)` returns `Task<bool>` — `true` if the user clicks confirm, `false` if cancelled. Eliminates ~15 lines of declarative `AlertDialog` markup, multiple `bool` state variables, and manual event handlers per confirmation flow.
- `DialogProvider` component — renders programmatic confirm dialogs from `DialogService`. Place once at the root layout (e.g., `MainLayout.razor`) alongside `<ToastProvider />` and `<PortalHost />`. Renders AlertDialog-equivalent overlay and content with `role="alertdialog"` and `aria-modal="true"`. No click-to-dismiss on overlay — user must click Cancel or Confirm.
- `ConfirmDialogOptions` class — customization options for `DialogService.Confirm()`: `ConfirmText` (default: "Continue"), `CancelText` (default: "Cancel"), `Destructive` (default: false — when true, the confirm button uses `ButtonVariant.Destructive`).
- `ConfirmDialogData` class — internal data model pairing a dialog request with its `TaskCompletionSource<bool>` for async resolution. Properties: `Id`, `Title`, `Description`, `Options`.

### Changed

> **Breaking Changes** — the following changes may require updates to existing code.

- **BREAKING:** `Combobox<TItem>` renamed to `Combobox<TValue>` — the type parameter now represents the selected value type directly, not an item model type. The `Items`, `ValueSelector`, and `DisplaySelector` parameters have been removed in favor of `Options` (data-driven) or `ChildContent` with `ComboboxItem` children (compositional). `Value` changed from `string?` to `TValue?`.
- **BREAKING:** `MultiSelect<TItem>` renamed to `MultiSelect<TValue>` — the type parameter now represents the selected value type directly. The `Items`, `ValueSelector`, and `DisplaySelector` parameters have been removed in favor of `Options` (data-driven) or `ChildContent` with `MultiSelectItem` children (compositional). `Values` changed from `IEnumerable<string>?` to `IEnumerable<TValue>?`.
- **BREAKING:** `FormFieldCombobox<TItem>` renamed to `FormFieldCombobox<TValue>` — mirrors the `Combobox` API changes. `Items`, `ValueSelector`, and `DisplaySelector` removed; use `Options` or `ChildContent` instead.
- **BREAKING:** `FormFieldMultiSelect<TItem>` renamed to `FormFieldMultiSelect<TValue>` — mirrors the `MultiSelect` API changes. `Items`, `ValueSelector`, and `DisplaySelector` removed; use `Options` or `ChildContent` instead.
- **BREAKING:** `PositioningOptions.Strategy` changed from `string` to `PositioningStrategy` enum — code passing `Strategy="fixed"` must use `Strategy="PositioningStrategy.Fixed"`.
- **BREAKING:** `SelectValue.ChildContent` type changed from `RenderFragment` to `RenderFragment<string>` — existing `ChildContent` usage that doesn't accept a `context` parameter will fail to compile.
- Checkbox visual proportions updated — size increased from `h-4 w-4` to `h-5 w-5`, SVG check/indeterminate icons reduced from 16px to 14px with `stroke-width` increased from 2 to 3, matching the primitive layer proportions for a bolder, more balanced appearance.
- RadioGroupItem visual style updated to filled circle design — selected state now uses `border-primary bg-primary` with a `bg-background` inner dot (matching the primitive layer), replacing the previous thin-border style with a `bg-current` dot.
- Checkbox demo "With Container Background" section replaced with "Checkbox Card" pattern using CSS `has-[[data-state=checked]]` selectors and `<label for>` click delegation instead of C# conditional classes and `@onclick` handlers.
- `DataTableColumn.Property` is no longer `[EditorRequired]` when `CellTemplate` is provided — action columns (edit/delete buttons) no longer need a dummy `Property` binding.
- `SelectItem` (both Primitives and Components layers) now renders `Text` (or `Value.ToString()`) as fallback when `ChildContent` is null — items no longer require explicit child content markup.
- `Select` primitives-layer `GetDisplayText()` gracefully handles `DisplayTextSelector` exceptions, falling back to `null` so the placeholder shows.
- `FormFieldBase` caches `Expression.Compile()` result — avoids redundant compilation on every render cycle.
- `InputField<TValue>` caches default converter instance and properly awaits `ValueChanged` and `OnErrorCleared` callbacks.
- `FloatingPortal` render timeout warning upgraded from `Console.WriteLine` to structured `ILogger<FloatingPortal>` using `LoggerMessage.Define` — messages now appear in the standard ASP.NET Core logging pipeline instead of raw console output.
- Styled `Checkbox` component now uses `<CheckboxIndicator />` internally instead of inline SVG conditional rendering — same visual output, but the indicator logic is now reusable at the primitive layer.
- Styled `Switch` component now uses `<SwitchThumb />` internally instead of a manual `<span data-state="...">` — same visual output, but the thumb automatically syncs `data-state` from the parent.

### Fixed
- Portal-based components (Dialog, Select, Popover, Combobox, DropdownMenu, Tooltip, Sheet) no longer silently fail when `<PortalHost />` is missing from the layout — a structured warning is now logged on the first portal registration attempt.
- Sidebar desktop flash on mobile — added `hidden md:flex` to prevent desktop sidebar from briefly rendering before JS breakpoint detection.
- DateRangePicker responsive CSS moved into `@layer utilities` with doubled-selector specificity to prevent cascade conflicts.
- `FormFieldSelect` now auto-generates `DisplayTextSelector` from `Options` collection, eliminating the need for a manual lookup function.
- MultiSelect search input was one keystroke behind — switched from `@oninput` to `@bind` with `@bind:event="oninput"` for immediate state synchronization.
- Combobox and MultiSelect compositional mode display text regression — item text registry is now preserved on portal unmount so trigger/badge display text remains correct while the dropdown is closed.

---

## 2026-02-11

### Added
- `Container` parameter on `DialogContent` and `SheetContent` — renders content inline instead of portaling to document body, enabling CSS containment scenarios (e.g., parent with `transform: translateZ(0)`)
- Per-panel `MinSize`/`MaxSize` constraints now enforced during Resizable drag operations (previously hardcoded to 10% minimum for all panels)

### Changed

> **Breaking Changes** — the following changes may require updates to existing code.

- **BREAKING:** Components-layer trigger and close components now default `AsChild` to `true` — `DialogTrigger`, `DialogClose`, `SheetTrigger`, `SheetClose`, `DropdownMenuTrigger`, `PopoverTrigger`, `TooltipTrigger`, `HoverCardTrigger`, `CollapsibleTrigger`. Existing usages that relied on the auto-generated wrapper `<button>` must add `AsChild="false"` explicitly.
- **BREAKING:** `ResizablePanel` flex-grow changed from `0` to `1` — panels now grow to fill available space instead of using fixed sizing.
- **BREAKING:** `SelectContext<TValue>.SetDisplayText()` method removed — display text is now assigned directly via `State.DisplayText`.

### Fixed
- File input crash: `<Input Type="InputType.File">` no longer throws `InvalidStateError` when a file is selected (#132)
- NumericInput corner clipping when `ShowButtons` is true — input and button borders now use proper rounded corners

---

## 2026-02-10

### Added
- `Strategy` and `ZIndex` parameters on `PopoverContent` — allows dropdowns to use `fixed` positioning and custom z-index to escape stacking contexts (e.g., inside Dialogs)
- Dialog demo expanded with Select, Combobox, and MultiSelect controls to demonstrate nested portal behavior
- Dialog demo added "DatePicker in Dialog" section to demonstrate popover-based components inside dialogs
- DataTable demo added "Dialog with Combobox in Cell Template" section as a nested portal regression test
- API surface snapshot tests for Components and Primitives assemblies using Verify — detects unintentional public API changes
- `run-tests.sh` script for running API surface tests locally
- API surface tests integrated into NuGet publish CI workflow
- `HorizontalEnd` and `VerticalEnd` values for `FieldOrientation` enum — enables label-after-control and label-below-control layouts for `FormFieldCheckbox`
- Indeterminate (select-all) demo sections on Checkbox and FormFieldCheckbox demo pages
- Label orientation demo sections (right, bottom) on FormFieldCheckbox demo page

### Changed
- Combobox selected item checkmark moved from left side to right side of the item text
- `PopoverContent` defaults changed from `Strategy="absolute"` / `ZIndex=50` to `Strategy="fixed"` / `ZIndex=9999` — popover-based components (DatePicker, ColorPicker, TimePicker) now render correctly above Dialog/Sheet/Drawer overlays without explicit overrides
- `PopoverTrigger` AsChild pattern now caches `TriggerContext` and only recreates when dependencies change, reducing unnecessary CascadingValue propagation
- `Button` re-registers element reference when `TriggerContext` changes (not just on first render), fixing stale references inside Dialog/Sheet
- `FormFieldCheckbox` defaults to `FieldOrientation.HorizontalEnd` (label on right), matching the standard inline checkbox pattern
- `FormFieldBase.IsInvalid` now also considers `ErrorText` parameter, not just EditContext validation errors
- `FormFieldInput.IsInvalid` delegates to `base.IsInvalid` instead of duplicating the `HasEditContextErrors` check
- `FieldLabel` adds `shrink-0` class to prevent label text from shrinking in horizontal layouts

### Fixed
- Sidebar desktop visibility — `hidden` class overriding `md:flex` due to CSS layer cascade conflicts (#116)
- SidebarRail desktop visibility — same `hidden sm:flex` pattern causing rail to be invisible on all screen sizes
- DateRangePicker responsive layout broken by CSS layer cascade — replaced Tailwind `sm:` responsive variants with un-layered CSS using `data-*` attribute selectors
- Popover-based components (DatePicker, ColorPicker, TimePicker) rendering behind Dialog/Sheet/Drawer overlays — both Primitives and Components layer defaults now use `fixed` positioning with `z-index: 9999`
- Portal render timeout warnings when floating content is nested inside other portals (e.g., Combobox inside Dialog) — `NotifyPortalRendered` now fires before processing deferred rerenders in `PortalHost`
- Combobox and MultiSelect dropdowns now render correctly above Dialog overlays using `fixed` positioning with elevated z-index
- `DialogPortal` not refreshing content on re-render — event handlers inside dialog content would update state but the UI wouldn't re-render until an unrelated browser event occurred (#118)
- `SheetPortal` using `UpdatePortalContent` instead of `RefreshPortal`, which unnecessarily replaced the RenderFragment delegate on every parameter update
- Disabled Verify auto-launching diff tool on test failure
- Resolved analyzer errors in test project
- Removed obsolete `[UsesVerify]` attribute from test classes
- Infinite render loop in `PortalHost` when opening dropdown controls (Select, Combobox, MultiSelect) inside a Dialog — replaced `_pendingRerender` flag with structural change detection to break the loop that froze WASM apps
- Combobox search input not receiving focus on second open after item selection — `Popover.OnParametersSet` now routes controlled state changes through `Context.Close()`/`Context.Open()` so `OpenChanged` fires correctly and downstream cleanup (focus reset, click-outside disposal) is triggered

---

## 2026-02-09

### Added
- Control-specific `FormField` wrapper components: `FormFieldCheckbox`, `FormFieldSwitch`, `FormFieldRadioGroup`, `FormFieldSelect`, `FormFieldCombobox`, and `FormFieldMultiSelect` — pre-configured FormField wrappers that simplify EditForm integration for non-text controls
- `FormFieldBase` base class providing shared EditForm/EditContext integration, validation, label, description, and error message rendering
- `FormFieldInput` component for typed text input with built-in form field layout (label, description, validation messages)
- Flag icon and avatar examples in `FormFieldSelect` demo
- Demo pages for each FormField wrapper in the Components sidebar section
- EditForm integration for `InputField` components with cascading `EditContext` support

### Fixed
- Build errors related to FormField component integration
- Added `string` type to `GetFriendlyTypeName` in FormField for proper type display
- DateRangePicker popover layout responsive on mobile devices (single-month view with horizontal preset scrolling)
- DateRangePicker day name headers now rotate correctly based on `FirstDayOfWeek` parameter
- DateRangePicker no longer highlights disabled dates within a selected range
- DateRangePicker selected day count excludes disabled dates
- DateRangePicker presets are ignored when all dates in the range are disabled

---

## 2026-02-08

### Added
- `CursorType` enum and `CursorExtensions.ToClass()` utility for mapping cursor types to Tailwind CSS classes
- Cursor and pointer-events conflict resolution groups in TailwindMerge
- Cursor behavior demo section on Button demo page
- `InputField<TValue>` component — generic typed input with automatic type conversion, formatting, validation, and parse error handling
- `InputConverter<TValue>` system with global, instance, and built-in default converter resolution for 15+ types
- `UpdateTiming` enum for Input and InputField — `Immediate` (default), `OnChange` (blur/Enter), and `Debounced` modes
- `DebounceInterval` parameter (default 500ms) for debounced value updates
- `UpdateTiming` and `DebounceInterval` parameters on `Textarea`, `InputGroupInput`, and `InputGroupTextarea` — matching the `Input` component pattern
- `DisableDebounce` and `DebounceInterval` parameters on `CommandInput`, `NumericInput<T>`, and `CurrencyInput` — debounce ON by default with selective immediate firing on blur/arrow keys
- Update Timing / Debounce demo sections with live value displays on Textarea, InputGroup, Command, NumericInput, and CurrencyInput demo pages
- InputField demo page with examples for all supported types and features
- `SetPosition()` and `ResetPosition()` methods on `ToastService` for runtime toast position control
- `TimelineConnectorFit` enum with `Spaced` and `Connected` options for controlling how connector lines fit between icons
- `ConnectorFit` parameter on `Timeline` component
- `ConnectorClass` parameter on `TimelineItem` for custom connector height overrides
- `Loading` parameter on `TimelineIcon` for isolated pulse animation
- Rich Content, Connector Fit, and Custom Connector Height demo sections for Timeline
- EditForm and EditContext integration for 14 input components (`Input`, `Textarea`, `InputGroupInput`, `InputGroupTextarea`, `NumericInput`, `CurrencyInput`, `MaskedInput`, `Select`, `Combobox`, `NativeSelect`, `DatePicker`, `TimePicker`, `ColorPicker`, `InputOTP`) — cascading `EditContext`, `ValueExpression`, field validation tracking, and merged `aria-invalid` state
- `Name` parameter on text input components with auto-fallback to `FieldIdentifier` for SSR form postback support
- Form Validation demo sections on 12 component demo pages showing EditForm with `DataAnnotationsValidator` and `ValidationMessage`

### Changed
- Button component now shows `cursor-pointer` by default and `disabled:cursor-not-allowed` when disabled, replacing `disabled:pointer-events-none` for better UX feedback
- Added Salary column with currency format (`C0`) to the DataTable demo Basic Table example
- Command palette keyboard shortcut changed from `Ctrl+K` to `Ctrl+I` across demo pages to avoid browser address bar conflict
- `CommandDemo` refactored to use `IKeyboardShortcutService` instead of raw JS interop for Ctrl+I shortcut registration

### Fixed
- DataTable global search now uses the column's `Format` string when converting values for search matching, consistent with how cell values are rendered
- Text input components (`Input`, `Textarea`, `InputGroupInput`, `InputGroupTextarea`) now normalize empty/whitespace strings to `null`, preventing inconsistent validation on nullable string properties (#99)
- Dropdown mispositioning when switching between multiple open MultiSelect components
- Stale portal content when interacting inside open popovers
- ContextMenu keyboard navigation breaking on repeated right-clicks on the same trigger
- Toast positioning demo now interactive with live position switching
- Timeline connector line no longer uses fixed height — dynamically stretches to match content height (#104)
- Timeline connector gap asymmetry between top and bottom icons resolved with symmetric spacing
- Timeline loading pulse animation no longer bleeds through icon ring onto connector line
- Timeline collapsible item chevrons now align consistently regardless of title length
- Menubar demo icon name corrected from `check-circle` to `circle-check`
- Timeline connector `z-index` changed from `z-10` to `z-[1]` to prevent overlap with overlays
- Timeline connector minimum height increased from `min-h-8` to `min-h-16` for better spacing

---

## 2026-02-07

### Added
- Timeline component with composable sub-components (Timeline, TimelineItem, TimelineIcon, TimelineConnector, TimelineContent, TimelineHeader, TimelineTitle, TimelineDescription, TimelineTime, TimelineEmpty)
  - Layout alignment options (Center, Left, Right, Alternate)
  - Icon variants (Solid, Outline) with status-based coloring
  - Connector line styles (Solid, Dashed, Dotted)
  - Loading state with pulse animation
  - Collapsible items support
  - Size presets (Small, Medium, Large)
- DataTableColumn `Format` parameter for custom formatting of cell values (e.g., date/number formats via `IFormattable`)
- DataTableColumn now supports nullable `TValue` types for columns with null values
- Custom variant/styling examples to Button, Badge, Alert, and Toast demo pages showing how to use the `Class` parameter for project-specific variants
- `Class` property on `ToastData` for custom toast styling via TailwindMerge
- SplitButton component — primary action button with a dropdown menu for secondary actions, composing Button + DropdownMenu with SplitButtonItem and SplitButtonSeparator sub-components

### Changed
- `blazorblueprint.css` removed from git tracking — now rebuilt automatically during build via MSBuild targets (Windows and Linux), eliminating merge conflicts across branches

### Fixed
- Infinite render loop when FloatingPortal is nested inside Dialog (e.g., Combobox in Dialog) — removed re-registration in `OnParametersSet` to match DialogPortal pattern
- Migrated all components to `ClassNames.cn()` for proper TailwindMerge support
- TailwindMerge incorrectly classified `border-dashed`, `border-dotted`, and `border-l-2` as border-color utilities, causing them to be dropped during class merging


---

## 2026-02-06

### Added
- Button component now supports `Href` and `Target` parameters, rendering as an `<a>` element for navigation links while preserving all visual styling
- ColorPicker alpha (A) input field alongside R/G/B for precise transparency control

### Changed
- Coding standards are now enforced at build time

### Fixed
- Resolved all build warnings and configured warnings-as-errors for stricter code quality
- ColorPicker alpha channel now displays clean 6-char hex with percentage instead of confusing 8-char hex format
- ColorPicker alpha precision no longer drifts on repeated interactions
- ColorPicker demo alpha preview CSS corrected for proper transparency rendering

---

## 2026-02-05

### Fixed
- Touch and drag interactions now work on mobile devices for Slider, RangeSlider, Resizable, and ColorPicker components (migrated from mouse events to Pointer Events)
- RangeSlider thumb z-index no longer appears above dialog overlays
- Removed duplicate sidebar.js script tags causing console errors in demos
- Fixed broken theme CSS and image asset paths in demo apps

---

## 2026-02-04

### Added
- Multi-hosting model demo support - demos now run in Auto, Server, and WebAssembly modes

---

## 2026-02-03

### Fixed
- ScrollArea overflow and viewport height constraints for proper scrolling
- Spinner custom color support restored
- Compiler warnings (CS1998, CS0414) resolved across components
- DropdownMenu components now use fully qualified names to avoid ambiguity

### Changed
- Renamed "BlazorBlueprint" to "Blazor Blueprint" in page titles and prose

---

## 2026-02-02

### Changed
- Project renamed from BlazorUI to BlazorBlueprint for v2.0.0
- Repository URL updated to blazorblueprintui/ui

### Fixed
- ApexCharts legend now uses theme-aware styles

---

## 2026-02-01

### Added
- Chart Components Library with 6 chart types built on Blazor-ApexCharts:
  - AreaChart (Default, Spline, Stacked, Stepline variants)
  - BarChart (Vertical, Horizontal, Stacked, StackedHorizontal, FullStacked, FullStackedHorizontal, Grouped variants)
  - LineChart (Default, Spline, Stepline, Dashed, Gradient variants)
  - PieChart (Pie, Donut, GradientDonut variants)
  - RadarChart (Default, PolygonFill, MultiSeries variants)
  - RadialChart (Default, SemiCircle, Gauge, Gradient variants)
- ChartContainer wrapper component for consistent card-like styling
- ChartConfig for series-to-label/color mapping with CSS variable integration

### Fixed
- Select dropdown scroll flash when opening with a selected item

### Docs
- Comprehensive theming guide (THEMING.md) covering CSS variables, dark mode, and customization
- Chart components README with architecture explanation and usage examples
- ApexCharts.js and Blazor-ApexCharts added to acknowledgments (MIT License)
- README updated with accurate component (65+) and primitive (15) counts

---

## 2026-01-31

### Added
- FloatingPortal component for unified floating content infrastructure (portal registration, positioning, lifecycle management)

### Changed
- PopoverContent, TooltipContent, HoverCardContent, and DropdownMenuContent primitives refactored to use FloatingPortal (~600 lines of duplicated code removed)

### Fixed
- Select dropdown positioning flash on open
- Controlled state support for all floating components (Popover, Tooltip, HoverCard, DropdownMenu)
- Tooltip positioning now correctly derives Side/Align from context Placement
- PopoverContent MatchTriggerWidth not working in Combobox and MultiSelect
- Duplicate margin in Select dropdown causing inconsistent spacing with other dropdowns

---

## 2026-01-30

### Added
- ResponsiveNav component set for mobile-friendly navigation:
  - ResponsiveNavProvider: Context provider with JS interop for mobile detection
  - ResponsiveNavTrigger: Hamburger menu button (visible only on mobile, below 768px)
  - ResponsiveNavContent: Mobile Sheet content wrapper with auto-close on navigate
- NavigationMenuDemo updated with responsive example showing search and notification icons

---

## 2026-01-29

### Added
- 9 new input and selection components:
  - ColorPicker: Visual color selection with hex/RGB input, preset colors, and optional alpha channel
  - CurrencyInput: Locale-aware currency input with 40+ currencies and automatic formatting
  - DateRangePicker: Date range selection with dual calendar view and preset ranges
  - FileUpload: Drag-and-drop file upload with image previews, validation, and progress tracking
  - MaskedInput: Input with structured formats (phone, SSN, credit card, custom masks)
  - NumericInput: Numeric input with increment/decrement buttons and min/max constraints
  - RangeSlider: Dual-handle slider for selecting value ranges
  - Rating: Star rating component with half-value support and custom icons
  - TimePicker: Time selection with 12/24-hour format and keyboard navigation

### Fixed
- TailwindMerge validation now supports CSS combinator characters (`>`, `+`, `~`)
- DataTable select-all checkbox no longer toggles before dropdown option is selected
- CurrencyInput and NumericInput focus ring moved to container level

### Performance
- DataTable selection optimized for large datasets

### Docs
- README updated with hero image and improved intro

---

## 2026-01-27

### Added
- DataTable select-all dropdown - when total items exceed current page, clicking select-all checkbox shows dropdown with options to "Select all on this page" or "Select all X items" across all pages
- EnableKeyboardNavigation parameter for Table and DataTable components
- CSS custom properties for typography (`--tracking-*` letter-spacing variables, `--font-sans/serif/mono` font family variables)
- New JS modules for better code organization: `element-utils.js`, `table-row-nav.js`, `virtualization-scroll.js`
- IDropdownManagerService interface for improved testability

### Changed
- Table Primitive refactored - removed unused FilteringState and ColumnFilter classes (filtering is now solely DataTable's responsibility)
- OnFilter callback signature changed from `EventCallback<(string?, Dictionary<string, string>)>` to `EventCallback<string?>` (BREAKING CHANGE)
- DataTable default PageSizes updated to include 5, InitialPageSize changed to 5

### Fixed
- **Security**: Replaced all `eval()` calls with proper JS modules across 6 components
- **Security**: Fixed cssText injection vulnerability in `match-trigger-width.js`
- **Security**: Added HtmlSanitizer to MarkdownEditor to prevent XSS attacks
- **Security**: Added input validation to DropdownManagerService, TailwindMerge, KeyboardShortcutService, Slider, and ResizablePanelGroup
- **Security**: Added CSS class pattern validation to reject dangerous patterns
- DataTable selection tracking and reference aliasing bug resolved
- DataTable checkbox double-toggle issue fixed with stopPropagation
- Table focus ring styles added for keyboard navigation visibility
- Table arrow keys no longer scroll page during row navigation
- Bare catch blocks replaced with specific exception types
- Null-forgiving operators replaced with null-coalescing fallbacks

### Performance
- PortalHost optimized with portal key change tracking to avoid unnecessary re-renders
- MultiSelect cached TriggerCssClass and added delegate caching for event handlers
- RichTextEditor added ShouldRender() optimization to prevent unnecessary renders
- RadioGroup cached enabled items list to avoid LINQ allocations
- DataTable optimized search filtering with extracted MatchesSearch() method
- Calendar cached JS module reference and implemented proper IAsyncDisposable
- TailwindMerge added ConcurrentDictionary cache for regex lookups, fixed double regex evaluation
- TableDataExtensions optimized pagination with GetRange() instead of Skip().Take()

---

## 2026-01-26

### Added
- CommandVirtualizedGroup component for efficient rendering of large item lists using Blazor's Virtualize
- EnableLazyLoading parameter for CommandVirtualizedGroup - loads items progressively as user scrolls
- Wrap-around keyboard navigation for virtualized groups (Up at first item jumps to last, Down at last jumps to first)
- ScrollToIndexAsync method for programmatic scrolling to any item in virtualized groups
- Global search feature in demo header with Ctrl+K keyboard shortcut
- OnKeyboardNavigationChanged event for coordinating focus state across components
- OnFocusChanged and OnSearchChanged targeted events for O(1) performance updates
- Calendar keyboard navigation (arrow keys, Home/End, PageUp/PageDown, Enter/Space to select)
- ShowMonthYearDropdowns parameter for Calendar - option to show simple text header instead of dropdowns

### Changed
- Command component now supports both regular CommandItem and virtualized groups
- Keyboard navigation unified across regular items and virtualized groups with proper wrapping
- CommandSearch updated to use lazy loading for all icon groups (Lucide, Heroicons, Feather)

### Fixed
- Command component performance improved from O(n) to O(1) re-renders on focus change
- CommandVirtualizedGroup virtualization fixed - removed overflow-hidden that clipped Virtualize spacer elements
- Hover/keyboard navigation conflict resolved - CSS hover suppressed during keyboard navigation
- CommandItem no longer causes page jump on keyboard navigation (affected Combobox)
- Scroll-into-view only triggers during keyboard navigation, not mouse hover
- Select dropdown scrollbar appearance fixed for Edge browser

---

## 2026-01-25

### Fixed
- Menubar now switches between menus with a single click (previously required double-click due to overlay blocking)

### Added
- DisplayTextSelector parameter for Select component - allows deriving display text from the selected value without waiting for dropdown items to render
- DayClass and CellClass parameters for Calendar component - allows custom styling of day buttons and cells

### Changed
- License changed from MIT to Apache 2.0 for BlazorBlueprint.Components and BlazorBlueprint.Primitives (icon libraries remain MIT)
- Added NOTICE file with attribution requirements for derivative works
- Combobox and MultiSelect focus mechanism replaced with event-based approach using OnContentReady
- MultiSelect search box styling now matches Combobox for visual consistency

### Fixed
- Calendar performance significantly improved through caching and elimination of redundant renders
- Select dropdown now scrolls to and centers the selected item when opened

---

## 2026-01-24

### Added
- KeyboardShortcutService for global keyboard shortcut management
- Functional keyboard shortcuts in DropdownMenu and Menubar demo pages
- KeyboardShortcut utility class for parsing shortcut strings (e.g., "Ctrl+Shift+N")

### Changed
- DropdownMenu demo updated to show functional shortcuts with visual feedback
- Menubar demo updated to show functional shortcuts with visual feedback

---

## 2026-01-23

### Changed
- RichTextEditor rewritten to use Quill.js v2 in headless mode with custom Blazor toolbar
- RichTextEditor now uses Blazor Blueprint components (NativeSelect, Dialog, Toggle, Button) instead of raw HTML elements
- Link insertion uses BlazorBlueprint Dialog instead of browser prompt for consistent UX

### Fixed
- RichTextEditor block format removal now preserves inline formatting (bold, italic, etc.)
- RichTextEditor uses Quill's getSemanticHTML() for normalized cross-browser HTML output
- RichTextEditor callback suppression prevents update loops during programmatic content changes

### Added
- RichTextEditor SetDeltaAsync/GetDeltaAsync methods for native Quill Delta format support
- RichTextEditor toolbar presets (None, Simple, Standard, Full, Custom)

---

## 2026-01-22

### Added
- Checkbox item support for DropdownMenu and Menubar components

### Changed
- DataTable now uses the enhanced Pagination component

### Fixed
- Select component shows display name instead of raw value
- Select component keyboard navigation reliability improved
- ContextMenu repositions correctly on right-click within trigger area

---

## 2026-01-21

### Added
- Calendar month/year selection grids for easier date navigation
- ShowOutsideDays parameter for Calendar component
- Alert redesign with semantic variants (default, destructive, warning, success, info)

### Fixed
- DatePicker nested portal click-outside issues resolved
- DatePicker month/year dropdown no longer closes unexpectedly during navigation

---

## 2026-01-20

### Added
- 26 new components achieving shadcn/ui parity:
  - **High priority**: Alert, AlertDialog, Progress, Spinner, Toast, Calendar, DatePicker, NavigationMenu
  - **Medium priority**: Breadcrumb, Carousel, ContextMenu, Drawer, Menubar, Pagination, ScrollArea, Slider, Toggle, ToggleGroup
  - **Low priority**: AspectRatio, Empty, InputOTP, Kbd, NativeSelect, Resizable, Typography

### Fixed
- Keyboard navigation improvements across components
- Various component bug fixes

---

## 2026-01-19

### Added
- AutoClose parameter for MultiSelect component

### Fixed
- MultiSelect rebuilt using primitives architecture
- MultiSelect click-outside behavior corrected

---

## 2026-01-15

### Changed
- Website moved to separate repository

### Fixed
- Nested portal infinite loop prevention

---

## 2025-12-16

### Fixed
- Portal synchronization improvements
- Scroll jump prevention in portal-based components

---

## 2025-12-10

### Changed
- Comprehensive README documentation updates

---

## 2025-12-08

### Added
- AsChild pattern for trigger and close components

### Fixed
- UI jump in portal-based components

---

## 2025-12-07

### Fixed
- MultiSelect stale callback bug
- Accordion and Collapsible animation issues

---

## 2025-12-06

### Added
- MultiSelect component

### Fixed
- Primitives package reference update

---

## 2025-11-16

### Added
- Icon libraries expansion (Heroicons, Feather, Lucide)
- Website infrastructure
- DevFlow workflow system
- LLM documentation structure

### Changed
- GitHub Actions updates

---

## 2025-11-15

### Added
- Initial release v1.0.0-beta.1
