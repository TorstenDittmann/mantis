using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>The words and numbers on the screen.</summary>
internal sealed class Interface
{
    private static readonly Vector4 Ink = new(.93f, .97f, 1, 1), Quiet = new(.86f, .93f, 1, .66f), Gold = new(1, .72f, .32f, 1), Shade = new(.012f, .02f, .035f, .52f), Edge = new(.7f, .85f, 1, .14f);
    private readonly Hud _hud = new(384, 360);
    private readonly TextStyle _title, _label, _big;

    public Interface()
    {
        var face = new Typeface(new FontFamily(Assets.Load(typeof(ProjectGame).Assembly).Font("hud")));
        _title = new(face, 13) { Color = Ink, Weight = 600 };
        _label = new(face, 9.5f) { Color = Ink, Weight = 500 };
        _big = new(face, 46) { Color = Ink, Weight = 600 };
    }

    private static Vector4 Fade(Vector4 color, float shown) => color with { W = color.W * shown };
    private void Centered(float middle, float y, string text, TextStyle style, float width = 520) => _hud.Text(middle - width / 2, y, text, style with { Align = TextAlign.Center }, width);
    internal static string Clock(int ticks) => $"{ticks / 3600}:{ticks / 60 % 60:00}";

    public void Draw(Scene scene, ProjectGame game, float aspect, float blend)
    {
        _hud.Begin(aspect);
        float middle = _hud.Width / 2, t = game.Since + blend;
        switch (game.Now)
        {
            case Phase.Ride:
                float shown = Math.Clamp((t - 90) / 60, 0, 1) * Math.Clamp((430 - t) / 60, 0, 1);
                if (shown > 0)
                {
                    float y = _hud.Height * .5f - 52;
                    Centered(middle, y + 2, "Deepglow", _big with { Color = Fade(Shade, shown) });
                    Centered(middle, y, "Deepglow", _big with { Color = Fade(Ink, shown) });
                    const string mission = "Bring three hearts of the mountain up to the light.";
                    Centered(middle, y + 57, mission, _title with { Color = Fade(Shade, shown) });
                    Centered(middle, y + 56, mission, _title with { Color = Fade(Ink, shown) });
                }
                break;
            case Phase.Play:
                Bag(game);
                Aim(game, middle);
                Hints(game, middle);
                break;
            case Phase.Over: Result(game, middle, t); break;
        }
        _hud.AppendTo(scene);
    }

    // On a tall screen the hands meet right where the inventory normally sits.
    private bool BagAbove => _hud.Height > _hud.Width;

    private void Bag(ProjectGame game)
    {
        float y = BagAbove ? 14 : _hud.Height - 34, x = 16;
        void Item(float width, string text, Vector4 color)
        {
            _hud.Text(x + 21, y + 3.5f, text, _title with { Size = 10.5f, Color = color });
            x += width + 5;
        }
        float fresh = Math.Clamp(1 - (game.Tick - game.StreakAt) / 40f, 0, 1);
        // Match the silhouettes of the things in the mine, even without colour.
        _hud.Panel(new(x, y, 252, 20), new(Shade, Edge, .5f, 4));
        _hud.Polygon([new(x + 6, y + 11), new(x + 13, y + 3), new(x + 16, y + 10), new(x + 9, y + 17)], new(.31f, .76f, 1, 1));
        _hud.Line(new(x + 13, y + 5), new(x + 10, y + 12), 1, Ink);
        Item(81, $"{game.Light} light", Vector4.Lerp(Ink, new(.5f, .85f, 1, 1), fresh));
        _hud.Polygon([new(x + 5, y + 13), new(x + 8, y + 6), new(x + 14, y + 5), new(x + 17, y + 11), new(x + 15, y + 15), new(x + 8, y + 15)], new(.66f, .61f, .55f, 1));
        _hud.Polygon([new(x + 6, y + 12), new(x + 8, y + 6), new(x + 14, y + 5)], new(.93f, .87f, .77f, 1));
        Item(70, $"{(int)game.RockHeld} rock", game.RockHeld >= ProjectGame.MostRock ? Gold : Ink);
        _hud.Line(new(x + 13, y + 7), new(x + 16, y + 4), 1.2f, Gold);
        _hud.Line(new(x + 8, y + 15), new(x + 13, y + 6), 6, new(.91f, .24f, .15f, 1));
        _hud.Line(new(x + 8, y + 9), new(x + 13, y + 12), 2, Ink);
        Item(85, $"{game.Dynamite} dynamite", game.Dynamite == 0 ? Quiet : Ink);
        // One light for each heart.
        float right = _hud.Width - 16;
        _hud.Panel(new(right - 62, y, 62, 20), new(Shade, Edge, .5f, 4));
        for (int i = 0; i < 3; i++)
        {
            var state = game.Hearts[i].State;
            _hud.Panel(new(right - 53 + i * 17, y + 5, 10, 10), new(state == HeartState.Placed ? Gold : state == HeartState.Carried ? new(1, .5f, .15f, .75f) : default, Fade(Gold, .8f), .9f, 5));
        }
    }

