using System.Numerics;
using static System.MathF;

namespace MantisProject;

/// <summary>A body thrown out of balance: how it bends, where it stumbles and how it catches itself. It answers to any direction.</summary>
/// <param name="Push">Where the blow pushes, in the body's own frame.</param>
/// <param name="Side">How much the blade travelled to the body's left.</param>
/// <param name="Open">The blade was beaten aside, so the sword arm flies up and back.</param>
/// <param name="Far">How far it is thrown, times the usual.</param>
internal struct Reel(Heft heft, Vector3 push, float side, bool open, float far = 1)
{
    public float At;
    public readonly int Length => heft switch { Heft.Fell => 62, Heft.Heavy => open ? 50 : 42 + (int)(6 * (far - 1)), _ => 23 + (int)(12 * (far - 1)) };
    public readonly bool Heavy => heft >= Heft.Heavy;
    public readonly bool Done => At >= Length;
    private readonly float Far => far * heft switch { Heft.Fell => 1.9f, Heft.Heavy => open ? .75f : 1.05f, _ => .42f };

    public readonly Vector3 Travel(float t) { float u = Math.Clamp(t / (Length * .72f), 0, 1); return push * (Far * (1 - (1 - u) * (1 - u) * (1 - u))); }

    /// <summary>The stumble: first the foot on the side the body falls to, then the other one after it.</summary>
    public readonly Step[] Steps()
    {
        Foot first = push.X > .55f ? Foot.Left : Foot.Right, second = first == Foot.Left ? Foot.Right : Foot.Left; float lead = (heft >= Heft.Heavy ? .20f : .12f) * Sqrt(far); var ahead = push * lead;
        Step One(Foot foot, float lift, float land, float share) => new(foot, lift, land, (foot == Foot.Left ? .15f : -.17f) + ahead.X * share, (foot == Foot.Left ? .15f : -.22f) + ahead.Z * share, foot == Foot.Left ? 8 : -42, .05f);
        return heft >= Heft.Heavy
            ? [One(first, 0, 8, 1.3f), One(second, 8, 16, 1), One(first, 17, 26, .5f), One(second, 27, 36, 0)]
            : [One(first, 0, 8, 1), One(second, 9, 18, 0)];
    }

    public readonly Pose On(Kind kind, float t)
    {
        var stand = kind.Stand;
        float hard = heft switch { Heft.Fell => 1.35f, Heft.Heavy => 1, _ => .55f * Sqrt(Min(2.4f, Max(1, far))) } * Min(1.55f, Sqrt(Max(1, far))), u = t / Length;
        float hit = Turn.Smooth(t / 4) * (1 - Turn.Smooth(.30f, 1, u)), late = Turn.Smooth(t / 9) * (1 - Turn.Smooth(.35f, 1, u)), sway = Sin(Math.Clamp(u, 0, 1) * Tau * 1.1f) * (1 - u);
        var lean = new Vector3(Math.Clamp(side, -1, 1) * .55f * hit, push.Z * .48f * hit + .22f * late * hard, -push.X * .42f * hit + .10f * sway) * hard;
        var pose = stand.Lean(push * (.09f * hard * hit) - Vector3.UnitY * (.055f * hard * late), lean, .75f);
        pose.Head += new Vector3(lean.X * .3f, push.Z * .30f * hit * hard + .25f * late * hard, 0);
        // The arms go out to find the balance.
        pose.Grip += new Vector3(-.10f, .05f, -.06f) * (hit * hard) + new Vector3(-.06f, -.10f, .02f) * (late * hard); pose.Fist += new Vector3(.12f, .02f, -.08f) * (hit * hard) + new Vector3(.05f, -.12f, -.02f) * (late * hard);
        if (open)
        {
            float fling = Turn.Smooth(t / 5) * (1 - Turn.Smooth(.36f, .92f, u));
            pose.Grip = Vector3.Lerp(pose.Grip, new(-.56f, 1.60f, -.22f), fling); pose.Blade = Quaternion.Slerp(pose.Blade, Pose.Edge(new(-.35f, .62f, -.70f), new(.5f, .2f, .5f)), fling);
            pose.Chest += new Vector3(-.40f, -.28f, .10f) * fling; pose.Fist = Vector3.Lerp(pose.Fist, new(.42f, 1.02f, .10f), fling * .8f);
        }
        // A two-handed sword gives less freedom to throw out the sword arm for balance.
        return kind.Paired && kind.Span < 0 ? Pose.Lerp(stand, pose, .25f) : pose;
    }

