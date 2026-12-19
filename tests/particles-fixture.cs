using System.Diagnostics;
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

// Resolve is a prepared resolve function for the accumulated dust. Times are the scene seconds of each frame.
internal sealed record Fixture(string Resolve, float[] Times);

[JsonSerializable(typeof(Fixture))]
internal partial class FixtureJson : JsonSerializerContext { }

internal static partial class Program
{
    // A ground plate and a back wall under a low sun. Four emitters run from second zero: glowing sparks that
    // bounce off the floor and drift in the wind, lit smoke with soft edges where it meets the wall, accumulated
    // dust that dies on the floor and pebbles that stop dead on it and slide. "gpu" draws the emitters' own
    // batches, which the particle program moves on the GPU. "cpu" draws the same particles frozen where
    // ParticleEmitter.Sample puts them on the CPU: no velocity, no acceleration and no contact, so the program
    // only sizes, colors and fades them by age. "none" draws no particles. "stress" and "review" run up to
    // 72 concurrent emitters through one ParticleSet, at full detail and at a quarter.
    private static readonly Vector3 Wind = new(1.2f, 0, -.4f);

    private static readonly ParticleEffect Sparks = new()
    {
        Capacity = 400, Rate = 90, Duration = 2.4f, Bursts = [new(0, 120)], Lifetime = new(.9f, 1.6f),
        Shape = ParticleShape.Sphere, ShapeSize = new(.12f), Direction = Vector3.UnitY, Spread = .55f, Speed = new(3, 5.5f),
        Drag = .7f, Size = new(.09f, .15f), SizeCurve = ParticleCurve.Line(1.2f, .5f), Opacity = new(1, 1, .8f, 0),
        StartColor = new(1, .75f, .3f), EndColor = new(.9f, .2f, .05f), Collision = ParticleCollision.Floor(0, .45f, .25f)
    };

    private static readonly ParticleEffect Smoke = new()
    {
        Capacity = 200, Rate = 50, Lifetime = new(2.2f, 3), Shape = ParticleShape.Disc, ShapeSize = new(.35f, 0, 0),
        Spread = .35f, Speed = new(.8f, 1.3f), Gravity = new(0, .5f, 0), Drag = 1.1f, Size = new(.7f, 1),
        SizeCurve = new(.5f, 1, 1.4f, 1.7f), Opacity = new(0, .55f, .35f, 0), StartColor = new(.42f, .4f, .38f),
        EndColor = new(.7f, .68f, .66f), Look = ParticleLook.Lit, SoftDistance = .45f
    };

    private static readonly ParticleEffect Dust = new()
    {
        Capacity = 300, Bursts = [new(0, 160), new(.9f, 140)], Lifetime = new(2, 3), Shape = ParticleShape.Box,
        ShapeSize = new(.5f, .1f, .3f), Spread = 1.2f, Speed = new(1, 2.4f), Gravity = new(0, -2.5f, 0), Drag = 1.2f, Size = new(.18f, .3f),
        Opacity = new(.9f, .8f, .6f, 0), StartColor = new(.85f, .7f, .5f), EndColor = new(.5f, .42f, .3f),
        Look = ParticleLook.Accumulate, SoftDistance = .2f, Collision = new(Vector3.UnitY, 0, Kill: true)
    };

    private static readonly ParticleEffect Pebbles = new()
    {
        Capacity = 120, Rate = 50, Duration = 2, Lifetime = 2.6f, Direction = Vector3.Normalize(new(-.6f, 1, .2f)),
        Spread = .4f, Speed = new(2, 3), Drag = .2f, Size = new(.08f, .12f), Opacity = new(1, 1, 1, 0),
        StartColor = new(.3f, .9f, .5f), EndColor = new(.1f, .4f, .9f), Collision = ParticleCollision.Floor(0, 0, .5f)
    };

    private static ResolveShader? _resolve;
    private static List<ParticleEmitter>? _emitters;
    private static ParticleSet? _set;
    private static uint _started;
    private static readonly Mesh Plate = new(
        [
            new(new(-5, 0, 3), Vector3.UnitY, Vector4.One, new(0, 0)), new(new(5, 0, 3), Vector3.UnitY, Vector4.One, new(1, 0)),
            new(new(5, 0, -4), Vector3.UnitY, Vector4.One, new(1, 1)), new(new(-5, 0, -4), Vector3.UnitY, Vector4.One, new(0, 1))
        ], [0, 2, 1, 0, 3, 2]) { Material = new PbrMaterial(new(.32f, .3f, .28f, 1), 0, .85f) };
    private static readonly Mesh WallMesh = new(Plate.Vertices, Plate.Indices) { Material = new PbrMaterial(new(.25f, .3f, .38f, 1), 0, .9f) };

    private static Scene Stage(float time, bool stress)
    {
        var eye = stress ? new Vector3(0, 6, 9) : new Vector3(0, 1.9f, 4.8f);
        var view = Matrix4x4.CreateLookAt(eye, stress ? new(0, .5f, -1.5f) : new(0, 1, -.6f), Vector3.UnitY);
        var projection = Matrix4x4.CreatePerspectiveFieldOfView(.9f, 1.5f, .1f, 40);
        var sun = Vector3.Normalize(new Vector3(-.5f, .7f, .5f));
        var scene = new Scene
        {
            ClearColor = new(.08f, .1f, .16f, 1),
            ViewProjection = view * projection,
            Lighting = new Lighting(Lighting.DirectionalShadow(new(0, 0, -1), sun, 14, 1024), new(eye, time), new(sun, 1.4f), default, default),
        };
        scene.Batches.Add(new(Plate, [new(Matrix4x4.Identity, Vector4.One)]));
        // The back wall stands on the far edge of the plate.
        var wall = Matrix4x4.CreateRotationX(MathF.PI / 2) * Matrix4x4.CreateScale(1, .5f, 1) * Matrix4x4.CreateTranslation(0, 1.5f, -2.2f);
        if (!stress) scene.Batches.Add(new(WallMesh, [new(wall, Vector4.One)]));
        if (_resolve != null) scene.Resolve = _resolve.CreateEffect();
        return scene;
    }

