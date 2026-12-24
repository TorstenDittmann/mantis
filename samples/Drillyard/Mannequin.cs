using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// An original jointed mannequin and its clips, generated in code. Legs and arms are solved with
/// two-bone IK while authoring, so each stance foot moves backward at exactly the clip's speed.
/// Rig space is Y up and faces +Z. The mannequin's left is +X.
/// </summary>
internal static class Mannequin
{
    public const int Root = 0, Hips = 1, Spine = 2, Chest = 3, Head = 4,
        ThighL = 5, ShinL = 6, FootL = 7, ThighR = 8, ShinR = 9, FootR = 10,
        ArmL = 11, ForearmL = 12, HandL = 13, ArmR = 14, ForearmR = 15, HandR = 16;
    public const float Thigh = .42f, Shin = .40f, Ankle = .06f, UpperArm = .30f, Forearm = .28f;
    public const float WalkSpeed = 1.4f, RunSpeed = 3.6f, CrouchSpeed = .9f;

    private static readonly (string Name, int Parent, Vector3 Offset)[] Skeleton =
    [
        ("root", -1, Vector3.Zero),
        ("hips", Root, new(0, Thigh + Shin + Ankle + .04f, 0)),
        ("spine", Hips, new(0, .12f, 0)),
        ("chest", Spine, new(0, .22f, 0)),
        ("head", Chest, new(0, .3f, 0)),
        ("thigh.L", Hips, new(.1f, -.04f, 0)),
        ("shin.L", ThighL, new(0, -Thigh, 0)),
        ("foot.L", ShinL, new(0, -Shin, 0)),
        ("thigh.R", Hips, new(-.1f, -.04f, 0)),
        ("shin.R", ThighR, new(0, -Thigh, 0)),
        ("foot.R", ShinR, new(0, -Shin, 0)),
        ("arm.L", Chest, new(.2f, .18f, 0)),
        ("forearm.L", ArmL, new(0, -UpperArm, 0)),
        ("hand.L", ForearmL, new(0, -Forearm, 0)),
        ("arm.R", Chest, new(-.2f, .18f, 0)),
        ("forearm.R", ArmR, new(0, -UpperArm, 0)),
        ("hand.R", ForearmR, new(0, -Forearm, 0)),
    ];

