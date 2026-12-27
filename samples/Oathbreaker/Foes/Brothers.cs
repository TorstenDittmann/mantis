using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;
using static Mantis.Core.Behavior<MantisProject.Mind>;

namespace MantisProject;

/// <summary>
/// The knight's old order. Ilie keeps the gate with a greatsword, Matei rings the hours and carries a halberd, and Toma reads the
/// office behind a shield. They still fight by the rules they were taught: a salute, one opponent, a blow that can be seen.
/// </summary>
internal static class Brothers
{
    private static Vector3 V(float x, float y, float z) => new(x, y, z);
    // ------------------------------------------------------------------ Ilie, the greatsword

    /// <summary>From the high guard on the right down through the opposite hip.</summary>
    public static readonly Move Wrath = new("wrath", 86)
    {
        Next = 50, Free = 64, Aim = 28, Turn = 6, Reach = 1.62f, Then = [(Act.Light, "rising"), (Act.Heavy, "crown")], Steady = (20, 36),
        Cuts = [new(30, 36, 24, 26) { Heft = Heft.Heavy, Stop = 6, Push = 1.0f }], Way = [new(14, -.06f), new(24, 0), new(34, .82f), new(44, .95f)], Steps = [new(Foot.Right, 3, 14, -.17f, -.28f, -46), new(Foot.Left, 23, 32, .15f, .38f, 6), new(Foot.Right, 44, 56, -.16f, .02f, -26)],
        Keys =
        [
            new(10) { Hips = V(-.05f, .91f, -.08f), Pelvis = V(-34, 3, 0), Chest = V(-50, 4, 5), Grip = V(-.34f, 1.46f, .02f), Tip = V(-.22f, .90f, -.38f) },
            new(22) { Hips = V(-.08f, .89f, -.13f), Pelvis = V(-42, 2, 0), Chest = V(-64, -2, 8), Grip = V(-.34f, 1.60f, -.08f), Tip = V(-.12f, .56f, -.82f), Still = true },
            new(28) { Hips = V(-.05f, .90f, -.06f), Pelvis = V(-30, 5, 0), Chest = V(-54, 1, 6), Grip = V(-.33f, 1.68f, .04f), Tip = V(-.30f, .84f, -.44f) },
            new(32) { Hips = V(.01f, .85f, .10f), Pelvis = V(-6, 10, 0), Chest = V(-12, 16, 1), Grip = V(-.18f, 1.46f, .46f), Tip = V(-.34f, .30f, .89f) },
            new(35) { Hips = V(.03f, .79f, .16f), Pelvis = V(12, 13, 0), Chest = V(22, 32, -4), Grip = V(.08f, 1.02f, .48f), Tip = V(.44f, -.56f, .70f) },
            new(39) { Hips = V(.04f, .78f, .15f), Pelvis = V(18, 13, 0), Chest = V(36, 36, -6), Grip = V(.21f, .89f, .35f), Tip = V(.76f, -.62f, -.16f) },
            new(50) { Hips = V(.04f, .79f, .12f), Chest = V(40, 34, -6), Grip = V(.23f, 1.01f, .38f), Tip = V(.86f, -.43f, .25f) },
        ],
    };

    /// <summary>Back up the same way, the long edge first.</summary>
    public static readonly Move Rising = new("rising", 80)
    {
        Next = 46, Free = 58, Aim = 22, Turn = 6, Reach = 1.62f, Then = [(Act.Light, "crown")], Steady = (14, 30), Cuts = [new(24, 30, 20, 22) { Heft = Heft.Heavy, Stop = 5, Push = .8f }], Way = [new(12, .02f), new(18, .06f), new(28, .72f), new(38, .82f)], Steps = [new(Foot.Right, 15, 25, -.15f, .34f, -10), new(Foot.Left, 38, 52, .15f, .22f, 8)],
        Keys =
        [
            new(0) { Hips = V(.04f, .79f, .12f), Pelvis = V(18, 13, 0), Chest = V(40, 34, -6), Grip = V(.23f, 1.01f, .38f), Tip = V(.86f, -.43f, .25f) },
            new(12) { Hips = V(.06f, .78f, .02f), Pelvis = V(28, 12, 0), Chest = V(58, 26, -7), Grip = V(.31f, 1.04f, .26f), Tip = V(.84f, -.40f, -.34f), Still = true },
            new(18) { Hips = V(.05f, .79f, .05f), Pelvis = V(22, 12, 0), Chest = V(50, 26, -6), Grip = V(.29f, 1.02f, .30f), Tip = V(.88f, -.46f, -.12f) },
            new(25) { Hips = V(0, .83f, .12f), Pelvis = V(-2, 10, 0), Chest = V(10, 18, 0), Grip = V(.04f, 1.14f, .52f), Tip = V(.34f, -.16f, .93f) },
            new(29) { Hips = V(-.03f, .87f, .10f), Pelvis = V(-18, 6, 0), Chest = V(-26, 6, 4), Grip = V(-.24f, 1.44f, .40f), Tip = V(-.62f, .56f, .55f) },
            new(35) { Hips = V(-.05f, .89f, .04f), Pelvis = V(-28, 3, 0), Chest = V(-52, 0, 6), Grip = V(-.38f, 1.58f, .10f), Tip = V(-.60f, .74f, -.30f) },
            new(46) { Hips = V(-.05f, .89f, .00f), Chest = V(-56, 0, 6), Grip = V(-.36f, 1.56f, .04f), Tip = V(-.40f, .80f, -.45f) },
        ],
    };

