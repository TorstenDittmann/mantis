using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.Coast;

/// <summary>
/// The foot of the hills round the bay, as whoever rows sees it: high slabs that all lean the same way, and flat ones before them.
/// Up to where the full sea reaches it is black, there it is white with shells, and below hangs weed, which one sees when the sea has fallen.
/// </summary>
internal static class Ledges
{
    private const int Kinds = 5; private const float Long = 8.6f;
    internal static readonly Look Reef = new("fieldstone", new Wear(.35f, .25f, .22f, .7f) { Uneven = 1, Relief = 1.5f, Tint = new(.66f, .64f, .60f, 1) }, .5f, true), Weed = new("ash", default) { Plain = new(new(.020f, .024f, .010f, 1), 0, .30f) };
    private static float S(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }

    /// <summary>What the sea has made of the colour of a stone at a height over the full sea.</summary>
    internal static Vector4 Dyed(Vector3 p, Vector3 tone)
    {
        float dice = .5f + .5f * Maker.Wave(p.X * 3.1f + p.Z * 2.3f, p.Y * 5, 4491), shells = S(-.75f, -.35f, p.Y) * (1 - S(.0f, .32f, p.Y)) * S(.42f, .62f, dice), weed = 1 - S(-.95f, -.40f, p.Y + .3f * dice), wet = 1 - S(.35f, .95f, p.Y + .35f * (dice - .5f)); var lichen = new Vector3(1.10f, 1.06f, .86f);
        var dry = Vector3.Lerp(new Vector3(.95f, .97f, 1), lichen, S(.4f, .7f, .5f + .5f * Maker.Wave(p.X * .8f, p.Z * .8f + p.Y, 4492))) * tone; return new(Vector3.Lerp(Vector3.Lerp(dry * (1 - .62f * wet), new(1.7f, 1.66f, 1.5f), shells * .7f), new(.30f, .37f, .16f), weed * .85f), 1);
    }

    /// <summary>The heights at which a slab changes its colour: weed, shells, the full sea, spray. No slab has them where the next one has.</summary>
    internal static float[] Lines(int own) { float a = .34f * (Maker.Dice(own, 4499) - .5f), b = .5f * (Maker.Dice(own, 4500) - .5f); return [-.75f + a, -.22f + a * .6f, .30f + b * .5f, .95f + b]; }
    /// <summary>What a painter does with a face of rock: a warm light one above, cooler ones at the sides, no two alike, and a light stroke along each edge.</summary>
    internal static Vector3 Lit(Vector3 n, bool rim) => (rim ? new Vector3(1.42f, 1.36f, 1.22f) : n.Y > .6f ? new(1.30f, 1.24f, 1.04f) : new(.90f, .94f, 1.04f)) * (.88f + .24f * Maker.Dice((int)(n.X * 50) + (int)(n.Z * 90), 4498));

