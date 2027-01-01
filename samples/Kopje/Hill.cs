using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>The boulders, the sand around them and the light.</summary>
internal sealed class Hill
{
    private static readonly Assets Assets = Assets.Load(typeof(ProjectGame).Assembly);
    // Keep the light fixed over the whole dolly and its return, including when seeking.
    private readonly DaySky.Frame _afternoon = new DaySky(new()
    {
        Latitude = -29, DayOfYear = 80, North = .98f, Ground = new(.38f, .25f, .14f), Stars = 0
    }).At(15.85f, new SkyWeather(Haze: .35f));

    // Where each copy of the scan lies: place, height above the sand, turn, tilt and size. The camera visits the first one.
    // The scan has no underside, so every copy sinks into the sand or into the ones below it.
    private static readonly (float X, float Z, float Up, float Turn, float Tilt, float Size)[] Places =
    [
        (0, 2.6f, -.08f, .35f, .03f, 1), (-1.9f, -.2f, -.3f, 2.1f, -.05f, 2.4f), (1.9f, -.6f, -.3f, 3.9f, .06f, 2.3f),
        (-.2f, -2.4f, -.3f, 5.9f, .04f, 2.9f), (.1f, -1.2f, .75f, .5f, -.08f, 2.1f), (-1.3f, -1.7f, 1.15f, 3.6f, .1f, 1.7f),
        (.4f, -1.9f, 1.75f, 2.6f, .05f, 1.4f), (4.9f, 2.2f, -.08f, .8f, .04f, .9f), (-4.4f, 2.6f, -.08f, 5.7f, -.03f, .8f),
        (-6.3f, -2.4f, -.2f, 1.7f, .05f, 1.6f), (6.2f, -3.6f, -.2f, 4.9f, -.05f, 1.9f), (-10.5f, 2, -.12f, 3.3f, 0, 1.1f),
        (11, -1, -.12f, .2f, .05f, 1.2f), (2.3f, 4.1f, -.04f, 2.4f, .05f, .35f), (-1.7f, 3.8f, -.03f, 5.1f, .06f, .28f)
    ];

    private readonly ResidentScene _rocks = new();
    private readonly DetailStream _details = new() { Ahead = 6 };
    private readonly Mesh _sand = Sand();
    private readonly Hud _hud = new(640, 360);

    public static int SourceTriangles => Assets.Scan("boulder").Geometry.Parts.Sum(static p => p.Levels[0].Triangles) * Places.Length;

    public Hill()
    {
        var scan = Assets.Scan("boulder");
        scan.AddTo(_rocks, [.. Places.Select(p =>
        {
            // Slight variations of iron and dust across the pile. Keep the featured scan true to its source.
            float warmth = Sin(3.2f * p.Turn);
            var tint = p == Places[0] ? Vector4.One : new Vector4(.94f + .06f * warmth, .91f, .89f - .10f * warmth, 1);
            return new Instance(Matrix4x4.CreateScale(p.Size) * Matrix4x4.CreateRotationZ(p.Tilt)
                * Matrix4x4.CreateRotationY(p.Turn) * Matrix4x4.CreateTranslation(p.X, Dune(p.X, p.Z) + p.Up, p.Z), tint);
        })]);
    }

