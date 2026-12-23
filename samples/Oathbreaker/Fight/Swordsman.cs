using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The moves of a knight with a sword and a shield, as they were taught. The fallen brothers learned them in the same hall, and
/// <see cref="Blows"/> has what he made of his own cuts.
/// Every blow is drawn as where the hand and the tip are at a few ticks. The rest of the body leads into it from the ground:
/// the foot lands, the hips turn, then the chest, then the hand.
/// </summary>
internal static class Swordsman
{
    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    /// <summary>From the right shoulder down across the body.</summary>
    public static readonly Move Cut1 = new("cut1", 36)
    {
        Cost = 13, Next = 17, Free = 23, Aim = 10, Turn = 14, Reach = 1.42f, Yield = 11, Then = [(Act.Light, "cut2"), (Act.Heavy, "heavy")],
        Cuts = [new(10, 14, 16, 12) { Stop = 4, Push = .5f }], Way = [new(3, .06f), new(12, .56f), new(20, .64f)],
        Steps = [new(Foot.Left, 1, 10, .12f, .32f, 4), new(Foot.Right, 15, 24, -.15f, -.22f, -40)],
        Keys =
        [
            new(6) { Hips = V(-.055f, .900f, -.05f), Pelvis = V(-40, 3, 0), Chest = V(-60, 3, 6), Grip = V(-.42f, 1.50f, -.12f), Tip = V(-.35f, .62f, -.70f), Fist = V(.12f, 1.24f, .42f), ElbowR = .35f },
            new(10) { Hips = V(-.01f, .880f, .05f), Pelvis = V(-14, 6, 0), Chest = V(-34, 8, 3), Grip = V(-.38f, 1.47f, .28f), Tip = V(-.74f, .48f, .46f), Fist = V(.17f, 1.17f, .34f), ElbowR = .25f },
            new(12) { Pelvis = V(2, 7, 0), Chest = V(-4, 14, 0), Grip = V(-.12f, 1.30f, .56f), Tip = V(-.06f, .06f, 1) },
            new(14) { Hips = V(.025f, .862f, .10f), Pelvis = V(10, 7, 0), Chest = V(20, 16, -3), Grip = V(.14f, 1.10f, .47f), Tip = V(.78f, -.30f, .55f), Fist = V(.24f, 1.10f, .16f) },
            new(18) { Pelvis = V(15, 6, 0), Chest = V(35, 14, -5), Grip = V(.23f, .99f, .27f), Tip = V(.82f, -.28f, -.46f), Board = V(.62f, .05f, .8f), ElbowR = 0 },
            new(23) { Hips = V(.03f, .870f, .08f), Chest = V(33, 13, -4), Grip = V(.22f, .98f, .25f), Tip = V(.80f, -.24f, -.54f), Fist = V(.25f, 1.10f, .18f) },
        ],
    };

    /// <summary>The backhand, level at the height of the ribs, with a passing step.</summary>
    public static readonly Move Cut2 = new("cut2", 38)
    {
        Cost = 13, Next = 18, Free = 24, Aim = 9, Turn = 12, Reach = 1.42f, Yield = 10, Then = [(Act.Light, "cut3"), (Act.Heavy, "heavy")],
        Cuts = [new(9, 13, 16, 12) { Stop = 4, Push = .5f }], Way = [new(2, .05f), new(11, .58f), new(19, .66f)],
        Steps = [new(Foot.Right, 0, 9, -.13f, .24f, -14), new(Foot.Left, 17, 27, .13f, .20f, 6)],
        Keys =
        [
            new(0) { Hips = V(.03f, .872f, .06f), Pelvis = V(15, 6, 0), Chest = V(34, 13, -4), Grip = V(.22f, 1.00f, .26f), Tip = V(.82f, -.22f, -.50f), Fist = V(.25f, 1.10f, .18f), Board = V(.62f, .05f, .8f) },
            new(5) { Hips = V(.04f, .890f, .02f), Pelvis = V(20, 4, 0), Chest = V(47, 7, -6), Grip = V(.25f, 1.24f, .20f), Tip = V(.62f, .28f, -.74f), Fist = V(.27f, 1.02f, .10f), ElbowR = .5f },
            new(9) { Hips = V(.01f, .872f, .08f), Pelvis = V(6, 6, 0), Chest = V(27, 10, -2), Grip = V(.19f, 1.27f, .42f), Tip = V(.89f, .10f, .44f), ElbowR = .5f },
            new(11) { Pelvis = V(-10, 6, 0), Chest = V(2, 12, 0), Grip = V(-.07f, 1.25f, .57f), Tip = V(.12f, .02f, 1), Fist = V(.30f, 1.06f, .06f) },
            new(13) { Hips = V(-.02f, .860f, .11f), Pelvis = V(-22, 6, 0), Chest = V(-24, 11, 3), Grip = V(-.34f, 1.22f, .43f), Tip = V(-.80f, .02f, .56f), Fist = V(.27f, 1.12f, .14f) },
            new(17) { Pelvis = V(-30, 5, 0), Chest = V(-46, 8, 5), Grip = V(-.50f, 1.21f, .15f), Tip = V(-.92f, .16f, -.38f), Fist = V(.18f, 1.18f, .34f), ElbowR = .2f },
            new(23) { Hips = V(-.03f, .872f, .07f), Chest = V(-46, 7, 5), Grip = V(-.49f, 1.19f, .12f), Tip = V(-.86f, .24f, -.46f) },
        ],
    };

