using System.Numerics;

namespace MantisProject;

/// <summary>
/// The knight's own way with the sword. They are the cuts of <see cref="Swordsman"/>, but he is a big man and puts all of
/// himself behind each. The weight goes onto the back foot and the body turns away, the blade comes last and lags behind the
/// hand, and after the blow it carries him on until he catches it. The cut itself is as fast as ever.
/// </summary>
internal static class Blows
{
    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    /// <summary>From the right shoulder down across the body.</summary>
    public static readonly Move Cut1 = new("cut1", 58)
    {
        Cost = 15, Next = 32, Free = 36, Aim = 17, Turn = 11, Reach = 1.44f, Yield = 13, Steady = (12, 22), Then = [(Act.Light, "cut2"), (Act.Heavy, "heavy")],
        Cuts = [new(17, 21, 23, 17) { Stop = 7, Push = .9f, Flings = 1.25f }], Way = [new(6, -.03f), new(11, .02f), new(19, .66f), new(28, .80f)],
        Steps = [new(Foot.Left, 10.5f, 17.5f, .14f, .38f, 5), new(Foot.Right, 25, 38, -.16f, -.24f, -40)],
        Keys =
        [
            new(4) { Hips = V(-.045f, .872f, -.05f), Pelvis = V(-34, 2, 0), Chest = V(-40, 6, 3), Grip = V(-.45f, 1.10f, .07f), Tip = V(-.26f, .62f, .74f), Fist = V(.17f, 1.16f, .39f), ElbowR = .25f },
            new(8) { Hips = V(-.078f, .869f, -.10f), Pelvis = V(-46, 1, 0), Chest = V(-64, 0, 7), Grip = V(-.45f, 1.42f, -.11f), Tip = V(-.34f, .86f, -.38f), Fist = V(.11f, 1.27f, .45f), ElbowR = .4f },
            new(12) { Hips = V(-.090f, .868f, -.115f), Pelvis = V(-50, 1, 0), Chest = V(-76, -3, 9), Grip = V(-.44f, 1.58f, -.22f), Tip = V(-.20f, .46f, -.86f), Fist = V(.09f, 1.30f, .46f), ElbowR = .5f, Still = true },
            new(14.5f) { Hips = V(-.060f, .885f, -.05f), Pelvis = V(-40, 3, 0), Chest = V(-72, -1, 8), Grip = V(-.46f, 1.62f, -.14f), Tip = V(-.24f, .30f, -.92f), Fist = V(.12f, 1.26f, .43f), ElbowR = .5f },
            new(17) { Hips = V(-.005f, .885f, .08f), Pelvis = V(-12, 7, 0), Chest = V(-36, 9, 4), Grip = V(-.39f, 1.50f, .28f), Tip = V(-.74f, .54f, .40f), Fist = V(.18f, 1.16f, .32f), ElbowR = .3f },
            new(19) { Pelvis = V(4, 9, 0), Chest = V(-2, 18, 0), Grip = V(-.12f, 1.28f, .60f), Tip = V(-.08f, .04f, 1) },
            new(21) { Hips = V(.030f, .840f, .15f), Pelvis = V(14, 10, 0), Chest = V(26, 23, -4), Grip = V(.16f, 1.02f, .50f), Tip = V(.78f, -.36f, .52f), Fist = V(.26f, 1.06f, .12f) },
            new(25) { Hips = V(.040f, .815f, .17f), Pelvis = V(23, 10, 0), Chest = V(47, 25, -8), Grip = V(.28f, .87f, .22f), Tip = V(.80f, -.44f, -.40f), Board = V(.70f, .05f, .7f), ElbowR = 0 },
            new(31) { Hips = V(.042f, .810f, .16f), Pelvis = V(24, 10, 0), Chest = V(50, 26, -8), Grip = V(.28f, .84f, .17f), Tip = V(.76f, -.46f, -.46f), Fist = V(.27f, 1.04f, .12f), Still = true },
            new(42) { Hips = V(.015f, .860f, .07f), Pelvis = V(-4, 8, 0), Chest = V(12, 17, -3), Grip = V(-.04f, .92f, .34f), Tip = V(.56f, -.10f, .82f), Fist = V(.22f, 1.10f, .24f) },
        ],
    };

