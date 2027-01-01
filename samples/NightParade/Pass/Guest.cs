using System.Numerics;
using Mantis.Core;
using MantisProject.Blade;
using static MantisProject.Exact;

namespace MantisProject.Pass;

internal enum GuestMood { Comes, Seeks, Goes, Shuts, Holds, Bitten, Bursts, Blows, Freezes, Kneels, Drinks, Gone }

/// <summary>
/// The guest who asks for cold water. She is blind and sees nothing but warmth: a stone from the stove, a lantern, and above all the breath that hangs white in the air. She goes to the warmest thing and closes her hands
/// round it, because she is cold. A blade goes through her like through snow. Only while she holds something warm is she a body, and then steel finds her.
/// Halfway the spring freezes. Then there is no stone and no steam left, and nothing in the village is warm but whoever breathes.
/// </summary>
internal sealed class Guest : Foe
{
    public const int Skull = 0, Chest = 1, Hem = 2, ArmL = 3, ArmR = 4;
    private readonly ProjectGame _w; private readonly SeededRandom _dice; private readonly ColdWater.Now _n;
    public GuestMood Mood { get; private set; } public int Ticks { get; private set; } public int Age { get; private set; }
    /// <summary>The spring has frozen.</summary>
    public bool Second { get; private set; }
    /// <summary>What her hands go to, how far they are on the way, and what they hold: nothing, a stone or a breath.</summary>
    public Vector3 To, ToBefore, FeetBefore, AheadBefore; public float Took, TookBefore; public string Has = "";
    /// <summary>How often somebody has already fallen here beyond the second time, from 0 to 3. Nobody says so.</summary>
    public int Mercy; public float Fury = 1;
    /// <summary>For how many ticks she still holds it, and for how many in all.</summary>
    public int Left { get; private set; } public int All { get; private set; } = 1;
    /// <summary>What the pictures and the hunt want to know: how often she has reached for something, and how often steel has found her.</summary>
    public int Reached, Found, Passed, Struck_;
    private int _wait = 70, _sure, _dog, _blown = -999; private float _cost; private bool _hit; private Vector3 _lost;

    public Guest(ProjectGame w, ColdWater.Now n, int seed) : base(5) { _w = w; _n = n; _dice = new SeededRandom(seed, 21); Health = 100; }
    public override bool Cuttable => false;
    /// <summary>She is blind, and a flame before her is the sun. Whoever holds it up calls her.</summary>
    public override Blade.Minds Minds => Mood is GuestMood.Kneels or GuestMood.Drinks or GuestMood.Freezes ? Blade.Minds.Nothing : Blade.Minds.Comes;
    public override void Lit() { _w.Cue("her-draw", Head, .7f); _w.Once("She turns her face to your light as to the sun.", 200); if (Mood == GuestMood.Seeks) _wait = Math.Min(_wait, 50); }
    public override Vector3 Ink => new(.62f, .74f, .80f); public override bool Here => Mood != GuestMood.Gone;
    public override bool Hostile => Mood is not (GuestMood.Comes or GuestMood.Kneels or GuestMood.Drinks or GuestMood.Gone);
    public override bool Open => Mood is GuestMood.Holds or GuestMood.Bitten;
    public override bool Dry => true;
    public override bool Treads => false;
    public override float Force => .7f * Fury * (1 - .17f * Mercy);
    public override Vector3 Head => Feet + new Vector3(0, Mood == GuestMood.Kneels ? .95f : 1.52f, 0);
    public override Vector3 Heart => Feet + new Vector3(0, Mood == GuestMood.Kneels ? .65f : 1.2f, 0);
    public override bool Reachable => _dog == 0 && Mood is GuestMood.Holds or GuestMood.Seeks or GuestMood.Goes;
    public override bool Bitten => Mood == GuestMood.Bitten;
    public override string ToString() => $"{Mood} {Ticks} health {Health:F0} has {Has} far {Far(Feet, _w.Hunter.Feet):F1}";

