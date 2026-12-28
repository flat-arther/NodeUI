# NodeUI

A headless, keyboard-navigable UI for .NET Standard 2.0 and .NET 10. The library has no game or screen reader dependency. It originated in the Inkbound Access widget framework.

I maintain NodeUI primarily for personal use in my own projects. You are welcome to use, modify, and share it under the [MIT license](LICENSE).

```csharp
using NodeUI;
using NodeUI.Widgets;

using var ui = new UIManager(new UIOptions { Say = Console.WriteLine });
ui.Start();
var settings = new Tree("settings") { Label = "Settings" };
var audio = settings.Add(new Checkbox("audio") { Label = "Audio", RawValue = true });
audio.AddChild(new Slider("volume") { Label = "Volume" });
audio.ValueChanging += (_, e) => Console.WriteLine(e.Name);
ui.Add(settings);
ui.BeginTick();
ui.EndTick();
ui.Dispatch("Branch.Expand");
ui.Dispatch("Branch.Expand", ActionPhase.Released);
ui.BeginTick();
ui.EndTick();
```

See [default keyboard reference](docs/actions.md) for host integration and per-widget defaults.

Lists, trees, grids and tables support optional [pagination](docs/architecture.md#pagination). Lists and trees can load one page at a time.

See [selection and dropdowns](docs/selection.md) for choice controls and shared selection.

See [editing text](docs/editing.md) for editing policies, validation, privacy and suggestions.

Call the manager on one thread. A turn runs pending callbacks and coalesces announcements.
Use the host event loop or pump turns after input and external notifications. No timer is required to detect changes.
See [architecture](docs/architecture.md) for ownership and verification.

## SDL3 demo

Run the keyboard-driven trail planner from this checkout with a .NET 10 or newer SDK.

```sh
dotnet pack src -c Release -o artifacts
dotnet run --project examples/SdlDemo -c Release
```

Press **Enter** on the trail name, type **Ce**, then press **F2**.
Use Down and Enter to accept Cedar Falls, then Enter again to commit.
Tab to walking pace, press Enter, type **b** and press Enter to choose Brisk.
Tab to distance and adjust with Left or Right. Tab to the lunch stop and
press Space to toggle it. Tab again and press Enter to save a summary for
this session. A blank name demonstrates a cancellable activation.

Shift+Tab moves back. Escape cancels editing or closes a popup. Page Up and
Page Down recall committed names and restore the draft while editing.
F1 reads context help, Shift+F2 reads the focus path and F10 exits.
The planner is one panel. Tab and Shift+Tab walk its controls in either direction.
Use arrow keys inside lists, trees, grids and tables. The view scrolls with focus.
The Clear saved plan button opens a modal dialog. Escape closes it and returns
to the button.

| Example | Try it |
| --- | --- |
| Planner panel | Edit a trail name, choose a pace, adjust distance and save. |
| Radio buttons, tri-state checkbox, spin box and typed dropdown | Tab between fields. Space selects, Up and Down adjust the party size. |
| Tree and items | Right expands the day pack. Space checks it while it stays open. |
| List and menu items | Right opens the coastal submenu. Left returns. |
| Tab control, tabs and pages | Ctrl+Tab switches pages. Tab enters the page. |
| Grid | Move with arrows and set a waypoint with Enter. |
| Data table, rows and cells | Use arrows to compare distances. |
| Toolbar, progress bar and status region | Enter loads another quarter. Right selects Reset. |
| Document viewer | Page Down jumps to the next heading. Follow the last link with Enter. |
| Clear saved plan | Press Enter, then Tab to the horizontal button list. Left or Right changes the choice. Escape cancels. |
| Container, base widget, value widget and static text | Up and Down review trailhead information. |
| Game view | Space triggers a custom step action. |

[Prism](examples/SdlDemo/Prism.cs) starts automatically and sends NodeUI
announcements to its preferred available backend. F3 toggles output. Pass
`-- --silent` to start with it off. Windows x64 includes Prism 0.18.3 and its
[notices](third_party/prism/NOTICE). Other platforms need a compatible native
Prism library on the loader path. Console and visual output work without it.

The demo consumes the local NodeUI package. NuGet supplies SDL3 and SkiaSharp.
See [Program.cs](examples/SdlDemo/Program.cs) for the SDL event loop,
[Planner.cs](examples/SdlDemo/Planner.cs) and [Controls.cs](examples/SdlDemo/Controls.cs)
for widgets and bindings, and [View.cs](examples/SdlDemo/View.cs) for rendering.
Append `-- --check` to run the interaction checks with SDL's dummy driver.
They check all 32 concrete widget types and verify Windows x64 Prism exports
without starting a speech backend.

## Consumption

NodeUI is MIT licensed. [Release and migration notes](docs/releases.md) describe
the preview package. Run `dotnet pack src -c Release -o artifacts` from the checkout,
then `dotnet run --project examples/ConsoleHost -- --check` to exercise a local
NuGet consumer. Omit `--check` for interactive use.

## Verification

Run these commands from the checkout with a .NET 10 or newer SDK.

```powershell
dotnet build src
dotnet run --project tests
dotnet run --project tests -p:TestStandard=true
$env:Path = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer;$env:Path"
dotnet publish tests -c Release -r win-x64
./tests/bin/Release/net10.0/win-x64/publish/Checks.exe
```

The second run loads the .NET Standard binary on the modern runtime. Native publishing on Windows needs the MSVC C++ tools and Windows SDK. Publish the consumer, which roots the features it uses.
