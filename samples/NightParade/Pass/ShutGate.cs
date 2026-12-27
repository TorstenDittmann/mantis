using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static MantisProject.Homes.Things;
using static System.MathF;

namespace MantisProject.Pass;

/// <summary>
/// The shut gate. The wall beside it fell down long ago and everybody walks round, but the guard still asks for the word. He says that he has forgotten it. It is cut into the shaft
/// of his spear, and he has wound a red thread over it: forty men once stood here for half a day with the right word, and he thought that they meant the weather.
/// Points are metres along the wall (X, north) and along the road (Z, east, where one comes from), from the middle of the gate.
/// </summary>
internal static class ShutGate
{
    private static readonly Vector3 Middle = Ground.On(Isle.Of("gatehouse").At);
    private const float Turn = 1.663f; private static readonly (float S, float C) Way_ = (Sin(Turn), Cos(Turn));
    private static readonly Matrix4x4 Place = Matrix4x4.CreateRotationY(Turn) * Matrix4x4.CreateTranslation(Middle);
    /// <summary>A point on the land, in the world and seen from the middle.</summary>
    public static Vector3 On(float x, float z, float up = 0) => Ground.On(Middle + new Vector3(x * Way_.C + z * Way_.S, 0, -x * Way_.S + z * Way_.C), up);
    private static Vector3 On(Vector2 p, float up = 0) => On(p.X, p.Y, up);
    private static Vector3 L(float x, float z, float up = 0) => new(x, On(x, z).Y - Middle.Y + up, z);
    private static Vector3 Out(float x, float y, float z) => Vector3.TransformNormal(new(x, y, z), Place);
    internal static Vector2 In(Vector3 p) { p -= Middle; return new(p.X * Way_.C - p.Z * Way_.S, p.X * Way_.S + p.Z * Way_.C); }
    private static float Dice(int k, uint s = 0) => Maker.Dice(k, 2300 + s); private static float Smooth(float a, float b, float x) => Snow.Smooth(a, b, x);

    private const float Half = 1.72f, High = 3.02f, North = 16.4f, South = -17.2f, FellFrom = -8.0f, FellTo = -12.8f;
    /// <summary>How everybody goes round it, from the road to the road.</summary>
    private static readonly Vector2[] Round = [new(1.0f, 11.5f), new(-1.6f, 8.6f), new(-5.4f, 5.6f), new(-9.0f, 2.7f), new(-10.4f, 0), new(-9.2f, -2.9f), new(-5.6f, -6.3f), new(-2.0f, -9.3f), new(-.5f, -12.2f)];
    /// <summary>The road with the way round the gate in it, for whoever walks along it.</summary>
    internal static IEnumerable<Vector3> Past(IEnumerable<Vector3> road)
    {
        bool been = false; foreach (var p in road) { if (Vector2.Distance(new(p.X, p.Z), new(Middle.X, Middle.Z)) > 11) { yield return p; continue; } if (been) continue; been = true; foreach (var q in Round) yield return On(q); }
    }
    /// <summary>What lies between two points on the two sides of the wall, or nothing if both are on the same side.</summary>
    internal static Vector3[] Around(Vector3 from, Vector3 to)
    {
        Vector2 a = In(from), b = In(to); if (a.Y > 0 == b.Y > 0) return []; float x = a.X + (b.X - a.X) * a.Y / (a.Y - b.Y); if (Abs(x) > 24) return [];
        var way = a.Y > 0 ? Round : [.. Round.Reverse()]; int near = Enumerable.Range(0, way.Length).Where(i => way[i].Y * a.Y > 0).MinBy(i => Vector2.Distance(way[i], a)); return [.. way.Skip(near).Select(p => On(p))];
    }
    /// <summary>For a marker: the next point of the way round while one stands before the shut gate and the goal lies behind it. Nothing otherwise.</summary>
    internal static Vector3? Detour(ProjectGame w, Vector3 goal)
    {
        var from = w.Hunter.Feet; if (Open(w) || Exact.Far(from, Middle) > 24) return null; Vector2 a = In(from), b = In(goal); if (a.Y > 0 == b.Y > 0) return null; var way = a.Y > 0 ? Round : [.. Round.Reverse()];
        int near = Enumerable.Range(0, way.Length).Where(i => way[i].Y * a.Y >= 0).MinBy(i => Vector2.Distance(way[i], a)); if (Vector2.Distance(way[near], a) < 3.2f) near++; return On(way[Math.Min(near, way.Length - 1)], .6f);
    }
    private static readonly Curve Path = Curve.Through([.. Round.Select(p => new Vector3(p.X, 0, p.Y))]);
    private static float FromPath(Vector2 p) { float best = 99; for (int i = 0; i + 1 < Round.Length; i++) best = Min(best, Ground.SegmentFar(new(p.X, 0, p.Y), new(Round[i].X, 0, Round[i].Y), new(Round[i + 1].X, 0, Round[i + 1].Y))); return best; }
    /// <summary>Whether something that grows there would come through the wall, or stand on the path.</summary>
    public static bool Stands(float x, float z, float round)
    {
        if (Abs(x - Middle.X) > 22 || Abs(z - Middle.Z) > 22) return false; var p = In(new(x, 0, z)); return p.X > South - .5f && p.X < North + .5f && p.Y < 1.1f + round && p.Y > -2.4f - round || p.X is > -8.6f and < 11 && p.Y is > 0 and < 6.5f || FromPath(p) < .8f + round;
    }

    // ---------------------------------------------------------------- the guard

    private static readonly Vector2 Post = new(-1.25f, 1.55f), Fire = new(-2.75f, 2.35f), Pile = new(7.9f, .95f), Leans = new(-2.32f, .74f), Inside = new(.15f, -1.0f), Back = new(.1f, -3.3f), Late = new(-1.05f, .15f);
    private static readonly Vector2[] About = [new(-4.6f, 2.3f), new(-8.8f, 1.9f), new(-10.4f, 0), new(-8.8f, -2.0f), new(-3.4f, -2.6f)];
    private enum Spear { Held, Leans }

