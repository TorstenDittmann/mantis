using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using MantisProject.Homes;
using MantisProject.Island;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// The morning after the lord, the abbot and the cold guest. Beside the road stands a roof of straw with a mat below it, where one can sleep until it gets light. In the morning something stands on the road that was not there
/// in the evening: a helmet, a broom or a pail. It has served somebody for a long time, and wants to go where it belongs. It comes along behind the hunter, but only as long as nobody looks at it.
/// One hears it, and the dog looks at it. Halfway a second one waits, which is slower. Whoever has no patience takes one of them into both arms, and then the other stays behind.
/// Facts: "hunt.helm", "hunt.broom", "hunt.pail" as for every contract, "ID.came" at its end: both, one, carried or left. "ID.slept" when one has used the mat.
/// </summary>
internal sealed class Morning(int which) : Hunt
{
    private sealed record Kind(string Id, string Title, string After, string From, string To, string Stands, string Says, string Ends, string Sound);
    private static readonly Kind[] Kinds =
    [
        new("helm", "An empty helmet", "lord", "castle", "watch", "A helmet stands on the road. Inside it somebody has written: “Last watch.”", "They have found their post.", "It has found its post. It looks back the way that you came.", "comes-iron"),
        new("broom", "The tenth broom", "tengu", "monastery", "momiji", "A broom stands on the road, and leans on nothing. “Momiji” is cut into its handle.", "In the middle of the street they begin to sweep.", "In the middle of the street it begins to sweep. It leaves out the corners.", "comes-straw"),
        new("pail", "The eleventh pail", "water", "yunomori", "wolves", "A pail stands on the road. It is dry, and into its bottom is burnt: “Wolf shrine.”", "They stand before the shrine in the order in which they are used.", "It stands before the shrine. There is room for something beside it.", "comes-kasa"),
    ];
    private Kind Mine => Kinds[which];
    public override string Id => Mine.Id;
    public override string Title => Mine.Title;
    public override Place Where => Isle.Of(Mine.To);
    public override Step[] Steps => field ??= [new("comes", Along)];
    public override bool LetsGo => false;

    // ---------------------------------------------------------------- the way

    /// <summary>The road from the one place to the other, a point for each metre, from where the straw roof stands to where the thing belongs.</summary>
    private sealed class Lane
    {
        public readonly Vector3[] At; public Vector3 Roof, Out, Half, End, Beside; public float Turn;
        public Lane(Kind k)
        {
            var from = Isle.Of(k.From); var to = Isle.Of(k.To); var all = new List<Vector3>(); var way = Wanderer.Way(from.At, to.At); for (int i = 0; i + 1 < way.Count; i++) { float far = Far(way[i], way[i + 1]); for (float s = 0; s < far; s += 1) all.Add(Ground.On(Mix(way[i], way[i + 1], s / far))); }
            int start = Math.Max(0, all.FindLastIndex(p => Far(p, from.At) < from.Radius + 14)); int end = all.FindIndex(start, p => Far(p, to.At) < 12); At = [.. all.Skip(start).Take((end < 0 ? all.Count : end) - start)];
            Vector3 Side(int i, float off) { i = Math.Clamp(i, 0, At.Length - 3); return Ground.On(At[i] + Scale(Right(Unit(Flat(At[i + 2] - At[i]))), off)); }
            int stands = 6; Roof = Side(stands, 4.1f); Out = Unit(Flat(At[stands] - Roof)); Turn = MathF.Atan2(Out.X, Out.Z); Half = Side(At.Length / 2, 1.5f); float by = to.Kind == "town" ? 1.0f : 1.9f; End = Side(At.Length - 4, by); Beside = Side(At.Length - 5, by);
        }
        public float Find(Vector3 p) { int best = 0; float far = 1e9f; for (int i = 0; i < At.Length; i++) if (Far(At[i], p) is var d && d < far) (best, far) = (i, d); return best; }
        public Vector3 On(float s) => At[Math.Clamp((int)s, 0, At.Length - 1)];
    }
    private static readonly Lazy<Lane>[] Lanes = [.. Kinds.Select(k => new Lazy<Lane>(() => new(k)))];
    private Lane Road => Lanes[which].Value;

