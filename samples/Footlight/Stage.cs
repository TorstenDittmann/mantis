using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>A velvet curtain, a warm lamp, a cool window and the subtitles.</summary>
internal sealed class Stage
{
    private static readonly Vector3 Sun = Vector3.Normalize(new Vector3(.42f, .5f, .95f));
    private readonly Scene _scene = new() { ClearColor = new(.02f, .02f, .025f, 1) };
    private readonly Hud _hud = new(640, 360);
    private readonly TextStyle _words;
    private readonly int _fixed;

    /// <summary>The compute pass blends the shapes. The CPU computes only joints and weights.</summary>
    public SkinPose Pose { get; }

    public Stage(SkinnedModel rig)
    {
        Pose = rig.CreatePose(SkinningMode.Gpu);
        var face = new Typeface(new FontFamily(Assets.Load(typeof(ProjectGame).Assembly).Font("ui")));
        _words = new(face, 15) { Color = new(1, .96f, .88f, 1), Weight = 500, Align = TextAlign.Center };
        _scene.Add(Curtain(), Matrix4x4.Identity, Vector4.One);
        _fixed = _scene.Batches.Count;
        _scene.SunLight = new Vector3(1.9f, 1.6f, 1.25f);
        _scene.Environment = new(Room(), 0, .55f);
        _scene.LocalLights =
        [
            LocalLight.Spot(new(-.75f, 1.75f, -.35f), new Vector3(.5f, .85f, 1.3f) * .9f, 3, new(.75f, -.3f, .4f), .35f, .5f, shadows: true),
            LocalLight.Point(new(.25f, .95f, .55f), new Vector3(1, .55f, .25f) * .12f, 2)
        ];
        _scene.AmbientOcclusion = new() { Radius = .04f };
        _scene.Temporal = new();
        _scene.HdrExposure = 0;
    }

    public Scene Draw(CameraPose camera, float aspect, float seconds, int shot, string? words)
    {
        _scene.Batches.RemoveRange(_fixed, _scene.Batches.Count - _fixed);
        _scene.CameraShot = shot;
        _scene.ViewProjection = camera.ViewProjection(aspect, .05f, 12);
        _scene.Lighting = new(Lighting.DirectionalShadow(new(0, 1.4f, 0), Sun, .75f), new(camera.Eye, seconds), new(Sun, 1), default, default);
        Pose.AddTo(_scene, Matrix4x4.Identity, Vector4.One);
        _scene.DepthOfField = new(Vector3.Distance(camera.Eye, new(0, 1.45f, .08f)), .12f, .006f);
        _hud.Begin(aspect);
        if (words != null) _hud.Text(0, _hud.Height - 38, words, _words, _hud.Width);
        _hud.AppendTo(_scene);
        return _scene;
    }

    private static Mesh Curtain()
    {
        const int Columns = 480, Rows = 2;
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        float Fold(float x) => -1.1f + .05f * Sin(x * 23) + .02f * Sin(x * 41 + 1);
        for (int r = 0; r <= Rows; r++)
        for (int k = 0; k <= Columns; k++)
        {
            float x = (k / (float)Columns - .5f) * 5, slope = (Fold(x + .001f) - Fold(x - .001f)) / .002f;
            vertices.Add(new(new(x, r * 1.5f, Fold(x)), Vector3.Normalize(new(-slope, 0, 1)), new(.012f, .05f, .052f, 1), default));
            if (r == Rows || k == Columns) continue;
            uint a = (uint)(r * (Columns + 1) + k), b = a + Columns + 1;
            indices.AddRange([a, a + 1, b, a + 1, b + 1, b]);
        }
        return new([.. vertices], [.. indices]) { Material = new(Vector4.One, 0, .9f) };
    }

    // A dim room with a warm lamp in front and a pale window behind, for the shine of the eyes.
    private static EnvironmentMap Room()
    {
        const int Width = 64, Height = 32;
        var pixels = new Vector3[Width * Height];
        for (int y = 0; y < Height; y++)
        for (int x = 0; x < Width; x++)
        {
            float around = (x + .5f) / Width * Tau - PI, up = PI / 2 - (y + .5f) / Height * PI;
            var d = new Vector3(Cos(up) * Cos(around), Sin(up), Cos(up) * Sin(around));
            float Glow(Vector3 at, float tight) => Exp(tight * (Vector3.Dot(d, Vector3.Normalize(at)) - 1));
            pixels[y * Width + x] = Vector3.Lerp(new(.16f, .12f, .1f), new(.3f, .3f, .34f), .5f + .5f * d.Y)
                + new Vector3(5, 3.9f, 2.8f) * Glow(new(.6f, .5f, .8f), 30) + new Vector3(1.1f, 1.7f, 2.4f) * Glow(new(-.9f, .5f, .1f), 14);
        }
        return EnvironmentMap.Bake(Width, Height, pixels, size: 32, samples: 64);
    }
}