    public Scene Draw(float away, float near, float seconds, float aspect, bool wait)
    {
        _details.Wait = wait;
        var target = new Vector3(.1f, .5f, 2.95f) + new Vector3(0, 1.2f, -2) * (1 - near);
        float turn = float.Lerp(-.55f, .18f, near), lift = float.Lerp(.16f, .3f, near);
        var eye = target + new Vector3(Sin(turn) * Cos(lift), Sin(lift), Cos(turn) * Cos(lift)) * away;
        // Leave room either side of the hill on narrow screens, then settle on the same close-up.
        float field = float.Lerp(2 * Atan(Tan(.31f) * Math.Clamp(1.4f / aspect, 1, 2)), .62f, near);
        var sun = _afternoon.LightDirection;
        var scene = new Scene
        {
            ViewProjection = new CameraPose(eye, target, field).ViewProjection(aspect, .05f, 240),
            Lighting = new(Lighting.DirectionalShadow(target, sun, 40), new(eye, seconds), new(sun, 1), default, new(new(.72f, .67f, .57f), .005f)),
            SunShadows = new() { Cascades = 3, Distance = 70, LodTexelError = 1 },
            AmbientOcclusion = new(),
            Details = _details
        };
        _afternoon.Apply(scene, .26f);
        scene.Batches.Add(new(_sand, [new(Matrix4x4.Identity, Vector4.One)]));
        _rocks.AppendTo(scene);

        _hud.Begin(aspect);
        var tint = new Vector4(1, .98f, .92f, Math.Clamp(near * 4 - 2.6f, 0, 1));
        if (tint.W > 0)
            foreach (var (i, credit) in Assets.Credits.Index())
            {
                float y = _hud.Height - 22 - 12 * i;
                _hud.Text(17, y + 1, credit.ToString(), new Vector4(0, 0, 0, tint.W * .8f));
                _hud.Text(16, y, credit.ToString(), tint);
            }
        _hud.AppendTo(scene);
        return scene;
    }

    private static float Dune(float x, float z)
    {
        float low = Sin(x * .11f + 1) * Cos(z * .13f) + .5f * Sin(x * .31f - z * .22f);
        float radius = Sqrt(x * x + z * z);
        float ridges = Math.Clamp((radius - 35) / 65, 0, 1);
        return -.12f + low * .35f * Min(1, radius * radius / 900)
            + ridges * ridges * (2.8f + 1.4f * Sin(x * .08f + z * .09f) + Sin(x * .17f - z * .14f));
    }

    private static Mesh Sand()
    {
        const int Cells = 160;
        const float Size = 1.5f;
        var vertices = new Vertex[(Cells + 1) * (Cells + 1)];
        var indices = new uint[Cells * Cells * 6];
        for (int i = 0; i < vertices.Length; i++)
        {
            float x = (i % (Cells + 1) - Cells / 2) * Size, z = (i / (Cells + 1) - Cells / 2) * Size;
            var normal = Vector3.Normalize(new(Dune(x - .1f, z) - Dune(x + .1f, z), .2f, Dune(x, z - .1f) - Dune(x, z + .1f)));
            vertices[i] = new(new(x, Dune(x, z), z), normal, Vector4.One, new(x / 2.5f, z / 2.5f));
        }
        for (int i = 0, n = 0; i < Cells * Cells; i++)
        {
            uint a = (uint)(i / Cells * (Cells + 1) + i % Cells), b = a + 1, c = a + Cells + 1, d = c + 1;
            foreach (uint index in (ReadOnlySpan<uint>)[a, c, b, b, c, d]) indices[n++] = index;
        }
        return new(vertices, indices)
        {
            Material = new(new(.62f, .47f, .33f, 1), 0, .95f), Maps = new(new TextureMap(Grains(), Anisotropy: 8)), Uv1 = new Vector2[vertices.Length]
        };
    }

    // Speckles and small ripples, made here so that the scan is the only file.
    private static Atlas Grains()
    {
        const int Size = 512;
        var random = new Random(7);
        var pixels = new byte[Size * Size * 4];
        for (int i = 0; i < Size * Size; i++)
        {
            float x = i % Size / (float)Size * Tau, y = i / Size / (float)Size * Tau;
            float wave = 9 * y + 2 * x + 2.4f * Sin(x) + Sin(3 * x + y);
            float ripple = (Sin(wave) + .4f * Sin(2 * wave)) * (.034f + .018f * Sin(2 * y));
            float value = .84f + ripple + .02f * Sin(x * 2 + 2 * Sin(y)) + .23f * (random.NextSingle() - .5f);
            pixels[i * 4] = pixels[i * 4 + 1] = pixels[i * 4 + 2] = (byte)(Math.Clamp(value, 0, 1) * 255);
            pixels[i * 4 + 3] = 255;
        }
        return new(Size, Size, pixels);
    }
}
