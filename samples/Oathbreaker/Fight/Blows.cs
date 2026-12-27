using System.Numerics;

namespace MantisProject;

/// <summary>
/// The knight's own way with the sword. He is a big man in heavy steel and puts all of himself behind each blow. The weight goes
/// onto the back foot and the trunk turns away, the arm rides along with it and the blade comes last. Then the hips open, the
/// chest follows, the arm follows the chest and the blade comes over at the end, and he has to catch its weight again.
/// </summary>
internal static class Blows
{
    private static Vector3 V(float x, float y, float z) => new(x, y, z);
    // These moves use nothing of Swordsman, which uses them: a browser starts the two types in the other order.
    public static readonly Edge ShieldFace = new(Rig.Shield, new(0, -.20f, .09f), new(0, .26f, .09f), .19f);

    /// <summary>From the right shoulder down across the body.</summary>
    public static readonly Move Cut1 = new("cut1", 94)
    {
        Cost = 15, Next = 51, Free = 57, Aim = 30, Turn = 8, Reach = 1.44f, Yield = 21, Steady = (16, 39), Then = [(Act.Light, "cut2"), (Act.Heavy, "heavy")],
        Cuts = [new(28, 36, 42, 32) { Stop = 11, Push = 1, Flings = 2 }], Way = [new(10, -.05f), new(18, -.04f), new(32, .64f), new(44, .86f)],
        Steps = [new(Foot.Left, 17, 30, .15f, .40f, 5, .09f), new(Foot.Right, 44, 60, -.16f, -.24f, -40)],
        Keys =
        [
            new(8) { Hips = V(-.045f, .900f, -.07f), Pelvis = V(-28, 2, 0), Chest = V(-34, 4, 2), Hand = V(-.27f, -.12f, .20f), Point = V(-.25f, .85f, .45f), Fist = V(.15f, 1.18f, .40f) },
            new(14) { Hips = V(-.080f, .880f, -.13f), Pelvis = V(-38, 0, 0), Chest = V(-48, -4, 5), Hand = V(-.27f, .16f, .02f), Point = V(-.30f, .72f, -.62f), Fist = V(.12f, 1.27f, .45f) },
            new(19) { Hips = V(-.090f, .875f, -.15f), Pelvis = V(-42, 0, 0), Chest = V(-54, -6, 7), Hand = V(-.27f, .22f, -.06f), Point = V(-.22f, .42f, -.88f), Fist = V(.11f, 1.29f, .46f), Still = true },
            new(23) { Hips = V(-.040f, .890f, -.02f), Pelvis = V(-18, 4, 0), Chest = V(-40, 0, 5), Hand = V(-.27f, .26f, .08f), Point = V(-.26f, .50f, -.83f), Fist = V(.16f, 1.22f, .38f) },
            new(28) { Hips = V(-.005f, .885f, .08f), Pelvis = V(-2, 7, 0), Chest = V(-18, 8, 2), Hand = V(-.15f, .23f, .42f), Point = V(-.42f, .86f, .10f) },
            new(32) { Hips = V(.018f, .860f, .14f), Pelvis = V(8, 9, 0), Chest = V(6, 17, 0), Hand = V(.06f, .04f, .65f), Point = V(-.06f, .28f, .96f), Fist = V(.24f, 1.08f, .16f) },
            new(36) { Hips = V(.030f, .835f, .17f), Pelvis = V(15, 10, 0), Chest = V(26, 23, -4), Hand = V(.26f, -.20f, .56f), Point = V(.54f, -.30f, .78f), Fist = V(.27f, 1.05f, .10f) },
            new(42) { Hips = V(.040f, .815f, .18f), Pelvis = V(22, 10, 0), Chest = V(42, 26, -8), Hand = V(.35f, -.38f, .32f), Point = V(.90f, -.42f, .22f), Board = V(.70f, .05f, .7f) },
            new(50) { Hips = V(.042f, .812f, .17f), Pelvis = V(24, 10, 0), Chest = V(47, 26, -8), Hand = V(.36f, -.40f, .28f), Point = V(.94f, -.32f, .04f), Fist = V(.27f, 1.04f, .12f), Still = true },
            new(60) { Hips = V(.030f, .845f, .12f), Pelvis = V(12, 9, 0), Chest = V(28, 20, -5), Hand = V(.26f, -.38f, .36f), Point = V(.80f, -.08f, .52f), Fist = V(.25f, 1.05f, .18f) },
            new(70) { Hips = V(.015f, .880f, .08f), Pelvis = V(-2, 7, 0), Chest = V(8, 14, -2), Hand = V(.05f, -.46f, .32f), Point = V(.36f, -.02f, .93f), Fist = V(.22f, 1.08f, .26f) },
        ],
    };

