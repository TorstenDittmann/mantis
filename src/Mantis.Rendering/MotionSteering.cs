using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// Where a character should be and which way it should face at one of the <see cref="MotionFeatures.Horizons"/>,
/// in its current frame: X is its left, Y its +Z front, and a positive turn is to the left.
/// </summary>
public readonly record struct MotionTarget(Vector2 Position, float Turn);

/// <summary>
/// Turns a wish, such as a stick direction, into a smooth body that speeds up, brakes and turns, and predicts its
/// path. Critically damped springs drive the velocity and the heading, so the prediction is exact while the wish
/// stays the same. All positions are world XZ. A value type, so a copy is a checkpoint.
/// </summary>
public record struct MotionSteering
{
    /// <summary>Seconds until half of a change in velocity is done. Match it to how fast the clips speed up and brake.</summary>
    public float VelocityHalfLife
    {
        readonly get;
        init => field = value > 0 && float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(nameof(value));
    } = .3f;

    /// <summary>Seconds until half of a change in heading is done.</summary>
    public float TurnHalfLife
    {
        readonly get;
        init => field = value > 0 && float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(nameof(value));
    } = .22f;

    public Vector2 Position { get; set; }
    public Vector2 Velocity { get; set; }
    public Vector2 Acceleration { get; set; }
    /// <summary>Heading in radians. It adds up over turns and is never wrapped.</summary>
    public float Yaw { get; set; }
    public float TurnRate { get; set; }
    /// <summary>The velocity that the body approaches. Set it only to restore a snapshot.</summary>
    public Vector2 WishedVelocity { get; set; }
    /// <summary>
    /// The heading that the body approaches, less than a half turn away when it was wished for. Use
    /// <see cref="Wish"/> to change it. Set it only to restore a snapshot.
    /// </summary>
    public float WishedYaw { get; set; }

    public MotionSteering() { }

    /// <summary>Set the wish. The heading is turned toward the shorter way round.</summary>
    public void Wish(Vector2 velocity, float yaw)
    {
        if (!float.IsFinite(velocity.X) || !float.IsFinite(velocity.Y)) throw new ArgumentOutOfRangeException(nameof(velocity));
        if (!float.IsFinite(yaw)) throw new ArgumentOutOfRangeException(nameof(yaw));
        WishedVelocity = velocity;
        // Keep the side of a half turn that is under way. Otherwise a rounding error could reverse it.
        if (MathF.Abs(MathF.IEEERemainder(yaw - WishedYaw, MathF.Tau)) > 1e-4f) WishedYaw = RigSpace.Unwrap(yaw, Yaw);
    }

    /// <summary>The heading that faces along a world XZ direction.</summary>
    public static float Heading(Vector2 direction) => MathF.Atan2(direction.X, direction.Y);

    public void Update(float seconds) => this = After(seconds);

    /// <summary>The body after some seconds of the same wish.</summary>
    public readonly MotionSteering After(float seconds)
    {
        if (!(seconds >= 0 && float.IsFinite(seconds))) throw new ArgumentOutOfRangeException(nameof(seconds));
        if (!(VelocityHalfLife > 0 && TurnHalfLife > 0)) throw new InvalidOperationException("Create the steering with new(), not default.");
        var next = this;
        float y = 2 * Ln2 / VelocityHalfLife, e = MathF.Exp(-y * seconds);
        var j0 = Velocity - WishedVelocity;
        var j1 = Acceleration + j0 * y;
        next.Position = Position + WishedVelocity * seconds + j1 / (y * y) + j0 / y - e * (j1 / (y * y) + (j0 + j1 * seconds) / y);
        next.Velocity = WishedVelocity + e * (j0 + j1 * seconds);
        next.Acceleration = e * (Acceleration - j1 * y * seconds);
        y = 2 * Ln2 / TurnHalfLife;
        e = MathF.Exp(-y * seconds);
        float k0 = Yaw - WishedYaw, k1 = TurnRate + k0 * y;
        next.Yaw = WishedYaw + e * (k0 + k1 * seconds);
        next.TurnRate = e * (TurnRate - k1 * y * seconds);
        return next;
    }

    /// <summary>
    /// Predict the path at each horizon, seen from where the character really is. A character that fell behind is
    /// then asked to catch up.
    /// </summary>
    public readonly void Predict(ReadOnlySpan<float> horizons, Vector2 position, float yaw, Span<MotionTarget> targets)
    {
        if (targets.Length != horizons.Length) throw new ArgumentException("Expected one target per horizon.", nameof(targets));
        for (int i = 0; i < horizons.Length; i++)
        {
            var then = After(horizons[i]);
            targets[i] = new(RootStep.Rotate(then.Position - position, -yaw), then.Yaw - yaw);
        }
    }

    /// <summary>
    /// The correction that brings a character moved by its animation back toward this body: a share of the remaining
    /// distance, but never more than a fraction of the ground it covered in this step. A correction makes planted feet
    /// slide by the same distance, so it stays small and stops when the character stands.
    /// </summary>
    public readonly (Vector2 Move, float Turn) Correct(Vector2 position, float yaw, RootStep step, float seconds,
        float halfLife = .3f, float fraction = .15f)
    {
        if (!(seconds > 0 && float.IsFinite(seconds))) throw new ArgumentOutOfRangeException(nameof(seconds));
        if (!(halfLife > 0)) throw new ArgumentOutOfRangeException(nameof(halfLife));
        if (!(fraction >= 0 && float.IsFinite(fraction))) throw new ArgumentOutOfRangeException(nameof(fraction));
        float share = 1 - MathF.Exp(-Ln2 * seconds / halfLife);
        var move = (Position - position) * share;
        float limit = step.Move.Length() * fraction, length = move.Length();
        if (length > limit) move *= limit / length;
        float turn = (Yaw - yaw) * share, most = MathF.Abs(step.Turn) * fraction + step.Move.Length() * fraction;
        return (move, Math.Clamp(turn, -most, most));
    }

    private const float Ln2 = .6931472f;
}
