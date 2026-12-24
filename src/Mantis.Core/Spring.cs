using System.Numerics;

namespace Mantis.Core;

/// <summary>
/// Pulls a value toward a target that may move at any time, and keeps its speed when it does. Use it for recoil, a
/// swinging sign, a needle or a menu. The value and its velocity are the caller's own fields, so they are saved like
/// any other state. It is stable at every stiffness and step, and the same inputs give the same bits on every runtime.
/// </summary>
/// <param name="Hertz">Swings per second. Higher is stiffer.</param>
/// <param name="Damping">1 arrives without passing the target, less swings past it, and more creeps up to it.</param>
public readonly record struct Spring(float Hertz, float Damping = 1)
{
    private const int Substeps = 4;

    /// <summary>Move on by some seconds, usually 1/60. Zero seconds change nothing.</summary>
    public void Step(ref float value, ref float velocity, float target, float seconds)
    {
        var (step, pull, keep) = Prepare(seconds);
        for (int i = 0; i < Substeps; i++)
        {
            velocity = (velocity + (target - value) * pull) * keep;
            value += velocity * step;
        }
    }

    /// <inheritdoc cref="Step(ref float, ref float, float, float)"/>
    public void Step(ref Vector2 value, ref Vector2 velocity, Vector2 target, float seconds)
    {
        var (step, pull, keep) = Prepare(seconds);
        for (int i = 0; i < Substeps; i++)
        {
            velocity = (velocity + (target - value) * pull) * keep;
            value += velocity * step;
        }
    }

    /// <inheritdoc cref="Step(ref float, ref float, float, float)"/>
    public void Step(ref Vector3 value, ref Vector3 velocity, Vector3 target, float seconds)
    {
        var (step, pull, keep) = Prepare(seconds);
        for (int i = 0; i < Substeps; i++)
        {
            velocity = (velocity + (target - value) * pull) * keep;
            value += velocity * step;
        }
    }

    // Implicit Euler: the force of the end of the step, so no stiffness can overshoot into a blow-up.
    private (float Step, float Pull, float Keep) Prepare(float seconds)
    {
        if (!(Hertz > 0) || !float.IsFinite(Hertz) || !(Damping >= 0) || !float.IsFinite(Damping))
            throw new InvalidOperationException("A spring needs a finite frequency above zero and a damping of zero or more.");
        if (!(seconds >= 0) || !float.IsFinite(seconds)) throw new ArgumentOutOfRangeException(nameof(seconds));
        float step = seconds / Substeps, omega = Hertz * MathF.Tau, pull = step * omega * omega;
        return (step, pull, 1 / (1 + 2 * step * Damping * omega + step * pull));
    }
}
