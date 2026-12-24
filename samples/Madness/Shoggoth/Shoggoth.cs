using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// The shoggoth. It fills a tunnel fifteen feet wide and is as long as it wants to be. It cannot be killed. Fire, light and falling rock hold it off, and it
/// learns: what stopped it for three seconds stops it for one the next time. Acts: "still", "search", "hunt", "recoil", "burst".
/// </summary>
/// <remarks>Go and Follow move it like anybody else. <see cref="Chase"/> sends it along a trail through the tunnels instead.</remarks>
internal sealed class Shoggoth(string id, Vector3 feet, float yaw = 0) : Being(id, feet, yaw)
{
    public override float Tall => 4.4f;
    public override float Girth => 2.1f;
    protected override (float, Vector3) Grey => (4.4f, new(.03f, .035f, .03f));
    /// <summary>It has the player.</summary>
    public bool Caught(World world) => Foe && Held == 0 && Length(world.Hero.Feet - Feet) < 2.5f;

    // ---- Along a trail

    private readonly List<Vector3> _trail = []; private int _next;
    /// <summary>Metres to the end of the trail it follows.</summary>
    public float Gap { get; private set; } = 99;
    /// <summary>Ticks for which something holds it back.</summary>
    public int Held { get; private set; }
    /// <summary>How fast it is when it is near, at a middle distance and far behind, in metres per second. A runner makes 4.2.</summary>
    public (float Near, float Middle, float Far) Paces { get; set; } = (3.5f, 4.35f, 6.5f);
    private readonly Dictionary<string, int> _known = [];

    /// <summary>Follow a trail from where it is. Points can be added at its end with <see cref="Scent"/>.</summary>
    public Shoggoth Chase(params ReadOnlySpan<Vector3> trail) { _trail.Clear(); _trail.AddRange(trail); _next = 0; Foe = true; Act("hunt"); return this; }
    public void Scent(Vector3 at) { if (_trail.Count == 0 || Length(at - _trail[^1]) > .8f) _trail.Add(at); }
    /// <summary>Something holds it back for some seconds, and for less each time.</summary>
    public void Hold(World world, float seconds, string by)
    {
        int times = _known.GetValueOrDefault(by); _known[by] = times + 1; Held = Math.Max(Held, (int)(seconds * 60 * MathF.Pow(.6f, times))); Act("recoil"); world.Say("recoil", Head, default, seconds, Id, by);
    }

    /// <summary>Something else moves it, and it faces the other way of where it comes from.</summary>
    public void Slide(Vector3 at) => Feet = at;
    /// <summary>It lets go of the trail.</summary>
    public Shoggoth Rest() { Foe = false; _trail.Clear(); _next = 0; Stop(); return this; }

    protected override void Hunt(World world)
    {
        Speed = 0; float gap = 0; var at = Feet; for (int i = _next; i < _trail.Count; i++) { gap += Length(_trail[i] - at); at = _trail[i]; } Gap = gap + Length(world.Hero.Feet - at);
        if (Held > 0) { if (--Held == 0) Act("hunt"); return; }
        var (near, middle, far) = Paces; float pace = Gap < 9 ? near + (middle - near) * Math.Clamp((Gap - 3) / 6, 0, 1) : middle + (far - middle) * Math.Clamp((Gap - 9) / 14, 0, 1), left = pace * World.Dt; Speed = pace;
        while (left > 0 && _next < _trail.Count)
        {
            var way = _trail[_next] - Feet; float long_ = Length(way); if (long_ > .01f) Turn(way);
            if (long_ <= left) { Feet = _trail[_next++]; left -= long_; } else { Feet += Scale(way, left / long_); left = 0; }
        }
    }

    public override float Hurt(World world, in Hit hit)
    {
        switch (hit.Kind)
        {
            case "fire": Hold(world, 2.6f, "fire"); break;
            case "blast": Hold(world, 2.4f, "blast"); break;
            default: world.Say("splash", hit.At, hit.Way, hit.Harm, Id, hit.Kind); break;
        }
        return hit.Harm;
    }

