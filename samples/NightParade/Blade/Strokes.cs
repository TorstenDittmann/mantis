using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>Where the sword is, in metres right of, above and ahead of the eyes: the right hand on its grip, where it points, and where its edge looks.</summary>
internal readonly record struct Carry(Vector3 Hilt, Vector3 Point, Vector3 Edge)
{
    /// <summary>From one to the other, with directions that stay directions.</summary>
    public static Carry Between(in Carry a, in Carry b, float t) => Upright(new(Mix(a.Hilt, b.Hilt, t), Mix(a.Point, b.Point, t), Mix(a.Edge, b.Edge, t)));
    /// <summary>The edge stands square to the blade.</summary>
    public static Carry Upright(in Carry c)
    {
        var point = Unit(c.Point); var edge = c.Edge - Scale(point, Dot(c.Edge, point));
        return new(c.Hilt, point, Length(edge) > .02f ? Unit(edge) : Unit(Cross(point, new(0, 1, .01f))));
    }
}

/// <summary>
/// The movements of the sword, in plain arithmetic, because the sword in the picture is the one that cuts. A stroke is a curve through five poses:
/// drawn back, halfway out, in front of you, through, and where its weight ends.
/// </summary>
internal static class Strokes
{
    /// <summary>From the right hand to the point.</summary>
    public const float Long = .863f;
    /// <summary>How much of the blade is in a body that it sticks in.</summary>
    public const float Deep = .24f;
    /// <summary>Ticks in which the weight runs out after a cut.</summary>
    public const int After = 6;

    private static Carry Pose(float hx, float hy, float hz, float px, float py, float pz, float ex, float ey, float ez) => Carry.Upright(new(new(hx, hy, hz), new(px, py, pz), new(ex, ey, ez)));
    public static readonly Carry
        Ready = Pose(.17f, -.19f, .47f, -.20f, .76f, .62f, -.62f, -.45f, .55f),
        Low = Pose(.30f, -.62f, .30f, .1f, -.45f, .88f, 0, -.9f, -.45f),
        Guard = Pose(.24f, -.10f, .42f, -.93f, .36f, .10f, .1f, .35f, .93f),
        Reel = Pose(.34f, -.40f, .30f, .55f, -.15f, .80f, 0, -1, 0),
        Seated = Pose(.20f, -.28f, .30f, -.15f, .25f, .95f, 0, -1, .2f),
        // In the litter, before it has found you: low across your knees.
        Lap = Pose(.30f, -.50f, .34f, -.70f, .13f, .66f, 0, -1, .2f),
        Held = Pose(.30f, -.20f, .30f, -.2f, .5f, .8f, 0, -.8f, .6f),
        Stab = Pose(.10f, -.12f, .70f, 0, .2f, 1, 0, -1, .2f),
        Down = Pose(.45f, -.45f, .40f, 1, -.1f, .3f, 0, 0, 1),
        // What a blow does to a guard, for one tick. A parry throws it aside, a block pushes it back.
        Parry = new(new(-.035f, .035f, .030f), new(.10f, .16f, .10f), default),
        Block = new(new(.012f, -.018f, -.050f), new(.02f, -.08f, -.10f), default);

    /// <summary>The steel is raised beside the head, and thrown down to the side, so that the blood leaves it.</summary>
    private static readonly Carry Raised = Pose(.20f, -.06f, .40f, .30f, .90f, .16f, .75f, -.30f, .30f), Thrown = Pose(.10f, -.15f, .50f, .86f, -.30f, .40f, -.10f, -.70f, -.70f);
    /// <summary>Ticks of that movement: up, down, and how long it stands.</summary>
    public const int Lift = 20, Snap = 5, Stands = 34;
    /// <summary>The sword at one tick of it.</summary>
    public static Carry Flick(in Carry from, int tick)
    {
        if (tick <= Lift) { float t = tick / (float)Lift; t = t * t * (3 - 2 * t); return Carry.Between(from, Raised, t); }
        float u = MathF.Min(1, (tick - Lift) / (float)Snap), after = MathF.Max(0, tick - Lift - Snap); var c = Carry.Between(Raised, Thrown, u * u);
        // It stops hard, and swings back a little.
        float back = after * MathF.Max(0, 1 - after / 14) * .010f; return Carry.Upright(c with { Point = c.Point + new Vector3(-.4f * back, 1.6f * back, 0), Hilt = c.Hilt + new Vector3(0, .25f * back, 0) });
    }

