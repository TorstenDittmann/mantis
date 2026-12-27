using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;
using static Mantis.Core.Behavior<MantisProject.Mind>;

namespace MantisProject;

/// <summary>
/// Villagers who gave their blood. They come in threes: a billhook that chops, a pitchfork that keeps its distance, and a
/// torch that swings twice. None of them ever learned to fight, so every blow is announced by the whole body.
/// </summary>
internal static class Thralls
{
    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    // ------------------------------------------------------------------ the billhook

    /// <summary>High over the shoulder, a long breath, then down with a lurch.</summary>
    public static readonly Move Chop = new("chop", 74)
    {
        Next = 46, Free = 62, Aim = 28, Turn = 6, Reach = 1.10f, Then = [(Act.Light, "drag")], Notes = [new(8, "groan", .7f, Rig.Head)],
        Cuts = [new(31, 36, 13, 14) { Stop = 4, Push = .5f }], Way = [new(18, -.05f), new(25, 0), new(35, .70f), new(44, .82f)],
        Steps = [new(Foot.Right, 3, 14, -.17f, -.26f, -40), new(Foot.Left, 25, 33, .14f, .34f, 6), new(Foot.Right, 42, 54, -.16f, -.12f, -30)],
        Keys =
        [
            new(10) { Hips = V(-.03f, .86f, -.10f), Pelvis = V(-28, 5, 0), Chest = V(-44, 10, 6), Grip = V(-.46f, 1.34f, -.06f), Tip = V(-.25f, .92f, -.30f), Fist = V(.20f, 1.16f, .42f) },
            new(22) { Hips = V(-.05f, .89f, -.14f), Pelvis = V(-34, 0, 0), Chest = V(-56, -5, 9), Grip = V(-.38f, 1.66f, -.14f), Tip = V(-.10f, .55f, -.83f), Fist = V(.16f, 1.30f, .46f), ElbowR = .5f, Still = true },
            new(28) { Hips = V(-.04f, .89f, -.10f), Chest = V(-52, -4, 8), Grip = V(-.37f, 1.68f, -.10f), Tip = V(-.08f, .62f, -.78f), ElbowR = .5f },
            new(32) { Hips = V(0, .83f, .10f), Pelvis = V(-6, 12, 0), Chest = V(-10, 24, 1), Grip = V(-.18f, 1.42f, .63f), Tip = V(-.08f, .40f, .92f), Fist = V(.28f, 1.06f, .16f), ElbowR = .3f },
            new(35) { Hips = V(.02f, .75f, .17f), Pelvis = V(8, 20, 0), Chest = V(20, 46, -5), Grip = V(.03f, .92f, .65f), Tip = V(.30f, -.70f, .64f), Fist = V(.34f, .92f, -.04f) },
            new(44) { Hips = V(.02f, .72f, .16f), Pelvis = V(10, 22, 0), Chest = V(26, 52, -6), Head = V(2, 34, 0), Grip = V(.12f, .70f, .45f), Tip = V(.42f, -.88f, .22f), Fist = V(.32f, .86f, .02f) },
            new(58) { Hips = V(.01f, .77f, .08f), Chest = V(6, 38, -2), Grip = V(-.10f, .76f, .36f), Tip = V(.20f, -.40f, .90f) },
        ],
    };

