using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>What lies over the picture: the goal and how far it is, the next step, the radio, and what the captain can do here.</summary>
internal sealed class Overlay
{
    private static readonly Vector4 White = new(.95f, .97f, .98f, 1), Soft = new(.70f, .78f, .82f, 1), Amber = new(1, .72f, .32f, 1), Red = new(1, .27f, .18f, 1), Green = new(.38f, .92f, .60f, 1);
    private const string Mate = "FIRST MATE", Haven = "NORTH HAVEN", Guard = "COAST GUARD";
    /// <summary>The places on the way, and where each one begins along the ship.</summary>
    private static readonly (string Name, float From)[] Places = [("THE BRIDGE", -68), ("THE LONG WALK", -58), ("FALLEN STACKS", -26), ("BURNING OIL", 0), ("THE FLOODED HOLD", 27), ("OPEN HATCHES", 45), ("THE BOW", 77)];
    private readonly Hud _hud = new(1280, 720);
    private readonly Typeface _title = new(new FontFamily(Models.Assets.Font("title"))), _text = new(new FontFamily(Models.Assets.Font("text")));
    private readonly Dictionary<(string, float, bool, float), TextLayout> _layouts = [];

    private static (string Who, string Text) Words(Line line) => line switch
    {
        Line.Island => (Haven, "Petrel, no ship gets into our harbour tonight. We have two hundred patients here, and no medicine left."),
        Line.Take => (Guard, "Petrel, we can send a helicopter. It can only pick the medicine up at your bow. Take the orange case and bring it there, Captain."),
        Line.Deck => (Mate, "The autopilot has the wheel. Go out by the green sign, down to the deck and forward. Don't drop that case!"),
        Line.FirstWave => (Mate, "Big one from starboard! Get to the rail and hold on!"),
        Line.Stairs => (Mate, "The stacks came down ahead of you. Take the stairs and go through the open container."),
        Line.Mayday => ("TANKER ARCTURUS", "Mayday, mayday. This is Arcturus. We are on fire. Stay clear of us. Stay clear!"),
        Line.Slide => (Mate, "Two containers broke loose. They slide with every roll. Let them go past, and then run!"),
        Line.Blast => (Mate, "The tanker blew up! There's burning oil on the walk. Take the extinguisher from the red box."),
        Line.Below => (Mate, "The deck is blocked ahead of you. Go down into the hold and come up again behind it."),
        Line.Strike => (Mate, "Lightning in the mast! No light, no pumps, and there is water in the hold. Find the watertight door."),
        Line.Surge => (Mate, "The water runs back when she lifts her bow. Hold on to a column!"),
        Line.Door => (Mate, "It's open! The stairs up are on your right."),
        Line.Open => (Mate, "Nothing stops the waves on those hatches. Run from post to post and hold on when one comes."),
        Line.Spout => (Mate, "Waterspout to port! Very close! Keep going, Captain!"),
        Line.Last => (Mate, "Something huge on the radar. That's one single wave! Hold on to the mast!"),
        Line.Rescue => ("RESCUE 4", "Petrel, this is Rescue 4. We see your bow. We have two minutes of fuel for this. Come to the painted circle."),
        Line.Basket => ("RESCUE 4", "The basket is down. Clip the case on."),
        Line.Clipped => ("RESCUE 4", "We have it. Best thing I have picked up all year. Thank you, Petrel."),
        Line.Thanks => (Haven, "Petrel, it is here. The whole hospital is up. They want to know your name, Captain."),
        _ => ("", "")
    };