    /// <summary>The whole circle, level with the ribs. Whoever ducks away to the side meets it there.</summary>
    public static readonly Move Crown = new("crown", 104)
    {
        Next = 86, Free = 88, Aim = 26, Turn = 5, Reach = 1.6f, Steady = (22, 44), Notes = [new(8, "breath", 1, Rig.Head)], Cuts = [new(33, 41, 28, 30) { Heft = Heft.Heavy, Stop = 7, Push = 1.5f }], Way = [new(26, -.04f), new(32, .06f), new(40, .72f), new(52, .84f)],
        Steps = [new(Foot.Right, 6, 18, -.19f, -.30f, -60), new(Foot.Left, 27, 35, .17f, .34f, 16), new(Foot.Right, 42, 54, -.12f, .20f, 4), new(Foot.Left, 62, 76, .14f, .20f, 6)],
        Keys =
        [
            new(14) { Hips = V(-.07f, .84f, -.10f), Pelvis = V(-46, 6, 0), Chest = V(-72, 10, 6), Grip = V(-.40f, 1.22f, -.08f), Tip = V(-.74f, .22f, -.63f) },
            new(26) { Hips = V(-.10f, .81f, -.13f), Pelvis = V(-54, 6, 0), Chest = V(-90, 9, 8), Grip = V(-.43f, 1.24f, -.22f), Tip = V(-.40f, .22f, -.89f), Still = true },
            new(30) { Hips = V(-.055f, .815f, -.04f), Pelvis = V(-34, 7, 0), Chest = V(-70, 11, 6), Grip = V(-.60f, 1.25f, .10f), Tip = V(-.86f, .14f, -.48f) },
            new(33) { Hips = V(-.01f, .82f, .04f), Pelvis = V(-16, 8, 0), Chest = V(-44, 14, 3), Grip = V(-.49f, 1.24f, .33f), Tip = V(-.95f, .06f, .30f) },
            new(37) { Hips = V(.02f, .82f, .12f), Pelvis = V(6, 8, 0), Chest = V(4, 15, 0), Grip = V(-.08f, 1.22f, .58f), Tip = V(-.10f, .02f, .99f) },
            new(41) { Hips = V(.05f, .81f, .13f), Pelvis = V(24, 8, 0), Chest = V(46, 16, -5), Grip = V(.24f, 1.20f, .32f), Tip = V(.93f, .02f, .36f) },
            new(50) { Hips = V(.06f, .80f, .10f), Pelvis = V(34, 9, 0), Chest = V(70, 20, -8), Grip = V(.30f, 1.14f, .08f), Tip = V(.94f, .10f, -.32f) },
            new(76) { Hips = V(.03f, .82f, .04f), Chest = V(30, 26, -3), Grip = V(.14f, .92f, .30f), Tip = V(.60f, -.28f, .75f) },
        ],
    };

    /// <summary>Straight up, a breath, and straight down. The stone below feels it too. After it he needs a long time.</summary>
    public static readonly Move Verdict = new("verdict", 118)
    {
        Next = 104, Free = 104, Aim = 32, Turn = 5, Reach = 1.6f, Charge = (28, 40), Steady = (20, 42), Notes = [new(6, "breath", 1.2f, Rig.Head), new(43, "rubble", .5f, Rig.Sword)], Cuts = [new(36, 42, 36, 44) { Heft = Heft.Fell, Stop = 9, Push = 1.2f }], Way = [new(28, -.05f), new(34, .10f), new(41, .86f), new(50, .92f)],
        Steps = [new(Foot.Right, 4, 16, -.17f, -.26f, -44), new(Foot.Left, 30, 38, .15f, .42f, 4), new(Foot.Right, 80, 96, -.16f, -.14f, -38)],
        Keys =
        [
            new(16) { Hips = V(-.02f, .94f, -.05f), Pelvis = V(-24, -2, 0), Chest = V(-28, -10, 2), Grip = V(-.14f, 1.78f, .06f), Tip = V(-.02f, .80f, -.60f), ElbowR = .5f, ElbowL = .5f },
            new(28) { Hips = V(-.02f, .95f, -.08f), Pelvis = V(-26, -4, 0), Chest = V(-30, -15, 2), Head = V(-4, 2, 0), Grip = V(-.22f, 1.90f, .16f), Tip = V(0, .48f, -.88f), ElbowR = .7f, ElbowL = .7f, Still = true },
            new(34) { Hips = V(0, .93f, .06f), Pelvis = V(-10, 6, 0), Chest = V(-12, 4, 0), Grip = V(-.13f, 1.89f, .58f), Tip = V(0, .96f, .28f), ElbowR = .5f, ElbowL = .5f },
            new(38) { Hips = V(.01f, .84f, .16f), Pelvis = V(0, 14, 0), Chest = V(0, 28, 0), Grip = V(-.05f, 1.42f, .81f), Tip = V(0, .06f, 1) },
            new(42) { Hips = V(.01f, .70f, .16f), Pelvis = V(2, 22, 0), Chest = V(4, 50, 0), Grip = V(-.02f, .76f, .52f), Tip = V(.02f, -.37f, .93f) },
            new(54) { Hips = V(.01f, .68f, .14f), Chest = V(4, 54, 0), Head = V(0, 34, 0), Grip = V(-.02f, .70f, .46f), Tip = V(.02f, -.37f, .93f) },
            new(78) { Hips = V(.01f, .70f, .11f), Chest = V(2, 50, 0), Head = V(0, 28, 0), Grip = V(-.02f, .74f, .44f), Tip = V(.02f, -.38f, .93f) },
            new(98) { Hips = V(0, .84f, .02f), Chest = V(-16, 24, 0), Grip = V(-.16f, .98f, .32f), Tip = V(.10f, .30f, .95f) },
        ],
    };

