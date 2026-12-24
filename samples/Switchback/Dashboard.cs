using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Clock, speed and boost, and a word about time when it does not run as usual.</summary>
internal sealed class Dashboard
{
    private static readonly Typeface Face = new(new FontFamily(Assets.Load(typeof(Dashboard).Assembly).Font("race")));
    private static readonly Vector4 Ink = new(1, .96f, .87f, 1), Coral = new(1, .3f, .12f, 1), Teal = new(.25f, .85f, .85f, 1), Dark = new(.02f, .03f, .035f, .62f);

    private readonly Hud _hud = new(640, 360);

    private void Say(float x, float y, string text, float size, Vector4 color, TextAlign align = TextAlign.Left)
    {
        var layout = TextLayout.Create(text, new TextStyle(Face, size));
        float left = align switch { TextAlign.Center => x - layout.Width / 2, TextAlign.Right => x - layout.Width, _ => x };
        // A soft edge keeps it legible in front of the sky.
        _hud.Text(layout, left + size * .05f, y + size * .06f, new Vector4(0, 0, 0, .5f * color.W));
        _hud.Text(layout, left, y, color);
    }

    // A leaning bar, filled from the left.
    private void Slab(float x, float y, float width, float height, Vector4 color)
    {
        if (width <= 0) return;
        float lean = height * .3f;
        _hud.Polygon([new(x + lean, y), new(x + width + lean, y), new(x + width, y + height), new(x, y + height)], color);
    }

    private static string Time(int ticks) => $"{ticks / 3600}:{ticks / 60 % 60:00}.{ticks % 60 * 100 / 60:00}";

    public void Draw(Scene scene, ProjectGame game, float blend, float aspect, (float Seconds, float Along) gap)
    {
        _hud.Begin(aspect);
        var time = game.TimeControl;
        float middle = _hud.Width / 2, right = _hud.Width - 18, bottom = _hud.Height - 16;
        if (game.Photo != null)
        {
            // It steps aside, so that it is not in the picture.
            float fade = 1 - Easing.Smooth((game.PhotoTicks - 200) / 60f);
            if (fade > 0) Say(middle, bottom - 14, "MOVE AND LOOK AROUND   ·   SPACE / C  UP AND DOWN   ·   Q / E  TILT   ·   MOUSE 2 / Z  ZOOM   ·   F  BACK", 9, Ink with { W = fade }, TextAlign.Center);
            _hud.AppendTo(scene);
            return;
        }
        if (time.Mode == TimeMode.Replay)
        {
            _hud.Fill(new(0, 0, _hud.Width, 30), new(0, 0, 0, 1));
            _hud.Fill(new(0, _hud.Height - 30, _hud.Width, 30), new(0, 0, 0, 1));
            Say(18, 7, "REPLAY", 13, Coral);
            Say(right, 9, "V  BACK TO THE RACE", 9, Ink with { W = .7f }, TextAlign.Right);
            float share = (game.Tick - time.ReplayStart) / (float)Math.Max(1, time.ReplayEnd - time.ReplayStart);
            _hud.Fill(new(18, _hud.Height - 16, _hud.Width - 36, 2), Ink with { W = .25f });
            _hud.Fill(new(18, _hud.Height - 16, (_hud.Width - 36) * Math.Clamp(share, 0, 1), 2), Coral);
            _hud.AppendTo(scene);
            return;
        }

        // The clock, the gap to the ghost and how far both have come.
        Slab(middle - 62, 9, 120, 27, Dark);
        Say(middle, 8, Time(game.Clock), 22, Ink, TextAlign.Center);
        if (game.Clock > 60) Say(middle, 38, $"{(gap.Seconds < 0 ? "-" : "+")}{MathF.Abs(gap.Seconds):0.00}", 12, gap.Seconds <= 0 ? Teal : Coral, TextAlign.Center);
        float Way(float along) => 18 + (_hud.Width - 36) * Math.Clamp((along - Track.Start) / (Track.Finish - Track.Start), 0, 1);
        _hud.Fill(new(18, 5, _hud.Width - 36, 1.5f), Ink with { W = .3f });
        _hud.Fill(new(18, 5, Way(game.Along) - 18, 1.5f), Coral);
        _hud.Ring(new(Way(gap.Along), 5.75f), 2.4f, 1.4f, Teal);
        _hud.Fill(new(Way(game.Along) - 2, 3.2f, 4, 5), Ink);

        // Speed and boost.
        Slab(right - 116, bottom - 44, 108, 44, Dark);
        Say(right - 36, bottom - 45, $"{MathF.Abs(game.Vehicle.Speed) * 3.6f:0}", 31, Ink, TextAlign.Right);
        Say(right - 33, bottom - 24, "KM/H", 8.5f, Ink with { W = .7f });
        Slab(right - 108, bottom - 8, 92, 4, Ink with { W = .2f });
        Slab(right - 108, bottom - 8, 92 * game.Tank, 4, game.Boosting ? new(1, .75f, .3f, 1) : Coral);

        // How far the player can go back.
        float back = time.Available / (game.Rewinding.Seconds * 60);
        bool rewinding = time.Mode == TimeMode.Rewind;
        Slab(18, bottom - 8, 92, 4, Ink with { W = .2f });
        Slab(18, bottom - 8, 92 * Math.Min(1, back), 4, Teal);
        Say(18, bottom - 24, "C  REWIND", 9, rewinding ? Teal : Ink with { W = .7f });
        Say(18, bottom - 36, "V  REPLAY    F  PHOTO", 7.5f, Ink with { W = .5f });

        if (rewinding)
        {
            for (int i = 0; i < 2; i++) _hud.Polygon([new(middle - 17 + i * 18, 84), new(middle + i * 18, 73), new(middle + i * 18, 95)], Teal);
            Say(middle, 98, time.Available > 0 ? $"{time.Available / 60f:0.0} S LEFT" : "NO FURTHER", 10, Ink, TextAlign.Center);
        }
        else if (game.Tick < ProjectGame.Countdown + 40)
        {
            float left = (ProjectGame.Countdown - game.Tick) / 30f, beat = left - MathF.Floor(left);
            string word = left <= 0 ? "GO" : $"{(int)MathF.Ceiling(left)}";
            Say(middle, 96 - 6 * beat, word, 46 + 10 * beat, left <= 0 ? Teal : Coral, TextAlign.Center);
        }
        else if (game.Lost)
        {
            Say(middle, 92, "HOLD C TO GO BACK", 24, Ink, TextAlign.Center);
            Say(middle, 122, "OR BACKSPACE FOR A NEW RACE", 9, Ink with { W = .7f }, TextAlign.Center);
        }
        else if (game.Home)
        {
            Say(middle, 84, Time(game.Clock), 40, Ink, TextAlign.Center);
            Say(middle, 128, gap.Seconds <= 0 ? $"{-gap.Seconds:0.00} S AHEAD OF THE GHOST" : $"{gap.Seconds:0.00} S BEHIND THE GHOST", 13, gap.Seconds <= 0 ? Teal : Coral, TextAlign.Center);
            string rewinds = time.Rewinds switch { 0 => "", 1 => "ONE REWIND   ·   ", _ => $"{time.Rewinds} REWINDS   ·   " };
            if (game.IsComplete) Say(middle, 148, rewinds + "V  WATCH IT AGAIN   ·   BACKSPACE  NEW RACE", 9, Ink with { W = .8f }, TextAlign.Center);
        }
        else if (game.Flying && game.Rolling) Say(middle, 70, "BARREL ROLL", 16, Teal, TextAlign.Center);
        _hud.AppendTo(scene);
    }
}
