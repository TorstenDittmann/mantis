using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Mannequin;

namespace MantisProject;

/// <summary>
/// Longer clips in which the mannequin starts, stops and turns. A simulated body follows a list of orders, and a
/// footstep planner lets each foot stand still in the world until it steps to where the body will need it. The body
/// and the feet only know the orders given so far, like a player's character. Generated in code, original to this sample.
/// </summary>
internal static class Takes
{
    private const float Dt = 1 / 60f, Leg = Thigh + Shin, Socket = .1f;

    /// <summary>From a time in seconds, move at a speed toward a heading. A stop keeps the heading.</summary>
    public readonly record struct Order(float At, float Speed, float Heading);

    /// <summary>The generated keys of a take, before trimming.</summary>
    public sealed class Performance
    {
        public readonly List<Frame> Frames = [];
        public readonly List<MotionSteering> Body = [];
        /// <summary>Keys at which the left foot, 0, and the right foot, 1, leave the ground and come down.</summary>
        public readonly List<(int Key, int Foot)> Lifts = [], Landings = [];
    }

    private struct Foot
    {
        public Vector2 Stand, From, To;
        public float Yaw, FromYaw, ToYaw;
        public float Lift, Seconds;
        public bool Swinging;
    }

    private static float Table(float speed, float still, float walk, float run) => speed < WalkSpeed
        ? float.Lerp(still, walk, speed / WalkSpeed)
        : float.Lerp(walk, run, MathF.Min(1, (speed - WalkSpeed) / (RunSpeed - WalkSpeed)));
    private static float Cycle(float speed) => Table(speed, .8f, .9f, .7f);
    private static float Stance(float speed) => Table(speed, .6f, .56f, .34f);
    private static float Smooth(float t) => t * t * (3 - 2 * t);
    private static Vector2 Rotate(Vector2 v, float yaw)
    {
        var (sin, cos) = SinCos(yaw);
        return new(v.X * cos + v.Y * sin, v.Y * cos - v.X * sin);
    }

