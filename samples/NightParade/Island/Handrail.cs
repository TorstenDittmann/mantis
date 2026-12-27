using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Island;

/// <summary>
/// A rope over the mountain west of Momiji. In the snow one goes along it with one hand, and whoever came through hung a small bell on it. The wind rings them, so one hears the way before one
/// sees it. Below stands a board, on a ledge near the top a shelter with a bench, and from there one sees the town and the sea. If one pulls the rope, somebody pulls it back.
/// </summary>
internal static class Handrail
{
    private static float Dice(int k, uint row = 0) => Maker.Dice(k, 1121 + row);
    private static bool By(ProjectGame w, Vector3 at, float far) => Far(w.Hunter.Feet, at) < far;
    // It begins above the golden maple and climbs along the back of the mountain.
    private static readonly (float X, float Z)[] Way = [(-546, -330), (-582, -318), (-620, -304), (-660, -298), (-700, -300), (-738, -305), (-772, -304), (-791, -299)];
    private const int Gaps = 30;
    /// <summary>Where the posts stand.</summary>
    private static readonly Lazy<Vector3[]> Posts = new(() =>
    {
        var all = new Vector3[Gaps + 1]; float sum = 0; for (int i = 0; i + 1 < Way.Length; i++) sum += Far(new(Way[i].X, 0, Way[i].Z), new(Way[i + 1].X, 0, Way[i + 1].Z));
        for (int k = 0; k <= Gaps; k++)
        {
            float left = sum * k / Gaps; int i = 0; for (; i + 2 < Way.Length; i++) { float l = Far(new(Way[i].X, 0, Way[i].Z), new(Way[i + 1].X, 0, Way[i + 1].Z)); if (left <= l) break; left -= l; }
            Vector3 a = new(Way[i].X, 0, Way[i].Z), b = new(Way[i + 1].X, 0, Way[i + 1].Z); all[k] = Ground.On(a + Scale(Unit(b - a), MathF.Min(left, Far(a, b))));
        }
        return all;
    });
    private const float Hand = 1.12f, Turn = 1.35f; private static readonly Lazy<Vector3> Hut = new(() => Ground.On(new(-756, 0, -309.5f)));
    private static Vector3 Board => Posts.Value[0] + new Vector3(.9f, 1.3f, .35f); private static Vector3 End => Posts.Value[Gaps];

