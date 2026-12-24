using System.Numerics;
using static System.MathF;

namespace MantisProject;

/// <summary>What the hunter does with its whole body, drawn as a few poses in time.</summary>
internal static class Moves
{
    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    private readonly record struct Arm(Vector3 At, Vector3 Fingers, Vector3 Palm, float Elbow = .5f, float Grip = 0);
    private static Beast B(Vector3 hips, Vector3 pelvis, Vector3 chest, Vector3 head, Arm left, Arm right, float jaw, Sole? soleL = null, Sole? soleR = null) => new()
    {
        Hips = hips, Pelvis = pelvis * (PI / 180), Chest = chest * (PI / 180), Head = head * (PI / 180), PalmL = left.At, PalmR = right.At,
        HandL = Beast.Hand(left.Fingers, left.Palm, true), HandR = Beast.Hand(right.Fingers, right.Palm, false),
        ElbowL = left.Elbow, ElbowR = right.Elbow, GripL = left.Grip, GripR = right.Grip, Jaw = jaw,
        SoleL = soleL ?? new(V(.20f, 0, .12f), .2f, .1f), SoleR = soleR ?? new(V(-.20f, 0, -.22f), -.4f, .3f),
    };
    private static Take.Shot At(float at, Beast body, float air = 0, bool still = false) => new(at, body, air, still);

    private static readonly Beast Low = Gait.Fours(0, default, 0, 0, false);
    private static Beast Gather(float shiver) => B(V(shiver, .36f, -.42f), V(0, 48, 0), V(0, 66, 0), V(0, -4, 0), new(V(.33f, .055f, .34f), V(.3f, -.05f, 1), -Vector3.UnitY, 1.1f, .15f),
        new(V(-.33f, .055f, .34f), V(-.3f, -.05f, 1), -Vector3.UnitY, 1.1f, .15f), .35f, new(V(.24f, 0, -.44f), .4f, .7f), new(V(-.24f, 0, -.40f), -.4f, .7f));

    // Reared up with one arm far back and the other reaching.
    private static readonly Beast Rear = B(V(-.04f, .85f, -.14f), V(-30, 10, 0), V(-58, 18, 9), V(-4, 6, -10), new(V(.24f, 1.22f, .52f), V(.05f, .25f, 1), V(-.4f, -1, .1f), .6f, .1f), new(V(-.62f, 1.64f, -.26f), V(-.35f, .92f, -.10f), V(.25f, -.1f, .95f), 1.1f, .35f), .55f);
    private static readonly Beast Strike = B(V(0, .78f, .12f), V(-6, 22, 0), V(-6, 38, 0), V(0, 14, 0), new(V(.42f, .98f, .22f), V(.4f, -.3f, .8f), V(-.4f, -1, 0), .7f, .2f), new(V(-.26f, 1.36f, .74f), V(.18f, .20f, 1), V(.65f, -.75f, 0), .8f, .30f), .50f);
    private static readonly Beast Tear = B(V(.03f, .71f, .16f), V(20, 30, 0), V(38, 50, -7), V(2, 22, 0), new(V(.50f, .86f, -.10f), V(.5f, -.6f, .2f), V(-.4f, -.6f, .5f), .8f, .2f), new(V(.28f, .82f, .56f), V(.75f, -.45f, .50f), V(.35f, -.2f, -.9f), .6f, .45f), .40f);
    /// <summary>One blow against a door, 68 ticks from one to the next. It lands at tick 40.</summary>
    public static readonly Take Blow = new(At(0, Tear, 1), At(20, Rear, 1), At(34, Rear with { Hips = V(-.05f, .87f, -.18f), Jaw = .65f }, 1, true), At(40, Strike, 1), At(46, Tear, 1), At(68, Tear, 1));

    private static readonly Beast Wide = B(V(0, .90f, -.16f), V(0, -4, 0), V(0, -12, 0), V(0, 4, 0), new(V(.74f, 1.46f, .12f), V(.75f, .55f, .30f), V(-.2f, -.2f, 1), .95f, .2f), new(V(-.74f, 1.46f, .12f), V(-.75f, .55f, .30f), V(.2f, -.2f, 1), .95f, .2f), .80f);
    private static readonly Beast Hug = B(V(0, .84f, .16f), V(0, 14, 0), V(0, 24, 0), V(24, 34, 16), new(V(.13f, 1.28f, .62f), V(-.85f, -.1f, .35f), V(-.3f, -.1f, -1), .75f, .55f), new(V(-.14f, 1.10f, .60f), V(.85f, .1f, .35f), V(.3f, -.1f, -1), .75f, .55f), .80f);
    /// <summary>Arms wide like a cross, and then they close.</summary>
    public static readonly Take Seize = new(At(0, Low, 1), At(9, Wide with { Jaw = .95f }, 1, true),
        At(17, B(V(0, .82f, .10f), V(0, 18, 0), V(0, 32, 0), V(0, 12, 0), new(V(.44f, 1.28f, .66f), V(.1f, .1f, 1), V(-1, -.1f, 0), .9f, .2f), new(V(-.44f, 1.22f, .66f), V(-.1f, .1f, 1), V(1, -.1f, 0), .9f, .2f), 1.0f), 1), At(24, Hug with { Head = V(0, .3f, 0) }, 1));

