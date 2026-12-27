using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// What an animator decides about a body, in its own frame on the ground: where the hips, the chest, the blade and the shield
/// are and where they point. Angles are yaw to the left, pitch forward and roll to the right. The skeleton follows by
/// inverse kinematics, so a blade travels exactly as drawn and stays on its path while two movements blend.
/// </summary>
internal record struct Pose
{
    public Vector3 Hips, Pelvis, Chest, Head;
    /// <summary>The middle of the grip. The blade points along Z with its edge toward -Y.</summary>
    public Vector3 Grip; public Quaternion Blade;
    /// <summary>The left fist and the board on that arm, which faces along Z. A longsword needs neither.</summary>
    public Vector3 Fist; public Quaternion Board;
    /// <summary>How far each elbow lifts to the side.</summary>
    public float ElbowR, ElbowL;

    public static Quaternion Edge(Vector3 tip, Vector3 edge) => Turn.FrameZY(tip, -edge);
    public static Quaternion Face(Vector3 normal, Vector3 up) => Turn.FrameZY(normal, up);

    public static Pose Lerp(in Pose a, in Pose b, float t) => t <= 0 ? a : t >= 1 ? b : new()
    {
        Hips = Vector3.Lerp(a.Hips, b.Hips, t), Pelvis = Vector3.Lerp(a.Pelvis, b.Pelvis, t), Chest = Vector3.Lerp(a.Chest, b.Chest, t), Head = Vector3.Lerp(a.Head, b.Head, t),
        Grip = Vector3.Lerp(a.Grip, b.Grip, t), Blade = Quaternion.Normalize(Quaternion.Slerp(a.Blade, b.Blade, t)),
        Fist = Vector3.Lerp(a.Fist, b.Fist, t), Board = Quaternion.Normalize(Quaternion.Slerp(a.Board, b.Board, t)),
        ElbowR = float.Lerp(a.ElbowR, b.ElbowR, t), ElbowL = float.Lerp(a.ElbowL, b.ElbowL, t),
    };

    /// <summary>Move the trunk and carry the head and both hands along, as a push or a bow does.</summary>
    /// <param name="hips">Metres.</param>
    /// <param name="lean">What the chest turns by: yaw to the left, pitch forward, roll to the right.</param>
    /// <param name="follow">How far the hands go along. At zero they stay where they are.</param>
    public readonly Pose Lean(Vector3 hips, Vector3 lean, float follow = 1)
    {
        var pivot = Hips; var turn = Turn.About(lean); var part = Quaternion.Slerp(Quaternion.Identity, turn, follow);
        return this with
        {
            Hips = Hips + hips, Pelvis = Pelvis + lean * .45f, Chest = Chest + lean, Head = Head + lean * .5f,
            Grip = pivot + Vector3.Transform(Grip - pivot, part) + hips * follow, Blade = Quaternion.Normalize(part * Blade),
            Fist = pivot + Vector3.Transform(Fist - pivot, part) + hips * follow, Board = Quaternion.Normalize(part * Board),
        };
    }

    /// <summary>Take the shield arm from another pose.</summary>
    public readonly Pose WithShield(in Pose other, float t) => this with
    {
        Fist = Vector3.Lerp(Fist, other.Fist, t), Board = Quaternion.Normalize(Quaternion.Slerp(Board, other.Board, t)), ElbowL = float.Lerp(ElbowL, other.ElbowL, t)
    };
}

/// <summary>
/// Hands that let go of what they hold: the sword hangs at the left hip and the shield on the back. Each goes from 0, in the
/// hand, to 1, put away. Free hands still go to <see cref="Pose.Grip"/> and <see cref="Pose.Fist"/>.
/// </summary>
/// <param name="Palm">How the free left hand lies, as a blade in it would.</param>
internal readonly record struct Packed(float Sword, float Shield, Quaternion Palm)
{
    /// <summary>The grip of the sword at the hip, in the frame of the hips, and the shield on the back, in the frame of the chest.</summary>
    public static readonly Vector3 Hip = new(.232f, .035f, .122f), Back = new(0, -.03f, -.163f);
    public static readonly Quaternion HipTurn = Turn.FrameZY(new(.07f, -.75f, -.66f), new(0, .66f, -.75f)), BackTurn = Turn.FrameZY(-Vector3.UnitZ, new(.10f, 1, 0));
    /// <summary>The hand that reaches across to the hip.</summary>
    public static readonly Quaternion HipHand = Turn.FrameZY(new(.07f, -.75f, -.66f), new(-.75f, .35f, .35f));
}

/// <summary>A hand on a grip and the blade in it, how far the forearm rolls for it, and how far the wrist has to bend.</summary>
internal readonly record struct Held(Quaternion Hand, Quaternion Blade, float Twist, float Fold);