    /// <summary>The backhand, level at the height of the ribs, with a passing step.</summary>
    public static readonly Move Cut2 = new("cut2", 94)
    {
        Cost = 15, Next = 51, Free = 57, Aim = 26, Turn = 8, Reach = 1.44f, Yield = 18, Steady = (14, 36), Then = [(Act.Light, "cut3"), (Act.Heavy, "heavy")],
        Cuts = [new(25, 33, 44, 32) { Stop = 11, Push = 1, Flings = 2 }], Way = [new(8, 0), new(15, .02f), new(29, .68f), new(41, .88f)],
        Steps = [new(Foot.Right, 13, 27, -.14f, .34f, -14, .09f), new(Foot.Left, 44, 60, .14f, .20f, 6)],
        Keys =
        [
            new(0) { Hips = V(.042f, .812f, .17f), Pelvis = V(24, 10, 0), Chest = V(47, 26, -8), Hand = V(.36f, -.40f, .28f), Point = V(.94f, -.32f, .04f), Fist = V(.27f, 1.04f, .12f), Board = V(.70f, .05f, .7f) },
            new(5) { Hand = V(.26f, -.20f, .57f), Point = V(.90f, .44f, .08f), Fist = V(.32f, .90f, -.12f), Board = V(1, .05f, .1f) },
            new(9) { Hips = V(.070f, .850f, .02f), Pelvis = V(32, 5, 0), Chest = V(58, 13, -8), Hand = V(.37f, -.05f, .41f), Point = V(.78f, .62f, -.08f), Fist = V(.32f, .86f, -.21f), Board = V(1, .05f, .1f) },
            new(16) { Hips = V(.076f, .860f, -.02f), Pelvis = V(34, 4, 0), Chest = V(64, 8, -8), Hand = V(.40f, .01f, .40f), Point = V(.70f, .67f, -.24f), Fist = V(.32f, .86f, -.23f), Board = V(1, .05f, .1f), Still = true },
            new(20) { Hips = V(.035f, .865f, .06f), Pelvis = V(14, 6, 0), Chest = V(48, 9, -5), Hand = V(.45f, -.02f, .32f), Point = V(.80f, .36f, -.48f) },
            new(25) { Hips = V(.010f, .860f, .12f), Pelvis = V(0, 7, 0), Chest = V(24, 11, -2), Hand = V(.34f, -.06f, .52f), Point = V(.94f, .16f, .30f), Board = V(.70f, .05f, .70f) },
            new(29) { Hips = V(-.010f, .850f, .16f), Pelvis = V(-14, 8, 0), Chest = V(-4, 13, 1), Hand = V(.06f, -.12f, .65f), Point = V(.12f, .04f, .99f), Fist = V(.30f, 1.06f, .06f) },
            new(33) { Hips = V(-.028f, .838f, .18f), Pelvis = V(-26, 8, 0), Chest = V(-30, 14, 4), Hand = V(-.24f, -.16f, .58f), Point = V(-.78f, .00f, .62f), Board = V(.42f, .03f, .91f), Fist = V(.27f, 1.12f, .14f) },
            new(39) { Hips = V(-.044f, .828f, .18f), Pelvis = V(-37, 7, 0), Chest = V(-54, 13, 7), Hand = V(-.48f, -.17f, .34f), Point = V(-.98f, .06f, -.18f), Fist = V(.16f, 1.18f, .36f) },
            new(48) { Hips = V(-.046f, .826f, .17f), Pelvis = V(-39, 7, 0), Chest = V(-58, 13, 7), Hand = V(-.52f, -.20f, .24f), Point = V(-.90f, .10f, -.42f), Fist = V(.14f, 1.18f, .40f), Still = true },
            new(70) { Hips = V(-.02f, .880f, .07f), Pelvis = V(-24, 6, 0), Chest = V(-38, 9, 3), Hand = V(-.24f, -.44f, .18f), Point = V(-.50f, .10f, .86f), Fist = V(.17f, 1.14f, .36f) },
        ],
    };

