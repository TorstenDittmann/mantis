using System.Numerics;
using Mantis.Core;
using static Mantis.Core.Behavior<MantisProject.Shopper>;
using static System.MathF;

namespace MantisProject;

/// <summary>What a visitor looks like on one tick. Draw blends the last two.</summary>
public readonly record struct Stance(Vector3 Position, float Speed, float Heading, float Walked)
{
    public static Stance Lerp(Stance a, Stance b, float t) => t >= 1 ? b : new(Vector3.Lerp(a.Position, b.Position, t),
        float.Lerp(a.Speed, b.Speed, t), float.Lerp(a.Heading, b.Heading, t), float.Lerp(a.Walked, b.Walked, t));
}

/// <summary>One visitor. A behavior tree decides whether to browse a stall or walk to the next one.</summary>
public sealed class Shopper(int id, int agent, float heading)
{
    public int Id => id;
    public int Agent => agent;
    /// <summary>The stall being visited and the side of the street it is on.</summary>
    public int Stall, Side = 1;
    public int BrowseUntil;
    /// <summary>Radians. Zero faces +Z.</summary>
    public float Heading = heading;
    /// <summary>Metres walked, which drives the stride.</summary>
    public float Walked;
    /// <summary>The previous and the current tick, for drawing.</summary>
    public Stance Before, Now;
    internal Crowd Crowd = null!;
    internal BehaviorTree<Shopper> Tree = null!;
}

/// <summary>
/// Visitors stroll between the stalls. The navigation mesh keeps them out of the stalls and the gate posts, and the
/// crowd keeps them out of each other and of the camera, which walks down the street among them.
/// </summary>
public sealed class Crowd
{
    public const int Count = 56;
    private const float StandX = 3.45f;
    private static readonly NavBody Body = new(new(.24f, .88f, .24f), .1f);
    private readonly NavMesh _mesh = new(Body, Solids());
    private readonly NavCrowd _crowd;
    private readonly Random _random;
    private readonly int _camera;

    public Shopper[] Shoppers { get; } = new Shopper[Count];
    public int Tick { get; private set; }
    public NavAgent this[Shopper shopper] => _crowd[shopper.Agent];

    private static PhysicsBox[] Solids()
    {
        List<PhysicsBox> solids = [PhysicsBox.FromBounds(new(-5, -1, Street.Far - 2), new(5, 0, Street.Near))];
        foreach (int side in new[] { -1, 1 })
        {
            // The stalls stand behind their posts. One long box each side closes the gaps between them.
            solids.Add(new(new(4.55f * side, 1.1f, -59), new(.5f, 1.1f, 66)));
            for (int gate = 0; gate < 4; gate++)
                solids.Add(new(new(3 * side, 2, -15 - 30 * gate), new(.125f, 2, .125f)));
        }
        return [.. solids];
    }

    private static float StallZ(int stall) => .5f - 4 * stall;

    public Crowd(int seed)
    {
        _random = new(seed * 31 + 888);
        _crowd = new(_mesh);
        for (int i = 0; i < Count; i++)
        {
            // Spread the visitors evenly down the street. Leave the camera's first steps free.
            float z = -3 - 116f * (i + .5f) / Count;
            var start = new Vector3((i % 4 - 1.5f) * 1.35f, 0, z);
            var shopper = Shoppers[i] = new(i, _crowd.Add(start, .75f + .5f * _random.NextSingle()), _random.NextSingle() * Tau) { Crowd = this };
            shopper.Tree = new(Selector("visitor",
                Sequence("browse",
                    Condition("at a stall", s => s.Crowd.Tick < s.BrowseUntil),
                    Action("look at the goods", s => s.Crowd.Browse(s))),
                Action("walk to a stall", s => s.Crowd.Visit(s))));
            Choose(shopper, (int)((.5f - z) / 4));
        }
        foreach (var shopper in Shoppers) shopper.Before = shopper.Now = Stand(shopper);
        _camera = _crowd.Add(Street.Camera(0).Eye with { Y = 0 }, 4, .8f);
    }

    private Stance Stand(Shopper shopper) =>
        new(this[shopper].Position, this[shopper].Velocity.Length(), shopper.Heading, shopper.Walked);

    /// <summary>Another stall within a short walk, on either side.</summary>
    private void Choose(Shopper shopper, int near)
    {
        shopper.Stall = Math.Clamp(near + _random.Next(-4, 5), 1, 29);
        shopper.Side = _random.Next(2) * 2 - 1;
        // Everyone stands at a place of their own in front of the counter.
        float along = (shopper.Id % 5 - 2) * .55f;
        _crowd.SetGoal(shopper.Agent, new(StandX * shopper.Side, 0, StallZ(shopper.Stall) + along));
    }

    private BehaviorStatus Browse(Shopper shopper)
    {
        Turn(shopper, shopper.Side * PI / 2);
        if (Tick + 1 == shopper.BrowseUntil) Choose(shopper, shopper.Stall);
        return BehaviorStatus.Running;
    }

    private BehaviorStatus Visit(Shopper shopper)
    {
        var agent = _crowd[shopper.Agent];
        if (agent.Arrived)
        {
            shopper.BrowseUntil = Tick + _random.Next(150, 420);
            return BehaviorStatus.Success;
        }
        if (agent.Velocity.LengthSquared() > .02f) Turn(shopper, Atan2(agent.Velocity.X, agent.Velocity.Z));
        return BehaviorStatus.Running;
    }

    private static void Turn(Shopper shopper, float heading)
    {
        float left = (float)Math.IEEERemainder(heading - shopper.Heading, Math.Tau);
        shopper.Heading += Math.Clamp(left, -.07f, .07f);
    }

    public void Step(int tick)
    {
        Tick = tick;
        foreach (var shopper in Shoppers) shopper.Tree.Tick(shopper, tick);
        // The camera is an agent too while it walks, so visitors step aside for it. After that it is overhead.
        if (tick < 600)
        {
            var eye = Street.Camera(tick).Eye with { Y = 0 };
            _crowd.Place(_camera, eye);
            _crowd.SetGoal(_camera, Street.Camera(tick + 60).Eye with { Y = 0 });
        }
        else if (tick == 600) _crowd.Remove(_camera);
        _crowd.Step();
        foreach (var shopper in Shoppers)
        {
            shopper.Walked += _crowd[shopper.Agent].Velocity.Length() / 60;
            (shopper.Before, shopper.Now) = (shopper.Now, Stand(shopper));
        }
    }
}