    // Text with a soft dark edge, so that it reads over foam and sky. Anchor 0 is left, .5 the middle and 1 right.
    private Vector2 Say(float x, float y, string text, float size, Vector4 color, float anchor = 0, bool bold = false, float wide = float.PositiveInfinity)
    {
        if (color.W <= .003f || text.Length == 0) return default;
        if (_layouts.Count > 400) _layouts.Clear();
        if (!_layouts.TryGetValue((text, size, bold, wide), out var layout))
            _layouts[(text, size, bold, wide)] = layout = TextLayout.Create(text, new TextStyle(bold ? _title : _text, size) { LetterSpacing = bold ? size * .08f : size * .012f, LineHeight = 1.16f }, wide);
        x -= layout.Width * anchor;
        float d = Max(1, size * .04f);
        _hud.Text(layout, x + d * .6f, y + d, new Vector4(0, .01f, .02f, .8f * color.W));
        _hud.Text(layout, x, y, color);
        return new(layout.Width, layout.Height);
    }

    private static float In(float t, float from, float to, float fade = .4f) => Math.Clamp((t - from) / fade, 0, 1) * Math.Clamp((to - t) / fade, 0, 1);

    public void Draw(Scene scene, ProjectGame game, float aspect, float blend)
    {
        _hud.Begin(aspect);
        float w = _hud.Width, h = _hud.Height;
        ref readonly var now = ref game.Now;
        bool intro = now.IntroLeft > 0, home = now.Stage == Stage.Home, lost = now.Stage == Stage.Lost;
        float clock = now.Clock + blend - 1;
        float dark = 0;
        if (now.Cut > 0) dark = Math.Clamp(Min((60 - now.Cut) / 24f, now.Cut / 24f), 0, 1);
        if (now.Cut > 24 && now.Cut < 34) dark = 1;
        if (intro) dark = Max(dark, Max(1 - clock / 45, 1 - now.IntroLeft / 12f));
        else if (now.Clock < Crossing.Intro + 40 && now.Stage == Stage.Bridge) dark = Max(dark, 1 - (now.Clock - Crossing.Intro) / 20f);
        // Black between the ship and the island.
        if (home) dark = Max(dark, Math.Clamp(1.3f - Abs(clock - now.HomeAt - Rescue.Island) / 24, 0, 1));
        if (lost) dark = Math.Clamp((clock - now.StageAt - 40) / 70, 0, .93f);
        if (dark > 0) _hud.Fill(new(0, 0, w, h), new(0, 0, 0, Math.Clamp(dark, 0, 1)));

        bool film = View.Film(now);
        if (film)
        {
            // The frame of a film.
            float bar = Max(0, h - w / 2.39f) / 2;
            _hud.Fill(new(0, 0, w, bar), new(0, 0, 0, 1));
            _hud.Fill(new(0, h - bar, w, bar), new(0, 0, 0, 1));
        }
        if (intro) Titles(clock / 60, w, h);
        if (lost) Loss(now, clock, w, h);
        else if (home) Score(game, clock, w, h);
        else if (!intro && now.Cut == 0) Work(scene, game, clock, w, h);
        if (!lost) Radio(now, clock, w, film ? h + 40 : h, !film);
        if (game.Piloted && !home) Say(w - 40, 34, "DEMO    X  PLAY", 17, Soft with { W = .8f }, 1, true);
        else if (intro) Say(w - 40, h - 52, "SPACE  SKIP", 17, Soft with { W = .7f * In(clock / 60, .8f, 99) }, 1, true);
        _hud.AppendTo(scene);
    }

    private void Titles(float t, float w, float h)
    {
        float a = In(t, .5f, 2.7f, .4f);
        Say(w / 2, h * .185f, "THE STORM", 96 + 2.5f * t, White with { W = a }, .5f, true);
        Say(w / 2, h * .185f + 118, "MV PETREL, TWO HOURS FROM NORTH HAVEN", 21, Soft with { W = a * In(t, .8f, 9) }, .5f, true);
    }

