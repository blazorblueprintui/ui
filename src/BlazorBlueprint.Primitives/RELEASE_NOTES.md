## What's New in v4.2.2

### Breaking Changes

- **Dependencies**: `Microsoft.AspNetCore.Components.Web` is now 10.0.16. Version 10.0.14 pulls in `Microsoft.Extensions.Validation` 10.0.14, which has a high-severity denial-of-service vulnerability (CVE-2026-136568, GHSA-rqwp-67g9-2w53).
- **DataGridContext**: sorting and paging (`ToggleSort`, `SetSort`, `GoToPage`, `NextPage`, `PreviousPage`, `ChangePageSize`) now run the sort or page callback before raising the state-changed notification, so a subscriber sees the state after the callback has run.

### Bug Fixes

- **Select**: Escape closes the list straight after it is opened with the mouse in Safari, where it was ignored until the list had taken focus.
- **Keyboard shortcuts**: a `keydown` with no `key`, which Chrome and Edge fire when a value is picked from the autofill list, no longer throws on every page.

### Performance

- **BbDataGrid**: a grid whose parent owns both its rows (`ManualPagination`) and its bound `State` no longer renders itself after a state change as well as through its parent, so each row renders once per page change or sort instead of twice.

See the full changelog: https://github.com/blazorblueprintui/ui/blob/main/CHANGELOG.md
