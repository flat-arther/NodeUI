# Editing text

Use EditBox for editing or read-only review. SetText synchronizes authoritative host text,
resets history and bypasses interactive input policies. Text holds the committed value.
Buffer holds the draft. Use InsertText or ReplaceRange for interactive changes. Ranges are
half-open UTF-16 offsets. Caret movement respects character boundaries.

```csharp
var amount = new EditBox("amount") {
    Mode = EditMode.Decimal, Multiline = false, Minimum = 0, Maximum = 1000,
    DecimalPlaces = 2, NumericFormat = "F2", Required = true
};
var notes = new EditBox("notes") {
    Multiline = true, MaxLength = 500, LengthUnit = TextLengthUnit.Graphemes,
    MaxLines = 10, AutoIndent = true, Placeholder = "Write a note"
};
notes.Feedback.RemainingThresholds = new[] { 100, 50, 10 };
```

Shift+Enter inserts one newline in an active writable multiline field. Plain Enter follows
CommitOnActivation. Leave TabText unset for normal Tab navigation, or set it to a tab or spaces
for indentation. Ctrl+Z and Ctrl+Y use the bounded HistoryLimit. Overwrite replaces the next
character on typing. SetSelection takes anchor then caret. GoToLine is one-based.
Hosts can bind Find, FindNext, FindPrevious, ReplaceAll, SelectWord, SelectLine,
SelectParagraph, MoveCurrentLine, DuplicateLine, DeleteLine, ReadCounts and ReadPosition.
WordBoundary customizes breaks inside words. Paragraphs use authored newlines.

## Input and validation

EditMode includes letters, digits, alphanumeric variants, decimal, integer, binary, hexadecimal,
phone, email and URL. Email and phone checks are basic syntax checks. Add domain rules using
Validators. Numeric fields use Culture (invariant by default). A sign alone is valid during
entry. Minimum, Maximum and final parsing apply on submission. Use Digits for PINs.
AllowedCharacters overrides the mode character set. AdditionalCharacters adds exceptions.
ProhibitedCharacters takes precedence. TransformInput, Casing and Whitespace handle normalization.
MaxLength aliases MaxCharacters. UTF-16 remains the default for engine compatibility. Scalars,
graphemes and UTF-8 bytes are available. MaxWords and MaxLines apply while editing.
MinWords and MinLength apply on validation. InvalidPaste controls filtering and overflow.
InputMask accepts # for a digit, A for a letter and X for a letter or digit, e.g. XX-####.
Other characters are literals. Use FormattedText for presentation. Buffer retains raw input.

TextChanging can cancel a change or replace Proposed. TextChanged follows accepted edits.
Undo and redo can be vetoed, and history snapshots cannot be rewritten. OnTextChange also
observes host synchronization. Lifecycle, selection, caret, clipboard, undo and validation
events expose matching before and after notifications. Use Cancel() on a before event.
Validator guards proposed edits. Validators and CommitValidator check complete text.
ValidateWhileTyping and ValidateOnFocusLeave opt into extra checks. Commit returns false
while async validation is pending. Observe IsValidating, LastValidation, ValidationFailed
and Committed. Supply AsyncValidator with cancellation support. Keep pumping manager ticks
on the owner thread. Changes, cancellation and detach invalidate pending results.
CommitOnBufferChanged is live mirroring and bypasses commit validation.

## Feedback and privacy

Feedback controls echo, punctuation, capitals, indentation, thresholds, navigation, paste,
deletion and host-supplied cues. AnnounceRejections opts into spoken input errors.
UsePassword configures single-line sensitive input. Pass pin true for digits. Sensitive
fields suppress suggestions, copy, cut and undo by default. AllowPaste can disable paste.
CanReveal permits an explicit Reveal on the focused field. Only DisplayText reveals the value.
Conceal or leaving focus masks it again. MaskCharacter and AnnouncePasswordLength control output.

Masking is a presentation policy. The owning application, typed text listeners and validators
still receive raw strings. Avoid logging them or returning secrets in error messages.
Destruction releases document references. Managed strings cannot be reliably erased in place.

## Suggestions

Set Suggestions to TextSuggestions with Items, Provider or AsyncProvider. Choose Prefix,
Substring or Fuzzy matching. MinimumLength, DelayMilliseconds and HistoryLimit are configurable.
The default Suggest mode announces the count when matches change. OpenSuggestions
requests a list even below MinimumLength. Focus moves into the list. NextSuggestion and
PreviousSuggestion wrap. AcceptSuggestion replaces the text without committing.
DismissSuggestions leaves the draft intact. See [default keyboard reference](actions.md).

Use CompleteWord to replace the whitespace-delimited token at the caret or FirstWordOnly
to restrict completion to a leading command. Choices supplies TextSuggestion objects
with insertion text, spoken label, description and application value. Prefix matches
precede substring and fuzzy matches. ResultLimit zero leaves results unlimited.
Announcement supports Count, First, Both and None. Append selects an inline suffix
for prefix matches. SuggestAppend also announces matches. Opening, changing and
accepting have cancellable before events and corresponding after events.

HistoryLimit defaults to zero. A positive limit remembers distinct committed inputs
on the TextSuggestions instance. PreviousInput and NextInput recall older and newer
entries and restore the unfinished draft at the newest end. Set IncludeHistory to
false to keep history separate from completion results. Use a separate instance
per field unless sharing input history is intentional. Sensitive fields suppress both.
Providers should return data only. The async provider can run on a worker thread after debounce.
Results are applied on the UI thread. Use RefreshSuggestions for an explicit refresh.

Run the tests project on both targets and publish its native executable. The editor cases cover
newline dispatch, history, mask formatting, Unicode limits, numeric validation, edit cancellation,
private output, suggestions, document operations and stale async results.

## Suggestion list focus

OpenSuggestions mounts a temporary ListWidget under the editor. Its rows receive
focus and ordinary list navigation, including Home and End. AcceptSuggestion
replaces the requested range and returns focus without committing the editor.
DismissSuggestions preserves the draft. Hosts can inspect SuggestionList while
open and use NextSuggestion and PreviousSuggestion as navigation aliases.
