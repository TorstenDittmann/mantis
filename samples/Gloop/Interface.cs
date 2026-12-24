using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>The pearls, a hint where a new move is needed, and the result.</summary>
internal sealed class Interface
{
    private static readonly Vector4 Ink = new(1, .97f, .91f, 1), Quiet = new(1, .97f, .91f, .7f), Gold = new(1, .82f, .42f, 1), Shade = new(.03f, .06f, .07f, .62f), Edge = new(1, .97f, .9f, .14f);
    private readonly Hud _hud = new(640, 360);
    private readonly TextStyle _title, _label, _heading;

    // Where on the way each hint shows, as places.
    private static readonly (int From, int To, string Text)[] Hints =
    [
        (0, 36, "Move with A and D or the arrow keys."), (36, 76, "Hold Space to go soft. In a pipe only soft jelly moves."),
        (76, 122, "Hold Space on the ground, then let go to leap."), (122, 212, "Stay soft and steer up. Let go to hold on to the pipe."),
        (212, 262, "Being squashed does not hurt.")
    ];

    public Interface()
    {
        var face = new Typeface(new FontFamily(Assets.Load(typeof(ProjectGame).Assembly).Font("hud")));
        _title = new(face, 16) { Color = Ink, Weight = 600 };
        _label = new(face, 11) { Color = Ink, Weight = 500 };
        _heading = new(face, 28) { Color = Ink, Weight = 600 };
    }

    private void Centered(float middle, float y, string text, TextStyle style, float width = 500) =>
        _hud.Text(middle - width / 2, y, text, style with { Align = TextAlign.Center }, width);

    public static string Time(int ticks) => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{ticks / 3600}:{ticks % 3600 / 60:00}.{ticks % 60 / 6}");

    public void Draw(Scene scene, ProjectGame game, float aspect)
    {
        _hud.Begin(aspect);
        if (game.Now == Phase.Served) Result(game);
        else
        {
            _hud.Panel(new(18, 16, 112, 42), new(Shade, Edge, .6f, 6));
            _hud.Text(28, 20, $"{game.Count} of {ProjectGame.Pearls.Length}", _title);
            _hud.Text(28, 39, "sugar pearls", _label with { Size = 10, Color = Quiet });
            int place = game.Jelly.Place;
            foreach (var (from, to, text) in Hints)
            {
                if (place < from || place >= to) continue;
                float width = Math.Min(_hud.Width - 20, 14 + text.Length * 5.9f);
                _hud.Panel(new((_hud.Width - width) / 2, _hud.Height - 46, width, 25), new(Shade, Edge, .6f, 6));
                Centered(_hud.Width / 2, _hud.Height - 41, text, _label, _hud.Width);
            }
        }
        _hud.AppendTo(scene);
    }

    private void Result(ProjectGame game)
    {
        float shown = Math.Clamp((game.Since - 70) / 24f, 0, 1);
        if (shown <= 0) return;
        Vector4 Faded(Vector4 color) => color with { W = color.W * shown };
        float middle = _hud.Width / 2, y = 24 + 8 * (1 - shown);
        _hud.Panel(new(middle - 130, y, 260, 104), new(Faded(Shade with { W = .76f }), Faded(Edge), .6f, 8));
        Centered(middle, y + 8, "Dessert is served", _heading with { Size = 24, Color = Faded(Ink) }, 260);
        Centered(middle, y + 43, $"{game.Count} of {ProjectGame.Pearls.Length} pearls in {Time(game.Ticks)}", _label with { Size = 12.5f, Color = Faded(Ink) }, 260);
        Centered(middle, y + 60, game.Record ? "Your fastest way out so far" : $"Your fastest is {Time(game.Best)}", _label with { Size = 12.5f, Color = Faded(game.Record ? Gold : Ink) }, 260);
        Centered(middle, y + 82, "Press Space to go again", _label with { Color = Faded(Quiet) }, 260);
    }
}
