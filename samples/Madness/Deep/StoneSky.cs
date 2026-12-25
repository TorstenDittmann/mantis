using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The sky of a world that was young, set into the roof of the round vault. Its stars are pieces of clear stone that drink the light of a torch and give it back
/// for some seconds, so whoever looks around with the torch draws the sky behind the beam, and whoever puts the torch out stands under stars.
/// </summary>
/// <param name="middle">The middle of the circle on which the dome begins.</param>
internal sealed class StoneSky(Vector3 middle, float wide, float high)
{
    private readonly record struct Star(Vector3 At, Matrix4x4 Turn, Vector3 Tone, float Most);
    private readonly List<Star> _stars = [], _lines = []; private float[] _held = [], _heldLines = []; private Instance[] _now = [], _nowLines = []; private Mesh? _star, _line; private float _then = -1;

    /// <summary>A place on the dome. Turns count as in the vault: 0 is the way in and 180 the great tunnel, and it rises from 0 to 90 degrees.</summary>
    public (Vector3 At, Vector3 In) On(float around, float up)
    {
        var (s, c) = MathF.SinCos(around * MathF.PI / 180); var (y, x) = MathF.SinCos(up * MathF.PI / 180); var p = new Vector3(s * x * wide, y * high, c * x * wide); var n = -Vector3.Normalize(new Vector3(p.X / (wide * wide), p.Y / (high * high), p.Z / (wide * wide))); return (middle + p + n * .13f, n);
    }

    // Pictures in the sky, as chains of (around, up). Over the mouth of the tunnel stands the five-pointed one, and a chain of stars runs from it down to the mouth.
    private static readonly (float Around, float Up)[][] Signs =
    [
        [(180, 62), (166.5f, 27), (201, 48), (159, 48), (193.5f, 27), (180, 62)], [(180, 25), (178, 19), (181, 13), (179, 8)],
        [(92, 22), (104, 34), (96, 46), (78, 52), (62, 44), (74, 38), (92, 40), (104, 34)], [(74, 38), (56, 30), (44, 16)], [(74, 38), (64, 24), (60, 12)],
        [(232, 10), (240, 24), (247, 15), (256, 36), (266, 19), (272, 28), (284, 9)],
        [(318, 24), (326, 38), (344, 44), (2, 36), (6, 22), (352, 13), (332, 13), (318, 24)], [(326, 38), (340, 28), (352, 13)], [(340, 28), (2, 36)],
        [(20, 58), (50, 68), (110, 72), (170, 74), (230, 70), (270, 62), (292, 52)],
    ];

