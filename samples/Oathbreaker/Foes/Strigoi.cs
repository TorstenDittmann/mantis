using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>The body and the attacks of a strigoi. Claws need no guard and no grip, so its moves are drawn as whole bodies.</summary>
internal static class Strigoi
{
    private static Vector3 V(float x, float y, float z) => new(x, y, z);
    private static readonly Edge ClawR = new(Rig.HandR, V(0, -.04f, 0), V(0, -.30f, 0), .085f, Stuff.Claw), ClawL = ClawR with { Bone = Rig.HandL };

    private readonly record struct Arm(Vector3 At, Vector3 Fingers, Vector3 Palm, float Elbow = .5f, float Grip = 0);
    private static Beast B(Vector3 hips, Vector3 pelvis, Vector3 chest, Vector3 head, Arm left, Arm right, float jaw, Sole? soleL = null, Sole? soleR = null) => new()
    {
        Hips = hips, Pelvis = pelvis * (PI / 180), Chest = chest * (PI / 180), Head = head * (PI / 180), PalmL = left.At, PalmR = right.At, HandL = Beast.Hand(left.Fingers, left.Palm, true), HandR = Beast.Hand(right.Fingers, right.Palm, false),
        ElbowL = left.Elbow, ElbowR = right.Elbow, GripL = left.Grip, GripR = right.Grip, Jaw = jaw, SoleL = soleL ?? new(V(.20f, 0, .12f), .2f, .1f), SoleR = soleR ?? new(V(-.20f, 0, -.22f), -.4f, .3f),
    };
    private static Take.Shot At(float at, Beast body, float air = 0, bool still = false) => new(at, body, air, still);
    private static Beast M(Beast b) => b.Mirrored();

    private static readonly Beast Low = Prowl.Fours(0, default, 0, 0, false);
    // Reared up with one arm far back and the other reaching for the prey.
    private static readonly Beast Rear = B(V(-.04f, .85f, -.14f), V(-30, 10, 0), V(-58, 18, 9), V(-4, 6, -10), new(V(.24f, 1.22f, .52f), V(.05f, .25f, 1), V(-.4f, -1, .1f), .6f, .1f), new(V(-.62f, 1.64f, -.26f), V(-.35f, .92f, -.10f), V(.25f, -.1f, .95f), 1.1f, .35f), .55f);
    private static readonly Beast Reach = B(V(0, .78f, .12f), V(-6, 22, 0), V(-6, 38, 0), V(0, 14, 0), new(V(.42f, .98f, .22f), V(.4f, -.3f, .8f), V(-.4f, -1, 0), .7f, .2f), new(V(-.26f, 1.36f, .74f), V(.18f, .20f, 1), V(.65f, -.75f, 0), .8f, .30f), .50f);
    private static readonly Beast Tear = B(V(.03f, .71f, .16f), V(20, 30, 0), V(38, 50, -7), V(2, 22, 0), new(V(.50f, .86f, -.10f), V(.5f, -.6f, .2f), V(-.4f, -.6f, .5f), .8f, .2f), new(V(.28f, .82f, .56f), V(.75f, -.45f, .50f), V(.35f, -.2f, -.9f), .6f, .45f), .40f);
    private static readonly Beast Spent = B(V(.03f, .67f, .12f), V(24, 32, 0), V(46, 56, -8), V(4, 26, 0), new(V(.48f, .74f, -.08f), V(.4f, -.8f, .2f), V(-.4f, -.6f, .5f), .7f, .2f), new(V(.40f, .50f, .34f), V(.7f, -.65f, .10f), V(.2f, -.2f, -.9f), .5f, .45f), .30f);

    // On the way back to all fours, bring the trailing hand around the knee before planting it.
    private static readonly Beast Recover = Spent with { PalmL = V(.55f, .53f, .43f), PalmR = V(.06f, .42f, .61f), GripL = -.15f, GripR = -.15f };

