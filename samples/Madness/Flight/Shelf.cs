using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The snowfield above the city at the end of chapter 7. It is a shelf, 1,300 metres long and sixty metres higher than the ice before it. The wind runs along
/// it and falls over its edge, and it has cut the snow into hard ridges. One smooth way leads through them, from the edge to the star of stone.
/// </summary>
/// <param name="origin">The point of the range that is the origin of the chapter.</param>
internal sealed class Shelf(Vector3 origin) : Place
{
    /// <summary>How far the edge is from the place where the plane should stand.</summary>
    public const float Edge = 1290;
    private const float First = 90, Wide = 104;
    // Along the shelf to the east, away from the star, and across it to the mountains.
    private static readonly Vector3 Along = Vector3.Normalize(new(3010, 0, 440)), Aside = new(-Along.Z, 0, Along.X);
    private readonly Vector3 _star = Range.Landing - origin;

    /// <summary>A place on the shelf: metres from the star toward the edge, metres toward the mountains, and metres above the snow.</summary>
    public Vector3 At(float along, float aside, float over = 0) { var p = _star + Along * along + Aside * aside; return p with { Y = Bare(p.X, p.Z) + over }; }
    /// <summary>The middle of the smooth way.</summary>
    public static float Way(float along) => 58 * Aloft.Noise(along / 330, 4, 7) * Range.Smooth(40, 320, along) * Range.Smooth(Edge + 260, Edge - 120, along);
    private (float Along, float Aside) Where(float x, float z) { var to = new Vector3(x - _star.X, 0, z - _star.Z); return (Exact.Dot(to, Along), Exact.Dot(to, Aside)); }
    private float Bare(float x, float z) => Range.Height(x + origin.X, z + origin.Z) - origin.Y;

    // ---- The ridges

    private const float Row = 19, Lane = 6.5f; private static float Hash(int i, int j, int k) => Masonry.Hash(i, j, 7400 + k);
    /// <summary>How high the wind has piled the snow at a place, over the smooth field.</summary>
    private static float Ridge(float along, float aside)
    {
        if (along < First - 20 || along > Edge + 6 || MathF.Abs(aside) > Wide + 8) return 0; int a = (int)MathF.Floor(along / Row), b = (int)MathF.Floor(aside / Lane); float most = 0;
        for (int j = b - 1; j <= b + 1; j++) for (int i = a - 1; i <= a + 1; i++)
        {
            float s = (i + .2f + .6f * Hash(i, j, 0)) * Row, o = (j + .2f + .6f * Hash(i, j, 1)) * Lane, off = MathF.Abs(o - Way(s)), crowd = Range.Noise(s / 90 + 3, o / 34 + 9);
            // Lower toward the smooth way and toward the ends of the field.
            float high = (.35f + .75f * Hash(i, j, 2) * Hash(i, j, 3) + .35f * crowd) * Range.Smooth(12, 27, off) * Range.Smooth(First, First + 90, s) * Range.Smooth(Wide, Wide - 25, MathF.Abs(o)); if (high < .06f || Hash(i, j, 4) > .55f + .5f * crowd) continue;
            float size = 11 + 13 * Hash(i, j, 5), across = 2.1f + 1.7f * Hash(i, j, 6), t = (along - s) / size + .5f; if (t is <= 0 or >= 1) continue;
            // The wind comes from the star. Toward it each ridge has a steep nose that it undercuts, and behind that a long tail.
            float bend = (Hash(i, j, 7) - .5f) * 1.6f * t + .35f * Aloft.Noise(along / 3.1f, i, j), w = (aside - o - bend) / (across * (.45f + .55f * MathF.Sin(MathF.PI * MathF.Pow(t, .6f)))), flank = w > 0 ? w * .8f : -w * 2.1f; if (flank >= 1) continue;
            float body = t < .10f ? MathF.Sqrt(t / .10f) : MathF.Pow((1 - t) / .90f, 1.25f), rise = MathF.Pow(1 - flank, 1.35f), h = high * body * rise;
            // Beds of older snow stand out along its flanks, and finer grooves run with the wind.
            float bed = h * 7 + .5f * Aloft.Noise(along / 4, i, j); h += (MathF.Pow(bed - MathF.Floor(bed), 3) - .5f) * .055f * body * MathF.Min(1, rise * 4) + .05f * high * Aloft.Noise(along / 1.6f, aside / .3f, i + j * 3) * body * rise; most = MathF.Max(most, h);
        }
        return most;
    }
    /// <summary>The height of the snow, with its ridges, wherever a plane may touch it.</summary>
    public float Height(float x, float z) { var (along, aside) = Where(x, z); return Bare(x, z) + Ridge(along, aside); }

    // ---- The wind

    /// <summary>Close before the edge the wind falls, and takes a plane down with it that comes in too low.</summary>
    public Vector3 Push(Vector3 at, Vector3 wind)
    {
        var (along, aside) = Where(at.X, at.Z); if (along < Edge - 60 || along > Edge + 800 || MathF.Abs(aside) > 900) return wind; float over = at.Y - _star.Y, low = 1 - Range.Smooth(20, 62, over), near = Range.Smooth(Edge - 60, Edge + 130, along) * (1 - Range.Smooth(Edge + 330, Edge + 800, along));
        return wind + new Vector3(0, -8.5f * low * near, 0);
    }
    /// <summary>The snow that the wind carries over the edge shows where it falls.</summary>
    public void Show(List<Plumes.Banner> banners)
    {
        for (int i = 0; i < 12; i++) { float aside = (i - 5.5f) * 40 + 20 * (Hash(i, 1, 20) - .5f); banners.Add(new(At(Edge - 25, aside, 7), new(14, -3.9f, 2), 30 + 12 * Hash(i, 2, 20), 12 + 3 * Hash(i, 3, 20), 30)); }
        // And low over the field it runs toward the edge.
        for (int i = 0; i < 6; i++) banners.Add(new(At(260 + i * 175, (i % 2 * 2 - 1) * (50 + 30 * Hash(i, 4, 20)), .5f), new(8, .1f, 1.2f), 6, 9, 16, 0, null, .8f));
    }

