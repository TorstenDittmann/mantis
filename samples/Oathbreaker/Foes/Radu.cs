using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// Radu Corvane, who once swore the same oath. He fights three times in one fight. First he gives a lesson: one hand on the
/// sabre, the other behind his back. Then he takes it in both hands and pulls his own house down. In the morning light he burns,
/// and there is nothing courteous left.
/// </summary>
internal static class Radu
{
    private static Vector3 V(float x, float y, float z) => new(x, y, z);
    private static readonly Edge Sabre = new(Rig.Sword, V(0, -.01f, .14f), V(0, -.03f, 1.14f), .035f), Hand = new(Rig.HandL, V(0, .02f, 0), V(0, -.16f, 0), .10f), Shoulder = new(Rig.Chest, V(-.10f, -.20f, .20f), V(-.12f, .22f, .22f), .30f);
    // The left hand rests in the small of his back.
    private static Key Lord(float at) => new(at) { Fist = V(.165f, 1.10f, -.265f), Board = V(.30f, 0, -1), BoardUp = V(0, -1, 0), ElbowL = 0 };

    // ------------------------------------------------------------------ the lesson

    /// <summary>One slow and perfect cut from the shoulder. He waits at the top of it to see whether the pupil has understood.</summary>
    public static readonly Move Lesson = new("lesson", 90)
    {
        Next = 47, Free = 68, Aim = 34, Turn = 6, Reach = 1.62f, Then = [(Act.Light, "answer")], Steady = (24, 42), Cuts = [new(36, 42, 18, 22) { Heft = Heft.Heavy, Stop = 5, Push = .8f }], Way = [new(18, -.05f), new(29, .02f), new(41, .92f), new(52, 1.02f)],
        Steps = [new(Foot.Right, 4, 16, -.15f, -.30f, -50), new(Foot.Left, 28, 38, .11f, .42f, 4), new(Foot.Right, 50, 62, -.14f, -.10f, -44)],
        Keys =
        [
            new(14) { Hips = V(-.03f, .945f, -.07f), Pelvis = V(-38, 0, 0), Chest = V(-58, -4, 3), Grip = V(-.43f, 1.42f, .02f), Tip = V(-.34f, .93f, -.15f) },
            new(26) { Hips = V(-.05f, .935f, -.11f), Pelvis = V(-44, -2, 0), Chest = V(-70, -9, 6), Grip = V(-.43f, 1.60f, -.12f), Tip = V(-.20f, .62f, -.76f), ElbowR = .4f, Still = true },
            new(34) { Hips = V(-.03f, .925f, -.02f), Pelvis = V(-34, 2, 0), Chest = V(-54, -2, 4), Grip = V(-.42f, 1.64f, .10f), Tip = V(-.36f, .90f, -.22f), ElbowR = .4f },
            new(38) { Hips = V(.01f, .875f, .14f), Pelvis = V(-10, 8, 0), Chest = V(-8, 14, 0), Grip = V(-.15f, 1.38f, .60f), Tip = V(-.12f, .12f, .99f) },
            new(41) { Hips = V(.02f, .850f, .17f), Pelvis = V(4, 11, 0), Chest = V(18, 23, -3), Grip = V(.12f, 1.02f, .52f), Tip = V(.62f, -.46f, .63f) },
            new(46) { Hips = V(.02f, .845f, .16f), Pelvis = V(10, 11, 0), Chest = V(32, 25, -4), Grip = V(.21f, .93f, .32f), Tip = V(.90f, -.40f, -.10f) },
            new(56) { Hips = V(.02f, .860f, .13f), Chest = V(30, 21, -4), Grip = V(.10f, 1.10f, .60f), Tip = V(.88f, -.22f, -.28f) },
        ],
    };
    /// <summary>The backhand, which comes from where the first one ended.</summary>
    public static readonly Move Answer = new("answer", 82)
    {
        Next = 40, Free = 60, Aim = 24, Turn = 6, Reach = 1.62f, Then = [(Act.Light, "point"), (Act.Heavy, "late")], Steady = (14, 32), Cuts = [new(25, 32, 16, 20) { Heft = Heft.Heavy, Stop = 5, Push = .8f }], Way = [new(12, .03f), new(20, .08f), new(30, .74f), new(42, .82f)],
        Steps = [new(Foot.Right, 17, 27, -.13f, .38f, -14), new(Foot.Left, 42, 56, .13f, .22f, 6)],
        Keys =
        [
            new(0) { Hips = V(.02f, .860f, .13f), Pelvis = V(10, 11, 0), Chest = V(30, 21, -4), Grip = V(.10f, 1.10f, .60f), Tip = V(.88f, -.22f, -.28f) },
            new(14) { Hips = V(.05f, .905f, -.02f), Pelvis = V(22, 3, 0), Chest = V(54, 10, -6), Grip = V(.30f, 1.24f, .36f), Tip = V(.74f, .40f, -.54f), Still = true },
            new(22) { Hips = V(.04f, .900f, .02f), Pelvis = V(16, 5, 0), Chest = V(46, 11, -5), Grip = V(.29f, 1.22f, .24f), Tip = V(.98f, .18f, .02f) },
            new(27) { Hips = V(-.01f, .895f, .13f), Pelvis = V(-6, 6, 0), Chest = V(6, 11, 0), Grip = V(-.04f, 1.25f, .63f), Tip = V(.12f, .04f, .99f) },
            new(31) { Hips = V(-.03f, .900f, .13f), Pelvis = V(-22, 5, 0), Chest = V(-34, 6, 3), Grip = V(-.41f, 1.27f, .40f), Tip = V(-.88f, .10f, .46f) },
            new(38) { Hips = V(-.04f, .905f, .10f), Pelvis = V(-30, 3, 0), Chest = V(-56, 2, 5), Grip = V(-.55f, 1.30f, .10f), Tip = V(-.88f, .24f, -.40f) },
            new(48) { Hips = V(-.04f, .910f, .07f), Chest = V(-56, 2, 5), Grip = V(-.53f, 1.26f, .06f), Tip = V(-.80f, .34f, -.46f) },
        ],
    };
    /// <summary>The third time he does not cut.</summary>
    public static readonly Move Point = new("point", 84)
    {
        Next = 62, Free = 64, Aim = 27, Turn = 7, Reach = 2.05f, Cuts = [new(28, 33, 20, 18) { Stop = 6, Push = .9f }], Way = [new(18, .02f), new(23, .10f), new(34, 1.29f), new(46, 1.42f)], Steps = [new(Foot.Right, 8, 18, -.15f, -.26f, -52), new(Foot.Left, 22, 31, .10f, .62f, 2), new(Foot.Right, 26, 41, -.15f, -.36f, -50, .03f), new(Foot.Right, 50, 63, -.14f, -.14f, -44)],
        Keys =
        [
            new(0) { Hips = V(-.04f, .910f, .07f), Chest = V(-56, 2, 5), Grip = V(-.53f, 1.26f, .06f), Tip = V(-.80f, .34f, -.46f) },
            new(16) { Hips = V(-.05f, .885f, -.14f), Pelvis = V(-46, 3, 0), Chest = V(-72, 4, 4), Grip = V(-.42f, 1.30f, -.16f), Tip = V(.14f, .04f, .99f), ElbowR = .5f, Still = true },
            new(23) { Hips = V(-.04f, .875f, -.10f), Pelvis = V(-42, 4, 0), Chest = V(-66, 5, 4), Grip = V(-.40f, 1.32f, -.06f), Tip = V(.12f, .00f, .99f), ElbowR = .5f },
            new(28) { Hips = V(.01f, .800f, .20f), Pelvis = V(-4, 11, 0), Chest = V(2, 16, -1), Grip = V(-.12f, 1.36f, .74f), Tip = V(.02f, -.04f, 1) },
            new(32) { Hips = V(.02f, .770f, .30f), Pelvis = V(6, 13, 0), Chest = V(18, 20, -2), Grip = V(-.06f, 1.34f, .88f), Tip = V(.00f, -.05f, 1) },
            new(42) { Hips = V(.02f, .772f, .29f), Chest = V(18, 21, -2), Grip = V(-.07f, 1.32f, .84f), Tip = V(.00f, -.07f, 1) },
            new(64) { Hips = V(-.01f, .900f, .04f), Chest = V(-34, 3, 0), Grip = V(-.30f, 1.10f, .30f), Tip = V(.14f, .36f, .92f) },
        ],
    };
    /// <summary>The first cut again, but he waits twice as long, for those who count.</summary>
    public static readonly Move Later = Wait(Lesson with { Name = "late", Then = [] }, 26, 17);

