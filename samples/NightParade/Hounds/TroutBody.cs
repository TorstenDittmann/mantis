using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Hounds;

/// <summary>
/// A trout of the mountain streams, 35 centimetres long at size 1. It looks north (-Z), its middle is the point (0, 0, 0), and the graphics card bends it: see trout.vert.glsl.
/// UV: along the body from the nose to the root of the tail, and from the belly (0) to the back (1). Vertex color x is the part: 0 skin, .5 a fin, 1 an eye. In a fin y runs from the root to the edge.
/// </summary>
internal static class TroutBody
{
    // A grown one is a good foot long, so that one finds it between the stones.
    private const float Grown = 1.45f;
    private const float Long = .205f, Nose = -.105f;
    private static readonly Mesh?[] Shapes = new Mesh?[2];
    private static ShaderMaterial Look => field ??= Assets.Load(typeof(TroutBody).Assembly).Surface("hounds_trout").CreateMaterial(new PbrMaterial(Vector4.One, 0, .3f), new MaterialState { Blend = MaterialBlend.Opaque });
    private static Mesh Shape(int i) => Shapes[i] ??= Make(i == 0 ? 1 : .45f);

    // Half the height above and below the middle line, and half the width, from the nose to the root of the tail.
    private static readonly (float At, float Up, float Down, float Wide)[] Ribs =
        [(0, .0012f, .0012f, .0012f), (.03f, .0068f, .0066f, .0056f), (.08f, .0118f, .0120f, .0090f), (.16f, .0176f, .0178f, .0125f), (.26f, .0222f, .0226f, .0146f), (.40f, .0246f, .0256f, .0152f), (.55f, .0222f, .0232f, .0134f), (.70f, .0166f, .0172f, .0098f), (.84f, .0108f, .0110f, .0060f), (.93f, .0092f, .0092f, .0038f), (1, .0100f, .0100f, .0022f)];
    private static (float Up, float Down, float Wide) Rib(float t)
    {
        int i = 1; while (i < Ribs.Length - 1 && Ribs[i].At < t) i++; var (a, b) = (Ribs[i - 1], Ribs[i]); float s = Math.Clamp((t - a.At) / (b.At - a.At), 0, 1); s = i == 1 ? Sqrt(s) : s;
        return (float.Lerp(a.Up, b.Up, s), float.Lerp(a.Down, b.Down, s), float.Lerp(a.Wide, b.Wide, s));
    }
    private static Vector3 Skin(float t, float turn) { var (u, d, w) = Rib(t); var (s, c) = SinCos(turn); return new(w * s * Pow(Abs(s) + .001f, -.12f), c < 0 ? c * d : c * u, Nose + t * Long); }