    // The scabbard at the left hip: its mouth, the way into it, and the sword with its edge up as it finds the mouth and as it is home.
    private static readonly Vector3 Mouth = new(-.17f, -.36f, .24f), Into = Unit(new(-.80f, -.34f, -.50f));
    private static readonly Carry Finds = Carry.Upright(new(Mouth - Scale(Into, .80f), Into, new(0, 1, 0)));
    /// <summary>The sword in its scabbard.</summary>
    public static readonly Carry Home = Carry.Upright(new(Mouth - Scale(Into, .06f), Into, new(0, 1, 0)));
    /// <summary>Ticks until the point has found the scabbard, until the quick part of the way in is done, and until the guard touches the mouth.</summary>
    public const int Seeks = 26, Slides = 38, Clicks = 62;
    /// <summary>The sword at one tick of being put away: quick at first, and slow over the last hand's width.</summary>
    public static Carry Put(in Carry from, int tick)
    {
        if (tick <= Seeks) { float t = tick / (float)Seeks; t = t * t * (3 - 2 * t); var c = Carry.Between(from, Finds, t); return c with { Hilt = c.Hilt + new Vector3(0, .10f * t * (1 - t), .16f * t * (1 - t)) }; }
        float u = tick <= Slides ? .62f * Smooth((tick - Seeks) / (float)(Slides - Seeks)) : .62f + .38f * Smooth(MathF.Min(1, (tick - Slides) / (float)(Clicks - Slides)));
        return Finds with { Hilt = Mix(Finds.Hilt, Home.Hilt, u) };
        static float Smooth(float t) => t * t * (3 - 2 * t);
    }

    private static readonly float[] Times = [0, .3f, .55f, 1, 1.5f];
    private static readonly Carry[] FromRight =
    [
        Pose(.31f, -.08f, .30f, .46f, .82f, -.30f, -.15f, .40f, .90f), Pose(.31f, -.17f, .45f, .58f, .62f, .52f, -.60f, -.05f, .80f), Pose(.18f, -.29f, .57f, -.20f, .37f, .91f, -.94f, -.33f, .1f), Pose(-.18f, -.27f, .50f, -.90f, -.10f, .42f, -.42f, -.35f, -.84f), Pose(-.22f, -.29f, .43f, -.98f, -.16f, -.02f, .05f, -.4f, -.9f)
    ];
    private static readonly Carry[] FromLeft =
    [
        Pose(-.17f, -.13f, .33f, -.52f, .82f, -.22f, .15f, .35f, .92f), Pose(-.12f, -.18f, .46f, -.58f, .62f, .52f, .60f, -.05f, .80f), Pose(-.04f, -.29f, .57f, .10f, .37f, .92f, .94f, -.33f, .1f), Pose(.28f, -.27f, .48f, .90f, -.10f, .42f, .42f, -.35f, -.84f), Pose(.32f, -.29f, .41f, .98f, -.16f, -.02f, -.05f, -.4f, -.9f)
    ];
    private static readonly Carry[] FromAbove =
    [
        Pose(.05f, .26f, .12f, .08f, .60f, -.80f, 0, .8f, .6f), Pose(.05f, .20f, .42f, .05f, .93f, .36f, 0, -.36f, .93f), Pose(.04f, -.12f, .58f, 0, .42f, .91f, 0, -.91f, .42f),
        Pose(.03f, -.32f, .52f, -.05f, -.14f, .99f, 0, -.99f, -.14f), Pose(.03f, -.35f, .47f, -.06f, -.24f, .97f, 0, -.97f, -.24f)
    ];
    private static readonly Carry[] Forward =
    [
        Pose(.32f, -.24f, .14f, -.24f, .22f, 1, 0, -1, .2f), Pose(.28f, -.25f, .40f, -.25f, .25f, 1, 0, -1, .2f), Pose(.20f, -.23f, .70f, -.27f, .30f, 1, 0, -1, .2f),
        Pose(.17f, -.22f, .78f, -.26f, .30f, 1, 0, -1, .2f), Pose(.20f, -.24f, .67f, -.25f, .32f, 1, 0, -1, .2f)
    ];
    private static Carry[] Of(Way way) => way switch { Way.Right => FromRight, Way.Left => FromLeft, Way.Down => FromAbove, _ => Forward };

