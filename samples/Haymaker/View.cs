using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Draws the yard, the fighter, the straw and what each effect is doing.</summary>
internal sealed class View
{
    internal static readonly Vector3 Brazier = new(2.1f, 1, -.6f);
    private static readonly Vector3 Moon = Vector3.Normalize(new(-.55f, .75f, .45f));
    private static readonly VisualEffect Flame = EffectLibrary.Fire(.55f, shadows: true).Brighten(1.2f);
    private static readonly VisualEffect Blaze = Flame with { Light = Flame.Light! with { Intensity = Flame.Light.Intensity * 3.2f, Range = 11 } };

    private readonly Mesh _box = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new(Vector4.One, 0, .85f) };
    private readonly Mesh _steel = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new(Vector4.One, .35f, .3f) };
    private readonly Mesh _lower = Roll(ProjectGame.Bottom, 0, ProjectGame.Cut, ProjectGame.Slope, 0);
    private readonly Mesh _upper = Roll(ProjectGame.Cut, ProjectGame.Slope, ProjectGame.Top, 0, (ProjectGame.Cut + ProjectGame.Top) / 2);
    private readonly SkinPose _pose;
    private readonly Instance[] _yard = Yard();
    private readonly Bone[] _bones, _local;
    private readonly Hud _hud = new();
    private VisualEmitter? _fire;
    private float _fireAt = -1;

    public View()
    {
        _pose = ProjectGame.Rig.CreatePose();
        _bones = [.. ProjectGame.Rig.Bones];
        _local = new Bone[_bones.Length];
    }

    /// <summary>A bundle of straw between two planes that slope along X, around the height <paramref name="middle"/>.</summary>
    private static Mesh Roll(float bottom, float bottomSlope, float top, float topSlope, float middle)
    {
        const int Sides = 72, Rows = 14;
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int row = 0; row <= Rows; row++)
            for (int i = 0; i <= Sides; i++)
            {
                float angle = Tau * i / Sides;
                // One stalk per side, each with its own colour and thickness.
                float stalk = SeededNoise.At(i % Sides, 7), r = ProjectGame.Radius * (.95f + .1f * stalk);
                var side = new Vector3(Cos(angle), 0, Sin(angle));
                float low = bottom + bottomSlope * side.X * r, high = top + topSlope * side.X * r, y = low + (high - low) * row / Rows;
                // Cords bind it at fixed heights.
                bool cord = Abs(y % .24f - .12f) < .016f;
                float grain = SeededNoise.Value(new Vector2(i % Sides * .7f, y * 9), 3);
                var color = cord ? new Vector3(.2f, .13f, .08f) : Vector3.Lerp(new(.5f, .37f, .15f), new(.9f, .76f, .42f), .55f * stalk + .45f * grain);
                vertices.Add(new(side * r * (cord ? .97f : 1) + new Vector3(0, y - middle, 0), side, new(color, 1), default));
            }
        for (uint row = 0; row < Rows; row++)
            for (uint i = 0; i < Sides; i++)
            {
                uint a = row * (Sides + 1) + i, b = a + 1, c = a + Sides + 1, d = c + 1;
                indices.AddRange([a, c, b, b, c, d]);
            }
        // Cut ends are pale and show the stalks.
        foreach (bool upper in new[] { false, true })
        {
            float at = upper ? top : bottom, slope = upper ? topSlope : bottomSlope;
            var normal = Vector3.Normalize(new(-slope, 1, 0)) * (upper ? 1 : -1);
            const int Rings = 5;
            uint first = (uint)vertices.Count;
            for (int ring = 0; ring <= Rings; ring++)
                for (int i = 0; i <= Sides; i++)
                {
                    float angle = Tau * i / Sides, r = ProjectGame.Radius * ring / Rings, x = Cos(angle) * r;
                    float tone = SeededNoise.Cells(new Vector2(x, Sin(angle) * r) * 90, 5).Nearest;
                    vertices.Add(new(new(x, at + slope * x - middle, Sin(angle) * r), normal,
                        new(Vector3.Lerp(new(.98f, .88f, .58f), new(.6f, .44f, .2f), Min(1, tone)), 1), default));
                }
            for (uint ring = 0; ring < Rings; ring++)
                for (uint i = 0; i < Sides; i++)
                {
                    uint a = first + ring * (Sides + 1) + i, b = a + 1, c = a + Sides + 1, d = c + 1;
                    indices.AddRange(upper ? [b, d, c] : [b, c, d]);
                    // The innermost ring starts at a point.
                    if (ring > 0) indices.AddRange(upper ? [a, b, c] : [a, c, b]);
                }
        }
        return new([.. vertices], [.. indices]) { Material = new(Vector4.One, 0, .8f) };
    }

    private static Instance[] Yard()
    {
        var items = new List<Instance>();
        void Box(Vector3 center, Vector3 size, Vector3 color) => items.Add(new(CreateScale(size) * CreateTranslation(center), new(color, 1)));
        Box(new(0, -.3f, 0), new(30, .5f, 30), new(.1f, .1f, .1f));
        // Flagstones with their own tone and height, and moss where the noise is high.
        for (int j = -9; j <= 9; j++)
            for (int i = -9; i <= 9; i++)
            {
                float tone = SeededNoise.At(i, j, 0, 21), moss = Easing.Smooth(SeededNoise.Fractal(new Vector2(i, j) * .3f, 3, 4) * 1.6f);
                var color = Vector3.Lerp(new Vector3(.3f, .29f, .28f) * (.75f + .5f * tone), new(.16f, .22f, .1f), moss * .6f);
                Box(new(i * .8f + (j & 1) * .4f, -.05f + .02f * SeededNoise.At(i, j, 1, 21), j * .8f), new(.77f, .1f, .77f), color);
            }
        for (int row = 0; row < 8; row++)
            for (int i = -10; i <= 10; i++)
                Box(new(4.6f, .22f + .44f * row, i * .9f + (row & 1) * .45f), new(.7f + .12f * SeededNoise.At(i, row, 2, 8), .42f, .87f),
                    new Vector3(.36f, .33f, .3f) * (.7f + .55f * SeededNoise.At(i, row, 3, 8)));
        Box(ProjectGame.Straw with { Y = .36f }, new(.13f, .74f, .13f), new(.24f, .15f, .08f));
        Box(ProjectGame.Straw with { Y = .04f }, new(.62f, .09f, .16f), new(.2f, .125f, .07f));
        Box(ProjectGame.Straw with { Y = .045f }, new(.16f, .09f, .62f), new(.2f, .125f, .07f));
        Box(Brazier with { Y = .45f }, new(.18f, .9f, .18f), new(.08f, .075f, .07f));
        Box(Brazier with { Y = .93f }, new(.52f, .14f, .52f), new(.1f, .085f, .07f));
        return [.. items];
    }

    public Scene Draw(ProjectGame game, float blend, float aspect)
    {
        // The fire burns in the world's time, so slow motion slows its flames as well.
        float seconds = (float)(game.World.TimeAt(blend) / 60);
        var scene = new Scene
        {
            ClearColor = new(.006f, .009f, .02f, 1),
            Lighting = new(Lighting.DirectionalShadow(new(.2f, .8f, .8f), Moon, 6), new(Vector3.Zero, seconds), new(Moon, .3f), default, default),
            HdrExposure = .5f,
            Bloom = new Bloom(Threshold: 1.1f, Intensity: .25f),
        };
        var eye = game.Aim(scene, aspect, blend).Eye;
        scene.Lighting = scene.Lighting!.Value with { EyeTime = new(eye, seconds) };
        scene.Batches.Add(new(_box, _yard));

        Swing.At(game.SwingAt(blend), game.Full, _bones, _local);
        _pose.SetLocal(_local);
        _pose.AddTo(scene, Identity, Vector4.One);
        var hand = _pose.BoneWorld(Mannequin.HandR);
        Matrix4x4 InHand(Vector3 center, Vector3 size) => CreateScale(size) * CreateTranslation(center) * hand;
        scene.Batches.Add(new(_steel,
        [
            new(InHand(new(0, 0, .1f + Swing.Blade / 2), new(.012f, .052f, Swing.Blade)), new(.75f, .78f, .82f, 1)),
            new(InHand(new(0, 0, .11f), new(.03f, .24f, .03f)), new(.5f, .4f, .2f, 1)),
            new(InHand(new(0, 0, -.18f), new(.05f, .05f, .05f)), new(.5f, .4f, .2f, 1)),
        ]));
        var stand = CreateTranslation(ProjectGame.Straw);
        var bend = CreateTranslation(0, -ProjectGame.Bottom, 0) * CreateRotationZ(-game.Bend(blend)) * CreateTranslation(0, ProjectGame.Bottom, 0) * stand;
        var dark = new List<Instance> { new(InHand(new(0, 0, -.04f), new(.032f, .036f, .27f)), new(.12f, .06f, .04f, 1)) };
        scene.Batches.Add(new(_lower, [new(bend, Vector4.One)]));
        var piece = game.Piece(blend);
        scene.Batches.Add(new(_upper, [new(CreateFromQuaternion(piece.Rotation) * CreateTranslation(piece.Position), Vector4.One)]));
        if (game.Full && game.Struck) Scatter(dark, game.StalkSeed, game.SinceCut(blend));
        scene.Batches.Add(new(_box, [.. dark]));

        if (_fire is null || seconds < _fireAt) _fire = new(Blaze, 5, Brazier, 0);
        _fireAt = seconds;
        _fire.Advance(seconds);
        _fire.Draw(scene);
        scene.SortTransparent(eye);
        if (_fire.Light() is { } light) scene.LocalLights = [light];
        Labels(scene, game, blend, aspect);
        return scene;
    }

    // Loose stalks. Each is a function of the cut's seed and the time since, so a seek draws the same ones.
    private static void Scatter(List<Instance> items, uint seed, float t)
    {
        var dice = new SeededRandom((int)seed);
        for (int i = 0; i < ProjectGame.StalkCount; i++)
        {
            var start = ProjectGame.Straw + new Vector3(0, ProjectGame.Cut, 0) + dice.InSphere() * .08f;
            var speed = new Vector3(1.1f, 1.3f, .35f) + dice.InSphere() * 1.5f;
            var axis = dice.Direction();
            float spin = dice.Range(-14, 14), length = dice.Range(.05f, .16f), drag = dice.Range(1.5f, 3.5f), tone = dice.Range(.6f, 1.1f);
            // Air slows it, and noise lets it flutter.
            float way = (1 - Exp(-drag * t)) / drag;
            var at = start + speed * way - new Vector3(0, 4.2f * (t - way) / drag, 0);
            at += new Vector3(SeededNoise.Gradient(t * 3, (uint)i), 0, SeededNoise.Gradient(t * 3, (uint)i + 500)) * .12f * Min(1, t * 2);
            bool down = at.Y < .02f;
            if (down) at.Y = .02f;
            items.Add(new(CreateScale(.006f, .006f, length) * CreateFromAxisAngle(axis, spin * Min(t, .9f)) * CreateTranslation(at), new(new Vector3(.86f, .7f, .36f) * tone, 1)));
        }
    }

    private void Labels(Scene scene, ProjectGame game, float blend, float aspect)
    {
        _hud.Begin(aspect);
        float x = 22, y = 20;
        _hud.Text(x, y, game.Full ? "WITH EVERY EFFECT" : "PLAIN", new Vector4(1, .93f, .8f, 1), 1.7f);
        if (game.Full)
        {
            float swing = (float)game.SwingAt(blend);
            (string Name, bool On)[] rows = [("Easing", swing is > 0 and < Swing.Length && !game.Fighter.Stopped), ("Hit stop", game.Struck && game.Fighter.Rate == 0),
                ("Slow motion", game.World.Slowed), ("Camera shake", !game.Shaking.Still), ("Spring", game.Wobbling), ("Random straw", game.Struck && game.SinceCut(blend) < 1.2f)];
            for (int i = 0; i < rows.Length; i++)
                _hud.Text(x, y + 20 + i * 10, rows[i].Name, rows[i].On ? new Vector4(1, .72f, .25f, 1) : new Vector4(.8f, .8f, .85f, .45f), 1);
        }
        _hud.AppendTo(scene);
    }
}
