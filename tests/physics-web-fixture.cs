using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

// Repeat three independent sweeps at 60 Hz, in both directions on each axis.
public sealed class ProjectGame : Game
{
    public override string Title => "Fast contacts";
    public override Replay<GameInput> Replay { get; } = new([new(60, GameInput.None)]);
    public override bool IsComplete => Tick == 60;
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();

    private Trial _crossing, _bounce, _push;
    protected override void OnReset() => _crossing = _bounce = _push = default;

    protected override void OnTick(GameInput input)
    {
        int dimension = (Tick - 1) / 2 % 3;
        Vector3 axis = default, tangent = default;
        axis[dimension] = Tick % 2 == 1 ? 1 : -1;
        tangent[(dimension + 1) % 3] = 1;
        var origin = axis * (((Tick - 1) / 6 - 5) * .25f);
        const float radius = .125f;
        MovingBox Body(float offset, float speed) =>
            new(new(origin + axis * offset, new(radius)), axis * speed);

        // Without a sweep the two cubes cross completely within one tick.
        var a = Body(-2 - radius, 480);
        var b = Body(2 + radius, -480);
        var contact = Physics3D.MovePair(ref a, 1, ref b, 1);
        _crossing = new(contact, a, b);

        // Elastic impact at half a tick against a stationary cube three times as heavy.
        a = Body(-4 - radius, 480);
        b = Body(radius, 0);
        contact = Physics3D.MovePair(ref a, 1, ref b, 3, restitution: 1);
        _bounce = new(contact, a, b);

        // An advancing wall 1/32 m thick must push the slider without slowing its tangent.
        var half = new Vector3(2);
        half[dimension] = 1f / 64;
        var wall = new MovingBox(new(origin - axis * (4 + radius + half[dimension]), half), axis * 480);
        var center = origin;
        var velocity = tangent * 60;
        contact = Physics3D.MoveWithPlatforms(ref center, ref velocity, new(radius), [], [wall]);
        _push = new(contact, new(new(center, new(radius)), velocity));
    }

    public override JsonObject State => new()
    {
        ["crossing"] = _crossing.Snapshot(), ["bounce"] = _bounce.Snapshot(), ["push"] = _push.Snapshot()
    };

    private readonly record struct Trial(PhysicsContact Contact, MovingBox A, MovingBox? B = null)
    {
        private static JsonArray Components(Vector3 v) => new(v.X, v.Y, v.Z);

        internal JsonObject Snapshot() => new()
        {
            ["hit"] = Contact.Hit, ["blocked"] = Contact.Blocked, ["grounded"] = Contact.Grounded,
            ["normal"] = Components(Contact.Normal), ["impact"] = Contact.ImpactSpeed,
            ["a"] = Components(A.Bounds.Center), ["va"] = Components(A.Velocity),
            ["b"] = B is { } body ? Components(body.Bounds.Center) : null,
            ["vb"] = B is { } moving ? Components(moving.Velocity) : null
        };
    }
}
