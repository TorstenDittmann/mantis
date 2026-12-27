using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// A body without a sword, as an animator thinks of it: both hands go where they are told, open or closed, and so does the
/// jaw. It serves the strigoi on two legs, on all fours and on a wall. Places are in the body's own frame.
/// </summary>
internal record struct Beast
{
    public Vector3 Hips, Pelvis, Chest, Head;
    /// <summary>The middle of each palm, and its frame: -Y runs to the fingers, and the palm faces -X on the left and +X on the right.</summary>
    public Vector3 PalmL, PalmR; public Quaternion HandL, HandR;
    /// <summary>How far an elbow lifts to the side: 0 hangs, 1 is level with the shoulder, more points up like a spider's leg.</summary>
    public float ElbowL, ElbowR;
    public Sole SoleL, SoleR;
    /// <summary>Radians that the jaw drops and the fingers close. Negative fingers spread back.</summary>
    public float Jaw, GripL, GripR;

    /// <summary>A hand whose fingers point along one direction with the palm toward another.</summary>
    public static Quaternion Hand(Vector3 fingers, Vector3 palm, bool left)
    {
        var y = -Vector3.Normalize(fingers); var x = left ? -palm : palm; x = Vector3.Normalize(x - y * Vector3.Dot(x, y)); return Turn.FrameYZ(y, Vector3.Cross(x, y));
    }

    public static Beast Lerp(in Beast a, in Beast b, float t) => t <= 0 ? a : t >= 1 ? b : new()
    {
        Hips = Vector3.Lerp(a.Hips, b.Hips, t), Pelvis = Vector3.Lerp(a.Pelvis, b.Pelvis, t), Chest = Vector3.Lerp(a.Chest, b.Chest, t), Head = Vector3.Lerp(a.Head, b.Head, t),
        PalmL = Vector3.Lerp(a.PalmL, b.PalmL, t), PalmR = Vector3.Lerp(a.PalmR, b.PalmR, t), HandL = Quaternion.Slerp(a.HandL, b.HandL, t), HandR = Quaternion.Slerp(a.HandR, b.HandR, t),
        ElbowL = float.Lerp(a.ElbowL, b.ElbowL, t), ElbowR = float.Lerp(a.ElbowR, b.ElbowR, t), SoleL = Sole.Lerp(a.SoleL, b.SoleL, t), SoleR = Sole.Lerp(a.SoleR, b.SoleR, t),
        Jaw = float.Lerp(a.Jaw, b.Jaw, t), GripL = float.Lerp(a.GripL, b.GripL, t), GripR = float.Lerp(a.GripR, b.GripR, t),
    };

    /// <summary>The same movement on the other side.</summary>
    public readonly Beast Mirrored()
    {
        static Vector3 M(Vector3 v) => v with { X = -v.X }; static Vector3 A(Vector3 v) => new(-v.X, v.Y, -v.Z); static Quaternion Q(Quaternion q) => new(q.X, -q.Y, -q.Z, q.W); static Sole S(Sole s) => new(M(s.At), -s.Yaw, s.Heel);
        return this with { Hips = M(Hips), Pelvis = A(Pelvis), Chest = A(Chest), Head = A(Head), PalmL = M(PalmR), PalmR = M(PalmL), HandL = Q(HandR), HandR = Q(HandL), ElbowL = ElbowR, ElbowR = ElbowL, SoleL = S(SoleR), SoleR = S(SoleL), GripL = GripR, GripR = GripL };
    }

    /// <summary>The same body as a pose with a weapon and a shield describes it, for blows and falls that every fighter shares.</summary>
    public static Beast Of(in Pose pose, in Sole left, in Sole right)
    {
        var facing = Turn.About(pose.Chest); var chest = pose.Hips + Vector3.Transform(new(0, .42f, 0), facing); Quaternion Reach(Vector3 palm, bool l) => Hand(Vector3.Normalize(palm - chest + new Vector3(0, -.25f, .15f)), Vector3.Transform(new(l ? -1 : 1, -.2f, -.2f), facing), l);
        return new() { Hips = pose.Hips, Pelvis = pose.Pelvis, Chest = pose.Chest, Head = pose.Head, PalmL = pose.Fist, PalmR = pose.Grip, HandL = Reach(pose.Fist, true), HandR = Reach(pose.Grip, false), ElbowL = pose.ElbowL + .35f, ElbowR = pose.ElbowR + .35f, SoleL = left, SoleR = right, Jaw = .2f, GripL = .2f, GripR = .2f };
    }

