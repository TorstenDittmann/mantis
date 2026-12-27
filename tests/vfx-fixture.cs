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

// One frame: what burns, scene seconds, whether the effect draws, and whether the sun is up.
internal sealed record Step(string Kind, float Time, bool Draw = true, bool Day = true);
internal sealed record Fixture(Step[] Steps);

[JsonSerializable(typeof(Fixture))]
internal partial class FixtureJson : JsonSerializerContext { }

internal static partial class Program
{
    // A tiled floor before a tiled wall whose left half is near white and right half near black, with a post on each
    // side. Every effect of EffectLibrary plays in front of both halves. "behind", "through" and "before" put a partition
    // behind, through the middle of and in front of one ball of smoke, to show where its volume meets solid geometry. "haze" draws hot air alone.
    private const float BlastTime = 1;
    private static readonly VisualEffect Fire = EffectLibrary.Fire(1), Oil = EffectLibrary.Smoke(.8f, .06f), Steam = EffectLibrary.Smoke(.8f, .85f);
    private static readonly ParticleEffect Haze = EffectLibrary.Haze(1.4f);
    private static readonly ImpactEffect Explosion = EffectLibrary.Explosion(1.6f, 0), Sparks = EffectLibrary.Sparks(1, 0), Dust = EffectLibrary.Dust(1.2f, floor: 0);
    private static readonly ParticleEffect Motes = EffectLibrary.Motes(new(3, 1.5f, 1), 400);
    private static readonly ParticleEffect Still = new()
    {
        Capacity = 2, Bursts = [new(0, 1)], Lifetime = 10, Speed = 0, Gravity = Vector3.Zero, Size = 1.6f, Opacity = .8f, StartColor = Vector3.One,
        EndColor = Vector3.One, Look = ParticleLook.Puff, Erosion = 0
    };

