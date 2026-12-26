using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using MantisProject.Hounds;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.Pass;

/// <summary>
/// Three small things beside the winter roads, where one walked for half a minute and longer without seeing anything. On the climb to Yunomori stand people of snow, and they look after you, but never while you see it.
/// Behind the tunnel a rack is full of worn shoes, and who takes a pair is no longer walking alone. On the pass everybody has laid a stone, and somebody lays one on yours.
/// </summary>
internal static class Wayside
{
    private const int Climb = 4, Watch_ = 8;
    private sealed class Now { public readonly float[] Turn = new float[9]; public bool Set; public float Walked; public int Still; public bool Owed; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    public static void Forget(ProjectGame w) => Games.Remove(w);
    private static float Dice(int i, uint of) => Maker.Dice(i, of);
    private static float Toward(Vector3 d) => Atan2(d.X, d.Z);
    /// <summary>Whether the hunter could see it now.</summary>
    private static bool Seen(ProjectGame w, Vector3 at) { var to = at + new Vector3(0, .5f, 0) - w.Hunter.Feet; float d = to.Length(); return d < 1.2f || d < 60 && Exact.Dot(Exact.Unit(Exact.Flat(to)), w.Hunter.Ahead) > .25f; }

    // ---------------------------------------------------------------- where

    /// <summary>The place on a stretch of road where it is least steep.</summary>
    private static float Flat(int road, float from, float to, float half) { float best = from, least = 1e9f; for (float s = from; s <= to; s += 2) { float steep = Abs(Roadside.On(road, s + half).Y - Roadside.On(road, s - half).Y) + .8f * Abs(Roadside.On(road, s, 3).Y - Roadside.On(road, s).Y); if (steep < least) (least, best) = (steep, s); } return best; }
    private static readonly Lazy<Vector3[]> Row = new(() => { float s = Flat(Climb, 850, 955, 8); return [.. Enumerable.Range(0, 9).Select(k => k == 8 ? Roadside.On(Climb, s + 7.6f, -2.35f) : Roadside.On(Climb, s - 6 + k * 1.75f + .5f * Dice(k, 2101), -(2.5f + .7f * Dice(k, 2102))))]; });
    private static readonly Lazy<(Vector3 At, float Turn)> Rack = new(() => { float s = Flat(Watch_, 556, 606, 3); var at = Roadside.On(Watch_, s, -2.5f); return (at, Toward(Roadside.On(Watch_, s) - at)); });
    private static readonly Lazy<(Vector3 At, float Turn)> Heap = new(() => { float s = Flat(Watch_, 726, 776, 4); var at = Roadside.On(Watch_, s, 2.7f); return (at, Toward(Roadside.On(Watch_, s) - at)); });
    public static Vector3 Middle => Heap.Value.At;
    /// <summary>For whoever plays it through: where the three stand, and which way each of the snow people looks.</summary>
    internal static (Vector3[] Row, Vector3 Rack, Vector3 Heap) Places => (Row.Value, Rack.Value.At, Heap.Value.At);
    internal static float[] Turns(ProjectGame w) => Of(w).Turn;
    private static Matrix4x4 Set(Vector3 at, float turn, float size = 1) => Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at);
    private static float Size(int k) => k == 8 ? .62f : k == 7 ? 1.16f : .82f + .30f * Dice(k, 2103);
    private const int Blind = 4;
    /// <summary>The last two come only after somebody has given the blind one its eyes: a hunter and his dog.</summary>
    private static int Many(ProjectGame w) => w.Fact("wayside.snow") == "nine" ? 9 : 7;

    // ---------------------------------------------------------------- shapes