    // ---- The body. None of this reaches the rules.

    private readonly List<Vector3> _behind = []; private float _flow, _flowBefore; private readonly ShoggothFlesh _flesh = new(); private Vector3 _was = feet, _gaze = feet; private float _pain, _burst, _went, _wentBefore;
    /// <summary>How far its body reaches back, and how much of it is eyes.</summary>
    public float Long { get; set; } = 14;
    public float Eyes { get; set; } = .35f;
    /// <summary>How close its eyes are to bursting in the light, from 0 to 1.</summary>
    public float Glare { get; set; }
    /// <summary>One of its three big eyes, for whoever shines at it: how blind it is, and since how many ticks a beam rests on it.</summary>
    public sealed class Stare { public float Blind, Bare; public int Lit; public bool Shut => Blind >= 1; }
    /// <summary>Its big eyes while somebody shines at them, or null.</summary>
    public Stare[]? Stares { get; set; }
    /// <summary>Where they are on their way about its front.</summary>
    public float Phase { get; set; }
    public float Flow => _flow;
    // Half a second it stares into the beam, wide open. Then it narrows, and at last it shuts for good.
    private static (float, float, float) Seen(Stare eye) => (eye.Shut ? 0 : eye.Lit > 0 ? .92f - .62f * eye.Blind : 1 - .4f * eye.Blind, eye.Shut || eye.Lit <= 0 ? 0 : Math.Clamp(eye.Lit / 4f, 0, 1) * Math.Clamp((44 - eye.Lit) / 14f, .12f, 1), eye.Bare);
    /// <summary>How much of a cave it lights by itself, from 0 to 1, for those who meet it in the dark.</summary>
    public float Lantern { get; set; }

    public override void Tick(World world)
    {
        _was = Feet; base.Tick(world); _wentBefore = _went; _went += Length(Feet - _was); Pulls(world); _flowBefore = _flow; _flow += (Speed / 2.3f * .45f + (Held > 0 ? .5f : .16f)) * World.Dt; _gaze += (world.Hero.Eye - _gaze) * .12f;
        _pain += ((Held > 0 || Doing is "recoil" or "burst" ? 1 : 0) - _pain) * .09f; for (int i = 0; i < world.Cues.Count; i++) if (world.Cues[i].Name == "burst" && world.Cues[i].Who == Id) _burst = 1; _burst = MathF.Max(_burst * .965f, Glare * Glare * .3f);
        if (_behind.Count == 0 || Length(Feet - _behind[^1]) > .5f) { _behind.Add(Feet); if (_behind.Count > Long * 2 + 2) _behind.RemoveAt(0); }
    }

    // Whoever does not look back hears how near it is: its arms strike the rock, twice as often when it is close, and at the end there is its breath.
    private int _gripped, _breath;
    private void Pulls(World world)
    {
        if (!Foe || Held > 0 || Speed < .5f) return; float every = Gap < 6.5f ? 1.15f : 2.3f; int grip = (int)MathF.Floor((_went + 3.6f) / every); if (grip == _gripped) return; _gripped = grip; float near = Math.Clamp(1 - (Gap - 3) / 17, .1f, 1);
        var ahead = Direction(Yaw, 0); world.Say("grip", Feet + Scale(ahead, 2.5f) + new Vector3(0, (grip & 1) * 2.4f + .6f, 0), ahead, near, Id); if (Gap < 5.5f && world.Tick - _breath > 150) { _breath = world.Tick; world.Say("breath", Head, ahead, 1, Id); }
    }