    /// <summary>The point from the hip, for anybody who drinks at the wrong moment.</summary>
    public static readonly Move Point = new("point", 78)
    {
        Next = 62, Free = 64, Aim = 27, Turn = 8, Reach = 2.25f, Cuts = [new(29, 34, 22, 20) { Stop = 6, Push = .8f }], Way = [new(18, -.08f), new(24, .02f), new(35, 1.14f), new(46, 1.25f)], Steps = [new(Foot.Right, 4, 14, -.17f, -.30f, -50), new(Foot.Left, 23, 32, .13f, .50f, 3), new(Foot.Right, 26, 40, -.17f, -.40f, -50, .03f), new(Foot.Right, 50, 62, -.15f, -.10f, -34)],
        Keys =
        [
            new(12) { Hips = V(-.05f, .84f, -.12f), Pelvis = V(-44, 5, 0), Chest = V(-62, 8, 4), Grip = V(-.36f, 1.06f, -.16f), Tip = V(.10f, .10f, .99f), Edge = V(.1f, -1, 0) },
            new(23) { Hips = V(-.07f, .81f, -.17f), Pelvis = V(-50, 5, 0), Chest = V(-72, 8, 5), Grip = V(-.36f, 1.12f, -.28f), Tip = V(.12f, .04f, .99f), Edge = V(.2f, -1, 0), Still = true },
            new(28) { Hips = V(-.02f, .82f, .04f), Pelvis = V(-26, 8, 0), Chest = V(-40, 12, 3), Grip = V(-.28f, 1.18f, .16f), Tip = V(.08f, .02f, 1), Edge = V(.7f, -.7f, 0) },
            new(32) { Hips = V(.02f, .77f, .22f), Pelvis = V(0, 14, 0), Chest = V(14, 26, -2), Grip = V(-.08f, 1.20f, 1.00f), Tip = V(.02f, .00f, 1), Edge = V(.95f, .30f, 0) },
            new(40) { Hips = V(.02f, .77f, .21f), Chest = V(14, 27, -2), Grip = V(-.09f, 1.17f, .95f), Tip = V(.02f, -.02f, 1), Edge = V(.95f, .30f, 0) },
            new(60) { Hips = V(0, .84f, .06f), Chest = V(-20, 16, 0), Grip = V(-.22f, 1.08f, .30f), Tip = V(.06f, .30f, .95f), Edge = V(.4f, -.9f, 0) },
        ],
    };

    /// <summary>The pommel into the visor of somebody who stands too close.</summary>
    public static readonly Move Pommel = new("pommel", 56)
    {
        Next = 40, Free = 42, Aim = 16, Turn = 8, Reach = .92f, Then = [(Act.Light, "wrath")], Cuts = [new(19, 24, 9, 26) { With = new(Rig.Sword, V(0, 0, -.30f), V(0, 0, -.05f), .07f), Heft = Heft.Heavy, Stop = 5, Push = .9f }], Way = [new(12, 0), new(22, .42f), new(30, .46f)], Steps = [new(Foot.Left, 13, 21, .14f, .30f, 4), new(Foot.Right, 28, 40, -.16f, -.20f, -40)],
        Keys =
        [
            new(11) { Hips = V(-.04f, .87f, -.09f), Pelvis = V(-36, 3, 0), Chest = V(-54, 4, 4), Grip = V(-.32f, 1.44f, .06f), Tip = V(-.10f, .72f, -.68f), ElbowR = .5f, Still = true },
            new(21) { Hips = V(.01f, .84f, .15f), Pelvis = V(2, 10, 0), Chest = V(14, 18, -2), Grip = V(-.14f, 1.50f, .50f), Tip = V(-.60f, .44f, -.67f), ElbowR = .5f },
            new(28) { Hips = V(.01f, .85f, .13f), Chest = V(12, 17, -2), Grip = V(-.18f, 1.46f, .46f), Tip = V(-.62f, .56f, -.55f) },
        ],
    };

