using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>The body that the player looks out of. <see cref="Walk"/> moves it on foot, other roles carry it.</summary>
internal sealed class Hero
{
    public static readonly CapsuleSettings Body = new()
    {
        Radius = .3f, Height = 1.8f, MaxSlope = 1.05f, Climb = new() { StepHeight = .4f, ArmLength = .72f, JumpSpeed = 3.6f },
    };
    public const float EyeHeight = 1.66f;

    /// <summary>The body in physics, or null while a vehicle carries the player.</summary>
    public CharacterCapsule? Capsule { get; private set; }
    public Vector3 Feet { get; set; }
    /// <summary>Radians to the right of north (-Z), and radians up.</summary>
    public double Yaw { get; set; }
    public double Pitch { get; set; }
    public float Roll { get; set; }
    public Vector3 Eye { get; set; }
    public Vector3 Forward => Exact.Direction(Yaw, Pitch);
    /// <summary>Metres per second over the ground.</summary>
    public float Speed { get; set; }
    public bool Grounded { get; set; } = true;
    public bool Crouched { get; set; }
    /// <summary>The torch is burning.</summary>
    public bool Lit { get; set; }
    /// <summary>How loud the player was lately: metres that it carries in still air. The shoggoth listens.</summary>
    public float Noise { get; set; }
    /// <summary>What the hands hold, such as "torch", "camera" or "axe", or null.</summary>
    public string? Held { get; set; }

    /// <summary>Put the player on a floor, standing still.</summary>
    public void Place(World world, Vector3 feet, double yaw)
    {
        feet = world.Level.Floor(feet); (Feet, Yaw, Pitch, Roll, Speed, Noise, Crouched, Grounded) = (feet, yaw, 0, 0, 0, 0, false, true);
        Capsule = new(world.Level.Rigid, feet + new Vector3(0, .02f, 0), Body); Eye = feet + new Vector3(0, EyeHeight, 0); world.Cut = true;
    }

    /// <summary>Distance over the ground.</summary>
    public float Flat(Vector3 at) { float x = at.X - Feet.X, z = at.Z - Feet.Z; return MathF.Sqrt(x * x + z * z); }
}
