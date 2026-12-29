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
    static readonly Vector4 Signal = new(1, .238f, .095f, 1);
    static readonly Vector4 Paper = new(.99f, .99f, .982f, 1);
    static readonly Vector4 Night = new(.026f, .032f, .041f, 1);
    static readonly UiTexture Shade = Fade();
    static UiTexture Fade()
    {
        byte[] pixels = new byte[256 * 4];
        for (int i = 0; i < 256; i++)
        {
            float a = Math.Clamp((i - 39) / 216f, 0, 1);
            pixels[4 * i] = 8;
            pixels[4 * i + 1] = 14;
            pixels[4 * i + 2] = 20;
            pixels[4 * i + 3] = (byte)((247 - i * .19f) * (1 - a * a * (3 - 2 * a)));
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

    void Label(string label, float x, float y, float size, Vector4 color, TextAlign align = TextAlign.Left,
        Typeface? type = null, float tracking = 0, bool italic = false)
    {
        type ??= face;
        int slot = positions.Count;
        var line = slot < hudLines.Count ? hudLines[slot] : null;
        if (line == null || line.Text != label || line.Style.Size != size || line.Style.Typeface != type ||
            line.Style.LetterSpacing != tracking || line.Style.Italic != italic)
        {
            line = TextLayout.Create(label, new TextStyle(type, size) { LetterSpacing = tracking, Italic = italic });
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
            if (optionsOpen || guideOpen)
            {
                Box(0, 0, hud.Width, hud.Height, Night with { W = .63f });
                hud.Image(new(0, 0, 435, hud.Height), Shade);
            }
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

    void Small(string value, float x, float y, float size, Vector4 color, TextAlign align = TextAlign.Left, float tracking = .34f)
        => Label(value, x, y, size, color, align, ui, tracking);

    void TitleText(string value, float x, float y, float size, Vector4 color, TextAlign align = TextAlign.Left)
        => Label(value, x, y, size, color, align, headline, .04f);

    void Row(float x, float y, float w, string action, string key, string name, string value)
    {
        bool hot = Target(x, y, w, 27, action);
        if (hot) Box(x, y, w, 27, Paper with { W = .11f });
        Box(x, y + 26.5f, w, .42f, Rule);
        Keycap(key, x + 2, y + 7);
        Small(name, x + 40, y + 8, 8, Muted);
        Small(value, x + w - 18, y + 7, 9, hot ? Signal : Paper, TextAlign.Right);
        Arrow(x + w - 7, y + 13, 1, Signal);
    }

    void Primary(float x, float y, float w, string action, string key, string caption)
    {
        bool hot = Target(x, y, w, 36, action);
        Box(x, y, w, 36, hot ? Paper : Signal);
        Keycap(key, x + 11, y + 11, Night);
        TitleText(caption, x + 52, y + 6, 16, Night);
        Arrow(x + w - 19, y + 18, 1, Night);
        Arrow(x + w - 13, y + 18, 1, Night);
    }

    void Link(float x, float y, float w, string action, string key, string label)
    {
        bool hot = Target(x, y, w, 24, action);
        if (hot) Box(x, y, w, 24, Paper with { W = .12f });
        Keycap(key, x + 3, y + 5);
        Small(label, x + 38, y + 6, 8, hot ? Signal : Paper);
    }

    void Route(float x, float y, float width)
    {
        Span<Vector2> path = stackalloc Vector2[121];
        for (int i = 0; i < path.Length; i++)
            path[i] = new(x + 4 + (width - 8) * i / 120, y - Road(i * 15) * .36f);
        hud.Polyline(path, 1.18f, Paper);
        for (int i = 0; i < path.Length; i += 40)
        {
            hud.Ring(path[i], 2.4f, 3.6f, Ink);
            hud.Ring(path[i], 2.4f, 1.55f, i is 0 or 120 ? Signal : Muted);
        }
        hud.Ring(path[0], 1.5f, 3, Signal);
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
        Small(paused ? $"SS 0{car.Stage + 1}   /   {Names[car.Stage]}" : "REDLINE   /   RALLY", x, y + 14, 8, Signal);
        TitleText(paused ? "PAUSED" : "SETTINGS", x, y + 25, 29, Paper);
        if (paused) TitleText(Time(car.Clock + car.Penalty), x + width, y + 34, 18, Paper, TextAlign.Right);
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
        Primary(x - 2, y + 260, width + 4, "Pause", Key("ESC", "START"), paused ? "RESUME" : inGarage ? "GARAGE" : "BACK TO STAGE");
        Link(x, y + 310, 139, "Fire", Key("H", "RIGHT"), "CONTROLS");
    }

    void Controls(float y)
    {
        Small("REDLINE   /   RALLY", 25, y + 14, 8, Signal);
        TitleText("CONTROLS", 25, y + 25, 29, Paper);
        float line = y + 80;
        void Control(string action, string keys, string pad)
        {
            Box(25, line - 2, 271, .55f, Rule);
            Small(action, 25, line + 1, 8, Muted);
            Small(keys, 149, line, 9, OnController ? Muted : Paper);
            Small(pad, 296, line, 9, OnController ? Paper : Muted, TextAlign.Right);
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
