using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// Her body on the rock. Before the limbs reach for their holds, the hips move over the foot that carries her and the chest
/// turns with the hand that reaches. Afterwards knees and elbows swing out of the rock around their holds, every finger bends
/// as far as the rock lets it, and whatever still touches pushes the body back.
/// </summary>
internal sealed class Grip
{
    private static readonly int Pelvis = Climber.Pelvis, Root = Climber.Model.Bones[Climber.Pelvis].Parent, Low = Find("spine_01"), Middle = Find("spine_02");
    private static readonly (int Upper, int Lower, int End, float Joint, float Shaft)[] Chains =
    [
        (Find("upperarm_l"), Find("lowerarm_l"), Find("hand_l"), .062f, .050f), (Find("upperarm_r"), Find("lowerarm_r"), Find("hand_r"), .062f, .050f),
        (Find("thigh_l"), Find("calf_l"), Find("foot_l"), .082f, .072f), (Find("thigh_r"), Find("calf_r"), Find("foot_r"), .082f, .072f),
    ];
    // Three joints of each finger, the thumb last. The bones end at the last joint, and the tips go on from there.
    private static readonly int[][] Fingers = [.. ((string[])["l", "r"]).SelectMany(s => ((string[])["index", "middle", "ring", "pinky", "thumb"]).Select(f => Enumerable.Range(1, 3).Select(i => Find($"{f}_0{i}_{s}")).ToArray()))];
    private static readonly Bone[] Rest = [.. Climber.Model.Bones];

    private static int Find(string name) => Climber.Model.FindBone(name);
    public static Vector3 Knuckle(int hand) => Rest[Fingers[5 * hand + 1][0]].Translation * .95f;

    private readonly float[] _swing = new float[4], _curl = new float[10], _tilt = new float[4];
    private readonly Vector3[] _over = new Vector3[4];
    private float _side, _sink, _yaw, _roll, _away, _press;

    /// <summary>How far the rock pushes the body back.</summary>
    public float Press => _press;
    /// <summary>The deepest that a part of her is in the rock, in meters.</summary>
    public float Inside { get; private set; }

    public void Reset()
    {
        Array.Clear(_swing);
        Array.Clear(_curl);
        Array.Clear(_tilt);
        Array.Clear(_over);
        _side = _sink = _yaw = _roll = _away = _press = Inside = 0;
    }

    /// <summary>Shift the weight and turn the chest, in the space of the rig, which faces +Z with her left at +X.</summary>
    public void Lean(Bone[] bones, Ascent climb, float dt)
    {
        float x = 0, count = 0, yaw = 0, roll = 0, sink = 0, away = 0;
        for (int i = 0; i < 4; i++)
        {
            var l = climb.Limbs[i];
            float busy = l.T < 1 ? Sin(PI * Min(1, l.T * 1.1f + .1f)) : 0, side = i is 0 or 2 ? 1 : -1;
            if (i < 2)
            {
                // The shoulder of the arm that reaches goes up and to the rock.
                float up = Math.Clamp((l.To.Y - l.From.Y) / .4f, 0, 1.2f);
                yaw -= side * .20f * busy * (.4f + .6f * up);
                roll += side * .13f * busy * up;
                sink -= .035f * busy * up;
            }
            else
            {
                (x, count) = (x + l.At.X * (1.02f - busy), count + 1.02f - busy);
                // She looks for the foothold with bent knees and room in front of her.
                away += .045f * busy;
                sink += .030f * busy;
            }
        }
        x = Math.Clamp((x / count - climb.Place.X) * .75f, -.11f, .11f);
        // Between two moves she hangs a little lower on straight arms.
        sink += .02f * (1 - Math.Clamp(climb.Speed / .1f, 0, 1));
        float slow = 1 - Exp(-dt / .16f), quick = 1 - Exp(-dt / .10f);
        _side += (x - _side) * slow;
        _sink += (sink - _sink) * slow;
        _away += (away - _away) * slow;
        _yaw += (yaw - _yaw) * quick;
        _roll += (roll - _roll) * quick;

        var parent = Spun(bones, Root);
        bones[Pelvis] = bones[Pelvis] with { Translation = bones[Pelvis].Translation + Vector3.Transform(new Vector3(-_side, -_sink, -_away), Quaternion.Inverse(parent)) };
        // The hips turn a little against the chest and tilt towards the leg that carries less.
        Turn(bones, Pelvis, Quaternion.CreateFromYawPitchRoll(-_yaw * .35f, 0, -_roll * .4f + _side * .5f));
        Turn(bones, Low, Quaternion.CreateFromYawPitchRoll(_yaw * .55f, 0, _roll * .6f - _side * .3f));
        Turn(bones, Middle, Quaternion.CreateFromYawPitchRoll(_yaw * .8f, 0, _roll * .8f - _side * .2f));
    }