    private void Aim(ProjectGame game, float middle)
    {
        float y = _hud.Height / 2;
        bool close = game.Aimed != MantisProject.Aim.Nothing;
        float size = close ? 5 : 2.4f;
        _hud.Panel(new(middle - size / 2, y - size / 2, size, size), new(close ? default : Quiet, close ? game.Aimed == MantisProject.Aim.Hard ? new(1, .45f, .35f, .9f) : Ink : default, .9f, size / 2));
        string? text = game.Aimed switch
        {
            MantisProject.Aim.Heart => "E  Take the heart", MantisProject.Aim.Lever => "E  Ride up", MantisProject.Aim.Box => game.Dynamite < ProjectGame.MostSticks ? "E  Take dynamite" : "You carry all you can",
            MantisProject.Aim.Hard => "Too hard for the pick", _ => null
        };
        if (text != null) Centered(middle, y + 14, text, _label);
    }

    private void Hints(ProjectGame game, float middle)
    {
        int age = game.PlayTicks;
        string? text = null;
        float shown = 1;
        void Say(int from, int to, string words, bool while1)
        {
            if (text != null || !while1 || age < from || age > to) return;
            text = words;
            shown = Math.Clamp((age - from) / 25f, 0, 1) * Math.Clamp((to - age) / 25f, 0, 1);
        }
        int placed = game.Placed, carried = game.Carried;
        if (placed == 3) { text = "All three burn. Pull the lever beside the lamp."; }
        else if (carried > 0 && placed + carried == 3) text = "Carry them back to the lift.";
        Say(40, 420, "Hold left click to dig.", game.Dug < 6);
        Say(420, 900, "Hold right click to build steps with rock.", game.FillAt < 0);
        Say(900, 1300, "Press Q to blast through hard rock.", game.ThrowAt < 0);
        Say(1300, 1700, "Warm veins in the rock lead to the hearts.", placed + carried == 0);
        if (text == null || shown <= 0) return;
        float width = 7 * text.Length * .72f + 34;
        float y = BagAbove ? 43 : 22;
        _hud.Panel(new(middle - width / 2, y, width, 22), new(Fade(Shade, shown), Fade(Edge, shown), .5f, 4));
        Centered(middle, y + 5, text, _label with { Color = Fade(Ink, shown) });
    }

    private void Result(ProjectGame game, float middle, float t)
    {
        float shown = Math.Clamp((t - ProjectGame.LeaveTicks + 30) / 40, 0, 1), y = _hud.Height * .27f + 8 * (1 - shown);
        if (shown <= 0) return;
        _hud.Panel(new(middle - 150, y, 300, 142), new(Fade(Shade with { W = .8f }, shown), Fade(Edge, shown), .5f, 8));
        Centered(middle, y + 12, "Back in the light", _title with { Size = 24, Color = Fade(Ink, shown) });
        Centered(middle, y + 50, $"{Clock(game.PlayTicks)} under the ground", _title with { Color = Fade(game.Record ? Gold : Ink, shown) });
        Centered(middle, y + 71, $"{game.Light} light gathered, {game.Dug:0} cubic meters of rock moved", _label with { Color = Fade(Ink, shown) });
        Centered(middle, y + 88, game.Record ? "Your fastest climb so far" : $"Your fastest climb took {Clock(game.Best)}", _label with { Color = Fade(Quiet, shown) });
        Centered(middle, y + 116, "Press the left button to go down again", _label with { Color = Fade(Quiet, shown) });
    }
}