    /// <summary>No tree stands on the roof, before it, or where the three of them wait.</summary>
    internal static bool Tended(Vector3 p)
    {
        foreach (var lane in Lanes) { var r = lane.Value; if (MathF.Abs(p.X - r.Roof.X) + MathF.Abs(p.Z - r.Roof.Z) < 16 && (Far(p, r.Roof) < 5.6f || Far(p, r.Roof + Scale(r.Out, 3.5f)) < 6.2f) || Far(p, r.Half) < 3.4f || Far(p, r.End) < 3.8f) return true; } return false;
    }
    internal static bool Trodden(Vector3 p) { foreach (var lane in Lanes) if (Far(p, lane.Value.Roof) < 1.7f) return true; return false; }
    private static bool Over(ProjectGame w, Kind k) => w.Fact("hunt." + k.After) is "killed" or "bound" or "settled";
    private static bool Night(ProjectGame w) => w.Hour is > 17 or < 5.2f;
    /// <summary>Whether its straw roof stands there for somebody.</summary>
    private bool Waits(ProjectGame w) => Over(w, Mine) && w.Fact("hunt." + Id) == "" && w.Fact("hunt.parade") == "" && !Quiet.Here(w);
    public override bool Ready(ProjectGame w) => Waits(w) && w.Hour is >= 5.2f and < 14 && Far(w.Hunter.Feet, Road.On(8)) < 26;

    // ---------------------------------------------------------------- what comes along

    /// <summary>What one does while it runs, for <see cref="Goals"/>. Whoever goes another way is not called back.</summary>
    internal Goal? Next(ProjectGame w) => Of(w) is var n && Far(w.Hunter.Feet, n.Big.Feet) < 45 ? n.Met == 0 ? new(Id + ".look", "Look at what stands on the road", n.Big.Feet + new Vector3(0, .5f, 0)) : new(Id + ".walk", "Go on to " + Goals.Named(Isle.Of(Mine.To)) + ". It comes along while you do not look", Road.End) { Place = Mine.To } : null;

    /// <summary>One of them. It follows in the steps of the hunter, and lies still as soon as somebody looks.</summary>
    internal sealed class Follower
    {
        public Vector3 Feet, Before, Ahead = new(0, 0, 1); public float Went, WentBefore, Up, UpBefore; public bool Comes, Home; public int Still, Shy, Seen; public float Pace = 2.7f, Keeps = 2.7f; public int Trail;
    }
    internal sealed class Now { public readonly Follower Big = new(), Small = new() { Pace = 1.75f, Keeps = 4.3f }; public readonly List<Vector3> Steps = []; public int Ticks, Met, Joins, Away, Goes = -1, Looks, Stuck, Aside; public bool Carried, Laid; public Vector3 Was; }
    private readonly ConditionalWeakTable<ProjectGame, Now> _games = [];
    internal Now Of(ProjectGame w) => _games.GetValue(w, _ => new());
    public override void Clear(ProjectGame w) { base.Clear(w); _games.Remove(w); w.Dog.Leave(); }

    private IEnumerable<Func<bool>> Along(ProjectGame w)
    {
        var n = Of(w); var r = Road; n.Big.Feet = n.Big.Before = r.On(11); n.Big.Ahead = Unit(Flat(r.On(16) - r.On(11))); n.Small.Feet = n.Small.Before = r.Half; n.Small.Ahead = Unit(Flat(r.On(r.At.Length / 2 + 3) - r.Half)); w.Dog.Visit(n.Big.Feet - Scale(n.Big.Ahead, 1.1f), n.Big.Feet);
        yield return () => Far(w.Hunter.Feet, n.Big.Feet) < 6; w.Tell(Mine.Stands, 380); Heard.Tell(w, Mine.To, which switch { 0 => "“Last watch.”\nWritten in a helmet", 1 => "“Momiji.”\nCut into a broom", _ => "“Wolf shrine.”\nBurnt into a pail" }); n.Met = 1;
        yield return () => Far(w.Hunter.Feet, n.Big.Feet) > 3.6f || n.Carried; w.Dog.Leave(); n.Big.Comes = true;
        yield return () => n.Goes > 330 || n.Laid && n.Goes > 60 || n.Away > 60 * 75;
        string end = n.Goes < 0 ? "left" : n.Laid ? "carried" : n.Small.Home ? "both" : "one"; w.Facts[Id + ".came"] = end; if (end == "both") { w.Charms++; w.Cue("paper", n.Big.Feet, .6f); } if (end == "carried") Town.Pay(w, 15);
        if (end != "left") w.Tell(end switch { "both" => Mine.Says + " Between them lies a paper charm.", "one" => Mine.Ends, _ => "It stays where you put it, like any other thing. Somebody has left fifteen mon for the trouble." }, 420);
        w.Finish(Verdict.None);
    }

    /// <summary>Whether it stands before the eyes of the hunter, with a hand's breadth beyond the edge of the picture.</summary>
    private static bool Looked(ProjectGame w, Vector3 at) { var to = Flat(at - w.Hunter.Feet); float far = Length(to); return far < 45 && (far < .6f || Dot(Unit(to), Unit(Flat(w.Hunter.Ahead))) > .42f); }