    private static readonly Move Away = Swordsman.Dodge with { Cost = 0, Safe = (2, 10), Way = [new(2, .16f), new(7, .80f), new(14, 1.45f), new(22, 1.60f)] };

    /// <summary>The blade upright before the face, once, before the first blow.</summary>
    public static readonly Move Salute = new("salute", 96)
    {
        Aim = 96, Turn = 5, Notes = [new(20, "salute", 1, Rig.Sword)], Steps = [new(Foot.Left, 4, 16, .10f, .04f, 8), new(Foot.Right, 10, 22, -.10f, -.02f, -12), new(Foot.Left, 70, 84, .14f, .20f, 6), new(Foot.Right, 76, 90, -.16f, -.22f, -40)],
        Keys =
        [
            new(22) { Hips = V(0, .97f, 0), Pelvis = V(0, 0, 0), Chest = V(0, -2, 0), Head = V(0, 4, 0), Grip = V(-.02f, 1.34f, .30f), Tip = V(0, 1, .03f), Edge = V(-1, 0, 0), Still = true },
            new(46) { Hips = V(0, .97f, 0), Pelvis = V(0, 1, 0), Chest = V(0, 6, 0), Head = V(0, 18, 0), Grip = V(-.02f, 1.32f, .30f), Tip = V(0, 1, .06f), Edge = V(-1, 0, 0), Still = true },
            new(66) { Hips = V(-.01f, .95f, 0), Pelvis = V(-10, 2, 0), Chest = V(-16, 4, 0), Head = V(-2, 4, 0), Grip = V(-.30f, 1.00f, .26f), Tip = V(-.50f, -.52f, .70f) },
        ],
    };

    private static readonly Pose Plow = new Key(0) { Hips = V(-.015f, .905f, -.03f), Pelvis = V(-26, 4, 0), Chest = V(-34, 9, 1), Head = V(-3, 4, 0), Grip = V(-.24f, 1.04f, .22f), Tip = V(.20f, .62f, .76f), Edge = V(.1f, -.75f, .6f) }.On(Stances.Base);
    private static readonly Pose Hanging = new Key(0) { Hips = V(-.01f, .875f, -.04f), Pelvis = V(-24, 6, 0), Chest = V(-28, 12, 2), Head = V(-4, 6, 0), Grip = V(-.12f, 1.33f, .52f), Tip = V(.62f, -.30f, .60f), Edge = V(-.4f, .3f, .85f), ElbowR = .3f, ElbowL = .1f }.On(Stances.Base);
    /// <summary>Both hands on the pommel, the point between his feet.</summary>
    public static readonly Pose Planted = new Key(0) { Hips = V(0, .965f, -.02f), Pelvis = V(0, 2, 0), Chest = V(0, 9, 0), Head = V(0, 20, 0), Grip = V(-.09f, 1.14f, .44f), Tip = V(-.08f, -.79f, .61f), Edge = V(.40f, 0, .92f), ElbowR = .75f }.On(Stances.Base);

    public static readonly Kind Gate = new("ilie")
    {
        Scale = 1.05f, Broad = .055f, Plated = true, WeaponEnds = (-.33f, 1.20f), Health = 540, Might = .43f, Stance = 105, StanceBack = 11, Weight = 2, Skin = Stuff.Steel, ParryFor = 8, GuardArc = 65, Walk = 1.35f, Run = 2.9f, Sprint = 4.6f, Turning = 6, Paired = true, Span = -.19f, Weapon = new(Rig.Sword, V(0, 0, .16f), V(0, 0, 1.18f), .035f),
        Stand = Plow, Calm = Planted, Guard = Hanging, Dash = Stances.Dash, CalmFeet = (V(.14f, .02f, 16), V(-.14f, .00f, -16)), Moves = Kind.Book(Wrath, Rising, Crown, Verdict, Point, Pommel, Away, Salute),
        Openers = new Dictionary<(Act, When), string> { [(Act.Light, When.Stand)] = "wrath", [(Act.Heavy, When.Stand)] = "verdict", [(Act.Bash, When.Stand)] = "pommel", [(Act.SpecialA, When.Stand)] = "point", [(Act.SpecialB, When.Stand)] = "crown", [(Act.Dodge, When.Stand)] = "dodge", [(Act.Taunt, When.Stand)] = "salute" },
    };

    // ------------------------------------------------------------------ Matei, the halberd

    private static readonly Edge Axe = new(Rig.Sword, V(0, 0, 1.02f), V(0, 0, 1.52f), .09f);

