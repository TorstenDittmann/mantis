using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject;
using Xunit;

namespace Mantis.Tests;

// ANIM-07. Falls on stairs, interrupted recovery, valid standing places and the split between contacts and show.
public class RagdollTests
{
    private const float Dt = Physics3D.TickSeconds;
    private static readonly SkinnedModel Rig = Figure.Build();
    private static readonly Vector3 Half = new(.2f, .85f, .2f);

    private static PhysicsBox[] Stairs()
    {
        var boxes = new List<PhysicsBox> { PhysicsBox.FromBounds(new(-20, -1, -20), new(20, 0, 20)) };
        for (int i = 0; i < 6; i++)
            boxes.Add(PhysicsBox.FromBounds(new(-1.6f, 0, 2 + .32f * i), new(1.6f, .17f * (i + 1), i == 5 ? 12 : 2.32f + .32f * i)));
        return [.. boxes];
    }

    [Fact]
    public void AFigureWithoutAMeshFallsLikeOneWithIt()
    {
        var bare = new SkinnedModel([.. Rig.Bones], [.. Rig.Clips]);
        Bone[][] fallen = [.. new[] { Rig, bare }.Select(rig =>
        {
            var world = new RigidWorld();
            world.Add(RigidMotion.Static, [RigidShape.Box(new(9, .5f, 9))], new(0, -.5f, 0), friction: .7f);
            var body = new Ragdoll(world, rig, Figure.Parts());
            Bone[] shown = [.. rig.Bones];
            body.Track(shown, Matrix4x4.Identity);
            body.Fall();
            body.Push(new(20, 0, 60), new(0, 1.3f, 0));
            for (int i = 0; i < 120; i++) world.Step();
            body.Apply(shown, Matrix4x4.Identity);
            return shown;
        })];
        Assert.Equal(fallen[0], fallen[1]);
        Assert.NotEqual(Rig.Bones, fallen[1]);
    }

    // A character without a game around it: one collider, one clip at a time and the ragdoll on top.
    private sealed class Actor
    {
        public readonly RigidWorld World = new() { AngularDamping = .3f };
        public readonly Ragdoll Ragdoll;
        public readonly Bone[] Shown = new Bone[Rig.Bones.Count];
        public readonly Vector3[] Joints = new Vector3[Rig.Bones.Count];
        public CharacterMotor Motor;
        public float Yaw, Step, Clock;
        public string Clip = "walk";
        private readonly PhysicsBox[] _solids;
        private readonly Terrain? _terrain;
        private readonly SkinPose _pose = Rig.CreatePose(SkinningMode.Gpu);
        private readonly BodyIk _ik = new(Rig, "hips", [], [new("foot", "thigh.L", "shin.L", "foot.L", Vector3.UnitZ)]);
        private bool _posed;

        public Actor(PhysicsBox[] solids, Vector3 feet, float yaw = 0, float clock = 0, Terrain? terrain = null)
        {
            _solids = solids;
            _terrain = terrain;
            if (terrain is not null) World.AddTerrain(terrain, friction: .7f);
            foreach (var s in solids) World.Add(RigidMotion.Static, [RigidShape.Box(s.HalfSize)], s.Center, friction: .7f);
            Ragdoll = new(World, Rig, Figure.Parts());
            Motor = new(feet, Half);
            (Yaw, Clock) = (yaw, clock);
        }

        public Matrix4x4 Placement => Matrix4x4.CreateRotationY(Yaw) * Matrix4x4.CreateTranslation(Motor.Feet);

        public void Tick()
        {
            World.Step();
            Pose();
        }

        public void Pose()
        {
            Clock += Dt;
            Sample(Shown);
            Ragdoll.Apply(Shown, Placement);
            Ragdoll.Track(Shown, Placement);
            _ik.Solve(Shown, _pose, Placement, []);
            Step = 0;
            for (int i = 1; i < Joints.Length; i++)
            {
                var p = (_pose.BoneWorld(i) * Placement).Translation;
                if (_posed) Step = MathF.Max(Step, Vector3.Distance(p, Joints[i]));
                Joints[i] = p;
            }
            _posed = true;
        }

        public void Sample(Span<Bone> local) => Clips.Sample(Rig, Clip, local, Clock);

        public void Hit(Vector3 velocity)
        {
            Ragdoll.Fall();
            float mass = Ragdoll.Bodies.Sum(b => World[b].Mass);
            Ragdoll.Push(velocity * mass, World[Ragdoll.Body("chest")].CenterOfMass);
        }

