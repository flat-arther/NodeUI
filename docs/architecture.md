# Architecture and acceptance criteria

A manager owns a layered queue of roots and one active path. A widget has one structural parent, stable logical focus keys and an independent instance identity. Navigation can expose other ordered views of that structure. A search result carries its own ordinal. A reread never simulates leaving and entering a control.

Use events to signal changes and read external predicates on demand on the owning thread. Preview intentional operations before mutation. Committed changes and authoritative removal cannot be vetoed. Batch related changes and repair focus once. Keep equivalent refresh silent and preserve pending navigation speech.

Role, checked state, availability, selection, expansion, description and value are independent. Inline branches participate in traversal. Submenus own a local scope. Specialized controls own their private children. Hosts supply output, localization, keyboard translation, composition, clipboard and logging. No runtime code generation or engine references.

Regression checks exercise mounted widgets through dispatch and recorded output, including cancellation, replacement, result counts, same-focus searches, navigation and teardown. Exercise both framework targets and publish a real native consumer. Track virtualization, selection, editing, async lifetime, live regions and diagnostics alongside ordinary controls.

## Consumer guide

Use stable widget IDs within a manager. Assign FocusKey when a logical row can change instance
or move. Use unique keys in the subtree being restored. DataKey can carry a separate business
identity. SyncChildren validates its input keys, updates retained instances and removes stale
children. Batch groups mutations for focus repair. It does not roll back host side effects.

Use a Panel for Tab traversal, a ListWidget for sequential navigation, a Tree for structural
navigation. Expandable ListWidget entries open local submenus by default. Set
`ChildExpansion = ExpansionMode.Inline` for an inline list, or override `ExpansionMode` on
one item. HorizontalList and Tree default to inline expansion. Right expands inline and a second Right enters. Submenus enter on the first Right.
Left returns, and Escape closes a submenu. Space toggles a checkbox independently. Sliders and
editors retain their own arrow bindings. Use ChildrenProvider for synchronous lazy children.

BeforeAction and AfterAction observe operations on the target and ancestors. PreviewAction runs
from root to parent. Cancel prevents an intentional operation. StopPropagation ends routing.
Command events surround bound handlers, including a handler which decides to pass input through.
Value and activation completion is deferred for mounted widgets and immediate for detached
widgets. Focus repair after removal cannot be vetoed. OnFocus and other On-prefixed sources
retain the original ordered subscription API for existing applications. Their Before focus
phase is an entry notification. Use FocusChanging to veto an intentional move.

Host supplies shared application defaults for localization, input, output and clipboard integration.
Set defaults before creating a manager. Each manager has its own roots, focus, history, search and
Output. The legacy Instance property points to the latest manager. Use explicit manager references
when hosting multiple interfaces. Dispatch directly for separate input streams. Subscribe to
Announced to mirror output to braille or a diagnostic transcript. Use Inspect for structural data.
Set HistoryLimit to enable Back. A LiveRegion suppresses unchanged messages within a mount.

For external state, use Dynamic getters and call Refresh from host notifications. Use MountLifetime
to cancel asynchronous work on detach. Marshal completion to the owning thread and recheck the token
before applying results. Use Busy and per-action availability while waiting. External transactions
remain host-owned. Generic widget code uses explicit delegates and named localization arguments.
The inherited source has nullable warning regions. New APIs use nullable annotations.

## Pagination

Lists (including horizontal lists), trees, individual Item branches, grids and data tables
share CollectionContainer. They start in PaginationMode.None with continuous navigation.
Enable paging on the collection that owns the rows.

```csharp
var results = new ListWidget("results") {
    Pagination = new PaginationOptions(PaginationMode.Automatic, pageSize: 25),
    PageSize = 10
};
results.PageChanging += (_, e) => {
    if (e.Source == results && editing) e.Cancel();
};
results.PageChanged += (_, e) => {
    if (e.Detail is PageChange change) ShowPage(change.Page);
};
```

PageSize on Container is the keyboard stride for Page Up and Page Down. Pagination.PageSize
is the number of rows per page. Automatic allows ordinary navigation across boundaries.
Manual keeps directional navigation within the current page. WrapAround still applies to
lists. Bind NextPage, PreviousPage, FirstPage, LastPage or GoToPage to host actions for
explicit changes. Page numbers start at one. CurrentPage and PageCount are zero when
empty or paging is off. TotalItems counts rows. GoToIndex uses a zero-based row index.
Explicit page changes land on the first accessible row, keeping the column where possible.
Invalid and redundant page requests return false. Set announcePage to false to suppress
page announcements. Search positions always refer to the matches.

In-memory paging retains widgets and focus keys. Typeahead and direct focus can reach
other pages even in manual mode. Trees count expanded inline rows in traversal order.
A manually paged branch contributes its current window to the containing tree. Grids
count physical row slots. The data table header sits outside the data pages.

### Loading a page at a time

Configure Pagination first. Lists, trees and Item branches support SetPageSource.
The source supplies one navigable widget per top-level index. Use stable IDs and keep
persistent state in the model because leaving a page destroys its widgets.

```csharp
results.SetPageSource(records.Count, i => new Button(records[i].Id) { Label = records[i].Name });
results.SearchIndices = query => index.FindMatchingIndices(query);
```

SearchIndices accepts the folded query and returns ordered zero-based indices across the
data set. Without it, typeahead searches mounted widgets. For deferred loading, pass an
Action<PageRequest> to SetPageSource. Fetch Start and Count, then call Complete(rows) or
Cancel() on the owning UI thread. A successful navigation request can still be pending.
Use IsPageLoading for progress and PageChanged for completion. Superseded or detached
requests return false on completion. ClearPageSource removes the managed rows and allows
pagination to be reconfigured. Grids and tables use their existing in-memory data APIs.

The checks cover cancellation, uneven and empty pages, keyboard stride, cross-page search,
branch collapse, column preservation, stale loads and a 100,000-row source on both managed
targets and the native executable.

## Host output and diagnostics

Each mounted widget resolves Services through its manager. Detached widgets use
Host.Default. Use independent options for independent contexts. Custom translators
must also supply Has for role and table label lookup. Localize count forms using
the count argument. The host chooses its plural rules.

AccessibleNode snapshots include role, hierarchy depth, stable key, spoken fields,
state and local action IDs. Read the manager's GetAvailableActions for routed
commands. Minimal verbosity skips descriptions, positions and shortcuts. Detailed
verbosity appends ContextHint when supplied. FormatBraille receives a separate
snapshot during focus reading. LivePriority.Immediate delivers now, Polite keeps
the latest text per region until EndTick and Off suppresses delivery.

Diagnostics.GetTree and GetFocusPath snapshot identity without reading text.
Diagnostics.Validate checks membership, parent links, IDs, focus visibility and
the active root. Run it after a batch or a turn. The checks executable includes
a reproducible 1,000-operation mutation sequence and 100 random page jumps on
a virtual source with one million rows. The allocation bound counts created rows,
independent of machine speed.
