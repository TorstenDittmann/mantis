using System.Numerics;

namespace Mantis.Core;

/// <summary>A way across a place that cannot be walked. Combine the values to say which ones an agent may use.</summary>
[Flags]
public enum NavLinkKind { None = 0, Jump = 1, Climb = 2, Drop = 4, All = Jump | Climb | Drop }

/// <summary>
/// A one-way connection between two places on a <see cref="NavMesh"/>. From and To are feet positions. A climb starts in
/// front of an upright face along X or Z. Cost is in units of walking distance. Zero lets the mesh derive it from the time
/// that the move takes.
/// </summary>
public readonly record struct NavLink(NavLinkKind Kind, Vector3 From, Vector3 To, float Cost = 0);

/// <summary>What a body can do besides walking. The mesh finds jumps, climbs and drops within these limits.</summary>
public sealed record NavMoves
{
    public static NavMoves Default { get; } = new();

    /// <summary>The widest gap to jump, from ledge to ledge.</summary>
    public float JumpDistance { get; init; } = 3;
    /// <summary>The highest wall to climb.</summary>
    public float ClimbHeight { get; init; } = 4;
    /// <summary>The deepest fall, for drops and for jumps to a lower floor.</summary>
    public float DropHeight { get; init; } = 3;
    /// <summary>The fastest movement over the ground during a jump, in units per second.</summary>
    public float JumpPace { get; init; } = 4.5f;
    /// <summary>The walking speed next to a link. A link costs the distance walked at this speed in the same time.</summary>
    public float Pace { get; init; } = 2.4f;
    /// <summary>Extra cost of every link, in units of walking distance, so that agents do not hop to save a step.</summary>
    public float Effort { get; init; } = 1;
    /// <summary>The distance between two links along the same ledge.</summary>
    public float Spacing { get; init; } = 1;
    /// <summary>
    /// The settings of the <see cref="CharacterMotor"/>. JumpSpeed is the strongest jump, and shorter jumps use less. The
    /// step height comes from the mesh's body.
    /// </summary>
    public ClimbSettings Climb { get; init; } = ClimbSettings.Default;

    internal void Validate()
    {
        static bool Length(float v) => float.IsFinite(v) && v >= 0;
        if (!Length(JumpDistance) || !Length(ClimbHeight) || !Length(DropHeight) || !Length(Effort) ||
            !(Length(JumpPace) && JumpPace > 0) || !(Length(Pace) && Pace > 0) || !(Length(Spacing) && Spacing > 0))
            throw new ArgumentException("Expected finite distances and positive speeds and spacing.");
        if (!(Climb.Gravity > 0)) throw new ArgumentException("Jumps and drops need gravity.");
    }
}

/// <summary>The link that an agent is on. Progress runs from 0 to 1 and can set the time of a clip.</summary>
public readonly record struct NavCrossing(NavLink Link, float Seconds, float Duration)
{
    public float Progress => Duration > 0 ? Math.Clamp(Seconds / Duration, 0, 1) : 1;
}

/// <summary>
/// A link and the walk of a real <see cref="CharacterMotor"/> over it. The same controls drive the motor that tests the
/// link and the motor of a character in the game, so a link that exists is one that the motor can take.
/// </summary>
internal sealed class NavLeap(NavLink link)
{
    private const float Reached = .3f, Level = .1f;

    public readonly NavLink Link = link;
    public bool Tested;
    public ClimbSettings Settings = null!;
    /// <summary>The settings for a jump that follows a clip, which sets the speed of every tick.</summary>
    public ClimbSettings Paced => _paced ??= Settings with { Acceleration = 1000 };
    private ClimbSettings? _paced;
    /// <summary>The feet at the end of every tick. Empty if the motor did not arrive.</summary>
    public Vector3[] Track = [];
    public float Cost;
    /// <summary>The mesh cell under the end of the track.</summary>
    public object? Floor;

    public bool Open => Track.Length > 0;
    public Vector3 Land => Track[^1];
    public float Duration => Track.Length * Physics3D.TickSeconds;