    /// <summary>The backhand, level at the height of the ribs, with a passing step.</summary>
    public static readonly Move Cut2 = new("cut2", 60)
    {
        Cost = 15, Next = 33, Free = 37, Aim = 16, Turn = 10, Reach = 1.44f, Yield = 12, Steady = (11, 21), Then = [(Act.Light, "cut3"), (Act.Heavy, "heavy")],
        Cuts = [new(16, 20, 24, 17) { Stop = 7, Push = .9f, Flings = 1.25f }], Way = [new(5, 0), new(9, .04f), new(18, .70f), new(28, .84f)],
        Steps = [new(Foot.Right, 6, 16, -.14f, .34f, -14), new(Foot.Left, 26, 39, .14f, .20f, 6)],
        Keys =
        [
            new(0) { Hips = V(.042f, .812f, .15f), Pelvis = V(24, 10, 0), Chest = V(49, 26, -8), Grip = V(.28f, .85f, .18f), Tip = V(.77f, -.46f, -.44f), Fist = V(.27f, 1.04f, .12f), Board = V(.70f, .05f, .7f) },
            new(7) { Hips = V(.072f, .850f, -.02f), Pelvis = V(33, 5, 0), Chest = V(66, 10, -9), Grip = V(.31f, 1.12f, .06f), Tip = V(.52f, .16f, -.84f), Fist = V(.27f, 1.00f, .05f), ElbowR = .45f },
            new(11) { Hips = V(.066f, .858f, -.01f), Pelvis = V(31, 4, 0), Chest = V(70, 7, -9), Grip = V(.29f, 1.24f, .02f), Tip = V(.28f, .20f, -.94f), Fist = V(.27f, 1.00f, .05f), ElbowR = .55f, Still = true },
            new(16) { Hips = V(.010f, .862f, .10f), Pelvis = V(6, 7, 0), Chest = V(29, 11, -2), Grip = V(.21f, 1.28f, .42f), Tip = V(.91f, .10f, .40f), ElbowR = .5f },
            new(18) { Pelvis = V(-12, 8, 0), Chest = V(1, 14, 0), Grip = V(-.07f, 1.25f, .61f), Tip = V(.10f, .02f, 1), Fist = V(.31f, 1.05f, .04f) },
            new(20) { Hips = V(-.028f, .838f, .16f), Pelvis = V(-27, 8, 0), Chest = V(-32, 14, 4), Grip = V(-.38f, 1.19f, .45f), Tip = V(-.82f, -.02f, .54f), Fist = V(.27f, 1.12f, .14f) },
            new(25) { Hips = V(-.045f, .828f, .17f), Pelvis = V(-39, 7, 0), Chest = V(-63, 12, 7), Grip = V(-.57f, 1.15f, .07f), Tip = V(-.86f, .06f, -.50f), Fist = V(.14f, 1.18f, .40f), ElbowR = .15f },
            new(31) { Hips = V(-.046f, .826f, .16f), Pelvis = V(-40, 7, 0), Chest = V(-66, 13, 7), Grip = V(-.57f, 1.11f, .02f), Tip = V(-.80f, .02f, -.60f), Fist = V(.13f, 1.18f, .42f), Still = true },
            new(44) { Hips = V(-.02f, .870f, .06f), Pelvis = V(-24, 7, 0), Chest = V(-40, 9, 3), Grip = V(-.48f, 1.10f, .20f), Tip = V(-.62f, .46f, .40f), Fist = V(.16f, 1.18f, .36f) },
        ],
    };