    /// <summary>High over the head and straight down into the ground, with the weight of the whole body behind it.</summary>
    public static readonly Move Cut3 = new("cut3", 122)
    {
        Cost = 20, Next = 69, Free = 74, Aim = 33, Turn = 7, Reach = 1.46f, Steady = (18, 45), Yield = 25, Then = [(Act.Light, "cut1"), (Act.Heavy, "heavy")],
        Cuts = [new(32, 41, 70, 58) { Stop = 17, Push = 1.7f, Flings = 2.1f, Heft = Heft.Heavy }], Way = [new(10, .02f), new(21, .05f), new(37, .86f), new(48, 1)], Digs = 42,
        Steps = [new(Foot.Left, 20, 34, .15f, .42f, 5, .15f), new(Foot.Right, 52, 68, -.16f, -.24f, -40)],
        Keys =
        [
            new(0) { Hips = V(-.046f, .826f, .17f), Pelvis = V(-39, 7, 0), Chest = V(-58, 13, 7), Hand = V(-.52f, -.20f, .24f), Point = V(-.90f, .10f, -.42f), Fist = V(.14f, 1.18f, .40f) },
            new(10) { Hips = V(-.030f, .900f, -.02f), Pelvis = V(-30, 0, 0), Chest = V(-42, -7, 5), Hand = V(-.32f, .26f, .10f), Point = V(-.52f, .72f, -.46f), Fist = V(.15f, 1.34f, .42f) },
            new(18) { Hips = V(-.014f, .945f, -.08f), Pelvis = V(-22, -5, 0), Chest = V(-28, -17, 2), Hand = V(-.12f, .48f, .06f), Point = V(-.06f, .26f, -.96f), Fist = V(.19f, 1.40f, .44f) },
            new(24) { Hips = V(-.010f, .955f, -.07f), Pelvis = V(-19, -7, 0), Chest = V(-22, -21, 1), Hand = V(-.06f, .52f, .02f), Point = V(.02f, .04f, -1), Fist = V(.21f, 1.38f, .44f), Still = true },
            new(28) { Hips = V(0, .935f, .05f), Pelvis = V(-12, 2, 0), Chest = V(-15, -6, 0), Hand = V(-.03f, .52f, .20f), Point = V(.01f, .44f, -.90f), Fist = V(.23f, 1.28f, .38f) },
            new(33) { Hips = V(.008f, .885f, .13f), Pelvis = V(-6, 9, 0), Chest = V(-8, 13, 0), Hand = V(.03f, .42f, .46f), Point = V(.00f, .98f, .20f) },
            new(37) { Hips = V(.010f, .815f, .18f), Pelvis = V(0, 15, 0), Chest = V(0, 32, 0), Hand = V(.08f, .16f, .64f), Point = V(.02f, .52f, .85f), Fist = V(.29f, 1.02f, .16f) },
            new(41) { Hips = V(.010f, .740f, .20f), Pelvis = V(4, 20, 0), Chest = V(4, 48, 0), Hand = V(.12f, -.14f, .63f), Point = V(.06f, .20f, .98f), Fist = V(.33f, .92f, .08f) },
            new(46) { Hips = V(.010f, .705f, .19f), Pelvis = V(5, 22, 0), Chest = V(6, 55, 0), Hand = V(.14f, -.20f, .60f), Point = V(.08f, .30f, .95f), Fist = V(.36f, .88f, .04f) },
            new(58) { Hips = V(.010f, .715f, .18f), Pelvis = V(5, 21, 0), Chest = V(6, 53, 0), Hand = V(.14f, -.20f, .58f), Point = V(.08f, .28f, .95f), Still = true },
            new(82) { Hips = V(.010f, .830f, .10f), Pelvis = V(-4, 12, 0), Chest = V(-4, 28, 0), Hand = V(.06f, -.42f, .32f), Point = V(.14f, -.10f, .98f), Fist = V(.25f, 1.05f, .22f) },
        ],
    };

