using static SDL3.SDL;

static class Checks
{
    public static void Run(Planner app, Action draw)
    {
        void Expect(bool ok, string label)
        {
            if (!ok || app.UI.Diagnostics.Validate().Count != 0)
                throw new InvalidOperationException($"{label} failed at {app.UI.FocusedWidget?.Id}: {app.Announcement}");
        }
        void Press(Keycode key, Keymod mods = 0)
        {
            app.Key(key, mods);
            draw();
        }
        Expect(app.Index == 0, "initial focus");
        Press(Keycode.Return);
        app.Text("Ce");
        Press(Keycode.Space, Keymod.Ctrl);
        Expect(app.Trail.SuggestionsOpen, "suggestions");
        Press(Keycode.Down);
        Press(Keycode.Return);
        Press(Keycode.Return);
        Expect(app.Trail.Text == "Cedar Falls", "completion");
        Press(Keycode.Tab);
        Press(Keycode.Return);
        Expect(app.Pace.IsOpen, "open");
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
        Expect(app.Index == 3, "backwards navigation");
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
        Console.WriteLine("PASS SDL3 trail planner");
    }
}