    /// <summary>It holds its prey before its face, and then it bites.</summary>
    public static readonly Take Bite = new(At(0, Hug with { Head = V(0, .2f, 0) }, 1), At(26, Hug with { Head = V(.10f, .05f, .30f), Jaw = .5f }, 1, true), At(58, Hug with { Head = V(-.12f, .02f, -.25f), Jaw = 1.0f }, 1, true),
        At(66, Hug with { Hips = V(0, .83f, .24f), Head = V(.1f, .45f, .10f), Jaw = 1.1f }, 1), At(150, Hug with { Hips = V(0, .80f, .22f), Head = V(.1f, .6f, .10f), Jaw = .4f }, 1));

    /// <summary>It has found somebody.</summary>
    public static readonly Take Shriek = new(At(0, Low, 1), At(10, B(V(0, .70f, -.10f), V(0, 30, 0), V(0, 62, 0), V(0, 50, 0), new(V(.34f, .60f, .30f), V(.2f, -.9f, .3f), V(-1, 0, 0), .5f, .5f), new(V(-.34f, .60f, .30f), V(-.2f, -.9f, .3f), V(1, 0, 0), .5f, .5f), .1f), 1),
        At(18, B(V(0, .84f, -.04f), V(0, 8, 0), V(0, 20, 0), V(0, -8, 0), new(V(.62f, .92f, .10f), V(.7f, -.4f, .4f), V(-.2f, 0, 1), .8f, .1f), new(V(-.62f, .92f, .10f), V(-.7f, -.4f, .4f), V(.2f, 0, 1), .8f, .1f), 1.0f), 1),
        At(38, B(V(.02f, .82f, -.02f), V(0, 10, 0), V(5, 26, 3), V(6, -4, 10), new(V(.60f, .86f, .14f), V(.7f, -.4f, .5f), V(-.2f, 0, 1), .8f, 0), new(V(-.62f, .90f, .12f), V(-.7f, -.4f, .5f), V(.2f, 0, 1), .8f, 0), .95f), 1), At(56, Low, 1));

    /// <summary>A blow in the face throws it back, and it needs a while to find its limbs.</summary>
    public static readonly Take Reel = new(At(0, Hug, 1), At(7, B(V(0, .82f, -.16f), V(-6, -16, 0), V(-14, -30, 6), V(-6, -20, 8), new(V(.62f, 1.30f, .34f), V(.5f, .5f, .7f), V(-.5f, -.5f, .4f), .9f, .1f), new(V(-.56f, 1.42f, .26f), V(-.5f, .5f, .7f), V(.5f, -.5f, .4f), .9f, .1f), .9f, new(V(.20f, .10f, .10f), .2f, .3f), new(V(-.20f, .04f, -.20f), -.3f, .6f)), 1),
        At(22, Gather(0) with { Hips = V(0, .40f, -.30f) }, 1), At(48, Gather(0) with { Head = V(.4f, .9f, .3f), PalmR = V(-.08f, .52f, .46f), HandR = Beast.Hand(V(.3f, .9f, .1f), V(0, .1f, -1), false) }, 1), At(120, Gather(.01f) with { Head = V(-.3f, .8f, -.3f), PalmR = V(-.05f, .50f, .47f), HandR = Beast.Hand(V(.3f, .9f, .1f), V(0, .1f, -1), false) }, 1),
        At(200, Gather(-.01f) with { Head = V(.2f, .3f, .2f) }, 1), At(260, Low, 1));

    private static readonly Beast Down = B(V(0, .20f, -.14f), V(-6, 0, 0), V(8, 34, 4), V(10, -40, 12), new(V(.52f, .42f, .40f), V(.7f, .1f, .7f), V(-.3f, -.9f, .3f), .9f, -.25f), new(V(-.50f, .36f, .46f), V(-.6f, .1f, .8f), V(.3f, -.9f, .3f), .9f, -.25f), 1.0f, new(V(.20f, 0, .40f), .3f, .1f), new(V(-.17f, 0, .28f), -.3f, .3f));
    /// <summary>Under the chandelier: it writhes, and it goes on for 95 ticks at a time.</summary>
    public static readonly Take Writhe = new(At(0, Down, 1), At(20, Down with { Chest = V(4, 42, -6) * (PI / 180), Head = V(-14, -30, -16) * (PI / 180), PalmL = V(.44f, .58f, .36f), PalmR = V(-.40f, .22f, .52f), Jaw = .5f }, 1),
        At(45, Down with { Hips = V(0, .19f, -.12f), Chest = V(10, 58, 4) * (PI / 180), Head = V(14, 24, 10) * (PI / 180), PalmL = V(.36f, .10f, .50f), PalmR = V(-.34f, .08f, .52f), Jaw = .4f }, 1), At(66, Down with { Head = V(-20, -44, 8) * (PI / 180), Jaw = 1.1f }, 1), At(95, Down, 1));

    /// <summary>The first sunlight. It tears its arms before its face and folds up.</summary>
    public static readonly Take Burn = new(At(0, Low, 1), At(12, Rear with { Hips = V(0, .84f, -.2f), PalmL = V(.10f, 1.62f, .34f), PalmR = V(-.12f, 1.58f, .36f), Head = V(.3f, -.3f, .2f), Jaw = 1.1f }, 1), At(40, Rear with { Hips = V(0, .74f, -.28f), PalmL = V(.06f, 1.36f, .36f), PalmR = V(-.10f, 1.34f, .38f), Chest = V(0, .5f, 0), Head = V(.4f, .5f, .3f), Jaw = .9f }, 1), At(62, Low, 1));
}