    /// <summary>Wound up from the back foot until the back shows. Held, it gathers strength.</summary>
    public static readonly Move Heavy = new("heavy", 138)
    {
        Cost = 28, Next = 84, Free = 88, Aim = 43, Turn = 6, Reach = 1.46f, Charge = (28, 42), Steady = (18, 55), Yield = 30, Then = [(Act.Light, "cut2"), (Act.Heavy, "heavy")],
        Cuts = [new(41, 51, 88, 84) { Stop = 20, Push = 2.4f, Flings = 2.6f, Heft = Heft.Heavy }], Way = [new(16, -.12f), new(28, -.15f), new(46, .96f), new(59, 1.16f)],
        Steps = [new(Foot.Right, 5, 17, -.20f, -.34f, -62), new(Foot.Left, 29, 43, .16f, .46f, 6, .13f), new(Foot.Right, 44, 57, -.20f, -.38f, -56, .035f), new(Foot.Right, 72, 88, -.16f, -.24f, -40)],
        Keys =
        [
            new(8) { Hips = V(-.050f, .895f, -.08f), Pelvis = V(-30, 2, 0), Chest = V(-37, 4, 2), Hand = V(-.27f, -.12f, .20f), Point = V(-.25f, .85f, .45f), Fist = V(.15f, 1.18f, .41f) },
            new(15) { Hips = V(-.095f, .860f, -.16f), Pelvis = V(-46, 1, 0), Chest = V(-58, -4, 7), Hand = V(-.28f, .16f, .00f), Point = V(-.28f, .70f, -.62f), Fist = V(.10f, 1.29f, .46f) },
            new(22) { Hips = V(-.112f, .820f, -.20f), Pelvis = V(-54, 2, 0), Chest = V(-72, -6, 11), Hand = V(-.29f, .22f, -.10f), Point = V(-.18f, .32f, -.93f), Fist = V(.08f, 1.32f, .48f) },
            new(28) { Hips = V(-.116f, .800f, -.21f), Pelvis = V(-57, 3, 0), Chest = V(-76, -5, 12), Hand = V(-.29f, .22f, -.12f), Point = V(-.12f, .20f, -.97f), Fist = V(.07f, 1.32f, .49f), Still = true },
            new(34) { Hips = V(-.070f, .865f, -.05f), Pelvis = V(-32, 4, 0), Chest = V(-62, -2, 8), Hand = V(-.28f, .28f, .04f), Point = V(-.20f, .36f, -.91f), Fist = V(.14f, 1.25f, .42f) },
            new(41) { Hips = V(-.008f, .885f, .10f), Pelvis = V(-6, 8, 0), Chest = V(-26, 8, 3), Hand = V(-.14f, .28f, .42f), Point = V(-.42f, .88f, .06f), Fist = V(.21f, 1.14f, .28f) },
            new(46) { Hips = V(.016f, .840f, .18f), Pelvis = V(6, 12, 0), Chest = V(0, 21, 0), Hand = V(.06f, .08f, .65f), Point = V(-.12f, .40f, .91f) },
            new(51) { Hips = V(.032f, .785f, .22f), Pelvis = V(17, 15, 0), Chest = V(28, 35, -4), Hand = V(.28f, -.22f, .56f), Point = V(.58f, -.24f, .78f), Fist = V(.29f, 1.00f, .06f) },
            new(58) { Hips = V(.044f, .765f, .21f), Pelvis = V(25, 14, 0), Chest = V(48, 39, -8), Hand = V(.35f, -.36f, .34f), Point = V(.92f, -.34f, .22f), Fist = V(.31f, .95f, .02f), Board = V(.75f, .05f, .65f) },
            new(70) { Hips = V(.045f, .768f, .20f), Pelvis = V(27, 13, 0), Chest = V(53, 38, -9), Hand = V(.36f, -.37f, .30f), Point = V(.96f, -.26f, .06f), Fist = V(.31f, .95f, .02f), Still = true },
            new(84) { Hips = V(.035f, .805f, .15f), Pelvis = V(16, 11, 0), Chest = V(36, 29, -6), Hand = V(.27f, -.38f, .35f), Point = V(.80f, -.06f, .52f), Fist = V(.28f, 1.00f, .10f) },
            new(98) { Hips = V(.025f, .850f, .10f), Pelvis = V(4, 9, 0), Chest = V(20, 21, -3), Hand = V(.07f, -.46f, .32f), Point = V(.36f, -.02f, .93f), Fist = V(.24f, 1.06f, .20f) },
        ],
    };

