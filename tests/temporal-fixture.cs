using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using Mantis.Native;
#endif

namespace Mantis.Probe;

// One frame of the study. A null feedback draws without temporal anti-aliasing. A yaw draws the tower instead, and with
// a sky, that stands in a box of sky with a crowd behind the camera.
internal sealed record Shot(string Name, float? Feedback, float CameraX, float CameraY, float BoxX, float LeafX,
    float Wave, int CameraShot, bool Reset, int Width, int Height, bool Motion, float? Yaw, bool Sky, int Edits,
    bool Flash, bool Reactive);
internal sealed record Study(Shot[] Shots);
internal sealed record Probe(string Kind, int X, int Y, float[] Expected);
internal sealed record Report(string Name, int Frame, int Resets, string? Reason, string Status, Probe[] Probes,
    float[]? Measured, long Triangles);

[JsonSerializable(typeof(Study))]
[JsonSerializable(typeof(Report))]
internal partial class ProbeJson : JsonSerializerContext { }

// Emissive surfaces only, so every color is known without lighting: a dark wall, a railing of bars
// thinner than a pixel, a leaf quad with a fine alpha mask, a coarse half-cut leaf for motion probes,
// a box moved through DynamicInstances, a leaf moved by replacing its instance array, and a quad
// whose vertices move in place.
internal static partial class Program
{
    private const int Nearest = 9728, Repeat = 10497;
    private static Study _study = null!;
    private static readonly Scene World = new()
    {
        ClearColor = new(0, 0, 0, 1),
        HdrExposure = 0
    };
    // A tower against an empty background, which no surface covers in the motion pass.
    private static readonly Scene Tower = new() { ClearColor = new(.25f, .45f, .8f, 1), HdrExposure = 0 };
    private static readonly Scene Outdoors = new() { ClearColor = new(0, 0, 0, 1) };
    // Keep the visible box in a buffer large enough for sparse edits. The motion probes
    // then check that the renderer preserved its previous pose through buffer swaps.
    private static readonly DynamicInstances Box = new(Enumerable.Repeat(
        new Instance(Matrix4x4.CreateTranslation(0, 0, 10), Vector4.One), 8192).ToArray());
    private static readonly Mesh Flash = Quad(-.5f, .5f, -.4f, .4f,
        new PbrMaterial(new(0, 0, 0, .65f), 0, 1, new Vector3(3, 1, .1f)));
    private static Mesh _wavy = null!;
    private static Vertex[] _wavyRest = null!;
    private static int _leafBatch, _coarseBatch;
    private static Shot? _previous;

    private static PbrMaterial Glow(float r, float g, float b) => new(new(0, 0, 0, 1), 0, 1, new Vector3(r, g, b));

    private static Mesh Quad(float x0, float x1, float y0, float y1, PbrMaterial material, SurfaceMaps? maps = null,
        float uScale = 1, float vScale = 1)
    {
        Vertex Corner(float x, float y, float u, float v) => new(new(x, y, 0), Vector3.UnitZ, Vector4.One, new(u, v));
        return new Mesh([Corner(x0, y0, 0, vScale), Corner(x1, y0, uScale, vScale), Corner(x1, y1, uScale, 0),
            Corner(x0, y1, 0, 0)], [0, 1, 2, 0, 2, 3])
        {
            Material = material, Maps = maps,
            Uv1 = maps == null ? null : [new(0, 1), new(1, 1), new(1, 0), new(0, 0)]
        };
    }

    private static void Add(Mesh mesh, Matrix4x4 model) =>
        World.Batches.Add(new(mesh, [new(model, Vector4.One)]) { Passes = RenderPass.Color });

    // A 16 x 16 mask with about half of its texels cut, in a fixed irregular pattern.
    private static Atlas FineMask()
    {
        var pixels = new byte[16 * 16 * 4];
        for (int i = 0; i < 256; i++)
        {
            int x = i % 16, y = i / 16;
            bool solid = (x * 7 + y * 3 + x * y) % 5 < 3;
            pixels[4 * i] = pixels[4 * i + 1] = pixels[4 * i + 2] = 255;
            pixels[4 * i + 3] = (byte)(solid ? 255 : 0);
        }
        return new Atlas(16, 16, pixels);
    }

