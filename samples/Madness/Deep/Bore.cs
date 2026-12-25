using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// A stretch of a polished tunnel in full detail, along a <see cref="Path"/>: slate as smooth as a sill that ten thousand sleeves have rubbed, wet, with
/// what is left of the masons' blocks in it. It follows the shape of <see cref="Burrows"/> to within three centimetres, which has the solids.
/// Texture coordinates are metres along the tunnel and around it from the middle of the floor.
/// </summary>
internal sealed class Bore(Path path, float from, float to, params (float From, string Kind)[] bands)
{
    internal const float Half = Burrows.Half, Round = 1.25f, Side = 2 * (Half - Round), Turn = MathF.PI / 2 * Round, Around = 4 * (Side + Turn);
    /// <summary>The way around is stretched a little to this length, so that the pictures meet at the roof.</summary>
    private const float Whole = 16;
    private readonly List<(Batch Batch, Vector3 Low, Vector3 High)> _parts = [];

    /// <summary>Whether a point of the plain rock is hidden behind this.</summary>
    public bool Covers(Vector3 p) { var (s, _) = path.Near(p); var off = p - path.At(s); return s > from + .5f && s < to - .5f && MathF.Abs(Vector3.Dot(off, path.Right(s))) < Half + .3f && off.Y is > -.3f and < Half * 2 + .3f; }

    // A point of the outline, by metres around from the middle of the floor: to the side and up, and the way out of the rock.
    private static (Vector2 At, Vector2 In) Rim(float w)
    {
        float sign = w < 0 ? -1 : 1; w = MathF.Abs(w); float x, y, nx, ny;
        if (w < Side / 2) (x, y, nx, ny) = (w, 0, 0, 1);
        else if ((w -= Side / 2) < Turn) { var (s, c) = MathF.SinCos(w / Round); (x, y, nx, ny) = (Side / 2 + Round * s, Round - Round * c, -s, c); }
        else if ((w -= Turn) < Side) (x, y, nx, ny) = (Half, Round + w, -1, 0);
        else if ((w -= Side) < Turn) { var (s, c) = MathF.SinCos(w / Round); (x, y, nx, ny) = (Side / 2 + Round * c, Round + Side + Round * s, -c, -s); }
        else (x, y, nx, ny) = (MathF.Max(0, Side / 2 - (w - Turn)), Half * 2, 0, -1);
        return (new(x * sign, y), new(nx * sign, ny));
    }

    /// <summary>The outline of a tunnel by metres around from the middle of the floor, 7.98 to each side: to the side and up, and the way out of the rock.</summary>
    public static (Vector2 At, Vector2 In) Outline(float w) => Rim(w);

