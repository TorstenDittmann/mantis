using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class RetargetTests
{
    private const float Tick = 1 / 60f, WalkSpeed = 1.2f, Stance = .6f, Cycle = 1, TurnRate = .8f;

    /// <summary>Sizes of an original test biped. Rig space is Y up and faces +Z. The left is +X.</summary>
    private sealed record Build(float Thigh, float Shin, float Ankle, float HipWidth, float Torso, float Arm)
    {
        public string Prefix { get; init; } = "";
        /// <summary>Angle of the bind pose's arms below horizontal.</summary>
        public float ArmDrop { get; init; }
        /// <summary>Twists every bone's local axes and stores the rig in centimetres under a scaled armature.</summary>
        public bool Foreign { get; init; }
        public float Hip => Thigh + Shin + Ankle;
    }

    private static readonly Build Adult = new(.44f, .42f, .07f, .1f, .5f, .3f) { ArmDrop = 1.2f };
    private static readonly Build Child = new(.25f, .22f, .05f, .08f, .36f, .18f) { Prefix = "c_" };
    private static readonly Build Giant = new(.95f, .7f, .15f, .3f, .9f, .75f) { Prefix = "g_", Foreign = true, ArmDrop = .5f };

    private static readonly string[] Names =
        ["root", "hips", "chest", "head", "thigh.L", "shin.L", "foot.L", "thigh.R", "shin.R", "foot.R", "arm.L", "fore.L", "hand.L", "arm.R", "fore.R", "hand.R"];
    private static readonly int[] Parents = [-1, 0, 1, 2, 1, 4, 5, 1, 7, 8, 2, 10, 11, 2, 13, 14];

    private static readonly RetargetLimb[] Limbs =
    [
        new("thigh.L", "shin.L", "foot.L") { Plant = true }, new("thigh.R", "shin.R", "foot.R") { Plant = true },
        new("arm.L", "fore.L", "hand.L"), new("arm.R", "fore.R", "hand.R")
    ];

    private static RetargetMap Map(Build target) => new("hips", Limbs)
    {
        Root = "root",
        Bones = [.. Names.Select(n => new BonePair(n, target.Prefix + n))]
    };

    private static Vector3[] Joints(Build b)
    {
        var p = new Vector3[Names.Length];
        p[1] = new(0, b.Hip, 0);
        p[2] = p[1] + new Vector3(0, b.Torso * .5f, 0);
        p[3] = p[1] + new Vector3(0, b.Torso, 0);
        for (int side = 0; side < 2; side++)
        {
            float x = side == 0 ? 1 : -1;
            int leg = 4 + 3 * side, arm = 10 + 3 * side;
            p[leg] = p[1] + new Vector3(x * b.HipWidth, 0, 0);
            p[leg + 1] = p[leg] - new Vector3(0, b.Thigh, 0);
            p[leg + 2] = p[leg + 1] - new Vector3(0, b.Shin, 0);
            var along = new Vector3(x * MathF.Cos(b.ArmDrop), -MathF.Sin(b.ArmDrop), 0);
            p[arm] = p[2] + new Vector3(x * b.HipWidth * 1.4f, b.Torso * .35f, 0);
            p[arm + 1] = p[arm] + along * b.Arm;
            p[arm + 2] = p[arm + 1] + along * b.Arm * .9f;
        }
        return p;
    }

    private static SkinnedModel Rig(Build b, params Func<Bone[], MotionClip>[] clips)
    {
        var joints = Joints(b);
        var bones = new Bone[Names.Length + (b.Foreign ? 1 : 0)];
        int shift = b.Foreign ? 1 : 0;
        if (b.Foreign) bones[0] = new("Armature", -1, default, Quaternion.CreateFromAxisAngle(Vector3.UnitX, -MathF.PI / 2), new(.01f));
        var world = new Quaternion[bones.Length];
        if (b.Foreign) world[0] = bones[0].Rotation;
        for (int i = 0; i < Names.Length; i++)
        {
            int parent = Parents[i] < 0 ? shift - 1 : Parents[i] + shift;
            var up = parent < 0 ? Quaternion.Identity : world[parent];
            world[i + shift] = b.Foreign ? Quaternion.CreateFromYawPitchRoll(.7f * i, .3f * i, -1.1f * i) : Quaternion.Identity;
            var offset = joints[i] - (Parents[i] < 0 ? default : joints[Parents[i]]);
            bones[i + shift] = new(b.Prefix + Names[i], parent,
                Vector3.Transform(offset, Quaternion.Conjugate(up)) * (b.Foreign ? 100 : 1),
                Quaternion.Conjugate(up) * world[i + shift], Vector3.One);
        }
        return new(new Mesh([new(Vector3.Zero, Vector3.UnitY, Vector4.One, default)], []), bones, [0], [Matrix4x4.Identity],
            [new(0, 0, 0, 0, Vector4.UnitX)], [.. clips.Select(c => c(bones))]);
    }

    /// <summary>
    /// A walk whose stance feet are fixed in the world. The root travels at a constant speed and turns
    /// at a constant rate, or stays at the origin when <paramref name="travel"/> is false.
    /// </summary>
    private static Func<Bone[], MotionClip> Walk(string name, float turnRate, bool travel = true, bool onHips = false) => bones =>
    {
        const int Keys = 60;
        var b = Adult;
        var times = new float[Keys + 1];
        var rotation = Enumerable.Range(0, Names.Length).Select(_ => new Vector4[Keys + 1]).ToArray();
        var (root, hips) = (new Vector4[Keys + 1], new Vector4[Keys + 1]);
        // Where the body stands at a time in seconds, unwrapped across cycles.
        RootStep Body(float t) => turnRate == 0 ? new(new(0, WalkSpeed * t), 0)
            : new(new(WalkSpeed / turnRate * (1 - MathF.Cos(turnRate * t)), WalkSpeed / turnRate * MathF.Sin(turnRate * t)), turnRate * t);
        for (int k = 0; k <= Keys; k++)
        {
            float t = times[k] = Cycle * k / Keys;
            var body = Body(t);
            Vector3 Foot(float side, float phase)
            {
                // The foot lands under the point the body passes in the middle of the stance.
                float u = t / Cycle + phase, step = MathF.Floor(u), p = u - step;
                Vector2 Print(float landing) => Body((landing + Stance / 2 - phase) * Cycle).Then(new(new(side * b.HipWidth, 0), 0)).Move;
                var at = Print(step);
                float lift = 0;
                if (p > Stance)
                {
                    float q = (p - Stance) / (1 - Stance);
                    at = Vector2.Lerp(at, Print(step + 1), q * q * (3 - 2 * q));
                    lift = .1f * MathF.Sin(MathF.PI * q);
                }
                return new(at.X, b.Ankle + lift, at.Y);
            }
            var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, body.Turn);
            var twist = Quaternion.CreateFromAxisAngle(Vector3.UnitY, body.Turn + .1f * MathF.Sin(MathF.Tau * t));
            var pelvis = new Vector3(body.Move.X, b.Hip - .1f - .02f * MathF.Cos(2 * MathF.Tau * t), body.Move.Y);
            var world = new Quaternion[Names.Length];
            Array.Fill(world, turn);
            world[0] = onHips ? Quaternion.Identity : turn;
            world[1] = twist;
            foreach (int leg in new[] { 4, 7 })
            {
                var joint = pelvis + Vector3.Transform(bones[leg].Translation, twist);
                var ankle = Foot(leg == 4 ? 1 : -1, leg == 4 ? 0 : .5f);
                var pose = TwoBonePose.Solve(joint, ankle, Vector3.Transform(Vector3.UnitZ, twist), b.Thigh, b.Shin);
                Assert.True(Vector3.Distance(pose.End, ankle) < 1e-5f);
                world[leg] = RigSpace.Arc(Vector3.Transform(-Vector3.UnitY, twist), pose.Joint - joint) * twist;
                world[leg + 1] = RigSpace.Arc(Vector3.Transform(-Vector3.UnitY, twist), pose.End - pose.Joint) * twist;
            }
            foreach (int arm in new[] { 10, 13 })
                world[arm] = turn * Quaternion.CreateFromAxisAngle(Vector3.UnitX, (arm == 10 ? .5f : -.5f) * MathF.Sin(MathF.Tau * t));
            world[11] = world[10] * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -.4f);
            world[12] = world[11];
            world[14] = world[13] * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -.4f);
            world[15] = world[14];
            for (int i = 0; i < Names.Length; i++)
            {
                var up = Parents[i] < 0 ? Quaternion.Identity : world[Parents[i]];
                rotation[i][k] = RigSpace.Near(Quaternion.Conjugate(up) * world[i], k > 0 ? rotation[i][k - 1] : default);
            }
            root[k] = onHips ? default : new(body.Move.X, 0, body.Move.Y, 0);
            hips[k] = onHips ? new(pelvis, 0) : new(0, pelvis.Y, 0, 0);
        }
        BoneTrack[] tracks =
        [
            new(0, TrackPath.Translation, Interpolation.Linear, times, root), new(1, TrackPath.Translation, Interpolation.Linear, times, hips),
            .. rotation.Select((r, i) => new BoneTrack(i, TrackPath.Rotation, Interpolation.Linear, times, r))
        ];
        var clip = new MotionClip(name, tracks);
        if (travel) return clip;
        // Playing in place: take the travel out and forget it.
        var probe = new SkinnedModel(new Mesh([new(Vector3.Zero, Vector3.UnitY, Vector4.One, default)], []), bones, [0],
            [Matrix4x4.Identity], [new(0, 0, 0, 0, Vector4.UnitX)], [clip]);
        return new(name, [.. RootMotion.Extract(probe, clip, "root").Tracks]);
    };

    private static SkinnedModel Source() => Rig(Adult, Walk("walk", 0), Walk("arc", TurnRate), Walk("still", 0, travel: false),
        Walk("hips", 0, onHips: true), Walk("hipsArc", TurnRate, onHips: true));

    private static Vector3[] Positions(SkinnedModel rig, string clip, float seconds, bool loop = false)
    {
        var local = new Bone[rig.Bones.Count];
        rig.Sample(local, new float[rig.Morphs.Count], clip, seconds, loop);
        var pose = new JointSpace(local.Length);
        new RigSpace(rig).Evaluate(local, pose);
        return pose.Position;
    }

    private static bool Planted(float seconds, bool left)
    {
        float p = (seconds / Cycle + (left ? 0 : .5f)) % 1;
        return p is > .01f and < Stance - .01f;
    }

    public static TheoryData<string> Targets => ["child", "giant"];
    private static Build Pick(string name) => name == "child" ? Child : Giant;

    [Fact]
    public void AnIdenticalSkeletonReproducesEveryJoint()
    {
        var source = Source();
        var result = new Retargeter(source, Rig(Adult), new("hips", Limbs) { Root = "root" }).Apply(out var reports);
        Assert.Equal(source.Clips.Select(c => c.Name), result.Clips.Select(c => c.Name));
        Assert.All(reports, r => Assert.True(r is { HipDrop: 0, FootError: < 1e-5f }, $"{r}"));
        foreach (var clip in source.Clips)
            for (float t = 0; t <= clip.Duration; t += .037f)
            {
                var (a, b) = (Positions(source, clip.Name, t), Positions(result, clip.Name, t));
                for (int i = 0; i < a.Length; i++) Assert.True(Vector3.Distance(a[i], b[i]) < 2e-3f, $"{clip.Name} {t} {Names[i]}: {a[i]} {b[i]}");
            }
    }

    [Theory]
    [MemberData(nameof(Targets))]
    public void TravelScalesWithTheLegsAndStanceFeetStayPlantedAtTheirOwnHeight(string name)
    {
        var build = Pick(name);
        var source = Source();
        var retargeter = new Retargeter(source, Rig(build), Map(build));
        Assert.Equal((build.Thigh + build.Shin) / (Adult.Thigh + Adult.Shin), retargeter.Scale, 5);
        var result = retargeter.Apply(out var reports);
        Assert.All(reports, r => Assert.True(r.FootError < 1e-3f, $"{r}"));
        int root = result.FindBone(build.Prefix + "root"), left = result.FindBone(build.Prefix + "foot.L");
        int right = result.FindBone(build.Prefix + "foot.R");
        var end = Positions(result, "walk", Cycle)[root] - Positions(result, "walk", 0)[root];
        Assert.True(Vector3.Distance(end, new(0, 0, WalkSpeed * Cycle * retargeter.Scale)) < 1e-4f, $"{end}");

        foreach (string clip in new[] { "walk", "hips", "arc", "hipsArc" })
        {
            // On an arc, the wider or narrower stance turns with the body, which the planted foot follows.
            float width = MathF.Abs(build.HipWidth - Adult.HipWidth * retargeter.Scale);
            float allowed = clip.EndsWith("rc") ? width * TurnRate + .01f * WalkSpeed * retargeter.Scale
                : .01f * WalkSpeed * retargeter.Scale;
            foreach (int foot in new[] { left, right })
            {
                var last = Positions(result, clip, .37f * Tick)[foot];
                int samples = 0;
                // Ticks fall between keys, where interpolation is least exact.
                for (int i = 1; i < 60; i++)
                {
                    float t = (i + .37f) * Tick;
                    var at = Positions(result, clip, t)[foot];
                    if (Planted(t, foot == left) && Planted(t - Tick, foot == left))
                    {
                        Assert.True(MathF.Abs(at.Y - build.Ankle) < .001f * build.Hip, $"{clip} {t}: {at.Y} {build.Ankle}");
                        float slide = Vector3.Distance(at, last) / Tick;
                        Assert.True(slide <= allowed, $"{clip} {t}: {slide} > {allowed}");
                        samples++;
                    }
                    last = at;
                }
                Assert.True(samples > 30, $"{samples}");
            }
        }
    }

    [Theory]
    [MemberData(nameof(Targets))]
    public void LimbsPointTheSameWayWhateverTheBindPoseAndLocalAxes(string name)
    {
        var build = Pick(name);
        var source = Source();
        var result = new Retargeter(source, Rig(build), Map(build)).Apply(out _, "still");
        Assert.Single(result.Clips);
        var binds = Joints(build);
        for (float t = 0; t < 1; t += .05f)
        {
            var (a, b) = (Positions(source, "still", t), Positions(result, "still", t));
            int shift = b.Length - a.Length;
            foreach (var (from, to) in new[] { (10, 11), (11, 12), (13, 14), (14, 15), (2, 3) })
            {
                var want = Vector3.Normalize(a[to] - a[from]);
                var got = Vector3.Normalize(b[to + shift] - b[from + shift]);
                Assert.True(Vector3.Dot(want, got) > .9999f, $"{Names[to]} {t}: {want} {got}");
            }
            // Bones keep their own lengths, and knees bend forward.
            for (int i = 2; i < Names.Length; i++)
                Assert.Equal(Vector3.Distance(binds[i], binds[Parents[i]]), Vector3.Distance(b[i + shift], b[Parents[i] + shift]), 4);
            foreach (int leg in new[] { 4, 7 })
            {
                var (hip, knee, foot) = (b[leg + shift], b[leg + 1 + shift], b[leg + 2 + shift]);
                var middle = Vector3.Lerp(hip, foot, Vector3.Distance(hip, knee) / (Vector3.Distance(hip, knee) + Vector3.Distance(knee, foot)));
                Assert.True(knee.Z > middle.Z - 1e-4f, $"{t}: {knee} {middle}");
            }
        }
    }

    [Fact]
    public void HipsDropWhenShortLegsCannotReachAndTheLimitIsReported()
    {
        // Force adult distances onto a child, whose legs are too short for the stride.
        var source = Source();
        var map = Map(Child) with { Scale = .75f };
        new Retargeter(source, Rig(Child), map).Retarget(source.Clips[2], out var report);
        Assert.InRange(report.HipDrop, .001f, .1f * (Child.Thigh + Child.Shin));
        new Retargeter(source, Rig(Child), map with { MaxHipDrop = 0 }).Retarget(source.Clips[2], out var stiff);
        Assert.Equal(0, stiff.HipDrop);
        Assert.True(stiff.FootError > report.FootError, $"{stiff} {report}");
    }

    [Theory]
    [InlineData("walk", "root", RootCurve.Exact)]
    [InlineData("arc", "root", RootCurve.Exact)]
    [InlineData("hips", "hips", RootCurve.Uniform)]
    [InlineData("hipsArc", "hips", RootCurve.Exact)]
    [InlineData("hipsArc", "hips", RootCurve.Uniform)]
    public void ExtractedTravelPlusTheInPlacePoseIsTheOriginalMotion(string name, string bone, RootCurve curve)
    {
        var source = Source();
        var original = source.Clips.Single(c => c.Name == name);
        var clip = RootMotion.Extract(source, original, bone, curve);
        var inPlace = Rig(Adult, _ => clip);
        Assert.Throws<ArgumentException>(() => RootMotion.Extract(source, clip, bone));
        for (float t = 0; t <= 1; t += .0171f)
        {
            var (a, b) = (Positions(source, name, t), Positions(inPlace, name, t));
            var root = clip.Root!.At(t);
            var placement = Matrix4x4.CreateRotationY(root.Turn) * Matrix4x4.CreateTranslation(root.Move.X, 0, root.Move.Y);
            for (int i = 1; i < a.Length; i++)
                Assert.True(Vector3.Distance(a[i], Vector3.Transform(b[i], placement)) < 2e-3f, $"{t} {Names[i]}");
            Assert.True(new Vector2(b[1].X, b[1].Z).Length() < .05f, $"{t}: {b[1]}");
        }
        float turn = name.EndsWith("rc") ? TurnRate * Cycle : 0;
        Assert.Equal(turn, clip.Root!.Cycle.Turn, 4);
        // Small steps across several cycles add up to one large step, forward and back.
        var sum = default(RootStep);
        double at = .3;
        for (int i = 0; i < 200; i++) sum = sum.Then(clip.Root.Between(at, at += .0137));
        var whole = clip.Root.Between(.3, at);
        Assert.True(Vector2.Distance(sum.Move, whole.Move) < 1e-3f, $"{sum} {whole}");
        Assert.Equal(whole.Turn, sum.Turn, 3);
        var home = whole.Then(clip.Root.Between(at, .3));
        Assert.True(home.Move.Length() < 1e-3f && MathF.Abs(home.Turn) < 1e-4f, $"{home}");
    }

    [Fact]
    public void FullTurnsAreCountedInsteadOfWrapped()
    {
        var times = Enumerable.Range(0, 41).Select(i => i / 20f).ToArray();
        var spin = new MotionClip("spin", [new(0, TrackPath.Rotation, Interpolation.Linear, times,
            [.. times.Select(t => Quaternion.CreateFromAxisAngle(Vector3.UnitY, -t * MathF.Tau).AsVector4())])]);
        var clip = RootMotion.Extract(Rig(Adult), spin, "root");
        Assert.Equal(-2 * MathF.Tau, clip.Root!.Cycle.Turn, 3);
        Assert.Equal(-3 * MathF.Tau, clip.Root.Between(0, 1.5).Turn, 3);
        const double distant = 1L << 53;
        Assert.Equal(clip.Root.Between(0, 2), clip.Root.Between(distant, distant + 2));
        Assert.Equal(clip.Root.Between(2, 0), clip.Root.Between(-distant, -distant - 2));
    }

    private static AnimatorGraph Graph(SkinnedModel rig) => new(rig,
        [new("go", ParameterKind.Bool)],
        [new("base", [new("idle", null), new("walk", new ClipMotion("walk"))],
            [new("idle", "walk", .2f, Condition.IsTrue("go")), new("walk", "idle", .2f, Condition.IsFalse("go"))])]);

    private static (SkinnedModel Rig, float Scale) Walker(Build build)
    {
        var retargeter = new Retargeter(Source(), Rig(build), Map(build));
        var rig = retargeter.Apply(out _, "walk", "arc");
        return (Rig(build, [.. rig.Clips.Select(c => (Func<Bone[], MotionClip>)(_ => RootMotion.Extract(rig, c, build.Prefix + "root")))]), retargeter.Scale);
    }

    [Fact]
    public void TheAnimatorBlendsTravelByWeightAndForgetsItOnRestore()
    {
        var (rig, scale) = Walker(Child);
        var animator = Graph(rig).CreateAnimator();
        animator.Update(Tick);
        Assert.Equal(default, animator.RootDelta);
        animator.SetBool("go", true);
        animator.Update(Tick);
        for (int i = 0; i < 100; i++)
        {
            animator.Update(Tick);
            float weight = animator.Active().Single(a => a.State == "walk").Weight;
            Assert.Equal(WalkSpeed * scale * Tick * weight, animator.RootDelta.Move.Y, 5);
        }
        var copy = Graph(rig).CreateAnimator();
        copy.Restore(animator.Capture());
        Assert.Equal(default, copy.RootDelta);
        animator.Update(Tick);
        copy.Update(Tick);
        Assert.Equal(animator.RootDelta, copy.RootDelta);
    }

    /// <summary>A retargeted walker that moves only by root motion, on open ground and into a wall.</summary>
    private sealed class WalkGame(Build build, bool wall) : Game.Game, ICheckpointableGame
    {
        private readonly (SkinnedModel Rig, float Scale) _made = Walker(build);
        private Animator? _animator;
        private CharacterMotor _motor = null!;
        private float _asked, _moved;
        public FootSlide Left = null!, Right = null!;
        private static readonly PhysicsBox Ground = PhysicsBox.FromBounds(new(-50, -1, -50), new(50, 0, 50));
        public const float WallAt = 2;
        public int Draws;

        public override string Title => "Retarget";
        public override bool IsComplete => Tick >= 300;
        public override Replay<GameInput> Replay { get; } = new([new(300, GameInput.None)]);
        public float Scale => _made.Scale;
        public float Asked => _asked;
        public CharacterMotor Motor => _motor;

        protected override void OnReset()
        {
            (_animator ??= Graph(_made.Rig).CreateAnimator()).Reset();
            _motor = new(Vector3.Zero, new(.2f, .6f, .2f));
            (_asked, _moved) = (0, 0);
            (Left, Right) = (new(build.Ankle + .002f), new(build.Ankle + .002f));
        }

        protected override void OnTick(GameInput input)
        {
            _animator!.SetBool("go", Tick < 270);
            _animator.Update(RetargetTests.Tick);
            PhysicsBox[] solids = wall ? [Ground, PhysicsBox.FromBounds(new(-5, 0, WallAt), new(5, 3, WallAt + 1))] : [Ground];
            var step = _motor.Follow(_animator.RootDelta, 0, solids);
            _asked += step.Requested.Length();
            _moved += step.Moved.Length();
            var local = new Bone[_made.Rig.Bones.Count];
            _animator.Evaluate(local);
            var pose = new JointSpace(local.Length);
            new RigSpace(_made.Rig).Evaluate(local, pose);
            if (_animator.InTransition())
            {
                Left.Break();
                Right.Break();
                return;
            }
            Left.Add(pose.Position[_made.Rig.FindBone(build.Prefix + "foot.L")] + _motor.Feet, RetargetTests.Tick);
            Right.Add(pose.Position[_made.Rig.FindBone(build.Prefix + "foot.R")] + _motor.Feet, RetargetTests.Tick);
        }

        public override JsonObject State => new()
        {
            ["z"] = _motor.Feet.Z, ["y"] = _motor.Feet.Y, ["asked"] = _asked, ["moved"] = _moved,
            ["slide"] = Left.Distance + Right.Distance, ["state"] = _animator!.State()
        };

        public byte[] CaptureCheckpoint()
        {
            using var stream = new MemoryStream();
            using var w = new BinaryWriter(stream);
            var animator = _animator!.Capture();
            w.Write(animator.Length);
            w.Write(animator);
            foreach (float f in new[] { _asked, _moved, _motor.Feet.X, _motor.Feet.Y, _motor.Feet.Z }) w.Write(f);
            return stream.ToArray();
        }

        public void RestoreCheckpoint(ReadOnlySpan<byte> data) => throw new NotSupportedException();

        public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
        {
            Draws++;
            _animator!.Apply(_made.Rig.CreatePose());
            return new Scene();
        }
    }

    [Theory]
    [MemberData(nameof(Targets))]
    public void AWalkDrivenByRootMotionCoversItsDistanceWithPlantedFeet(string name)
    {
        var game = new WalkGame(Pick(name), wall: false);
        var session = new GameSession(game);
        while (session.Step()) { }
        Assert.Equal(game.Asked, game.Motor.Feet.Z, 3);
        // 270 ticks of walking less the ease in, plus the ease out.
        Assert.InRange(game.Asked, WalkSpeed * game.Scale * 4.3f, WalkSpeed * game.Scale * 4.6f);
        foreach (var foot in new[] { game.Left, game.Right })
        {
            Assert.True(foot.ContactSamples > 100, $"{foot.ContactSamples}");
            Assert.True(foot.Distance / foot.ContactSamples < .01f * WalkSpeed * game.Scale * Tick, $"{foot.Distance}");
        }
    }

    [Fact]
    public void AWallStopsRootMotionAndTheBlockedDistanceIsReported()
    {
        var game = new WalkGame(Child, wall: true);
        var session = new GameSession(game);
        float before = 0;
        while (session.Step())
        {
            Assert.True(game.Motor.Feet.Z + .2f <= WalkGame.WallAt + 1e-4f, $"{game.Motor.Feet}");
            Assert.True(game.Motor.Feet.Z >= before - 1e-5f);
            Assert.InRange(game.Motor.Feet.Y, -1e-3f, 1e-3f);
            before = game.Motor.Feet.Z;
        }
        Assert.Equal(WalkGame.WallAt - .2f, game.Motor.Feet.Z, 2);
        Assert.True(game.Asked > game.Motor.Feet.Z + .5f, $"{game.Asked}");
    }

    [Fact]
    public void DrawingNeverChangesTheMovement()
    {
        static List<string> Run(int drawEvery)
        {
            var game = new WalkGame(Giant, wall: true);
            var session = new GameSession(game);
            var trace = new List<string>();
            for (int i = 0; session.Step(); i++)
            {
                for (int d = 0; drawEvery > 0 && d < i % drawEvery; d++) game.Draw(true, 1, 0);
                trace.Add(session.Snapshot().ToJsonString());
            }
            Assert.Equal(drawEvery > 0, game.Draws > 0);
            return trace;
        }
        var headless = Run(0);
        Assert.Equal(300, headless.Count);
        Assert.Equal(headless, Run(0));
        Assert.Equal(headless, Run(3));
    }

    [Fact]
    public void MappingMistakesAreRejected()
    {
        var source = Source();
        var target = Rig(Child);
        void Fails(RetargetMap map, string text)
        {
            var error = Assert.ThrowsAny<Exception>(() => new Retargeter(source, target, map));
            Assert.Contains(text, error.Message);
        }
        var good = Map(Child);
        Fails(good with { Bones = null }, "no counterpart");
        Fails(good with { Bones = [.. good.Bones!, good.Bones![0]] }, "paired twice");
        Fails(good with { Hips = "pelvis" }, "Unknown bone");
        Fails(good with { Root = "hips" }, "Leave Root null");
        Fails(good with { Scale = 0 }, "positive finite scale");
        Fails(good with { MaxHipDrop = 1 }, "MaxHipDrop");
        Fails(good with { Limbs = [new("foot.L", "shin.L", "thigh.L")] }, "descend");
        Fails(good with { Limbs = [Limbs[0], Limbs[0]] }, "shares a bone");
        Assert.Throws<ArgumentException>(() => new Retargeter(source, target, good).Apply(out _, "fly"));
        // A clip name that the target already has would be ambiguous.
        Assert.Throws<ArgumentException>(() => new Retargeter(source, Rig(Child, Walk("walk", 0)), good).Apply(out _, "walk"));
    }
}
