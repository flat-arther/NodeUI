using NodeUI;
using NodeUI.Widgets;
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
        _ when Trail.SuggestionsOpen => "Up / Down to browse, Enter to accept, Escape to dismiss",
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
        if (key == Keycode.KpEnter) key = Keycode.Return;
        var phase = repeat ? ActionPhase.Repeated : ActionPhase.Started;
        var input = new InputEvent { Target = UI.FocusedWidget };
        bool Match(KeyboardProfile.Key chord, bool shift, bool ctrl, bool alt) =>
            (mods & Keymod.GUI) == 0 && shift == ((mods & Keymod.Shift) != 0) &&
            ctrl == ((mods & Keymod.Ctrl) != 0) && alt == ((mods & Keymod.Alt) != 0) &&
            key == Keys[chord];

        void Offer(InputScope scope, bool global = false)
        {
            foreach (var action in scope.Actions)
            {
                if (action.Global != global) continue;
                bool matched = false;
                KeyboardProfile.Apply(scope, action, (chord, shift, ctrl, alt, _) =>
                {
                    if (Match(chord, shift, ctrl, alt) && KeyboardProfile.MatchesContext(scope, action, chord))
                        matched = true;
                });
                if (action.Id == "Trail.Step") matched = Match(KeyboardProfile.Key.Space, false, false, false);
                if (!matched) continue;
                scope.ExecuteAction(action, input, phase);
                if (input.Prevented) return;
            }
        }

        Offer(UI, global: true);
        if (!input.Prevented && UI.HasSearchQuery && key is Keycode.Escape or Keycode.Backspace)
            Offer(UI);
        for (var node = UI.FocusedWidget; node != null && !input.Prevented; node = node.Parent)
        {
            Offer(node);
            if (node.TrapInput) input.Prevent();
        }
        if (!input.Prevented) Offer(UI);
        Pump();
    }

    static readonly Dictionary<KeyboardProfile.Key, Keycode> Keys = Enum.GetValues<KeyboardProfile.Key>()
        .ToDictionary(k => k, k => k switch
        {
            KeyboardProfile.Key.Enter => Keycode.Return,
            KeyboardProfile.Key.UpArrow => Keycode.Up,
            KeyboardProfile.Key.DownArrow => Keycode.Down,
            KeyboardProfile.Key.LeftArrow => Keycode.Left,
            KeyboardProfile.Key.RightArrow => Keycode.Right,
            >= KeyboardProfile.Key.Digit0 and <= KeyboardProfile.Key.Digit9 =>
                (Keycode)('0' + (int)k - (int)KeyboardProfile.Key.Digit0),
            _ => Enum.Parse<Keycode>(k.ToString(), ignoreCase: true)
        });

    public void Dispose() => UI.Dispose();
}
