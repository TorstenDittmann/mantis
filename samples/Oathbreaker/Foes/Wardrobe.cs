using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>The bodies of the vampires as they come from the kiln, dressed in their surfaces.</summary>
internal sealed class Wardrobe
{
    private static Wardrobe? _shared;
    public static Wardrobe Shared => _shared ??= new(Assets.Load(typeof(ProjectGame).Assembly));
    private readonly Assets _assets;
    private readonly Dictionary<string, ShaderMaterial> _looks = [];
    private readonly Dictionary<string, SkinnedModel> _bodies = [];

    private Wardrobe(Assets assets)
    {
        _assets = assets; var skin = new TextureMap(Tiles.Skin(512, 3), Anisotropy: 8); var weave = new TextureMap(Tiles.Weave(512, 5), Anisotropy: 8);
        var flesh = assets.Surface("foes_flesh").CreateMaterial(new PbrMaterial(Vector4.One, 0, .6f)).With("hide", skin);
        var cloth = assets.Surface("foes_cloth").CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f)).With("weave", weave);
        _looks["foes_flesh"] = flesh;
        _looks["foes_bone"] = flesh.With("pale", new Vector4(.30f, .24f, .15f, .34f)).With("dead", new Vector4(.028f, .020f, .014f, .9f)).With("look", new Vector4(.35f, 0, .5f, 1));
        _looks["foes_eye"] = flesh.With("pale", new Vector4(.05f, .012f, .006f, .12f)).With("look", new Vector4(0, 0, 0, 9));
        _looks["foes_linen"] = cloth;
        _looks["foes_rope"] = cloth.With("thread", new Vector4(.17f, .115f, .058f, .95f)).With("span", new Vector4(3.4f, 1.6f, .3f, 0));
    }

    public ShaderMaterial this[string look] => _looks[look];

    /// <summary>A body for <see cref="SkinPose"/>. Every mesh of the file wears the surface it is named after.</summary>
    public SkinnedModel Body(string name, Frame frame)
    {
        if (_bodies.TryGetValue(name, out var made)) return made; var rig = _assets.Rig(name); var source = rig.CreatePose(SkinningMode.Gpu); var parts = new SkinPart[rig.Parts.Count];
        for (int k = 0; k < parts.Length; k++)
        {
            var part = rig.Parts[k]; bool woven = part.Name is "foes_linen" or "foes_rope" or "foes_wool" or "foes_velvet";
            int[] joints = [.. part.Palette.Select(b => Array.FindIndex(frame.Joints, j => j.Name == rig.Bones[b].Name))];
            var weights = source.Meshes[k].Skin!.Weights; var used = new int[joints.Length]; var palette = new List<int>();
            // Keep only the bones that carry something, so that far away hands do not widen the bounds.
            foreach (var w in weights) { Use(w.A, 1); Use(w.B, w.Weights.Y); Use(w.C, w.Weights.Z); Use(w.D, w.Weights.W); } void Use(int j, float share) { if (share > 0 && used[j] == 0) { palette.Add(joints[j]); used[j] = palette.Count; } }
            int At(int j) => Math.Max(0, used[j] - 1);
            var mesh = new Mesh([.. part.Mesh.Vertices.Select(v =>
            {
                float seat = Round(v.Color.W * 255) * 4 + v.Color.Y; return v with { Color = woven ? new(v.UV, v.Position.Y, seat) : new(v.Position, seat), UV = new(v.Color.X, v.Color.Z) };
            })], part.Mesh.Indices) { Shading = _looks[part.Name] };
            parts[k] = new(part.Name, mesh, [.. palette], [.. palette.Select(b => Matrix4x4.CreateTranslation(-frame.Joints[b].At))], [.. weights.Select(w => new SkinWeights(At(w.A), At(w.B), At(w.C), At(w.D), w.Weights))]);
        }
        return _bodies[name] = new(parts, frame.Bind, []);
    }
}

