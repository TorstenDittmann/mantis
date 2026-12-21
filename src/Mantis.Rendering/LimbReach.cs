using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// Eases one hand or foot onto a world-space hold and off it again. The weight ramps when the hold appears or goes
/// away, and a hold that jumps is approached over the same time. A hold that moves smoothly is followed exactly.
/// For a two-handed object, use one reach per hand and pass <c>pose.Child(grip)</c> of the object's pose to each.
/// </summary>
public sealed class LimbReach
{
    private Vector3 _target, _offset;
    private Quaternion _rotation = Quaternion.Identity, _turn = Quaternion.Identity;
    private float _weight, _ease = 1;

    /// <param name="limb">The limb's index in the solver.</param>
    /// <param name="seconds">How long a grab, a release or a jump takes.</param>
    /// <param name="jump">A target that moves farther than this in one tick is a new hold.</param>
    public LimbReach(int limb, float seconds = .18f, float jump = .1f)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(limb);
        if (!(seconds > 0 && float.IsFinite(seconds))) throw new ArgumentOutOfRangeException(nameof(seconds));
        if (!(jump >= 0)) throw new ArgumentOutOfRangeException(nameof(jump));
        (Limb, Seconds, Jump) = (limb, seconds, jump);
    }

    public int Limb { get; }
    public float Seconds { get; }
    public float Jump { get; }
    /// <summary>The goal's current weight. One while the hold is fully taken.</summary>
    public float Weight => Smooth(_weight);

    /// <summary>Advance by one tick toward a hold, or toward the animated pose if it is null.</summary>
    public IkGoal Update(JointPose? hold, float seconds)
    {
        if (!(seconds > 0 && float.IsFinite(seconds))) throw new ArgumentOutOfRangeException(nameof(seconds));
        float step = seconds / Seconds;
        if (hold is { } h)
        {
            if (!SkinnedModel.Finite(h.Position) || !(h.Rotation.LengthSquared() is > 1e-12f and < float.PositiveInfinity))
                throw new ArgumentException("Expected a finite hold.", nameof(hold));
            var rotation = Quaternion.Normalize(h.Rotation);
            if (_weight == 0) (_offset, _turn, _ease) = (default, Quaternion.Identity, 1);
            else if (Vector3.Distance(h.Position, _target) > Jump)
            {
                var (offset, turn) = Remaining();
                (_offset, _turn, _ease) = (_target + offset - h.Position,
                    Quaternion.Normalize(turn * _rotation * Quaternion.Inverse(rotation)), 0);
            }
            (_target, _rotation) = (h.Position, rotation);
            _weight = MathF.Min(1, _weight + step);
        }
        else _weight = MathF.Max(0, _weight - step);
        _ease = MathF.Min(1, _ease + step);
        var (rest, spin) = Remaining();
        return new(Limb, _target + rest) { Rotation = Quaternion.Normalize(spin * _rotation), Weight = Weight };
    }

    private (Vector3, Quaternion) Remaining()
    {
        float left = 1 - Smooth(_ease);
        return left == 0 ? (default, Quaternion.Identity) : (_offset * left, Quaternion.Slerp(Quaternion.Identity, _turn, left));
    }

    private static float Smooth(float t) => t * t * (3 - 2 * t);

    /// <summary>Everything the reach remembers, for checkpoints.</summary>
    public LimbReachState Snapshot
    {
        get => new(_target, _offset, _rotation, _turn, _weight, _ease);
        set => (_target, _offset, _rotation, _turn, _weight, _ease) = value;
    }

    public void Reset() => Snapshot = new(default, default, Quaternion.Identity, Quaternion.Identity, 0, 1);
}

public readonly record struct LimbReachState(Vector3 Target, Vector3 Offset, Quaternion Rotation, Quaternion Turn, float Weight, float Ease);

/// <summary>A rung position for one limb. <paramref name="Moving"/> is true between two rungs.</summary>
public readonly record struct RungHold(Vector3 Position, bool Moving);

/// <summary>
/// A ladder with evenly spaced rungs. <see cref="Hold"/> gives each limb a rung as a function of the body's height
/// alone, so climbing down reverses climbing up and a seek needs no state.
/// </summary>
/// <param name="FirstRung">Middle of the lowest rung.</param>
/// <param name="Normal">Horizontal direction from the ladder toward the climber.</param>
public readonly record struct Ladder(Vector3 FirstRung, Vector3 Normal, float Spacing, int Rungs)
{
    /// <summary>Share of the cycle a limb rests on its rung. One cycle climbs two rungs.</summary>
    public float Rest { get; init; } = .62f;
    /// <summary>How far a moving limb swings out from the ladder.</summary>
    public float Clearance { get; init; } = .08f;

    /// <param name="height">World height of the climber's origin.</param>
    /// <param name="reach">How far above the origin this limb prefers to hold, such as shoulder height.</param>
    /// <param name="side">Distance from the middle. Positive is the climber's right.</param>
    /// <param name="phase">Offset in the cycle from 0 to 1. Give a hand and the opposite foot 0 and the others .5.</param>
    public RungHold Hold(float height, float reach, float side, float phase)
    {
        var normal = Normal with { Y = 0 };
        if (!(Spacing > 0 && float.IsFinite(Spacing)) || Rungs < 1 || !(Rest is > 0 and < 1) ||
            !(normal.LengthSquared() is > 1e-12f and < float.PositiveInfinity) || !float.IsFinite(Clearance))
            throw new InvalidOperationException("Expected a horizontal normal, positive spacing, a rung and a rest share between 0 and 1.");
        if (!float.IsFinite(height) || !float.IsFinite(reach) || !float.IsFinite(side) || !float.IsFinite(phase))
            throw new ArgumentException("Expected a finite height, reach, side and phase.");
        normal = Vector3.Normalize(normal);
        float cycle = (height - FirstRung.Y) / (2 * Spacing) + phase;
        float k = MathF.Floor(cycle), u = cycle - k;
        // The rung nearest to the preferred reach in the middle of the first rest, then two more each cycle.
        float first = MathF.Round(reach / Spacing + Rest - 2 * phase) + 2 * k;
        float from = Math.Clamp(first, 0, Rungs - 1), to = Math.Clamp(first + 2, 0, Rungs - 1);
        float t = MathF.Max(0, (u - Rest) / (1 - Rest));
        bool moving = t > 0 && to != from;
        var right = Vector3.Cross(Vector3.UnitY, normal);
        var at = FirstRung + right * side + Vector3.UnitY * (Spacing * float.Lerp(from, to, t * t * (3 - 2 * t)));
        if (moving) at += normal * (Clearance * MathF.Sin(MathF.PI * t));
        return new(at, moving);
    }
}
