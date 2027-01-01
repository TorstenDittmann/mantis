using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>How the hunter carries itself: on all fours, bent on two legs, and in the air.</summary>
internal static class Gait
{
    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    /// <summary>The length of a whole cycle of all four limbs at a speed.</summary>
    public static float Stride(float v) => v < 2 ? float.Lerp(.55f, 1.25f, v / 2) : float.Lerp(1.25f, 3.1f, Min(1, (v - 2) / 5.5f));

    /// <summary>On all fours in any direction: a creeping walk with crossed limbs, and a gallop when it is fast.</summary>
    /// <param name="going">Metres a second in the body's frame.</param>
    public static Beast Fours(float phase, Vector3 going, float spin, float seconds, bool clings)
    {
        float s = going.Length(), run = Turn.Smooth(3.4f, 5.8f, s), moves = Turn.Smooth(.05f, .7f, s + Abs(spin) * .3f), period = Stride(s + Abs(spin) * .25f) / Max(.3f, s + Abs(spin) * .25f), duty = float.Lerp(.64f, .34f, run);
        Span<float> start = [float.Lerp(0, .88f - 1, run), float.Lerp(.5f, 0, run), float.Lerp(.56f, .40f, run), float.Lerp(.06f, .50f, run)];
        Span<Vector3> home = [V(.31f, 0, .43f), V(-.31f, 0, .43f), V(.22f, 0, -.36f), V(-.22f, 0, -.36f)]; Span<Vector3> at = stackalloc Vector3[4]; Span<float> roll = stackalloc float[4];
        for (int i = 0; i < 4; i++)
        {
            float q = phase - start[i]; q -= Floor(q); var h = home[i]; h.X *= 1 - .35f * run; h.X += .015f * Sin(i * 2.4f); h.Z += .035f * Sin(i * 1.7f + 1); var travel = (going + new Vector3(spin * h.Z, 0, -spin * h.X)) * (period * duty); if (travel.Length() > 1.05f) travel *= 1.05f / travel.Length();
            if (q < duty) { float t = q / duty; at[i] = h + travel * (.5f - t); roll[i] = Turn.Smooth(.55f, 1, t) * moves * .8f; }
            else { float t = (q - duty) / (1 - duty), e = Turn.Smooth(t); at[i] = h + travel * (e - .5f) + V(0, Sin(PI * Pow(t, .8f)) * float.Lerp(.085f, .22f, run) * moves, 0); roll[i] = (1.35f * Sin(PI * Min(1, t * 1.35f)) * (1 - t * .3f)) * moves + .8f * moves * (1 - Turn.Smooth(0, .25f, t)); }
        }
        float wave = Tau * phase, flex = -Cos(wave - .1f) * run, sway = Sin(wave) * moves * (1 - run), breath = Sin(seconds * 2.3f), side = Math.Clamp(going.X / 4, -1, 1);
        Vector3 hips = V(.03f * sway - .02f * side, .50f + .10f * run + .035f * Cos(2 * wave) * run + .012f * Cos(2 * wave) * moves * (1 - run) + .008f * breath, -.30f + .06f * flex + .03f * run), pelvis = V(-.12f * sway - .12f * spin * .3f, .86f + .20f * run - .36f * flex, -.09f * sway + .12f * side), chest = V(.15f * sway + .10f * spin * .3f + .10f * side, 1.24f + .10f * run + .20f * flex - .02f * breath, .10f * sway + .10f * side);
        float low = clings ? -.12f : 0; hips.Y += low; if (clings) { pelvis.Y += .22f; chest.Y += .10f; }
        // Fingers lie flat, roll off at the end of a step and hang while the hand swings.
        static Quaternion Hand(float roll, bool left) { float a = left ? 1 : -1; var fingers = Vector3.Transform(Vector3.Normalize(V(.26f * a, -.04f, 1)), Quaternion.CreateFromAxisAngle(Vector3.UnitX, roll)); return Beast.Hand(fingers, Vector3.Transform(-Vector3.UnitY, Quaternion.CreateFromAxisAngle(Vector3.UnitX, roll)), left); }
        // Roll off the fingertips. From the centre of the palm to a claw is
        // about 16 cm, so the heel of the hand has to rise by that arc.
        static Vector3 Palm(int i, Span<Vector3> at, Span<float> roll)
        {
            float a = Min(roll[i], PI / 2);
            return at[i] + V(0, .039f + .152f * Sin(a), .152f * (1 - Cos(a)));
        }
        static float Curl(float angle) => -.055f + .52f * Turn.Smooth(.12f, 1.35f, angle);
        return new()
        {
            Hips = hips, Pelvis = pelvis, Chest = chest, Head = V(0, .12f + .10f * run, 0), PalmL = Palm(0, at, roll), PalmR = Palm(1, at, roll), HandL = Hand(roll[0], true), HandR = Hand(roll[1], false), ElbowL = .92f - .35f * run, ElbowR = .92f - .35f * run,
            SoleL = new(at[2], .42f * (1 - run), .45f + .75f * roll[2]), SoleR = new(at[3], -.42f * (1 - run), .45f + .75f * roll[3]), Jaw = .18f + .10f * run + .05f * breath, GripL = Curl(roll[0]), GripR = Curl(roll[1]),
        };
    }

    /// <summary>Bent and swaying on two legs, the hands hanging to the knees.</summary>
    public static Beast Standing(in Sole left, in Sole right, float seconds, Vector3 going)
    {
        float breath = Sin(seconds * 1.6f), sway = Sin(seconds * .7f), walk = Math.Clamp(going.Length(), 0, 1), step = Sin((left.At.Z - right.At.Z) * 3) * walk;
        return new()
        {
            Hips = V(.012f * sway, .865f - .006f * breath, -.05f), Pelvis = V(-.10f * step, .12f, 0), Chest = V(.06f + .05f * sway + .16f * step, .60f - .03f * breath, .03f * sway), Head = V(.03f, .10f, .06f),
            PalmL = V(.33f, .63f + .008f * breath, .29f - .14f * step), PalmR = V(-.33f, .58f + .008f * breath, .25f + .14f * step), HandL = Beast.Hand(V(.06f, -.96f, .24f), V(-.8f, 0, -.3f), true), HandR = Beast.Hand(V(-.08f, -.96f, .20f), V(.8f, 0, -.3f), false), ElbowL = .26f, ElbowR = .22f,
            SoleL = left, SoleR = right, Jaw = .12f + .03f * breath, GripL = .22f + .05f * Sin(seconds * 2.9f), GripR = .16f + .05f * Sin(seconds * 2.3f + 1),
        };
    }

    public static Beast Falling(float t) => new()
    {
        Hips = V(0, .55f, -.24f), Pelvis = V(0, .70f, 0), Chest = V(0, .95f, 0), Head = V(0, .35f, 0), PalmL = V(.52f, .62f - .2f * t, .52f), PalmR = V(-.52f, .62f - .2f * t, .52f), HandL = Beast.Hand(V(.45f, -.3f, .8f), V(0, -1, -.2f), true), HandR = Beast.Hand(V(-.45f, -.3f, .8f), V(0, -1, -.2f), false),
        ElbowL = 1, ElbowR = 1, SoleL = new(V(.30f, .12f, -.36f), .5f, .8f), SoleR = new(V(-.28f, .20f, -.24f), -.5f, .8f), Jaw = .55f, GripL = -.2f, GripR = -.2f,
    };
}

