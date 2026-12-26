using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// What stands before the plane when it comes out of the gale: the mountains, black and far too high, and over their peaks a city that hangs from the sky
/// with its towers down. Ice dust bends the light around the curve of the earth. The picture trembles in bands, grows as one comes closer, and then goes to
/// pieces from the top. The shapes are those of the city itself: cut cones, terraces, tiers of thin discs, needles in fives, cubes, and bridges between them.
/// </summary>
internal sealed class Mirage : Place
{
    public static Mirage Of(World world) => (Mirage)world.Level.Places.First(p => p is Mirage);
    private const float Far = 9200, Wide = 11500, Hangs = 5150; private const int Kinds = 9;
    private int _land = -1, _city = -1, _breaks = -1; private Mesh[]? _shapes; private Mesh? _range; private Instance[][] _towers = [];
    public override void Lay(World world, Level level) => (_land, _city, _breaks) = (-1, -1, -1);
    /// <summary>The haze opens on the mountains.</summary>
    public void Land(World world) => _land = world.Tick;
    /// <summary>The city comes out above them.</summary>
    public void City(World world) => _city = world.Tick;
    /// <summary>It goes to pieces.</summary>
    public void Break(World world) => _breaks = world.Tick;

    private static float H(int i, int k) => Masonry.Hash(i, k, 6200);

    // ---- The shapes, one metre high with their foot at zero

    private static Mesh Turned(int sides, bool star, params (float R, float Y)[] line)
    {
        var points = new List<Vertex>(); var order = new List<uint>(); int n = star ? sides * 2 : sides; Vector3 At(int i, (float R, float Y) p) { float a = MathF.Tau * (i + .5f) / n, r = p.R * (star && i % 2 == 1 ? .5f : 1); return new(MathF.Cos(a) * r, p.Y, MathF.Sin(a) * r); }
        for (int k = 0; k + 1 < line.Length; k++) for (int i = 0; i < n; i++)
        {
            Vector3 a = At(i, line[k]), b = At(i + 1, line[k]), c = At(i + 1, line[k + 1]), d = At(i, line[k + 1]); var flat = Vector3.Cross(d - a, b - a); if (flat.LengthSquared() < 1e-12f) flat = Vector3.Cross(c - a, b - a); if (flat.LengthSquared() < 1e-12f) continue; flat = Vector3.Normalize(flat); uint o = (uint)points.Count;
            foreach (var p in (Vector3[])[a, b, c, d]) { var round = new Vector3(p.X, 0, p.Z); var normal = sides > 8 && !star && round.LengthSquared() > 1e-8f && MathF.Abs(flat.Y) < .9f ? Vector3.Normalize(Vector3.Normalize(round) * MathF.Sqrt(1 - flat.Y * flat.Y) + new Vector3(0, flat.Y, 0)) : flat; points.Add(new(p, normal, Vector4.One, new((i + (p == a || p == d ? 0 : 1)) / (float)n, p.Y))); }
            order.AddRange([o, o + 1, o + 2, o, o + 2, o + 3]);
        }
        return new([.. points], [.. order]);
    }
    private static (float, float)[] Discs(int count, float wide, float from) { var line = new List<(float, float)> { (wide * .55f, 0), (wide * .42f, from) }; for (int i = 0; i < count; i++) { float y = from + (1 - from) * i / count, r = wide * (1 - .62f * i / count), thick = (1 - from) / count; line.AddRange([(r * .45f, y), (r, y + thick * .42f), (r, y + thick * .52f), (r * .42f, y + thick * .62f), (r * .42f, y + thick)]); } line.Add((0, 1)); return [.. line]; }
    private static (float, float)[] Steps(int count, float wide, float top) { var line = new List<(float, float)>(); for (int i = 0; i < count; i++) { float r = wide + (top - wide) * i / (count - 1f); line.AddRange([(r, (float)i / count), (r, (i + 1f) / count)]); } line.Add((0, 1)); return [.. line]; }
    private static Mesh Shape(int kind) => kind switch
    {
        0 => Turned(16, false, (.26f, 0), (.17f, .72f), (.17f, .74f), (.07f, .74f), (.06f, 1), (0, 1)), // A cut cone with a shaft on it.
        1 => Turned(4, false, Steps(5, .36f, .12f)), 2 => Turned(16, false, Discs(7, .20f, .35f)), 3 => Turned(8, false, (.045f, 0), (.03f, .55f), (.05f, .57f), (.028f, .60f), (0, 1)), // A needle.
        4 => Turned(5, true, (.34f, 0), (.34f, .46f), (.22f, .46f), (.22f, .8f), (.12f, .8f), (.10f, 1), (0, 1)), 5 => Turned(4, false, (.42f, 0), (.42f, .82f), (.30f, .82f), (.30f, 1), (0, 1)), // A cube.
        6 => Turned(16, false, (.12f, 0), (.11f, .50f), (.20f, .60f), (.22f, .68f), (.18f, .77f), (.08f, .84f), (.07f, 1), (0, 1)), // It swells below its end.
        7 => Turned(16, false, (.13f, 0), (.12f, .78f), (.34f, .84f), (.34f, .90f), (.10f, .92f), (.09f, 1), (0, 1)), // A table on a leg.
        _ => Turned(8, false, (.5f, -.5f), (.5f, .5f)) // A bridge.
    };