    private void Radio(in Crossing now, float clock, float w, float h, bool shade)
    {
        var (who, text) = Words(now.Said);
        float t = (clock - now.SaidAt) / 60, lasts = 1.8f + text.Length * .056f, a = In(t, .1f, lasts, .25f);
        if (a <= 0 || text.Length == 0) return;
        float y = h - 128;
        Say(w / 2, y, who, 16, Amber with { W = a }, .5f, true);
        // Two lines at most, both around the middle.
        float size = 25, wide = 780;
        var lines = Lines(text, size, wide);
        if (shade)
        {
            float across = lines.Max(l => TextLayout.Create(l, new TextStyle(_text, size) { LetterSpacing = size * .012f }).Width) + 44;
            _hud.Panel(new(w / 2 - across / 2, y - 7, across, 40 + 27 * lines.Length), new(new(0, .01f, .015f, .50f * a), Radius: 8));
        }
        foreach (string line in lines)
        {
            y += 27;
            Say(w / 2, y - 4, line, size, White with { W = a }, .5f);
        }
    }

    private readonly Dictionary<string, string[]> _lines = [];
    private string[] Lines(string text, float size, float wide)
    {
        if (_lines.TryGetValue(text, out var lines)) return lines;
        float Width(string s) => TextLayout.Create(s, new TextStyle(_text, size)).Width;
        if (Width(text) <= wide) return _lines[text] = [text];
        // Break near the middle.
        int best = -1;
        for (int i = 0; i < text.Length; i++) if (text[i] == ' ' && (best < 0 || Math.Abs(i - text.Length / 2) < Math.Abs(best - text.Length / 2))) best = i;
        return _lines[text] = [text[..best], text[(best + 1)..]];
    }

    private void Work(Scene scene, ProjectGame game, float clock, float w, float h)
    {
        ref readonly var now = ref game.Now;
        Goal(now, game.WaveIn < 4.6f, clock, w, h);
        Errand(scene, game, w, h);
        Prompt(game, clock, w, h);
        // The point that the captain looks at.
        _hud.Ring(new(w / 2, h / 2), 2.2f, 1.6f, White with { W = .5f });
    }

    /// <summary>What this is all about, always in the same corner: the goal, the way from the bridge to the bow, and what is left of the medicine.</summary>
    /// <param name="warned">A wave comes, and its warning needs the place on the screen.</param>
    private void Goal(in Crossing now, bool warned, float clock, float w, float h)
    {
        const float Left = 40, Top = 34, Wide = 330;
        float since = (clock - Crossing.Intro) / 60;
        _hud.Panel(new(Left - 14, Top - 10, Wide + 28, now.Carrying ? 104 : 74), new(new(0, .01f, .015f, .48f), Radius: 8));
        Say(Left, Top - 2, now.Stage == Stage.Bow && now.CalmAt > 0 ? "GIVE THE MEDICINE TO THE HELICOPTER" : "BRING THE MEDICINE TO THE BOW", 17, White, 0, true);
        // The way, with every place on it.
        float X(float x) => Left + Math.Clamp((x + 68) / (95f + 68), 0, 1) * Wide;
        float line = Top + 34, at = X(now.Walker.Feet.X);
        int here = Math.Min((int)now.Stage, Places.Length - 1);
        _hud.Fill(new(Left, line - 1.5f, Wide, 3), new(.6f, .7f, .75f, .30f));
        _hud.Fill(new(Left, line - 1.5f, at - Left, 3), Amber);
        for (int i = 0; i < Places.Length; i++) _hud.Fill(new(X(Places[i].From) - 1.5f, line - 5, 3, 10), i <= here ? Amber : new Vector4(.6f, .7f, .75f, .5f));
        _hud.Polygon([new(at - 6, line - 8), new(at + 8, line), new(at - 6, line + 8)], White);
        _hud.Ring(new(Left + Wide, line), 6, 2, Green);
        Say(Left, Top + 45, Places[here].Name, 14, Soft, 0, true);
        Say(Left + Wide, Top + 45, "HELICOPTER", 14, Green, 1, true);
        if (now.Carrying)
        {
            // Every fall breaks some of it.
            float hurt = now.DroppedAt > 0 ? Math.Clamp(1 - (clock - now.DroppedAt) / 200, 0, 1) : 0;
            var size = Say(Left, Top + 66, $"{now.Doses}", 24, Vector4.Lerp(now.Doses > 80 ? White : Amber, Red, hurt), 0, true);
            Say(Left + size.X + 8, Top + 73, $"OF {Crossing.Full} DOSES", 14, Soft, 0, true);
            _hud.Fill(new(Left + 180, Top + 77, 150, 7), new(0, 0, 0, .55f));
            _hud.Fill(new(Left + 180, Top + 77, 150f * now.Doses / Crossing.Full, 7), now.Doses > 80 ? Green : Red);
            if (hurt > 0) _hud.Fill(new(Left + 180 + 150f * now.Doses / Crossing.Full, Top + 77, 150f * now.Dropped / Crossing.Full * hurt, 7), Red);
            if (hurt > .3f) Say(w / 2, h * .42f, $"{now.Dropped} DOSES BROKEN", 40, Red with { W = Math.Clamp((hurt - .3f) * 4, 0, 1) }, .5f, true);
        }
        // Each place says its name when the captain gets there. The first one says what to do.
        float t = now.Stage == Stage.Bridge ? since - .6f : (clock - now.StageAt) / 60 - .4f, a = In(t, 0, now.Stage == Stage.Bridge ? 5.5f : 2.8f, .5f);
        if (a <= 0 || warned || now.Stage == Stage.Bow && now.CalmAt > 0) return;
        bool first = now.Stage == Stage.Bridge;
        Say(w / 2, h * .22f, first ? "YOUR JOB" : $"{here} OF {Places.Length - 1}", 17, Amber with { W = a }, .5f, true);
        Say(w / 2, h * .22f + 22, first ? "BRING THE MEDICINE TO THE BOW" : Places[here].Name, first ? 46 : 52, White with { W = a }, .5f, true);
    }

