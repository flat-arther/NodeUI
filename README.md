# NodeUI

A headless, keyboard-navigable UI for .NET Standard 2.0 and .NET 10. The library has no game or screen reader dependency. It originated in the Inkbound Access widget framework.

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

See [actions and recommended inputs](docs/actions.md) for host integration and per-widget defaults.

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

Press **Enter** on the trail name, type **Ce**, then press **Ctrl+Space**.
Use Down and Enter to accept Cedar Falls, then Enter again to commit.
Tab to walking pace, press Enter, type **b** and press Enter to choose Brisk.
Tab to distance and adjust with Left or Right. Tab to the lunch stop and
press Space to toggle it. Tab again and press Enter to save a summary for
this session. A blank name demonstrates a cancellable activation.

Shift+Tab moves back. Escape cancels editing or closes a popup. Page Up and
Page Down recall committed names and restore the draft while editing.
F1 sends context help to the console, F2 reads the focus path and F10 exits.
On Windows, F3 toggles optional system speech. The demo starts silently.
Announcements also appear in the window and on standard output.

The demo consumes the local NodeUI package. NuGet downloads the SDL3 bindings,
native libraries, SkiaSharp and speech dependency separately. See
[Program.cs](examples/SdlDemo/Program.cs) for the SDL event loop,
[Planner.cs](examples/SdlDemo/Planner.cs) for widget construction and key
mapping and [View.cs](examples/SdlDemo/View.cs) for drawing the SDL texture.
Append `-- --check` to the run command to exercise the host with a hidden
window, SDL's dummy video driver and direct calls to the input adapter.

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
