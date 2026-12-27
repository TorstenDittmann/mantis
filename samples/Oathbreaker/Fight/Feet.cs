using System.Numerics;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// Both feet on the ground of the world. A foot that stands is locked and never slides. It leaves the ground for a step of a
/// gait, a step that a move asks for, or a small step that brings the stance back in order.
/// </summary>
internal sealed class Feet(Kind kind)
{
    public struct One
    {
        /// <summary>The point under the ankle.</summary>
        public Vector3 At; public float Yaw, Heel;
        /// <summary>How far a step is, from 0 to 1, and the ticks until it lands.</summary>
        public float Done, Left, Flown;
        // Its turn to stand came before it was down.
        public bool Late;
        public bool Up; public Vector3 From; public float FromYaw, FromHeel, High, Tuck; public Vector3 To; public float ToYaw;
        // Where the body was when the foot left, how it goes, and how far the foot goes along with it instead of from place to place.
        internal Vector3 Set, Go, Carry; internal float Share;
        // What set the foot off: a gait, a small step or a move.
        public Why Why;
    }
    public enum Why : byte { None, Gait, Settle, Move, Drag }

    /// <summary>From now on stand and walk like another kind.</summary>
    public void Change(Kind next) => kind = next;

    private readonly One[] _feet = new One[2];
    // How far each heel really is up: a leg that is stretched to its end raises it.
    private readonly float[] _raised = new float[2];
    private float _phase, _seconds; private bool _walked;
    private Vector3 _velocity, _course;
    public ref readonly One Left => ref _feet[0];
    public ref readonly One Right => ref _feet[1];
    /// <summary>Where the walk is in its cycle of two steps. The left foot lands at zero, the right one at a half.</summary>
    public float Phase => _phase;
    /// <summary>The walk grows into the pose and out of it.</summary>
    public float Moving { get; private set; }
    public float Speed { get; private set; }
    /// <summary>The smoothed walk in the body's frame, for leaning.</summary>
    public Vector3 Going => _velocity;

    // A body with a load on it takes a longer step for the same speed, so its feet fall more slowly.
    public static float StepLength(float v, float heavy = 0) => heavy * .14f * Turn.Smooth(.5f, 1.7f, v) + Length(v);
    private static float Length(float v) => v < 1.7f ? float.Lerp(.42f, .70f, v / 1.7f) : v < 4.2f ? float.Lerp(.70f, 1.22f, (v - 1.7f) / 2.5f) : float.Lerp(1.22f, 1.62f, Min(1, (v - 4.2f) / 2.4f));
    /// <summary>The share of the cycle that a foot stands. Under a half both feet leave the ground between two steps.</summary>
    public static float Duty(float v, float heavy) => Duty(v - .5f * heavy);
    private static float Duty(float v) => v < 1.7f ? .62f : v < 4.2f ? float.Lerp(.62f, .37f, Turn.Smooth((v - 1.7f) / 1.6f)) : float.Lerp(.37f, .29f, Min(1, (v - 4.2f) / 2.2f));

    public void Reset(Vector3 root, float yaw, Level? level, bool calm)
    {
        _phase = 0; _velocity = _course = default; Moving = Speed = 0;
        for (int i = 0; i < 2; i++) { var (at, turn) = Home(i, root, yaw, calm ? 1 : 0); _feet[i] = new() { At = Ground(level, at, root.Y), Yaw = turn }; }
    }

    private (Vector3 At, float Yaw) Home(int i, Vector3 root, float yaw, float calm)
    {
        var place = Vector3.Lerp(i == 0 ? kind.Feet.Left : kind.Feet.Right, i == 0 ? kind.CalmFeet.Left : kind.CalmFeet.Right, calm);
        return (root + Vector3.Transform(new(place.X * kind.Scale, 0, place.Y * kind.Scale), Turn.Yaw(yaw)), yaw + place.Z * PI / 180);
    }

    private static Vector3 Ground(Level? level, Vector3 at, float around) =>
        level != null && level.Ground(at with { Y = around }, .45f, .55f, out var hit) ? at with { Y = hit.Height } : at with { Y = around };

