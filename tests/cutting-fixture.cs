using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

// PHYS-08. One blade cuts a pillar, a figure and a melon, cuts them again, and a ball breaks the stones of a wall. Each tick
// publishes the digests of the world and of every piece. Halfway through, the pieces go through a save.
public sealed class ProjectGame : Game
{
    private const int Total = 420;
    private static readonly PbrMaterial Rind = new(new(.05f, .3f, .08f, 1), 0, .35f), Marble = new(new(.75f, .73f, .7f, 1), 0, .4f), Ground = new(new(.3f, .32f, .36f, 1), 0, .9f);
    private static readonly CutSurface Flesh = new(new PbrMaterial(new(.85f, .08f, .07f, 1), 0, .5f)), Rough = new(new PbrMaterial(new(.62f, .42f, .3f, 1), 0, .95f));
    private static readonly StructureDesign Wall = Stones();

    private RigidWorld _world = null!;
    private Breakables _solids = null!, _rubble = null!;
    private Structure _wall = null!;
    private Blade _blade = null!;
    private int _ball, _cuts, _breaks;
    private bool _same;
    private readonly BreakableMeshes _meshes = new(), _shards = new();
    private readonly Mesh[] _stones = [.. Wall.Pieces.Select(p => Geometry.Hull(p.Hull, Marble))];

    public override string Title => "Cutting";
    public override Replay<GameInput> Replay { get; } = new([new(Total, GameInput.None)]);
    public override bool IsComplete => Tick == Total;

    private static StructureDesign Stones()
    {
        var design = new StructureDesign().Ground(PhysicsBox.FromBounds(new(-20, -1, -20), new(20, 0, 20)));
        design.AddBlocks(PhysicsBox.FromBounds(new(3, 0, -.25f), new(6, 2, .25f)), 4, 3, 1, StructureMaterial.Masonry);
        return design;
    }

