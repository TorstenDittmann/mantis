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

// One frame. Time is the scene clock in ticks, which alone decides the picture. A null feedback draws without
// temporal anti-aliasing, for the references. Cut is the camera's shot.
internal sealed record Shot(int Time, float? Feedback, float Scale, bool Upscale, int Cut, bool Reset, bool Capture, int Width, int Height);
internal sealed record Study(Shot[] Shots);
internal sealed record Area(string Name, int Left, int Top, int Right, int Bottom);
internal sealed record Report(int Frame, string? Reason, bool Upscaled, int RenderWidth, int RenderHeight, Area[] Areas);

[JsonSerializable(typeof(Study))]
[JsonSerializable(typeof(Report))]
internal partial class ProbeJson : JsonSerializerContext { }

// Grass that bends in the wind, masked leaves on swinging twigs, sparks and smoke, a box and a thin spinning
// pole stand side by side before a plain wall, under a camera that sways too. A HUD with one-pixel lines lies on top.
internal static partial class Program
{
    private const int Nearest = 9728;
    private static Study _study = null!;
    private static readonly Scene World = new() { ClearColor = new(0, 0, 0, 1), HdrExposure = 0 };
    private static readonly Vector3 Sun = Vector3.Normalize(new(.3f, .6f, 1));
    private static readonly Vector3 Wind = new(.5f, 0, 0);
    private static readonly List<(int Batch, Matrix4x4[] Leaves)> Twigs = [];
    private static Mesh _grass = null!;
    private static Vertex[] _grassRest = null!;
    private static int _box, _pole, _fixed;

    private static readonly ParticleEffect Sparks = new()
    {
        Capacity = 160, Rate = 90, Lifetime = new(.8f, 1.4f), Shape = ParticleShape.Sphere, ShapeSize = new(.1f),
        Spread = .3f, Speed = new(3.6f, 5), Gravity = new(0, -7, 0), Drag = .4f, Size = new(.07f, .12f),
        Opacity = new(1, 1, .9f, 0), StartColor = new(1, .75f, .3f), EndColor = new(.9f, .3f, .08f)
    };
    private static readonly ParticleEffect Smoke = new()
    {
        Capacity = 48, Rate = 16, Lifetime = new(1.6f, 2.4f), Shape = ParticleShape.Disc, ShapeSize = new(.2f, 0, 0),
        Spread = .25f, Speed = new(.8f, 1.2f), Gravity = new(0, .4f, 0), Drag = .8f, Size = new(.5f, .8f),
        Opacity = new(0, .5f, .3f, 0), StartColor = new(.3f, .32f, .36f), EndColor = new(.45f, .47f, .5f)
    };

    private static PbrMaterial Glow(float r, float g, float b) => new(new(0, 0, 0, 1), 0, 1, new Vector3(r, g, b));

    private static Mesh Quad(float x0, float x1, float y0, float y1, PbrMaterial? material, Vector4? color = null, SurfaceMaps? maps = null)
    {
        Vertex Corner(float x, float y, float u, float v) => new(new(x, y, 0), Vector3.UnitZ, color ?? Vector4.One, new(u, v));
        return new Mesh([Corner(x0, y0, 0, 1), Corner(x1, y0, 1, 1), Corner(x1, y1, 1, 0), Corner(x0, y1, 0, 0)], [0, 1, 2, 0, 2, 3])
        {
            Material = material, Maps = maps, Uv1 = maps == null ? null : [new(0, 1), new(1, 1), new(1, 0), new(0, 0)]
        };
    }

    // A pointed leaf along a twig, cut from a 32 x 32 mask.
    private static Atlas LeafMask()
    {
        var pixels = new byte[32 * 32 * 4];
        for (int i = 0; i < 1024; i++)
        {
            float u = (i % 32 + .5f) / 32, v = (i / 32 + .5f) / 32;
            bool solid = MathF.Abs(v - .5f) < .42f * MathF.Sin(MathF.PI * u) || MathF.Abs(v - .5f) < .05f;
            pixels.AsSpan(4 * i, 4).Fill(255);
            pixels[4 * i + 3] = (byte)(solid ? 255 : 0);
        }
        return new Atlas(32, 32, pixels);
    }