    // Long shallow swellings, as a river leaves them in its bed. The floor has less of them.
    private static float Swell(float s, float w)
    {
        // Meets itself in the middle of the roof.
        var (sin, cos) = MathF.SinCos(w / Around * MathF.Tau); var ring = new Vector3(sin * 2.6f, cos * 2.6f, 0); float low = SeededNoise.Fractal(ring + new Vector3(0, 0, s * .30f), 2, 501), mid = SeededNoise.Fractal(ring * 2.4f + new Vector3(0, 0, s * .75f), 2, 502), floor = MathF.Abs(w) < Side / 2 ? .45f : 1; return (low * .030f + mid * .018f) * floor - .004f + Rib(s, w);
    }
    // Something was carved here before the walls were polished. It lies in a shallow bed on the left side of whoever walks down, on the straight part of the wall.
    private const float Foot = Side / 2 + Turn + .02f;
    private static float Ease(float x) { x = Math.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }
    private float Inside(float s, float w) { float best = -9; foreach (var (start, _) in bands) best = MathF.Max(best, MathF.Min(MathF.Min(s - start, start + Relief.Row - s), MathF.Min(-w - Foot, Foot + Relief.Course + w))); return best; }
    // How far the arches keep away from it, and how deep its bed is. The rock covers the first centimetres of its edges, not everywhere alike.
    private float Cut(float s, float w) => bands.Length == 0 ? 0 : Ease((Inside(s, w) + .45f) / .4f);
    private float Pit(float s, float w) { float inside = bands.Length == 0 ? -1 : Inside(s, w); return inside < -.1f ? 0 : Ease((inside + .02f - .05f * (SeededNoise.Fractal(new Vector2(s * 3.1f, w * 3.1f), 2, 506) + .4f)) / .09f); }
    private readonly List<Batch> _carved = [];
    private IEnumerable<float> Carve()
    {
        foreach (var (start, kind) in bands)
        {
            if (Relief.Band(kind, 0, Relief.Row) is not { } look) continue; const int Wide = 48; var points = new Vertex[(Wide + 1) * 2]; var order = new List<uint>();
            for (int i = 0; i <= Wide; i++) for (int k = 0; k < 2; k++)
            {
                float u = i * Relief.Row / Wide, s = start + u, w = -Foot - k * Relief.Course; var (at, into) = Rim(w); points[i * 2 + k] = new(path.At(s) + path.Right(s) * at.X + Vector3.UnitY * at.Y, path.Right(s), new(.085f, .088f, .084f, 1), new(u, k * Relief.Course)); if (i < Wide && k == 0) { uint a = (uint)i * 2; order.AddRange([a, a + 2, a + 3, a, a + 3, a + 1]); }
            }
            _carved.Add(new(new([.. points], [.. order]) { Shading = look }, [new(Matrix4x4.Identity, Vector4.One)]) { Id = "carved-" + kind, StaticTransforms = true }); yield return 1;
        }
    }

    /// <summary>Metres from one arch of harder stone to the next.</summary>
    public const float Bay = 2.7f;
    // The masons set an arch in every bay. It was a foot high once. What is left is a soft ridge, gone in places.
    private static float Rib(float s, float w)
    {
        float number = MathF.Round(s / Bay), off = MathF.Abs(s - number * Bay) + SeededNoise.Fractal(new Vector2(w * .8f, number * 7), 2, 503) * .035f; if (off > .5f) return 0; float edge = Math.Clamp((.30f - off) / .13f, 0, 1); edge = edge * edge * (3 - 2 * edge);
        float left = Math.Clamp(.80f + SeededNoise.Fractal(new Vector2(w * .42f, number * 3.3f), 2, 504) * 1.3f, .12f, 1), floor = Math.Clamp((MathF.Abs(w) - Side / 2) / Turn, .06f, 1); return edge * left * floor * .068f;
    }
    private Vector3 Point(float s, float w) { var (at, into) = Rim(w); float end = MathF.Min(s - from, to - s); /* It comes out of the plain rock at both ends. */ float cut = Cut(s, w), swell = (Swell(s, w) * (1 - cut) + .018f * cut - .06f * Pit(s, w)) * Math.Clamp((end - .6f) / 1.5f, 0, 1) - .03f + .045f * Math.Clamp(end / .45f, 0, 1); at += into * swell; return path.At(s) + path.Right(s) * at.X + Vector3.UnitY * at.Y; }

