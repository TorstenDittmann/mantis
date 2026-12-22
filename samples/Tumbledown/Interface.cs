using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>The level and its banners, the medals so far, what is left in the magazine, and how it ended.</summary>
internal sealed class Interface
{
    private static readonly Vector4 Ink = new(.98f, .95f, .88f, 1), Quiet = new(.98f, .95f, .88f, .66f), Amber = new(1, .72f, .3f, 1),
        Shade = new(.055f, .05f, .055f, .62f), Track = new(1, 1, 1, .16f), Red = new(.93f, .2f, .15f, 1), Blue = new(.25f, .5f, 1, 1);
    private static readonly Vector4 Edge = new(1, .96f, .88f, .14f);
    private readonly Hud _hud = new(640, 360);
    private readonly TextStyle _title, _label, _heading;

    public Interface()
    {
        var face = new Typeface(new FontFamily(Assets.Load(typeof(ProjectGame).Assembly).Font("hud")));
        _title = new(face, 15) { Color = Ink, Weight = 600 };
        _label = new(face, 10.5f) { Color = Ink, Weight = 500 };
        _heading = new(face, 26) { Color = Ink, Weight = 600 };
    }

    public void Draw(Scene scene, ProjectGame game, float aspect)
    {
        _hud.Begin(aspect);
        Goal(game);
        Medals(game);
        if (game.Outcome == Verdict.None) Gun(game);
        else Result(game);
        _hud.AppendTo(scene);
    }

    /// <summary>Centered or right-aligned text needs a box to align in.</summary>
    private void Centered(float middle, float y, string text, TextStyle style, float width = 600) =>
        _hud.Text(middle - width / 2, y, text, style with { Align = TextAlign.Center }, width);

    private static Vector4 MedalColor(int medal) => medal switch
    {
        3 => new(1, .76f, .26f, 1), 2 => new(.78f, .82f, .88f, 1), 1 => new(.8f, .46f, .26f, 1), _ => Track
    };

    private void Goal(ProjectGame game)
    {
        const float x = 18, y = 16, width = 226;
        var level = game.Current;
        _hud.Panel(new(x, y, width, 60), new(Shade, Edge, .6f, 5));
        _hud.Text(x + 10, y + 5, level.Name, _title);
        _hud.Text(x + 10, y + 23, level.Aim, _label with { Color = Quiet });
        if (level.Goal > 0)
        {
            bool enough = level.Percent >= level.Goal;
            var bar = new HudRect(x + 10, y + 46, width - 98, 4);
            _hud.Meter(bar, level.Percent / 100f, Track, enough ? Amber : Ink);
            _hud.Fill(new(bar.X + bar.Width * level.Goal / 100, bar.Y - 2, 1.5f, bar.Height + 4), Amber);
            _hud.Text(x, y + 41, $"{level.Percent}% of {level.Goal}%", _label with { Align = TextAlign.Right }, width - 10);
            return;
        }
        float at = Banners(x + 10, y + 43, level.Count(Banner.Red), Red, "to drop");
        var blue = level.Count(Banner.Blue);
        if (blue.All > 0) Banners(at + 12, y + 43, blue, Blue, "to spare");
    }

    private float Banners(float x, float y, (int Left, int All) count, Vector4 color, string text)
    {
        for (int i = 0; i < count.All; i++) _hud.Panel(new(x + 13 * i, y, 10, 8), new(i < count.Left ? color : Track, Edge, .6f, 1.5f));
        x += 13 * count.All + 3;
        _hud.Text(x, y - 3, text, _label with { Color = Quiet });
        return x + 42;
    }

    /// <summary>One mark for each level. Q and E move between the open ones.</summary>
    private void Medals(ProjectGame game)
    {
        const float size = 15, step = 20;
        float left = _hud.Width - 18 - step * Level.Levels - 8, y = 16;
        _hud.Panel(new(left, y, step * Level.Levels + 8, 27), new(Shade, Edge, .6f, 5));
        for (int i = 0; i < Level.Levels; i++)
        {
            bool here = i == game.Current.Index, open = game.Open(i);
            int medal = game.Medals[i];
            float x = left + 6.5f + step * i;
            _hud.Panel(new(x, y + 6, size, size), new(medal > 0 ? MedalColor(medal) : Track with { W = open ? .2f : .06f }, here ? Ink : Edge, here ? 1.4f : .6f, size / 2));
            Centered(x + size / 2, y + 7.2f, $"{i + 1}", _label with { Size = 9, Weight = 600, Color = medal > 0 ? new(.08f, .06f, .05f, 1) : open ? Ink : Quiet with { W = .3f } }, 30);
        }
    }

