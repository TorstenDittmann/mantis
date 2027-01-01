using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>What each player reads in their own view, and the map that all of them share.</summary>
internal sealed class Dashboard(Font font)
{
    private static readonly Vector4 Ink = new(1, .97f, .88f, 1), Shade = new(.03f, .05f, .02f, .62f), Pea = new(.55f, .9f, .2f, 1);
    private static readonly string[] Places = ["1ST", "2ND", "3RD", "4TH"];

    private readonly Typeface _face = new(new FontFamily(font));
    private readonly Hud[] _huds = [.. Enumerable.Range(0, ProjectGame.Field).Select(_ => new Hud(360, 202))];
    private readonly Hud _alone = new(520, 292);
    private readonly Hud _shared = new(720, 405);
    // The whole lap, seen from above, from 0 to 1 along its longer side.
    private static readonly Vector2[] Course = Outline();

    private static Vector2 Flat(Vector3 p) => new(.5f - (p.X + 5) / 250, .5f - (p.Z + 12) / 250);
    private static Vector2[] Outline() => [.. Track.Slices.Where((_, i) => i % 10 == 0).Select(s => Flat(s.Position))];

    private void Say(Hud hud, float x, float y, string text, float size, Vector4 color, TextAlign align = TextAlign.Left)
    {
        var layout = TextLayout.Create(text, new TextStyle(_face, size));
        float left = align switch { TextAlign.Center => x - layout.Width / 2, TextAlign.Right => x - layout.Width, _ => x };
        // A dark edge keeps it legible in front of leaves and sky.
        float edge = MathF.Max(.7f, size * .045f);
        var dark = new Vector4(.03f, .05f, .02f, .8f * color.W);
        foreach (var (dx, dy) in (ReadOnlySpan<(float, float)>)[(-1, 0), (1, 0), (0, -1), (0, 1), (.7f, 1.6f), (-.7f, 1.6f)]) hud.Text(layout, left + dx * edge, y + dy * edge, dark);
        hud.Text(layout, left, y, color);
    }

    private static void Circle(Hud hud, Vector2 center, float radius, Vector4 color) => hud.Ring(center, radius / 2, radius, color);

    private static string Time(int ticks) => $"{ticks / 3600}:{ticks / 60 % 60:00}.{ticks % 60 * 100 / 60:00}";

    /// <summary>One view. With three or four, everything keeps to the outer side, because the map lies where they meet.</summary>
    public void Player(Scene scene, ProjectGame game, int player, int place, int players, float aspect)
    {
        var hud = players == 1 ? _alone : _huds[player];
        ref readonly var kart = ref game.Karts[player];
        var color = Racers.Ink[player];
        hud.Begin(aspect);
        float middle = hud.Width / 2, bottom = hud.Height - 10;
        bool played = game.Seats[player] != SeatState.Empty, right = players > 2 && place % 2 == 1;
        // From the outer side toward the middle.
        float X(float x) => right ? hud.Width - x : x;
        var align = right ? TextAlign.Right : TextAlign.Left;

        if (played) Say(hud, X(12), 8, Racers.Names[player], 12, color, align);
        if (kart.Home == 0 && game.Tick >= ProjectGame.Countdown)
        {
            Say(hud, X(12), bottom - 35, Places[kart.Rank], 36, color, align);
            Say(hud, X(12), 21, $"LAP {game.LapOf(player)}/{ProjectGame.Laps}", 16, Ink, align);

            // Peas, and how far a slide is charged.
            for (int i = 0; i < ProjectGame.Handful; i++)
            {
                var at = new Vector2(X(85 + i * 15), bottom - 18);
                Circle(hud, at, 7, Shade);
                if (i < kart.Peas) Circle(hud, at, 5.5f, Pea);
            }
            float left = right ? X(122) : 78;
            hud.Panel(new(left, bottom - 7, 44, 7), new(Shade, default, 0, 3.5f));
            float full = kart.Slide != 0 ? kart.Charge : kart.Push / (float)ProjectGame.PushTicks;
            if (full > .06f) hud.Panel(new(left + 1, bottom - 6, 42 * Math.Min(1, full), 5), new(kart.Slide == 0 || kart.Charge > .4f ? new(1, .4f, .7f, 1) : Ink, default, 0, 2.5f));
        }

        if (game.Tick < ProjectGame.Countdown + 45)
        {
            float left = (ProjectGame.Countdown - game.Tick) / 60f, beat = left - MathF.Floor(left);
            if (left <= 0) Say(hud, middle, 43, "GO!", 44, Pea, TextAlign.Center);
            else
            {
                // Keep the controls clear of the rear wheels and the shared map.
                Say(hud, X(12), 24, "HOLD JUMP TO SLIDE", 9, Ink, align);
                Say(hud, X(12), 35, "FIRE TO ROLL A PEA", 9, Pea, align);
            }
            if (left is > 0 and <= 3) Say(hud, middle, 45 - 7 * beat, $"{(int)MathF.Ceiling(left)}", 38 + 10 * beat, Ink, TextAlign.Center);
        }
        else if (kart.Home > 0)
        {
            Say(hud, middle, 48, $"{Places[kart.Rank]}!", 54, color, TextAlign.Center);
            Say(hud, middle, 106, Time(kart.Home - ProjectGame.Countdown), 22, Ink, TextAlign.Center);
        }
        else if (game.Seats[player] == SeatState.Away)
        {
            Say(hud, middle, 66, "CONTROLLER UNPLUGGED", 18, Ink, TextAlign.Center);
            Say(hud, middle, 88, "Press a button to drive on", 12, Ink, TextAlign.Center);
        }
        else if (game.Racing && Track.Dot(kart.Look, Track.At(kart.Way).Ahead) < -.35f) Say(hud, middle, 64, "WRONG WAY", 26, new(1, .35f, .2f, 1), TextAlign.Center);
        else if (game.LapOf(player) == ProjectGame.Laps && kart.Way - (ProjectGame.Laps - 1) * Track.Lap < 34) Say(hud, middle, 60, "LAST LAP", 28, Ink, TextAlign.Center);

        if (kart.Leaving > 6)
        {
            Say(hud, middle, 116, "LEAVING", 12, Ink, TextAlign.Center);
            hud.Panel(new(middle - 40, 132, 80, 6), new(Shade, default, 0, 3));
            hud.Panel(new(middle - 39, 133, 78f * kart.Leaving / ProjectGame.LeaveTicks, 4), new(Ink, default, 0, 2));
        }
        hud.AppendTo(scene);
    }

