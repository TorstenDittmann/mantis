namespace MantisProject;

/// <summary>
/// How a big man in forty kilos of steel stands when nothing hurries him: feet wide and turned out, one leg carrying him, arms that hang clear of the
/// plates, the sword low beside him and the shield at his thigh. He fights from there too, with his guard down until he needs it.
/// </summary>
internal static class Weight
{
    public static readonly Pose Calm = new Key(0)
    {
        Hips = new(-.022f, .928f, .005f), Pelvis = new(-7, 1, 2.5f), Chest = new(-3, 7, -1.5f), Head = new(3, 5, 0),
        Grip = new(-.415f, .835f, .10f), Tip = new(-.34f, -.40f, .85f), Edge = new(-.10f, -.88f, -.46f), Fist = new(.375f, .90f, .13f), Board = new(.86f, .10f, .50f), ElbowR = .20f, ElbowL = .24f,
    }.On(Stances.Base);

    public static readonly Pose Stand = new Key(0)
    {
        Hips = new(-.018f, .898f, -.02f), Pelvis = new(-20, 3, 1), Chest = new(-25, 9, 0), Head = new(-1, 6, 0),
        Grip = new(-.450f, .865f, .175f), Tip = new(-.15f, -.25f, .957f), Edge = new(.03f, -.965f, -.25f), Fist = new(.225f, 1.07f, .34f), Board = new(.42f, .10f, .90f), ElbowR = .18f, ElbowL = .15f,
    }.On(Stances.Base);

    public static readonly (System.Numerics.Vector3 Left, System.Numerics.Vector3 Right) Feet = (new(.165f, .20f, 14), new(-.185f, -.20f, -44)), CalmFeet = (new(.185f, .085f, 20), new(-.175f, -.055f, -31));
}
