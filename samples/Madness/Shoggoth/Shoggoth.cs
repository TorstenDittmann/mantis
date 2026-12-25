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
    // What held it back last. Behind fallen rock its arms reach nowhere.
    private string _by = "";
    /// <summary>Something holds it back for some seconds, and for less each time.</summary>
    public void Hold(World world, float seconds, string by)
    {
        int times = _known.GetValueOrDefault(by); _known[by] = times + 1; _by = by; Held = Math.Max(Held, (int)(seconds * 60 * MathF.Pow(.6f, times))); Act("recoil"); world.Say("recoil", Head, default, seconds, Id, by);
    }

    /// <summary>Something else moves it, and it faces the other way of where it comes from.</summary>
    public void Slide(Vector3 at) => Put(at, Yaw);
    /// <summary>It lets go of the trail.</summary>
    public Shoggoth Rest() { Foe = false; _trail.Clear(); _next = 0; Stop(); return this; }

    protected override void Hunt(World world)
    {
        Speed = 0; float gap = 0; var at = Feet; _from = _next; for (int i = _next; i < _trail.Count; i++) { gap += Length(_trail[i] - at); at = _trail[i]; } Gap = gap + Length(world.Hero.Feet - at);
        if (Held > 0) { if (--Held == 0) Act("hunt"); return; }
        var (near, middle, far) = Paces; float pace = Gap < 9 ? near + (middle - near) * Math.Clamp((Gap - 3) / 6, 0, 1) : middle + (far - middle) * Math.Clamp((Gap - 9) / 14, 0, 1), left = pace * World.Dt; Speed = pace; float all = left;
        while (left > 0 && _next < _trail.Count)
        {
            var way = _trail[_next] - Feet; float long_ = Length(way); if (long_ > .01f) Turn(way);
            if (long_ <= left) { Feet = _trail[_next++]; left -= long_; } else { Feet += Scale(way, left / long_); left = 0; }
        }
        _moved = all - left;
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

    private readonly List<Vector3> _behind = []; private float _flow, _flowBefore; private readonly ShoggothFlesh _flesh = new(); private Vector3 _gaze = feet; private float _pain, _burst, _went, _beat;
    // What a tick changes, as it was before, because a screen shows pictures between two ticks. How far it moved along its trail, and from which point of it, and whether its newest place behind it is of this tick.
    private (float Went, float Beat, float Speed, float Gap, float Pain, float Burst, float Phase, Vector3 Gaze, Vector3 Eye, Vector3 Hero) _was = (0, 0, 0, 99, 0, 0, 0, feet, feet, feet); private Vector3 _eye = feet, _hero = feet; private float _moved; private int _from; private bool _fresh;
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
    /// <summary>It is under the open sky, so it has no tunnel that gives it a form, and the sun throws its shadow.</summary>
    public bool Open { get => _flesh.Open; init { _flesh.Open = value; if (value) _flesh.Shape = new(2.7f, 2.0f, 2.3f, 1.8f); } }
    /// <summary>It stretches a feeler over whatever stands between, up to an arm's length before the player's face, opens an eye at its tip, looks at him, and takes it back.</summary>
    public void Feel(World world) { _felt = 1; world.Say("feel", Head, Scale(world.Hero.Eye - Head, 1 / MathF.Max(.1f, Length(world.Hero.Eye - Head))), 1, Id); }
    /// <summary>How many ticks it feels: it comes, it looks, it goes.</summary>
    public const int Comes = 110, Looks = 170, Goes = 80;
    public bool Feels => _felt > 0;
    private int _felt;

    public override void Tick(World world)
    {
        if (_felt > 0 && ++_felt > Comes + Looks + Goes) _felt = 0; if (Doing == "hunt" && _felt > Comes && _felt < Comes + Looks) _felt = Comes + Looks; // It has heard enough.
        _was = (_went, _beat, Speed, Gap, _pain, _burst, Phase, _gaze, _eye, _hero); _moved = 0; base.Tick(world); _went += Length(Feet - At(0)); _beat += (1.1f + .12f * Speed) * World.Dt; (_eye, _hero) = (world.Hero.Eye, world.Hero.Feet); if (_was.Eye == _was.Hero) _was = _was with { Eye = _eye, Hero = _hero }; Pulls(world); _flowBefore = _flow; _flow += (Speed / 2.3f * .45f + (Held > 0 ? .5f : .16f)) * World.Dt; _gaze += (world.Hero.Eye - _gaze) * .12f;
        _pain += ((Held > 0 || Doing is "recoil" or "burst" ? 1 : 0) - _pain) * .09f; for (int i = 0; i < world.Cues.Count; i++) if (world.Cues[i].Name == "burst" && world.Cues[i].Who == Id) _burst = 1; _burst = MathF.Max(_burst * .965f, Glare * Glare * .3f);
        // It has come from somewhere: when it is new here, its body lies straight behind it.
        if (_behind.Count > 0 && Length(At(0) - _behind[^1]) > 3) _behind.Clear();
        if (_behind.Count == 0) { var way = _trail.Count > _from && _moved > 0 ? _trail[_from] - At(0) : default; float far = Length(way); way = far > .3f ? Scale(way, 1 / far) : Direction(Yaw, 0); for (int i = (int)(Long * 2) + 10; i >= 0; i--) _behind.Add(At(0) - Scale(way, i * .5f)); }
        if (_fresh = _behind.Count == 0 || Length(Feet - _behind[^1]) > .5f) { _behind.Add(Feet); if (_behind.Count > Long * 2 + 12) _behind.RemoveAt(0); }
    }

    // Whoever does not look back hears how near it is: its arms strike the rock, twice as often when it is close, and at the end there is its breath.
    private int _gripped, _breath;
    private void Pulls(World world)
    {
        if (!Foe || Held > 0 || Speed < .5f) return; float every = Gap < 6.5f ? 1.15f : 2.3f; int grip = (int)MathF.Floor((_went + 3.6f) / every); if (grip == _gripped) return; _gripped = grip; float near = Math.Clamp(1 - (Gap - 3) / 17, .1f, 1);
        var ahead = Direction(Yaw, 0); world.Say("grip", Feet + Scale(ahead, 2.5f) + new Vector3(0, (grip & 1) * 2.4f + .6f, 0), ahead, near, Id); if (Gap < 5.5f && world.Tick - _breath > 150) { _breath = world.Tick; world.Say("breath", Head, ahead, 1, Id); }
    }

    private static readonly Mesh Limb = Ball(); private readonly Instance[] _shade = new Instance[7];
    private void Shade(Scene scene, Func<float, Vector3> line)
    {
        for (int i = 0; i < _shade.Length; i++) { float t = i / (_shade.Length - 1f), wide = 2.5f * MathF.Sqrt(1.02f - t * t); _shade[i] = new(Matrix4x4.CreateScale(wide, wide * .75f, wide) * Matrix4x4.CreateTranslation(line(-1 - t * (Long - 2)) + new Vector3(0, wide * .7f, 0)), Vector4.One); }
        scene.Batches.Add(new(Limb, _shade) { Passes = RenderPass.Shadow, Id = Id + "-shade" });
    }
    private static Mesh Ball()
    {
        const int rows = 8, round = 12; var points = new List<Vertex>(); var order = new List<uint>();
        for (int i = 0; i <= rows; i++) for (int j = 0; j <= round; j++) { var (s, c) = MathF.SinCos(i * MathF.PI / rows); var (y, x) = MathF.SinCos(j * MathF.Tau / round); var p = new Vector3(s * x, c, s * y); points.Add(new(p, p, Vector4.One, default)); if (i < rows && j < round) { uint a = (uint)(i * (round + 1) + j), b = a + round + 1; order.AddRange([a, a + 1, b, a + 1, b + 1, b]); } }
        return new([.. points], [.. order]);
    }
    /// <summary>Its light comes from high behind the runner and throws his shadow on the floor before him. It is long while the thing is far, and creeps back under his feet as it gets closer.</summary>
    private static void Shadow(Vector3 feet, in Sight sight, Vector3 rim, Vector3 way)
    {
        var from = rim + way * 2.2f + new Vector3(0, 1.1f, 0); var chest = feet + way * 3 + new Vector3(0, .5f, 0); var to = chest - from; float far = to.Length(); if (far < 1.2f || Vector3.Dot(to, way) < 0) return;
        sight.Lights.Add(LocalLight.Spot(from, new Vector3(.56f, .74f, .46f) * ((45 + 7 * far * far) * Math.Clamp(.62f + .6f * Vector3.Dot(sight.Forward, way), .08f, 1)) * Math.Clamp((24 - far) / 8, 0, 1), 60, Vector3.Normalize(to), .35f, .95f) with { Shadows = true, Scatter = .05f, Specular = .06f });
    }

    /// <summary>The eyes of the player for whoever looks at him, also between two ticks.</summary>
    internal static Vector3 Face(World world, in Sight sight) => Vector3.DistanceSquared(sight.Eye, world.Hero.Eye) < 1 ? sight.Eye : world.Hero.Eye;

    /// <summary>A point of its back, some metres behind the front.</summary>
    private Vector3 Back(Vector3 front, float far, Vector3 way)
    {
        for (int i = _behind.Count - (_fresh ? 2 : 1); i >= 0; i--) { float step = Length(_behind[i] - front); if (step >= far) return front + Scale(_behind[i] - front, far / step); far -= step; if (step > .01f) way = Scale(_behind[i] - front, 1 / step); front = _behind[i]; }
        return front + Scale(way, far);
    }

    /// <summary>A point of the trail before it. Where that ends it goes on to whom it follows, and then straight on.</summary>
    private Vector3 Ahead(Vector3 front, int next, Vector3 end, float far, Vector3 way)
    {
        for (int i = next; i <= _trail.Count && _trail.Count > 0; i++) { var to = i < _trail.Count ? _trail[i] : end with { Y = _trail[^1].Y }; float step = Length(to - front); if (step >= far) return front + Scale(to - front, far / step); far -= step; if (step > .3f) way = Scale(to - front, 1 / step); front = to; }
        return front + Scale(way, far);
    }

    /// <summary>Where it is between two ticks. On a trail it goes round the corners and does not cut them.</summary>
    private (Vector3 At, int Next) Front(float blend)
    {
        if (_moved <= 0) return (At(blend), _next); float left = _moved * blend; var at = At(0); int next = _from;
        for (; next < _trail.Count; next++) { float step = Length(_trail[next] - at); if (step > left) return (at + Scale(_trail[next] - at, left / step), next); left -= step; at = _trail[next]; }
        return (at, next);
    }

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        float blend = sight.Blend; var (front, next) = Front(blend); var ahead = Direction(Heading(blend), 0); var hero = Vector3.Lerp(_was.Hero, _hero, blend); float On(float was, float now) => was + (now - was) * blend; var tail = Scale(ahead, -1); float flow = _flowBefore + (_flow - _flowBefore) * sight.Blend;
        _flesh.Flow = flow; _flesh.Look = new(Eyes, 1 - .55f * world.Air.Dark); _flesh.Pain = new(On(_was.Pain, _pain), On(_was.Burst, _burst)); _flesh.Gaze = new(Vector3.Lerp(_was.Gaze, _gaze, blend), Foe || _felt > Comes && _felt < Comes + Looks ? .95f : .3f); _flesh.Phase = Stares != null ? On(_was.Phase, Phase) : null; _flesh.Eyes3 = Stares is { } three ? [Seen(three[0]), Seen(three[1]), Seen(three[2])] : null; _flesh.Begin();
        var (rim, way) = _flesh.Pose(d => d < 0 ? Back(front, -d, tail) : Ahead(front, next, hero, d, ahead), On(_was.Went, _went), On(_was.Speed, Speed), On(_was.Beat, _beat), sight.Seconds, Long, Held > 0 && _by == "rock" ? 0 : Foe ? On(_was.Gap, Gap) - 1.2f : 3); if (Open) Shade(scene, d => d < 0 ? Back(front, -d, tail) : front);
        if (_felt > 0) _flesh.Feeler(rim, Vector3.Lerp(_was.Eye, _eye, blend), Feet.Y, (_felt - 1 + sight.Blend) / 60, sight.Seconds, sight.Lights);
        _flesh.Draw(scene, Id); foreach (var light in _flesh.Glows(rim, way)) sight.Lights.Add(light); if (Lantern > 0) sight.Lights.Add(LocalLight.Point(rim + way * 2.4f + new Vector3(0, .6f, 0), new Vector3(.40f, .80f, .34f) * Lantern * (430 + 90 * MathF.Sin(sight.Seconds * 1.1f) + 45 * MathF.Sin(sight.Seconds * 2.7f)), 36) with { Shadows = true, Scatter = Foe ? .35f : .14f, Specular = .5f });
        if (!Open && Foe && _trail.Count > 0 && Gap < 24) Shadow(hero, sight, rim, way);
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
        if (Age >= 0 && !Foe || Vector3.DistanceSquared(Hole, sight.Eye) > 28 * 28) return; float age = Age < 0 ? -1 : Age - 1 + sight.Blend; _flesh.Gaze = new(Shoggoth.Face(world, sight), 1); _flesh.Slip = Vector3.Normalize(Hole - End) * Vector3.Distance(Hole, End) * Out(age); sight.Lights.AddRange(_flesh.Across(Hole, End, Kind, age, sight.Seconds, sight.Eye, Kind == "gap" ? Jaws(age) : null)); _flesh.Draw(scene, Id);
    }
}
