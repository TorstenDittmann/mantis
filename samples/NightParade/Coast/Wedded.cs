using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.Coast;

/// <summary>Two rocks where the bay opens to the sea, a high one and a low one, tied to each other with a rope of straw. A boat goes out between them, below the rope.</summary>
internal static class Wedded
{
    /// <summary>The middle between the two, and from there the way to the high one.</summary>
    internal static readonly Vector3 Middle = new(-34, Isle.Sea, 866); private static readonly Vector3 Side = Vector3.Normalize(new(-1, 0, -.35f));
    private const float Apart = 12, Deep = 11; private static readonly float Turn = Atan2(-Side.Z, Side.X);
    private static readonly Matrix4x4 Set = Matrix4x4.CreateRotationY(Turn) * Matrix4x4.CreateTranslation(Middle);
    private static readonly Look Fibre = new("straw", new Wear(.3f, .1f) { Uneven = .6f, Both = true, Tint = new(.80f, .75f, .62f, .85f) }), Paper = new("washi", new Wear(.1f, .1f) { Both = true, Tint = new(1.05f, 1.05f, 1.02f, 1) });

    /// <summary>Every slab of the two: where it stands, its size, and how it leans to the side and forward. Both lean the same way, as all rock of this coast does.</summary>
    private static readonly (float X, float Z, Vector3 Size, float Aside, float On)[] Slabs =
    [
        (Apart, 0, new(8.2f, 17.5f, 7.2f), .13f, -.05f), (Apart + 4.2f, .8f, new(5.6f, 11.2f, 6.4f), .19f, .06f), (Apart - 3.0f, -1.9f, new(5.2f, 6.4f, 6), .15f, -.12f), (Apart - .5f, 3.9f, new(8, 3.4f, 4.6f), .12f, .14f), (Apart + 5.5f, 3.4f, new(4.6f, 2.0f, 4.4f), .16f, .10f), (Apart + 1.0f, -5.0f, new(7, 1.6f, 4), .10f, -.10f),
        (-Apart, 0, new(5.2f, 11.2f, 5.0f), .12f, .04f), (-Apart - 3.0f, -.8f, new(4.2f, 6.2f, 4.8f), .18f, .08f), (-Apart + 1.8f, 2.3f, new(4.2f, 2.9f, 4.0f), .14f, -.08f), (-Apart - 1.4f, -3.2f, new(5.6f, 1.2f, 3.4f), .10f, .06f), (-Apart - 3.4f, 2.2f, new(3.4f, .8f, 3.2f), .12f, .10f),
    ];
    private static (Vector3 At, Vector3 Out)[] Planes(int i)
    {
        var (x, z, size, aside, on) = Slabs[i]; var lean = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, aside) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, on);
        return [.. Crag.Slab(new Vector3(x, 0, z) - Vector3.Transform(new(0, Deep, 0), lean), size with { Y = size.Y + Deep }, lean, 900 + i)];
    }
    /// <summary>Where the sea breaks on them: before and behind each, for the foam of the ledges.</summary>
    internal static readonly (Vector3 At, int Kind, float Size, float Turn)[] Foams = [.. new (float X, float Size)[] { (Apart + .8f, 1.75f), (-Apart - .6f, 1.25f) }.SelectMany(o => new float[] { 0, PI }.Select(way => (Vector3.Transform(new(o.X, 0, 0), Set), -1, o.Size, Turn + way)))];
    /// <summary>How far one comes from a point within a slab until one stands outside of it.</summary>
    private static float Out(int slab, Vector3 from, Vector3 way) { float least = 9; foreach (var (at, n) in Planes(slab)) { float goes = Vector3.Dot(n, way); if (goes > 1e-4f) least = MathF.Min(least, Vector3.Dot(n, at - from) / goes); } return MathF.Max(.2f, least); }

    private static readonly House Rocks = new("wedded-rocks", (m, _, _) =>
    {
        for (int i = 0; i < Slabs.Length; i++) { float tone = .84f + .20f * Maker.Dice(i, 4821); Crag.Cut(m, Ledges.Reef, Planes(i), .16f + .018f * Slabs[i].Size.Y, (p, n, rim) => Ledges.Dyed(p, Ledges.Lit(n, rim) * tone), Ledges.Lines(i)); }
    }, 16) { Plain = 150 };

    /// <summary>The rope from one rock to the other, laid out of three strands, with what hangs on it.</summary>
    private static readonly House Rope = new("wedded-rope", (m, fine, _) =>
    {
        const int big = 0, small = 6; Vector3 a0 = new(Apart - .6f, 11.6f, 0), b0 = new(-Apart - .3f, 8.6f, 0); Vector3 a = a0 - Vector3.UnitX * (Out(big, a0, -Vector3.UnitX) + .1f), b = b0 + Vector3.UnitX * (Out(small, b0, Vector3.UnitX) + .1f);
        Vector3 On(float t) => Vector3.Lerp(a, b, t) - new Vector3(0, 2.1f * 4 * t * (1 - t), 0); float Thick(float t) => .15f + .16f * 4 * t * (1 - t);
        for (int s = 0; s < 3; s++) { var path = new Vector3[97]; for (int i = 0; i <= 96; i++) { float t = i / 96f, turn = t * 46 + s * Tau / 3; path[i] = On(t) + new Vector3(0, Sin(turn), Cos(turn)) * Thick(t) * .62f; } m.Tube(Fibre, path, t => Thick(t) * .68f, new(.92f + .10f * s), 7); }
        foreach (var (slab, from) in ((int, Vector3)[])[(big, a0), (small, b0)]) for (int s = 0; s < 3; s++)
        {
            var ring = new Vector3[61]; for (int i = 0; i <= 60; i++) { float t = i / 60f * Tau; var way = new Vector3(Cos(t), 0, Sin(t)); ring[i] = from + new Vector3(0, .34f * (s - 1) + .10f * Sin(t * 2 + s), 0) + way * (Out(slab, from + new Vector3(0, .34f * (s - 1), 0), way) + .09f); } m.Tube(Fibre, ring, _ => .17f, new(.85f + .08f * s), 7);
        }
        // Bunches of straw, and between them paper, folded and cut.
        for (int i = 0; i < 5; i++)
        {
            float t = .14f + .18f * i; var at = On(t) - new Vector3(0, Thick(t), 0); m.Turned(Fibre, at - new Vector3(0, 1.55f, 0), [new(0, .1f), new(.30f, 0), new(.25f, .55f), new(.13f, 1.25f), new(.15f, 1.40f), new(.10f, 1.6f)], new(1.02f), 9, null, .12f); if (i == 4) break;
            var hangs = On(t + .09f) - new Vector3(0, Thick(t + .09f), 0); for (int k = 0; k < 4; k++) { float x = k % 2 == 0 ? 0 : .26f, y = -.38f * k; m.Quad(Paper, hangs + new Vector3(x - .20f, y + .06f, .02f * k), hangs + new Vector3(x + .20f, y, .02f * k), hangs + new Vector3(x + .20f, y - .44f, .02f * k + .05f), hangs + new Vector3(x - .20f, y - .38f, .02f * k + .05f), Vector3.UnitZ, new(1), new(0, 0), new(.4f, 0), new(.4f, .4f), new(0, .4f)); }
        }
    }, 14) { Plain = 120 };

    internal static IEnumerable<Action> Parts() { foreach (var house in (House[])[Rocks, Rope]) yield return () => { while (house.Ahead()) { } }; }
    internal static void Solids(Plan plan)
    {
        for (int i = 0; i < Slabs.Length; i++) { var s = Slabs[i]; var at = Vector3.Transform(new(s.X, 0, s.Z), Set); plan.Post(at with { Y = Isle.Sea - 6 }, .46f * MathF.Min(s.Size.X, s.Size.Z), 6 + s.Size.Y * .9f); }
    }
    internal static void Draw(Canvas canvas) { if (Vector3.Distance(canvas.Eye, Middle) > 700) return; Rocks.Draw(canvas, Set); Rope.Draw(canvas, Set); }
}
