using System.Collections.Concurrent;
using System.Numerics;
using System.Text;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>
/// Files that no manifest names, because `mantis prepare` owns the manifest. They are loaded when they are first drawn, so
/// a headless run never decodes a picture.
/// </summary>
internal static class Files
{
    private static readonly ConcurrentDictionary<string, ModelScene> Loaded = new();
    public static ModelScene Scene(string name) => Loaded.GetOrAdd(name, static name => Read("scenes", name, name + ".glb").Scene(name));
    public static SkinnedModel Rig(string name) => Read("rigs", name, name + ".glb").Rig(name);
    public static SoundClip Sound(string name) => Read("sounds", name, "Sounds/" + name + ".ogg").Sound(name);
    private static Stream Open(string path) => Assets.Open(typeof(ProjectGame).Assembly, path)!;
    private static Assets Read(string kind, string name, string path)
    {
        using var manifest = new MemoryStream(Encoding.UTF8.GetBytes("{\"" + kind + "\":{\"" + name + "\":\"" + path + "\"}}"));
        return Assets.Load(manifest, Open);
    }
    public static TextureMap Jpeg(string name, int anisotropy = 8)
    {
        using var file = Open(name + ".jpg");
        return new(Assets.ReadJpeg(file), Anisotropy: anisotropy);
    }
    public static TextureMap Png(string name)
    {
        using var file = Open(name + ".png");
        return new(Assets.ReadPng(file), Anisotropy: 4);
    }
}

/// <summary>
/// One body of the crowd. Its clips are sampled once into a picture of joint matrices, so thousands of people in any pose are
/// a few instanced draws, and the graphics card does the skinning in the surface's vertex function.
/// </summary>
internal sealed class Figure
{
    /// <summary>A clip's rows in the picture, how long it takes and whether its phase follows the distance walked.</summary>
    public readonly record struct Clip(int First, int Rows, float Seconds)
    {
        public int Row(float turns) => First + (int)((turns - MathF.Floor(turns)) * Rows) % Rows;
    }

    public Mesh[] Levels { get; }
    public IReadOnlyDictionary<string, Clip> Clips { get; }
    /// <summary>Metres walked in one cycle.</summary>
    public float Stride { get; }
    private readonly Matrix4x4[] _heads;
    private readonly List<Matrix4x4[]> _joints;

    /// <param name="place">Where the body's joints stand in the shared picture.</param>
    public Figure(string name, float pace, int place, SurfaceShader surface, int rate = 48)
    {
        var rig = Files.Rig(name);
        var part = rig.Parts[0];
        var pose = rig.CreatePose(SkinningMode.Gpu);
        int bones = part.Palette.Count, head = rig.FindBone("head");
        if (bones > 64) throw new InvalidDataException($"{name} has {bones} joints.");
        // At rest a joint's matrix does nothing, which gives the inverse bind matrices.
        pose.Bind();
        var inverse = new Matrix4x4[bones];
        for (int i = 0; i < bones; i++) Invert(pose.BoneWorld(part.Palette[i]), out inverse[i]);
        var clips = new Dictionary<string, Clip>();
        var rows = new List<Matrix4x4[]>();
        var heads = new List<Matrix4x4>();
        foreach (var clip in rig.Clips)
        {
            int count = clip.Name == "ride" ? 1 : Math.Max(2, (int)(clip.Duration * (clip.Name.StartsWith("walk") || clip.Name == "run" ? rate : 20)));
            clips[clip.Name] = new(rows.Count, count, clip.Duration);
            for (int k = 0; k < count; k++)
            {
                pose.Sample(clip.Name, clip.Duration * k / count);
                rows.Add([.. Enumerable.Range(0, bones).Select(i => inverse[i] * pose.BoneWorld(part.Palette[i]))]);
                heads.Add(pose.BoneWorld(head));
            }
        }
        Clips = clips;
        _heads = [.. heads];
        Stride = pace * clips["walk"].Seconds;
        _joints = rows;
        // The gaps between strands of hair are in the detail picture, because a JPEG has no alpha. So are normal and roughness.
        TextureMap color = Files.Jpeg(name, 4), relief = Files.Png(name + "-detail");
        byte[] paint = color.Image.Pixels, detail = relief.Image.Pixels, normal = new byte[detail.Length], rough = new byte[detail.Length];
        int width = color.Image.Width, small = relief.Image.Width, step = width / small;
        // Between a strand and a gap the picture would mix with the sky, so strands are a texel wider and hard at the edge.
        int tall = relief.Image.Height;
        bool Strand(int x, int y) => detail[(Math.Clamp(y, 0, tall - 1) * small + Math.Clamp(x, 0, small - 1)) * 4 + 3] > 100;
        var solid = new byte[small * tall];
        for (int i = 0; i < solid.Length; i++)
        {
            int x = i % small, y = i / small;
            solid[i] = Strand(x, y) || Strand(x - 1, y) || Strand(x + 1, y) || Strand(x, y - 1) || Strand(x, y + 1) ? (byte)255 : (byte)0;
        }
        for (int i = 0; i < width * color.Image.Height; i++) paint[i * 4 + 3] = solid[i / width / step * small + i % width / step];
        for (int i = 0; i < detail.Length; i += 4)
        {
            float x = detail[i] / 127.5f - 1, y = detail[i + 1] / 127.5f - 1;
            (normal[i], normal[i + 1], normal[i + 2], normal[i + 3]) = (detail[i], detail[i + 1], (byte)(127.5f + 127.5f * MathF.Sqrt(MathF.Max(0, 1 - x * x - y * y))), 255);
            (rough[i + 1], rough[i + 3]) = (detail[i + 2], 255);
        }
        var maps = new SurfaceMaps(color, new(new Atlas(small, small, normal), Anisotropy: 4), new(new Atlas(small, small, rough)), Alpha: AlphaMode.Mask, Cutoff: .8f, DoubleSided: true);
        var material = surface.CreateMaterial(new PbrMaterial(Vector4.One, 0, 1) { Scatter = new(.45f, .17f, .09f), ScatterDepth = .006f });
        Levels = [.. rig.Parts.OrderBy(p => p.Name).Select(p => new Mesh(Pack(p, place), p.Mesh.Indices) { Shading = material, Maps = maps, Uv1 = new Vector2[p.Mesh.Vertices.Length] })];
    }