    /// <summary>He slides over the floor as if it were ice, low, and the sabre comes up from below.</summary>
    public static readonly Move Glide = new("glide", 104)
    {
        Next = 74, Free = 78, Aim = 34, Turn = 6, Reach = 1.55f, Then = [(Act.Light, "answer")], Steady = (22, 52), Notes = [new(30, "whoosh", 1, Rig.Chest)], Cuts = [new(43, 50, 22, 26) { Heft = Heft.Heavy, Stop = 6, Push = 1.1f }], Way = [new(26, -.05f), new(31, .20f), new(48, 2.95f), new(62, 3.3f)],
        Steps = [new(Foot.Right, 6, 18, -.17f, -.34f, -54), new(Foot.Left, 29, 45, .13f, .46f, 4, .03f), new(Foot.Right, 31, 48, -.17f, -.36f, -52, .03f), new(Foot.Right, 56, 70, -.14f, .02f, -40)],
        Keys =
        [
            new(14) { Hips = V(-.04f, .840f, -.08f), Pelvis = V(-40, 9, 0), Chest = V(-64, 18, 4), Grip = V(-.44f, .98f, -.20f), Tip = V(-.34f, -.10f, -.93f) },
            new(28) { Hips = V(-.05f, .785f, -.10f), Pelvis = V(-44, 13, 0), Chest = V(-70, 27, 5), Grip = V(-.43f, .88f, -.26f), Tip = V(-.28f, -.24f, -.93f), Still = true },
            new(40) { Hips = V(-.01f, .760f, .10f), Pelvis = V(-32, 14, 0), Chest = V(-56, 30, 3), Grip = V(-.44f, .84f, -.10f), Tip = V(-.62f, -.34f, -.70f) },
            new(45) { Hips = V(.01f, .800f, .18f), Pelvis = V(-6, 10, 0), Chest = V(-10, 17, 0), Grip = V(-.10f, .98f, .61f), Tip = V(-.14f, -.22f, .97f) },
            new(49) { Hips = V(.02f, .870f, .17f), Pelvis = V(10, 3, 0), Chest = V(24, 0, -4), Grip = V(.18f, 1.48f, .48f), Tip = V(.42f, .74f, .52f) },
            new(56) { Hips = V(.02f, .905f, .13f), Pelvis = V(14, 0, 0), Chest = V(34, -7, -5), Grip = V(.22f, 1.72f, .20f), Tip = V(.30f, .94f, -.12f) },
            new(66) { Hips = V(.02f, .905f, .11f), Chest = V(30, -4, -5), Grip = V(.20f, 1.62f, .20f), Tip = V(.34f, .92f, -.10f) },
        ],
    };
    /// <summary>A flick of the wrist, for whoever drinks or misses.</summary>
    public static readonly Move Leaf = new("leaf", 60)
    {
        Next = 34, Free = 42, Aim = 19, Turn = 9, Reach = 1.62f, Then = [(Act.Light, "leaf2"), (Act.Heavy, "late")], Cuts = [new(20, 26, 11, 14) { Stop = 4, Push = .5f }], Way = [new(10, -.02f), new(15, .04f), new(25, .72f), new(34, .80f)], Steps = [new(Foot.Left, 13, 22, .12f, .38f, 4), new(Foot.Right, 32, 44, -.14f, -.16f, -44)],
        Keys =
        [
            new(11) { Hips = V(-.04f, .920f, -.07f), Pelvis = V(-38, 2, 0), Chest = V(-62, 3, 4), Grip = V(-.48f, 1.28f, -.04f), Tip = V(-.86f, .34f, -.38f), Still = true },
            new(18) { Hips = V(-.01f, .900f, .06f), Pelvis = V(-22, 5, 0), Chest = V(-34, 8, 2), Grip = V(-.40f, 1.28f, .28f), Tip = V(-.90f, .10f, .42f) },
            new(22) { Hips = V(.01f, .885f, .13f), Pelvis = V(-4, 7, 0), Chest = V(4, 12, 0), Grip = V(-.08f, 1.26f, .63f), Tip = V(.02f, .02f, 1) },
            new(26) { Hips = V(.02f, .885f, .13f), Pelvis = V(8, 7, 0), Chest = V(38, 11, -4), Grip = V(.23f, 1.20f, .40f), Tip = V(.93f, .02f, .36f) },
            new(34) { Hips = V(.02f, .890f, .11f), Chest = V(44, 11, -4), Grip = V(.27f, 1.16f, .32f), Tip = V(.95f, -.02f, -.26f) },
        ],
    };
    public static readonly Move Leaf2 = Swift(Answer with { Name = "leaf2", Then = [(Act.Light, "point"), (Act.Heavy, "late")] }, .82f, 11, Heft.Light);
    /// <summary>The back of the empty hand. It is not a blow, it is a remark.</summary>
    public static readonly Move Rebuke = new("rebuke", 58)
    {
        Next = 40, Free = 42, Aim = 15, Turn = 9, Reach = .95f, Then = [(Act.Light, "answer")], Cuts = [new(17, 23, 8, 30) { With = Hand, Heft = Heft.Heavy, Stop = 5, Push = 1.5f }], Way = [new(11, 0), new(21, .42f), new(30, .46f)], Steps = [new(Foot.Left, 12, 20, .15f, .30f, 10), new(Foot.Right, 28, 40, -.15f, -.18f, -44)],
        Keys =
        [
            new(5) { Fist = V(.39f, 1.20f, .13f), Board = V(1, 0, .05f), BoardUp = Vector3.UnitY },
            new(12) { Hips = V(.03f, .930f, -.04f), Pelvis = V(-8, 1, 0), Chest = V(-54, 0, 2), Grip = V(-.44f, 1.02f, -.02f), Tip = V(-.40f, -.60f, .60f), Fist = V(-.10f, 1.42f, .43f), Board = V(-.6f, .3f, 1), BoardUp = Vector3.UnitY, ElbowL = .7f, Still = true },
            new(19) { Hips = V(.01f, .910f, .10f), Pelvis = V(-10, 4, 0), Chest = V(0, 6, -1), Grip = V(-.48f, 1.00f, -.08f), Tip = V(-.50f, -.60f, .40f), Fist = V(.30f, 1.46f, .62f), Board = V(.3f, .2f, 1), BoardUp = Vector3.UnitY, ElbowL = .4f },
            new(24) { Hips = V(.01f, .915f, .10f), Chest = V(22, 4, -3), Fist = V(.66f, 1.40f, .30f), Board = V(1, .1f, .4f), BoardUp = Vector3.UnitY, ElbowL = .2f },
            new(34) { Chest = V(14, 3, -2), Fist = V(.60f, 1.24f, .20f), Board = V(1, .1f, .2f), BoardUp = Vector3.UnitY },
            Lord(52),
        ],
    };
    /// <summary>One step to the side that nobody sees the feet of.</summary>
    public static readonly Move Veil = Swordsman.Dodge with
    {
        Name = "veil", Length = 34, Next = 18, Free = 24, Cost = 0, Safe = (2, 15), Way = [new(3, .20f), new(9, 1.15f), new(16, 2.0f), new(25, 2.3f)], Notes = [new(1, "veil", 1, Rig.Chest)],
        Keys = [new(6) { Hips = V(-.01f, .860f, -.02f), Pelvis = V(-30, 6, 0), Chest = V(-46, 12, 0), Grip = V(-.40f, 1.02f, .10f), Tip = V(-.46f, -.20f, .80f) }, new(15) { Hips = V(-.01f, .870f, -.02f), Chest = V(-46, 8, 0), Grip = V(-.38f, 1.04f, .14f), Tip = V(-.30f, .10f, .92f) }, new(24) { Hips = V(-.02f, .930f, -.02f), Chest = V(-44, 1, 0) }],
    };
    /// <summary>He bows, and means it.</summary>
    public static readonly Move Bow = new("bow", 112)
    {
        Aim = 112, Turn = 4, Notes = [new(24, "salute", 1, Rig.Sword)], Steps = [new(Foot.Left, 4, 18, .09f, .06f, 10), new(Foot.Right, 12, 28, -.10f, -.06f, -20), new(Foot.Left, 82, 96, .12f, .20f, 4), new(Foot.Right, 90, 106, -.14f, -.22f, -44)],
        Keys =
        [
            new(20) { Hips = V(0, .965f, 0), Pelvis = V(-6, 0, 0), Chest = V(-10, -3, 0), Head = V(0, 0, 0), Grip = V(-.08f, 1.36f, .32f), Tip = V(-.02f, 1, .02f), Edge = V(-1, 0, 0), Still = true },
            new(50) { Hips = V(0, .945f, -.08f), Pelvis = V(-8, 16, 0), Chest = V(-14, 40, 0), Head = V(0, 26, 0), Grip = V(-.56f, 1.00f, .16f), Tip = V(-.86f, -.36f, .34f), Still = true },
            new(66) { Hips = V(0, .945f, -.08f), Pelvis = V(-8, 16, 0), Chest = V(-14, 40, 0), Head = V(0, 26, 0), Grip = V(-.56f, 1.00f, .16f), Tip = V(-.86f, -.36f, .34f), Still = true },
            new(94) { Hips = V(-.01f, .950f, -.01f), Pelvis = V(-26, 0, 0), Chest = V(-38, -2, 0), Head = V(0, 0, 0), Grip = V(-.32f, 1.08f, .28f), Tip = V(.10f, .10f, .98f) },
        ],
    };