    /// <summary>It rears up, holds, and tears down across the body. The left claw may follow.</summary>
    public static readonly Move Rake = Draw(new("rake", 66)
    {
        Next = 38, Free = 54, Aim = 24, Turn = 7, Reach = 1.15f, Then = [(Act.Light, "rake2")], Notes = [new(4, "hiss", .7f, Rig.Head)],
        Cuts = [new(26, 31, 13, 12) { With = ClawR, Stop = 4, Push = .5f }], Way = [new(16, .05f), new(22, .12f), new(30, 1.00f), new(40, 1.10f)], Steps = [new(Foot.Right, 2, 12, -.20f, -.24f, -30), new(Foot.Left, 21, 28, .18f, .30f, 8), new(Foot.Right, 34, 46, -.20f, -.10f, -24)],
    }, At(0, Low), At(12, Rear), At(21, Rear with { Hips = V(-.05f, .87f, -.18f), Jaw = .65f }, still: true), At(27, Reach), At(31, Tear), At(38, Spent), At(48, Spent with { Jaw = .2f }), At(56, Recover, .5f), At(66, Low, 1));

    /// <summary>The other claw, right after the first.</summary>
    public static readonly Move Rake2 = Draw(new("rake2", 58)
    {
        Next = 32, Free = 46, Aim = 14, Turn = 6, Reach = 1.15f, Then = [(Act.Heavy, "spring")],
        Cuts = [new(17, 22, 13, 14) { With = ClawL, Stop = 4, Push = .6f }], Way = [new(8, .04f), new(12, .10f), new(21, .85f), new(30, .92f)], Steps = [new(Foot.Right, 11, 19, -.18f, .28f, -8), new(Foot.Left, 26, 38, .20f, -.10f, 24)],
    }, At(0, Spent), At(7, M(Rear) with { Hips = V(.04f, .80f, -.02f) }), At(12, M(Rear) with { Hips = V(.05f, .82f, -.04f) }, still: true), At(18, M(Reach)), At(22, M(Tear)), At(29, M(Spent)), At(40, M(Spent) with { Jaw = .2f }), At(48, M(Recover), .5f), At(58, Low, 1));

    private static Beast Gather(float shiver) => B(V(shiver, .36f, -.42f), V(0, 48, 0), V(0, 66, 0), V(0, -4, 0), new(V(.33f, .055f, .34f), V(.3f, -.05f, 1), -Vector3.UnitY, 1.1f, -.20f), new(V(-.33f, .055f, .34f), V(-.3f, -.05f, 1), -Vector3.UnitY, 1.1f, -.20f), .35f, new(V(.24f, 0, -.44f), .4f, .7f), new(V(-.24f, 0, -.40f), -.4f, .7f));
    /// <summary>It sinks to the ground, trembles, and comes through the air with both claws ahead.</summary>
    public static readonly Move Pounce = Draw(new("pounce", 96)
    {
        Next = 84, Free = 84, Aim = 33, Turn = 8, Reach = .75f, Notes = [new(8, "hiss", 1.1f, Rig.Head), new(33, "leap", 1, Rig.Hips), new(56, "land", .8f, Rig.Hips)],
        Cuts = [new(44, 56, 20, 26) { With = ClawR, Heft = Heft.Heavy, Stop = 6, Push = 1.3f }, new(44, 56, 6, 6) { With = ClawL, Heft = Heft.Graze, Stop = 2 }],
        Way = [new(33, 0), new(44, 2.05f, 0, .74f), new(56, 3.9f, 0, 0), new(66, 4.15f)],
    }, At(0, Low, 1), At(14, Gather(0), 1), At(20, Gather(.012f), 1), At(24, Gather(-.012f), 1), At(29, Gather(0), 1, true),
        At(35, B(V(0, .74f, .10f), V(0, 34, 0), V(0, 48, 0), V(0, 8, 0), new(V(.34f, .95f, .52f), V(.2f, .5f, 1), V(-.2f, -1, .3f), .8f, -.1f), new(V(-.34f, .95f, .52f), V(-.2f, .5f, 1), V(.2f, -1, .3f), .8f, -.1f), .50f, new(V(.16f, .10f, -.62f), .1f, 1.2f), new(V(-.16f, .02f, -.70f), -.1f, 1.2f)), 1),
        At(45, B(V(0, .66f, -.12f), V(0, 62, 0), V(0, 52, 0), V(0, 14, 0), new(V(.36f, 1.12f, .62f), V(.1f, .35f, 1), V(-.2f, -1, .3f), .9f, .15f), new(V(-.36f, 1.18f, .60f), V(-.1f, .45f, 1), V(.2f, -1, .3f), .9f, .15f), .70f, new(V(.20f, .22f, -.42f), .2f, .9f), new(V(-.20f, .14f, -.55f), -.2f, 1.0f)), 1),
        At(53, B(V(0, .60f, -.10f), V(0, 50, 0), V(0, 70, 0), V(0, 24, 0), new(V(.18f, .74f, .78f), V(0, -.75f, .7f), V(-.2f, -.7f, -.7f), .7f, .4f), new(V(-.18f, .74f, .78f), V(0, -.75f, .7f), V(.2f, -.7f, -.7f), .7f, .4f), .60f, new(V(.22f, .06f, -.20f), .3f, .5f), new(V(-.22f, .04f, -.26f), -.3f, .5f)), 1),
        At(59, Gather(0) with { Hips = V(0, .37f, -.24f), PalmL = V(.30f, .055f, .56f), PalmR = V(-.30f, .055f, .56f), Head = V(0, .5f, 0), SoleL = new(V(.25f, 0, -.22f), .4f, .5f), SoleR = new(V(-.25f, 0, -.28f), -.4f, .5f) }, 1, true), At(74, Gather(0) with { Hips = V(0, .42f, -.28f), Head = V(.1f, .3f, .1f) }, 1), At(96, Low, 1));