    private static List<ParticleEmitter> Emitters() =>
    [
        new(Sparks, 11, new(-1.4f, .4f, 0), 0) { Wind = Wind },
        new(Smoke, 12, new(.6f, 0, -1.2f), 0) { Wind = Wind },
        new(Dust, 13, new(1.6f, .8f, .6f), 0) { Wind = Wind },
        new(Pebbles, 14, new(1.2f, 1.6f, -.2f), 0) { Wind = Wind },
    ];

    // The particle frozen at the CPU's position: the GPU program then only applies the curves by age.
    private static Instance[] Frozen(ParticleEmitter emitter, float time)
    {
        var source = emitter.Batch.Instances;
        var frozen = new Instance[source.Length];
        for (int slot = 0; slot < source.Length; slot++)
        {
            if (emitter.Sample(slot, time) is not { } p) continue;
            var m = source[slot].Model;
            frozen[slot] = new(new Matrix4x4(p.Position.X, p.Position.Y, p.Position.Z, m.M14, 0, 0, 0, m.M24,
                0, 0, 0, m.M24, 0, 0, 0, m.M44), source[slot].Color);
        }
        return frozen;
    }

    private static string _stats = "";

    private static Scene Build(string input, string mode, int frame)
    {
        var fixture = JsonSerializer.Deserialize(input, FixtureJson.Default.Fixture)!;
        _resolve ??= ResolveShader.Load(new MemoryStream(Convert.FromBase64String(fixture.Resolve)));
        float time = fixture.Times[frame];
        bool stress = mode is "stress" or "review";
        var scene = Stage(time, stress);
        if (stress) return Stress(scene, time, mode == "review");
        _stats = $"{{\"time\":{time}";
        if (frame == 0 || _emitters == null) _emitters = Emitters();
        if (mode == "none") return scene;
        foreach (var emitter in _emitters)
        {
            emitter.Advance(time);
            var batch = emitter.Batch;
            if (mode == "cpu") batch = batch with { Instances = Frozen(emitter, time) };
            scene.Batches.Add(batch);
        }
        return scene;
    }

    // Start an emitter every 0.1 s for 7.2 s on a 9 by 8 grid without the wall, mixing the effects, then let them all finish.
    private static Scene Stress(Scene scene, float time, bool review)
    {
        if (_set == null)
        {
            _set = new ParticleSet(budget: 16_000) { Detail = review ? .25f : 1 };
            _started = 0;
        }
        var clock = Stopwatch.StartNew();
        ParticleEffect[] kinds =
        [
            Sparks with { Capacity = 900, Rate = 300, Bursts = [new(0, 200)], Stretch = .03f, StartColor = new(3, 2, .8f) },
            Smoke with { Capacity = 300, Rate = 90, Duration = 1.5f },
            Dust with { Capacity = 800, Bursts = [new(0, 400), new(.9f, 400)] },
            Pebbles with { Capacity = 400, Rate = 150, Collision = ParticleCollision.Floor(0, .3f, .2f) }
        ];
        while (_started < 72 && _started * .1f <= time)
        {
            uint i = _started++;
            var at = new Vector3(((int)(i % 9) - 4) * 1.1f, .3f, ((int)(i * 5 % 8) - 4) * .8f);
            var emitter = _set.Start(kinds[i % kinds.Length], 100 + i, at, i * .1f);
            if (emitter != null) emitter.Wind = Wind;
        }
        _set.Advance(time);
        int batches = scene.Batches.Count;
        _set.Draw(scene);
        int slots = scene.Batches.Skip(batches).Sum(b => b.Instances.Length);
        double ms = clock.Elapsed.TotalMilliseconds;
        _stats = $"{{\"time\":{time},\"emitters\":{_set.Emitters.Count},\"alive\":{_set.Alive(time)},\"reserved\":{_set.Reserved}," +
            $"\"pooled\":{_set.Pooled},\"reused\":{_set.Reused},\"rejected\":{_set.Rejected},\"released\":{_set.Released}," +
            $"\"batches\":{scene.Batches.Count - batches},\"slots\":{slots},\"cpuMs\":{ms:0.###}";
        return scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static string Render(string json, string mode, int frame)
    {
        if (frame == 0) _set = null;
        Renderer.Render(Build(json, mode, frame));
        return _stats + "}";
    }
#else
    // Arguments: width, height and mode. Writes one PNG per time and one JSON line per frame.
    public static void Main(string[] args)
    {
        int width = int.Parse(args[0]), height = int.Parse(args[1]);
        string mode = args[2];
        string input = Console.In.ReadToEnd();
        int frames = JsonSerializer.Deserialize(input, FixtureJson.Default.Fixture)!.Times.Length;
        using var host = new NativeHost(width, height, true, "Particles", "review");
        for (int i = 0; i < frames; i++)
        {
            host.Draw(Build(input, mode, i), $"{mode}-{i}.png");
            Console.WriteLine($"{_stats},\"frame\":{i},\"drawCalls\":{host.DrawCalls},\"triangles\":{host.Triangles}," +
                $"\"culled\":{host.CulledInstances},\"uploaded\":{host.UploadedBytes},\"surfacePipelines\":{host.SurfacePipelines}}}");
        }
    }
#endif
}