    // ---- The picture

    private sealed record Piece(Mesh Near, Mesh Far, Mesh Dark, Vector3 Corner, Vector3 Low, Vector3 High) { public readonly Instance[] Shade = [new(Matrix4x4.CreateTranslation(Corner), Vector4.One)]; } private readonly List<Piece> _pieces = []; private const float Long = 60;
    public override void Lay(World world, Level level) { }
    public override IEnumerable<float> Load(World world)
    {
        if (_pieces.Count > 0) yield break; foreach (float _ in RangeLight.Steps()) yield return 0; var look = Mountains.Rock(origin); int many = (int)MathF.Ceiling((Edge + 10 - First + 20) / Long);
        for (int i = 0; i < many; i++) for (int half = 0; half < 2; half++)
        {
            float along = First - 20 + i * Long, aside = half == 0 ? -Wide - 8 : 0; var corner = At(along, aside); var near = Build(corner, along, aside, .75f, .4f); yield return (i + .4f) / many; var far = Build(corner, along, aside, 1.5f, .9f); if (near.Order.Length == 0 || far.Order.Length == 0) continue;
            var (low, high) = (near.Points[0].Position, near.Points[0].Position); foreach (var p in near.Points) (low, high) = (Vector3.Min(low, p.Position), Vector3.Max(high, p.Position));
            _pieces.Add(new(new Mesh(near.Points, near.Order) { Shading = look }.Drawn(), new Mesh(far.Points, far.Order) { Shading = look }.Drawn(), new Mesh(far.Points, far.Order) { Material = new PbrMaterial(Vector4.One, 0, 1) }.Drawn(), corner, low + corner, high + corner)); yield return (i + 1f) / many;
        }
    }
    // Only the ridges themselves, a little sunk into the snow of the mountains.
    private (Vertex[] Points, uint[] Order) Build(Vector3 corner, float along, float aside, float step, float side)
    {
        int n = (int)MathF.Ceiling(Long / step), m = (int)MathF.Ceiling((Wide + 8) / side); var high = new float[(n + 3) * (m + 3)]; float H(int i, int j) => high[(i + 1) * (m + 3) + j + 1]; for (int i = -1; i <= n + 1; i++) for (int j = -1; j <= m + 1; j++) high[(i + 1) * (m + 3) + j + 1] = Ridge(along + i * step, aside + j * side);
        var number = new int[(n + 1) * (m + 1)]; Array.Fill(number, -1); var points = new List<Vertex>(); var order = new List<uint>();
        uint P(int i, int j)
        {
            int k = i * (m + 1) + j; if (number[k] >= 0) return (uint)number[k]; var p = _star + Along * (along + i * step) + Aside * (aside + j * side); float h = H(i, j); p.Y = Bare(p.X, p.Z) + (h < .02f ? -.12f : h);
            var normal = Vector3.Normalize(Along * ((H(i - 1, j) - H(i + 1, j)) / (2 * step)) + Aside * ((H(i, j - 1) - H(i, j + 1)) / (2 * side)) + Vector3.UnitY); var local = p - corner;
            points.Add(new(local, normal, new(local.Y, normal.X, normal.Z, 1), Open(p, h))); return (uint)(number[k] = points.Count - 1);
        }
        for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) if (MathF.Max(MathF.Max(H(i, j), H(i + 1, j)), MathF.Max(H(i, j + 1), H(i + 1, j + 1))) > .02f) { uint a = P(i, j), b = P(i + 1, j), c = P(i + 1, j + 1), d = P(i, j + 1); order.AddRange([a, d, c, a, c, b]); }
        return ([.. points], [.. order]);
    }
    // As open to the sky as the land around it, and more on the crest.
    private Vector2 Open(Vector3 p, float h) { var light = RangeLight.At(p.X + origin.X, p.Z + origin.Z); return new(MathF.Min(1, light.X + .1f * h), light.Y); }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        var (along, aside) = Where(sight.Eye.X, sight.Eye.Z); if (along is < -2500 or > 6000 || MathF.Abs(aside) > 4000) return;
        foreach (var p in _pieces)
        {
            float far = Vector3.Distance(Vector3.Clamp(sight.Eye, p.Low, p.High), sight.Eye); var at = Matrix4x4.CreateTranslation(p.Corner); scene.Batches.Add(new(far < 110 ? p.Near : p.Far, [new(at, new(1, 0, 0, 0))]) { Passes = RenderPass.Color, Id = "shelf", Bounds = new(p.Low, p.High) });
            if (far < 700) scene.Batches.Add(new(p.Dark, p.Shade) { Passes = RenderPass.Shadow, Id = "shelf shadow", Bounds = new(p.Low, p.High) });
        }
        // The first shadows are finer here, so that a low sun draws every ridge.
        if (scene.SunShadows is { } sun) scene.SunShadows = sun with { SplitBlend = .8f + .01f * MathF.Round(16 * Range.Smooth(3200, 1500, MathF.Abs(along))) };
    }
}