    // ------------------------------------------------------------------ the house comes down

    /// <summary>He takes the sabre in both hands, and the hall hears what he has been holding back.</summary>
    public static readonly Move Unveil = new("unveil", 118)
    {
        Next = 104, Free = 104, Aim = 90, Turn = 4, Safe = (0, 104), Notes = [new(2, "breath", 1.4f, Rig.Head), new(56, "roar", 2, Rig.Head)], Steps = [new(Foot.Right, 6, 20, -.20f, -.20f, -40), new(Foot.Left, 40, 52, .20f, .20f, 16), new(Foot.Right, 88, 102, -.17f, -.26f, -44)],
        Keys =
        [
            new(22) { Hips = V(0, .86f, -.08f), Pelvis = V(-6, 18, 0), Chest = V(-8, 48, 0), Head = V(0, 34, 0), Grip = V(-.10f, .82f, .36f), Tip = V(-.60f, -.60f, .50f) },
            new(40) { Hips = V(0, .85f, -.08f), Pelvis = V(-6, 18, 0), Chest = V(-8, 52, 0), Head = V(0, 38, 0), Grip = V(-.10f, .80f, .36f), Tip = V(-.62f, -.62f, .46f), Still = true },
            new(58) { Hips = V(0, .93f, .06f), Pelvis = V(0, -8, 0), Chest = V(0, -30, 0), Head = V(0, -24, 0), Grip = V(-.34f, 1.12f, .22f), Tip = V(-.88f, .30f, .20f) },
            new(84) { Hips = V(0, .93f, .05f), Pelvis = V(0, -7, 0), Chest = V(0, -28, 0), Head = V(4, -20, 0), Grip = V(-.34f, 1.12f, .22f), Tip = V(-.86f, .36f, .20f), Still = true },
        ],
    };
    private static Move Ruins(Move move, string name, float damage, float by, params (Act, string)[] then)
    {
        var m = move.Stretch(by); return m with { Name = name, Then = then, Cuts = [.. m.Cuts.Select(c => c with { Damage = damage, Traits = c.Traits | Traits.Breaks })] };
    }
    public static readonly Move Storm = Ruins(Brothers.Wrath, "storm", 21, .94f, (Act.Light, "storm2"), (Act.Heavy, "gale")), Storm2 = Ruins(Brothers.Rising, "storm2", 20, .94f, (Act.Light, "gale")), Gale = Ruins(Brothers.Crown, "gale", 25, .96f, (Act.Heavy, "ruin"));
    /// <summary>Straight down, through whatever is there.</summary>
    public static readonly Move Ruin = Ruins(Brothers.Verdict, "ruin", 38, 1) with { Notes = [new(6, "breath", 1.3f, Rig.Head), new(43, "rubble", 1, Rig.Sword)] };