    private static readonly Mesh Limb = Ball();
    private static Mesh Ball()
    {
        const int rows = 8, round = 12; var points = new List<Vertex>(); var order = new List<uint>();
        for (int i = 0; i <= rows; i++) for (int j = 0; j <= round; j++) { var (s, c) = MathF.SinCos(i * MathF.PI / rows); var (y, x) = MathF.SinCos(j * MathF.Tau / round); var p = new Vector3(s * x, c, s * y); points.Add(new(p, p, Vector4.One, default)); if (i < rows && j < round) { uint a = (uint)(i * (round + 1) + j), b = a + round + 1; order.AddRange([a, a + 1, b, a + 1, b + 1, b]); } }
        return new([.. points], [.. order]);
    }
    /// <summary>Its light comes from high behind the runner and throws his shadow on the floor before him. It is long while the thing is far, and creeps back under his feet as it gets closer.</summary>
    private static void Shadow(Scene scene, World world, in Sight sight, Vector3 rim, Vector3 way)
    {
        var hero = world.Hero; var from = rim + way * 2.2f + new Vector3(0, 1.1f, 0); var chest = hero.Feet + way * 3 + new Vector3(0, .5f, 0); var to = chest - from; float far = to.Length(); if (far < 1.2f || Vector3.Dot(to, way) < 0) return;
        sight.Lights.Add(LocalLight.Spot(from, new Vector3(.56f, .74f, .46f) * ((45 + 7 * far * far) * Math.Clamp(.62f + .6f * Vector3.Dot(sight.Forward, way), .08f, 1)) * Math.Clamp((24 - far) / 8, 0, 1), 60, Vector3.Normalize(to), .35f, .95f) with { Shadows = true, Scatter = .05f, Specular = .06f });
        // A running man, in seven pieces that only the light sees.
        float yaw = (float)hero.Yaw; var (sin, cos) = MathF.SinCos(yaw); Vector3 ahead = new(sin, 0, -cos), right = new(cos, 0, sin), feet = sight.Eye with { Y = hero.Feet.Y }; float high = sight.Eye.Y - hero.Feet.Y, bend = Math.Clamp(high / 1.66f, .35f, 1), swing = MathF.Sin(hero.Feel.Stride * MathF.PI) * MathF.Min(1, hero.Speed / 3.5f); var parts = new List<Instance>();
        void Bone(Vector3 a, Vector3 b, float wide, float deep) { var along = b - a; float length = along.Length(); along /= length; var x = Vector3.Normalize(right - along * Vector3.Dot(right, along)); var z = Vector3.Cross(x, along); var m = (a + b) / 2; float h = length * .5f + wide * .4f; parts.Add(new(new(x.X * wide, x.Y * wide, x.Z * wide, 0, along.X * h, along.Y * h, along.Z * h, 0, z.X * deep, z.Y * deep, z.Z * deep, 0, m.X, m.Y, m.Z, 1), Vector4.One)); }
        // He himself sees through his own eyes, so he stands a little behind them.
        feet -= ahead * .12f; var hip = feet + new Vector3(0, .92f * bend, 0); var neck = feet + new Vector3(0, 1.48f * bend, 0) + ahead * .06f; Bone(hip, neck, .24f, .17f); Bone(neck + new Vector3(0, .10f, 0), neck + new Vector3(0, .24f, 0), .115f, .125f);
        foreach (int side in (int[])[-1, 1])
        {
            float s = swing * side; var top = hip + right * side * .10f; var knee = top + ahead * (.30f * s + .10f) - new Vector3(0, .42f * bend, 0); var foot = knee + ahead * (.18f * s - .20f * (1 - s)) - new Vector3(0, .42f * bend * (.65f + .35f * MathF.Abs(s)), 0); Bone(top, knee, .095f, .095f); Bone(knee, foot, .07f, .07f);
            var shoulder = neck + right * side * .24f - new Vector3(0, .08f, 0); var elbow = shoulder + right * side * .08f - ahead * (.24f * s) - new Vector3(0, .24f, 0); Bone(shoulder, elbow, .065f, .065f); Bone(elbow, elbow + ahead * .24f + new Vector3(0, .06f, 0), .055f, .055f);
        }
        scene.Batches.Add(new(Limb, [.. parts]) { Passes = RenderPass.Shadow, Id = "runner-shadow" });
    }