    /// <summary>The axe over the head and down in front of the feet.</summary>
    public static readonly Move Fall = Verdict with
    {
        Name = "fall", Length = 104, Next = 86, Free = 88, Reach = 1.85f, Charge = (28, 26), Cuts = [new(36, 42, 30, 36) { Heft = Heft.Heavy, Stop = 8, Push = 1.2f }],
        Keys =
        [
            new(16) { Hips = V(-.02f, .93f, -.06f), Pelvis = V(-30, -2, 0), Chest = V(-40, -8, 2), Grip = V(-.30f, 1.37f, .21f), Tip = V(.45f, .89f, .07f) },
            new(28) { Hips = V(-.03f, .94f, -.10f), Pelvis = V(-32, -4, 0), Chest = V(-44, -14, 2), Head = V(-4, 2, 0), Grip = V(-.26f, 1.46f, .24f), Tip = V(.55f, .83f, -.12f), Still = true },
            new(34) { Hips = V(0, .92f, .04f), Pelvis = V(-16, 6, 0), Chest = V(-22, 4, 0), Grip = V(-.20f, 1.45f, .36f), Tip = V(.48f, .84f, .23f) },
            new(38) { Hips = V(.01f, .84f, .14f), Pelvis = V(-4, 14, 0), Chest = V(-4, 24, 0), Grip = V(-.30f, 1.23f, .33f), Tip = V(.28f, .09f, .96f) },
            new(42) { Hips = V(.01f, .72f, .14f), Pelvis = V(0, 20, 0), Chest = V(4, 44, 0), Grip = V(-.25f, .88f, .21f), Tip = V(.14f, -.29f, .95f) },
            new(56) { Hips = V(.01f, .70f, .12f), Chest = V(4, 48, 0), Head = V(0, 30, 0), Grip = V(-.12f, .80f, .18f), Tip = V(.02f, -.32f, .95f) },
            new(84) { Hips = V(0, .82f, .02f), Chest = V(-20, 22, 0), Grip = V(-.24f, .96f, .10f), Tip = V(.12f, .20f, .97f) },
        ],
    };
    /// <summary>A thrust with the spike, from farther than a sword reaches.</summary>
    public static readonly Move Pike = Thralls.Jab with { Name = "pike", Length = 62, Next = 38, Free = 48, Turn = 8, Reach = 2.35f, Notes = [], Then = [(Act.Light, "pike2"), (Act.Heavy, "mow")], Cuts = [new(28, 32, 18, 16) { Stop = 5, Push = .8f }], Way = [new(18, -.08f), new(23, -.03f), new(33, .72f), new(44, .80f)], Steps = [new(Foot.Right, 4, 14, -.16f, -.34f, -46), new(Foot.Left, 24, 31, .12f, .44f, 4), new(Foot.Right, 26, 38, -.16f, -.36f, -46, .03f), new(Foot.Right, 46, 58, -.15f, -.20f, -40)] };
    public static readonly Move Pike2 = (Pike with { Name = "pike2", Then = [(Act.Heavy, "mow")], Way = [new(12, 0), new(20, .13f), new(33, .72f), new(45, .86f)] }).Stretch(.72f);
    /// <summary>A wide mowing at the height of the knees and the waist. It asks for a step in, not for a step back.</summary>
    public static readonly Move Mow = new("mow", 100)
    {
        Next = 82, Free = 84, Aim = 28, Turn = 5, Reach = 1.9f, Steady = (20, 42), Notes = [new(6, "breath", 1, Rig.Head)], Cuts = [new(33, 41, 24, 28) { Heft = Heft.Heavy, Stop = 6, Push = 1.5f }, new(34, 40, 8, 10) { With = new(Rig.Sword, V(0, 0, .35f), V(0, 0, .95f), .04f, Stuff.Wood), Stop = 3 }], Way = [new(26, -.02f), new(32, .04f), new(40, .60f), new(52, .70f)],
        Steps = [new(Foot.Right, 4, 16, -.20f, -.28f, -60), new(Foot.Left, 26, 35, .18f, .34f, 18), new(Foot.Right, 44, 56, -.14f, .08f, -6), new(Foot.Left, 64, 78, .14f, .20f, 6)],
        Keys =
        [
            new(14) { Hips = V(-.07f, .83f, -.08f), Pelvis = V(-50, 6, 0), Chest = V(-78, 12, 5), Grip = V(-.42f, 1.10f, -.23f), Tip = V(-.48f, .12f, .86f) },
            new(26) { Hips = V(-.10f, .80f, -.11f), Pelvis = V(-60, 6, 0), Chest = V(-100, 12, 8), Grip = V(-.38f, 1.14f, -.43f), Tip = V(-.68f, .10f, .72f), Still = true },
            new(33) { Hips = V(-.02f, .79f, .02f), Pelvis = V(-26, 10, 0), Chest = V(-52, 18, 4), Grip = V(-.39f, 1.08f, .07f), Tip = V(-.18f, -.06f, .98f) },
            new(37) { Hips = V(.02f, .78f, .10f), Pelvis = V(4, 11, 0), Chest = V(4, 22, 0), Grip = V(-.20f, 1.06f, .44f), Tip = V(.64f, -.10f, .76f) },
            new(41) { Hips = V(.05f, .78f, .10f), Pelvis = V(24, 11, 0), Chest = V(50, 22, -5), Grip = V(.04f, 1.07f, .33f), Tip = V(.99f, -.05f, .12f) },
            new(52) { Hips = V(.06f, .78f, .07f), Pelvis = V(32, 11, 0), Chest = V(66, 24, -7), Grip = V(.12f, 1.00f, .16f), Tip = V(.98f, -.04f, -.10f) },
            new(76) { Hips = V(.02f, .83f, .02f), Chest = V(10, 22, -2), Grip = V(-.10f, .98f, .14f), Tip = V(.52f, .20f, .82f) },
        ],
    };
    /// <summary>The iron foot of the shaft, upward, against somebody who came inside the reach.</summary>
    public static readonly Move Butt = new("butt", 58)
    {
        Next = 42, Free = 44, Aim = 17, Turn = 8, Reach = .95f, Then = [(Act.Heavy, "mow")], Cuts = [new(19, 25, 10, 26) { With = new(Rig.Sword, V(0, 0, -.55f), V(0, 0, -.10f), .06f), Heft = Heft.Heavy, Stop = 5, Push = 1.3f }], Way = [new(12, 0), new(23, .40f), new(30, .44f)], Steps = [new(Foot.Right, 13, 21, -.12f, .30f, -8), new(Foot.Left, 30, 42, .14f, .22f, 6)],
        Keys =
        [
            new(12) { Hips = V(-.05f, .84f, -.06f), Pelvis = V(-44, 6, 0), Chest = V(-60, 12, 4), Grip = V(-.36f, .88f, -.10f), Tip = V(.20f, .60f, .77f), Still = true },
            new(22) { Hips = V(.01f, .86f, .13f), Pelvis = V(14, 6, 0), Chest = V(34, 6, -4), Grip = V(-.06f, 1.10f, .46f), Tip = V(.62f, .77f, -.15f) },
            new(29) { Hips = V(.02f, .87f, .12f), Chest = V(38, 4, -4), Grip = V(.04f, 1.15f, .47f), Tip = V(.63f, .76f, -.13f) },
        ],
    };
    private static readonly Pose Ported = new Key(0) { Hips = V(-.01f, .90f, -.05f), Pelvis = V(-34, 5, 0), Chest = V(-44, 11, 2), Head = V(-4, 5, 0), Grip = V(-.30f, 1.00f, .00f), Tip = V(.18f, .34f, .92f), Edge = V(.1f, -1, .2f) }.On(Stances.Base);
    private static readonly Pose Barred = new Key(0) { Hips = V(-.01f, .87f, -.05f), Pelvis = V(-22, 6, 0), Chest = V(-26, 13, 2), Head = V(-4, 6, 0), Grip = V(-.34f, 1.02f, .30f), Tip = V(.66f, .70f, .12f), Edge = V(0, 0, 1) }.On(Stances.Base);
    public static readonly Kind Tower = Gate with
    {
        Name = "matei", Scale = 1.03f, Health = 600, Might = .67f, Stance = 96, Span = .55f, Weapon = Axe, WeaponEnds = (-.955f, 1.78f), Stand = Ported, Guard = Barred, Dash = Ported with { Chest = V(-.5f, .45f, 0) }, Walk = 1.5f, Run = 3.2f, Turning = 7, TwoEdged = false,
        Calm = new Key(0) { Hips = V(0, .965f, -.01f), Pelvis = V(-6, 1, 0), Chest = V(-10, 5, 0), Head = V(0, 8, 0), Grip = V(-.31f, 1.02f, .27f), Tip = V(.10f, .99f, .04f), Edge = V(0, 0, 1) }.On(Stances.Base),
        Moves = Kind.Book(Fall, Pike, Pike2, Mow, Butt, Away, Salute with { Keys = [new(12) { Grip = V(-.36f, 1.02f, .24f), Tip = V(.24f, .78f, .6f) }, new(22) { Hips = V(0, .97f, 0), Pelvis = V(0, 0, 0), Chest = V(0, -3, 0), Head = V(0, 4, 0), Grip = V(-.12f, 1.01f, .45f), Tip = V(.10f, 1, .02f), Edge = V(0, 0, 1), Still = true }, new(46) { Hips = V(0, .96f, 0), Chest = V(0, 8, 0), Head = V(0, 22, 0), Grip = V(-.12f, 1.00f, .45f), Tip = V(.10f, 1, .02f), Edge = V(0, 0, 1), Still = true }] }),
        Openers = new Dictionary<(Act, When), string> { [(Act.Light, When.Stand)] = "pike", [(Act.Heavy, When.Stand)] = "fall", [(Act.Bash, When.Stand)] = "butt", [(Act.SpecialB, When.Stand)] = "mow", [(Act.Dodge, When.Stand)] = "dodge", [(Act.Taunt, When.Stand)] = "salute" },
    };