    /// <summary>Over all views: lines between them, the map, and an invitation as long as a seat is free.</summary>
    public void Shared(Scene frame, ProjectGame game, int players, float aspect, float blend)
    {
        var hud = _shared;
        // The last frame's interface goes.
        frame.Batches.Clear();
        hud.Begin(aspect);
        float w = hud.Width, h = hud.Height;
        var line = new Vector4(.02f, .035f, .012f, 1);
        if (players > 1) hud.Fill(new(0, h / 2 - 1.5f, w, 3), line);
        if (players > 2) hud.Fill(new(w / 2 - 1.5f, 0, 3, h), line);

        if (players == 3)
        {
            // The free quarter has room for a large map and the order.
            Map(hud, game, new(w / 2 + 10, h / 2 + 12), MathF.Min(h / 2 - 22, w / 2 - 152), blend, 4.5f);
            for (int i = 0; i < ProjectGame.Field; i++)
            {
                int rank = game.Karts[i].Rank;
                float y = h / 2 + 26 + rank * 21;
                Say(hud, w - 128, y, $"{rank + 1}", 15, Ink);
                Say(hud, w - 110, y, Racers.Names[i], 15, Racers.Ink[i]);
            }
            if (!game.Over) Join(hud, w - 128, h - 58, TextAlign.Left);
        }
        else
        {
            float size = players == 4 ? 84 : 96;
            var at = players switch { 4 => new Vector2(w / 2 - size / 2, h / 2 - size / 2), 2 => new(w - size - 14, h / 2 - size / 2), _ => new(w - size - 14, 14) };
            hud.Panel(new(at.X - 6, at.Y - 6, size + 12, size + 12), new(new(.03f, .05f, .02f, .78f), new(1, .97f, .88f, .55f), 1.2f, 16));
            Map(hud, game, at, size, blend, 2.6f);
            if (players < 4 && !game.Over && (game.Tick < 600 || game.Tick % 900 < 240))
                Join(hud, w - 14, players == 1 ? 124 : h / 2 - size / 2 - 28, TextAlign.Right);
        }
        hud.AppendTo(frame);
    }

    private void Join(Hud hud, float x, float y, TextAlign align)
    {
        Say(hud, x, y, align == TextAlign.Left ? "A FRIEND CAN" : "FRIENDS PRESS JUMP TO JOIN", 13, Pea, align);
        if (align == TextAlign.Left) Say(hud, x, y + 16, "JOIN WITH JUMP", 13, Pea, align);
    }

    private static void Map(Hud hud, ProjectGame game, Vector2 corner, float size, float blend, float width)
    {
        Span<Vector2> course = stackalloc Vector2[Course.Length];
        for (int i = 0; i < course.Length; i++) course[i] = corner + Course[i] * size;
        hud.Polyline(course, width + 1.6f, new(.02f, .03f, .01f, 1), closed: true);
        hud.Polyline(course, width, new(.72f, .58f, .38f, 1), closed: true);
        for (int rank = ProjectGame.Field - 1; rank >= 0; rank--)
            for (int i = 0; i < ProjectGame.Field; i++)
                if (game.Karts[i].Rank == rank)
                {
                    var at = corner + Flat(game.Pose(i * 5, blend).Position) * size;
                    bool played = game.Seats[i] != SeatState.Empty;
                    Circle(hud, at, width * (played ? 1.45f : 1.1f), new(.02f, .03f, .01f, 1));
                    Circle(hud, at, width * (played ? 1.1f : .75f), Racers.Ink[i]);
                }
    }
}