/// <summary>Repeating patches for the surfaces of the vampires, made when the game starts.</summary>
internal static class Tiles
{
    /// <summary>Dead skin: slopes of pores and creases in RG, veins in B and blotches in A.</summary>
    public static Atlas Skin(int size, int seed)
    {
        var random = new Random(seed); var height = new float[size * size]; int M(int i) => i & size - 1;
        // Cells of two sizes with dry creases between them.
        foreach (var (count, deep) in ((int, float)[])[(900, .55f), (5200, .45f)])
        {
            int grid = (int)Sqrt(count); var points = new Vector2[grid * grid]; for (int i = 0; i < points.Length; i++) points[i] = new((i % grid + random.NextSingle()) / grid * size, (i / grid + random.NextSingle()) / grid * size);
            Parallel.For(0, size, y =>
            {
                for (int x = 0; x < size; x++)
                {
                    int cx = x * grid / size, cy = y * grid / size; float a = 1e9f, b = 1e9f;
                    for (int v = -2; v <= 2; v++) for (int u = -2; u <= 2; u++)
                    {
                        int gx = cx + u, gy = cy + v; var p = points[(gy + grid) % grid * grid + (gx + grid) % grid] + new Vector2(Floor(gx / (float)grid) * size, Floor(gy / (float)grid) * size); float d = Vector2.Distance(p, new(x + .5f, y + .5f)); if (d < a) (a, b) = (d, a); else if (d < b) b = d;
                    }
                    float gap = (b - a) * grid / size; height[y * size + x] += deep * Math.Clamp(gap * 3.2f, 0, 1);
                }
            });
        }
        var bend = Grain.Fractal(size, 5, 4, random); var path = Grain.Fractal(size, 4, 3, random); var fine = Grain.Fractal(size, 9, 3, random); var blot = Grain.Fractal(size, 6, 5, random); var pixels = new byte[size * size * 4];
        for (int i = 0; i < height.Length; i++) height[i] += .5f * bend[i];
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
        {
            int o = y * size + x; int wx = M(x + (int)((bend[o] - .5f) * size * .12f)), wy = M(y + (int)((blot[o] - .5f) * size * .12f)); float vein = Max(Line(path[wy * size + wx] - .5f, .012f), .65f * Line(fine[wy * size + wx] - .5f, .017f));
            float sx = (height[y * size + M(x + 1)] - height[y * size + M(x - 1)]) * 1.1f, sy = (height[M(y + 1) * size + x] - height[M(y - 1) * size + x]) * 1.1f;
            pixels[o * 4] = Pack(.5f + .5f * sx); pixels[o * 4 + 1] = Pack(.5f + .5f * sy); pixels[o * 4 + 2] = Pack(vein); pixels[o * 4 + 3] = Pack(blot[o]);
        }
        return new(size, size, pixels); static float Line(float d, float w) => Exp(-d * d / (w * w));
    }

    /// <summary>Plain weave with uneven yarn: slopes in RG, how high the thread lies in B and grime in A. 32 threads each way.</summary>
    public static Atlas Weave(int size, int seed)
    {
        const int Threads = 32; var random = new Random(seed); var grime = Grain.Fractal(size, 5, 5, random); var slub = Grain.Fractal(size, 11, 3, random); float[] warp = Yarn(), weft = Yarn(); float[] Yarn() => [.. Enumerable.Range(0, Threads).Select(_ => .74f + .34f * random.NextSingle())];
        var height = new float[size * size]; var pixels = new byte[size * size * 4]; int M(int i) => i & size - 1;
        Parallel.For(0, size, y =>
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x + .5f) / size * Threads, v = (y + .5f) / size * Threads; int i = (int)u, j = (int)v; float fu = u - i - .5f, fv = v - j - .5f, w = slub[y * size + x]; bool over = (i + j) % 2 == 0;
                float a = Thread(fu, fv, warp[i] * (.8f + .4f * w), over), b = Thread(fv, fu, weft[j] * (.8f + .4f * w), !over); height[y * size + x] = Max(a, b);
            }
        });
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
        {
            int o = y * size + x; float sx = (height[y * size + M(x + 1)] - height[y * size + M(x - 1)]) * 1.5f, sy = (height[M(y + 1) * size + x] - height[M(y - 1) * size + x]) * 1.5f;
            pixels[o * 4] = Pack(.5f + .5f * sx); pixels[o * 4 + 1] = Pack(.5f + .5f * sy); pixels[o * 4 + 2] = Pack(height[o]); pixels[o * 4 + 3] = Pack(grime[o]);
        }
        return new(size, size, pixels);
        static float Thread(float across, float along, float width, bool over) { float d = Abs(across) / (width * .52f); if (d >= 1) return 0; return Sqrt(1 - d * d) * .55f + (over ? .45f : .10f) * Cos(along * PI) * (over ? 1 : -1) + (over ? 0 : .10f); }
    }
    private static byte Pack(float x) => (byte)Math.Clamp((int)Round(x * 255), 0, 255);
}