    /// <summary>High over the head and straight down into the ground, with the weight of the whole body behind it.</summary>
    public static readonly Move Cut3 = new("cut3", 80)
    {
        Cost = 20, Next = 48, Free = 50, Aim = 21, Turn = 8, Reach = 1.46f, Steady = (14, 28), Yield = 18, Then = [(Act.Light, "cut1"), (Act.Heavy, "heavy")],
        Cuts = [new(23, 27, 38, 32) { Stop = 11, Push = 1.5f, Flings = 1.5f, Heft = Heft.Heavy }], Way = [new(8, .02f), new(14, .06f), new(25, .84f), new(34, .96f)], Digs = 28,
        Steps = [new(Foot.Left, 12, 23, .15f, .40f, 5, .12f), new(Foot.Right, 33, 47, -.16f, -.24f, -40)],
        Keys =
        [
            new(0) { Hips = V(-.046f, .828f, .15f), Pelvis = V(-40, 7, 0), Chest = V(-65, 13, 7), Grip = V(-.57f, 1.12f, .03f), Tip = V(-.81f, .03f, -.59f), Fist = V(.13f, 1.18f, .42f) },
            new(9) { Hips = V(-.030f, .905f, -.06f), Pelvis = V(-28, -1, 0), Chest = V(-38, -10, 5), Grip = V(-.34f, 1.72f, -.08f), Tip = V(-.34f, .46f, -.82f), Fist = V(.15f, 1.40f, .42f), ElbowR = .65f },
            new(17) { Hips = V(-.012f, .938f, -.08f), Pelvis = V(-20, -6, 0), Chest = V(-24, -22, 2), Grip = V(-.17f, 1.88f, -.10f), Tip = V(.02f, -.06f, -1), Fist = V(.19f, 1.40f, .44f), ElbowR = .85f, Still = true },
            new(20) { Hips = V(0, .940f, .02f), Pelvis = V(-14, -1, 0), Chest = V(-18, -14, 1), Grip = V(-.14f, 1.90f, .12f), Tip = V(.01f, .44f, -.90f), Fist = V(.20f, 1.32f, .42f), ElbowR = .8f },
            new(23) { Hips = V(.010f, .885f, .13f), Pelvis = V(-7, 9, 0), Chest = V(-9, 10, 0), Grip = V(-.11f, 1.70f, .46f), Tip = V(-.02f, .84f, .54f), ElbowR = .5f },
            new(25) { Pelvis = V(0, 15, 0), Chest = V(0, 32, 0), Grip = V(-.07f, 1.30f, .67f), Tip = V(.00f, .00f, 1), Fist = V(.27f, 1.08f, .22f) },
            new(27) { Hips = V(.010f, .745f, .19f), Pelvis = V(4, 20, 0), Chest = V(5, 50, 0), Grip = V(-.05f, .80f, .60f), Tip = V(.04f, -.60f, .80f), Fist = V(.33f, .92f, .08f), ElbowR = .1f },
            new(31) { Hips = V(.010f, .715f, .18f), Pelvis = V(5, 22, 0), Chest = V(6, 55, 0), Grip = V(-.04f, .70f, .56f), Tip = V(.06f, -.58f, .81f), Fist = V(.36f, .88f, .04f) },
            new(38) { Hips = V(.010f, .725f, .17f), Pelvis = V(5, 21, 0), Chest = V(6, 53, 0), Grip = V(-.04f, .70f, .54f), Tip = V(.07f, -.58f, .81f), Still = true },
            new(49) { Hips = V(.010f, .800f, .10f), Pelvis = V(-4, 14, 0), Chest = V(-2, 34, 0), Grip = V(-.10f, .84f, .42f), Tip = V(.10f, -.46f, .88f), Fist = V(.25f, 1.03f, .20f) },
        ],
    };