    /// <summary>Out of a sprint: the blade trails low behind him for two steps and then comes up through the foe.</summary>
    public static readonly Move Rush = new("rush", 80)
    {
        Cost = 20, Next = 50, Free = 55, Aim = 22, Turn = 7, Reach = 1.46f, Steady = (8, 34), Then = [(Act.Light, "cut2"), (Act.Heavy, "heavy")],
        Cuts = [new(22, 32, 58, 48) { Stop = 15, Push = 1.7f, Flings = 2.1f, Heft = Heft.Heavy }], Way = [new(9, .74f), new(27, 2.05f), new(41, 2.42f)],
        Steps = [new(Foot.Right, 0, 11, -.13f, .36f, -24), new(Foot.Left, 12, 24, .15f, .44f, 8, .1f), new(Foot.Right, 38, 54, -.16f, -.24f, -40)],
        Keys =
        [
            new(0) { Hips = V(-.02f, .895f, .03f), Pelvis = V(-9, 15, 0), Chest = V(-16, 28, 0), Grip = V(-.36f, 1.02f, .28f), Tip = V(-.02f, .30f, .95f), Fist = V(.15f, 1.17f, .45f) },
            new(8) { Hips = V(-.045f, .860f, .00f), Pelvis = V(-32, 11, 0), Chest = V(-48, 22, 4), Hand = V(-.36f, -.42f, .04f), Point = V(-.74f, -.24f, -.30f), Fist = V(.12f, 1.21f, .46f) },
            new(16) { Hips = V(-.058f, .830f, -.02f), Pelvis = V(-44, 9, 0), Chest = V(-66, 18, 8), Hand = V(-.34f, -.46f, -.10f), Point = V(-.36f, -.40f, -.84f), Fist = V(.09f, 1.26f, .47f), Still = true },
            new(19.5f) { Hips = V(-.022f, .835f, .06f), Pelvis = V(-22, 9, 0), Chest = V(-46, 15, 5), Hand = V(-.34f, -.42f, .12f), Point = V(-.66f, -.46f, -.50f), Fist = V(.16f, 1.19f, .38f) },
            new(23) { Hips = V(-.004f, .842f, .11f), Pelvis = V(-4, 8, 0), Chest = V(-18, 12, 1), Hand = V(-.19f, -.32f, .47f), Point = V(-.62f, -.28f, .73f) },
            new(27) { Hips = V(.014f, .858f, .15f), Pelvis = V(9, 6, 0), Chest = V(9, 7, -1), Hand = V(.06f, -.08f, .64f), Point = V(.10f, .16f, .98f), Fist = V(.26f, 1.07f, .14f) },
            new(32) { Hips = V(.032f, .885f, .17f), Pelvis = V(21, 3, 0), Chest = V(34, 1, -4), Hand = V(.29f, .17f, .52f), Point = V(.72f, .48f, .50f), Fist = V(.28f, 1.02f, .06f) },
            new(38) { Hips = V(.036f, .895f, .15f), Pelvis = V(26, 2, 0), Chest = V(50, -3, -6), Hand = V(.36f, .28f, .36f), Point = V(.72f, .66f, -.22f), Fist = V(.29f, 1.00f, .02f) },
            new(47) { Hips = V(.036f, .893f, .13f), Pelvis = V(27, 2, 0), Chest = V(53, -3, -6), Hand = V(.37f, .28f, .30f), Point = V(.64f, .68f, -.36f), Fist = V(.29f, 1.00f, .02f), Still = true },
            new(62) { Hips = V(.015f, .895f, .06f), Pelvis = V(2, 5, 0), Chest = V(14, 8, -2), Hand = V(.12f, -.24f, .42f), Point = V(.52f, .34f, .78f), Fist = V(.22f, 1.09f, .24f) },
        ],
    };

