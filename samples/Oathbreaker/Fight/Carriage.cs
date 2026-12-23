using System.Numerics;
using static System.MathF;

namespace MantisProject;

/// <summary>How a body carries itself between its moves: standing, walking, running, guarding.</summary>
internal static class Carriage
{
    /// <summary>The weights of the stances and what the walk adds to them.</summary>
    public static Pose Of(Kind kind, Feet feet, float calm, float dash, float guard, float seconds)
    {
        var pose = Pose.Lerp(kind.Stand, kind.Calm, calm); float speed = feet.Speed, moving = Turn.Smooth(feet.Moving);
        pose = Pose.Lerp(pose, kind.Dash, dash * moving);
        float phase = Tau * feet.Phase, duty = Feet.Duty(speed, kind.Heavy), run = Turn.Smooth(1.9f + .5f * kind.Heavy, 3.6f + .5f * kind.Heavy, speed), load = kind.Heavy * moving * (1 - run) * Min(1, speed / 1.6f), middle = PI * duty;
        var going = feet.Going; float ahead = speed > .1f ? Math.Clamp(going.Z / Max(speed, .5f), -1, 1) : 0, across = speed > .1f ? Math.Clamp(going.X / Max(speed, .5f), -1, 1) : 0;
        // Highest over a standing leg in a walk, highest between two steps in a run.
        float dip = float.Lerp(.06f, duty / 2, run), rise = float.Lerp(.017f, .042f, run) * moving;
        var hips = new Vector3(float.Lerp(.022f, .012f, run) * Cos(phase - middle) * moving, -rise * Cos(2 * phase - 2 * Tau * dip) - moving * float.Lerp(.006f, .035f, run), .03f * run * ahead * moving);
        // With a load on it the body sinks into every step just after the foot has come down.
        // The longer the step, the farther apart the feet and the lower the hips between them.
        float since = 2 * feet.Phase % 1, blow = load * Pow(Sin(PI * Min(1, since / .55f)), 2), step = Feet.StepLength(speed, kind.Heavy), arc = .036f * step * step * load; hips.Y = hips.Y * (1 - load) - arc * (1 + Cos(2 * phase - 2 * Tau * .015f)) - .016f * load - .006f * blow;
        float turn = float.Lerp(.11f + .035f * load, .20f, run) * Cos(phase) * ahead * moving, tilt = float.Lerp(.05f, .06f, run) * Cos(phase - middle) * moving;
        // Walking sideways, the hips turn a little toward the way and the chest stays on the foe.
        float open = across * .32f * moving * (1 - dash);
        float lean = (.035f * Min(speed, 2) + .035f * Max(0, speed - 2)) * ahead * moving * (1 - .8f * dash);
        pose.Hips += hips; pose.Pelvis += new Vector3(open - turn, lean * .6f, tilt - across * .05f * moving); pose.Chest += new Vector3(turn * (.9f + .35f * load) + open * .15f, lean + (.03f + .035f * blow) * load * ahead, -tilt * .6f - across * .04f * moving);
        pose.Head += new Vector3(0, -lean * .3f, 0);
        // The arms swing against the legs, less when they are ready to fight.
        float loose = Max(calm, dash), swing = float.Lerp(float.Lerp(.03f, .07f, run), float.Lerp(.085f + .045f * load, .17f - .07f * kind.Heavy, run), loose) * moving * ahead, bounce = .4f * hips.Y - .010f * blow, fore = swing * Cos(phase + .25f);
        // A walking arm hangs long and swings from the shoulder, a running one bends.
        float lift = float.Lerp(fore * fore * .9f, Abs(fore) * .28f, run);
        pose.Grip += new Vector3(.12f * Max(0, fore), bounce + lift, fore); pose.Fist += new Vector3(.02f * run - .20f * Max(0, -fore), bounce + lift * .7f, -fore * .70f);
        // Sword and shield hang on arms that turn at the shoulder.
        pose.Blade = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -fore * 1.5f) * pose.Blade; pose.Board = Quaternion.CreateFromAxisAngle(Vector3.UnitX, fore * .8f) * pose.Board;
        pose.Grip += hips with { Y = 0 }; pose.Fist += hips with { Y = 0 };
        if (guard > 0) pose = Pose.Lerp(pose, Guarded(kind, pose), guard);
        // Breath, and the small unrest of a body that carries thirty kilos of steel.
        float breath = Sin(seconds * 1.7f), still = 1 - moving, sway = Sin(seconds * .73f + 1);
        pose.Hips += new Vector3(.007f * sway, -.004f * breath, .004f * Sin(seconds * .51f)) * still;
        pose.Chest += new Vector3(.010f * sway, -.014f * breath, .008f * sway); pose.Grip += new Vector3(0, .006f * breath, 0) + new Vector3(.006f * Sin(seconds * .9f), .004f * sway, 0) * still; pose.Fist += new Vector3(0, .007f * breath, .003f * sway);
        // At ease the weight goes over to the other leg every few seconds, the ribs work under the plates and he looks around.
        if (kind.Heavy * still > 0)
        {
            float rest = kind.Heavy * still * (1 - guard), ease = rest * (.35f + .65f * calm), side = Sin(seconds * .47f + .6f); side *= 1.5f - .5f * side * side; float deep = Sin(seconds * 1.7f) + .25f * Sin(seconds * 3.4f - .8f);
            var over = new Vector3(.013f * side, -.003f * side * side, .004f * Sin(seconds * .33f)) * ease; pose.Hips += over; pose.Pelvis += new Vector3(.02f * side, 0, -.022f * side) * ease;
            pose.Chest += new Vector3(.015f * side, -.013f * deep * rest / Max(ease, .01f), .016f * side) * ease; pose.Head += new Vector3(.20f * Sin(seconds * .31f) * Sin(seconds * .83f + 2), .03f * Sin(seconds * .39f + 1), -.012f * side) * ease * calm;
            pose.Grip += over * .7f + new Vector3(0, .007f * deep, .008f * Sin(seconds * .47f - .3f)) * rest; pose.Fist += over * .7f + new Vector3(0, .008f * deep, -.006f * Sin(seconds * .47f - .3f)) * rest;
            pose.Blade = Quaternion.CreateFromYawPitchRoll(.05f * side * ease, .035f * Sin(seconds * .94f) * ease, 0) * pose.Blade;
        }
        return pose;
    }

    private static Pose Guarded(Kind kind, in Pose walking)
    {
        var guard = kind.Guard; var stand = kind.Stand;
        // Keep what the walk does to the hips.
        guard.Hips += walking.Hips - stand.Hips with { Y = walking.Hips.Y > stand.Hips.Y ? walking.Hips.Y : stand.Hips.Y }; guard.Pelvis += (walking.Pelvis - stand.Pelvis) * .8f; guard.Chest += (walking.Chest - stand.Chest) * .5f; return guard;
    }
}