    /// <summary>The hook comes back along the way it went, to pull a shield aside.</summary>
    public static readonly Move Drag = new("drag", 56)
    {
        Next = 44, Free = 46, Aim = 12, Turn = 5, Reach = 1.05f, Cuts = [new(17, 22, 9, 18) { Stop = 4, Push = -.4f }], Way = [new(8, .02f), new(20, .36f), new(30, .40f)], Steps = [new(Foot.Right, 8, 17, -.17f, .10f, -20), new(Foot.Left, 26, 38, .14f, .12f, 8)],
        Keys =
        [
            new(0) { Hips = V(.02f, .73f, .14f), Pelvis = V(10, 20, 0), Chest = V(26, 48, -5), Grip = V(.12f, .72f, .45f), Tip = V(.42f, -.86f, .26f), Fist = V(.32f, .88f, .02f) },
            new(11) { Hips = V(.04f, .78f, .05f), Pelvis = V(18, 14, 0), Chest = V(42, 34, -6), Grip = V(.28f, .92f, .38f), Tip = V(.93f, -.20f, .30f), Fist = V(.30f, 1.00f, .06f), Still = true },
            new(17) { Hips = V(.01f, .78f, .12f), Pelvis = V(2, 14, 0), Chest = V(14, 28, -2), Grip = V(.10f, 1.02f, .58f), Tip = V(.72f, .02f, .70f) },
            new(22) { Hips = V(-.03f, .82f, .06f), Pelvis = V(-18, 10, 0), Chest = V(-34, 18, 4), Grip = V(-.36f, 1.20f, .34f), Tip = V(-.70f, .34f, .62f), Fist = V(.24f, 1.08f, .30f) },
            new(30) { Hips = V(-.04f, .83f, .02f), Chest = V(-48, 14, 6), Grip = V(-.52f, 1.22f, .06f), Tip = V(-.86f, .40f, -.10f) },
        ],
    };

    /// <summary>All the way around from behind, as if to cut a hedge.</summary>
    public static readonly Move Reap = new("reap", 88)
    {
        Next = 74, Free = 74, Aim = 32, Turn = 5, Reach = 1.15f, Notes = [new(10, "groan", 1, Rig.Head)], Cuts = [new(35, 41, 18, 20) { Heft = Heft.Heavy, Stop = 5, Push = .9f }], Way = [new(24, -.08f), new(30, 0), new(40, .82f), new(52, .98f)],
        Steps = [new(Foot.Right, 4, 16, -.20f, -.28f, -52), new(Foot.Left, 28, 36, .15f, .38f, 10), new(Foot.Right, 42, 54, -.10f, .16f, -4), new(Foot.Left, 58, 70, .14f, .18f, 8)],
        Keys =
        [
            new(12) { Hips = V(-.06f, .80f, -.12f), Pelvis = V(-44, 10, 0), Chest = V(-70, 18, 6), Grip = V(-.54f, 1.02f, -.10f), Tip = V(-.80f, .10f, -.58f), Fist = V(.08f, 1.12f, .40f) },
            new(26) { Hips = V(-.09f, .77f, -.15f), Pelvis = V(-52, 10, 0), Chest = V(-88, 16, 8), Grip = V(-.50f, 1.06f, -.26f), Tip = V(-.52f, .16f, -.84f), Fist = V(.02f, 1.14f, .42f), ElbowR = .3f, Still = true },
            new(34) { Hips = V(-.01f, .78f, .06f), Pelvis = V(-14, 12, 0), Chest = V(-40, 20, 4), Grip = V(-.46f, 1.12f, .26f), Tip = V(-.94f, .04f, .30f), Fist = V(.24f, 1.04f, .20f) },
            new(38) { Hips = V(.02f, .78f, .14f), Pelvis = V(8, 12, 0), Chest = V(4, 22, 0), Grip = V(-.08f, 1.14f, .58f), Tip = V(-.10f, .02f, 1), Fist = V(.34f, 1.00f, .02f) },
            new(41) { Hips = V(.04f, .77f, .15f), Pelvis = V(24, 12, 0), Chest = V(44, 24, -5), Grip = V(.31f, 1.10f, .53f), Tip = V(.90f, -.06f, .40f), Fist = V(.36f, .98f, -.08f) },
            new(50) { Hips = V(.05f, .75f, .12f), Pelvis = V(34, 14, 0), Chest = V(66, 30, -8), Grip = V(.48f, 1.02f, .18f), Tip = V(.86f, -.22f, -.46f), Fist = V(.30f, .92f, -.12f) },
            new(68) { Hips = V(.02f, .80f, .05f), Chest = V(20, 34, -2), Grip = V(.04f, .92f, .54f), Tip = V(.60f, -.20f, .76f) },
        ],
    };

    // ------------------------------------------------------------------ the pitchfork

