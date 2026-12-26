using System.Numerics;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using System.Text.Json;
using Mantis.Native;
#endif

namespace Mantis.Probe;

// Font text over a black screen: German, Russian and Chinese lines, colored runs, a bold CFF face,
// a condensed WOFF2 face, clipped text and rounded panels. The HUD is 320 x 180 logical units on a
// 640 x 360 capture, so one unit is two pixels. Native runs print each measured line's pixel box
// with the ink a CPU rasterizer gives the same glyphs at that size. The second frame is a settings
// screen of interface widgets: a dialog panel, toggle, slider, text field, scroll area and an open
// dropdown list with the keyboard focus ring on one of its options.
internal static partial class Program
{
    public const int Width = 640, Height = 360;
    private const float Scale = 2;
    private static Typeface? _face;
    private static readonly Hud Overlay = new(320, 180);

    private static Typeface Face(string[] fonts)
    {
        if (_face != null) return _face;
        var faces = fonts.Select(f => Font.Load(Convert.FromBase64String(f))).ToArray();
        // Regular TTF, bold OTF, condensed bold WOFF2, then the Chinese CFF face as the fallback family.
        return _face = new Typeface(new FontFamily(faces[0], faces[1], faces[2]), new FontFamily(faces[3]));
    }

    private sealed record Line(TextLayout Layout, float X, float Y);

    private static List<Line> Lines(Typeface face)
    {
        var gold = new Vector4(1, .8f, .25f, 1);
        var sky = new Vector4(.45f, .8f, 1, 1);
        var style = new TextStyle(face, 12);
        return
        [
            new(TextLayout.Create("Größenänderung: Äpfel, Öfen & Übungen — Straße", style), 8, 6),
            new(TextLayout.Create("Съешь же ещё этих мягких французских булок, да выпей чаю", style, 300), 8, 24),
            new(TextLayout.Create("村庄的夜晚很安静。我们明天早上出发，去山里寻找失落的钟声！", style with { Size = 14 }, 300), 8, 58),
            new(TextLayout.Create([new("Gold: "), new("250", gold), new(" · Дом "), new("村庄", sky)], style with { Size = 14, Weight = 700 }), 8, 100),
            new(TextLayout.Create("Settings · Настройки · 设置", style with { Size = 14, Weight = 700, Stretch = 3, Align = TextAlign.Right }, 200), 8, 122),
        ];
    }

    private static Scene Build(string[] fonts)
    {
        var face = Face(fonts);
        var scene = new Scene { ClearColor = new(0, 0, 0, 1) };
        Overlay.Begin((float)Width / Height);
        foreach (var line in Lines(face)) Overlay.Text(line.Layout, line.X, line.Y);
        // Rounded panels with borders, and text clipped to a box.
        Overlay.Panel(new(220, 140, 92, 32), new PanelStyle(new(.1f, .2f, .45f, 1), new(.9f, .9f, 1, 1), 2, 8));
        Overlay.Panel(new(226, 146, 20, 20), new PanelStyle(new(.9f, .3f, .2f, 1), Radius: 10));
        Overlay.PushClip(new(8, 148, 120, 14));
        Overlay.Text(8, 146, "Clipped text runs past the edge 村庄", new TextStyle(face, 14));
        Overlay.PopClip();
        Overlay.Text(252, 148, "OK", new TextStyle(face, 14) { Color = Vector4.One, Weight = 700 });
        Overlay.AppendTo(scene);
        return scene;
    }

    private static UiScreen? _settings;

