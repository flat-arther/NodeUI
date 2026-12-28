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
    public string Announcement { get; private set; } = "";
    public string? Saved { get; private set; }
    public string Name => Trail.IsEditing ? Trail.Buffer : Trail.Text;
    public int Minutes => (int)Math.Round(60 * Distance.RawValue / (Pace.SelectedIndex + 3)) + (Break.IsChecked ? 30 : 0);
    public string Duration => $"{Minutes / 60} h {Minutes % 60:00} min";
    public string Summary => $"{Name}, {Distance.GetValue()}, {Pace.SelectedId} pace, {Duration}";
    public bool ChoosingPace => Pace.IsOpen;
    public string Hint => UI.ActiveRoot is Dialog ? "Tab finds the buttons. Left / Right chooses, Enter confirms, Escape cancels." : UI.FocusedWidget?.Id switch
    {
        "trail" when Trail.SuggestionsOpen => "Up / Down to browse, Enter to accept, Escape to dismiss",
        "trail" when Trail.IsEditing => "Ctrl+Space for suggestions, Page Up / Down for history, Enter to finish",
        "trail" => "Enter to edit. Try typing Ce, then press Ctrl+Space.",
        _ when ChoosingPace => "Type to search, Up / Down to browse, Enter to select, Escape to cancel",
        "pace" => "Enter to open pace options",
        "distance" => "Left / Right to change by 1 km, Home / End for limits",
        "break" => "Space to add or remove 30 minutes",
        "save" => "Enter to save this plan for the current session",
        _ => ControlHint()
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
        var panel = new Panel("planner") { Label = "Trail planner" };
        panel.AddChildren([Trail, Pace, Distance, Break, Save]);
        BuildControls(panel, Say);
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
        UI.DispatchText(text);
        Pump();
    }

    public void Key(Keycode key, Keymod mods = 0, bool repeat = false)
    {
        bool ctrl = (mods & Keymod.Ctrl) != 0, shift = (mods & Keymod.Shift) != 0;
        bool editing = UI.FocusedWidget is EditBox { IsEditing: true }, choices = Trail.SuggestionsOpen;
        var actions = UI.GetAvailableActions().Select(a => a.Id).ToHashSet();
        string? Pick(params string[] ids) => ids.FirstOrDefault(actions.Contains);
        string? command = key switch
        {
            Keycode.F2 => UIReadPath,
            Keycode.Tab when ctrl => shift ? PreviousPage : NextPage,
            Keycode.Tab => shift ? PreviousControl : NextControl,
            Keycode.Space when ctrl && editing => OpenSuggestions,
            Keycode.Space when !editing => Pick("Trail.Step", Toggle, Activate, Open),
            Keycode.Return when choices => AcceptSuggestion,
            Keycode.Return => Pick(FollowLink, Open, Activate, DefaultAction, Toggle, EditOrCommit, BranchOpen),
            Keycode.Escape when choices => DismissSuggestions,
            Keycode.Escape => Pick(Cancel, BranchCancel, GlobalSearchClear),
            Keycode.Up when UI.FocusedWidget is SpinBox => Increase,
            Keycode.Down when UI.FocusedWidget is SpinBox => Decrease,
            Keycode.Up => Pick(PreviousSuggestion, LineUp, Up, BranchPrevious, Previous, PreviousControl),
            Keycode.Down => Pick(NextSuggestion, LineDown, Down, BranchNext, Next, NextControl),
            Keycode.Left => shift && editing ? SelectLeft : Pick(CursorLeft, Left, Collapse, BranchCollapse, PreviousButton, Decrease, Previous),
            Keycode.Right => shift && editing ? SelectRight : Pick(CursorRight, Right, Expand, BranchExpand, NextButton, Increase, Next),
            Keycode.Home => Pick(LineStart, First, Minimum),
            Keycode.End => Pick(LineEnd, Last, Maximum),
            Keycode.Backspace => Pick(DeleteBack, GlobalSearchBackspace),
            Keycode.Delete => DeleteForward,
            Keycode.Pageup => Pick(PreviousInput, PreviousSection),
            Keycode.Pagedown => Pick(NextInput, NextSection),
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

    public void Dispose() => UI.Dispose();
}
