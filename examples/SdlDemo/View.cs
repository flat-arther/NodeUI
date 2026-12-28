using SkiaSharp;
using NodeUI;
using NodeUI.Widgets;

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

    // Flatten the visible panel into a scrolling viewport. NodeUI owns focus.
    void DrawPanel(Planner app)
    {
        var root = app.UI.ActiveRoot!;
        var focus = app.UI.FocusedWidget;
        var rows = new List<(bool active, Action<int> draw)>();
        void Matrix(int count, Func<int,int,Widget?> cell)
        {
            for (int row = 0; row < count; row++)
            {
                Widget?[] pair = [cell(row, 0), cell(row, 1)];
                rows.Add((pair.Contains(focus), y =>
                {
                    for (int i = 0; i < pair.Length; i++)
                    {
                        if (pair[i] is not {} item) continue;
                        bool active = item == focus;
                        int x = 42 + i * 248;
                        Box(x, y, 242, 51, active ? Green : White, 9);
                        Label(item.GetLabel(), x+14, y+32, 17, active ? White : Ink, true, 214);
                    }
                }));
            }
        }
        void Row(string title, string value, int depth, bool active, bool heading = false)
        {
            rows.Add((active, y =>
            {
                int x = 55 + 15 * Math.Max(depth, 0);
                Box(42, y, 490, 51, active ? Green : heading ? 0xdde9e1 : White, 9);
                Label(title, x, y+32, 17, active ? White : Ink, true, (value.Length == 0 ? 520 : 326) - x);
                Label(value, 332, y+32, 16, active ? White : Muted, false, 188);
            }));
        }
        void Add(Widget node, int depth)
        {
            if (node == app.Trail.SuggestionList) return; // Drawn above the draft as a popup.
            if (node is DocumentViewer document)
            {
                int line = 0;
                foreach (var text in document.Text.Split('\n'))
                    Row(text, ++line == 4 ? "Link" : "", depth, node == focus && line == document.LineNumber);
                return;
            }
            if (node == app.Distance)
            {
                rows.Add((node == focus, y =>
                {
                    bool active = node == focus;
                    uint color = active ? White : Green;
                    Box(42, y, 490, 51, active ? Green : White, 9);
                    Label(node.GetLabel(), 55, y+32, 17, active ? White : Ink, true);
                    Box(180, y+24, 220, 4, 0xb8cec7, 2);
                    float length = (float)(app.Distance.RawValue - 1) / 29 * 220;
                    Box(180, y+24, length, 4, color, 2);
                    canvas.DrawCircle(180+length, y+26, 8, Color(color));
                    Label(node.GetValue(), 438, y+32, 17, color);
                }));
                return;
            }
            var state = node.GetAccessibilityState();
            string value = node switch {
                SpinBox spin => spin.Buffer,
                _ when node == app.Save => app.Saved == app.Summary ? "Saved" : "Enter",
                _ => node.GetValue()
            };
            if (state.Checked is {} check) value = check.ToString();
            if (state.Expanded is {} open) value += open ? "   Expanded" : "   Collapsed";
            if (state.Selected == true) value += "   Selected";
            if (node == focus || node.GetLabel().Length > 0)
                Row(node.GetLabel(), value, depth, node == focus, node is Container and not Dropdown and not Item);
            if (node is Grid grid) Matrix(grid.RowCount, grid.GetCell);
            else if (node is DataTable table) Matrix(table.RowCount + 1, table.GetCell);
            else foreach (var child in node.GetVisibleChildren()) Add(child, depth + 1);
        }
        if (root is Dialog) Add(root, 0);
        else foreach (var child in root.GetVisibleChildren()) Add(child, 0);
        int first = Math.Clamp(rows.FindIndex(r => r.active) - 3, 0, Math.Max(0, rows.Count - 7));
        for (int i = first; i < Math.Min(rows.Count, first+7); i++) rows[i].draw(120 + 59 * (i-first));
        Box(539, 120, 4, 405, 0xd4dfda);
        Box(539, 120 + 405f * first / rows.Count, 4, 405f * Math.Min(7, rows.Count) / rows.Count, Green);
    }

    public nint Draw(Planner app, bool speech)
    {
        Box(0, 0, Width, Height, Paper);
        Label("NODEUI    /    SDL3", 44, 38, 15, Green, true);

        Label($"F3   Prism {(speech ? "on" : "off")}", 797, 41, 17, Muted);
        DrawPlanner(app);
        Label(app.Hint, 44, 573, 17, Green, true, 915);
        Label(app.Announcement, 44, 608, 17, Muted, false, 907);
        Box(0, 636, Width, 58, Ink);
        Label("F1  Help       Shift+F2  Read focus       Tab / Shift+Tab  Move       Arrows  Navigate       F10  Quit", 44, 672, 17, White);
        canvas.Flush();
        return bitmap.GetPixels();
    }

    void DrawPlanner(Planner app)
    {
        Label("Trail planner", 42, 88, 40, Ink, true);
        Landscape();
        Label(app.Name.Length == 0 ? "Untitled trail" : app.Name, 588, 448, 25, White, true, 340);
        Label($"{app.Distance.GetValue()}    /    {app.Pace.SelectedId}    /    {app.Duration}", 588, 491, 18, 0xffdf9e);
        DrawPanel(app);
        if (app.Trail.IsEditing)
        {
            Box(180, 120, 352, 51, Green, 9);
            canvas.Save();
            canvas.Translate(0, -6);
            using var font = new SKFont(regular, 18);
            float Offset(int index) => font.MeasureText(app.Name[..index]);
            var selection = app.Trail.Selection;
            float origin = 215 - Math.Max(0, Offset(selection.Caret) - 288);
            canvas.ClipRect(new SKRect(215, 130, 510, 181));
            Box(origin + Offset(selection.Start), 140, Offset(selection.End) - Offset(selection.Start), 29, 0x487f9b);
            canvas.DrawText(app.Name, origin, 162, SKTextAlign.Left, font, Color(White));
            Box(origin + Offset(selection.Caret), 140, 2, 29, White);
            canvas.Restore();
        }
        if (app.Trail.SuggestionsOpen)
        {
            var options = app.Trail.SuggestionItems;
            string? current = app.Trail.CurrentSuggestion?.Text;
            int top = 174;
            Box(44, top, 487, 12 + options.Count * 48, Ink, 10);
            foreach (var option in options)
            {
                if (option == current) Box(50, top+6, 475, 48, 0xffdf9e, 7);
                Label(option, 68, top+36, 18, option == current ? Ink : White);
                top += 48;
            }
        }
    }
}