    /// <summary>Drawn back to the hip and driven forward with the whole weight.</summary>
    public static readonly Move Jab = new("jab", 66)
    {
        Next = 48, Free = 54, Aim = 25, Turn = 7, Reach = 1.95f, Then = [(Act.Light, "jab2")], Notes = [new(8, "groan", .6f, Rig.Head)], Cuts = [new(28, 32, 14, 14) { Stop = 5, Push = .9f }], Way = [new(18, -.10f), new(23, -.07f), new(33, .54f), new(44, .62f)],
        Steps = [new(Foot.Right, 4, 14, -.16f, -.34f, -46), new(Foot.Left, 24, 31, .12f, .44f, 4), new(Foot.Right, 40, 52, -.15f, -.20f, -40)],
        Keys =
        [
            new(10) { Hips = V(-.04f, .84f, -.13f), Pelvis = V(-46, 4, 0), Chest = V(-60, 10, 4), Grip = V(-.38f, 1.00f, -.26f), Tip = V(.22f, .06f, .97f) },
            new(22) { Hips = V(-.06f, .82f, -.18f), Pelvis = V(-52, 4, 0), Chest = V(-70, 10, 5), Grip = V(-.40f, 1.04f, -.40f), Tip = V(.26f, .04f, .96f), Still = true },
            new(27) { Hips = V(-.02f, .81f, .02f), Pelvis = V(-32, 10, 0), Chest = V(-44, 18, 3), Grip = V(-.34f, 1.04f, -.04f), Tip = V(.16f, .06f, .98f) },
            new(31) { Hips = V(.02f, .76f, .20f), Pelvis = V(-6, 18, 0), Chest = V(-16, 36, -2), Grip = V(-.26f, 1.08f, .43f), Tip = V(.18f, .06f, .98f) },
            new(38) { Hips = V(.02f, .76f, .19f), Chest = V(-16, 37, -2), Grip = V(-.26f, 1.05f, .41f), Tip = V(.18f, .02f, .98f) },
            new(52) { Hips = V(0, .82f, .06f), Chest = V(-30, 22, 1), Grip = V(-.28f, 1.00f, .08f) },
        ],
    };
    /// <summary>A second, shorter thrust for whoever stepped only once.</summary>
    public static readonly Move Jab2 = (Jab with { Name = "jab2", Then = [], Notes = [], Next = 52, Cuts = [new(28, 32, 11, 12) { Stop = 4, Push = .7f }] }).Stretch(.78f);

    /// <summary>The shaft comes around sideways and pushes everybody away.</summary>
    public static readonly Move Fend = new("fend", 78)
    {
        Next = 62, Free = 62, Aim = 28, Turn = 6, Reach = 1.35f, Notes = [new(8, "groan", .9f, Rig.Head)], Cuts = [new(31, 37, 9, 24) { With = new(Rig.Sword, V(0, 0, .20f), V(0, 0, 1.22f), .05f, Stuff.Wood), Heft = Heft.Heavy, Stop = 5, Push = 1.5f }], Way = [new(26, 0), new(36, .45f), new(46, .55f)],
        Steps = [new(Foot.Right, 4, 14, -.20f, -.26f, -56), new(Foot.Left, 25, 33, .16f, .30f, 14), new(Foot.Right, 40, 52, -.15f, -.10f, -24)],
        Keys =
        [
            new(12) { Hips = V(-.06f, .82f, -.08f), Pelvis = V(-50, 6, 0), Chest = V(-76, 12, 4), Hand = V(-.08f, -.21f, .31f), Point = V(.74f, .20f, .64f) },
            new(23) { Hips = V(-.08f, .80f, -.10f), Pelvis = V(-58, 6, 0), Chest = V(-98, 12, 6), Hand = V(-.10f, -.18f, .32f), Point = V(.72f, .23f, .66f), Still = true },
            new(30) { Hips = V(-.02f, .80f, .02f), Pelvis = V(-24, 8, 0), Chest = V(-72, 14, 3), Hand = V(-.09f, -.16f, .34f), Point = V(.76f, .22f, .61f) },
            new(34) { Hips = V(.02f, .79f, .08f), Pelvis = V(4, 10, 0), Chest = V(-32, 18, 0), Hand = V(-.06f, -.10f, .37f), Point = V(.80f, .18f, .57f) },
            new(38) { Hips = V(.05f, .79f, .08f), Pelvis = V(22, 10, 0), Chest = V(9, 20, -4), Hand = V(.02f, -.09f, .40f), Point = V(.94f, .12f, .34f) },
            new(48) { Hips = V(.05f, .80f, .05f), Chest = V(24, 22, -5), Hand = V(.04f, -.13f, .38f), Point = V(.97f, .06f, .24f), Still = true },
        ],
    };