    public static void Setup(string json)
    {
        _study = JsonSerializer.Deserialize(json, ProbeJson.Default.Study)!;
        var random = new Random(266);
        float Between(float a, float b) => a + (b - a) * random.NextSingle();
        void Add(Mesh mesh, params Instance[] instances) => World.Batches.Add(new(mesh, instances) { Passes = RenderPass.Color });

        Add(Quad(-20, 20, -12, 12, Glow(.06f, .09f, .2f), maps: new SurfaceMaps(DoubleSided: true)),
            new Instance(Matrix4x4.CreateTranslation(0, 0, -3), Vector4.One));

        // Grass: blades three pixels wide at the root and thinner than a pixel towards the tip. The CPU bends them in place.
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int i = 0; i < 130; i++)
        {
            float x = Between(-6, -3.4f), z = Between(-.8f, .8f), tall = Between(1.2f, 2.6f), lean = Between(-.5f, .5f);
            var color = new Vector4(Between(.15f, .4f), Between(.5f, 1), Between(.1f, .25f), 1);
            for (int k = 0; k <= 4; k++)
            {
                float up = k / 4f;
                if (k < 4) foreach (uint n in new uint[] { 0, 1, 3, 0, 3, 2 }) indices.Add((uint)vertices.Count + n);
                foreach (int side in new[] { -1, 1 })
                    vertices.Add(new(new(x + lean * up * up + side * .06f * (1 - up), -3 + tall * up, z), Vector3.UnitZ, color, new(x, up)));
            }
        }
        _grassRest = [.. vertices];
        _grass = new Mesh([.. vertices], [.. indices]) { Material = new PbrMaterial(Vector4.One, 0, 1) };
        Add(_grass, new Instance(Matrix4x4.Identity, Vector4.One));

        // Leaves: each twig swings as one instance array that the game replaces every frame.
        var maps = new SurfaceMaps(BaseColor: new TextureMap(LeafMask(), MinFilter: Nearest, MagFilter: Nearest), Alpha: AlphaMode.Mask, DoubleSided: true);
        foreach (var color in new[] { Glow(.12f, .5f, .1f), Glow(.35f, .7f, .15f), Glow(.7f, .6f, .1f) })
        {
            var rest = Enumerable.Range(0, 26).Select(_ =>
                Matrix4x4.CreateScale(Between(.35f, .6f), Between(.1f, .2f), 1) * Matrix4x4.CreateRotationZ(Between(0, MathF.Tau)) *
                Matrix4x4.CreateTranslation(Between(-1.3f, 1.3f), Between(-2.6f, 0), Between(-.5f, .5f))).ToArray();
            Twigs.Add((World.Batches.Count, rest));
            Add(Quad(0, 1, -.5f, .5f, color, maps: maps), new Instance[rest.Length]);
        }

        _box = World.Batches.Count;
        Add(Quad(-.45f, .45f, -.45f, .45f, Glow(.9f, .35f, .08f), maps: new SurfaceMaps()), default(Instance));
        _pole = World.Batches.Count;
        Add(Quad(-1.1f, 1.1f, -.02f, .02f, Glow(.9f, .9f, .9f), maps: new SurfaceMaps(DoubleSided: true)), default(Instance));