    /// <summary>What it does when it comes down from a ceiling.</summary>
    public static readonly Move Slam = Draw(new("slam", 58)
    {
        Next = 46, Free = 46, Cuts = [new(0, 3, 18, 24) { With = ClawR, Heft = Heft.Heavy, Push = 1.2f, Stop = 5 }, new(0, 3, 18, 24) { With = ClawL, Heft = Heft.Heavy, Push = 1.2f, Stop = 5 }],
    }, At(0, Gather(0) with { Hips = V(0, .34f, -.22f), PalmL = V(.42f, .055f, .50f), PalmR = V(-.42f, .055f, .50f) }, 1), At(5, Gather(0) with { Hips = V(0, .28f, -.24f), Head = V(0, .55f, 0) }, 1), At(26, Gather(0), 1), At(58, Low, 1));

    private static readonly Beast Wide = B(V(0, .90f, -.16f), V(0, -4, 0), V(0, -12, 0), V(0, 4, 0), new(V(.74f, 1.46f, .12f), V(.75f, .55f, .30f), V(-.2f, -.2f, 1), .95f, .2f), new(V(-.74f, 1.46f, .12f), V(-.75f, .55f, .30f), V(.2f, -.2f, 1), .95f, .2f), .80f);
    private static readonly Beast Hug = B(V(0, .84f, .16f), V(0, 14, 0), V(0, 24, 0), V(24, 34, 16), new(V(.13f, 1.28f, .62f), V(-.85f, -.1f, .35f), V(-.3f, -.1f, -1), .75f, .55f), new(V(-.14f, 1.10f, .60f), V(.85f, .1f, .35f), V(.3f, -.1f, -1), .75f, .55f), .80f);
    /// <summary>Arms wide like a cross, a shriek, and then it hangs on the neck of its prey. No guard helps against it, a step aside does.</summary>
    public static readonly Move Seize = Draw(new("seize", 84)
    {
        Next = 76, Free = 76, Aim = 34, Turn = 5, Reach = .72f, Notes = [new(6, "shriek", 1, Rig.Head)],
        Cuts = [new(38, 45, 4, 0) { With = new(Rig.Chest, V(0, .05f, .30f), V(0, .05f, .52f), .26f, Stuff.Claw), Traits = Traits.Grab | Traits.NoBlock | Traits.NoParry, Heft = Heft.Graze, Stop = 0 }], Way = [new(28, -.12f), new(34, .10f), new(44, 1.75f), new(54, 1.95f)],
        Steps = [new(Foot.Right, 4, 14, -.20f, -.18f, -30), new(Foot.Left, 32, 37, .16f, .34f, 6), new(Foot.Right, 37, 45, -.16f, .30f, -8), new(Foot.Left, 46, 56, .18f, .14f, 10)],
    }, At(0, Low), At(16, Wide), At(32, Wide with { Hips = V(0, .88f, -.20f), Jaw = .95f }, still: true), At(39, B(V(0, .82f, .10f), V(0, 18, 0), V(0, 32, 0), V(0, 12, 0), new(V(.44f, 1.28f, .66f), V(.1f, .1f, 1), V(-1, -.1f, 0), .9f, .2f), new(V(-.44f, 1.22f, .66f), V(-.1f, .1f, 1), V(1, -.1f, 0), .9f, .2f), .85f)), At(45, Hug with { Head = V(0, .4f, 0) }),
        At(58, B(V(0, .70f, .14f), V(0, 36, 0), V(6, 62, 0), V(0, 30, 0), new(V(.26f, .62f, .50f), V(-.5f, -.6f, .4f), V(-.3f, -.6f, -.6f), .6f, .15f), new(V(-.24f, .56f, .50f), V(.5f, -.6f, .4f), V(.3f, -.6f, -.6f), .6f, .15f), .30f)), At(84, Low));