    public IEnumerable<float> Load()
    {
        const float Step = .08f; int rows = (int)MathF.Ceiling((to - from) / Step), columns = (int)MathF.Ceiling(Around / Step); const int Piece = 30; var look = Material();
        for (int start = 0; start < rows; start += Piece)
        {
            int count = Math.Min(Piece, rows - start) + 1; var points = new Vertex[count * (columns + 1)]; var order = new List<uint>(); var (low, high) = (new Vector3(1e9f), new Vector3(-1e9f));
            for (int r = 0; r < count; r++)
            {
                float s = from + (start + r) * (to - from) / rows; float base_ = path.At(s).Y;
                for (int c = 0; c <= columns; c++)
                {
                    float w = (c / (float)columns - .5f) * Around; const float E = .02f; var p = Point(s, w); var along = Point(s + E, w) - Point(s - E, w); var side = Point(s, MathF.Min(w + E, Around / 2)) - Point(s, MathF.Max(w - E, -Around / 2)); var n = Vector3.Normalize(Vector3.Cross(side, along)); if (Vector3.Dot(n, path.At(s) + new Vector3(0, Half, 0) - p) < 0) n = -n;
                    float up = p.Y - base_, corner = 1 - MathF.Min(1, MathF.Abs(MathF.Abs(w) - (Side * 1.5f + Turn * 1.5f)) / 1.1f), foot = 1 - MathF.Min(1, MathF.Abs(MathF.Abs(w) - (Side * .5f + Turn * .5f)) / .7f); float shelter = MathF.Max(corner, foot * .45f); (low, high) = (Vector3.Min(low, p), Vector3.Max(high, p));
                    points[r * (columns + 1) + c] = new(p, n, new(1 - corner * .35f, Math.Clamp(up / 5, 0, 1), shelter, 1), new(s, w * Whole / Around));
                    if (r + 1 < count && c < columns) { uint a = (uint)(r * (columns + 1) + c), b = a + 1, d = a + (uint)columns + 1; order.AddRange([a, b, d + 1, a, d + 1, d]); }
                }
                if (r % 6 == 5) yield return (start + r) / (float)rows;
            }
            // The tunnel is seen from inside.
            var (i, j, k) = (points[order[0]], points[order[1]], points[order[2]]); if (Vector3.Dot(Vector3.Cross(j.Position - i.Position, k.Position - i.Position), i.Normal) < 0) for (int t = 0; t < order.Count; t += 3) (order[t + 1], order[t + 2]) = (order[t + 2], order[t + 1]);
            _parts.Add((new(new([.. points], [.. order]) { Shading = look }, [new(Matrix4x4.Identity, Vector4.One)]) { Id = "bore", StaticTransforms = true }, low, high)); yield return (start + count) / (float)rows;
        }
        foreach (float part in Hang()) yield return part; foreach (float part in Carve()) yield return part;
    }

    // Slime hangs from the roof in threads, most of them where an arch gives it an edge to hang from.
    private Batch? _threads;
    /// <summary>A thread of slime that hangs from the origin, one long and with a drop at its end.</summary>
    public static Mesh Thread { get; } = Drip();
    private static Mesh Drip()
    {
        // From the root down: wide, thin, and a drop at the end. The unit is one long.
        (float Y, float R)[] shape = [(.02f, 2.1f), (-.02f, 1.25f), (-.07f, .74f), (-.17f, .42f), (-.36f, .26f), (-.62f, .17f), (-.80f, .19f), (-.89f, .34f), (-.94f, .46f), (-.98f, .36f), (-1, 0)]; const int Sides = 9; var points = new List<Vertex>(); var order = new List<uint>();
        for (int r = 0; r < shape.Length; r++) for (int k = 0; k <= Sides; k++) { var (sin, cos) = MathF.SinCos(k * MathF.Tau / Sides); points.Add(new(new(sin * shape[r].R, shape[r].Y, cos * shape[r].R), Vector3.Normalize(new Vector3(sin, r < 3 ? -.7f : r > 8 ? -.9f : 0, cos)), Vector4.One, new(k / (float)Sides, r / 10f))); if (r + 1 < shape.Length && k < Sides) { uint a = (uint)(r * (Sides + 1) + k), b = a + (uint)Sides + 1; order.AddRange([a, b, a + 1, a + 1, b, b + 1]); } }
        return new([.. points], [.. order]) { Material = new PbrMaterial(new(.030f, .034f, .022f, 1), 0, .04f) { Translucency = new(.10f, .11f, .06f) } };
    }
    private IEnumerable<float> Hang()
    {
        var random = new Mason(733); var all = new List<Instance>();
        for (int i = 0; i < (int)((to - from) * 7); i++)
        {
            if (i % 48 == 47) yield return 1; float s = from + random.Next() * (to - from), w = (random.Next() - .5f) * 6.4f + Around / 2; if (random.Next() < .72f) s = MathF.Round(s / Bay) * Bay + random.Next(.12f, .34f) * (random.Next() < .5f ? -1 : 1); if (s < from + 1 || s > to - 1) continue; if (w > Around / 2) w -= Around;
            if (SeededNoise.Fractal(new Vector2(s * .8f, w * .5f), 2, 505) < -.12f) continue; float long_ = .09f + .55f * MathF.Pow(random.Next(), 3), thick = .018f + .020f * random.Next(); var p = Point(s, w) + new Vector3(0, .008f, 0); all.Add(new(Matrix4x4.CreateScale(thick, long_, thick) * Matrix4x4.CreateRotationY(random.Next() * 6) * Matrix4x4.CreateTranslation(p), new(.9f + .2f * random.Next(), 1, 1, 1)));
        }
        _threads = new(Thread, [.. all]) { Id = "slime-threads", Passes = RenderPass.Color, StaticTransforms = true };
    }

