## What's New in v4.2.1

### Breaking Changes

- **Dependencies**: `Microsoft.AspNetCore.Components.Web` is now 10.0.16. Version 10.0.14 pulls in `Microsoft.Extensions.Validation` 10.0.14, which has a high-severity denial-of-service vulnerability (CVE-2026-136568, GHSA-rqwp-67g9-2w53).
- **BbDataGrid**: new `SelectedItems` parameter. A page that already wrote `SelectedItems="..."` or `@bind-SelectedItems` had its value ignored; the grid now selects those rows.
- **BbMultiSelect, BbFormFieldMultiSelect, BbCommandDialog**: new `SearchQuery` parameter. A page that already wrote `SearchQuery="..."` or `@bind-SearchQuery` had its value ignored; the search box now shows that text. `BbCommandDialog` invokes `SearchQueryChanged` with an empty string when it closes with a search typed in, and its `Shortcut` now invokes `OpenChanged`.
- **Charts**: chart text uses the font of the element the chart sits in instead of ECharts' default. Set CSS `font-family` on the chart, or `textStyle.fontFamily` in the option, for a different font.

### Bug Fixes

- **Text inputs** (`BbInput`, `BbInputField`, `BbTextarea`, `BbInputGroupInput`, `BbInputGroupTextarea`): on Blazor Server with `UpdateTiming.Immediate` or `Debounced`, typed text is no longer replaced by an older value when the server answers late, and typing mid-text no longer moves the caret to the end. A value the server sets is applied once it has caught up with the typing.
- **BbDataGrid**: `@bind-SelectedItems` works in both directions.
- **BbMultiSelect, BbFormFieldMultiSelect, BbCommandDialog**: `@bind-SearchQuery` works in both directions.
- **BbTreeView**: dragging shows where the node will land. The drop line, the drop target's row and the dragged node are styled in the stylesheet (`.bb-tree-drop-indicator`, `.bb-tree-drop-target`, `[data-dragging]`), and the line for a drop after an expanded node is drawn below its children.
- **Charts**: text is no longer drawn in ECharts' default font (Microsoft YaHei on Windows).
- **BbSelect**: Escape closes the list straight after it is opened with the mouse in Safari, and the open list keeps its own compositing layer for Safari on iPhone, which could leave it unpainted.
- **BbDashboardGrid**: an idle grid in .NET MAUI Blazor Hybrid no longer compacts its layout about 250 times a second. A compact that moves nothing no longer re-renders or raises `OnLayoutChanged`.
- **Keyboard shortcuts**: a `keydown` with no `key` (picking an autofill value in Chrome or Edge) no longer throws.

### Performance

- **BbDataGrid**: a page change or sort renders each row once, instead of two to four times. Opening a column's filter or menu no longer re-renders the rows, body cells render as plain `<td>` elements, and per-cell classes and offsets are computed once per render. In a published WebAssembly build at 100 rows, a page change takes about 34 ms.
- **ClassNames.cn()**: results are cached, so components that build the same classes on every render skip the Tailwind merge.

See the full changelog: https://github.com/blazorblueprintui/ui/blob/main/CHANGELOG.md