    /// <summary>Tell a foot to step where a move wants it. The place is in the body's frame at the landing.</summary>
    public void Order(int foot, float ticks, Vector3 to, float yaw, float height)
    {
        ref var f = ref _feet[foot]; Lift(ref f, Why.Move, ticks, height, 0); if (f.Flown == 0) f.FromHeel = _raised[foot]; (f.To, f.ToYaw) = (to, yaw);
    }
    public void Aim(int foot, Vector3 to, float yaw) { ref var f = ref _feet[foot]; if (f.Up) (f.To, f.ToYaw) = (to, yaw); }

    /// <summary>Set a foot down somewhere at once, as when a body gets up from where it lay.</summary>
    public void Put(int foot, Vector3 at, float yaw, float heel) => _feet[foot] = new() { At = at, Yaw = yaw, Heel = heel };

    /// <summary>The body is stopped or thrown in the middle of a step: a foot in the air comes down below it and not where it was going.</summary>
    public void Falter(Vector3 root, float yaw)
    {
        for (int i = 0; i < 2; i++) { ref var f = ref _feet[i]; if (!f.Up) continue; float left = Math.Clamp(f.Left, 4, 7); Lift(ref f, Why.Settle, left, .02f, 0); (f.To, f.ToYaw) = Home(i, root, yaw, 0); }
    }

    /// <summary>Both feet strike the ground at once, the left one flat and the right one on its ball.</summary>
    public void Stamp(float ground) { for (int i = 0; i < 2; i++) { ref var f = ref _feet[i]; Put(i, f.At with { Y = ground }, f.Yaw, i == 0 ? 0 : .8f); } }

    /// <summary>Both feet reach the ground after a fall.</summary>
    public void Land(World world, Vector3 root)
    {
        for (int i = 0; i < 2; i++) { ref var f = ref _feet[i]; var to = Ground(world.Level, f.At, root.Y); if (f.At.Y < to.Y + .01f) { f.At = to; continue; } Lift(ref f, Why.Move, 2 + i, 0, 0); (f.To, f.ToYaw) = (to, f.Yaw); }
    }

    private static void Lift(ref One f, Why why, float ticks, float height, float tuck)
    {
        f.Why = why; f.Carry = default; f.Share = 0; f.From = f.At; f.FromYaw = f.Yaw; f.FromHeel = f.Heel; f.Late = false; if (!f.Up) f.Flown = 0; f.Up = true; f.Done = 0; f.Left = Max(2, ticks); f.High = height; f.Tuck = tuck;
    }

    /// <summary>Advance one tick. The root and its velocity are those after the body has moved.</summary>
    /// <param name="busy">A move owns the body: no gait, only steps on order and the ones needed not to tear a leg.</param>
    /// <param name="rate">How fast this tick passes, below one while a blow hangs.</param>
    public void Step(World world, Fighter self, Vector3 root, float yaw, Vector3 velocity, bool busy, bool airborne, float calm, float rate)
    {
        float s = kind.Scale; _seconds += rate / 60; _course = Turn.Damp(_course, velocity with { Y = 0 }, .022f, 1 / 60f); var flat = _course; float speed = flat.Length() / s; Speed = speed;
        _velocity = Turn.Damp(_velocity, Vector3.Transform(flat, Turn.Yaw(-yaw)) / s, .035f, rate / 60);
        bool gait = !busy && !airborne && speed > .3f;
        for (int i = 0; i < 2; i++) _raised[i] = Max(_feet[i].Heel, Asin(Math.Clamp(-Vector3.Transform(Vector3.UnitZ, self.Joint(i == 0 ? Rig.FootL : Rig.FootR).Rotation).Y, -1, 1)));
        Moving = Turn.Damp(Moving, gait ? 1 : 0, gait ? .05f : .06f, rate / 60);
        if (airborne)
        {
            _walked = false;
            // In the air both feet go along with the body and hang under it.
            for (int i = 0; i < 2; i++)
            {
                ref var f = ref _feet[i]; var (home, turn) = Home(i, root, yaw, .6f); home += Vector3.Transform(new(0, i == 0 ? .10f : .02f, i == 0 ? .12f : -.16f), Turn.Yaw(yaw)) * s;
                // Before a blow from above one knee is high and the other leg trails.
                if (self.Plunges) home = root + Vector3.Transform(i == 0 ? new(.16f, .20f, .38f) : new(-.15f, .05f, -.36f), Turn.Yaw(yaw)) * s;
                f.At = Turn.Damp(f.At + velocity / 60 * rate, home, .06f, rate / 60); f.Yaw += Turn.Wrap(turn - f.Yaw) * .2f; f.Heel = Turn.Damp(f.Heel, .7f, .06f, rate / 60); f.Up = false; f.Why = Why.None;
            }
            return;
        }
        if (gait) Walk(world, self, root, yaw, flat, speed, calm, rate);
        else Settle(world, self, root, yaw, velocity, busy, calm, rate);
        _walked = gait; for (int i = 0; i < 2; i++) Swing(world, self, ref _feet[i], i, root, rate);
    }