    private static readonly Lazy<Mesh[]> Bodies = new(() => [.. Enumerable.Range(0, 4).Select(k =>
    {
        var s = new Snow(); void Ball(Vector3 at, float r, float flat, uint seed) => s.Sheet(30, 20, (u, v) => { float a = u * Tau, b = v * PI; var n = new Vector3(Cos(a) * Sin(b), Cos(b) * flat, Sin(a) * Sin(b)); return at + n * r * (1 + .05f * Maker.Wave(n.X * 2 + n.Y, n.Z * 2, seed) + .018f * Maker.Wave(n.X * 7, n.Z * 7 + n.Y * 6, seed + 1)); }, (_, v) => new(.12f, .35f, 0, 1 - .25f * Snow.Smooth(.6f, 1, v)), heart: _ => at);
        if (k == 3)
        {
            // A dog that sits: a body, a head with a snout, and two ears.
            Ball(new(0, .24f, 0), .27f, 1.05f, 2110); Ball(new(0, .60f, .10f), .185f, .95f, 2112); Ball(new(0, .555f, .27f), .085f, .85f, 2114); foreach (int e in (int[])[-1, 1]) Ball(new(e * .11f, .775f, .06f), .058f, 1.5f, 2116); foreach (int e in (int[])[-1, 1]) Ball(new(e * .13f, .06f, .24f), .075f, .8f, 2118);
        }
        else { Ball(new(0, .27f, 0), .34f, .92f, 2120 + (uint)k * 4); Ball(new(.012f * k, .70f + .015f * k, .02f), .215f, .96f, 2122 + (uint)k * 4); }
        s.Load(-.55f, .55f, -.50f, .50f, (_, _) => -.05f, .09f, 2130 + (uint)k, (x, z) => Max(0, 1 - Sqrt(x * x + z * z) / .54f), .3f); return s.Done();
    })]);

    /// <summary>What each of them has got from the children: eyes of charcoal, and something of the one for whom it stands here.</summary>
    private static readonly House[] Things_ = [.. Enumerable.Range(0, 9).Select(k => new House("wayside-snow-" + k, (m, _, _) => Has(m, k, true), 1) { Casts = 0b0001 })];
    private static readonly House Blank = new("wayside-snow-blank", (m, _, _) => Has(m, Blind, false), 1), Coals = new("wayside-coals", (m, _, _) => { foreach (int s in (int[])[-1, 1]) m.Stone(Looks.Dark, new(s * .05f, .055f, .40f + s * .015f), new(.052f, .040f, .046f), s, .5f, null, 10); }, 1);
    private static void Has(Maker m, int k, bool sees)
    {
        if (k == 8) { foreach (int s in (int[])[-1, 1]) m.Stone(Looks.Dark, new(s * .070f, .655f, .262f), new(.030f, .032f, .02f), 0, .3f, null, 10); m.Stone(Looks.Dark, new(0, .575f, .352f), new(.045f, .035f, .025f), 0, .3f, null, 10); Ring(m, Looks.Rope, .43f, .165f, .012f); return; }
        float up = .70f + .015f * (k % 3); var middle = new Vector3(.012f * (k % 3), up, .02f); Vector3 Face(float x, float y) => middle + new Vector3(x, y, Sqrt(Max(.001f, .222f * .222f - x * x - y * y)));
        if (sees) foreach (int s in (int[])[-1, 1]) m.Stone(Looks.Dark, Face(s * (.072f + .008f * Dice(k, 2140)), .045f + s * .010f * (Dice(k, 2141) - .5f)), new(.040f + .012f * Dice(k, 2142), .038f, .026f), k + s, .45f, null, 10);
        // A mouth is a twig. Only two of them smile.
        float bend = k is 1 or 5 ? -.022f : .006f; m.Tube(Looks.Damp, [Face(-.062f, -.075f), Face(0, -.075f + bend), Face(.066f, -.071f)], t => .0055f, null, 6);
        if (k is 0 or 3 or 5 or 7) foreach (int s in (int[])[-1, 1]) { Vector3 a = new(s * .27f, .40f, .02f), b = new(s * (.52f + .06f * Dice(k, 2143)), .50f + .16f * Dice(k * 2 + s + 3, 2144), .08f); m.Log(Looks.Damp, a, b, .011f, .006f, new(0, -.03f, 0), null, .1f, 6); foreach (int f in (int[])[-1, 1]) m.Log(Looks.Damp, Vector3.Lerp(a, b, .72f), b + new Vector3(s * .03f, .05f * f + .02f, .03f * f), .005f, .003f, default, null, .1f, 5); }
        if (k is 1 or 6) { Ring(m, k == 1 ? Looks.Dyed : Looks.Indigo, .505f, .185f, .030f); foreach (int s in (int[])[0, 1]) { int e = s; m.Sheet(k == 1 ? Looks.Dyed : Looks.Indigo, (u, v) => new Vector3(.07f + e * .06f + (u - .5f) * .065f, .50f - v * (.22f - .05f * e), .205f + .075f * Sin(v * 1.9f) + .006f * Sin(u * 9 + v * 7)), 6, 12, Vector3.UnitZ, (u, v) => new(u * .1f, v * .3f)); } }
        if (k is 2 or 7) Things.Put(m, middle + new Vector3(0, .135f, -.01f), .4f, q => { q.At = Matrix4x4.CreateScale(k == 7 ? .92f : .80f) * Matrix4x4.CreateRotationX(-PI / 2) * q.At; Things.Hat(q); });
        if (k == 3) m.Turned(Looks.Bowl, middle + new Vector3(0, .175f, 0), [new(.118f, 0), new(.112f, .035f), new(.085f, .075f), new(.045f, .095f), new(.043f, .110f), new(0, .108f)], new(.7f, .75f, .8f), 28, null, .003f);
        if (k == 5) m.Stone(Looks.Fruit, Face(0, -.012f), new(.034f, .034f, .038f), 0, .15f, new(1.1f, .32f, .10f), 12);
        // The hunter has a sword, a straight branch in a cord.
        if (k == 7) { Ring(m, Looks.Thread, .33f, .338f, .011f); m.Log(Looks.Damp, new(.30f, .42f, .26f), new(.36f, .22f, -.44f), .015f, .010f, new(.02f, 0, 0), null, .06f, 8); }
    }
    private static void Ring(Maker m, Look look, float y, float r, float thick) => m.Tube(look, [.. Enumerable.Range(0, 25).Select(i => new Vector3(Sin(i * Tau / 24) * r, y + .008f * Sin(i * .9f), Cos(i * Tau / 24) * r + .015f))], _ => thick, null, 8);