    // ------------------------------------------------------------------ the torch

    /// <summary>Fire from the right and fire from the left. The second swing waits a little for whoever thinks it is over.</summary>
    public static readonly Move Blaze = new("blaze", 104)
    {
        Next = 88, Free = 88, Aim = 56, Turn = 4, Reach = 1.12f, Notes = [new(6, "groan", .8f, Rig.Head), new(26, "flame", .7f, Rig.Sword), new(56, "flame", .8f, Rig.Sword)],
        Cuts = [new(28, 34, 10, 10) { Stop = 3, Push = .6f }, new(58, 65, 13, 14) { Stop = 4, Push = 1 }], Way = [new(18, -.04f), new(24, 0), new(33, .62f), new(46, .70f), new(54, .72f), new(64, 1.20f), new(74, 1.26f)],
        Steps = [new(Foot.Right, 2, 12, -.18f, -.26f, -44), new(Foot.Left, 23, 31, .15f, .32f, 8), new(Foot.Right, 52, 61, -.14f, .28f, -10), new(Foot.Left, 72, 86, .14f, .18f, 8)],
        Keys =
        [
            new(10) { Hips = V(-.05f, .86f, -.08f), Pelvis = V(-36, 4, 0), Chest = V(-56, 8, 5), Grip = V(-.56f, 1.32f, .02f), Tip = V(-.66f, .72f, -.20f), Fist = V(.14f, 1.20f, .42f) },
            new(20) { Hips = V(-.07f, .85f, -.11f), Pelvis = V(-42, 4, 0), Chest = V(-72, 6, 6), Grip = V(-.58f, 1.40f, -.16f), Tip = V(-.62f, .60f, -.50f), Fist = V(.10f, 1.22f, .44f), ElbowR = .5f, Still = true },
            new(27) { Hips = V(-.01f, .83f, .04f), Pelvis = V(-16, 8, 0), Chest = V(-36, 14, 3), Grip = V(-.50f, 1.32f, .26f), Tip = V(-.92f, .30f, .24f), Fist = V(.24f, 1.10f, .26f), ElbowR = .4f },
            new(31) { Hips = V(.02f, .81f, .12f), Pelvis = V(4, 9, 0), Chest = V(4, 18, 0), Grip = V(-.10f, 1.24f, .58f), Tip = V(-.10f, .16f, .98f) },
            new(35) { Hips = V(.04f, .81f, .12f), Pelvis = V(20, 9, 0), Chest = V(42, 18, -4), Grip = V(.30f, 1.18f, .51f), Tip = V(.88f, .06f, .46f), Fist = V(.36f, 1.02f, .00f) },
            new(43) { Hips = V(.05f, .83f, .08f), Pelvis = V(28, 7, 0), Chest = V(62, 14, -6), Grip = V(.46f, 1.24f, .23f), Tip = V(.58f, .78f, -.20f), Fist = V(.34f, .98f, -.06f), ElbowR = .5f, Still = true },
            new(54) { Hips = V(.05f, .84f, .06f), Chest = V(66, 12, -6), Grip = V(.46f, 1.28f, .19f), Tip = V(.50f, .79f, -.32f), ElbowR = .5f },
            new(61) { Hips = V(0, .81f, .13f), Pelvis = V(-6, 10, 0), Chest = V(4, 18, 0), Grip = V(-.04f, 1.22f, .62f), Tip = V(.10f, .10f, .99f), Fist = V(.34f, 1.02f, .06f) },
            new(65) { Hips = V(-.04f, .81f, .12f), Pelvis = V(-26, 9, 0), Chest = V(-42, 18, 4), Grip = V(-.46f, 1.20f, .34f), Tip = V(-.86f, .08f, .50f), Fist = V(.24f, 1.08f, .26f) },
            new(74) { Hips = V(-.05f, .82f, .08f), Chest = V(-58, 18, 6), Grip = V(-.58f, 1.20f, .06f), Tip = V(-.90f, .22f, -.34f) },
        ],
    };

