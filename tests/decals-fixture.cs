using System.Numerics;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using System.Text.Json;
using Mantis.Native;
#endif

namespace Mantis.Probe;

// A pillar turned 45 degrees and a flat wall, seen through an orthographic camera.
// decals-smoke.cs derives every checked pixel from the same numbers. Keep them in sync.
internal static partial class Program
{
    private const int Nearest = 9728, Clamp = 33071;
    private static readonly Vector3 Eye = new(0, 0, 8);
    private static readonly float Edge = -1 + MathF.Sqrt(2);

    // Three vertical stripes. The middle one straddles the pillar's corner.
    private static readonly TextureMap Stripes = Map(new Atlas(3, 1,
        [220, 40, 40, 255, 40, 200, 60, 255, 40, 60, 220, 255]));
    private static readonly TextureMap Solid = Map(new Atlas(1, 1, [255, 255, 255, 255]));
    private static readonly TextureMap Brown = Map(new Atlas(1, 1, [120, 80, 40, 255]));

    private static TextureMap Map(Atlas image) => new(image, WrapS: Clamp, WrapT: Clamp, MinFilter: Nearest, MagFilter: Nearest);

    // Black, rough decals that emit their image: the sun grazes every surface, so only emission remains.
    private static DecalMaterial Emitting(TextureMap image) => new(new PbrMaterial(new(0, 0, 0, 1), 0, 1, Vector3.One),
        new SurfaceMaps(Solid, Emissive: image, Alpha: AlphaMode.Blend));

    private static readonly DecalMaterial Paint = Emitting(Stripes) with { FadeOut = 60 };
    private static readonly DecalMaterial Grime = Emitting(Brown) with { Lifetime = 120, FadeOut = 60 };
    private static readonly DecalMaterial Scuff = Emitting(Stripes);

    private static readonly DecalBox Corner = new(new(-1.5f, 0, Edge), Vector3.UnitZ, new(2, 2, 3));
    private static readonly DecalBox Patch = new(new(1.5f, 0, 0), Vector3.UnitZ, new(1, 1, 1));
    private static readonly DecalBox Mark = new(new(2.5f, -.75f, 0), Vector3.UnitZ, new(.5f, .5f, 1));

    private static Batch Block(string id, Matrix4x4 model, float glow) =>
        new(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new(new(0, 0, 0, 1), 0, 1, new(glow)) },
            [new(model, Vector4.One)]) { Id = id, Passes = RenderPass.Color };

    private static readonly Batch Pillar = Block("pillar",
        Matrix4x4.CreateScale(2, 4, 2) * Matrix4x4.CreateRotationY(MathF.PI / 4) * Matrix4x4.CreateTranslation(-1.5f, 0, -1), .3f);
    private static Batch Wall(float shift) => Block("wall",
        Matrix4x4.CreateScale(2.75f, 3, .2f) * Matrix4x4.CreateTranslation(1.625f + shift, 0, -.1f), .5f);

    private static Scene Studio()
    {
        var camera = Matrix4x4.CreateLookAt(Eye, Vector3.Zero, Vector3.UnitY) * Matrix4x4.CreateOrthographic(6, 3, .1f, 20);
        return new Scene
        {
            ClearColor = new(0, 0, 0, 1), ViewProjection = camera,
            Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, Vector3.UnitY, 8, 1024), new(Eye, 0),
                new(Vector3.UnitY, 1), default, default)
        };
    }

    // The same studio drawn from resident pages: the pillar under a handle, the wall as a breakable group with a near and
    // a far level. Only the far level is in range, so a mark on the near one, which stands 0.3 closer, must stay hidden.
    // Modes 10 to 15 repeat modes 0 to 5. In 16 one burn lies on both surfaces.
    // In 17 the wall is replaced by an equal one, which gets the same marks again.
    private const int Resident = 10, Across = 16, Kept = 17;
    private static Scene ResidentFrame(int mode)
    {
        ResidentScene stone = new(), walls = new();
        var groups = new ResidentGroups();
        ResidentPart Part(float shift)
        {
            var part = new ResidentPart();
            var near = Wall(shift);
            part.In(walls).Add(near with { Instances = [new(near.Instances[0].Model * Matrix4x4.CreateTranslation(0, 0, .3f), Vector4.One)] }, until: 4);
            part.In(walls).Add(near, from: 4);
            return part;
        }
        int pillar = stone.Add(Pillar), wall = groups.Add(Part(0));
        DecalSurface left = DecalSurface.Of(stone, pillar), right = DecalSurface.Of(groups, wall) with { Reproject = mode == Kept };
        var decals = new DecalSet(capacity: 2);
        if (mode == Across) decals.Add(new(Vector3.Zero, Vector3.UnitZ, new(2, 1, 3)), Grime, 0, left, right);
        else
        {
            decals.Add(Corner, Paint, 0, left, right);
            decals.Add(Patch, Grime, 0, left, right);
        }
        if (mode is >= Resident + 3 and < Across) decals.Add(Mark, Scuff, 30, left, right);
        if (mode == Resident + 4) groups.Replace(wall, new ResidentPart());
        if (mode is Resident + 5 or Kept) groups.Replace(wall, Part(0));
        int tick = mode switch { Resident + 1 => 90, >= Resident + 3 and < Across => 60, _ => 30 };
        var scene = Studio();
        groups.Update(scene, wait: true);
        stone.AppendTo(scene);
        walls.AppendTo(scene);
        int expected = mode switch { Resident + 3 => 3, Resident + 4 or Resident + 5 or Across => 1, _ => 2 };
        if (decals.Submit(scene, tick) != expected) throw new InvalidOperationException($"Mode {mode} drew the wrong decals.");
        return scene;
    }

    // Modes: 0 full, 1 fading grime, 2 wall moved, 3 oldest evicted, 4 wall removed, 5 wall rebuilt.
    private static Scene Frame(int mode)
    {
        if (mode >= Resident) return ResidentFrame(mode);
        var decals = new DecalSet(capacity: 2);
        decals.Add(Pillar, Corner, Paint, 0);
        decals.Add(Wall(0), Patch, Grime, 0);
        if (mode >= 3) decals.Add(Wall(0), Mark, Scuff, 30);
        if (mode >= 4 && decals.Remove("wall") != 2) throw new InvalidOperationException("Expected two wall decals.");
        int tick = mode switch { 1 => 90, >= 3 => 60, _ => 30 };
        var scene = Studio();
        scene.Batches.Add(Pillar);
        if (mode != 4) scene.Batches.Add(Wall(mode == 2 ? .25f : 0));
        scene.SortTransparent(Eye);
        int expected = mode switch { 3 => 3, >= 4 => 1, _ => 2 };
        if (decals.Submit(scene, tick) != expected) throw new InvalidOperationException($"Mode {mode} drew the wrong decals.");
        return scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }
    [JSExport]
    public static void Render(int mode) => Renderer.Render(Frame(mode));
