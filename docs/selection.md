# Selection and dropdowns

Set SelectionMode on a ListWidget, Tree, Item branch, Grid or DataTable. Collections default to
None. Single selects one key, Multiple toggles independent keys and Extended adds ranges.
SelectionModel<T> stores keys independently of focus. Use Set, Toggle, Replace, Clear, Contains
and Snapshot. Set MinSelections, MaxSelections or AllowEmptySelection to constrain the set.
SelectionChanging can veto the entire proposed set. SelectionChanged observes the applied set.

Ctrl+Space toggles the focused item. Space also works when a child does not claim it.
Ctrl+A selects available items. Shift+Up and Shift+Down extend from the anchor in Extended
mode. Hidden and disabled items are skipped. Tables select rows by default and grids select
cells, extending vertically. SelectionKey overrides the default focus key. Use stable keys for
virtualized content. Ranges and select-all on a generic virtual collection operate on mounted
rows. The host can use Replace with keys from its complete data source.

## Dropdowns

```csharp
var languages = new Dropdown<string>("languages", new[] {
    new DropdownOption<string>("en", "English", "en-US"),
    new DropdownOption<string>("fr", "French", "fr-FR")
}) {
    SelectionMode = SelectionMode.Multiple,
    MaxSelections = 2,
    Placeholder = "Choose languages"
};
languages.SetSelectedValues(new[] { "en-US" }, silent: true);
languages.TypedSelectionChanged += values => SaveLanguages(values);
```

Dropdowns only accept existing options. Use EditBox suggestions for free text.
Closed dropdowns ignore printable text. Enter, Space and Alt+Down open the list at the
selected visible option or the first visible option. Browse with arrows, Home, End and
Page Up or Page Down. Typeahead operates inside the open list. Escape first clears an
active search and then cancels. Alt+Up closes. Tab and Shift+Tab return to panel navigation.

Single selection accepts Enter or Space. For Multiple and Extended, toggle with Space or
Ctrl+Space and confirm with Enter. Ctrl+A in a dropdown selects eligible options across
its entire option catalog. Use ActiveOption for focus previews, PendingIds for the open
session and SelectedIds or SelectedValues for the committed set. SelectionSummary controls
collapsed speech. RawValue is a single object or an object array in multiple mode.

OnConfirm is the default commit mode. Immediate applies toggles as they happen. OnClose
also accepts pending changes on ordinary closure. Explicit lets the host call Commit().
Cancel discards pending changes and leaves already committed changes intact. CloseOnSelect
can keep the list open while the host waits for an authoritative result. SelectionChanging
and the existing value-change preview can veto a commit. LastCloseReason records closure.
Focus loss and removal clean up without a veto. Programmatic silent synchronization does
not invoke the setter or user selection events.

## Dynamic options

SetOptions and SyncOptions reconcile by ID. Assign stable IDs when reordering. AddOption,
UpdateOption, MoveOption and RemoveOption use the same reconciliation. MissingSelection
controls what happens when a committed option disappears. Use Hidden, Enabled, Description,
DisabledReason and Keywords for live availability and accessible discovery.

OptionsProvider accepts a cancellation token and returns the option catalog asynchronously.
Opening an empty provider-backed dropdown requests it. ReloadOptions refreshes or retries.
Check IsLoading and LoadFailed. Complete UI work by pumping manager ticks. Set Pagination
and Virtualize before supplying options to materialize just one page of widgets. The
catalog itself stays in memory for typeahead and stable ID lookup.

Tests cover closed input, focus and selection separation, cancellation, retained option
identity, hidden options, typed values, range selection, limits, asynchronous loading,
cross-page search, grid cells, disabled rows and Tab exit.
