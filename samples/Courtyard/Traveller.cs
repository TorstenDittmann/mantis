using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The traveller: a smooth skinned figure, its clips and its animator, generated in code. Arms and legs are
/// solved while authoring. Walking feet move back at exactly the clip's speed, and climbing hands and feet
/// stay on the rungs. Rig space is Y up and faces +Z, with the traveller's left at +X.
/// </summary>
internal static class Traveller
{
    public const int Root = 0, Hips = 1, Spine = 2, Chest = 3, Head = 4, ThighL = 5, ShinL = 6, FootL = 7, ThighR = 8,
        ShinR = 9, FootR = 10, ArmL = 11, ForearmL = 12, HandL = 13, ArmR = 14, ForearmR = 15, HandR = 16;
    private const float Thigh = .42f, Shin = .4f, Ankle = .08f, UpperArm = .29f, Forearm = .27f;
    public const float WalkSpeed = 1.5f, RunSpeed = 3.4f;
    /// <summary>One climbing cycle covers two rungs.</summary>
    public const float ClimbCycle = .52f;
    private const int ClimbPoses = 12;
    public const float MantleSeconds = 1.2f;

    private static readonly (string Name, int Parent, Vector3 Offset)[] Skeleton =
    [
        ("root", -1, Vector3.Zero), ("hips", Root, new(0, .94f, 0)), ("spine", Hips, new(0, .12f, 0)),
        ("chest", Spine, new(0, .22f, 0)), ("head", Chest, new(0, .29f, 0)),
        ("thigh.L", Hips, new(.095f, -.04f, 0)), ("shin.L", ThighL, new(0, -Thigh, 0)), ("foot.L", ShinL, new(0, -Shin, 0)),
        ("thigh.R", Hips, new(-.095f, -.04f, 0)), ("shin.R", ThighR, new(0, -Thigh, 0)), ("foot.R", ShinR, new(0, -Shin, 0)),
        ("arm.L", Chest, new(.185f, .17f, 0)), ("forearm.L", ArmL, new(0, -UpperArm, 0)), ("hand.L", ForearmL, new(0, -Forearm, 0)),
        ("arm.R", Chest, new(-.185f, .17f, 0)), ("forearm.R", ArmR, new(0, -UpperArm, 0)), ("hand.R", ForearmR, new(0, -Forearm, 0)),
    ];

    public static readonly SkinnedModel Model = Build();
    public static readonly AnimatorGraph Graph = Behavior();

    // ---- The body