    /// <summary>Her hands go to whatever is warm there. The lane is where she comes, and at its end they close.</summary>
    public override Lands? Marks => Mood switch
    {
        GuestMood.Goes when Far(Flat(To), Flat(Feet)) > .4f => Blade.Lands.Lane(Feet, To + Scale(Unit(Flat(To - Feet)), 1.05f), 1.05f, Math.Max(6, (int)(Far(Flat(To), Flat(Feet)) * 7) + Tell - Ticks) + 12, 70, Tone.Frost), GuestMood.Shuts when !_hit => Blade.Lands.Lane(Feet, To + Scale(Ahead, 1.05f), 1.05f, 12 + 3 * Mercy - Ticks, 70, Tone.Frost),
        GuestMood.Bursts => Blade.Lands.Ring(Feet, 2.15f, 46 + 5 * Mercy - Ticks, 46 + 5 * Mercy, Tone.Frost), GuestMood.Blows when !_hit => Blade.Lands.Fan(Feet, Ahead, 12, .955f, 50 - Ticks, 50, Tone.Frost, 38), _ => null
    };
    private int Tell => (Second ? 22 : 28) + 5 * Mercy;
    public void Go(GuestMood mood) { (Mood, Ticks, _hit) = (mood, 0, false); }
    public void Place(Vector3 at, Vector3 ahead, GuestMood mood) { Feet = FeetBefore = Floor(at); Ahead = AheadBefore = Unit(Flat(ahead)); To = ToBefore = Feet + new Vector3(0, 1.3f, 0) + Scale(Ahead, .4f); Go(mood); Stand(); Array.Copy(Body, Before, Body.Length); }
    public void Wait(int ticks) => _wait = ticks;
    /// <summary>She stands on whatever lies there. Over the water of the spring she goes as over ice.</summary>
    internal static Vector3 Floor(Vector3 p) { var o = BathYard.On(0, 0); float x = p.X - o.X, z = p.Z - o.Z; var on = BathYard.FromPool(x, z) < .3f ? BathYard.On(x, z, BathYard.Level + .02f) : MathF.Abs(x) < 45 && MathF.Abs(z) < 45 ? BathYard.Stand(x, z) : Ground.On(p); return on; }

    // ---------------------------------------------------------------- what is warm

    private Vector3 Mine => _w.Hunter.Eyes - new Vector3(0, .35f, 0);
    /// <summary>The warmest thing for her, from where she stands. In steam everything is warm, and so nothing is.</summary>
    private (Vector3 At, float Score, string What)? Warmest()
    {
        (Vector3 At, float Score, string What)? best = null; var h = _w.Hunter;
        void Try(Vector3 at, float warm, string what) { float hides = 1 - .60f * Steam(at) * (1 - _n.Frost), score = warm * hides / (1 + .07f * Far(Flat(at), Flat(Feet))); if (score > .20f && (best is not { } b || score > b.Score)) best = (at, score, what); }
        if (_n.Stone is { } stone) Try(stone + new Vector3(0, .15f, 0), 4, "stone"); if (_n.Carries > 0) Try(Mine, 2.2f, "hunter");
        var lamp = h.Lamp; if (lamp.Lit && lamp.Where != LampAt.Lost) Try(lamp.Yours ? Mine : lamp.At, lamp.Yours ? 1.1f + 1.1f * Blade.Raised.On(_w, this) : 1.5f, lamp.Yours ? "hunter" : "lamp");
        foreach (var (at, warm, _) in Breath.Hanging(_w)) Try(at, warm, "breath");
        if (_dog > 480) Try(_w.Dog.Feet + new Vector3(0, .5f, 0), 1.6f, "dog");
        // A body under winter clothes is warm only from close by. Whoever holds his breath is nearly nobody.
        float far = Far(h.Feet, Feet); if (_sure > 0) Try(Mine, 1.6f, "hunter"); else if (far < 2.4f) Try(Mine, (Breath.Held(_w) > 20 ? .32f : 1.1f) * (1 - far / 2.6f), "hunter");
        return best;
    }
    /// <summary>How thick the warm steam is at a place, from 0 to 1.</summary>
    internal static float Steam(Vector3 at)
    {
        var o = BathYard.On(0, 0); float x = at.X - o.X, z = at.Z - o.Z; if (MathF.Abs(x) > 50 || MathF.Abs(z) > 50) return 0; float near = BathYard.FromPool(x, z); for (int i = 0; i <= 16; i++) near = MathF.Min(near, Far(Flat(BathYard.Stream(i / 16f)), Flat(at)));
        near = MathF.Min(near, Vector2.Distance(new(x, z), BathYard.Stove) - 1.6f); return Easing.Smooth(Math.Clamp((2.2f - near) / 1.4f, 0, 1));
    }

    // ---------------------------------------------------------------- one tick