    public static bool Open(Vector3 p)
    {
        if (p.X is > -540 or < -800 || p.Z is < -350 or > -270) return false; if (Far(p, Hut.Value) < 7) return true; foreach (var q in Posts.Value) if (Far(p, q) < 4.2f) return true;
        // From the bench one looks out over the wood to the town.
        var from = new Vector3(-752, 0, -308); var to = Unit(new(1, 0, -.10f)); float along = Dot(p - from, to); return along is > 0 and < 120 && Far(Flat(p - from), Scale(to, along)) < 5 + .10f * along;
    }
    public static bool Tended(Vector3 p) { if (p.X is > -540 or < -800 || p.Z is < -350 or > -270) return false; if (Far(p, Hut.Value) < 3.4f) return true; var all = Posts.Value; for (int i = 0; i < Gaps; i++) if (Ground.SegmentFar(p, all[i], all[i + 1]) < 1.5f) return true; return false; }
    public static IEnumerable<Pillar> Solids() { foreach (var p in Posts.Value) yield return new(p, .09f, 1.3f, Pillar.Post); foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) yield return new(Ground.On(At(x * 1.5f, z * .8f)), .11f, 2.3f, Pillar.Post); yield return new(Ground.On(At(0, -.45f)), .42f, .5f, Pillar.Post); }
    private static Vector3 At(float x, float z) { var (s, c) = SinCos(Turn); return Hut.Value + new Vector3(x * c + z * s, 0, z * c - x * s); }

    // ---------------------------------------------------------------- what happens

    private static int Pulled(ProjectGame w) => int.TryParse(w.Fact("rope.pull"), out int n) ? n : 0;
    /// <summary>Whether the wind strikes the bells of a gap at this moment.</summary>
    private static bool Rings(long tick, int k) => tick % 24 == k * 7 % 24 && SeededNoise.At((int)(tick / 24), k, 1131) > .93f;
    public static void Tick(ProjectGame w)
    {
        var feet = w.Hunter.Feet; if (feet.X is > -470 or < -880 || feet.Z is < -420 or > -200) return; var all = Posts.Value; int next = 0; float near = 1e6f; for (int i = 0; i <= Gaps; i++) if (Far(all[i], feet) is var far && far < near) (near, next) = (far, i);
        // The wind goes along the rope, and here and there a bell answers.
        if (near < 90) for (int k = -2; k <= 2; k++) if (next + k is >= 0 and < Gaps && Rings(w.Tick, next + k)) w.Cue("chime", all[next + k] + new Vector3(0, 1, 0), .35f + .5f * SeededNoise.At((int)w.Tick, k, 1132));
        if (Pulled(w) is > 0 and var left) { w.Facts["rope.pull"] = (left - 1).ToString(); if (left == 90) { w.Cue("rope-down", all[Math.Min(Gaps, next + 1)] + new Vector3(0, Hand, 0), 1); for (int k = 0; k < 4; k++) if (next + k < Gaps) w.Cue("chime", all[next + k] + new Vector3(0, 1, 0), 1); } if (left == 1) { w.Facts["rope.pull"] = "0"; if (w.Fact("rope.back") == "") { w.Facts["rope.back"] = "1"; w.Tell("From further up somebody pulls back. Once, the way one answers.", 300); } } }
    }

    /// <summary>What to do here now, in one plain line, and where. See Steps.</summary>
    internal static (string Do, Vector3 At)? Next(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return null; if (w.Fact("rope.end") != "") return null; if (w.Fact("rope.read") == "") return ("[look] Read the board where the rope begins", Board); var all = Posts.Value; var feet = w.Hunter.Feet; int near = 0; for (int i = 1; i <= Gaps; i++) if (Far(all[i], feet) < Far(all[near], feet)) near = i;
        (string, Vector3) Along(int to, string line, Vector3 at) => Far(at, feet) < 9 ? (line, at) : ("Follow the rope with the bells up the hill", all[Far(all[near], feet) > 9 ? near : Math.Clamp(near + (to < near ? -2 : 2), 0, Gaps)] + new Vector3(0, Hand, 0));
        if (w.Fact("rope.pull") == "") return Along(4, "[look] Pull the rope", all[4] + new Vector3(0, Hand, 0)); var tag = At(-1.05f, 1.02f) + new Vector3(0, 1.62f, 0); int hut = 0; for (int i = 1; i <= Gaps; i++) if (Far(all[i], tag) < Far(all[hut], tag)) hut = i;
        return w.Fact("rope.name") == "" ? Along(hut, "[look] Turn the last paper under the bells of the hut", tag) : Along(Gaps, "[look] Pick up the end of the rope", End + new Vector3(-.75f, .15f, .2f));
    }
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        var feet = w.Hunter.Feet; if (feet.X is > -520 or < -810 || feet.Z is < -350 or > -270) yield break; var all = Posts.Value;
        if (By(w, Board, 4) && w.Fact("rope.read") == "") yield return new("rope.read", Board, "Read the board", g => { g.Facts["rope.read"] = "1"; g.Cue("rub", Board, .3f); g.Tell("“When it snows, one hand on the rope. Never let go to look who is behind you.”", 320); }) { Reach = 2.9f };
        if (Pulled(w) == 0) for (int i = 3; i < Gaps - 4; i++) if (Far(all[i], feet) < 3 && w.Fact("rope.end") == "") { var at = all[i] + new Vector3(0, Hand, 0); yield return new("rope.pull", at, "Pull the rope", g => { g.Facts["rope.pull"] = "330"; g.Cue("rope-down", at, .7f); g.Cue("chime", at, .9f); }) { Reach = 2.6f }; break; }
        if (w.Fact("rope.name") == "" && At(-1.05f, 1.02f) + new Vector3(0, 1.62f, 0) is var tag && By(w, tag, 4)) yield return new("rope.name", tag, "Turn the last paper", g => { g.Facts["rope.name"] = "1"; g.Cue("chime", tag, .8f); g.Tell("The other bells are green with age. This one is new. On its paper stands your name, in the hand of your teacher.", 420); }) { Reach = 2.9f };
        if (w.Fact("rope.end") == "" && End + new Vector3(-.75f, .15f, .2f) is var end && By(w, end, 3.5f)) yield return new("rope.end", end, "Pick up the end of the rope", g => { g.Facts["rope.end"] = "1"; g.Charms++; g.Cue("rope-down", end, .5f); g.Tell(g.Fact("rope.back") != "" ? "It is tied to nothing. The grass is pressed flat where somebody sat, and there lies a charm." : "It is tied to nothing. Beside it lies a charm, and the grass is still warm.", 360); }) { Reach = 2.9f };
    }

    // ---------------------------------------------------------------- shapes

    private static readonly Look Weathered = new("cedar", new Wear(.6f, .5f, .12f) { Uneven = 1, Relief = 1.1f, Tint = new(.62f, .60f, .57f, .9f) }), Green = new("castiron", new Wear(.4f, .5f) { Uneven = 1, Tint = new(.24f, .46f, .37f, .85f) }), New = new("castiron", new Wear(.1f, .7f) { Tint = new(.62f, .38f, .14f, .7f) }), Cloth = new("canvas", new Wear(.35f, .1f) { Both = true, Uneven = 1 });
    private static readonly Vector3 Old = new(.80f, .75f, .70f); private static readonly Vector3[] Dyes = [new(1.0f, .16f, .10f), new(1.05f, 1.0f, .92f), new(.95f, .22f, .14f), new(1.0f, .96f, .88f), new(.24f, .34f, .56f)];

    /// <summary>A bell as large as a plum, with a strip of paper that catches the wind.</summary>
    private static void Bell(Maker m, Vector3 at, Look bronze, float turn, bool plain)
    {
        m.Turned(bronze, at - new Vector3(0, .125f, 0), [new(.050f, 0), new(.054f, .004f), new(.046f, .030f), new(.040f, .060f), new(.022f, .078f), new(.006f, .082f), new(.006f, .095f), new(0, .095f)], bronze == Green ? new(3.0f, 5.4f, 4.4f) : new(4.5f, 3.4f, 1.9f), plain ? 6 : 14); if (!plain) m.Cord(Looks.Hemp, .0022f, at, at - new Vector3(0, .20f, 0));
        var (s, c) = MathF.SinCos(turn); m.Sheet(Looks.Sheet, (u, v) => at + new Vector3((u - .5f) * .055f * c + .05f * v * v * s, -.17f - .22f * v, (u - .5f) * .055f * s - .05f * v * v * c), 1, plain ? 1 : 4, new(-s, 0, c), (u, v) => new(u * .05f, v * .2f));
    }
    private static Vector3 Knot(int i, float t) { var a = Posts.Value[i]; var b = Posts.Value[i + 1]; return Vector3.Lerp(a, b, t) + new Vector3(0, Hand - .36f * 4 * t * (1 - t) * (.7f + .6f * Dice(i, 1)), 0); }
    private static House Stretch(int part) => new("handrail-" + part, (m, fine, _) =>
    {
        int from = part * 10; var zero = Posts.Value[from + 5];
        for (int i = from; i <= from + 10; i++)
        {
            if (i == from + 10 && part < 2) break; var foot = Posts.Value[i] - zero; float lean = .10f * (Dice(i, 2) - .5f); m.Log(Weathered, foot - new Vector3(0, .4f, 0), foot + new Vector3(lean, Hand + .16f + .10f * Dice(i, 3), .06f), .060f, .050f, new(.02f, 0, 0), Old * (.8f + .3f * Dice(i, 4)), .07f, m.Coarse ? 6 : 11);
            // Every fifth post is a pole of bamboo with a long cloth, so that one sees from each where the next one is.
            if (i % 5 == 0)
            {
                var tip = foot + new Vector3(.35f, 4.3f, .1f); m.Tube(Looks.Bamboo, [foot + new Vector3(.10f, -.2f, .06f), foot + new Vector3(.12f, 2, .06f), tip], t => .036f - .016f * t, null, m.Coarse ? 5 : 9, null, 0, true); int k = i / 5; var dye = Vector3.Lerp(Dyes[k % 2 == 0 ? 0 : 1], new(.8f, .76f, .70f), .22f); m.Tube(Looks.Bamboo, [tip - new Vector3(.02f, .18f, 0), tip + new Vector3(.52f, -.14f, .05f)], _ => .012f, null, 6);
                m.Sheet(Cloth, (u, v) => { float at = v * 2.5f * (1 - .10f * MathF.Abs(MathF.Sin(u * 11 + k))); return tip + new Vector3(.02f + .48f * u + .26f * v * v + .05f * MathF.Sin(v * 5 + k), -.17f - at + .14f * v * v, .05f * u + (.05f + .07f * v) * MathF.Sin(u * 5 + v * 5 + k)); }, m.Coarse ? 3 : 14, m.Coarse ? 6 : 26, Vector3.UnitZ, (u, v) => new(u * .5f, v * 2.5f), (_, v) => new(dye * (1 - .25f * v), 1));
            }
            fine.Lash(Looks.Rope, foot + new Vector3(lean * .85f, Hand, .05f), Vector3.UnitY, .064f, .012f, 4); m.Stone(Looks.Field, foot + new Vector3(.12f, .02f, .08f), new Vector3(.30f, .22f, .26f) * (.7f + .6f * Dice(i, 5)), i, .5f, null, m.Coarse ? 6 : 12); if (i == Gaps) continue;
            var line = new Vector3[15]; for (int k = 0; k < 15; k++) line[k] = Knot(i, k / 14f) - zero; m.Tube(Looks.Rope, line, _ => .017f, null, m.Coarse ? 4 : 7);
            for (int k = 0; k < 13; k++)
            {
                var p = Knot(i, (k + .5f + .5f * (Dice(i * 20 + k, 6) - .5f)) / 13) - zero; float kind = Dice(i * 20 + k, 7), turn = Dice(i * 20 + k, 8) * 6; if (kind < .28f) { Bell(m, p, Green, turn, m.Coarse); continue; } if (kind > .92f) continue;
                // Strips of cloth, knotted by those who had no bell. The sun has taken most of the colour.
                float l = .24f + .34f * Dice(i * 20 + k, 9), wide = .045f + .03f * Dice(i * 20 + k, 10); var dye = Dyes[(int)(Dice(i * 20 + k, 11) * 5)]; dye = Vector3.Lerp(dye, new(.8f, .76f, .70f), .45f * Dice(i * 20 + k, 12)); var (s, c) = MathF.SinCos(turn); float blow = .10f + .16f * Dice(i * 20 + k, 13);
                m.Sheet(Cloth, (u, v) => p + new Vector3((u - .5f) * wide * c + blow * v * v, .01f - l * v, (u - .5f) * wide * s + .025f * MathF.Sin(v * 6 + turn) * v), 1, m.Coarse ? 1 : 5, new(-s, 0, c), (u, v) => new(u * wide, v * l), (_, _) => new(dye, 1));
            }
        }
        if (part == 0) { var foot = Board - zero - new Vector3(0, 1.3f, 0); foot.Y = Ground.Height(foot.X + zero.X, foot.Z + zero.Z) - zero.Y; m.Log(Weathered, foot - new Vector3(0, .3f, 0), foot + new Vector3(0, 1.62f, 0), .045f, .04f, default, Old, .06f, 9); m.Timber(Weathered, foot + new Vector3(.05f, .92f, 0), foot + new Vector3(.05f, 1.58f, 0), .30f, .028f, Vector3.UnitZ, new(1.5f, 1.44f, 1.32f), .003f); Brushed.Write(m, "一人", foot + new Vector3(.066f, 1.53f, .115f), new(0, 0, -.23f), new(0, -.23f, 0), .13f); }
        // The end lies in the grass.
        if (part == 2) { var post = End - zero; var way = new Vector3[17]; for (int k = 0; k < 17; k++) { float t = k / 16f; var p = new Vector3(-.95f * t, 0, .25f * MathF.Sin(t * 5) * t); way[k] = new(post.X + p.X, MathF.Max(Ground.Height(End.X + p.X, End.Z + p.Z) - zero.Y + .03f, post.Y + Hand * (1 - t * 2.1f)), post.Z + p.Z); } m.Tube(Looks.Rope, way, _ => .017f, null, 7, null, 0, true); }
    }, 56) { Joined = 30, Casts = 0b0011 };
    private static readonly House[] Parts = [Stretch(0), Stretch(1), Stretch(2)];

    /// <summary>A roof on four posts with a bench below it. Somebody comes up here with a broom.</summary>
    private static readonly House Shelter = new("handrail-shelter", (m, fine, _) =>
    {
        int sides = m.Coarse ? 7 : 14; float Land(float x, float z) { var p = At(x, z); return Ground.Height(p.X, p.Z) - Hut.Value.Y; }
        foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) { float g = Land(x * 1.5f, z * .8f); m.Log(Weathered, new(x * 1.5f, g - .3f, z * .8f), new(x * 1.48f, 2.06f + (z < 0 ? .0f : .22f), z * .8f), .085f, .072f, default, Old, .06f, sides); m.Slab(Looks.Field, new(x * 1.5f, g + .02f, z * .8f), new(.40f, .18f, .38f), x + z, null, 5, null, m.Coarse ? 8 : 18); }
        foreach (int z in (int[])[-1, 1]) m.Log(Weathered, new(-1.9f, 2.08f + (z < 0 ? 0 : .22f), z * .8f), new(1.9f, 2.08f + (z < 0 ? 0 : .22f), z * .8f), .065f, .058f, default, Old, .05f, sides); foreach (int x in (int[])[-1, 0, 1]) m.Log(Weathered, new(x * 1.45f, 2.10f, -1.25f), new(x * 1.45f, 2.47f, 1.35f), .05f, .045f, default, Old, .05f, sides);
        // Boards in three rows, and stones that hold them down.
        for (int r = 0; r < 4; r++) for (int i = 0; i < 17; i++) { float x = -1.95f + i * .245f + .02f * Dice(i + r * 20, 14), z0 = -1.42f + r * .74f, z1 = z0 + .86f; float Y(float z) => 2.19f + .142f * (z + 1.25f) + .012f * (r % 2) + .014f * r; m.Timber(Looks.Shingle, new(x, Y(z0) + .02f, z0), new(x, Y(z1) - .01f, z1), .24f, .020f, Vector3.UnitX, Old * (.65f + .4f * Dice(i + r * 20, 15)), .003f); }
        for (int i = 0; i < 9; i++) { float x = -1.7f + 3.4f * Dice(i, 16), z = -1.1f + 2.2f * Dice(i, 17); m.Stone(Looks.Pebble, new(x, 2.29f + .142f * (z + 1.25f), z), new Vector3(.26f, .15f, .22f) * (.7f + .5f * Dice(i, 18)), i, .3f, null, m.Coarse ? 6 : 12); }
        m.Timber(Weathered, new(-1.35f, .46f, -.45f), new(1.35f, .46f, -.45f), .38f, .06f, Vector3.UnitZ, new(1.1f, 1.0f, .9f), .006f); foreach (int s in (int[])[-1, 1]) m.Stone(Looks.Field, new(s * .95f, .20f + .5f * Land(s * .95f, -.45f), -.45f), new(.40f, .52f, .36f), s, .5f, null, m.Coarse ? 7 : 16);
        for (int i = 0; i < 6; i++) m.Timber(Weathered, new(-1.45f, .55f + i * .25f, -.80f), new(1.45f, .55f + i * .25f, -.80f), .235f, .022f, Vector3.UnitY, Old * (.8f + .3f * Dice(i, 19)), .004f);
        Things.Put(fine, new(1.30f, Land(1.3f, -.62f), -.62f), .2f, Things.Broom, -.12f); Things.Put(fine, new(.85f, .49f, -.45f), 0, q => Things.Bowl(q, Looks.Bowl, .055f, .05f)); Things.Put(fine, new(-1.2f, 1.72f, -.76f), 0, Things.Hat);
    }, 3.2f) { Plain = 30, Casts = 0b0111 };
    private static readonly House Aged = new("chime-old", (m, _, _) => Bell(m, default, Green, 0, false), .3f) { Throws = false }, Fresh = new("chime-new", (m, _, _) => Bell(m, default, New, 0, false), .3f) { Throws = false };

    // ---------------------------------------------------------------- the picture

    public static void Draw(ProjectGame w, Canvas canvas)
    {
        var eye = canvas.Eye; if (eye.X is > -330 or < -1000 || eye.Z is < -560 or > -60) return; var all = Posts.Value; float t = canvas.Time; bool waits = false; foreach (var part in Parts) waits |= part.Beside(); waits |= Shelter.Beside();
        if (waits) { if (Show.Stage == null) return; foreach (var part in Parts) while (part.Ahead()) { } while (Shelter.Ahead()) { } }
        for (int i = 0; i < 3; i++) if (Vector3.Distance(eye, all[i * 10 + 5]) < 210) Parts[i].Draw(canvas, Matrix4x4.CreateTranslation(all[i * 10 + 5]));
        var hut = Hut.Value; float far = Vector3.Distance(eye, hut); if (far > 330) return; Shelter.Draw(canvas, Matrix4x4.CreateRotationY(Turn) * Matrix4x4.CreateTranslation(hut)); if (far > 45) return;
        // The bells below the edge of the roof move by themselves.
        var hang = new List<Instance>(); for (int i = 0; i < 12; i++) { var at = Matrix4x4.CreateRotationZ(.22f * MathF.Sin(t * 2.3f + i * 1.7f) * MathF.Sin(t * .37f + i)) * Matrix4x4.CreateRotationY(Turn + .4f * MathF.Sin(t * .9f + i * 2.1f)) * Matrix4x4.CreateTranslation(At(-1.05f + i * .24f, 1.02f) + new Vector3(0, 2.20f - .10f * Dice(i, 20), 0)); if (i == 0) Fresh.Many(canvas, [new(at, Vector4.One)], "new"); else hang.Add(new(at, Vector4.One)); }
        Aged.Many(canvas, [.. hang], "old");
    }
}