    private static SkinnedModel Build()
    {
        var bones = Skeleton.Select(b => new Bone(b.Name, b.Parent, b.Offset, Quaternion.Identity, Vector3.One)).ToArray();
        var bind = new Vector3[bones.Length];
        for (int i = 0; i < bones.Length; i++) bind[i] = bones[i].Translation + (bones[i].Parent < 0 ? default : bind[bones[i].Parent]);
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        var weights = new List<SkinWeights>();

        // Rings of a limb or torso. Each blends between two bones.
        void Loft(int sides, Vector4 color, params ReadOnlySpan<(Vector3 At, float Rx, float Rz, int A, int B, float Wb)> rings)
        {
            var grid = new Vector3[rings.Length, sides];
            for (int i = 0; i < rings.Length; i++)
            for (int j = 0; j < sides; j++)
            {
                float a = j * Tau / sides;
                grid[i, j] = rings[i].At + new Vector3(Sin(a) * rings[i].Rx, 0, Cos(a) * rings[i].Rz);
            }
            uint first = (uint)vertices.Count;
            for (int i = 0; i < rings.Length; i++)
            for (int j = 0; j < sides; j++)
            {
                var along = grid[Math.Min(i + 1, rings.Length - 1), j] - grid[Math.Max(i - 1, 0), j];
                var around = grid[i, (j + 1) % sides] - grid[i, (j + sides - 1) % sides];
                var n = Vector3.Cross(around, along);
                var outward = grid[i, j] - rings[i].At;
                if (n.LengthSquared() < 1e-12f) n = Vector3.UnitY * (i == 0 ? -1 : 1);
                if (Vector3.Dot(n, outward) < 0 && MathF.Abs(n.Y) < .98f * n.Length()) n = -n;
                float shade = .92f + .08f * Sin(i * 2.1f + j * 1.3f);
                vertices.Add(new(grid[i, j], Vector3.Normalize(n), color with { X = color.X * shade, Y = color.Y * shade, Z = color.Z * shade }, default));
                if (rings[i].A == Hips && rings[i].B == Hips && rings[i].At.X == 0 && grid[i, j].Y < .85f)
                {
                    // The hem of the jacket gives way to the thighs.
                    float left = Smooth(.5f + grid[i, j].X * 4);
                    weights.Add(new(Hips, ThighL, ThighR, 0, new(.45f, .55f * left, .55f * (1 - left), 0)));
                }
                else weights.Add(new(rings[i].A, rings[i].B, 0, 0, new(1 - rings[i].Wb, rings[i].Wb, 0, 0)));
            }
            bool rising = rings[^1].At.Y > rings[0].At.Y;
            for (uint i = 0; i + 1 < rings.Length; i++)
            for (uint j = 0; j < sides; j++)
            {
                uint s = (uint)sides, a = first + i * s + j, b = first + i * s + (j + 1) % s, c = a + s, d = b + s;
                indices.AddRange(rising ? [a, b, d, a, d, c] : [a, d, b, a, c, d]);
            }
        }
        void Ball(int bone, Vector3 center, Vector3 radius, Vector4 color, int sides = 14, int rows = 8)
        {
            var rings = new (Vector3, float, float, int, int, float)[rows + 1];
            for (int i = 0; i <= rows; i++)
            {
                float a = i * PI / rows, r = MathF.Max(.0005f, Sin(a));
                rings[i] = (bind[bone] + center - Vector3.UnitY * Cos(a) * radius.Y, r * radius.X, r * radius.Z, bone, bone, 0);
            }
            Loft(sides, color, rings);
        }
        static Vector4 Ink(int rgb) => new(Mason.Tone(rgb), 1);
        var (jacket, trousers, boot, skin, cap, scarf, leather, shirt) =
            (Ink(0x4c5d63), Ink(0x74604a), Ink(0x3b2a20), Ink(0xc98f6c), Ink(0x6f6a5c), Ink(0xb4482f), Ink(0x7d5330), Ink(0xd8cdb4));

        // Trousers with a soft knee.
        foreach (var (thigh, shin, foot, s) in new[] { (ThighL, ShinL, FootL, 1), (ThighR, ShinR, FootR, -1) })
        {
            float x = bind[thigh].X;
            Loft(14, trousers,
                (new(x * .9f, .97f, 0), .1f, .115f, Hips, thigh, .3f), (new(x, .88f, 0), .098f, .112f, Hips, thigh, .75f),
                (new(x, .72f, 0), .085f, .096f, thigh, thigh, 0), (new(x, .56f, .004f), .069f, .077f, thigh, shin, .1f),
                (new(x, .49f, .008f), .064f, .071f, thigh, shin, .5f), (new(x, .42f, .004f), .062f, .067f, thigh, shin, .9f),
                (new(x, .3f, -.008f), .063f, .069f, shin, shin, 0), (new(x, .17f, -.004f), .056f, .062f, shin, shin, 0), (new(x, .15f, -.004f), .05f, .056f, shin, shin, 0));
            Loft(12, boot, (new(x, .24f, -.006f), .054f, .06f, shin, shin, 0), (new(x, .14f, -.004f), .05f, .056f, shin, foot, .5f), (new(x, .08f, 0), .047f, .055f, foot, foot, 0), (new(x, .02f, 0), .046f, .052f, foot, foot, 0));
            Ball(foot, new(0, -.035f, .055f), new(.05f, .045f, .125f), boot);
            Loft(12, Ink(0x1c1613), (new(x, 0, .05f), .05f, .128f, foot, foot, 0), (new(x, .022f, .05f), .05f, .128f, foot, foot, 0));
        }
        // Jacket from the hem to the collar.
        Loft(20, jacket,
            (new(0, .8f, 0), .185f, .15f, Hips, Hips, 0), (new(0, .805f, 0), .202f, .168f, Hips, Hips, 0), (new(0, .9f, 0), .19f, .15f, Hips, Hips, 0),
            (new(0, 1.03f, 0), .163f, .118f, Hips, Spine, .5f), (new(0, 1.12f, 0), .163f, .117f, Spine, Spine, 0), (new(0, 1.22f, 0), .176f, .125f, Spine, Chest, .5f),
            (new(0, 1.33f, .002f), .19f, .132f, Chest, Chest, 0), (new(0, 1.42f, 0), .186f, .122f, Chest, Chest, 0), (new(0, 1.475f, -.004f), .15f, .1f, Chest, Chest, 0),
            (new(0, 1.51f, -.006f), .094f, .08f, Chest, Chest, 0), (new(0, 1.535f, -.004f), .066f, .066f, Chest, Chest, 0));
        Loft(20, leather, (new(0, .985f, 0), .176f, .131f, Hips, Spine, .3f), (new(0, 1.02f, 0), .173f, .128f, Hips, Spine, .4f));
        // Sleeves.
        foreach (var (arm, forearm, hand, s) in new[] { (ArmL, ForearmL, HandL, 1), (ArmR, ForearmR, HandR, -1) })
        {
            float x = bind[arm].X;
            Ball(arm, new(0, -.005f, 0), new(.055f, .058f, .062f), jacket);
            Loft(12, jacket,
                (new(x - s * .03f, 1.47f, 0), .05f, .06f, Chest, arm, .4f), (new(x, 1.4f, 0), .06f, .064f, arm, arm, 0), (new(x, 1.26f, 0), .051f, .054f, arm, arm, 0),
                (new(x, 1.17f, 0), .046f, .049f, arm, forearm, .35f), (new(x, 1.13f, 0), .045f, .048f, arm, forearm, .65f), (new(x, 1.02f, 0), .042f, .044f, forearm, forearm, 0),
                (new(x, .9f, 0), .038f, .04f, forearm, forearm, 0), (new(x, .895f, 0), .03f, .032f, forearm, forearm, 0));
            Loft(12, shirt, (new(x, .9f, 0), .032f, .034f, forearm, forearm, 0), (new(x, .872f, 0), .031f, .033f, forearm, hand, .5f));
            Ball(hand, new(0, -.048f, .004f), new(.022f, .055f, .037f), skin, 10, 6);
            Ball(hand, new(-s * .012f, -.038f, .034f), new(.013f, .032f, .014f), skin, 8, 5);
        }
        // Head, hair, scarf and a flat cap.
        Loft(14, skin, (new(0, 1.5f, .004f), .05f, .052f, Chest, Head, .3f), (new(0, 1.6f, .012f), .046f, .05f, Head, Head, 0));
        Ball(Head, new(0, .12f, .014f), new(.076f, .112f, .092f), skin, 18, 12);
        Ball(Head, new(0, .095f, .104f), new(.012f, .02f, .016f), skin, 8, 6);
        foreach (int s in (ReadOnlySpan<int>)[-1, 1])
        {
            Ball(Head, new(s * .077f, .105f, .004f), new(.009f, .026f, .016f), skin, 8, 6);
            Ball(Head, new(s * .03f, .128f, .093f), new(.011f, .008f, .008f), Ink(0x1b1512), 8, 6);
        }
        Ball(Head, new(0, .135f, -.012f), new(.082f, .1f, .092f), Ink(0x2e2018), 18, 10);
        Ball(Head, new(0, .19f, 0), new(.1f, .045f, .118f), cap, 20, 8);
        Ball(Head, new(0, .172f, .098f), new(.068f, .011f, .05f), cap, 16, 6);
        Loft(18, scarf, (new(0, 1.468f, .006f), .1f, .088f, Chest, Chest, 0), (new(0, 1.487f, .01f), .108f, .097f, Chest, Chest, 0), (new(0, 1.52f, .008f), .092f, .085f, Chest, Chest, 0), (new(0, 1.545f, .006f), .07f, .068f, Chest, Chest, 0));
        Loft(10, scarf, (new(.04f, 1.49f, .112f), .03f, .014f, Chest, Chest, 0), (new(.05f, 1.36f, .146f), .032f, .01f, Chest, Chest, 0), (new(.052f, 1.27f, .15f), .036f, .008f, Chest, Chest, 0));
        // A satchel on the right hip with its strap over the left shoulder.
        Loft(12, leather, (new(-.225f, .8f, -.03f), .035f, .1f, Hips, Hips, 0), (new(-.23f, .81f, -.03f), .045f, .125f, Hips, Hips, 0), (new(-.225f, .98f, -.03f), .042f, .125f, Hips, Hips, 0), (new(-.22f, 1, -.03f), .02f, .11f, Hips, Hips, 0));
        for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 9; i++)
            {
                Vector3 On(float t) => new(float.Lerp(-.2f, .1f, t), float.Lerp(.97f, 1.5f, t), side * (.137f + .018f * Sin(t * PI) - .045f * t * t));
                var (a, b) = (On(i / 9f), On((i + 1) / 9f));
                int bone = i < 3 ? Hips : i < 5 ? Spine : Chest, next = i < 2 ? Hips : i < 4 ? Spine : Chest;
                var across = new Vector3(.018f, -.01f, 0);
                var n = Vector3.UnitZ * side;
                uint k = (uint)vertices.Count;
                foreach (var (p, w) in new[] { (a - across, bone), (a + across, bone), (b + across, next), (b - across, next) })
                {
                    vertices.Add(new(p, n, leather, default));
                    weights.Add(new(w, 0, 0, 0, Vector4.UnitX));
                }
                indices.AddRange(side > 0 ? [k, k + 1, k + 2, k, k + 2, k + 3] : [k, k + 2, k + 1, k, k + 3, k + 2]);
            }

