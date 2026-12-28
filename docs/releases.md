# Release and migration

## 0.9.0-preview.2

Manual edit completions now use a focused list. Next and Previous navigate
the rows. AcceptSuggestion replaces the completion range without committing.
DismissSuggestions returns to the editor without changing the draft.

## 0.9.0-preview.1

This MIT preview targets .NET Standard 2.0 and .NET 10. The latter runs
trimming and NativeAOT analyzers. Publish an application to exercise its
specific features under NativeAOT. The package includes XML documentation,
the reference guides and the license.

### Migrating an embedded host

1. Reference the package or project from a separate assembly. Remove linked
   NodeUI sources and any partial classes extending library types.
2. Create a UIOptions instance for each UIManager. Supply Say, Braille,
   Translate, Has, clipboard, IME and logging delegates as needed. English.Format
   provides the built-in fallback. Use Host.Default only when sharing configuration
   deliberately. Only the parameterless constructor updates UIManager.Instance.
3. Map device events to UIActions or application IDs. Send committed text with
   DispatchText and preedit via UpdateComposition. An adapter that resolves a
   chord for a particular scope can use PreviewInput and ExecuteAction with a
   derived InputEvent. Subscribe to ActionRegistered and ActionRemoved after
   reading the scope's existing Actions. Clean up at BindingsCleared and Stopping.
4. Use RememberChild and RememberChildKey for initial positioning. Use
   CaptureFocus and RestoreFocus for mounted replacements. Use Refocus to
   reread the same item. EditBox.CommitOnActivation replaces EnterToCommit.
5. Pump BeginTick and EndTick on the owner thread. Dispose the manager on
   shutdown. Stop permits restarting it and preserves registered actions.

### Release verification

Run the README checks in a clean checkout. Pack validates compatible framework
surfaces. For subsequent published versions supply PackageValidationBaselineVersion
with the preceding stable version on the restore source. Treat incompatible API
changes as major releases after 1.0. Use a new prerelease version for every
distributed preview. The console example pins an exact version and uses a
local-only NuGet source. Update its version alongside the project.

CI verifies the managed targets, packaged console consumer and native executables
on Windows and Linux. Publication is a separate maintainer action.
