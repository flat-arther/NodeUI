using NodeUI;
using NodeUI.Widgets;
using static SDL3.SDL;
using static NodeUI.UIActions;

sealed partial class Planner
{
    sealed record Example(Widget Root, string Title, string Hint);
    readonly List<Example> examples = [];
    readonly ListWidget catalog = new("catalog") { Label = "Widget index", TypeToFindEnabled = true };
    int current;
    public bool InGallery => current != 0 || UI.ActiveRoot == catalog;
    public string Title => UI.ActiveRoot == catalog ? "Widget index" : examples[current].Title;
    public string GalleryHint => UI.ActiveRoot == catalog
        ? "Type to find an example. Up / Down to browse, Enter to visit, Escape to return."
        : examples[current].Hint;

    void BuildGallery(Panel planner, Action<string> say)
    {
        void Add(Widget root, string title, string hint)
        {
            int index = examples.Count;
            if (index != 0) root.Label = title;
            examples.Add(new(root, title, hint));
            catalog.Add(new MenuItem("visit" + index, () => Visit(index)) { Label = title });
        }
        Add(planner, "Trail planner - Edit box, slider, dropdown, checkbox and button", "");
        var forms = new Panel("choices");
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
        Add(forms, "Radio buttons, tri-state checkbox, spin box and typed dropdown",
            "Tab moves. Space selects. Up / Down adjusts hikers. Enter opens or confirms a stay.");

        var tree = new Tree("gear");
        var bag = tree.Add(new Checkbox("bag") { Label = "Day pack", ExpansionMode = ExpansionMode.Inline });
        bag.AddChild(new Checkbox("bottle") { Label = "Water bottle" });
        bag.AddChild(new Checkbox("lamp") { Label = "Headlamp" });
        var firstAid = tree.Add(new Item("aid") { Label = "First aid" });
        firstAid.Add(new Checkbox("tape") { Label = "Tape" });
        Add(tree, "Tree and expandable items", "Up / Down moves. Right expands, Left collapses. Space checks a row independently.");

        var list = new ListWidget("routes") { TypeToFindEnabled = true };
        var region = list.Add(new Item("coast") { Label = "Coastal paths", ExpansionMode = ExpansionMode.Submenu });
        foreach (var route in new[] { "North beach", "Dune loop", "Harbor steps" })
            region.Add(new MenuItem(route, () => say("Selected " + route)) { Label = route });
        list.Add(new MenuItem("inland", () => say("Selected forest path")) { Label = "Forest path" });
        Add(list, "List, submenu and menu items", "Right opens the submenu. Up / Down moves, Enter chooses, Left returns.");

        var tabs = new TabControl("guide") { FocusTabStripOnFirstEntry = true };
        tabs.AddPage("Weather").Add(new StaticText("temp") { Label = "Clear skies, 18 degrees" });
        tabs.AddPage("Transport").Add(new Checkbox("bus") { Label = "Reserve shuttle" });
        tabs.SetActivePage(0, false);
        Add(tabs, "Tab control, tabs and tab pages", "Ctrl+Tab changes page. Tab moves into the page. Space toggles the shuttle.");

        var grid = new Grid("map");
        grid.AddColumn("West"); grid.AddColumn("East");
        Button Place(string label) => new(label, () => say("Waypoint set at " + label)) { Label = label };
        grid.AddRow(Place("Lake"), Place("Ridge"));
        grid.AddRow(Place("Creek"), Place("Pass"));
        Add(grid, "Grid", "Arrow keys move between waypoints. Enter sets a waypoint.");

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
        Add(table, "Data table, rows and cells", "Arrow keys move between cells. Home and End move to the first or last row.");

        var activity = new Panel("offline");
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
        Add(activity, "Toolbar, progress bar and status region", "Left / Right moves along the toolbar. Enter runs a command. Tab reviews updates.");

        var page = new DocumentViewer("manual");
        page.SetDocument("Packing guide\nCarry water and a map.\nRoute guide\nOpen the waypoint grid", [1,3],
            new Dictionary<int,Action> { [4] = () => Visit(examples.FindIndex(x => x.Root == grid)) });
        Add(page, "Document viewer", "Up / Down reads lines. Page Up / Down jumps headings. Enter follows the last link.");

        var dialog = Dialog.Make("confirm", "Leave trail?", [new StaticText("question") { Label = "Return to the planner?" }],
            [new Button("yes", () => Visit(0)) { Label = "Return" }, new Button("no", () => Visit(current-1)) { Label = "Go back" }]);
        dialog.OnCancel.Subscribe(e => { if (e.When == EventWhen.After) Visit(current-1); });
        Add(dialog, "Dialog and horizontal list", "Tab finds the buttons. Left / Right selects a button. Enter confirms, Escape goes back.");

        var basic = new Container("custom", navigation: true);
        basic.Add(new Widget("point") { Label = "Trailhead", Value = "North gate" });
        basic.Add(new ValueWidget<int>("height") { Label = "Elevation", RawValue = 820, FormatValue = n => n + " m" });
        basic.Add(new StaticText("forecast") { Label = "Dry paths until sunset" });
        Add(basic, "Container, widget, value widget and static text", "Up / Down reviews the custom data fields.");

        var game = new GameView("world");
        int steps = 0;
        game.RegisterAction(new UIAction { Id = "Trail.Step", Action = e => {
            e.Prevent();
            game.Value = ++steps == 1 ? "1 step" : $"{steps} steps";
            say(game.GetValue());
        } });
        Add(game, "Game view", "Press Space to take a step using a host-defined action.");
    }

