using System.Numerics;
using Mantis.Core;

namespace MantisProject;

internal enum Struck { Stone, Ball, Powder, Muzzle }

/// <summary>A recorded blow. Sound and effects are rebuilt from these and never feed back into the rules.</summary>
internal readonly record struct Blow(int Tick, int Body, Struck Kind, Vector3 Point, Vector3 Normal, float Force);

/// <summary>Picks the blows worth hearing and seeing from the contacts of a tick, and pushes bodies away from powder.</summary>
internal sealed class Blows(Level level)
{
    public const int PerTick = 3, Rest = 14;
    private const float Quiet = 4;
    private readonly RigidWorld _world = level.World;
    private readonly HashSet<int> _stones = [.. level.Pieces.Where(p => p.Loose && p.Look is not (Look.Keg or Look.Link)).Select(p => p.Id)];
    private readonly Dictionary<int, int> _heard = [];
    private readonly (int Id, float Force, Vector3 Point, Vector3 Normal)[] _loudest = new (int, float, Vector3, Vector3)[PerTick];

    /// <summary>The strongest contacts of loose masonry this tick, loudest first and in contact order on a tie.</summary>
    public ReadOnlySpan<(int Id, float Force, Vector3 Point, Vector3 Normal)> Loudest(int tick)
    {
        int count = 0;
        for (int c = 0; c < _world.ContactCount; c++)
        {
            var contact = _world.Contact(c);
            if (contact.Speed < 1.2f || contact.Impulse < Quiet) continue;
            int id = _stones.Contains(contact.BodyB) ? contact.BodyB : contact.BodyA;
            if (!_stones.Contains(id) || tick - _heard.GetValueOrDefault(id, -Rest) < Rest) continue;
            int at = count;
            for (int i = 0; i < count; i++)
                if (_loudest[i].Id == id) at = -1;
            if (at < 0) continue;
            while (at > 0 && _loudest[at - 1].Force < contact.Impulse) at--;
            if (at >= PerTick) continue;
            count = Math.Min(count + 1, PerTick);
            for (int i = count - 1; i > at; i--) _loudest[i] = _loudest[i - 1];
            _loudest[at] = (id, contact.Impulse, contact.Point, id == contact.BodyB ? contact.Normal : -contact.Normal);
        }
        for (int i = 0; i < count; i++) _heard[_loudest[i].Id] = tick;
        return _loudest.AsSpan(0, count);
    }

    /// <summary>Throw everything near a powder charge outward and a little up. Power falls to nothing at the radius.</summary>
    public static void Explode(RigidWorld world, Vector3 center, float radius, float power)
    {
        for (int i = 0; i < world.Count; i++)
        {
            if (!world.Contains(i)) continue;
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