    // Rows behind each other, the nearest last. In each row needles stand in fives, and what stands side by side is joined by bridges.
    private static Instance[][] Raise()
    {
        var all = Enumerable.Range(0, Kinds).Select(_ => new List<Instance>()).ToArray(); int id = 0; for (int row = 5; row >= 0; row--)
        {
            float z = -row * 520, step = 900; (float X, float High, float Thick)? last = null; for (float x = -Wide; x < Wide; x += step * (.55f + .8f * H(id, 1)))
            {
                id++; float middle = 1 - MathF.Abs(x) / Wide, rises = .32f + .68f * MathF.Pow(middle, .8f), high = (row % 2 == 0 ? 3150 : 4150) * rises * (.40f + 1.0f * H(id, 2) * H(id, 3) + .25f * H(id, 4)); int kind = (int)(H(id, 5) * 8); float broad = high * (.75f + .5f * H(id, 6)); if (kind is 5 or 1) (high, broad) = (high * .55f, high * .62f);
                void Put(int k, float px, float pz, float tall, float wide) => all[k].Add(new(Matrix4x4.CreateScale(wide, -tall, wide) * Matrix4x4.CreateRotationY(H(id, 7) * 6) * Matrix4x4.CreateTranslation(px, 0, z + pz), new(H(id, 8), row / 5f, tall / 4750, 0)));
                if (kind == 3) { for (int i = 0; i < 5; i++) { var (s, c) = MathF.SinCos(i * MathF.Tau / 5 + .4f); Put(3, x + c * 170, s * 170, high * (1.05f + .22f * H(id + i, 9)), high * 1.1f); } } else Put(kind, x, 0, high, broad);
                if (last is { } l && H(id, 10) < .62f && x - l.X < 1150) { float y = -MathF.Min(high, l.High) * (.35f + .35f * H(id, 11)); all[8].Add(new(Matrix4x4.CreateScale(60, x - l.X, 60) * Matrix4x4.CreateRotationZ(MathF.PI / 2) * Matrix4x4.CreateTranslation((x + l.X) / 2, y, z), new(H(id, 8), row / 5f, -y / 3800, 0))); } last = (x, high, broad);
            }
        }
        return [.. all.Select(l => l.ToArray())];
    }

