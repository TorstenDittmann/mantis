using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Core;

namespace MantisProject;

/// <summary>What the race knows about one kart besides its bodies. It holds only numbers, so a checkpoint copies it as it is.</summary>
[StructLayout(LayoutKind.Sequential, Pack = 4)]
internal struct Kart
{
    /// <summary>Units driven since the line, over all laps. Before the start it is negative.</summary>
    public float Way;
    /// <summary>Units to the left of the middle.</summary>
    public float Left;
    /// <summary>How far a slide has charged, from 0 to 1.</summary>
    public float Charge;
    /// <summary>The steering that the wheels and the driver show.</summary>
    public float Steer;
    /// <summary>Which way it slides: 1 right, -1 left, 0 not at all.</summary>
    public int Slide;
    /// <summary>Ticks of push that are left, of spinning around, and of safety after that.</summary>
    public int Push, Spin, Safe;
    public int Peas;
    public int Air, Lost, Stuck;
    /// <summary>The tick in which it crossed the line for the last time, or 0.</summary>
    public int Home;
    /// <summary>Its place in the race, from 0.</summary>
    public int Rank;
    /// <summary>How long the player has held the button to leave.</summary>
    public int Leaving;
    /// <summary>Where its camera looks, now and one tick ago.</summary>
    public Vector3 Look, LookBefore;
}


/// <summary>A pea that rolls along the track until it meets a kart.</summary>
[StructLayout(LayoutKind.Sequential, Pack = 4)]
internal struct Pea
{
    /// <summary>Whose it is, from 1. A free entry has 0.</summary>
    public int Owner;
    public float Way, Left;
    public int Age;
}

internal static class KartDesign
{
    public const float Radius = .3f, TireWidth = .3f, Stand = Radius + .06f;

    public static readonly VehicleDesign Design = new()
    {
        Chassis =
        [
            RigidShape.Box(new(.62f, .14f, 1.02f), new(0, -.02f, 0), density: 300),
            RigidShape.Box(new(.36f, .34f, .4f), new(0, .42f, -.2f), density: 40),
        ],
        Wheels =
        [
            new(new(.68f, -.06f, .72f), Radius, Steered: true), new(new(-.68f, -.06f, .72f), Radius, Steered: true),
            new(new(.68f, -.06f, -.7f), Radius), new(new(-.68f, -.06f, -.7f), Radius)
        ],
        Grip = 2.2f,
        SuspensionHertz = 3.6f,
        SuspensionDamping = .55f,
        Bump = .1f,
        Droop = .08f,
        TopSpeed = 34,
        Acceleration = 15,
        ReverseSpeed = 8,
        Braking = 18,
        Coasting = 1.6f,
        Cornering = 24,
        MaxSteer = .6f,
        SteerSpeed = 4
    };
}
