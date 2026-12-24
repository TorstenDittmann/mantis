using System.Numerics;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

/// <summary>How a <see cref="Swimmer"/> moves. Holding covers the holds of <see cref="CharacterMotor.Move"/>.</summary>
public enum SwimMode { Dry, Wading, Swimming, Diving, Holding }

/// <summary>What happened to a <see cref="Swimmer"/> in a tick.</summary>
public enum SwimEvent { None, Entered, StartedSwimming, Dived, Surfaced, StoodUp, Left, OutOfBreath }

/// <summary>
/// The wishes of a swimmer. Move is a velocity in X and Z. Rise swims down at -1 and up at 1 and does nothing on land. Jump
/// also leaps from the surface. Grab takes hold of a ledge or wall, and Drop lets go.
/// </summary>
public readonly record struct SwimInput(Vector2 Move, float Rise = 0, bool Jump = false, bool Grab = false, bool Drop = false);

/// <summary>Contact of the move, and the mode, event, and height of the surface over the feet, zero on dry ground.</summary>
public readonly record struct SwimStep(PhysicsContact Contact, SwimMode Mode, SwimEvent Event, float Immersion);

public sealed record SwimSettings
{
    public static SwimSettings Default { get; } = new();

    /// <summary>The fastest swim at the surface and under it. A walking character uses the length of the wish itself.</summary>
    public float Speed { get; init; } = 1.7f;
    public float DiveSpeed { get; init; } = 1.5f;
    /// <summary>How deep the body floats and where it starts to swim, as shares of its height.</summary>
    public float FloatDepth { get; init; } = .84f;
    public float SwimDepth { get; init; } = .7f;
    /// <summary>Height of the mouth, as a share of the body.</summary>
    public float Mouth { get; init; } = .9f;
    /// <summary>How fast a diver without a wish drifts up.</summary>
    public float Buoyancy { get; init; } = .35f;
    /// <summary>Speed of a leap from the surface.</summary>
    public float LeapSpeed { get; init; } = 3.4f;
    /// <summary>Seconds of air. It returns four times as fast as it goes.</summary>
    public float Breath { get; init; } = 30;
    /// <summary>Walking, steps, jumps and ledges.</summary>
    public ClimbSettings Climb { get; init; } = ClimbSettings.Default;

    internal void Validate()
    {
        static bool Positive(float v) => float.IsFinite(v) && v > 0;
        if (!Positive(Speed) || !Positive(DiveSpeed) || !Positive(LeapSpeed) || !Positive(Breath) || !(Buoyancy >= 0) || !float.IsFinite(Buoyancy)
            || !(SwimDepth > .2f && SwimDepth < FloatDepth && FloatDepth < 1) || !(Mouth > 0 && Mouth <= 1))
            throw new ArgumentException("Expected positive speeds and .2 < swim depth < float depth < 1.");
    }
}

/// <summary>
/// Lets a <see cref="CharacterMotor"/> walk, wade, swim and dive in a <see cref="Water"/>. Waves lift it, currents carry
/// it, a waterfall pushes it under, and its breath runs out below. Call <see cref="Step"/> once per tick in place of the
/// motor's own methods and after <see cref="Water.Step"/>.
/// </summary>
public sealed class Swimmer
{
    private long _stroke;

    public Swimmer(CharacterMotor motor, Water water, SwimSettings? settings = null)
    {
        ArgumentNullException.ThrowIfNull(motor);
        ArgumentNullException.ThrowIfNull(water);
        (Motor, Water, Settings) = (motor, water, settings ?? SwimSettings.Default);
        Settings.Validate();
        Breath = Settings.Breath;
    }

    public CharacterMotor Motor { get; }
    public Water Water { get; }
    public SwimSettings Settings { get; }
    public SwimMode Mode { get; private set; }
    /// <summary>Seconds of air left. The game decides what happens at zero.</summary>
    public float Breath { get; private set; }

    private float Height => 2 * Motor.HalfSize.Y;

