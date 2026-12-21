using System.Numerics;
using Mantis.Core;

namespace MantisProject;

internal enum Struck { Stone, Ball, Powder, Muzzle }

/// <summary>A recorded blow. Sound and effects are rebuilt from these and never feed back into the rules.</summary>
internal readonly record struct Blow(int Tick, int Body, Struck Kind, Vector3 Point, Vector3 Normal, Vector3 Velocity, float Force);

/// <summary>
/// Reads blows from the solver's results. The rigid world reports no contacts, so a body was struck when its velocity
/// changed by more than gravity explains during one tick.
/// </summary>
internal sealed class Blows(RigidWorld world)
{
    public const int PerTick = 3, Rest = 14;
    private const float Quiet = 4;
    private readonly List<Vector3> _before = [];
    private readonly List<int> _heard = [];
    private readonly (int Id, float Force)[] _loudest = new (int, float)[PerTick];

    public void Remember()
    {
        while (_heard.Count < world.Count) _heard.Add(-Rest);
        _before.Clear();
        for (int i = 0; i < world.Count; i++) _before.Add(world[i].Velocity);
    }

    public Vector3 Before(int id) => _before[id];
    public Vector3 Change(int id) => world[id].Velocity - _before[id] - world.Gravity * Physics3D.TickSeconds;

    /// <summary>The strongest blows to masonry this tick, loudest first and the lower body on a tie.</summary>
    public int Loudest(int tick, List<Stone> stones, Span<(int Id, float Force)> result)
    {
        int count = 0;
        foreach (var stone in stones)
        {
            if (world[stone.Id].Sleeping || tick - _heard[stone.Id] < Rest) continue;
            float force = Change(stone.Id).Length() * world[stone.Id].Mass;
            if (force < Quiet) continue;
            int at = count;
            while (at > 0 && _loudest[at - 1].Force < force) at--;
            if (at >= PerTick) continue;
            count = Math.Min(count + 1, PerTick);
            for (int i = count - 1; i > at; i--) _loudest[i] = _loudest[i - 1];
            _loudest[at] = (stone.Id, force);
        }
        for (int i = 0; i < count; i++)
        {
            result[i] = _loudest[i];
            _heard[_loudest[i].Id] = tick;
        }
        return count;
    }

    /// <summary>Throw everything near a powder charge outward and a little up. Power falls to nothing at the radius.</summary>
    public static void Explode(RigidWorld world, Vector3 center, float radius, float power)
    {
        for (int i = 0; i < world.Count; i++)
        {
            var body = world[i];
            if (body.Motion != RigidMotion.Dynamic) continue;
            var away = body.CenterOfMass - center;
            float distance = MathF.Sqrt(away.LengthSquared());
            if (distance >= radius) continue;
            var push = distance > .01f ? away / distance : Vector3.UnitY;
            push = Vector3.Normalize(push + new Vector3(0, .3f, 0));
            // A small block cannot take the whole wave, so nothing leaves faster than about 16 m/s.
            float impulse = MathF.Min(power * (1 - distance / radius), body.Mass * 16);
            world.ApplyImpulse(i, push * impulse, body.CenterOfMass - push * .3f + new Vector3(0, .12f, 0));
        }
    }
}