    /// <summary>Wound up from the back foot until the back shows. Held, it gathers strength.</summary>
    public static readonly Move Heavy = new("heavy", 94)
    {
        Cost = 28, Next = 60, Free = 63, Aim = 30, Turn = 7, Reach = 1.46f, Charge = (21, 42), Steady = (15, 38), Yield = 22, Then = [(Act.Light, "cut2"), (Act.Heavy, "heavy")],
        Cuts = [new(30, 35, 46, 50) { Stop = 13, Push = 2.2f, Flings = 1.8f, Heft = Heft.Heavy }], Way = [new(12, -.10f), new(21, -.12f), new(33, .94f), new(42, 1.10f)],
        Steps = [new(Foot.Right, 3, 12, -.20f, -.34f, -62), new(Foot.Left, 21.5f, 30.5f, .16f, .46f, 6, .11f), new(Foot.Right, 41, 57, -.16f, -.24f, -40)],
        Keys =
        [
            new(5) { Hips = V(-.045f, .870f, -.05f), Pelvis = V(-36, 3, 0), Chest = V(-44, 7, 3), Grip = V(-.46f, 1.08f, .07f), Tip = V(-.26f, .58f, .77f), Fist = V(.16f, 1.17f, .40f), ElbowR = .3f },
            new(10) { Hips = V(-.080f, .850f, -.12f), Pelvis = V(-49, 3, 0), Chest = V(-68, 1, 7), Grip = V(-.46f, 1.40f, -.13f), Tip = V(-.34f, .84f, -.42f), Fist = V(.10f, 1.28f, .46f), ElbowR = .45f },
            new(15) { Hips = V(-.105f, .835f, -.17f), Pelvis = V(-56, 2, 0), Chest = V(-84, -4, 10), Grip = V(-.44f, 1.54f, -.28f), Tip = V(-.18f, .30f, -.94f), Fist = V(.08f, 1.32f, .48f), ElbowR = .6f },
            new(21) { Hips = V(-.115f, .800f, -.20f), Pelvis = V(-60, 3, 0), Chest = V(-90, -6, 12), Grip = V(-.41f, 1.56f, -.34f), Tip = V(-.02f, .06f, -1), Fist = V(.07f, 1.32f, .50f), ElbowR = .65f, Still = true },
            new(26) { Hips = V(-.070f, .870f, -.05f), Pelvis = V(-42, 4, 0), Chest = V(-76, -1, 8), Grip = V(-.46f, 1.66f, -.16f), Tip = V(-.24f, .32f, -.92f), Fist = V(.14f, 1.25f, .42f), ElbowR = .6f },
            new(29) { Hips = V(-.010f, .895f, .08f), Pelvis = V(-20, 7, 0), Chest = V(-46, 6, 5), Grip = V(-.42f, 1.68f, .20f), Tip = V(-.62f, .76f, .16f), Fist = V(.21f, 1.16f, .30f), ElbowR = .5f },
            new(31) { Pelvis = V(-3, 10, 0), Chest = V(-14, 20, 0), Grip = V(-.22f, 1.46f, .58f), Tip = V(-.36f, .30f, .88f) },
            new(33) { Hips = V(.030f, .785f, .20f), Pelvis = V(13, 15, 0), Chest = V(15, 36, -3), Grip = V(.02f, 1.02f, .61f), Tip = V(.22f, -.42f, .88f), Fist = V(.29f, 1.00f, .06f) },
            new(36) { Pelvis = V(24, 15, 0), Chest = V(40, 41, -7), Grip = V(.24f, .74f, .36f), Tip = V(.72f, -.60f, .34f), ElbowR = 0 },
            new(42) { Hips = V(.045f, .770f, .18f), Pelvis = V(27, 13, 0), Chest = V(52, 39, -9), Grip = V(.29f, .72f, .20f), Tip = V(.86f, -.48f, -.16f), Fist = V(.31f, .94f, .02f) },
            new(49) { Hips = V(.045f, .775f, .17f), Pelvis = V(27, 13, 0), Chest = V(51, 37, -9), Grip = V(.29f, .74f, .20f), Tip = V(.85f, -.48f, -.20f), Fist = V(.31f, .95f, .03f), Still = true },
            new(64) { Hips = V(.030f, .820f, .10f), Pelvis = V(4, 11, 0), Chest = V(26, 30, -4), Grip = V(.14f, .82f, .32f), Tip = V(.74f, -.46f, .48f), Fist = V(.25f, 1.05f, .16f) },
        ],
    };
}