        public bool Rise()
        {
            var rest = Ragdoll.Rest;
            if (!Physics3D.FindStanding(rest.Hips, Half, 1.5f, .35f, 1, _solids, [], [], out var feet, _terrain)) return false;
            Ragdoll.Rise();
            Motor = new(feet, Half);
            (Yaw, Clip, Clock) = (rest.Yaw, rest.FaceUp ? "back" : "front", 0);
            return true;
        }

        public void CheckBodies(float penetration)
        {
            Assert.InRange(World.Stats.MaxPenetration, 0, penetration);
            foreach (int body in Ragdoll.Bodies)
            {
                var c = World[body].CenterOfMass;
                foreach (var s in _solids)
                    Assert.False(Vector3.Abs(c - s.Center) is var d && d.X < s.HalfSize.X && d.Y < s.HalfSize.Y && d.Z < s.HalfSize.Z,
                        $"body {body} is inside a solid at {c}");
                if (_terrain is not null) Assert.True(c.Y > _terrain.Height(c.X, c.Z), $"body {body} is below the ground at {c}");
            }
        }

        // Settle, get up and stand exactly as animated, in a place where the collider really fits.
        public void Recover()
        {
            for (int i = 0; i < 480 && !(Ragdoll.Rest.Still > .4f); i++) Tick();
            Assert.InRange(Ragdoll.Rest.Still, .4f, 10);
            Assert.True(Rise(), $"no place to stand at {Ragdoll.Rest.Hips}");
            for (int i = 0; i < 150; i++)
            {
                Tick();
                Assert.InRange(Step, 0, .2f);
            }
            CheckStanding();
        }

        public void CheckStanding()
        {
            Assert.Equal(RagdollMode.Animated, Ragdoll.Mode);
            var expected = new Bone[Shown.Length];
            Sample(expected);
            Assert.Equal(expected, Shown);
            Assert.All(Ragdoll.Bodies, b => Assert.False(World[b].Enabled));
            var middle = Motor.Feet + new Vector3(0, Half.Y, 0);
            Assert.All(_solids, s =>
            {
                var gap = Vector3.Abs(middle - s.Center) - s.HalfSize - Half;
                Assert.True(MathF.Max(gap.X, MathF.Max(gap.Y, gap.Z)) > -1e-3f, $"{Motor.Feet} overlaps {s}");
            });
            var feet = Motor.Feet;
            for (int i = 0; i < 30; i++) Motor.Traverse(Vector2.Zero, _solids, terrain: _terrain);
            Assert.True(Motor.Grounded);
            Assert.InRange(Vector3.Distance(feet, Motor.Feet), 0, .001f);
        }
    }

    // Sampling into a span needs a pose's bones, so go through an animator with one state per clip.
    private static class Clips
    {
        private static readonly AnimatorGraph Graph = new(Rig, [new("clip", ParameterKind.Float)], [new("body",
            [.. Rig.Clips.Select(c => new MotionState(c.Name, new ClipMotion(c.Name)) { Loop = c.Name is "walk" or "idle" })],
            [.. Rig.Clips.Select((c, i) => new Transition(null, c.Name, 0, new Condition("clip", ConditionTest.Greater, i - .5f), new Condition("clip", ConditionTest.Less, i + .5f)))])]);

        public static void Sample(SkinnedModel rig, string clip, Span<Bone> local, float seconds)
        {
            var animator = Graph.CreateAnimator();
            animator.SetFloat("clip", rig.Clips.Select(c => c.Name).ToList().IndexOf(clip));
            animator.Update(1e-6f);
            animator.Update(MathF.Max(seconds, 1e-6f));
            animator.Evaluate(local);
        }
    }

    public static TheoryData<int, float, float> Falls()
    {
        var data = new TheoryData<int, float, float>();
        foreach (int stair in (int[])[1, 3, 5])
            for (int direction = 0; direction < 4; direction++)
                data.Add(stair, direction * MathF.PI / 2, stair % 2 == 0 ? 2 : 4);
        return data;
    }

