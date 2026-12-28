# Default keyboard reference

The host maps device input to action IDs. Inkbound and the SDL3 demo share the [reference keyboard profile](../examples/KeyboardProfile.cs). NodeUI installs no shortcuts. A host can poll controllers or subscribe to engine input events. Deliver transitions on the UI thread.

```csharp
var actions = ui.GetAvailableActions();
bool handled = ui.Dispatch("Next");
ui.Dispatch("Next", ActionPhase.Repeated);
ui.Dispatch("Next", ActionPhase.Released);
ui.DispatchText("a");
ui.UpdateComposition("ab");
```

Use committed text for editing and typeahead. Send IME preedit separately and clear it when composition ends. Avoid sending a consumed shortcut as text. A closed dropdown ignores printable input.

Inspect each scope's `Actions` for registration order, descriptions, help and repeat policy. Use `GetAvailableActions(phase)` for live discovery. Resolve competing shortcuts in the host using the current focus path. Stop when dispatch returns true. A trapped scope consumes unhandled input. Manager actions include global path reading and active search commands.

```csharp
button.RegisterAction(new UIAction {
    Id = "Inventory.Inspect",
    Description = "action.inspect",
    AllowRepeat = false,
    Available = () => CanInspect(),
    Action = input => { Inspect(); input.Prevent(); }
});
```

Use UIActions constants for built-in IDs and strings for custom commands. A
manager action with Global set takes precedence over the active focus path.
Other manager actions run last. Priority orders discovery within each scope,
highest first, with registration order breaking ties. Set it before registration.
Cancel a before event to veto the operation, StopPropagation to stop event routing,
and Prevent on input to consume the command.

Registration replaces an ID on the same scope. Call `RemoveAction` to unregister it. Use side-effect-free predicates for availability and context. The cancellable Command event precedes execution and the after event follows execution. Call `Prevent()` in the handler to consume the action. Set `Phase` to `ActionPhase.Released` for release actions.

## Reading the reference

Containers expose actions according to their navigation policy. Panels use control traversal. Lists and trees use item traversal and share paging. Horizontal lists override the direction keys. Items use Enter for activation. Buttons, radio buttons and table rows also support Space. MenuItem uses Enter only. For multiple dropdown selection, Space toggles an option and Enter confirms. Suggestion commands take priority while suggestions are visible.

## UIManager

| Action | Default input |
| --- | --- |
| `UI.ReadPath` | Shift+F2 |
| `Search.Clear` | Escape |
| `Search.Backspace` | Backspace |

## Expandable widgets

| Action | Default input |
| --- | --- |
| `Branch.Expand` | RightArrow |
| `Branch.Open` | Enter |
| `Branch.Collapse` | LeftArrow |
| `Branch.Cancel` | Escape |
| `Branch.Previous` | UpArrow |
| `Branch.Next` | DownArrow |

## Buttons and radio buttons

| Action | Default input |
| --- | --- |
| `Activate` | Enter / Space |

## Tri-state checkbox

| Action | Default input |
| --- | --- |
| `Toggle` | Space |

## Panels, lists and trees

| Action | Default input |
| --- | --- |
| `SearchBackspace` | Backspace |
| `SearchClear` | Escape |
| `NextControl` | Tab |
| `PreviousControl` | Shift+Tab |
| `First` | Home |
| `Last` | End |
| `PagePrevious` | PageUp |
| `PageNext` | PageDown |
| `Previous` | UpArrow |
| `Next` | DownArrow |

## HorizontalList

| Action | Default input |
| --- | --- |
| `Previous` | LeftArrow |
| `Next` | RightArrow |

## DataTable

| Action | Default input |
| --- | --- |
| `Up` | UpArrow |
| `Down` | DownArrow |
| `Left` | LeftArrow |
| `Right` | RightArrow |
| `First` | Home |
| `Last` | End |
| `RowFirst` | Shift+Home |
| `RowLast` | Shift+End |
| `TableFirst` | Ctrl+Home |
| `TableLast` | Ctrl+End |
| `PreviousColumn` | Ctrl+LeftArrow |
| `NextColumn` | Ctrl+RightArrow |
| `Activate` | Enter / Space |

## Dialog

| Action | Default input |
| --- | --- |
| `Cancel` | Escape |
| `DefaultAction` | Enter |
| `PreviousButton` | UpArrow |
| `NextButton` | DownArrow |

## Dropdown

| Action | Default input |
| --- | --- |
| `Cancel` | Escape |
| `Open` | Enter / Space / Alt+DownArrow |

## Open dropdown and options

| Action | Default input |
| --- | --- |
| `CloseOptions` | Alt+UpArrow |
| `ToggleOption` | Space |

## EditBox