    /// <summary>Turn a bone and what hangs on it about the axes of the rig.</summary>
    private static void Turn(Bone[] bones, int bone, Quaternion by)
    {
        var parent = Spun(bones, bones[bone].Parent);
        bones[bone] = bones[bone] with { Rotation = Quaternion.Normalize(Quaternion.Inverse(parent) * by * parent * bones[bone].Rotation) };
    }

    private static Quaternion Spun(ReadOnlySpan<Bone> bones, int bone)
    {
        var q = Quaternion.Identity;
        for (; bone >= 0; bone = bones[bone].Parent) q = bones[bone].Rotation * q;
        return q;
    }

    /// <summary>How deep a ball is in the rock, or less than zero in the open. The place is in the world.</summary>
    private static float Deep(Vector3 p, float radius)
    {
        float y = p.Y - Peak.Rock, d = radius * .6f, most = Wall.Face(p.X, y) + radius;
        foreach (var (a, b) in (ReadOnlySpan<(float, float)>)[(d, 0), (-d, 0), (0, d), (0, -d)]) most = Max(most, Wall.Face(p.X + a, y + b) + radius * .8f);
        return most - p.Z;
    }

    /// <summary>Where the knuckles or the tip of a boot go for a hold, in the world: over the edge, with room for the leather.</summary>
    public static Vector3 At(int limb, Vector3 hold)
    {
        float most = hold.Z;
        if (Free(hold)) return hold + new Vector3(0, Peak.Rock, 0);
        if (limb < 2)
        {
            foreach (float y in (ReadOnlySpan<float>)[-.03f, -.015f, .005f])
                foreach (float x in (ReadOnlySpan<float>)[-.03f, 0, .03f]) most = Max(most, Wall.Face(hold.X + x, hold.Y + y));
            return new(hold.X, hold.Y + Peak.Rock + .012f, Min(most, hold.Z + .05f) + .030f);
        }
        most = -9;
        // The tip of a boot is eight centimeters high and wide.
        foreach (float y in (ReadOnlySpan<float>)[.015f, .04f, .07f])
            foreach (float x in (ReadOnlySpan<float>)[-.035f, 0, .035f]) most = Max(most, Wall.Face(hold.X + x, hold.Y + y));
        return new(hold.X, hold.Y + Peak.Rock + .008f, Math.Clamp(most, hold.Z - .10f, hold.Z + .05f) + .010f);
    }

    // Not at the rock yet: boots that still stand on the ground, and hands on their way up.
    public static bool Free(Vector3 hold) => hold.Z > Wall.Face(hold.X, hold.Y) + .14f;