    [Theory]
    [MemberData(nameof(Falls))]
    public void FallsOnStairsSettleAndRecoverToAValidStand(int stair, float direction, float speed)
    {
        var solids = Stairs();
        // The motor's box stands on the next stair up, as it does while walking.
        var actor = new Actor(solids, new(0, .17f * MathF.Min(stair + 1, 6), 2.16f + .32f * (stair - 1)), clock: stair * .21f);
        for (int i = 0; i < 5; i++) actor.Tick();
        var before = actor.Joints.ToArray();
        actor.Hit(new Vector3(MathF.Sin(direction), .1f, MathF.Cos(direction)) * speed);
        actor.Pose();
        // The hit itself shows no jump: the bodies start where the animation was.
        for (int i = 1; i < before.Length; i++) Assert.InRange(Vector3.Distance(before[i], actor.Joints[i]), 0, .003f);
        for (int i = 0; i < 120; i++)
        {
            actor.Tick();
            Assert.InRange(actor.Step, 0, .35f);
            // The first ticks may push feet out of the stair that the flat walk clip put them in.
            if (i > 30) actor.CheckBodies(.12f);
            for (int j = 0; j < actor.World.JointCount; j++) Assert.InRange(actor.World.Joint(j).Drift, 0, .12f);
        }
        actor.Recover();
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(.01f)]
    [InlineData(.05f)]
    [InlineData(.3f)]
    [InlineData(.9f)]
    [InlineData(1.6f)]
    [InlineData(2.2f)]
    public void RecoveryCanBeInterruptedAtAnyTime(float after)
    {
        var actor = new Actor(Stairs(), new(0, 1.02f, 5));
        for (int i = 0; i < 5; i++) actor.Tick();
        actor.Hit(new(0, 0, -4));
        for (int round = 0; round < 3; round++)
        {
            for (int i = 0; i < 480 && !(actor.Ragdoll.Rest.Still > .4f); i++) actor.Tick();
            Assert.True(actor.Rise());
            for (int i = 0; i * Dt < after; i++) actor.Tick();
            var before = actor.Joints.ToArray();
            actor.Hit(new(round == 1 ? 3 : -3, 0, 1));
            Assert.Equal(RagdollMode.Limp, actor.Ragdoll.Mode);
            actor.Pose();
            for (int i = 1; i < before.Length; i++) Assert.InRange(Vector3.Distance(before[i], actor.Joints[i]), 0, .003f);
            for (int i = 0; i < 60; i++)
            {
                actor.Tick();
                Assert.InRange(actor.Step, 0, .35f);
                // The place that the figure lay in before must not count as speed.
                Assert.All(actor.Ragdoll.Bodies, b => Assert.InRange(actor.World[b].Velocity.Length(), 0, 20));
            }
            actor.CheckBodies(.12f);
        }
        actor.Recover();
    }

    // The same on hills, where the ground is no box: fall, tumble down the slope, stop and stand on it.
    [Theory]
    [InlineData(0, 0, 4)]
    [InlineData(9, 7, 3)]
    [InlineData(-13, 4, 5)]
    [InlineData(5, -14, 2)]
    [InlineData(-8, -9, 4)]
    public void FallsOnTerrainSettleAndRecoverToAValidStand(float x, float z, float speed)
    {
        var terrain = new Terrain(new TerrainNoise(31, 0, new TerrainLayer(30, 6, 3), new TerrainLayer(5, .5f)).Height, .5f);
        terrain.Stream(Vector2.Zero, 60);
        terrain.FindSurface(x, z, out float height, out var normal);
        var actor = new Actor([], new(x, height, z), MathF.Atan2(normal.X, normal.Z), terrain: terrain);
        for (int i = 0; i < 20; i++) actor.Tick();
        actor.Hit(Vector3.Normalize(normal with { Y = 0 }) * speed);
        for (int i = 0; i < 240; i++)
        {
            actor.Tick();
            actor.CheckBodies(.12f);
        }
        actor.Recover();
        Assert.True(terrain.FindSurface(actor.Motor.Feet.X, actor.Motor.Feet.Z, out _, out var stand) && stand.Y > .7f);
    }