    private void Walk(World world, Fighter self, Vector3 root, float yaw, Vector3 flat, float speed, float calm, float rate)
    {
        var ahead = Vector3.Normalize(flat); var facing = Turn.Heading(yaw); var left = new Vector3(facing.Z, 0, -facing.X);
        float across = Vector3.Dot(ahead, left), along = Vector3.Dot(ahead, facing), sideways = Abs(across);
        // Shuffle in shorter steps to the side. Each foot travels half a stride toward the other while planted.
        float s = kind.Scale, length = float.Lerp(StepLength(speed, kind.Heavy), .24f + .10f * speed, sideways) * kind.Legs;
        float duty = Duty(speed, kind.Heavy), cycle = 2 * length / speed; // Seconds for two steps.
        float track = float.Lerp(kind.Track * 1.25f, kind.Track * .75f, Math.Clamp(speed / 6, 0, 1)) + length * Min(.50f, duty + .03f) * sideways;
        if (!_walked)
        {
            // Open a sidestep with the leading foot so the trailing knee can follow without crossing it.
            int first;
            if (sideways > .27f) first = across > 0 ? 0 : 1;
            else if (_feet[0].Up != _feet[1].Up) first = _feet[0].Up ? 0 : 1;
            else first = Vector3.Dot(_feet[0].At - _feet[1].At, ahead) < 0 ? 0 : 1;
            float p = _feet[first].Up ? duty + (1 - duty) * .35f : duty; _phase = first == 0 ? p : (p + .5f) % 1;
        }
        else _phase = (_phase + rate / 60 / cycle) % 1;
        // The feet turn and stagger together on a diagonal, reversing smoothly when he starts to back away.
        float toe = yaw + across * along * .6f;
        var offset = (left * track - facing * (across * along * .16f)) * s;
        for (int i = 0; i < 2; i++)
        {
            ref var f = ref _feet[i]; float p = (_phase + (i == 0 ? 0 : .5f)) % 1, side = i == 0 ? 1 : -1;
            // It lands so that the body passes over it in the middle of the stand.
            float reach = float.Lerp(duty * (.5f - .08f * kind.Heavy), duty * .42f, Math.Clamp((speed - 2) / 3, 0, 1)) * cycle; bool stands = p < duty;
            // A slower walk stands longer. A foot that is already on its way still finishes its step.
            if (stands && f.Up && !f.Late && p > duty * .5f) stands = false;
            if (stands && !f.Up)
            {
                // Roll over the ball of the foot at the end of the stand.
                float roll = Turn.Smooth(.52f, 1, p / duty) * float.Lerp(.42f + .22f * kind.Heavy, .85f, Math.Clamp((speed - 1.5f) / 3, 0, 1)) * Max(0, Vector3.Dot(ahead, facing)); f.Heel = Turn.Damp(f.Heel, roll, f.Heel < 0 ? .012f + .016f * kind.Heavy : .012f, rate / 60);
                // A foot that was left behind, or stands in the way, must follow.
                if (Vector3.Distance(f.At with { Y = root.Y }, root + offset * side - flat * ((p - duty * .5f) * cycle)) < .42f * s * kind.Legs) continue;
                Lift(ref f, Why.Gait, 6, .05f, 0); f.Set = root;
            }
            else if (!f.Up)
            {
                // Too late for this step. It waits for the next one.
                if ((1 - p) * cycle < .07f && Vector3.Distance(f.At with { Y = root.Y }, root) < .6f * s) continue;
                Lift(ref f, Why.Gait, 6, .05f, 0); f.Set = root;
            }
            // A late foot goes on into its next step from where it is.
            if (!stands && f.Late || f.Why != Why.Gait && f.Done > .12f) { Lift(ref f, Why.Gait, 6, f.High, f.Tuck); f.Set = root; }
            f.Late = stands; f.Why = Why.Gait; f.Left = stands ? Min(f.Left, 5) : Max(3, (1 - p) * cycle * 60); f.ToYaw = toe + side * .10f;
            f.To = root + offset * side + flat * (reach + (stands ? -p : 1 - p) * cycle); f.Go = flat; f.Share = .65f * Turn.Smooth(1.6f, 4.4f, speed);
            float low = 1 - .45f * kind.Heavy; f.High += (float.Lerp(.055f, .13f * low, Math.Clamp((speed - 1.2f) / 3.5f, 0, 1)) - f.High) * .3f; f.Tuck += (Turn.Smooth(1.8f + .8f * kind.Heavy, 5 + kind.Heavy, speed) * low * Max(.25f, Vector3.Dot(ahead, facing)) - f.Tuck) * .3f;
        }
    }

