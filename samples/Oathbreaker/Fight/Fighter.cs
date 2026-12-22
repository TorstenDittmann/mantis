using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Core;
using static System.MathF;

namespace MantisProject;

/// <summary>A body that walks, strikes and falls. A stand-in: it only walks so far.</summary>
internal sealed class Fighter(string id, Vector3 feet, float yaw)
{
    public string Id { get; } = id;
    public IMind? Mind { get; init; }
    public CharacterMotor Motor { get; private set; } = new(feet, new(.32f, .93f, .32f));
    public Vector3 Feet => Motor.Feet;
    public Vector3 Before { get; private set; } = feet;
    public float Yaw { get; private set; } = yaw;
    public float YawBefore { get; private set; } = yaw;
    public float Health { get; set; } = 100;
    public bool Alive => Health > 0;
    /// <summary>A pose that a cutscene lays over the body, or null.</summary>
    public Acting? Acting { get; set; }

    /// <summary>Put the body on a mark at once.</summary>
    public void Place(Vector3 feet, float yaw) { Motor = new(feet, new(.32f, .93f, .32f)); (Before, Yaw, YawBefore) = (feet, yaw, yaw); }

    public void Step(World world, in Intent will)
    {
        (Before, YawBefore) = (Feet, Yaw);
        float speed = will.Pace switch { Pace.Walk => 1.7f, Pace.Run => 4.2f, _ => 6.2f };
        Motor.Traverse(will.Move * speed, CollectionsMarshal.AsSpan(world.Level.Solids), [], CollectionsMarshal.AsSpan(world.Level.Ramps), stepHeight: .35f);
        var facing = will.Face is { } point ? new Vector2(point.X - Feet.X, point.Z - Feet.Z) : will.Move;
        if (facing.LengthSquared() > .01f) Yaw += Math.Clamp(Turn.Wrap(Atan2(facing.X, facing.Y) - Yaw), -.18f, .18f);
    }
}
