using NodeUI;
using NodeUI.Widgets;

sealed partial class Planner
{
    readonly Dictionary<Widget,string> hints = new();

    string ControlHint()
    {
        for (var node = UI.FocusedWidget; node != null; node = node.Parent)
            if (hints.TryGetValue(node, out var hint)) return hint;
        return "Tab moves between controls. Shift+Tab goes back.";
    }

    void BuildControls(Panel planner, Action<string> say)
    {
        void Add(Widget control, string label, string hint)
        {
            control.Label = label;
            hints.Add(control, hint);
            planner.Add(control);
        }
        var forms = new Panel("choices") { WrapAround = false };
        var group = new Selection<string>();
        forms.Add(new RadioButton("morning", group) { Label = "Morning start" });
        forms.Add(new RadioButton("evening", group) { Label = "Evening start" });
        forms.Add(new TriStateCheckbox("shared") { Label = "Shared supplies", RawValue = CheckState.Mixed });
        var hikers = forms.Add(new SpinBox("party") { Label = "Hikers", Minimum = 1, Maximum = 12 });
        hikers.SetText("2");
        var nights = forms.Add(new Dropdown<int>("stay", [
            new("day", "Day trip", 0), new("one", "One night", 1), new("two", "Two nights", 2)
        ]) { Label = "Stay" });
        nights.SetSelectedValues([0], true);
        Add(forms, "Trip details",
            "Tab moves. Space selects. Up / Down adjusts hikers. Enter opens or confirms a stay.");

        var tree = new Tree("gear");
        var bag = tree.Add(new Checkbox("bag") { Label = "Day pack", ExpansionMode = ExpansionMode.Inline });
        bag.AddChild(new Checkbox("bottle") { Label = "Water bottle" });
        bag.AddChild(new Checkbox("lamp") { Label = "Headlamp" });
        var firstAid = tree.Add(new Item("aid") { Label = "First aid" });
        firstAid.Add(new Checkbox("tape") { Label = "Tape" });
        Add(tree, "Packing checklist", "Up / Down moves. Right expands, Left collapses. Space checks a row independently.");

        var list = new ListWidget("routes") { TypeToFindEnabled = true };
        var region = list.Add(new Item("coast") { Label = "Coastal paths", ExpansionMode = ExpansionMode.Submenu });
        foreach (var route in new[] { "North beach", "Dune loop", "Harbor steps" })
            region.Add(new MenuItem(route, () => say("Selected " + route)) { Label = route });
        list.Add(new MenuItem("inland", () => say("Selected forest path")) { Label = "Forest path" });
        Add(list, "Routes", "Right opens the submenu. Up / Down moves, Enter chooses, Left returns.");

        var tabs = new TabControl("guide") { FocusTabStripOnFirstEntry = true };
        tabs.AddPage("Weather").Add(new StaticText("temp") { Label = "Clear skies, 18 degrees" });
        tabs.AddPage("Transport").Add(new Checkbox("bus") { Label = "Reserve shuttle" });
        tabs.SetActivePage(0, false);
        Add(tabs, "Trail information", "Ctrl+Tab changes page. Tab moves into the page. Space toggles the shuttle.");

        var grid = new Grid("map");
        grid.AddColumn("West"); grid.AddColumn("East");
        Button Place(string label) => new(label, () => say("Waypoint set at " + label)) { Label = label };
        grid.AddRow(Place("Lake"), Place("Ridge"));
        grid.AddRow(Place("Creek"), Place("Pass"));
        Add(grid, "Waypoints", "Arrow keys move between waypoints. Enter sets a waypoint.");

        var table = new DataTable("distances") {
            RowsProvider = () => new object[] { "Cedar Falls", "Fern Valley", "Lake loop" },
            RowKeyGetter = row => row, RowLabelGetter = row => (string)row
        };
        table.SetColumns([
            new() { Key = "trail", Header = "Trail", GetCell = row => (string)row },
            new() { Key = "length", Header = "Distance", GetCell = row => row switch {
                "Cedar Falls" => "4 km", "Fern Valley" => "7 km", _ => "10 km" } }
        ]);
        table.Rebuild();
        Add(table, "Trail distances", "Arrow keys move between cells. Home and End move to the first or last row.");

        var activity = new Panel("offline") { WrapAround = false };
        var bar = activity.Add(new Toolbar("tools") { Label = "Offline maps" });
        var progress = activity.Add(new ProgressBar("download") { Label = "Map download" });
        var status = activity.Add(new StatusRegion("status") { Label = "Status" });
        void Report(int value)
        {
            progress.Report(value);
            status.Publish(value == 100 ? "Map ready" : value == 0 ? "Transfer reset" : "Loading map tiles");
        }
        bar.Add(new Button("advance", () => Report(Math.Min(100, (progress.Percent ?? 0) + 25))) { Label = "Load next quarter" });
        bar.Add(new Button("reset", () => Report(0)) { Label = "Reset" });
        Add(activity, "Offline maps", "Left / Right moves along the toolbar. Enter runs a command. Tab reviews updates.");

        var page = new DocumentViewer("manual");
        page.SetDocument("Packing guide\nCarry water and a map.\nRoute guide\nOpen the waypoint grid", [1,3],
            new Dictionary<int,Action> { [4] = () => UI.SetFocus(grid) });
        Add(page, "Document viewer", "Up / Down reads lines. Page Up / Down jumps headings. Enter follows the last link.");

        void ShowDialog()
        {
            void Close() => UI.Remove("confirm", destroy: true);
            var dialog = Dialog.Make("confirm", "Clear saved plan?",
                [new StaticText("question") { Label = "Your current edits will stay." }],
                [new Button("no", Close) { Label = "Keep plan" },
                 new Button("yes", () => { Saved = null; Close(); say("Saved plan cleared."); }) { Label = "Clear plan" }]);
            dialog.OnCancel.Subscribe(e => { if (e.When == EventWhen.After) Close(); });
            UI.Add(dialog);
        }
        Add(new Button("clear", ShowDialog), "Clear saved plan", "Enter opens a confirmation dialog.");

        var basic = new Container("custom", navigation: true);
        basic.Add(new Widget("point") { Label = "Trailhead", Value = "North gate" });
        basic.Add(new ValueWidget<int>("height") { Label = "Elevation", RawValue = 820, FormatValue = n => n + " m" });
        basic.Add(new StaticText("forecast") { Label = "Dry paths until sunset" });
        Add(basic, "Trailhead details", "Up / Down reviews the custom data fields.");

        var game = new GameView("world");
        int steps = 0;
        game.RegisterAction(new UIAction { Id = "Trail.Step", Action = e => {
            e.Prevent();
            game.Value = ++steps == 1 ? "1 step" : $"{steps} steps";
            say(game.GetValue());
        } });
        Add(game, "Game view", "Press Space to take a step using a host-defined action.");
    }

}
