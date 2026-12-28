using NodeUI;
using NodeUI.Widgets;
using static NodeUI.UIActions;
using static SDL3.SDL;

sealed partial class Planner : IDisposable
{
    public readonly UIManager UI;
    public readonly EditBox Trail = new("trail")
    {
        Label = "Trail name", Multiline = false, MaxCharacters = 32,
        Suggestions = new TextSuggestions
        {
            Items = ["Cedar Ridge", "Cedar Falls", "Fern Valley", "Granite Peak", "Silver Lake"],
            HistoryLimit = 8, IncludeHistory = false
        }
    };
    public readonly Dropdown Pace = new("pace", new[] { "Relaxed", "Steady", "Brisk" }
        .Select(name => new DropdownOption { Id = name, Label = name, Value = name }));
    public readonly Slider Distance = new("distance")
    {
        Label = "Distance", RawValue = 8, Min = 1, Max = 30, Step = 1,
        FormatValue = km => $"{km} km"
    };
    public readonly Checkbox Break = new("break") { Label = "Include a lunch stop", RawValue = true };
    public readonly Button Save;
    public readonly Widget[] Controls;
    public string Announcement { get; private set; } = "";
    public string? Saved { get; private set; }
    public string Name => Trail.IsEditing ? Trail.Buffer : Trail.Text;
    public int Minutes => (int)Math.Round(60 * Distance.RawValue / (Pace.SelectedIndex + 3)) + (Break.IsChecked ? 30 : 0);
    public string Duration => $"{Minutes / 60} h {Minutes % 60:00} min";
    public string Summary => $"{Name}, {Distance.GetValue()}, {Pace.SelectedId} pace, {Duration}";
    public bool ChoosingPace => Pace.IsOpen;
    public int Index => ChoosingPace ? 1 : Array.IndexOf(Controls, UI.FocusedWidget);
    public string Hint => InGallery ? GalleryHint : Index switch
    {
        0 when Trail.SuggestionsOpen => "Up / Down to browse, Enter to accept, Escape to dismiss",
        0 when Trail.IsEditing => "Ctrl+Space for suggestions, Page Up / Down for history, Enter to finish",
        0 => "Enter to edit. Try typing Ce, then press Ctrl+Space.",
        1 when ChoosingPace => "Type to search, Up / Down to browse, Enter to select, Escape to cancel",
        1 => "Enter to open pace options",
        2 => "Left / Right to change by 1 km, Home / End for limits",
        3 => "Space to add or remove 30 minutes",
        _ => "Enter to save this plan for the current session"
    };

    public Planner(Action<string> output)
    {
        UI = new UIManager(new UIOptions { Say = Say, LogError = Console.Error.WriteLine,
            ReadClipboard = () => GetClipboardText() ?? "",
            WriteClipboard = text => SetClipboardText(text) });
        UI.Start();
        Trail.SetText("Cedar Ridge");
        Pace.Label = "Walking pace";
        Pace.SetSelected("Steady", silent: true);
        Save = new Button("save", () => { Saved = Summary; Say("Plan saved. " + Saved); }) { Label = "Save plan" };
        Save.Activating += (_, e) =>
        {
            if (!string.IsNullOrWhiteSpace(Trail.Text)) return;
            e.Cancel();
            Say("Enter a trail name before saving.");
        };
        Controls = [Trail, Pace, Distance, Break, Save];
        var panel = new Panel("planner") { Label = "Trail planner" };
        foreach (var widget in Controls) panel.AddChild(widget);
        BuildGallery(panel, Say);
        UI.Add(panel);
        Pump();

        void Say(string message)
        {
            Announcement = message.Replace('\n', ' ').Trim();
            output(message);
        }
    }

    // This host sleeps between events. Allow a turn each for the value change,
    // dropdown close and restored focus announcement before sleeping again.
    public void Pump()
    {
        for (int turn = 0; turn < 3; turn++)
        {
            UI.BeginTick();
            UI.EndTick();
        }
    }
    public void Text(string text)
    {
        if (InGallery || Trail.IsEditing || ChoosingPace) UI.DispatchText(text);
        Pump();
    }

    public void Key(Keycode key, Keymod mods = 0, bool repeat = false)
    {
        if (GalleryKey(key, mods, repeat)) { Pump(); return; }
        bool ctrl = (mods & Keymod.Ctrl) != 0, shift = (mods & Keymod.Shift) != 0;
        bool editing = Trail.IsEditing, choices = Trail.SuggestionsOpen;
        string? command = key switch
        {
            Keycode.F2 => UIReadPath,
            Keycode.Tab => shift ? PreviousControl : NextControl,
            Keycode.Space when ctrl && editing => OpenSuggestions,
            Keycode.Space when !editing && !ChoosingPace => Index == 1 ? Open : Index == 3 ? Toggle : Activate,
            Keycode.Return when choices => AcceptSuggestion,
            Keycode.Return when ChoosingPace => Activate,
            Keycode.Return => Index switch { 0 => EditOrCommit, 1 => Open, 3 => Toggle, _ => Activate },
            Keycode.Escape when choices => DismissSuggestions,
            Keycode.Escape when ChoosingPace || editing => Cancel,
            Keycode.Up => choices ? PreviousSuggestion : ChoosingPace ? Previous : PreviousControl,
            Keycode.Down => choices ? NextSuggestion : ChoosingPace ? Next : NextControl,
            Keycode.Left => editing ? shift ? SelectLeft : CursorLeft : Decrease,
            Keycode.Right => editing ? shift ? SelectRight : CursorRight : Increase,
            Keycode.Home => editing ? LineStart : Minimum,
            Keycode.End => editing ? LineEnd : Maximum,
            Keycode.Backspace => editing ? DeleteBack : GlobalSearchBackspace,
            Keycode.Delete when editing => DeleteForward,
            Keycode.Pageup when editing => PreviousInput,
            Keycode.Pagedown when editing => NextInput,
            Keycode.C when ctrl && editing => Copy,
            Keycode.V when ctrl && editing => Paste,
            Keycode.X when ctrl && editing => Cut,
            Keycode.A when ctrl && editing => SelectAll,
            Keycode.Z when ctrl && editing => Undo,
            Keycode.Y when ctrl && editing => Redo,
            _ => null
        };
        if (command != null) UI.Dispatch(command, repeat ? ActionPhase.Repeated : ActionPhase.Started);
        Pump();
    }

    public void Dispose()
    {
        UI.Dispose();
        foreach (var example in examples)
            if (!example.Root.Destroyed) example.Root.Destroy();
        if (!catalog.Destroyed) catalog.Destroy();
    }
}