    /// <summary>Draw back from wherever the sword is. A heavy blow is held, and goes back a little further the longer it is.</summary>
    public static Carry Wind(Way way, in Carry from, float t, float heavy)
    {
        t = MathF.Min(1, t); t = 1 - (1 - t) * (1 - t);
        var back = Of(way)[0]; var c = Carry.Between(from, back, t);
        // Not a straight line: the hands rise over the chest.
        return c with { Hilt = c.Hilt + new Vector3(0, .05f * t * (1 - t) * 4, 0) + Scale(way == Way.Thrust ? new(.02f, 0, -.05f) : new(way == Way.Left ? -.03f : .03f, .03f, -.04f), heavy) };
    }

    /// <summary>The blade that turned a blow away goes on: up, back over the head, and round to where the cut begins. See Round.cs.</summary>
    public static Carry Over(Way way, in Carry from, float t)
    {
        t = MathF.Min(1, t); var top = way == Way.Left ? HighLeft : HighRight; var back = Of(way)[0];
        // It is quick from the start, because the blow that it met pushes it.
        t = 1 - (1 - t) * (1 - t) * .8f - .2f * (1 - t); float u = 1 - t;
        return Carry.Upright(new(Scale(from.Hilt, u * u) + Scale(top.Hilt, 2 * u * t) + Scale(back.Hilt, t * t), Scale(from.Point, u * u) + Scale(top.Point, 2 * u * t) + Scale(back.Point, t * t), Scale(from.Edge, u * u) + Scale(top.Edge, 2 * u * t) + Scale(back.Edge, t * t)));
    }
    private static readonly Carry HighRight = Pose(.06f, .22f, .34f, -.45f, .75f, -.55f, 0, .6f, .8f), HighLeft = Pose(.02f, .20f, .36f, .10f, .95f, -.20f, 0, .3f, .95f);

    /// <summary>A cut from 0 to 1, and to 1.5 while its weight runs out.</summary>
    public static Carry Cut(Way way, float t)
    {
        var keys = Of(way); int i = 0; while (i < 3 && t > Times[i + 1]) i++;
        float wide = Times[i + 1] - Times[i], u = MathF.Min(1, (t - Times[i]) / wide), uu = u * u, uuu = uu * u;
        float a = 2 * uuu - 3 * uu + 1, b = uuu - 2 * uu + u, c = 3 * uu - 2 * uuu, d = uuu - uu;
        Vector3 Along(Func<Carry, Vector3> part)
        {
            Vector3 Slope(int k) => k is 0 or 4 ? default : Scale(part(keys[k + 1]) - part(keys[k - 1]), 1 / (Times[k + 1] - Times[k - 1]));
            return Scale(part(keys[i]), a) + Scale(Slope(i), b * wide) + Scale(part(keys[i + 1]), c) + Scale(Slope(i + 1), d * wide);
        }
        return Carry.Upright(new(Along(k => k.Hilt), Along(k => k.Point), Along(k => k.Edge)));
    }