    private void Settle(World world, Fighter self, Vector3 root, float yaw, Vector3 velocity, bool busy, float calm, float rate)
    {
        float s = kind.Scale; Span<float> need = stackalloc float[2];
        for (int i = 0; i < 2; i++)
        {
            ref var f = ref _feet[i]; var (home, turn) = Home(i, root, yaw, calm);
            // The walk ended with this foot in the air. Bring it home at once.
            if (f.Up && f.Why == Why.Gait) { f.Why = Why.Settle; f.Left = Max(5, Min(f.Left, 11 * (1 - f.Done))); }
            // It turns home on its way and does not jump there.
            if (f.Up && f.Why == Why.Drag) { var rest = home + (f.From - f.Set - (home - root)) with { Y = 0 } * .5f; (f.To, f.ToYaw) = (rest, turn); need[i] = 0; continue; }
            if (f.Up) { if (f.Why == Why.Settle) { f.To = Turn.Damp(f.To, home, .04f, rate / 60); f.ToYaw += Turn.Wrap(turn - f.ToYaw) * .25f; } f.Tuck *= .85f; need[i] = 0; continue; }
            f.Heel = Turn.Damp(f.Heel, 0, .04f, rate / 60);
            // A lunge takes the foot behind it along before the leg is stretched to its end.
            if (busy)
            {
                var hip = self.Joint(i == 0 ? Rig.ThighL : Rig.ThighR).Position; var ball = f.At + Vector3.Transform(new(0, .02f, Rig.Ball * s), Turn.Yaw(f.Yaw)); float reach = ((Rig.Thigh + Rig.Shin) * kind.Legs + .13f) * s;
                if (Vector3.Distance(hip + velocity * (2.5f / 60 * rate), ball) > reach && Vector3.Dot(velocity, hip - ball) > 0)
                {
                    Lift(ref f, Why.Drag, 10, .025f, 0); f.FromHeel = _raised[i]; f.Set = root; f.Share = 1; f.Go = default; (f.To, f.ToYaw) = (f.At, turn); need[i] = 0; continue;
                }
            }
            float far = Vector3.Distance(f.At with { Y = 0 }, home with { Y = 0 }) / s, twist = Abs(Turn.Wrap(f.Yaw - turn));
            need[i] = busy ? Max(far / .62f, twist / 1.25f) : Max(far / .11f, twist / .42f);
        }
        int worse = need[0] >= need[1] ? 0 : 1;
        // One foot at a time, unless a leg is about to tear.
        if (need[worse] > 1 && (!_feet[1 - worse].Up || need[worse] > 1.25f && busy))
        {
            var (home, turn) = Home(worse, root, yaw, calm); float far = Vector3.Distance(_feet[worse].At, home) / s;
            Lift(ref _feet[worse], Why.Settle, busy ? 8 : 9 + 8 * Min(1, far), .035f + .07f * Min(1, far), 0); (_feet[worse].To, _feet[worse].ToYaw) = (home, turn);
        }
    }

