using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>What lies over the picture: the radio, a plan of the stacks, the cargo, and what the captain can do here.</summary>
internal sealed class Overlay
{
    private static readonly Vector4 White = new(.95f, .97f, .98f, 1), Soft = new(.70f, .78f, .82f, 1), Amber = new(1, .72f, .32f, 1), Red = new(1, .27f, .18f, 1), Green = new(.38f, .92f, .60f, 1);
    private const string Mate = "FIRST MATE", Haven = "NORTH HAVEN";
    private readonly Hud _hud = new(1280, 720);
    private readonly Typeface _title = new(new FontFamily(Models.Assets.Font("title"))), _text = new(new FontFamily(Models.Assets.Font("text")));
    private readonly Dictionary<(string, float, bool, float), TextLayout> _layouts = [];

    private static (string Who, string Text) Words(Line line) => line switch
    {
        Line.Island => (Haven, "Petrel, this is North Haven. The hospital has water for two more days. You are the only ship that sailed."),
        Line.Deck => (Mate, "Autopilot has the wheel, Captain. The lashings are working loose out there. Every stack we lose is medicine. Get out on deck!"),
        Line.Rail => (Mate, "Red on the plan goes over the side first. When I call a wave, grab the rail and don't let go."),
        Line.FirstWall => (Mate, "Something huge on the radar. That's one single wave! She's turning into it. Hold on to something, Captain!"),
        Line.AfterWall => (Mate, "We're still afloat. I have never seen water stand up like that. Check the lashings!"),
        Line.Contacts => (Mate, "Containers in the water ahead. Somebody lost their load. The autopilot is steering around them."),
        Line.Mayday => ("TANKER ARCTURUS", "Mayday, mayday. This is Arcturus. We are on fire and drifting. Stay clear of us. Stay clear!"),
        Line.Blast => (Mate, "Hold on!"),
        Line.Fire => (Mate, "Burning debris on our deck! Put it out before it eats through the lashings."),
        Line.Spouts => (Mate, "Waterspouts. Three of them, right across our course. They'll tear at the stacks. Keep them tight!"),
        Line.Strike => (Mate, "Lightning in the mast! No power, no autopilot. The breaker is on deck, port side, sixth bay. Go!"),
        Line.WaveNow => (Mate, "Wave! Hold on!"),
        Line.Blocked => (Mate, "The stacks came down ahead of you. Cross over between the bays to the port side."),
        Line.Power => (Mate, "Lights! The autopilot has her again. Good work, Captain."),
        Line.Short => (Mate, "Something is burning out there. The lightning must have cut a cable. Put it out!"),
        Line.SecondWall => (Mate, "One more wall of water, bigger than the first. Tighten what you can, and then hold on!"),
        Line.Heads => (Haven, "Petrel, we can see your lights! Red lamp to port, green to starboard. Come in between them."),
        Line.Welcome => (Haven, "You're inside, Petrel. The whole town is down at the quay. Thank you."),
        Line.Lashings => (Mate, "Containers going over the side! We can't lose many more."),
        Line.Out => (Mate, "Fire's out. Nice one."),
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
        else if (now.Clock < Crossing.Intro + 40 && now.Stage == Stage.Open) dark = Max(dark, 1 - (now.Clock - now.StageAt - Crossing.Intro) / 20f);
        if (home) dark = Max(dark, In(clock - now.HomeAt, 120, 180, 24));
        if (lost) dark = Math.Clamp((clock - now.StageAt - 40) / 70, 0, .93f);
        if (dark > 0) _hud.Fill(new(0, 0, w, h), new(0, 0, 0, Math.Clamp(dark, 0, 1)));

        bool film = intro || home && clock > now.HomeAt + 150;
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
        Say(w / 2, h * .36f, "THE STORM", 96 + 2.5f * t, White with { W = a }, .5f, true);
        Say(w / 2, h * .36f + 122, "MV PETREL, RELIEF CARGO FOR NORTH HAVEN", 21, Soft with { W = a * In(t, .8f, 9) }, .5f, true);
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
        // Cargo and hull.
        float y = 50;
        int left = game.Cargo.Aboard, lost = game.Cargo.Loaded - left;
        // The lamp that swings from the ceiling can come behind it.
        _hud.Panel(new(26, y - 27, TextWidth($"{left}", 42) + TextWidth($"OF {game.Cargo.Loaded} CONTAINERS", 15) + 36, now.Hull < 99.5f ? 84 : 52), new(new(0, .01f, .015f, .42f), Radius: 8));
        var size = Say(40, y - 20, $"{left}", 42, White, 0, true);
        Say(48 + size.X, y + 1, $"OF {game.Cargo.Loaded} CONTAINERS", 15, Soft, 0, true);
        if (now.Hull < 99.5f)
        {
            Say(40, y + 34, "HULL", 15, Soft, 0, true);
            _hud.Fill(new(84, y + 40, 140, 7), new(0, 0, 0, .5f));
            _hud.Fill(new(84, y + 40, 140 * Math.Clamp(now.Hull / 100, 0, 1), 7), now.Hull > 45 ? White : Red);
        }
        Stacks(game, clock, y + (now.Hull < 99.5f ? 66 : 34));
        Errand(scene, game, w, h);
        Prompt(game, clock, w, h);
        // The point that the captain looks at.
        _hud.Ring(new(w / 2, h / 2), 2.2f, 1.6f, White with { W = .5f });
    }

