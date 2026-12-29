using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

public sealed partial class ProjectGame
{
    static readonly Vector4 Ink = new(.046f, .065f, .078f, .94f);
    static readonly Vector4 White = new(1, .987f, .935f, 1);
    static readonly Vector4 Gold = new(1, .745f, .155f, 1);
    static readonly Vector4 Vermilion = new(1, .257f, .108f, 1);
    static readonly Vector4 Muted = new(.724f, .779f, .79f, 1);
    static readonly Vector4 Rule = new(.85f, .91f, .95f, .22f);
    static readonly Vector4 Mint = new(.39f, .92f, .74f, 1);
    static readonly UiTexture Shade = Fade();
    static UiTexture Fade()
    {
        byte[] pixels = new byte[256 * 4];
        for (int i = 0; i < 256; i++)
        {
            float a = Math.Clamp((i - 83) / 172f, 0, 1);
            pixels[4 * i] = 8;
            pixels[4 * i + 1] = 14;
            pixels[4 * i + 2] = 20;
            pixels[4 * i + 3] = (byte)((252 - i * .14f) * (1 - a * a * (3 - 2 * a)));
        }
        return new(256, 1, UiTextureFormat.Rgba, pixels);
    }

    // Reuse each slot and emit the glyphs together after the shapes to avoid
    // switching between the font atlas and plain geometry for every label.
    readonly List<TextLayout> hudLines = [];
    readonly List<(float X, float Y, Vector4 Color)> positions = [];
    readonly List<(HudRect Rect, string Action)> menuTargets = [];
    Vector2 hover = new(-1, -1);
    public override void PointerHover(float x, float y) => hover = new(x, y);
    public override string? PointerAction(float x, float y)
    {
        var point = hud.Point(new(x, y));
        foreach (var target in menuTargets)
            if (target.Rect.Contains(point)) return target.Action;
        return null;
    }

    void Label(string label, float x, float y, float size, Vector4 color, TextAlign align = TextAlign.Left)
    {
        int slot = positions.Count;
        var line = slot < hudLines.Count ? hudLines[slot] : null;
        if (line == null || line.Text != label || line.Style.Size != size || line.Style.Typeface != face)
        {
            line = TextLayout.Create(label, new TextStyle(face, size));
            if (slot == hudLines.Count) hudLines.Add(line);
            else hudLines[slot] = line;
        }
        if (align != TextAlign.Left) x -= line.Width * (align == TextAlign.Center ? .5f : 1);
        positions.Add((x, y, color));
    }

    void Box(float x, float y, float w, float h, Vector4 color) => hud.Fill(new(x, y, w, h), color);
    void Slash(float x, float y, float w, float h, float cut, Vector4 color) =>
        hud.Polygon([new(x + cut, y), new(x + w, y), new(x + w - cut, y + h), new(x, y + h)], color);
    void Arrow(float x, float y, float direction, Vector4 tint) =>
        hud.Polyline([new(x - direction * 2, y - 4), new(x + direction * 2, y), new(x - direction * 2, y + 4)], 1.55f, tint);
    bool Target(float x, float y, float w, float h, string action)
    {
        HudRect rect = new(x, y, w, h);
        menuTargets.Add((rect, action));
        return !OnController && rect.Contains(hud.Point(hover));
    }

    void Display(Scene scene, float aspect)
    {
        hud.Begin(aspect);
        positions.Clear();
        menuTargets.Clear();
        if (car.Done) Results();
        else if (countdown < 0 || optionsOpen)
        {
            float y = (hud.Height - 360) * .5f;
            if (optionsOpen || guideOpen) Box(0, 0, hud.Width, hud.Height, new(0, .02f, .04f, .41f));
            hud.Image(new(0, 0, 376, hud.Height), Shade);
            if (guideOpen) Controls(y);
            else if (optionsOpen) Settings(y);
            else Selection(y);
        }
        else DrivingHud();
        for (int i = 0; i < positions.Count; i++)
        {
            var (x, y, color) = positions[i];
            hud.Text(hudLines[i], x, y, color);
        }
        hud.AppendTo(scene);
    }

    string Key(string key, string pad) => OnController ? pad : key;

    void Wordmark(float y)
    {
        Slash(25, y + 10, 11, 21, 5, Vermilion);
        Slash(34, y + 10, 11, 21, 5, Vermilion);
        Slash(43, y + 10, 11, 21, 5, Vermilion);
        Label("REDLINE", 60, y, 30, White);
        Label("RALLY", 190, y, 30, Vermilion);
    }