    /// <summary>One picture with the joints of all bodies side by side.</summary>
    public static TextureMap Joints(IReadOnlyList<Figure> figures)
    {
        int width = figures.Count * 64 * 6, height = figures.Max(f => f._joints.Count);
        var picture = new byte[width * height * 4];
        for (int f = 0; f < figures.Count; f++)
            for (int r = 0; r < figures[f]._joints.Count; r++)
            {
                int at = (r * width + f * 64 * 6) * 4;
                foreach (var m in figures[f]._joints[r])
                    for (int axis = 0; axis < 3; axis++, at += 8)
                        for (int c = 0; c < 4; c++)
                        {
                            int v = (int)MathF.Round(Math.Clamp((m[c, axis] + 2) / 4, 0, 1) * 65535);
                            picture[at + c] = (byte)(v >> 8);
                            picture[at + 4 + c] = (byte)v;
                        }
            }
        return new(new Atlas(width, height, picture), MinFilter: 9728, MagFilter: 9728, WrapS: 33071, WrapT: 33071);
    }

    public Matrix4x4 Head(int row) => _heads[row];

    // The vertex color carries three joints, their weights and the body's place in the picture.
    private static Vertex[] Pack(SkinPart part, int place)
    {
        var vertices = new Vertex[part.Mesh.Vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
        {
            var w = part.Influences[i];
            Span<(int Joint, float Weight)> by = [(w.A, w.Weights.X), (w.B, w.Weights.Y), (w.C, w.Weights.Z), (w.D, w.Weights.W)];
            by.Sort(static (a, b) => b.Weight.CompareTo(a.Weight));
            float sum = by[0].Weight + by[1].Weight + by[2].Weight;
            vertices[i] = part.Mesh.Vertices[i] with { Color = new(by[0].Joint + 64 * by[1].Joint + 4096 * by[2].Joint, by[0].Weight / sum, by[1].Weight / sum, place) };
        }
        return vertices;
    }
}

/// <summary>A model placed many times. Its opaque parts get the town's dirt and lamps.</summary>
internal sealed class Prop
{
    private readonly (Mesh Mesh, RenderPass Passes, Matrix4x4 Local)[] _parts;
    public Vector3 Min { get; }
    public Vector3 Max { get; }