        // The HUD in clip space at the output's size: a panel, lines one pixel wide and a checker of single pixels.
        int width = _study.Shots[0].Width, height = _study.Shots[0].Height;
        void Pixels(int x, int y, int w, int h, Vector4 color, float depth = .5f)
        {
            var mesh = Quad(2f * x / width - 1, 2f * (x + w) / width - 1, 1 - 2f * (y + h) / height, 1 - 2f * y / height, null, color);
            World.Batches.Add(new(mesh, [new(Matrix4x4.CreateTranslation(0, 0, depth), Vector4.One)]) { Passes = RenderPass.Overlay });
        }
        Pixels(8, height - 24, 96, 16, new(.02f, .02f, .03f, 1));
        for (int i = 0; i < 20; i++) Pixels(12 + 2 * i, height - 20, 1, 8, new(1, .9f, .5f, 1));
        for (int i = 0; i < 64; i++) if ((i % 8 + i / 8) % 2 == 0) Pixels(60 + i % 8, height - 20 + i / 8, 1, 1, new(.4f, .9f, 1, 1));
        // One line lies right over the grass and the particles.
        Pixels(width / 8, height * 3 / 5, width / 2, 1, new(1, 1, 1, 1));
        _fixed = World.Batches.Count;
    }

    private static Report Describe(Shot s, Matrix4x4 camera, int frame, string? reason, bool upscaled, int renderWidth, int renderHeight)
    {
        Area Box(string name, float x0, float x1, float y0, float y1)
        {
            int X(float x)
            {
                var clip = Vector4.Transform(new Vector4(x, 0, 0, 1), camera);
                return Math.Clamp((int)MathF.Round((clip.X / clip.W * .5f + .5f) * s.Width), 0, s.Width);
            }
            int Y(float y)
            {
                var clip = Vector4.Transform(new Vector4(0, y, 0, 1), camera);
                return Math.Clamp((int)MathF.Round((.5f - clip.Y / clip.W * .5f) * s.Height), 0, s.Height);
            }
            return new(name, X(x0), Y(y1), X(x1), Y(y0));
        }
        return new(frame, reason, upscaled, renderWidth, renderHeight,
            [Box("grass", -6.2f, -3.2f, -2.6f, .2f), Box("leaves", -4.6f, -1.3f, .4f, 3.6f),
                Box("particles", -1.2f, 2.2f, -2.6f, 2.4f), Box("silhouettes", 2.5f, 6.2f, -2.4f, 3)]);
    }

    private static Matrix4x4 Camera(Shot s)
    {
        float time = s.Time / 60f;
        // The second shot stands elsewhere, so that the picture before the cut has nothing in common with it.
        var eye = s.Cut == 0 ? new Vector3(.5f * MathF.Sin(2.6f * time), .15f * MathF.Sin(1.9f * time), 10)
            : new Vector3(-1.2f + .5f * MathF.Sin(2.6f * time), .5f, 9);
        World.Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, Sun, 30, 1024), new(eye, time), new(Sun, 1.2f), default, default);
        return Matrix4x4.CreateLookAt(eye, eye - Vector3.UnitZ, Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(45 * MathF.PI / 180, (float)s.Width / s.Height, .1f, 50);
    }

    private static Scene Frame(Shot s)
    {
        float time = s.Time / 60f;
        World.Temporal = s.Feedback is { } feedback ? new TemporalAntialiasing(feedback) { Upscale = s.Upscale } : null;
        World.CameraShot = s.Cut;
        World.ViewProjection = Camera(s);
        for (int i = 0; i < _grassRest.Length; i++)
        {
            // The texture coordinates hold the blade's place and the height along it.
            var (place, up) = (_grassRest[i].UV.X, _grassRest[i].UV.Y);
            float bend = .32f * up * up * (MathF.Sin(2.4f * time + .8f * place) + .35f * MathF.Sin(7 * time + 3 * place));
            _grass.Vertices[i] = _grassRest[i] with { Position = _grassRest[i].Position + new Vector3(bend, 0, 0) };
        }
        _grass.MarkVerticesChanged();
        for (int i = 0; i < Twigs.Count; i++)
        {
            var (batch, rest) = Twigs[i];
            var swing = Matrix4x4.CreateRotationZ(.16f * MathF.Sin(3.1f * time + 1.3f * i)) * Matrix4x4.CreateTranslation(-3, 3.2f, .1f * i);
            World.Batches[batch] = World.Batches[batch] with { Instances = [.. rest.Select(m => new Instance(m * swing, Vector4.One))] };
        }
        World.Batches[_box] = World.Batches[_box] with { Instances = [new(Matrix4x4.CreateTranslation(3.3f, 1.6f * MathF.Sin(4 * time), 0), Vector4.One)] };
        World.Batches[_pole] = World.Batches[_pole] with { Instances = [new(Matrix4x4.CreateRotationZ(2.2f * time) * Matrix4x4.CreateTranslation(5, .2f, 0), Vector4.One)] };
        World.Batches.RemoveRange(_fixed, World.Batches.Count - _fixed);
        // New emitters every frame, so that the particles of a tick do not depend on the frames drawn before it.
        foreach (var emitter in new ParticleEmitter[]
            { new(Smoke, 7, new(1.1f, -2, 0), 0) { Wind = Wind }, new(Sparks, 8, new(-.1f, -2.2f, .3f), 0) { Wind = Wind } })
        {
            emitter.Advance(time);
            emitter.Draw(World);
        }
        return World;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Load(string json) => Setup(json);

    [JSExport]
    public static string Draw(int index)
    {
        var shot = _study.Shots[index];
        var resolution = new ResolutionSettings(null, shot.Scale, shot.Scale);
        if (Renderer.Resolution != resolution) Renderer.Resolution = resolution;
        if (shot.Reset) Renderer.ResetHistory();
        Renderer.Render(Frame(shot));
        var host = Renderer.Host;
        return JsonSerializer.Serialize(Describe(shot, World.ViewProjection, host.TemporalFrame, host.TemporalResetReason,
            host.TemporalUpscalingActive, host.RenderWidth, host.RenderHeight), ProbeJson.Default.Report);
    }
#else
    public static void Main(string[] args)
    {
        Setup(Console.In.ReadToEnd());
        var first = _study.Shots[0];
        using var host = new NativeHost(first.Width, first.Height, true, "Upscaling", "review");
        for (int i = 0; i < _study.Shots.Length; i++)
        {
            var shot = _study.Shots[i];
            host.Resize(shot.Width, shot.Height);
            var resolution = new ResolutionSettings(null, shot.Scale, shot.Scale);
            if (host.Resolution != resolution) host.Resolution = resolution;
            if (shot.Reset) host.ResetHistory();
            host.Draw(Frame(shot), shot.Capture ? $"{i}.png" : null);
            Console.WriteLine(JsonSerializer.Serialize(Describe(shot, World.ViewProjection, host.TemporalFrame, host.TemporalResetReason,
                host.TemporalUpscalingActive, host.RenderWidth, host.RenderHeight), ProbeJson.Default.Report));
        }
    }
#endif
}
