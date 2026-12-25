// Crates that stack, fall and can be thrown, a door on a hinge and an area that notices who enters, all in a RigidWorld.
// The ball is fired from the camera. Queries, layers, ropes, springs and vehicles are in the physics guide.
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

public sealed class ProjectGame : CommandGame
{
    private static readonly Vector3 Eye = new(0, 2.4f, 8), Crate = new(.7f), Ball = new(.5f), Door = new(1.2f, 2.2f, .1f);
    private static readonly SoundClip Thud = SoundClip.Sweep(140, 120, 50, .6f, .4f), Chime = SoundClip.Notes(90, 660, 880);

    private RigidWorld _world = null!;
    private readonly List<(int Id, Kind Kind)> _bodies = [];
    private JointPose[] _before = [];
    private int _goal, _inside, _shots;
    private Vector3 _hit;

    private enum Kind { Crate, Ball, Door }

    public override string Title => "Physics";
    public override string ActionLabel => "Throw";
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick == 480;
    public override Replay<PlayerCommand> CommandReplay { get; } = new([
        new(60, new(MoveX: 0, Pressed: PlayerButtons.Fire)), new(200, new(MoveX: .1, Pressed: PlayerButtons.Fire)),
        new(300, new(MoveX: -.6, Pressed: PlayerButtons.Fire)), new(480, default)]);

    protected override void OnReset()
    {
        _world = new();
        _bodies.Clear();
        (_inside, _shots) = (0, 0);
        _world.Add(RigidMotion.Static, [RigidShape.Box(new(15, .5f, 15))], new(0, -.5f, 0), friction: .8f);
        for (int row = 0; row < 5; row++)
            for (int i = 0; i < 5 - row; i++)
                Add(Kind.Crate, new((i - (4 - row) / 2f) * (Crate.X + .02f), (row + .5f) * Crate.Y, 0), density: .4f);

        int post = _world.Add(RigidMotion.Static, [RigidShape.Box(new(.1f, 1.2f, .1f))], new(-4.7f, 1.2f, 0));
        int door = Add(Kind.Door, new(-4, 1.2f, 0), density: .5f);
        _world.AddHinge(post, door, new(-4.6f, 1.2f, 0), Vector3.UnitY, lower: -2, upper: 2, friction: .3f);

        // A trigger touches nothing. It only reports who is inside.
        _goal = _world.AddTrigger([RigidShape.Box(new(3, 1, 1.5f))], new(0, 1, -3.5f));
        _before = Poses();
    }

    private int Add(Kind kind, Vector3 at, float density)
    {
        RigidShape shape = kind switch
        {
            Kind.Ball => RigidShape.Sphere(Ball.X / 2, density: density),
            Kind.Door => RigidShape.Box(Door / 2, density: density),
            _ => RigidShape.Box(Crate / 2, density: density)
        };
        int id = _world.Add(RigidMotion.Dynamic, [shape], at, friction: .6f);
        _bodies.Add((id, kind));
        return id;
    }

    private JointPose[] Poses() => [.. _bodies.Select(b => new JointPose(_world[b.Id].Position, _world[b.Id].Orientation))];

    protected override void OnCommand(PlayerCommand input)
    {
        if ((input.Pressed & PlayerButtons.Fire) != 0)
        {
            var way = new Vector3((float)input.MoveX, .02f, -1);
            int ball = Add(Kind.Ball, Eye + way, density: 4);
            _world.SetVelocity(ball, way * 20);
            _shots++;
            Emit(new("thrown", "ball"));
        }
        _before = Poses();
        _world.Step();

        foreach (var e in _world.TriggerEvents)
        {
            if (e.Trigger != _goal) continue;
            _inside += e.Entered ? 1 : -1;
            if (e.Entered) Emit(new("scored", $"body-{e.Body}"));
        }
        // Contacts tell how hard two things met. Play the loudest one of the tick.
        float loudest = 2;
        for (int i = 0; i < _world.ContactCount; i++)
            if (_world.Contact(i) is var contact && contact.Speed > loudest)
                (loudest, _hit) = (contact.Speed, contact.Point);
        if (loudest > 2) Emit(new("hit", "crate"));
    }

    public override SpatialSound? SpatialSoundFor(GameEvent item) => item.Kind switch
    {
        "hit" => new(Thud, _hit, Volume: .7f, ReferenceDistance: 4),
        "scored" => new(Chime, Volume: .5f, Group: AudioGroup.UI),
        _ => null
    };
    public override AudioListener Listener => new(Eye, Vector3.UnitX);

    public override JsonObject State => new()
    {
        ["goal"] = new JsonObject { ["inside"] = _inside },
        ["ball"] = new JsonObject { ["shots"] = _shots },
        ["world"] = new JsonObject { ["bodies"] = _bodies.Count, ["digest"] = _world.Digest().ToString("x16") }
    };

    private readonly Mesh _wood = Solid.RoundedBox(Crate, .04f).With(new(new(.26f, .14f, .06f, 1), 0, .75f));
    private readonly Mesh _iron = Solid.Sphere(Ball.X / 2).With(new(new(.25f, .26f, .28f, 1), 1, .35f));
    private readonly Mesh _door = Solid.RoundedBox(Door, .02f).With(new(new(.05f, .11f, .08f, 1), 0, .6f));
    private readonly Mesh _floor = Solid.Box(new(30, 1, 30)).With(new(new(.13f, .125f, .115f, 1), 0, .9f));
    private readonly DaySky _sky = new();

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        var camera = new CameraPose(Eye, new(0, 1.1f, 0), .9f);
        var scene = new Scene { ViewProjection = camera.ViewProjection(aspect), SunShadows = new() { Distance = 30 }, AmbientOcclusion = new() };
        var sky = _sky.At(9);
        scene.Lighting = new(Lighting.DirectionalShadow(default, sky.LightDirection, 24), new(Eye, (float)TickAt(blend) / 60), new(0, 1, 0, 1), default, default);
        sky.Apply(scene);
        scene.Batches.Add(new(_floor, [new(Matrix4x4.CreateTranslation(0, -.5f, 0), Vector4.One)]));
        // Bodies move 60 times a second. Draw them between their last two poses.
        var now = Poses();
        foreach (var kind in Enum.GetValues<Kind>())
        {
            var mesh = kind switch { Kind.Ball => _iron, Kind.Door => _door, _ => _wood };
            Instance[] items = [.. _bodies.Index().Where(b => b.Item.Kind == kind).Select(b =>
            {
                var pose = b.Index < _before.Length ? JointPose.Lerp(_before[b.Index], now[b.Index], blend) : now[b.Index];
                return new Instance(Matrix4x4.CreateFromQuaternion(pose.Rotation) * Matrix4x4.CreateTranslation(pose.Position), Vector4.One);
            })];
            if (items.Length > 0) scene.Batches.Add(new(mesh, items));
        }
        return scene;
    }
}