    /// <summary>Advance by one tick against the same scenery as <see cref="CharacterMotor.Traverse"/>.</summary>
    public SwimStep Step(SwimInput input, ReadOnlySpan<PhysicsBox> solids = default, ReadOnlySpan<MovingBox> platforms = default,
        ReadOnlySpan<WalkRamp> ramps = default, Terrain? terrain = null)
    {
        if (!float.IsFinite(input.Move.X) || !float.IsFinite(input.Move.Y) || !(input.Rise is >= -1 and <= 1))
            throw new ArgumentException("Expected a finite movement and a rise between -1 and 1.", nameof(input));
        const float dt = Physics3D.TickSeconds;
        var was = Mode;
        float before = Breath, height = Height;
        var feet = Motor.Feet;
        bool wet = Look(feet, out var here, out float immersion);
        var climb = new TraversalInput(input.Move, input.Jump, input.Grab, input.Drop);
        PhysicsContact contact;

        bool holding = Motor.Mode != TraversalMode.Walking;
        bool swims = !holding && wet && immersion > Settings.SwimDepth * height * (was is SwimMode.Swimming or SwimMode.Diving && !Motor.Grounded ? .8f : 1);
        if (!swims)
        {
            if (holding || !wet) contact = Motor.Move(climb, solids, platforms, ramps, Settings.Climb, dt, terrain).Contact;
            else
            {
                // Water slows a wader and pushes along, up to where the feet would slip.
                float share = immersion / (Settings.SwimDepth * height), push = .6f * share * share;
                var move = input.Move * (1 - .55f * share) + new Vector2(here.Current.X, here.Current.Z) * push;
                contact = Motor.Move(climb with { Move = move }, solids, platforms, ramps,
                    Settings.Climb with { Gravity = Settings.Climb.Gravity * (1 - .6f * share), JumpSpeed = Settings.Climb.JumpSpeed * (1 - .5f * share) }, dt, terrain).Contact;
            }
        }
        else
        {
            var velocity = Motor.Velocity;
            bool under = immersion > height * 1.04f;
            bool dives = input.Rise < 0 || under && immersion > height * 1.15f;
            float most = dives ? Settings.DiveSpeed : Settings.Speed;
            var wish = new Vector3(input.Move.X, dives ? input.Rise * Settings.DiveSpeed : 0, input.Move.Y);
            float length = Length(wish);
            if (length > most) wish = Scale(wish, most / length);
            // The circling of the waves fades with the depth, as it does for floating bodies.
            float kd = Water.Waves is { } waves ? 2 * MathF.PI * MathF.Max(0, immersion - .5f * height) / waves.Wavelength : 0;
            var flow = here.Current + Scale(here.Wave, 1 / (1 + kd + .5f * kd * kd));
            // So does the pull of a waterfall, or it would pin a diver to the ground.
            float deep = MathF.Max(0, immersion - height) / height;
            flow.Y /= 1 + deep * deep;
            var target = wish + flow;
            if (!dives)
            {
                // Rise or sink to the depth at which the body floats, together with the surface.
                target.Y = here.Velocity.Y + Math.Clamp(3.5f * (immersion - Settings.FloatDepth * height), -1.6f, 1.6f);
                // The boil under a waterfall holds too much air to carry a body.
                if (here.Current.Y < 0) target.Y += 2 * here.Current.Y;
            }
            else if (input.Rise == 0) target.Y += Settings.Buoyancy;
            foreach (var fall in Water.FallList)
                if (fall.Meets(feet + new Vector3(0, height, 0), MathF.Max(Motor.HalfSize.X, Motor.HalfSize.Z), out var falling, out float thickness))
                    target += Scale(falling, MathF.Min(thickness * 1.5f, .5f));
            var change = target - velocity;
            // Water brakes a fall hard at first and a slow glide gently.
            float grip = 3 + 1.1f * Length(change);
            velocity += Scale(change, grip * dt / (1 + grip * dt));
            if (input.Jump && !dives && !under) velocity.Y = Settings.LeapSpeed;
            contact = Motor.Glide(velocity, climb, solids, platforms, ramps, Settings.Climb, dt, terrain);
        }

        feet = Motor.Feet;
        wet = Look(feet, out here, out immersion);
        bool drowned = wet && immersion > Settings.Mouth * height + (was == SwimMode.Diving ? 0 : .12f * height);
        Mode = Motor.Mode != TraversalMode.Walking ? SwimMode.Holding : !wet ? SwimMode.Dry
            : drowned ? SwimMode.Diving
            : immersion > Settings.SwimDepth * height * (Motor.Grounded ? 1 : was is SwimMode.Swimming or SwimMode.Diving ? .8f : 1) ? SwimMode.Swimming : SwimMode.Wading;
        Breath = wet && immersion > Settings.Mouth * height ? MathF.Max(0, Breath - dt) : MathF.Min(Settings.Breath, Breath + 4 * dt);
        Disturb(was, immersion, wet);
        return new(contact, Mode, Event(was, before), wet ? immersion : 0);
    }

    private SwimEvent Event(SwimMode was, float before)
    {
        if (before > 0 && Breath == 0) return SwimEvent.OutOfBreath;
        if (Mode == was) return SwimEvent.None;
        bool In(SwimMode mode) => mode is SwimMode.Wading or SwimMode.Swimming or SwimMode.Diving;
        if (!In(Mode)) return In(was) ? SwimEvent.Left : SwimEvent.None;
        if (!In(was)) return SwimEvent.Entered;
        return Mode switch
        {
            SwimMode.Diving => SwimEvent.Dived,
            SwimMode.Swimming => was == SwimMode.Diving ? SwimEvent.Surfaced : SwimEvent.StartedSwimming,
            _ => SwimEvent.StoodUp
        };
    }

    private bool Look(Vector3 feet, out WaterSample here, out float immersion)
    {
        immersion = 0;
        if (!Water.Sample(feet.X, feet.Z, out here)) return false;
        immersion = here.Height - feet.Y;
        return immersion > 0;
    }