    public override void Tick()
    {
        Array.Copy(Body, Before, Body.Length); (FeetBefore, AheadBefore, ToBefore, TookBefore) = (Feet, Ahead, To, Took); Age++; Ticks++; if (Mood == GuestMood.Gone) return; if (_sure > 0) _sure--; if (_dog > 0) _dog--;
        var h = _w.Hunter; float reach = 0; int tell = Tell;
        void Toward(Vector3 at, float speed, float turn = .12f) { var way = Flat(at - Feet); if (Length(way) < .02f) return; Ahead = Turn(Ahead, Unit(way), turn); if (speed > 0) Feet = Floor(Feet + Scale(Unit(way), MathF.Min(speed / 60, Length(way)))); }
        switch (Mood)
        {
            case GuestMood.Comes: break;
            case GuestMood.Seeks:
                // She stands and listens with her skin. When nothing is warm, she goes slowly to where something was.
                if (--_wait <= 0 && Warmest() is { } found)
                {
                    float gap = Far(Flat(found.At), Flat(Feet)); if (gap > 6.5f && found.What is "hunter" or "breath" && Age - _blown > 780 - 200 * (Second ? 1 : 0) && _dice.Chance(.6f)) { (To, _blown) = (found.At, Age); Go(GuestMood.Blows); _w.Cue("her-draw", Head, 1); break; }
                    To = found.At; _lost = found.At; Go(GuestMood.Goes); break;
                }
                if (_wait < -30 && _lost != default) Toward(_lost, Far(Flat(_lost), Flat(Feet)) > .6f ? .75f : 0, .04f); else Ahead = Turn(Ahead, Unit(Flat(_lost == default ? h.Feet - Feet : _lost - Feet)), .02f);
                if (_wait < -240 && Ticks % 200 == 60) _lost = Feet + new Vector3(_dice.Value() * 8 - 4, 0, _dice.Value() * 8 - 4);
                break;
            case GuestMood.Goes:
                if (Far(Flat(To), Flat(Feet)) > 1.8f && Warmest() is { } now && (now.What is "stone" or "lamp" || Far(now.At, To) > .4f)) To = _lost = now.At;
                float left = Far(Flat(To), Flat(Feet)); if (Ticks <= tell) { Toward(To, .4f, .16f); reach = .35f * Ticks / tell; break; }
                Toward(To, left > .7f ? 8.6f : 0, .25f); reach = left < 3 ? 1 : .45f; if ((Ticks - tell) % 24 == 1) _w.Cue("her-glide", Feet, 1); if (left < .75f || Ticks > 210) Go(GuestMood.Shuts); break;
            case GuestMood.Shuts:
                reach = 1; int shut = 12 + 3 * Mercy; if (Ticks == shut) Close(); if (Ticks > shut + 26) Rest((Second ? 20 : 38) + (_hit ? 100 : 0)); break;
            case GuestMood.Holds:
                // Nobody has given her anything warm for a long time.
                reach = 1; To = Feet + new Vector3(0, 1.22f + .10f * Easing.Smooth(MathF.Min(1, Ticks / 60f)), 0) + Scale(Ahead, .27f); if (Ticks == 40) _w.Cue("her-draw", Head, .5f); if (--Left <= 0) { Drop(); Rest(30); } break;
            case GuestMood.Bitten: reach = 1; To = Feet + new Vector3(0, 1.22f, 0) + Scale(Ahead, .27f); if (Ticks > 100) { Drop(); Go(GuestMood.Bursts); } break;
            case GuestMood.Bursts:
                // It grows out of the ground around her, and one hears it come.
                int bursts = 46 + 5 * Mercy; if (Ticks == 1) _w.Cue("ice-grow", Feet, 1); if (Ticks == bursts - 45) _w.Cue("ice-swell", Feet, 1); if (Ticks == bursts)
                {
                    _w.Cue("ice-burst", Feet, 1); _w.Quake(Feet, .5f); _n.Grow(Feet, 1.7f, 9); if (Far(h.Feet, Feet) < 2.15f && !_hit) { _hit = true; Touches(22, "guest-ring"); }
                }
                if (Ticks > bursts + 34) Rest(Second ? 24 : 44); break;
            case GuestMood.Blows:
                // Her own breath. It has no warmth in it.
                Toward(To, 0, Ticks < 44 ? .06f : .006f); if (Ticks < 40 && Warmest() is { } there) To = there.At; if (Ticks == 46) _w.Cue("her-wind", Head, 1);
                if (Ticks is > 48 and < 100)
                {
                    float out_ = (Ticks - 48) * .32f; var way = Flat(h.Feet - Feet); float gone = Length(way); if (!_hit && gone < out_ && gone < 12 && gone > .1f && Dot(Unit(way), Ahead) > .955f) { _hit = true; Touches(13, "guest-breath"); } if (Ticks % 8 == 0) { Breath.Freeze(_w, Feet + new Vector3(0, 1.4f, 0) + Scale(Ahead, out_), 1.8f); if (out_ is > 2 and < 12) _n.Grow(Floor(Feet + Scale(Ahead, out_)), .1f, 1); }
                }
                if (Ticks > 130) Rest(30); break;
            case GuestMood.Freezes: Freezes(Toward, ref reach); break;
            case GuestMood.Kneels: Ahead = Turn(Ahead, Unit(Flat(h.Feet - Feet)), .03f); break;
        }
        Took += Math.Clamp(reach - Took, -.05f, .075f); if (Mood is GuestMood.Goes or GuestMood.Shuts) { } else if (reach == 0) To = Feet + new Vector3(0, 1.2f, 0) + Scale(Ahead, .4f);
        if (Mood is not (GuestMood.Goes or GuestMood.Shuts or GuestMood.Kneels or GuestMood.Freezes) && Far(Feet, h.Feet) is < .6f and var near) { var apart = near > .01f ? Scale(Flat(h.Feet - Feet), 1 / near) : Ahead; h.Shove(Scale(apart, .6f - near)); }
        if (Has == "lamp") _w.Hunter.Lamp.Carry(Lantern); Stand();
    }