    /// <summary>The flame pushed straight at the visor.</summary>
    public static readonly Move Scorch = new("scorch", 52)
    {
        Next = 38, Free = 40, Aim = 20, Turn = 7, Reach = 1.25f, Notes = [new(18, "flame", .6f, Rig.Sword)], Cuts = [new(21, 26, 8, 8) { Stop = 3, Push = .7f }], Way = [new(14, -.04f), new(24, .55f), new(32, .60f)], Steps = [new(Foot.Left, 15, 23, .13f, .36f, 6), new(Foot.Right, 30, 42, -.15f, -.18f, -36)],
        Keys =
        [
            new(12) { Hips = V(-.04f, .85f, -.10f), Pelvis = V(-36, 4, 0), Chest = V(-52, 6, 4), Grip = V(-.40f, 1.30f, -.04f), Tip = V(-.05f, .82f, .56f), Fist = V(.16f, 1.18f, .42f), ElbowR = .4f, Still = true },
            new(24) { Hips = V(.01f, .80f, .15f), Pelvis = V(-2, 12, 0), Chest = V(6, 24, -1), Grip = V(-.10f, 1.34f, .66f), Tip = V(0, .22f, .97f), Fist = V(.28f, 1.04f, .06f) },
            new(31) { Hips = V(.01f, .81f, .14f), Chest = V(4, 24, -1), Grip = V(-.12f, 1.32f, .62f), Tip = V(0, .26f, .96f) },
        ],
    };

    /// <summary>Weapons up, and a sound that is no longer a word.</summary>
    public static readonly Move Threaten = new("threaten", 60)
    {
        Free = 30, Aim = 60, Turn = 4, Notes = [new(12, "groan", 1.1f, Rig.Head)], Steps = [new(Foot.Left, 6, 16, .14f, .26f, 6), new(Foot.Right, 34, 46, -.16f, -.18f, -36)],
        Keys = [new(14) { Hips = V(0, .90f, .02f), Chest = V(-14, 2, 2), Head = V(-4, -10, 4), Grip = V(-.42f, 1.42f, .20f), Tip = V(-.15f, .95f, .20f), Fist = V(.34f, 1.24f, .36f), Still = true }, new(34) { Hips = V(0, .89f, .04f), Chest = V(-10, 8, -2), Head = V(2, -4, -5), Grip = V(-.40f, 1.36f, .28f), Tip = V(-.10f, .90f, .40f), Fist = V(.36f, 1.18f, .38f) }],
    };

    private static readonly Pose Stoop = new Key(0)
    {
        Hips = V(.01f, .855f, -.05f), Pelvis = V(-14, 9, 0), Chest = V(-18, 26, 2), Head = V(-4, 8, 5), Grip = V(-.36f, .90f, .28f), Tip = V(.02f, .30f, .95f), Edge = V(.1f, -.9f, .3f), Fist = V(.25f, 1.02f, .36f), Board = V(.55f, .25f, .8f),
    }.On(Stances.Base);
    private static readonly Pose Lost = new Key(0)
    {
        Hips = V(.01f, .895f, -.03f), Pelvis = V(-3, 6, 1), Chest = V(-4, 24, 3), Head = V(2, 34, 7), Grip = V(-.32f, .74f, .16f), Tip = V(-.10f, -.76f, .64f), Edge = V(0, -.6f, -.8f), Fist = V(.31f, .76f, .16f), Board = V(.9f, 0, .3f),
    }.On(Stances.Base);

