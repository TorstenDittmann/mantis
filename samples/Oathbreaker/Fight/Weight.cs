namespace MantisProject;

/// <summary>
/// How a big man in forty kilos of steel stands when nothing hurries him: upright on straight legs with his feet under his shoulders, the sword arm
/// hanging with the point toward the ground and the shield at his side. When somebody comes at him he takes a step back into a low, loose guard.
/// </summary>
internal static class Weight
{
    public static readonly Pose Calm = new Key(0)
    {
        Hips = new(-.008f, .974f, 0), Pelvis = new(-4, 0, 1), Chest = new(-5, 2, -.5f), Head = new(1, 4, 0),
        Grip = new(-.350f, .785f, .070f), Tip = new(-.05f, -.66f, .75f), Edge = new(0, -.75f, -.66f), ElbowR = -.24f, Fist = new(.315f, .905f, .17f), Board = new(.90f, .02f, .42f), BoardUp = new(0, .93f, -.36f),
    }.On(Stances.Base);

    public static readonly Pose Stand = new Key(0)
    {
        Hips = new(-.010f, .958f, -.010f), Pelvis = new(-14, 1, 0), Chest = new(-18, 4, 0), Head = new(-1, 4, 0),
        Grip = new(-.365f, .845f, .195f), Tip = new(.10f, -.20f, .97f), Edge = new(.04f, -.97f, -.20f), ElbowR = -.24f, Fist = new(.21f, 1.08f, .35f), Board = new(.42f, .03f, .91f),
    }.On(Stances.Base);

    /// <summary>He runs like a charge: his chest leads, the shield is before it and the sword points where he goes.</summary>
    public static readonly Pose Dash = new Key(0)
    {
        Hips = new(0, .905f, .040f), Pelvis = new(-7, 16, 0), Chest = new(-13, 31, 0), Head = new(0, 3, 0),
        Grip = new(-.345f, 1.02f, .335f), Tip = new(.13f, .30f, .94f), Edge = new(.05f, -.94f, .30f), ElbowR = -.12f, Fist = new(.150f, 1.17f, .47f), Board = new(.24f, .10f, .96f),
    }.On(Stances.Base);

    public static readonly (System.Numerics.Vector3 Left, System.Numerics.Vector3 Right) Feet = (new(.118f, .150f, 6), new(-.125f, -.150f, -30)), CalmFeet = (new(.118f, .040f, 11), new(-.118f, -.030f, -15));
}