    /// <summary>The shield with the whole man behind it, out of a guard. It hurts little and takes the balance.</summary>
    public static readonly Move Bash = new("bash", 60)
    {
        Cost = 16, Next = 33, Free = 37, Aim = 14, Turn = 9, Reach = .95f, Then = [(Act.Light, "cut1"), (Act.Heavy, "heavy")],
        Cuts = [new(14, 20, 13, 52) { With = ShieldFace, Stop = 11, Push = 1.7f, Flings = 1.8f, Traits = Traits.NoParry }], Way = [new(6, -.03f), new(17, .66f), new(27, .82f)],
        Steps = [new(Foot.Left, 4, 15, .12f, .40f, 4, .1f), new(Foot.Right, 28, 42, -.16f, -.24f, -40)],
        Keys =
        [
            new(8) { Hips = V(-.050f, .845f, -.11f), Pelvis = V(-42, 5, 0), Chest = V(-58, 8, 4), Hand = V(-.26f, -.32f, .02f), Point = V(.10f, .56f, .82f), Fist = V(.10f, 1.24f, .20f), Board = V(.12f, .10f, 1) },
            new(16) { Hips = V(.010f, .825f, .14f), Pelvis = V(0, 12, 0), Chest = V(14, 23, -2), Hand = V(-.24f, -.36f, .02f), Point = V(-.22f, .52f, .82f), Fist = V(.00f, 1.35f, .77f), Board = V(-.05f, .06f, 1), ElbowL = .3f },
            new(26) { Hips = V(.012f, .835f, .15f), Pelvis = V(2, 11, 0), Chest = V(17, 21, -2), Hand = V(-.22f, -.36f, .06f), Point = V(-.20f, .48f, .85f), Fist = V(.00f, 1.34f, .74f), Board = V(-.05f, .06f, 1), ElbowL = .3f, Still = true },
            new(42) { Hips = V(.004f, .875f, .06f), Chest = V(-14, 12, 0), Hand = V(-.12f, -.42f, .20f), Point = V(.14f, .40f, .90f), Fist = V(.08f, 1.26f, .50f) },
        ],
    };