    /// <summary>The meshes of one star and of one strip between two stars, both two units wide and with y away from the stone. The colour of an instance is its light.</summary>
    public static (Mesh Star, Mesh Line) Cut()
    {
        // Five rays with a ridge, a little proud of the stone.
        var points = new List<Vertex>(); var order = new List<uint>(); var top = new Vector3(0, .16f, 0);
        for (int k = 0; k < 10; k++) { Vector3 Edge(int j) { var (s, c) = MathF.SinCos(j * MathF.PI / 5); float r = j % 2 == 0 ? 1 : .40f; return new(s * r, 0, c * r); } var (a, b) = (Edge(k), Edge(k + 1)); var n = Vector3.Normalize(Vector3.Cross(a - top, b - top)); if (n.Y < 0) n = -n; uint first = (uint)points.Count; points.Add(new(top, n, new(0, 0, 0, 1), default)); points.Add(new(a, n, Vector4.One, default)); points.Add(new(b, n, Vector4.One, default)); order.AddRange([first, first + 1, first + 2]); }
        var shade = Stock.Of("deep").Surface("deep_star").CreateMaterial(new PbrMaterial(Vector4.One, 0, .2f), new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.None });
        var star = new Mesh([.. points], [.. order]) { Shading = shade }; var line = new Mesh([.. Geometry.Cube.Vertices.Select(v => v with { Position = v.Position * 2, Color = new(.4f, 0, 0, 1) })], Geometry.Cube.Indices) { Shading = shade }; return (star, line);
    }

    public void Load()
    {
        var random = new Mason(1931); _stars.Clear(); _lines.Clear();
        foreach (var sign in Signs) for (int i = 0; i < sign.Length; i++)
        {
            Set(_stars, sign[i].Around, sign[i].Up, .20f + .14f * random.Next(), random.Next(), 1); if (i + 1 >= sign.Length) continue; var (from, _) = On(sign[i].Around, sign[i].Up); float to = sign[i + 1].Around; if (to - sign[i].Around > 180) to -= 360; else if (to - sign[i].Around < -180) to += 360;
            // The lines between them are thin strips that follow the dome.
            int parts = Math.Max(2, (int)(Vector3.Distance(from, On(to, sign[i + 1].Up).At) / .55f)); for (int k = 0; k < parts; k++)
            {
                Vector3 At(float t) { var (a, _) = On(sign[i].Around, sign[i].Up); var (b, _) = On(to, sign[i + 1].Up); var way = Vector3.Lerp(a, b, t) - middle; float size = 1 / MathF.Sqrt((way.X * way.X + way.Z * way.Z) / (wide * wide) + way.Y * way.Y / (high * high)); return middle + way * size; }
                float share = .5f / parts; var (p, q) = (At(k / (float)parts + share * .22f), At((k + 1) / (float)parts - share * .22f)); var mid = (p + q) / 2; var rel = mid - middle; var n = -Vector3.Normalize(new Vector3(rel.X / (wide * wide), rel.Y / (high * high), rel.Z / (wide * wide))); mid += n * .12f; var x = Vector3.Normalize(q - p); var z = Vector3.Normalize(Vector3.Cross(x, n)); float half = Vector3.Distance(p, q) / 2;
                _lines.Add(new(mid, new(x.X * half, x.Y * half, x.Z * half, 0, n.X * .022f, n.Y * .022f, n.Z * .022f, 0, z.X * .032f, z.Y * .032f, z.Z * .032f, 0, mid.X, mid.Y, mid.Z, 1), new(.42f, .62f, .80f), .34f));
            }
        }
        // The small ones, thick along a band from side to side, as the sky really is.
        for (int i = 0; i < 2200; i++)
        {
            float around = random.Next() * 360, up = MathF.Asin(random.Next()) * 180 / MathF.PI * .93f + 4; if (up > 84) continue; var (at, _) = On(around, up); var d = Vector3.Normalize(at - middle); float band = MathF.Abs(Vector3.Dot(d, Vector3.Normalize(new(.62f, .45f, -.64f)))); if (random.Next() > .16f + .84f * MathF.Exp(-band * band * 34)) continue;
            Set(_stars, around, up, .05f + .13f * MathF.Pow(random.Next(), 3), random.Next(), .75f);
        }
        _held = new float[_stars.Count]; _heldLines = new float[_lines.Count]; _now = new Instance[_stars.Count]; _nowLines = new Instance[_lines.Count];
        (_star, _line) = Cut();
        void Set(List<Star> to, float around, float up, float size, float hue, float most)
        {
            var (at, n) = On(around, up); var x = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, n)); var z = Vector3.Cross(x, n); float turn = size > .19f ? 0 : hue * 9; var (s, c) = MathF.SinCos(turn); var (u, v) = (x * c + z * s, z * c - x * s); var tone = hue > .86f ? new Vector3(1, .72f, .42f) : hue > .5f ? new Vector3(.62f, .80f, 1) : new Vector3(.80f, .90f, 1);
            to.Add(new(at, new(u.X * size, u.Y * size, u.Z * size, 0, n.X * size, n.Y * size, n.Z * size, 0, v.X * size, v.Y * size, v.Z * size, 0, at.X, at.Y, at.Z, 1), tone, most));
        }
    }

    public void Draw(Scene scene, World world, in Sight sight)
    {
        if (_star == null || _line == null || Vector3.DistanceSquared(sight.Eye, middle) > 34 * 34) { _then = -1; return; }
        float step = _then < 0 ? 0 : Math.Clamp(sight.Seconds - _then, 0, .1f); _then = sight.Seconds; float time = sight.Seconds; var beam = world.Hero.Limbs.Beam(world, sight); bool on = world.Hero.Lit;
        float all = Glow(_stars, _held, _now); Glow(_lines, _heldLines, _nowLines);
        // What they give back falls on the floor. The more of the sky somebody has woken, the more of the room there is to see.
        sight.Lights.Add(LocalLight.Point(middle + new Vector3(0, high * .16f, 0), new Vector3(.52f, .68f, .88f) * (70 + MathF.Min(260, all * 1.4f)), 44) with { Scatter = 0, Specular = 0 });
        scene.Batches.Add(new(_star, _now) { Id = "stars", Passes = RenderPass.Color }); scene.Batches.Add(new(_line, _nowLines) { Id = "star-lines", Passes = RenderPass.Color });
        float Glow(List<Star> stars, float[] held, Instance[] now)
        {
            float sum = 0; for (int i = 0; i < stars.Count; i++)
            {
                var star = stars[i]; float want = 0; if (on) { var to = star.At - beam.At; want = Smooth((Vector3.Dot(Vector3.Normalize(to), beam.Way) - .80f) / .17f); }
                // It fills within half a second and takes ten to fade.
                held[i] = want > held[i] ? MathF.Min(want, held[i] + step * 2.2f) : MathF.Max(want, held[i] - step * (.03f + .22f * held[i])); float twinkle = 1 + .12f * MathF.Sin(time * (1.1f + i % 7 * .3f) + i * 2.4f);
                now[i] = new(star.Turn, new(star.Tone, star.Most * (.09f + 7 * held[i]) * twinkle)); sum += held[i];
            }
            return sum;
        }
        static float Smooth(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    }
}