    public override void Tick(ProjectGame w)
    {
        var n = Of(w); n.Ticks++; var h = w.Hunter; var r = Road; foreach (var f in (Follower[])[n.Big, n.Small]) (f.Before, f.WentBefore, f.UpBefore) = (f.Feet, f.Went, f.Up);
        if (n.Steps.Count == 0 || Far(n.Steps[^1], h.Feet) > .3f) n.Steps.Add(h.Feet); if (n.Met == 0) return;
        if (n.Carried) { n.Big.Feet = h.Feet + Scale(Unit(Flat(h.Ahead)), .5f) + new Vector3(0, .86f, 0); n.Big.Ahead = Unit(Flat(h.Ahead)); }
        n.Away = Far(h.Feet, n.Big.Feet) > 60 && n.Goes < 0 ? n.Away + (Far(h.Feet, Isle.Of("hermit").At) < 90 ? 60 : 1) : 0; // Up at the hut nothing keeps one waiting.
        // Where they belong nobody has to look away any more.
        if (n.Goes < 0 && !n.Carried && Far(h.Feet, r.End) < 9 && Far(n.Big.Feet, h.Feet) < 14) { n.Goes = 0; w.Dog.Visit(r.End + Scale(Unit(Flat(h.Feet - r.End)), 2.6f), r.End); }
        if (n.Goes >= 0) { n.Goes++; if (n.Laid) return; Hops(w, n.Big, r.End, 2.4f); if (n.Small.Comes && Far(n.Small.Feet, r.End) < 26) { if (n.Goes > 50) Hops(w, n.Small, r.Beside, 2.6f); if (!n.Small.Home) n.Goes = Math.Min(n.Goes, 300); } return; }
        // The first one stops at the second, and does not go on alone.
        if (!n.Carried && !n.Small.Comes && Far(n.Big.Feet, n.Small.Feet) < 4.2f && (n.Joins > 0 || !Looked(w, n.Big.Feet))) { if (n.Joins++ == 0) w.Cue(Mine.Sound, n.Small.Feet, .5f); if (n.Joins < 90 || Looked(w, n.Small.Feet)) return; n.Small.Comes = true; n.Small.Trail = Nearest(n, n.Small.Feet); }
        if (!n.Carried) Follows(w, n, n.Big); Follows(w, n, n.Small);
    }
    private static int Nearest(Now n, Vector3 at) { int best = 0; float far = 1e9f; for (int i = 0; i < n.Steps.Count; i++) if (Far(n.Steps[i], at) is var d && d <= far) (best, far) = (i, d); return best; }
    private void Follows(ProjectGame w, Now n, Follower f)
    {
        if (!f.Comes) return; var h = w.Hunter; float far = Far(f.Feet, h.Feet); bool looks = Looked(w, f.Feet);
        if (looks) { if (f.Seen == 0 && f.Still < 20 && far < 14) f.Shy++; f.Seen++; f.Still++; f.Up += (0 - f.Up) * .5f; return; }
        // Whoever has been caught moving waits a little before it dares again, and each time a little longer.
        if (f.Seen > 0) { f.Seen = 0; f.Still = -Math.Min(200, 24 + 22 * f.Shy); } if (f.Still < 0) { f.Still++; f.Up = 0; if (f.Still == 0) f.Trail = Nearest(n, f.Feet); return; }
        if (far > 24) { f.Still++; f.Up = 0; if (n.Ticks % 200 == 0) w.Cue(Mine.Sound, f.Feet, .9f); return; }
        if (far < f.Keeps) { f.Still++; f.Up *= .7f; return; }
        f.Trail = Math.Clamp(f.Trail, 0, n.Steps.Count - 1); while (f.Trail < n.Steps.Count - 1 && Far(n.Steps[f.Trail], f.Feet) < .35f) f.Trail++; f.Still = 0; Hop(w, f, n.Steps[f.Trail], f.Pace);
    }
    private void Hops(ProjectGame w, Follower f, Vector3 to, float pace) { if (f.Home) { f.Up *= .6f; f.Ahead = Turn(f.Ahead, Scale(Unit(Flat(Road.On(Road.At.Length - 12) - f.Feet)), 1), .06f); return; } Hop(w, f, to, pace); if (Far(f.Feet, to) < .12f) f.Home = true; }
    private void Hop(ProjectGame w, Follower f, Vector3 to, float pace)
    {
        var way = Flat(to - f.Feet); float far = Length(way), step = Math.Min(far, pace / 60); if (far < .02f) return; f.Ahead = Turn(f.Ahead, Unit(way), .16f); f.Feet = Ground.On(f.Feet + Scale(Unit(way), step)); float was = f.Went; f.Went += step / (pace > 2 ? 1.25f : .62f); f.Up = MathF.Abs(MathF.Sin(f.Went * MathF.PI));
        if ((int)was != (int)f.Went) w.Cue(Mine.Sound, f.Feet, f.Pace > 2 ? .75f : .45f);
    }

