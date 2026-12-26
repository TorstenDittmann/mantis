using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.Coast;

/// <summary>
/// The foot of the hills round the bay, as whoever rows sees it: rock in beds that lean a little, broken along its joints, each bed further back than the one below.
/// Up to where the full sea reaches it is black, there it is white with shells, and below hangs weed, which one sees when the sea has fallen.
/// </summary>
internal static class Ledges
{
    private const int Kinds = 5; private const float Long = 8.6f;
    internal static readonly Look Reef = new("fieldstone", new Wear(.35f, .25f, .22f, .7f) { Uneven = 1, Relief = 1.5f, Tint = new(.66f, .64f, .60f, 1) }, .5f, true), Weed = new("ash", default) { Plain = new(new(.020f, .024f, .010f, 1), 0, .30f) };
    private static float S(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }

    /// <summary>What the sea has made of the colour of a stone at a height over the full sea.</summary>
    internal static Vector4 Dyed(Vector3 p, float tone)
    {
        float dice = .5f + .5f * Maker.Wave(p.X * 3.1f + p.Z * 2.3f, p.Y * 5, 4491), shells = S(-.75f, -.35f, p.Y) * (1 - S(.0f, .32f, p.Y)) * S(.42f, .62f, dice), weed = 1 - S(-.95f, -.40f, p.Y + .3f * dice), wet = 1 - S(.35f, .95f, p.Y + .35f * (dice - .5f)); var lichen = new Vector3(1.10f, 1.06f, .86f);
        var dry = Vector3.Lerp(new Vector3(.95f, .97f, 1), lichen, S(.4f, .7f, .5f + .5f * Maker.Wave(p.X * .8f, p.Z * .8f + p.Y, 4492))) * tone; return new(Vector3.Lerp(Vector3.Lerp(dry * (1 - .62f * wet), new(1.7f, 1.66f, 1.5f), shells * .7f), new(.30f, .37f, .16f), weed * .85f), 1);
    }

    /// <summary>One foot of a hill. Its rows follow the beds, so every edge of a bed is an edge of the mesh.</summary>
    private static House Of(int kind) => new("coast-ledge-" + kind, (m, fine, _) =>
    {
        float D(int i) => Maker.Dice(i + kind * 500, 4497); uint seed = 4600 + (uint)kind * 20; float dip = kind % 2 == 0 ? .20f + .14f * D(1) : -.16f - .14f * D(1), peak = (D(3) - .5f) * Long * .6f, tall = 1.7f + 1.9f * D(2);
        // The beds from below, and how far each of them stands out.
        const int Beds = 12; var edge = new float[Beds + 1]; edge[0] = -3.4f; for (int k = 0; k < Beds; k++) edge[k + 1] = edge[k] + (k % 3 == 1 ? .16f + .14f * D(10 + k) : .42f + .62f * D(10 + k));
        float Ends(float x) => 1 - Pow(Abs(2 * x / Long), 2.6f); float Top(float x) => tall * Exp(-(x - peak) * (x - peak) / (Long * 1.1f)) + .35f + .55f * Maker.Wave(x * .6f, kind * 3, seed);
        // How far one part of a bed has broken back. The joints go through several beds at once, and slant.
        float Broken(float x, int k) { float cell = (x + .25f * k) / (.75f + .9f * D(60 + k / 2)) + 20, on = cell - Floor(cell); int c = (int)Floor(cell) + k / 2 * 40; float a = Maker.Dice(c, seed + 1), b = Maker.Dice(c + 1, seed + 1), own = Maker.Dice(c + k * 7, seed + 2); return -.85f * float.Lerp(a, b, S(.86f, 1, on)) - .22f * own * S(0, .1f, on) * (1 - S(.88f, 1, on)); }
        float Bed(float x, int k) => -.60f * D(40 + k) + Broken(x, k);
        Vector3 At(float x, float row)
        {
            // Five rows to a bed: its lower edge, the face, the rim, and the shelf on which the next one lies.
            int k = Math.Min(Beds - 1, (int)row); float f = row - k; float on = f < .2f ? f * .4f : f < .8f ? .08f + (f - .2f) * 1.45f : .95f + (f - .8f) * .25f, high = edge[k] + (edge[k + 1] - edge[k]) * on, y = high + dip * x + .07f * Maker.Wave(x * .9f, k, seed + 3);
            float here = Bed(x, k), next = k + 1 < Beds ? Bed(x, k + 1) : here - 1, z = 3.1f * Ends(x) + .1f - .42f * y + float.Lerp(here, next, S(.80f, 1, f)) - .06f * S(.12f, 0, f) - .05f * S(.7f, .8f, f);
            // The sea has eaten a hollow where it stands highest. Above the top the rock goes back into the hill.
            z -= .40f * Exp(-(y - .28f) * (y - .28f) * 9); float over = y - Top(x); if (over > 0) { z -= 3.4f * over; y -= .72f * over; } z += .10f * Maker.Wave(x * 1.7f, y * 2.1f, seed + 4) + .035f * Maker.Wave(x * 6, y * 7, seed + 5); return new(x, y, MathF.Max(z, -4.5f));
        }
        const int across = 96; Vector3 P(float u, float v) => At((u - .5f) * Long, v * Beds * .9999f);
        m.Sheet(Reef, P, across, Beds * 5, new(0, .35f, 1), (u, v) => { var p = P(u, v); return new((p.X + p.Z * .3f) * .55f, (p.Y - p.Z * .8f) * .55f); }, (u, v) => { var p = P(u, v); int k = Math.Min(Beds - 1, (int)(v * Beds)); return Dyed(p, .72f + .40f * Maker.Dice(k, seed + 6) + .16f * Maker.Wave(p.X * 1.3f, p.Y * 2, seed + 7)); });
        // What has broken off lies before it, half in the water.
        for (int i = 0; i < 9; i++) { float x = (D(300 + i) - .5f) * Long * 1.05f, wide = .45f + 1.7f * D(310 + i) * D(311 + i), y = -.35f + .30f * D(330 + i); var tone = Dyed(new(x, y + .3f, 2), .8f); m.Stone(Reef, new(x, y, 3.2f * Ends(x) + .2f + 1.5f * D(340 + i)), new(wide, wide * (.55f + .3f * D(350 + i)), wide * .8f), D(320 + i) * 6, .98f, new Vector3(tone.X, tone.Y, tone.Z), 18); }
        for (int i = 0; i < 190; i++) { float x = (Maker.Dice(i, 4501) - .5f) * Long * .92f, v = .16f + .30f * Maker.Dice(i, 4502); var p = At(x, v * Beds); if (p.Y is > -.18f or < -1.1f) continue; fine.Stalk(Weed, p, p + new Vector3(.12f * (Maker.Dice(i, 4503) - .5f), -.22f - .35f * Maker.Dice(i, 4504), .10f), .020f, new(1), new(0, .02f, -.06f)); }
    }, 6) { Plain = 46 };
    private static readonly House[] Shapes = [.. Enumerable.Range(0, Kinds).Select(Of)];
    internal static House Shape(int kind) => Shapes[kind];
    internal static IEnumerable<Action> Parts() { yield return () => _ = All.Value; foreach (var house in Shapes) yield return () => { while (house.Ahead()) { } }; }