    /// <summary>His cloak opens, and for a moment he hangs over the hall like the bird on his shield.</summary>
    public static readonly Move Wings = new("wings", 128)
    {
        Next = 110, Free = 112, Aim = 40, Turn = 6, Reach = 1.2f, Steady = (14, 78), Safe = (36, 54), Notes = [new(28, "wings", 1.3f, Rig.Chest), new(67, "rubble", 1.4f, Rig.Sword)], Cuts = [new(60, 68, 36, 46) { Heft = Heft.Fell, Stop = 9, Push = 1.6f, Traits = Traits.Breaks }],
        Way = [new(28, 0), new(34, .30f, 0, .55f), new(43, 1.9f, 0, 2.05f), new(52, 3.6f, 0, 2.10f), new(60, 4.9f, 0, 1.0f), new(65, 5.4f), new(74, 5.5f)], Steps = [new(Foot.Right, 4, 14, -.18f, -.18f, -40), new(Foot.Left, 30, 65, .17f, .32f, 10, .16f), new(Foot.Right, 32, 66, -.17f, -.22f, -36, .24f), new(Foot.Right, 98, 114, -.16f, -.24f, -40)],
        Keys =
        [
            new(16) { Hips = V(0, .68f, -.08f), Pelvis = V(-16, 20, 0), Chest = V(-28, 44, 0), Grip = V(-.34f, .84f, .04f), Tip = V(-.52f, -.30f, -.80f) },
            new(27) { Hips = V(0, .64f, -.08f), Pelvis = V(-16, 22, 0), Chest = V(-30, 48, 0), Grip = V(-.34f, .82f, .00f), Tip = V(-.48f, -.30f, -.82f), Still = true },
            new(32) { Grip = V(-.48f, 1.20f, .13f), Tip = V(-.62f, .05f, -.78f) },
            new(40) { Hips = V(0, .98f, .02f), Pelvis = V(-12, -4, 0), Chest = V(-20, -18, 0), Grip = V(-.27f, 1.77f, .18f), Tip = V(-.10f, .52f, -.84f), ElbowR = .7f, ElbowL = .7f },
            new(54) { Hips = V(0, .95f, .04f), Pelvis = V(-10, 6, 0), Chest = V(-16, -10, 0), Head = V(0, 16, 0), Grip = V(-.24f, 1.86f, .21f), Tip = V(-.04f, .50f, -.86f), ElbowR = .7f, ElbowL = .7f, Still = true },
            new(61) { Hips = V(.01f, .86f, .12f), Pelvis = V(-2, 16, 0), Chest = V(-2, 24, 0), Grip = V(-.07f, 1.52f, .71f), Tip = V(0, .30f, .95f) },
            new(66) { Hips = V(.01f, .60f, .12f), Pelvis = V(2, 26, 0), Chest = V(4, 56, 0), Grip = V(-.06f, .78f, .54f), Tip = V(.02f, -.25f, .97f) },
            new(84) { Hips = V(.01f, .58f, .10f), Chest = V(4, 58, 0), Head = V(0, 36, 0), Grip = V(-.06f, .76f, .51f), Tip = V(.02f, -.25f, .97f), Still = true },
            new(108) { Hips = V(0, .82f, .00f), Chest = V(-20, 24, 0), Grip = V(-.18f, 1.02f, .28f), Tip = V(.04f, .30f, .95f) },
        ],
    };
    /// <summary>Shoulder first, through the hall and everything that stands in it.</summary>
    public static readonly Move Rush = new("rush", 122)
    {
        Next = 104, Free = 106, Aim = 30, Turn = 6, Steady = (10, 74), Notes = [new(10, "breath", 1.4f, Rig.Head), new(28, "whoosh", 1.4f, Rig.Chest)], Cuts = [new(31, 58, 32, 40) { With = Shoulder, Heft = Heft.Fell, Stop = 8, Push = 2.2f, Traits = Traits.Breaks }], Way = [new(24, -.12f), new(30, .15f), new(44, 3.6f), new(56, 6.4f), new(68, 7.1f)],
        Steps = [new(Foot.Left, 4, 14, .15f, -.34f, 10), new(Foot.Left, 25, 33, .12f, .44f, 4), new(Foot.Right, 32, 40, -.12f, .50f, -8), new(Foot.Left, 39, 47, .12f, .52f, 4), new(Foot.Right, 46, 54, -.12f, .50f, -8), new(Foot.Left, 53, 62, .14f, .46f, 6), new(Foot.Right, 62, 74, -.17f, -.06f, -36)],
        Keys =
        [
            new(16) { Hips = V(-.02f, .80f, -.16f), Pelvis = V(24, 14, 0), Chest = V(48, 28, 0), Grip = V(.16f, 1.00f, .30f), Tip = V(-.96f, .10f, -.22f), Still = true },
            new(25) { Hips = V(-.02f, .78f, -.18f), Pelvis = V(26, 15, 0), Chest = V(52, 31, 0), Grip = V(.16f, .98f, .28f), Tip = V(-.96f, .08f, -.22f), Still = true },
            new(36) { Hips = V(0, .80f, .16f), Pelvis = V(24, 20, 0), Chest = V(50, 40, 0), Head = V(-20, 10, 0), Grip = V(.08f, .98f, .51f), Tip = V(-.98f, .00f, -.16f) },
            new(56) { Hips = V(0, .80f, .16f), Pelvis = V(24, 20, 0), Chest = V(50, 40, 0), Head = V(-20, 10, 0), Grip = V(.08f, .98f, .51f), Tip = V(-.98f, .00f, -.16f) },
            new(70) { Hips = V(0, .74f, -.04f), Pelvis = V(10, 14, 0), Chest = V(24, 34, 0), Grip = V(-.24f, .90f, .10f), Tip = V(-.80f, -.20f, .30f) },
            new(94) { Hips = V(0, .76f, -.02f), Chest = V(4, 34, 0), Head = V(0, 20, 0), Grip = V(-.26f, .88f, .24f), Tip = V(-.30f, -.50f, .80f) },
        ],
    };