    private sealed class Now
    {
        public Vector2 At = Post, Was = Post; public Vector3 Ahead = Out(0, 0, 1), Look; public float Speed, Door, DoorBefore, Loose, LooseBefore, Bow; public bool Out_, Kneels, Busy, Winds, Forty; public Spear Spear; public string Text = ""; public long Said; public IEnumerator<Func<bool>>? Does; public float Side; public int Holes;
    }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    private static bool Open(ProjectGame w) => w.Fact("gate.end") == "open";
    /// <summary>For pictures a stage at the gate can end in :wood, :word, :say or :open.</summary>
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ =>
    {
        var n = new Now(); if (Show.Stage?.Contains(":open", StringComparison.Ordinal) == true) w.Facts["gate.end"] = "open"; if (Open(w)) { n.At = n.Was = Late; n.Door = n.DoorBefore = 1; n.Forty = Visits(w); } if (Show.Stage?.Contains(":wood", StringComparison.Ordinal) == true) { w.Facts["gate.met"] = "1"; Snows(w, n); } if (Show.Stage?.Contains(":word", StringComparison.Ordinal) == true) { w.Facts["gate.met"] = "1"; (n.Spear, n.Loose, n.LooseBefore, n.Out_, n.Busy, n.At, n.Was) = (Spear.Leans, 1, 1, true, true, Pile + new Vector2(0, 1.05f), Pile + new Vector2(0, 1.05f)); n.Does = ((IEnumerable<Func<bool>>)[Waits(n, 3600, On(Pile, .5f))]).GetEnumerator(); } if (Show.Stage?.Contains(":say", StringComparison.Ordinal) == true) { w.Facts["gate.met"] = w.Facts["gate.word"] = "1"; n.Does = Answers(w, n).GetEnumerator(); } return n;
    });
    /// <summary>At night he stands before the forty, when he has opened.</summary>
    private static bool Visits(ProjectGame w) => Open(w) && w.Hour is > 18.2f or < 5.4f && w.Running is not Tale.Parting;
    private static readonly Lazy<(Vector3 At, Vector3 Ahead)> Vigil = new(() => { var last = Forty.New; var to = Forty.Men[38]; var at = Ground.On(to.Feet + to.Ahead * 1.5f + new Vector3(-to.Ahead.Z, 0, to.Ahead.X) * .35f); var on = to.Feet - at; on.Y = 0; return (at, Vector3.Normalize(on)); });
    private static bool There(ProjectGame w) => w.Chapter == Chapter.Free;

    private static void Says(ProjectGame w, Now n, string text) { (n.Text, n.Said) = (text, w.Tick); w.Speak(text, 90 + text.Length * 4); }
    private static Vector3 Mouth(ProjectGame w, Now n) => (n.Forty ? Vigil.Value.At : On(n.At)) + new Vector3(0, n.Kneels ? .95f : 1.42f, 0);
    /// <summary>Where the mouth is that says this.</summary>
    public static Vector3? Mouth(ProjectGame w, string text) => Games.TryGetValue(w, out var n) && n.Text == text && w.VoiceTicks > 0 ? Mouth(w, n) : null;

    public static void Tick(ProjectGame w)
    {
        if (!There(w)) return; float far = Exact.Far(w.Hunter.Feet, Middle); if (far > 260) return; var n = Of(w); n.Was = n.At; n.Speed = 0; n.DoorBefore = n.Door; n.LooseBefore = n.Loose; var h = w.Hunter; var p = In(h.Feet);
        // Nobody walks through it as long as it is shut, and whoever stands behind a leaf is pushed along by it.
        if (n.Door < .5f && Abs(p.X) < Half + .3f && Abs(p.Y) < .42f) { float side = n.Side == 0 ? 1 : Sign(n.Side); var to = On(p.X, side * .42f); h.Feet = to with { Y = Max(h.Feet.Y, to.Y) }; p = In(h.Feet); }
        if (n.Door is > .5f and < 1 && Abs(p.X) < Half + .2f && p.Y is < .2f and > -2.1f) { var to = On(p.X, -2.1f); h.Feet = to; }
        if (n.Door < .5f && far < 26 && w.Dog.Goes == null && w.Rival == null && Abs(p.Y) > .8f && In(w.Dog.Feet) is var d && Sign(d.Y) != Sign(p.Y) && Abs(d.Y) < 9 && Abs(d.X) < 9) w.Dog.Visit(On(-10.4f, Sign(p.Y) * 1.4f), h.Feet);
        else if (w.Dog.Goes is { } goes && Exact.Far(goes, On(-10.4f, Sign(p.Y) * 1.4f)) < .3f && Exact.Far(w.Dog.Feet, goes) < 1.2f) w.Dog.Leave();
        bool passes = n.Side != 0 && Sign(n.Side) != Sign(p.Y) && Abs(p.Y) < 3; if (Abs(p.Y) > .05f) n.Side = p.Y;

        bool away = Visits(w); if (away != n.Forty && far > 50 && Exact.Far(h.Feet, Forty.New.Feet) > 50) n.Forty = away; if (n.Forty) { n.Look = h.Eyes; return; }
        float near = Exact.Far(h.Feet, On(n.At)); n.Look = near < 7 ? h.Eyes : On(n.At + new Vector2(0, 9), 1.2f);
        if (n.Winds) { n.Loose = Min(1, n.Loose + 1 / 110f); if (n.Loose >= 1) { n.Winds = false; w.Facts["gate.word"] = "1"; w.Cue("rub", On(Leans, 1.2f), .4f); w.Tell("One word is cut into the wood under the thread. Thaw.", 300); } }
        if (n.Does != null) { if (n.Does.Current is { } wait && !wait()) return; if (n.Does.MoveNext()) return; n.Does = null; n.Busy = n.Kneels = false; }
        if (Open(w)) { n.Ahead = Exact.Unit(Exact.Mix(n.Ahead, near < 5 ? Exact.Unit(Exact.Flat(h.Feet - On(n.At))) : Out(.35f, 0, 1), .06f)); return; }
        n.Ahead = Exact.Unit(Exact.Mix(n.Ahead, near < 6 ? Exact.Unit(Exact.Flat(h.Feet - On(n.At))) : Out(0, 0, 1), .06f));
        if (w.VoiceTicks > 0 || w.Rival != null || w.Running is Tale.Parting) return;
        if (w.Fact("gate.met") == "" && near < 10.5f) { w.Facts["gate.met"] = "1"; w.Cue("wood", On(Post, .1f), .7f); Says(w, n, "“Halt,” says the guard. “The word?”"); }
        else if (passes && p.X < FellFrom && n.Holes < 2) Says(w, n, n.Holes++ == 0 ? "“That is not a way,” the guard calls after you. “That is a hole in the wall.”" : "“I have not seen you,” calls the guard.");
    }

    // ---------------------------------------------------------------- what he does

    private static Func<bool> Goes(Now n, ProjectGame w, float pace, params Vector2[] way)
    {
        int k = 0; return () =>
        {
            var to = way[k] - n.At; float left = to.Length(); if (left < .08f) return ++k >= way.Length; float step = Min(left, pace / 60); to /= left; n.At += to * step; n.Speed = pace; var on = Out(to.X, 0, to.Y); n.Ahead = Exact.Unit(Exact.Mix(n.Ahead, on, .12f)); n.Look = On(n.At + to * 4, 1.1f); if (w.Tick % 32 == 0) Hounds.Snowed.Of(w).Foot(w, On(n.At), n.Ahead, w.Tick % 64 == 0, 1.04f); return false;
        };
    }
    private static Func<bool> Waits(Now n, int ticks, Vector3 at, Action<int>? each = null) { int t = 0; return () => { n.Ahead = Exact.Unit(Exact.Mix(n.Ahead, Exact.Unit(Exact.Flat(at - On(n.At))), .08f)); n.Look = at; each?.Invoke(t); return ++t > ticks; }; }

    private static void Snows(ProjectGame w, Now n) { n.Out_ = true; n.Does = Fetches(w, n).GetEnumerator(); w.Cue("hiss", On(Fire, .7f), .9f); }
    /// <summary>His fire is out. He leans the spear against the post and looks for dry wood, and that takes as long as it takes.</summary>
    private static IEnumerable<Func<bool>> Fetches(ProjectGame w, Now n)
    {
        n.Busy = true; yield return Waits(n, 70, On(Fire, .7f)); Says(w, n, "“It snows,” he says to the fire. “That is what comes of it.”"); yield return Waits(n, 150, On(Fire, .7f));
        yield return Goes(n, w, .9f, Leans + new Vector2(.35f, .62f)); yield return Waits(n, 35, On(Leans, 1.2f)); n.Spear = Spear.Leans; w.Cue("wood", On(Leans, 1.5f), .8f); yield return Waits(n, 40, On(Leans, 1.2f));
        yield return Goes(n, w, 1.0f, new(2.6f, 2.4f), Pile + new Vector2(0, 1.05f));
        // He takes one out, knocks on it, and puts it back.
        yield return Waits(n, 660, On(Pile, .5f), t => { n.Bow = .5f * Smooth(0, 40, t) * (1 - Smooth(620, 660, t)); if (t % 130 == 50) w.Cue("wood", On(Pile, .6f), .55f); });
        yield return Goes(n, w, 1.0f, new(2.6f, 2.5f), Fire + new Vector2(.75f, .25f)); n.Kneels = true; yield return Waits(n, 60, On(Fire, .7f)); w.Cue("wood", On(Fire, .7f), .6f); yield return Waits(n, 70, On(Fire, .7f)); w.Cue("kindle", On(Fire, .7f), 1); n.Out_ = false; yield return Waits(n, 90, On(Fire, .7f)); n.Kneels = false; yield return Waits(n, 50, On(Leans, 1.2f));
        yield return Goes(n, w, .9f, Leans + new Vector2(.35f, .62f)); yield return () => !n.Winds; bool seen = n.Loose > .5f;
        if (seen) { yield return Waits(n, 150, On(Leans, 1.3f)); Says(w, n, "“I know what stands there,” he says. “I wound the thread on so that nobody has to read it.”"); w.Facts["gate.knows"] = "1"; yield return Waits(n, 330, w.Hunter.Eyes); yield return Waits(n, 120, On(Leans, 1.3f), t => n.Loose = 1 - t / 120f); n.Loose = 0; }
        else yield return Waits(n, 35, On(Leans, 1.2f)); n.Spear = Spear.Held; yield return Goes(n, w, .9f, Post);
    }

    /// <summary>Somebody has said the word. He goes round as everybody does, for the bar is on the other side.</summary>
    private static IEnumerable<Func<bool>> Answers(ProjectGame w, Now n)
    {
        n.Busy = true; yield return Waits(n, 130, w.Hunter.Eyes); Says(w, n, "“They said that,” says the guard. “The first of them said it. I thought he meant the weather.”"); yield return Waits(n, 420, On(0, 6, 1.0f));
        Says(w, n, "“Half a day they stood here,” he says. “Then I let them through without it.”"); yield return Waits(n, 340, On(0, 0, 1.4f));
        yield return Goes(n, w, 1.25f, [.. About, Inside]); yield return Waits(n, 50, On(0, 0, 1.2f)); w.Cue("bar-grip", On(0, -.2f, 1.2f), 1); yield return Waits(n, 90, On(0, 0, 1.2f)); w.Cue("bar-frees", On(0, -.3f, .9f), 1); yield return Waits(n, 60, On(0, 0, 1.2f));
        yield return Goes(n, w, .8f, Back); w.Cue("ice-burst", On(0, .1f, 1.5f), .8f); w.Cue("gate-opens", On(0, 0, 1.6f), 1); w.Facts["gate.end"] = "open";
        yield return Waits(n, 300, On(0, 3, 1.2f), t => { n.Door = Easing.Smooth(Min(1, t / 290f)); if (t is 60 or 130) w.Cue("ice-grow", On(0, .1f, 2.4f), 1); if (t == 288) w.Cue("bench", On(0, -1.6f, 1), 1.1f); }); n.Door = 1;
        yield return Waits(n, 60, On(0, 3, 1.2f)); yield return Goes(n, w, .8f, new(-.3f, -1.4f), Late); yield return Waits(n, 60, On(0, 9, 1.2f)); Says(w, n, "“Come in,” he says to the road. “You are half a day late.”"); yield return Waits(n, 330, On(0, 9, 1.2f));
    }

    private static string Next(ProjectGame w, string id, params string[] lines) { int i = int.TryParse(w.Fact("said." + id), out int k) ? k : 0; w.Facts["said." + id] = $"{i + 1}"; return lines[Math.Min(i, lines.Length - 1)]; }
    private static string Line(ProjectGame w, Now n)
    {
        if (n.Forty) return Next(w, "guard.forty", "“I tell them that they had it right,” says the guard. “One after the other. It takes until morning.”", "“That one is not mine,” he says, and holds the lantern to the last of them. “He has no thread. I kept forty waiting.”", "“Go on,” he says. “I am at the third row.”");
        // Somebody kneels before his gate and does not answer. See Tale.Remains.
        if (Tale.Remains.Who(w) == "tokuji" && w.Fact("left.cape") == "" && w.Fact("said.guard.kneels") == "") return Next(w, "guard.kneels", "“He is still thinking about the word,” says the guard.");
        if (w.Fact("said.guard.kneels") != "" && w.Fact("left.cape") != "" && w.Fact("said.guard.gone") == "") return Next(w, "guard.gone", "“He has gone round,” says the guard. “I saw nothing.”");
        if (Open(w)) return Next(w, "guard.open", "“There is a draught,” says the guard. “I had forgotten that about gates.”", "“Everybody still goes round,” he says. “Look at the tracks.”", "“The word is Thaw,” he says to you, as if you were new. “Pass it on.”");
        if (w.Fact("gate.dents") != "" && w.Fact("said.guard.dents") == "") return Next(w, "guard.dents", "“They knocked,” says the guard. “All night. Then they knocked less.”");
        if (w.Fact("said.castle.door") != "" && w.Fact("castle.end") == "" && w.Fact("said.guard.lord") == "") return Next(w, "guard.lord", "“He asks for it up there as well,” says the guard. “It is his word. He gave it to me, and I tied it up so that nobody would take it.”");
        if (w.Fact("gate.knows") != "") return Next(w, "guard.knows", "“You can go round,” he says. “Everybody goes round.”", "“Somebody has to say it to me,” he says. “I cannot say it to myself.”");
        return Next(w, "guard", "“I ask, and you answer,” says the guard. “That is how a gate works.”", "“Nobody has known it for forty winters,” he says. “Not even I. It is a good word.”", "“Plum,” he says to the gate, and waits. “No. Not plum.”", "“Forty came once,” he says. “I kept to the rule.”", "“Pine,” he says to the gate. It stays shut.");
    }

    /// <summary>What to do here now, in one plain line, and where. Tale puts it on the screen. Null when there is nothing to do here at the moment.</summary>
    internal static (string Do, Vector3 At)? Next(ProjectGame w)
    {
        if (!There(w) || Open(w)) return null; Games.TryGetValue(w, out var n); if (n is { Forty: true }) return null; var him = n != null ? Mouth(w, n) : On(Post, 1.5f);
        // Whoever comes from behind has the wall between: a few steps along it lies the hole that everybody uses.
        if (n is { Busy: true, Out_: false } && w.Fact("gate.word") != "") return ("Listen to the guard", him); var p = In(w.Hunter.Feet); if (p.Y < -.3f && n is not { Door: > .5f } && Exact.Far(w.Hunter.Feet, Middle) < 120) return ("Go through the hole in the wall to the guard", Abs(p.X + 10.4f) > 1.2f ? On(-10.4f, -3, 1) : On(-10.4f, 2.5f, 1));
        if (w.Fact("gate.word") != "") return ("[look] Say the word to the guard", him - new Vector3(0, .62f, 0)); if (w.Fact("gate.met") == "") return ("[look] Talk to the guard at the gate", him);
        if (n is { Spear: Spear.Leans }) return ("[look] Unwind the red thread from his spear", On(Leans, 1.30f));
        return n is { Out_: true } ? ("Wait until the guard puts his spear down", him) : ("[look] Put snow on his fire, so that he fetches wood", On(Fire, .75f));
    }
    private static Vector3 Dents => Middle + Out(-.82f, .60f, .16f);
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (!There(w) || !Games.TryGetValue(w, out var n) || w.Running is Tale.Parting) yield break; if (Exact.Far(w.Hunter.Feet, n.Forty ? Vigil.Value.At : Middle) > 16) yield break; var mouth = Mouth(w, n);
        if (!n.Busy) yield return new("talk.guard", mouth, "Talk to the guard", x => Says(x, Of(x), Line(x, Of(x)))) { Reach = 2.9f }; if (n.Forty) yield break;
        if (n.Door < .1f) yield return new("gate.dents", Dents, "Touch the dents in the wood", x => { x.Facts["gate.dents"] = "1"; x.Cue("rub", Dents, .4f); x.Tell("As wide as the foot of a spear, and as high as a knee. There are forty.", 270); }) { Reach = 2.5f }; if (Open(w)) yield break;
        if (n.Spear == Spear.Leans)
        {
            var at = On(Leans, 1.30f); if (!n.Winds && n.Loose == 0) yield return new("gate.thread", at, "Unwind the red thread", x => { Of(x).Winds = true; x.Cue("cloth", at, .4f); }) { Reach = 2.4f };
            if (n.Loose >= 1) yield return new("gate.wind", at, "Wind the thread on again", x => { var now = Of(x); now.Loose = 0; x.Facts["gate.wound"] = "1"; x.Cue("cloth", at, .5f); }) { Reach = 2.4f };
        }
        if (n.Busy) yield break;
        if (w.Fact("gate.word") != "") yield return new("gate.say", mouth - new Vector3(0, .62f, 0), "Say the word", x => { var now = Of(x); x.Speak("“Thaw.”", 120); now.Does = Answers(x, now).GetEnumerator(); }) { Reach = 2.9f };
        else
        {
            if (w.Fact("gate.look") == "") yield return new("gate.spear", On(n.At) + n.Ahead * .30f + new Vector3(0, .95f, 0), "Look at his spear", x => { x.Facts["gate.look"] = "1"; x.Tell("Red thread is wound round the shaft, where no hand ever holds it. He never puts the spear down.", 300); }) { Reach = 2.6f };
            if (!n.Out_) yield return new("gate.snow", On(Fire, .75f), "Put snow on his fire", x => Snows(x, Of(x))) { Reach = 2.4f };
        }
    }
    private static Vector3 Side(Vector3 ahead) => new(-ahead.Z, 0, ahead.X);
    /// <summary>Whether hands get warm here.</summary>
    public static bool Warm(ProjectGame w, Vector3 at) => Vector3.Distance(at, On(Fire)) < 2.1f && !(Games.TryGetValue(w, out var n) && n.Out_);

    /// <summary>What somebody writes on the map about it.</summary>
    public static string Thought(ProjectGame w) => Open(w) ? "The word was right." : w.Fact("gate.word") != "" ? w.Fact("castle.end") == "" && w.Fact("said.castle.door") != "" ? "Thaw. There is another door where somebody asks for it." : "Thaw." : w.Fact("said.castle.door") != "" ? "The guard asks for a word, and so does the one behind the castle door." : w.Fact("gate.met") != "" ? "A gate, a guard, and a hole in the wall beside them." : "";

    // ---------------------------------------------------------------- what cannot be walked through

    public static void Solids(Plan plan)
    {
        Vector4 none = new(1, 1, 1, 0); void Box(float x, float z, float wide, float deep, float high) => plan.Box(On(x, z, -.4f), new(wide, high + .4f, deep), Turn, none);
        foreach (int s in (int[])[-1, 1]) { plan.Post(On(s * (Half + .24f), 0), .27f, 4); plan.Post(On(s * (Half + .24f), -1.95f), .17f, 4); }
        for (float x = Half + .4f; x < North; x += 2.4f) { float to = Min(x + 2.4f, North); Box((x + to) / 2, 0, to - x, .95f, 2.8f); } for (float x = -Half - .4f; x > FellFrom + .1f; x -= 2.4f) { float to = Max(x - 2.4f, FellFrom); Box((x + to) / 2, 0, x - to, .95f, 2.2f); } for (float x = FellTo; x > South; x -= 2.4f) { float to = Max(x - 2.4f, South); Box((x + to) / 2, 0, x - to, .95f, 2.2f); }
        plan.Post(On(Fire), .33f, .85f); Box(Pile.X, Pile.Y, 2.5f, .62f, 1.1f); Box(-5.4f, 1.0f, 1.7f, .5f, .45f); plan.Post(On(-4.35f, 1.95f), .08f, 2.3f); plan.Post(On(-6.45f, 1.95f), .08f, 2.3f);
    }

    // ---------------------------------------------------------------- how it is made

    private static readonly Look Grey = new("cedar", new Wear(.62f, .62f, .10f) { Uneven = 1, Tint = new(.60f, .55f, .50f, .85f) }), Plank = new("cedar", new Wear(.55f, .7f, .06f) { Uneven = 1, Tint = new(.70f, .60f, .50f, .85f) }), Rust = new("castiron", new Wear(.65f, .5f) { Tint = new(.55f, .36f, .25f, .55f) }), Cut = new("ash", default) { Plain = new(new(.020f, .013f, .010f, 1), 0, .9f) };
    private const float Ridge = 5.05f, Eave = 1.95f, Pitch = .50f, Wing = 3.25f; private static float Roof(float z) => Ridge - .06f - Pitch * Sqrt(z * z + .02f);

    private static void Build(Maker m, Maker fine)
    {
        // Two posts, each from one trunk, on stones. The beam over them was a tree with a bend in it.
        foreach (int s in (int[])[-1, 1])
        {
            float x = s * (Half + .29f); m.Timber(Grey, L(x, 0, -.2f), new(x, 4.25f, 0), .57f, .57f, Vector3.UnitX, null, .007f, default, .03f); m.Slab(Looks.Granite, L(x, 0, .02f), new(1.10f, .42f, 1.04f), .1f * s, new(.8f), 5, null, 12);
            m.Timber(Grey, L(x, -1.95f, -.2f), new(x, 3.35f, -1.95f), .24f, .24f, Vector3.UnitX, null, .005f); m.Slab(Looks.Granite, L(x, -1.95f, .02f), new(.5f, .3f, .5f), .3f, new(.8f), 5, null, 20); foreach (float y in (float[])[.95f, 2.75f]) m.Timber(Grey, new(x, y, .32f), new(x, y, -2.22f), .20f, .11f, Vector3.UnitY, null, .004f);
            // An iron shoe round the foot, and bands.
            foreach (float y in (float[])[.42f, 2.2f]) { m.Box(Rust, new(.60f, .13f, .60f), new Vector3(x, y, 0), null, .012f); foreach (float k in (float[])[-.13f, .13f]) m.Stone(Rust, new(x + k * 1.3f, y, .305f), new(.075f, .075f, .045f), 0, .1f, null, 8); }
            m.Timber(Grey, new(x, 3.35f, -1.95f), new(x, 4.02f, -.05f), .16f, .14f, Vector3.UnitX, null, .004f);
        }
        m.Timber(Grey, new(-2.95f, 3.40f, 0), new(2.95f, 3.44f, 0), .60f, .50f, Vector3.UnitY, null, .010f, new(0, .10f, .02f), .05f); m.Timber(Grey, new(-Wing + .1f, 4.30f, 0), new(Wing - .1f, 4.30f, 0), .30f, .26f, Vector3.UnitY, null, .006f); m.Timber(Grey, new(-2.75f, 3.42f, -1.95f), new(2.75f, 3.42f, -1.95f), .20f, .18f, Vector3.UnitY, null, .005f);
        foreach (float x in (float[])[-2.6f, -.9f, .9f, 2.6f]) { m.Timber(Grey, new(x, 4.02f, -1.62f), new(x, 4.02f, 1.62f), .24f, .16f, Vector3.UnitY, null, .005f); m.Timber(Grey, new(x, 4.12f, 0), new(x, Ridge - .18f, 0), .18f, .16f, Vector3.UnitX, null, .004f); }
        foreach (int s in (int[])[-1, 1]) m.Timber(Grey, new(-Wing, 4.17f, s * 1.55f), new(Wing, 4.17f, s * 1.55f), .15f, .15f, Vector3.UnitY, null, .004f);
        // Rafters, and boards that lie one over the other from the eaves up.
        for (int i = 0; i < 17; i++) foreach (int s in (int[])[-1, 1]) { float x = -Wing + .08f + i * (2 * Wing - .16f) / 16; m.Timber(Grey, new(x, Roof(.05f) - .11f, s * .05f), new(x, Roof(Eave) - .11f, s * Eave), .085f, .065f, Vector3.UnitY, null, .002f); }
        for (int row = 0; row < 5; row++) foreach (int s in (int[])[-1, 1]) for (int i = 0; i < 22; i++) { float x = -Wing - .1f + (i + .5f) * (2 * Wing + .2f) / 22, z0 = Eave + .08f - row * .41f, z1 = Max(.0f, z0 - .52f), slip = Dice(row * 50 + i + s, 1) < .08f ? .09f : 0; m.Timber(Looks.Shingle, new(x, Roof(z0) - .030f + .012f * row % .03f, s * (z0 + slip)), new(x, Roof(z1) + .010f, s * z1), .288f, .022f, Vector3.UnitX, new Vector3(.62f + .4f * Dice(row * 60 + i + 9 * s, 2)), .0015f); }
        m.Log(Grey, new(-Wing - .2f, Ridge + .02f, 0), new(Wing + .2f, Ridge + .02f, 0), .12f, .11f, default, null, .03f, 12); foreach (int s in (int[])[-1, 1]) foreach (int k in (int[])[-1, 1]) m.Timber(Grey, new(s * (Wing + .05f), Ridge + .10f, 0), new(s * (Wing + .05f), Roof(Eave + .16f) - .03f, k * (Eave + .16f)), .23f, .045f, Vector3.UnitY, null, .003f);
        // The board over the leaves. One sign, and it says stop.
        m.Timber(Plank, new(0, 3.02f, .27f), new(0, 4.02f, .37f), .78f, .06f, Vector3.UnitX, null, .004f, default, .012f); Brushed.Write(m, "止", new(-.29f, 3.865f, .388f), new(.58f, 0, 0), new(0, -.62f, -.062f), .11f, Cut); foreach (int s in (int[])[-1, 1]) m.Cord(Looks.Rope, .012f, new(s * .30f, 3.99f, .385f), new(s * .31f, 4.12f, .28f), new(s * .31f, 4.17f, .14f));
        m.Timber(Grey, L(-Half, 0, -.02f), L(Half, 0, -.02f), .30f, .16f, Vector3.UnitZ, null, .006f);
        Wall(m, fine, Half + .40f, North, 0); Wall(m, fine, -Half - .40f, FellFrom, 1); Wall(m, fine, FellTo, South, 2); Fallen(m, fine); Camp(m, fine);
        // From the eaves it hangs in a few places, and nowhere twice in the same length.
        foreach (var (x0, x1, z, down, n) in ((float, float, int, float, int)[])[(-Wing, -Wing + 1.5f, 1, 1.25f, 31), (1.15f, Wing, 1, .85f, 33), (-Wing + .4f, -.6f, -1, .7f, 34), (1.4f, Wing, -1, 1.1f, 35)]) Castle.Curtain(fine, new(x0, Roof(Eave) - .06f, z * (Eave + .04f)), new(x1, Roof(Eave) - .06f, z * (Eave + .04f)), new(0, 0, z), down, .04f, n, -99, .5f);
    }

    /// <summary>How high the wall still is. Where it has fallen it ends in steps and teeth.</summary>
    private static float Tall(float x) { float broken = Min(Abs(x - FellFrom), Abs(x - FellTo)); if (x > FellFrom + 2.6f || x < FellTo - 1.9f) return 2.62f; float t = Smooth(0, x > -10 ? 2.4f : 1.7f, broken + .30f * Maker.Wave(x * 2.7f, 1, 2310)); return .72f + 1.86f * t * (.92f + .10f * Maker.Wave(x * 6, 4, 2311)); }
    private static void Wall(Maker m, Maker fine, float from, float to, int part)
    {
        int way = Sign(to - from); float low = Min(from, to), high = Max(from, to); int bays = Max(1, (int)Round_((high - low) / 2.3f)); float wide = (high - low) / bays;
        for (int b = 0; b < bays; b++)
        {
            float a = low + b * wide, e = a + wide, foot = L((a + e) / 2, 0).Y; int seed = 100 + part * 40 + b; bool whole = Tall(a + .02f) > 2.6f && Tall(e - .02f) > 2.6f;
            // Stones without mortar below, and above them clay with a white skin that is coming off.
            for (int row = 0; row < 2; row++) foreach (int s in (int[])[-1, 1]) for (int i = 0; i < 3; i++) { float x = a + (i + .5f + (row == 1 ? .45f : 0) + .30f * (Dice(seed * 7 + i + row * 5 + s, 35) - .5f)) * wide / 3, w = wide / 3 * (.72f + .62f * Dice(seed * 9 + i + row * 3, 3)); if (x > e + .1f) continue; m.Stone(Looks.Field, new(x, L(x, s * .3f).Y + .12f + row * .36f, s * (.38f - .06f * row)), new(w * 1.04f, .34f + .34f * Dice(seed * 9 + i + row * 3, 33), .52f + .22f * Dice(seed * 9 + i, 36)), s > 0 ? 0 : PI, .95f, Vector3.Lerp(new(.68f, .70f, .84f), new(1.30f, 1.20f, 1.08f), Dice(seed * 9 + i + row * 4, 34)), 11); }
            foreach (int s in (int[])[-1, 1])
            {
                float T(float x) => foot + (whole ? 2.62f : Tall(x)); m.Sheet(Looks.Clay, (u, v) => new(float.Lerp(a, e, u), float.Lerp(foot + .55f, T(float.Lerp(a, e, u)), v), s * (.262f + .17f * Smooth(.30f, 0, v) - .035f * v + .012f * Maker.Wave(u * 5 + seed, v * 6, 2312))), 12, 10, new(0, 0, s), (u, v) => new(float.Lerp(a, e, u), v * 2), (u, v) => new(new Vector3(.62f, .56f, .50f) * (.85f + .25f * v), 1));
                // The skin sinks into the clay where it has come off, so that its edge runs as a crack runs.
                float Off(float x, float v) { float edge = Min(Abs(x - FellFrom), Abs(x - FellTo)); return .5f + .5f * Maker.Wave(x * .9f, v * 2.0f + s * 3, 2313) + .09f * Maker.Wave(x * 3, v * 5, 2314) + .22f * Pow(1 - v, 3) + .5f * (1 - Smooth(.2f, 2.2f, edge)) - .74f; }
                m.Sheet(Looks.Lime, (u, v) => { float x = float.Lerp(a, e, u); return new(x, float.Lerp(foot + .56f, T(x) - (whole ? 0 : .06f), v), s * (.262f + .17f * Smooth(.30f, 0, v) - .035f * v + .012f * Maker.Wave(u * 5 + seed, v * 6, 2312) + .021f - .055f * Smooth(-.035f, .035f, Off(x, v)))); }, 26, 18, new(0, 0, s), (u, v) => new(float.Lerp(a, e, u), v * 2), (u, v) => new(new Vector3(.86f, .84f, .80f) * (.72f + .30f * v) * (1 - .35f * Smooth(-.16f, .0f, Off(float.Lerp(a, e, u), v))), 1), null, (u, v) => Off(float.Lerp(a, e, u), v) > .10f);
            }
            if (!whole) m.Sheet(Looks.Clay, (u, v) => { float x = float.Lerp(a, e, u); return new(x, foot + Tall(x) - .01f, (v - .5f) * .47f); }, 14, 2, Vector3.UnitY, (u, v) => new(u * wide, v * .5f), (_, _) => new(.42f, .38f, .34f, 1));
            else
            {
                // A small roof of boards keeps the rain out of the clay.
                float top = foot + 2.60f; m.Timber(Grey, new(a - .02f, top + .02f, 0), new(e + .02f, top + .02f, 0), .14f, .30f, Vector3.UnitY, null, .004f); m.Log(Grey, new(a - .04f, top + .36f, 0), new(e + .04f, top + .36f, 0), .062f, .058f, default, null, .04f, 9);
                for (int i = 0; i < 8; i++) foreach (int s in (int[])[-1, 1]) if (Dice(seed * 20 + i * 2 + s, 4) > .05f) { float x = a + (i + .5f) * wide / 8; m.Timber(Looks.Shingle, new(x, top + .02f - .02f * Dice(seed * 21 + i, 5), s * .60f), new(x, top + .33f, 0), wide / 8 * .985f, .026f, Vector3.UnitX, new Vector3(.6f + .45f * Dice(seed * 22 + i + s, 6)), .002f); }
                if (Dice(seed, 37) < .55f) { float l = .9f + .9f * Dice(seed, 38), x = a + (wide - l) * Dice(seed, 39); Castle.Curtain(fine, new(x, top, .58f), new(x + l, top, .58f), Vector3.UnitZ, .45f + .5f * Dice(seed, 40), .04f, seed, -99, .38f); }
            }
        }
        // The end that stands open: straw and split bamboo look out of the clay.
        if (part > 0) { float x = part == 1 ? FellFrom : FellTo; int s = part == 1 ? -1 : 1; float foot = L(x, 0).Y; m.Sheet(Looks.Clay, (u, v) => new(x + s * .05f * Maker.Wave(u * 3, v * 3, 2316), foot + .1f + v * (Tall(x) - .1f), (u - .5f) * .5f), 8, 8, new(s, 0, 0), (u, v) => new(u * .5f, v), (_, _) => new(.5f, .45f, .40f, 1)); for (int i = 0; i < 9; i++) { float z = -.2f + .05f * i; m.Bamboo(Looks.Bamboo, new(x - s * .3f, foot + .7f + .13f * i * Dice(i, 7) + .3f, z), new(x + s * (.10f + .42f * Dice(i, 8)), foot + .72f + .13f * i * Dice(i, 7) + .3f - .06f, z + .05f), .011f, new(.7f, .6f, .5f), 6); } }
    }
    private static float Round_(float x) => Floor(x + .5f); private static int Sign(float x) => x < 0 ? -1 : 1; private static int Max(int a, int b) => a > b ? a : b; private static float Max(float a, float b) => MathF.Max(a, b);

    private static void Fallen(Maker m, Maker fine)
    {
        for (int i = 0; i < 46; i++) { float x = float.Lerp(FellTo - .3f, FellFrom + .3f, Dice(i, 10)), z = (Dice(i, 11) - .5f) * 3.6f * (.4f + .6f * Dice(i, 12)); if (Abs(x + 10.4f) < .72f + .2f * Dice(i, 9)) continue; float size = .18f + .38f * Dice(i, 13) * Dice(i, 14); m.Stone(i % 3 == 0 ? Looks.Clay : Looks.Field, L(x, z, size * .12f), new(size * 1.3f, size * .8f, size), Dice(i, 15) * Tau, .75f, new(.78f), 12); }
        for (int i = 0; i < 13; i++) { float side = i % 2 == 0 ? -12.0f : -8.9f, x = side + 1.1f * (Dice(i, 16) - .5f), z = 2.6f * (Dice(i, 17) - .5f), a = Dice(i, 18) * Tau, l = .35f + .3f * Dice(i, 19); var mid = L(x, z, .13f + .10f * Dice(i, 20)); var on = new Vector3(Cos(a) * l, .12f * (Dice(i, 21) - .3f), Sin(a) * l); m.Timber(Looks.Shingle, mid - on, mid + on, .27f, .026f, null, new Vector3(.7f + .3f * Dice(i, 22)), .002f); }
        m.Log(Grey, L(-12.6f, 1.2f, .25f), L(-11.3f, -1.1f, .12f), .062f, .058f, default, null, .04f, 9); m.Timber(Grey, L(-8.2f, -.9f, .55f), L(-9.5f, 1.3f, .08f), .14f, .16f, null, null, .005f);
    }

    /// <summary>What a man needs who stays forty winters: a roof of mats, a bench, wood, a fire in an iron basket, and a bowl.</summary>
    private static void Camp(Maker m, Maker fine)
    {
        // A lean-to against the wall. The mats on it have been mended with other mats.
        foreach (float x in (float[])[-4.35f, -6.45f]) { m.Log(Grey, L(x, 1.95f, -.1f), L(x, 1.95f, 2.12f), .058f, .050f, new(.03f, 0, 0), null, .06f, 10); m.Log(Grey, L(x, 2.2f, 2.03f), L(x, .25f, 2.52f), .042f, .040f, default, null, .06f, 8); m.Lash(Looks.Rope, L(x, 1.95f, 2.08f), Vector3.UnitX, .066f, .010f, 3); }
        m.Log(Grey, L(-6.75f, 1.98f, 2.10f), L(-4.05f, 1.98f, 2.10f), .045f, .042f, default, null, .05f, 9); for (int i = 0; i < 6; i++) { float x = -6.55f + i * .46f; m.Bamboo(Looks.Bamboo, L(x, 2.42f, 2.08f), L(x, .24f, 2.62f), .017f, null, 7); }
        m.Sheet(Looks.Mat, (u, v) => { float x = -6.85f + 2.9f * u, z = .22f + 2.36f * v; return L(x, 0, 0) with { Z = z } + new Vector3(0, L(x, z).Y - L(x, 0).Y + 2.68f - .245f * z + .02f * Sin(u * 24) - .05f * Smooth(.85f, 1, v) * (1 + Dice((int)(u * 39.9f), 24)), 0); }, 40, 16, Vector3.UnitY, (u, v) => new(u * 2.9f, v * 2.4f), (u, v) => new(new Vector3(.62f, .55f, .43f) * (u is > .3f and < .62f && v > .35f ? 1.35f : 1) * (.8f + .3f * Dice((int)(u * 39.9f), 25)), 1));
        for (int i = 0; i < 34; i++) { float x = -6.85f + 2.9f * Dice(i, 26); var p = L(x, 2.55f, 2.06f); fine.Stalk(Looks.Straw, p, p + new Vector3(.05f * (Dice(i, 27) - .5f), -.10f - .16f * Dice(i, 28), .05f * Dice(i, 29)), .010f, new Vector3(1.2f, 1.1f, .9f) * (.6f + .6f * Dice(i, 30))); }
        // The bench, a bowl on it, and a straw cushion that has taken his shape.
        m.Timber(Plank, L(-6.2f, 1.0f, .42f), L(-4.6f, 1.0f, .42f), .42f, .055f, Vector3.UnitZ, null, .004f, default, .012f); foreach (float x in (float[])[-6.0f, -4.8f]) foreach (float z in (float[])[.88f, 1.14f]) m.Log(Grey, L(x, z, -.05f), L(x, z, .40f), .032f, .030f, default, null, .05f, 8);
        m.Turned(Looks.Straw, L(-5.15f, 1.0f, .447f), [new(0, .028f), new(.10f, .022f), new(.185f, .045f), new(.20f, .025f), new(.19f, 0)], new(.72f, .62f, .45f), 30, null, .02f); m.Turned(Looks.Jar, L(-5.78f, .98f, .447f), [new(0, .012f), new(.03f, 0), new(.034f, .012f), new(.062f, .045f), new(.068f, .07f), new(.063f, .07f), new(.054f, .042f), new(0, .022f)], null, 24);
        // Lines on the wall behind it, in fives. Somebody has stopped counting.
        for (int i = 0; i < 78; i++) { int five = i / 5, k = i % 5; float x = -6.25f + five % 8 * .19f, y = 1.42f - .17f * (five / 8); var o = L(x, 0, y) with { Z = .292f }; if (k < 4) fine.Timber(Cut, o + new Vector3(k * .030f, 0, 0), o + new Vector3(k * .030f + .004f, .095f + .01f * Dice(i, 31), -.002f), .007f, .004f, Vector3.UnitX, null, 0); else fine.Timber(Cut, o + new Vector3(-.018f, .025f, 0), o + new Vector3(.112f, .075f, -.001f), .007f, .004f, Vector3.UnitY, null, 0); }
        // Wood that he has split and stacked by thickness, and the block with its axe.
        Put(m, L(Pile.X - 1.2f, Pile.Y, -.02f), 0, q => Firewood(q, 2.4f, 1.05f, .5f)); m.Log(Looks.Cedar, L(5.5f, 1.7f, -.05f), L(5.5f, 1.7f, .36f), .24f, .22f, default, new(.6f, .5f, .42f), .05f, 18); m.Log(Looks.Clean, L(5.48f, 1.66f, .40f), L(5.02f, 1.98f, .78f), .017f, .015f, default, new(.7f, .6f, .5f), .03f, 8); m.Box(Looks.Iron, new(.055f, .17f, .10f), Matrix4x4.CreateRotationZ(.55f) * Matrix4x4.CreateTranslation(L(5.50f, 1.65f, .42f)), null, .01f);
        // The basket for the fire: hoops and bars on three legs.
        var f = L(Fire.X, Fire.Y); for (int i = 0; i < 3; i++) { float a = i * Tau / 3 + .4f; m.Log(Rust, f + new Vector3(Cos(a) * .34f, -.03f, Sin(a) * .34f), f + new Vector3(Cos(a) * .20f, .62f, Sin(a) * .20f), .014f, .014f, default, null, .02f, 7); }
        foreach (var (r, y) in ((float, float)[])[(.19f, .48f), (.265f, .66f), (.31f, .84f)]) m.Tube(Rust, [.. Enumerable.Range(0, 31).Select(i => f + new Vector3(Cos(i * Tau / 30) * r, y, Sin(i * Tau / 30) * r))], _ => .013f, null, 6); for (int i = 0; i < 12; i++) { float a = i * Tau / 12; m.Tube(Rust, [f + new Vector3(Cos(a) * .05f, .45f, Sin(a) * .05f), f + new Vector3(Cos(a) * .19f, .48f, Sin(a) * .19f), f + new Vector3(Cos(a) * .265f, .66f, Sin(a) * .265f), f + new Vector3(Cos(a) * .32f, .90f, Sin(a) * .32f)], _ => .0085f, null, 5); }
        for (int i = 0; i < 15; i++) { float a = i * Tau / 15 + .3f * Dice(i, 50), r = .60f + .16f * Dice(i, 51), size = .13f + .16f * Dice(i, 52); m.Stone(Looks.Field, L(Fire.X + Cos(a) * r, Fire.Y + Sin(a) * r, size * .10f), new(size * 1.3f, size * .8f, size), Dice(i, 53) * Tau, .8f, new(.75f), 11); }
        for (int i = 0; i < 9; i++) { float a = i * 2.1f, r = .13f; m.Log(Looks.Dark, f + new Vector3(Cos(a) * r, .56f + .025f * i, Sin(a) * r), f + new Vector3(-Cos(a + .5f) * r * 1.3f, .60f + .035f * i, -Sin(a + .5f) * r * 1.3f), .034f, .028f, default, null, .1f, 8); }
    }

    /// <summary>One leaf, from its hinge to the middle. On the side of the road there are studs of iron, and dents.</summary>
    private static House Leaf(int s) => new("pass-gate-leaf" + s, (m, fine, _) =>
    {
        const float wide = Half - .012f; for (int i = 0; i < 6; i++) m.Timber(Plank, new(-s * (i + .5f) * wide / 6, .05f, .02f), new(-s * (i + .5f) * wide / 6, High, .02f), wide / 6 * .985f, .075f, Vector3.UnitX, new Vector3(.8f + .35f * Dice(i + s * 7 + 20, 40)), .004f, default, .008f);
        foreach (float y in (float[])[.30f, 1.55f, 2.78f]) { m.Timber(Grey, new(0, y, -.065f), new(-s * wide, y, -.065f), .20f, .095f, Vector3.UnitY, null, .004f); m.Box(Rust, new(wide, .095f, .012f), new Vector3(-s * wide / 2, y, .062f), null, .004f); for (int i = 0; i < 9; i++) m.Stone(Rust, new(-s * (i + .5f) * wide / 9, y, .070f), new(.062f, .062f, .046f), 0, .1f, new(.85f), 10); }
        if (s > 0) m.Turned(Rust, new(-1.42f, 1.30f, .065f), [new(0, .0f), new(.075f, .0f), new(.07f, .018f), new(.03f, .035f), new(0, .04f)], null, 20, Quaternion.CreateFromAxisAngle(Vector3.UnitX, PI / 2)); else m.Turned(Rust, new(1.42f, 1.30f, .065f), [new(0, .0f), new(.075f, .0f), new(.07f, .018f), new(.03f, .035f), new(0, .04f)], null, 20, Quaternion.CreateFromAxisAngle(Vector3.UnitX, PI / 2));
        m.Tube(Rust, [.. Enumerable.Range(0, 21).Select(i => new Vector3(-s * 1.42f + .072f * Sin(i * Tau / 20), 1.235f + .072f * Cos(i * Tau / 20), .105f + .012f * Cos(i * Tau / 20)))], _ => .010f, null, 7);
        // Forty times the foot of a spear, half a day long, always at the same height.
        for (int i = 0; i < 20; i++)
        {
            float x = -s * (.10f + 1.50f * (i + .7f * Dice(i + s * 31 + 40, 41)) / 20), y = .60f + .16f * (Dice(i + s * 31 + 40, 42) - .5f), r = .019f + .006f * Dice(i + s * 31 + 40, 43); fine.Sheet(Plank, (u, v) => { float a = u * Tau, q = v * r * 1.5f; return new(x + Cos(a) * q, y + Sin(a) * q, .0605f + .0045f * Exp(-Pow((v - .68f) / .16f, 2)) - .0010f * (1 - v)); }, 14, 6, Vector3.UnitZ, (u, v) => new(x + v * .02f, y + u * .05f), (_, v) => new(new Vector3(1.5f, 1.35f, 1.15f) * float.Lerp(.16f, 1, Smooth(.30f, .75f, v)), 1));
        }
    }, 2.6f);
    private static readonly House LeafSouth = Leaf(-1), LeafNorth = Leaf(1);

    /// <summary>Water has run down over both leaves every noon for forty winters, and has frozen every night.</summary>
    private static readonly House Seal = new("pass-gate-ice", (m, _, _) =>
    {
        void Run(float x, float top, float long_, float r, int seed) => m.Tube(Snow.Ice, [.. Enumerable.Range(0, 10).Select(i => { float t = i / 9f; return new Vector3(x + .05f * Maker.Wave(t * 3, seed, 2330), top - long_ * t, .068f + r * .22f); })], t => r * (long_ > 2.8f ? 1 - .42f * Sin(Min(1, t * 1.2f) * PI) + .6f * Pow(t, 6) : 1.15f * Pow(1.02f - t, .75f)) * (1 + .10f * Sin(t * 11 + seed)), new(.55f + .2f * Dice(seed, 45), 0, 0), 7);
        // In the middle, where the leaves meet, it is as thick as a leg and stands on the sill. The others hang, each of another length.
        Run(0, 3.12f, 3.08f, .19f, 1); Run(.24f, 3.12f, 1.9f, .11f, 2); Run(-.21f, 3.12f, 1.15f, .10f, 3); foreach (var (x, l, r) in ((float, float, float)[])[(-1.28f, 2.2f, .12f), (-.92f, .7f, .07f), (-.60f, 1.35f, .08f), (.62f, .55f, .07f), (.98f, 1.7f, .10f), (1.30f, .8f, .08f)]) Run(x, 3.12f, l, r, 10 + (int)(x * 10 + 20));
        foreach (int s in (int[])[-1, 1]) Run(s * (Half - .05f), 3.1f, 3.0f, s < 0 ? .13f : .09f, 40 + s);
        for (int i = 0; i < 6; i++) m.Stone(Snow.Ice, new(-.42f + .16f * i, L(0, .2f).Y + .04f, .13f + .12f * Dice(i, 49)), new(.30f + .3f * Dice(i, 55), .14f + .12f * Dice(i, 56), .30f), i, .3f, new(.6f, 0, 0), 9);
    }, 2.6f);

    /// <summary>The spear, from its foot up. Where the thread was there is one sign.</summary>
    private static readonly House Shaft = new("pass-gate-spear", (m, fine, _) =>
    {
        m.Log(Looks.Pillar, default, new(0, 2.35f, 0), .0165f, .0150f, new(.004f, 0, 0), new(.62f, .50f, .40f), .012f, 12); m.Log(Looks.Iron, default, new(0, .075f, 0), .0185f, .0190f, default, null, .01f, 10); m.Log(Looks.Iron, new(0, 2.24f, 0), new(0, 2.37f, 0), .0195f, .016f, default, null, .01f, 10); m.Tube(Looks.Steel, [new(0, 2.36f, 0), new(0, 2.41f, 0), new(0, 2.52f, 0), new(0, 2.60f, 0)], t => t < .3f ? .013f + .02f * t : .022f * (1 - t) + .001f, null, 4);
        // A flat place was cut for it.
        m.Timber(Looks.Clean, new(0, 1.262f, .0125f), new(0, 1.338f, .0125f), .024f, .009f, Vector3.UnitX, new(.9f, .74f, .56f), .0002f); Brushed.Write(fine, "解", new(-.0115f, 1.313f, .0175f), new(.023f, 0, 0), new(0, -.026f, 0), .12f, Cut);
    }, 1.6f);
    private static readonly House Wound = new("pass-gate-thread", (m, _, _) => { m.Tube(Looks.Red, [.. Enumerable.Range(0, 241).Select(i => { float a = i * Tau / 10; return new Vector3(Cos(a) * .0205f, 1.245f + .11f * i / 240f, Sin(a) * .0205f); })], _ => .0031f, null, 5); m.Cord(Looks.Red, .0026f, new(.02f, 1.25f, .006f), new(.045f, 1.215f, .012f), new(.040f, 1.15f, .010f), new(.052f, 1.09f, .012f)); }, .3f);
    private static readonly House Hangs = new("pass-gate-loose", (m, _, _) => { m.Cord(Looks.Red, .0030f, new(.017f, 1.245f, 0), new(.050f, 1.14f, .02f), new(.030f, .96f, .03f), new(.060f, .74f, .03f), new(.035f, .50f, .05f), new(.075f, .28f, .06f), new(.05f, .07f, .09f)); for (int i = 0; i < 3; i++) m.Cord(Looks.Red, .0030f, new(.05f, .05f, .09f), new(.12f + .03f * i, .04f, .13f), new(.09f, .04f, .20f + .02f * i), new(.01f, .04f, .16f), new(.05f, .05f, .10f)); }, .5f);
    private static readonly Vector3 Over = new(2.4f, 7.2f, 0);
    private static readonly House Mast = new("pass-gate-mast", (m, _, _) => { m.Log(Plank, new(3.3f, 3.6f, 0), new(3.3f, 8.2f, 0), .11f, .08f, default, null, .04f, 8); m.Timber(Plank, new(3.5f, 7.95f, 0), new(2.15f, 7.95f, 0), .10f, .12f); m.Timber(Plank, new(3.3f, 7.1f, 0), new(2.6f, 7.9f, 0), .07f, .08f); m.Tube(Looks.Rope, [new(2.4f, 7.95f, 0), new(2.4f, 7.55f, 0)], _ => .025f, null, 5); }, 6) { Casts = 0b0011 };
    private static House Lamp_(string id, Look paper) => new(id, (m, _, _) => Dress.Lantern(m, default, .42f, paper, .95f), 1.2f) { Throws = false };
    private static readonly House Burning = Lamp_("pass-gate-lamp", Looks.Lit), Dull = Lamp_("pass-gate-lamp-out", Looks.Pane);
    private static readonly House Bar = new("pass-gate-bar", (m, _, _) => m.Timber(Grey, new(-1.55f, 0, 0), new(1.55f, 0, 0), .20f, .15f, Vector3.UnitY, null, .006f, default, .02f), 1.7f);

    private static readonly Lazy<(House Gate, Mesh Snow, Mesh Drift)> Made = new(() =>
    {
        var snow = new Snow(); snow.At = Matrix4x4.CreateRotationY(Turn); snow.Load(-Wing - .28f, Wing + .28f, -Eave - .10f, Eave + .10f, (_, z) => Roof(z) + .02f, .50f, 2340);
        void Along(float from, float to) { float low = Min(from, to), high = Max(from, to); int bays = Max(1, (int)Round_((high - low) / 2.3f)); float wide = (high - low) / bays; for (int b = 0; b < bays; b++) { float a = low + b * wide, e = a + wide, foot = L((a + e) / 2, 0).Y; bool whole = Tall(a + .02f) > 2.6f && Tall(e - .02f) > 2.6f; if (whole) snow.Load(a - .03f, e + .03f, -.64f, .64f, (_, z) => foot + 2.97f - .53f * Sqrt(z * z + .01f), .24f, 2350 + (uint)b, null, .2f); else snow.Load(a, e, -.27f, .27f, (x, _) => foot + Tall(x), .13f, 2360 + (uint)b, null, .1f); } }
        Along(Half + .40f, North); Along(-Half - .40f, FellFrom); Along(FellTo, South);
        // The wind comes over the pass, and what it carries falls down behind the wall. On this side it lies up to the knees.
        void Heap(float a, float b, int s, float high, float wide, uint seed) => snow.Sheet((int)((b - a) * 4) + 6, 12, (u, v) => { float x = float.Lerp(a, b, u), end = Smooth(0, .10f, u) * Smooth(0, .10f, 1 - u), w = wide * (1 + .4f * Maker.Wave(x * .6f, s, seed)), z = s * (.25f + v * w); return L(x, z, high * end * Pow(1 - v, 1.7f) * (1 + .5f * Maker.Wave(x * .8f, v * 2, seed + 1)) - .05f * Smooth(.8f, 1, v)); });
        Heap(Half + .5f, 6.4f, 1, .42f, 1.1f, 2370); Heap(9.2f, North, 1, .6f, 1.7f, 2372); Heap(Half + .5f, North, -1, .95f, 2.4f, 2374); Heap(FellFrom + .4f, -Half - .5f, -1, .8f, 2.2f, 2376); Heap(South, FellTo - .4f, 1, .6f, 1.6f, 2378); Heap(South, FellTo - .4f, -1, .9f, 2.2f, 2380); Heap(FellFrom + .3f, -6.9f, 1, .5f, 1.1f, 2382);
        // What has fallen lies under it as under a blanket, except where people climb over it.
        snow.Sheet(56, 40, (u, v) => { float x = float.Lerp(FellTo - .5f, FellFrom + .5f, u), z = (v - .5f) * 4.6f, edge = Smooth(0, .14f, Min(u, 1 - u) + .02f) * Smooth(0, .3f, Min(v, 1 - v)), path = Smooth(.35f, 1.15f, FromPath(new(x, z)) + .12f * Maker.Wave(x * 3, z * 3, 2390)); return L(x, z, edge * (.05f + .34f * path * (.62f + .8f * Maker.Wave(x * 1.4f, z * 1.4f, 2391) * .5f + .25f * Maker.Wave(x * 4, z * 4, 2392))) - .05f * (1 - edge)); }, (u, v) => { float x = float.Lerp(FellTo - .5f, FellFrom + .5f, u), z = (v - .5f) * 4.6f; return new(0, 1 - Smooth(.30f, .75f, FromPath(new(x, z))), 0, 1); });
        // The way round, trodden by everybody who has come by.
        snow.Sheet(110, 14, (u, v) => { var p = Path.At(u * Path.Length).Position; var q = Path.At(Min(1, u + .01f) * Path.Length).Position; var o = Path.At(Max(0, u - .01f) * Path.Length).Position; var on = Vector3.Normalize(q - o); float side = (v - .5f) * 2.9f, d = Abs(side) + .10f * Maker.Wave(u * 40, side, 2395); float x = p.X - on.Z * side, z = p.Z + on.X * side, ends = Smooth(0, .12f, u) * Smooth(0, .12f, 1 - u), bank = .15f * Exp(-Pow((d - .92f) / .26f, 2)) * (1 + .5f * Maker.Wave(u * 30, v * 3, 2396)); return L(x, z, (.045f + bank + .016f * Maker.Wave(x * 5, z * 5, 2397)) * ends - .06f * Smooth(1.1f, 1.45f, Abs(side)) - .03f * (1 - ends)); }, (u, v) => new(0, 1 - Smooth(.38f, .80f, Abs(v - .5f) * 2.9f), 0, 1));
        // Before the gate it is trodden flat, and gone where the fire stands.
        snow.Sheet(140, 56, (u, v) => { float x = float.Lerp(-8.6f, 11.5f, u), z = float.Lerp(.05f, 8.2f, v); return L(x, z, Lies(x, z)); }, (u, v) => { float x = float.Lerp(-8.6f, 11.5f, u), z = float.Lerp(.05f, 8.2f, v); return new(.5f * (1 - Warm(x, z)), .85f * Trod(x, z), 0, 1); }, (u, v) => Warm(float.Lerp(-8.6f, 11.5f, u), float.Lerp(.05f, 8.2f, v)) < .05f);
        snow.Sheet(50, 24, (u, v) => { float x = float.Lerp(-6.5f, 6.5f, u), z = -.05f - 5.2f * v, rim = Smooth(0, .12f, Min(u, 1 - u)) * Smooth(0, .25f, 1 - v); return L(x, z, (.06f + .07f * Maker.Wave(x * .7f, z * .7f, 2404) + .015f * Maker.Wave(x * 4, z * 4, 2405)) * rim - .05f * (1 - rim)); });
        // On the mats, on the wood, on the block.
        snow.Load(-6.9f, -3.9f, .30f, 2.62f, (x, z) => L(x, z).Y + 2.70f - .245f * z, .20f, 2398); snow.Load(Pile.X - 1.22f, Pile.X + 1.22f, Pile.Y - .27f, Pile.Y + .27f, (x, _) => L(x, Pile.Y).Y + 1.02f, .17f, 2399, null, .16f); foreach (int s in (int[])[-1, 1]) snow.Cap(new(s * 2.7f, 3.68f, 0), .24f, .12f, 5 + s, .22f);
        var drift = new Snow { At = Matrix4x4.CreateRotationY(Turn) }; drift.Sheet(44, 16, (u, v) => { float x = (u - .5f) * 3.5f, z = .055f + 1.25f * v; return L(x, z, .40f * Pow(1 - v, 2.0f) * (.75f + .55f * Maker.Wave(x * 1.2f, 2, 2401) + .1f) * (1 - .55f * Exp(-Pow((x + 1.0f) / .5f, 2) * v)) * Smooth(0, .07f, Min(u, 1 - u)) + .06f - .10f * Max(Smooth(.75f, 1, v), 1 - Smooth(0, .04f, Min(u, 1 - u)))); });
        return (new House("pass-gate", (m, fine, _) => Build(m, fine), 18) { Plain = 26, Casts = 0b0111 }, snow.Done(.55f), drift.Done(.7f));
    });
    /// <summary>How much feet have pressed the snow before the gate, and how much of it the fire has left.</summary>
    /// <summary>How high the snow lies on the land before the gate, for whatever stands on it.</summary>
    internal static float Lies(float x, float z)
    {
        float u = (x + 8.6f) / 20.1f, v = (z - .05f) / 8.15f, rim = Smooth(0, .20f, Min(u, 1 - u)) * Smooth(0, .40f, 1 - v), wave = Maker.Wave(x * .8f, z * .8f, 2402); return (.045f + .14f * (1 - Trod(x, z)) * (1 + .6f * wave) + .018f * Maker.Wave(x * 4, z * 4, 2403)) * rim * Warm(x, z) - .07f * (1 - rim) - .10f * (1 - Warm(x, z));
    }
    private static float Trod(float x, float z) { var p = new Vector2(x, z); float D(Vector2 a, Vector2 b) => Ground.SegmentFar(new(p.X, 0, p.Y), new(a.X, 0, a.Y), new(b.X, 0, b.Y)); float d = Min(Min(D(Post, Fire + new Vector2(.7f, .4f)), D(Post, new(1.0f, 9))), Min(D(Post + new Vector2(.3f, .7f), new(2.6f, 2.4f)) , Min(D(new(2.6f, 2.4f), Pile + new Vector2(0, 1.05f)), D(Fire + new Vector2(-.7f, 0), new(-5.3f, 1.55f))))); return 1 - Smooth(.38f, .95f, d + .22f * Maker.Wave(x * 1.7f, z * 1.7f, 2406)); }
    private static float Warm(float x, float z) => Smooth(.25f, 1.0f, Vector2.Distance(new(x, z), Fire) + .22f * Maker.Wave(x * 2.4f, z * 2.4f, 2407));
    public static IEnumerable<Action> Parts() { yield return () => { while (Made.Value.Gate.Ahead()) { } }; yield return () => { foreach (var h in (House[])[LeafSouth, LeafNorth, Seal, Shaft, Wound, Hangs, Bar, Mast, Burning, Dull]) while (h.Ahead()) { } }; foreach (var part in Folk.People.Ahead(("kurobei", Folk.Likeness.Kind.Out, false))) yield return part; }

    // ---------------------------------------------------------------- the picture

    private static ParticleEmitter[]? _fire; private static ParticleEmitter? _smoke;
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!There(w)) return; var n = Of(w); float t = canvas.Time; if (n.Forty) Guard(canvas, w, n); if (!canvas.Sees(Middle, 19, 420)) return; var (gate, snow, drift) = Made.Value; float far = Vector3.Distance(canvas.Eye, Middle), door = float.Lerp(n.DoorBefore, n.Door, canvas.Blend);
        gate.Draw(canvas, Place); var still = Matrix4x4.CreateTranslation(Middle); canvas.Scene.Batches.Add(new(snow, [new(still, Vector4.One)]) { StaticTransforms = true, Id = "pass-gate-snow", Passes = RenderPass.Color, Layers = Shades.Fine });
        bool moves = door is > 0 and < 1; foreach (int s in (int[])[-1, 1]) (s < 0 ? LeafSouth : LeafNorth).Draw(canvas, Matrix4x4.CreateRotationY(-s * door * 1.62f) * Matrix4x4.CreateTranslation(s * Half, 0, 0) * Place, moves: moves);
        if (door <= 0) { Seal.Draw(canvas, Place, RenderPass.Color); canvas.Scene.Batches.Add(new(drift, [new(still, Vector4.One)]) { StaticTransforms = true, Id = "pass-gate-drift", ShadowCascades = 0b0001, Layers = Shades.Fine }); }
        if (far < 60) Bar.Draw(canvas, (door <= 0 ? Matrix4x4.CreateTranslation(0, 1.28f, -.16f) : Matrix4x4.CreateRotationX(.3f) * Matrix4x4.CreateRotationY(.12f) * Matrix4x4.CreateTranslation(L(3.6f, -1.05f, .42f))) * Place);
        if (n.Loose is > 0 and < 1 && n.Winds || far > 90) { } if (!n.Forty) Guard(canvas, w, n);
        var fire = On(Fire, .66f); if (far < 110) { (_smoke ??= new(EffectLibrary.Smoke(.34f, .75f).Layers[0].Effect, 77, On(Fire, 1.15f), 0)).Advance(t); if (!n.Out_) _smoke.Draw(canvas.Scene); }
        // Whoever keeps a gate hangs a lamp over it, high enough for both sides of the wall.
        float late = 1 - Smooth(5.6f, 7.0f, w.Hour) * (1 - Smooth(16.8f, 18.4f, w.Hour)); var lamp = Vector3.Transform(Over, Place); Mast.Draw(canvas, Place); (late > .3f ? Burning : Dull).Draw(canvas, Matrix4x4.CreateRotationZ(.05f * Sin(t * .9f)) * Matrix4x4.CreateTranslation(Over) * Place, RenderPass.Color, moves: true);
        if (late > 0) canvas.Lights.Add(LocalLight.Point(lamp - new Vector3(0, .4f, 0), new Vector3(1, .54f, .20f) * 9 * late * (1 + .04f * Sin(t * 3.1f)), 26, false) with { Scatter = .3f });
        if (n.Out_ || n.Forty && Open(w)) return; if (Vector3.Distance(canvas.Eye, fire) < 50) foreach (var one in _fire ??= [new(EffectLibrary.Flames(.20f), 3, fire, 0), new(EffectLibrary.Embers(.18f), 5, fire, 0)]) { one.Advance(t); one.Draw(canvas.Scene); }
        float dark = 1 - Smooth(5.2f, 7.2f, w.Hour) * (1 - Smooth(16.5f, 18.6f, w.Hour)); canvas.Lights.Add(LocalLight.Point(fire + new Vector3(.02f * Sin(t * 7), .38f, .02f * Cos(t * 5)), new Vector3(1, .42f, .13f) * float.Lerp(.35f, 1.7f, dark) * (1 + .10f * Sin(t * 8.3f) + .08f * Sin(t * 21.7f)), float.Lerp(11, 17, dark), far < 14) with { Scatter = .3f, Falloff = 1.3f });
    }

    private static void Guard(Canvas canvas, ProjectGame w, Now n)
    {
        var feet = n.Forty ? Vigil.Value.At : canvas.Between(On(n.Was), On(n.At)); if (!canvas.Sees(feet, 2.5f, 120)) return; string? says = w.VoiceTicks > 0 && w.Voice == n.Text ? n.Text : null; float since = (w.Tick - n.Said) / 60f; bool holds = n.Spear == Spear.Held && !n.Forty;
        var look = Vector3.Distance(canvas.Eye, n.Look) < .8f ? canvas.Eye : n.Look; if (n.Forty && Vector3.Distance(canvas.Eye, feet) > 3) look = Forty.Men[38].Feet + new Vector3(0, 1.5f, 0);
        var ahead = n.Forty ? Vigil.Value.Ahead : n.Ahead; var right = Side(ahead); var shaft = holds ? feet + right * .06f + ahead * .27f : default;
        Folk.People.Draw(canvas, new("kurobei", feet, ahead, look, n.Kneels, says, since, n.Bow + .05f, Speed: n.Speed, Lamp: n.Forty, Holds: holds || n.Kneels)); if (n.Forty) return;
        Matrix4x4 at; if (holds) at = Matrix4x4.CreateRotationZ(.20f) * Matrix4x4.CreateRotationY(Atan2(ahead.X, ahead.Z)) * Matrix4x4.CreateTranslation((shaft - right * .13f) with { Y = Ground.Height(shaft.X, shaft.Z) + (n.Speed > 0 ? .10f : 0) });
        else at = Matrix4x4.CreateRotationX(-.235f) * Matrix4x4.CreateTranslation(L(Leans.X, Leans.Y)) * Place;
        Shaft.Draw(canvas, at, moves: true); float loose = float.Lerp(n.LooseBefore, n.Loose, canvas.Blend);
        if (loose <= 0) Wound.Draw(canvas, at, RenderPass.Color, true); else { if (loose < 1) Wound.Draw(canvas, Matrix4x4.CreateTranslation(0, -1.245f, 0) * Matrix4x4.CreateScale(1, 1 - loose, 1) * Matrix4x4.CreateRotationY(loose * 30) * Matrix4x4.CreateTranslation(0, 1.245f, 0) * at, RenderPass.Color, true); if (loose > .25f) Hangs.Draw(canvas, Matrix4x4.CreateScale(1, Min(1, loose * 1.1f), 1) * Matrix4x4.CreateTranslation(0, 1.245f * (1 - Min(1, loose * 1.1f)), 0) * at, RenderPass.Color, true); }
    }
}