    private void Swing(World world, Fighter self, ref One f, int i, Vector3 root, float rate)
    {
        if (!f.Up) return;
        // What is left of the step is spread over the ticks that are left, so a step may be hurried or slowed down on its way.
        float s = kind.Scale; f.Flown += rate; f.Done += (1 - f.Done) * Min(1, rate / Max(.01f, f.Left)); f.Left -= rate; if (f.Left < .01f) f.Done = 1; float u = f.Done, e = Ease(u);
        // It comes down on its way back under the body and does not wait ahead for the ground.
        if (f.Why == Why.Gait) e -= .42f * u * u * (1 - u);
        var to = Ground(world.Level, f.To, root.Y); var at = Vector3.Lerp(f.From, to, e);
        // In a run the foot swings through under the body. From place to place alone it would hang back first and then wait ahead.
        // It leaves the ground slowly, so that the knee turns round without a snap.
        f.Carry = f.Share > 0 && f.Why is Why.Gait or Why.Drag ? ((root - f.Set) * ((1 - e) * (f.Why == Why.Gait ? Turn.Smooth(0, .30f, u) : 1)) - f.Go * (Max(0, f.Left) / 60 * e)) with { Y = 0 } * f.Share : f.Carry * .7f; at += f.Carry;
        float lift = Sin(PI * Pow(u, .8f)); float rise = Max(0, to.Y - f.From.Y);
        // A running foot whips up behind before the knee drives it forward.
        float whip = f.Tuck * .30f * Turn.Smooth(0, .32f, u) * (1 - Turn.Smooth(.42f, .88f, u));
        at.Y = float.Lerp(f.From.Y, to.Y, Turn.Smooth(0, .75f, u)) + ((f.High + rise * .35f) * lift + whip) * s;
        f.At = at; f.Yaw = f.FromYaw + Turn.Wrap(f.ToYaw - f.FromYaw) * e;
        float heel = f.FromHeel * (1 - Turn.Smooth(.15f, .7f, u)) + .30f * lift * (1 - u) + f.Tuck * 1.15f * Turn.Smooth(0, .30f, u) * (1 - Turn.Smooth(.38f, .80f, u));
        f.Heel = heel - (.12f + .09f * kind.Heavy + .16f * Math.Clamp(Speed / 5, 0, 1)) * Turn.Smooth(.62f, .92f, u) * (f.Why == Why.Gait ? 1 : .5f);
        if (u < 1) return;
        f.Up = false; f.At = to; f.Yaw = f.ToYaw;
        // The step into a great blow is a stamp.
        world.Say("step", f.At, Turn.Heading(f.Yaw), Math.Clamp(.25f + Speed / 7 + (f.Why == Why.Gait ? .18f * kind.Heavy : f.Why == Why.Move && f.High >= .09f ? .9f * kind.Heavy : 0), .25f, f.Why == Why.Gait ? 1.1f : 1.3f), self.Id);
    }
    private static float Ease(float u) => float.Lerp(u * u * (3 - 2 * u), u * u * u * (u * (6 * u - 15) + 10), .4f);

    /// <summary>A foot in the body's own frame, at the size of the skeleton.</summary>
    public Sole Sole(int foot, Vector3 root, float yaw)
    {
        ref readonly var f = ref _feet[foot]; return new(Vector3.Transform(f.At - root, Turn.Yaw(-yaw)) / kind.Scale, Turn.Wrap(f.Yaw - yaw), f.Heel) { Loose = f.Up ? Min(1, f.Flown / 3) * (1 - Turn.Smooth(.72f - .34f * kind.Heavy, 1, f.Done)) : 0 };
    }
    /// <summary>The ground under the lower foot against the root, which the hips follow on stairs and slopes.</summary>
    public float Drop(Vector3 root)
    {
        float a = _feet[0].Up ? 0 : _feet[0].At.Y - root.Y, b = _feet[1].Up ? 0 : _feet[1].At.Y - root.Y; return Math.Clamp(Min(a, b), -.4f, 0) / kind.Scale;
    }
}
