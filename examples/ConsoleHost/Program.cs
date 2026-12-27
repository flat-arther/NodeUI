using NodeUI;
using NodeUI.Widgets;

using var ui = new UIManager(new UIOptions { Say = Console.WriteLine });
ui.Start();
var list = new ListWidget("settings") { Label = "Settings" };
var audio = list.Add(new Checkbox("audio") { Label = "Audio" });
list.Add(new Checkbox("music") { Label = "Music" });
ui.Add(list);
void Pump() { ui.BeginTick(); ui.EndTick(); }
Pump();
if (args.Contains("--check"))
{
    if (!ui.Dispatch(UIActions.Toggle) || !audio.IsChecked || !ui.Dispatch(UIActions.Next))
        throw new InvalidOperationException("Packaged actions failed");
    Pump();
    if (ui.Diagnostics.Validate().Count != 0 || ui.FocusedWidget?.Id != "music")
        throw new InvalidOperationException("Packaged focus failed");
    return;
}

Console.WriteLine("Arrows move, Space toggles and Escape exits.");
while (true)
{
    var key = Console.ReadKey(intercept: true).Key;
    if (key == ConsoleKey.Escape) break;
    var action = key switch
    {
        ConsoleKey.UpArrow => UIActions.Previous,
        ConsoleKey.DownArrow => UIActions.Next,
        ConsoleKey.Spacebar => UIActions.Toggle,
        _ => null
    };
    if (action != null) ui.Dispatch(action);
    Pump();
}
