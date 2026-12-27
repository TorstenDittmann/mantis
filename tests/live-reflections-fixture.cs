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

internal sealed record Shot(string Name, float[] Eye, float[] Target, float Tick, bool Live, int Budget, bool Truth,
    bool Car, bool Walker, bool Post, bool Hdr, bool Seek, bool Screen, bool Temporal, bool Mirror, int Every);
internal sealed record Study(int Width, int Height, Shot[] Shots);

[JsonSerializable(typeof(Study))]
internal partial class ProbeJson : JsonSerializerContext { }

// A red car and a green person pass a polished floor and a puddle in daylight. Both glow, so their color tells them
// from everything else. A blue post stands still behind them. The truth shots draw the mirrored world in place of the
// ground. See tests/live-reflections-smoke.cs.
internal static partial class Program
{
    private static Study _study = null!;
    private static Scene _scene = null!;
    private static EnvironmentMap _sky = null!;
    private static LiveReflection _probe = null!;
    private static LiveReflection _empty = null!;
    private static LiveReflection[] _mirrors = null!;
    private static Mesh _polished = null!, _asphalt = null!, _puddle = null!, _body = null!, _cabin = null!, _post = null!, _wall = null!;
    private static Instance[] _ground = null!, _still = null!;
    private static StaticGeometry _standing = null!;
    private static SkinnedModel _person = null!;
    private static SkinPose _pose = null!;

    private static Mesh Box(PbrMaterial material) => new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = material };
    private static PbrMaterial Glow(Vector3 light) => new(new(0, 0, 0, 1), 0, 1, light);

#if WEB
    [JSExport]