    // ------------------------------------------------------------------ the morning

    private static Move Swift(Move move, float by, float damage, Heft heft = Heft.Heavy) { var m = move.Stretch(by); return m with { Cuts = [.. m.Cuts.Select(c => c with { Damage = damage, Heft = heft })] }; }
    // The free arm stays before his face, however deep he bends.
    private static Move Dazzled(Move move)
    {
        static Vector3 Face(Vector3 hips, float pelvis, float chest) { pelvis *= PI / 180; chest *= PI / 180; return hips + V(0, .15f * Cos(pelvis) + .55f * Cos(chest), .15f * Sin(pelvis) + .55f * Sin(chest)); }
        var usual = Face(V(-.01f, .880f, -.05f), 12, 24);
        return move with { Keys = [.. move.Keys.Select(k => k.Fist != null || k.Hips is not { } hips ? k : k with { Fist = V(.19f, 1.55f, .52f) + (Face(hips, k.Pelvis?.Y ?? 12, k.Chest?.Y ?? 24) - usual) with { X = 0 } })] };
    }
    // A longer breath at the top of a blow.
    private static Move Wait(Move move, float at, int more)
    {
        float T(float t) => t >= at ? t + more : t; int I(int t) => (int)T(t);
        return move with
        {
            Length = move.Length + more, Next = I(move.Next), Free = I(move.Free), Aim = I(move.Aim), Steady = (I(move.Steady.From), I(move.Steady.To)), Cuts = [.. move.Cuts.Select(c => c with { From = I(c.From), To = I(c.To) })], Way = [.. move.Way.Select(w => w with { At = T(w.At) })],
            Steps = [.. move.Steps.Select(s => s with { Lift = T(s.Lift), Land = T(s.Land) })], Keys = [.. move.Keys.SelectMany(k => k.At == at ? (Key[])[k with { Still = true }, k with { At = at + more, Still = true }] : [k with { At = T(k.At) }])],
        };
    }
    public static readonly Move Flare = Swift(Leaf with { Name = "flare", Then = [(Act.Light, "flare2")] }, .92f, 12, Heft.Light), Flare2 = Swift(Answer with { Name = "flare2", Then = [(Act.Light, "flare3")] }, .72f, 12, Heft.Light), Flare3 = Swift(Lesson with { Name = "flare3", Then = [(Act.Light, "flare4"), (Act.Heavy, "point")] }, .74f, 15), Flare4 = Swift(Point with { Name = "flare4" }, .90f, 18, Heft.Light),
        Plunge = Swift(Glide with { Name = "plunge", Then = [(Act.Light, "flare2")] }, .86f, 20);