    /// <summary>Its side of the bite, until the prey throws it off.</summary>
    public static readonly Move Bite = Draw(new("bite", 104) { Next = 100, Free = 100, Way = [new(74, 0), new(90, -1.7f), new(104, -1.8f)], Notes = [new(26, "bite", 1, Rig.Head), new(48, "drain", 1, Rig.Head), new(74, "hiss", 1, Rig.Head)], Steps = [new(Foot.Left, 2, 10, .17f, .16f, 10), new(Foot.Right, 6, 16, -.18f, -.12f, -20)] },
        At(0, Hug with { Head = V(0, .3f, 0) }), At(10, Hug), At(20, Hug with { Head = V(.42f, .30f, .40f), Jaw = 1.0f }, still: true), At(27, Hug with { Hips = V(0, .83f, .20f), Head = V(.62f, .72f, .30f), Jaw = .30f }), At(44, Hug with { Hips = V(0, .82f, .20f), Head = V(.64f, .78f, .24f), Jaw = .38f }), At(58, Hug with { Hips = V(0, .83f, .20f), Head = V(.60f, .72f, .34f), Jaw = .26f }), At(70, Hug with { Hips = V(0, .83f, .18f), Head = V(.62f, .76f, .26f), Jaw = .34f }),
        At(78, B(V(0, .82f, -.16f), V(-6, -16, 0), V(-14, -30, 6), V(-6, -20, 8), new(V(.62f, 1.30f, .34f), V(.5f, .5f, .7f), V(-.5f, -.5f, .4f), .9f, .1f), new(V(-.56f, 1.42f, .26f), V(-.5f, .5f, .7f), V(.5f, -.5f, .4f), .9f, .1f), .9f, new(V(.20f, .10f, .10f), .2f, .3f), new(V(-.20f, .04f, -.20f), -.3f, .6f)), 1), At(90, Gather(0) with { Hips = V(0, .40f, -.30f) }, 1, true), At(104, Low, 1));