    private static readonly House Shoes = new("wayside-shoes", (m, fine, _) =>
    {
        foreach (int s in (int[])[-1, 1]) { m.Log(Looks.Damp, new(s * 1.02f, -.5f, 0), new(s * .98f, 1.72f, 0), .062f, .050f, new(.02f * s, 0, .01f), null, .05f, 12); foreach (float y in (float[])[1.56f, 1.08f, .62f]) m.Lash(Looks.Rope, new(s * 1.0f, y, .03f), Vector3.UnitY, .055f, .008f, 3); }
        float[] bars = [1.58f, 1.10f, .64f]; foreach (float y in bars) m.Log(Looks.Bamboo, new(-1.24f, y + .01f, .055f), new(1.22f, y - .01f, .055f), .021f, .019f, new(0, -.012f, 0), null, .02f, 9);
        // Every pair hangs by its own cord, toes down, as it came off the feet: whole ones, trodden ones, and some of children.
        for (int row = 0; row < 3; row++) for (int i = 0; i < 9; i++)
        {
            int k = row * 9 + i; if (k == 12 || Dice(k, 2150) < .08f) continue; float x = -.90f + i * .222f + .05f * (Dice(k, 2151) - .5f), long_ = Dice(k, 2152) < .2f ? .155f : .225f + .02f * Dice(k, 2153), drop = .07f + .07f * Dice(k, 2154); foreach (int s in (int[])[-1, 1])
            {
                float low = bars[row] - drop - s * .012f - long_ / 2, turn = (Dice(k * 2 + s + 1, 2156) - .5f) * 1.1f; Pair(m, new(x + s * .040f, low, .085f + .012f * s), turn, long_); fine.Cord(Looks.Hemp, .0035f, new Vector3(x + s * .038f, low + long_ * .42f, .085f + .012f * s), new Vector3(x + s * .012f, bars[row] - .02f, .082f), new Vector3(x, bars[row] + .026f, .055f));
            }
        }
        // What was too rotten to hang lies below.
        for (int i = 0; i < 5; i++) Things.Put(m, new(-.75f + i * .36f, .045f, .20f + .14f * Dice(i, 2160)), Dice(i, 2161) * Tau, q => { Things.Sandal(q, .22f); });
        m.Less(.42f);
    }, 2.2f) { Casts = 0b0001 }, Dry = new("wayside-dry", (m, fine, _) => { foreach (int s in (int[])[-1, 1]) { Pair(m, new(-.234f + s * .040f, .86f, .10f), s * .15f, .235f); fine.Cord(Looks.Dyed, .004f, new Vector3(-.234f + s * .038f, .96f, .10f), new Vector3(-.234f + s * .01f, 1.08f, .085f), new Vector3(-.234f, 1.126f, .055f)); } }, 1);
    private static void Pair(Maker m, Vector3 at, float turn, float length) { var before = m.At; bool spare = m.Spare; m.Spare = true; m.At = Matrix4x4.CreateRotationZ(-PI / 2) * Matrix4x4.CreateRotationY(-PI / 2 + turn) * Matrix4x4.CreateTranslation(at) * before; Things.Sandal(m, length); m.At = before; m.Spare = spare; }