    // ------------------------------------------------------------------ his stances

    /// <summary>Upright and in profile, the sabre held out as if to point something out.</summary>
    private static readonly Pose Court = (Lord(0) with { Hips = V(-.01f, .950f, -.02f), Pelvis = V(-32, 0, 0), Chest = V(-46, -3, 0), Head = V(0, 0, 0), Grip = V(-.32f, 1.10f, .28f), Tip = V(.16f, .30f, .94f), Edge = V(.05f, -.95f, .3f) }).On(Stances.Base);
    private static readonly Pose Idle = (Lord(0) with { Hips = V(0, .975f, -.01f), Pelvis = V(-6, -1, 0), Chest = V(-9, -3, 0), Head = V(0, 4, 0), Grip = V(-.31f, .82f, .12f), Tip = V(-.12f, -.56f, .82f), Edge = V(0, -.85f, -.5f) }).On(Stances.Base);
    private static readonly Pose Parry = (Lord(0) with { Hips = V(-.01f, .925f, -.05f), Pelvis = V(-32, 1, 0), Chest = V(-44, 0, 1), Grip = V(-.26f, 1.46f, .44f), Tip = V(.76f, -.42f, .50f), Edge = V(-.4f, .2f, .9f), ElbowR = .35f }).On(Stances.Base);
    private static readonly Pose Sweeps = (Lord(0) with { Hips = V(0, .930f, .02f), Pelvis = V(-14, 8, 0), Chest = V(-22, 14, 0), Grip = V(-.40f, .99f, .07f), Tip = V(-.52f, -.30f, -.80f) }).On(Stances.Base);
    private static readonly Pose Roof = new Key(0) { Hips = V(-.02f, .900f, -.05f), Pelvis = V(-32, 6, 0), Chest = V(-46, 12, 3), Head = V(-3, 6, 0), Grip = V(-.32f, 1.32f, .23f), Tip = V(-.22f, .97f, .12f), ElbowR = .15f, ElbowL = .15f }.On(Stances.Base);
    private static readonly Pose Bars = new Key(0) { Hips = V(-.01f, .880f, -.05f), Pelvis = V(-24, 6, 0), Chest = V(-28, 12, 2), Head = V(-4, 6, 0), Grip = V(-.22f, 1.44f, .40f), Tip = V(.66f, -.34f, .56f), Edge = V(-.4f, .3f, .85f), ElbowR = .3f, ElbowL = .3f }.On(Stances.Base);
    /// <summary>One arm before the face, against the window.</summary>
    private static readonly Pose Blind = new Key(0) { Hips = V(-.01f, .880f, -.05f), Pelvis = V(-20, 12, 0), Chest = V(-26, 24, -3), Head = V(8, 10, 5), Grip = V(-.40f, 1.02f, .10f), Tip = V(-.10f, .30f, .94f), Fist = V(.19f, 1.55f, .52f), Board = V(.2f, .3f, 1), ElbowL = .55f }.On(Stances.Base);