| Action | Default input |
| --- | --- |
| `Cancel` | Escape |
| `Indent` | Tab |
| `Newline` | Shift+Enter |
| `DeleteBack` | Backspace |
| `DeleteWordBack` | Ctrl+Backspace |
| `DeleteForward` | Delete |
| `DeleteWordForward` | Ctrl+Delete |
| `CursorLeft` | LeftArrow |
| `SelectLeft` | Shift+LeftArrow |
| `WordLeft` | Ctrl+LeftArrow |
| `SelectWordLeft` | Ctrl+Shift+LeftArrow |
| `CursorRight` | RightArrow |
| `SelectRight` | Shift+RightArrow |
| `WordRight` | Ctrl+RightArrow |
| `SelectWordRight` | Ctrl+Shift+RightArrow |
| `LineStart` | Home |
| `SelectToLineStart` | Shift+Home |
| `LineEnd` | End |
| `SelectToLineEnd` | Shift+End |
| `DocumentStart` | Ctrl+Home |
| `DocumentEnd` | Ctrl+End |
| `SelectToDocumentStart` | Ctrl+Shift+Home |
| `SelectToDocumentEnd` | Ctrl+Shift+End |
| `LineUp` | UpArrow |
| `LineDown` | DownArrow |
| `SelectLineUp` | Shift+UpArrow |
| `SelectLineDown` | Shift+DownArrow |
| `ParagraphUp` | Ctrl+UpArrow |
| `ParagraphDown` | Ctrl+DownArrow |
| `SelectParagraphUp` | Ctrl+Shift+UpArrow |
| `SelectParagraphDown` | Ctrl+Shift+DownArrow |
| `Copy` | Ctrl+C |
| `Cut` | Ctrl+X / Shift+Delete |
| `Paste` | Ctrl+V / Shift+Insert |
| `Undo` | Ctrl+Z |
| `Redo` | Ctrl+Y |
| `SelectAll` | Ctrl+A |
| `EditOrCommit` | Enter |

## Grid

| Action | Default input |
| --- | --- |
| `Up` | UpArrow |
| `Down` | DownArrow |
| `Left` | LeftArrow |
| `Right` | RightArrow |
| `First` | Home |
| `Last` | End |
| `FirstGrid` | Ctrl+Home |
| `LastGrid` | Ctrl+End |
| `PreviousColumn` | Ctrl+LeftArrow |
| `NextColumn` | Ctrl+RightArrow |

## List and tree selection

| Action | Default input |
| --- | --- |
| `SelectToggle` | Ctrl+Space |
| `SelectRow` | Space |
| `SelectRows` | Ctrl+A |
| `ExtendUp` | Shift+UpArrow |
| `ExtendDown` | Shift+DownArrow |

## TabControl

| Action | Default input |
| --- | --- |
| `NextControl` | Tab |
| `PreviousControl` | Shift+Tab |
| `NextPage` | Ctrl+Tab |
| `PreviousPage` | Ctrl+Shift+Tab |
| `SelectPage.<index>` | Ctrl+1 through Ctrl+0 for the first ten pages, starting at index 0 |

## Edit box suggestions

Ctrl+Space opens a focused list. Up and Down use ordinary list navigation.
Home and End jump to the first and last results. Enter accepts without submitting
and Escape returns to the unchanged draft. Page Up and Page Down recall history
while editing with the list closed.


| Action | Default input |
| --- | --- |
| `NextSuggestion` | DownArrow |
| `PreviousSuggestion` | UpArrow |
| `OpenSuggestions` | Ctrl+Space |
| `AcceptSuggestion` | Enter |
| `PreviousInput` | PageUp |
| `NextInput` | PageDown |
| `DismissSuggestions` | Escape |

## Items and trees

| Action | Default input |
| --- | --- |
| `Activate` | Enter |
| `Expand` | RightArrow |
| `Collapse` | LeftArrow |
| `ToggleExpand` | Enter |
| `FirstTree` | Ctrl+Home |
| `LastTree` | Ctrl+End |

## Sliders and checkboxes

| Action | Default input |
| --- | --- |
| `Minimum` | Home |
| `Maximum` | End |
| `Decrease` | LeftArrow |
| `Increase` | RightArrow |
| `PageDecrease` | PageDown |
| `PageIncrease` | PageUp |
| `Toggle` | Enter / Space |

## Additional controls

| Control | Actions | Default input |
| --- | --- | --- |
| Toolbar | Previous, Next | Left and Right |
| SpinBox | Increase, Decrease | Up and Down |
| DocumentViewer | PreviousSection, NextSection, FollowLink | PageUp, PageDown, Enter |

SpinBox edits a decimal draft and respects Step, Minimum, Maximum and Culture.
Commit validates the draft. DocumentViewer.SetDocument takes one-based heading
lines and link callbacks. The viewer inherits read-only navigation and search.
ProgressBar.Report accepts 0 through 100 or null for indeterminate work.
StatusRegion.Publish and ProgressBar use polite live regions by default. Both
coalesce updates until EndTick and ignore hidden or inactive roots.