    /// <summary>A point of its back, some metres behind the front.</summary>
    private Vector3 Back(Vector3 front, float far, Vector3 way)
    {
        for (int i = _behind.Count - 1; i >= 0; i--) { float step = Length(_behind[i] - front); if (step >= far) return front + Scale(_behind[i] - front, far / step); far -= step; if (step > .01f) way = Scale(_behind[i] - front, 1 / step); front = _behind[i]; }
        return front + Scale(way, far);
    }

    /// <summary>A point of the trail before it. Where that ends, it goes straight on.</summary>
    private Vector3 Ahead(Vector3 front, float far, Vector3 way)
    {
        for (int i = _next; i < _trail.Count; i++) { float step = Length(_trail[i] - front); if (step >= far) return front + Scale(_trail[i] - front, far / step); far -= step; if (step > .3f) way = Scale(_trail[i] - front, 1 / step); front = _trail[i]; }
        return front + Scale(way, far);
    }

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        var front = Vector3.Lerp(_was, Feet, sight.Blend); var ahead = Direction(Yaw, 0); var tail = Scale(ahead, -1); float flow = _flowBefore + (_flow - _flowBefore) * sight.Blend;
        _flesh.Flow = flow; _flesh.Look = new(Eyes, 1 - .55f * world.Air.Dark); _flesh.Pain = new(_pain, _burst); _flesh.Gaze = new(_gaze, Foe ? .95f : .3f); _flesh.Phase = Stares != null ? Phase : null; _flesh.Eyes3 = Stares is { } three ? [Seen(three[0]), Seen(three[1]), Seen(three[2])] : null; _flesh.Begin();
        float went = _wentBefore + (_went - _wentBefore) * sight.Blend; var (rim, way) = _flesh.Pose(d => d < 0 ? Back(front, -d, tail) : Ahead(front, d, ahead), went, Speed, sight.Seconds, Long, Foe ? Gap - 1.2f : 3);
        _flesh.Draw(scene, Id); foreach (var light in _flesh.Glows(rim, way)) sight.Lights.Add(light); if (Lantern > 0) sight.Lights.Add(LocalLight.Point(rim + way * 2.4f + new Vector3(0, .6f, 0), new Vector3(.40f, .80f, .34f) * Lantern * (430 + 90 * MathF.Sin(sight.Seconds * 1.1f) + 45 * MathF.Sin(sight.Seconds * 2.7f)), 36) with { Shadows = true, Scatter = .35f, Specular = .5f });
        if (Foe && _trail.Count > 0 && Gap < 24) Shadow(scene, world, sight, rim, way);
    }
}

/// <summary>
/// An arm that comes out of a hole in the wall and bars a tunnel. While it waits its crack glows and drips, then the arm lashes across, holds, and draws back.
/// Jump over a low one, slide under a high one, go past the tip of one that leaves a gap, and through the slit between two that close on each other. A shot, an axe or fire makes it draw back.
/// </summary>
/// <param name="hole">Where it comes out, and where its tip ends.</param>
internal sealed class Reach(string id, Vector3 hole, Vector3 end, string kind) : Being(id, hole)
{
    public const int Warn = 44, Lash = 12, Stay = 250, Leave = 40;
    /// <summary>How high over the floor it lies, in metres: before the shins, before the chest, and where it only bars one half.</summary>
    public const float Low = .36f, High = 1.42f, Half = 1.05f;
    public string Kind { get; } = kind;
    /// <summary>Where the slit is, as a share of the way from the hole to the end, for the kind "gap".</summary>
    public float Slit { get; init; } = .5f;
    /// <summary>Where two arms that close a tunnel stop, before the slit and behind it. They creep on towards each other.</summary>
    public (Vector3 Near, Vector3 Far) Jaws(float age) { float whole = Exact.Length(End - Hole), wide = 2.1f - .6f * Math.Clamp((age - Warn - Lash) / 150, 0, 1); return (Exact.Lerp(Hole, End, Slit - wide / 2 / whole), Exact.Lerp(Hole, End, Slit + wide / 2 / whole)); }
    public Vector3 Hole { get; } = hole;
    public Vector3 End { get; } = end;
    /// <summary>Ticks since it noticed somebody, or -1 while it waits.</summary>
    public int Age { get; private set; } = -1;
    public override float Tall => .5f;
    public override float Girth => .5f;
    private bool _hit;
    /// <summary>How far across it is, from 0 to 1.</summary>
    public static float Out(float age) => age < Warn ? 0 : age < Warn + Lash ? (age - Warn) / Lash : age < Warn + Lash + Stay ? 1 : Math.Clamp(1 - (age - Warn - Lash - Stay) / Leave, 0, 1);
    public bool Bars => Age >= 0 && Out(Age) > .3f;
    public void Wake(World world) { if (Age >= 0) return; Age = 0; Foe = true; world.Say("reach", Hole, End - Hole, 1, Id, Kind); }
    public override float Hurt(World world, in Hit hit) { if (Age < 0) return 0; Age = Math.Max(Age, Warn + Lash + Stay); world.Say("splash", hit.At, hit.Way, hit.Harm, Id, hit.Kind); return hit.Harm; }