    private static readonly Kind Base = new("thrall")
    {
        Health = 50, Might = .85f, Stance = 26, StanceBack = 8, Weight = .8f, CanGuard = false, ParryFor = 0, BrokenFor = 130, Walk = 1.15f, Run = 2.7f, Sprint = 4.4f, Turning = 6, TwoEdged = false,
        Stand = Stoop, Calm = Lost, Guard = Stoop, Dash = Stoop with { Chest = V(-.2f, .62f, 0), Hips = V(0, .83f, .02f) }, Feet = (V(.14f, .18f, 8), V(-.16f, -.20f, -38)), CalmFeet = (V(.10f, .04f, 10), V(-.12f, -.05f, -16)),
    };

    public static readonly Kind Hook = Base with
    {
        Name = "thrall-hook", WeaponEnds = (-.135f, .58f), Weapon = new(Rig.Sword, V(0, 0, .16f), V(0, 0, .58f), .045f), Moves = Kind.Book(Chop, Drag, Reap, Threaten),
        Openers = new Dictionary<(Act, When), string> { [(Act.Light, When.Stand)] = "chop", [(Act.Heavy, When.Stand)] = "reap", [(Act.Taunt, When.Stand)] = "threaten" },
    };
    private static readonly Pose Pike = new Key(0) { Hips = V(-.01f, .86f, -.06f), Pelvis = V(-34, 7, 0), Chest = V(-44, 18, 2), Head = V(-6, 8, 4), Grip = V(-.30f, .98f, .00f), Tip = V(.16f, .16f, .97f), Edge = V(0, -1, 0) }.On(Stances.Base);
    public static readonly Kind Fork = Base with
    {
        Name = "thrall-fork", WeaponEnds = (-.46f, 1.235f), Paired = true, Span = .46f, Weapon = new(Rig.Sword, V(0, 0, .92f), V(0, 0, 1.24f), .08f), Moves = Kind.Book(Jab, Jab2, Fend, Threaten with { Keys = [new(14) { Hips = V(0, .89f, .02f), Chest = V(-30, 4, 2), Head = V(-4, -10, 4), Grip = V(-.30f, 1.10f, .02f), Tip = V(.10f, .60f, .79f), Still = true }, new(34) { Chest = V(-26, 10, -2), Head = V(2, -4, -5) }] }), TwoEdged = true,
        Stand = Pike, Guard = Pike, Dash = Pike with { Chest = V(-.5f, .55f, 0) }, Calm = new Key(0) { Hips = V(.01f, .895f, -.03f), Pelvis = V(-6, 6, 1), Chest = V(-10, 22, 3), Head = V(2, 32, 7), Grip = V(-.32f, .86f, .24f), Tip = V(.32f, .68f, .66f), Edge = V(0, 0, 1) }.On(Stances.Base),
        Openers = new Dictionary<(Act, When), string> { [(Act.Light, When.Stand)] = "jab", [(Act.Heavy, When.Stand)] = "fend", [(Act.Taunt, When.Stand)] = "threaten" },
    };
    private static readonly Pose Beacon = Stoop with { Grip = V(-.34f, 1.18f, .40f), Blade = Pose.Edge(V(-.12f, .93f, .34f), V(0, -.3f, 1)), Head = V(-.05f, .05f, .08f), Chest = V(-.30f, .36f, .03f) };
    public static readonly Kind Torch = Base with
    {
        Name = "thrall-torch", WeaponEnds = (-.20f, .65f), Weapon = new(Rig.Sword, V(0, 0, .24f), V(0, 0, .64f), .09f, Stuff.Wood), Moves = Kind.Book(Blaze, Scorch, Threaten), TwoEdged = true, Stand = Beacon, Guard = Beacon,
        Calm = Lost with { Grip = V(-.36f, 1.06f, .30f), Blade = Pose.Edge(V(-.10f, .97f, .20f), V(0, -.2f, 1)) }, Dash = Beacon with { Chest = V(-.2f, .60f, 0) },
        Openers = new Dictionary<(Act, When), string> { [(Act.Light, When.Stand)] = "blaze", [(Act.Bash, When.Stand)] = "scorch", [(Act.Taunt, When.Stand)] = "threaten" },
    };
}