    public override IEnumerable<Handle> Handles(ProjectGame w)
    {
        var n = Of(w); if (n.Met == 0 || n.Goes >= 0) yield break;
        if (!n.Carried) yield return new(Id + ".carry", n.Big.Feet + new Vector3(0, .3f, 0), "Take it into both arms", g => { var m = Of(g); m.Carried = true; m.Small.Comes = false; g.Cue("wood", g.Hunter.Eyes, .5f); }) { Reach = 3.0f };
        else if (Far(w.Hunter.Feet, Road.End) < 5) yield return new(Id + ".lay", Road.End + new Vector3(0, .4f, 0), "Put it down", g => { var m = Of(g); m.Carried = false; m.Laid = true; m.Goes = 0; (m.Big.Feet, m.Big.Before, m.Big.Ahead) = (Road.End, Road.End, Scale(Road.Out, -1)); g.Cue("wood", Road.End, .7f); }) { Reach = 3.4f };
    }

    // ---------------------------------------------------------------- the mat, asked of the place

    private sealed class Sleep { public int T = -1; }
    private static readonly ConditionalWeakTable<ProjectGame, Sleep> Slept = [];
    private static Morning[] Each => field ??= [.. Hunt.All.OfType<Morning>()];
    internal static void Forget(ProjectGame w) { Slept.Remove(w); foreach (var m in Each) m._games.Remove(w); }
    private const int Shut = 80, Dark = 50;
    internal static IEnumerable<Handle> Mats(ProjectGame w)
    {
        if (w.Running != null || w.Rival != null || !Night(w)) yield break;
        foreach (var m in Each) if (m.Waits(w) && Far(w.Hunter.Feet, m.Road.Roof) < 6) yield return new(m.Id + ".sleep", m.Road.Roof + new Vector3(0, .35f, 0), "Sleep until it gets light", g => { Slept.GetValue(g, _ => new()).T = 0; g.Cue("cloth", g.Hunter.Eyes, .6f); g.Facts[m.Id + ".slept"] = "1"; }) { Reach = 2.8f };
    }
    internal static void Step(ProjectGame w)
    {
        if (!Slept.TryGetValue(w, out var s) || s.T < 0) return; if (w.Rival != null) { s.T = -1; return; }
        if (++s.T <= Shut + Dark) w.Hunter.Feet = w.Hunter.FeetBefore; if (s.T == Shut + 10) { w.Hour = 6.1f; w.Hunter.Health = 100; w.Hunter.Lamp.Lit = false; w.Facts["slept"] = "1"; if (Each.MinBy(m => Far(m.Road.Roof, w.Hunter.Feet)) is { } near) w.Hunter.Face(near.Road.On(11)); } if (s.T > Shut * 2 + Dark) s.T = -1;
    }
    internal static float Lid(ProjectGame w, float blend) { if (!Slept.TryGetValue(w, out var s) || s.T < 0) return 0; float t = s.T - 1 + blend; return Easing.Smooth(t / Shut) * Easing.Smooth((Shut * 2 + Dark - t) / Shut); }
    /// <summary>"morning:helm:mat" at the straw roof, "road" where it stands, "half" shortly before the second one, "end" where they belong.</summary>
    internal static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        var m = Each.FirstOrDefault(x => words.Contains(x.Id)) ?? Each[0]; w.Facts["hunt." + m.Mine.After] = "settled"; foreach (string f in (string[])["hunt.ape", "hunt.mill"]) w.Facts.TryAdd(f, "settled"); foreach (string f in (string[])["hunt.wake", "hunt.home", "hunt.roads"]) w.Facts.TryAdd(f, "none"); var r = m.Road;
        if (words.Contains("both") || words.Contains("one")) { w.Facts["hunt." + m.Id] = "none"; w.Facts[m.Id + ".came"] = words.Contains("both") ? "both" : "one"; var by = r.On(r.At.Length - 9); return (by, Math.Atan2(by.X - r.End.X, by.Z - r.End.Z)); }
        var (at, to) = words.Contains("mat") ? (r.On(2), r.Roof) : words.Contains("half") ? (r.On(r.At.Length / 2 - 9), r.Half) : words.Contains("end") ? (r.On(r.At.Length - 14), r.End) : (r.On(6), r.On(11)); return (at, Math.Atan2(at.X - to.X, at.Z - to.Z));
    }

    // ---------------------------------------------------------------- the picture

    private static readonly Vector3 Gold = new(2.3f, 1.35f, .32f);
    /// <summary>A bowl with ribs, a neck of three plates, a brim, and a half moon that is larger than it has to be. What one takes for its shadow is somebody.</summary>
    private static void Helm(Maker m, float size, bool crest)
    {
        var iron = new Vector3(1.0f, 1.25f, 1.9f); m.At = Matrix4x4.CreateScale(size);
        m.Sheet(Looks.Iron, (u, v) => { float a = u * MathF.Tau, t = v * 1.45f, r = .205f * MathF.Sin(t) * (1 + .035f * MathF.Max(0, MathF.Cos(a * 9))); return new(MathF.Sin(a) * r, .235f + .20f * MathF.Cos(t), MathF.Cos(a) * r * 1.1f); }, 36, 7, Vector3.UnitY, (u, v) => new(u, v * .3f), (u, _) => new(iron * (MathF.Cos(u * MathF.Tau * 9) > .7f ? 1.6f : 1), 1));
        for (int k = 0; k < 3; k++) { int row = k; m.Sheet(Looks.Bar, (u, v) => { float a = .62f + u * (MathF.Tau - 1.24f), r = .215f + .035f * row + .034f * v; return new(MathF.Sin(a) * r, .262f - .066f * row - .088f * v, MathF.Cos(a) * r * 1.06f); }, 20, 1, Vector3.UnitY, (u, v) => new(u, v * .07f), (_, v) => new(v > .5f ? new Vector3(2.2f, 2.2f, 2.2f) : new Vector3(1.1f, 1, 1), 1)); }
        m.Sheet(Looks.Bar, (u, v) => { float a = (u - .5f) * 1.7f, r = .21f + .13f * v * (1 - .5f * MathF.Pow(MathF.Abs(u * 2 - 1), 3)); return new(MathF.Sin(a) * r, .262f - .045f * v, MathF.Cos(a) * r * 1.1f); }, 12, 2, Vector3.UnitY, (u, v) => new(u * .4f, v * .1f), (_, v) => new(v > .7f ? new Vector3(2.2f, 2.2f, 2.2f) : new Vector3(1.1f, 1, 1), 1));
        if (crest) foreach (int s in (int[])[1, -1]) m.Tube(Looks.Rubbed, [.. Enumerable.Range(0, 8).Select(i => { float a = i / 7f * 1.25f; return new Vector3(s * .27f * MathF.Sin(a * 1.25f), .30f + .42f * (1 - MathF.Cos(a)) + .02f, .235f - .03f * i / 7f); })], u => .040f * (1 - .80f * u), Gold, 6);
        // Its knot of red cord below the chin.
        m.Tube(Looks.Thread, [new(-.17f, .19f, .13f), new(-.08f, .10f, .20f), new(0, .075f, .22f), new(.08f, .10f, .20f), new(.17f, .19f, .13f)], _ => .012f, new(1.5f, .22f, .14f), 5);
    }
    private static void Broom(Maker m, float size)
    {
        m.At = Matrix4x4.CreateScale(size); m.Tube(Looks.Bamboo, [new(0, .30f, 0), new(.015f, .85f, 0), new(-.01f, 1.42f, 0)], u => .021f - .003f * u, new(1.15f, .95f, .55f), 7, null, 0, true);
        for (int i = 0; i < 13; i++) { float a = i * 2.4f, r = .035f + .012f * (i % 3), out_ = .15f + .07f * Maker.Dice(i, 6101); var foot = new Vector3(MathF.Sin(a) * out_, .005f, MathF.Cos(a) * out_ * .62f); m.Tube(Looks.Straw, [new(MathF.Sin(a) * r * .5f, .52f, MathF.Cos(a) * r * .5f), new(MathF.Sin(a) * r * 1.6f, .30f, MathF.Cos(a) * r * 1.3f), foot], u => .030f * (1 - .55f * u), Vector3.Lerp(new(1.3f, .86f, .40f), new(.95f, .55f, .25f), Maker.Dice(i, 6102)), 5); }
        foreach (float y in (float[])[.36f, .46f]) m.Tube(Looks.Thread, [.. Enumerable.Range(0, 11).Select(i => new Vector3(MathF.Sin(i * MathF.Tau / 10) * (.115f - .10f * (y - .30f)), y, MathF.Cos(i * MathF.Tau / 10) * (.10f - .10f * (y - .30f))))], _ => .011f, new(1.5f, .22f, .14f), 4);
    }
    private static void Pail(Maker m)
    {
        for (int i = 0; i < 14; i++) { float a = i * MathF.Tau / 14; m.Box(Looks.Rubbed, new(.076f, .30f + (i is 0 or 7 ? .19f : .012f * (i % 3)), .020f), Matrix4x4.CreateTranslation(0, .165f + (i is 0 or 7 ? .095f : 0), .165f) * Matrix4x4.CreateRotationY(a), Vector3.Lerp(new(1.45f, .98f, .55f), new(1.05f, .62f, .34f), Maker.Dice(i, 6110)), .005f); }
        m.Turned(Looks.Rubbed, new(0, .04f, 0), (Vector2[])[new(0, 0), new(.16f, 0), new(.16f, .02f), new(0, .02f)], new(.7f, .45f, .30f), 14);
        foreach (float y in (float[])[.09f, .25f]) m.Tube(Looks.Bamboo, [.. Enumerable.Range(0, 17).Select(i => new Vector3(MathF.Sin(i * MathF.Tau / 16) * .180f, y, MathF.Cos(i * MathF.Tau / 16) * .180f))], _ => .014f, new(1.1f, .95f, .40f), 5);
        m.Tube(Looks.Rubbed, [new(0, .455f, -.20f), new(0, .47f, 0), new(0, .455f, .20f)], _ => .017f, new(.9f, .50f, .28f), 6, null, 0, true);
    }
    private static void Scoop(Maker m)
    {
        m.Turned(Looks.Rubbed, new(0, .005f, 0), (Vector2[])[new(0, 0), new(.075f, 0), new(.085f, .115f), new(.072f, .115f), new(.064f, .02f), new(0, .02f)], new(1.4f, .92f, .52f), 14); m.Tube(Looks.Bamboo, [new(0, .06f, -.07f), new(.01f, .36f, -.15f), new(0, .62f, -.24f)], u => .013f, new(1.15f, .95f, .50f), 6, null, 0, true);
        m.Tube(Looks.Thread, [.. Enumerable.Range(0, 11).Select(i => new Vector3(MathF.Sin(i * MathF.Tau / 10) * .084f, .085f, MathF.Cos(i * MathF.Tau / 10) * .084f))], _ => .007f, new(1.5f, .22f, .14f), 4);
    }
    private static readonly House[] Shapes =
    [
        new("morning-helm", (m, _, _) => Helm(m, 1.65f, true), .5f), new("morning-helm-small", (m, _, _) => Helm(m, 1.0f, false), .4f), new("morning-broom", (m, _, _) => Broom(m, 1), .8f), new("morning-broom-small", (m, _, _) => Broom(m, .52f), .5f),
        new("morning-pail", (m, _, _) => Pail(m), .5f), new("morning-scoop", (m, _, _) => Scoop(m), .5f),
    ];
    /// <summary>Two small feet in straw sandals. One only sees them where nobody has to look away any more.</summary>
    private static readonly House Foot = new("morning-foot", (m, _, _) => { m.Box(Looks.Straw, new(.075f, .018f, .15f), new Vector3(0, .009f, .02f), new(1.2f, .85f, .45f)); m.Tube(Looks.Rubbed, [new(0, .035f, .07f), new(0, .045f, 0), new(0, .17f, -.03f)], u => .030f - .010f * u, new(1.25f, .80f, .58f), 6, null, 0, true); m.Tube(Looks.Thread, [new(-.03f, .02f, .03f), new(0, .06f, .06f), new(.03f, .02f, .03f)], _ => .008f, new(1.5f, .22f, .14f), 4); }, .3f);
    /// <summary>Four thin poles, a slanted roof of straw to the road, a mat, and a bundle for the head.</summary>
    internal static readonly House Hut = new("morning-hut", (m, _, _) =>
    {
        foreach (float x in (float[])[-1.05f, 1.05f]) { m.Tube(Looks.Rubbed, [new(x, -.3f, .80f), new(x * .98f, 1.75f, .84f)], _ => .045f, new(.95f, .60f, .38f), 6); m.Tube(Looks.Rubbed, [new(x * 1.02f, -.3f, -1.05f), new(x, .72f, -1.08f)], _ => .045f, new(.85f, .52f, .34f), 6); m.Tube(Looks.Rubbed, [new(x, .60f, -1.35f), new(x, 1.86f, 1.12f)], _ => .035f, new(.95f, .60f, .38f), 5); }
        m.Tube(Looks.Rubbed, [new(-1.3f, 1.72f, .84f), new(1.3f, 1.76f, .84f)], _ => .04f, new(.95f, .60f, .38f), 6);
        for (int k = 0; k < 4; k++) { int row = k; m.Sheet(Looks.Straw, (u, v) => { float s = (row + v * 1.35f) / 4, fray = v > .9f ? .10f * Maker.Dice((int)(u * 28), (uint)(6120 + row)) : 0; return new((u - .5f) * (2.75f - .12f * row), 1.98f - 1.42f * s - .09f * v + .06f * (3 - row) * .3f + .05f * MathF.Sin(u * 9 + row), 1.28f - 2.75f * s - fray); }, 28, 2, Vector3.UnitY, (u, v) => new(u * 2.6f, v * .7f), (u, v) => new(Vector3.Lerp(new(1.45f, 1.02f, .52f), new(.95f, .60f, .32f), .55f * v + .45f * Maker.Dice((int)(u * 28), (uint)(6130 + row))), 1)); }
        m.Box(Looks.Tatami, new(1.75f, .05f, .82f), new Vector3(0, .06f, -.10f), new(1.05f, 1.05f, .70f)); m.Box(Looks.Dyed, new(1.0f, .06f, .74f), new Vector3(.32f, .115f, -.10f), new(.9f, .9f, .9f), .02f); m.Tube(Looks.Indigo, [new(-.68f, .15f, -.36f), new(-.68f, .16f, .16f)], _ => .085f, new(2.2f, 2.6f, 3.4f), 8, null, 0, true);
        for (int i = 0; i < 7; i++) { float a = i * MathF.Tau / 7; m.Stone(Looks.Field, new(1.25f + .20f * MathF.Sin(a), .04f, 1.55f + .20f * MathF.Cos(a)), new(.085f, .07f, .075f), i, .7f, new(.75f, .70f, .85f), 5); }
        m.Turned(Looks.Ember, new(1.25f, .015f, 1.55f), (Vector2[])[new(0, .05f), new(.07f, .04f), new(.13f, 0)], null, 8);
    }, 2.2f);

    private static void Show(Canvas canvas, House shape, Follower f, float tilt, bool feet)
    {
        float up = float.Lerp(f.UpBefore, f.Up, canvas.Blend), went = float.Lerp(f.WentBefore, f.Went, canvas.Blend); var at = canvas.Between(f.Before, f.Feet); float yaw = MathF.Atan2(f.Ahead.X, f.Ahead.Z), legs = feet ? .10f : 0, sway = up * .16f * ((int)went % 2 == 0 ? 1 : -1);
        shape.Draw(canvas, Matrix4x4.CreateRotationZ(sway) * Matrix4x4.CreateRotationX(tilt + .10f * up) * Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(at + new Vector3(0, legs + .17f * up, 0)), moves: true);
        if (feet) foreach (int s in (int[])[1, -1]) Foot.Draw(canvas, Matrix4x4.CreateTranslation(s * .085f, 0, 0) * Matrix4x4.CreateRotationX(.7f * up * s * ((int)went % 2 == 0 ? 1 : -1)) * Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(at + new Vector3(0, .14f * up, 0)), moves: true, copy: s);
    }
    public override void Draw(ProjectGame w, Canvas canvas)
    {
        var n = Of(w); if (n.Big.Feet == default) return; bool goes = n.Goes >= 0 && !n.Laid; Show(canvas, Shapes[which * 2], n.Big, 0, goes); if (!(n.Carried || n.Laid) || Far(canvas.Eye, n.Small.Feet) < 90) Show(canvas, Shapes[which * 2 + 1], n.Small, 0, goes && n.Small.Comes && n.Goes > 50);
    }
    /// <summary>The straw roof while it waits for somebody, and those who have arrived.</summary>
    internal static void Draw(Canvas canvas, ProjectGame w)
    {
        foreach (var m in Each)
        {
            if (!Over(w, m.Mine)) continue; var r = m.Road; bool runs = w.Running == m; string came = w.Fact(m.Id + ".came");
            if ((m.Waits(w) || runs) && canvas.Sees(r.Roof, 3, 130)) { Hut.Draw(canvas, Matrix4x4.CreateRotationY(r.Turn) * Matrix4x4.CreateTranslation(r.Roof)); if (Night(w)) canvas.Lights.Add(Mantis.Rendering.LocalLight.Point(Vector3.Transform(new(1.25f, .30f, 1.55f), Matrix4x4.CreateRotationY(r.Turn)) + r.Roof, new Vector3(1, .40f, .12f) * (1.5f * Skies.Candle.Flicker(canvas.Time + which_(m))), 9) with { Scatter = .15f }); }
            if (came is "" or "left" || runs || !canvas.Sees(r.End, 2, 110)) continue; float yaw = MathF.Atan2(-r.Out.X, -r.Out.Z); int k = Array.IndexOf(Kinds, m.Mine) * 2; Shapes[k].Draw(canvas, Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(r.End)); if (came == "both") Shapes[k + 1].Draw(canvas, Matrix4x4.CreateRotationY(yaw + .3f) * Matrix4x4.CreateTranslation(r.Beside));
        }
    }
    private static float which_(Morning m) => Array.IndexOf(Each, m) * 3.1f;

    /// <summary>For the checks: how far it has come, and where the two of them are.</summary>
    internal string Spots() { var r = Road; string E(Vector3 e, Vector3 t) => FormattableString.Invariant($"{e.X:0.00},{e.Y:0.00},{e.Z:0.00}:{t.X:0.00},{t.Y:0.00},{t.Z:0.00}:62"); var side = Right(r.Out); var up = new Vector3(0, 1.6f, 0); var a = Unit(Flat(r.On(14) - r.On(11))); var b = Unit(Flat(r.End - r.On(r.At.Length - 12))); return $"{Id} hut {E(r.Roof + Scale(r.Out, 5.5f) + Scale(side, 2.2f) + up, r.Roof + up * .5f)}\n{Id} big {E(r.On(11) - Scale(a, 2.6f) + Scale(Right(a), .8f) + up, r.On(11) + up * .25f)}\n{Id} end {E(r.End - Scale(b, 3.4f) + up, r.End + up * .25f)}"; }
    internal string Tells(ProjectGame w) { var n = Of(w); return $"{Road.Find(w.Hunter.Feet):0} of {Road.At.Length} m, first {Far(n.Big.Feet, w.Hunter.Feet):0.0} m {(n.Big.Comes ? "comes" : "stands")}, seen {n.Big.Shy}, second {Far(n.Small.Feet, w.Hunter.Feet):0.0} m {(n.Small.Comes ? "comes" : "waits")}, seen {n.Small.Shy}, end {n.Goes}"; }

    // ---------------------------------------------------------------- the pilot

    /// <summary>A good player walks slowly and only listens. A middling one looks round again and again. One without any skill takes it into both arms.</summary>
    public override PlayerCommand Guide(ProjectGame w, SeededRandom random, float skill)
    {
        var n = Of(w); var h = w.Hunter; var r = Road; if (n.Big.Feet == default) return default;
        PlayerCommand Look(Vector3 at, PlayerCommand c) { var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); return c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * .16, -.12, .12), LookY = Math.Clamp((pitch - h.Pitch) * .16, -.12, .12) }; }
        PlayerCommand Walk(Vector3 to, bool run) { n.Stuck = Far(n.Was, h.Feet) < .012f ? n.Stuck + 1 : Math.Max(0, n.Stuck - 1); n.Was = h.Feet; if (n.Stuck > 25) { n.Stuck = 0; n.Aside = random.Chance(.5f) ? 40 : -40; } double side = Math.Sign(n.Aside); n.Aside -= Math.Sign(n.Aside); return Look(to with { Y = h.Eyes.Y - .3f }, new(MoveX: side, MoveY: Dot(Unit(Flat(to - h.Feet)), h.Ahead) > .7f ? 1 : 0, Held: run ? Sprint : None)); }
        PlayerCommand Use_(string id, Vector3 at) => Far(at, h.Feet) > (n.Ticks % 600 < 300 ? 1.8f : 1.0f) ? Walk(at, false) : Look(at, w.Offer?.Id == id && w.Tick % 24 == 0 ? new(Held: Interact, Pressed: Interact) : default);
        float s = r.Find(h.Feet); if (n.Met == 0) return Walk(n.Big.Feet, false); if (skill < .3f && !n.Carried && n.Goes < 0) return Use_(Id + ".carry", n.Big.Feet + new Vector3(0, .3f, 0)); if (n.Goes >= 0) return Look(r.End + new Vector3(0, .5f, 0), default);
        if (n.Carried) return Far(h.Feet, r.End) < 4 ? Use_(Id + ".lay", r.End + new Vector3(0, .4f, 0)) : Walk(r.On(s + 3), false);
        // It looks round for a moment, and then on again.
        if (skill < .8f && n.Ticks % 700 > 640) return Look(n.Big.Feet, default); var last = n.Small.Comes ? n.Small : n.Big; bool waits = Far(last.Feet, h.Feet) > (skill > .7f ? 8 : 15) || n.Joins > 0 && !n.Small.Comes; if (Far(last.Feet, h.Feet) > 23) return Walk(last.Feet, false); var on = Look(r.On(s + 3) with { Y = h.Eyes.Y - .3f }, default); return waits ? on : Far(h.Feet, r.End) < 6 ? on : Walk(r.On(s + 3), false);
    }
}