    private static Mesh Make(float detail)
    {
        var points = new List<Vertex>(); var faces = new List<uint>();
        void Net(int wide, int high, Func<float, float, Vector3> at, Func<float, float, Vector4> dye, Func<float, float, Vector2> uv, bool both = false)
        {
            uint from = (uint)points.Count;
            for (int r = 0; r <= high; r++) for (int c = 0; c <= wide; c++)
            {
                float u = c / (float)wide, v = r / (float)high; const float e = .004f; var x = at(Min(1, u + e), v) - at(Max(0, u - e), v); var y = at(u, Min(1, v + e)) - at(u, Max(0, v - e)); var n = Vector3.Cross(y, x); points.Add(new(at(u, v), n.LengthSquared() > 1e-18f ? Vector3.Normalize(n) : -Vector3.UnitZ, dye(u, v), uv(u, v)));
                if (r < high && c < wide) { uint a = from + (uint)(r * (wide + 1) + c), b = a + (uint)wide + 1; faces.AddRange([a, b, b + 1, a, b + 1, a + 1]); if (both) faces.AddRange([a, b + 1, b, a, a + 1, b + 1]); }
            }
        }
        int round = (int)(28 * detail), length = (int)(46 * detail);
        Net(round, length, (u, v) => Skin(v * v * .25f + v * .75f, -u * Tau), (_, _) => new(0, 0, 0, 1), (u, v) => new(v * v * .25f + v * .75f, .5f + .5f * Cos(u * Tau)));
        // A fin: along its root on the body, and out to an edge that is a little torn between the rays.
        void Fin(Vector3 a, Vector3 b, Vector3 outA, Vector3 outB, int rays, float belly = .12f, float thick = 0) => Net(Math.Max(4, (int)(rays * detail)), Math.Max(2, (int)(5 * detail)),
            (u, v) => { float edge = 1 + belly * Sin(PI * u) - .035f * Pow(Abs(Sin(u * rays * PI / 2)), 3) * v; return Vector3.Lerp(a, b, u) + Vector3.Lerp(outA, outB, u) * (v * edge) + new Vector3(thick * Sin(PI * u) * v * v, 0, 0); }, (u, v) => new(.5f, v, u, 1), (u, v) => new(u * rays, v), true);
        Vector3 Ridge(float t, float sink = .002f) { var p = Skin(t, 0); return p with { Y = p.Y - sink }; }
        Vector3 Keel(float t, float sink = .002f) { var p = Skin(t, PI); return p with { Y = p.Y + sink }; }
        Fin(Ridge(.43f), Ridge(.58f), new(0, .025f, .011f), new(0, .009f, .013f), 12);
        Fin(Ridge(.79f), Ridge(.825f), new(0, .008f, .010f), new(0, .004f, .009f), 3);
        Fin(Keel(.70f), Keel(.79f), new(0, -.021f, .009f), new(0, -.007f, .012f), 10);
        // The tail has two points, and the upper one is a little longer.
        float end = Nose + Long - .002f; Fin(new(0, .0095f, end), new(0, 0, end + .002f), new(0, .0205f, .040f), new(0, .001f, .0275f), 9, .05f); Fin(new(0, 0, end + .002f), new(0, -.0095f, end), new(0, -.001f, .0275f), new(0, -.0195f, .038f), 9, .05f);
        for (int side = -1; side < 2; side += 2)
        {
            var breast = Skin(.215f, PI - side * .95f) * new Vector3(-1, 1, 1); breast = breast with { X = Abs(breast.X) * side * .92f }; var hip = Skin(.55f, PI) with { X = side * .0055f };
            Fin(breast + new Vector3(0, .003f, 0), breast + new Vector3(0, -.003f, .005f), new(side * .023f, -.009f, .021f), new(side * .009f, -.012f, .017f), 9, .16f);
            Fin(hip + new Vector3(0, .003f, 0), hip + new Vector3(-side * .002f, .002f, .009f), new(side * .011f, -.010f, .015f), new(side * .002f, -.007f, .012f), 7, .14f);
            var at = Skin(.085f, side * 1.02f); at.X = Abs(at.X) * side; var way = Vector3.Normalize(new Vector3(side, .16f, -.18f)); var along = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); var over = Vector3.Cross(along, way);
            Net((int)(16 * detail), (int)(8 * detail), (u, v) => { var (s, c) = SinCos(side * u * Tau); var (q, h) = SinCos(v * PI / 2); return at + (along * c + over * s) * (q * .0042f) + way * (h * .0016f - .0003f); }, (_, v) => new(1, v, 0, 1), (u, v) => new(u, v));
        }
        return new([.. points], [.. faces]) { Shading = Look };
    }

    public static Instance At(Vector3 at, Vector3 ahead, float roll, float size, float beat, float force, float bend, int own)
    {
        var world = Matrix4x4.CreateScale(size * Grown) * Matrix4x4.CreateRotationZ(roll) * Matrix4x4.CreateRotationY(-Atan2(ahead.X, -ahead.Z)) * Matrix4x4.CreateTranslation(at);
        return new(world, new Vector4((beat - Floor(beat)) * Tau, force, bend, own * .37f % 1));
    }
    public static void Draw(Scene scene, List<Instance> close, List<Instance> far)
    {
        if (close.Count > 0) scene.Batches.Add(new(Shape(0), [.. close]) { Id = "trout-close", ShadowCascades = 1 }); if (far.Count > 0) scene.Batches.Add(new(Shape(1), [.. far]) { Id = "trout", ShadowCascades = 1 });
    }

    public static void Shows()
    {
        Show.Add("trout", c => Draw(c.Scene, [At(new(0, .5f, 0), new(-1, 0, .25f), 0, 2.8f, c.Time * 1.6f, .35f, 0, 1), At(new(.1f, 1.0f, .5f), new(.9f, 0, .5f), 0, 2.8f, c.Time * 7, 1, .5f, 4), At(new(-.2f, 1.45f, 0), new(-.5f, 0, -1), .9f, 2.4f, 0, .2f, 0, 7)], []));
    }
}
