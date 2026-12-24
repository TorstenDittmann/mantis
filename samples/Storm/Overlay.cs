using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>What lies over the picture: the radio, a compass with the course, the cargo, and what the captain can do here.</summary>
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
        Line.Cargo => (Mate, "376 containers on deck. Water, medicine, generators. Everything they need, if we can keep it on board."),
        Line.Wheel => (Mate, "She's yours, Captain. Keep her bow into the waves. When they catch us from the side, the lashings break."),
        Line.FirstWall => (Mate, "Something huge on the radar. That's one single wave. Turn her into it, Captain!"),
        Line.AfterWall => (Mate, "We're still afloat. I have never seen water stand up like that."),
        Line.Contacts => (Mate, "Containers in the water ahead. Somebody lost their load. Steer around them, they'll cut the hull open."),
        Line.Mayday => ("TANKER ARCTURUS", "Mayday, mayday. This is Arcturus. We are on fire and drifting. Stay clear of us. Stay clear!"),
        Line.Blast => (Mate, "Hold on!"),
        Line.Oil => (Mate, "The oil is burning on the water. Pass them on our port side and keep your distance."),
        Line.Spouts => (Mate, "Waterspouts. Three of them, right across our course. Find a gap. Up close they tear the stacks apart."),
        Line.Strike => (Mate, "Lightning in the mast! We've lost power and the rudder is stuck. The breaker is out on deck, port side, sixth bay. Go!"),
        Line.Rail => (Mate, "I can see the waves from up here. When I call one, grab the rail and don't let go."),
        Line.WaveNow => (Mate, "Wave! Hold on!"),
        Line.Blocked => (Mate, "The stacks came down ahead of you. Cross over between the bays to the port side."),
        Line.Power => (Mate, "Lights! She answers the helm again. Get back up here, Captain."),
        Line.SecondWall => (Mate, "One more wall of water, bigger than the first. Bow into it, Captain. All the way."),
        Line.Heads => (Haven, "Petrel, we can see your lights! Red lamp to port, green to starboard. Come in between them."),
        Line.Welcome => (Haven, "You're inside, Petrel. The whole town is down at the quay. Thank you."),
        Line.Beam => (Mate, "She's rolling too far! Bring the bow into the waves!"),
        Line.Lashings => (Mate, "Containers going over the side! We can't lose many more."),
        Line.Course => (Mate, "We are far off our course, Captain. North Haven lies due east."),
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
        if (intro) dark = Max(dark, Max(1 - clock / 70, 1 - now.IntroLeft / 14f));
        else if (now.Clock < Crossing.Intro + 40 && now.Stage == Stage.Open) dark = Max(dark, 1 - (now.Clock - now.StageAt - Crossing.Intro) / 30f);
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
        if (game.Piloted && !home) Say(w - 40, 34, "AUTOPILOT    X  TAKE OVER", 17, Soft with { W = .8f }, 1, true);
        else if (intro) Say(w - 40, 34, "SPACE  SKIP", 17, Soft with { W = .7f * In(clock / 60, 1.5f, 99) }, 1, true);
        _hud.AppendTo(scene);
    }

    private void Titles(float t, float w, float h)
    {
        float a = In(t, .9f, 3.6f, .55f);
        Say(w / 2, h * .36f, "THE STORM", 96 + 2.5f * t, White with { W = a }, .5f, true);
        Say(w / 2, h * .36f + 122, "MV PETREL, RELIEF CARGO FOR NORTH HAVEN", 21, Soft with { W = a * In(t, 1.4f, 9) }, .5f, true);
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
        if (now.Walker.AtHelm && now.Power) Course(game, w);
        if (!now.Power) Errand(scene, game, clock, w, h);
        Prompt(game, clock, w, h);
        // The point that the captain looks at.
        if (!now.Walker.AtHelm) _hud.Ring(new(w / 2, h / 2), 2.2f, 1.6f, White with { W = .5f });
    }

    /// <summary>A strip of bearings around the bow, with the course and what comes.</summary>
    private void Course(ProjectGame game, float w)
    {
        ref readonly var now = ref game.Now;
        float heading = now.Ship.Heading, middle = w / 2, y = 44, half = 250, scale = half / 1.05f;
        float At(float bearing) => middle + Sea.Wrap(bearing) * scale;
        for (int d = 0; d < 360; d += 5)
        {
            float off = Sea.Wrap(d * PI / 180 - heading);
            if (Abs(off) > 1.05f) continue;
            float a = 1 - Pow(Abs(off) / 1.05f, 3), x = At(off);
            bool big = d % 15 == 0;
            _hud.Fill(new(x - .8f, y, 1.6f, big ? 9 : 5), White with { W = a * (big ? .8f : .4f) });
            // The chart counts from north, and the route runs east.
            if (big) Say(x, y + 11, $"{(d + 90) % 360:000}", 14, Soft with { W = a * .9f }, .5f);
        }
        _hud.Polygon([new(middle - 6, y - 12), new(middle + 6, y - 12), new(middle, y - 3)], White);
        // The way to go: the route some hundred meters ahead, and near the island the harbour mouth.
        var place = now.Ship.Place;
        float ahead = place.X + 340;
        var goal = ahead > 3900 ? new Vector2(Max(Harbour.Gate, place.X + 120), 0) : new Vector2(ahead, Harbour.Route(ahead));
        float course = Math.Clamp(Sea.Wrap(Sea.Angle(goal.Y - place.Y, goal.X - place.X) - heading), -1.02f, 1.02f), cx = At(course);
        _hud.Polygon([new(cx, y - 14), new(cx + 7, y - 7), new(cx, y), new(cx - 7, y - 7)], Green);
        Say(cx, y - 34, ahead > 3900 ? "HARBOUR" : "COURSE", 13, Green, .5f, true);
        float wall = game.WallBearing;
        if (float.IsFinite(wall))
        {
            float beat = .65f + .35f * Sin(now.Clock * .2f), wx = At(Math.Clamp(wall, -1.02f, 1.02f));
            _hud.Fill(new(wx - 26, y - 5, 52, 5), Red with { W = beat });
            Say(wx, y + 30, "BIG WAVE", 17, Red with { W = beat }, .5f, true);
        }
    }

    /// <summary>In the dark: where to go, marked in the picture.</summary>
    private void Errand(Scene scene, ProjectGame game, float clock, float w, float h)
    {
        ref readonly var now = ref game.Now;
        if (now.Walker.AtHelm) return;
        bool deck = now.Walker.OnDeck;
        var feet = now.Walker.Feet;
        Vector3 to = Walker.Breaker + new Vector3(0, 1.4f, 0);
        string name = "BREAKER";
        if (!deck) (to, name) = (Walker.WingDoor + new Vector3(0, 1.3f, feet.Z < -2 ? -2 * Walker.WingDoor.Z : 0), "DOOR TO THE DECK");
        else if (feet.Z > 8)
        {
            // The walk ahead is closed. The way leads through the gap before it.
            to = new(Plan.Bay(2) + 7.1f, Plan.Deck + 1.4f, 11.5f);
            name = "CROSS OVER";
        }
        else if (Abs(feet.Z) <= 13) to = new(feet.X, Plan.Deck + 1.4f, -13.7f);
        if (deck && feet.Z is <= 8 and > -13) name = "PORT SIDE";
        var at = Vector4.Transform(new Vector4(now.Ship.World(to), 1), scene.ViewProjection);
        float distance = Vector3.Distance(feet, to);
        if (at.W < .5f || distance < 1.8f) return;
        float x = (at.X / at.W * .5f + .5f) * w, y = (.5f - at.Y / at.W * .5f) * h;
        x = Math.Clamp(x, 60, w - 60);
        y = Math.Clamp(y, 90, h - 210);
        _hud.Polygon([new(x, y - 7), new(x + 7, y), new(x, y + 7), new(x - 7, y)], Amber);
        Say(x, y - 32, name, 15, Amber, .5f, true);
        Say(x, y + 10, $"{distance:0} M", 15, Soft, .5f, true);
    }

    private void Prompt(ProjectGame game, float clock, float w, float h)
    {
        ref readonly var now = ref game.Now;
        float y = h * .63f;
        void Key(string key, string text, Vector4 color, float at, float high = 48)
        {
            float wide = 22 + key.Length * 11;
            float all = wide + 12 + TextWidth(text, 21), x = w / 2 - all / 2;
            _hud.Panel(new(x - 16, at - 9, all + 32, high), new(new(0, .01f, .015f, .50f), Radius: 8));
            _hud.Panel(new(x, at, wide, 30), new(new(.02f, .03f, .035f, .72f), color, 1.5f, 5));
            Say(x + wide / 2, at + 3, key, 20, color, .5f, true);
            Say(x + wide + 12, at + 2, text, 21, White, 0, true);
        }
        if (now.Walker.OnDeck && game.WaveIn is < 3.4f and > -1.2f && now.Walker.Down <= 0 && !now.Power)
        {
            // It comes. The ring closes as the wave gets near.
            float left = Math.Clamp(game.WaveIn / 3.4f, 0, 1);
            var color = now.Walker.Holding ? Green : Red;
            Say(w / 2, h * .30f, now.Walker.Holding ? "HOLD ON" : "WAVE", 46, color, .5f, true);
            _hud.Fill(new(w / 2 - 110, h * .30f + 62, 220 * left, 5), color);
            if (!now.Walker.Holding) Key("SPACE", "HOLD THE RAIL", Red, h * .30f + 78);
            return;
        }
        switch (game.Within)
        {
            case ProjectGame.Reach.Leave: Key("E", "LEAVE THE WHEEL", Amber, y); return;
            case ProjectGame.Reach.Wheel: Key("E", "TAKE THE WHEEL", Amber, y); return;
            case ProjectGame.Reach.GoOut: Key("E", "GO OUT ON DECK", Amber, y); return;
            case ProjectGame.Reach.GoIn: Key("E", "GO INSIDE", Amber, y); return;
            case ProjectGame.Reach.Breaker:
                Key("E", "HOLD TO CLOSE THE BREAKER", Amber, y, 66);
                _hud.Fill(new(w / 2 - 110, y + 42, 220, 5), new(0, 0, 0, .5f));
                _hud.Fill(new(w / 2 - 110, y + 42, 220 * Math.Clamp(now.Breaker / 1.4f, 0, 1), 5), Amber);
                return;
        }
        // The controls, once.
        float since = clock / 60 - Crossing.Intro / 60f;
        if (now.Stage == Stage.Open && now.Walker.AtHelm && !game.Piloted && since is > .5f and < 13)
        {
            Hints(w / 2, h * .66f, In(since, .5f, 13), ("A D", "WHEEL"), ("W S", "ENGINE"), ("MOUSE", "LOOK"), ("X", "AUTOPILOT"));
        }
        if (now.Walker.OnDeck && !now.Power && (clock - now.StageAt) / 60 < 40 && now.Waves == 0)
            Hints(w / 2, h * .66f, 1, ("W A S D", "WALK"), ("SHIFT", "RUN"), ("SPACE", "HOLD THE RAIL"));
        // The first mate points at the wave until the bow does.
        float wall = game.WallBearing;
        if (now.Walker.AtHelm && !game.Piloted && float.IsFinite(wall) && Abs(wall) > .16f) Key(wall > 0 ? "D" : "A", "TURN INTO THE WAVE", Red, h * .30f);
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
        Row(2, "SWEPT OFF YOUR FEET", now.Falls == 0 ? "never" : now.Falls == 1 ? "once" : $"{now.Falls} times");
        if (!game.Piloted) Say(x, y + 264, "R   SAIL AGAIN", 18, Amber with { W = b }, 0, true);
    }

    private void Loss(in Crossing now, float clock, float w, float h)
    {
        float a = Math.Clamp((clock - now.StageAt - 80) / 40, 0, 1);
        var (title, why) = now.Ending switch
        {
            Ending.Capsized => ("CAPSIZED", "The waves caught her from the side. Keep the bow into them."),
            Ending.Aground => ("WRECKED", "The Petrel ran into something harder than herself."),
            Ending.Overboard => ("LOST AT SEA", "The deck belongs to the waves. Hold the rail before they arrive."),
            Ending.Empty => ("NOTHING LEFT", "The last container is in the sea. Keep the bow into the waves."),
            Ending.Astray => ("OFF COURSE", "The island is still waiting. Follow the green mark on the compass."),
            _ => ("SUNK", "Too many holes in the hull. Steer clear of floating containers and burning oil.")
        };
        Say(w / 2, h * .36f, title, 84, White with { W = a }, .5f, true);
        Say(w / 2, h * .36f + 108, why, 25, Soft with { W = a }, .5f);
        Say(w / 2, h * .36f + 164, "R   BACK TO THE LAST CHECKPOINT", 18, Amber with { W = a }, .5f, true);
    }
}