    private static Mesh Box(Vector3 color, float roughness = .9f) =>
        new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(color, 1), 0, roughness) };
    private static readonly Mesh Paint = Box(Vector3.One);

    private static void Put(Scene scene, Vector3 center, Vector3 size, float shade) =>
        scene.Batches.Add(new(Paint, [new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(center), new(shade, shade, shade, 1))]));

    private static Instance[]? _tiles;
    private static Instance[] Tiles()
    {
        var tiles = new List<Instance>();
        void Add(Vector3 center, Vector3 size, float shade) =>
            tiles.Add(new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(center), new(shade, shade, shade, 1)));
        for (int x = -10; x < 10; x++)
        {
            bool bright = x < 0;
            for (int y = 0; y < 10; y++)
                Add(new(x * .5f + .25f, y * .5f + .25f, -2), new(.5f, .5f, .2f), (bright ? .82f : .035f) * ((x + y & 1) == 0 ? 1 : .62f));
            for (int z = 0; z < 12; z++)
                Add(new(x * .5f + .25f, -.05f, z * .5f - 1.75f), new(.5f, .1f, .5f), (bright ? .55f : .06f) * ((x + z & 1) == 0 ? 1 : .7f));
        }
        return [.. tiles];
    }

    private static string _stats = "";

    private static Scene Build(string input, int frame)
    {
        var step = JsonSerializer.Deserialize(input, FixtureJson.Default.Fixture)!.Steps[frame];
        float time = step.Time;
        var eye = new Vector3(0, 1.7f, 6);
        var sun = Vector3.Normalize(new Vector3(-.5f, .75f, .35f));
        var scene = new Scene
        {
            ClearColor = step.Day ? new(.5f, .62f, .8f, 1) : new(.01f, .012f, .02f, 1),
            ViewProjection = Matrix4x4.CreateLookAt(eye, new(0, 1.35f, 0), Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(.86f, 1.5f, .1f, 40),
            Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, sun, 14, 2048), new(eye, time), new(sun, step.Day ? 1.1f : 1), default, default),
            SunLight = step.Day ? new(1, .95f, .87f) : new(.05f, .06f, .09f),
        };
        scene.Batches.Add(new(Paint, _tiles ??= Tiles()));
        Put(scene, new(-2.9f, 1, .4f), new(.25f, 2, .25f), .4f);
        Put(scene, new(2.9f, 1, .4f), new(.25f, 2, .25f), .4f);
        if (step.Kind is "behind" or "placed" or "through" or "before")
            Put(scene, new(-1.6f, .9f, step.Kind is "behind" or "placed" ? -.9f : step.Kind == "through" ? 0 : .9f), new(2, 1.8f, .06f), .3f);
        _stats = $"{{\"kind\":\"{step.Kind}\",\"time\":{time}";
        if (!step.Draw) return scene;

        var lights = new List<LocalLight>();
        int alive = 0;
        void Lasting(VisualEffect effect, uint seed, Vector3 at)
        {
            var emitter = new VisualEmitter(effect, seed, at, -20) { Wind = new(.25f, 0, 0) };
            emitter.Advance(time);
            emitter.Draw(scene);
            alive += emitter.Alive(time);
            if (emitter.Light() is { } light) lights.Add(light);
        }
        void Loose(ParticleEffect effect, uint seed, Vector3 at, float start = -20)
        {
            var emitter = new ParticleEmitter(effect, seed, at, start);
            emitter.Advance(time);
            emitter.Draw(scene);
            alive += emitter.Alive(time);
        }
        void Blast(ImpactEffect effect, params ReadOnlySpan<Vector3> points)
        {
            var set = new ImpactEffects();
            for (int i = 0; i < points.Length; i++) set.Record(new((ulong)i + 1, BlastTime, points[i], Vector3.UnitY, Seed: (uint)i + 3), effect);
            set.Advance(time);
            set.Draw(scene);
            lights.AddRange(set.Lights());
            alive += set.Stats().Particles;
        }
        void Field(Puff puff, float strokes = 0)
        {
            var field = new PuffField(4, new PuffStyle { Erosion = 0, Strokes = strokes });
            field.Add(puff);
            field.Draw(scene);
            alive++;
        }
        switch (step.Kind)
        {
            case "fire": Lasting(Fire, 1, new(-1.6f, 0, 0)); Lasting(Fire, 2, new(1.6f, 0, 0)); break;
            case "smoke": Lasting(Steam, 1, new(-2.6f, 0, 0)); Lasting(Oil, 2, new(-1, 0, 0)); Lasting(Steam, 3, new(1, 0, 0)); Lasting(Oil, 4, new(2.6f, 0, 0)); break;
            case "behind" or "through" or "before": Loose(Still, 5, new(-1.6f, .9f, 0), 0); break;
            case "placed":
                // The numbers the emitter gives its only puff, handed to a field.
                var source = new ParticleEmitter(Still, 5, new(-1.6f, .9f, 0), 0);
                source.Advance(time);
                for (int i = 0; i < source.Capacity; i++)
                    if (source.Sample(i, time) is { } p)
                    {
                        var data = source.Batch.Data![i];
                        Field(new Puff(p.Position, p.Size, Vector3.One, p.Opacity, data.Z, Wear: p.Age / data.Y, Start: data.X));
                    }
                break;
            case "rim": Field(new Puff(new(0, 1.35f, 0), 2, new(.5f, .05f, .05f), 1, time / 6)); break;
            case "painted": Field(new Puff(new(0, 1.35f, 0), 2, new(.5f, .05f, .05f), 1, time / 6), 1); break;
            case "wide": Field(new Puff(new(0, 1.35f, 0), 3, new(.5f, .05f, .05f), 1, .4f, Height: 1)); break;
            case "tall": Field(new Puff(new(0, 1.35f, 0), .8f, new(.5f, .05f, .05f), 1, .4f, Height: 2.4f)); break;
            case "haze": Loose(Haze, 1, new(-1.6f, 0, 0)); Loose(Haze, 2, new(1.6f, 0, 0)); break;
            case "blast": Blast(Explosion, new Vector3(0, 0, 0)); break;
            case "sparks": Blast(Sparks, new(-1.5f, .6f, 0), new(1.5f, .6f, 0)); break;
            case "dust": Blast(Dust, new(-1.6f, 0, 0), new(1.6f, 0, 0)); break;
            case "motes": Loose(Motes, 1, new(0, 1.5f, 1)); break;
        }
        if (lights.Count > 0) scene.LocalLights = [.. lights];
        _stats += $",\"alive\":{alive},\"lights\":{lights.Count}";
        return scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static string Render(string json, int frame)
    {
        Renderer.Render(Build(json, frame));
        return _stats + "}";
    }
#else
    // Arguments: width, height and quality. Writes one PNG per step and one JSON line per frame.
    public static void Main(string[] args)
    {
        string input = Console.In.ReadToEnd();
        int frames = JsonSerializer.Deserialize(input, FixtureJson.Default.Fixture)!.Steps.Length;
        using var host = new NativeHost(int.Parse(args[0]), int.Parse(args[1]), true, "Effects", args[2]);
        for (int i = 0; i < frames; i++)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            host.Draw(Build(input, i), $"{i}.png");
            Console.WriteLine($"{_stats},\"ms\":{clock.Elapsed.TotalMilliseconds:0},\"drawCalls\":{host.DrawCalls}}}");
        }
    }
#endif
}