    /// <summary>High over the head and straight down, with the weight of the whole body behind it.</summary>
    public static readonly Move Cut3 = new("cut3", 52)
    {
        Cost = 17, Next = 32, Free = 34, Aim = 13, Turn = 9, Reach = 1.45f, Then = [(Act.Light, "cut1"), (Act.Heavy, "heavy")], Yield = 13,
        Cuts = [new(14, 18, 24, 22) { Stop = 6, Push = .9f, Heft = Heft.Heavy }], Way = [new(4, .08f), new(16, .78f), new(24, .86f)],
        Steps = [new(Foot.Left, 4, 14, .14f, .34f, 4), new(Foot.Right, 20, 31, -.16f, -.22f, -40)],
        Keys =
        [
            new(0) { Hips = V(-.03f, .872f, .06f), Pelvis = V(-30, 5, 0), Chest = V(-46, 7, 5), Grip = V(-.48f, 1.20f, .13f), Tip = V(-.90f, .18f, -.40f) },
            new(7) { Hips = V(-.02f, .925f, -.03f), Pelvis = V(-22, 0, 0), Chest = V(-28, -8, 3), Grip = V(-.24f, 1.76f, .00f), Tip = V(-.18f, .50f, -.85f), Fist = V(.14f, 1.36f, .42f), ElbowR = .7f },
            new(11) { Hips = V(0, .930f, .00f), Pelvis = V(-16, 0, 0), Chest = V(-20, -10, 1), Grip = V(-.16f, 1.84f, .08f), Tip = V(.00f, .36f, -.93f), Fist = V(.16f, 1.30f, .44f), ElbowR = .8f },
            new(14) { Hips = V(.01f, .885f, .10f), Pelvis = V(-8, 8, 0), Chest = V(-10, 8, 0), Grip = V(-.11f, 1.72f, .40f), Tip = V(-.02f, .88f, .46f), ElbowR = .5f },
            new(16) { Pelvis = V(0, 12, 0), Chest = V(0, 25, 0), Grip = V(-.07f, 1.36f, .62f), Tip = V(.00f, .06f, 1), Fist = V(.24f, 1.12f, .26f) },
            new(18) { Hips = V(.01f, .800f, .15f), Pelvis = V(4, 15, 0), Chest = V(5, 37, 0), Grip = V(-.05f, .98f, .54f), Tip = V(.05f, -.64f, .76f), Fist = V(.28f, 1.00f, .14f), ElbowR = .1f },
            new(23) { Hips = V(.01f, .785f, .14f), Chest = V(6, 38, 0), Grip = V(-.03f, .87f, .46f), Tip = V(.10f, -.76f, .64f) },
            new(31) { Hips = V(.01f, .820f, .09f), Chest = V(2, 30, 0), Grip = V(-.06f, .88f, .42f), Tip = V(.10f, -.62f, .76f), Fist = V(.24f, 1.04f, .22f) },
        ],
    };

    /// <summary>Wound up from the back foot. Held, it gathers strength.</summary>
    public static readonly Move Heavy = new("heavy", 66)
    {
        Cost = 26, Next = 44, Free = 47, Aim = 21, Turn = 8, Reach = 1.45f, Charge = (15, 42), Steady = (13, 28), Then = [(Act.Light, "cut2"), (Act.Heavy, "heavy")],
        Cuts = [new(21, 26, 30, 36) { Stop = 8, Push = 1.4f, Heft = Heft.Heavy }], Way = [new(15, -.05f), new(24, .92f), new(32, 1.02f)],
        Steps = [new(Foot.Left, 15.5f, 22, .15f, .42f, 6), new(Foot.Right, 31, 43, -.16f, -.22f, -40)],
        Keys =
        [
            new(9) { Hips = V(-.09f, .865f, -.12f), Pelvis = V(-46, 2, 0), Chest = V(-66, -3, 8), Grip = V(-.42f, 1.58f, -.18f), Tip = V(-.32f, .52f, -.79f), Fist = V(.11f, 1.30f, .44f), ElbowR = .55f },
            new(15) { Hips = V(-.10f, .840f, -.15f), Pelvis = V(-50, 2, 0), Chest = V(-72, -5, 9), Grip = V(-.42f, 1.60f, -.24f), Tip = V(-.24f, .34f, -.91f), Fist = V(.10f, 1.30f, .46f), ElbowR = .6f, Still = true },
            new(20) { Hips = V(-.01f, .885f, .05f), Pelvis = V(-22, 6, 0), Chest = V(-44, 4, 4), Grip = V(-.40f, 1.70f, .16f), Tip = V(-.58f, .80f, .10f), Fist = V(.20f, 1.18f, .32f), ElbowR = .5f },
            new(22) { Pelvis = V(-4, 9, 0), Chest = V(-14, 18, 0), Grip = V(-.22f, 1.50f, .54f), Tip = V(-.36f, .34f, .87f) },
            new(24) { Hips = V(.03f, .800f, .17f), Pelvis = V(12, 13, 0), Chest = V(14, 32, -3), Grip = V(.02f, 1.08f, .58f), Tip = V(.22f, -.38f, .90f), Fist = V(.27f, 1.04f, .10f) },
            new(27) { Pelvis = V(20, 13, 0), Chest = V(34, 38, -6), Grip = V(.21f, .78f, .38f), Tip = V(.70f, -.66f, .27f), ElbowR = 0 },
            new(33) { Hips = V(.04f, .780f, .15f), Chest = V(38, 38, -6), Grip = V(.24f, .76f, .30f), Tip = V(.78f, -.62f, .04f), Fist = V(.28f, 1.00f, .08f) },
            new(43) { Hips = V(.03f, .815f, .10f), Chest = V(28, 32, -4), Grip = V(.20f, .80f, .32f), Tip = V(.72f, -.62f, .20f), Fist = V(.26f, 1.04f, .12f) },
        ],
    };

    /// <summary>Out of a sprint: the blade goes back on the way and rises through the foe.</summary>
    public static readonly Move Rush = new("rush", 50)
    {
        Cost = 18, Next = 30, Free = 33, Aim = 12, Turn = 8, Reach = 1.45f, Then = [(Act.Light, "cut2"), (Act.Heavy, "heavy")],
        Cuts = [new(12, 17, 24, 20) { Stop = 6, Push = 1.2f, Heft = Heft.Heavy }], Way = [new(6, .62f), new(15, 1.75f), new(26, 2.05f)],
        Steps = [new(Foot.Right, 0, 7, -.12f, .34f, -20), new(Foot.Left, 7, 15, .14f, .40f, 8), new(Foot.Right, 21, 32, -.15f, -.22f, -40)],
        Keys =
        [
            new(0) { Hips = V(-.02f, .895f, .03f), Pelvis = V(-9, 15, 0), Chest = V(-16, 28, 0), Grip = V(-.36f, 1.02f, .28f), Tip = V(-.02f, .30f, .95f), Fist = V(.15f, 1.17f, .45f) },
            new(3.5f) { Hips = V(-.04f, .870f, 0), Pelvis = V(-26, 11, 0), Chest = V(-42, 21, 3), Grip = V(-.47f, 1.06f, .12f), Tip = V(-.88f, .22f, .30f), Fist = V(.12f, 1.21f, .46f), ElbowR = .1f },
            new(7) { Hips = V(-.05f, .850f, -.02f), Pelvis = V(-40, 9, 0), Chest = V(-62, 17, 6), Grip = V(-.50f, 1.02f, -.10f), Tip = V(-.62f, -.14f, -.77f), Fist = V(.10f, 1.24f, .46f), ElbowR = .2f },
            new(12) { Hips = V(0, .845f, .08f), Pelvis = V(-10, 9, 0), Chest = V(-32, 13, 3), Grip = V(-.40f, 1.04f, .34f), Tip = V(-.90f, -.08f, .42f), Fist = V(.20f, 1.14f, .30f) },
            new(14) { Pelvis = V(8, 7, 0), Chest = V(2, 10, 0), Grip = V(-.08f, 1.17f, .60f), Tip = V(-.12f, .06f, 1) },
            new(17) { Hips = V(.03f, .880f, .13f), Pelvis = V(20, 4, 0), Chest = V(34, 4, -4), Grip = V(.26f, 1.38f, .42f), Tip = V(.84f, .26f, .46f), Fist = V(.28f, 1.02f, .06f), ElbowR = .4f },
            new(22) { Hips = V(.03f, .890f, .12f), Chest = V(48, 2, -5), Grip = V(.33f, 1.50f, .20f), Tip = V(.76f, .42f, -.50f), ElbowR = .5f },
            new(31) { Hips = V(.03f, .885f, .08f), Chest = V(40, 5, -4), Grip = V(.28f, 1.36f, .22f), Tip = V(.72f, .36f, -.60f), Fist = V(.27f, 1.04f, .12f) },
        ],
    };