    // The ridges as they are, from the camp, one behind the other, and drawn upward a little by the same dust. Whoever flies there in chapter 7 knows them again.
    private static IEnumerable<Mesh?> Ridges()
    {
        const int Many = 560; const float Side = 44000, Small = .30f; var points = new List<Vertex>(); var order = new List<uint>(); (float From, float To, float Off)[] rows = [(-20500, -27000, 900), (-16500, -20500, 450), (-11500, -16500, 0)]; for (int r = 0; r < rows.Length; r++)
        {
            var high = new float[Many + 1]; for (int i = 0; i <= Many; i++) { float x = -Side + 2 * Side * i / Many, top = 0; for (float z = rows[r].From; z > rows[r].To; z -= 420) top = MathF.Max(top, Range.Height(x + Range.Gap.X, z)); high[i] = top * Small * 1.35f; if (i % 60 == 59) yield return null; }
            // Nothing falls off steeper than a mountain can: each peak stands on its own flanks.
            float most = 2 * Side / Many * Small * 1.7f; for (int i = 1; i <= Many; i++) high[i] = MathF.Max(high[i], high[i - 1] - most); for (int i = Many - 1; i >= 0; i--) high[i] = MathF.Max(high[i], high[i + 1] - most);
            uint o = (uint)points.Count; for (int i = 0; i <= Many; i++)
            {
                float x = (-Side + 2 * Side * i / Many) * Small, slope = (high[Math.Min(Many, i + 1)] - high[Math.Max(0, i - 1)]) / (4 * Side * Small / Many); var n = Vector3.Normalize(new Vector3(-slope, .6f, .7f)); var c = new Vector4(1 - r / 2f, high[i] / 2400, Range.Smooth(Side * Small, Side * Small * .72f, MathF.Abs(x)), 1);
                points.Add(new(new(x, -500, -rows[r].Off - 700), n, c, new(x, 0))); points.Add(new(new(x, high[i], -rows[r].Off - 700), n, c, new(x, 1))); if (i < Many) { uint k = o + (uint)i * 2; order.AddRange([k, k + 2, k + 3, k, k + 3, k + 1]); }
            }
        }
        yield return new([.. points], [.. order]);
    }

    public override IEnumerable<float> Load(World world)
    {
        if (_shapes == null) { _shapes = [.. Enumerable.Range(0, Kinds).Select(Shape)]; yield return .1f; _towers = Raise(); yield return .2f; }
        if (_range == null) foreach (var part in Ridges()) { _range = part; yield return .6f; } yield return 1;
    }

    private static readonly ShaderMaterial Look = Stock.Core.Surface("flight_mirage").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Premultiplied, Cull = MaterialCull.None, Fog = false, DepthWrite = true, Order = -2 });
    public override void Every(Scene scene) { if (_range != null) scene.Batches.Add(new(new Mesh(_range.Vertices, _range.Indices) { Shading = Look }, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Transparent }); }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (_land < 0) return; foreach (float _ in Load(world)) { } float now = world.Tick + sight.Blend; float Since(int tick, float seconds) => tick < 0 ? 0 : Math.Clamp((now - tick) / 60 / seconds, 0, 1); float land = Since(_land, 6), city = Since(_city, 9), breaks = Since(_breaks, 13); land = land * land * (3 - 2 * land);
        // It comes closer as the plane flies, though much more slowly than land would.
        var eye = sight.Eye; float near = Math.Clamp((Tempest.End - eye.Z) / 5000, 0, 1); var foot = new Vector3(eye.X * .93f, eye.Y * .985f - 120, eye.Z - Far + 1500 * near);
        if (_city >= 0 && breaks < 1)
        {
            var hangs = Matrix4x4.CreateTranslation(foot + new Vector3(0, Hangs + 160 * near, -400)); var look = Look.With("quake", new Vector4(26 + 70 * breaks, breaks, foot.Y + Hangs, city)); for (int k = 0; k < Kinds; k++) scene.Batches.Add(new(new Mesh(_shapes![k].Vertices, _shapes[k].Indices) { Shading = look }, [.. _towers[k].Select(t => new Instance(t.Model * hangs, t.Color))]) { Passes = RenderPass.Transparent, Id = "mirage" });
        }
        scene.Batches.Add(new(new Mesh(_range!.Vertices, _range.Indices) { Shading = Look.With("quake", new Vector4(0, 0, foot.Y, land)) }, [new(Matrix4x4.CreateTranslation(foot), Vector4.One)]) { Passes = RenderPass.Transparent, Id = "mountains of the mirage" });
    }
}