/// <summary>A thrall shuffles closer with the others, waits for its turn, strikes, and backs away when one of them falls.</summary>
internal sealed class ThrallMind(Post post, int seed) : Mind(post, seed)
{
    private static readonly Plan[] Hook = [new("chop", [Act.Light], 0, 1.9f, 1.2f), new("chop and drag", [Act.Light, Act.Light], 0, 1.9f, .8f), new("reap", [Act.Heavy], 0, 2.1f, .8f, 240)],
        Fork = [new("jab", [Act.Light], 1.3f, 2.7f, 1.2f), new("two jabs", [Act.Light, Act.Light], 1.3f, 2.5f, .8f), new("fend", [Act.Heavy], 0, 1.7f, 1.4f, 180)], Torch = [new("blaze", [Act.Light], 0, 1.9f), new("scorch", [Act.Bash], 0, 1.7f, .8f, 90)];
    protected override Plan[] Plans => Self.Kind == Thralls.Fork ? Fork : Self.Kind == Thralls.Torch ? Torch : Hook;
    private int _afraid, _others, _boast; private float _ring;

    protected override void Begin() { _ring = 2.9f + Luck.NextSingle() * .9f; _boast = Luck.Next(200, 700); }
    protected override void Woke() => _boast = Luck.Next(10, 60);

    private bool Afraid()
    {
        // The fall of one of their own frightens them, and so does a blow that struck.
        int others = 0; foreach (var f in World.Foes) if (f != Self && f.Alive && f.Mind is ThrallMind && Vector3.Distance(f.Feet, Self.Feet) < 9) others++;
        if (others < _others && Self.Doing != MantisProject.Doing.Moving) _afraid = 70 + Luck.Next(50); _others = others; if (Self.Doing is MantisProject.Doing.Reeling && Luck.Next(20) == 0) _afraid = 40; if (_afraid > 0) _afraid--; return _afraid > 0 && !Striking;
    }

    protected override BehaviorNode<Mind> Fight() => Selector("fights",
        Sequence("attack", Condition("is striking", m => ((ThrallMind)m).Striking), Action("strikes", m => ((ThrallMind)m).Carry())),
        Sequence("fear", Condition("is afraid", m => ((ThrallMind)m).Afraid()), Action("backs away", m => { ((ThrallMind)m).Circle(4.6f, 5.6f, Pace.Run, .8f); m.Pack.Done(m.Self); return BehaviorStatus.Running; })),
        Sequence("turn", Condition("has the turn", m => m.Pack.Ask(m.Self, 2 - m.Distance * .25f)), Action("closes in", m => ((ThrallMind)m).Close())),
        Action("threatens", m => ((ThrallMind)m).Threaten()));

    private BehaviorStatus Carry() => Follow() ? BehaviorStatus.Running : BehaviorStatus.Success;
    private BehaviorStatus Close()
    {
        if (Pick(Distance) is { } plan && Vector3.Dot(ToHero, Self.Heading) > .8f) { Strike(plan); Follow(); return BehaviorStatus.Running; }
        float want = Self.Kind == Thralls.Fork ? 2.3f : 1.5f; if (Distance < want - .5f) Circle(want, want + .4f, Pace.Walk); else if (Distance < 4 && Abs(Hero.Feet.Y - Self.Feet.Y) < .5f && Clear) Will = new(new Vector2(ToHero.X, ToHero.Z), Pace.Run, Hero.Middle); else Go(Hero.Feet, Pace.Run, true); return BehaviorStatus.Running;
    }
    private BehaviorStatus Threaten()
    {
        if (Luck.Next(400) == 0) Side = -Side; bool still = (World.Tick / 50 + Self.Id.Length) % 3 == 0; Circle(_ring, _ring + 1.1f, Distance > 6 ? Pace.Run : Pace.Walk, still && Distance < _ring + 1.1f && Distance > _ring ? 0 : .8f);
        if (--_boast <= 0 && Distance < 7) { _boast = Luck.Next(260, 700); Will = Will with { Act = Act.Taunt }; } return BehaviorStatus.Running;
    }
}