#endif
    public static void Setup(string json)
    {
        _study = JsonSerializer.Deserialize(json, ProbeJson.Default.Study)!;
        const int width = 32, height = 16;
        var radiance = new Vector3[width * height];
        for (int y = 0; y < height; y++)
            Array.Fill(radiance, y < height / 2 ? new Vector3(.35f, .4f, .5f) : new Vector3(.12f, .11f, .1f), y * width, width);
        _sky = EnvironmentMap.Bake(width, height, radiance, size: 8, samples: 32);
        _probe = new(new(0, 1.2f, -1.5f), new(9, 5, 9), 1);
        _empty = new(_probe.Center, _probe.Extents) { Layers = 0 };
        // One for the floor and one for the water, which stands a little higher.
        _mirrors = [LiveReflection.Floor(new(-5, 0, 0), new(5, .005f, 10), size: 512), LiveReflection.Floor(new(2.4f, .01f, -.6f), new(1.8f, .005f, 1.8f), size: 512)];
        _polished = Box(new(new(.04f, .04f, .045f, 1), 0, .08f));
        _asphalt = Box(new(new(.08f, .08f, .085f, 1), 0, .9f));
        _puddle = Box(new(new(.03f, .03f, .03f, 1), 0, .03f));
        _body = Box(Glow(new(2, .08f, .05f)));
        _cabin = Box(Glow(new(1.6f, .06f, .04f)));
        _post = Box(Glow(new(.05f, .1f, 2)));
        _wall = Box(new(new(.5f, .47f, .42f, 1), 0, .9f));
        _ground = [new(Place(new(-5, -.1f, 0), new(10, .2f, 20)), Vector4.One)];
        _still = [new(Place(new(0, 1.5f, -6.5f), new(.4f, 3, .4f)), Vector4.One)];

        _standing = new([new Batch(_post, _still)]);

        // One box for the body and two that swing as legs.
        var skin = Box(Glow(new(.05f, 1.6f, .1f)));
        Mesh Part(Vector3 center, Vector3 size) => new([.. skin.Vertices.Select(v => v with { Position = v.Position * size + center })], skin.Indices)
            { Material = skin.Material };
        Bone B(string name, int parent, Vector3 at) => new(name, parent, at, Quaternion.Identity, Vector3.One);
        _person = new([SkinPart.Rigid("body", Part(new(0, .45f, 0), new(.5f, .9f, .3f)), 0),
            SkinPart.Rigid("left", Part(new(0, -.45f, 0), new(.18f, .9f, .2f)), 1),
            SkinPart.Rigid("right", Part(new(0, -.45f, 0), new(.18f, .9f, .2f)), 2)],
            [B("body", -1, new(0, .9f, 0)), B("left", 0, new(-.14f, 0, 0)), B("right", 0, new(.14f, 0, 0))], []);
        _pose = _person.CreatePose(SkinningMode.Gpu);
    }

    private static Matrix4x4 Place(Vector3 center, Vector3 size) => Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(center);
    private static Vector3 V(float[] v) => new(v[0], v[1], v[2]);

    private static Scene Frame(int index)
    {
        var shot = _study.Shots[index];
        var scene = _scene ??= new Scene();
        scene.Batches.Clear();
        scene.LiveReflections.Clear();
        scene.ClearColor = new(.35f, .4f, .5f, 1);
        scene.ViewProjection = Matrix4x4.CreateLookAt(V(shot.Eye), V(shot.Target), Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(50 * MathF.PI / 180, (float)_study.Width / _study.Height, .1f, 80);
        scene.Lighting = new Lighting(Matrix4x4.Identity, new(V(shot.Eye), 0), new(Vector3.Normalize(new(.3f, 1, .5f)), 1), default, default);
        scene.Environment = new EnvironmentLighting(_sky);
        scene.HdrExposure = shot.Hdr ? 0 : null;
        scene.Reflections = shot.Screen ? new ScreenReflections() : null;
        scene.Temporal = shot.Temporal ? new TemporalAntialiasing() : null;
        scene.LiveReflectionBudget = shot.Budget;
        foreach (var mirror in _mirrors) mirror.Every = shot.Every;
        if (shot.Live) scene.LiveReflections.AddRange(shot.Mirror ? _mirrors : [_probe]);
        if (shot.Name == "empty-first") scene.LiveReflections.Insert(0, _empty);
        if (shot.Name == "post-first") scene.LiveReflections.Add(_empty);
        foreach (var mirror in shot.Truth ? [Matrix4x4.Identity, Matrix4x4.CreateScale(1, -1, 1)] : new[] { Matrix4x4.Identity })
        {
            float s = shot.Tick;
            if (shot.Car)
            {
                var at = new Vector3(-4 + .12f * s, 0, -4);
                scene.Add(_body, Place(at + new Vector3(0, .55f, 0), new(2.4f, .5f, 1.2f)) * mirror, Vector4.One);
                scene.Add(_cabin, Place(at + new Vector3(-.1f, .95f, 0), new(1.2f, .5f, 1)) * mirror, Vector4.One);
            }
            if (shot.Walker)
            {
                float swing = .5f * MathF.Sin(s * .4f);
                Span<Bone> bones = [.. _person.Bones];
                bones[1] = bones[1] with { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, swing) };
                bones[2] = bones[2] with { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -swing) };
                _pose.SetLocal(bones);
                _pose.AddTo(scene, Matrix4x4.CreateTranslation(3.6f - .09f * s, 0, -3.6f) * mirror, Vector4.One);
            }
            // The post leaves itself out when nothing sees it, and its reflection counts.
            if (shot.Name.StartsWith("glass-post", StringComparison.Ordinal))
                scene.Batches.Add(new Batch(_post, _still) { Passes = RenderPass.Transparent, StaticTransforms = true });
            else if (shot.Post && mirror.IsIdentity) _standing.AppendVisible(scene);
            else if (shot.Post) scene.Add(_post, _still[0].Model * mirror, Vector4.One);
        }
        if (!shot.Truth)
        {
            scene.Batches.Add(new(_polished, _ground));
            scene.Add(_asphalt, Place(new(5, -.1f, 0), new(10, .2f, 20)), Vector4.One);
            scene.Add(_puddle, Place(new(2.4f, 0, -.6f), new(3.6f, .02f, 3.6f)), Vector4.One);
        }
        scene.Add(_wall, Place(new(0, 2, -9), new(18, 8, .4f)), Vector4.One);
        return scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Draw(int index)
    {
        if (_study.Shots[index].Seek) Renderer.ResetHistory();
        Renderer.Render(Frame(index));
    }
#else
    public static void Main(string[] args)
    {
        Setup(Console.In.ReadToEnd());
        using var host = new NativeHost(_study.Width, _study.Height, true, "Live reflections", args[0]);
        for (int i = 0; i < _study.Shots.Length; i++)
        {
            // Games look for their programs behind a loading screen.
            if (i == 0) host.Prepare(Frame(Array.FindIndex(_study.Shots, s => s.Mirror)));
            if (_study.Shots[i].Seek) host.ResetHistory();
            host.Draw(Frame(i), $"{i}.png");
            Console.WriteLine(host.ProfileJson());
        }
    }
#endif
}