    /// <summary>The turn that lays a hand or a boot along the rock below or behind the hold, for a goal of the solver.</summary>
    public Quaternion Lay(int limb, Vector3 hold, Quaternion animated, float share, float dt)
    {
        // How the rock goes on below the fingers, or in front of the sole.
        float y = hold.Y - Peak.Rock, want;
        if (limb < 2)
        {
            want = -.2f;
            foreach (float d in (ReadOnlySpan<float>)[.05f, .08f, .11f, .15f])
                foreach (float x in (ReadOnlySpan<float>)[-.03f, 0, .03f]) want = Max(want, Atan2(Wall.Face(hold.X + x, y - d) + .034f - hold.Z, d) - .40f);
            want = Min(want, .9f);
        }
        else
        {
            // Toes point up on bare rock and lie flat on a ledge.
            float lip = Wall.Face(hold.X, y - .02f) - Wall.Face(hold.X, y + .035f);
            want = float.Lerp(.38f, .02f, Math.Clamp(lip / .05f, 0, 1));
        }
        if (Free(hold with { Y = y })) want = 0;
        _tilt[limb] += (want * share - _tilt[limb]) * (1 - Exp(-dt / .07f));
        // Rock that leans to a side turns the hand with it.
        var normal = Wall.Normal(new(hold.X, y - .04f, 0), .06f);
        float side = Math.Clamp(Atan2(normal.X, normal.Z), -.5f, .5f) * .7f * share;
        return Quaternion.CreateFromAxisAngle(Vector3.UnitY, side) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, limb < 2 ? -_tilt[limb] : _tilt[limb]) * animated;
    }

    /// <summary>
    /// Where soles and hands have to go so that they pass over the edge and not through it. The offsets change slowly, so a limb
    /// that comes off its hold does not jump.
    /// </summary>
    public Vector3 Over(int limb, Vector3 sole, float dt)
    {
        float y = sole.Y - Peak.Rock, ahead = -9, top = -9;
        foreach (float x in (ReadOnlySpan<float>)[-.04f, 0, .04f])
        {
            ahead = Max(ahead, Max(Wall.Face(sole.X + x, y + .02f), Wall.Face(sole.X + x, y + .08f)) + .05f);
            foreach (float z in (ReadOnlySpan<float>)[-.04f, .06f, .18f]) top = Max(top, (Wall.Above(sole.X + x, sole.Z + z) ?? -9) + .015f);
        }
        float back = ahead - sole.Z, up = top - y;
        var want = back <= 0 || up <= 0 ? default : back < up ? new Vector3(0, 0, back) : new Vector3(0, up, 0);
        _over[limb] += (want - _over[limb]) * (1 - Exp(-dt / .05f));
        return sole + _over[limb];
    }

    /// <summary>Take knees, elbows and fingers out of the rock and find out how far the body has to go back.</summary>
    public void Settle(Bone[] bones, in Matrix4x4 place, ReadOnlySpan<bool> holds, float dt)
    {
        float left = 0;
        for (int i = 0; i < 4; i++)
        {
            var c = Chains[i];
            Matrix4x4 upper = Dress.World(bones, c.Upper) * place, lower = Dress.World(bones, c.Lower) * place, end = Dress.World(bones, c.End) * place;
            Vector3 a = upper.Translation, b = lower.Translation, e = end.Translation;
            // Swing the arm around the loaded knuckle. Pivoting at the wrist while
            // holding the palm fixed folds the hand back on a deeply bent elbow.
            var pivot = i < 2 ? Vector3.Transform(Knuckle(i), end) : e;
            var axis = Vector3.Normalize(pivot - a);
            float Worst(float angle)
            {
                var swing = Quaternion.CreateFromAxisAngle(axis, angle);
                var at = a + Vector3.Transform(b - a, swing);
                var tip = i < 2 ? a + Vector3.Transform(e - a, swing) : e;
                float most = Deep(at, c.Joint);
                for (int k = 1; k < 4; k++)
                {
                    if (k > 1) most = Max(most, Deep(Vector3.Lerp(a, at, k * .25f), c.Shaft));
                    // The wrist and the ankle lie close to the rock.
                    most = Max(most, Deep(Vector3.Lerp(at, tip, k * .25f), c.Shaft * (1 - .07f * k)));
                }
                return most;
            }
            // The way that takes the joint out of the wall.
            float outward = Vector3.Cross(axis, b - a).Z >= 0 ? 1 : -1, need = 0, best = Worst(0);
            if (best > 0)
                for (float t = .06f; t < 1.75f; t += .06f)
                {
                    float deep = Worst(outward * t);
                    if (deep < best - .002f) (best, need) = (deep, outward * t);
                    if (best <= 0) break;
                }
            _swing[i] += (need - _swing[i]) * (1 - Exp(-dt / (Abs(need) > Abs(_swing[i]) ? .05f : .25f)));
            left = Max(left, best * (i < 2 ? .5f : .8f));
            if (Abs(_swing[i]) < 1e-4f) continue;
            var turn = Quaternion.CreateFromAxisAngle(axis, _swing[i]);
            // From the world to the rig: the placement only turns and moves.
            var hold = Quaternion.CreateFromRotationMatrix(place);
            turn = Quaternion.Inverse(hold) * turn * hold;
            var foot = Spun(bones, c.End);
            bones[c.Upper] = bones[c.Upper] with { Rotation = Quaternion.Normalize(Quaternion.Inverse(Spun(bones, bones[c.Upper].Parent)) * turn * Spun(bones, c.Upper)) };
            if (i >= 2) bones[c.End] = bones[c.End] with { Rotation = Quaternion.Normalize(Quaternion.Inverse(Spun(bones, bones[c.End].Parent)) * foot) };
        }

        for (int f = 0; f < Fingers.Length; f++)
        {
            int[] joints = Fingers[f];
            bool holding = holds[f / 5];
            float best = holding ? -.35f : .35f;
            if (holding)
                // The most that the finger can close before it meets the rock.
                for (float curl = 1.25f; curl > -.35f; curl -= .1f)
                {
                    Bend(joints, curl);
                    var last = Dress.World(bones, joints[2]) * place;
                    var before = (Dress.World(bones, joints[1]) * place).Translation;
                    var tip = last.Translation + Vector3.Normalize(last.Translation - before) * .022f;
                    if (Deep(tip, .008f) > .002f || Deep(last.Translation, .009f) > .002f || Deep(before, .009f) > .004f) continue;
                    best = curl;
                    break;
                }
            _curl[f] += (best - _curl[f]) * (1 - Exp(-dt / .05f));
            Bend(joints, _curl[f]);
        }

        void Bend(int[] joints, float curl)
        {
            foreach (int j in joints) bones[j] = bones[j] with { Rotation = Quaternion.Normalize(Quaternion.Slerp(Rest[j].Rotation, Closed[j], curl)) };
        }

        // The trunk and the head only have one way to go.
        foreach (var (bone, offset, radius) in Trunk) left = Max(left, Deep(Vector3.Transform(Vector3.Transform(offset, Matrix4x4.CreateFromQuaternion(Spun(bones, bone) * Quaternion.Inverse(Spun(Rest, bone)))) + Dress.World(bones, bone).Translation, place), radius));
        Inside = left;
        float to = Math.Clamp(_press + left, 0, .3f);
        _press = left > 0 ? _press + (to - _press) * (1 - Exp(-dt / .05f)) : _press * Exp(-dt / .7f);
    }

    // Build each wrist frame from its own knuckles. Index high, little finger low and
    // palms facing each other. The negative Z axis points toward the pole in the world.
    private static readonly Quaternion[] LineWrists = [Wrist(0, false), Wrist(1, false)];
    private static readonly Quaternion[] LipWrists = [Wrist(0, true), Wrist(1, true)];

    private static Quaternion Wrist(int hand, bool flat)
    {
        Vector3 Knuckle(int digit) => Rest[Fingers[hand * 5 + digit][0]].Translation;
        var local = Matrix4x4.CreateWorld(default, Knuckle(1), Knuckle(0) - Knuckle(3));
        float inward = hand == 0 ? 1 : -1;
        var desired = flat
            ? Matrix4x4.CreateWorld(default, new(.14f * inward, -.04f, -1), Vector3.UnitX * inward)
            : Matrix4x4.CreateWorld(default, new(.53f * inward, 0, -.85f), Vector3.UnitY);
        return Quaternion.CreateFromRotationMatrix(Matrix4x4.Transpose(local) * desired);
    }

    // Turn the hands from a climbing grip to a palm-down press. The elbows lead
    // out and back, making room for the lead knee as the shoulders pass the lip.
    public static IkGoal PressOnLip(int hand, Vector3 at, Quaternion animated, float press) => new(hand, at)
    {
        Rotation = Quaternion.Slerp(animated, LipWrists[hand], press),
        Pole = new(hand == 0 ? -.8f : .8f, -.22f, 1),
        PoleWeight = .76f * press
    };

    // A low hold can leave the wrist folded back against the forearm. Correct the
    // goal's orientation and solve again so the knuckles stay on the same rock.
    public static bool EaseWrists(ReadOnlySpan<Bone> bones, in Matrix4x4 place, Span<IkGoal> goals)
    {
        bool changed = false;
        for (int hand = 0; hand < 2; hand++)
        {
            var arm = Chains[hand];
            var wrist = Dress.World(bones, arm.End) * place;
            var forearm = Vector3.Normalize(wrist.Translation - (Dress.World(bones, arm.Lower) * place).Translation);
            var palm = Vector3.Normalize(Vector3.TransformNormal(Knuckle(hand), wrist));
            float angle = Acos(Math.Clamp(Vector3.Dot(palm, forearm), -1, 1));
            var axis = Vector3.Cross(palm, forearm);
            if (angle < 1.08f || axis.LengthSquared() < 1e-8f) continue;
            var correction = Quaternion.CreateFromAxisAngle(Vector3.Normalize(axis), angle - 1.08f);
            goals[hand] = goals[hand] with { Rotation = correction * Quaternion.CreateFromRotationMatrix(wrist) };
            changed = true;
        }
        return changed;
    }

    // The body takes the load before the next glove reaches the top. Move the pelvis
    // before solving the legs, so both soles stay planted while the knees give.
    public static void TakeStrain(Bone[] bones, float stroke, float weight)
    {
        var (pull, reach) = SinCos(PI * stroke);
        float load = pull * pull * weight;
        float shift = (.024f * reach + .011f * pull) * weight;
        var sink = new Vector3(shift, -.029f * load, -.014f * load);
        bones[Pelvis] = bones[Pelvis] with
        {
            Translation = bones[Pelvis].Translation + Vector3.Transform(sink, Quaternion.Inverse(Spun(bones, Root)))
        };
        float twist = (.088f * pull - .07f * reach) * weight;
        Turn(bones, Pelvis, Quaternion.CreateFromYawPitchRoll(-.3f * twist, 0, -.018f * reach * weight));
        Turn(bones, Low, Quaternion.CreateFromYawPitchRoll(.6f * twist, -.047f * load, .028f * reach * weight));
        Turn(bones, Middle, Quaternion.CreateFromYawPitchRoll(.7f * twist, -.023f * load, .045f * reach * weight));
    }

    public static IkGoal OnLine(int hand, Vector3 line, float height, float release, float weight)
    {
        // The high elbow goes out to the side, the low elbow tucks against the ribs.
        // Turn the fist about the rope with it so the wrist stays in line with the forearm.
        float side = hand == 0 ? -1 : 1;
        var elbow = new Vector3(side, -.37f - .94f * (1 - height), .4f);
        var turn = Quaternion.CreateFromYawPitchRoll((.62f * height - .11f * release) * side,
            .25f * height - .14f + .08f * release, .11f * side * release);
        // Center the rope inside the fist. Swing the returning glove around the loaded one.
        var knuckle = line + Vector3.Transform(new Vector3(side * .012f, 0, -.020f), turn);
        knuckle += new Vector3(side * .093f, 0, .051f) * release;
        return new(hand, knuckle) { Rotation = turn * LineWrists[hand], Pole = elbow, Weight = weight };
    }

    // One glove bears the weight while the other slides up. The thumb opens first and the little
    // finger last. The hauled distance drives the pose so pausing mid-stroke keeps the same grip.
    public static void CurlOnLine(Bone[] bones, float stroke, float weight)
    {
        int pulling = (int)stroke % 2;
        float phase = stroke - Floor(stroke);
        for (int f = 0; f < Fingers.Length; f++)
        {
            int digit = f % 5;
            float delay = digit == 4 ? 0 : .018f + .016f * digit;
            float open = f / 5 == pulling ? 0 : Sin(PI * Math.Clamp((phase - delay) / (.96f - delay), 0, 1));
            foreach (int j in Fingers[f])
            {
                var curl = Quaternion.Slerp(bones[j].Rotation, Closed[j], digit == 4 ? .24f : .4f);
                var grip = Quaternion.Slerp(curl, Rest[j].Rotation, open * open * .53f);
                bones[j] = bones[j] with { Rotation = Quaternion.Normalize(Quaternion.Slerp(bones[j].Rotation, grip, weight)) };
            }
            float turn = (1 - open) * weight * (f < 5 ? 1 : -1);
            if (digit == 4)
            {
                // Bring the thumb across the index finger on the near side of the line.
                Turn(bones, Fingers[f][0], Quaternion.CreateFromYawPitchRoll(.43f * turn, 0, .20f * turn));
                Turn(bones, Fingers[f][1], Quaternion.CreateFromYawPitchRoll(.02f * turn, 0, .71f * turn));
                Turn(bones, Fingers[f][2], Quaternion.CreateFromYawPitchRoll(.47f * turn, 0, .35f * turn));
            }
            else
            {
                // Reach around the line from the first knuckle and fold the pads back onto it.
                // Tuck the little finger less deeply, its shorter arc is already close to the rope.
                float bend = turn * (digit switch { 0 => .26f, 1 => .33f, 2 => .23f, _ => .05f });
                float gather = turn * (digit switch { 0 => .21f, 1 => -.20f, 2 => -.39f, _ => -.45f });
                Turn(bones, Fingers[f][0], Quaternion.CreateFromYawPitchRoll(-bend, 0, gather));
                float fold = turn * (digit switch { 0 => -.11f, 1 => .44f, 2 => .61f, _ => .66f });
                Turn(bones, Fingers[f][1], Quaternion.CreateFromAxisAngle(Vector3.UnitZ, fold));
                Turn(bones, Fingers[f][2], Quaternion.CreateFromAxisAngle(Vector3.UnitY, -.62f * bend));
            }
        }
    }

    // Balls that fill the front of her, from a bone in the directions of the rig at rest.
    private static readonly (int Bone, Vector3 Offset, float Radius)[] Trunk =
    [
        (Pelvis, new(0, .02f, .02f), .135f), (Pelvis, new(.08f, -.06f, .02f), .12f), (Pelvis, new(-.08f, -.06f, .02f), .12f), (Middle, new(0, 0, .03f), .13f),
        (Climber.Chest, new(.06f, .06f, .05f), .13f), (Climber.Chest, new(-.06f, .06f, .05f), .13f), (Climber.Neck, new(0, -.03f, .06f), .10f), (Climber.Head, new(0, .06f, .035f), .115f),
    ];

    // The fingers as the pose on the wall closes them.
    private static readonly Dictionary<int, Quaternion> Closed = Close();

    private static Dictionary<int, Quaternion> Close()
    {
        var clip = Climber.Model.Clips.Single(c => c.Name == "wall");
        var bones = new Bone[Rest.Length];
        Rest.CopyTo(bones, 0);
        clip.Sample(bones, 0);
        return Fingers.SelectMany(f => f).ToDictionary(j => j, j => bones[j].Rotation);
    }
}