    // Rings from the strokes and a splash on the way in.
    private void Disturb(SwimMode was, float immersion, bool wet)
    {
        if (Water.Ripples is not { } ripples || !wet || !ripples.Holds(Motor.Feet.X, Motor.Feet.Z)) return;
        var v = Motor.Velocity;
        var at = new Vector2(Motor.Feet.X, Motor.Feet.Z);
        if (was == SwimMode.Dry && v.Y < -1) ripples.Splash(at, 2 * Motor.HalfSize.X, MathF.Min(.06f * -v.Y, .5f));
        if (Mode is not (SwimMode.Swimming or SwimMode.Wading) || immersion > Height * 1.1f) return;
        float speed = MathF.Sqrt(v.X * v.X + v.Z * v.Z);
        if (speed < .3f || ++_stroke % 14 != 0) return;
        ripples.Splash(at + new Vector2(v.X, v.Z) * (.3f / speed), 1.4f * Motor.HalfSize.X, .02f + .02f * MathF.Min(speed, 2));
    }

    private const uint Magic = 0x3157534D; // "MSW1"

    /// <summary>Save the character and its breath. While it holds a wall or ledge this throws, because holds belong to the scenery.</summary>
    public byte[] Save()
    {
        if (Motor.Mode != TraversalMode.Walking) throw new InvalidOperationException("Let go of the ledge before saving.");
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream))
        {
            writer.Write(Magic);
            writer.Write((int)Mode);
            writer.Write(Breath);
            writer.Write(_stroke);
            Motor.Write(writer);
        }
        return stream.ToArray();
    }

    /// <summary>Continue from a save. Damaged data throws and changes nothing.</summary>
    public void Restore(ReadOnlySpan<byte> save)
    {
        using var reader = new BinaryReader(new MemoryStream(save.ToArray()));
        try
        {
            if (reader.ReadUInt32() != Magic) throw new InvalidDataException("This is not a save of a swimmer.");
            var mode = (SwimMode)reader.ReadInt32();
            float breath = reader.ReadSingle();
            long stroke = reader.ReadInt64();
            if (!Enum.IsDefined(mode) || !(breath >= 0) || breath > Settings.Breath) throw new InvalidDataException("The save of the swimmer is damaged.");
            Motor.Read(reader);
            (Mode, Breath, _stroke) = (mode, breath, stroke);
        }
        catch (EndOfStreamException e)
        {
            throw new InvalidDataException("The save of the swimmer is damaged.", e);
        }
    }

    /// <summary>FNV-1a over the position, velocity, mode and breath.</summary>
    public ulong Digest()
    {
        ulong hash = 14695981039346656037;
        Vector3 p = Motor.Feet, v = Motor.Velocity;
        foreach (float value in (ReadOnlySpan<float>)[p.X, p.Y, p.Z, v.X, v.Y, v.Z, Breath, (int)Mode])
        {
            uint bits = BitConverter.SingleToUInt32Bits(value);
            for (int i = 0; i < 4; i++) hash = (hash ^ (bits >> (8 * i) & 0xFF)) * 1099511628211;
        }
        return hash;
    }
}

public sealed partial class CharacterMotor
{
    // Move with a velocity of the caller's making, without gravity, and take hold of a ledge when asked to.
    internal PhysicsContact Glide(Vector3 velocity, TraversalInput input, ReadOnlySpan<PhysicsBox> solids, ReadOnlySpan<MovingBox> platforms,
        ReadOnlySpan<WalkRamp> ramps, ClimbSettings s, float seconds, Terrain? terrain)
    {
        s.Validate(HalfSize);
        Release();
        var offset = Vector3.UnitY * HalfSize.Y;
        var center = Feet + offset;
        var contact = Physics3D.SweepWorld(ref center, ref velocity, HalfSize, solids, platforms, ramps, terrain, seconds);
        Feet = center - offset;
        Velocity = velocity;
        Grounded = contact.Grounded;
        _carrier = Grounded ? CarrierAt(Feet, platforms, seconds) : default;
        if (input.Grab) Hands = Reach(contact, input, solids, platforms, s, seconds, TraversalEvent.None).Mode == TraversalMode.Walking ? default : HandsAt(solids, platforms, s, seconds);
        return contact;
    }

    internal void Write(BinaryWriter writer)
    {
        foreach (var v in (ReadOnlySpan<Vector3>)[Feet, Velocity, _carrier])
        {
            writer.Write(v.X);
            writer.Write(v.Y);
            writer.Write(v.Z);
        }
        writer.Write(Grounded);
    }

    internal void Read(BinaryReader reader)
    {
        Vector3 Next() => new(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        Vector3 feet = Next(), velocity = Next(), carrier = Next();
        bool grounded = reader.ReadBoolean();
        if (!Physics3D.Finite(feet) || !Physics3D.Finite(velocity) || !Physics3D.Finite(carrier)) throw new InvalidDataException("The save of the swimmer is damaged.");
        Release();
        (Feet, Velocity, _carrier, Grounded) = (feet, velocity, carrier, grounded);
    }
}