    protected override void OnReset()
    {
        _world = new();
        _world.Add(RigidMotion.Static, [RigidShape.Box(new(20, .5f, 20))], new(0, -.5f, 0));
        _solids = new(_world, 60) { Defaults = new() { Toughness = 6, Shards = 5, Smallest = 2e-3f } };
        _solids.Add(RigidMotion.Static, [RigidShape.Cylinder(1.4f, .3f, density: 2)], new(-3, 1.4f, 0), settings: _solids.Defaults with { Anchors = [new(0, -1.4f, 0)] });
        _solids.Add(RigidMotion.Dynamic,
        [
            RigidShape.Box(new(.4f, .15f, .3f), new(0, .15f, 0)), RigidShape.Convex(ConvexHull.Ellipsoid(new(.3f, .6f, .22f)), new(0, .85f, 0)), RigidShape.Convex(ConvexHull.Ellipsoid(new(.18f)), new(0, 1.55f, 0)),
            RigidShape.Capsule(.3f, .08f, new(-.36f, 1.0f, 0), new(0, 0, -.2f, .98f)), RigidShape.Capsule(.3f, .08f, new(.36f, 1.0f, 0), new(0, 0, .2f, .98f))
        ], new(-1, 0, 0), new(0, .2f, 0, .98f));
        _solids.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.45f)], new(1.2f, .45f, 0));
        // It breaks when it lands, and the blade cuts its shards.
        _solids.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.35f, .2f, .3f), density: 2.4f)], new(2.3f, 6, .3f), new(.1f, .3f, .2f, .92f));
        _blade = new(_solids) { Push = 2.2f };
        _rubble = new(_world, 60) { Defaults = new() { Shards = 6, Smallest = 5e-3f } };
        _wall = new(Wall, _world) { Rubble = _rubble };
        _ball = _world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.3f, density: 8)], new(4.4f, 1.2f, 9));
        _cuts = _breaks = 0;
        _same = true;
    }

    protected override void OnTick(GameInput input)
    {
        // Three swings from the left to the right, each at another slope.
        int swing = (Tick - 20) / 100, step = (Tick - 20) % 100;
        if (Tick >= 20 && swing < 3 && step <= 40)
        {
            float x = -4 + step * .15f, y = 1.1f - .35f * swing, slope = .3f * (swing - 1);
            _blade.Sweep(new(x, y + slope * x, 1.5f), new(x + .2f, y + slope * x + .15f, -1.5f));
            if (step == 40) _blade.Lift();
        }
        if (Tick == 60) _world.SetVelocity(_ball, new(0, 1, -45));
        if (Tick == 210)
        {
            // A second world with the loaded pieces must describe them with the same bytes.
            var save = _solids.Save();
            _same = Breakables.Load(new(), save, 60).Save().AsSpan().SequenceEqual(save);
        }
        _world.Step();
        _wall.Step();
        _rubble.Step();
        _solids.Step();
        foreach (var e in _solids.Events.Concat(_rubble.Events))
            if (e.Kind == BreakableEventKind.Cut) _cuts++;
            else _breaks++;
    }

    public override JsonObject State => new()
    {
        ["cutting"] = new JsonObject
        {
            ["world"] = _world.Digest().ToString("x16"), ["solids"] = _solids.Digest().ToString("x16"), ["rubble"] = _rubble.Digest().ToString("x16"),
            ["pieces"] = _solids.Pieces.Count, ["shards"] = _rubble.Pieces.Count, ["cuts"] = _cuts, ["breaks"] = _breaks,
            ["volume"] = _solids.Pieces.Sum(p => p.Volume), ["loaded"] = _same, ["moving"] = _solids.Moving || _rubble.Moving || _wall.Moving
        }
    };

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        var eye = new Vector3(2.6f, 3.2f, 7.5f);
        var camera = new CameraPose(eye, new(1.2f, .7f, 0), .75f);
        var sun = Vector3.Normalize(new(-.4f, 1, .7f));
        var scene = new Scene
        {
            ViewProjection = camera.ViewProjection(aspect, .1f, 60), ClearColor = new(.55f, .65f, .78f, 1),
            Lighting = new(Lighting.DirectionalShadow(Vector3.Zero, sun, 12), new(eye, 0), new(sun, 1), default, default)
        };
        scene.Batches.Add(new(new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = Ground }, [new(Matrix4x4.CreateScale(40, 1, 40) * Matrix4x4.CreateTranslation(0, -.5f, 0), Vector4.One)]));
        for (int source = 0; source < 4; source++) _meshes.Set(source, source == 2 ? Flesh : Rough, source == 2 ? Rind : Marble, source is 0 or 3 ? [] : source == 1 ? [null, null, null, Capsule, Capsule] : [Ball]);
        _meshes.Draw(scene, _solids);
        for (int p = 0; p < _stones.Length; p++)
        {
            if (_wall.RubbleOf(p) is >= 0 and var source) _shards.Set(source, Rough, Marble);
            if (_wall.State(p) is not (StructurePieceState.Standing or StructurePieceState.Loose)) continue;
            var (position, turn) = _wall.Pose(p);
            scene.Batches.Add(new(_stones[p], [new(Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(position), Vector4.One)]));
        }
        _shards.Draw(scene, _rubble);
        var ball = _world[_ball];
        scene.Batches.Add(new(Ball, [new(Matrix4x4.CreateScale(.3f / .45f) * Matrix4x4.CreateTranslation(ball.Position), Vector4.One)]));
        return scene;
    }

    private static readonly Mesh Ball = Round(.45f, 0, Rind), Capsule = Round(.08f, .3f, Marble);

    // A ball, or a capsule with a straight part of twice the half length.
    private static Mesh Round(float radius, float half, PbrMaterial material)
    {
        const int sides = 32, rings = 17;
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int r = 0; r <= rings; r++)
            for (int s = 0; s <= sides; s++)
            {
                float a = MathF.PI * (r <= rings / 2 ? r : r - 1) / (rings - 1), b = 2 * MathF.PI * (s % sides) / sides;
                var n = r == 0 ? Vector3.UnitY : r == rings ? -Vector3.UnitY : new Vector3(MathF.Sin(a) * MathF.Cos(b), MathF.Cos(a), MathF.Sin(a) * MathF.Sin(b));
                vertices.Add(new(n * radius + new Vector3(0, r <= rings / 2 ? half : -half, 0), n, Vector4.One, new((float)s / sides, (float)r / rings)));
                if (r == rings || s == sides) continue;
                uint i = (uint)(r * (sides + 1) + s), below = i + sides + 1;
                if (r > 0) indices.AddRange([i, i + 1, below]);
                if (r + 1 < rings) indices.AddRange([i + 1, below + 1, below]);
            }
        return new([.. vertices], [.. indices]) { Material = material };
    }
}