/// <summary>
/// The outside of the plate on a trunk, which arms have to go around. The measures are those that Harness.Trunk in Art/knight forges its shell
/// and its hoops over: half the width, and how deep it is in front and behind.
/// </summary>
internal readonly struct Cuirass(JointPose hips, JointPose belly, JointPose chest)
{
    /// <summary>How thick an upper arm, a forearm and a fist are in their own plate.</summary>
    public const float Upper = .058f, Lower = .052f, Fist = .066f;
    private const float Middle = -.006f, Edge = .035f;
    private static readonly (float Y, float Side, float Front, float Back)[] Breast = [(1.03f, .156f, .121f, .117f), (1.09f, .151f, .121f, .112f), (1.16f, .159f, .134f, .120f), (1.25f, .176f, .154f, .134f), (1.33f, .187f, .162f, .146f), (1.41f, .190f, .149f, .148f), (1.47f, .172f, .124f, .134f), (1.53f, .142f, .098f, .110f), (1.62f, .100f, .098f, .100f)];
    private static readonly (float Y, float Side, float Front, float Back)[] Hoops = [(.86f, .224f, .178f, .184f), (.95f, .203f, .158f, .166f), (1.02f, .176f, .138f, .140f), (1.08f, .157f, .126f, .118f)];

    /// <summary>The way out for a ball that is partly inside, or nothing for one that is not.</summary>
    public Vector3 Out(Vector3 at, float radius)
    {
        if (Vector3.DistanceSquared(at, chest.Position) > .49f + radius) return default;
        var way = Part(chest, Rig.Chest, Breast, 1.17f, 1.62f, at, radius);
        var other = Part(belly, Rig.Belly, Breast, 1.05f, 1.17f, at, radius); if (other.LengthSquared() > way.LengthSquared()) way = other;
        other = Part(hips, Rig.Hips, Hoops, .88f, 1.05f, at, radius); return other.LengthSquared() > way.LengthSquared() ? other : way;
    }

    private static Vector3 Part(JointPose joint, int bone, (float Y, float Side, float Front, float Back)[] marks, float low, float high, Vector3 at, float radius)
    {
        var p = Vector3.Transform(at - joint.Position, Quaternion.Conjugate(joint.Rotation)) + Rig.At(bone); float sure = Turn.Smooth(low - Edge, low, p.Y) * (1 - Turn.Smooth(high, high + Edge, p.Y)); if (sure <= 0) return default;
        int i = 1; while (i < marks.Length - 1 && p.Y > marks[i].Y) i++; var (a, b) = (marks[i - 1], marks[i]); float t = Math.Clamp((p.Y - a.Y) / (b.Y - a.Y), 0, 1), z = p.Z - Middle;
        float wide = float.Lerp(a.Side, b.Side, t) + radius, front = float.Lerp(a.Front, b.Front, t) + radius, back = float.Lerp(a.Back, b.Back, t) + radius, deep = z > 0 ? front : back; if (p.X * p.X / (wide * wide) + z * z / (deep * deep) >= 1) return default;
        // Seen from the spine, so that whatever is in the middle comes out in front, where hands belong.
        var from = new Vector2(p.X, z); var way = from + new Vector2(0, .11f); way = way.LengthSquared() < 1e-4f ? Vector2.UnitY : Vector2.Normalize(way); float To(float deep)
        {
            float k = way.X * way.X / (wide * wide) + way.Y * way.Y / (deep * deep), l = from.X * way.X / (wide * wide) + from.Y * way.Y / (deep * deep), m = from.X * from.X / (wide * wide) + from.Y * from.Y / (deep * deep) - 1; return (Sqrt(Max(0, l * l - k * m)) - l) / k;
        }
        float far = To(front); if (from.Y + way.Y * far < 0) far = To(back); return Vector3.Transform(new Vector3(way.X, 0, way.Y) * (far * sure), joint.Rotation);
    }
}

/// <summary>Turns a <see cref="Pose"/> and two soles into the local transforms of the skeleton.</summary>
internal static class Skeleton
{
    // How far a trailing foot rolls up over its ball before the hips have to follow.
    private const float Raised = .92f;
    // The armour that stands where the shield swings: a bone, a place in its frame and a radius. The shield arm itself lies in the straps.
    private static readonly (int Bone, Vector3 At, float Radius)[] Plated =
    [
        (Rig.CopL, new(0, 0, -.01f), .150f), (Rig.LameL, new(.002f, -.06f, -.008f), .130f), (Rig.LameL, new(.008f, -.13f, -.008f), .122f), (Rig.LameL, new(.010f, -.19f, -.004f), .108f),
        (Rig.Chest, new(.070f, .04f, .006f), .200f), (Rig.Chest, new(-.070f, .04f, .006f), .200f), (Rig.Chest, new(.055f, -.12f, .008f), .190f), (Rig.Belly, new(.030f, -.06f, .010f), .185f), (Rig.Hips, new(.060f, -.02f, 0), .205f),
        (Rig.TassetL, new(.030f, -.08f, .060f), .128f), (Rig.TassetL, new(.030f, -.17f, .060f), .128f), (Rig.ThighL, new(.022f, -.18f, -.004f), .140f), (Rig.ThighL, new(.018f, -.32f, 0), .118f), (Rig.KneeL, new(.020f, .01f, .030f), .108f),
        (Rig.Head, new(0, .02f, .020f), .158f), (Rig.Head, new(0, .11f, .010f), .150f), (Rig.Neck, new(0, .01f, .010f), .135f),
    ];
    // How far the heel stands behind the ankle.
    private const float Back = .055f;