    /// <summary>Where to go next, marked in the picture. There is always just one mark.</summary>
    private void Errand(Scene scene, ProjectGame game, float w, float h)
    {
        ref readonly var now = ref game.Now;
        var (to, name) = Route.Next(game);
        if (name.Length == 0 || now.Walker.Holding || game.Within is not (ProjectGame.Reach.Nothing or ProjectGame.Reach.Fire)) return;
        var feet = now.Walker.Feet;
        if (now.CalmAt > 0 && Route.Far(feet, Route.Circle) < 2)
        {
            Say(w / 2, h * .22f, "THE BASKET IS COMING DOWN", 24, Green, .5f, true);
            return;
        }
        var at = Vector4.Transform(new Vector4(now.Ship.World(to), 1), scene.ViewProjection);
        float distance = Route.Far(feet, to), x, y;
        if (at.W > .3f)
        {
            x = Math.Clamp((at.X / at.W * .5f + .5f) * w, 90, w - 90);
            y = Math.Clamp((.5f - at.Y / at.W * .5f) * h, 170, h - 210);
        }
        // What lies behind the captain shows at the edge.
        else (x, y) = (at.X > 0 ? w - 90 : 90, h * .5f);
        if (y < 200 && x < 440) x = 440;
        _hud.Polygon([new(x, y - 9), new(x + 9, y), new(x, y + 9), new(x - 9, y)], new(0, 0, 0, .55f));
        _hud.Polygon([new(x, y - 7), new(x + 7, y), new(x, y + 7), new(x - 7, y)], Amber);
        Say(x, y - 34, name, 17, Amber, .5f, true);
        if (distance > 1.5f) Say(x, y + 11, $"{distance:0} M", 15, Soft, .5f, true);
    }