#else
    // The time to project one burn onto floors of growing detail. The triangles under the burn stay the same size.
    private static void Measure()
    {
        bool warm = false;
        // The first round only warms up the compiler.
        foreach (int side in new[] { 224, 10, 71, 224, 708 })
        {
            Mesh Floor()
            {
                var vertices = new Vertex[(side + 1) * (side + 1)];
                for (int i = 0; i < vertices.Length; i++)
                    vertices[i] = new(new(i % (side + 1) * .2f, 0, i / (side + 1) * .2f), Vector3.UnitY, Vector4.One, default);
                var indices = new uint[side * side * 6];
                for (int i = 0; i < side * side; i++)
                {
                    uint a = (uint)(i / side * (side + 1) + i % side), c = a + (uint)side + 1;
                    new uint[] { a, c, a + 1, a + 1, c, c + 1 }.CopyTo(indices, i * 6);
                }
                return new(vertices, indices);
            }
            var box = new DecalBox(new(side * .1f, 0, side * .1f), Vector3.UnitY, new(1.5f, 1.5f, .5f));
            double Median(int count, Func<Mesh, Action> prepare)
            {
                var times = new double[count];
                var mesh = Floor();
                for (int i = -count; i < count; i++)
                {
                    var run = prepare(mesh);
                    var clock = System.Diagnostics.Stopwatch.StartNew();
                    run();
                    if (i >= 0) times[i] = clock.Elapsed.TotalMilliseconds;
                }
                Array.Sort(times);
                return times[count / 2];
            }
            void Project(Mesh mesh)
            {
                if (DecalProjector.Project(mesh, Matrix4x4.Identity, box, Grime) == null) throw new InvalidOperationException("Missed the floor.");
            }
            double build = Median(9, _ => { var fresh = Floor(); return () => DecalProjector.Prepare(fresh); });
            // A mesh that changes in place is always scanned.
            double scan = Median(21, _ => { var fresh = Floor(); fresh.MarkVerticesChanged(); return () => Project(fresh); });
            double ready = Median(201, mesh => { DecalProjector.Prepare(mesh); return () => Project(mesh); });
            if (warm) Console.WriteLine($"{side * side * 2,9:N0} triangles: scan {scan:0.000} ms, index {build:0.00} ms, indexed {ready:0.000} ms");
            warm = true;
        }
    }

    public static void Main(string[] args)
    {
        if (args[0] == "measure")
        {
            Measure();
            return;
        }
        using var host = new NativeHost(192, 96, true, "Decals", args[0]);
        for (int i = 1; i < args.Length; i++)
        {
            host.Draw(Frame(int.Parse(args[i])), $"{args[0]}-{i - 1}.png");
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                stages = host.LastPlan.Stages.ToArray().Select(s => s.ToString()), samples = host.LitSamples
            }));
        }
    }
#endif
}