    // ------------------------------------------------------------------ Toma, sword and shield

    // The moves of the knight, as somebody performs them who has done it a hundred years too long.
    private static Move Slow(Move move, float by, float damage) { var m = move.Stretch(by); return m with { Cost = 0, Cuts = [.. m.Cuts.Select(c => c with { Damage = damage, Heft = damage > 20 ? Heft.Heavy : Heft.Light })] }; }
    // A pause at the top of the blow, which the eye can catch.
    private static Move Late(Move move, float at, int wait, float damage)
    {
        float T(float t) => t >= at ? t + wait : t; int I(int t) => (int)T(t);
        // He stands still in that pause: a foot that would be in the air just then leaves the ground after it.
        Way last = move.Way.LastOrDefault(w => w.At <= at), next = move.Way.FirstOrDefault(w => w.At > at); var here = next.At > at ? last with { At = at, Forward = float.Lerp(last.Forward, next.Forward, (at - last.At) / (next.At - last.At)) } : last;
        return move with
        {
            Cost = 0, Length = move.Length + wait + 8, Next = I(move.Next) + 6, Free = I(move.Free) + 12, Aim = I(move.Aim), Steady = (I(move.Steady.From), I(move.Steady.To)), Keys = [.. move.Keys.SelectMany(k => k.At < at ? [k] : k.At == at ? (Key[])[k with { Still = true }, k with { At = at + wait, Still = true }] : [k with { At = T(k.At) }])],
            Way = [.. move.Way.Where(w => w.At < at), here, here with { At = at + wait }, .. move.Way.Where(w => w.At > at).Select(w => w with { At = w.At + wait })], Steps = [.. move.Steps.Select(s => s.Land > at ? s with { Lift = s.Lift + wait, Land = s.Land + wait } : s)], Cuts = [.. move.Cuts.Select(c => c with { From = I(c.From), To = I(c.To), Damage = damage })],
        };
    }
    public static readonly Kind Office = Swordsman.Kind with
    {
        Mail = 1, Unstopped = false, StaminaBack = 38,
        Name = "toma", Scale = 1.02f, Health = 570, Might = .64f, Stamina = 200, Stance = 100, StanceBack = 11, Weight = 2, Flasks = 0, ParryFor = 8, BrokenFor = 150, Walk = 1.5f, Run = 3.2f, Sprint = 5, Turning = 7,
        Moves = Kind.Book(Late(Swordsman.Cut1, 6, 13, 17), Late(Swordsman.Cut2, 5, 8, 17), Late(Swordsman.Cut3, 11, 12, 27), Late(Swordsman.Heavy, 15, 9, 32) with { Charge = (24, 34) }, Late(Swordsman.Bash, 4, 9, 7), Late(Swordsman.Thrust, 8, 12, 21), Away, Salute),
        Openers = new Dictionary<(Act, When), string> { [(Act.Light, When.Stand)] = "cut1", [(Act.Heavy, When.Stand)] = "heavy", [(Act.Bash, When.Stand)] = "bash", [(Act.SpecialA, When.Stand)] = "thrust", [(Act.Dodge, When.Stand)] = "dodge", [(Act.Taunt, When.Stand)] = "salute" },
    };
}

