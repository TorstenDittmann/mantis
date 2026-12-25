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

// A red hand, made of two boxes, one of which stands close to the other's top, in front of a blue wall and a grey pillar. first-person-smoke.cs compares the shots.
internal static partial class Program
{
    private static readonly Mesh Hand = new(Geometry.Cube.Vertices, Geometry.Cube.Indices)
        { Material = new PbrMaterial(new(.8f, .05f, .03f, 1), 0, .6f) };
    // The same as a leaf that lets light pass, first without and then with a depth that covers its other box.
    private static readonly Mesh Thin = new(Geometry.Cube.Vertices, Geometry.Cube.Indices)
        { Material = new PbrMaterial(new(.8f, .05f, .03f, 1), 0, .6f) { Translucency = new(.3f) } };
    private static readonly Mesh Leaf = new(Geometry.Cube.Vertices, Geometry.Cube.Indices)
        { Material = new PbrMaterial(new(.8f, .05f, .03f, 1), 0, .6f) { Translucency = new(.3f), TranslucencyDepth = .3f } };
    private static readonly Mesh Wall = new(Geometry.Cube.Vertices, Geometry.Cube.Indices)
        { Material = new PbrMaterial(new(.05f, .1f, .7f, 1), 0, .8f) };
    private static readonly Mesh Mist = new(
        [new(new(-9, -9, 0), Vector3.UnitZ, Vector4.One, default), new(new(9, -9, 0), Vector3.UnitZ, Vector4.One, default),
         new(new(9, 9, 0), Vector3.UnitZ, Vector4.One, default), new(new(-9, 9, 0), Vector3.UnitZ, Vector4.One, default)],
        [0, 1, 2, 0, 2, 3]) { Material = new PbrMaterial(new(.6f, .7f, .6f, .35f), 0, 1) };
    private static Instance[] _hand = [];

    private static Matrix4x4 Box(Vector3 size, Vector3 center) => Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(center);

    // Words of a shot: "own" gives the hand its own depth, "close" puts the wall between the eye and the hand,
    // "bare" takes the wall away, "sun" adds shadow maps, "full" adds every pass that reads depth, and "contact" adds contact shadows.
    // "thin" and "leaf" let light through the hand, "roof" shades it from behind the camera, and "open" leaves the sun's shadow out.
    // "near" puts the wall right behind a thin hand.
    // Fused shares the camera depth with the motion pass.
    private static Scene Frame(string shot, int frame)
    {
        bool Has(string word) => shot.Split('-').Contains(word);
        var eye = new Vector3(0, 0, 0);
        float swing = .02f * frame;
        var scene = new Scene
        {
            ClearColor = new(.1f, .12f, .14f, 1),
            ViewProjection = Matrix4x4.CreateLookAt(eye, -Vector3.UnitZ, Vector3.UnitY)
                * Matrix4x4.CreatePerspectiveFieldOfView(1.2f, 1.5f, .05f, 200),
            Lighting = new Lighting(Matrix4x4.Identity, new(eye, frame / 30f),
                new(Vector3.Normalize(new Vector3(-.5f, .7f, .8f)), 1.4f), default, default)
        };
        // Lights and their shadows stay the same with and without a wall in the way.
        if (Has("full") || Has("sun") || Has("contact"))
            scene.SunShadows = new SunShadows { Cascades = 2, Distance = 20, Resolution = 1024, ContactLength = Has("contact") ? .3f : 0 };
        if (Has("full"))
        {
            scene.HdrExposure = 1;
            scene.AmbientOcclusion = new AmbientOcclusion(.4f, 1.2f);
            scene.Atmosphere = new Atmosphere { Density = .06f, Falloff = 0, Distance = 30, Steps = 24 };
            scene.DepthOfField = new DepthOfField(5, 2, .01f);
            scene.Temporal = new TemporalAntialiasing(.85f) { ShareDepth = Has("fused") };
        }
        Matrix4x4[] wall = Has("close") ? [Box(new(6, 4, .5f), new(0, 0, -.55f))]
            : Has("near") ? [Box(new(6, 4, .1f), new(0, 0, -1.15f))]
            : [Box(new(16, 10, .5f), new(0, 0, -7)), Box(new(.5f, 6, .5f), new(-1.6f, 0, -4)), Box(new(16, .2f, 8), new(0, -1.5f, -5))];
        if (!Has("bare")) scene.Batches.Add(new(Wall, [.. wall.Select(m => new Instance(m, Vector4.One))]));
        if (_hand.Length == 0 || !Has("full"))
            _hand = new Instance[2];
        else _hand = [.. _hand];
        _hand[0] = new(Box(new(.12f, .1f, .6f), new(.16f + swing, -.14f, -.75f)), Vector4.One);
        _hand[1] = new(Box(new(.05f, .1f, .05f), new(.1f + swing, -.04f, -.62f)), Vector4.One);
        if (Has("near")) (_hand[0], _hand[1]) = (new(Box(new(.5f, .06f, .02f), new(0, .1f, -.95f)), Vector4.One), new(Box(new(.06f, .5f, .02f), new(.1f, 0, -.95f)), Vector4.One));
        if (Has("roof"))
            scene.Batches.Add(new(Wall, [new(Box(new(1.5f, .1f, 1.5f), new(-.7f, 1.05f, .6f)), Vector4.One)]));
        scene.Batches.Add(new Batch(Has("leaf") ? Leaf : Has("thin") ? Thin : Hand, _hand)
            { FirstPerson = Has("own"), ReceiveSunShadow = !Has("open"), Passes = Has("sun") || Has("contact") ? RenderPass.Both : RenderPass.Color });
        if (Has("full"))
            scene.Batches.Add(new Batch(Mist, [new(Matrix4x4.CreateTranslation(0, 0, -6), Vector4.One)])
                { Passes = RenderPass.Transparent, SoftDistance = 1.5f });
        return scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }
    [JSExport]
    public static void Render(string shot, int frame)
    {
        if (frame == 0) Renderer.Host.ResetHistory();
        Renderer.Render(Frame(shot, frame));
    }
#else
    // Arguments: the quality, then the shots. Writes the last of three frames of each.
    public static void Main(string[] args)
    {
        using var host = new NativeHost(192, 128, true, "First person", args[0]);
        foreach (string shot in args[1..])
        {
            host.ResetHistory();
            for (int i = 0; i < 3; i++) host.Draw(Frame(shot, i), i == 2 ? $"{args[0]}-{shot}.png" : null);
            Console.WriteLine(JsonSerializer.Serialize(new { samples = host.LitSamples, fused = host.MotionInDepthPass }));
        }
    }
#endif
}