    private static readonly Edge ShieldFace = new(Rig.Shield, new(0, -.20f, .09f), new(0, .26f, .09f), .19f);

    /// <summary>The shield itself, thrown forward out of a guard. It hurts little and takes the balance.</summary>
    public static readonly Move Bash = new("bash", 32)
    {
        Cost = 15, Next = 17, Free = 20, Aim = 8, Turn = 12, Reach = .95f, Then = [(Act.Light, "cut1"), (Act.Heavy, "heavy")],
        Cuts = [new(8, 12, 6, 30) { With = ShieldFace, Stop = 5, Push = 1.1f, Traits = Traits.NoParry }], Way = [new(2, .05f), new(9, .60f), new(16, .74f)],
        Steps = [new(Foot.Left, 0, 8, .11f, .34f, 4), new(Foot.Right, 6, 17, -.15f, -.22f, -40)],
        Keys =
        [
            new(4) { Hips = V(-.03f, .850f, -.07f), Pelvis = V(-38, 6, 0), Chest = V(-52, 10, 3), Grip = V(-.42f, 1.02f, .02f), Tip = V(-.05f, .66f, .75f), Fist = V(.12f, 1.26f, .28f), Board = V(.12f, .10f, 1) },
            new(9) { Hips = V(.01f, .840f, .11f), Pelvis = V(-2, 10, 0), Chest = V(10, 19, -2), Grip = V(-.46f, 1.00f, -.10f), Tip = V(-.22f, .60f, .77f), Fist = V(.00f, 1.35f, .74f), Board = V(-.05f, .06f, 1), ElbowL = .3f },
            new(13) { Hips = V(.01f, .850f, .13f), Chest = V(12, 17, -2), Fist = V(.00f, 1.34f, .70f), Board = V(-.05f, .06f, 1) },
            new(20) { Hips = V(0, .870f, .05f), Chest = V(-18, 12, 0), Fist = V(.08f, 1.26f, .50f), Grip = V(-.40f, 1.04f, .08f), Tip = V(.05f, .62f, .78f) },
        ],
    };

    /// <summary>The point past the edge of the shield.</summary>
    public static readonly Move Thrust = new("thrust", 44)
    {
        Cost = 18, Next = 26, Free = 28, Aim = 12, Turn = 10, Reach = 1.75f, Then = [(Act.Light, "cut2"), (Act.Heavy, "heavy")],
        Cuts = [new(13, 17, 22, 16) { Stop = 5, Push = .6f }], Way = [new(4, .02f), new(15, .72f), new(22, .78f)],
        Steps = [new(Foot.Left, 4, 13, .12f, .44f, 4), new(Foot.Right, 20, 30, -.15f, -.22f, -40)],
        Keys =
        [
            new(8) { Hips = V(-.05f, .860f, -.10f), Pelvis = V(-44, 4, 0), Chest = V(-60, 5, 4), Grip = V(-.42f, 1.24f, -.20f), Tip = V(.10f, .02f, 1), Edge = V(.80f, -.6f, 0), Fist = V(.08f, 1.32f, .46f), Board = V(.10f, .08f, 1), ElbowR = .5f },
            new(12) { Hips = V(-.01f, .850f, .08f), Pelvis = V(-22, 7, 0), Chest = V(-26, 10, 2), Grip = V(-.30f, 1.29f, .30f), Tip = V(.06f, .00f, 1), Edge = V(.80f, -.6f, 0), Fist = V(.16f, 1.24f, .36f) },
            new(15) { Hips = V(.02f, .825f, .20f), Pelvis = V(4, 11, 0), Chest = V(22, 20, -2), Grip = V(-.06f, 1.35f, .90f), Tip = V(.02f, -.03f, 1), Edge = V(.80f, -.6f, 0), Fist = V(.27f, 1.08f, .08f), Board = V(.7f, .1f, .7f), ElbowR = .1f },
            new(19) { Hips = V(.02f, .825f, .19f), Chest = V(22, 20, -2), Grip = V(-.07f, 1.33f, .84f), Tip = V(.02f, -.04f, 1), Edge = V(.80f, -.6f, 0) },
            new(27) { Hips = V(0, .860f, .08f), Chest = V(-10, 12, 0), Grip = V(-.30f, 1.14f, .32f), Tip = V(.10f, .22f, .97f), Edge = V(.2f, -.95f, .1f), Fist = V(.18f, 1.18f, .30f) },
        ],
    };

    /// <summary>Right out of a caught blow: the shield throws the foe's blade up and the point goes in below it.</summary>
    public static readonly Move Answer = new("answer", 42)
    {
        Cost = 16, Next = 26, Free = 28, Aim = 9, Turn = 12, Reach = 1.62f, Steady = (0, 14), Then = [(Act.Light, "cut2"), (Act.Heavy, "heavy")],
        Cuts = [new(9, 13, 28, 40) { Stop = 8, Push = 1, Heft = Heft.Heavy }], Way = [new(2, .04f), new(11, .66f), new(18, .74f)],
        Steps = [new(Foot.Left, 1, 9, .13f, .42f, 4), new(Foot.Right, 16, 27, -.15f, -.22f, -40)],
        Keys =
        [
            new(4) { Hips = V(-.04f, .800f, -.04f), Pelvis = V(-38, 6, 0), Chest = V(-54, 10, 5), Grip = V(-.44f, 1.02f, -.14f), Tip = V(.16f, .16f, .97f), Edge = V(.80f, -.6f, 0), Fist = V(.06f, 1.46f, .50f), Board = V(.05f, .45f, .9f), ElbowR = .25f, ElbowL = .4f },
            new(8) { Hips = V(-.01f, .800f, .06f), Pelvis = V(-18, 9, 0), Chest = V(-22, 14, 2), Grip = V(-.30f, 1.08f, .30f), Tip = V(.10f, .20f, .97f), Edge = V(.80f, -.6f, 0), Fist = V(.18f, 1.52f, .42f), Board = V(.35f, .55f, .75f), ElbowL = .5f },
            new(11) { Hips = V(.02f, .800f, .18f), Pelvis = V(6, 11, 0), Chest = V(24, 18, -3), Grip = V(-.05f, 1.26f, .88f), Tip = V(.02f, .16f, .98f), Edge = V(.80f, -.6f, 0), Fist = V(.33f, 1.36f, .14f), Board = V(.8f, .35f, .5f), ElbowR = .1f },
            new(16) { Hips = V(.02f, .805f, .17f), Chest = V(25, 18, -3), Grip = V(-.05f, 1.27f, .84f), Tip = V(.02f, .14f, .98f), Edge = V(.80f, -.6f, 0), Fist = V(.33f, 1.30f, .10f) },
            new(27) { Hips = V(0, .860f, .06f), Chest = V(-12, 12, 0), Grip = V(-.32f, 1.12f, .30f), Tip = V(.08f, .26f, .96f), Edge = V(.2f, -.95f, .1f), Fist = V(.17f, 1.18f, .32f), Board = V(.3f, .1f, .95f) },
        ],
    };

