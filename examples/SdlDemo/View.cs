using SkiaSharp;

// SDL presents this CPU raster on demand. No rendering state lives in the widgets.
sealed class View : IDisposable
{
    public const int Width = 1000, Height = 694;
    const uint Ink = 0x163e39, Green = 0x126756, Paper = 0xf6f5ee, White = 0xffffff, Muted = 0x48655e;
    readonly SKBitmap bitmap = new(Width, Height, SKColorType.Bgra8888, SKAlphaType.Opaque);
    readonly SKCanvas canvas;
    readonly SKPaint paint = new() { IsAntialias = true };
    readonly SKTypeface regular = SKTypeface.FromFamilyName(null);
    readonly SKTypeface bold = SKTypeface.FromFamilyName(null, SKFontStyle.Bold);

    public View() => canvas = new SKCanvas(bitmap);
    public void Dispose()
    {
        canvas.Dispose();
        bitmap.Dispose();
        paint.Dispose();
        regular.Dispose();
        bold.Dispose();
    }

    SKPaint Color(uint rgb)
    {
        paint.Color = new SKColor(rgb | 0xff000000);
        return paint;
    }
    void Box(float x, float y, float w, float h, uint color, int radius = 0) =>
        canvas.DrawRoundRect(x, y, w, h, radius, radius, Color(color));
    void Label(string text, float x, float y, int size, uint color = Ink, bool strong = false, int max = 940)
    {
        using var font = new SKFont(strong ? bold : regular, size);
        if (font.MeasureText(text) > max)
        {
            while (text.Length > 0 && font.MeasureText(text + "...") > max) text = text[..^1];
            text += "...";
        }
        canvas.DrawText(text, x, y, SKTextAlign.Left, font, Color(color));
    }
    void Shape(uint color, params SKPoint[] points)
    {
        using var path = new SKPath();
        path.AddPoly(points, true);
        canvas.DrawPath(path, Color(color));
    }
    void Landscape()
    {
        canvas.Save();
        canvas.Translate(564, 120);
        using var mask = new SKRoundRect(new SKRect(0, 0, 394, 410), 20);
        canvas.ClipRoundRect(mask, antialias: true);
        Box(0, 0, 394, 410, 0xffe2ac);
        canvas.DrawCircle(279, 84, 44, Color(0xf69b56));
        Shape(0xd69262, new(0,130), new(85,71), new(197,150), new(331,93), new(394,135), new(394,275), new(0,275));
        Shape(0x668c80, new(0,195), new(159,41), new(322,196), new(394,146), new(394,302), new(0,302));
        Shape(Paper, new(99,99), new(159,41), new(224,103), new(170,80), new(156,99), new(145,76));
        Shape(0x326855, new(0,126), new(214,220), new(394,175), new(394,330), new(0,330));
        Shape(0x87b7a5, new(0,210), new(394,210), new(394,315), new(0,315));
        for (int i = 0; i < 10; i++) Box(105 + i * 37 % 175, 217 + i * 6, 32, 2, 0xc3d8b5);
        for (int i = 0; i < 21; i++)
        {
            int x = i * 20, h = 35 + Math.Abs(x - 200) / 2 + i * 17 % 40;
            for (int j = 0; j < 3; j++)
                Shape(Ink, new(x, 300-h+j*18), new(x-12-j*5, 302-h/2+j*23), new(x+12+j*5, 302-h/2+j*23));
        }
        Box(0, 285, 394, 125, Ink);
        canvas.Restore();
    }

    public nint Draw(Planner app, bool speech)
    {
        Box(0, 0, Width, Height, Paper);
        Label("NODEUI    /    SDL3", 44, 38, 15, Green, true);
        Label("Trail planner", 42, 88, 40, Ink, true);
        Label(OperatingSystem.IsWindows() ? $"F3   Speech {(speech ? "on" : "off")}" : "Keyboard demo", 797, 41, 17, Muted);
        Landscape();
        Label(app.Name.Length == 0 ? "Untitled trail" : app.Name, 588, 448, 25, White, true, 340);
        Label($"{app.Distance.GetValue()}    /    {app.Pace.SelectedId}    /    {app.Duration}", 588, 491, 18, 0xffdf9e);
        for (int i = 0; i < app.Controls.Length; i++)
        {
            int y = 120 + i * 85;
            bool focus = app.Index == i;
            if (focus) Box(37, y - 5, 500, 80, Green, 15);
            Box(42, y, 490, 70, i == 4 ? Green : focus ? 0xe1f3ea : White, 11);
            Label(app.Controls[i].GetLabel(), 62, y + 42, 19, i == 4 ? White : Ink, true);
        }
        if (app.Trail.IsEditing)
        {
            using var font = new SKFont(regular, 18);
            float Offset(int index) => font.MeasureText(app.Name[..index]);
            var selection = app.Trail.Selection;
            float origin = 215 - Math.Max(0, Offset(selection.Caret) - 288);
            canvas.Save();
            canvas.ClipRect(new SKRect(215, 130, 510, 181));
            Box(origin + Offset(selection.Start), 140, Offset(selection.End) - Offset(selection.Start), 29, 0xffcf81);
            canvas.DrawText(app.Name, origin, 162, SKTextAlign.Left, font, Color(Ink));
            Box(origin + Offset(selection.Caret), 140, 2, 29, Ink);
            canvas.Restore();
        }
        else Label(app.Name, 215, 162, 18, Green, false, 293);
        Label(app.Pace.SelectedId ?? "", 387, 247, 18, Green);
        Shape(Green, new(485, 236), new(499, 236), new(492, 245));
        Box(206, 323, 212, 5, 0xc8dad0, 2);
        float length = (float)(app.Distance.RawValue - 1) / 29 * 212;
        Box(206, 323, length, 5, Green, 2);
        canvas.DrawCircle(206 + length, 325, 9, Color(Green));
        Label(app.Distance.GetValue(), 446, 332, 17);
        Label(app.Break.IsChecked ? "On" : "Off", 413, 417, 17);
        Box(455, 396, 53, 28, app.Break.IsChecked ? Green : Muted, 14);
        canvas.DrawCircle(app.Break.IsChecked ? 494 : 469, 410, 10, Color(White));
        Label(app.Saved == app.Summary ? "Saved" : "Enter", 435, 502, 16, White);
        if (app.ChoosingPace || app.Trail.SuggestionsOpen)
        {
            var options = app.ChoosingPace ? app.Pace.Options.Select(o => o.Id).ToArray() : app.Trail.SuggestionItems;
            string? current = app.ChoosingPace ? app.UI.FocusedWidget?.GetLabel() : app.Trail.CurrentSuggestion?.Text;
            int top = app.ChoosingPace ? 279 : 194;
            Box(44, top, 487, 12 + options.Count * 48, Ink, 10);
            foreach (var option in options)
            {
                if (option == current) Box(50, top+6, 475, 48, 0xffdf9e, 7);
                Label(option, 68, top+36, 18, option == current ? Ink : White);
                top += 48;
            }
        }
        Label(app.Hint, 44, 573, 18, Green, true);
        Label(app.Announcement, 44, 608, 17, Muted, false, 907);
        Box(0, 636, Width, 58, Ink);
        Label("Tab / Shift+Tab   Move          F1   Help          F2   Read focus          F10   Quit", 44, 672, 17, White);
        canvas.Flush();
        return bitmap.GetPixels();
    }
}