    /// <summary>Bent over the own sword and fighting for breath, open to anything.</summary>
    public readonly Pose Broken(Kind kind, float t, int most)
    {
        float down = Turn.Smooth(t / 16), up = Turn.Smooth(most - 22, most, t), heave = Sin(t * .115f);
        var stoop = kind.Stand with
        {
            Hips = new(-.03f, .735f + .010f * heave, -.06f), Pelvis = new(-.30f, .30f, 0), Chest = new(-.22f + .03f * Sin(t * .05f), .86f - .05f * heave, .14f), Head = new(-.10f, 1.00f - .06f * heave, .08f),
            Grip = new(-.32f, .79f + .008f * heave, .50f), Blade = Pose.Edge(new(-.16f, -.76f, .63f), new(0, -.5f, -.8f)), Fist = new(.20f, .66f + .010f * heave, .36f), Board = Pose.Face(new(.75f, -.35f, .55f), Vector3.UnitY)
        };
        // A pole stays across the body. Tipping it like a sword would bury the spike and pull the upper hand off the shaft.
        if (kind.Paired && kind.Span > 0)
        {
            stoop.Grip = new(-.31f, .84f + .008f * heave, .30f);
            stoop.Blade = Pose.Edge(new(.78f, -.30f, .55f), -Vector3.UnitY);
        }
        else if (kind.Weapon.To.Z > 1)
        {
            stoop.Grip = new(-.24f, .85f + .008f * heave, .57f);
            stoop.Blade = Pose.Edge(new(-.16f, -.56f, .81f), -Vector3.UnitY);
        }
        float weight = down * (1 - up);
        var pose = Pose.Lerp(On(kind, t), stoop, weight);
        // A hand kept behind the back swings around the outside of the hip.
        if (!kind.Paired && kind.Stand.Fist.Z < 0) pose.Fist.X += .32f * (4 * weight * (1 - weight));
        return pose;
    }

    /// <summary>Down on the right knee, leaning on the sword.</summary>
    public static Pose Kneeling(Kind kind, float seconds)
    {
        float breath = Sin(seconds * 2.1f);
        return kind.Stand with
        {
            Hips = new(-.02f, .50f, -.12f), Pelvis = new(-.10f, .14f, 0), Chest = new(-.08f, .46f - .03f * breath, .05f), Head = new(0, .62f - .03f * breath, .03f),
            Grip = new(-.22f, .93f + .004f * breath, .51f), Blade = Pose.Edge(new(.12f, -.79f, .60f), new(0, 0, -1)), Fist = new(.18f, .62f, .40f), Board = Pose.Face(new(.8f, .1f, .5f), Vector3.UnitY)
        };
    }

    public static Pose InAir(Kind kind, in Pose stand, float speed)
    {
        float fall = Math.Clamp(-speed / 7, 0, 1);
        return stand with
        {
            Hips = new(0, .93f, 0), Pelvis = new(-.1f, .10f, 0), Chest = new(-.15f, .12f + .15f * fall, 0),
            Grip = Vector3.Lerp(stand.Grip, new(-.62f, 1.26f, .02f), fall), Blade = Quaternion.Slerp(stand.Blade, Pose.Edge(new(-.62f, .35f, -.7f), -Vector3.UnitY), fall), Fist = Vector3.Lerp(stand.Fist, new(.55f, 1.25f, .22f), fall), Board = Quaternion.Slerp(stand.Board, Pose.Face(new(.8f, -.2f, .5f), Vector3.UnitY), fall)
        };
    }
}