    void Row(float x, float y, float w, string action, string key, string name, string value)
    {
        bool hot = Target(x, y, w, 27, action);
        if (hot) Box(x, y, w, 27, Gold with { W = .17f });
        Box(x, y + 26.5f, w, .5f, Rule);
        Label(key, x + 3, y + 7, 10, Gold);
        Label(name, x + 42, y + 7, 10, Muted);
        Label(value, x + w - 16, y + 5, 12, hot ? Gold : White, TextAlign.Right);
        Arrow(x + w - 5, y + 13, 1, hot ? White : Gold);
    }

    void Primary(float x, float y, float w, string action, string key, string caption)
    {
        bool hot = Target(x, y, w, 36, action);
        Slash(x, y, w, 36, 7, hot ? White : Gold);
        Slash(x + 11, y + 7, 36, 22, 4, Ink);
        Label(key, x + 29, y + 10, 12, White, TextAlign.Center);
        Label(caption, x + 57, y + 7, 16, Ink);
        Arrow(x + w - 21, y + 18, 1, Ink);
        Arrow(x + w - 15, y + 18, 1, Ink);
    }

    void Link(float x, float y, float w, string action, string key, string label)
    {
        bool hot = Target(x, y, w, 24, action);
        if (hot) Box(x, y, w, 24, White with { W = .12f });
        Label(key, x + 4, y + 5, 10, Gold);
        Label(label, x + 39, y + 5, 10, hot ? Gold : White);
    }

    void Selection(float y)
    {
        const float x = 25, width = 222;
        Wordmark(y + 10);
        Box(x, y + 57, width, .65f, Rule);
        Label($"SPECIAL STAGE   /   0{car.Stage + 1}   OF   03", x, y + 64, 9, Gold);
        Label(Names[car.Stage], x - 1, y + 75, 23, White);
        for (int i = 0; i < 2; i++)
        {
            float left = x + 167 + i * 29;
            bool hot = Target(left, y + 73, 26, 31, i == 0 ? "Left" : "Right");
            Box(left, y + 76, 26, 25, hot ? Gold : White with { W = .125f });
            if (OnController) Arrow(left + 13, y + 88, i == 0 ? -1 : 1, hot ? Ink : White);
            else
            {
                Label(i == 0 ? "A" : "D", left + (i == 0 ? 16 : 10), y + 81, 11, hot ? Ink : White, TextAlign.Center);
                Arrow(left + (i == 0 ? 6 : 20), y + 88, i == 0 ? -1 : 1, hot ? Ink : Gold);
            }
        }
        Label(car.Stage switch { 1 => "SNOW   /   LOW GRIP", 2 => "WET CLAY   /   RAIN", _ => "GRAVEL   /   DRY" }, x, y + 105, 9, Muted);
        Label("1.80 KM", x + width, y + 105, 10, White, TextAlign.Right);
        Route(x, y + 136, width);
        Label("PERSONAL BEST", x, y + 155, 8, Muted);
        Label(Best > 0 ? Time(Best) : "NO TIME SET", x + width, y + 154, 9, White, TextAlign.Right);
        Box(x, y + 170, width, .6f, Rule);
        Row(x, y + 171, width, "Vault", Key("V", "UP"), "CAR", car.Coupe ? "KESTREL GT" : "LYNX RS");
        Row(x, y + 198, width, "Sprint", Key("SHIFT", "L3"), "HANDLING", car.Casual ? "CASUAL" : "SIMULATION");
        bool cabin = !cameraChosen || car.Camera == 5;
        Row(x, y + 225, width, "Interact", Key("F", "Y"), "VIEW", Cameras[cabin ? 5 : car.Camera]);
        Primary(x - 2, y + 265, width + 4, "Forward", Key("W", "RT"), "START STAGE");
        Link(x, y + 311, 112, "Pause", Key("ESC", "START"), "SETTINGS");
        Link(x + 115, y + 311, 107, "Fire", Key("H", "RIGHT"), "CONTROLS");

        float right = hud.Width - 24, bottom = hud.Height - 23;
        if (!cameraChosen)
        {
            // Keep the car in full view, with its dispatch number on the lower edge.
            Box(right - 195, bottom - 31, 195, 31, Ink);
            Slash(right - 201, bottom - 31, 13, 31, 6, car.Coupe ? Vermilion : new(.15f, .52f, 1, 1));
            Label(car.Coupe ? "GT   /   COUPE" : "RS   /   HATCHBACK", right - 180, bottom - 23, 11, White);
        }
        float button = right - 71;
        bool highlight = Target(button, bottom - 31, 71, 31, cabin ? "Reload" : "Crouch");
        Box(button, bottom - 31, 71, 31, highlight ? Gold : new(.14f, .17f, .19f, .97f));
        Label(cabin ? Key("R", "X") : Key("C", "B"), button + 9, bottom - 22, 10, highlight ? Ink : Gold);
        Label(cabin ? "CHASE" : "CABIN", button + 24, bottom - 22, 10, highlight ? Ink : White);
    }