    /// <summary>The knight in its arms: held, bitten, and then the shield comes up between them.</summary>
    public static readonly Move Bitten = new("bitten", 100)
    {
        Way = [new(1, 0)], Steps = [new(Foot.Right, 4, 14, -.18f, -.34f, -34), new(Foot.Left, 30, 40, .15f, .02f, 10), new(Foot.Right, 72, 82, -.17f, -.26f, -36)],
        Keys =
        [
            new(8) { Hips = V(0, .88f, -.10f), Pelvis = V(-10, -4, 0), Chest = V(-12, -16, 4), Head = V(-20, -18, -10), Grip = V(-.46f, 1.02f, .10f), Tip = V(-.55f, .25f, .80f), Fist = V(.30f, 1.10f, .22f), Board = V(.9f, .1f, .4f) },
            new(26) { Hips = V(-.02f, .85f, -.16f), Pelvis = V(-12, -8, 0), Chest = V(-16, -26, 6), Head = V(-34, -20, -24), Grip = V(-.52f, 1.10f, .02f), Tip = V(-.72f, .35f, .60f), Fist = V(.34f, 1.06f, .20f), Board = V(1, 0, .2f), Still = true },
            new(42) { Hips = V(-.02f, .80f, -.14f), Chest = V(-14, -18, 6), Head = V(-34, -10, -24), Grip = V(-.50f, .92f, .10f), Tip = V(-.62f, -.40f, .66f), Fist = V(.32f, 1.02f, .24f) },
            new(60) { Hips = V(-.02f, .77f, -.12f), Chest = V(-12, -8, 6), Head = V(-32, -4, -20), Grip = V(-.46f, .82f, .16f), Tip = V(-.50f, -.62f, .60f), Fist = V(.22f, 1.06f, .30f), Board = V(.5f, .2f, .9f) },
            new(70) { Hips = V(-.03f, .80f, -.12f), Pelvis = V(-24, 6, 0), Chest = V(-34, 12, 4), Head = V(-20, 8, -8), Fist = V(.10f, 1.18f, .28f), Board = V(.1f, .15f, 1) },
            new(77) { Hips = V(.01f, .86f, .08f), Pelvis = V(-4, 8, 0), Chest = V(12, 10, -2), Head = V(0, 6, 0), Fist = V(.02f, 1.34f, .72f), Board = V(0, .1f, 1), Grip = V(-.50f, 1.00f, -.06f), Tip = V(-.40f, .40f, .82f) },
            new(90) { Hips = V(0, .88f, .02f), Chest = V(-16, 9, 0), Fist = V(.10f, 1.26f, .48f) },
        ],
    };

    /// <summary>A hop away on all fours, or to the side it wants to go.</summary>
    public static readonly Move Spring = Draw(new("spring", 34)
    {
        Next = 28, Free = 28, Aim = 34, Turn = 8, Safe = (3, 13), Steered = true, Notes = [new(3, "leap", .6f, Rig.Hips), new(20, "land", .4f, Rig.Hips)], Way = [new(3, 0), new(11, 1.55f, 0, .34f), new(20, 2.75f, 0, 0), new(28, 2.95f)],
    }, At(0, Low, 1), At(4, Gather(0), 1), At(11, B(V(0, .66f, -.20f), V(0, 40, 0), V(0, 44, 0), V(0, 14, 0), new(V(.40f, .62f, .50f), V(.2f, -.4f, 1), V(-.1f, -1, -.3f), .9f, .1f), new(V(-.40f, .62f, .50f), V(-.2f, -.4f, 1), V(.1f, -1, -.3f), .9f, .1f), .35f, new(V(.22f, .18f, -.05f), .3f, .3f), new(V(-.22f, .12f, -.12f), -.3f, .4f)), 1), At(20, Gather(0) with { Hips = V(0, .40f, -.34f) }, 1, true), At(34, Low, 1));

    /// <summary>It has seen its prey.</summary>
    public static readonly Move Shriek = Draw(new("shriek", 58) { Free = 50, Aim = 58, Turn = 4, Notes = [new(12, "shriek", 1.2f, Rig.Head)], Steps = [new(Foot.Left, 2, 12, .22f, .16f, 14), new(Foot.Right, 8, 18, -.22f, -.20f, -34)] },
        At(0, Low), At(10, B(V(0, .70f, -.10f), V(0, 30, 0), V(0, 62, 0), V(0, 50, 0), new(V(.34f, .60f, .30f), V(.2f, -.9f, .3f), V(-1, 0, 0), .5f, .5f), new(V(-.34f, .60f, .30f), V(-.2f, -.9f, .3f), V(1, 0, 0), .5f, .5f), .1f)),
        At(18, B(V(0, .84f, -.04f), V(0, 8, 0), V(0, 20, 0), V(0, -8, 0), new(V(.62f, .92f, .10f), V(.7f, -.4f, .4f), V(-.2f, 0, 1), .8f, .1f), new(V(-.62f, .92f, .10f), V(-.7f, -.4f, .4f), V(.2f, 0, 1), .8f, .1f), 1.0f)), At(38, B(V(.02f, .82f, -.02f), V(0, 10, 0), V(5, 26, 3), V(6, -4, 10), new(V(.60f, .86f, .14f), V(.7f, -.4f, .5f), V(-.2f, 0, 1), .8f, 0), new(V(-.62f, .90f, .12f), V(-.7f, -.4f, .5f), V(.2f, 0, 1), .8f, 0), .95f)), At(58, Low));