    [Fact]
    public void StandingPlacesOnTerrainAreFlatEnoughAndInReach()
    {
        // Flat, then a 60° slope from X = 2, then a plateau.
        var terrain = new Terrain((x, _) => Math.Clamp(x - 2, 0, 2) * 1.75f, .5f);
        terrain.Stream(Vector2.Zero, 20);
        bool Find(Vector3 near, float radius, out Vector3 feet, params PhysicsBox[] solids) =>
            Physics3D.FindStanding(near, Half, radius, .5f, 1, solids, [], [], out feet, terrain);
        Assert.True(Find(new(0, .1f, 0), 1, out var flat));
        Assert.Equal(Vector3.Zero, flat);
        // A body that lies on the slope gets up below it, and one just under the surface still finds its place.
        Assert.True(Find(new(2.3f, .6f, 0), 1.5f, out var below));
        Assert.True(below.X <= 2 && below.Y == 0);
        Assert.True(Find(new(0, -.05f, 0), 1, out _));
        Assert.False(Find(new(3, 1.85f, 0), .4f, out _));
        // A step on the ground carries the feet. A slab under it does not count.
        Assert.True(Find(new(0, .3f, 0), 0, out var step, PhysicsBox.FromBounds(new(-1, -1, -1), new(1, .2f, 1))));
        Assert.Equal(.2f, step.Y, 1e-6f);
        Assert.True(Find(new(0, .3f, 0), 0, out var ground, PhysicsBox.FromBounds(new(-1, -1, -1), new(1, -.2f, 1))));
        Assert.Equal(0, ground.Y);
    }