    /// <summary>Her hands close. What was warm there is snow.</summary>
    private void Close()
    {
        var h = _w.Hunter; Reached++; _w.Cue("ice-grow", To, 1); float much = Breath.Freeze(_w, To, 1.5f); _n.Grow(Floor(To + Scale(Ahead, .15f)), .3f, 3);
        bool near = Far(Flat(h.Feet), Flat(To)) < 1.05f; var lamp = h.Lamp; if (lamp.Lit && (lamp.Yours ? near : lamp.At is var at && Far(Flat(at), Flat(To)) < 1)) {
            // A lantern that stands alone is as warm as a stone. She lifts it up like a child, and so long as she has it, she is a body.
            if (!lamp.Yours && !lamp.Hung && lamp.Where == LampAt.Ground && _n.Stone == null) { Take("lamp", 210); lamp.Lifted(Lantern); _w.Cue("her-draw", Head, .7f); _w.Once("She holds your lantern like a child. Now steel finds her.", 200); return; } lamp.Lit = false; _w.Cue("lamp-out", lamp.At, 1);
        }
        if (_n.Stone is { } stone && Far(Flat(stone), Flat(To)) < 1.1f) { _n.Stone = null; if (Far(Flat(h.Feet), Flat(To)) < .55f) Touches(12, "guest-hands"); Take("stone", 330); return; }
        if (near && !_hit) { _hit = true; if (Touches(19, "guest-hands")) { if (_n.Carries > 0) { _n.Carries = 0; Take("stone", 150); } return; } }
        // A breath that somebody has held for long is large enough to lie in two hands.
        if (much >= 1.9f) Take("breath", (int)(80 + 55 * much + 15 * Mercy));
    }
    private void Take(string what, int ticks) { (Has, Left, All, _cost) = (what, ticks, ticks, 0); Go(GuestMood.Holds); _n.Held++; }
    /// <summary>Where the hook of the lantern is while she holds it in both hands.</summary>
    private Vector3 Lantern => To + new Vector3(0, HandLamp.Hangs * .55f, 0);
    private void Drop() { if (Has == "lamp") _w.Hunter.Lamp.Dropped(Floor(Feet + Scale(Ahead, .5f))); Has = ""; _w.Cue("ice-grow", Feet, .6f); }
    private bool Touches(float damage, string how)
    {
        var answer = _w.Hunter.Struck(damage, Feet, false, how); if (answer == Answer.Miss) return false; Struck_++; _w.Cue("ice-touch", _w.Hunter.Eyes, 1); Cold.Add(_w, .35f); return answer == Answer.Hit;
    }
    private void Rest(int ticks) { Has = ""; Go(GuestMood.Seeks); _wait = ticks + 8 * Mercy; }