    /// <summary>Follow orders from a stand at the origin, facing +Z. <paramref name="first"/> is the foot that steps first.</summary>
    public static Performance Perform(float seconds, int first, params ReadOnlySpan<Order> orders)
    {
        var motion = new Performance();
        var body = new MotionSteering();
        var feet = new Foot[2];
        for (int i = 0; i < 2; i++) feet[i].Stand = Home(body, i);
        int keys = (int)Round(seconds * 60), order = 0;
        // The left foot lands at phase 0 and the right one at half a cycle.
        float phase = 0;
        bool resting = true;
        var hips = new float[keys + 1];
        var raw = new (Vector2 Lean, Vector2 Sway, float Twist, float HipTurn)[keys + 1];
        var world = new (Vector3 Left, Vector3 Right, Vector2 SoleL, Vector2 SoleR)[keys + 1];
        for (int k = 0; k <= keys; k++)
        {
            while (order < orders.Length && orders[order].At <= k * Dt + 1e-4f)
            {
                var o = orders[order++];
                body.Wish(new Vector2(Sin(o.Heading), Cos(o.Heading)) * o.Speed, o.Heading);
            }
            if (k > 0) body.Update(Dt);
            float speed = body.Velocity.Length(), pace = Cycle(speed), stance = Stance(speed);

            // Where a foot that lifts now should stand: under the middle of its next stance.
            (Vector2 At, float Yaw) Next(int foot, float untilLanding)
            {
                var then = body.After(untilLanding + .5f * stance * pace);
                return (Home(then, foot), then.Yaw);
            }
            bool Wants(int foot)
            {
                var (at, yaw) = Next(foot, (1 - stance) * pace);
                return Vector2.Distance(at, feet[foot].Stand) > .035f || Abs(yaw - feet[foot].Yaw) > .12f;
            }
            float Phase(int foot) => (phase + .5f * foot) % 1;

            bool planted = !feet[0].Swinging && !feet[1].Swinging;
            if (resting)
            {
                if ((speed > .06f || Abs(body.TurnRate) > .15f) && (Wants(0) || Wants(1)))
                {
                    // The chosen foot lifts at once.
                    int foot = Wants(first) ? first : 1 - first;
                    phase = (stance - .5f * foot + 1) % 1;
                    resting = false;
                    Begin(foot);
                }
            }
            else if (planted && !Wants(0) && !Wants(1) && speed < .3f) resting = true;
            else
            {
                phase = (phase + Dt / pace) % 1;
                for (int i = 0; i < 2; i++)
                {
                    // A walk keeps one foot on the ground. A run has both in the air for a moment.
                    bool free = !feet[i].Swinging && (speed > 2 || !feet[1 - i].Swinging);
                    if (free && Phase(i) >= stance && Phase(i) < .85f && Wants(i)) Begin(i);
                }
            }
            void Begin(int foot)
            {
                ref var f = ref feet[foot];
                (f.Swinging, f.From, f.FromYaw, f.Lift) = (true, f.Stand, f.Yaw, 0);
                f.Seconds = MathF.Max(.2f, (1 - stance) * pace);
                (f.To, f.ToYaw) = Next(foot, f.Seconds);
                motion.Lifts.Add((k, foot));
            }

            var at = new Vector3[2];
            var sole = new Vector2[2];
            float drop = float.PositiveInfinity;
            float lift = Table(speed, .06f, .09f, .16f);
            for (int i = 0; i < 2; i++)
            {
                ref var f = ref feet[i];
                float height = 0, pitch = 0;
                if (f.Swinging)
                {
                    f.Lift += Dt / f.Seconds;
                    if (f.Lift >= 1)
                    {
                        (f.Swinging, f.Stand, f.Yaw) = (false, f.To, f.ToYaw);
                        motion.Landings.Add((k, i));
                    }
                    else
                    {
                        // Follow changes of plan until the foot comes down.
                        if (f.Lift < .8f)
                        {
                            var (to, yaw) = Next(i, (1 - f.Lift) * f.Seconds);
                            f.To = Vector2.Lerp(f.To, to, .2f);
                            f.ToYaw = float.Lerp(f.ToYaw, yaw, .2f);
                        }
                        float q = Smooth(f.Lift);
                        f.Stand = Vector2.Lerp(f.From, f.To, q);
                        f.Yaw = float.Lerp(f.FromYaw, f.ToYaw, q);
                        // Go around the standing leg instead of through it.
                        var side = Rotate(new(i == 0 ? 1 : -1, 0), body.Yaw);
                        float gap = Vector2.Dot(f.Stand - feet[1 - i].Stand, side);
                        f.Stand += side * (MathF.Max(0, .15f - gap) * Sin(PI * f.Lift));
                        height = lift * Sin(PI * f.Lift) * MathF.Min(1, .4f + 2 * Vector2.Distance(f.From, f.To));
                        pitch = Sin(Tau * f.Lift) * MathF.Min(.7f, .25f * speed);
                        pitch = Math.Clamp(pitch, -.35f, Asin(MathF.Min(.99f, height / .2f)));
                    }
                }
                var local = Rotate(f.Stand - body.Position, -body.Yaw);
                at[i] = new(local.X, Ankle + height, local.Y);
                sole[i] = new(f.Yaw - body.Yaw, pitch);
                // The hips come down as far as the legs need to reach the ground.
                float reach = Vector2.Distance(local, new(i == 0 ? Socket : -Socket, 0));
                float longest = Leg * (f.Swinging && f.Lift is > .1f and < .9f ? .995f : .975f);
                drop = MathF.Min(drop, Ankle + height + Sqrt(MathF.Max(.04f, longest * longest - reach * reach)));
            }
            float bob = Table(speed, 0, .025f, .04f) * Cos(4 * PI * phase);
            hips[k] = MathF.Max(.45f, MathF.Min(Table(speed, .86f, .82f, .74f) - (resting ? 0 : bob), drop));
            var push = Rotate(body.Acceleration, -body.Yaw) * .028f;
            var way = Rotate(body.Velocity, -body.Yaw);
            var lean = push + way * (Table(speed, .03f, .036f, .055f));
            if (lean.Length() > .38f) lean *= .38f / lean.Length();
            var middle = new Vector2(at[0].X + at[1].X, at[0].Z + at[1].Z) * .5f;
            raw[k] = (lean, middle * .12f, Math.Clamp((body.WishedYaw - body.Yaw) * .3f, -.45f, .45f),
                Math.Clamp((sole[0].X + sole[1].X) * .3f, -.4f, .4f));
            world[k] = (at[0], at[1], sole[0], sole[1]);
            motion.Body.Add(body);
        }

        // Smooth the body over a few keys. The lowest hips of the window come first, so the legs still reach.
        const int Reach = 5;
        var low = new float[keys + 1];
        for (int k = 0; k <= keys; k++)
        {
            low[k] = float.PositiveInfinity;
            for (int j = Math.Max(0, k - Reach); j <= Math.Min(keys, k + Reach); j++) low[k] = MathF.Min(low[k], hips[j]);
        }
        var (grip, rifle, hand) = Hold();
        for (int k = 0; k <= keys; k++)
        {
            float height = 0, twist = 0, turn = 0;
            Vector2 lean = default, sway = default;
            for (int j = k - Reach; j <= k + Reach; j++)
            {
                int c = Math.Clamp(j, 0, keys);
                height += low[c];
                lean += raw[c].Lean;
                sway += raw[c].Sway;
                twist += raw[c].Twist;
                turn += raw[c].HipTurn;
            }
            const float Share = 1f / (2 * Reach + 1);
            lean *= Share;
            sway *= Share;
            var axis = new Vector3(lean.Y, 0, -lean.X);
            var tilt = axis.Length() > 1e-5f ? Quaternion.CreateFromAxisAngle(Vector3.Normalize(axis), axis.Length()) : Quaternion.Identity;
            var spin = Quaternion.CreateFromAxisAngle(Vector3.UnitY, (twist + .3f * turn) * Share);
            var w = world[k];
            motion.Frames.Add(new(new(sway.X, height * Share + .04f, sway.Y), Quaternion.Normalize(tilt * spin), w.Left, w.Right, grip, rifle, hand, 0)
            {
                FootL = w.SoleL, FootR = w.SoleR
            });
        }
        return motion;
    }