    /// <summary>The point past the edge of the shield, with the arm and both hips behind it.</summary>
    public static readonly Move Thrust = new("thrust", 78)
    {
        Cost = 20, Next = 49, Free = 54, Aim = 22, Turn = 8, Reach = 1.95f, Then = [(Act.Light, "cut2"), (Act.Heavy, "heavy")],
        Cuts = [new(22, 30, 54, 40) { Stop = 14, Push = 1.2f, Flings = 1.7f }], Way = [new(9, -.04f), new(27, .82f), new(38, .92f)],
        Steps = [new(Foot.Left, 12, 25, .13f, .50f, 4, .1f), new(Foot.Right, 42, 58, -.16f, -.24f, -40)],
        Keys =
        [
            new(10) { Hips = V(-.050f, .855f, -.12f), Pelvis = V(-40, 4, 0), Chest = V(-46, 4, 4), Hand = V(-.23f, -.17f, .03f), Point = V(.70f, .05f, .72f), Fist = V(.08f, 1.32f, .46f), Board = V(.10f, .08f, 1) },
            new(16) { Hips = V(-.056f, .845f, -.14f), Pelvis = V(-44, 4, 0), Chest = V(-51, 3, 4), Hand = V(-.24f, -.16f, -.02f), Point = V(.75f, .04f, .66f), Fist = V(.07f, 1.33f, .47f), Board = V(.10f, .08f, 1), Still = true },
            new(21) { Hips = V(-.020f, .835f, .04f), Pelvis = V(-22, 7, 0), Chest = V(-28, 9, 2), Hand = V(-.16f, -.14f, .24f), Point = V(.46f, .08f, .88f), Fist = V(.15f, 1.24f, .38f) },
            new(27) { Hips = V(.020f, .800f, .22f), Pelvis = V(5, 11, 0), Chest = V(21, 20, -2), Hand = V(-.06f, .02f, .67f), Point = V(-.32f, .28f, .90f), Fist = V(.27f, 1.08f, .08f), Board = V(.7f, .1f, .7f) },
            new(35) { Hips = V(.022f, .797f, .22f), Pelvis = V(7, 11, 0), Chest = V(24, 21, -2), Hand = V(-.06f, .00f, .65f), Point = V(-.35f, .27f, .90f), Fist = V(.28f, 1.06f, .06f), Still = true },
            new(50) { Hips = V(.005f, .855f, .10f), Pelvis = V(-8, 8, 0), Chest = V(-4, 13, 0), Hand = V(-.10f, -.26f, .34f), Point = V(.06f, .20f, .98f), Fist = V(.19f, 1.17f, .28f) },
        ],
    };

    /// <summary>Right out of a caught blow: the shield throws the foe's blade up and the point goes in below it.</summary>
    public static readonly Move Answer = new("answer", 68)
    {
        Cost = 16, Next = 40, Free = 44, Aim = 12, Turn = 11, Reach = 1.85f, Steady = (0, 20), Then = [(Act.Light, "cut2"), (Act.Heavy, "heavy")],
        Cuts = [new(14, 21, 54, 72) { Stop = 16, Push = 1.4f, Flings = 1.9f, Heft = Heft.Heavy }], Way = [new(3, .04f), new(17, .76f), new(28, .86f)],
        Steps = [new(Foot.Left, 2, 14, .13f, .46f, 4, .1f), new(Foot.Right, 30, 46, -.16f, -.24f, -40)],
        Keys =
        [
            new(6) { Hips = V(-.040f, .800f, -.05f), Pelvis = V(-38, 6, 0), Chest = V(-48, 10, 5), Hand = V(-.24f, -.30f, .06f), Point = V(.70f, .20f, .68f), Fist = V(.06f, 1.46f, .50f), Board = V(.05f, .45f, .9f), ElbowL = .4f },
            new(11) { Hips = V(-.010f, .795f, .07f), Pelvis = V(-18, 9, 0), Chest = V(-22, 14, 2), Hand = V(-.17f, -.24f, .32f), Point = V(.36f, .28f, .89f), Fist = V(.18f, 1.52f, .42f), Board = V(.35f, .55f, .75f), ElbowL = .5f },
            new(17.5f) { Hips = V(.020f, .785f, .21f), Pelvis = V(6, 11, 0), Chest = V(24, 18, -3), Hand = V(-.06f, -.04f, .66f), Point = V(-.37f, .38f, .85f), Fist = V(.34f, 1.18f, .06f), Board = V(.85f, .15f, .5f) },
            new(27) { Hips = V(.021f, .787f, .20f), Pelvis = V(7, 11, 0), Chest = V(26, 18, -3), Hand = V(-.06f, -.05f, .64f), Point = V(-.39f, .37f, .84f), Fist = V(.34f, 1.12f, .04f), Still = true },
            new(42) { Hips = V(.004f, .855f, .08f), Pelvis = V(-8, 8, 0), Chest = V(-6, 13, 0), Hand = V(-.10f, -.28f, .34f), Point = V(.08f, .24f, .97f), Fist = V(.18f, 1.18f, .30f), Board = V(.3f, .1f, .95f) },
        ],
    };
}
