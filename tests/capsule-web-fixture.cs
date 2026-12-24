using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// Three characters in one world: one follows a crowd over a rough triangle mesh and tilted slabs, one rides a lift and pulls
/// itself up on turned ledges, and one runs, jumps and climbs on a pile that falls apart. Halfway a save replaces everything.
/// </summary>
public sealed class ProjectGame : Game
{
    private RigidWorld _world = null!;
    private CharacterCapsule[] _walkers = [];
    private NavMesh _mesh = null!;
    private NavCrowd _crowd = null!;
    private int _lift, _goals, _rode, _mantles;

    public override string Title => "Any geometry";
    public override Replay<GameInput> Replay { get; } = new([new(900, GameInput.None)]);
    public override bool IsComplete => Tick == 900;
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();

    protected override void OnReset()
    {
        (_goals, _rode, _mantles) = (0, 0, 0);
        (_world, _walkers) = Build();
        _mesh = new(_world, CapsuleSettings.Default, PhysicsBox.FromBounds(new(-7, -1, -7), new(7, 4, 7)));
        _crowd = new(_mesh);
        _crowd.Add(_walkers[0].Feet, 2.5f);
    }

    private (RigidWorld, CharacterCapsule[]) Build()
    {
        var random = new Random(5);
        float Range(float a, float b) => a + (b - a) * (float)random.NextDouble();
        var world = new RigidWorld();
        world.Add(RigidMotion.Static, [RigidShape.Box(new(60, .5f, 60))], new(0, -.5f, 0));
        // The hill and the slabs of the first character.
        const int Side = 17;
        var corners = new Vector3[Side * Side];
        var indices = new List<int>();
        for (int z = 0; z < Side; z++)
            for (int x = 0; x < Side; x++)
            {
                float dx = x - 8, dz = z - 8, height = 1.2f - .022f * (dx * dx + dz * dz);
                corners[z * Side + x] = new(dx * .5f, MathF.Max(height, -.2f) + Range(-.05f, .05f), dz * .5f);
                if (x + 1 < Side && z + 1 < Side) indices.AddRange([z * Side + x, (z + 1) * Side + x, z * Side + x + 1, z * Side + x + 1, (z + 1) * Side + x, (z + 1) * Side + x + 1]);
            }
        world.Add(RigidMotion.Static, [RigidShape.Triangles(new(corners, [.. indices]))], default);
        for (int i = 0; i < 9; i++)
            world.Add(RigidMotion.Static, [RigidShape.Box(new(Range(.5f, 1.4f), .2f, Range(.5f, 1.4f)))], new(Range(-6, 6), Range(0, .3f), Range(-6, 6)),
                new Quaternion(Range(-.2f, .2f), Range(-1, 1), Range(-.2f, .2f), 1));
        // A lift beside two turned ledges.
        _lift = world.Add(RigidMotion.Kinematic, [RigidShape.Box(new(1.5f, .1f, 1.5f))], new(20, .1f, 0));
        world.Add(RigidMotion.Static, [RigidShape.Box(new(1, 1.2f, 3))], new(23, 1.2f, 0), new Quaternion(0, .15f, 0, 1));
        world.Add(RigidMotion.Static, [RigidShape.Box(new(1, 2, 3))], new(24.8f, 2, .4f), new Quaternion(0, .15f, 0, 1));
        // A pile in the air.
        for (int i = 0; i < 30; i++)
            world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(Range(.3f, 1), Range(.1f, .4f), Range(.3f, 1)))], new(Range(-3, 3), .5f + i * .25f, 20 + Range(-3, 3)),
                new Quaternion(Range(-1, 1), Range(-1, 1), Range(-1, 1), Range(-1, 1)));
        int body = world.Add(RigidMotion.Kinematic, [RigidShape.Capsule(.6f, .3f)], new(-6, .9f, 20), layer: 1);
        world.SetLayersMeet(0, 1, false);
        return (world, [new(world, new(-6.5f, 0, -6.5f)), new(world, new(20, .2f, 0)), new(world, new(-6, 0, 20)) { Body = body }]);
    }

    protected override void OnTick(GameInput input)
    {
        if (Tick == 450)
        {
            var (world, walkers) = Build();
            world.Restore(_world.Save());
            for (int i = 0; i < walkers.Length; i++) walkers[i].Restore(_walkers[i].Save());
            (_world, _walkers) = (world, walkers);
        }
        ReadOnlySpan<Vector3> places = [new(0, 1.2f, 0), new(6, 0, 5), new(-5, 0, 6), new(1, 1, 1), new(6, 0, -6)];
        _crowd.Place(0, _walkers[0].Feet);
        if (_crowd[0].Arrived) _goals++;
        _crowd.SetGoal(0, places[_goals % places.Length]);
        _crowd.Step();
        _walkers[0].Move(new(new(_crowd[0].Velocity.X, _crowd[0].Velocity.Z)));

        // Wait on the lift, then climb the ledges.
        _world.SetVelocity(_lift, new(0, Tick % 480 < 240 ? .25f : -.25f, 0), new(0, .2f, 0));
        var step = _walkers[1].Move(new(new(Tick < 200 ? 0 : 2, 0), Grab: true));
        if (step.Event == TraversalEvent.Mantled) _mantles++;

        var to = new Vector2((Tick / 120 % 2 * 2 - 1) * 4, 20 + (Tick / 60 % 2 * 2 - 1) * 2) - new Vector2(_walkers[2].Feet.X, _walkers[2].Feet.Z);
        _walkers[2].Move(new(to * 2.5f / MathF.Max(1, to.Length()), Jump: Tick % 45 == 0, Grab: Tick % 200 > 60, Drop: Tick % 200 == 0));
        if (_walkers[2].Ground > 0) _rode++;
        _world.Step();
    }

    public override JsonObject State => new()
    {
        ["hiker"] = Walker(0), ["climber"] = Walker(1), ["runner"] = Walker(2),
        ["world"] = new JsonObject
        {
            ["digest"] = _world.Digest().ToString(), ["surfaces"] = _mesh.Surfaces.Count, ["goals"] = _goals, ["rode"] = _rode, ["mantles"] = _mantles,
        },
    };

    private JsonObject Walker(int i)
    {
        var w = _walkers[i];
        return new() { ["x"] = w.Feet.X, ["y"] = w.Feet.Y, ["z"] = w.Feet.Z, ["ground"] = w.Ground, ["mode"] = w.Mode.ToString(), ["digest"] = w.Digest().ToString() };
    }
}