    void Route(float x, float y, float width)
    {
        Span<Vector2> path = stackalloc Vector2[121];
        for (int i = 0; i < path.Length; i++)
            path[i] = new(x + 4 + (width - 8) * i / 120, y - Road(i * 15) * .36f);
        hud.Polyline(path, 1.55f, White);
        for (int i = 0; i < path.Length; i += 40)
        {
            hud.Ring(path[i], 2.4f, 3.6f, Ink);
            hud.Ring(path[i], 2.4f, 1.55f, i is 0 or 120 ? Gold : Muted);
        }
        hud.Ring(path[0], 1.5f, 3, Gold);
        Flag(path[^1].X - 4, path[^1].Y - 4, 2);
    }

    void Flag(float x, float y, float size)
    {
        Box(x, y, 4 * size, 4 * size, Ink);
        for (int row = 0; row < 4; row++)
            for (int col = row % 2; col < 4; col += 2)
                Box(x + col * size, y + row * size, size, size, White);
    }

    void Settings(float y)
    {
        bool paused = countdown >= 0;
        const float x = 25, width = 242;
        Label(paused ? $"SS 0{car.Stage + 1}   /   {Names[car.Stage]}" : "REDLINE   /   RALLY", x, y + 15, 10, Gold);
        Label(paused ? "PAUSED" : "SETTINGS", x, y + 31, 28, White);
        if (paused) Label(Time(car.Clock + car.Penalty), x + width, y + 44, 13, White, TextAlign.Right);
        Box(x, y + 76, width, .7f, Rule);
        Row(x, y + 77, width, "Inventory", Key("G", "VIEW"), "GRAPHICS", QualityNames[(int)_detail]);
        Row(x, y + 104, width, "Aim", "B", "MOTION BLUR", _detail == Detail.Low ? "OFF ON LOW" : blur ? "ON" : "OFF");
        Row(x, y + 131, width, "Prone", Key("Z", "R3"), "STEER ASSIST", AssistNames[car.Assist]);
        Row(x, y + 158, width, "Vault", Key("V", "UP"), "HUD", compactHud ? "COMPACT" : "FULL");
        Row(x, y + 185, width, "Interact", Key("F", "Y"), "CAMERA", Cameras[countdown < 0 && !cameraChosen ? 5 : car.Camera]);
        if (paused)
        {
            Link(x, y + 223, 120, "Reload", Key("R", "X"), "RESTART");
            Link(x + 126, y + 223, 116, "Use", Key("X", "DOWN"), "END RUN");
        }
        else
        {
            Label(_detail switch { Detail.Low => "FEWER EFFECTS FOR FASTER FRAMES", Detail.Medium => "BALANCED LIGHTING AND DETAIL",
                Detail.Ultra => "FULL OCCLUSION AND LONGER SHADOWS", _ => "LIVE REFLECTIONS AND SOFT SHADOWS" }, x, y + 230, 10, Muted);
        }
        Primary(x - 2, y + 260, width + 4, "Pause", Key("ESC", "START"), paused ? "RESUME" : "BACK TO STAGE");
        Link(x, y + 310, 139, "Fire", Key("H", "RIGHT"), "CONTROLS");
    }

    void Controls(float y)
    {
        Label("REDLINE   /   RALLY", 25, y + 15, 10, Gold);
        Label("CONTROLS", 25, y + 31, 28, White);
        float line = y + 80;
        void Control(string action, string keys, string pad)
        {
            Box(25, line - 2, 271, .55f, Rule);
            Label(action, 25, line, 10, Muted);
            Label(keys, 149, line, 10, OnController ? White : Gold);
            Label(pad, 296, line, 10, OnController ? Gold : White, TextAlign.Right);
            line += 18;
        }
        Control("STEER", "A / D", "LEFT STICK");
        Control("THROTTLE", "W", "RT");
        Control("BRAKE", "S / Q", "LT");
        Control("HANDBRAKE", "SPACE", "A");
        Control("COCKPIT", "C", "B");
        Control("NEXT VIEW", "F", "Y");
        Control("RECOVER", "R", "X");
        Control("PAUSE", "ESC", "START");
        Control("STAGE MENU", "X", "D-PAD DOWN");
        Label("BRAKE BEFORE TURNING. HOLD S AT REST TO REVERSE.", 25, y + 252, 9, White);
        Label("LOWER PACE NOTE NUMBERS MEAN TIGHTER TURNS.", 25, y + 268, 9, White);
        Primary(23, y + 300, 245, "Pause", Key("ESC", "START"), "BACK");
    }
}
