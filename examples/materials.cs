// Stone, wood and worn metal made in code: color, height and roughness from noise, baked into textures with normals.
// Nothing is loaded from a file. Copy Texture and one of the three functions, then change the numbers until it looks right.
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

public sealed class ProjectGame : CommandGame
{
    /// <summary>One point of a surface. Height is in texture widths and becomes the normal.</summary>
    private readonly record struct Look(Vector3 Color, float Height, float Roughness, float Metal = 0, float Shade = 1);

    public override string Title => "Materials";
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick == 300;
    public override Replay<PlayerCommand> CommandReplay { get; } = new([new(300, default)]);
    protected override void OnReset() { }
    protected override void OnCommand(PlayerCommand input) { }
    public override JsonObject State => new() { ["wall"] = new JsonObject { ["materials"] = 3 } };

    // Every pattern repeats after one texture, so it takes noise with a period.
    private static float Noise(float u, float v, int cells, uint seed) => SeededNoise.Value(new Vector2(u, v) * cells, seed, cells);
    private static float Rough(float u, float v, int cells, uint seed) =>
        .53f * Noise(u, v, cells, seed) + .27f * Noise(u, v, cells * 2, seed + 1) + .13f * Noise(u, v, cells * 4, seed + 2) + .07f * Noise(u, v, cells * 8, seed + 3);
    private static float Step(float from, float to, float n) => Easing.Smooth(Math.Clamp((n - from) / (to - from), 0, 1));

    // Courses of blocks, each with a tone, a tilt and chipped edges of its own, and moss in the joints.
    private static Look Stone(float u, float v)
    {
        const int Rows = 6, Columns = 4;
        int row = (int)(v * Rows);
        float x = u * Columns + row % 2 * .5f, y = v * Rows;
        int block = (int)x % Columns;
        float left = x - MathF.Floor(x), down = y - row, grain = Rough(u, v, 12, 3), own = SeededNoise.At(block, row, 0, 9);
        float edge = MathF.Min(MathF.Min(left, 1 - left) * 1.5f, MathF.Min(down, 1 - down)) - .05f * grain;
        float face = Step(.015f, .09f, edge), moss = Step(.52f, .7f, Rough(u, v, 5, 40) + .25f * (1 - face));
        var stone = new Vector3(.25f, .235f, .21f) * (.55f + .5f * own + .55f * grain);
        var color = Vector3.Lerp(new(.075f, .07f, .06f), stone, face);
        color = Vector3.Lerp(color, new Vector3(.055f, .085f, .025f) * (.6f + grain), moss);
        float height = .022f * face * (.75f + .25f * own + .1f * (left - .5f) * (own - .5f)) + .008f * grain;
        return new(color, height, .72f + .25f * grain + .1f * moss, 0, .45f + .55f * face);
    }

    // Planks along U. Growth rings are stretched noise, and a few knots push them aside.
    private static Look Wood(float u, float v)
    {
        const int Planks = 5;
        int plank = (int)(v * Planks);
        float down = v * Planks - plank, own = SeededNoise.At(plank, 4), shifted = u + own;
        float knot = 0;
        for (int i = 0; i < 2; i++)
        {
            float x = shifted - MathF.Floor(shifted) - SeededNoise.At(plank, i, 1, 8), y = (down - .2f - .6f * SeededNoise.At(plank, i, 2, 8)) * .35f;
            knot += MathF.Exp(-(x * x + y * y) * 380);
        }
        float bend = Noise(shifted, v, 3, 5) * .25f + knot * .5f;
        float ring = .5f + .5f * MathF.Sin((down * 5 + bend * 6 + own * 9) * MathF.PI), fiber = SeededNoise.Value(new Vector2(shifted * 24, v * 260), 6, 0);
        float gap = Step(0, .035f, MathF.Min(down, 1 - down));
        var color = Vector3.Lerp(new(.095f, .042f, .016f), new(.27f, .145f, .06f), .25f * own + .45f * ring + .3f * fiber) * (1 - .65f * Math.Clamp(knot, 0, 1));
        return new(color * (.25f + .75f * gap), .012f * gap + .0016f * ring + .0022f * fiber, .5f + .25f * fiber + .15f * (1 - ring), 0, .4f + .6f * gap);
    }

    // Paint over steel over rust. Wear starts where the noise is high, and each layer is lower than the last.
    private static Look Metal(float u, float v)
    {
        float wear = Rough(u, v, 5, 60) + .12f * Rough(u, v, 32, 70), scratch = Step(.8f, .9f, SeededNoise.Value(new Vector2(u * 8 + v * 40, v * 170), 12, 0));
        float bare = MathF.Max(Step(.6f, .625f, wear), scratch * .8f), rust = Step(.66f, .74f, wear), grain = Rough(u, v, 40, 80);
        var color = Vector3.Lerp(new Vector3(.03f, .11f, .115f) * (.8f + .4f * grain), new(.46f, .44f, .41f), bare);
        color = Vector3.Lerp(color, Vector3.Lerp(new(.1f, .03f, .012f), new(.32f, .11f, .03f), grain), rust);
        return new(color, .0035f * (1 - bare) + .004f * rust * grain, .32f + .15f * grain + .1f * bare + .45f * rust, bare * (1 - rust));
    }