    /// <summary>One tick of a sword that wants to be somewhere else: a spring that swings over a little and rests.</summary>
    /// <param name="quick">From 0 for a slow hand to 1 for one that is there at once.</param>
    public static (Carry At, Carry Speed) Swing(in Carry at, in Carry speed, in Carry to, float quick)
    {
        float keep = (1 - quick) * (1 - quick), pull = quick * quick * 1.25f;
        Vector3 Go(Vector3 v, Vector3 a, Vector3 b) => Scale(v, keep) + Scale(b - a, pull);
        var v = new Carry(Go(speed.Hilt, at.Hilt, to.Hilt), Go(speed.Point, at.Point, to.Point), Go(speed.Edge, at.Edge, to.Edge));
        return (Carry.Upright(new(at.Hilt + v.Hilt, at.Point + v.Point, at.Edge + v.Edge)), v);
    }
}

/// <summary>
/// What only the picture adds to the sword and the hands. A movement that begins must not take it away from one tick to the next, or arms and steel jump, so each of these goes there in a few ticks.
/// </summary>
/// <param name="Free">How much of breath, steps and turns is seen in the sword: nothing while it cuts.</param>
/// <param name="Falls">The hands come down from above the head.</param>
/// <param name="Wring">How hard the fingers hold.</param>
/// <param name="Flesh">How much the sword lies where the skin of a face really is.</param>
/// <param name="Roll">How far the head goes with a blow, positive to the right.</param>
internal readonly record struct Poise(float Free, float Falls, float Wring, float Flesh, float Roll)
{
    public static readonly Poise Rests = new(1, 0, .25f, 0, 0);
    public static Poise Between(in Poise a, in Poise b, float t) => new(Mix(a.Free, b.Free, t), Mix(a.Falls, b.Falls, t), Mix(a.Wring, b.Wring, t), Mix(a.Flesh, b.Flesh, t), Mix(a.Roll, b.Roll, t));
    private static float To(float at, float to, float step) => at < to ? MathF.Min(to, at + step) : MathF.Max(to, at - step);

    /// <summary>One tick later.</summary>
    public Poise After(Hunter h)
    {
        bool still = h.Act is Act.Draw or Act.Cut or Act.Down or Act.Stuck, falls = h.Way == Way.Down && (h.Act == Act.Cut || h.Act == Act.Draw && h.Ticks > 5 && !h.Heavy);
        float side = h.Way switch { Way.Right => 1, Way.Left => -1, _ => 0 } * (h.Heavy ? 1.6f : 1);
        return new(To(Free, still ? 0 : 1, still ? 1 / 6f : 1 / 16f), To(Falls, falls ? 1 : 0, falls ? .40f : .12f),
            To(Wring, h.Act is Act.Cut or Act.Stuck || h.Guarding || h.SinceParry < 12 ? 1 : h.Act is Act.Draw ? .8f : .25f, .20f), h.Inside ? 1 : MathF.Max(0, Flesh - .25f),
            h.Act switch { Act.Draw => Mix(Roll, -.35f * side, .28f), Act.Cut => To(Roll, side, .20f * (h.Heavy ? 1.6f : 1)), _ => Roll * .82f });
    }
}

/// <summary>How the body moves under the sword: steps, a lean, and a sword that comes a little late when you turn. The rules never read it.</summary>
internal sealed class Gait
{
    /// <summary>Metres walked, how fast, how far you lean to the right, and how far the sword is behind your look.</summary>
    public (float Way, float Pace, float Lean, float Late, float Low) Now, Before;
    public void Stand() => Before = Now;
    public void Walk(float went, float lean, double yaw, double pitch) =>
        Now = (Now.Way + went, Mix(Now.Pace, went * 60, .12f), Mix(Now.Lean, lean, .25f), Mix(Now.Late, Math.Clamp((float)yaw, -.12f, .12f), .22f), Mix(Now.Low, Math.Clamp((float)pitch, -.12f, .12f), .22f));
}