    /// <summary>The ship from above with her bow to the right: how well the stacks are tied, what burns, and where the captain is.</summary>
    private void Stacks(ProjectGame game, float clock, float top)
    {
        ref readonly var now = ref game.Now;
        const float Left = 34, Step = 23, Cell = 3.1f, Middle = 23;
        float beat = .62f + .38f * Sin(clock * .16f), y = top + 8 + Middle;
        float X(float x) => Left + 4 + (x + 82) / 14.2f * Step;
        float Y(float z) => y + z / 2.5f * Cell;
        _hud.Panel(new(26, top, X(103) - 26 + 12, Middle * 2 + 16), new(new(0, .01f, .015f, .46f), Radius: 8));
        _hud.Polygon([new(X(-82), Y(-15.5f)), new(X(70), Y(-15.5f)), new(X(92), Y(-8)), new(X(102), y), new(X(92), Y(8)), new(X(70), Y(15.5f)), new(X(-82), Y(15.5f))], new(.09f, .12f, .14f, .8f));
        _hud.Fill(new(X(-76), Y(-14), X(-62) - X(-76), Y(14) - Y(-14)), Soft with { W = .35f });
        for (int b = 0; b < Plan.Bays; b++)
            for (int r = 0; r < Plan.Rows; r++)
            {
                int up = game.Cargo.Top(b, r);
                var at = new HudRect(X(Plan.Bay(b)) - Step * .42f, Y(Plan.Row(r)) - Cell * .42f, Step * .84f, Cell * .84f);
                if (up < 0) { _hud.Fill(at, new(0, 0, 0, .55f)); continue; }
                float tied = game.Cargo.Lashing[b * Plan.Rows + r];
                var color = tied > ProjectGame.Slack ? Vector4.Lerp(Amber, Green, Math.Clamp((tied - ProjectGame.Slack) / .2f, 0, 1)) * .8f : Vector4.Lerp(Red, Amber, Math.Clamp((tied - .2f) / .3f, 0, 1));
                _hud.Fill(at, color with { W = tied < .3f ? beat : .85f });
            }
        for (int i = 0; i < Fires.Count; i++)
        {
            ref readonly var fire = ref now.Fires[i];
            if (fire.Heat <= 0) continue;
            float x = X(fire.Place.X), z = Y(fire.Place.Z), size = 5 + 3 * fire.Heat;
            _hud.Polygon([new(x, z - size), new(x + size * .7f, z + size * .6f), new(x - size * .7f, z + size * .6f)], new Vector4(1, .42f, .08f, .7f + .3f * beat));
        }
        if (!now.Power) _hud.Ring(new(X(Walker.Breaker.X), Y(Walker.Breaker.Z)), 5, 2, Amber with { W = beat });
        // The captain.
        float px = X(now.Walker.Feet.X), py = Y(now.Walker.Feet.Z), c = Cos(now.Walker.Yaw), n = Sin(now.Walker.Yaw);
        _hud.Polygon([new(px + c * 8, py + n * 8), new(px - c * 5 - n * 5, py - n * 5 + c * 5), new(px - c * 2, py - n * 2), new(px - c * 5 + n * 5, py - n * 5 - c * 5)], White);
    }

