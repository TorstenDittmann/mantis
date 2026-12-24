using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Draws the run on a table in a bright studio.</summary>
internal sealed class View
{
    private static readonly Vector3 Sun = Vector3.Normalize(new(-.55f, 1, .62f));
    private static readonly Vector4[] Paints =
    [
        new(.78f, .03f, .03f, 1), new(.95f, .26f, .02f, 1), new(.95f, .62f, .03f, 1), new(.05f, .45f, .08f, 1),
        new(.02f, .5f, .5f, 1), new(.03f, .12f, .75f, 1), new(.32f, .05f, .6f, 1), new(.85f, .85f, .82f, 1),
    ];

    private readonly Scene _scene = new()
    {
        ClearColor = new(.1f, .17f, .2f, 1), HdrExposure = -.95f, Bloom = new(1.3f, .25f, .7f, .5f), Grading = new(Contrast: 1.06f, Saturation: 1.08f),
        AmbientOcclusion = new(.35f, 1.2f), SunShadows = new() { Cascades = 3, Distance = 26, Softness = .03f, CasterReach = 20, Resolution = 2048 }
    };
    private readonly DynamicInstances _marbles = new(ProjectGame.Marbles), _gate = new(1);

    public View()
    {
        _scene.Environment = new(Studio(), Intensity: .55f);
        // A floor that bends up into the wall behind, as in a photo studio.
        var paper = new PbrMaterial(new(.07f, .16f, .19f, 1), 0, .95f);
        Still(Solid.Plane(60, 26).With(paper), CreateTranslation(0, -.42f, 8));
        Still(Solid.Extrude(Outline.Band(6, 6.2f, 180, 90, 48), 60).With(paper), CreateRotationY(-PI / 2) * CreateTranslation(0, 5.58f, -5));
        Still(Solid.Plane(60, 20).With(paper), CreateRotationX(PI / 2) * CreateTranslation(0, 15.58f, -11));
        foreach (var piece in Track.Pieces)
        {
            var mesh = piece.Solid.With(Of(piece.Finish));
            _scene.Batches.Add(new(mesh, [new(piece.Place, Vector4.One)]) { Passes = piece.Finish == Finish.Glass ? RenderPass.Transparent : RenderPass.Both });
        }
        var font = Assets.Load(typeof(ProjectGame).Assembly).Font("sign");
        Still(Solid.Text("MARBLE RUN", font, .85f, .24f, centered: true, curveSteps: 8).With(Of(Finish.Red)), CreateTranslation(-.4f, .02f, 2.35f));
        var ball = Solid.Sphere(Track.Marble, 48, 24).Mesh;
        _scene.Batches.Add(_marbles.Bind(new Mesh(Swirl(ball.Vertices), ball.Indices) { Material = new(Vector4.One, 0, .06f) }));
        _scene.Batches.Add(_gate.Bind(Solid.RoundedBox(new(.04f, .6f, .5f), .015f).With(Of(Finish.Walnut))));

        void Still(Mesh mesh, Matrix4x4 place) => _scene.Batches.Add(new(mesh, [new(place, Vector4.One)]));
    }

    private static PbrMaterial Of(Finish finish) => finish switch
    {
        Finish.Red => new(new(.72f, .055f, .035f, 1), 0, .3f),
        Finish.Yellow => new(new(.9f, .47f, .03f, 1), 0, .32f),
        Finish.Blue => new(new(.03f, .2f, .56f, 1), 0, .3f),
        Finish.Green => new(new(.06f, .36f, .2f, 1), 0, .28f),
        Finish.Oak => new(new(.6f, .39f, .2f, 1), 0, .55f),
        Finish.Walnut => new(new(.2f, .095f, .045f, 1), 0, .45f),
        Finish.Glass => new(new(.75f, .92f, .95f, .22f), 0, .05f),
        _ => new(new(.72f, .7f, .66f, 1), 0, .8f),
    };

    // White ribbons that wind around the marble, so that its rolling shows.
    private static Vertex[] Swirl(ReadOnlySpan<Vertex> source)
    {
        var vertices = source.ToArray();
        for (int i = 0; i < vertices.Length; i++)
        {
            var n = vertices[i].Normal;
            float wave = Sin(Atan2(n.Z, n.X) * 3 + n.Y * 4);
            float white = Math.Clamp((wave - .55f) * 5, 0, 1);
            // The instance color multiplies this one, so the ribbon is brighter than the glass.
            vertices[i] = vertices[i] with { Color = Vector4.Lerp(new(.75f, .75f, .75f, 1), new(2.2f, 2.2f, 2.2f, 1), white) };
        }
        return vertices;
    }

    /// <summary>A pale room with one large window behind the camera and a strip light above.</summary>
    private static EnvironmentMap Studio()
    {
        const int width = 128, height = 64;
        var room = new Vector3[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float around = (x + .5f) / width, down = (y + .5f) / height;
                var c = Vector3.Lerp(new(.78f, .84f, .9f), new(.42f, .38f, .34f), down);
                if (around is > .66f and < .86f && down is > .16f and < .42f) c = new(4.2f, 4, 3.7f);
                if (around is > .1f and < .5f && down is > .08f and < .15f) c = new(3, 3.1f, 3.4f);
                room[y * width + x] = c;
            }
        return EnvironmentMap.Bake(width, height, room, size: 48, samples: 64);
    }

    public Scene Draw(ProjectGame game, float aspect, float yaw, float blend)
    {
        var (focus, near) = game.Watch(blend);
        near = near * near * (3 - 2 * near);
        // Stay in front of the table, a little above what the camera looks at.
        var target = Vector3.Lerp(new(0, 2.5f, 0), focus, near);
        var close = new Vector3(focus.X * .72f, focus.Y + 2.5f, focus.Z + 4.7f);
        var eye = Vector3.Lerp(new(1.2f, 5.6f, 12.4f), close, near);
        // The viewer can walk around the table, but not behind the backdrop. A tall screen needs more distance for the same width.
        eye = target + Vector3.TransformNormal(eye - target, CreateRotationY(Math.Clamp(yaw, -1.2f, 1.2f))) * Max(1, 1.5f / aspect);
        _scene.ViewProjection = new CameraPose(eye, target, .72f).ViewProjection(aspect, .2f, 90);
        _scene.Lighting = new(Lighting.DirectionalShadow(Vector3.UnitY * 2, Sun, 14), new(eye, 0), new(Sun, 2.3f), default, default);
        for (int i = 0; i < ProjectGame.Marbles; i++) _marbles[i] = new(game.Marble(i, blend).Matrix, Paints[i]);
        var gate = Track.Path[0].At(Track.Gate).Position;
        _gate[0] = new(CreateTranslation(gate + Vector3.UnitY * (game.Open ? .5f : .06f)), Vector4.One);
        _scene.SortTransparent(eye);
        return _scene;
    }
}