    /// <summary>A picture of the slate: "bore" with its colour or with its slope and height, "borewear" with how rough it is, or "borefine" for a close look.</summary>
    public static TextureMap Picture(string name, bool color = false) { var maps = Stock.Of("deep").Scene("deep_bore").Primitives.First(p => p.MaterialName == name).Mesh.Maps!; return (color ? maps.BaseColor! : maps.MetallicRoughness!) with { Anisotropy = 8 }; }
    /// <summary>The slate of the tunnels. Set "dots" and "trail" as in <see cref="Burrows"/>.</summary>
    public static ShaderMaterial Material() => Stock.Of("deep").Surface("deep_bore_slate").CreateMaterial(new PbrMaterial(Vector4.One, 0, .3f), new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.Back })
        .With("stone", Picture("bore", true)).With("stonedata", Picture("bore")).With("worn", Picture("borewear")).With("fine", Picture("borefine"));

    /// <summary>What the torch does in a wet tunnel. Call it once a frame.</summary>
    public static void Shine(World world, in Sight sight, Path path)
    {
        // What the torch lights shines back from everything that is wet. Down a long tunnel the rim of the beam lights the walls all the way, and they light each other.
        if (world.Hero.Lit && path.Near(sight.Eye).Off < 32)
        {
            const float Reach = 40; float far = world.Level.Rigid.CastRay(sight.Eye, sight.Eye + sight.Forward * Reach, out var hit) ? hit.Fraction * Reach : Reach; var warm = new Vector3(1, .82f, .60f);
            if (far < Reach) sight.Lights.Add(LocalLight.Point(hit.Point + hit.Normal * MathF.Min(1.1f, .2f + far * .12f), warm * (MathF.Min(1, far / 4) * 900 / (12 + far * far)), 26) with { Specular = 1, Scatter = 0 });
            // They stand off the middle, each to another side, or their highlights would look like lamps in a row.
            foreach (var (ahead, side, up, strong) in ((float, float, float, float)[])[(4, .9f, 1.5f, 3.4f), (7.5f, -.7f, 3.2f, 7), (12, .5f, 2.6f, 10), (18, -.6f, 2.2f, 13), (26, .4f, 3, 16)])
            {
                float share = Math.Clamp((far - ahead) / 4, 0, 1); if (share <= 0) continue; float s = path.Near(sight.Eye + sight.Forward * ahead).S;
                sight.Lights.Add(LocalLight.Point(path.At(s) + path.Right(s) * side + new Vector3(0, up, 0), warm * (strong * share), 13) with { Specular = .3f, Scatter = 0 });
            }
        }
    }

    public void Draw(Scene scene, Vector4 dots, Vector4 trail)
    {
        // The walls cast no shadow on each other: the lamp is where the eyes are, and on stone this smooth its shadows would only be specks.
        if (_parts.Count > 0) scene.Reflections ??= new ScreenReflections(1, 9, 0, .5f, .42f);
        if (_threads is { } threads) scene.Batches.Add(threads); foreach (var band in _carved) scene.Batches.Add(band);
        foreach (var (batch, low, high) in _parts) if (Geometry.Visible(low, high, scene.ViewProjection)) { var look = batch.Mesh.Shading!.With("dots", dots).With("trail", trail); scene.Batches.Add(batch with { Passes = RenderPass.Color, Mesh = new Mesh(batch.Mesh.Vertices, batch.Mesh.Indices) { Shading = look } }); }
    }
}
