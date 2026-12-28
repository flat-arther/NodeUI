using NodeUI;
using NodeUI.Widgets;
using static SDL3.SDL;

static class Checks
{
    public static void Run(Planner app, Action draw)
    {
        Prism.CheckRuntime();
        HashSet<Type> missing = [
            typeof(Widget), typeof(ValueWidget<int>), typeof(Container), typeof(Panel),
            typeof(Button), typeof(Checkbox), typeof(Slider), typeof(EditBox), typeof(Dropdown),
            typeof(RadioButton), typeof(TriStateCheckbox), typeof(SpinBox), typeof(Dropdown<int>),
            typeof(Tree), typeof(Item), typeof(ListWidget), typeof(MenuItem), typeof(TabControl),
            typeof(Tab), typeof(TabPage), typeof(Grid), typeof(DataTable), typeof(DataTableRow),
            typeof(DataTableCell), typeof(Toolbar), typeof(ProgressBar), typeof(StatusRegion),
            typeof(DocumentViewer), typeof(Dialog), typeof(HorizontalList), typeof(StaticText), typeof(GameView)
        ];
        void Record(Widget widget)
        {
            missing.Remove(widget.GetType());
            foreach (var child in widget.Children) Record(child);
        }
        Record(app.UI.ActiveRoot!);
        void Expect(bool ok, string label)
        {
            if (!ok || app.UI.Diagnostics.Validate().Count != 0)
                throw new InvalidOperationException($"{label} failed at {app.UI.FocusedWidget?.Id}: {app.Announcement}");
        }
        void Press(Keycode key, Keymod mods = 0)
        {
            app.Key(key, mods);
            Record(app.UI.ActiveRoot!);
            draw();
            Expect(app.UI.FocusedWidget != null, key.ToString());
        }
        Expect(app.UI.FocusedWidget == app.Trail, "initial focus");
        Press(Keycode.Return);
        app.Text("Ce");
        Press(Keycode.Space, Keymod.Ctrl);
        Expect(app.Trail.SuggestionsOpen && app.UI.FocusedWidget?.Parent == app.Trail.SuggestionList, "suggestions");
        Press(Keycode.Down);
        Press(Keycode.Up);
        Press(Keycode.Escape);
        Expect(app.Trail.IsEditing && app.Trail.Buffer == "Ce", "cancel suggestion");
        Press(Keycode.Space, Keymod.Ctrl);
        Press(Keycode.Down);
        Press(Keycode.Return);
        Press(Keycode.Return);
        Expect(app.Trail.Text == "Cedar Falls", "completion");
        Press(Keycode.Tab);
        Press(Keycode.Return);
        Expect(app.Pace.IsOpen, "open");
        Press(Keycode.Up, Keymod.Alt);
        Expect(!app.Pace.IsOpen, "Alt+Up closes dropdown");
        Press(Keycode.Down, Keymod.Alt);
        Expect(app.Pace.IsOpen, "Alt+Down opens dropdown");
        app.Text("b");
        Press(Keycode.Return);
        Expect(app.Pace.SelectedId == "Brisk" && !app.Pace.IsOpen, "typeahead");
        Press(Keycode.Tab);
        Press(Keycode.Right);
        Press(Keycode.Tab);
        Press(Keycode.Space);
        Press(Keycode.Tab);
        Press(Keycode.Return);
        Expect(app.Saved == "Cedar Falls, 9 km, Brisk pace, 1 h 48 min", "save");
        Press(Keycode.Tab, Keymod.Shift);
        Expect(app.UI.FocusedWidget == app.Break, "backwards navigation");
        Press(Keycode.Tab, Keymod.Shift);
        Press(Keycode.Tab, Keymod.Shift);
        Press(Keycode.Return);
        Press(Keycode.Up);
        Press(Keycode.Escape);
        Expect(!app.ChoosingPace && app.Pace.SelectedId == "Brisk", "cancel choice");
        Press(Keycode.Tab, Keymod.Shift);
        Press(Keycode.Return);
        app.Text("Draft");
        Press(Keycode.Pageup);
        Expect(app.Name == "Cedar Falls", "recall");
        Press(Keycode.Pagedown);
        Expect(app.Name == "Draft", "restore draft");
        Press(Keycode.A, Keymod.Ctrl);
        Press(Keycode.Backspace);
        Press(Keycode.Return);
        for (int i = 0; i < 4; i++) Press(Keycode.Tab);
        var previous = app.Saved;
        Press(Keycode.Return);
        Expect(app.Saved == previous && app.Announcement.Contains("before saving"), "veto empty name");
        var panel = app.UI.ActiveRoot!;
        void TabTo(string id)
        {
            Press(Keycode.Tab);
            Expect(app.UI.ActiveRoot == panel && app.UI.FocusedWidget?.Id == id, "Tab to " + id);
        }
        TabTo("morning");
        Press(Keycode.Space);
        TabTo("evening");
        Press(Keycode.Space);
        TabTo("shared");
        Press(Keycode.Space);
        TabTo("party");
        Press(Keycode.Up);
        Expect(app.UI.FocusedWidget is SpinBox { Buffer: "3" }, "spin adjustment");
        TabTo("stay");
        Press(Keycode.Return);
        Press(Keycode.Down);
        Press(Keycode.Return);
        Expect(app.UI.FocusedWidget is Dropdown<int> { SelectedValue: 1 }, "typed choice");
        TabTo("bag");
        Press(Keycode.Right);
        Press(Keycode.Space);
        Expect(app.UI.FocusedWidget is Checkbox { IsChecked: true, Expanded: true }, "checked branch");
        Press(Keycode.Down);
        TabTo("coast");
        Press(Keycode.Right);
        Press(Keycode.Down);
        Expect(app.UI.FocusedWidget?.GetLabel() == "Dune loop", "submenu");
        Press(Keycode.Left);
        Press(Keycode.Tab);
        Press(Keycode.Tab, Keymod.Ctrl);
        TabTo("bus");
        Press(Keycode.Space);
        Expect(app.UI.FocusedWidget?.CheckedState == NodeUI.CheckState.Checked, "tab page checkbox");
        TabTo("Lake");
        Press(Keycode.Right);
        Press(Keycode.Down);
        Expect(app.UI.FocusedWidget?.Id == "Pass", "map");
        Press(Keycode.Tab);
        Press(Keycode.Right);
        Press(Keycode.Down);
        Expect(app.UI.FocusedWidget?.GetLabel() == "7 km", "table cell");
        TabTo("advance");
        Press(Keycode.Return);
        Expect(app.Announcement == "Loading map tiles", "status");
        TabTo("download");
        TabTo("status");
        TabTo("manual");
        Press(Keycode.Pagedown);
        Press(Keycode.Down);
        Press(Keycode.Return);
        Expect(app.UI.FocusedWidget?.Id == "Pass", "document link");
        Press(Keycode.Tab);
        TabTo("advance");
        TabTo("download");
        TabTo("status");
        TabTo("manual");
        TabTo("clear");
        Press(Keycode.Return);
        Expect(app.UI.ActiveRoot is Dialog, "confirmation dialog");
        Press(Keycode.Tab);
        Press(Keycode.Right);
        Press(Keycode.Escape);
        Expect(app.UI.ActiveRoot == panel && app.UI.FocusedWidget?.Id == "clear", "dialog cancel");
        TabTo("point");
        Press(Keycode.Down);
        TabTo("world");
        Press(Keycode.Space);
        Expect(app.Announcement == "1 step", "game action");
        TabTo("trail");
        var reverse = new HashSet<string>();
        for (int i = 0; i < 32; i++)
        {
            Press(Keycode.Tab, Keymod.Shift);
            var stop = app.UI.FocusedWidget!;
            Expect(app.UI.ActiveRoot == panel, "stable panel");
            while (stop.Parent != panel) stop = stop.Parent!;
            reverse.Add(stop.Id);
            if (stop == app.Trail) break;
        }
        Expect(panel.Children.All(child => reverse.Contains(child.Id)), "reverse traversal");
        Expect(missing.Count == 0, "missing examples " + string.Join(", ", missing.Select(t => t.Name)));
        Console.WriteLine("PASS SDL3 planner panel");
    }
}