    public static void Setup(string json)
    {
        _study = JsonSerializer.Deserialize(json, ProbeJson.Default.Study)!;
        World.Lighting = new Lighting(Matrix4x4.Identity, new(0, 0, 4, 0), new(0, 0, -1, 1), default, default);
        Add(Quad(-8, 8, -5, 5, Glow(.05f, .07f, .16f), new SurfaceMaps(DoubleSided: true)), Matrix4x4.CreateTranslation(0, 0, -2));
        var bar = Glow(2, 2, 2);
        for (int k = 0; k < 12; k++)
        {
            float x = -2.6f + k * .17f;
            Add(Quad(x, x + .012f, -1.4f, .2f, bar), Matrix4x4.Identity);
        }
        // Slanted bars and a top rail, each thinner than a pixel.
        for (int k = 0; k < 4; k++)
            Add(Quad(-.006f, .006f, -.9f, .9f, bar),
                Matrix4x4.CreateRotationZ(.45f) * Matrix4x4.CreateTranslation(-2.3f + k * .5f, -.6f, .01f));
        Add(Quad(-2.6f, -.7f, .19f, .2f, bar), Matrix4x4.Identity);

        var fine = new SurfaceMaps(BaseColor: new TextureMap(FineMask(), WrapS: Repeat, WrapT: Repeat,
            MinFilter: Nearest, MagFilter: Nearest), Alpha: AlphaMode.Mask, DoubleSided: true);
        _leafBatch = World.Batches.Count;
        Add(Quad(.2f, 1.4f, -1.4f, .2f, Glow(.3f, 1.2f, .2f), fine, 6, 8), Matrix4x4.Identity);
        var coarse = new SurfaceMaps(BaseColor: new TextureMap(new Atlas(2, 1, [255, 255, 255, 255, 255, 255, 255, 0]),
            MinFilter: Nearest, MagFilter: Nearest), Alpha: AlphaMode.Mask, DoubleSided: true);
        _coarseBatch = World.Batches.Count;
        Add(Quad(1.6f, 2.4f, -.6f, .2f, Glow(.9f, .6f, .1f), coarse), Matrix4x4.CreateTranslation(0, 0, .2f));

        _wavyRest = Quad(1.6f, 2.4f, -1.4f, -.8f, Glow(.8f, .1f, .7f)).Vertices;
        _wavy = new Mesh(_wavyRest.ToArray(), [0, 1, 2, 0, 2, 3]) { Material = Glow(.8f, .1f, .7f) };
        Add(_wavy, Matrix4x4.CreateTranslation(0, 0, .1f));
        World.Batches.Add(Box.Bind(Quad(-.25f, .25f, -.25f, .25f, Glow(1.5f, .55f, .1f), new SurfaceMaps()), RenderPass.Color));

        Tower.Lighting = World.Lighting;
        Tower.Batches.Add(new(Quad(-.4f, .4f, -5, 5, Glow(.05f, .03f, .02f)), [new(Matrix4x4.Identity, Vector4.One)])
            { Passes = RenderPass.Color });
        Outdoors.Lighting = World.Lighting;
        Outdoors.Batches.AddRange(Tower.Batches);
        Outdoors.Batches.Add(new(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Surface = Surface.Sky },
            [new(Matrix4x4.CreateScale(40), Vector4.One)]) { Passes = RenderPass.Color });
        Outdoors.Batches.Add(new(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = Glow(1, 0, 0) }, [.. Enumerable.Range(0, 500).Select(i =>
            new Instance(Matrix4x4.CreateTranslation(i % 25 - 12, i / 25 - 10, 9), Vector4.One))]) { Passes = RenderPass.Color });
    }

    private static Vector3 Eye(Shot s) => new(s.CameraX, s.CameraY, 4);

    private static Matrix4x4 Camera(Shot s)
    {
        var eye = Eye(s);
        float yaw = s.Yaw ?? 0;
        return Matrix4x4.CreateLookAt(eye, eye + new Vector3(MathF.Sin(yaw), 0, -MathF.Cos(yaw)), Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(50 * MathF.PI / 180, (float)s.Width / s.Height, .1f, 50);
    }

    private static Matrix4x4 BoxModel(Shot s) => Matrix4x4.CreateTranslation(s.BoxX, .85f, .3f);
    private static Matrix4x4 LeafModel(Shot s, float z) => Matrix4x4.CreateTranslation(s.LeafX, 0, z);
    private static float Lift(Shot s) => .2f * MathF.Sin(s.Wave);

    private static Scene Frame(Shot s)
    {
        if (s.Yaw.HasValue)
        {
            var scene = s.Sky ? Outdoors : Tower;
            scene.Temporal = s.Feedback is { } history ? new TemporalAntialiasing(history) : null;
            scene.CameraShot = s.CameraShot;
            scene.ViewProjection = Camera(s);
            scene.Lighting = scene.Lighting!.Value with { EyeTime = new(Eye(s), 0) };
            return scene;
        }
        World.Temporal = s.Feedback is { } feedback ? new TemporalAntialiasing(feedback) { Reactive = s.Reactive } : null;
        if (World.Batches[^1].Mesh == Flash) World.Batches.RemoveAt(World.Batches.Count - 1);
        if (s.Flash)
            World.Batches.Add(new(Flash, [new(Matrix4x4.CreateTranslation(0, 0, 1), Vector4.One)]) { Passes = RenderPass.Transparent });
        World.CameraShot = s.CameraShot;
        World.ViewProjection = Camera(s);
        World.Lighting = World.Lighting!.Value with { EyeTime = new(Eye(s), 0) };
        Box[0] = new(BoxModel(s), Vector4.One);
        // Move the other slots behind the camera. The same visible box must have the
        // same motion whether the destination needs 129 runs, 513 edits or a full copy.
        int stride = s.Edits == 129 ? 61 : 1;
        for (int i = 1; i < s.Edits; i++)
            Box[i * stride] = new(Matrix4x4.CreateTranslation(s.BoxX, 0, 10), Vector4.One);
        // Replace the leaves' instance arrays, as a game that rebuilds its scene each frame would.
        var leaf = World.Batches[_leafBatch];
        World.Batches[_leafBatch] = leaf with { Instances = [new(LeafModel(s, 0), Vector4.One)] };
        var coarse = World.Batches[_coarseBatch];
        World.Batches[_coarseBatch] = coarse with { Instances = [new(LeafModel(s, .2f), Vector4.One)] };
        var vertices = _wavy.Vertices;
        float lift = Lift(s);
        for (int i = 0; i < vertices.Length; i++)
            vertices[i] = _wavyRest[i] with { Position = _wavyRest[i].Position + new Vector3(.1f * lift, lift, 0) };
        _wavy.MarkVerticesChanged();
        return World;
    }

    private static Vector2 Ndc(Matrix4x4 camera, Vector3 p)
    {
        var clip = Vector4.Transform(new Vector4(p, 1), camera);
        return new(clip.X / clip.W, clip.Y / clip.W);
    }

    // Expected motion of world points that the probes see, in normalized device coordinates.
    private static Probe[] Probes(Shot s, Shot previous)
    {
        var now = Camera(s);
        var before = Camera(previous);
        var probes = new List<Probe>();
        void Point(string kind, Vector3 current, Vector3 old)
        {
            var ndc = Ndc(now, current);
            var motion = ndc - Ndc(before, old);
            int x = (int)MathF.Floor((ndc.X * .5f + .5f) * s.Width), y = (int)MathF.Floor((.5f - ndc.Y * .5f) * s.Height);
            probes.Add(new(kind, x, y, [motion.X, motion.Y]));
        }
        if (s.Yaw is { } yaw)
        {
            // Points far away move with the camera's rotation alone, whatever the camera's position.
            foreach (var (side, up) in new[] { (-.5f, .3f), (.5f, -.3f) })
            {
                var far = new Vector3(MathF.Sin(yaw + side), up, -MathF.Cos(yaw + side)) * 1e6f;
                Point(s.Sky ? "sky" : "background", Eye(s) + far, Eye(previous) + far);
            }
            return [.. probes];
        }
        Vector3 Behind(Vector3 p)
        {
            var eye = Eye(s);
            return eye + (p - eye) * ((eye.Z + 2) / (eye.Z - p.Z));
        }
        // The wall below everything moves with the camera only.
        var wall = new Vector3(s.CameraX, -2.6f, -2);
        Point("camera", wall, wall);
        var box = Vector3.Transform(Vector3.Zero, BoxModel(s));
        Point("dynamic", box, Vector3.Transform(Vector3.Zero, BoxModel(previous)));
        var solid = Vector3.Transform(new Vector3(1.8f, -.2f, 0), LeafModel(s, .2f));
        Point("replaced", solid, Vector3.Transform(new Vector3(1.8f, -.2f, 0), LeafModel(previous, .2f)));
        // Through the leaf's cut half, the wall behind keeps the camera motion.
        var hole = Behind(Vector3.Transform(new Vector3(2.2f, -.2f, 0), LeafModel(s, .2f)));
        Point("cutout", hole, hole);
        var center = new Vector3(2f, -1.1f, .1f);
        Point("vertices", center + new Vector3(.1f * Lift(s), Lift(s), 0),
            center + new Vector3(.1f * Lift(previous), Lift(previous), 0));
        return [.. probes];
    }

    private static string Describe(int index, int frame, int resets, string? reason, string status, float[]? measured, long triangles)
    {
        var shot = _study.Shots[index];
        var probes = shot.Motion && _previous != null ? Probes(shot, _previous) : [];
        _previous = shot;
        return JsonSerializer.Serialize(new Report(shot.Name, frame, resets, reason, status, probes, measured, triangles),
            ProbeJson.Default.Report);
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static string Draw(int index)
    {
        var shot = _study.Shots[index];
        if (shot.Reset) Renderer.ResetHistory();
        Renderer.Render(Frame(shot));
        return Describe(index, Renderer.TemporalFrame, Renderer.TemporalResets, Renderer.TemporalResetReason, "", null, Renderer.Host.Triangles);
    }

    [JSExport]
    public static void Load(string json) => Setup(json);

    /// <summary>The last frame's motion vectors for the page to read back, as the browser cannot wait for them.</summary>
    [JSExport]
    public static nint MotionTexture() => Renderer.Host.MotionTarget is var target and not 0
        ? Mantis.Gpu.Api.GetGPUTextureNative(target) : 0;
#else
    public static void Main(string[] args)
    {
        Setup(Console.In.ReadToEnd());
        var first = _study.Shots[0];
        using var host = new NativeHost(first.Width, first.Height, true, "Temporal", args[0]) { CaptureMotion = true };
        for (int i = 0; i < _study.Shots.Length; i++)
        {
            var shot = _study.Shots[i];
            host.Resize(shot.Width, shot.Height);
            if (shot.Reset) host.ResetHistory();
            host.Draw(Frame(shot), $"{i}.png");
            float[]? measured = null;
            if (shot.Motion && _previous != null && host.MotionVectors is { } motion)
            {
                var probes = Probes(shot, _previous);
                measured = new float[probes.Length * 4];
                for (int p = 0; p < probes.Length; p++)
                    for (int c = 0; c < 4; c++)
                        measured[4 * p + c] = motion[4 * (probes[p].Y * shot.Width + probes[p].X) + c];
            }
            Console.WriteLine(Describe(i, host.TemporalFrame, host.TemporalResets, host.TemporalResetReason,
                host.TemporalStatus, measured, host.Triangles));
        }
    }
#endif
}