    /// <summary>Down from above with the whole weight behind the blade, and onto one knee.</summary>
    public static readonly Move Plunge = new("plunge", 58)
    {
        Cost = 18, Falls = 10, Steady = (0, 24), Next = 42, Free = 44, Aim = 10, Turn = 9, Then = [(Act.Light, "cut2"), (Act.Heavy, "heavy")],
        Cuts = [new(13, 19, 46, 52) { Stop = 11, Push = .9f, Heft = Heft.Fell, Traits = Traits.NoBlock | Traits.NoParry }],
        Steps = [new(Foot.Right, 34, 45, -.15f, -.06f, -40)],
        Keys =
        [
            new(5) { Hips = V(-.02f, .860f, -.02f), Pelvis = V(-20, -4, 0), Chest = V(-30, -10, 3), Head = V(0, 26, 0), Fist = V(.26f, 1.36f, .42f), Board = V(.5f, -.3f, .8f), ElbowR = .7f, Hand = V(-.18f, .40f, .06f), Point = V(-.12f, .50f, -.86f) },
            new(10) { Hips = V(0, .800f, -.03f), Pelvis = V(-16, -4, 0), Chest = V(-20, -16, 1), Head = V(0, 34, 0), Fist = V(.34f, 1.30f, .36f), Board = V(.7f, -.3f, .6f), ElbowR = .85f, Still = true, Hand = V(-.05f, .52f, .04f), Point = V(.02f, .10f, -1) },
            new(13) { Hips = V(.01f, .800f, .06f), Pelvis = V(-8, 8, 0), Chest = V(-8, 12, 0), Head = V(0, 22, 0), Fist = V(.36f, 1.16f, .22f), ElbowR = .5f, Hand = V(.02f, .44f, .44f), Point = V(.00f, .98f, .20f) },
            new(15) { Hips = V(.01f, .700f, .10f), Pelvis = V(2, 18, 0), Chest = V(2, 34, 0), Head = V(0, 8, 0), Fist = V(.40f, .98f, .04f), Board = V(.9f, 0, .1f), Hand = V(.08f, .10f, .64f), Point = V(.02f, .50f, .86f) },
            new(18) { Hips = V(.01f, .560f, .06f), Pelvis = V(4, 26, 0), Chest = V(6, 50, 0), Head = V(0, 6, 0), Grip = V(-.04f, .54f, .62f), Tip = V(.05f, -.52f, .85f), Fist = V(.44f, .90f, -.14f), Board = V(1, .1f, -.2f), ElbowR = .1f },
            new(24) { Hips = V(.01f, .545f, .05f), Chest = V(8, 52, 0), Head = V(0, 0, 0), Grip = V(-.03f, .50f, .58f), Tip = V(.08f, -.47f, .88f), Fist = V(.44f, .88f, -.14f), Still = true },
            new(33) { Hips = V(.01f, .600f, .04f), Pelvis = V(0, 22, 0), Chest = V(0, 44, 0), Head = V(0, 14, 0), Grip = V(-.08f, .62f, .54f), Tip = V(.10f, -.30f, .95f), Fist = V(.36f, .92f, .06f), Board = V(.9f, .1f, .3f) },
            new(43) { Hips = V(0, .840f, .02f), Pelvis = V(-16, 9, 0), Chest = V(-22, 18, 0), Head = V(0, 6, 0), Grip = V(-.32f, .94f, .34f), Tip = V(-.05f, .28f, .95f), Fist = V(.22f, 1.10f, .30f) },
        ],
    };

    /// <summary>A low, quick step any way. For most of it no blade finds the body.</summary>
    public static readonly Move Dodge = new("dodge", 28)
    {
        Cost = 17, Next = 15, Free = 18, Aim = 28, Turn = 8, Safe = (1, 16), Steered = true,
        Way = [new(4, .30f), new(9, 1.04f), new(15, 1.84f), new(23, 2.35f)], Steps = [new(Foot.Left, 0, 8, .15f, .22f, 6, .05f), new(Foot.Right, 3, 13, -.17f, -.24f, -40, .06f), new(Foot.Left, 11, 21, .15f, .20f, 6, .05f), new(Foot.Right, 17, 27, -.17f, -.24f, -40, .04f)], Notes = [new(1, "dodge")],
        Keys =
        [
            new(5) { Hips = V(-.01f, .790f, -.02f), Pelvis = V(-24, 10, 0), Chest = V(-30, 22, 0), Grip = V(-.42f, .98f, .10f), Tip = V(-.10f, .46f, .88f), Fist = V(.12f, 1.14f, .38f) },
            new(13) { Hips = V(-.01f, .800f, -.02f), Pelvis = V(-24, 9, 0), Chest = V(-30, 18, 0), Grip = V(-.40f, 1.00f, .12f), Tip = V(-.05f, .50f, .86f), Fist = V(.12f, 1.16f, .38f) },
            new(19) { Hips = V(-.015f, .870f, -.02f), Chest = V(-30, 12, 0) },
        ],
    };