    public override void Tick(World world)
    {
        if (Age < 0) return; Age++; if (Age == Warn) world.Say("lash", Hole, End - Hole, 1, Id, Kind); else if (Age == Warn + Lash + Stay + 1) world.Say("release", End, Hole - End, 1, "it", Kind); if (Age > Warn + Lash + Stay + Leave) { Foe = false; return; }
        var (near, far) = Kind == "gap" ? Jaws(Age) : (End, End); var tip = Exact.Lerp(Hole, near, Out(Age)); Feet = Exact.Lerp(Hole, tip, .6f) - new Vector3(0, .25f, 0); if (_hit || Out(Age) < .2f) return;
        // The player is a pillar from the feet to just above the eyes.
        var hero = world.Hero; var across = End - Hole; float off = (hero.Feet.X - Hole.X) * across.Z - (hero.Feet.Z - Hole.Z) * across.X, was = _off; _off = off; if (Touch(world, Hole, tip) || Kind == "gap" && Touch(world, End, Exact.Lerp(End, far, Out(Age)))) return;
        // It goes past his ear.
        if (was * off < 0 && Exact.Length(hero.Feet - Feet) < 4) world.Say("miss", Exact.Lerp(hero.Eye, tip, .3f), across, 1, "it", Kind);
    }
    private float _off;
    private bool Touch(World world, Vector3 Hole, Vector3 tip)
    {
        var hero = world.Hero; float x = tip.X - Hole.X, z = tip.Z - Hole.Z, t = Math.Clamp(((hero.Feet.X - Hole.X) * x + (hero.Feet.Z - Hole.Z) * z) / MathF.Max(1e-4f, x * x + z * z), 0, 1), ox = Hole.X + x * t - hero.Feet.X, oz = Hole.Z + z * t - hero.Feet.Z, y = Hole.Y + (tip.Y - Hole.Y) * t;
        if (ox * ox + oz * oz > .42f * .42f || hero.Feet.Y > y + .16f || hero.Eye.Y + .08f < y - .18f) return false;
        _hit = true; world.Wound(.14f, new Vector3(hero.Feet.X, y, hero.Feet.Z)); if (world.Role is Flee flee) flee.Stumble(world, 48); world.Say("lash", hero.Eye, End - Hole, 1, "hero", Kind); return true;
    }

    private readonly ShoggothFlesh _flesh = new() { Shape = new(1, 1, 2, 0) };
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (Age >= 0 && !Foe || Vector3.DistanceSquared(Hole, sight.Eye) > 28 * 28) return; float age = Age < 0 ? -1 : Age - 1 + sight.Blend; _flesh.Gaze = new(world.Hero.Eye, 1); _flesh.Slip = Vector3.Normalize(Hole - End) * Vector3.Distance(Hole, End) * Out(age); sight.Lights.AddRange(_flesh.Across(Hole, End, Kind, age, sight.Seconds, sight.Eye, Kind == "gap" ? Jaws(age) : null)); _flesh.Draw(scene, Id);
    }
}
