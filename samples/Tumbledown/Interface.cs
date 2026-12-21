using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>What is left in the magazine, how much of the viaduct is down, and how it ended.</summary>
internal sealed class Interface
{
    private static readonly Vector4 Ink = new(.98f, .95f, .88f, 1), Quiet = new(.98f, .95f, .88f, .66f), Amber = new(1, .72f, .3f, 1),
        Shade = new(.055f, .05f, .055f, .62f), Track = new(1, 1, 1, .16f);
    private static readonly Vector4 Edge = new(1, .96f, .88f, .14f);
    private readonly Hud _hud = new(640, 360);
    private readonly TextStyle _number, _label, _heading;

    public Interface()
    {
        var face = new Typeface(new FontFamily(Assets.Load(typeof(ProjectGame).Assembly).Font("hud")));
        _number = new(face, 25) { Color = Ink, Weight = 600 };
        _label = new(face, 10.5f) { Color = Ink, Weight = 500 };
        _heading = new(face, 28) { Color = Ink, Weight = 600 };
    }

    public void Draw(Scene scene, ProjectGame game, float aspect)
    {
        _hud.Begin(aspect);
        Progress(game);
        if (game.Outcome == Verdict.None) Gun(game);
        else Result(game);
        _hud.AppendTo(scene);
    }

    /// <summary>Centered or right-aligned text needs a box to align in.</summary>
    private void Centered(float middle, float y, string text, TextStyle style, float width = 600) =>
        _hud.Text(middle - width / 2, y, text, style with { Align = TextAlign.Center }, width);


    private void Progress(ProjectGame game)
    {
        const float x = 18, y = 16, width = 146;
        bool enough = game.Percent >= ProjectGame.Goal;
        _hud.Panel(new(x, y, width, 51), new(Shade, Edge, .6f, 5));
        _hud.Text(x + 10, y + 4, $"{game.Percent}%", _number with { Color = enough ? Amber : Ink });
        _hud.Text(x, y + 15, enough ? "down" : $"down of {ProjectGame.Goal}%", _label with { Color = Quiet, Align = TextAlign.Right }, width - 10);
        var bar = new HudRect(x + 10, y + 39, width - 20, 4);
        _hud.Meter(bar, game.Percent / 100f, Track, enough ? Amber : Ink);
        _hud.Fill(new(bar.X + bar.Width * ProjectGame.Goal / 100, bar.Y - 2, 1.5f, bar.Height + 4), Amber);
    }

    private void Gun(ProjectGame game)
    {
        var (iron, powder, loaded) = game.Magazine;
        float middle = _hud.Width / 2, right = _hud.Width - 18, y = _hud.Height - 46;
        Rack(right - 218, y, "Iron", iron, 3, loaded == Ammo.Iron, new(.72f, .74f, .78f, 1));
        Rack(right - 106, y, "Powder", powder, 2, loaded == Ammo.Powder, new(1, .42f, .24f, 1));
        if (game.Aiming)
        {
            float power = game.Power;
            if (power > 0)
            {
                _hud.Panel(new(middle - 72, y + 9, 144, 9), new(Shade, Edge, .6f, 4.5f));
                _hud.Panel(new(middle - 70, y + 11, Math.Max(5, 140 * power), 5), new(Vector4.Lerp(Ink, Amber, power), Edge, .4f, 2.5f));
            }
        }
        if (game.Fired.Count == 0 && game.Aiming && game.Power == 0)
            Hint("Hold the left mouse button for power, then release to fire.", "R changes ammunition. A and D move the gun.");
        else if (game.Fired.Count == 0 && !game.Aiming)
            Hint("Bring down the viaduct.", "Leave the chapel standing.");
    }

    private void Hint(string first, string second)
    {
        float y = _hud.Height - 54;
        _hud.Panel(new(18, y, 344, 36), new(Shade, Edge, .6f, 5));
        _hud.Text(28, y + 4, first, _label);
        _hud.Text(28, y + 18, second, _label with { Color = Quiet });
    }

    private void Rack(float x, float y, string name, int left, int full, bool loaded, Vector4 color)
    {
        _hud.Panel(new(x, y, 106, 28), new(loaded ? Shade with { W = .78f } : Shade with { W = .4f }, loaded ? Amber : Edge, loaded ? 1.2f : .6f, 5));
        _hud.Text(x + 10, y + 7.5f, name, _label with { Color = loaded ? Ink : Quiet });
        for (int i = 0; i < full; i++)
            _hud.Panel(new(x + 96 - 13 * (full - i), y + 9, 10, 10), new(i < left ? color : Track, Edge, .6f, 5));
    }

    private void Result(ProjectGame game)
    {
        float shown = Math.Clamp((game.Since - 40) / 30f, 0, 1);
        if (shown <= 0) return;
        float middle = _hud.Width / 2, y = _hud.Height * .3f - 8 * (1 - shown);
        Vector4 Faded(Vector4 color) => color with { W = color.W * shown };
        var (heading, detail) = game.Outcome switch
        {
            Verdict.Won => ("The viaduct is down", $"{game.Percent}% in {game.Fired.Count} {(game.Fired.Count == 1 ? "shot" : "shots")}. You earned {game.Medal}."),
            Verdict.BellFell => ("The bell tower fell", "The chapel had to stay standing."),
            _ => ("Still standing", $"You are out of shots with {game.Percent}% down. You needed {ProjectGame.Goal}%.")
        };
        _hud.Panel(new(middle - 165, y, 330, 88), new(Faded(Shade with { W = .74f }), Faded(Edge), .6f, 8));
        Centered(middle, y + 9, heading, _heading with { Color = Faded(game.Outcome == Verdict.Won ? Amber : Ink) });
        Centered(middle, y + 45, detail, _label with { Size = 12, Color = Faded(Ink) });
        Centered(middle, y + 65, "Press Backspace to try again.", _label with { Color = Faded(Quiet) });
    }
}