    // The flat stone at the water, to which her own prints go.
    private static Vector3 Water => BathYard.Stand(-11.2f, -7.2f);
    /// <summary>For how many ticks her hand has been in the spring, or -1.</summary>
    public int Dips { get; private set; } = -1;
    private void Freezes(Action<Vector3, float, float> toward, ref float reach)
    {
        if (Dips < 0) { if (Ticks < 40) return; if (Far(Flat(Water), Flat(Feet)) > .5f && Ticks < 400) { toward(Water, 4.5f, .15f); return; } Dips = 0; }
        Dips++; toward(BathYard.On(BathYard.Pool.X, BathYard.Pool.Y), 0, .1f); if (Dips == 40) _w.Speak("“They carried me in, singing,” she says. “It was so warm.”", 330); if (Dips == 170) { Second = true; _w.Cue("ice-burst", Feet, 1.2f); _w.Quake(Feet, .8f); } if (Dips is 250 or 330) _w.Quake(_w.Hunter.Feet, .25f);
        if (Dips > 460) { if (_w.Hunter.Lamp.Yours) _w.Once("Nothing is warm here now but you. Or a light: [lamp] hold it up, [look] set it down.", 300); Rest(60); _lost = _w.Hunter.Feet; }
    }
    /// <summary>She sits on her heels at the water, or in the snow when it is over.</summary>
    public bool Sits => Mood is GuestMood.Kneels or GuestMood.Drinks || Dips is > 0 and < 440 && Mood == GuestMood.Freezes;

    private void Stand()
    {
        var up = new Vector3(0, 1, 0); float low = Sits ? .58f : 0; Vector3 P(float y, float z = 0, float x = 0) => Feet + Scale(up, y) + Scale(Ahead, z) + Scale(Right(Ahead), x); float high(float y) => MathF.Max(.1f, y - low);
        Body[Skull] = new(P(high(1.42f), .02f), P(high(1.58f), .03f), .115f); Body[Chest] = new(P(high(1.0f)), P(high(1.32f)), .165f); Body[Hem] = new(P(.18f), P(high(.95f)), .19f); var hands = Mix(P(high(.95f), .15f), To, Took);
        Body[ArmL] = new(P(high(1.3f), 0, -.17f), hands + Scale(Right(Ahead), -.09f), .05f); Body[ArmR] = new(P(high(1.3f), 0, .17f), hands + Scale(Right(Ahead), .09f), .05f);
    }

    // ---------------------------------------------------------------- the blade

    public override Blade.Coat Wears(int part) => Blade.Coat.Ice; public override Blade.Drift? Drifts => Blade.Drift.Snow; public override float Recoils => Open ? 1 : .15f;
    public override void Anew(int ticks) { if (Open) Ticks = Math.Max(2, Ticks - ticks); }
    public override float Wound(int part, float force, Vector3 at, string how)
    {
        if (Mood is GuestMood.Kneels or GuestMood.Drinks or GuestMood.Gone or GuestMood.Freezes) return 0; _n.Chip(at, Open);
        if (Mood == GuestMood.Comes) { _w.Cue("snow-through", at, 1); _sure = 60; Go(GuestMood.Seeks); _wait = 10; return 0; }
        if (!Open)
        {
            if (how == "fire") return 0; // It falls through her, and then it lies at her feet and is warm.
            // It is like a cut through falling snow. But now she knows where somebody warm stands.
            Passed++; _w.Cue("snow-through", at, 1); _sure = 50; if (Mood == GuestMood.Seeks) _wait = Math.Min(_wait, 85); return 0;
        }
        Found++; float cost = .66f * force * (part == Skull ? 1.15f : part is ArmL or ArmR ? .8f : 1); Hurt[part] += cost; _cost += cost; Health -= cost; _w.Cue("cut", at, .5f); _w.Cue("ice-chip", at, 1);
        if (!Second && Health <= 50) { Health = Health + cost > 50 ? 50 : MathF.Max(1, Health); Drop(); Go(GuestMood.Freezes); _w.Cue("ice-burst", Feet, .8f); _w.Hush(); }
        else if (Health <= 0) { Health = 0; Drop(); Go(GuestMood.Kneels); _w.Hush(); }
        else if (_cost > (Second ? 15 : 21)) { Drop(); Go(GuestMood.Bursts); }
        return cost;
    }
    /// <summary>The dog does not bite into snow. But it is warm, and she turns after it.</summary>
    public override bool Bite() { bool holds = Mood == GuestMood.Holds; _dog = 640; if (holds) Go(GuestMood.Bitten); else { _w.Once("It bites into snow, and she turns after the warm dog.", 130); if (Mood == GuestMood.Seeks) _wait = 0; } return holds; }
    public override void Named(bool right) { if (right) _wait = 240; else Fury += .3f; }
}
