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
        var flesh = assets.Surface("foes_flesh").CreateMaterial(new PbrMaterial(Vector4.One, 0, .6f), Bodies.Solid).With("hide", skin);
        var cloth = assets.Surface("foes_cloth").CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f), Bodies.Solid).With("weave", weave); var loose = assets.Surface("foes_cloth").CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f), Bodies.Loose).With("weave", weave);
        _looks["foes_flesh"] = flesh;
        _looks["foes_bone"] = flesh.With("pale", new Vector4(.42f, .34f, .20f, .28f)).With("dead", new Vector4(.028f, .020f, .014f, .9f)).With("look", new Vector4(.35f, 0, .5f, 1));
        _looks["foes_fang"] = flesh.With("pale", new Vector4(.52f, .43f, .27f, .24f)).With("dead", new Vector4(.120f, .058f, .024f, .40f)).With("look", new Vector4(.3f, 0, .6f, 1));
        _looks["foes_eye"] = flesh.With("pale", new Vector4(.05f, .012f, .006f, .12f)).With("look", new Vector4(1.4f, 0, 0, 9));
        // Behind a visor there is no other light.
        _looks["foes_gaze"] = _looks["foes_eye"].With("look", new Vector4(3, 0, 0, 9));
        // Every cloth also comes as loose threads, for its torn edges and for wool that is still on the hide.
        void Cloth(string name, Vector3 thread, float tiles, float deep, float fuzz, float vary, float snow = 0, float worn = 0, float creased = .8f, float sort = 0, float dirt = .85f)
        {
            ShaderMaterial Dyed(ShaderMaterial made) => made.With("thread", new Vector4(thread, .94f)).With("span", new Vector4(tiles, deep, fuzz, vary)).With("dirt", new Vector4(.030f, .022f, .016f, dirt)); _looks[name] = Dyed(cloth).With("look", new Vector4(sort, snow, worn, creased)); _looks[name + "_hair"] = Dyed(loose).With("look", new Vector4(name == "foes_fleece" ? 3 : 2, snow, 0, 0));
        }
        Cloth("foes_linen", new(.320f, .280f, .215f), 30, .9f, .5f, .4f, 0, .20f, 1); Cloth("foes_wool", new(.330f, .290f, .226f), 17, .8f, .5f, .42f, .9f, .30f, 1); Cloth("foes_breeches", new(.170f, .138f, .106f), 16, .8f, .6f, .35f, 0, .24f, .9f); Cloth("foes_wraps", new(.210f, .182f, .140f), 18, .9f, .6f, .4f, 0, .20f, .5f);
        Cloth("foes_sack", new(.250f, .182f, .104f), 10, 1.1f, .3f, .6f, .8f, .22f, .7f); Cloth("foes_shawl", new(.150f, .018f, .013f), 14, .9f, .7f, .4f, 1, .24f, 1); Cloth("foes_coat", new(.150f, .172f, .205f), 16, .8f, .6f, .4f, .9f, .28f, 1);
        Cloth("foes_hemp", new(.190f, .138f, .092f), 15, .9f, .5f, .45f, .9f, .30f, 1); Cloth("foes_straw", new(.330f, .240f, .110f), 6, 1, .1f, .5f, 1, .20f, 0, 1); Cloth("foes_fleece", new(.400f, .350f, .270f), 40, .5f, 1.0f, .4f, .9f, 0, .6f);
        var iron = assets.Surface("foes_gear").CreateMaterial(new PbrMaterial(Vector4.One, 1, .5f), Bodies.Solid);
        _looks["foes_iron"] = iron; _looks["foes_bronze"] = iron.With("tone", new Vector4(.250f, .150f, .060f, .42f)).With("other", new Vector4(.045f, .062f, .048f, .7f));
        _looks["foes_wood"] = iron.With("tone", new Vector4(.130f, .082f, .045f, .62f)).With("other", new Vector4(.038f, .022f, .012f, .9f)).With("look", new Vector4(1, 0, 1, .7f));
        _looks["foes_mask"] = iron.With("tone", new Vector4(.190f, .125f, .068f, .60f)).With("other", new Vector4(.050f, .028f, .015f, .8f)).With("paint", new Vector4(.150f, .014f, .010f, .62f)).With("look", new Vector4(1, 1, 1, .6f));
        _looks["foes_leather"] = iron.With("tone", new Vector4(.088f, .046f, .027f, .54f)).With("other", new Vector4(.020f, .014f, .010f, .85f)).With("look", new Vector4(2, 0, 1, .8f));
        _looks["foes_ember"] = iron.With("tone", new Vector4(.012f, .010f, .009f, .95f)).With("look", new Vector4(3, 0, 1, 0));
        _looks["foes_spit"] = flesh.With("pale", new Vector4(.16f, .10f, .08f, .10f)).With("look", new Vector4(0, 0, 1, 0));
        _looks["foes_horn"] = flesh.With("pale", new Vector4(.120f, .092f, .062f, .42f)).With("dead", new Vector4(.022f, .016f, .012f, .9f)).With("look", new Vector4(.35f, 0, .3f, 1));
        _looks["foes_rope"] = cloth.With("thread", new Vector4(.17f, .115f, .058f, .95f)).With("span", new Vector4(3.4f, 1.6f, .3f, 0));
    }

    public ShaderMaterial this[string look] => _looks[look];

    /// <summary>A body for <see cref="SkinPose"/>. Every mesh of the file wears the surface it is named after.</summary>
    public SkinnedModel Body(string name, Frame frame)
    {
        if (_bodies.TryGetValue(name, out var made)) return made; var rig = _assets.Rig(name); var source = rig.CreatePose(SkinningMode.Gpu); var parts = new SkinPart[rig.Parts.Count];
        for (int k = 0; k < parts.Length; k++)
        {
            var part = rig.Parts[k]; bool woven = _looks.ContainsKey(part.Name + "_hair") || part.Name.EndsWith("_hair") || part.Name == "foes_rope";
            int[] joints = [.. part.Palette.Select(b => Array.FindIndex(frame.Joints, j => j.Name == rig.Bones[b].Name))];
            var weights = source.Meshes[k].Skin!.Weights; var used = new int[frame.Joints.Length]; var palette = new List<int>();
            // Keep only the bones that carry something, so that far away hands do not widen the bounds.
            int Use(int bone, float share = 1)
            {
                if (share == 0) return 0;
                if (used[bone] == 0) { palette.Add(bone); used[bone] = palette.Count; }
                return used[bone] - 1;
            }
            bool bandage = frame == Frame.Strigoi && part.Name == "foes_linen";
            bool smock = frame == Frame.Plain && woven && !part.Name.StartsWith("foes_breeches");
            var bound = new SkinWeights[weights.Length];
            for (int i = 0; i < weights.Length; i++)
            {
                var w = weights[i]; int bone = joints[w.A];
                // The kiln repeats the bone in all four slots for a rigid piece. Only the loose
                // ends use a single forearm. The winding itself shares the wrist with the hand.
                if (bandage && w.A == w.B && w.A == w.C && w.A == w.D)
                    bone = bone switch { Rig.ForeL => Frame.TailL, Rig.ForeR => Frame.TailR, _ => bone };
                // Lift the smock and streamers together with each knee. Blend across the middle and
                // anchor at the belt so a long stride doesn't pull the other side through the leg.
                if (smock && bone is Rig.Hips or Rig.Spine or Rig.ThighL or Rig.ThighR)
                {
                    var p = part.Mesh.Vertices[i].Position;
                    if (p.Y < 1.01f)
                    {
                        float left = Turn.Smooth(-.06f, .06f, p.X), lift = Turn.Smooth(1.01f, .91f, p.Y);
                        var blend = new Vector4(1 - lift, lift * left, lift * (1 - left), 0);
                        bound[i] = new(Use(Rig.Hips, blend.X), Use(Rig.ThighL, blend.Y), Use(Rig.ThighR, blend.Z), 0, blend);
                        continue;
                    }
                }
                bound[i] = new(Use(bone), Use(joints[w.B], w.Weights.Y), Use(joints[w.C], w.Weights.Z), Use(joints[w.D], w.Weights.W), w.Weights);
            }
            var mesh = new Mesh([.. part.Mesh.Vertices.Select(v =>
            {
                float seat = Round(v.Color.W * 255) * 4 + v.Color.Y; return v with { Color = woven ? new(v.UV, v.Position.Y, seat) : new(v.Position, seat), UV = new(v.Color.X, v.Color.Z) };
            })], part.Mesh.Indices) { Shading = _looks[part.Name] };
            parts[k] = new(part.Name, mesh, [.. palette], [.. palette.Select(b => Matrix4x4.CreateTranslation(-frame.Joints[b].At))], bound);
        }
        var body = _bodies[name] = new(parts, frame.Bind, []); _assets.ReleaseRig(name);
        // The coarse body stands in for it across a room, and casts its shadow.
        if (!name.EndsWith("_far")) { var far = Body(name + "_far", frame); Suit.Lesser[body] = (far, far); }
        return body;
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