    /// <summary>A flask from the belt, under the visor. He may walk on slowly.</summary>
    public static readonly Move Drink = new("drink", 74)
    {
        Next = 60, Free = 60, Aim = 74, Turn = 3, Walks = 1.25f, Sip = (40, .45f), Notes = [new(34, "drink", 1, Rig.Head)],
        Keys =
        [
            new(11) { Hips = V(0, .930f, -.03f), Pelvis = V(-12, 2, 0), Chest = V(-14, 10, 0), Head = V(6, 16, 0), Grip = V(-.38f, .84f, .10f), Tip = V(-.20f, -.55f, .80f), Fist = V(.24f, .93f, .10f), Board = V(1, -.1f, .15f) },
            new(26) { Chest = V(2, 2, 0), Head = V(2, -4, 0), Fist = V(.075f, 1.585f, .220f), Board = V(.62f, .22f, .75f), BoardUp = V(.55f, .72f, -.42f), ElbowL = .25f },
            new(36) { Hips = V(0, .935f, -.045f), Chest = V(4, -7, 0), Head = V(2, -25, 0), Fist = V(.046f, 1.680f, .180f), Board = V(.62f, .34f, .70f), BoardUp = V(.50f, .72f, -.48f), ElbowL = .4f },
            new(47) { Chest = V(4, -6, 0), Head = V(2, -23, 0), Fist = V(.046f, 1.680f, .180f), Board = V(.62f, .34f, .70f), BoardUp = V(.50f, .72f, -.48f), ElbowL = .4f },
            new(59) { Hips = V(0, .930f, -.03f), Chest = V(-12, 8, 0), Head = V(0, 8, 0), Fist = V(.22f, 1.00f, .18f), Board = V(.9f, 0, .4f), Grip = V(-.38f, .90f, .12f), Tip = V(-.10f, -.10f, 1) },
        ],
    };

    /// <summary>For a foe whose balance is gone: the shield lifts the chin, the point goes in under the arm.</summary>
    public static readonly Move Riposte = new("riposte", 100)
    {
        Aim = 0, Safe = (0, 92), Next = 92, Free = 92, Steps = [new(Foot.Left, 2, 14, .13f, .26f, 4), new(Foot.Right, 78, 90, -.15f, -.22f, -40)], Notes = [new(26, "swing", 1.2f, Rig.Sword), new(66, "draw", 1, Rig.Sword)],
        Keys =
        [
            new(14) { Hips = V(-.05f, .870f, -.06f), Pelvis = V(-44, 4, 0), Chest = V(-58, 6, 4), Fist = V(-.03f, 1.37f, .60f), Board = V(-.05f, .10f, 1), ElbowR = .4f, Hand = V(-.24f, -.22f, .00f), Point = V(.78f, .08f, .62f) },
            new(26) { Hips = V(-.06f, .860f, -.08f), Pelvis = V(-46, 4, 0), Chest = V(-62, 5, 4), Fist = V(-.03f, 1.43f, .60f), ElbowR = .4f, Still = true, Hand = V(-.25f, -.21f, -.05f), Point = V(.82f, .08f, .57f) },
            new(32) { Hips = V(.01f, .860f, .10f), Pelvis = V(-6, 8, 0), Chest = V(6, 12, 0), Grip = V(-.14f, 1.18f, .42f), Tip = V(.08f, .10f, 1), Edge = V(.75f, -.65f, 0), Fist = V(.20f, 1.36f, .52f), Board = V(.3f, .2f, 1) },
            new(48) { Hips = V(.01f, .870f, .13f), Pelvis = V(-2, 8, 0), Chest = V(12, 12, 0), Grip = V(-.12f, 1.22f, .46f), Tip = V(.08f, .16f, 1), Edge = V(.75f, -.65f, 0), Fist = V(.20f, 1.38f, .50f) },
            new(62) { Hips = V(0, .870f, .10f), Pelvis = V(-6, 8, 0), Chest = V(4, 14, 0), Grip = V(-.14f, 1.17f, .44f), Tip = V(.08f, .08f, 1), Edge = V(.75f, -.65f, 0), Fist = V(.00f, 1.32f, .50f), Board = V(.0f, .05f, 1), Still = true },
            new(72) { Hips = V(-.04f, .880f, -.06f), Pelvis = V(-36, 4, 0), Chest = V(-50, 4, 4), Fist = V(-.04f, 1.35f, .66f), Board = V(-.05f, .05f, 1), ElbowL = .3f, Hand = V(-.24f, -.30f, .00f), Point = V(.74f, .02f, .67f) },
            new(84) { Chest = V(-40, 8, 2), Fist = V(.12f, 1.24f, .46f), Hand = V(-.24f, -.40f, .20f), Point = V(.05f, -.30f, .95f) },
        ],
        Pair = null,
    };