    private static readonly House Stones = new("wayside-stones", (m, _, _) =>
    {
        // Hands have thrown and laid them for a hundred years: large ones below, small ones where there was a gap, and none lies like the next.
        for (int i = 0; i < 88; i++) { float h = Pow(i / 88f, 1.25f), r = .74f * Pow(1 - h, .85f), a = i * 2.39996f + 1.3f * Dice(i, 2170), d = r * (.55f + .5f * Dice(i, 2169)), size = (.36f - .20f * h) * (.45f + .95f * Dice(i, 2171) * Dice(i, 2168) + .25f); m.Stone(i % 4 == 0 ? Looks.Granite : Looks.Field, new(Cos(a) * d, -.02f + .84f * h + .05f * (Dice(i, 2167) - .5f), Sin(a) * d), new(size * (1.1f + .5f * Dice(i, 2166)), size * (.55f + .5f * Dice(i, 2165)), size), Dice(i, 2172) * Tau, .9f, new(.55f + .5f * Dice(i, 2173)), 12); }
        for (int i = 0; i < 4; i++) Laid(m, i, .92f + i * .058f);
    }, 1.2f) { Casts = 0b0001 }, Yours = new("wayside-yours", (m, _, _) => Laid(m, 4, 0), 1), Theirs = new("wayside-theirs", (m, _, _) => { Laid(m, 5, 0); }, 1);
    private static void Laid(Maker m, int i, float y) => m.Stone(i == 5 ? Looks.Pebble : Looks.Field, new(.018f * (Dice(i, 2175) - .5f), y, .018f * (Dice(i, 2176) - .5f)), new(.24f - .026f * i, .062f, .19f - .020f * i), i * 1.7f, .35f, i == 5 ? new(.42f, .40f, .40f) : new(.8f), 14);
    private static readonly Lazy<(Mesh Rack, Mesh Heap)> White = new(() =>
    {
        var a = new Snow(); a.Load(-1.22f, 1.20f, .015f, .10f, (_, _) => 1.60f, .055f, 2180, null, .04f); foreach (int s in (int[])[-1, 1]) a.Cap(new(s * .98f, 1.72f, 0), .075f, .08f, 2181 + s);
        var b = new Snow();
        // The wind has left some of it on the side that looks to the north.
        for (int i = 0; i < 7; i++) { float t = 3.4f + i * .45f, r = .60f - .16f * (i % 3); b.Cap(new(Cos(t) * r, .20f + .20f * (i % 3), Sin(t) * r), .17f + .06f * Dice(i, 2185), .09f, 2186 + i); }
        return (a.Done(), b.Done());
    });