    public static SkinnedModel Build(bool rifle = true)
    {
        var bones = Skeleton.Select(b => new Bone(b.Name, b.Parent, b.Offset, Quaternion.Identity, Vector3.One)).ToArray();
        var bind = new Vector3[bones.Length];
        for (int i = 0; i < bones.Length; i++) bind[i] = bones[i].Translation + (bones[i].Parent < 0 ? default : bind[bones[i].Parent]);

        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        var weights = new List<SkinWeights>();
        var suit = new Vector4(.80f, .62f, .38f, 1);
        var joint = new Vector4(.16f, .17f, .19f, 1);
        var plate = new Vector4(.27f, .39f, .52f, 1);
        var steel = new Vector4(.11f, .12f, .13f, 1);
        void Box(int bone, Vector3 min, Vector3 max, Vector4 color)
        {
            Span<Vector3> normals = [Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ];
            var center = (min + max) * .5f;
            var half = (max - min) * .5f;
            foreach (var n in normals)
            {
                // Two axes span the face. Their order keeps every face counterclockwise from outside.
                var u = n.X != 0 ? new Vector3(0, 0, n.X) : n.Y != 0 ? new Vector3(n.Y, 0, 0) : new Vector3(-n.Z, 0, 0);
                var v = Vector3.Cross(n, u);
                uint k = (uint)vertices.Count;
                foreach (var (a, b) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) })
                {
                    var p = center + (n + a * u + b * v) * half + bind[bone];
                    vertices.Add(new(p, n, color, default));
                    weights.Add(new(bone, 0, 0, 0, Vector4.UnitX));
                }
                indices.AddRange([k, k + 1, k + 2, k, k + 2, k + 3]);
            }
        }

        Box(Hips, new(-.15f, -.1f, -.1f), new(.15f, .1f, .1f), joint);
        Box(Spine, new(-.13f, 0, -.09f), new(.13f, .2f, .09f), suit);
        Box(Chest, new(-.19f, 0, -.11f), new(.19f, .28f, .12f), plate);
        Box(Chest, new(-.12f, .04f, -.16f), new(.12f, .24f, -.1f), steel);
        Box(Head, new(-.1f, 0, -.11f), new(.1f, .24f, .11f), suit);
        Box(Head, new(-.085f, .1f, .1f), new(.085f, .17f, .13f), steel);
        foreach (var (thigh, shin, foot) in new[] { (ThighL, ShinL, FootL), (ThighR, ShinR, FootR) })
        {
            Box(thigh, new(-.065f, -Thigh + .02f, -.065f), new(.065f, 0, .065f), suit);
            Box(shin, new(-.07f, -.07f, -.035f), new(.07f, .04f, .085f), plate);
            Box(shin, new(-.05f, -Shin + .02f, -.05f), new(.05f, 0, .05f), suit);
            Box(foot, new(-.055f, -Ankle, -.07f), new(.055f, .035f, .19f), joint);
        }
        foreach (var (arm, forearm, hand) in new[] { (ArmL, ForearmL, HandL), (ArmR, ForearmR, HandR) })
        {
            Box(arm, new(-.07f, -.08f, -.07f), new(.07f, .05f, .07f), plate);
            Box(arm, new(-.045f, -UpperArm + .02f, -.045f), new(.045f, 0, .045f), suit);
            Box(forearm, new(-.04f, -Forearm + .02f, -.04f), new(.04f, 0, .04f), suit);
            Box(hand, new(-.035f, -.1f, -.035f), new(.035f, 0, .035f), joint);
        }
        // The rifle is rigid in the right hand's frame, which the clips align with the weapon.
        if (rifle)
        {
            Box(HandR, new(-.026f, -.01f, -.10f), new(.026f, .07f, .30f), steel);
            Box(HandR, new(-.013f, .018f, .30f), new(.013f, .045f, .60f), steel);
            Box(HandR, new(-.02f, -.03f, -.36f), new(.02f, .06f, -.10f), joint);
            Box(HandR, new(-.018f, -.13f, .03f), new(.018f, -.01f, .10f), plate);
        }

        int[] joints = [.. Enumerable.Range(0, bones.Length)];
        var inverse = bind.Select(p => Matrix4x4.CreateTranslation(-p)).ToArray();
        var mesh = new Mesh([.. vertices], [.. indices]) { Material = new(Vector4.One, 0, .62f) };
        return new SkinnedModel(mesh, bones, joints, inverse, [.. weights], Clips(bones));
    }

    // One rig-space body pose. Limbs are given as end targets and solved here. A foot is flat and faces
    // forward unless it has a turn to the left and a pitch, which points the toes down.
    internal record struct Frame(Vector3 Hips, Quaternion Lean, Vector3 AnkleL, Vector3 AnkleR,
        Vector3 Grip, Quaternion Rifle, Vector3 HandL, float Breath)
    {
        public Vector2 FootL { get; init; }
        public Vector2 FootR { get; init; }
    }

    private static MotionClip[] Clips(Bone[] bones)
    {
        var forward = new Vector2(0, 1);
        var left = new Vector2(1, 0);
        var clips = new List<MotionClip>
        {
            Clip(bones, "idle", 2, true, u => Stand(u, .86f, 0)),
            Clip(bones, "crouch_idle", 2, true, u => Stand(u, .5f, .3f)),
        };
        foreach (var (name, dir) in new[] { ("fwd", forward), ("back", -forward), ("left", left), ("right", -left) })
        {
            clips.Add(Clip(bones, "walk_" + name, .9f, true, u => Gait(u, dir, WalkSpeed, .9f, .56f, .80f, .09f, .05f, .025f)));
            clips.Add(Clip(bones, "run_" + name, .7f, true, u => Gait(u, dir, RunSpeed, .7f, .34f, .73f, .16f, .2f, .04f)));
            clips.Add(Clip(bones, "crouch_" + name, 1, true, u => Gait(u, dir, CrouchSpeed, 1, .6f, .5f, .08f, .32f, .015f)));
        }
        clips.Add(Clip(bones, "jump", .3f, false, u =>
        {
            float hip = u < .5f ? .80f - .1f * Sin(PI * u) : .70f + .16f * Smooth((u - .5f) * 2);
            return Stand(0, hip, .15f * (1 - u));
        }));
        clips.Add(Clip(bones, "air", .8f, true, u =>
        {
            var f = Stand(u, .82f, .05f);
            float kick = .05f * Sin(Tau * u);
            return f with
            {
                AnkleL = new(.11f, .3f + kick, -.04f),
                AnkleR = new(-.11f, .24f - kick, .06f)
            };
        }));
        clips.Add(Clip(bones, "land", .45f, false, u =>
            Stand(0, .80f - .18f * Sin(PI * Smooth(MathF.Min(1, u * 1.4f))), .25f * Sin(PI * u))));
        clips.Add(Clip(bones, "reload", 2, false, Reload));
        // An additive dip of the torso. Only its difference from the bind pose is used.
        clips.Add(Clip(bones, "impact", .4f, false, u => Stand(0, .86f, .3f * Sin(PI * Smooth(u)) * (1 - u))));
        return [.. clips];
    }

    private static float Smooth(float t) => t * t * (3 - 2 * t);

    internal static (Vector3 Grip, Quaternion Rifle, Vector3 Hand) Hold()
    {
        // A low ready: angled across the body, muzzle slightly down.
        var rifle = Quaternion.CreateFromYawPitchRoll(.35f, .26f, 0);
        var grip = new Vector3(-.12f, -.02f, .18f);
        return (grip, rifle, grip + Vector3.Transform(new Vector3(0, -.02f, .24f), rifle));
    }

    private static Frame Stand(float u, float hip, float lean)
    {
        var (grip, rifle, hand) = Hold();
        return new(new(0, hip + .04f + .006f * Sin(Tau * u), 0), Quaternion.CreateFromAxisAngle(Vector3.UnitX, lean),
            new(.11f, Ankle, -.02f), new(-.11f, Ankle, .04f), grip, rifle, hand, Sin(Tau * u));
    }

    /// <summary>
    /// Feet travel backward at exactly <paramref name="speed"/> through stance, then swing forward.
    /// The left foot lands at u = 0 and the right at u = .5 in every gait, so blends stay in step.
    /// </summary>
    private static Frame Gait(float u, Vector2 dir, float speed, float cycle, float stance, float hip,
        float lift, float lean, float bob)
    {
        float stride = speed * stance * cycle;
        var d = new Vector3(dir.X, 0, dir.Y);
        Vector3 Foot(float side, float offset)
        {
            float p = (u + offset) % 1;
            float along, height = 0;
            if (p < stance) along = stride * (.5f - p / stance);
            else
            {
                // A Hermite swing leaves and lands at the stance velocity, so a foot touches down without
                // skidding. It trails slightly behind the hip after toe-off, as a real foot does.
                float q = (p - stance) / (1 - stance);
                float tangent = -stride * (1 - stance) / stance;
                along = stride * (q * q * (3 - 2 * q) - .5f) + tangent * q * (1 - q) * (1 - 2 * q);
                height = lift * Sin(PI * q);
            }
            return new Vector3(side * .1f, Ankle + height, 0) + d * along;
        }
        var (grip, rifle, hand) = Hold();
        // Lean toward the direction of travel: tilt +Y toward d.
        var axis = Vector3.Cross(Vector3.UnitY, d);
        var tilt = Quaternion.CreateFromAxisAngle(Vector3.Normalize(axis), lean * (dir.Y < 0 ? .5f : 1));
        float sway = Sin(Tau * u) * .02f;
        return new(new(sway * (1 - Abs(dir.X)), hip + .04f - bob * Cos(4 * PI * u), 0), tilt,
            Foot(1, 0), Foot(-1, .5f), grip, rifle, hand, Sin(Tau * u));
    }

    private static Frame Reload(float u)
    {
        var (grip, rifle, hand) = Hold();
        // Tilt the rifle magazine-out, drop the left hand to the belt, seat a magazine, then return.
        float tilt = Smooth(Math.Clamp(u / .15f, 0, 1)) * (1 - Smooth(Math.Clamp((u - .82f) / .15f, 0, 1)));
        var tilted = Quaternion.Concatenate(rifle, Quaternion.CreateFromYawPitchRoll(-.3f * tilt, -.35f * tilt, .6f * tilt));
        var heldGrip = grip + new Vector3(.03f, .1f, -.04f) * tilt;
        var well = heldGrip + Vector3.Transform(new Vector3(0, -.12f, .06f), tilted);
        var fore = heldGrip + Vector3.Transform(new Vector3(0, -.02f, .24f), tilted);
        var pouch = new Vector3(.16f, -.34f, .12f);
        (float At, Vector3 Where)[] keys = [(0, hand), (.12f, fore), (.28f, well), (.45f, pouch), (.55f, pouch),
            (.72f, well), (.8f, well + new Vector3(0, -.03f, 0)), (.92f, fore), (1, hand)];
        int k = 1;
        while (k < keys.Length - 1 && u > keys[k].At) k++;
        var (a, b) = (keys[k - 1], keys[k]);
        var target = Vector3.Lerp(a.Where, b.Where, Smooth(Math.Clamp((u - a.At) / (b.At - a.At), 0, 1)));
        return new(new(0, .86f + .04f, 0), Quaternion.CreateFromAxisAngle(Vector3.UnitX, .06f * tilt), new(.11f, Ankle, -.02f),
            new(-.11f, Ankle, .04f), heldGrip, tilted, target, 0);
    }

    private static MotionClip Clip(Bone[] bones, string name, float seconds, bool loop, Func<float, Frame> pose)
    {
        int keys = Math.Max(8, (int)Ceiling(seconds * 40));
        var times = new float[keys + 1];
        var rotations = new Vector4[bones.Length][];
        var hips = new Vector4[keys + 1];
        for (int b = 0; b < bones.Length; b++) rotations[b] = new Vector4[keys + 1];
        var local = new Bone[bones.Length];
        for (int k = 0; k <= keys; k++)
        {
            float u = (float)k / keys;
            times[k] = u * seconds;
            // A loop ends on its first frame so the wrap is seamless.
            Solve(bones, pose(loop && k == keys ? 0 : u), local);
            for (int b = 0; b < bones.Length; b++)
            {
                var q = local[b].Rotation.AsVector4();
                // Keep consecutive keys in one hemisphere so linear keys take the short way round.
                if (k > 0 && Vector4.Dot(q, rotations[b][k - 1]) < 0) q = -q;
                rotations[b][k] = q;
            }
            hips[k] = new(local[Hips].Translation, 0);
        }
        var tracks = new List<BoneTrack> { new(Hips, TrackPath.Translation, Interpolation.Linear, times, hips) };
        for (int b = 1; b < bones.Length; b++)
            tracks.Add(new(b, TrackPath.Rotation, Interpolation.Linear, times, rotations[b]));
        return new MotionClip(name, [.. tracks]);
    }

    internal static void Solve(Bone[] bones, Frame f, Bone[] local)
    {
        var world = new Quaternion[bones.Length];
        var at = new Vector3[bones.Length];
        void Set(int bone, Quaternion rotation)
        {
            int parent = bones[bone].Parent;
            var parentRotation = parent < 0 ? Quaternion.Identity : world[parent];
            world[bone] = rotation;
            at[bone] = parent < 0 ? bones[bone].Translation : at[parent] + Vector3.Transform(bones[bone].Translation, parentRotation);
            local[bone] = bones[bone] with { Rotation = Local(parentRotation, rotation) };
        }
        Set(Root, Quaternion.Identity);
        local[Hips] = bones[Hips] with { Translation = f.Hips };
        world[Hips] = Quaternion.Slerp(Quaternion.Identity, f.Lean, .3f);
        at[Hips] = f.Hips;
        local[Hips] = local[Hips] with { Rotation = world[Hips] };
        Set(Spine, Quaternion.Slerp(Quaternion.Identity, f.Lean, .65f));
        Set(Chest, Quaternion.Concatenate(Quaternion.CreateFromAxisAngle(Vector3.UnitX, -.02f * f.Breath), f.Lean));
        Set(Head, Quaternion.Slerp(Quaternion.Identity, f.Lean, .3f));

        var knee = Vector3.Transform(Vector3.UnitZ, world[Hips]);
        Leg(ThighL, ShinL, FootL, f.AnkleL, f.FootL);
        Leg(ThighR, ShinR, FootR, f.AnkleR, f.FootR);
        void Leg(int thigh, int shin, int foot, Vector3 ankle, Vector2 sole)
        {
            Set(thigh, world[Hips]);
            var solved = TwoBonePose.Solve(at[thigh], ankle, knee, Thigh, Shin);
            var bend = Bend(at[thigh], solved, knee);
            Set(thigh, Aim(solved.Joint - at[thigh], bend));
            Set(shin, Aim(solved.End - solved.Joint, bend));
            Set(foot, Quaternion.CreateFromYawPitchRoll(sole.X, sole.Y, 0));
        }

        // Hands are given in the chest's frame. The right hand takes the rifle's orientation.
        var chest = world[Chest];
        Vector3 InChest(Vector3 p) => at[Chest] + Vector3.Transform(p, chest);
        var rifle = Quaternion.Concatenate(f.Rifle, chest);
        Arm(ArmR, ForearmR, HandR, InChest(f.Grip), new(-.8f, -1, -.4f), rifle);
        Arm(ArmL, ForearmL, HandL, InChest(f.HandL), new(.8f, -1, -.4f), rifle);
        void Arm(int arm, int forearm, int hand, Vector3 wrist, Vector3 pole, Quaternion palm)
        {
            Set(arm, chest);
            var bend = Vector3.Transform(pole, chest);
            var solved = TwoBonePose.Solve(at[arm], wrist, bend, UpperArm, Forearm);
            var elbow = Bend(at[arm], solved, bend);
            Set(arm, Aim(solved.Joint - at[arm], elbow));
            Set(forearm, Aim(solved.End - solved.Joint, elbow));
            Set(hand, palm);
        }
    }

    /// <summary>
    /// The direction a knee or elbow points away from the line through the root and the end. Both
    /// segments face it, so a limb never flips its twist when it swings past the body's forward axis.
    /// </summary>
    private static Vector3 Bend(Vector3 root, TwoBonePose solved, Vector3 pole)
    {
        var axis = solved.End - root;
        if (axis.LengthSquared() < 1e-10f) return pole;
        axis = Vector3.Normalize(axis);
        var offset = solved.Joint - root;
        var bend = offset - axis * Vector3.Dot(offset, axis);
        return bend.LengthSquared() > 1e-8f ? Vector3.Normalize(bend) : pole;
    }

    /// <summary>A rotation whose -Y axis points along <paramref name="down"/> and whose +Z leans toward the hint.</summary>
    private static Quaternion Aim(Vector3 down, Vector3 hint)
    {
        var y = -Vector3.Normalize(down);
        var z = hint - y * Vector3.Dot(hint, y);
        if (z.LengthSquared() < 1e-8f) z = Vector3.Cross(Vector3.UnitX, y);
        z = Vector3.Normalize(z);
        var x = Vector3.Cross(y, z);
        var m = new Matrix4x4(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1);
        return Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(m));
    }

    private static Quaternion Local(Quaternion parent, Quaternion world)
    {
        // Row vectors: world = local * parent.
        var m = Matrix4x4.CreateFromQuaternion(world) * Matrix4x4.CreateFromQuaternion(Quaternion.Inverse(parent));
        return Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(m));
    }
}