    private void Gun(ProjectGame game)
    {
        var level = game.Current;
        var (iron, powder, loaded) = game.Magazine;
        float middle = _hud.Width / 2, right = _hud.Width - 18, y = _hud.Height - 46;
        if (level.Powder > 0) Rack(right - 106, y, "Powder", powder, level.Powder, loaded == Ammo.Powder, new(1, .42f, .24f, 1));
        Rack(right - (level.Powder > 0 ? 218 : 106), y, "Iron", iron, level.Iron, loaded == Ammo.Iron, new(.72f, .74f, .78f, 1));
        if (game.Aiming && game.Power > 0)
        {
            _hud.Panel(new(middle - 72, y + 9, 144, 9), new(Shade, Edge, .6f, 4.5f));
            _hud.Panel(new(middle - 70, y + 11, Math.Max(5, 140 * game.Power), 5), new(Vector4.Lerp(Ink, Amber, game.Power), Edge, .4f, 2.5f));
        }
        if (game.Fired.Count > 0 || game.Power > 0) return;
        Hint(level.Powder > 0 ? 370 : 400, level.Hint, level.Index == 0 ? "Hold the left mouse button, then release to fire. A and D move the gun."
            : level.Powder > 0 ? "F changes ammunition. R starts the level again." : "R starts the level again. Q and E change level.");
    }

    private void Hint(float width, string first, string second)
    {
        float y = _hud.Height - 54;
        _hud.Panel(new(18, y, width, 36), new(Shade, Edge, .6f, 5));
        _hud.Text(28, y + 4, first, _label);
        _hud.Text(28, y + 18, second, _label with { Color = Quiet });
    }

    private void Rack(float x, float y, string name, int left, int full, bool loaded, Vector4 color)
    {
        _hud.Panel(new(x, y, 106, 28), new(loaded ? Shade with { W = .78f } : Shade with { W = .4f }, loaded ? Amber : Edge, loaded ? 1.2f : .6f, 5));
        _hud.Text(x + 10, y + 7.5f, name, _label with { Color = loaded ? Ink : Quiet });
        for (int i = 0; i < full; i++)
            _hud.Panel(new(x + 98 - 12 * (full - i), y + 9, 10, 10), new(i < left ? color : Track, Edge, .6f, 5));
    }

    private void Result(ProjectGame game)
    {
        float shown = Math.Clamp((game.Since - 6) / 18f, 0, 1);
        if (shown <= 0) return;
        var level = game.Current;
        bool won = game.Outcome == Verdict.Won, last = level.Index == Level.Levels - 1;
        float middle = _hud.Width / 2, y = _hud.Height * .58f + 8 * (1 - shown);
        Vector4 Faded(Vector4 color) => color with { W = color.W * shown };
        string shots = $"{game.Fired.Count} {(game.Fired.Count == 1 ? "shot" : "shots")}";
        int gold = Array.FindAll([.. game.Medals], m => m == 3).Length;
        var (heading, detail, next) = game.Outcome switch
        {
            Verdict.Won when last => ("The viaduct is down", $"{char.ToUpperInvariant(ProjectGame.MedalName(game.Medal)[0])}{ProjectGame.MedalName(game.Medal)[1..]} in {shots}. You hold {gold} of {Level.Levels} golds.", "Q goes back. R tries again."),
            Verdict.Won => ($"{char.ToUpperInvariant(ProjectGame.MedalName(game.Medal)[0])}{ProjectGame.MedalName(game.Medal)[1..]}",
                game.Medal == 3 ? $"Done in {shots}." : $"Done in {shots}. Gold takes {level.Gold}.", "Fire for the next level. R tries again."),
            Verdict.BlueFell => ("A blue banner fell", "Those have to stay up.", "R tries again."),
            _ => ("Out of shots", level.Goal > 0 ? $"{level.Percent}% is down. You need {level.Goal}%." : "A red banner still flies.", "R tries again.")
        };
        _hud.Panel(new(middle - 150, y, 300, 84), new(Faded(Shade with { W = .76f }), Faded(Edge), .6f, 8));
        Centered(middle, y + 8, heading, _heading with { Color = Faded(won ? MedalColor(game.Medal) : Ink) });
        Centered(middle, y + 43, detail, _label with { Size = 12, Color = Faded(Ink) });
        Centered(middle, y + 62, next, _label with { Color = Faded(Quiet) });
    }
}
