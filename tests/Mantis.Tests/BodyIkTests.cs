using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class BodyIkTests
{
    private const float Tick = 1 / 60f;
    private const int LeftFoot = 0, RightFoot = 1, LeftHand = 2, RightHand = 3;

    // A biped about 1.6 units tall that faces +Z. The unit scale and the turned armature mimic a DCC export:
    // bones are authored in units of 1 / unit, Z up, under a root that converts them.
    private static SkinnedModel Rig(float unit = 1, bool zUp = false)
    {
        var turn = zUp ? Quaternion.CreateFromAxisAngle(Vector3.UnitX, -MathF.PI / 2) : Quaternion.Identity;
        Vector3 V(float x, float y, float z) => Vector3.Transform(new Vector3(x, y, z), Quaternion.Inverse(turn)) / unit;
        Bone B(string name, int parent, Vector3 at) => new(name, parent, at, Quaternion.Identity, Vector3.One);
        Bone[] bones =
        [
            new("root", -1, Vector3.Zero, turn, new Vector3(unit)),
            B("hips", 0, V(0, .9f, 0)), B("spine", 1, V(0, .15f, 0)), B("chest", 2, V(0, .2f, 0)),
            B("thigh.L", 1, V(.1f, -.04f, 0)), B("shin.L", 4, V(0, -.4f, .02f)), B("foot.L", 5, V(0, -.4f, -.02f)),
            B("thigh.R", 1, V(-.1f, -.04f, 0)), B("shin.R", 7, V(0, -.4f, .02f)), B("foot.R", 8, V(0, -.4f, -.02f)),
            B("arm.L", 3, V(.2f, .15f, 0)), B("forearm.L", 10, V(0, -.3f, -.02f)), B("hand.L", 11, V(0, -.28f, .02f)),
            B("arm.R", 3, V(-.2f, .15f, 0)), B("forearm.R", 13, V(0, -.3f, -.02f)), B("hand.R", 14, V(0, -.28f, .02f)),
        ];
        var clip = new MotionClip("idle", [new(3, TrackPath.Rotation, Interpolation.Linear, [0, 1],
            [Quaternion.Identity.AsVector4(), Quaternion.Identity.AsVector4()])]);
        return new(new Mesh([new(Vector3.Zero, Vector3.UnitY, Vector4.One, default)], []), bones, [0], [Matrix4x4.Identity],
            [new(0, 0, 0, 0, Vector4.UnitX)], [clip]);
    }

    [Fact]
    public void ARigNeedsNoMesh()
    {
        var skinned = Rig();
        var bare = new SkinnedModel([.. skinned.Bones], [.. skinned.Clips]);
        Assert.Empty(bare.Parts);
        Assert.Equal(0, bare.VertexCount);
        Assert.Throws<InvalidOperationException>(() => bare.Mesh);
        Assert.Throws<ArgumentException>(() => new SkinnedModel([]));
        Assert.Throws<ArgumentException>(() => new SkinnedModel([], [.. skinned.Bones], []));

        IkGoal[] goals = [new(LeftFoot, new(.15f, .3f, .2f)), new(RightHand, new(-.3f, 1.2f, .4f))];
        SkinPose[] poses = [skinned.CreatePose(), bare.CreatePose(), bare.CreatePose(SkinningMode.Gpu)];
        foreach (var pose in poses)
        {
            Solver(pose.Model).Solve(pose.Model.Bones.ToArray(), pose, Matrix4x4.Identity, goals);
            pose.Sample("idle", 0);
            Solver(pose.Model).Solve(pose.Model.Bones.ToArray(), pose, Matrix4x4.Identity, goals);
        }
        for (int i = 0; i < bare.Bones.Count; i++)
        {
            Assert.Equal(poses[0].BoneWorld(i), poses[1].BoneWorld(i));
            Assert.Equal(poses[0].BoneWorld(i), poses[2].BoneWorld(i));
        }
        Assert.Equal(Enumerable.Range(0, bare.Bones.Count).Min(i => poses[1].BoneWorld(i).M42), poses[1].Min.Y);
        var scene = new Scene();
        poses[1].AddTo(scene, Matrix4x4.Identity, Vector4.One);
        Assert.Empty(scene.Batches);
        Assert.Throws<InvalidOperationException>(() => poses[1].Mesh);
    }

    private static BodyIk Solver(SkinnedModel rig, float unit = 1, bool zUp = false)
    {
        var turn = zUp ? Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI / 2) : Quaternion.Identity;
        Vector3 D(Vector3 v) => Vector3.Transform(v, turn);
        IkLimb Limb(string name, string a, string b, string c, Vector3 pole, float contact) => new(name, a, b, c, pole)
            { Contact = D(new(0, -contact / unit, 0)), Normal = D(Vector3.UnitY), Forward = D(Vector3.UnitZ) };
        return new(rig, "hips", ["spine", "chest"],
        [
            Limb("left foot", "thigh.L", "shin.L", "foot.L", Vector3.UnitZ, .06f), Limb("right foot", "thigh.R", "shin.R", "foot.R", Vector3.UnitZ, .06f),
            Limb("left hand", "arm.L", "forearm.L", "hand.L", new(.5f, -.6f, -.6f), .05f), Limb("right hand", "arm.R", "forearm.R", "hand.R", new(-.5f, -.6f, -.6f), .05f)
        ]);
    }

    private static Vector3[] Joints(SkinnedModel rig, SkinPose pose, Matrix4x4 placement) =>
        [.. Enumerable.Range(0, rig.Bones.Count).Select(i => (pose.BoneWorld(i) * placement).Translation)];

    private static bool Flat(Vector3 point, float up, float down, out GroundHit hit)
    {
        hit = new(0, Vector3.UnitY);
        return point.Y <= down && point.Y >= -up;
    }

    [Theory]
    [InlineData(1, false, 1)]
    [InlineData(.01f, true, 1)]
    [InlineData(1, false, 2.5f)]
    public void EveryLimbReachesItsGoalAndKeepsItsBoneLengths(float unit, bool zUp, float size)
    {
        var rig = Rig(unit, zUp);
        var ik = Solver(rig, unit, zUp);
        var pose = rig.CreatePose();
        var placement = Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(.7f) * Matrix4x4.CreateTranslation(4, 2, -3);
        var rest = Joints(rig, pose, placement);
        var random = new Random(5);
        float Next(float range) => (random.NextSingle() * 2 - 1) * range;
        for (int trial = 0; trial < 200; trial++)
        {
            Vector3 At(float x, float y, float z) => Vector3.Transform(new Vector3(x + Next(.1f), y + Next(.1f), z + Next(.15f)), placement);
            var normal = Vector3.Normalize(new Vector3(Next(.4f), 1, Next(.4f)));
            var grip = Quaternion.CreateFromYawPitchRoll(Next(1), Next(1), Next(1));
            IkGoal[] goals =
            [
                new(LeftFoot, At(.1f, .15f, 0)) { Normal = normal }, new(RightFoot, At(-.1f, .15f, 0)),
                new(LeftHand, At(.2f, 1.2f, .35f)) { Rotation = grip }, new(RightHand, At(-.2f, 1.2f, .35f)) { Normal = normal }
            ];
            ik.Solve([.. rig.Bones], pose, placement, goals);
            var joints = Joints(rig, pose, placement);
            for (int i = 0; i < goals.Length; i++)
            {
                var c = ik.Contacts[i];
                Assert.True(c.Reachable, $"trial {trial} limb {i}: {c}");
                Assert.InRange(c.Error, 0, 2e-4f * size);
                Assert.InRange(c.AngleError, 0, 2e-3f);
                // The report agrees with the pose that is drawn.
                var end = pose.BoneWorld(rig.FindBone(ik.Limbs[i].End)) * placement;
                Assert.InRange(Vector3.Distance(Vector3.Transform(ik.Limbs[i].Contact, end), c.Position), 0, 2e-4f * size);
            }
            for (int b = 2; b < joints.Length; b++)
            {
                int parent = rig.Bones[b].Parent;
                Assert.InRange(MathF.Abs(Vector3.Distance(rest[b], rest[parent]) - Vector3.Distance(joints[b], joints[parent])), 0, 1e-4f * size);
            }
        }
    }

    [Fact]
    public void ZeroWeightKeepsThePoseAndWeightsBlendContinuously()
    {
        var rig = Rig();
        var ik = Solver(rig);
        var pose = rig.CreatePose();
        var bind = Joints(rig, pose, Matrix4x4.Identity);
        IkGoal[] Goals(float w) => [new(LeftFoot, new(.1f, .3f, .2f)) { Weight = w, Normal = new(0, 1, .5f) },
            new(LeftHand, new(.3f, 1.2f, 1.6f)) { Weight = w, Pole = Vector3.UnitX }, new(RightHand, new(-.3f, 1.8f, .4f)) { Weight = w }];
        ik.Solve([.. rig.Bones], pose, Matrix4x4.Identity, Goals(0));
        var last = Joints(rig, pose, Matrix4x4.Identity);
        for (int i = 0; i < bind.Length; i++) Assert.InRange(Vector3.Distance(bind[i], last[i]), 0, 1e-5f);
        for (int s = 1; s <= 200; s++)
        {
            ik.Solve([.. rig.Bones], pose, Matrix4x4.Identity, Goals(s / 200f));
            var next = Joints(rig, pose, Matrix4x4.Identity);
            for (int i = 0; i < next.Length; i++) Assert.InRange(Vector3.Distance(next[i], last[i]), 0, .05f);
            last = next;
        }
    }

    [Fact]
    public void ATargetThatLeavesReachStretchesTheBodySmoothlyAndReportsTheMiss()
    {
        var rig = Rig();
        var ik = Solver(rig);
        var pose = rig.CreatePose();
        Vector3[]? last = null;
        float error = 0;
        bool reachable = true;
        for (int s = 0; s <= 400; s++)
        {
            float z = .3f + s * .005f;
            ik.Solve([.. rig.Bones], pose, Matrix4x4.Identity, [
                new(LeftFoot, new(.1f, 0, 0)), new(RightFoot, new(-.1f, 0, 0)),
                new(LeftHand, new(.2f, 1.2f, z)), new(RightHand, new(-.2f, 1.2f, z))]);
            var joints = Joints(rig, pose, Matrix4x4.Identity);
            if (last != null)
                for (int i = 0; i < joints.Length; i++)
                    Assert.True(Vector3.Distance(joints[i], last[i]) < .03f, $"bone {rig.Bones[i].Name} jumped {Vector3.Distance(joints[i], last[i])} at z = {z}");
            last = joints;
            var hand = ik.Contacts[2];
            Assert.True(reachable || !hand.Reachable, "A target came back into reach while moving away.");
            Assert.True(hand.Error >= error - 1e-4f);
            (reachable, error) = (hand.Reachable, hand.Error);
            if (reachable) Assert.InRange(error, 0, 1e-3f);
            // Reaching never pulls a foot off the ground by more than the last few percent of the leg.
            Assert.InRange(ik.Contacts[0].Error, 0, .03f);
            Assert.InRange(ik.HipShift.Length(), 0, .401f);
        }
        Assert.False(reachable);
        Assert.InRange(error, .5f, 1.5f);
    }

    [Fact]
    public void TheSpineAndHipsExtendTheReachOfTheArms()
    {
        var rig = Rig();
        var ik = Solver(rig);
        var pose = rig.CreatePose();
        // Farther from the shoulder than the arm is long.
        var target = new Vector3(.2f, 1.1f, .8f);
        ik.Solve([.. rig.Bones], pose, Matrix4x4.Identity, [new(LeftHand, target)]);
        Assert.True(ik.Contacts[0].Reachable);
        Assert.InRange(ik.Contacts[0].Error, 0, 1e-3f);
        var stiff = new BodyIk(rig, "hips", [], [.. ik.Limbs]) { MaxHipShift = 0 };
        stiff.Solve([.. rig.Bones], pose, Matrix4x4.Identity, [new(LeftHand, target)]);
        Assert.False(stiff.Contacts[0].Reachable);
        Assert.InRange(stiff.Contacts[0].Error, .05f, 1);
    }

    [Fact]
    public void RejectsBrokenRigsAndGoals()
    {
        var rig = Rig();
        var ik = Solver(rig);
        var pose = rig.CreatePose();
        Assert.Throws<KeyNotFoundException>(() => new BodyIk(rig, "pelvis", [], [new("a", "thigh.L", "shin.L", "foot.L", Vector3.UnitZ)]));
        Assert.Throws<ArgumentException>(() => new BodyIk(rig, "hips", [], [new("a", "shin.L", "thigh.L", "foot.L", Vector3.UnitZ)]));
        Assert.Throws<ArgumentException>(() => new BodyIk(rig, "hips", ["root"], [new("a", "thigh.L", "shin.L", "foot.L", Vector3.UnitZ)]));
        Assert.Throws<ArgumentException>(() => new BodyIk(rig, "hips", [], [new("a", "thigh.L", "shin.L", "foot.L", Vector3.Zero)]));
        Assert.Throws<ArgumentException>(() => new BodyIk(rig, "hips", [],
            [new("a", "thigh.L", "shin.L", "foot.L", Vector3.UnitZ), new("b", "thigh.L", "shin.L", "foot.L", Vector3.UnitZ)]));
        void Fails(Matrix4x4 placement, params IkGoal[] goals) =>
            Assert.Throws<ArgumentException>(() => ik.Solve([.. rig.Bones], pose, placement, goals));
        Fails(Matrix4x4.Identity, new IkGoal(9, default));
        Fails(Matrix4x4.Identity, new IkGoal(0, default), new IkGoal(0, default));
        Fails(Matrix4x4.Identity, new IkGoal(0, new(float.NaN, 0, 0)));
        Fails(Matrix4x4.Identity, new IkGoal(0, default) { Weight = 2 });
        Fails(Matrix4x4.CreateScale(1, 2, 1), new IkGoal(0, default));
        Fails(Matrix4x4.CreateScale(-1, 1, 1), new IkGoal(0, default));
    }

    [Fact]
    public void LayeredGoalsBlendFromOneToTheOther()
    {
        var ground = new IkGoal(0, Vector3.Zero) { Rotation = Quaternion.Identity };
        var rung = new IkGoal(0, Vector3.UnitY) { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, 1), Pole = Vector3.UnitX };
        Assert.Equal(ground, (rung with { Weight = 0 }).Over(ground));
        Assert.Equal(Vector3.UnitY, rung.Over(ground).Position);
        var half = (rung with { Weight = .5f }).Over(ground);
        Assert.Equal((.5f, 1f, .5f), (half.Position.Y, half.Weight, half.PoleWeight));
        var alone = (rung with { Weight = .5f }).Over(ground with { Weight = 0 });
        Assert.Equal((rung.Position, rung.Pole, .5f, 1f), (alone.Position, alone.Pole, alone.Weight, alone.PoleWeight));
        Assert.Throws<ArgumentException>(() => rung.Over(new IkGoal(1, default)));
    }

    [Fact]
    public void PlantedFeetRestOnUnevenGroundAndTiltWithASlope()
    {
        var rig = Rig();
        var ik = Solver(rig);
        var pose = rig.CreatePose();
        var planter = new FootPlanter(ik, ["left foot", "right foot"]);
        // The left foot is on a block, the right one on a ramp that rises toward +Z.
        PhysicsBox[] solids = [PhysicsBox.FromBounds(new(0, -1, -1), new(1, .2f, 1)), PhysicsBox.FromBounds(new(-1, -1, -1), new(0, -.2f, 1))];
        WalkRamp[] ramps = [new(new(-1, -1), new(0, 1), -.3f, new(0, .4f))];
        bool Ground(Vector3 p, float up, float down, out GroundHit hit) => Physics3D.FindGround(p, up, down, solids, [], ramps, out hit);
        for (int t = 0; t < 60; t++) planter.Update([.. rig.Bones], Matrix4x4.CreateTranslation(0, .2f, 0), Ground, true, Tick);
        ik.Solve([.. rig.Bones], pose, planter.Placement, planter.Goals);
        foreach (var c in planter.Contacts)
        {
            Assert.True(c.Planted && c.Supported);
            Assert.InRange(MathF.Abs(c.Gap), 0, 1e-4f);
        }
        Assert.Equal(.2f, ik.Contacts[0].Position.Y, 3);
        Assert.Equal(-.3f + .4f * (1 + ik.Contacts[1].Position.Z), ik.Contacts[1].Position.Y, 3);
        Assert.All(ik.Contacts.ToArray(), c => Assert.True(c.Reachable && c.Error < 1e-3f, c.ToString()));
        var sole = Vector3.TransformNormal(Vector3.UnitY, pose.BoneWorld(rig.FindBone("foot.R")));
        Assert.InRange(Vector3.Distance(Vector3.Normalize(sole), ramps[0].Normal), 0, 1e-3f);
        // The hips came down for the lower foot.
        Assert.True(ik.HipShift.Y < -.05f, ik.HipShift.ToString());
    }

    [Fact]
    public void APlantedFootHoldsThroughDriftRidesAPlatformAndStepsWhenTheBodyTurns()
    {
        var rig = Rig();
        var ik = Solver(rig);
        var planter = new FootPlanter(ik, ["left foot", "right foot"]);
        planter.Update([.. rig.Bones], Matrix4x4.Identity, Flat, true, Tick);
        var held = planter.Goals[0].Position;
        for (int t = 1; t <= 10; t++)
        {
            planter.Update([.. rig.Bones], Matrix4x4.CreateTranslation(0, 0, .015f * t), Flat, true, Tick);
            Assert.Equal(held.Z, planter.Goals[0].Position.Z, 5);
        }
        Assert.Equal(.15f, planter.Contacts[0].Drift, 4);

        planter.Reset();
        var velocity = new Vector3(.6f, .3f, 0);
        var platform = new MovingBox(PhysicsBox.FromBounds(new(-2, -1, -2), new(2, 0, 2)), velocity);
        bool Moving(Vector3 p, float up, float down, out GroundHit hit) => Physics3D.FindGround(p, up, down, [], [platform], [], out hit);
        var offset = Vector3.Zero;
        planter.Update([.. rig.Bones], Matrix4x4.Identity, Moving, true, Tick);
        held = planter.Goals[1].Position;
        for (int t = 0; t < 60; t++)
        {
            offset += velocity * Tick;
            platform = platform with { Bounds = platform.Bounds with { Center = new Vector3(0, -.5f, 0) + offset } };
            planter.Update([.. rig.Bones], Matrix4x4.CreateTranslation(offset), Moving, true, Tick);
            Assert.InRange(Vector3.Distance(held + offset, planter.Goals[1].Position), 0, 1e-3f);
        }

        // Turn in place. Feet stay put, then step one after the other and never jump.
        planter.Reset();
        planter.Update([.. rig.Bones], Matrix4x4.Identity, Flat, true, Tick);
        var last = planter.Goals.ToArray();
        int lifted = 0, both = 0;
        for (int t = 1; t <= 240; t++)
        {
            planter.Update([.. rig.Bones], Matrix4x4.CreateRotationY(MathF.Min(t, 180) * Tick), Flat, true, Tick);
            for (int f = 0; f < 2; f++)
                Assert.InRange(Vector3.Distance(last[f].Position, planter.Goals[f].Position), 0, .05f);
            int up = planter.Contacts.ToArray().Count(c => !c.Planted);
            lifted += up;
            both += up == 2 ? 1 : 0;
            last = planter.Goals.ToArray();
        }
        Assert.True(lifted > 10);
        Assert.Equal(0, both);
        Assert.All(planter.Contacts.ToArray(), c => Assert.True(c.Planted));
    }

    [Fact]
    public void SteppingUpEasesTheBodyAndLandingLocksTheFeetAtOnce()
    {
        var rig = Rig();
        var ik = Solver(rig);
        var planter = new FootPlanter(ik, ["left foot", "right foot"]);
        float level = 0;
        bool Ground(Vector3 p, float up, float down, out GroundHit hit)
        {
            hit = new(level, Vector3.UnitY);
            return level <= p.Y + up && level >= p.Y - down;
        }
        planter.Update([.. rig.Bones], Matrix4x4.Identity, Ground, true, Tick);
        level = .2f;
        float last = 0;
        for (int t = 0; t < 60; t++)
        {
            planter.Update([.. rig.Bones], Matrix4x4.CreateTranslation(0, .2f, 0), Ground, true, Tick);
            float y = planter.Placement.M42;
            Assert.InRange(y - last, 0, .05f);
            last = y;
        }
        Assert.Equal(.2f, last, 3);

        for (int t = 1; t <= 20; t++) planter.Update([.. rig.Bones], Matrix4x4.CreateTranslation(0, .2f + .02f * t, .05f * t), Ground, false, Tick);
        Assert.Equal(0, planter.Goals[0].Weight);
        Assert.False(planter.Contacts[0].Planted);
        planter.Update([.. rig.Bones], Matrix4x4.CreateTranslation(0, .2f, 1), Ground, true, Tick);
        var landed = planter.Goals[0].Position;
        Assert.True(planter.Contacts[0].Planted);
        Assert.Equal(1, planter.Goals[0].Weight);
        planter.Update([.. rig.Bones], Matrix4x4.CreateTranslation(0, .2f, 1.05f), Ground, true, Tick);
        Assert.Equal(landed.Z, planter.Goals[0].Position.Z, 5);
    }

    [Fact]
    public void ARestoredPlanterContinuesExactly()
    {
        var rig = Rig();
        var ik = Solver(rig);
        var planter = new FootPlanter(ik, ["left foot", "right foot"]);
        var twin = new FootPlanter(Solver(rig), ["left foot", "right foot"]);
        Matrix4x4 At(int t) => Matrix4x4.CreateRotationY(.02f * t) * Matrix4x4.CreateTranslation(0, t / 40 * .1f, .01f * t);
        bool Stairs(Vector3 p, float up, float down, out GroundHit hit)
        {
            hit = new(MathF.Floor(p.Z / .4f) * .1f, Vector3.UnitY);
            return hit.Height <= p.Y + up && hit.Height >= p.Y - down;
        }
        for (int t = 0; t < 130; t++) planter.Update([.. rig.Bones], At(t), Stairs, t is < 60 or > 70, Tick);
        var snapshot = planter.Capture();
        twin.Restore(snapshot);
        for (int t = 130; t < 200; t++)
        {
            planter.Update([.. rig.Bones], At(t), Stairs, true, Tick);
            twin.Update([.. rig.Bones], At(t), Stairs, true, Tick);
            Assert.Equal(planter.Goals.ToArray(), twin.Goals.ToArray());
            Assert.Equal(planter.Placement, twin.Placement);
        }
        Assert.Throws<InvalidDataException>(() => twin.Restore(snapshot.AsSpan(0, 40)));
        Assert.Throws<InvalidDataException>(() => twin.Restore([.. snapshot, 0]));
        Assert.Throws<InvalidDataException>(() => new FootPlanter(ik, ["left foot"]).Restore(snapshot));
    }

    [Fact]
    public void AReachTakesFollowsAndReleasesAHoldWithoutJumps()
    {
        var reach = new LimbReach(LeftHand, .2f);
        Assert.Equal(0, reach.Update(null, Tick).Weight);
        var wheel = new JointPose(new(0, 1, 1), Quaternion.Identity);
        IkGoal goal = default;
        for (int t = 0; t < 13; t++) goal = reach.Update(wheel.Child(new(.2f, 0, 0)), Tick);
        Assert.Equal((1f, new Vector3(.2f, 1, 1)), (goal.Weight, goal.Position));
        // A smooth motion is followed exactly.
        for (int t = 1; t < 30; t++)
        {
            var grip = (wheel with { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, .05f * t) }).Child(new(.2f, 0, 0));
            Assert.Equal(grip.Position, reach.Update(grip, Tick).Position);
        }
        // A new hold is approached over the blend time, also after a checkpoint.
        var state = reach.Snapshot;
        var last = reach.Update(new JointPose(new(1, 1, 1), Quaternion.Identity), Tick).Position;
        var copy = new LimbReach(LeftHand, .2f) { Snapshot = state };
        Assert.Equal(last, copy.Update(new JointPose(new(1, 1, 1), Quaternion.Identity), Tick).Position);
        for (int t = 0; t < 13; t++)
        {
            goal = reach.Update(new JointPose(new(1, 1, 1), Quaternion.Identity), Tick);
            Assert.InRange(Vector3.Distance(last, goal.Position), 0, .16f);
            last = goal.Position;
        }
        Assert.Equal(new Vector3(1, 1, 1), last);
        float weight = 1;
        for (int t = 0; t < 13; t++)
        {
            goal = reach.Update(null, Tick);
            Assert.True(goal.Weight <= weight && goal.Position == last);
            weight = goal.Weight;
        }
        Assert.Equal(0, weight);
    }

    [Fact]
    public void LadderHoldsRestOnRungsAlternateAndReverse()
    {
        var ladder = new Ladder(new(0, .3f, 2), -Vector3.UnitZ, .28f, 10);
        var last = new Vector3[2];
        int resting = 0;
        for (int s = 0; s <= 2000; s++)
        {
            float height = s * .001f;
            var left = ladder.Hold(height, 1.3f, -.2f, 0);
            var right = ladder.Hold(height, 1.3f, .2f, .5f);
            Assert.False(left.Moving && right.Moving);
            // The climber faces +Z, so their right is -X.
            Assert.Equal((.2f, -.2f), (left.Position.X, right.Position.X));
            foreach (var (hold, i) in new[] { (left, 0), (right, 1) })
            {
                float rung = (hold.Position.Y - .3f) / .28f;
                Assert.InRange(rung, -1e-4f, 9.0001f);
                if (!hold.Moving)
                {
                    resting++;
                    Assert.Equal(MathF.Round(rung), rung, 3);
                    Assert.Equal(2, hold.Position.Z);
                    // Within a rung of the preferred reach until the ladder ends.
                    if (rung < 8.5f) Assert.InRange(hold.Position.Y - height, 1.3f - .32f, 1.3f + .32f);
                }
                if (s > 0) Assert.InRange(Vector3.Distance(hold.Position, last[i]), 0, .01f);
                last[i] = hold.Position;
            }
        }
        Assert.True(resting > 2000);
        Assert.Throws<InvalidOperationException>(() => default(Ladder).Hold(0, 1, 0, 0));
    }

    [Fact]
    public void GroundProbeFindsTheHighestSurfaceInRange()
    {
        PhysicsBox[] solids = [PhysicsBox.FromBounds(new(-5, -1, -5), new(5, 0, 5)), PhysicsBox.FromBounds(new(0, 0, 0), new(1, .3f, 1)),
            PhysicsBox.FromBounds(new(0, 2, 0), new(1, 3, 1))];
        MovingBox[] platforms = [new(PhysicsBox.FromBounds(new(2, 0, 0), new(3, .1f, 1)), Vector3.UnitX)];
        WalkRamp[] ramps = [new(new(-2, 0), new(-1, 1), 0, new(0, .5f))];
        GroundHit? Find(float x, float z, float up = .5f, float down = .5f, float y = 0) =>
            Physics3D.FindGround(new(x, y, z), up, down, solids, platforms, ramps, out var hit) ? hit : null;
        Assert.Equal(new GroundHit(.3f, Vector3.UnitY), Find(.5f, .5f));
        Assert.Equal(new GroundHit(0, Vector3.UnitY), Find(.5f, .5f, up: .2f));
        Assert.Equal(new GroundHit(.1f, Vector3.UnitY, Vector3.UnitX), Find(2.5f, .5f));
        Assert.Equal(.25f, Find(-1.5f, .5f)!.Value.Height, 5);
        Assert.Equal(ramps[0].Normal, Find(-1.5f, .5f)!.Value.Normal);
        Assert.Null(Find(0, -3, y: 2));
        Assert.Null(Find(9, 0));
        Assert.False(Physics3D.FindGround(new(0, float.MinValue, 0), 0, float.MaxValue, [], [], [], out var empty));
        Assert.Equal(default, empty);
        Assert.Throws<ArgumentOutOfRangeException>(() => Find(0, 0, down: -1));
    }
}