    /// <summary>What the riposte does to the other body.</summary>
    public static readonly Move Run_Through = new("run_through", 100)
    {
        Steps = [new(Foot.Right, 26, 33, -.17f, -.30f, -30), new(Foot.Right, 70, 79, -.18f, -.55f, -30), new(Foot.Left, 76, 86, .15f, -.10f, 8)],
        Keys =
        [
            new(0) { Hips = V(-.03f, .735f, -.06f), Pelvis = V(-17, 17, 0), Chest = V(-12, 49, 8), Head = V(-6, 57, 4), Grip = V(-.27f, .74f, .44f), Tip = V(-.16f, -.80f, .58f), Edge = V(0, -.5f, -.8f), Fist = V(.20f, .66f, .36f), Board = V(.75f, -.35f, .55f) },
            new(16) { Hips = V(0, .860f, -.05f), Pelvis = V(-6, 0, 0), Chest = V(-4, -4, 0), Head = V(0, -28, 0), Grip = V(-.44f, .80f, .10f), Tip = V(-.30f, -.80f, .40f), Fist = V(.36f, .86f, .14f), Board = V(.9f, 0, .3f) },
            new(29) { Hips = V(0, .865f, -.04f), Chest = V(-4, -6, 0), Head = V(0, -32, 0), Grip = V(-.46f, .82f, .06f), Tip = V(-.32f, -.78f, .40f) },
            new(34) { Hips = V(.02f, .850f, -.14f), Pelvis = V(4, 14, 0), Chest = V(8, 34, -4), Head = V(4, 44, -4), Grip = V(-.46f, 1.00f, .32f), Tip = V(-.60f, -.40f, .70f), Fist = V(.24f, 1.10f, .38f), Board = V(.7f, .1f, .7f) },
            new(48) { Hips = V(.02f, .815f, -.12f), Chest = V(6, 26, -4), Head = V(6, 6, -4), Grip = V(-.50f, .82f, .20f), Tip = V(-.44f, -.82f, .30f), Fist = V(.20f, 1.12f, .42f) },
            new(63) { Hips = V(.01f, .790f, -.10f), Chest = V(4, 32, -3), Head = V(4, 34, -4), Grip = V(-.48f, .74f, .16f), Tip = V(-.36f, -.88f, .26f), Fist = V(.24f, 1.00f, .36f) },
            new(74) { Hips = V(-.02f, .840f, -.30f), Pelvis = V(-10, -6, 0), Chest = V(-14, -16, 3), Head = V(-10, 2, 4), Grip = V(-.56f, .96f, .10f), Tip = V(-.66f, -.52f, .46f), Fist = V(.44f, 1.08f, .16f), Board = V(.9f, 0, .3f) },
            new(86) { Hips = V(-.02f, .800f, -.22f), Chest = V(-16, 26, 3), Head = V(-8, 30, 3), Grip = V(-.42f, .84f, .22f), Tip = V(-.30f, -.50f, .80f), Fist = V(.26f, 1.00f, .32f) },
        ],
    };
    /// <summary>The end of a foe who has no strength left: the rim of the shield under the chin, and then the sword down through the shoulder.</summary>
    public static readonly Move Finish = new("finish", 108)
    {
        Aim = 0, Safe = (0, 98), Next = 96, Free = 96, Trail = (35, 50), Steps = [new(Foot.Left, 2, 11, .14f, .36f, 8), new(Foot.Right, 17, 27, -.20f, -.32f, -58), new(Foot.Left, 31, 41, .17f, .42f, 8), new(Foot.Right, 80, 92, -.15f, -.22f, -40), new(Foot.Left, 93, 105, .15f, .17f, 8, .05f)],
        Notes = [new(8, "swing", .7f, Rig.Shield), new(12, "bash", 1.2f, Rig.Shield), new(37, "swing", 1.6f, Rig.Sword)],
        Keys =
        [
            new(7) { Hips = V(-.04f, .800f, -.05f), Pelvis = V(-34, 8, 0), Chest = V(-50, 16, 4), Head = V(0, 4, 0), Fist = V(.08f, 1.02f, .30f), Board = V(.05f, .55f, .85f), Hand = V(-.24f, -.36f, .04f), Point = V(.40f, .46f, .79f) },
            new(12) { Hips = V(.01f, .900f, .10f), Pelvis = V(-2, 2, 0), Chest = V(14, -4, -2), Head = V(0, -6, 0), Fist = V(.00f, 1.56f, .60f), Board = V(0, .30f, .95f), ElbowL = .4f, Hand = V(-.26f, -.28f, .12f), Point = V(-.24f, .72f, .65f) },
            new(17) { Hips = V(.01f, .895f, .09f), Chest = V(12, -3, -2), Fist = V(.02f, 1.55f, .56f), Board = V(.05f, .28f, .95f), Still = true, Hand = V(-.27f, -.16f, .18f), Point = V(-.28f, .84f, .46f) },
            new(21.5f) { Hand = V(-.28f, .08f, .07f), Point = V(-.32f, .84f, -.44f) },
            new(26) { Hips = V(-.09f, .860f, -.12f), Pelvis = V(-50, 2, 0), Chest = V(-74, -4, 9), Head = V(0, 4, 0), Fist = V(.12f, 1.32f, .46f), Board = V(.20f, .10f, 1), ElbowR = .6f, Hand = V(-.28f, .20f, -.06f), Point = V(-.26f, .48f, -.84f) },
            new(30.5f) { Hips = V(-.09f, .850f, -.13f), Chest = V(-77, -5, 9), Still = true, Hand = V(-.29f, .22f, -.10f), Point = V(-.20f, .34f, -.92f) },
            new(34.5f) { Hips = V(-.06f, .860f, -.05f), Pelvis = V(-36, 4, 0), Chest = V(-62, 0, 7), Hand = V(-.27f, .27f, .14f), Point = V(-.34f, .60f, -.70f) },
            new(38.5f) { Hips = V(-.02f, .870f, .04f), Pelvis = V(-24, 6, 0), Chest = V(-42, 6, 4), ElbowR = .4f, Hand = V(-.15f, .25f, .40f), Point = V(-.42f, .86f, .20f) },
            new(41.5f) { Hips = V(.01f, .850f, .12f), Pelvis = V(-4, 9, 0), Chest = V(-6, 16, 0), Fist = V(.24f, 1.12f, .20f), Hand = V(.05f, .06f, .65f), Point = V(-.08f, .28f, .96f) },
            new(45.5f) { Hips = V(.03f, .780f, .16f), Pelvis = V(14, 13, 0), Chest = V(26, 32, -4), Head = V(0, 10, 0), Fist = V(.30f, 1.02f, -.02f), Board = V(.9f, .1f, .2f), ElbowR = .1f, Hand = V(.28f, -.22f, .56f), Point = V(.58f, -.26f, .77f) },
            new(51) { Hips = V(.04f, .740f, .15f), Pelvis = V(22, 14, 0), Chest = V(50, 40, -7), Head = V(6, 22, 0), Fist = V(.30f, .98f, -.10f), Board = V(1, .1f, 0), Hand = V(.35f, -.41f, .28f), Point = V(.88f, -.46f, .10f) },
            new(72) { Hips = V(.04f, .750f, .14f), Chest = V(49, 38, -7), Head = V(6, 26, 0), Fist = V(.30f, .98f, -.08f), Still = true, Hand = V(.36f, -.44f, .22f), Point = V(.86f, -.44f, -.20f) },
            new(88) { Hips = V(.02f, .850f, .05f), Pelvis = V(0, 8, 0), Chest = V(12, 16, -2), Head = V(0, 10, 0), Grip = V(-.02f, .92f, .40f), Tip = V(.50f, -.30f, .81f), Fist = V(.24f, 1.08f, .16f), Board = V(.6f, 0, .8f) },
        ],
        Pair = null,
    };

    /// <summary>What it does to the other body.</summary>
    public static readonly Move Cut_Down = new("cut_down", 108)
    {
        Steps = [new(Foot.Right, 12, 20, -.18f, -.42f, -34), new(Foot.Left, 21, 30, .20f, -.02f, 14)],
        Keys =
        [
            new(0) { Hips = V(-.03f, .735f, -.06f), Pelvis = V(-17, 17, 0), Chest = V(-12, 49, 8), Head = V(-6, 57, 4), Grip = V(-.27f, .74f, .44f), Tip = V(-.16f, -.80f, .58f), Edge = V(0, -.5f, -.8f), Fist = V(.20f, .66f, .36f), Board = V(.75f, -.35f, .55f) },
            new(11) { Hips = V(-.03f, .745f, -.05f), Chest = V(-10, 44, 6), Head = V(-4, 48, 4) },
            new(15) { Hips = V(0, .890f, -.12f), Pelvis = V(-6, -6, 0), Chest = V(-4, -22, 0), Head = V(4, -46, 0), Grip = V(-.52f, .94f, .16f), Tip = V(-.50f, -.40f, .76f), Edge = V(.3f, -.9f, 0), Fist = V(.46f, 1.02f, .18f), Board = V(.9f, -.1f, .4f) },
            new(24) { Hips = V(.02f, .830f, -.16f), Pelvis = V(-4, 4, 0), Chest = V(4, 2, -4), Head = V(6, -18, -4), Grip = V(-.50f, .78f, .14f), Tip = V(-.44f, -.80f, .40f), Fist = V(.40f, .84f, .20f), Board = V(.9f, -.2f, .3f) },
            new(38) { Hips = V(.01f, .760f, -.14f), Pelvis = V(-6, 8, 0), Chest = V(-6, 14, 2), Head = V(-2, 2, 4), Grip = V(-.46f, .72f, .16f), Tip = V(-.36f, -.86f, .34f), Fist = V(.36f, .76f, .22f) },
            new(42) { Hips = V(-.04f, .700f, -.16f), Pelvis = V(-14, 14, 6), Chest = V(-34, 26, 16), Head = V(-26, 24, 16), Grip = V(-.50f, .74f, .04f), Tip = V(-.50f, -.80f, .20f), Fist = V(.36f, .90f, .26f) },
            new(50) { Hips = V(-.06f, .560f, -.16f), Pelvis = V(-20, 18, 8), Chest = V(-44, 40, 20), Head = V(-30, 40, 18), Grip = V(-.50f, .60f, .02f), Fist = V(.34f, .74f, .26f) },
        ],
    };