    public static IEnumerable<Action> Parts()
    {
        yield return () => _ = Bodies.Value; yield return () => _ = White.Value;
        foreach (var h in (House[])[.. Things_, Blank, Coals, Shoes, Dry, Stones, Yours, Theirs]) yield return () => { while (h.Ahead()) { } };
    }

    // ---------------------------------------------------------------- what happens

    public static void Solids(Plan plan)
    {
        for (int k = 0; k < 7; k++) plan.Post(Row.Value[k], .30f * Size(k), .9f); plan.Box(Rack.Value.At, new(2.2f, 1.7f, .22f), Rack.Value.Turn, new(1, 1, 1, 0)); plan.Post(Heap.Value.At, .62f, 1.1f);
    }
    public static bool Stands(Vector3 at, float more) { bool Near(Vector3 p, float r) { float dx = at.X - p.X, dz = at.Z - p.Z; r += more; return dx * dx + dz * dz < r * r; } return Row.Value.Any(p => Near(p, .5f)) || Near(Rack.Value.At, 1.4f) || Near(Heap.Value.At, 1.1f); }

    public static void Tick(ProjectGame w)
    {
        var n = Of(w); var h = w.Hunter; var row = Row.Value;
        if (!n.Set) { n.Set = true; for (int k = 0; k < 9; k++) n.Turn[k] = Toward(Roadside.On(Climb, Roadside.Along(Climb, row[0]).S - 9) - row[k]) + .25f * (Dice(k, 2190) - .5f); }
        // They turn at once, and only where nobody sees it. The blind one looks where it was put.
        if (Exact.Far(row[3], h.Feet) < 70)
        {
            for (int k = 0; k < 9; k++) if ((k != Blind || w.Fact("wayside.snow") != "") && !Seen(w, row[k])) n.Turn[k] = Toward(h.Feet - row[k]);
        }
        else if (w.Fact("wayside.snow") == "eyes") w.Facts["wayside.snow"] = "nine";
        if (w.Fact("wayside.cairn") == "laid" && Exact.Far(Heap.Value.At, h.Feet) > 45) w.Facts["wayside.cairn"] = "more";
        if (w.Fact("wayside.shoes") != "on") return;
        // Each step falls just behind one of yours, and one more when you stand.
        if (Exact.Far(Rack.Value.At, h.Feet) > 280) { w.Facts["wayside.shoes"] = "far"; return; }
        float moved = Exact.Far(h.Feet, h.FeetBefore); void Step(float gap) => w.Cue(StepSound, Ground.On(h.Feet - Exact.Scale(h.Ahead, gap)), 1);
        if (moved > .008f) { n.Still = 0; n.Walked += moved; n.Owed = true; if (n.Walked > 1.55f) { n.Walked = 0; Step(4.2f); } } else if (n.Owed && ++n.Still == 26) { n.Owed = false; n.Walked = 0; Step(3.1f); }
    }
    private const string StepSound = "step-behind";

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        var feet = w.Hunter.Feet; var blind = Row.Value[Blind];
        if (w.Fact("wayside.snow") == "" && Exact.Far(feet, blind) < 4) yield return new("wayside.eyes", blind + new Vector3(0, .68f * Size(Blind), 0), "Give it eyes", g => { g.Facts["wayside.snow"] = "eyes"; g.Cue("snow-gives", blind, .5f); g.Tell("Two pieces of charcoal lay in the snow before it.", 200); }) { Reach = 2.4f };
        var (rack, turn) = Rack.Value; if (Exact.Far(feet, rack) < 5)
        {
            var at = Vector3.Transform(new Vector3(-.234f, .90f, .10f), Set(rack, turn));
            if (w.Fact("wayside.shoes") == "") yield return new("wayside.shoes", at, "Take the good pair", g => { g.Facts["wayside.shoes"] = "on"; g.Cue("cloth", at, .7f); g.Tell("They are dry. And they are warm.", 200); }) { Reach = 2.5f };
            else if (w.Fact("wayside.shoes") is "on" or "far") yield return new("wayside.back", at, "Hang the shoes back", g => { g.Facts["wayside.shoes"] = "back"; g.Cue("cloth", at, .7f); g.Tell("Now it is quiet behind you.", 200); }) { Reach = 2.5f };
        }
        var heap = Heap.Value.At; if (Exact.Far(feet, heap) > 5) yield break; var top = heap + new Vector3(0, 1.16f, 0);
        if (w.Fact("wayside.cairn") == "") yield return new("wayside.stone", top, "Lay a stone on it", g => { g.Facts["wayside.cairn"] = "laid"; g.Cue("stone", top, .5f); }) { Reach = 2.5f };
        else if (w.Fact("wayside.cairn") == "more") yield return new("wayside.touch", top + new Vector3(0, .1f, 0), "Touch the upper stone", g => { g.Facts["wayside.cairn"] = "felt"; g.Cue("rub", top, .4f); g.Tell("Somebody has laid one on yours. It is still warm from the hand.", 260); }) { Reach = 2.5f };
    }

    // ---------------------------------------------------------------- the picture

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        void Lay(Mesh mesh, Matrix4x4 at, string id) => canvas.Scene.Batches.Add(new(mesh, [new(at, Vector4.One)]) { StaticTransforms = true, Id = id, Passes = RenderPass.Color, Layers = Shades.Fine });
        var n = Of(w); var row = Row.Value; if (canvas.Sees(row[3], 9, 170)) for (int k = 0; k < Many(w); k++)
        {
            var at = Set(row[k], n.Turn[k], Size(k)); Lay(Bodies.Value[k == 8 ? 3 : k % 3], at, "wayside-body-" + k); (k == Blind && w.Fact("wayside.snow") == "" ? Blank : Things_[k]).Draw(canvas, at); if (k == Blind && w.Fact("wayside.snow") == "") Coals.Draw(canvas, at);
        }
        var (rack, turn) = Rack.Value; if (canvas.Sees(rack, 2.5f, 170)) { var at = Set(rack, turn); Lay(White.Value.Rack, at, "wayside-rack-snow"); Shoes.Draw(canvas, at); if (w.Fact("wayside.shoes") is "" or "back") Dry.Draw(canvas, at); }
        var (heap, way) = Heap.Value; if (!canvas.Sees(heap, 2, 170)) return; var set = Set(heap, way); Lay(White.Value.Heap, set, "wayside-heap-snow"); Stones.Draw(canvas, set); string laid = w.Fact("wayside.cairn");
        if (laid != "") Yours.Draw(canvas, Matrix4x4.CreateTranslation(0, 1.150f, 0) * set); if (laid is "more" or "felt") Theirs.Draw(canvas, Matrix4x4.CreateTranslation(0, 1.200f, 0) * set);
    }

    /// <summary>wayside:snow, :eyes and :nine on the climb, :shoes and :on behind the tunnel, :cairn and :more on the pass.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        string word = words.Length > 1 ? words[1] : "snow"; if (word is "eyes" or "nine") w.Facts["wayside.snow"] = word; if (word == "on") w.Facts["wayside.shoes"] = "on"; if (word == "more") w.Facts["wayside.cairn"] = "more";
        var to = word is "shoes" or "on" ? Rack.Value.At : word is "cairn" or "more" ? Heap.Value.At : Row.Value[Blind]; int road = word is "shoes" or "on" or "cairn" or "more" ? Watch_ : Climb; var from = Roadside.On(road, Roadside.Along(road, to).S - (road == Climb ? 7 : 2.2f), .3f); var d = to - from; return (from, Math.Atan2(-d.X, -d.Z));
    }
}
