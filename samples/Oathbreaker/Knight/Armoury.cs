using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>A dark room with soft boxes, as a portrait photographer would light polished steel.</summary>
internal sealed class Armoury
{
    public const int Shots = 6, ShotTicks = 240;
    private readonly Scene _scene = new() { HdrExposure = .1f };
    private readonly EnvironmentMap _room = Room();

    public Armoury()
    {
        var assets = Assets.Load(typeof(ProjectGame).Assembly);
        var plate = assets.Surface("plate");
        var grain = new TextureMap(Grain.Bake(1024, 5), Anisotropy: 8);
        var steel = plate.CreateMaterial(new PbrMaterial(Vector4.One, 1, .3f)).With("grain", grain);
        var brass = steel.With("bare", new Vector4(.62f, .40f, .17f, .32f)).With("patina", new Vector4(.075f, .058f, .036f, .8f)).With("wear", new Vector4(1, .05f, 0, 0));
        var band = assets.Surface("band").CreateMaterial(new PbrMaterial(Vector4.One, 1, .3f)).With("grain", grain)
            .With("oath", new TextureMap(Inscription.Bake(160), WrapS: 33071, WrapT: 33071, Anisotropy: 8));
        foreach (var part in assets.Scene("armour").Primitives)
            _scene.Add(part.MeshName.StartsWith("band") ? new Mesh(part.Mesh.Vertices, part.Mesh.Indices) { Shading = band }
                : part.MeshName.StartsWith("cloth") ? new Mesh([.. part.Mesh.Vertices.Select(v => v with { Color = Vector4.One })], part.Mesh.Indices) { Material = new PbrMaterial(new(.006f, .006f, .006f, 1), 0, .95f) }
                : Dressed(part.Mesh, part.MeshName.StartsWith("brass") ? brass : steel), Identity, Vector4.One);
        // A dark hall around the bench.
        var hall = Geometry.Cube;
        _scene.Add(new Mesh(hall.Vertices, hall.Indices) { Shading = assets.Surface("wall").CreateMaterial(new PbrMaterial(Vector4.One, 0, .8f)) },
            [new(CreateScale(16, 12, .2f) * CreateTranslation(0, 2, -6), Vector4.One), new(CreateScale(.2f, 12, 16) * CreateTranslation(-6, 2, 0), Vector4.One),
             new(CreateScale(.2f, 12, 16) * CreateTranslation(6, 2, 0), Vector4.One), new(CreateScale(16, 12, .2f) * CreateTranslation(0, 2, 6), Vector4.One)]);
    }

    /// <summary>Hand the shader the point on the unposed armour, which its color cannot hold in a file.</summary>
    public static Mesh Dressed(Mesh source, ShaderMaterial material) => new([.. source.Vertices.Select(v => v with
    {
        Color = new(v.Position, MathF.Round(v.Color.W * 255)), UV = new(v.Color.X, v.Color.Y)
    })], source.Indices) { Shading = material };

    public Scene Draw(float tick, float aspect)
    {
        int shot = Math.Clamp((int)(tick / ShotTicks), 0, Shots - 1); float t = tick / ShotTicks - shot;
        var (yaw, height, distance, focus, field) = shot switch
        {
            0 => (.62f, 1.76f, .98f, new Vector3(0, 1.715f, 0), 28f),
            1 => (0f, 1.74f, 1.05f, new Vector3(0, 1.71f, 0), 27f),
            2 => (1.57f, 1.76f, 1.05f, new Vector3(0, 1.71f, 0), 27f),
            3 => (.80f, 1.80f, .50f, new Vector3(.05f, 1.755f, .06f), 24f),
            4 => (2.5f, 1.86f, 1.05f, new Vector3(0, 1.71f, 0), 27f),
            _ => (.35f, 1.62f, .60f, new Vector3(.02f, 1.62f, .06f), 26f),
        };
        yaw += .10f * (t - .5f);
        var eye = new Vector3(focus.X + distance * Sin(yaw), height, focus.Z + distance * Cos(yaw));
        var sun = Vector3.Normalize(new(-.75f, .8f, .72f));
        _scene.ViewProjection = new CameraPose(eye, focus, field * PI / 180).ViewProjection(aspect, .05f, 30);
        _scene.Lighting = new(Lighting.DirectionalShadow(focus, sun, 1.2f), new(eye, tick / 60), new(sun, 1), default, default);
        _scene.SunLight = new(2.2f, 2.0f, 1.75f);
        _scene.Environment = new EnvironmentLighting(_room, 0, 1);
        return _scene;
    }

    internal static EnvironmentMap Room()
    {
        const int width = 512, height = 256;
        // Longitude 0 is +X and a quarter turn is +Z, where the camera stands.
        (float Longitude, float Latitude, float Width, float Height, float Soft, Vector3 Light)[] boxes =
        [
            (2.35f, .55f, .42f, .34f, .10f, new(6.6f, 6.2f, 5.6f)),    // Key, high on the left.
            (-.25f, .22f, .10f, .85f, .05f, new(5.2f, 6.6f, 8.6f)),    // Cold strip on the right.
            (-1.9f, .75f, .75f, .16f, .10f, new(5.0f, 5.6f, 6.6f)),    // Rim from behind.
            (.9f, 1.25f, 1.6f, .14f, .14f, new(1.6f, 1.7f, 1.9f)),     // Ceiling.
            (3.05f, -.15f, .06f, .55f, .05f, new(3.4f, 2.5f, 1.6f)),   // Warm edge.
            (1.4f, -.75f, .9f, .22f, .25f, new(.42f, .30f, .20f)),     // Floor bounce.
        ];
        var pixels = new Vector3[width * height];
        Parallel.For(0, height, y =>
        {
            for (int x = 0; x < width; x++)
            {
                float longitude = ((x + .5f) / width - .5f) * Tau, latitude = (.5f - (y + .5f) / height) * PI;
                var light = Vector3.Lerp(new(.020f, .019f, .018f), new(.045f, .052f, .066f), .5f + .5f * Sin(latitude));
                foreach (var box in boxes)
                {
                    float turn = Abs(longitude - box.Longitude); turn = Min(turn, Tau - turn);
                    float d = Max(turn - box.Width, Abs(latitude - box.Latitude) - box.Height);
                    float k = Math.Clamp(.5f - d / box.Soft, 0, 1); light += box.Light * (k * k * (3 - 2 * k));
                }
                pixels[y * width + x] = light;
            }
        });
        return EnvironmentMap.Bake(width, height, pixels, size: 128, samples: 64);
    }
}