    /// <summary>Where to go next, marked in the picture.</summary>
    private void Errand(Scene scene, ProjectGame game, float w, float h)
    {
        ref readonly var now = ref game.Now;
        var feet = now.Walker.Feet;
        Vector3 to;
        string name;
        var color = Amber;
        if (!now.Walker.OnDeck) (to, name) = (Walker.WingDoor + new Vector3(0, 1.3f, feet.Z < -2 ? -2 * Walker.WingDoor.Z : 0), "OUT ON DECK");
        else
        {
            var (bay, side, reach) = Pilot.Job(game);
            if (reach == ProjectGame.Reach.Nothing) return;
            to = reach switch { ProjectGame.Reach.Breaker => Walker.Breaker + new Vector3(0, 1.4f, 0), ProjectGame.Reach.Fire => new(Plan.Bay(bay) + 2.4f, 11.6f, 13.5f * side), _ => new(Plan.Bay(bay), 12.1f, 13.2f * side) };
            name = reach switch { ProjectGame.Reach.Breaker => "BREAKER", ProjectGame.Reach.Fire => "FIRE", _ => "LOOSE LASHINGS" };
            if (reach != ProjectGame.Reach.Lashing || game.Cargo.Weakest(bay, side) < .3f) color = Red;
            if (game.Within == reach && Vector3.Distance(feet, to) < 6) return;
            // The other side is reached through the gaps between the bays.
            if (feet.Z * side < 0)
            {
                var way = Pilot.Way(new(feet.X, feet.Z), new(to.X, to.Z), now.StruckAt > 0);
                (to, name) = (new(way.X, Plan.Deck + 1.5f, way.Y), "CROSS OVER");
                if (Vector2.Distance(way, new(feet.X, feet.Z)) < 1.2f) return;
            }
        }
        var at = Vector4.Transform(new Vector4(now.Ship.World(to), 1), scene.ViewProjection);
        float distance = Vector3.Distance(feet, to), x, y;
        if (at.W > .3f)
        {
            x = Math.Clamp((at.X / at.W * .5f + .5f) * w, 70, w - 70);
            y = Math.Clamp((.5f - at.Y / at.W * .5f) * h, 150, h - 210);
        }
        // What lies behind the captain shows at the edge.
        else (x, y) = (at.X > 0 ? w - 70 : 70, h * .5f);
        _hud.Polygon([new(x, y - 7), new(x + 7, y), new(x, y + 7), new(x - 7, y)], color);
        Say(x, y - 32, name, 15, color, .5f, true);
        Say(x, y + 10, $"{distance:0} M", 15, Soft, .5f, true);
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
        if (now.Walker.OnDeck && game.WaveIn is < 3.4f and > -1.2f && now.Walker.Down <= 0)
        {
            // It comes. The bar gets shorter as the wave gets near.
            float left = Math.Clamp(game.WaveIn / 3.4f, 0, 1);
            var color = now.Walker.Holding ? Green : Red;
            Say(w / 2, h * .30f, now.Walker.Holding ? "HOLD ON" : "WAVE", 46, color, .5f, true);
            _hud.Fill(new(w / 2 - 110 * left, h * .30f + 62, 220 * left, 5), color);
            if (!now.Walker.Holding) Key("SPACE", "HOLD THE RAIL", Red, h * .30f + 78);
            return;
        }
        switch (game.Within)
        {
            case ProjectGame.Reach.GoOut: Key("E", "GO OUT ON DECK", Amber, y); return;
            case ProjectGame.Reach.GoIn: Key("E", "GO INSIDE", Amber, y); return;
            case ProjectGame.Reach.Breaker: Key("E", "HOLD TO CLOSE THE BREAKER", Amber, y, now.Breaker / ProjectGame.Close); return;
            case ProjectGame.Reach.Lashing: Key("E", "HOLD TO TIGHTEN THE LASHINGS", Amber, y, now.Winch / ProjectGame.Pull); return;
            case ProjectGame.Reach.Fire: Key("E", "HOLD TO PUT OUT THE FIRE", Red, y, 1 - now.Fires[game.Burning].Heat); return;
        }
        // The controls, once.
        float since = clock / 60 - Crossing.Intro / 60f;
        if (game.Piloted || now.Stage != Stage.Open) return;
        if (!now.Walker.OnDeck && since > .4f) Hints(w / 2, h * .66f, In(since, .4f, 99), ("W A S D", "WALK"), ("MOUSE", "LOOK"), ("SHIFT", "RUN"), ("E", "USE"));
        else if (now.Walker.OnDeck && now.Waves == 0) Hints(w / 2, h * .66f, 1, ("E", "TIGHTEN LASHINGS"), ("SPACE", "HOLD THE RAIL"), ("SHIFT", "RUN"));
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
        float t = (clock - now.HomeAt - 150) / 60;
        if (t < 6) return;
        float a = Math.Clamp((t - 6) / .8f, 0, 1);
        int aboard = game.Cargo.Aboard, all = game.Cargo.Loaded;
        float share = (float)aboard / all;
        float x = w * .07f, y = h * .30f;
        // A shade that fades out to the right.
        const int Strips = 96;
        for (int i = 0; i < Strips; i++)
        {
            float k = (float)i / Strips;
            _hud.Fill(new(w * .62f * k, 0, w * .62f / Strips, h), new(0, .01f, .015f, .62f * a * (1 - k * k * (3 - 2 * k))));
        }
        Say(x, y - 44, "NORTH HAVEN", 22, Amber with { W = a }, 0, true);
        var size = Say(x, y - 14, $"{(int)(aboard * Math.Clamp((t - 6.3f) / 1.6f, 0, 1))}", 104, White with { W = a }, 0, true);
        Say(x + size.X + 14, y + 62, $"OF {all} CONTAINERS DELIVERED", 20, Soft with { W = a }, 0, true);
        float b = Math.Clamp((t - 8.2f) / .6f, 0, 1);
        string rank = share > .97f ? "Master mariner. Nobody will believe this story." : share > .85f ? "The hospital has everything it needs." : share > .6f ? "Enough for the island until the storm is over." : share > .3f ? "Less than hoped, but they will make it." : "The ship is here. Most of her cargo is not.";
        Say(x, y + 118, rank, 25, White with { W = b }, 0);
        void Row(int i, string name, string value)
        {
            Say(x, y + 166 + 27 * i, name, 17, Soft with { W = b }, 0, true);
            Say(x + 210, y + 163 + 27 * i, value, 21, White with { W = b });
        }
        Row(0, "TIME AT SEA", $"{now.HomeAt / 3600}:{now.HomeAt / 60 % 60:00}");
        Row(1, "HULL", $"{Max(now.Hull, 0):0}%");
        Row(2, "LASHINGS TIGHTENED", $"{now.Fastened}");
        Row(3, "SWEPT OFF YOUR FEET", now.Swept == 0 ? "never" : now.Swept == 1 ? "once" : $"{now.Swept} times");
        if (!game.Piloted) Say(x, y + 291, "R   SAIL AGAIN", 18, Amber with { W = b }, 0, true);
    }

    private void Loss(in Crossing now, float clock, float w, float h)
    {
        float a = Math.Clamp((clock - now.StageAt - 80) / 40, 0, 1);
        var (title, why) = now.Ending switch
        {
            Ending.Capsized => ("CAPSIZED", "The waves caught her from the side. Without power nobody holds her bow into them."),
            Ending.Aground => ("WRECKED", "The Petrel ran into something harder than herself."),
            Ending.Overboard => ("LOST AT SEA", "The deck belongs to the waves. Hold the rail before they arrive."),
            Ending.Empty => ("NOTHING LEFT", "The last container is in the sea. Tighten the lashings that show red on the plan."),
            Ending.Astray => ("OFF COURSE", "The island is still waiting. Close the breaker, so that the autopilot can steer."),
            _ => ("SUNK", "Too many holes in the hull.")
        };
        Say(w / 2, h * .36f, title, 84, White with { W = a }, .5f, true);
        Say(w / 2, h * .36f + 108, why, 25, Soft with { W = a }, .5f);
        Say(w / 2, h * .36f + 164, "R   BACK TO THE LAST CHECKPOINT", 18, Amber with { W = a }, .5f, true);
    }
}