    /// <param name="paired">The left hand holds the end of the grip instead of a shield.</param>
    /// <param name="arms">The length of the arms against the bind pose.</param>
    /// <param name="legs">The length of the legs against the bind pose.</param>
    /// <param name="last">What the last tick leaves to this one, for a body in motion: where both elbows pointed, right first, so that they do not flip over when two answers are equally good, and how far the legs held the hips back, so that these do not snap out of it. Last comes how far each forearm is rolled.</param>
    /// <param name="span">Where along the weapon a paired left hand holds it, in metres from the right one.</param>
    /// <param name="broad">How much farther each shoulder stands from the neck than in the bind pose, in metres.</param>
    /// <param name="plated">The trunk wears plate that arms and weapons go around, see <see cref="Cuirass"/>.</param>
    /// <param name="heel">The rear end of the weapon along its axis, measured from the right hand.</param>
    public static void Solve(in Pose pose, Sole left, Sole right, bool paired, Span<Bone> local, float arms = 1, float legs = 1, Span<Vector3> last = default, Packed packed = default, float span = -.155f, float broad = 0, bool plated = false, float heel = 0)
    {
        float upperArm = Rig.UpperArm * arms, forearm = Rig.Forearm * arms, thighLong = Rig.Thigh * legs, shinLong = Rig.Shin * legs;
        Span<Quaternion> turn = stackalloc Quaternion[Rig.Count]; Span<Vector3> at = stackalloc Vector3[Rig.Count];
        void Set(Span<Quaternion> turn, Span<Vector3> at, Span<Bone> local, int bone, Quaternion world)
        {
            var bind = Rig.Bind[bone]; int parent = bind.Parent; turn[bone] = world;
            var offset = bind.Translation * (bone switch
            {
                Rig.ForeL or Rig.ForeR or Rig.HandL or Rig.HandR or Rig.CouterL or Rig.CouterR or Rig.Shield => arms,
                Rig.ShinL or Rig.ShinR or Rig.FootL or Rig.FootR or Rig.KneeL or Rig.KneeR => legs, _ => 1
            });
            offset.X += bone switch { Rig.ArmL or Rig.CopL or Rig.LameL => broad, Rig.ArmR or Rig.CopR or Rig.LameR => -broad, _ => 0 };
            at[bone] = at[parent] + Vector3.Transform(offset, turn[parent]);
            local[bone] = bind with { Translation = offset, Rotation = Turn.Between(turn[parent], world) };
        }
        turn[0] = Quaternion.Identity; local[0] = Rig.Bind[0];
        Quaternion pelvis = Turn.About(pose.Pelvis), chest = Turn.About(pose.Chest), head = Turn.About(pose.Head);
        var held = last.Length > 2 ? last[2] : default; var hips = Within(pose.Hips, ref held); if (last.Length > 2) last[2] = held; turn[Rig.Hips] = pelvis; at[Rig.Hips] = hips; local[Rig.Hips] = Rig.Bind[Rig.Hips] with { Translation = hips, Rotation = pelvis };
        Set(turn, at, local, Rig.Spine, Quaternion.Slerp(pelvis, chest, .30f));
        Set(turn, at, local, Rig.Belly, Quaternion.Slerp(pelvis, chest, .68f));
        Set(turn, at, local, Rig.Chest, chest);
        Set(turn, at, local, Rig.Neck, Quaternion.Slerp(chest, head, .45f));
        Set(turn, at, local, Rig.Head, head); var face = at[Rig.Head] + Vector3.Transform(new(0, .06f, .09f), turn[Rig.Head]);

        Leg(turn, at, local, Rig.ThighL, left, 1); Leg(turn, at, local, Rig.ThighR, right, -1);
        void Leg(Span<Quaternion> turn, Span<Vector3> at, Span<Bone> local, int thigh, Sole sole, float side)
        {
            Set(turn, at, local, thigh, turn[Rig.Hips]);
            var hip = at[thigh]; var facing = Turn.Yaw(sole.Yaw); var ball = sole.At + Vector3.Transform(new(0, .02f, Rig.Ball), facing);
            float Longest = (thighLong + shinLong) * .994f;
            // A leg that cannot reach raises its heel and rolls over the ball of the foot, as a trailing leg does.
            // With its toes up it stands on the heel, which reaches a little farther ahead.
            Vector3 AnkleAt(float heel) => heel < 0 ? sole.At + Vector3.Transform(new(0, .01f, -Back), facing) + Vector3.Transform(new(0, Rig.Ankle - .01f, Back), facing * Quaternion.CreateFromAxisAngle(Vector3.UnitX, heel))
                : ball + Vector3.Transform(new(0, Rig.Ankle - .02f, -Rig.Ball), facing * Quaternion.CreateFromAxisAngle(Vector3.UnitX, heel));
            float heel = sole.Heel;
            if (Vector3.Distance(hip, AnkleAt(heel)) > Longest)
            {
                float low = heel, high = Max(heel, Raised);
                for (int i = 0; i < 9; i++) { float middle = (low + high) / 2; if (Vector3.Distance(hip, AnkleAt(middle)) > Longest) low = middle; else high = middle; }
                heel = high;
            }
            var pole = Vector3.Transform(new Vector3(side * .16f, 0, 1), Quaternion.Slerp(turn[Rig.Hips], facing, .62f));
            var bent = TwoBonePose.Solve(hip, AnkleAt(heel), pole, thighLong, shinLong);
            var knee = Bend(hip, bent, pole);
            Set(turn, at, local, thigh, Turn.FrameYZ(hip - bent.Joint, knee)); Set(turn, at, local, thigh + 1, Turn.FrameYZ(bent.Joint - bent.End, knee));
            Set(turn, at, local, thigh + 2, facing * Quaternion.CreateFromAxisAngle(Vector3.UnitX, heel));
            Set(turn, at, local, thigh + 3, facing * Quaternion.CreateFromAxisAngle(Vector3.UnitX, Math.Clamp(heel * .15f, -.5f, .5f)));
            bool isLeft = side > 0;
            Set(turn, at, local, isLeft ? Rig.KneeL : Rig.KneeR, Quaternion.Slerp(turn[thigh], turn[thigh + 1], .5f));
            // The thigh plate lifts with the leg and hangs when the leg swings back.
            var swing = Quaternion.Slerp(turn[Rig.Hips], turn[thigh], Vector3.Dot(Vector3.Transform(-Vector3.UnitY, turn[thigh]), Vector3.Transform(Vector3.UnitZ, turn[Rig.Hips])) > 0 ? 1.02f : .30f);
            Set(turn, at, local, isLeft ? Rig.TassetL : Rig.TassetR, swing);
        }

        // The hips give way to a leg that is stretched to its end, so a long step pulls the body down and no foot leaves its place.
        Vector3 Within(Vector3 hips, ref Vector3 held)
        {
            float longest = (thighLong + shinLong) * .992f; var wanted = hips; hips += held * .88f; const float Give = .012f;
            for (int pass = 0; pass < 4; pass++) for (int i = 0; i < 2; i++)
            {
                var sole = i == 0 ? left : right; var joint = Vector3.Transform(Rig.Bind[i == 0 ? Rig.ThighL : Rig.ThighR].Translation, pelvis); float heel = Max(sole.Heel, Raised);
                var ankle = sole.At + Vector3.Transform(new Vector3(0, .02f, Rig.Ball) + Vector3.Transform(new(0, Rig.Ankle - .02f, -Rig.Ball), Quaternion.CreateFromAxisAngle(Vector3.UnitX, heel)), Turn.Yaw(sole.Yaw));
                var stretch = hips + joint - ankle; float far = stretch.Length(); float over = (far - longest) / Give; if (over < -6) continue; float ground = 1 - sole.Loose; ground *= ground;
                // A foot that is still in the air lets the body sink toward it, and only one on the ground holds it back.
                hips -= stretch * new Vector3(ground * ground * ground, 1, ground * ground * ground) * (Give * (over > 8 ? over : Log(1 + Exp(over))) / far * ground);
            }
            held = hips - wanted; const float Most = .30f; if (held.Length() > Most) held *= Most / held.Length(); return wanted + held;
        }

        // Sword arm. The hand sits on the grip and the grip slides a little in the fist, so the wrist never breaks.
        var rolls = last.Length > 6 ? last[6] : new(float.NaN); var sword = pose.Blade; var grip = pose.Grip;
        Cuirass? cuirass = plated && packed.Sword == 0 ? new(new(at[Rig.Hips], turn[Rig.Hips]), new(at[Rig.Belly], turn[Rig.Belly]), new(at[Rig.Chest], turn[Rig.Chest])) : null;
        // The pommel passes close to the visor on an overhead blow. Check the whole grip as it turns.
        var helm = at[Rig.Head] + Vector3.Transform(new(0, .05f, .02f), turn[Rig.Head]);
        Vector3 ClearHelm(Vector3 grip, Vector3 along)
        {
            var near = grip + along * Math.Clamp(Vector3.Dot(helm - grip, along), heel, .8f) - helm;
            float space = near.Length();
            return space is > .001f and < .18f ? near * ((.18f - space) / space) : default;
        }
        if (paired && cuirass is { } steel)
        {
            // Two hands on one grip cannot always pass around a breastplate where they were drawn. Then they carry the weapon out until fists and arms are clear.
            // It begins with what the last tick needed, so the arms do not twitch between two ways out, and three looks a tick are enough.
            const float Ease = .93f; var kept = last.Length > 3 ? last[3] * Ease : default; var moved = kept; Span<Vector3> trial = stackalloc Vector3[2];
            for (int pass = last.Length > 3 ? 7 : 0; pass < 10; pass++)
            {
                if (last.Length > 1) last[..2].CopyTo(trial); else trial.Clear(); var roll = rolls; var blade = pose.Blade; Sword(turn, at, local, Rig.ClavR, grip + moved, ref blade, false, pose.ElbowR, -1, trial[..1], ref roll.X); Set(turn, at, local, Rig.Sword, blade);
                blade = turn[Rig.Sword]; var along = Vector3.Transform(Vector3.UnitZ, blade); var goal = at[Rig.Sword] + along * span;
                Sword(turn, at, local, Rig.ClavL, goal, ref blade, false, pose.ElbowL, 1, trial[1..], ref roll.Y);
                Vector3 most = default; foreach (int arm in (ReadOnlySpan<int>)[Rig.ArmL, Rig.ArmR]) for (int k = 0; k < 7; k++)
                {
                    var way = k == 6 ? steel.Out(at[arm + 2] + Vector3.Transform(new(0, -Rig.Palm, 0), turn[arm + 2]), Cuirass.Fist) : Beside(steel, at[arm], at[arm + 1], at[arm + 2], k); if (way.LengthSquared() > most.LengthSquared()) most = way;
                }
                // Keep the heel of the weapon outside the armour too. A pole extends well behind the lower hand.
                var pommel = at[Rig.Sword] + along * heel;
                for (float z = 0; z < .08f - heel; z += .055f)
                {
                    var way = steel.Out(pommel + along * z, .024f);
                    if (way.LengthSquared() > most.LengthSquared()) most = way;
                }
                var away = ClearHelm(at[Rig.Sword], along);
                if (away.LengthSquared() > most.LengthSquared()) most = away;
                // At full extension let the leading hand give ground so the other one can still close on the grip.
                var miss = at[Rig.HandL] + Vector3.Transform(new(0, -Rig.Palm, 0), turn[Rig.HandL]) - goal;
                if (miss.LengthSquared() > .0001f && most.LengthSquared() < .000025f) most = miss;
                if (most.LengthSquared() < 1e-6f) break; moved += most * .9f; if (moved.Length() > .30f) moved *= .30f / moved.Length();
            }
            if (last.Length > 3) { var change = moved - kept; if (change.Length() > .08f) moved = kept + change * (.08f / change.Length()); last[3] = moved; }
            grip += moved;
        }
        else if (cuirass is { } plate)
        {
            grip += plate.Out(grip, Cuirass.Fist);
            var along = Vector3.Transform(Vector3.UnitZ, sword);
            grip += plate.Out(grip + along * heel, .024f);
            grip += ClearHelm(grip, along);
        }
        Sword(turn, at, local, Rig.ClavR, grip, ref sword, false, pose.ElbowR, -1, last.Length > 0 ? last[..1] : default, ref rolls.X);
        Set(turn, at, local, Rig.Sword, sword);
        if (paired)
        {
            var blade = sword; var pommel = at[Rig.Sword] + Vector3.Transform(new(0, 0, span), blade);
            Sword(turn, at, local, Rig.ClavL, pommel, ref blade, false, pose.ElbowL, 1, last.Length > 0 ? last[1..2] : default, ref rolls.Y);
            Set(turn, at, local, Rig.Shield, turn[Rig.ForeL]);
        }
        else
        {
            bool free = packed.Shield > .5f;
            var guard = pose;
            if (cuirass is { } shell) guard.Fist += shell.Out(guard.Fist, Cuirass.Fist);
            Board(turn, at, local, guard, last.Length > 0 && !free ? last[1..2] : default, last.Length > 5 ? last[3..6] : default);
            if (packed.Shield > 0)
            {
                // Between the arm that carries the board and the free one.
                Quaternion clavicle = turn[Rig.ClavL], upper = turn[Rig.ArmL], fore = turn[Rig.ForeL], hand = turn[Rig.HandL], strap = Turn.Between(fore, turn[Rig.Shield]);
                var palm = packed.Palm; Sword(turn, at, local, Rig.ClavL, pose.Fist, ref palm, true, pose.ElbowL, 1, last.Length > 0 && free ? last[1..2] : default, ref rolls.Y);
                Set(turn, at, local, Rig.ClavL, Quaternion.Slerp(clavicle, turn[Rig.ClavL], packed.Shield)); Set(turn, at, local, Rig.ArmL, Quaternion.Slerp(upper, turn[Rig.ArmL], packed.Shield)); Set(turn, at, local, Rig.ForeL, Quaternion.Slerp(fore, turn[Rig.ForeL], packed.Shield)); Set(turn, at, local, Rig.HandL, Quaternion.Slerp(hand, turn[Rig.HandL], packed.Shield));
                Set(turn, at, local, Rig.Shield, turn[Rig.ForeL] * strap); Stow(turn, at, local, Rig.Shield, Rig.Chest, Packed.Back, Packed.BackTurn, packed.Shield);
                Cops(turn, at, local, Rig.ClavL, turn[Rig.ForeL]);
            }
        }
        if (last.Length > 6) last[6] = rolls;
        if (packed.Sword > 0) Stow(turn, at, local, Rig.Sword, Rig.Hips, Packed.Hip, Packed.HipTurn, packed.Sword);

        static void Stow(Span<Quaternion> turn, Span<Vector3> at, Span<Bone> local, int bone, int on, Vector3 place, Quaternion facing, float weight)
        {
            int parent = Rig.Bind[bone].Parent; at[bone] = Vector3.Lerp(at[bone], at[on] + Vector3.Transform(place, turn[on]), weight); turn[bone] = Quaternion.Normalize(Quaternion.Slerp(turn[bone], turn[on] * facing, weight));
            local[bone] = local[bone] with { Translation = Vector3.Transform(at[bone] - at[parent], Quaternion.Conjugate(turn[parent])), Rotation = Turn.Between(turn[parent], turn[bone]) };
        }

        void Sword(Span<Quaternion> turn, Span<Vector3> at, Span<Bone> local, int clavicle, Vector3 grip, ref Quaternion blade, bool palm, float elbow, float side, Span<Vector3> last, ref float rolled)
        {
            var rest = Shoulder(turn, at, local, clavicle, grip, side); var was = last.Length > 0 ? last[0] : default; float before = rolled;
            var held = new Held(blade * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -.45f), blade, 0, 0); Vector3 wrist = default, bend = default;
            for (int i = 0; i < 6; i++)
            {
                var next = Reached(rest, grip + Vector3.Transform(new(0, Rig.Palm, 0), held.Hand)); wrist = i < 2 ? next : (wrist + next) / 2;
                bend = Elbow(rest, wrist, blade, palm, before, turn[Rig.Chest], at[Rig.Chest], elbow, side, was, bend); held = Fist(blade, TwoBonePose.Solve(rest, wrist, bend, upperArm, forearm).Joint - wrist, bend, palm, before);
            }
            var bent = Steady(rest, wrist, TwoBonePose.Solve(rest, wrist, bend, upperArm, forearm), bend, last); bend = Bend(rest, bent, bend);
            held = Fist(blade, bent.Joint - bent.End, bend, palm, before); blade = held.Blade; var hand = held.Hand; float twist = rolled = held.Twist; bend = -bend; var straight = Turn.FrameYZ(bent.Joint - bent.End, bend);
            Set(turn, at, local, clavicle + 1, Turn.FrameYZ(rest - bent.Joint, bend));
            Set(turn, at, local, clavicle + 2, Quaternion.Normalize(straight * Quaternion.CreateFromAxisAngle(Vector3.UnitY, twist * .72f)));
            Set(turn, at, local, clavicle + 3, hand);
            Cops(turn, at, local, clavicle, straight);
        }