/// <summary>
/// A brother salutes and then fights as he was taught. He walks, keeps the measure, covers himself when a blow is on its way, and
/// answers a mistake at once. Below half of his strength he grows impatient and joins more blows together.
/// </summary>
internal sealed class BrotherMind(Post post, int seed) : Mind(post, seed)
{
    protected override int Remembers => 60 * 20;
    private static readonly Plan[] Greatsword =
    [
        new("wrath", [Act.Light], 0, 2.7f, 1), new("wrath and rising", [Act.Light, Act.Light], 0, 2.7f, 1.2f), new("wrath, rising, crown", [Act.Light, Act.Light, Act.Light], 0, 2.7f, .4f, 200) { If = m => ((BrotherMind)m).Grim },
        new("verdict", [Act.Heavy], 0, 2.8f, .9f, 260) { Holds = [0, 14, 30] }, new("point", [Act.SpecialA], 2.4f, 4.0f, 1.2f, 90), new("pommel", [Act.Bash], 0, 1.25f, 1.6f, 100), new("pommel and wrath", [Act.Bash, Act.Light], 0, 1.25f, 1, 220) { If = m => ((BrotherMind)m).Grim }, new("crown", [Act.SpecialB], 0, 2.6f, .7f, 200),
    ], Halberd =
    [
        new("pike", [Act.Light], 1.8f, 3.6f, 1), new("two pikes", [Act.Light, Act.Light], 1.8f, 3.4f, 1.1f), new("pike and mow", [Act.Light, Act.Heavy], 1.6f, 3.2f, .7f, 200), new("fall", [Act.Heavy], 1.2f, 3.1f, .9f, 200) { Holds = [0, 12, 24] },
        new("mow", [Act.SpecialB], .8f, 2.9f, .8f, 160), new("butt", [Act.Bash], 0, 1.4f, 2, 80), new("butt and mow", [Act.Bash, Act.Heavy], 0, 1.4f, 1.2f, 220) { If = m => ((BrotherMind)m).Grim },
    ], Shield =
    [
        new("cut", [Act.Light], 0, 2.3f, .8f), new("two cuts", [Act.Light, Act.Light], 0, 2.3f, 1.2f), new("three cuts", [Act.Light, Act.Light, Act.Light], 0, 2.3f, .7f, 160), new("cut and heavy", [Act.Light, Act.Heavy], 0, 2.3f, .7f, 200), new("heavy", [Act.Heavy], 0, 2.7f, .7f, 200) { Holds = [0, 12, 26] },
        new("bash", [Act.Bash], 0, 1.6f, 1, 120), new("bash and cut", [Act.Bash, Act.Light], 0, 1.6f, 1.1f, 200), new("thrust", [Act.SpecialA], 1.8f, 3.2f, 1, 90),
    ];
    protected override Plan[] Plans => Self.Kind == Brothers.Gate ? Greatsword : Self.Kind == Brothers.Tower ? Halberd : Shield;
    public bool Grim => Self.Health < Self.HealthMost * .5f;
    private float Measure => Self.Kind == Brothers.Tower ? 3.1f : 2.7f;
    private bool _saluted; private int _patience = 60, _cover; private float _nerve = 1;