    private static readonly Beast Asleep = Prowl.Curled(0), Pinned = B(V(0, .20f, -.14f), V(-6, 0, 0), V(8, 34, 4), V(10, -40, 12), new(V(.52f, .42f, .40f), V(.7f, .1f, .7f), V(-.3f, -.9f, .3f), .9f, -.25f), new(V(-.50f, .36f, .46f), V(-.6f, .1f, .8f), V(.3f, -.9f, .3f), .9f, -.25f), 1.0f, new(V(.20f, 0, .40f), .3f, .1f), new(V(-.17f, 0, .28f), -.3f, .3f));
    /// <summary>The sword comes down through it in its sleep.</summary>
    public static readonly Move Staked = Draw(new("staked", 84) { Notes = [new(27, "hiss", 1.2f, Rig.Head)] },
        At(0, Asleep, 1), At(26, Asleep, 1, true), At(29, Pinned, 1), At(35, Pinned with { Chest = V(4, 42, -6) * (PI / 180), Head = V(-14, -30, -16) * (PI / 180), PalmL = V(.44f, .58f, .36f), PalmR = V(-.40f, .22f, .52f) }, 1), At(42, Pinned with { Jaw = .8f }, 1), At(56, Pinned with { Hips = V(0, .19f, -.12f), Chest = V(10, 66, 4) * (PI / 180), Head = V(14, 34, 10) * (PI / 180), PalmL = V(.36f, .10f, .50f), PalmR = V(-.34f, .08f, .52f), Jaw = .4f, GripL = -.15f, GripR = -.15f }, 1), At(84, Pinned with { Hips = V(0, .18f, -.10f), Chest = V(12, 78, 6) * (PI / 180), Head = V(16, 60, 12) * (PI / 180), PalmL = V(.34f, .06f, .56f), PalmR = V(-.32f, .06f, .58f), Jaw = .3f, GripL = -.20f, GripR = -.20f }, 1));

    private static Move Draw(Move move, params Take.Shot[] shots) { Take.All[move.Name] = new(shots); return move; }

    // The shared stances describe the same bent body, so that a blow throws it from where it stood.
    private static readonly Pose Bent = Stances.Stand with
    {
        Hips = V(0, .80f, -.06f), Pelvis = V(0, .22f, 0), Chest = V(.05f, .72f, 0), Head = V(0, .16f, 0), Grip = V(-.40f, .72f, .36f), Fist = V(.40f, .76f, .38f),
    };

    public static readonly Kind Kind = new("strigoi")
    {
        Undead = true,
        Health = 84, Stance = 40, StanceBack = 12, Weight = 1, Skin = Stuff.Flesh, CanGuard = false, ParryFor = 0, BrokenFor = 130, Walk = 1.9f, Run = 4.4f, Sprint = 7.4f, Turning = 11, Arms = 1.17f,
        Stand = Bent, Calm = Bent, Dash = Bent, Guard = Bent, Weapon = ClawR, Bind = Frame.Strigoi.Bind, Feet = (V(.20f, .10f, 14), V(-.20f, -.22f, -30)), CalmFeet = (V(.15f, .08f, 14), V(-.16f, -.12f, -22)),
        Drive = (self, world, will) => Prowl.Of(self).Drive(self, world), Shape = (self, world, bones) => Prowl.Of(self).Shape(self, world, bones),
        Moves = Kind.Book(Rake, Rake2, Pounce, Slam, Seize with { Pair = new(Bite, Bitten, .66f, 27, 30) { Loose = 80 } }, Spring, Shriek),
        Openers = new Dictionary<(Act, When), string> { [(Act.Light, When.Stand)] = "rake", [(Act.Heavy, When.Stand)] = "pounce", [(Act.SpecialA, When.Stand)] = "seize", [(Act.Dodge, When.Stand)] = "spring", [(Act.Taunt, When.Stand)] = "shriek" },
    };
}