    private static Scene Widgets(string[] fonts)
    {
        var face = Face(fonts);
        if (_settings == null)
        {
            var theme = new UiTheme(new TextStyle(face, 8)) { Heading = new TextStyle(face, 10) { Weight = 700 }, Spacing = 4, ControlPadding = new(6, 3) };
            var rows = new Column([.. Enumerable.Range(1, 8).Select(i => new Label($"Spielstand {i} · 存档 {i} · Сохранение {i}"))]) { Spacing = 2 };
            var quality = new Dropdown(["Niedrig", "Mittel", "Hoch", "Ультра", "图形"], 2) { Id = "quality" };
            var panel = new Box(new Column(
                new Label("Einstellungen · 设置") { Heading = true },
                new Toggle("Musik · Музыка", true),
                new Row(new Label("Lautstärke"), new Slider(0, 10, 7, 1) { Grow = 1 }),
                new TextField("Dorf am Fluss 村庄") { Id = "name" },
                quality,
                new ScrollArea(rows) { Height = 24 },
                new Row(new Button("Abbrechen") { Enabled = false }, new Box { Grow = 1 }, new Button("Speichern"))))
            {
                Anchor = UiAnchor.Center, Width = 200, Padding = 8, Background = theme.Dialog
            };
            _settings = new UiScreen(theme, new Box(panel) { Background = new PanelStyle(new(.05f, .07f, .1f, 1)) })
                { CacheMeasurements = true };
            _settings.Update(new UiInput(), 400, 240);
            _settings.Update(new UiInput(), 320, 180);
            // Open the dropdown with keys, so the focus ring shows on its selected option, then move down one.
            _settings.Focus(quality);
            _settings.Update(new UiInput().Press(UiKey.Accept), 320, 180);
            _settings.Update(new UiInput().Press(UiKey.Down), 320, 180);
            ((ScrollArea)panel.Descendants().OfType<ScrollArea>().First()).ScrollY = 9;
            _settings.Update(new UiInput { DeltaTime = 1 / 60f }, 320, 180);
        }
        var scene = new Scene { ClearColor = new(0, 0, 0, 1) };
        Overlay.Begin((float)Width / Height);
        _settings.Draw(Overlay);
        Overlay.AppendTo(scene);
        return scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }
    [JSExport]
    public static void Render(string fonts, int frame) => Renderer.Render(frame == 0 ? Build(fonts.Split(',')) : Widgets(fonts.Split(',')));
#else
    public static void Main(string[] args)
    {
        using var input = JsonDocument.Parse(Console.In.ReadToEnd());
        var fonts = input.RootElement.GetProperty("fonts").EnumerateArray().Select(f => f.GetString()!).ToArray();
        using var host = new NativeHost(Width, Height, true, "Fonts", "review");
        host.Draw(Build(fonts), "0.png");
        // Draw again: the glyph pages are resident and the batches are reused.
        host.Draw(Build(fonts), "1.png");
        host.Draw(Widgets(fonts), "ui.png");
        _settings!.CacheMeasurements = false;
        _settings.Update(new UiInput(), 320, 180);
        host.Draw(Widgets(fonts), "ui-full.png");
        var boxes = Lines(Face(fonts)).Select(line =>
        {
            float ink = 0;
            foreach (var glyph in line.Layout.Glyphs)
            {
                var bitmap = glyph.Font.Rasterize(glyph.Glyph, glyph.Size * Scale);
                float strength = MathF.Max(glyph.Color.X, MathF.Max(glyph.Color.Y, glyph.Color.Z));
                ink += bitmap.Coverage.Sum() * strength;
            }
            return new
            {
                x = (int)MathF.Floor((line.X - 2) * Scale), y = (int)MathF.Floor((line.Y - 2) * Scale),
                w = (int)MathF.Ceiling((line.Layout.BoxWidth + 4) * Scale), h = (int)MathF.Ceiling((line.Layout.Height + 4) * Scale),
                ink, lines = line.Layout.Lines.Count, emboldened = line.Layout.Glyphs.Count(g => g.Embolden)
            };
        }).ToArray();
        Console.WriteLine(JsonSerializer.Serialize(new { boxes, pages = Overlay.Glyphs.Pages.Count, glyphs = Overlay.Glyphs.Count,
            rasterized = Overlay.Glyphs.Rasterized, uiTextures = host.UiTextures }));
    }
#endif
}
