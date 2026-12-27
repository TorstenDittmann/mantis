using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The newest carvings, on the left wall of the tunnel of chapter 12. Birds, badly. A plane, seen from below by somebody who does not know what it is. And two
/// with two legs each who go down a tunnel with a light, on a panel that is only half done. Its dust is still white. Art/carvings/fresh.cs draws them.
/// </summary>
/// <param name="made">How many of them are there yet. In chapter 11, some days before, only the birds, and two smooth places that wait.</param>
internal sealed class Fresh(int made = 3) : Place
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
        if (side > 0 || z > Middles[0] + 3.2f || z < Middles[2] - 3.2f) return offset; float inside = -9; foreach (float middle in Middles) inside = MathF.Max(inside, MathF.Min(Wide / 2 + .10f - MathF.Abs(z - middle), High / 2 + .10f - MathF.Abs(up - Low - High / 2))); if (inside < -1.7f) return offset;
        // The rock comes a little forward around each of them, slowly enough to throw no shadow.
        float bed = Ease((inside + .22f) / .22f), brow = Ease((inside + 1.7f) / 1.4f) * (1 - bed); return offset + (Behind + Under - offset) * bed + (Behind - .05f - offset) * brow;
    }
    private static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

    private readonly List<Batch> _drawn = [];
    public override void Lay(World world, Level level) { }
    private static ShaderMaterial Look(int panel, float fresh, bool dust)
    {
        // The dust is laid over the floor that is there, like every other mark on it.
        var maps = Stock.Of("newest").Scene("carving_fresh").Primitives[0].Mesh.Maps!; var (color, data, tile) = Matter.Pictures("slate");
        return Stock.Of("newest").Surface("carving_fresh").CreateMaterial(new PbrMaterial(Vector4.One, 0, .6f), dust ? new MaterialState { Blend = MaterialBlend.Mix, DepthWrite = false } : new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.Back }).With("cutface", maps.Normal! with { Anisotropy = 8 }).With("cutdeep", maps.MetallicRoughness! with { Anisotropy = 8 }).With("stone", color).With("stonedata", data).With("panel", new Vector4(panel, fresh, dust ? 1 : 0, 2.2f));
    }
    public override IEnumerable<float> Load(World world)
    {
        // The plane came over this morning. The birds have always been here.
        float[] fresh = [.30f, .55f, 1]; for (int k = 0; k < 3; k++) { int own = k; float aside = k < made ? 0 : 9; _drawn.Add(Sheet($"fresh-{k}", Look(k, fresh[k], false), 26, 2, aside - .42f, aside + Wide + .42f, -.34f, High + .34f, (x, y) => At(own, x - aside, y))); yield return .2f + .2f * k; }
        if (made < 3) yield break;
        // The dust lies under what is being cut now, and has not been trodden on.
        const float Out = 1.15f; float Heap(float x, float away) { float ends = Ease((x + .15f) / 1.1f) * Ease((Wide + .35f - x) / .7f), cut = .45f + .55f * Ease((x - .75f) / .6f); return ends * cut * Math.Clamp(MathF.Exp(-away * 2.6f) * 1.1f * (.80f + .7f * SeededNoise.Fractal(new Vector2(x * 1.9f, away * 2.2f), 2, 77)) + .24f * Ease(1.2f - away / Out), 0, 1) * Ease((Out - away) / .5f); }
        _drawn.Add(Sheet("fresh-dust", Look(2, 1, true), 72, 30, -.15f, Wide + .35f, 0, Out, (x, near) =>
        {
            float away = Out - near, thick = Heap(x, away), foot = MathF.Exp(-away * 4.5f); return At(2, x, -Low + .010f + .07f * thick * thick + .13f * foot * thick + .04f * foot) + new Vector3(away, 0, 0);
        }, (x, near) => Heap(x, Out - near))); yield return 1;
    }
    // A sheet over two numbers, with normals from its neighbours.
    private static Batch Sheet(string id, ShaderMaterial look, int across, int along, float x0, float x1, float y0, float y1, Func<float, float, Vector3> at, Func<float, float, float>? thick = null)
    {
        var points = new List<Vertex>(); var order = new List<uint>(); const float E = .01f; for (int j = 0; j <= along; j++) for (int i = 0; i <= across; i++)
        {
            float x = float.Lerp(x0, x1, i / (float)across), y = float.Lerp(y0, y1, j / (float)along); var n = Vector3.Normalize(Vector3.Cross(at(x + E, y) - at(x - E, y), at(x, y + E) - at(x, y - E))); points.Add(new(at(x, y), n, new(thick?.Invoke(x, y) ?? 1, 1, 1, 1), new(x, y)));
            if (i < across && j < along) { uint a = (uint)(j * (across + 1) + i), b = a + (uint)across + 1; order.AddRange([a, a + 1, b + 1, a, b + 1, b]); }
        }
        return new(new Mesh([.. points], [.. order]) { Shading = look }.Drawn(), [new(Matrix4x4.Identity, Vector4.One)]) { Id = id, StaticTransforms = true, Passes = thick == null ? RenderPass.Color : RenderPass.Transparent };
    }
    // A little of it still comes down, and more when somebody rubs at the stone.
    private static readonly ParticleEffect Trickle = new() { Capacity = 60, Rate = 16, Lifetime = new(.5f, 1.1f), Shape = ParticleShape.Box, ShapeSize = new(.02f, .02f, .55f), Direction = -Vector3.UnitY, Spread = .10f, Speed = new(.02f, .25f), Gravity = new(0, -2.6f, 0), Size = new(.004f, .011f), Opacity = new(.9f, .9f, .6f, 0), StartColor = new(.20f, .21f, .21f), EndColor = new(.20f, .21f, .21f), Look = ParticleLook.Lit };
    private static readonly ParticleEffect Puff = new() { Capacity = 60, Bursts = [new(0, 46)], Lifetime = new(.7f, 2.4f), Shape = ParticleShape.Sphere, ShapeSize = new(.10f), Direction = -Vector3.UnitY, Spread = 1.4f, Speed = new(.05f, .45f), Gravity = new(0, -.35f, 0), Drag = 1.8f, Size = new(.05f, .16f), SizeCurve = new(.5f, 1, 1.5f, 2), Opacity = new(.20f, .15f, .07f, 0), StartColor = new(.12f, .125f, .125f), EndColor = new(.10f, .105f, .105f), Look = ParticleLook.Puff, SoftDistance = .1f };
    private ParticleEmitter? _falls, _puff; private int _rubbed;
    public override void Every(Scene scene) { foreach (var batch in _drawn) scene.Batches.Add(new(batch.Mesh, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = batch.Passes }); }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (sight.Eye.Z > Middles[0] + 30 || sight.Eye.Z < Middles[2] - 45) return; foreach (var batch in _drawn) scene.Batches.Add(batch);
        if (made < 3 || MathF.Abs(sight.Eye.Z - Middles[2]) > 12) { _falls = null; return; }
        if (_falls == null) { _falls = new(Trickle, 12, At(2, 1.75f, .30f) + new Vector3(.05f, 0, 0), sight.Seconds); } _falls.Advance(sight.Seconds); _falls.Draw(scene);
        if (world.Chapter is BlindBirds { Watched.Rubbed: > 0 and var when } && when != _rubbed) { _rubbed = when; _puff = new(Puff, (uint)when, Watched.Last + new Vector3(.10f, 0, 0), sight.Seconds); }
        if (_puff != null) { _puff.Advance(sight.Seconds); _puff.Draw(scene); }
    }
}
