using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The newest carvings, on the left wall of the tunnel of chapter 12. Birds, badly. A plane, seen from below by somebody who does not know what it is. And two
/// with two legs each who go down a tunnel with a light, on a panel that is only half done. Its dust is still white. Art/carvings/fresh.cs draws them.
/// </summary>
internal sealed class Fresh : Place
{
    public const float Wide = 2.4f, High = 1.5f, Low = .46f;
    /// <summary>How far the smooth wall lies behind the straight side of the tunnel, and how much further the rock under it.</summary>
    private const float Behind = .24f, Under = .045f;
    /// <summary>Where the middle of each panel is along the tunnel.</summary>
    public static readonly float[] Middles = [-104.6f, -111.2f, -115.6f];
    /// <summary>A point of a panel, from its lower left corner to the right and up.</summary>
    public static Vector3 At(int panel, float right, float up) { float z = Middles[panel] + Wide / 2 - right; return Cavern.Way(z) + new Vector3(-Cavern.Half - Behind, Low + up, 0); }

    /// <summary>How the rock gives way to the panels: what <paramref name="offset"/>, its distance behind the straight wall, becomes at a point of the left wall.</summary>
    public static float Bed(float offset, float side, float up, float z)
    {
        if (side > 0 || z > Middles[0] + 3 || z < Middles[2] - 3) return offset; float inside = -9; foreach (float middle in Middles) inside = MathF.Max(inside, MathF.Min(Wide / 2 + .10f - MathF.Abs(z - middle), High / 2 + .10f - MathF.Abs(up - Low - High / 2))); if (inside < -.8f) return offset;
        // A low brow of rock stands around each of them.
        float bed = Ease((inside + .22f) / .22f), brow = Ease((inside + .8f) / .5f) * (1 - bed); return offset + (Behind + Under - offset) * bed + (Behind - .09f - offset) * brow;
    }
    private static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

    private readonly List<Batch> _drawn = [];
    public override void Lay(World world, Level level) { }
    private static ShaderMaterial Look(int panel, float fresh, bool dust)
    {
        var maps = Stock.Of("newest").Scene("carving_fresh").Primitives[0].Mesh.Maps!; var (color, data, tile) = Matter.Pictures("slate");
        return Stock.Of("newest").Surface("carving_fresh").CreateMaterial(new PbrMaterial(Vector4.One, 0, .6f), new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.Back }).With("cutface", maps.Normal! with { Anisotropy = 8 }).With("cutdeep", maps.MetallicRoughness! with { Anisotropy = 8 }).With("stone", color).With("stonedata", data).With("panel", new Vector4(panel, fresh, dust ? 1 : 0, 2.2f));
    }
    public override IEnumerable<float> Load(World world)
    {
        // The plane came over four days ago. The birds have always been here.
        float[] fresh = [.30f, .55f, 1]; for (int k = 0; k < 3; k++) { int own = k; _drawn.Add(Sheet($"fresh-{k}", Look(k, fresh[k], false), 26, 2, -.42f, Wide + .42f, -.34f, High + .34f, (x, y) => At(own, x, y))); yield return .2f + .2f * k; }
        // The dust lies under what is being cut now, and has not been trodden on.
        _drawn.Add(Sheet("fresh-dust", Look(2, 1, true), 60, 18, .2f, Wide + .1f, 0, .62f, (x, near) =>
        {
            float away = .62f - near;
            float ends = Ease((x - .2f) / .8f) * Ease((Wide + .1f - x) / .5f), heap = Ease(1 - away / .60f) * (.55f + .9f * SeededNoise.Fractal(new Vector2(x * 2.6f, away * 3), 3, 77)); float foot = MathF.Exp(-away * 4.5f), high = (.09f * heap + .20f * foot + .024f * SeededNoise.Fractal(new Vector2(x * 11, away * 11), 2, 78)) * ends - .045f + .06f * foot;
            return At(2, x, -Low + high) + new Vector3(away, 0, 0);
        })); yield return 1;
    }
    // A sheet over two numbers, with normals from its neighbours.
    private static Batch Sheet(string id, ShaderMaterial look, int across, int along, float x0, float x1, float y0, float y1, Func<float, float, Vector3> at)
    {
        var points = new List<Vertex>(); var order = new List<uint>(); const float E = .01f; for (int j = 0; j <= along; j++) for (int i = 0; i <= across; i++)
        {
            float x = float.Lerp(x0, x1, i / (float)across), y = float.Lerp(y0, y1, j / (float)along); var n = Vector3.Normalize(Vector3.Cross(at(x + E, y) - at(x - E, y), at(x, y + E) - at(x, y - E))); points.Add(new(at(x, y), n, Vector4.One, new(x, y)));
            if (i < across && j < along) { uint a = (uint)(j * (across + 1) + i), b = a + (uint)across + 1; order.AddRange([a, a + 1, b + 1, a, b + 1, b]); }
        }
        return new(new([.. points], [.. order]) { Shading = look }, [new(Matrix4x4.Identity, Vector4.One)]) { Id = id, StaticTransforms = true };
    }
    public override void Draw(Scene scene, World world, in Sight sight) { if (sight.Eye.Z < Middles[0] + 30 && sight.Eye.Z > Middles[2] - 45) foreach (var batch in _drawn) scene.Batches.Add(batch); }
}