    /// <summary>The first of the three: he duels.</summary>
    public static readonly Kind Duel = new("radu")
    {
        Scale = 1.183f, Plated = true, WeaponEnds = (-.26f, 1.15f), Health = 780, Might = .44f, Stance = 160, StanceBack = 13, Weight = 2, Skin = Stuff.Steel, ParryFor = 10, GuardArc = 75, BrokenFor = 130, Walk = 1.35f, Run = 3.3f, Sprint = 5.2f, Turning = 7, Weapon = Sabre, TwoEdged = false,
        Stand = Court, Calm = Idle, Guard = Parry, Dash = Sweeps, Feet = (V(.10f, .24f, 2), V(-.13f, -.24f, -52)), CalmFeet = (V(.10f, .02f, 12), V(-.10f, -.03f, -16)), Track = .07f,
        Moves = Kind.Book(Lesson, Answer, Point, Later, Glide, Leaf, Leaf2, Rebuke, Veil, Bow),
        Openers = new Dictionary<(Act, When), string> { [(Act.Light, When.Stand)] = "lesson", [(Act.Heavy, When.Stand)] = "late", [(Act.SpecialA, When.Stand)] = "glide", [(Act.SpecialB, When.Stand)] = "leaf", [(Act.Bash, When.Stand)] = "rebuke", [(Act.Dodge, When.Stand)] = "veil", [(Act.Taunt, When.Stand)] = "bow" },
    };
    /// <summary>The second: he fights to win, and the hall may fall.</summary>
    public static readonly Kind Fury = Duel with
    {
        Paired = true, Span = -.165f, Weight = 3, Walk = 1.6f, Run = 3.8f, Turning = 6, Stand = Roof, Calm = Roof with { Grip = V(-.16f, 1.06f, .33f), Blade = Pose.Edge(V(.15f, .52f, .84f), -Vector3.UnitY) }, Guard = Bars, Dash = Roof with { Hips = V(0, .86f, .02f), Chest = V(-.5f, .45f, 0) }, Feet = (V(.15f, .22f, 6), V(-.17f, -.24f, -44)), Track = .085f,
        Moves = Kind.Book(Storm, Storm2, Gale, Ruin, Wings, Rush, Unveil, Rebuke with { Keys = Brothers.Pommel.Keys, Then = [] }, Veil),
        Openers = new Dictionary<(Act, When), string> { [(Act.Light, When.Stand)] = "storm", [(Act.Heavy, When.Stand)] = "ruin", [(Act.SpecialA, When.Stand)] = "wings", [(Act.SpecialB, When.Stand)] = "gale", [(Act.SpecialC, When.Stand)] = "rush", [(Act.Dodge, When.Stand)] = "veil", [(Act.Taunt, When.Stand)] = "unveil" },
    };
    /// <summary>The last: he burns.</summary>
    public static readonly Kind Burning = Duel with
    {
        Weight = 2, Walk = 1.8f, Run = 4.2f, Sprint = 6, Turning = 9, StanceBack = 6, Stand = Blind, Calm = Blind, Guard = Blind, CanGuard = false, Dash = Blind with { Chest = V(-.30f, .53f, 0), Grip = V(-.40f, .99f, .23f) }, Feet = (V(.15f, .20f, 6), V(-.16f, -.22f, -44)), Track = .085f,
        Moves = Kind.Book([.. new[] { Flare, Flare2, Flare3, Flare4, Plunge, Point, Later, Wings }.Select(Dazzled), Veil]),
        Openers = new Dictionary<(Act, When), string> { [(Act.Light, When.Stand)] = "flare", [(Act.Heavy, When.Stand)] = "late", [(Act.SpecialA, When.Stand)] = "plunge", [(Act.SpecialB, When.Stand)] = "flare3", [(Act.SpecialC, When.Stand)] = "wings", [(Act.Dodge, When.Stand)] = "veil" },
    };
}