    /// <summary>For one who sleeps on the ground: a step up to it, the point over its back, both hands on the hilt, and down.</summary>
    public static readonly Move Stake = new("stake", 92)
    {
        Aim = 0, Safe = (0, 80), Next = 78, Free = 78, Trail = (24, 28), Steps = [new(Foot.Left, 1, 10, .17f, .16f, 14), new(Foot.Right, 8, 17, -.17f, -.20f, -32), new(Foot.Right, 70, 82, -.15f, -.24f, -40)],
        Notes = [new(8, "draw", .6f, Rig.Sword), new(25, "swing", 1.3f, Rig.Sword), new(57, "draw", 1, Rig.Sword)],
        Keys =
        [
            new(9) { Hips = V(-.02f, .905f, -.03f), Pelvis = V(-12, 4, 0), Chest = V(-14, 4, 0), Head = V(0, 22, 0), Grip = V(-.16f, 1.34f, .34f), Tip = V(-.10f, -.62f, .78f), Edge = V(1, 0, 0), Fist = V(.20f, 1.24f, .34f), Board = V(.7f, .1f, .7f), ElbowR = .5f },
            new(19) { Hips = V(0, .930f, -.02f), Pelvis = V(-4, 0, 0), Chest = V(-4, -10, 0), Head = V(0, 34, 0), Grip = V(-.03f, 1.62f, .40f), Tip = V(-.01f, -1, .10f), Edge = V(1, 0, 0), Fist = V(.03f, 1.72f, .40f), Board = V(.75f, .35f, .55f), ElbowR = .9f, ElbowL = .8f },
            new(23) { Hips = V(0, .935f, -.02f), Chest = V(-4, -13, 0), Head = V(0, 36, 0), Grip = V(-.03f, 1.66f, .39f), Tip = V(-.01f, -1, .12f), Edge = V(1, 0, 0), Fist = V(.03f, 1.76f, .38f), ElbowR = .9f, ElbowL = .8f, Still = true },
            new(27) { Hips = V(0, .720f, .10f), Pelvis = V(-2, 22, 0), Chest = V(-2, 48, 0), Head = V(0, 26, 0), Grip = V(-.02f, .95f, .62f), Tip = V(0, -1, .04f), Edge = V(1, 0, 0), Fist = V(.03f, 1.06f, .60f), Board = V(.8f, .3f, .5f), ElbowR = .6f, ElbowL = .6f },
            new(31) { Hips = V(0, .690f, .11f), Pelvis = V(-2, 24, 0), Chest = V(-2, 54, 0), Head = V(0, 24, 0), Grip = V(-.02f, .88f, .64f), Tip = V(.02f, -1, .02f), Edge = V(1, 0, .1f), Fist = V(.03f, .99f, .62f) },
            new(44) { Hips = V(0, .695f, .11f), Chest = V(4, 52, 2), Head = V(0, 26, 0), Grip = V(-.02f, .89f, .64f), Tip = V(.05f, -1, .00f), Edge = V(.8f, 0, .5f), Fist = V(.04f, 1.00f, .62f) },
            new(54) { Hips = V(0, .720f, .08f), Pelvis = V(-4, 20, 0), Chest = V(0, 46, 0), Head = V(0, 26, 0), Grip = V(-.02f, .92f, .62f), Tip = V(.02f, -1, .02f), Edge = V(1, 0, .2f), Fist = V(.12f, .92f, .56f), Board = V(.8f, .1f, .6f), Still = true },
            new(64) { Hips = V(-.01f, .860f, .00f), Pelvis = V(-14, 8, 0), Chest = V(-22, 10, 2), Head = V(0, 24, 0), Grip = V(-.20f, 1.44f, .40f), Tip = V(-.06f, -.96f, .28f), Fist = V(.24f, 1.10f, .36f), ElbowR = .8f, ElbowL = .1f },
            new(76) { Hips = V(0, .900f, -.03f), Pelvis = V(-16, 5, 0), Chest = V(-24, 6, 0), Head = V(0, 10, 0), Grip = V(-.52f, 1.02f, .16f), Tip = V(-.62f, -.46f, .60f), Fist = V(.22f, 1.18f, .36f), ElbowR = .2f },
        ],
        Pair = null,
    };