    /// <summary>The slowest take-off that covers a jump at the pace, or null if the jump is too far or too high.</summary>
    public static float? TakeOff(in NavLink link, NavMoves moves)
    {
        float g = moves.Climb.Gravity, rise = link.To.Y - link.From.Y;
        float seconds = MathF.Max(Flat(link.To - link.From) / moves.JumpPace, .2f);
        float speed = MathF.Max(rise / seconds + g * seconds / 2, 2);
        if (rise > 0) speed = MathF.Max(speed, MathF.Sqrt(2 * g * (rise + .25f)));
        return speed <= moves.Climb.JumpSpeed ? speed : null;
    }

    /// <summary>
    /// The controls for one tick. Along is the share of the way over the ground that a jump should have covered at the end
    /// of this tick, for example from the root motion of a clip. Without it the pace is even.
    /// </summary>
    public TraversalInput Control(CharacterMotor motor, NavMoves moves, int tick, float seconds, float? along = null)
    {
        var way = Link.To - motor.Feet;
        var flat = new Vector2(way.X, way.Z);
        float left = MathF.Sqrt(flat.X * flat.X + flat.Y * flat.Y);
        if (Link.Kind == NavLinkKind.Climb)
        {
            if (motor.Mode != TraversalMode.Walking)
                return new(new Vector2(-motor.WallNormal.X, -motor.WallNormal.Z) * moves.Climb.ClimbSpeed, Grab: true);
            if (motor.Feet.Y < Link.To.Y - Level)
            {
                // Push straight into the face.
                var through = Link.To - Link.From;
                bool alongX = MathF.Abs(through.X) > MathF.Abs(through.Z);
                // Take the place where the hands fit.
                float aside = alongX ? Link.From.Z - motor.Feet.Z : Link.From.X - motor.Feet.X;
                aside = Math.Clamp(aside / seconds, -moves.Pace / 2, moves.Pace / 2);
                return new(alongX ? new(MathF.Sign(through.X) * moves.Pace, aside) : new(aside, MathF.Sign(through.Z) * moves.Pace), Grab: true);
            }
        }
        if (left < 1e-4f) return new(default, Jump: tick == 0 && Link.Kind == NavLinkKind.Jump);
        float speed = MathF.Min(moves.Pace, left / seconds);
        bool jump = Link.Kind == NavLinkKind.Jump && tick == 0;
        if (jump || !motor.Grounded)
        {
            // Reach the end when the fall does.
            float g = moves.Climb.Gravity, up = jump ? Settings.JumpSpeed : motor.Velocity.Y;
            float fall = up * up - 2 * g * way.Y, time = fall > 0 ? (up + MathF.Sqrt(fall)) / g : 0;
            speed = MathF.Min(left / MathF.Max(time, seconds), moves.JumpPace * 1.2f);
            // Step clear of the ledge first.
            if (Link.Kind == NavLinkKind.Drop) speed = MathF.Min(left / seconds, MathF.Max(speed, 1));
            else if (along is { } share)
            {
                var at = Link.From + (Link.To - Link.From) * Math.Clamp(share, 0, 1) - motor.Feet;
                return new(new Vector2(at.X, at.Z) / seconds, jump);
            }
        }
        return new(flat * (speed / left), jump);
    }

    /// <summary>Whether the motor stands at the end, or can no longer get there.</summary>
    public (bool Arrived, bool Failed) Check(CharacterMotor motor, int tick)
    {
        if (motor.Mode != TraversalMode.Walking || !motor.Grounded) return (false, false);
        float y = motor.Feet.Y;
        if (MathF.Abs(y - Link.To.Y) <= Level && Flat(Link.To - motor.Feet) <= Reached) return (true, false);
        return (false, y < MathF.Min(Link.From.Y, Link.To.Y) - Level - Settings.StepHeight || Link.Kind == NavLinkKind.Jump && tick > 2 && MathF.Abs(y - Link.To.Y) > Level);
    }

    private static float Flat(Vector3 v) => MathF.Sqrt(v.X * v.X + v.Z * v.Z);
}
