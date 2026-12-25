using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>How the body holds itself. <see cref="Walk"/> chooses the lowest one that the way ahead asks for.</summary>
internal enum Posture { Stand, Crouch, Crawl, Squeeze }

/// <summary>The body that the player looks out of. <see cref="Walk"/> moves it on foot, other roles carry it.</summary>
internal sealed class Hero
{
    // The motion comes from Walk, which knows ice, snow and weight. The capsule only follows it.
    private static CapsuleSettings Shape(float radius, float height, float step) => new()
    {
        Radius = radius, Height = height, MaxSlope = 1.05f, Climb = new() { StepHeight = step, ArmLength = .72f, JumpSpeed = 3.6f, Acceleration = 400, MantleHeight = MathF.Min(1.1f, height * .6f), ShoulderHeight = height * .72f },
    };
    public static readonly CapsuleSettings Body = Shape(.3f, 1.8f, .4f);
    private static readonly CapsuleSettings[] Shapes = [Body, Shape(.3f, 1, .4f), Shape(.3f, .62f, .25f), Shape(.17f, 1.76f, .25f)];
    public const float EyeHeight = 1.66f;

    /// <summary>The body in physics, or null while a vehicle carries the player.</summary>
    public CharacterCapsule? Capsule { get; private set; }
    public Vector3 Feet { get; set; }
    /// <summary>Radians to the right of north (-Z), and radians up.</summary>
    public double Yaw { get; set; }
    public double Pitch { get; set; }
    public float Roll { get; set; }
    public Vector3 Eye { get; set; }
    public Vector3 Forward => Direction(Yaw, Pitch);
    /// <summary>Metres per second over the ground.</summary>
    public float Speed { get; set; }
    /// <summary>The way the legs carry the body over the ground, on X and Z.</summary>
    public Vector2 Pace { get; set; }
    public bool Grounded { get; set; } = true;
    public bool Crouched { get; set; }
    public Posture Posture { get; private set; }
    /// <summary>Sliding down on boots and trousers.</summary>
    public bool Slides { get; set; }
    /// <summary>The torch is burning.</summary>
    public bool Lit { get; set; }
    /// <summary>How loud the player was lately: metres that it carries in still air. The shoggoth listens.</summary>
    public float Noise { get; set; }
    /// <summary>What the hands hold, such as "torch", "camera" or "axe", or null.</summary>
    public string? Held { get; set; }
    /// <summary>A loose thing in the hands, to throw or to put down, or null.</summary>
    public Thing? Carries { get; set; }
    /// <summary>The mitts hang on their cord, and the hands are bare.</summary>
    public bool Bare { get; set; }
    /// <summary>The rope around the waist, or null. It stops a fall.</summary>
    public Tie? Tie { get; set; }
    /// <summary>How much the hands shake, from 0 to 1: from cold, wounds and no breath.</summary>
    public float Shake { get; set; }
    /// <summary>From 0 to 1, how far he bends down to a man whom he pulls up. The torch leans aside then, so that it blinds nobody.</summary>
    public float Stoop { get; set; }
    /// <summary>What the body adds to the view: steps, breath, wind, landing. Only the picture reads it.</summary>
    public Feel Feel { get; } = new();
    /// <summary>The arms that the player sees.</summary>
    public Limbs Limbs { get; } = new();
    /// <summary>What he sees of himself when he looks down, and his shadow.</summary>
    public Trunk Trunk { get; } = new();

    /// <summary>Put the player on a floor, standing still.</summary>
    public void Place(World world, Vector3 feet, double yaw)
    {
        feet = world.Level.Floor(feet); (Feet, Yaw, Pitch, Roll, Speed, Noise, Crouched, Grounded, Pace, Slides, Posture, _dazed) = (feet, yaw, 0, 0, 0, 0, false, true, default, false, Posture.Stand, 0);
        Capsule = new(world.Level.Rigid, feet + new Vector3(0, .02f, 0), Body); Eye = feet + new Vector3(0, EyeHeight, 0); world.Cut = true;
    }

    /// <summary>Forget what the last visit left in the hands.</summary>
    public void Empty() => (Carries, Tie, Bare, Held, Lit, Shake) = (null, null, false, null, false, 0);

    /// <summary>Another posture at the same place.</summary>
    public void Bend(World world, Posture posture)
    {
        if (posture == Posture || Capsule == null) return; var velocity = Capsule.Velocity; bool stood = Capsule.Grounded; Posture = posture; Capsule = new(world.Level.Rigid, Capsule.Feet, Shapes[(int)posture]); if (!stood) Capsule.Launch(velocity);
    }
    /// <summary>Let go of whatever held the body, and fly off with this velocity.</summary>
    public void Launch(World world, Vector3 feet, Vector3 velocity)
    {
        Posture = Posture.Stand; Capsule = new(world.Level.Rigid, feet, Body); Capsule.Launch(velocity); (Feet, Pace, Grounded, Slides) = (feet, new(velocity.X, velocity.Z), false, false);
    }
    /// <summary>Whether a body of this posture has room with its feet at a place.</summary>
    public static bool Fits(World world, Posture posture, Vector3 feet, float above = .06f)
    {
        var s = Shapes[(int)posture]; float r = MathF.Min(s.Radius - .02f, (s.Height - above) / 2 - .02f); return !world.Level.Rigid.Overlaps(RigidShape.Capsule((s.Height - above) / 2 - r - .01f, r), feet + new Vector3(0, above + (s.Height - above) / 2, 0), null, Solid);
    }
    private static readonly RigidFilter Solid = new() { Dynamic = false };

    private int _dazed; private float _daze;
    /// <summary>Trip or stagger: the legs are slow, the head dips and the torch is thrown about.</summary>
    public void Stumble(float seconds, float strength = 1) { (_dazed, _daze) = ((int)(seconds * 60), strength); Feel.Push(new(0, -.10f * strength, .03f), new(-.22f * strength, .08f * strength, .12f * strength)); }
    /// <summary>From 1 for sure legs down to 0.</summary>
    public float Footing { get; private set; } = 1;

    /// <summary>After the role has moved the body.</summary>
    public void Tick(World world)
    {
        Footing = _dazed > 0 ? 1 - .75f * _daze * MathF.Min(1, _dazed-- / 20f) : 1; Feel.Tick(world); Limbs.Tick(world); Trunk.Tick(world);
    }

    /// <summary>From the space of the eyes (x right, y up, -z ahead) to the world, with breath, steps, landing, wind and shivering. For everything that the hands hold.</summary>
    public Matrix4x4 Sway(in Sight sight)
    {
        var up = Vector3.UnitY; if (Roll != 0) up = Vector3.Transform(up, Quaternion.CreateFromAxisAngle(sight.Forward, Roll)); return Feel.At(sight.Blend) * Matrix4x4.CreateWorld(sight.Eye, sight.Forward, up);
    }

    /// <summary>Distance over the ground.</summary>
    public float Flat(Vector3 at) { float x = at.X - Feet.X, z = at.Z - Feet.Z; return MathF.Sqrt(x * x + z * z); }
}

/// <summary>A rope from a fixed point to the waist.</summary>
/// <param name="Anchor">Where it is made fast. It may move.</param>
internal sealed record Tie(Func<Vector3> Anchor, float Length)
{
    public Tie(Vector3 anchor, float length) : this(() => anchor, length) { }
}