    [Fact]
    public void OnlyALimpBodyTouchesTheWorld()
    {
        var actor = new Actor(Stairs(), Vector3.Zero);
        // A crate where the animated arms and legs swing through it.
        int crate = actor.World.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.15f))], new(0, .8f, .2f));
        var alone = new RigidWorld { AngularDamping = .3f };
        foreach (var s in Stairs()) alone.Add(RigidMotion.Static, [RigidShape.Box(s.HalfSize)], s.Center, friction: .7f);
        int twin = alone.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.15f))], new(0, .8f, .2f));
        void Same()
        {
            for (int i = 0; i < 40; i++)
            {
                actor.Tick();
                alone.Step();
                Assert.Equal(alone[twin], actor.World[crate]);
            }
        }
        Same();
        actor.Hit(new(0, 0, 3));
        for (int i = 0; i < 200; i++) actor.Tick();
        Assert.NotEqual(alone[twin].Position, actor.World[crate].Position);

        // Rising over the crate leaves it alone again.
        Assert.True(actor.Rise());
        var at = actor.Motor.Feet + new Vector3(0, .5f, 0);
        foreach (var (world, id) in new[] { (actor.World, crate), (alone, twin) })
        {
            world.SetPose(id, at, Quaternion.Identity);
            world.SetVelocity(id, Vector3.Zero);
        }
        Same();
    }

    [Fact]
    public void DrawingAndCosmeticWorldsNeverChangeTheSimulation()
    {
        ulong Run(bool draw)
        {
            var actor = new Actor(Stairs(), new(0, 1.02f, 3.7f));
            var scratch = new Bone[Rig.Bones.Count];
            for (int i = 0; i < 400; i++)
            {
                if (i == 5) actor.Hit(new(0, 0, -4));
                if (i == 300) Assert.True(actor.Rise());
                actor.Tick();
                if (!draw) continue;
                // A display may draw several times per tick, from any placement.
                for (int k = 0; k < 3; k++)
                {
                    actor.Sample(scratch);
                    actor.Ragdoll.Apply(scratch, Matrix4x4.CreateRotationY(k) * Matrix4x4.CreateTranslation(k, 0, 0));
                }
            }
            return actor.World.Digest();
        }
        Assert.Equal(Run(false), Run(true));

        // A ragdoll in a world of its own falls through the game's crate without moving it.
        var game = new RigidWorld();
        game.Add(RigidMotion.Static, [RigidShape.Box(new(20, .5f, 20))], new(0, -.5f, 0));
        int crate = game.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.3f))], new(0, .3f, -.6f));
        for (int i = 0; i < 60; i++) game.Step();
        ulong before = game.Digest();
        var show = new Actor([PhysicsBox.FromBounds(new(-20, -1, -20), new(20, 0, 20))], Vector3.Zero);
        show.Tick();
        show.Hit(new(0, 0, -4));
        for (int i = 0; i < 120; i++)
        {
            show.Tick();
            game.Step();
        }
        Assert.Equal(before, game.Digest());
        Assert.True(game[crate].Sleeping);
    }

    [Theory]
    [InlineData(100)]
    [InlineData(330)]
    [InlineData(345)]
    public void SnapshotContinuesInANewWorld(int at)
    {
        void Advance(Actor actor, int from, int to)
        {
            for (int i = from; i < to; i++)
            {
                if (i == 5) actor.Hit(new(1, 0, -3));
                if (i == 320) Assert.True(actor.Rise());
                if (i == 360) actor.Hit(new(2, 0, 0));
                actor.Tick();
            }
        }
        var first = new Actor(Stairs(), new(0, 1.02f, 3.7f));
        Advance(first, 0, at);
        var second = new Actor(Stairs(), first.Motor.Feet, first.Yaw, first.Clock) { Clip = first.Clip };
        second.World.Restore(first.World.Save());
        second.Ragdoll.Restore(first.Ragdoll.Capture());
        Assert.Equal(first.Ragdoll.Capture(), second.Ragdoll.Capture());
        Advance(first, at, 480);
        Advance(second, at, 480);
        Assert.Equal(first.World.Digest(), second.World.Digest());
        Assert.Equal(first.Shown, second.Shown);

        var data = first.Ragdoll.Capture();
        Assert.Throws<InvalidDataException>(() => second.Ragdoll.Restore(data.AsSpan(1)));
        data[0] ^= 1;
        Assert.Throws<InvalidDataException>(() => second.Ragdoll.Restore(data));
        Assert.Equal(first.Ragdoll.Capture(), second.Ragdoll.Capture());
    }

    [Fact]
    public void BraceHoldsThePoseLongerThanALimpBody()
    {
        float Fold(float brace)
        {
            var world = new RigidWorld(Vector3.Zero);
            var ragdoll = new Ragdoll(world, Rig, Figure.Parts(), new() { Brace = brace, Limp = 0, BraceTime = 2 });
            var local = Rig.Bones.ToArray();
            ragdoll.Track(local, Matrix4x4.Identity);
            ragdoll.Fall();
            int shin = ragdoll.Body("shin.L"), thigh = ragdoll.Body("thigh.L");
            world.SetVelocity(shin, new(0, 0, -2.4f), new(12, 0, 0));
            float most = 0;
            for (int i = 0; i < 40; i++)
            {
                world.Step();
                ragdoll.Track(local, Matrix4x4.Identity);
                float dot = MathF.Abs(Quaternion.Dot(world[shin].Orientation, world[thigh].Orientation));
                most = MathF.Max(most, 2 * MathF.Acos(MathF.Min(1, dot)));
            }
            return most;
        }
        Assert.True(Fold(4) < .5f * Fold(0), $"{Fold(4)} {Fold(0)}");
    }

    [Fact]
    public void StandingPlacesFitAndCanBeReached()
    {
        var floor = PhysicsBox.FromBounds(new(-10, -1, -10), new(10, 0, 10));
        bool Find(Vector3 near, out Vector3 feet, params PhysicsBox[] boxes) =>
            Physics3D.FindStanding(near, Half, 1.5f, .35f, 1, [floor, .. boxes], [], [], out feet);
        Assert.True(Find(new(1, .1f, 2), out var feet));
        Assert.Equal(new Vector3(1, 0, 2), feet);

        // Under a table, the nearest free place is beside it and not on it.
        Assert.True(Find(new(0, .1f, 0), out feet, PhysicsBox.FromBounds(new(-.5f, .7f, -1), new(.5f, .75f, 1))));
        Assert.Equal(0, feet.Y);
        Assert.InRange(MathF.Abs(feet.X), .7f - 1e-3f, .85f);

        // Beside a wall, the box moves away from it and never through it.
        Assert.True(Find(new(.05f, .1f, 0), out feet, PhysicsBox.FromBounds(new(-.05f, 0, -5), new(0, 3, 5))));
        Assert.InRange(feet.X, .2f - 1e-3f, .35f);

        // In a crawl space nothing fits, although there is room on the other side of the walls.
        Assert.False(Find(new(0, .1f, 0), out _, PhysicsBox.FromBounds(new(-.6f, 0, -5), new(-.5f, 3, 5)),
            PhysicsBox.FromBounds(new(.5f, 0, -5), new(.6f, 3, 5)), PhysicsBox.FromBounds(new(-.5f, 1, -5), new(.5f, 1.1f, 5))));

        // On stairs the box rests on the highest stair under it.
        Assert.True(Physics3D.FindStanding(new(0, .6f, 2.8f), Half, 1, .35f, 1, Stairs(), [], [], out feet));
        Assert.Equal(.68f, feet.Y, 1e-4f);

        Assert.True(Physics3D.FindStanding(new(0, .5f, 0), Half, 1, .35f, 1, [], [], [new(new(-2, -2), new(2, 2), 0, new(0, .2f))], out feet));
        Assert.Equal(.4f, feet.Y, 1e-4f);
        Assert.False(Physics3D.FindStanding(Vector3.Zero, Half, 1, .35f, 1, [], [], [], out _));
    }

    [Fact]
    public void BonesBetweenPartsStayWithoutAGap()
    {
        // No body for the spine: the chest hangs from the hips, and the spine bone fills the gap.
        var world = new RigidWorld();
        world.Add(RigidMotion.Static, [RigidShape.Box(new(20, .5f, 20))], new(0, -.5f, 0));
        var ragdoll = new Ragdoll(world, Rig, [.. Figure.Parts().Where(p => p.Bone != "spine")]);
        var pose = Rig.CreatePose(SkinningMode.Gpu);
        var ik = new BodyIk(Rig, "hips", [], [new("foot", "thigh.L", "shin.L", "foot.L", Vector3.UnitZ)]);
        var local = new Bone[Rig.Bones.Count];
        Clips.Sample(Rig, "front", local, 1);
        ragdoll.Track(local, Matrix4x4.Identity);
        ragdoll.Fall();
        for (int i = 0; i < 120; i++)
        {
            world.Step();
            Clips.Sample(Rig, "front", local, 1);
            ragdoll.Apply(local, Matrix4x4.Identity);
            ragdoll.Track(local, Matrix4x4.Identity);
        }
        ik.Solve(local, pose, Matrix4x4.Identity, []);
        foreach (string bone in new[] { "chest", "head", "hand.L", "foot.R" })
        {
            int body = bone is "hand.L" ? ragdoll.Body("forearm.L") : ragdoll.Body(bone);
            var expected = bone is "hand.L" ? world[body].Position + Vector3.Transform(new(0, -Figure.Forearm, 0), world[body].Orientation) : world[body].Position;
            Assert.InRange(Vector3.Distance(expected, pose.BoneWorld(Rig.FindBone(bone)).Translation), 0, .01f);
        }
    }

    [Fact]
    public void MisuseIsRejected()
    {
        var world = new RigidWorld();
        var parts = Figure.Parts();
        Assert.Throws<ArgumentException>(() => new Ragdoll(world, Rig, []));
        Assert.Throws<ArgumentException>(() => new Ragdoll(world, Rig, [parts[0], parts[0]]));
        Assert.Throws<ArgumentException>(() => new Ragdoll(world, Rig, [.. parts.Where(p => p.Bone.StartsWith("thigh"))]));
        Assert.Throws<KeyNotFoundException>(() => new Ragdoll(world, Rig, [parts[0] with { Bone = "tail" }]));
        Assert.Equal(0, world.Count);
        var ragdoll = new Ragdoll(world, Rig, parts);
        Assert.Throws<InvalidOperationException>(ragdoll.Fall);
        Assert.Throws<InvalidOperationException>(ragdoll.Rise);
        Assert.Throws<InvalidOperationException>(() => ragdoll.Push(Vector3.One, Vector3.Zero));
        Assert.Throws<ArgumentException>(() => ragdoll.Track(Rig.Bones.ToArray(), Matrix4x4.CreateScale(2)));
        Assert.Throws<KeyNotFoundException>(() => ragdoll.Body("hand.L"));
        ragdoll.Track(Rig.Bones.ToArray(), Matrix4x4.Identity);
        ragdoll.Fall();
        ragdoll.Reset();
        Assert.Equal(RagdollMode.Animated, ragdoll.Mode);
        Assert.Throws<InvalidOperationException>(ragdoll.Fall);
    }

    [Theory]
    [InlineData("forearm.R", 1)]
    [InlineData("shin.L", .2f)]
    [InlineData("chest", .5f)]
    public void AHitOnALightLimbMovesTheBodyWithoutTearingIt(string bone, float strength)
    {
        var actor = new Actor(Stairs(), Vector3.Zero);
        for (int i = 0; i < 30; i++) actor.Tick();
        actor.Ragdoll.Fall();
        var before = Momentum();
        var impulse = new Vector3(.1f, .01f, -.03f) * strength;
        actor.Ragdoll.Push(impulse, actor.World[actor.Ragdoll.Body(bone)].CenterOfMass + new Vector3(0, .05f, 0));
        Assert.InRange(Vector3.Distance(Momentum() - before, impulse), 0, 1e-5f);
        for (int i = 0; i < 60; i++)
        {
            actor.Tick();
            for (int j = 0; j < actor.World.JointCount; j++) Assert.InRange(actor.World.Joint(j).Drift, 0, .12f);
        }

        Vector3 Momentum() => actor.Ragdoll.Bodies.Aggregate(Vector3.Zero, (sum, b) => sum + actor.World[b].Velocity * actor.World[b].Mass);
    }
}