        int[] joints = [.. Enumerable.Range(0, bones.Length)];
        var mesh = new Mesh([.. vertices], [.. indices]) { Material = new(Vector4.One, 0, .8f) };
        return new(mesh, bones, joints, [.. bind.Select(p => Matrix4x4.CreateTranslation(-p))], [.. weights], Clips(bones));
    }

    // ---- The animator

    private static AnimatorGraph Behavior()
    {
        var move = new BlendSpace("vx", "vz", [new("idle", default), new("walk", new(0, WalkSpeed)), new("run", new(0, RunSpeed))]) { MatchSpeed = true };
        // The climb is driven by height instead of time, so hands and feet stay where the rungs are.
        var climb = new BlendSpace("climb", "vx", [.. Enumerable.Range(0, ClimbPoses + 1).Select(i => new BlendPoint($"climb{i}", new(i / (float)ClimbPoses, 0)))])
            { Mode = BlendSpaceMode.Cartesian };
        Condition climbing = Condition.IsTrue("climbing"), mantling = Condition.IsTrue("mantling"), free = Condition.IsFalse("climbing"),
            grounded = Condition.IsTrue("grounded"), airborne = Condition.IsFalse("grounded"), done = Condition.IsFalse("mantling");
        var body = new AnimatorLayer("body",
        [
            new("move", move), new("air", new ClipMotion("air")), new("climb", climb), new("mantle", new ClipMotion("mantle")) { Loop = false }
        ],
        [
            new("move", "climb", .22f, climbing), new("air", "climb", .15f, climbing),
            new("move", "mantle", .15f, mantling), new("air", "mantle", .15f, mantling), new("climb", "mantle", .16f, mantling),
            new("move", "air", .14f, airborne, free, done),
            new("climb", "move", .2f, free, done, grounded), new("climb", "air", .15f, free, done, airborne),
            new("mantle", "climb", .2f, climbing), new("mantle", "move", .25f, done, free, grounded), new("mantle", "air", .15f, done, free, airborne),
            new("air", "move", .16f, grounded)
        ]);
        var hand = new AnimatorLayer("hand", [new("rest", null), new("reach", new ClipMotion("reach")) { Loop = false }],
            [new("rest", "reach", .12f, Condition.IsTrue("reach")), new("reach", "rest", .2f) { ExitTime = .85f }])
        { Mask = new BoneMask(Model, ("arm.R", 1), ("head", .5f)) };
        return new(Model,
        [
            new("vx", ParameterKind.Float), new("vz", ParameterKind.Float), new("climb", ParameterKind.Float),
            new("climbing", ParameterKind.Bool), new("mantling", ParameterKind.Bool), new("grounded", ParameterKind.Bool, 1), new("reach", ParameterKind.Trigger)
        ], [body, hand]);
    }

    // ---- The clips

    // Hips, feet and hands in rig space. Knees and elbows follow.
    private record struct Frame(Vector3 Hips, float Lean, Vector3 AnkleL, Vector3 AnkleR, Vector3 WristL, Vector3 WristR, float Twist = 0, float Nod = 0, float Splay = .12f, float Toe = 0);

    private static MotionClip[] Clips(Bone[] bones)
    {
        var clips = new List<MotionClip>
        {
            Clip(bones, "idle", 3.2f, true, u => Stand(.006f * Sin(Tau * u))),
            Clip(bones, "walk", 1, true, u => Gait(u, WalkSpeed, 1, .6f, .875f, .085f, .05f, .022f, .23f)),
            Clip(bones, "run", .68f, true, u => Gait(u, RunSpeed, .68f, .36f, .835f, .2f, .2f, .035f, .3f)),
            Clip(bones, "air", .8f, true, u => Stand(0) with
            {
                Hips = new(0, .92f, 0), Lean = .08f, AnkleL = new(.1f, .3f + .03f * Sin(Tau * u), -.12f), AnkleR = new(-.1f, .24f, .1f),
                WristL = new(.42f, 1.1f, .12f), WristR = new(-.42f, 1.14f, .1f)
            }),
            Clip(bones, "mantle", MantleSeconds, false, Mantle),
            Clip(bones, "reach", .8f, false, u =>
            {
                float t = Smooth(MathF.Min(1, MathF.Min(u / .35f, (1 - u) / .3f)));
                return Stand(0) with { WristR = Vector3.Lerp(new(-.23f, .9f, .05f), new(-.12f, 1.16f, .5f), t), Nod = .25f * t };
            }),
        };
        for (int i = 0; i <= ClimbPoses; i++)
        {
            float phase = i / (float)ClimbPoses;
            clips.Add(Clip(bones, $"climb{i}", .5f, true, _ => Climb(phase)));
        }
        return [.. clips];
    }

    private static float Smooth(float t) => (t = Math.Clamp(t, 0, 1)) * t * (3 - 2 * t);

    private static Frame Stand(float breath) => new(new(0, .925f + breath * .5f, 0), .01f, new(.105f, Ankle, -.02f), new(-.105f, Ankle, .035f),
        new(.24f, .895f + breath, .03f), new(-.25f, .895f + breath, .05f));

    /// <summary>
    /// Feet travel backward at exactly <paramref name="speed"/> through stance, then swing forward. The left
    /// foot lands at u = 0 in every gait, so blends stay in step. Arms swing against the legs.
    /// </summary>
    private static Frame Gait(float u, float speed, float cycle, float stance, float hip, float lift, float lean, float bob, float swing)
    {
        float stride = speed * stance * cycle;
        Vector3 Foot(float side, float offset)
        {
            float p = (u + offset) % 1, along, height = 0;
            if (p < stance) along = stride * (.5f - p / stance);
            else
            {
                float q = (p - stance) / (1 - stance), tangent = -stride * (1 - stance) / stance;
                along = stride * (q * q * (3 - 2 * q) - .5f) + tangent * q * (1 - q) * (1 - 2 * q);
                height = lift * Sin(PI * q);
            }
            return new(side * .085f, Ankle + height, along);
        }
        float arms = Cos(Tau * u);
        bool run = speed > 2;
        Vector3 Wrist(float side, float phase) => new(side * (run ? .2f : .225f),
            (run ? 1.12f : .905f) + (run ? .1f : .05f) * MathF.Abs(phase) + (run ? .06f * phase : .03f * phase), .05f + swing * phase + (run ? .1f : 0));
        return new(new(.016f * Sin(Tau * u), hip + .045f - bob * Cos(4 * PI * u), 0), lean, Foot(1, 0), Foot(-1, .5f),
            Wrist(1, -arms), Wrist(-1, arms), .14f * arms * (run ? 1.4f : 1));
    }

    // Rungs lie .26 apart from .17 up. Phase is height within one cycle of two rungs.
    private const float Rung = .235f;
    private static Frame Climb(float phase)
    {
        static (float Y, float Off) Hold(float p, float top)
        {
            // Holding for .72 of the cycle, then reaching up two rungs.
            const float hold = .72f;
            if (p < hold) return (top - ClimbCycle * p, 0);
            float q = (p - hold) / (1 - hold);
            return (float.Lerp(top - ClimbCycle * hold, top, Smooth(q)), Sin(q * PI));
        }
        float late = (phase + .5f) % 1;
        var (left, leftOff) = Hold(phase, 1.73f);
        var (right, rightOff) = Hold(late, 1.73f);
        var (footR, footROff) = Hold(phase, .69f);
        var (footL, footLOff) = Hold(late, .69f);
        float sway = .03f * Sin(Tau * phase);
        return new(new(sway, 1.05f, -.1f), .1f,
            new(.14f, footL + .06f, Rung - .13f - .07f * footLOff), new(-.14f, footR + .06f, Rung - .13f - .07f * footROff),
            new(.2f, left - .03f, Rung - .035f - .08f * leftOff), new(-.2f, right - .03f, Rung - .035f - .08f * rightOff), 0, -.3f, .75f, .1f);
    }

    // The motor rises 1.52 m, then moves .52 m onto the top. The hands stay on the edge meanwhile.
    private static Frame Mantle(float u)
    {
        const float path = 2.04f, rise = 1.52f;
        float went = u * path, edge = rise - MathF.Min(went, rise), forward = MathF.Max(0, went - rise);
        float push = Smooth((went - .15f) / .9f), over = Smooth((went - 1) / 1.02f);
        var stand = Stand(0);
        float wrist = MathF.Max(edge + .05f, .86f);
        var hold = new Vector3(.24f, wrist, .3f - forward);
        var free = Smooth((.86f - edge) / .5f);
        // The right foot steps onto the top while the left still pushes from a rung.
        float step = Smooth((went - .55f) / .7f), trail = Smooth((went - 1.15f) / .8f);
        var ankleR = Vector3.Lerp(new(-.13f, .5f, .1f), new(-.12f, MathF.Max(edge + Ankle, Ankle), .36f - forward * .7f), step);
        var ankleL = Vector3.Lerp(new(.12f, .32f - .2f * push, .08f), new(.105f, Ankle + .22f * Sin(trail * PI), -.02f), trail);
        var hips = Vector3.Lerp(new(0, 1.02f, -.08f), Vector3.Lerp(new(0, .82f, .06f), stand.Hips, over), push);
        var left = Vector3.Lerp(hold, stand.WristL, free * over);
        var right = Vector3.Lerp(hold with { X = -.24f }, stand.WristR, free * over);
        return new(hips, .55f * Sin(PI * MathF.Min(1, push)) * (1 - over) + .3f * push * (1 - over), ankleL, Vector3.Lerp(ankleR, stand.AnkleR, over * over), left, right, 0, -.2f * (1 - over), .35f * (1 - over) + .12f);
    }

    private static MotionClip Clip(Bone[] bones, string name, float seconds, bool loop, Func<float, Frame> pose)
    {
        int keys = name.StartsWith("climb") ? 1 : Math.Max(8, (int)Ceiling(seconds * 40));
        var times = new float[keys + 1];
        var rotations = new Vector4[bones.Length][];
        var hips = new Vector4[keys + 1];
        for (int b = 0; b < bones.Length; b++) rotations[b] = new Vector4[keys + 1];
        var local = new Bone[bones.Length];
        for (int k = 0; k <= keys; k++)
        {
            float u = (float)k / keys;
            times[k] = u * seconds;
            Solve(bones, pose(loop && k == keys ? 0 : u), local);
            for (int b = 0; b < bones.Length; b++)
            {
                var q = local[b].Rotation.AsVector4();
                if (k > 0 && Vector4.Dot(q, rotations[b][k - 1]) < 0) q = -q;
                rotations[b][k] = q;
            }
            hips[k] = new(local[Hips].Translation, 0);
        }
        var tracks = new List<BoneTrack> { new(Hips, TrackPath.Translation, Interpolation.Linear, times, hips) };
        for (int b = 1; b < bones.Length; b++) tracks.Add(new(b, TrackPath.Rotation, Interpolation.Linear, times, rotations[b]));
        return new(name, [.. tracks]);
    }

    private static void Solve(Bone[] bones, Frame f, Bone[] local)
    {
        var world = new Quaternion[bones.Length];
        var at = new Vector3[bones.Length];
        void Set(int bone, Quaternion rotation)
        {
            int parent = bones[bone].Parent;
            var above = parent < 0 ? Quaternion.Identity : world[parent];
            world[bone] = rotation;
            at[bone] = parent < 0 ? bones[bone].Translation : at[parent] + Vector3.Transform(bones[bone].Translation, above);
            local[bone] = bones[bone] with { Rotation = Local(above, rotation) };
        }
        static Quaternion Turn(float lean, float twist) => Quaternion.CreateFromYawPitchRoll(twist, lean, 0);
        Set(Root, Quaternion.Identity);
        world[Hips] = Turn(f.Lean * .35f, -f.Twist * .5f);
        at[Hips] = f.Hips;
        local[Hips] = bones[Hips] with { Translation = f.Hips, Rotation = world[Hips] };
        Set(Spine, Turn(f.Lean * .7f, f.Twist * .3f));
        Set(Chest, Turn(f.Lean, f.Twist));
        Set(Head, Turn(f.Lean * .3f + f.Nod, 0));
        Leg(ThighL, ShinL, FootL, f.AnkleL, 1);
        Leg(ThighR, ShinR, FootR, f.AnkleR, -1);
        void Leg(int thigh, int shin, int foot, Vector3 ankle, float side)
        {
            Set(thigh, world[Hips]);
            var knee = Vector3.Normalize(new Vector3(side * f.Splay, 0, 1));
            var solved = TwoBonePose.Solve(at[thigh], ankle, knee, Thigh, Shin);
            var bend = Bend(at[thigh], solved, knee);
            Set(thigh, Aim(solved.Joint - at[thigh], bend));
            Set(shin, Aim(solved.End - solved.Joint, bend));
            // Heels lift as the foot trails behind the hip.
            float peel = Math.Clamp(-(ankle.Z - at[thigh].Z) - .18f, 0, .4f) * 1.6f + f.Toe;
            Set(foot, Quaternion.CreateFromYawPitchRoll(side * .1f, peel, 0));
        }
        Arm(ArmL, ForearmL, HandL, f.WristL, 1);
        Arm(ArmR, ForearmR, HandR, f.WristR, -1);
        void Arm(int arm, int forearm, int hand, Vector3 wrist, float side)
        {
            Set(arm, world[Chest]);
            // Elbows point back and out, or down when the hand is above the shoulder.
            float high = Smooth((wrist.Y - at[arm].Y + .25f) / .3f);
            var bend = Vector3.Normalize(Vector3.Lerp(new(side * .35f, -.1f, -1), new(side * .75f, -1, -.25f), high));
            var solved = TwoBonePose.Solve(at[arm], wrist, bend, UpperArm, Forearm);
            var elbow = -Bend(at[arm], solved, bend);
            Set(arm, Aim(solved.Joint - at[arm], elbow));
            Set(forearm, Aim(solved.End - solved.Joint, elbow));
            Set(hand, world[forearm]);
        }
    }

    private static Vector3 Bend(Vector3 root, TwoBonePose solved, Vector3 pole)
    {
        var axis = solved.End - root;
        if (axis.LengthSquared() < 1e-10f) return pole;
        axis = Vector3.Normalize(axis);
        var offset = solved.Joint - root;
        var bend = offset - axis * Vector3.Dot(offset, axis);
        return bend.LengthSquared() > 1e-8f ? Vector3.Normalize(bend) : pole;
    }

    // -Y runs down the limb and +Z leans toward the hint.
    private static Quaternion Aim(Vector3 down, Vector3 hint)
    {
        var y = -Vector3.Normalize(down);
        var z = hint - y * Vector3.Dot(hint, y);
        z = z.LengthSquared() < 1e-8f ? Vector3.Normalize(Vector3.Cross(Vector3.UnitX, y)) : Vector3.Normalize(z);
        var x = Vector3.Cross(y, z);
        return Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1)));
    }

    private static Quaternion Local(Quaternion parent, Quaternion world) => Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(
        Matrix4x4.CreateFromQuaternion(world) * Matrix4x4.CreateFromQuaternion(Quaternion.Inverse(parent))));
}
