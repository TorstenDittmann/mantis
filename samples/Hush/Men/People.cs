using System.Numerics;

namespace MantisProject;

internal enum Arm { None, Crowbar, Pistol }

/// <summary>Who comes in, and what each of them is like.</summary>
/// <param name="Wave">The visit he comes with, from 0.</param>
/// <param name="Steady">How slowly fear grows. The boy is at .7, the old soldier at 1.7.</param>
/// <param name="Lamp">How bright and wide his lantern is.</param>
/// <param name="Cowers">Whether he hides in a corner instead of running for the door.</param>
/// <param name="Coat">The dye of coat, trousers and cap.</param>
/// <param name="Girth">How much belly he has.</param>
/// <param name="Skirt">The length of his coat below the waist in meters, or zero for a jacket.</param>
/// <param name="Beard">None at 0, stubble around .3, and a full one toward 1.</param>
internal sealed record Person(string Name, string Title, int Wave, float Steady, float Pace, float Lamp, Arm Arm, bool Cowers, float Tall, Vector3 Coat, Vector3 Trousers, Vector3 Cap, Hat Hat, float Girth, float Skirt, float Beard, Vector3 Hair, string? Follows = null)
{
    public float Nose => (Name.Length * 37 % 10) / 5f - .8f;
    public float Jaw => (Title.Length * 53 % 11) / 5f - .9f;
    /// <summary>Cold and wind on eight faces.</summary>
    public Vector3 Skin => Name switch { "tom" => new(1, .93f, .88f), "finch" => new(1, .88f, .8f), "harrow" => new(.86f, .84f, .82f), "oakes" => new(1, .8f, .72f), _ => new(.95f, .87f, .8f) };

    private static Vector3 Dye(int rgb) => new((rgb >> 16) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);

    public static readonly Person[] All =
    [
        new("tom", "Tom", 0, .7f, 1.45f, 1, Arm.None, true, .95f, Dye(0x9a8a6c), Dye(0x6c675e), Dye(0x7a6a55), Hat.Cap, -.3f, 0, 0, Dye(0x6a4a2c)),
        new("wick", "Wick", 0, 1.1f, 1.3f, 1, Arm.Crowbar, false, .98f, Dye(0x4e5a52), Dye(0x5a4c3e), Dye(0x2c2c30), Hat.Bowler, 0, .42f, .35f, Dye(0x2c241e)),
        new("barlow", "Barlow", 1, 1.45f, 1.5f, 1.15f, Arm.Crowbar, false, 1.05f, Dye(0x5d3a30), Dye(0x39393e), Dye(0x1e1c1c), Hat.Bowler, .8f, .5f, .9f, Dye(0x3a2418)),
        new("finch", "Finch", 1, .75f, 1.6f, 1, Arm.None, false, .94f, Dye(0x7d7f4c), Dye(0x57483c), Dye(0x8c7b55), Hat.Cap, -.2f, 0, .25f, Dye(0x8a4a22), "barlow"),
        new("ned", "Ned", 1, 1.1f, 1.4f, 1, Arm.Pistol, false, 1, Dye(0x3f5a78), Dye(0x46423c), Dye(0x55504a), Hat.Cap, .1f, 0, .4f, Dye(0x4a3a28)),
        new("harrow", "Canon Harrow", 2, 1.7f, 1.35f, 1.5f, Arm.None, false, 1.02f, Dye(0x1a191c), Dye(0x161618), Dye(0x101012), Hat.Brim, 0, .86f, 0, Dye(0x8c8a86)),
        new("pike", "Pike", 2, 1.5f, 1.5f, 1.2f, Arm.Pistol, false, 1.02f, Dye(0x5e2c27), Dye(0x2f3440), Dye(0x262a33), Hat.Top, .1f, .55f, .55f, Dye(0x241a14), "harrow"),
        new("oakes", "Oakes", 2, .95f, 1.4f, 1.1f, Arm.Crowbar, true, 1.07f, Dye(0x8a7a5a), Dye(0x5b5346), Dye(0x4c4236), Hat.None, 1.25f, .3f, 1, Dye(0x5c4230), "harrow"),
    ];
}
