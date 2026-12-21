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

// One frame of the replay: scene seconds and the camera (0 in front of the wall, 1 off to the side).
internal sealed record Step(float Time, int Camera);
internal sealed record Fixture(Step[] Steps);

[JsonSerializable(typeof(Fixture))]
internal partial class FixtureJson : JsonSerializerContext { }

internal static partial class Program
{
    // A shell flies in from the upper right and breaks through a wall that stands on a floor. Its trail, spark ribbons,
    // embers, lit dust, debris that lands on the floor, a scorch decal on the wall and a shock ring all come from one
    // recorded ImpactEvent. "replay" keeps one ImpactEffects through every step, seeking forward and back and cutting
    // between two cameras, and records the event again before every frame, as a game that resets and replays would.
    // "cold" draws each step with a new set that has only seen that one time. "none" draws no effects.
    private const float Impact = 2;
    private static readonly ImpactEvent Hit = new(1, Impact, new(0, 1.3f, .41f), Vector3.UnitZ, new(-4, -6, -7), Seed: 3);

    private static readonly ImpactEffect Shell = new()
    {
        Trail = new ImpactTrail { Lead = .5f, Length = .12f, Width = .12f },
        Ribbons = new ImpactRibbons { Count = 40, Speed = new(3, 9), Width = .04f },
        Particles =
        [
            new(new ParticleEffect
            {
                Capacity = 120, Bursts = [new(0, 120)], Lifetime = new(.6f, 1.4f), Shape = ParticleShape.Sphere, ShapeSize = new(.3f),
                Spread = 1.2f, Speed = new(1, 3), Gravity = new(0, -1, 0), Drag = 1.5f, Size = new(.05f, .1f),
                StartColor = new(4, 2.2f, .7f), EndColor = new(1.4f, .25f, .05f)
            }, Lift: .2f),
            new(new ParticleEffect
            {
                Capacity = 90, Rate = 150, Duration = .5f, Lifetime = new(1.5f, 2.5f), Shape = ParticleShape.Box, ShapeSize = new(1, .2f, .2f),
                Spread = 1, Speed = new(.5f, 1.6f), Gravity = new(0, .3f, 0), Drag = 1.3f, Size = new(.5f, .9f),
                Opacity = new(0, .5f, .3f, 0), StartColor = new(.6f, .52f, .42f), EndColor = new(.72f, .68f, .6f), Look = ParticleLook.Lit,
                SoftDistance = .3f
            }, Delay: .05f, Lift: .2f)
        ],
        Decal = new ImpactDecal(new DecalMaterial(new PbrMaterial(Vector4.One, 0, .95f),
            new SurfaceMaps(new TextureMap(Scorch(), WrapS: 33071, WrapT: 33071), Alpha: AlphaMode.Blend)) { FadeIn = 3 }, "wall", new(2.4f, 2.4f)),
        Debris = new ImpactDebris(Geometry.Cube)
        {
            Count = 60, Size = new(.04f, .1f), Speed = new(2, 5), Floor = 0, Lifetime = new(5, 7),
            Colors = [new(.62f, .56f, .48f, 1), new(.4f, .36f, .32f, 1)]
        },
        Distortion = new ImpactDistortion { Radius = 2.2f, Strength = .1f }
    };

    private static Atlas Scorch()
    {
        const int Size = 32;
        var pixels = new byte[Size * Size * 4];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float r = Vector2.Distance(new((x + .5f) / Size, (y + .5f) / Size), new(.5f)) * 2;
                int k = (y * Size + x) * 4;
                pixels[k] = 18; pixels[k + 1] = 14; pixels[k + 2] = 10;
                pixels[k + 3] = (byte)(Math.Clamp((1 - r) * 2, 0, 1) * 230);
            }
        return new Atlas(Size, Size, pixels);
    }

    private static readonly Mesh Plate = new(
        [
            new(new(-6, 0, 5), Vector3.UnitY, Vector4.One, new(0, 0)), new(new(6, 0, 5), Vector3.UnitY, Vector4.One, new(1, 0)),
            new(new(6, 0, -4), Vector3.UnitY, Vector4.One, new(1, 1)), new(new(-6, 0, -4), Vector3.UnitY, Vector4.One, new(0, 1))
        ], [0, 2, 1, 0, 3, 2]) { Material = new PbrMaterial(new(.32f, .3f, .28f, 1), 0, .85f) };
    private static readonly Batch Wall = new(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices)
        { Material = new PbrMaterial(new(.55f, .5f, .45f, 1), 0, .9f) },
        [new(Matrix4x4.CreateScale(6, 2.6f, .8f) * Matrix4x4.CreateTranslation(0, 1.3f, 0), Vector4.One)]) { Id = "wall" };
    private static readonly Vector3[] Eyes = [new(.8f, 1.7f, 5.5f), new(-4.6f, 2.2f, 3.4f)];

    private static ImpactEffects? _replay;
    private static string _stats = "";

    private static Scene Build(string input, string mode, int frame)
    {
        var step = JsonSerializer.Deserialize(input, FixtureJson.Default.Fixture)!.Steps[frame];
        var eye = Eyes[step.Camera];
        var view = Matrix4x4.CreateLookAt(eye, new(0, 1.1f, 0), Vector3.UnitY);
        var sun = Vector3.Normalize(new Vector3(-.4f, .8f, .6f));
        var scene = new Scene
        {
            ClearColor = new(.5f, .6f, .72f, 1),
            ViewProjection = view * Matrix4x4.CreatePerspectiveFieldOfView(.95f, 1.5f, .1f, 40),
            Lighting = new Lighting(Lighting.DirectionalShadow(new(0, 0, 0), sun, 14, 1024), new(eye, step.Time), new(sun, 1.3f), default, default),
        };
        scene.Batches.Add(new(Plate, [new(Matrix4x4.Identity, Vector4.One)]));
        scene.Batches.Add(Wall);
        _stats = $"{{\"time\":{step.Time},\"camera\":{step.Camera}";
        if (mode == "none") return scene;
        if (frame == 0 || mode == "cold") _replay = new ImpactEffects();
        var effects = _replay!;
        effects.Record(Hit, Shell);
        effects.Advance(step.Time);
        scene.SortTransparent(eye);
        effects.Draw(scene);
        var flash = effects.Flash();
        scene.Lighting = scene.Lighting.Value with { Flash = flash };
        var s = effects.Stats();
        _stats += $",\"events\":{s.Events},\"active\":{s.Active},\"trails\":{s.Trails},\"ribbons\":{s.Ribbons},\"emitters\":{s.Emitters}," +
            $"\"particles\":{s.Particles},\"debris\":{s.Debris},\"decals\":{s.Decals},\"distortions\":{s.Distortions},\"batches\":{scene.Batches.Count}";
        return scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static string Render(string json, string mode, int frame)
    {
        Renderer.Render(Build(json, mode, frame));
        return _stats + "}";
    }
#else
    // Arguments: width, height and mode. Writes one PNG per step and one JSON line per frame.
    public static void Main(string[] args)
    {
        int width = int.Parse(args[0]), height = int.Parse(args[1]);
        string mode = args[2];
        string input = Console.In.ReadToEnd();
        int frames = JsonSerializer.Deserialize(input, FixtureJson.Default.Fixture)!.Steps.Length;
        using var host = new NativeHost(width, height, true, "Impacts", "review");
        for (int i = 0; i < frames; i++)
        {
            host.Draw(Build(input, mode, i), $"{mode}-{i}.png");
            Console.WriteLine($"{_stats},\"frame\":{i},\"drawCalls\":{host.DrawCalls}}}");
        }
    }
#endif
}
