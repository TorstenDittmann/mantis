using System.Numerics;
using static System.MathF;

namespace MantisProject;

/// <summary>A body thrown out of balance: how it bends, where it stumbles and how it catches itself. It answers to any direction.</summary>
/// <param name="Push">Where the blow pushes, in the body's own frame.</param>
/// <param name="Side">How much the blade travelled to the body's left.</param>
/// <param name="Open">The blade was beaten aside, so the sword arm flies up and back.</param>
internal struct Reel(Heft heft, Vector3 push, float side, bool open)
{
    public float At;
    public readonly int Length => heft switch { Heft.Fell => 62, Heft.Heavy => open ? 50 : 42, _ => 23 };
    public readonly bool Heavy => heft >= Heft.Heavy;
    public readonly bool Done => At >= Length;
    private readonly float Far => heft switch { Heft.Fell => 1.9f, Heft.Heavy => open ? .75f : 1.05f, _ => .42f };

    public readonly Vector3 Travel(float t) { float u = Math.Clamp(t / (Length * .72f), 0, 1); return push * (Far * (1 - (1 - u) * (1 - u) * (1 - u))); }

    /// <summary>The stumble: first the foot on the side the body falls to, then the other one after it.</summary>
    public readonly Step[] Steps()
    {
        Foot first = push.X > .55f ? Foot.Left : Foot.Right, second = first == Foot.Left ? Foot.Right : Foot.Left; float lead = heft >= Heft.Heavy ? .20f : .12f; var ahead = push * lead;
        Step One(Foot foot, float lift, float land, float share) => new(foot, lift, land, (foot == Foot.Left ? .15f : -.17f) + ahead.X * share, (foot == Foot.Left ? .15f : -.22f) + ahead.Z * share, foot == Foot.Left ? 8 : -42, .05f);
        return heft >= Heft.Heavy
            ? [One(first, 0, 8, 1.3f), One(second, 8, 16, 1), One(first, 17, 26, .5f), One(second, 27, 36, 0)]
            : [One(first, 0, 8, 1), One(second, 9, 18, 0)];
    }

    public readonly Pose On(in Pose stand, float t)
    {
        float hard = heft switch { Heft.Fell => 1.35f, Heft.Heavy => 1, _ => .55f }, u = t / Length;
        float hit = Turn.Smooth(t / 4) * (1 - Turn.Smooth(.18f, .95f, u)), late = Turn.Smooth(t / 9) * (1 - Turn.Smooth(.35f, 1, u)), sway = Sin(Math.Clamp(u, 0, 1) * Tau * 1.1f) * (1 - u);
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
        return pose;
    }

    /// <summary>Bent over the own sword and fighting for breath, open to anything.</summary>
    public readonly Pose Broken(Kind kind, float t, int most)
    {
        float down = Turn.Smooth(t / 16), up = Turn.Smooth(most - 22, most, t), heave = Sin(t * .115f);
        var stoop = kind.Stand with
        {
            Hips = new(-.03f, .735f + .010f * heave, -.06f), Pelvis = new(-.30f, .30f, 0), Chest = new(-.22f + .03f * Sin(t * .05f), .86f - .05f * heave, .14f), Head = new(-.10f, 1.00f - .06f * heave, .08f),
            Grip = new(-.27f, .74f + .008f * heave, .44f), Blade = Pose.Edge(new(-.16f, -.80f, .58f), new(0, -.5f, -.8f)), Fist = new(.20f, .66f + .010f * heave, .36f), Board = Pose.Face(new(.75f, -.35f, .55f), Vector3.UnitY)
        };
        return Pose.Lerp(On(kind.Stand, t), stoop, down * (1 - up));
    }

    /// <summary>Down on the right knee, leaning on the sword.</summary>
    public static Pose Kneeling(Kind kind, float seconds)
    {
        float breath = Sin(seconds * 2.1f);
        return kind.Stand with
        {
            Hips = new(-.02f, .50f, -.12f), Pelvis = new(-.10f, .14f, 0), Chest = new(-.08f, .46f - .03f * breath, .05f), Head = new(0, .62f - .03f * breath, .03f),
            Grip = new(-.20f, .84f + .004f * breath, .42f), Blade = Pose.Edge(new(.02f, -1, .08f), new(0, 0, -1)), Fist = new(.18f, .62f, .40f), Board = Pose.Face(new(.8f, .1f, .5f), Vector3.UnitY)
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