    /// <param name="keep">Which nodes to draw, all by default.</param>
    public Prop(string file, SurfaceShader? surface, Vector4? grime = null, Func<string, bool>? keep = null, bool mirror = false)
    {
        var scene = Files.Scene(file);
        var parts = new List<(Mesh, RenderPass, Matrix4x4)>();
        var made = new Dictionary<Mesh, Mesh>(ReferenceEqualityComparer.Instance);
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        foreach (var p in scene.Primitives)
        {
            if (keep != null && !keep(scene.Nodes[p.NodeIndex].Name)) continue;
            var world = scene.Nodes[p.NodeIndex].World;
            var mesh = p.Mesh;
            bool clear = mesh.Maps?.Translucent == true || (mesh.Material?.BaseColor.W ?? 1) < 1;
            if (!made.TryGetValue(mesh, out var own))
            {
                own = mesh;
                if (surface != null && !clear)
                {
                    var material = surface.CreateMaterial(mesh.Material ?? new PbrMaterial(Vector4.One, 0, .8f));
                    if (grime is { } g) material = material.With("grime", g);
                    own = new Mesh(mesh.Vertices, mesh.Indices) { Shading = material, Maps = mesh.Maps, Uv1 = mesh.Uv1 };
                }
                if (mirror) own = Mirror(own);
                made[mesh] = own;
            }
            if (mirror) world = CreateScale(-1, 1, 1) * world * CreateScale(-1, 1, 1);
            foreach (var v in own.Vertices)
            {
                var at = Vector3.Transform(v.Position, world);
                (min, max) = (Vector3.Min(min, at), Vector3.Max(max, at));
            }
            parts.Add((own, clear ? RenderPass.Transparent : RenderPass.Both, world));
        }
        _parts = [.. parts];
        (Min, Max) = (min, max);
    }

    private static Mesh Mirror(Mesh mesh)
    {
        var flip = new Vector3(-1, 1, 1);
        var indices = (uint[])mesh.Indices.Clone();
        for (int i = 0; i < indices.Length; i += 3) (indices[i + 1], indices[i + 2]) = (indices[i + 2], indices[i + 1]);
        return new(Array.ConvertAll(mesh.Vertices, v => v with { Position = v.Position * flip, Normal = v.Normal * flip }), indices)
        {
            Shading = mesh.Shading, Material = mesh.Shading == null ? mesh.Material : null, Maps = mesh.Maps, Uv1 = mesh.Uv1
        };
    }

    public BatchBounds Box(in Matrix4x4 place)
    {
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        for (int i = 0; i < 8; i++)
        {
            var at = Vector3.Transform(new((i & 1) == 0 ? Min.X : Max.X, (i & 2) == 0 ? Min.Y : Max.Y, (i & 4) == 0 ? Min.Z : Max.Z), place);
            (min, max) = (Vector3.Min(min, at), Vector3.Max(max, at));
        }
        return new(min, max);
    }

    public IEnumerable<Batch> At(IReadOnlyList<Instance> places) =>
        _parts.Select(p => new Batch(p.Mesh, [.. places.Select(i => new Instance(p.Local * i.Model, i.Color))]) { Passes = p.Passes });
}

/// <summary>A vehicle of the traffic at two levels of detail: a body, and one wheel that stands for all.</summary>
internal sealed class Vehicle
{
    public Mesh[] Body { get; }
    public Mesh[] Wheel { get; }
    /// <summary>Where the wheels go. Those on the right are turned around.</summary>
    public Matrix4x4[] Wheels { get; }

    public Vehicle(string name, SurfaceShader surface)
    {
        var scene = Files.Scene(name);
        var material = surface.CreateMaterial(new PbrMaterial(Vector4.One, 0, .5f));
        Mesh Take(string node)
        {
            var mesh = scene.Primitives.Single(p => scene.Nodes[p.NodeIndex].Name == node).Mesh;
            // The shader needs to know where on the vehicle it is, for the lamps and the dirt.
            return new(Array.ConvertAll(mesh.Vertices, v => v with { Color = new(v.Position, 1) }), mesh.Indices) { Shading = material, Uv1 = Array.ConvertAll(mesh.Vertices, v => new Vector2(v.Color.W, 0)) };
        }
        Body = [Take("body0"), Take("body1")];
        Wheel = [Take("wheel0"), Take("wheel1")];
        Wheels = [.. scene.Nodes.Where(n => n.Name.StartsWith("wheel") && n.Name != "wheel1").Select(n =>
            (n.World.Translation.X < -.1f ? CreateRotationY(MathF.PI) : Identity) * CreateTranslation(n.World.Translation))];
    }
}