    private void Prompt(ProjectGame game, float clock, float w, float h)
    {
        ref readonly var now = ref game.Now;
        float y = h * .63f;
        void Key(string key, string text, Vector4 color, float at, float done = -1)
        {
            float wide = 22 + key.Length * 11;
            float all = wide + 12 + TextWidth(text, 21), x = w / 2 - all / 2;
            _hud.Panel(new(x - 16, at - 9, all + 32, done < 0 ? 48 : 66), new(new(0, .01f, .015f, .50f), Radius: 8));
            _hud.Panel(new(x, at, wide, 30), new(new(.02f, .03f, .035f, .72f), color, 1.5f, 5));
            Say(x + wide / 2, at + 3, key, 20, color, .5f, true);
            Say(x + wide + 12, at + 2, text, 21, White, 0, true);
            if (done < 0) return;
            _hud.Fill(new(w / 2 - 110, at + 42, 220, 5), new(0, 0, 0, .5f));
            _hud.Fill(new(w / 2 - 110, at + 42, 220 * Math.Clamp(done, 0, 1), 5), color);
        }
        if (game.WaveIn is < 4.6f and > -1.2f && now.Walker.Down <= 0)
        {
            // It comes. The bar gets shorter as the water gets near.
            bool near = Route.Grip(now.Walker) is not null, holding = now.Walker.Holding;
            float left = Math.Clamp(game.WaveIn / 4.6f, 0, 1);
            var color = holding ? Green : Red;
            string what = now.Walker.Area == Area.Hold ? "COLUMN" : now.Stage == Stage.Cold ? "RAIL" : now.Stage == Stage.Open && now.Walker.Feet.X < 69 ? "POST" : "MAST";
            float top = h * .27f;
            Say(w / 2, top, holding ? "HOLD ON" : now.Walker.Area == Area.Hold ? "WATER" : "WAVE", 46, color, .5f, true);
            _hud.Fill(new(w / 2 - 110 * left, top + 62, 220 * left, 5), color);
            if (near && !holding) Key("SPACE", $"HOLD THE {what}", Red, top + 78);
            else if (!holding) Say(w / 2, top + 76, what == "RAIL" ? "GET TO THE RAIL" : what == "MAST" ? "GET TO THE MAST" : $"GET TO A {what}", 24, Red, .5f, true);
            return;
        }
        switch (game.Within)
        {
            case ProjectGame.Reach.Case: Key("E", "TAKE THE MEDICINE", Amber, y); return;
            case ProjectGame.Reach.GoOut: Key("E", "GO OUT ON DECK", Amber, y); return;
            case ProjectGame.Reach.Bottle: Key("E", "TAKE THE EXTINGUISHER", Amber, y); return;
            case ProjectGame.Reach.GoBelow: Key("E", "GO BELOW", Amber, y); return;
            case ProjectGame.Reach.GoUp: Key("E", "GO OUT ON DECK", Amber, y); return;
            case ProjectGame.Reach.Basket: Key("E", "CLIP THE CASE ON", Green, y); return;
            case ProjectGame.Reach.Door: Key("E", "HOLD TO TURN THE WHEEL", Amber, y, now.Door); return;
            case ProjectGame.Reach.Fire: Key("E", "HOLD TO PUT OUT THE FIRE", Red, y, 1 - now.Fires[game.Burning].Heat); return;
        }
        // The controls, once, and what the containers do.
        float since = (clock - Crossing.Intro) / 60;
        if (game.Piloted) return;
        if (now.Stage == Stage.Bridge && since > .4f) Hints(w / 2, h * .66f, In(since, .4f, 999), ("W A S D", "WALK"), ("MOUSE", "LOOK"), ("E", "USE"));
        else if (now.Stage == Stage.Cold && now.Walker.Feet.X < -46) Hints(w / 2, h * .66f, 1, ("SHIFT", "RUN"), ("SPACE", "HOLD ON"));
        else if (now.Stage == Stage.Fallen && now.Walker.Feet is { X: > -17 and < -12.6f, Z: < -1.5f }) Say(w / 2, y, "LET THEM SLIDE PAST, THEN RUN TO THE GREEN LANE", 21, Amber, .5f, true);
    }