    /// <summary>Evaluate a surface for every texel: color, then occlusion, roughness and metal, then the slope of its height.</summary>
    private static SurfaceMaps Texture(Func<float, float, Look> look, int size = 512, float depth = 1)
    {
        var looks = new Look[size * size];
        Parallel.For(0, size, y => { for (int x = 0; x < size; x++) looks[y * size + x] = look((x + .5f) / size, (y + .5f) / size); });
        byte[] color = new byte[size * size * 4], surface = new byte[color.Length], normal = new byte[color.Length];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float High(int dx, int dy) => looks[(y + dy + size) % size * size + (x + dx + size) % size].Height;
                var at = looks[y * size + x];
                var slope = Vector3.Normalize(new((High(-1, 0) - High(1, 0)) * size * .5f * depth, (High(0, 1) - High(0, -1)) * size * .5f * depth, 1));
                int i = (y * size + x) * 4;
                // Colors are stored as sRGB, everything else as it is.
                Put(color, i, new(MathF.Pow(at.Color.X, 1 / 2.2f), MathF.Pow(at.Color.Y, 1 / 2.2f), MathF.Pow(at.Color.Z, 1 / 2.2f)));
                Put(surface, i, new(at.Shade, at.Roughness, at.Metal));
                Put(normal, i, slope * .5f + new Vector3(.5f));
            }
        TextureMap Map(byte[] pixels) => new(new Atlas(size, size, pixels), Anisotropy: 8);
        var packed = Map(surface);
        return new(Map(color), Map(normal), packed, packed);

        static void Put(byte[] pixels, int i, Vector3 value)
        {
            for (int c = 0; c < 3; c++) pixels[i + c] = (byte)Math.Clamp(value[c] * 255 + .5f, 0, 255);
            pixels[i + 3] = 255;
        }
    }

    // Boxes measure texture coordinates in world units. Repeat says how often a texture fits into one.
    private static Mesh Textured(Solid solid, SurfaceMaps maps, float repeat)
    {
        Vertex[] vertices = [.. solid.Mesh.Vertices.Select(v => v with { UV = v.UV * repeat })];
        return new(vertices, solid.Mesh.Indices) { Material = new(Vector4.One, 1, 1), Maps = maps, Uv1 = new Vector2[vertices.Length] };
    }

    // Made once, when the first picture needs them.
    private readonly Mesh _stone = Textured(Solid.Box(new(9, 3.6f, .5f)), Texture(Stone), .5f);
    private readonly Mesh _wood = Textured(Solid.Box(new(9, .2f, 7)), Texture(Wood), .6f);
    private readonly Mesh _metal = Textured(Solid.Cylinder(.42f, 1.15f, 48), Texture(Metal), 1);
    private readonly DaySky _sky = new();

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        float seconds = (float)TickAt(blend) / 60;
        var camera = new CameraPose(new(MathF.Sin(seconds * .3f) * 1.2f, 1.5f, 3.4f), new(0, 1, -.6f), .85f);
        var scene = new Scene { ViewProjection = camera.ViewProjection(aspect), SunShadows = new() { Distance = 20 }, AmbientOcclusion = new() };
        // Low light from the side brings out every bump.
        var sky = _sky.At(18.2);
        scene.Lighting = new(Lighting.DirectionalShadow(default, sky.LightDirection, 14), new(camera.Eye, seconds), new(0, 1, 0, 1), default, default);
        sky.Apply(scene);
        scene.LocalLights = [LocalLight.Point(new(-1.6f, 2.1f, .4f), new Vector3(9, 5, 2.2f) * 1.2f, 7, shadows: true)];
        scene.Batches.Add(new(_stone, [new(Matrix4x4.CreateTranslation(0, 1.8f, -1.6f), Vector4.One)]));
        scene.Batches.Add(new(_wood, [new(Matrix4x4.CreateTranslation(0, -.1f, 1), Vector4.One)]));
        scene.Batches.Add(new(_metal, [new(Matrix4x4.CreateRotationY(.4f) * Matrix4x4.CreateTranslation(.9f, .575f, -.3f), Vector4.One), new(Matrix4x4.CreateRotationY(2) * Matrix4x4.CreateTranslation(1.8f, .575f, -.75f), Vector4.One)]));
        return scene;
    }
}