/// <summary>The two ways to get up: from the back and from the front. The body stands where the feet of the move are.</summary>
internal static class Rises
{
    private static Vector3 V(float x, float y, float z) => new(x, y, z);
    /// <summary>How far the hips lie behind the place where the body will stand.</summary>
    public const float Behind = .32f;
    public static Vector3 Foot(bool faceUp, int foot) => faceUp ? V(foot == 0 ? .15f : -.16f, 0, .44f) : V(foot == 0 ? .13f : -.14f, 0, -1.08f);

    public static readonly Move Back = new("rise_back", 58)
    {
        Aim = 58, Turn = 2, Safe = (0, 40), Next = 44, Free = 46, Steps = [new(MantisProject.Foot.Left, 7, 17, .15f, .15f, 8, .06f), new(MantisProject.Foot.Right, 16, 27, -.17f, -.24f, -38, .07f)],
        Keys =
        [
            new(0) { Hips = V(0, .125f, -.32f), Pelvis = V(0, -84, 0), Chest = V(0, -80, 0), Head = V(0, -66, 0), Grip = V(-.46f, .14f, -.30f), Tip = V(-.25f, .10f, .96f), Fist = V(.40f, .16f, -.32f), Board = V(.35f, .9f, .1f) },
            new(12) { Hips = V(.02f, .150f, -.27f), Pelvis = V(4, -48, 0), Chest = V(10, -26, 5), Head = V(4, -4, 0), Grip = V(-.36f, .34f, .10f), Tip = V(-.10f, .10f, 1), Fist = V(.38f, .24f, -.34f), Board = V(.8f, .5f, .2f) },
            new(24) { Hips = V(.03f, .350f, -.10f), Pelvis = V(6, 12, 0), Chest = V(12, 48, 2), Head = V(4, 34, 0), Grip = V(-.24f, .56f, .40f), Tip = V(-.10f, -.80f, .58f), Fist = V(.26f, .48f, .30f), Board = V(.8f, .1f, .55f) },
            new(37) { Hips = V(.01f, .640f, -.03f), Pelvis = V(0, 24, 0), Chest = V(2, 50, 0), Head = V(0, 34, 0), Grip = V(-.27f, .78f, .42f), Tip = V(-.10f, -.55f, .84f), Fist = V(.24f, .74f, .36f), Board = V(.7f, .0f, .7f) },
        ],
    };

    public static readonly Move Front = new("rise_front", 60)
    {
        Aim = 60, Turn = 2, Safe = (0, 42), Next = 46, Free = 48, Steps = [new(MantisProject.Foot.Left, 9, 22, .15f, .15f, 8, .08f), new(MantisProject.Foot.Right, 23, 35, -.17f, -.24f, -38, .07f)],
        Keys =
        [
            new(0) { Hips = V(0, .135f, -.32f), Pelvis = V(0, 86, 0), Chest = V(0, 84, 0), Head = V(0, 58, 0), Grip = V(-.40f, .12f, .12f), Tip = V(.10f, .04f, 1), Fist = V(.34f, .14f, .10f), Board = V(.5f, .8f, .2f) },
            new(12) { Hips = V(0, .330f, -.44f), Pelvis = V(0, 66, 0), Chest = V(0, 50, 0), Head = V(0, 16, 0), Grip = V(-.36f, .16f, .18f), Tip = V(.10f, .04f, 1), Fist = V(.34f, .18f, .16f), Board = V(.8f, .4f, .3f) },
            new(24) { Hips = V(.01f, .470f, -.24f), Pelvis = V(4, 34, 0), Chest = V(8, 58, 0), Head = V(0, 30, 0), Grip = V(-.28f, .42f, .36f), Tip = V(-.05f, -.45f, .88f), Fist = V(.26f, .42f, .32f), Board = V(.8f, .1f, .55f) },
            new(38) { Hips = V(.01f, .660f, -.04f), Pelvis = V(0, 24, 0), Chest = V(2, 48, 0), Head = V(0, 32, 0), Grip = V(-.27f, .80f, .42f), Tip = V(-.10f, -.45f, .88f), Fist = V(.24f, .76f, .36f), Board = V(.7f, .0f, .7f) },
        ],
    };
}