    /// <summary>Turn the pose into the local transforms of a skeleton.</summary>
    public readonly void Solve(Frame frame, Span<Bone> local)
    {
        var bind = frame.Bind; Span<Quaternion> turn = stackalloc Quaternion[bind.Length]; Span<Vector3> at = stackalloc Vector3[bind.Length];
        for (int i = 0; i < bind.Length; i++) { local[i] = bind[i]; turn[i] = Quaternion.Identity; at[i] = frame.Joints[i].At; }
        Quaternion pelvis = Turn.About(Pelvis), chest = Turn.About(Chest), head = Turn.About(Head);
        turn[Rig.Hips] = pelvis; at[Rig.Hips] = Hips; local[Rig.Hips] = bind[Rig.Hips] with { Translation = Hips, Rotation = pelvis };
        Set(frame, turn, at, local, Rig.Spine, Quaternion.Slerp(pelvis, chest, .26f)); Set(frame, turn, at, local, Rig.Belly, Quaternion.Slerp(pelvis, chest, .62f)); Set(frame, turn, at, local, Rig.Chest, chest);
        Set(frame, turn, at, local, Rig.Neck, Quaternion.Slerp(chest, head, .5f)); Set(frame, turn, at, local, Rig.Head, head); Set(frame, turn, at, local, Frame.Jaw, head * Quaternion.CreateFromAxisAngle(Vector3.UnitX, Jaw));
        Leg(frame, turn, at, local, Rig.ThighL, SoleL, 1); Leg(frame, turn, at, local, Rig.ThighR, SoleR, -1);
        Arm(frame, turn, at, local, true, PalmL, HandL, ElbowL, GripL); Arm(frame, turn, at, local, false, PalmR, HandR, ElbowR, GripR);
        for (int i = 0; i < bind.Length; i++) if (local[i].Name == null) local[i] = bind[i];
    }

    private static void Set(Frame frame, Span<Quaternion> turn, Span<Vector3> at, Span<Bone> local, int bone, Quaternion world)
    {
        var bind = frame.Bind[bone]; int parent = bind.Parent; turn[bone] = world; at[bone] = at[parent] + Vector3.Transform(bind.Translation, turn[parent]); local[bone] = bind with { Rotation = Turn.Between(turn[parent], world) };
    }

    private static void Leg(Frame frame, Span<Quaternion> turn, Span<Vector3> at, Span<Bone> local, int thigh, Sole sole, float side)
    {
        Set(frame, turn, at, local, thigh, turn[Rig.Hips]); var hip = at[thigh]; var facing = Turn.Yaw(sole.Yaw); var ball = sole.At + Vector3.Transform(new(0, .02f, Rig.Ball), facing); const float Longest = (Rig.Thigh + Rig.Shin) * .994f;
        Vector3 AnkleAt(float heel) => ball + Vector3.Transform(new(0, Rig.Ankle - .02f, -Rig.Ball), facing * Quaternion.CreateFromAxisAngle(Vector3.UnitX, heel));
        float heel = sole.Heel; if (Vector3.Distance(hip, AnkleAt(heel)) > Longest) { float low = heel, high = Max(heel, 1.15f); for (int i = 0; i < 9; i++) { float middle = (low + high) / 2; if (Vector3.Distance(hip, AnkleAt(middle)) > Longest) low = middle; else high = middle; } heel = high; }
        // Knees go out and forward, more so the lower the body crouches.
        float crouch = Math.Clamp(1.1f - Vector3.Distance(hip, AnkleAt(heel)) / Longest, 0, 1); var pole = Vector3.Transform(new Vector3(side * (.16f + 1.1f * crouch), .25f, 1), Quaternion.Slerp(Turn.Yaw(Yaw(turn[Rig.Hips])), facing, .55f));
        var bent = TwoBonePose.Solve(hip, AnkleAt(heel), pole, Rig.Thigh, Rig.Shin); var knee = Skeleton.Bend(hip, bent, pole);
        Set(frame, turn, at, local, thigh, Turn.FrameYZ(hip - bent.Joint, knee)); Set(frame, turn, at, local, thigh + 1, Turn.FrameYZ(bent.Joint - bent.End, knee)); Set(frame, turn, at, local, thigh + 2, facing * Quaternion.CreateFromAxisAngle(Vector3.UnitX, heel));
        Set(frame, turn, at, local, thigh + 3, facing * Quaternion.CreateFromAxisAngle(Vector3.UnitX, Math.Clamp(heel * .15f, -.5f, .5f))); bool left = side > 0;
        Set(frame, turn, at, local, left ? Rig.KneeL : Rig.KneeR, Quaternion.Slerp(turn[thigh], turn[thigh + 1], .5f)); Set(frame, turn, at, local, left ? Rig.TassetL : Rig.TassetR, Quaternion.Slerp(turn[Rig.Hips], turn[thigh], .6f));
    }
    private static float Yaw(Quaternion q) { var f = Vector3.Transform(Vector3.UnitZ, q); return f.X * f.X + f.Z * f.Z < .02f ? 0 : Atan2(f.X, f.Z); }