    protected override BehaviorNode<Mind> Fight() => Selector("duels",
        Sequence("greeting", Condition("has not saluted", m => ((BrotherMind)m).Greets()), Action("salutes", _ => BehaviorStatus.Running)),
        Sequence("attack", Condition("is striking", m => ((BrotherMind)m).Striking), Action("strikes", m => ((BrotherMind)m).Follow() ? BehaviorStatus.Running : ((BrotherMind)m).Rest())),
        Sequence("answer", Condition("sees a mistake", m => ((BrotherMind)m).Sees && ((BrotherMind)m).Careless && m.Distance < 4.2f), Action("answers it", m => ((BrotherMind)m).Answer())),
        Sequence("cover", Condition("sees a blow coming", m => ((BrotherMind)m).Covers()), Action("covers", m => ((BrotherMind)m).Hold())),
        Sequence("attack soon", Condition("is ready", m => --((BrotherMind)m)._patience <= 0 && m.Pack.Ask(m.Self, 9)), Action("steps in", m => ((BrotherMind)m).Close())),
        Action("measures", m => ((BrotherMind)m).Measures()));

    private bool Greets()
    {
        Self.Ready = true; if (_saluted) return false; if (Distance > 9) { Go(Hero.Feet, Pace.Walk, true); return true; } if (Self.Motion?.Name == "salute") { if (Distance < 2.2f || Hero.Motion is { Cuts.Length: > 0 } && Distance < 3) { _saluted = true; return false; } if (Self.At > Self.Motion.Length - 4) _saluted = true; return true; } Will = Will with { Act = Act.Taunt, Face = Hero.Middle }; return true;
    }
    private BehaviorStatus Rest() { _patience = Grim ? Luck.Next(24, 76) : Luck.Next(48, 124); _nerve = 1; return BehaviorStatus.Success; }

    private BehaviorStatus Answer()
    {
        if (Self.Doing != MantisProject.Doing.Free) return BehaviorStatus.Failure; var far = Plans.Where(p => p.Acts.Length == 1 && Distance <= p.Far + .6f && Distance >= p.Near).ToArray(); if (far.Length == 0) return BehaviorStatus.Failure; Pack.Ask(Self, 20); Strike(far[Luck.Next(far.Length)]); Follow(); return BehaviorStatus.Running;
    }

    // Once for each blow he decides whether to trust his guard.
    private bool Covers()
    {
        if (_cover > 0) { _cover--; return true; } var then = Seen(Reaction); bool comes = Threatened(3.0f); if (!comes) { _judged = null; return false; } if (_judged == then.Motion && then.At > _judgedAt) { _judgedAt = then.At; return false; }
        (_judged, _judgedAt) = (then.Motion, then.At); if (Self.Doing != MantisProject.Doing.Free || Luck.NextSingle() > .50f * _nerve) return false; _nerve *= .8f; _cover = 26 + Luck.Next(22); return true;
    }
    private Move? _judged; private float _judgedAt;
    private BehaviorStatus Hold() { bool back = Distance < 1.5f; Will = new(back ? new Vector2(-ToHero.X, -ToHero.Z) * .5f : default, Pace.Walk, Hero.Middle, Guard: true); if (_cover == 1) _patience = Math.Min(_patience, 8); return BehaviorStatus.Running; }

    private BehaviorStatus Close()
    {
        if (Pick(Distance) is { } plan && Vector3.Dot(ToHero, Self.Heading) > .82f) { Strike(plan); Follow(); return BehaviorStatus.Running; }
        if (Distance < 6 && Abs(Hero.Feet.Y - Self.Feet.Y) < .5f && Clear) Will = new(new Vector2(ToHero.X, ToHero.Z), Distance > 3.4f || Grim ? Pace.Run : Pace.Walk, Hero.Middle); else Go(Hero.Feet, Pace.Run, true); return BehaviorStatus.Running;
    }
    private BehaviorStatus Measures()
    {
        if (Luck.Next(220) == 0) Side = -Side; if (Distance < 1.15f && Luck.Next(40) == 0 && Self.Doing == MantisProject.Doing.Free) { Will = new(new(-ToHero.X, -ToHero.Z), Pace.Run, Hero.Middle, Act.Dodge); return BehaviorStatus.Running; }
        Circle(Measure, Measure + .8f, Distance > 5 ? Pace.Run : Pace.Walk, .8f); if (Self.Kind == Brothers.Office && Distance < 3.6f) Will = Will with { Guard = (World.Tick / 70) % 3 != 0 }; return BehaviorStatus.Running;
    }
}
