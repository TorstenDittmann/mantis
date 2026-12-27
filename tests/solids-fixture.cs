using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

// Build one shape per tick, record a digest of all its bytes, and roll a ball down a swept gutter meanwhile.
public sealed class ProjectGame : Game
{
    private static readonly Curve Bend = Curve.Through([new(0, 2, 0), new(1.5f, 1.4f, -2.5f), new(-1, .9f, -5), new(0, .3f, -8)]);
    private static readonly Curve Loop = Curve.Through([new(3, 0, 0), new(0, 1, -3), new(-3, 0, 0), new(0, -.5f, 3)], closed: true);
    private static readonly Curve Track = Bend.WithUp(Vector3.UnitY);

    private static readonly Func<Solid>[] Shapes =
    [
        () => Solid.Box(new(1, 2, 3)), () => Solid.RoundedBox(new(1, .6f, 2), .1f), () => Solid.Plane(4, 6, 4),
        () => Solid.Sphere(.5f), () => Solid.Capsule(.3f, 1.8f), () => Solid.Cylinder(.5f, 1, 100), () => Solid.Cone(.5f, .2f, 1, 20), () => Solid.Torus(1, .25f),
        () => Solid.Icosphere(.75f, 1), () => Solid.Icosphere(.75f, 2), () => Solid.Cone(1, .25f, 2, 15).Faceted(),
        () => Solid.Turned([new(.3f, 0), new(.5f, .4f), new(.2f, .9f), new(.35f, 1.2f)], 24, 60),
        () => Solid.Turned([new(0, 0), new(.6f, .1f), new(1, .6f), new(.9f, .6f), new(.5f, .2f), new(0, .1f)], 24),
        () => Solid.Stairs(7, 2, .18f, .28f), () => Solid.Arch(2, 1.5f, .3f, .5f),
        () => Solid.Extrude(Outline.Sector(1, 45, 270, 24), .25f),
        () => Solid.SpiralStairs(32, .8f, 1, .18f, -720, .12f),
        () => Solid.Extrude(Outline.Rectangle(3, 2, .3f).WithHole(Outline.Circle(.3f).Moved(-.8f, 0)).WithHole(Outline.Rectangle(.5f, .8f).Moved(.6f, .1f)), .2f),
        () => Solid.Tube(Bend, .3f, .05f), () => Solid.Tube(Loop, .2f), () => Solid.Tube(Bend, .2f, width: t => 1 - .8f * t),
        () => Solid.Tube(Curve.Helix(1, 2, 3), .1f, sides: 10), () => Solid.Sweep(Outline.Rectangle(.3f, .5f, .1f), Curve.Circle(2), twist: 2),
        () => Solid.Sculpted(Sculpture.Cylinder(.5f, 1.2f, .1f).Join(Sculpture.Capsule(new(0, -.4f, 0), new(1, -.6f, .3f), .18f), .3f).Rough(.05f, .4f)
            .Carve(Sculpture.Sphere(.35f).Move(new(0, .7f, 0)), .1f), 32),
        () => Solid.Text("Boil 8%&@g\nMantis", Letters.Value, 1, .2f, centered: true),
        () => Gutter.Value
    ];
    private static readonly Lazy<Font> Letters = new(() => Assets.Load(typeof(ProjectGame).Assembly).Font("letters"));
    private static readonly Lazy<Solid> Gutter = new(() => Solid.Sweep(Outline.Band(.2f, .25f, 170, 200, 12), Track));

    private RigidWorld _world = null!;
    private int _ball;
    private string _digest = "";

    public override string Title => "Shapes";
    public override Replay<GameInput> Replay { get; } = new([new(180, GameInput.None)]);
    public override bool IsComplete => Tick == 180;
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();

    protected override void OnReset()
    {
        _digest = "";
        _world = new();
        _world.Add(RigidMotion.Static, Gutter.Value.Collider(), default);
        var start = Track.At(.3f);
        _ball = _world.Add(RigidMotion.Dynamic, Solid.Sphere(.1f).Collider(), start.Position - start.Up * .08f);
    }

    protected override void OnTick(GameInput input)
    {
        _world.Step();
        _digest = Tick <= Shapes.Length ? Digest(Shapes[Tick - 1]()) : "";
    }

    private static string Digest(Solid solid)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var level in solid.Details.Levels)
        {
            hash.AppendData(MemoryMarshal.AsBytes(level.Mesh.Vertices.AsSpan()));
            hash.AppendData(MemoryMarshal.AsBytes(level.Mesh.Indices.AsSpan()));
            hash.AppendData(MemoryMarshal.AsBytes(level.Tangents.Span));
        }
        hash.AppendData(MemoryMarshal.AsBytes<float>([solid.ColliderError]));
        foreach (var part in solid.Collider())
        {
            hash.AppendData(MemoryMarshal.AsBytes<Vector3>([part.Position, new(part.Radius, part.Density, 0)]));
            if (part.Hull is { } hull) hash.AppendData(MemoryMarshal.AsBytes(hull.Points));
        }
        return Convert.ToHexStringLower(hash.GetHashAndReset());
    }

    public override JsonObject State => new()
    {
        ["shape"] = new JsonObject { ["digest"] = _digest, ["count"] = Shapes.Length },
        ["ball"] = new JsonObject { ["along"] = Track.Nearest(_world[_ball].Position), ["world"] = _world.Digest().ToString("x16") }
    };
}