    void Visit(int index)
    {
        if (UI.ActiveRoot == catalog) UI.Remove(catalog.Id, announce: false);
        if (current != 0) UI.Remove(examples[current].Root.Id, announce: false);
        current = (index + examples.Count) % examples.Count;
        if (current == 0) UI.Refocus();
        else UI.Add(examples[current].Root);
    }

    bool GalleryKey(Keycode key, Keymod mods, bool repeat)
    {
        bool shift = (mods & Keymod.Shift) != 0, ctrl = (mods & Keymod.Ctrl) != 0;
        if (key == Keycode.F4 || (UI.ActiveRoot == catalog && key == Keycode.Escape))
        {
            if (!repeat)
            {
                if (UI.ActiveRoot == catalog) UI.Remove(catalog.Id);
                else UI.Add(catalog);
            }
            return true;
        }
        if (key == Keycode.F6)
        {
            if (!repeat) Visit(current + (shift ? -1 : 1));
            return true;
        }
        if (!InGallery) return false;
        var actions = UI.GetAvailableActions().Select(a => a.Id).ToHashSet();
        string? Pick(params string[] ids) => ids.FirstOrDefault(actions.Contains);
        var id = key switch
        {
            Keycode.F2 => UIReadPath,
            Keycode.Tab when ctrl => shift ? PreviousPage : NextPage,
            Keycode.Tab => shift ? PreviousControl : NextControl,
            Keycode.Return => Pick(FollowLink, Open, Activate, DefaultAction, Toggle, BranchOpen),
            Keycode.Space => Pick("Trail.Step", Toggle, Activate, Open),
            Keycode.Escape => Pick(Cancel, BranchCancel, GlobalSearchClear),
            Keycode.Up => Pick(Increase, LineUp, Up, BranchPrevious, Previous, PreviousControl),
            Keycode.Down => Pick(Decrease, LineDown, Down, BranchNext, Next, NextControl),
            Keycode.Left => Pick(CursorLeft, Left, Collapse, BranchCollapse, PreviousButton, Previous),
            Keycode.Right => Pick(CursorRight, Right, Expand, BranchExpand, NextButton, Next),
            Keycode.Pageup => PreviousSection,
            Keycode.Pagedown => NextSection,
            Keycode.Home => Pick(LineStart, First),
            Keycode.End => Pick(LineEnd, Last),
            Keycode.Backspace => Pick(DeleteBack, GlobalSearchBackspace),
            Keycode.Delete => DeleteForward,
            Keycode.A when ctrl => SelectAll,
            _ => null
        };
        if (id != null) UI.Dispatch(id, repeat ? ActionPhase.Repeated : ActionPhase.Started);
        return true;
    }
}
