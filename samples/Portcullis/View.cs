using System.Numerics;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Draws the wall, the gate and the traveller under a moon and two fires.</summary>
internal sealed class View
{
    private static readonly Vector3 Moon = Vector3.Normalize(new(.5f, .7f, .55f));
    private static readonly VisualEffect Fire = EffectLibrary.Fire(.7f, shadows: true).Brighten(1.3f);
    // The braziers light the whole forecourt.
    private static readonly VisualEffect Flame = Fire with { Light = Fire.Light! with { Intensity = Fire.Light.Intensity * 3, Range = 14 } };
    private readonly SkinPose _pose = ProjectGame.Model.CreatePose();
    private readonly Mesh _stone = Paint(.9f, 0), _iron = Paint(.45f, .8f);
    private readonly Instance[] _wall = Wall(), _bars = new Instance[13];
    private readonly VisualEmitter?[] _fires = new VisualEmitter?[2];
    private readonly TimelineEffects _effects = new(Cutscene.Effects);

    private static Mesh Paint(float roughness, float metal) =>
        new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(Vector4.One, metal, roughness) };

    public Scene Draw(ProjectGame game, float blend, float aspect)
    {
        float seconds = (float)(game.Moment(blend) / 60);
        var (position, yaw) = game.Body(blend);
        var scene = new Scene
        {
            ClearColor = new(.004f, .007f, .018f, 1),
            Lighting = new(Lighting.DirectionalShadow(new(0, 1, 0), Moon, 16), new(Vector3.Zero, seconds), new(Moon, .22f), default, default),
            HdrExposure = .55f,
            Bloom = new Bloom(Threshold: 1.1f, Intensity: .3f),
        };
        var eye = game.Camera.Apply(scene, aspect, blend).Eye;
        scene.Batches.Add(new(_stone, _wall));

        float height = game.GateHeight(blend);
        var iron = new Vector4(.16f, .15f, .15f, 1);
        for (int i = 0; i < 9; i++)
            _bars[i] = new(CreateScale(.08f, 3, .08f) * CreateTranslation(-1.4f + .35f * i, 1.5f + height, ProjectGame.WallZ), iron);
        for (int i = 0; i < 4; i++)
            _bars[9 + i] = new(CreateScale(3, .07f, .06f) * CreateTranslation(0, .4f + .75f * i + height, ProjectGame.WallZ), iron);
        // The scene keeps what it is given until the host has drawn it.
        scene.Batches.Add(new(_iron, [.. _bars]));

        game.Pose(_pose, blend);
        _pose.AddTo(scene, CreateRotationY(yaw) * CreateTranslation(position), Vector4.One);

        var lights = new List<LocalLight>();
        for (int i = 0; i < _fires.Length; i++)
        {
            if (game.LitAt(i) < 0)
            {
                _fires[i] = null;
                continue;
            }
            float start = game.LitAt(i) / 60f;
            if (_fires[i]?.Start != start) _fires[i] = new(Flame, (uint)i + 1, ProjectGame.Brazier(i), start);
            _fires[i]!.Advance(MathF.Max(start, seconds));
            _fires[i]!.Draw(scene);
            if (_fires[i]!.Light() is { } light) lights.Add(light);
        }
        _effects.Draw(scene, game.Playback, blend, lights);
        scene.SortTransparent(eye);
        scene.LocalLights = [.. lights];
        return scene;
    }

    private static Instance[] Wall()
    {
        var items = new List<Instance>();
        void Box(Vector3 center, Vector3 size, float tone, Vector3? tint = null) =>
            items.Add(new(CreateScale(size) * CreateTranslation(center), new((tint ?? new(.42f, .4f, .38f)) * tone, 1)));
        const float z = ProjectGame.WallZ;
        Box(new(0, -.25f, -4), new(60, .5f, 60), .5f, new(.36f, .37f, .33f));
        for (int i = 0; i < 9; i++) Box(new(0, .012f, 10 - 2.6f * i), new(2.4f + .3f * (i % 2), .025f, 2.3f), .75f + .08f * (i * 5 % 4));
        // Courses of stone on both sides of the gateway, with a lintel and merlons above it.
        for (int side = -1; side <= 1; side += 2)
        for (int row = 0; row < 7; row++)
        for (int i = 0; i < 6; i++)
            Box(new(side * (2.3f + 1.6f * i + (row % 2) * .1f), .35f + .7f * row, z), new(1.57f, .67f, .8f), .8f + .05f * ((i * 7 + row * 3 + side) % 5));
        Box(new(0, 4.5f, z), new(3.2f, 2.8f, .9f), .95f);
        for (int i = -7; i <= 7; i++) Box(new(1.3f * i, i is > -2 and < 2 ? 6.2f : 5.2f, z), new(.7f, .6f, .8f), .85f);
        for (int i = 0; i < 2; i++)
        {
            var at = ProjectGame.Brazier(i);
            Box(at with { Y = .5f }, new(.22f, 1, .22f), .5f);
            Box(at with { Y = 1.03f }, new(.62f, .16f, .62f), .35f);
        }
        return [.. items];
    }
}