    /// <summary>One foot of a hill: slabs that all lean the same way, one of them high, the others lower the further from it, and flat ones before them on which the sea breaks.</summary>
    private static House Of(int kind) => new("coast-ledge-" + kind, (m, fine, _) =>
    {
        float D(int i) => Maker.Dice(i + kind * 500, 4497); float dip = (kind % 2 == 0 ? 1 : -1) * (.20f + .16f * D(1)), peak = (D(3) - .5f) * Long * .45f, tall = 4.2f + 2.4f * D(2); int own = kind * 40;
        var lean = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, dip) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -.16f); float Front(float x) => 3.1f * MathF.Max(0, 1 - Pow(Abs(2 * x / Long), 2.6f));
        void One(float x, float z, Vector3 size, Quaternion how, float tone)
        {
            const float deep = 3.2f; own++; var foot = new Vector3(x, 0, z - size.Z / 2) - Vector3.Transform(new(0, deep, 0), how);
            Crag.Cut(m, Reef, Crag.Slab(foot, size with { Y = size.Y + deep }, how, own), .10f + .02f * size.Y, (p, n, rim) => { return Dyed(p, Lit(n, rim) * tone); }, Lines(own));
        }
        One(peak, Front(peak) - .5f, new(2.9f + D(4), tall, 5.5f), lean, .86f);
        for (int side = -1; side <= 1; side += 2) { float x = peak, high = tall; for (int i = 0; i < 4; i++) { float wide = 1.5f + 1.3f * D(20 + i + side * 5); x += side * (wide * .5f + .75f); if (Abs(x) > Long * .52f) break; high *= .52f + .30f * D(40 + i + side * 5); One(x, Front(x) - .3f - .9f * D(60 + i + side * 5), new(wide + .9f, MathF.Max(.55f, high), 5), lean, .74f + .30f * D(80 + i + side * 5)); } }
        // The beds that the sea has laid bare, and what has fallen on them.
        var flat = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, dip * .35f) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, .05f);
        for (int i = 0; i < 3; i++) { float x = (i - 1 + .5f * (D(100 + i) - .5f)) * Long * .30f; One(x, Front(x) + .5f + .7f * D(104 + i), new(2 + 1.6f * D(108 + i), .12f + .42f * D(112 + i), 3.2f), flat, .80f); }
        for (int i = 0; i < 3; i++) { float x = (D(120 + i) - .5f) * Long * .8f, wide = .7f + 1.1f * D(124 + i); One(x, Front(x) + 1.1f + .6f * D(128 + i), new(wide, .25f + .5f * D(132 + i), wide * .9f), Quaternion.CreateFromYawPitchRoll(D(136 + i) * 6, .4f * D(140 + i), .5f * D(144 + i)), .70f); }
        for (int i = 0; i < 60; i++) { float x = (Maker.Dice(i, 4501) - .5f) * Long * .9f; var p = new Vector3(x, -.30f - .3f * Maker.Dice(i, 4502), Front(x) + .3f + .7f * Maker.Dice(i, 4505)); fine.Stalk(Weed, p, p + new Vector3(.16f * (Maker.Dice(i, 4503) - .5f), -.28f - .4f * Maker.Dice(i, 4504), .16f), .05f, new(1), new(0, .02f, -.06f)); }
    }, 6) { Plain = 46 };
    private static readonly House[] Shapes = [.. Enumerable.Range(0, Kinds).Select(Of)];
    internal static House Shape(int kind) => Shapes[kind];
    private static readonly Look White = new("ash", new Wear(0, 0) { Both = true }) { Plain = new(new(.60f, .65f, .66f, 1), 0, .8f) };
    /// <summary>The foam at the foot of a ledge, as a lace of thin threads and islands. Two of them slide over each other as the sea comes and goes.</summary>
    private static readonly House[] Laces = [.. Enumerable.Range(0, 3).Select(own => new House("coast-lace-" + own, (m, _, _) =>
    {
        uint seed = 4760 + (uint)own * 7; float Front(float x) => 3.1f * (1 - Pow(Abs(2 * x / (Long * 1.12f)), 2.6f)) + .1f;
        m.Sheet(White, (u, v) => { float x = (u - .5f) * Long * 1.12f; return new(x, 0, Front(x) - 1.3f + 2.35f * v + .22f * Maker.Wave(x * 1.1f, own * 4, seed)); }, 150, 44, Vector3.UnitY, (u, v) => new(u * 9, v * 2.3f), null, null, (u, v) =>
        {
            // Cells with thin walls, the walls thinner the further out.
            float x = u * Long * 1.12f, z = v * 2.35f, w = x + .35f * Maker.Wave(x * 1.7f, z * 1.7f, seed + 1), q = z + .35f * Maker.Wave(x * 1.6f + 9, z * 1.9f, seed + 2); float wall = Min(Abs(Maker.Wave(w * 2.1f, q * 2.6f, seed + 3)), .8f * Abs(Maker.Wave(w * 3.7f + 5, q * 4.3f, seed + 4))); float fades = 1 - S(.52f, 1, v + .22f * Maker.Wave(x * .9f, 3, seed + 5)), side = 1 - S(.80f, 1, Abs(2 * u - 1)); return wall > .30f * fades * side;
        });
    }, 6) { Plain = float.PositiveInfinity })];
    internal static IEnumerable<Action> Parts() { yield return () => _ = All.Value; foreach (var house in (House[])[.. Shapes, .. Laces]) yield return () => { while (house.Ahead()) { } }; }

    /// <summary>Where the hills go steeply into the sea: the place at the water line, which shape, how large, and where the sea is.</summary>
    internal static readonly Lazy<(Vector3 At, int Kind, float Size, float Turn)[]> All = new(() =>
    {
        const float step = 1.5f; var all = new List<(Vector3, int, float, float)>(); int k = 0; float H(float x, float z) => Ground.Height(x, z) - Isle.Sea;
        for (float z = 590; z < 930; z += step) for (float x = -330; x < 40; x += step)
        {
            float off = Bay.Off(x, z); if (off > 40) { x += step * 4; continue; } float h = H(x, z); if (h is < -.5f or > .5f) continue; const float d = 2; var fall = new Vector2(H(x - d, z) - H(x + d, z), H(x, z - d) - H(x, z + d)) / (2 * d); float steep = fall.Length(); if (steep < .42f) continue;
            var at = new Vector3(x, Isle.Sea, z); if (Isle.RoadOff(x, z) < 9 || Exact.Far(at, DryStep.Middle) < 16 || Exact.Far(at, Birds.Middle) < 20 || Exact.Far(at, Cave.Mouth) < 15 || Exact.Far(at, Amagaura.On(0, 0, 0)) < 34 || Exact.Far(at, Isle.Of("salt").At) < 34 || Isle.Places.Any(p => Exact.Far(at, p.At) < p.Radius + 14)) continue; k++; float size = .95f + 1.75f * Pow(Maker.Dice((int)(x / 7) * 91 + (int)(z / 7), 4505), 1.6f); if (Maker.Wave(x * .045f, z * .045f, 4507) < -.30f || all.Any(o => Vector3.Distance(o.Item1, at) < 6.4f * (size + o.Item3) / 2)) continue; all.Add((at, k % Kinds, size, Atan2(fall.X, fall.Y) + .3f * (Maker.Dice(k, 4506) - .5f)));
        }
        return [.. all];
    });
    private static readonly List<Instance>[] _laces = [[], [], []];
    internal static void Draw(Canvas canvas, ProjectGame w)
    {
        float t = canvas.Time, sea = Tides.Level(w); foreach (var lace in _laces) lace.Clear();
        if (canvas.Eye.X is < -560 or > 260 || canvas.Eye.Z is < 420 or > 1200) return; int i = 0; foreach (var (at, kind, size, turn) in (IEnumerable<(Vector3 At, int Kind, float Size, float Turn)>)[.. All.Value, .. Wedded.Foams, .. Birds.Foams]) { i++; float far = Vector3.Distance(canvas.Eye, at); if (far > 300) continue; if (kind >= 0) Shapes[kind].Draw(canvas, Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at), copy: i);
            if (far > 130 || !canvas.Sees(at, 6 * size, 130)) continue; float rough = .55f + .75f * MathF.Min(1, Tides.Swell(at));
            for (int two = 0; two < 2; two++)
            {
                // It runs up the stone and slides back, wider and thinner. When the sea is low the foot of the rock stands further out.
                float beat = t * (two == 0 ? .62f : .47f) + i * 1.9f + two * 2.6f, comes = Sin(beat), wide = 1 + .035f * comes; var own = Matrix4x4.CreateScale(size * wide * (two == 0 ? 1 : -1), 1, size * rough * (1 + .10f * comes)) * Matrix4x4.CreateTranslation(.12f * Sin(beat * .7f), .022f + .012f * two + .014f * comes, size * (3.1f * (1 - rough) + .30f * comes + .42f * (Isle.Sea - sea))) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at with { Y = sea }); _laces[(i + two) % 3].Add(new(own, new(1, 1, 1, 1)));
            }
        }
        for (int k = 0; k < 3; k++) Laces[k].Many(canvas, [.. _laces[k]], "lace");
    }
}
