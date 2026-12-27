using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Folk;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Island;

/// <summary>
/// The two roofs. One family lives in two houses, with a gorge between them and a rope over it, and a basket on the rope that one pulls oneself across in. For seven years nobody has.
/// Each house believes that the other one took the bride. Over the middle, where neither of them can reach, one finds out who cut the line. The rope itself is new, and neither has bought it.
/// </summary>
internal static class TwoRoofs
{
    /// <summary>The middle of the gorge between both houses. West is minus, east is plus.</summary>
    private static readonly Vector3 Mid = new(-600, 0, 506); private const float West = 19.5f, East = 18.0f, Dock = 8.4f, Post = 10.4f, Boards = .14f, Hang = 2.5f;
    private static float Level(int s) => s < 0 ? West : East;
    private static Matrix4x4 Set(Vector3 at, float turn = 0) => Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at);
    private static float Dice(int k, uint row = 0) => Maker.Dice(k, 1501 + row);
    private static float Smooth(float a, float b, float at) => Easing.Smooth(Math.Clamp((at - a) / (b - a), 0, 1));

    // ---------------------------------------------------------------- the land

    /// <summary>Two ways leave the road side by side, and nobody walks from one to the other. Each climbs to its own house.</summary>
    private static readonly Vector3[][] Ways =
    [
        [new(-603.0f, 7.3f, 558), new(-611, 8.6f, 551), new(-622, 11.0f, 546), new(-634, 13.7f, 539), new(-641, 16.2f, 528), new(-639, 18.4f, 517), new(-632, West, 512.5f)],
        [new(-597.4f, 7.3f, 558), new(-590, 8.4f, 551), new(-579, 10.4f, 546), new(-567, 12.7f, 540), new(-559.5f, 15.0f, 530), new(-560, 16.9f, 519), new(-568, East, 512.5f)]
    ];
    private static bool Around(float x, float z) => x is > -668 and < -532 && z is > 452 and < 568;
    /// <summary>Metres to the nearer way, and how high it is there.</summary>
    private static (float Off, float High) Way(float x, float z)
    {
        float best = 99, high = 0; foreach (var way in Ways) for (int i = 0; i + 1 < way.Length; i++)
        {
            Vector3 a = way[i], b = way[i + 1]; float dx = b.X - a.X, dz = b.Z - a.Z, t = Math.Clamp(((x - a.X) * dx + (z - a.Z) * dz) / (dx * dx + dz * dz), 0, 1), ox = a.X + dx * t - x, oz = a.Z + dz * t - z, off = MathF.Sqrt(ox * ox + oz * oz); if (off < best) (best, high) = (off, a.Y + (b.Y - a.Y) * t);
        }
        return (best, high);
    }
    private static float Middle(float z) => Chasm.Middle(z);
    /// <summary>How far out of the gorge a point is: up to 3 is its ground, and from 9.6 on the land is as it was.</summary>
    private static float Off(float x, float z) { float rough = 1.5f * (SeededNoise.Value(new Vector2(x / 4.5f, z / 4.5f), 1502) - .5f) * Math.Clamp(MathF.Abs(z - Mid.Z) / 5, .25f, 1); return MathF.Max(MathF.Abs(x - Middle(z)) + rough, MathF.Max(3.2f + (481 - z) * .8f + rough, 3.2f + (z - 541) * .62f)); }
    private static float Bed(float z) => Mix(7.0f, 9.2f, Math.Clamp((541 - z) / 60, 0, 1));
    public static float Dig(float x, float z, float land)
    {
        if (!Around(x, z)) return land;
        foreach (int s in (int[])[-1, 1]) { float dx = (x - (Mid.X + s * 25)) / 1.35f, dz = z - Mid.Z, far = MathF.Sqrt(dx * dx + dz * dz); land = Mix(Level(s), land, Smooth(9.5f, 21, far)); }
        var (off, high) = Way(x, z); if (off < 9) land = Mix(high, land, Smooth(1.3f, 9, off));
        float gorge = Off(x, z); return Chasm.Dig(x, z, gorge > 9.8f ? land : MathF.Min(land, Mix(Bed(z) + .30f * SeededNoise.Value(new Vector2(x / 2, z / 2), 1503), land, Smooth(3.0f, 9.8f, gorge))));
    }

    public static bool Open(Vector3 p)
    {
        if (!Around(p.X, p.Z)) return false; if (Off(p.X, p.Z) < 11 || Way(p.X, p.Z).Off < 3) return true; /* From the road one sees both roofs. */ if (Ground.SegmentFar(p, new(-600, 0, 562), Yard(-1)) < 6.5f || Ground.SegmentFar(p, new(-600, 0, 562), Yard(1)) < 6.5f) return true;
        foreach (int s in (int[])[-1, 1]) if (MathF.Abs(p.X - (Mid.X + s * 25)) < 15 && MathF.Abs(p.Z - Mid.Z) < 12) return true; return false;
    }
    /// <summary>Where not even grass grows: the ways, the yards, under the floors.</summary>
    public static bool Tended(Vector3 p) => Worn(p) > .55f || Far(p, Hood) < 1.7f || Ground.SegmentFar(p, Hood, new(-600, 0, 545)) < 1.0f || Around(p.X, p.Z) && Off(p.X, p.Z) is > 3.6f and < 9.0f || Chasm.In(p.X, p.Z) > .1f;
    /// <summary>How much feet have worn the ground, from 0 to 1.</summary>
    public static float Worn(Vector3 p)
    {
        if (!Around(p.X, p.Z)) return 0; float best = 1.35f - Way(p.X, p.Z).Off; foreach (int s in (int[])[-1, 1]) { var q = Local(s, p); float yard = MathF.Max(MathF.Abs(q.X) - 5.0f, MathF.Max(-3.4f - q.Z, q.Z - 5.6f)), to = MathF.Max(MathF.Abs(p.Z - Mid.Z) - (q.Z > 15 ? 2.0f : 1.1f), q.Z - 21); best = MathF.Max(best, .9f - MathF.Min(yard, q.Z > 0 ? to : 9)); } return Math.Clamp(best, 0, 1);
    }

    // ---------------------------------------------------------------- the two houses

    private const float Ken = Farmhouse.Ken, X = 2.5f * Ken, Z = 1.5f * Ken, F = .44f, Plate = 2.75f, Lintel = 2.10f, House_ = 28.6f;
    private static Vector3 Yard(int s) => new(Mid.X + s * House_, Level(s), Mid.Z);
    /// <summary>A point of a house: X along its front, Z out of it to the gorge.</summary>
    private static Vector3 In(int s, float x, float y, float z) => Yard(s) + (s < 0 ? new Vector3(z, y, -x) : new Vector3(-z, y, x));
    private static Vector3 Local(int s, Vector3 p) { var q = p - Yard(s); return s < 0 ? new(-q.Z, q.Y, q.X) : new(q.Z, q.Y, -q.X); }
    private static float Turn(int s) => s < 0 ? MathF.PI / 2 : -MathF.PI / 2;
    private static readonly Vector3 Fire = new(1.8f, F, -.45f);

    public static void Solids(Plan plan)
    {
        Chasm.Solids(plan); var clear = new Vector4(1, 1, 1, 0); foreach (int s in (int[])[-1, 1])
        {
            void Box(float x0, float x1, float y0, float y1, float z0, float z1) => plan.Blocks.Add(new(In(s, (x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new((x1 - x0) / 2, (y1 - y0) / 2, (z1 - z0) / 2), new(1, 0, 0), clear)); const float t = .09f;
            Box(-X, X, -.4f, Plate + .6f, -Z - t, -Z + t); foreach (int q in (int[])[-1, 1]) Box(q * X - t, q * X + t, -.4f, Plate + .6f, -Z, Z); Box(-X, -X + Ken, -.4f, Plate, Z - t, Z + t); Box(X - Ken, X, F, Plate, Z - t, Z + t); Box(-.98f, -.82f, F, Plate, -Z, -.4f);
            Box(-.9f, X, -.4f, F, -Z, Z); Box(-.9f, X + .1f, .1f, F, Z, Z + .95f); Box(.5f, 1.8f, -.2f, .24f, Z + 1.0f, Z + 1.6f);
            // The landing, with a rail on both sides and nothing in front.
            float at = House_ - Post, end = House_ - Dock - .72f; Box(-1.35f, 1.35f, -1.2f, Boards, at - 1.5f, end); foreach (int q in (int[])[-1, 1]) { Box(q * 1.38f - .06f, q * 1.38f + .06f, Boards, 1.1f, at - .9f, end); plan.Post(In(s, q * 1.1f, 0, at), .10f, Hang + .5f); }
            plan.Post(In(s, 2.6f, -.2f, at - .6f), .12f, 1.5f);
        }
    }

    // ---------------------------------------------------------------- the basket

    /// <summary>Where the floor of the basket is, from 0 in the west to 1 in the east. Its weight pulls the rope down in the middle.</summary>
    private static Vector3 Hangs(float t) => new(Mid.X - Dock + 2 * Dock * t, Mix(West, East, t) + Boards - 4.8f * t * (1 - t), Mid.Z);
    private sealed class Ride { public float T, Was, Speed, Pull; public int Strokes, Calls; public bool In, Set; }
    private static readonly ConditionalWeakTable<ProjectGame, Ride> Rides = [];
    private static Ride Of(ProjectGame w) { var r = Rides.GetValue(w, _ => new()); if (!r.Set) { r.Set = true; string at = w.Fact("ropeway.at"); r.T = r.Was = at == "east" ? 1 : 0; /* Whoever comes back to a game that was left on the way sits in the basket again. */ if (at.StartsWith("over:") && int.TryParse(at[5..], out int part)) { r.T = r.Was = part / 1000f; Enter(w, r); w.Hunter.Feet = w.Hunter.FeetBefore = Hangs(r.T); } } return r; }
    public static void Forget(ProjectGame w) => Rides.Remove(w);
    private static void Enter(ProjectGame w, Ride r) { var h = w.Hunter; (r.In, r.Speed, r.Pull) = (true, 0, 0); h.Deck = by => { r.Pull = by.X * 60; return h.Feet; }; }
    private static void Leave(ProjectGame w, Ride r, int s) { var h = w.Hunter; (r.In, r.Speed) = (false, 0); h.Deck = null; h.Feet = h.FeetBefore = In(s, 0, Boards, House_ - Post - .5f); w.Facts["ropeway.at"] = s < 0 ? "west" : "east"; w.Cue("step", h.Feet, .9f); }

    /// <summary>One pulls hand over hand. The basket runs a little after each pull, and downhill it runs a little more.</summary>
    private static void Riding(ProjectGame w)
    {
        var r = Of(w); var h = w.Hunter; r.Was = r.T;
        if (r.In && h.Deck == null) { r.In = false; w.Facts["ropeway.at"] = r.T < .5f ? "west" : "east"; r.T = r.Was = r.T < .5f ? 0 : 1; }
        float down = (Hangs(Math.Clamp(r.T - .02f, 0, 1)).Y - Hangs(Math.Clamp(r.T + .02f, 0, 1)).Y) / (.04f * 2 * Dock), want = r.In ? Math.Clamp(r.Pull / 2.6f, -1, 1) : r.Calls;
        if (MathF.Abs(want) > .1f) { float beat = r.Strokes++ % 42 / 42f; if (beat == 0) { w.Cue("rub", Hangs(r.T) + new Vector3(0, 1.4f, 0), .7f); if (r.Strokes % 84 == 1) w.Cue("bench", Hangs(r.T) + new Vector3(0, 2.4f, 0), .5f); } r.Speed += want * .0013f * 4 * beat * (1 - beat); } else r.Strokes = 0;
        // Held by nothing but its own weight it rolls to the middle, slowly, and stays there.
        if (r.In || r.Calls != 0) { r.Speed = r.Speed * .955f + down * .00045f; r.T += r.Speed / (2 * Dock); if (r.T <= 0 || r.T >= 1) { if (MathF.Abs(r.Speed) > .004f) w.Cue("wood", Hangs(r.T), .8f); r.T = Math.Clamp(r.T, 0, 1); r.Speed = 0; if (r.Calls != 0) { r.Calls = 0; w.Facts["ropeway.at"] = r.T < .5f ? "west" : "east"; } } }
        if (!r.In) return; h.Feet = Hangs(r.T); r.Pull = 0; if (w.Tick % 20 == 0) w.Facts["ropeway.at"] = "over:" + (int)(r.T * 1000);
        if (r.T is > .30f and < .70f && w.Fact("ropeway.over") == "") { w.Facts["ropeway.over"] = "1"; w.Tell("From here both roofs are the same size.", 260); }
    }

    // ---------------------------------------------------------------- what happens

    private static string End(ProjectGame w) => w.Fact("ropeway.end");
    private static bool By(ProjectGame w, Vector3 at, float far) => Vector3.DistanceSquared(w.Hunter.Feet, at) < far * far;
    private static bool Night(ProjectGame w) => w.Hour is > 18.8f or < 5.8f;
    /// <summary>Where he and she sit: on the veranda by day, at the fire by night. With one roof both sit in her house.</summary>
    private static Vector3 Sits(ProjectGame w, int who) => End(w) == "one" ? Night(w) ? In(1, who < 0 ? .75f : 2.85f, F, .55f) : In(1, who < 0 ? .5f : 1.7f, F, Z + .42f) : Night(w) ? In(who, 1.8f, F, .65f) : In(who, 1.15f, F, Z + .42f);
    private static readonly Vector3 Hood = new(-600.6f, 0, 521.5f);

    public static void Tick(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return; Riding(w); if (!Of(w).In) Chasm.Tick(w); if (w.Tick % 60 == 0 && End(w) is "told" or "kept" && !By(w, Mid with { Y = West }, 75)) { w.Facts["ropeway.end"] = End(w) == "told" ? "one" : "two"; var r = Of(w); if (!r.In) { r.T = r.Was = 0; w.Facts["ropeway.at"] = "west"; } }
    }
    public static Vector3? Mouth(ProjectGame w, string text) { if (w.Chapter != Chapter.Free) return null; foreach (int s in (int[])[-1, 1]) if (By(w, Sits(w, s), End(w) == "one" ? 1.9f : 5)) return Sits(w, s) + new Vector3(0, .9f, 0); return null; }
    public static string? Thought(ProjectGame w) => End(w) switch { "one" or "told" => "One smoke. She cut the line herself.", "two" or "kept" => "Two smokes, and one bowl too many.", _ => w.Fact("ropeway.notch") != "" ? "Somebody cut the line over the middle. Neither house can reach that far." : w.Fact("ropeway.talk.west") != "" || w.Fact("ropeway.talk.east") != "" ? "Each house says that the other one took the bride." : null };

    /// <summary>Whoever has left the way finds the piece of it that lies as high as the feet. From the road below the point is the next bend of the way up to that house, not the roof behind the slope.</summary>
    private static (string, Vector3) Up(ProjectGame w, int side, string line, Vector3 goal)
    {
        var feet = w.Hunter.Feet; if (feet.Y > Level(side) - 1.2f || !Around(feet.X, feet.Z)) return (line, goal); var way = Ways[side < 0 ? 0 : 1]; int next = 0; float best = 1e6f;
        for (int i = 0; i + 1 < way.Length; i++) if (Ground.SegmentFar(feet, way[i], way[i + 1]) + 2 * MathF.Abs(feet.Y - Mix(way[i].Y, way[i + 1].Y, .5f)) is var far && far < best) (best, next) = (far, Far(feet, way[i + 1]) < 2.5f ? i + 2 : i + 1);
        if (best > 9 && next == 1) next = 0; return next < way.Length ? ("Go up the path to the house over the gorge", way[next] + new Vector3(0, 1.2f, 0)) : (line, goal);
    }
    /// <summary>What to do here now, in one plain line, and where. See Steps.</summary>
    internal static (string Do, Vector3 At)? Next(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return null; string end = End(w); var r = Of(w); int side = w.Hunter.Feet.X < Mid.X ? -1 : 1; bool saw = w.Fact("ropeway.notch") != "";
        if (r.In)
        {
            if (end == "" && !saw) return r.T is > .36f and < .64f ? ("[look] Look at the cut in the rim of the basket", Hangs(r.T) + Notch) : ("Walk forward to pull the basket to the middle", Hangs(.5f));
            int to = r.T < .5f ? -1 : 1; return (to < 0 ? r.T < .035f : r.T > .965f) ? ("[look] Climb out", In(to, 0, 1.0f, House_ - Post)) : ("Walk on to pull the basket to the house", In(to, 0, 1.0f, House_ - Post));
        }
        if (end is "one" or "two" && w.Fact("ropeway.thanks") == "") return end == "one" ? Up(w, 1, "[look] Look at the third bowl in her house", In(1, 1.12f, F + .12f, Z + .72f)) : Up(w, r.T < .5f ? -1 : 1, "[look] Lift the lid of the bowl in the basket", Hangs(r.T) + new Vector3(0, .30f, 0)); if (end != "") return null;
        if (saw || w.Fact("ropeway.talk.west") == "" && w.Fact("ropeway.talk.east") == "") return Up(w, side, (saw, side) switch { (true, < 0) => "[look] Tell the old man who cut the rope, or sit down with him", (true, _) => "[look] Tell the old woman who cut the rope, or sit down with her", (_, < 0) => "[look] Talk to the old man", _ => "[look] Talk to the old woman" }, Sits(w, side) + new Vector3(0, .85f, 0));
        if (side < 0 ? r.T < .02f : r.T > .98f) return ("[look] Climb into the basket over the gorge", Hangs(r.T) + new Vector3(0, .75f, 0)); return r.Calls == 0 ? ("[look] Pull the basket over", In(side, 0, 1.55f, House_ - Post + .2f)) : ("Wait until the basket is here", In(side, 0, 1.55f, House_ - Post + .2f));
    }
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free || !By(w, Mid with { Y = 14 }, 60)) yield break; var r = Of(w); string end = End(w); var basket = Hangs(r.T) + new Vector3(0, .75f, 0);
        if (r.In)
        {
            if (r.T is > .36f and < .64f && w.Fact("ropeway.notch") == "") yield return new("ropeway.notch", Hangs(r.T) + Notch, "Look at the cut in the rim", g => { g.Facts["ropeway.notch"] = "1"; g.Cue("rub", Hangs(r.T), .5f); g.Tell("Three cuts of a knife, down through a rope and into the wood. Whoever held it sat where you sit.", 620); }) { Reach = 2.4f };
            foreach (int s in (int[])[-1, 1]) if (s < 0 ? r.T < .035f : r.T > .965f) yield return new("ropeway.out", In(s, 0, 1.0f, House_ - Post), "Climb out", g => Leave(g, r, s)) { Reach = 3.2f }; yield break;
        }
        foreach (int s in (int[])[-1, 1])
        {
            var landing = In(s, 0, 1.0f, House_ - Dock - .4f); bool here = s < 0 ? r.T < .02f : r.T > .98f; if (!By(w, landing, 3.6f)) continue;
            if (here && end == "two" && w.Fact("ropeway.thanks") == "") yield return new("ropeway.thanks", basket - new Vector3(0, .45f, 0), "Lift the lid of the bowl", g => { g.Facts["ropeway.thanks"] = "1"; g.Charms++; g.Cue("wood", basket, .5f); g.Tell("Rice with chestnuts, still warm, and a charm on it instead of a leaf. Both of them look at something else.", 420); }) { Reach = 3.7f };
            else if (here) yield return new("ropeway.in", basket, "Climb into the basket", g => { r.Calls = 0; g.Cue("bench", basket, .8f); Enter(g, r); }) { Reach = 3.5f };
            else if (r.Calls == 0) yield return new("ropeway.call", In(s, 0, 1.55f, House_ - Post + .2f), "Pull the basket over", g => r.Calls = s) { Reach = 3 };
            var coil = In(s, 2.6f, 1.05f, House_ - Post - .6f); if (w.Fact("ropeway.thread") == "") yield return new("ropeway.thread", coil, "Look at the rope", g => { g.Facts["ropeway.thread"] = "1"; g.Cue("rub", coil, .5f); g.Tell("New, and better than it has to be. One red thread runs through it from end to end, silk, from the hem of a wedding sleeve.", 500); }) { Reach = 2.8f };
        }
        var hood = Ground.On(Hood, .25f); if (By(w, hood, 3.2f) && w.Fact("ropeway.hood") == "") yield return new("ropeway.hood", hood, "Lift the stone", g => { g.Facts["ropeway.hood"] = "1"; g.Cue("cloth", hood, .6f); g.Tell("A bride’s white hood, wet for seven years. It is folded in four, very neatly.", 480); }) { Reach = 2.8f };
        if (end == "one" && w.Fact("ropeway.thanks") == "") { var third = In(1, 1.12f, F + .12f, Z + .72f); if (By(w, third, 3)) yield return new("ropeway.thanks", third, "Look at the third bowl", g => { g.Facts["ropeway.thanks"] = "1"; g.Charms++; g.Cue("wood", third, .4f); g.Tell("Two bowls are empty. The third is full, and warm, and there is a charm under it.", 440); }) { Reach = 2.8f }; }
        foreach (int s in (int[])[-1, 1])
        {
            var feet = Sits(w, s); if (!By(w, feet, 3.3f)) continue; var face = feet + new Vector3(0, .85f, 0); string side = s < 0 ? "west" : "east";
            if (end == "" && w.Fact("ropeway.notch") != "")
            {
                var to = Unit(Flat(feet - w.Hunter.Feet)); Vector3 Beside(float by) => new(-to.Z * by, 0, to.X * by);
                yield return new("ropeway.say.told", face + Beside(-.42f), "Say: “She cut the line herself.”", g => { g.Facts["ropeway.end"] = "told"; g.Cue("sigh", face, .6f); g.Speak(s < 0 ? "“Herself,” he says, after a long while. Then he laughs, once. “Seven years she has hated me for nothing. She will be furious.”" : "“Herself,” she says. She puts the lid on the pot and takes it off again. “Is he eating, that fool?”", 620); }) { Reach = 3.1f };
                yield return new("ropeway.say.kept", face + Beside(.42f), "Say nothing, and sit down for a while", g => { g.Facts["ropeway.end"] = "kept"; g.Cue("sigh", face, .6f); g.Speak(s < 0 ? "He pushes half of his rice over to you. “Hers is better,” he says, and looks round, in case she heard it." : "She gives you a bowl. “I always cook one too many,” she says. “It is the pot. It is too large.” She has cooked in it since her wedding.", 560); }) { Reach = 3.1f }; yield break;
            }
            yield return new("ropeway.talk." + side, face, s < 0 ? "Talk to the old man" : "Talk to the old woman", g =>
            {
                string key = "ropeway.talk." + side; int n = int.TryParse(g.Fact(key), out int was) ? was : 0; g.Facts[key] = (n + 1).ToString();
                g.Speak(end switch
                {
                    "told" => s < 0 ? "“I shall need my good jacket,” he says." : "“He will want the seat by the fire,” she says. “He can want.”",
                    "one" => s < 0 ? "“She burns the rice,” he says, so that she hears it. “Every evening.” His bowl is empty." : "“He snores,” she says. “I had forgotten that. It is like having the mill back.”",
                    "kept" or "two" => s < 0 ? "“Two smokes,” he says and looks over the gorge. “As long as there are two, everything is as it should be.”" : "“If his chimney is cold one morning, I shall know,” she says. “Then I shall go over. Not before.”",
                    _ => (s < 0, n) switch
                    {
                        (true, 0) => "“My daughter’s name was on the comb,” he says. “My brother’s wife pulled her over there in the night, to hide her. Ask her where she is.”",
                        (true, 1) => "“The rope? New every autumn. One morning it hangs there. She wants me to see that she can afford it.”",
                        (true, _) => "“I heard the wheel that night,” he says. “It ran to the middle, and stopped.”",
                        (false, 0) => "“I had the bed warm for the girl,” she says. “And then he pulled her back and gave her to them. His own child.”",
                        (false, 1) => "“He buys a new rope every autumn,” she says. “So that I have to look at it.”",
                        _ => "“I pulled,” she says. “I pulled, and the line came by itself. There was nothing on it.”"
                    }
                }, 470);
            }) { Reach = 3 };
        }
    }
    private static readonly Vector3 Notch = new(.04f, .84f, -.60f);

    /// <summary>ropeway:road, west, east, landing, middle, below, and one or two for what became of them.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        string word = words.Length > 1 ? words[1] : "road"; if (word == "middle") w.Facts["ropeway.at"] = "over:470"; if (word is "one" or "two") { w.Facts["ropeway.notch"] = "1"; w.Facts["ropeway.end"] = word; }
        var (at, to) = word switch
        {
            "west" => (In(-1, .8f, 0, Z + 4.2f), Yard(-1)), "east" or "one" => (In(1, .8f, 0, Z + 4.2f), Yard(1)), "landing" => (In(-1, .3f, 0, House_ - Post - 3.5f), Mid), "middle" => (Hangs(.47f), Mid + new Vector3(3, 0, 60)), "below" => (Ground.On(new(-600.3f, 0, 527)), Mid),
            "two" => (In(-1, .2f, 0, House_ - Post - 1.2f), Mid), _ => (Ground.On(new(-600, 0, 563)), Mid)
        };
        return (at, Math.Atan2(at.X - to.X, at.Z - to.Z));
    }

    // ---------------------------------------------------------------- what stands there

    private static readonly Look Beam = Looks.Smoked, Board = Looks.Damp, Rope = new("rope", new Wear(.45f, 0, .1f) { Tint = new(.95f, .88f, .72f, .9f) }), Old = new("rope", new Wear(.6f, 0, .7f) { Tint = new(.80f, .76f, .62f, .9f) }), Red = new("canvas", new Wear(.3f) { Tint = new(.72f, .10f, .08f, 1) }), Linen = new("canvas", new Wear(.4f, 0, .35f) { Tint = new(1.25f, 1.24f, 1.18f, 1), Both = true });
    private static readonly ThatchRoof Roof = new() { Long = X + 1.05f, Deep = Z + 1.15f, Eave = 2.42f, Ridge = 6.45f, Gable = 5.0f, Top = 3.15f };

    private static House Home(string id, int seed) => new(id, (m, fine, inside) =>
    {
        void Post_(float x, float z) { m.Stone(Looks.Field, new(x, .02f, z), new(.44f, .30f, .40f), x + z + seed, .7f, null, 12); m.Timber(Looks.Cedar, new(x, .12f, z), new(x, Plate, z), .15f, .15f, Vector3.UnitX, new(.70f, .64f, .58f), .005f, default, .012f); }
        for (int i = 0; i < 6; i++) foreach (int q in (int[])[-1, 1]) Post_(-X + i * Ken, q * Z); for (int i = 1; i < 3; i++) foreach (int q in (int[])[-1, 1]) Post_(q * X, -Z + i * Ken);
        foreach (int q in (int[])[-1, 1]) { m.Timber(Beam, new(-X - .28f, Plate + .02f, q * Z), new(X + .28f, Plate + .03f, q * Z), .17f, .22f, Vector3.UnitZ, null, .008f); m.Timber(Beam, new(q * X, Plate - .18f, -Z - .3f), new(q * X, Plate - .17f, Z + .3f), .16f, .22f, Vector3.UnitX, null, .008f); }
        void Fill(Farmhouse.Bay b, float low, float high, bool back = true) => Farmhouse.Fill(m, b, low, high, false, false, back); void Wall(Farmhouse.Bay b) { Fill(b, 1.02f, Plate - .1f); m.Flat(Looks.Sooty, b.On(.05f, .20f, -.028f), b.Along * (Ken - .1f), new(0, .84f, 0), -b.Out, null, 4, 3, .006f); Farmhouse.Boarding(m, b, 1.05f, Board); }
        for (int i = 0; i < 5; i++) Wall(Farmhouse.Back(X - i * Ken, -Z)); for (int i = 0; i < 3; i++) { Wall(Farmhouse.Left(-Z + i * Ken, -X)); Wall(Farmhouse.Right(Z - i * Ken, X)); }
        // The front: a wall, the door that stands open, the room that looks at the other house, and paper.
        Wall(Farmhouse.Front(-X, Z)); for (int i = 1; i < 5; i++) { var b = Farmhouse.Front(-X + i * Ken, Z); m.Timber(Beam, b.On(-.02f, Lintel + .03f), b.On(Ken + .02f, Lintel + .03f), .14f, .11f, b.Out, null, .003f); Fill(b, Lintel + .09f, Plate - .1f, false); }
        for (int i = 0; i < 6; i++) m.Timber(Looks.Cedar, new(-X + .16f + i * .28f, .10f, Z + .13f), new(-X + .16f + i * .28f, Lintel, Z + .13f), .275f, .03f, Vector3.UnitX, new Vector3(.64f, .56f, .48f) * (.85f + .3f * Dice(i + seed)), .002f); foreach (float y in (float[])[.4f, 1.8f]) m.Timber(Looks.Cedar, new(-X + .03f, y, Z + .165f), new(-X + 1.70f, y, Z + .165f), .09f, .035f, Vector3.UnitY, new(.55f, .48f, .42f), .002f);
        var last = Farmhouse.Front(X - Ken, Z); for (int i = 0; i < 2; i++) Farmhouse.Paper(m, last, .08f + i * .82f, F + .035f, .84f, Lintel - F - .075f, i == 0 ? .03f : -.01f, 3, 5, .30f, i * 7 + seed);
        var straw = new Maker { Coarse = m.Coarse }; Roof.Build(straw, fine, 900); m.Take(straw.Less(.55f)); Maker poles = new() { Coarse = m.Coarse }, dark = new() { Coarse = m.Coarse }; Farmhouse.Rafters(poles, dark, Roof, X, Z); m.Take(poles.Less(.16f)); inside.Take(dark.Less(.16f));
        // The floor of the room and the veranda before it, worn where somebody sits and looks over.
        for (int i = 0; i < 29; i++) { float z = -Z + .10f + i * .186f; m.Timber(Looks.Floor, new(-.9f, F - .02f, z), new(X - .05f, F - .02f, z), .183f, .036f, Vector3.UnitZ, new Vector3(.95f, .9f, .85f) * (.78f + .35f * Dice(i + seed, 1)), .0014f); }
        for (int i = 0; i < 5; i++) m.Timber(Looks.Floor, new(-1.0f, F - .03f, Z + .10f + i * .185f), new(X + .12f, F - .03f, Z + .10f + i * .185f), .181f, .036f, Vector3.UnitZ, new Vector3(.95f, .93f, .88f) * (.8f + .25f * Dice(i + seed, 2)), .0016f);
        m.Timber(Board, new(-1.0f, F - .115f, Z + .86f), new(X + .12f, F - .115f, Z + .86f), .10f, .12f, Vector3.UnitZ, null, .004f); m.Timber(Board, new(-.9f, F - .22f, -Z), new(-.9f, F - .22f, Z), .12f, .38f, Vector3.UnitX, null, .004f); for (int i = 0; i < 4; i++) { float x = -.88f + i * 1.8f; m.Stone(Looks.Field, new(x, .04f, Z + .86f), new(.32f, .20f, .28f), i + seed, .6f, null, 12); m.Timber(Board, new(x, .10f, Z + .86f), new(x, F - .17f, Z + .86f), .10f, .10f, null, null, .004f); }
        m.Slab(Looks.Granite, new(1.15f, .06f, Z + 1.3f), new(1.24f, .34f, .56f), .02f + seed); foreach (float x in (float[])[-1.0f, X + .06f]) m.Log(Looks.Cedar, new(x, .05f, Z + .95f), new(x, Roof.Under(0, Z + .93f) - .10f, Z + .93f), .062f, .052f, new(.02f, 0, 0), new(.68f, .62f, .56f), .05f); m.Log(Looks.Cedar, new(-1.3f, Roof.Under(0, Z + .93f) - .08f, Z + .93f), new(X + .4f, Roof.Under(0, Z + .93f) - .08f, Z + .93f), .058f, .05f, default, new(.66f, .6f, .54f), .04f);
        // Half a wall beside the earth floor, and the hearth with its pot.
        inside.Flat(Looks.Room, new(-.86f, F, -Z), new(0, 0, Z - .4f), new(0, Plate - F, 0), Vector3.UnitX, null, 6, 8, .004f); inside.Flat(Looks.Room, new(-.94f, 0, -Z), new(0, 0, Z - .4f), new(0, Plate, 0), -Vector3.UnitX, null, 6, 8, .004f); inside.Timber(Beam, new(-.9f, 0, -.4f), new(-.9f, Plate, -.4f), .14f, .14f, null, null, .005f);
        foreach (int q in (int[])[-1, 1]) { inside.Timber(Beam, new(Fire.X - .56f, F + .015f, Fire.Z + q * .5f), new(Fire.X + .56f, F + .015f, Fire.Z + q * .5f), .12f, .07f, Vector3.UnitZ, null, .002f); inside.Timber(Beam, new(Fire.X + q * .5f, F + .015f, Fire.Z - .5f), new(Fire.X + q * .5f, F + .015f, Fire.Z + .5f), .12f, .07f, Vector3.UnitX, null, .002f); }
        inside.Sheet(Looks.Ash, (u, v) => new(Fire.X + (u - .5f) * .92f, F + .012f + .035f * Maker.Wave(u * 6, v * 6, 1520), Fire.Z + (v - .5f) * .92f), 12, 12, Vector3.UnitY, (u, v) => new(u, v)); for (int i = 0; i < 7; i++) inside.Log(Looks.Coal, new(Fire.X + .16f * MathF.Sin(i * .9f), F + .05f, Fire.Z + .16f * MathF.Cos(i * .9f)), new(Fire.X + .04f * MathF.Sin(i * .9f), F + .10f, Fire.Z + .04f * MathF.Cos(i * .9f)), .026f, .022f, default, null, .1f, 7);
        inside.Tube(Looks.Bamboo, [new(Fire.X, Plate + .9f, Fire.Z), new(Fire.X, F + .62f, Fire.Z)], _ => .022f, null, 8); Things.Put(inside, new(Fire.X, F + .17f, Fire.Z), .4f + seed, q => Things.Kettle(q, .17f));
        inside.Timber(Beam, new(-.9f, Plate + .02f, Fire.Z), new(X, Plate + .03f, Fire.Z), .16f, .2f, Vector3.UnitZ, null, .008f);
        Things.Put(inside, new(3.9f, F, -2.15f), 0, q => Things.Chest(q, .95f, .85f, .45f)); Things.Put(inside, new(1.8f, F, .65f), 0, Things.Seat); Things.Put(inside, new(-3.7f, 0, -2.2f), .3f, q => Things.Jar(q, .72f)); Things.Put(inside, new(-2.9f, 0, -2.25f), 1.3f, q => Things.Jar(q, .55f)); Things.Put(inside, new(-4.1f, 0, .4f), 0, q => Things.Tub(q, .32f, .36f, false, .2f));
        Things.Put(fine, new(-1.9f, 0, -Z - .75f), 0, q => Things.Firewood(q, 2.4f, 1.0f, .42f)); Things.Put(fine, new(-X - .25f, 0, 1.6f), 1.5f, Things.Broom, .10f); for (int i = 0; i < 3; i++) Things.Put(fine, new(2.6f + i * .5f, Roof.Under(0, Z + .93f) - .15f, Z + .93f), 0, q => Things.Persimmons(q, .9f, i + seed));
    }, 8) { Plain = 30 };
    private static readonly House HisHouse = Home("roofs-west", 3), HerHouse = Home("roofs-east", 47);

    /// <summary>The landing of one side: boards over the edge, two posts with a beam and a wheel, and the end of the old rope. X along the edge, Z out over the gorge, its middle at the posts.</summary>
    private static readonly House Landing = new("roofs-landing", (m, fine, _) =>
    {
        float end = Post - Dock - .72f; for (int i = 0; i < 13; i++) { float z = -1.42f + i * .195f; if (z > end) break; m.Timber(Looks.Cedar, new(-1.4f - .05f * Dice(i, 5), Boards - .025f, z), new(1.4f + .05f * Dice(i, 6), Boards - .025f, z), .188f, .05f, Vector3.UnitZ, new Vector3(.75f, .70f, .62f) * (.75f + .4f * Dice(i, 7)), .003f); }
        foreach (int q in (int[])[-1, 1])
        {
            m.Log(Beam, new(q * 1.0f, -.05f, -1.6f), new(q * 1.0f, -.05f, end + .04f), .10f, .09f, default, null, .05f, 10); m.Log(Beam, new(q * 1.0f, -.12f, end - .15f), new(q * .9f, -2.9f, -1.6f), .085f, .08f, default, null, .05f, 9);
            m.Log(Beam, new(q * 1.1f, -.4f, 0), new(q * 1.04f, Hang + .42f, 0), .12f, .10f, new(.03f, 0, 0), null, .06f, 12); m.Log(Beam, new(q * 1.1f, .1f, -1.45f), new(q * 1.07f, Hang * .75f, -.05f), .07f, .06f, default, null, .05f, 9); m.Lash(Rope, new(q * 1.05f, Hang + .24f, 0), Vector3.UnitZ, .13f, .012f, 5);
            foreach (float z in (float[])[-.9f, end - .06f]) m.Log(Looks.Cedar, new(q * 1.38f, -.1f, z), new(q * 1.38f, 1.12f, z), .045f, .04f, default, null, .05f, 8); foreach (float y in (float[])[.62f, 1.05f]) m.Bamboo(Looks.Bamboo, new(q * 1.38f, y, -1.0f), new(q * 1.38f, y + .02f, end + .1f), .028f, new(.7f, .62f, .5f), 8);
        }
        m.Log(Beam, new(-1.5f, Hang + .27f, 0), new(1.5f, Hang + .30f, 0), .115f, .10f, new(0, .03f, 0), null, .06f, 12);
        // The wheel that the pulling line runs over. Its groove is bright.
        for (int i = 0; i < 2; i++) m.Turned(Beam, new(.36f + i * .07f, Hang - .06f, .02f), [new(0, 0), new(.17f, 0), new(.19f, .012f), new(.17f, .03f), new(0, .03f)], null, 20, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -MathF.PI / 2)); m.Log(Looks.Iron, new(.28f, Hang - .06f, .02f), new(.52f, Hang - .06f, .02f), .014f, .014f, default, null, 0, 7); foreach (float x in (float[])[.29f, .51f]) m.Timber(Beam, new(x, Hang - .12f, .02f), new(x, Hang + .2f, .02f), .05f, .03f, Vector3.UnitZ, null, .002f);
        // What is left of the new rope hangs on a post, and beside it the stump of the old one is still tied.
        m.Log(Looks.Cedar, new(2.6f, -.3f, -.6f), new(2.58f, 1.5f, -.6f), .085f, .075f, default, null, .06f, 10); fine.Tube(Rope, [.. Enumerable.Range(0, 97).Select(i => { float a = i * .52f, r = .17f + .012f * MathF.Sin(i * 1.7f); return new Vector3(2.6f + r * 1.0f * MathF.Sin(a), 1.05f - .30f * (1 - MathF.Cos(a)) - .012f * (i % 9), -.48f + .012f * (i / 12)); })], _ => .014f, null, 6); fine.Tube(Red, [.. Enumerable.Range(0, 97).Select(i => { float a = i * .52f, r = .17f + .012f * MathF.Sin(i * 1.7f); return new Vector3(2.6f + r * 1.0f * MathF.Sin(a) + .004f * MathF.Sin(i * 2.4f), 1.05f - .30f * (1 - MathF.Cos(a)) - .012f * (i % 9) + .008f * MathF.Cos(i * 2.4f), -.466f + .012f * (i / 12)); })], _ => .0045f, null, 4);
        m.Lash(Old, new(-1.08f, .55f, 0), Vector3.UnitY, .125f, .016f, 4);
    }, 4) { Plain = 40 };

    /// <summary>The basket with its floor at zero. The bow over it carries two wheels that run on the rope.</summary>
    private static readonly House Tub = new("roofs-basket", (m, fine, _) =>
    {
        const float wide = .62f, high = .84f; for (int i = 0; i < 7; i++) { float z = -.5f + i * .167f, half = MathF.Sqrt(wide * wide - z * z) - .02f; m.Timber(Looks.Cedar, new(-half, -.02f, z), new(half, -.02f, z), .16f, .035f, Vector3.UnitZ, new Vector3(.8f, .72f, .62f) * (.8f + .3f * Dice(i, 9)), .002f); }
        for (int i = 0; i < 26; i++) { float a = i * MathF.Tau / 26; m.Bamboo(Looks.Bamboo, new(wide * .96f * MathF.Cos(a), -.05f, wide * .96f * MathF.Sin(a)), new(wide * 1.02f * MathF.Cos(a), high - .02f, wide * 1.02f * MathF.Sin(a)), .013f, new(.78f, .66f, .48f), 6); }
        for (int k = 0; k < 11; k++) { float y = .02f + k * .072f; int odd = k % 2; m.Tube(Looks.Cane, [.. Enumerable.Range(0, 53).Select(i => { float a = i * MathF.Tau / 52, r = wide * (.96f + .06f * y / high) + ((i + odd * 2) % 4 < 2 ? .020f : -.020f); return new Vector3(r * MathF.Cos(a), y, r * MathF.Sin(a)); })], _ => .024f, new Vector3(.80f, .66f, .46f) * (.8f + .3f * Dice(k, 10)), 5); }
        // The rim is one bent piece of wood. Somebody has cut into it, three times at the same spot.
        m.Tube(Looks.Hinoki, [.. Enumerable.Range(0, 41).Select(i => { float a = i * MathF.Tau / 40; return new Vector3(wide * 1.03f * MathF.Cos(a), high, wide * 1.03f * MathF.Sin(a)); })], _ => .036f, new(.62f, .50f, .36f), 9); foreach (float x in (float[])[0, .035f, .075f]) fine.Timber(Looks.Black, new(x, high + .030f, -.665f), new(x + .008f, high + .032f, -.615f), .008f, .018f, Vector3.UnitX, new(.35f), 0);
        foreach (int q in (int[])[-1, 1]) { foreach (int e in (int[])[-1, 1]) Holds(m, q, e, wide, high); m.Turned(Beam, new(q * .30f, Hang - Boards + .045f, -.025f), [new(0, 0), new(.085f, 0), new(.066f, .025f), new(.085f, .05f), new(0, .05f)], null, 16, Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI / 2)); foreach (int e in (int[])[-1, 1]) m.Timber(Beam, new(q * .30f, 2.16f, e * .042f), new(q * .30f, Hang - Boards + .10f, e * .042f), .05f, .02f, Vector3.UnitX, null, .002f); }
        m.Timber(Beam, new(-.44f, 2.2f, 0), new(.44f, 2.2f, 0), .06f, .07f, Vector3.UnitZ, null, .003f);
    }, 1.6f) { Plain = 30 };

    /// <summary>One of the four ropes that hold the basket. It goes round the rim and back into itself: a splice, thick at first and then thinner, tied off with a cord where it ends.</summary>
    private static void Holds(Maker m, int q, int e, float wide, float high)
    {
        int id = q + 1 + (e + 1) / 2; const float r = .0105f; Vector3 top = new(q * .30f, 2.20f, e * .012f), rim = Vector3.Normalize(new Vector3(q * .40f, 0, e * .49f)) * (wide * 1.03f) + new Vector3(0, high, 0), way = Vector3.Normalize(top - rim), across = Vector3.Normalize(new Vector3(rim.X, 0, rim.Z)), eye = rim + way * .115f;
        Laid.Rope(m, Rope, [eye, Vector3.Lerp(eye, top, .33f), Vector3.Lerp(eye, top, .67f), top], s => r * (1 + .62f * (1 - Easing.Smooth(Math.Clamp((s - .05f) / .20f, 0, 1)))), .085f, 80, 10 + id); if (m.Coarse) return;
        // The eye that holds the rim, and next to it a second turn that somebody added later.
        var round = new Vector3[11]; for (int i = 0; i <= 10; i++) { var (sin, cos) = MathF.SinCos(MathF.PI * (-.20f + 1.40f * i / 10)); round[i] = rim + across * (.049f * cos) - Vector3.UnitY * (.049f * sin); } Laid.Rope(m, Rope, [eye + across * .006f, .. round, eye - across * .006f], _ => r, .085f, 60, 20 + id);
        m.Lash(Old, rim + way * .150f, way, r * 1.45f, .0030f, 6); m.Lash(Old, rim + way * .345f, way, r * 1.02f, .0028f, 5); m.Lash(Rope, rim + Vector3.Cross(Vector3.UnitY, across) * .035f, Vector3.Cross(Vector3.UnitY, across), .037f, .0060f, 3, false);
        // Three ends of the splice stick out, because nobody cuts them off as long as they hold.
        for (int k = 0; k < 3; k++) { var x = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitZ)); var y = Vector3.Cross(way, x); var (sin, cos) = MathF.SinCos(k * 2.1f + id); var off = x * cos + y * sin; var from = rim + way * (.19f + .045f * k) + off * (r * 1.1f); m.Tube(Rope, [from, from + way * .012f + off * .006f, from + way * .020f + off * .016f - Vector3.UnitY * .003f], t => .0048f * (1 + .35f * t), null, 6, null, 0, true, .05f); for (int h = 0; h < 7; h++) { var tip = from + way * .020f + off * .016f; m.Tube(Rope, [tip, tip + (off + way * (.8f * Dice(id * 30 + k * 7 + h, 61)) + Vector3.Cross(way, off) * (Dice(id * 30 + k * 7 + h, 62) - .5f)) * .013f], _ => .0006f, null, 3); } }
    }

    private static readonly House Meal = new("roofs-bowl", (m, _, _) => { Things.Bowl(m, Looks.Bowl, .10f, .075f); m.Turned(Looks.Red, new(0, .07f, 0), [new(.098f, 0), new(.094f, .010f), new(.05f, .028f), new(.028f, .030f), new(.030f, .044f), new(0, .044f)], null, 24); }, .3f) { Throws = false };
    private static readonly House Eaten = new("roofs-eaten", (m, _, _) => Things.Bowl(m, Looks.Bowl, .10f, .075f), .3f) { Throws = false };
    private static readonly House Folded = new("roofs-hood", (m, _, _) => { for (int k = 0; k < 3; k++) { int id = k; m.Sheet(Linen, (u, v) => new((u - .5f) * (.44f - .02f * id), .03f + .018f * id + .02f * Maker.Wave(u * 4 + id, v * 3, 1530) - .05f * MathF.Pow(MathF.Abs(u - .5f) * 2, 4), (v - .5f) * (.34f - .015f * id)), 14, 11, Vector3.UnitY, (u, v) => new(u * .4f, v * .3f)); } m.Stone(Looks.Pebble, new(.03f, .11f, 0), new(.24f, .13f, .18f), .6f, .3f, null, 14); }, .5f);

    /// <summary>The old line of the pulling rope down both walls of the gorge, and pebbles on the ground in front of it. All of it in the place where it stands.</summary>
    private static readonly House Rocks = new("roofs-rocks", (m, fine, _) =>
    {
        bool far = m.Coarse; Vector3 At(float x, float z, float up) => new Vector3(x, Ground.Height(x, z) + up, z) - new Vector3(Mid.X, 0, Mid.Z);
        for (int i = 0; i < (far ? 0 : 60); i++) { float z = 520 + 26 * Dice(i, 17), x = Middle(z) + (Dice(i, 18) - .5f) * 6, r = .04f + .09f * Dice(i, 19) * Dice(i, 20); fine.Stone(Looks.Pebble, At(x, z, r * .1f), new Vector3(1.3f, .8f, 1) * r * 2, i, .3f, null, 8); }
        // The old line hangs down on both sides, and both ends are cut, not torn.
        foreach (int s in (int[])[-1, 1]) m.Tube(Old, [.. Enumerable.Range(0, 34).Select(i => { float x = Mid.X + s * (Post - i * .26f), z = Mid.Z + s * -1.12f + .25f * MathF.Sin(i * .5f); return i == 0 ? new Vector3(s * Post, Level(s) + .55f, z - Mid.Z) : At(x, z, .05f + (x * s > (Mid.X * s + Post - 1.6f) ? .12f : 0)); })], _ => far ? .03f : .017f, null, far ? 3 : 6);
    }, 34) { Plain = 60, Casts = 0b0111 };

    private static readonly House Line = new("roofs-line", (m, _, _) => { m.Tube(Rope, [new(0, 0, 0), new(0, 0, 1)], _ => 1, null, 6); }, 1) { Throws = false };
    private static readonly PuffField Smoke = new(80, new PuffStyle { Erosion = .35f, Translucency = .45f, Billows = 1.1f, Strokes = 1 });

    public static IEnumerable<Action> Parts() { foreach (var h in (House[])[Rocks, HisHouse, HerHouse, Landing, Tub, Folded, Meal, Eaten, Line]) for (int i = 0; i < 3; i++) yield return () => h.Ahead(); yield return () => Laid.Ahead(); yield return () => Laid.Ahead(); foreach (var part in Chasm.Parts()) yield return part; }

    /// <summary>A rope from one point to another, as thick as it is seen from there.</summary>
    private static void Taut(Canvas canvas, Vector3 a, Vector3 b, float thick, int copy)
    {
        float away = Vector3.Distance(canvas.Eye, (a + b) / 2), r = MathF.Max(thick, away * .0006f); var on = b - a; var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, on)); var up = Vector3.Normalize(Vector3.Cross(on, side)); side *= r; up *= r;
        Line.Draw(canvas, new(side.X, side.Y, side.Z, 0, up.X, up.Y, up.Z, 0, on.X, on.Y, on.Z, 0, a.X, a.Y, a.Z, 1), moves: true, copy: copy);
    }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return; float far = Vector3.Distance(canvas.Eye, Mid with { Y = West }), t = canvas.Time; string end = End(w); bool night = Night(w); Smokes(canvas, w, end);
        if (far > 420 || Rocks.Beside() | Chasm.Beside() | HisHouse.Beside() | HerHouse.Beside() | Landing.Beside() | Tub.Beside()) { if (Show.Stage == null || far > 420) return; while (Rocks.Ahead() | Chasm.Walls.Ahead() | HisHouse.Ahead() | HerHouse.Ahead() | Landing.Ahead() | Tub.Ahead() | Laid.Ahead()) { } }
        Rocks.Draw(canvas, Matrix4x4.CreateTranslation(Mid)); Chasm.Draw(canvas, w); foreach (int s in (int[])[-1, 1]) { (s < 0 ? HisHouse : HerHouse).Draw(canvas, Set(Yard(s), Turn(s))); Landing.Draw(canvas, Set(In(s, 0, 0, House_ - Post), Turn(s)), copy: s + 1); }
        var ride = Of(w); float at = float.Lerp(ride.Was, ride.T, canvas.Blend), swing = ride.In || ride.Calls != 0 ? .035f : .012f; var feet = Hangs(at); var tilt = Matrix4x4.CreateTranslation(0, -Hang, 0) * Matrix4x4.CreateRotationX(ride.In ? 0 : swing * MathF.Sin(t * 1.3f)) * Matrix4x4.CreateRotationZ(Math.Clamp(-ride.Speed * 1.6f, -.08f, .08f) * (ride.In ? 0 : 1)) * Matrix4x4.CreateTranslation(0, Hang, 0);
        // Each pull gives a little: the basket sinks and leans, the rope in front of the hands comes tight, and the one behind them goes slack.
        float beat = ride.Strokes > 0 && (ride.In || ride.Calls != 0) ? (ride.Strokes - 1 + canvas.Blend) % 42 / 42 : 0, give = 4 * beat * (1 - beat), to = ride.Speed < 0 ? -1 : 1; if (ride.In) { feet.Y -= .022f * give; tilt = Matrix4x4.CreateTranslation(0, -Hang, 0) * Matrix4x4.CreateRotationZ(.014f * give * to) * Matrix4x4.CreateRotationX(.007f * MathF.Sin(t * 1.3f)) * Matrix4x4.CreateTranslation(0, Hang, 0); }
        if (far < 160) Tub.Draw(canvas, tilt * Matrix4x4.CreateTranslation(feet), moves: true);
        // The rope that carries bends where the wheels are, and the thin one beside it pulls.
        var hook = feet + new Vector3(0, Hang - Boards, 0); Vector3 Top(int s) => In(s, 0, Hang + .16f, House_ - Post); bool close = Vector3.DistanceSquared(canvas.Eye, feet) < 49 && (Show.Still || !Laid.Beside()); var wheel = new Vector3(.3f, 0, 0); void Both(Vector3 left, Vector3 a, Vector3 b, Vector3 right, float thick, int copy)
        {
            // Close by it is laid rope, and further on a plain one that starts inside of it.
            float near = close ? Laid.Length * thick / Laid.Thick * .8f : 0; void One(Vector3 held, Vector3 end, int own) { var way = Vector3.Normalize(end - held); if (Vector3.Distance(held, end) < near * 1.4f) { Taut(canvas, held, end, thick, own); return; } Taut(canvas, held, end - way * near, thick * (close ? .9f : 1), own); if (close) Laid.Draw(canvas, held, end, thick, own); }
            One(left, a, copy); One(right, b, copy + 2); if (close && copy > 0) Laid.Between(canvas, a, b, thick, copy); else Taut(canvas, a, b, thick, copy + 1);
        }
        Both(Top(-1), hook - wheel, hook + wheel, Top(1), .020f, 0);
        if (far < 120) { var pull = feet + new Vector3(0, 1.62f, -.36f); Vector3 Hand(int s) => pull + new Vector3(s * .45f, s == to ? -.035f * give : -.02f - .085f * give, s == to ? .03f * give : 0); Both(In(-1, .36f, Hang + .12f, House_ - Post), Hand(-1), Hand(1), In(1, -.36f, Hang + .12f, House_ - Post), .011f, 3); }
        var lit = new List<Instance>(); void Burn(Vector3 p, float size, float least, float strong, int own) { if (Wayside.Burning(canvas, p, size, least, strong, own) is { } one) lit.Add(one); }
        foreach (int s in (int[])[-1, 1])
        {
            if (end == "one" && s < 0) continue; var fire = In(s, Fire.X, Fire.Y + .14f, Fire.Z); float strong = night ? 1 : .45f, flicker = 1 + .10f * MathF.Sin(t * 7.1f + s) + .05f * MathF.Sin(t * 12.7f); Burn(fire, .30f, night ? .005f : .002f, 1.5f * strong * flicker, 70 + s);
            if (far < 90) canvas.Lights.Add(LocalLight.Point(fire + new Vector3(0, .25f, 0), new Vector3(1, .50f, .20f) * 1.5f * strong * flicker, 7.5f, false) with { Scatter = .05f });
        }
        // His house is empty now. A lamp burns on its landing, for somebody who may come from that side.
        if (end == "one") { var lamp = In(-1, -.55f, Hang - .18f, House_ - Post + .02f); Finds.Lantern(canvas, lamp, .8f); Burn(lamp, .28f, .007f, 1.3f, 74); if (far < 80) canvas.Lights.Add(LocalLight.Point(lamp - new Vector3(0, .25f, 0), new Vector3(1, .52f, .22f) * .9f, 8, false) with { Scatter = .08f }); }
        Wayside.Flames(canvas, lit, "ropeway-flames"); if (far > 75) return;
        Folded.Draw(canvas, Set(Ground.On(Hood), .5f));
        if (end == "two") Meal.Draw(canvas, tilt * Matrix4x4.CreateTranslation(feet + new Vector3(0, .01f, 0)), moves: true); if (end == "one") { Meal.Draw(canvas, Set(In(1, 1.12f, F, Z + .72f), 0)); foreach (int q in (int[])[-1, 1]) Eaten.Draw(canvas, Set(In(1, 1.12f + q * .42f, F, Z + .74f), 0), copy: q + 1); }
        var eyes = w.Hunter.Eyes; foreach (int s in (int[])[-1, 1])
        {
            var sits = Sits(w, s); int house = end == "one" ? 1 : s; bool near = Vector3.Distance(eyes, sits) < 5; var ahead = In(house, 0, 0, night ? -1 : 1) - In(house, 0, 0, 0); if (Vector3.Distance(canvas.Eye, sits) > 55) continue;
            People.Draw(canvas, new(s < 0 ? "shichi/roofs" : "suma/roofs", sits, near ? Unit(ahead + Scale(Unit(Flat(eyes - sits)), .7f)) : Unit(ahead), near ? eyes : null, true, Bow: near ? .03f : .12f) { Within = true });
        }
    }

    /// <summary>One smoke or two. From the road it is the first thing that tells how it ended.</summary>
    private static void Smokes(Canvas canvas, ProjectGame w, string end)
    {
        if (!canvas.Sees(Mid with { Y = West + 14 }, 40, 700)) return; Smoke.Clear();
        foreach (int s in (int[])[-1, 1])
        {
            if (end == "one" && s < 0) continue; var from = In(s, 3.0f, Roof.Ridge - .5f, 0); for (int k = 0; k < 18; k++)
            {
                float clock = canvas.Time / 30 + (k + .5f * s) / 18f; int turn = (int)MathF.Floor(clock); float age = clock - turn, a = SeededNoise.At(k + 40 * (s + 1), turn, 1541), b = SeededNoise.At(k + 40 * (s + 1), turn, 1542), up = 1 - MathF.Exp(-2.6f * age);
                var p = from + new Vector3(0, 19 * up, 0) + new Vector3(3.2f * age + 5 * age * age, 0, 1.6f * age) + new Vector3(a - .5f, 0, b - .5f) * (.5f + 3 * age); p.X += .4f * MathF.Sin(canvas.Time * .4f + s + 5 * age) * up; float size = .70f + 4.2f * age, cover = .80f * Smooth(0, .08f, age) * (1 - Smooth(.35f, 1, age)); cover *= Easing.Smooth(Math.Clamp((Vector3.Distance(p, canvas.Eye) - size * .5f) / 3, 0, 1)); if (cover < .01f) continue;
                Smoke.Add(new Puff(p, size, Vector3.Lerp(new(.34f, .35f, .38f), new(.52f, .54f, .58f), age), cover, a, 0, age, canvas.Time - age * 30));
            }
        }
        if (Smoke.Count > 0) Smoke.Draw(canvas.Scene);
    }
}