    // Where a foot stands under a body: hip width apart, the left one slightly back as in the idle.
    private static Vector2 Home(in MotionSteering body, int foot)
    {
        float still = MathF.Max(0, 1 - body.Velocity.Length() / WalkSpeed);
        var offset = new Vector2(foot == 0 ? .1f + .01f * still : -.1f - .01f * still, (foot == 0 ? -.02f : .04f) * still);
        return body.Position + Rotate(offset, body.Yaw);
    }

    /// <summary>Turn keys of a performance into a clip that travels on its root bone, then take the travel out of it.</summary>
    public static MotionClip Cut(SkinnedModel rig, string name, Performance motion, int from, int to)
    {
        Bone[] bones = [.. rig.Bones];
        int count = to - from + 1;
        var times = new float[count];
        var rotations = new Vector4[bones.Length][];
        for (int b = 0; b < bones.Length; b++) rotations[b] = new Vector4[count];
        var root = new Vector4[count];
        var hips = new Vector4[count];
        var local = new Bone[bones.Length];
        var start = motion.Body[from];
        for (int k = 0; k < count; k++)
        {
            times[k] = k * Dt;
            Solve(bones, motion.Frames[from + k], local);
            var body = motion.Body[from + k];
            local[Root] = local[Root] with { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, body.Yaw - start.Yaw) };
            for (int b = 0; b < bones.Length; b++)
            {
                var q = local[b].Rotation.AsVector4();
                if (k > 0 && Vector4.Dot(q, rotations[b][k - 1]) < 0) q = -q;
                rotations[b][k] = q;
            }
            var at = Rotate(body.Position - start.Position, -start.Yaw);
            root[k] = new(at.X, 0, at.Y, 0);
            hips[k] = new(local[Hips].Translation, 0);
        }
        BoneTrack[] tracks =
        [
            new(Root, TrackPath.Translation, Interpolation.Linear, times, root),
            new(Hips, TrackPath.Translation, Interpolation.Linear, times, hips),
            .. Enumerable.Range(0, bones.Length).Select(b => new BoneTrack(b, TrackPath.Rotation, Interpolation.Linear, times, rotations[b]))
        ];
        return RootMotion.Extract(rig, new MotionClip(name, tracks), "root");
    }
}