/// <summary>A spring at rest at zero. A blow or a stop sets it swinging.</summary>
internal struct Spring(float hertz, float damping)
{
    public Vector3 Value, Speed;
    public void Kick(Vector3 speed) => Speed += speed;
    public void Tick(float seconds)
    {
        float w = Tau * hertz; const int Parts = 3; float h = seconds / Parts;
        for (int i = 0; i < Parts; i++) { Speed += (-Value * (w * w) - Speed * (2 * damping * w)) * h; Value += Speed * h; }
    }
}

/// <summary>
/// Carries a body from the pose it has into a movement that begins elsewhere. The difference fades with the speed the body
/// had, so a cut between two movements is not seen and the new one still starts at once.
/// </summary>
internal struct Bridge
{
    // Hips, pelvis, chest, head, grip, blade, fist, board, elbows: places as offsets, rotations as axis times angle.
    [System.Runtime.CompilerServices.InlineArray(9)] private struct Nine { private Vector3 _first; }
    private Nine _off, _speed; private float _halfLife;

    public void Begin(in Pose shown, in Pose before, in Pose next, in Pose nextAfter, float halfLife)
    {
        for (int i = 0; i < 9; i++)
        {
            _off[i] = Between(next, shown, i);
            // The speed the body had against the speed of the new movement.
            var speed = Between(before, shown, i) - Between(next, nextAfter, i);
            float most = i is 0 or 4 or 6 or 8 ? .05f : .25f; if (speed.Length() > most) speed *= most / speed.Length();
            _speed[i] = speed;
        }
        _halfLife = halfLife;
    }
    public void Clear() => this = default;

    public void Tick(float rate)
    {
        if (_halfLife <= 0) return;
        // A critically damped spring, solved exactly.
        float w = 1.678f / _halfLife, fade = Exp(-w * rate);
        for (int i = 0; i < 9; i++) { var c = _speed[i] + _off[i] * w; _off[i] = (_off[i] + c * rate) * fade; _speed[i] = (_speed[i] - c * w * rate) * fade; }
    }

    public readonly Pose On(in Pose pose)
    {
        if (_halfLife <= 0) return pose;
        return pose with
        {
            Hips = pose.Hips + _off[0], Pelvis = pose.Pelvis + _off[1], Chest = pose.Chest + _off[2], Head = pose.Head + _off[3], Grip = pose.Grip + _off[4],
            Blade = Spin.Turned(pose.Blade, _off[5]), Fist = pose.Fist + _off[6], Board = Spin.Turned(pose.Board, _off[7]), ElbowR = pose.ElbowR + _off[8].X, ElbowL = pose.ElbowL + _off[8].Y,
        };
    }

    private static Vector3 Between(in Pose from, in Pose to, int i) => i switch
    {
        0 => to.Hips - from.Hips, 1 => to.Pelvis - from.Pelvis, 2 => to.Chest - from.Chest, 3 => to.Head - from.Head, 4 => to.Grip - from.Grip, 5 => Spin.Vector(from.Blade, to.Blade),
        6 => to.Fist - from.Fist, 7 => Spin.Vector(from.Board, to.Board), _ => new(to.ElbowR - from.ElbowR, to.ElbowL - from.ElbowL, 0)
    };
}