        // The way out for one of six places along an arm that is too close to the plate, from the middle of the upper arm to the wrist.
        static Vector3 Beside(in Cuirass plate, Vector3 shoulder, Vector3 elbow, Vector3 wrist, int k) => k < 3 ? plate.Out(Vector3.Lerp(shoulder, elbow, .50f + .25f * k), Cuirass.Upper) : plate.Out(Vector3.Lerp(elbow, wrist, .33f * (k - 2)), Cuirass.Lower);

        // How a fist holds a grip at the end of a forearm. The forearm rolls until the thumb is on the side of the blade, the grip slides in the fist, and the
        // wrist bends for the rest. What a wrist cannot do the blade has to do without. A sword has two edges, so it rolls along with the hand.
        static Held Fist(Quaternion blade, Vector3 forearm, Vector3 bend, bool palm, float before)
        {
            const float Rolls = 1.60f, Rolling = .42f, Bends = 1.05f; var straight = Turn.FrameYZ(forearm, -bend);
            if (palm)
            {
                var along = Vector3.Transform(Vector3.Normalize(forearm), Quaternion.Conjugate(blade)); float lean = Math.Clamp(Atan2(along.Z, along.Y), -1.22f, .30f);
                var off = Turn.Between(straight, blade * Quaternion.CreateFromAxisAngle(Vector3.UnitX, lean)); float roll = Turn.TwistY(off); var swung = Quaternion.Conjugate(Quaternion.CreateFromAxisAngle(Vector3.UnitY, roll)) * off; if (swung.W < 0) swung = Quaternion.Negate(swung);
                float folds = 2 * Acos(Min(1, swung.W)), rolled = Math.Clamp(roll, -Rolls, Rolls); if (folds > Bends) swung = Quaternion.Slerp(Quaternion.Identity, swung, Bends / folds);
                var laid = Quaternion.Normalize(straight * Quaternion.CreateFromAxisAngle(Vector3.UnitY, rolled) * swung); return new(laid, Quaternion.Normalize(laid * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -lean)), rolled, folds + Abs(roll - rolled));
            }
            var tip = Vector3.Transform(Vector3.UnitZ, blade); var seen = Vector3.Transform(tip, Quaternion.Conjugate(straight));
            // Nearly in line with the forearm it fits every roll, and the easiest one is the best.
            // With the blade behind the thumb it stays on the side it came from, and it takes its time.
            float twist = Atan2(seen.X, seen.Z + .30f); if (Abs(twist) > 2.5f && twist * before < -.8f) twist = -twist;
            twist = Math.Clamp(twist, -Rolls, Rolls); if (float.IsFinite(before)) twist = Math.Clamp(twist, before - Rolling, before + Rolling); float slide = Math.Clamp(Asin(Math.Clamp(seen.Y, -1, 1)), -1.22f, .30f);
            var hand = straight * Quaternion.CreateFromAxisAngle(Vector3.UnitY, twist); var sword = hand * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -slide);
            var fold = Turn.Arc(Vector3.Transform(Vector3.UnitZ, sword), tip); float angle = 2 * Acos(Min(1, Abs(fold.W))); if (angle > Bends) fold = Quaternion.Slerp(Quaternion.Identity, fold, Bends / angle);
            return new(Quaternion.Normalize(fold * hand), Quaternion.Normalize(fold * sword), twist, angle);
        }

        // An arm is never quite straight. Close to its full length the hand lags behind what it is asked for, so the elbow does not snap open and shut.
        Vector3 Reached(Vector3 rest, Vector3 wrist)
        {
            float full = upperArm + forearm, free = full * .925f, most = full * .986f; var way = wrist - rest; float far = way.Length(); if (far <= free) return wrist;
            return rest + way * ((free + (most - free) * (1 - Exp((free - far) / (most - free)))) / far);
        }

        // Where the elbow goes: the place in which shoulder, forearm and wrist together are the least strained. It hangs behind a hand at the hip,
        // below one before the chest, and stands out to the side of one over the head.
        Vector3 Elbow(Vector3 rest, Vector3 wrist, Quaternion blade, bool palm, float before, Quaternion chest, Vector3 middle, float lift, float side, Vector3 was, Vector3 near)
        {
            var axis = wrist - rest; float far = axis.Length(); axis /= far; float along = (upperArm * upperArm - forearm * forearm + far * far) / (2 * far), off = Sqrt(Max(0, upperArm * upperArm - along * along));
            var way = Vector3.Transform(axis, Quaternion.Conjugate(chest)); var easy = new Vector3(side * (.34f + .40f * Max(0, way.Y) + .60f * lift), -way.Z - .30f + .55f * lift, way.Y - .12f);
            var first = Vector3.Transform(easy, chest); first -= axis * Vector3.Dot(first, axis); if (first.LengthSquared() < 1e-5f) first = Vector3.Transform(-Vector3.UnitY, chest) - axis * Vector3.Dot(axis, Vector3.Transform(-Vector3.UnitY, chest)); first = Vector3.Normalize(first); var second = Vector3.Cross(axis, first);
            if (was.LengthSquared() > .02f) { was -= axis * Vector3.Dot(was, axis); if (was.LengthSquared() > .02f) was = Vector3.Normalize(was); else was = default; }
            var toChest = Quaternion.Conjugate(chest); const float Clear = 26, Visor = .27f;
            float Strain(float angle)
            {
                var (sin, cos) = SinCos(angle); var bend = first * cos + second * sin; var joint = rest + axis * along + bend * off; var fore = Vector3.Normalize(joint - wrist);
                var held = Fist(blade, fore, bend, palm, before); float turned = Abs(held.Twist), folded = Min(held.Fold, 1.05f);
                var body = Vector3.Transform(joint - middle, toChest); float inside = Max(0, .235f - side * body.X) * Max(0, 1 - Abs(body.Z) / .20f) * (body.Y < .12f ? 1 : 0);
                float high = Max(0, Vector3.Transform(bend, toChest).Y - .15f - 1.2f * Max(0, way.Y) - 1.1f * Max(0, lift));
                float strain = .80f * (1 - cos) + .16f * turned * turned + 1.5f * Pow(Max(0, turned - 1.15f), 2) + .80f * folded * folded + 1.6f * Pow(Max(0, folded - .45f), 2) + .9f * (held.Fold - folded) + 1.2f * high + 9 * inside;
                if (cuirass is { } plate)
                {
                    for (int k = 0; k < 6; k++) strain += Clear * Beside(plate, rest, joint, wrist, k).Length();
                    // Around the plate must not mean across the visor.
                    for (int k = 0; k < 3; k++) strain += Clear * Max(0, Visor - Vector3.Distance(Vector3.Lerp(joint, wrist, .3f * k), face));
                }
                return was == default ? strain : strain + .35f * (1 - Vector3.Dot(was, bend));
            }
            float best = 0, least;
            if (near == default) { least = Strain(0); for (int i = 1; i < 20; i++) { float angle = i * Tau / 20, strain = Strain(angle); if (strain < least) (least, best) = (strain, angle); } }
            else { best = Atan2(Vector3.Dot(near, second), Vector3.Dot(near, first)); least = Strain(best); }
            for (float step = near == default ? .16f : .08f; step > .003f; step *= .5f) { float up = Strain(best + step), down = Strain(best - step); if (up < least && up <= down) (least, best) = (up, best + step); else if (down < least) (least, best) = (down, best - step); }
            { const float H = .02f; float up = Strain(best + H), down = Strain(best - H), curve = up + down - 2 * least; if (curve > 1e-7f) best += Math.Clamp(.5f * H * (down - up) / curve, -H, H); }
            var (s, c) = SinCos(best); return first * c + second * s;
        }

        void Board(Span<Quaternion> turn, Span<Vector3> at, Span<Bone> local, in Pose pose, Span<Vector3> last, Span<Vector3> kept)
        {
            var before = last.Length > 0 ? last[0] : default; if (broad <= 0 || packed.Shield > 0) { if (kept.Length > 0) kept.Clear(); Strapped(turn, at, local, pose.Fist, pose.Board, Quaternion.Identity, pose.ElbowL, last); return; }
            // It begins with what the last tick needed, so the arm does not twitch between two ways out.
            const float Ease = .93f; Vector3 moved = default, turned = default, played = default; if (kept.Length > 0) (moved, turned, played) = (kept[0] * Ease, kept[1] * Ease, kept[2] * Ease);
            for (int pass = 0; pass < 14; pass++)
            {
                if (last.Length > 0) last[0] = before;
                Strapped(turn, at, local, pose.Fist + moved, Spin.Turned(pose.Board, turned), Spin.Turned(Quaternion.Identity, played), pose.ElbowL, last);
                // A man in wide armour holds his shield clear of it. The board turns away from the plates on its own arm, which go where the arm
                // goes, and the arm gives way to those on his body.
                var facing = turn[Rig.Shield]; float close = 0, deep = 0; Vector3 lever = default;
                foreach (var (bone, place, radius) in Plated)
                {
                    var l = Vector3.Transform(at[bone] + Vector3.Transform(place, turn[bone]) - at[Rig.Shield], Quaternion.Conjugate(facing));
                    float y = Math.Clamp(l.Y, -.40f, .285f), wide = Heater.Half(y), x = Math.Clamp(l.X, -wide, wide), beside = (l.X - x) * (l.X - x) + (l.Y - y) * (l.Y - y); if (beside >= radius * radius) continue;
                    float into = l.Z + Sqrt(radius * radius - beside) + .004f - Heater.Back(x, y);
                    if (bone is not (Rig.CopL or Rig.LameL)) deep = Max(deep, into); else if (into > close) (close, lever) = (into, new(x, y, 0));
                }
                if (Max(close, deep) < .0015f) break;
                if (deep > 0) moved = Within(moved + Vector3.Transform(new(0, 0, deep * .8f), facing), default, .26f);
                if (close > 0 && lever.LengthSquared() > 1e-4f)
                {
                    // The straps give a little, and the forearm turns for the rest.
                    float by = Min(.12f, close * .8f / lever.Length()); var axis = Vector3.Transform(Vector3.Normalize(new Vector3(lever.Y, -lever.X, 0)), facing);
                    played = Within(played + axis * (by * .6f), default, .26f); turned = Within(turned + axis * (by * .4f), default, .60f);
                }
            }
            if (kept.Length == 0) return;
            (kept[0], kept[1], kept[2]) = (Within(moved, kept[0], .060f), Within(turned, kept[1], .17f), Within(played, kept[2], .10f)); if (last.Length > 0) last[0] = before;
            Strapped(turn, at, local, pose.Fist + kept[0], Spin.Turned(pose.Board, kept[1]), Spin.Turned(Quaternion.Identity, kept[2]), pose.ElbowL, last);

            static Vector3 Within(Vector3 p, Vector3 middle, float most) { var way = p - middle; float far = way.Length(); return far <= most ? p : middle + way * (most / far); }
        }

        void Strapped(Span<Quaternion> turn, Span<Vector3> at, Span<Bone> local, Vector3 fist, Quaternion board, Quaternion play, float lift, Span<Vector3> last)
        {
            var chest = turn[Rig.Chest];
            var rest = Shoulder(turn, at, local, Rig.ClavL, fist, 1);
            // The forearm lies across the back of the board, so the board decides where the elbow goes.
            var across = Vector3.Transform(Vector3.Normalize(new Vector3(1, -.30f + .6f * lift, -.12f)), board);
            var wrist = Reached(rest, fist + across * Rig.Palm); var elbow = wrist + across * forearm;
            var natural = Vector3.Transform(new Vector3(.55f, -.75f, -.35f), chest);
            var pole = Vector3.Normalize(elbow - (rest + wrist) / 2) + natural * .25f;
            var bent = Steady(rest, wrist, TwoBonePose.Solve(rest, wrist, pole, upperArm, forearm), pole, last); var bend = -Bend(rest, bent, pole);
            Set(turn, at, local, Rig.ArmL, Turn.FrameYZ(rest - bent.Joint, bend));
            var straight = Turn.FrameYZ(bent.Joint - bent.End, bend);
            var up = Vector3.Normalize(bent.Joint - bent.End); var outward = Vector3.Transform(Vector3.UnitZ, board);
            // The back of the forearm, +X on the left arm, faces the board.
            var x = Vector3.Normalize(outward - up * Vector3.Dot(outward, up)); var fore = Turn.FrameYZ(up, Vector3.Cross(x, up));
            Set(turn, at, local, Rig.ForeL, fore); Set(turn, at, local, Rig.HandL, fore);
            // The board keeps its own upright edge as far as the straps allow.
            Set(turn, at, local, Rig.Shield, Quaternion.Normalize(play * Turn.FrameZY(x, Quaternion.Slerp(board, Turn.FrameZY(x, Vector3.Cross(x, up)), .5f) is var hung ? Vector3.Transform(Vector3.UnitY, hung) : up)));
            Cops(turn, at, local, Rig.ClavL, straight);
        }

        // An elbow swings around the line from shoulder to hand by at most 17 degrees a tick.
        TwoBonePose Steady(Vector3 rest, Vector3 wrist, TwoBonePose bent, Vector3 pole, Span<Vector3> last)
        {
            if (last.Length == 0) return bent;
            var axis = Vector3.Normalize(bent.End - rest); var bend = Bend(rest, bent, pole); var old = last[0] - axis * Vector3.Dot(last[0], axis);
            if (old.LengthSquared() > .02f)
            {
                old = Vector3.Normalize(old); float angle = Atan2(Vector3.Dot(Vector3.Cross(old, bend), axis), Vector3.Dot(old, bend)); const float Most = .30f;
                if (Abs(angle) > Most) bend = Vector3.Transform(old, Quaternion.CreateFromAxisAngle(axis, Sign(angle) * Most));
            }
            last[0] = bend; return TwoBonePose.Solve(rest, wrist, bend, upperArm, forearm);
        }

        // The collarbone lifts and reaches with the hand, which gives the arm its last few centimetres.
        Vector3 Shoulder(Span<Quaternion> turn, Span<Vector3> at, Span<Bone> local, int clavicle, Vector3 goal, float side)
        {
            var chest = turn[Rig.Chest]; Set(turn, at, local, clavicle, chest);
            var rest = at[clavicle] + Vector3.Transform(Rig.Bind[clavicle + 1].Translation + new Vector3(side * broad, 0, 0), chest);
            var reach = goal - rest; var ask = reach / Max(.35f, reach.Length()) + Vector3.Transform(Vector3.UnitY, chest);
            Set(turn, at, local, clavicle, Quaternion.Normalize(Turn.Arc(rest - at[clavicle], rest + ask * .042f - at[clavicle]) * chest));
            return at[clavicle] + Vector3.Transform(Rig.Bind[clavicle + 1].Translation + new Vector3(side * broad, 0, 0), turn[clavicle]);
        }

        void Cops(Span<Quaternion> turn, Span<Vector3> at, Span<Bone> local, int clavicle, Quaternion straight)
        {
            bool isLeft = clavicle == Rig.ClavL; var rest = turn[clavicle];
            // Plates on the shoulder follow where the arm points, not how it turns about itself.
            var swing = Quaternion.Normalize(Turn.Arc(Vector3.Transform(-Vector3.UnitY, rest), Vector3.Transform(-Vector3.UnitY, turn[clavicle + 1])) * rest);
            Set(turn, at, local, isLeft ? Rig.CopL : Rig.CopR, Quaternion.Slerp(rest, swing, .42f));
            Set(turn, at, local, isLeft ? Rig.LameL : Rig.LameR, swing);
            Set(turn, at, local, isLeft ? Rig.CouterL : Rig.CouterR, Quaternion.Slerp(turn[clavicle + 1], straight, .5f));
            Set(turn, at, local, isLeft ? Rig.CubitL : Rig.CubitR, straight);
        }
    }

    /// <summary>Where the right shoulder is in a pose, before the collarbone moves it.</summary>
    /// <param name="broad">See <see cref="Solve"/>.</param>
    public static Vector3 ShoulderR(in Pose pose, float broad)
    {
        Quaternion pelvis = Turn.About(pose.Pelvis), chest = Turn.About(pose.Chest); static Vector3 Off(int bone) => Rig.Bind[bone].Translation;
        return pose.Hips + Vector3.Transform(Off(Rig.Spine), pelvis) + Vector3.Transform(Off(Rig.Belly), Quaternion.Slerp(pelvis, chest, .30f)) + Vector3.Transform(Off(Rig.Chest), Quaternion.Slerp(pelvis, chest, .68f)) + Vector3.Transform(Off(Rig.ClavR) + Off(Rig.ArmR) - new Vector3(broad, 0, 0), chest);
    }

    /// <summary>Put the plates between the limbs back in place after something else has moved the limbs, such as a fall.</summary>
    public static void Plates(Span<Bone> local)
    {
        for (int side = 0; side < 2; side++)
        {
            int arm = side == 0 ? Rig.ArmL : Rig.ArmR, thigh = side == 0 ? Rig.ThighL : Rig.ThighR; var upper = local[arm].Rotation; var lower = local[arm + 1].Rotation;
            // Turns against the collarbone, where these plates hang.
            var swing = Turn.Arc(-Vector3.UnitY, Vector3.Transform(-Vector3.UnitY, upper)); var straight = Quaternion.Normalize(lower * Quaternion.CreateFromAxisAngle(Vector3.UnitY, -Turn.TwistY(lower)));
            void Put(Span<Bone> local, int bone, Quaternion turn) => local[bone] = local[bone] with { Rotation = Quaternion.Normalize(turn) };
            Put(local, side == 0 ? Rig.CopL : Rig.CopR, Quaternion.Slerp(Quaternion.Identity, swing, .42f)); Put(local, side == 0 ? Rig.LameL : Rig.LameR, swing);
            Put(local, side == 0 ? Rig.CouterL : Rig.CouterR, Quaternion.Slerp(Quaternion.Identity, straight, .5f)); Put(local, side == 0 ? Rig.CubitL : Rig.CubitR, straight);
            Put(local, side == 0 ? Rig.KneeL : Rig.KneeR, Quaternion.Slerp(Quaternion.Identity, local[thigh + 1].Rotation, .5f));
            Put(local, side == 0 ? Rig.TassetL : Rig.TassetR, Quaternion.Slerp(Quaternion.Identity, local[thigh].Rotation, Vector3.Transform(-Vector3.UnitY, local[thigh].Rotation).Z > 0 ? .82f : .30f));
        }
    }

    internal static Vector3 Bend(Vector3 root, TwoBonePose solved, Vector3 pole)
    {
        var axis = Vector3.Normalize(solved.End - root); var offset = solved.Joint - root; var bend = offset - axis * Vector3.Dot(offset, axis);
        if (bend.LengthSquared() < 1e-7f) bend = pole - axis * Vector3.Dot(pole, axis);
        return Vector3.Normalize(bend);
    }
}
