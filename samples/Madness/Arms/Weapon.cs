using System.Numerics;

namespace MantisProject;

/// <summary>A blow or a shot on its way.</summary>
/// <param name="Harm">How much of a man's life it takes, from 0 to 1. An Old One has the life of six men.</param>
/// <param name="Kind">"bullet", "axe", "fire", "blast", "light", "claw", "disturb", "block" or "crush". Each kind of being answers differently.</param>
/// <param name="By">Who caused it, such as "hero".</param>
internal readonly record struct Hit(Vector3 From, Vector3 Way, float Harm, string Kind, string By)
{
    /// <summary>Where it landed.</summary>
    public Vector3 At { get; init; }
    /// <summary>What it landed on, such as "head" or "arm2". See <see cref="Being.Meets"/>.</summary>
    public string Part { get; init; } = "body";
    /// <summary>A blow that throws whoever takes it off balance, from 0 to 1 and more.</summary>
    public float Weight { get; init; }
}

/// <summary>Something to fight with.</summary>
/// <param name="Holds">Rounds before it must be loaded again. Zero needs none.</param>
/// <param name="Between">Seconds from one shot to the next, and how long loading it from empty takes.</param>
internal sealed record Weapon(string Id, string Name, string Kind, float Harm, int Holds, float Between, float Load, float Reach)
{
    /// <summary>Seconds to open it, to put in <see cref="Clip"/> rounds, and to close it.</summary>
    public float Open { get; init; }
    public float Insert { get; init; }
    public float Close { get; init; }
    public int Clip { get; init; } = 1;
    /// <summary>Degrees of the kick upward, and how far a shot strays without aiming, in radians.</summary>
    public float Kick { get; init; }
    public float Stray { get; init; }
    public float Weight { get; init; }
    /// <summary>It leaves the hand, or a shell leaves the barrel, and does its work where it lands.</summary>
    public string? Throws { get; init; }
    /// <summary>It is a thing in the hand that is thrown and gone.</summary>
    public bool Thrown => Throws != null && Id != "flare";
    /// <summary>How much larger the world looks along the sights.</summary>
    public float Zoom { get; init; } = 1;

    public static readonly Weapon
        Axe = new("axe", "Ice axe", "axe", .8f, 0, .5f, 0, 2.3f) { Weight = .55f },
        Revolver = new("revolver", "Revolver", "bullet", .42f, 6, .36f, 3.9f, 80) { Open = .7f, Insert = .42f, Close = .4f, Kick = 3.4f, Stray = .028f, Weight = .3f, Zoom = .82f },
        Rifle = new("rifle", "Seal rifle", "bullet", 1.15f, 5, 1.15f, 2.9f, 400) { Open = .5f, Insert = .52f, Close = .45f, Clip = 1, Kick = 5.5f, Stray = .045f, Weight = .8f, Zoom = .66f },
        Flare = new("flare", "Flare pistol", "fire", .7f, 1, .5f, 1.9f, 60) { Open = .5f, Insert = .7f, Close = .45f, Kick = 5, Stray = .02f, Weight = .5f, Throws = "flare", Zoom = .9f },
        Dynamite = new("dynamite", "Dynamite", "blast", 5, 1, .7f, .5f, 24) { Insert = .5f, Throws = "dynamite" },
        Bottle = new("bottle", "Fire bottle", "fire", .8f, 1, .7f, .5f, 24) { Insert = .5f, Throws = "bottle" },
        Lamp = new("lamp", "Paraffin lamp", "fire", .8f, 1, .7f, .5f, 24) { Insert = .5f, Throws = "lamp" },
        Disturber = new("disturber", "Disturbance", "disturb", 2.5f, 8, .6f, 2, 120) { Insert = 2, Clip = 8, Kick = 1.5f, Stray = .004f, Weight = 1.2f };
    public static readonly Weapon[] All = [Axe, Revolver, Rifle, Flare, Dynamite, Bottle, Lamp, Disturber];
}