    private static void Arm(Frame frame, Span<Quaternion> turn, Span<Vector3> at, Span<Bone> local, bool left, Vector3 palm, Quaternion hand, float lift, float grip)
    {
        int c = left ? Rig.ClavL : Rig.ClavR; float side = left ? 1 : -1; var chest = turn[Rig.Chest]; Set(frame, turn, at, local, c, chest); float reach = frame.UpperArm + frame.Forearm, half = frame.Joints[left ? Frame.FingersL : Frame.FingersR].At.Y - frame.Joints[c + 3].At.Y;
        var wrist = palm - Vector3.Transform(new(0, half * .5f, 0), hand); var rest = at[c] + Vector3.Transform(frame.Bind[c + 1].Translation, chest);
        // The collarbone and the shoulder blade follow the hand a good way, as they do on a climbing animal.
        var ask = wrist - rest; ask = ask / Max(reach * .8f, ask.Length()) + Vector3.Transform(new(0, .55f, 0), chest); Set(frame, turn, at, local, c, Quaternion.Normalize(Turn.Arc(rest - at[c], rest + ask * .055f - at[c]) * chest)); rest = at[c] + Vector3.Transform(frame.Bind[c + 1].Translation, turn[c]);
        var pole = Vector3.Transform(Vector3.Normalize(new Vector3(side * (.45f + lift * .9f), -.85f + 1.3f * lift, -.55f)), chest); var bent = TwoBonePose.Solve(rest, wrist, pole, frame.UpperArm, frame.Forearm); var bend = -Skeleton.Bend(rest, bent, pole);
        Set(frame, turn, at, local, c + 1, Turn.FrameYZ(rest - bent.Joint, bend)); var straight = Turn.FrameYZ(bent.Joint - bent.End, bend); float twist = Math.Clamp(Turn.TwistY(Turn.Between(straight, hand)), -2.2f, 2.2f);
        Set(frame, turn, at, local, c + 2, Quaternion.Normalize(straight * Quaternion.CreateFromAxisAngle(Vector3.UnitY, twist * .62f))); Set(frame, turn, at, local, c + 3, hand);
        Set(frame, turn, at, local, left ? Rig.CopL : Rig.CopR, Quaternion.Slerp(turn[c], turn[c + 1], .45f)); Set(frame, turn, at, local, left ? Rig.CouterL : Rig.CouterR, Quaternion.Slerp(turn[c + 1], straight, .5f)); Set(frame, turn, at, local, left ? Rig.Shield : Rig.Sword, left ? turn[c + 2] : hand);
        Fingers(frame, turn, at, local, left, grip);
        if (frame == Frame.Strigoi)
        {
            int tail = left ? Frame.TailL : Frame.TailR;
            var knot = at[c + 2] + Vector3.Transform(frame.Bind[tail].Translation, turn[c + 2]);
            Set(frame, turn, at, local, tail, Linen(side, knot.Y));
        }
    }

    // As the palm plants, the loose end of the bandage trails out beside it.
    public static Quaternion Linen(float side, float height)
    {
        float drop = Math.Clamp((height - .035f) / .20f, -.90f, .96f);
        var outwards = new Vector3(.8f * side, 0, -.6f);
        var up = Vector3.UnitY * drop - outwards * Sqrt(1 - drop * drop);
        return Turn.FrameYZ(up, new(.6f * side, 0, .8f));
    }

    /// <summary>Close the fingers around the palm. The hand itself must already be in place.</summary>
    public static void Fingers(Frame frame, Span<Quaternion> turn, Span<Vector3> at, Span<Bone> local, bool left, float grip)
    {
        float side = left ? 1 : -1; var hand = turn[left ? Rig.HandL : Rig.HandR]; int f = left ? Frame.FingersL : Frame.FingersR; var curl = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -side * grip);
        Set(frame, turn, at, local, f, hand * curl); Set(frame, turn, at, local, f + 1, hand * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -side * (grip > 0 ? grip * 1.9f : grip * .5f)));
        Set(frame, turn, at, local, f + 2, hand * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -side * grip * .55f) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, grip * .35f));
    }
}