    /// <summary>A row of keys and what they do.</summary>
    private void Hints(float middle, float y, float a, params ReadOnlySpan<(string Key, string Text)> keys)
    {
        const float Size = 17, Gap = 34;
        float all = -Gap;
        foreach (var (key, text) in keys) all += TextWidth(key, Size) + 28 + TextWidth(text, Size) + Gap;
        float x = middle - all / 2;
        _hud.Panel(new(x - 22, y - 11, all + 44, 48), new(new(0, .01f, .015f, .50f * a), Radius: 8));
        foreach (var (key, text) in keys)
        {
            float wide = TextWidth(key, Size) + 18;
            _hud.Panel(new(x, y, wide, 26), new(new(.02f, .03f, .035f, .72f * a), Amber with { W = a }, 1.3f, 5));
            Say(x + 9, y + 2.5f, key, Size, Amber with { W = a }, 0, true);
            Say(x + wide + 10, y + 2.5f, text, Size, White with { W = a }, 0, true);
            x += wide + 10 + TextWidth(text, Size) + Gap;
        }
    }

    private float TextWidth(string text, float size) => TextLayout.Create(text, new TextStyle(_title, size) { LetterSpacing = size * .08f }).Width;

    private void Score(ProjectGame game, float clock, float w, float h)
    {
        ref readonly var now = ref game.Now;
        float t = (clock - now.HomeAt - Rescue.Island) / 60;
        if (t < 3) return;
        float a = Math.Clamp((t - 3) / .8f, 0, 1), x = w * .07f, y = h * .30f;
        // A shade that fades out to the right.
        const int Strips = 96;
        for (int i = 0; i < Strips; i++)
        {
            float k = (float)i / Strips;
            _hud.Fill(new(w * .62f * k, 0, w * .62f / Strips, h), new(0, .01f, .015f, .62f * a * (1 - k * k * (3 - 2 * k))));
        }
        Say(x, y - 44, "NORTH HAVEN HAS ITS MEDICINE", 22, Amber with { W = a }, 0, true);
        var size = Say(x, y - 14, $"{(int)(now.Doses * Math.Clamp((t - 3.3f) / 1.6f, 0, 1))}", 104, White with { W = a }, 0, true);
        Say(x + size.X + 14, y + 62, $"OF {Crossing.Full} DOSES", 20, Soft with { W = a }, 0, true);
        float b = Math.Clamp((t - 5.2f) / .6f, 0, 1);
        string rank = now.Doses >= Crossing.Full ? "Not one glass broken. Nobody will believe this story." : now.Doses >= 160 ? "Everybody in the hospital gets what they need." : now.Doses >= 100 ? "Enough for the worst cases, until the storm is over." : "Less than hoped, but it saves lives tonight.";
        Say(x, y + 118, rank, 25, White with { W = b }, 0);
        void Row(int i, string name, string value)
        {
            Say(x, y + 166 + 27 * i, name, 17, Soft with { W = b }, 0, true);
            Say(x + 210, y + 163 + 27 * i, value, 21, White with { W = b });
        }
        int took = now.HomeAt - Crossing.Intro;
        Row(0, "TIME TO THE BOW", $"{took / 3600}:{took / 60 % 60:00}");
        Row(1, "FALLS", now.Falls == 0 ? "none" : $"{now.Falls}");
        if (!game.Piloted) Say(x, y + 240, "R   PLAY AGAIN", 18, Amber with { W = b }, 0, true);
    }

    private void Loss(in Crossing now, float clock, float w, float h)
    {
        float a = Math.Clamp((clock - now.StageAt - 80) / 40, 0, 1);
        Say(w / 2, h * .36f, "THE CASE IS EMPTY", 72, White with { W = a }, .5f, true);
        Say(w / 2, h * .36f + 100, "Every fall breaks glass. Hold on before the water comes.", 25, Soft with { W = a }, .5f);
        Say(w / 2, h * .36f + 156, "R   BACK TO THE LAST PLACE", 18, Amber with { W = a }, .5f, true);
    }
}