    /// <summary>From behind: the shield arm goes round the neck, and the point comes in below the ribs.</summary>
    public static readonly Move Ambush = new("ambush", 84)
    {
        Aim = 0, Safe = (0, 74), Next = 70, Free = 70, Steps = [new(Foot.Left, 1, 11, .15f, .24f, 6), new(Foot.Right, 56, 68, -.15f, -.22f, -40)],
        Notes = [new(5, "grab", .8f, Rig.Shield), new(18, "swing", .9f, Rig.Sword), new(46, "draw", 1, Rig.Sword)],
        Keys =
        [
            new(11) { Hips = V(-.03f, .885f, -.02f), Pelvis = V(-30, 4, 0), Chest = V(-40, 4, 3), Head = V(0, 4, 0), Fist = V(-.10f, 1.43f, .62f), Board = V(.35f, .10f, .93f), ElbowR = .35f, ElbowL = .7f, Hand = V(-.24f, -.36f, .02f), Point = V(.58f, .14f, .80f) },
            new(17) { Hips = V(-.03f, .875f, -.04f), Pelvis = V(-33, 4, 0), Chest = V(-44, 2, 3), Fist = V(-.13f, 1.42f, .52f), Board = V(.35f, .10f, .93f), ElbowR = .35f, ElbowL = .7f, Still = true, Hand = V(-.24f, -.36f, .00f), Point = V(.60f, .16f, .78f) },
            new(22) { Hips = V(.01f, .880f, .10f), Pelvis = V(-6, 6, 0), Chest = V(4, 8, 0), Head = V(0, 6, 0), Grip = V(-.14f, 1.10f, .26f), Tip = V(.05f, .16f, 1), Edge = V(.75f, -.65f, 0), Fist = V(-.10f, 1.40f, .44f), Board = V(.45f, .10f, .88f), ElbowL = .7f },
            new(34) { Hips = V(.01f, .895f, .10f), Pelvis = V(-4, 4, 0), Chest = V(8, 2, 0), Head = V(0, 6, 0), Grip = V(-.13f, 1.14f, .28f), Tip = V(.05f, .22f, 1), Edge = V(.75f, -.65f, 0), Fist = V(-.10f, 1.41f, .42f), ElbowL = .7f },
            new(43) { Hips = V(.01f, .880f, .06f), Chest = V(0, 6, 0), Grip = V(-.16f, 1.10f, .24f), Tip = V(.05f, .12f, 1), Edge = V(.75f, -.65f, 0), Fist = V(.08f, 1.30f, .40f), Board = V(.1f, .05f, 1), ElbowL = .4f, Still = true },
            new(51) { Hips = V(-.03f, .890f, -.02f), Pelvis = V(-30, 4, 0), Chest = V(-42, 4, 3), Grip = V(-.48f, 1.06f, -.16f), Tip = V(.05f, .02f, 1), Edge = V(.6f, -.8f, 0), Fist = V(.02f, 1.30f, .66f), Board = V(0, .05f, 1), ElbowL = .3f, ElbowR = .3f },
            new(66) { Hips = V(0, .905f, -.03f), Pelvis = V(-18, 4, 0), Chest = V(-28, 6, 2), Head = V(0, 8, 0), Grip = V(-.52f, 1.00f, .14f), Tip = V(-.56f, -.50f, .66f), Fist = V(.16f, 1.22f, .44f), Board = V(.4f, 0, .9f) },
        ],
        Pair = null,
    };

    /// <summary>What it does to the one who is taken.</summary>
    public static readonly Move Taken = new("taken", 84)
    {
        Steps = [new(Foot.Left, 9, 17, .16f, .12f, 16), new(Foot.Right, 50, 60, -.17f, .34f, -20), new(Foot.Left, 60, 70, .16f, .10f, 14)],
        Keys =
        [
            new(11) { Hips = V(.01f, .880f, .03f), Pelvis = V(2, -4, 0), Chest = V(4, -14, -4), Head = V(8, -26, -6), Grip = V(-.34f, 1.04f, .30f), Tip = V(-.50f, .20f, .80f), Fist = V(.20f, 1.18f, .30f), Board = V(.8f, 0, .6f) },
            new(17) { Hips = V(.01f, .870f, .02f), Chest = V(8, -17, -6), Head = V(14, -30, -8), Grip = V(-.38f, 1.12f, .28f), Tip = V(-.60f, .30f, .70f), Fist = V(.10f, 1.36f, .24f) },
            new(23) { Hips = V(.02f, .865f, .14f), Pelvis = V(0, -16, 0), Chest = V(-6, -26, 4), Head = V(-10, -40, 6), Grip = V(-.56f, 1.02f, .20f), Tip = V(-.80f, -.10f, .55f), Fist = V(.50f, 1.12f, .22f), Board = V(.9f, 0, .4f) },
            new(35) { Hips = V(.02f, .845f, .13f), Pelvis = V(0, -12, 0), Chest = V(4, -18, -4), Head = V(4, -20, -8), Grip = V(-.52f, .86f, .22f), Tip = V(-.60f, -.60f, .50f), Fist = V(.36f, .96f, .30f) },
            new(45) { Hips = V(.02f, .800f, .12f), Pelvis = V(0, 0, 0), Chest = V(2, 8, -4), Head = V(2, 26, -6), Grip = V(-.48f, .76f, .22f), Tip = V(-.44f, -.80f, .36f), Fist = V(.34f, .82f, .26f) },
            new(56) { Hips = V(0, .800f, .16f), Chest = V(8, 28, 0), Head = V(0, 20, 0), Grip = V(-.44f, .78f, .34f), Fist = V(.36f, .86f, .36f) },
        ],
    };

    public static readonly Kind Kind = new("knight")
    {
        Scale = 1.05f, Broad = .055f, Bulk = new(.30f, .92f, .30f), Heavy = 1, Unstopped = true, Walk = 1.5f, Run = 1.8f, Stroll = 1.5f, Sprint = 4.8f, Turning = 5.5f, Thrust = (10, 15), Stand = Weight.Stand, Calm = Weight.Calm, Dash = Weight.Dash, Feet = Weight.Feet, CalmFeet = Weight.CalmFeet, Health = 100, Mail = .70f, Stamina = 100, StaminaBack = 42, Stance = 70, Weight = 1, Skin = Stuff.Steel, Flasks = 4, BrokenFor = 108, ParryFor = 11,
        Moves = MantisProject.Kind.Book(Blows.Cut1, Blows.Cut2, Blows.Cut3, Blows.Heavy, Blows.Rush, Blows.Bash, Blows.Thrust, Blows.Answer, Plunge.Weigh(1, 1.15f, 1.15f), Dodge.Stretch(1.18f), Drink, Riposte with { Pair = new(Riposte, Run_Through, 1.02f, 31, 90) { Loose = 70 } }, Finish with { Pair = new(Finish, Cut_Down, 1.16f, 41, 90) { Loose = 44, Throws = new(1.9f, -.4f, 1.3f) } },
            Stake with { Pair = new(Stake, Strigoi.Staked, .70f, 27, 200) { Loose = 58, Lies = true, Throws = new(0, 0, .2f) } }, Ambush with { Pair = new(Ambush, Taken, .72f, 21, 90) { Loose = 47, Behind = true, Throws = new(.2f, 0, 1.6f) } }),
        Openers = new Dictionary<(Act, When), string>
        {
            [(Act.Light, When.Stand)] = "cut1", [(Act.Light, When.Sprint)] = "rush", [(Act.Light, When.Guard)] = "bash", [(Act.Light, When.Dodge)] = "cut2", [(Act.Bash, When.Stand)] = "bash",
            [(Act.Heavy, When.Stand)] = "heavy", [(Act.Heavy, When.Sprint)] = "rush", [(Act.Heavy, When.Guard)] = "thrust", [(Act.Dodge, When.Stand)] = "dodge", [(Act.Heal, When.Stand)] = "drink",
        },
    };
}
