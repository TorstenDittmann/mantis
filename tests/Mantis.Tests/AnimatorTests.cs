using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class AnimatorTests
{
    private const float Tick = 1 / 60f;

    private static Bone B(string name, int parent, Vector3 at = default) => new(name, parent, at, Quaternion.Identity, Vector3.One);

    // root -> spine -> arm, and root -> leg. Root translation tracks move the root at a known velocity.
    private static readonly Bone[] Bones = [B("root", -1), B("spine", 0, Vector3.UnitY), B("arm", 1, Vector3.UnitX), B("leg", 0, -Vector3.UnitY)];

    private static MotionClip Slide(string name, Vector2 velocity, float seconds) => new(name, [
        new(0, TrackPath.Translation, Interpolation.Linear, [0, seconds],
            [default, new(velocity.X * seconds, 0, velocity.Y * seconds, 0)])
    ]);

    private static MotionClip Turn(string name, int bone, float angle, float seconds = 1) => new(name, [
        new(bone, TrackPath.Rotation, Interpolation.Linear, [0, seconds],
            [Quaternion.Identity.AsVector4(), Quaternion.CreateFromAxisAngle(Vector3.UnitY, angle).AsVector4()])
    ]);

    private static SkinnedModel Rig() => new(
        new Mesh([new(Vector3.Zero, Vector3.UnitY, Vector4.One, default)], []), Bones, [0], [Matrix4x4.Identity],
        [new(0, 0, 0, 0, Vector4.UnitX)],
        [
            Slide("idle", default, 2), Slide("fwd", new(0, 1), 1), Slide("left", new(1, 0), 2), Slide("back", new(0, -1), 1),
            Slide("run", new(0, 3), .5f), Turn("spin", 0, MathF.PI / 2), Turn("wave", 2, MathF.PI / 2), Turn("kick", 3, -1, .5f),
            Turn("hold", 1, .5f, 2)
        ]);

    [Fact]
    public void ContactFollowsAMovingLedgeWithACapAndStillStopsAtAWall()
    {
        var root = RootMotion.Extract(Rig(), Slide("reach", Vector2.UnitY, 1), "root").Root!;
        Assert.Equal(.3f, root.Approach(0, .25f, new(0, 4), .05f).Move.Y, 5);
        Assert.Equal(default, root.Approach(1, 1, default, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => root.Approach(.4f, .3f, default, 1));
        var motor = new CharacterMotor(Vector3.Zero, new(.2f, .6f, .2f));
        PhysicsBox[] wall = [PhysicsBox.FromBounds(new(-2, -3, .8f), new(2, 3, 1))];
        Vector2 position = default, stopped = default;
        var hand = new Vector2(0, .15f);
        for (int i = 0; i < 60; i++)
        {
            var ledge = new Vector2(i < 30 ? 0 : .1f, 1.25f);
            RootStep Step(Vector2 at) => root.Approach(i / 60f, (i + 1) / 60f, ledge - at - hand, .01f);
            position += Step(position).Move;
            stopped += motor.Follow(Step(stopped), 0, wall, gravity: 0).Moved;
        }
        Assert.InRange(Vector2.Distance(position + hand, new(.1f, 1.25f)), 0, .00001f);
        Assert.InRange(stopped.Y, .59f, .601f);
    }

    [Fact]
    public void VisualPoseStaggersOnlyVisualWorkAndDecaysFromTheLastVisibleFrame()
    {
        var graph = new AnimatorGraph(Rig(), Parameters, [new("body",
            [new("walk", new ClipMotion("fwd")), new("still", new ClipMotion("idle"))],
            [new("walk", "still", 0, Condition.IsTrue("go"))])]);
        var animator = graph.CreateAnimator();
        var visual = new VisualPose(animator, [.1f, 0, 0, 0]);
        animator.Update(.5f);
        Assert.True(visual.Sample(0, 4));
        Assert.False(visual.Sample(1, 4));
        animator.SetBool("go", true);
        animator.Update(Tick);
        var state = animator.Capture();
        Assert.True(visual.Sample(2, 4));
        Assert.False(visual.Sample(2, 4));
        Assert.Equal(.5f, visual.Bones[0].Translation.Z, 4);
        Assert.Equal(state, animator.Capture());
        Assert.Equal(0, Pose(animator)[0].Translation.Z);
        animator.Update(.05f);
        visual.Sample(4, 4);
        Assert.Equal(.25f, visual.Bones[0].Translation.Z, 4);
        animator.Update(.06f);
        visual.Sample(8, 4);
        Assert.Equal(Pose(animator), visual.Bones.ToArray());
        visual.Reset();
        Assert.True(visual.Sample(1, 4));
        Assert.Throws<ArgumentException>(() => new VisualPose(animator, [.1f]));
    }

    [Fact]
    public void SkippingOrRepeatingVisualSamplesKeepsRootTravelAndGameplayMarkersExact()
    {
        var clip = RootMotion.Extract(Rig(), Slide("walk", Vector2.UnitY, 1), "root");
        var model = new SkinnedModel(Bones, [clip]);
        var graph = new AnimatorGraph(model, [], [new("base", [new("walk", new ClipMotion("walk"))], [])]);
        var every = graph.CreateAnimator();
        var sparse = graph.CreateAnimator();
        var visuals = new VisualPose(sparse);
        var skin = model.CreatePose();
        var hits = new List<int>();
        float distance = 0;
        for (int tick = 0; tick < 120; tick++)
        {
            every.Update(Tick);
            sparse.Update(Tick);
            if (visuals.Sample(tick, 4, 1)) visuals.Apply(skin);
            Assert.False(visuals.Sample(tick, 4, 1));
            Assert.Equal(every.RootDelta, sparse.RootDelta);
            Assert.Equal(every.StateTime(), sparse.StateTime());
            float last = distance;
            distance += sparse.RootDelta.Move.Y;
            if (last < .49f && distance >= .49f || last < 1.49f && distance >= 1.49f) hits.Add(tick);
        }
        Assert.Equal([29, 89], hits);
        Assert.Equal(every.Capture(), sparse.Capture());
    }

    private static AnimatorParameter[] Parameters =>
    [
        new("x", ParameterKind.Float), new("z", ParameterKind.Float), new("go", ParameterKind.Bool),
        new("hit", ParameterKind.Trigger), new("speed", ParameterKind.Float)
    ];

    private static BlendSpace Locomotion(bool match = true) => new("x", "z", [
        new("idle", Vector2.Zero), new("fwd", new(0, 1)), new("left", new(1, 0)), new("back", new(0, -1)), new("run", new(0, 3))
    ]) { MatchSpeed = match };

    private static Bone[] Pose(Animator animator)
    {
        var local = new Bone[Bones.Length];
        animator.Evaluate(local);
        return local;
    }

    private static Dictionary<string, float> Weights(Animator animator, int layer = 0) =>
        animator.Active(layer).ToDictionary(a => a.State, a => a.Weight);

    [Fact]
    public void DirectionalBlendSpaceInterpolatesByAngleAndMagnitudeWithWeightsSummingToOne()
    {
        var graph = new AnimatorGraph(Rig(), Parameters, [new("base", [new("move", Locomotion())], [])]);
        var motion = graph.Layers[0].States[0].Motion!;
        Span<float> w = stackalloc float[5];
        motion.Weights(new(0, 1), w);
        float[] expected = [0, 1, 0, 0, 0];
        for (int i = 0; i < 5; i++) Assert.Equal(expected[i], w[i], 5);
        motion.Weights(new(0, .5f), w);
        Assert.Equal(.5f, w[0], 5);
        Assert.Equal(.5f, w[1], 5);
        // Halfway around the arc keeps the magnitude: no idle, equal forward and left.
        var diagonal = Vector2.Normalize(Vector2.One);
        motion.Weights(diagonal, w);
        Assert.Equal(0, w[0], 5);
        Assert.Equal(.5f, w[1], 5);
        Assert.Equal(.5f, w[2], 5);
        motion.Weights(new(0, 2), w);
        Assert.Equal(.5f, w[1], 5);
        Assert.Equal(.5f, w[4], 5);
        for (float x = -4; x <= 4; x += .37f)
        for (float z = -4; z <= 4; z += .41f)
        {
            motion.Weights(new(x, z), w);
            Assert.Equal(1, w.ToArray().Sum(), 4);
            Assert.All(w.ToArray(), v => Assert.InRange(v, 0, 1));
        }
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(.4f, .3f)]
    [InlineData(.70710677f, .70710677f)]
    [InlineData(.8f, 0)]
    [InlineData(0, 2.2f)]
    public void MatchedBlendSpaceMovesItsRootAtTheParameterVelocity(float x, float z)
    {
        // Clips last 2, 1 and 0.5 seconds, so a plain average of their cycles would not match.
        var graph = new AnimatorGraph(Rig(), Parameters, [new("base", [new("move", Locomotion())], [])]);
        var animator = graph.CreateAnimator();
        animator.SetFloat("x", x);
        animator.SetFloat("z", z);
        // Stay inside one cycle, then measure the root's speed over a tick.
        animator.Update(.05f);
        var a = Pose(animator)[0].Translation;
        animator.Update(Tick);
        var b = Pose(animator)[0].Translation;
        var velocity = (b - a) / Tick;
        Assert.Equal(new Vector2(x, z).Length(), velocity.Length(), 2);
        // Along an axis every contributing clip moves the same way, so the direction is exact too.
        // Between clips of different cycle lengths, the longer cycle pulls the direction toward itself.
        if (x == 0 || z == 0)
        {
            Assert.InRange(velocity.X, x - .01f, x + .01f);
            Assert.InRange(velocity.Z, z - .01f, z + .01f);
        }

        var plain = new AnimatorGraph(Rig(), Parameters, [new("base", [new("move", Locomotion(false))], [])]).CreateAnimator();
        plain.SetFloat("x", x);
        plain.SetFloat("z", z);
        plain.Update(.05f);
        a = Pose(plain)[0].Translation;
        plain.Update(Tick);
        float speed = ((Pose(plain)[0].Translation - a) / Tick).Length();
        if (x != 0 && z != 0 || z > 1) Assert.True(MathF.Abs(speed - new Vector2(x, z).Length()) > .02f, $"{speed}");
    }

    [Fact]
    public void TransitionsWaitForConditionsAndExitTimeThenCrossFadeWithSmoothWeights()
    {
        var graph = new AnimatorGraph(Rig(), Parameters, [new("base",
        [
            new("idle", new ClipMotion("idle")), new("spin", new ClipMotion("spin")) { Loop = false },
            new("kick", new ClipMotion("kick")) { Loop = false }
        ],
        [
            new("idle", "spin", .5f, Condition.IsTrue("go"), new Condition("speed", ConditionTest.Greater, 2)),
            new("spin", "idle", .25f) { ExitTime = .9f },
            new(null, "kick", .1f, Condition.IsTrue("hit")),
            new("kick", "idle", 0) { ExitTime = 1 },
        ])]);
        var animator = graph.CreateAnimator();
        animator.SetBool("go", true);
        animator.SetFloat("speed", 2);
        animator.Update(Tick);
        Assert.Equal("idle", animator.State());
        animator.SetFloat("speed", 2.5f);
        animator.Update(Tick);
        Assert.Equal("spin", animator.State());
        Assert.True(animator.InTransition());
        Assert.Equal(0, Weights(animator)["spin"]);
        animator.SetBool("go", false);

        // A smoothstep ramp: slow at both ends, half way at half time, always summing to one.
        var ramp = new List<float>();
        for (int i = 0; i < 30; i++)
        {
            animator.Update(Tick);
            var w = Weights(animator);
            if (w.Count == 2) Assert.Equal(1, w.Values.Sum(), 5);
            ramp.Add(w["spin"]);
        }
        Assert.Equal(.5f, ramp[14], 2);
        Assert.True(ramp[1] - ramp[0] < ramp[15] - ramp[14]);
        Assert.Equal(1, ramp[^1]);
        Assert.False(animator.InTransition());
        Assert.Equal(["spin"], Weights(animator).Keys);

        // The exit time is normalized: the one-second clip leaves after .9 seconds in the state.
        while (animator.State() == "spin") animator.Update(Tick);
        Assert.InRange(animator.Time, 2 * Tick + .9f - 1e-3, 2 * Tick + .9f + Tick + 1e-3);

        // A trigger lasts one update. It starts an any-state transition, which interrupts the fade.
        animator.Update(Tick);
        var before = Weights(animator);
        animator.SetTrigger("hit");
        Assert.Equal(1, animator.Get("hit"));
        animator.Update(Tick);
        Assert.Equal(0, animator.Get("hit"));
        Assert.Equal("kick", animator.State());
        var after = Weights(animator);
        // Both fading states keep their weights at the moment of interruption.
        Assert.Equal(before["idle"] + before["spin"], after["idle"] + after["spin"], 5);
        Assert.InRange(after["spin"], before["spin"] - .05f, before["spin"]);
        Assert.Equal(3, after.Count);
        for (int i = 0; i < 7; i++) animator.Update(Tick);
        Assert.Equal(["kick"], Weights(animator).Keys);
        // Any-state transitions never restart the current state.
        animator.SetTrigger("hit");
        animator.Update(Tick);
        Assert.False(animator.InTransition());
        // A zero-length transition switches at once after the clip's last frame.
        while (animator.State() == "kick") animator.Update(Tick);
        Assert.Equal(["idle"], Weights(animator).Keys);
    }

    [Fact]
    public void CrossFadeIsContinuousAcrossInterruptionsAndPhaseMatchingKeepsTheCycle()
    {
        var graph = new AnimatorGraph(Rig(), Parameters, [new("base",
        [
            new("a", new ClipMotion("spin")) { Loop = false }, new("b", new ClipMotion("wave")) { Loop = false },
            new("c", new ClipMotion("hold")) { Loop = false }
        ],
        [
            new("a", "b", .3f, Condition.IsTrue("go")) { MatchPhase = true },
            new("b", "c", .3f, Condition.IsFalse("go")),
            new("c", "a", .3f, Condition.IsTrue("go")),
        ])]);
        var animator = graph.CreateAnimator();
        for (int i = 0; i < 25; i++) animator.Update(Tick);
        double phase = (animator.StateTime() + Tick) % 1;
        animator.SetBool("go", true);
        animator.Update(Tick);
        Assert.Equal("b", animator.State());
        Assert.Equal(phase, animator.StateTime(), 5);

        // Flip the goal every few ticks: no joint jumps by more than its fastest clip rate.
        var last = Pose(animator);
        for (int i = 0; i < 120; i++)
        {
            if (i % 7 == 0) animator.SetBool("go", !(animator.Get("go") > .5f));
            animator.Update(Tick);
            var pose = Pose(animator);
            for (int b = 0; b < pose.Length; b++)
            {
                float angle = 2 * MathF.Acos(MathF.Min(1, MathF.Abs(Quaternion.Dot(pose[b].Rotation, last[b].Rotation))));
                // Clips turn at most .03 rad a tick, and a .3 s fade between poses 1.6 rad apart adds .14.
                Assert.True(angle < .2f, $"bone {b} turned {angle} rad in tick {i}");
            }
            last = pose;
        }
    }

    [Fact]
    public void MasksLimitOverrideLayersAndAdditiveLayersAddTheirDifferenceFromBind()
    {
        var rig = Rig();
        var upper = new BoneMask(rig, ("spine", .5f), ("arm", 1));
        Assert.Equal([0, .5f, 1, 0], Enumerable.Range(0, 4).Select(i => upper[i]));
        var graph = new AnimatorGraph(rig, Parameters,
        [
            new("base", [new("spin", new ClipMotion("spin")) { Loop = false }], []),
            new("upper", [new("none", null), new("hold", new ClipMotion("hold")) { Loop = false }],
                [new("none", "hold", 0, Condition.IsTrue("go"))]) { Mask = upper },
            new("add", [new("wave", new ClipMotion("wave")) { Loop = false }], []) { Blend = LayerBlend.Additive, Weight = .5f },
        ]);
        var animator = graph.CreateAnimator();
        animator.Update(1);
        var pose = Pose(animator);
        var spin = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2);
        // The empty upper state leaves the base visible. Half the wave adds on top of the bind arm.
        AssertNear(spin, pose[0].Rotation);
        AssertNear(Quaternion.Identity, pose[1].Rotation);
        AssertNear(Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 4), pose[2].Rotation);

        animator.SetBool("go", true);
        animator.Update(Tick);
        Assert.Equal("hold", animator.State(1));
        animator.Update(2);
        pose = Pose(animator);
        AssertNear(spin, pose[0].Rotation);
        // Hold turns the spine by .5 rad: half of it under a half-weight mask.
        AssertNear(Quaternion.CreateFromAxisAngle(Vector3.UnitY, .25f), pose[1].Rotation);
        AssertNear(Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 4), pose[2].Rotation);
        AssertNear(Quaternion.Identity, pose[3].Rotation);

        animator.SetLayerWeight(2, 0);
        AssertNear(Quaternion.Identity, Pose(animator)[2].Rotation);
        Assert.Throws<ArgumentOutOfRangeException>(() => animator.SetLayerWeight(2, 1.5f));

        // Applying to a pose deforms it with the blended transforms.
        var skin = rig.CreatePose();
        animator.Apply(skin);
        Assert.Equal(Matrix4x4.CreateFromQuaternion(spin).M11, skin.BoneWorld(0).M11, 5);
        Assert.Throws<ArgumentException>(() => animator.Apply(Rig().CreatePose()));
    }

    private static void AssertNear(Quaternion expected, Quaternion actual) =>
        Assert.True(MathF.Abs(Quaternion.Dot(expected, actual)) > .99999f, $"{expected} != {actual}");

    private static AnimatorGraph Machine(SkinnedModel rig) => new(rig, Parameters,
    [
        new("base", [new("move", Locomotion()), new("spin", new ClipMotion("spin"))],
        [
            new("move", "spin", .4f, Condition.IsTrue("hit")),
            new("spin", "move", .3f, Condition.IsFalse("go")) { ExitTime = .5f },
        ]),
        new("arm", [new("none", null), new("wave", new ClipMotion("wave")) { Loop = false }],
            [new("none", "wave", .2f, Condition.IsTrue("go")), new("wave", "none", .2f) { ExitTime = 1 }])
        { Mask = new BoneMask(rig, ("arm", 1)) },
    ]);

    [Fact]
    public void SnapshotsResumeMidFadeExactlyAndRejectOtherGraphs()
    {
        var rig = Rig();
        var a = Machine(rig).CreateAnimator();
        void Drive(Animator animator, int i)
        {
            animator.SetFloat("x", MathF.Sin(i * .05f));
            animator.SetFloat("z", 1 + MathF.Cos(i * .03f));
            animator.SetBool("go", i % 50 < 30);
            if (i % 40 == 10) animator.SetTrigger("hit");
            animator.Update(Tick);
        }
        for (int i = 0; i < 53; i++) Drive(a, i);
        Assert.True(a.InTransition() || a.InTransition(1));
        var saved = a.Capture();
        var b = Machine(rig).CreateAnimator();
        b.Restore(saved);
        Assert.Equal(saved, b.Capture());
        for (int i = 53; i < 200; i++)
        {
            Drive(a, i);
            Drive(b, i);
            Assert.Equal(Pose(a), Pose(b));
        }

        Assert.Throws<InvalidDataException>(() => b.Restore(saved.AsSpan(0, saved.Length - 3)));
        Assert.Throws<InvalidDataException>(() => b.Restore([.. saved, 0]));
        var other = new AnimatorGraph(rig, Parameters[..2], [new("base", [new("move", new ClipMotion("fwd"))], [])]);
        Assert.Throws<InvalidDataException>(() => other.CreateAnimator().Restore(saved));
        b.Reset();
        Assert.Equal("move", b.State());
        Assert.Equal(0, b.Time);
    }

    private sealed class Drill : Game.Game, ICheckpointableGame
    {
        private static readonly SkinnedModel Model = Rig();
        private static readonly AnimatorGraph Graph = Machine(Model);
        private readonly Animator _animator = Graph.CreateAnimator();
        private readonly Bone[] _pose = new Bone[Bones.Length];
        public int Restores;
        public override string Title => "Drill";
        public override bool IsComplete => Tick >= 400;
        public override Replay<GameInput> Replay { get; } = new([
            new(40, GameInput.Use), new(41, GameInput.North), new(150, GameInput.Use), new(220, GameInput.East),
            new(300, GameInput.Use), new(400, GameInput.None)]);
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();

        protected override void OnReset() => _animator.Reset();

        protected override void OnTick(GameInput input)
        {
            _animator.SetFloat("z", input == GameInput.North ? 2 : MathF.Max(0, _animator.Get("z") - .02f));
            _animator.SetFloat("x", input == GameInput.East ? .8f : _animator.Get("x") * .97f);
            _animator.SetBool("go", input == GameInput.Use || _animator.Get("go") > .5f && Tick % 90 != 0);
            if (input == GameInput.Use) _animator.SetTrigger("hit");
            _animator.Update(1 / 60f);
        }

        public override JsonObject State
        {
            get
            {
                _animator.Evaluate(_pose);
                var bones = new JsonArray();
                foreach (var b in _pose)
                    bones.Add(new JsonArray(b.Translation.X, b.Translation.Z, b.Rotation.X, b.Rotation.Y, b.Rotation.Z, b.Rotation.W));
                return new()
                {
                    ["rig"] = new JsonObject
                    {
                        ["state"] = _animator.State(), ["arm"] = _animator.State(1), ["fading"] = _animator.InTransition(),
                        ["bones"] = bones
                    }
                };
            }
        }

        public byte[] CaptureCheckpoint() => _animator.Capture();

        public void RestoreCheckpoint(ReadOnlySpan<byte> data)
        {
            Restores++;
            _animator.Restore(data);
        }
    }

    [Fact]
    public void ReplaySeeksThroughCheckpointsLandInsideFadesWithTheSamePose()
    {
        var reference = new GameSession(new Drill());
        reference.ConfigureCheckpoints(maxCount: 0);
        var frames = new List<JsonObject> { reference.Snapshot() };
        while (reference.Step()) frames.Add(reference.Snapshot());
        var fading = Enumerable.Range(0, frames.Count).Where(t => (bool)frames[t]["state"]!["rig"]!["fading"]!).ToArray();
        Assert.NotEmpty(fading);

        var game = new Drill();
        var session = new GameSession(game);
        session.ConfigureCheckpoints(interval: 30);
        session.Seek(400);
        foreach (int tick in new[] { fading[^1], fading[0], fading[fading.Length / 2], 1, 399 })
        {
            session.Seek(tick);
            Assert.True(JsonNode.DeepEquals(frames[tick], session.Snapshot()), $"tick {tick}");
            for (int i = 1; i <= 20 && session.Step(); i++)
                Assert.True(JsonNode.DeepEquals(frames[tick + i], session.Snapshot()), $"tick {tick + i}");
        }
        Assert.True(game.Restores >= 3, $"{game.Restores} restores");
    }

    [Fact]
    public void FootSlideCountsOnlySettledContact()
    {
        var foot = new FootSlide(.05f);
        foot.Add(new(0, .2f, 0), Tick);
        foot.Add(new(.1f, .04f, 0), Tick); // Touching down fast.
        Assert.False(foot.InContact);
        foot.Add(new(.11f, .04f, 0), Tick);
        Assert.True(foot.InContact);
        foot.Add(new(.11f, .04f, .02f), Tick);
        foot.Add(new(.2f, .3f, .02f), Tick);
        Assert.False(foot.InContact);
        Assert.Equal(.03f, foot.Distance, 5);
        Assert.Equal(1.2f, foot.MaxSpeed, 3);
        Assert.Equal(2, foot.ContactSamples);
        var saved = foot.Snapshot;
        var copy = new FootSlide(.05f) { Snapshot = saved };
        Assert.Equal(saved, copy.Snapshot);
        foot.Clear();
        Assert.Equal(0, foot.Distance);
    }

    [Fact]
    public void GraphsRejectInvalidReferencesAndConditions()
    {
        var rig = Rig();
        AnimatorLayer Layer(params Transition[] transitions) =>
            new("base", [new("a", new ClipMotion("idle")), new("b", new ClipMotion("fwd"))], transitions);
        Assert.Throws<ArgumentException>(() => new AnimatorGraph(rig, Parameters, [new("base", [new("a", new ClipMotion("nope"))], [])]));
        Assert.Throws<ArgumentException>(() => new AnimatorGraph(rig, Parameters,
            [new("base", [new("a", null), new("a", null)], [])]));
        Assert.Throws<ArgumentException>(() => new AnimatorGraph(rig, Parameters, [Layer(new Transition("a", "c", 0))]));
        Assert.Throws<ArgumentException>(() => new AnimatorGraph(rig, Parameters, [Layer(new Transition("a", "b", -1))]));
        Assert.Throws<ArgumentException>(() => new AnimatorGraph(rig, Parameters,
            [Layer(new Transition("a", "b", 0, new Condition("go", ConditionTest.Greater, 0)))]));
        Assert.Throws<ArgumentException>(() => new AnimatorGraph(rig, Parameters, [Layer(new Transition("a", "b", 0, Condition.IsTrue("x")))]));
        Assert.Throws<KeyNotFoundException>(() => new AnimatorGraph(rig, Parameters, [Layer(new Transition("a", "b", 0, Condition.IsTrue("none")))]));
        Assert.Throws<ArgumentException>(() => new AnimatorGraph(rig, Parameters, [Layer() with { Blend = LayerBlend.Additive }]));
        Assert.Throws<ArgumentException>(() => new AnimatorGraph(rig, Parameters, [Layer() with { Mask = new BoneMask(Rig()) }]));
        Assert.Throws<ArgumentException>(() => new AnimatorGraph(rig, [.. Parameters, new("x", ParameterKind.Float)], [Layer()]));
        Assert.Throws<ArgumentException>(() => new AnimatorGraph(rig, [new("b", ParameterKind.Bool, .5f)], [Layer()]));
        Assert.Throws<ArgumentException>(() => new AnimatorGraph(rig, Parameters,
            [new("base", [new("m", new BlendSpace("x", "go", [new("idle", default)]))], [])]));
        Assert.Throws<ArgumentException>(() => new AnimatorGraph(rig, Parameters,
            [new("base", [new("m", new BlendSpace("x", "z", [new("idle", default), new("fwd", default)]))], [])]));
        Assert.Throws<KeyNotFoundException>(() => new BoneMask(rig, ("tail", 1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new BoneMask(rig, ("arm", 2)));

        var animator = new AnimatorGraph(rig, Parameters, [Layer()]).CreateAnimator();
        Assert.Throws<ArgumentException>(() => animator.SetBool("x", true));
        Assert.Throws<ArgumentException>(() => animator.SetFloat("go", 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => animator.SetFloat("x", float.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => animator.Update(-1));
        Assert.Throws<ArgumentException>(() => animator.Evaluate(new Bone[2]));
    }
}
