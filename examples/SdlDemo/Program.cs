using System.Runtime.InteropServices;
using System.Speech.Synthesis;
using static SDL3.SDL;

bool check = args.Contains("--check");
if (check) SetHint("SDL_VIDEO_DRIVER", "dummy");
if (!Init(InitFlags.Video)) throw new InvalidOperationException(GetError());
nint window = 0, renderer = 0, texture = 0;
SpeechSynthesizer? voice = null;
try
{
    if (!CreateWindowAndRenderer("Trail planner | NodeUI + SDL3", View.Width, View.Height,
            check ? WindowFlags.Hidden : 0, out window, out renderer))
        throw new InvalidOperationException(GetError());
    texture = CreateTexture(renderer, PixelFormat.ARGB8888, TextureAccess.Streaming, View.Width, View.Height);
    if (texture == 0) throw new InvalidOperationException(GetError());
    using var view = new View();
    using var app = new Planner(Say);
    if (!StartTextInput(window)) throw new InvalidOperationException(GetError());
    void Draw()
    {
        var pixels = view.Draw(app, voice != null);
        if (!UpdateTexture(texture, 0, pixels, View.Width * 4) ||
            !RenderTexture(renderer, texture, 0, 0) || !RenderPresent(renderer))
            throw new InvalidOperationException(GetError());
    }
    Draw();
    if (check)
    {
        Checks.Run(app, Draw);
        return;
    }
    while (true)
    {
        if (!WaitEvent(out var ev)) throw new InvalidOperationException(GetError());
        switch ((EventType)ev.Type)
        {
            case EventType.Quit:
                return;
            case EventType.KeyDown:
                var key = ev.Key.Key;
                if (key == Keycode.F10) return;
                if (key == Keycode.F1)
                {
                    Say(app.Hint + ". Tab moves. F2 reads focus. F10 exits.");
                    app.Pump();
                }
                else if (key == Keycode.F3 && OperatingSystem.IsWindows())
                {
                    if (ev.Key.Repeat) continue;
                    if (voice == null)
                    {
                        voice = new SpeechSynthesizer();
                        Say("Speech on. F1 for help.");
                        app.UI.Refocus();
                        app.Pump();
                    }
                    else { voice.Dispose(); voice = null; }
                }
                else app.Key(key, ev.Key.Mod, ev.Key.Repeat);
                break;
            case EventType.TextInput:
                app.Text(Marshal.PtrToStringUTF8(ev.Text.Text) ?? "");
                break;
            case EventType.WindowExposed:
                break;
            default:
                continue;
        }
        Draw();
    }
}
finally
{
    if (OperatingSystem.IsWindows()) voice?.Dispose();
    if (texture != 0) DestroyTexture(texture);
    if (renderer != 0) DestroyRenderer(renderer);
    if (window != 0) DestroyWindow(window);
    Quit();
}

void Say(string text)
{
    Console.WriteLine(text);
    if (OperatingSystem.IsWindows()) voice?.SpeakAsync(text);
}