    /// <summary>Where the hills go steeply into the sea: the place at the water line, which shape, how large, and where the sea is.</summary>
    internal static readonly Lazy<(Vector3 At, int Kind, float Size, float Turn)[]> All = new(() =>
    {
        const float step = 1.5f; var all = new List<(Vector3, int, float, float)>(); int k = 0; float H(float x, float z) => Ground.Height(x, z) - Isle.Sea;
        for (float z = 590; z < 930; z += step) for (float x = -330; x < 40; x += step)
        {
            float off = Bay.Off(x, z); if (off > 40) { x += step * 4; continue; } float h = H(x, z); if (h is < -.5f or > .5f) continue; const float d = 2; var fall = new Vector2(H(x - d, z) - H(x + d, z), H(x, z - d) - H(x, z + d)) / (2 * d); float steep = fall.Length(); if (steep < .42f) continue;
            var at = new Vector3(x, Isle.Sea, z); if (Isle.RoadOff(x, z) < 9 || Exact.Far(at, Amagaura.On(0, 0, 0)) < 34 || Exact.Far(at, Isle.Of("salt").At) < 34 || Isle.Places.Any(p => Exact.Far(at, p.At) < p.Radius + 14)) continue; k++; float size = .65f + 1.15f * Pow(Maker.Dice((int)(x / 7) * 91 + (int)(z / 7), 4505), 1.6f); if (Maker.Wave(x * .045f, z * .045f, 4507) < -.30f || all.Any(o => Vector3.Distance(o.Item1, at) < 6.4f * (size + o.Item3) / 2)) continue; all.Add((at, k % Kinds, size, Atan2(fall.X, fall.Y) + .3f * (Maker.Dice(k, 4506) - .5f)));
        }
        return [.. all];
    });
    internal static void Draw(Canvas canvas)
    {
        if (canvas.Eye.X is < -560 or > 260 || canvas.Eye.Z is < 420 or > 1200) return; int i = 0; foreach (var (at, kind, size, turn) in All.Value) { i++; float far = Vector3.Distance(canvas.Eye, at); if (far > 300) continue; Shapes[kind].Draw(canvas, Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at), copy: i); }
    }
}
