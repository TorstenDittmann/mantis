using System.Numerics;

namespace Mantis.Core;

/// <summary>
/// Sand, snow, mud or gravel in a <see cref="LooseGround"/>: how steep it lies, how far a load sinks in and how well it
/// grips. Pressures use the mass and length units of the game. The defaults suit kilograms and meters.
/// </summary>
public sealed record LooseMaterial(string Name)
{
    /// <summary>The steepest rise per unit at which it rests. One is 45°. Dry sand rests at about 0.6.</summary>
    public float Repose { get; init; } = .6f;

    /// <summary>
    /// How high a wall stands by itself, in world units, on top of <see cref="Repose"/>. Dry sand has none. Mud and
    /// pressed snow keep the walls of a rut. Material that has just slid or been poured has none until it is pressed.
    /// </summary>
    public float Cohesion { get; init; }

    /// <summary>How fast it slides, from just above 0 for thick mud to 1 for dry sand.</summary>
    public float Flow { get; init; } = 1;

    /// <summary>
    /// The pressure that it carries for each unit it is pressed down. At 800,000 N/m² per meter a wheel that puts 60,000 N/m²
    /// on the ground sinks 7.5 cm. A second wheel in the same rut sinks only if it presses harder.
    /// </summary>
    public float Firmness { get; init; } = 800_000;

    /// <summary>
    /// The largest share of its height that it loses under a load, from 0 to 0.9. The rest is pushed aside. Fresh snow
    /// has about 0.6, sand 0.1.
    /// </summary>
    public float Packing { get; init; } = .1f;

    /// <summary>Friction as a share of that of the ground's body, on untouched material.</summary>
    public float Grip { get; init; } = .7f;

    /// <summary>The same where a load has pressed it firm, such as in a rut.</summary>
    public float PackedGrip { get; init; } = .9f;

    /// <summary>How deep a tread digs for each unit that it slips, in world units.</summary>
    public float Churn { get; init; } = .02f;

    internal void Check()
    {
        ArgumentException.ThrowIfNullOrEmpty(Name);
        if (!(Repose is > 0 and <= 10)) throw new ArgumentException($"{Name}: expected a Repose in (0, 10].");
        if (!(Cohesion is >= 0 and <= 10)) throw new ArgumentException($"{Name}: expected a Cohesion in [0, 10].");
        if (!(Flow is > 0 and <= 1)) throw new ArgumentException($"{Name}: expected a Flow in (0, 1].");
        if (!(Firmness > 0) || !float.IsFinite(Firmness)) throw new ArgumentException($"{Name}: expected a positive Firmness.");
        if (!(Packing is >= 0 and <= .9f)) throw new ArgumentException($"{Name}: expected a Packing in [0, 0.9].");
        if (!(Grip is >= 0 and <= 10) || !(PackedGrip is >= 0 and <= 10)) throw new ArgumentException($"{Name}: expected grips in [0, 10].");
        if (!(Churn is >= 0 and <= 1)) throw new ArgumentException($"{Name}: expected a Churn in [0, 1].");
    }
}

/// <summary>What lies at one place of a <see cref="LooseGround"/>.</summary>
/// <param name="Material">The material, or null where the hard ground shows.</param>
/// <param name="Depth">How much of it lies on the hard ground, in world units.</param>
/// <param name="Rise">How far the surface lies above where it was untouched. Negative in a rut.</param>
/// <param name="Pressed">How far loads have pressed it down since it last moved, in world units.</param>
/// <param name="Loosened">From 0 for untouched or pressed material to 1 for material that has just slid or been poured.</param>
/// <param name="Grip">The share of the ground's friction that it leaves.</param>
public readonly record struct LooseSpot(LooseMaterial? Material, float Depth, float Rise, float Pressed, float Loosened, float Grip);

/// <summary>
/// One press into a <see cref="LooseGround"/> in the latest tick: a foot, or where a body touched. Use it for sounds, dust and marks.
/// </summary>
/// <param name="Body">The body in the rigid world, or -1 for a press that the game made.</param>
/// <param name="Position">The middle of the pressed surface.</param>
/// <param name="Depth">How far it went down in this tick.</param>
/// <param name="Slip">How the body slid over the ground, in world units per second.</param>
/// <param name="Load">The force on the ground.</param>
/// <param name="Moved">The volume that the slip threw back.</param>
public readonly record struct LoosePress(int Body, LooseMaterial Material, Vector3 Position, float Depth, Vector3 Slip, float Load, float Moved);
