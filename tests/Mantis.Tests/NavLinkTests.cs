using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

/// <summary>Jumps, climbs and drops on routes, with and without a character motor.</summary>
public class NavLinkTests
{
    private static readonly NavBody Body = new(new(.31f, .9f, .31f), .3f);
    private static readonly Vector3 Motor = new(.3f, .9f, .3f);
    private static PhysicsBox Box(float x0, float y0, float z0, float x1, float y1, float z1) =>
        PhysicsBox.FromBounds(new(x0, y0, z0), new(x1, y1, z1));

    // Two roofs with a gap of two between them, four above a street that nothing connects to them.
    private static readonly PhysicsBox Near = Box(-8, 0, -3, -1, 6, 3), Far = Box(1, 0, -3, 8, 6, 3);
    private static readonly Vector3 Here = new(-6, 6, 0), There = new(6, 6, 0);

    private static NavMesh Roofs(params PhysicsBox[] more) => new(Body, [Near, Far, .. more], moves: NavMoves.Default);

    [Fact]
    public void WithoutMovesTheMeshHasNoLinks()
    {
        var mesh = new NavMesh(Body, [Near, Far]);
        Assert.Empty(mesh.Links);
        Assert.False(mesh.FindPath(Here, There)!.Complete);
    }

    [Fact]
    public void ARouteJumpsAGapAndTheLinkBreaksWithItsLedge()
    {
        var mesh = Roofs();
        var path = mesh.FindPath(Here, There)!;
        Assert.True(path.Complete);
        var (index, link) = Assert.Single(path.Links);
        Assert.Equal(NavLinkKind.Jump, link.Kind);
        Assert.Equal(link.From, path.Points[index]);
        Assert.InRange(path.Points[index].X, -1.5f, -.6f);
        Assert.InRange(path.Points[index + 1].X, 1, 2);
        Assert.True(path.Length >= 12);
        Assert.False(mesh.FindPath(Here, There, NavLinkKind.Climb | NavLinkKind.Drop)!.Complete);

        // The far ledge breaks off, so the gap is too wide. The rest of the roof still stands.
        int version = mesh.Version;
        var broken = Box(3.5f, 0, -3, 8, 6, 3);
        mesh.Update(Far, [Near, broken]);
        Assert.NotEqual(version, mesh.Version);
        Assert.False(mesh.FindPath(Here, There)!.Complete);
        Assert.Empty(mesh.Links);
        mesh.Update(Far, [Near, Far]);
        Assert.Equal(path.Points, mesh.FindPath(Here, There)!.Points);
    }

    [Fact]
    public void ALongPlacedLinkClosesWhenItsFarEndBreaks()
    {
        PhysicsBox far = Box(5, 0, -3, 12, 6, 3);
        var moves = NavMoves.Default with { JumpDistance = 1, JumpPace = 9, Climb = NavMoves.Default.Climb with { JumpSpeed = 9 } };
        var mesh = new NavMesh(Body, [Near, far], tileSize: 1, moves: moves);
        mesh.AddLink(new(NavLinkKind.Jump, new(-1.2f, 6, 0), new(5.4f, 6, 0)));
        Vector3 there = new(10, 6, 0);
        var path = mesh.FindPath(Here, there)!;
        Assert.True(path.Complete);
        mesh.Update(far, [Near, Box(7, 0, -3, 12, 6, 3)]);
        Assert.False(mesh.FindPath(Here, there)!.Complete);
        mesh.Update(far, [Near, far]);
        Assert.Equal(path.Points, mesh.FindPath(Here, there)!.Points);
    }

    [Fact]
    public void APlacedLinkClosesWithItsLedgeAndOpensAgain()
    {
        var mesh = new NavMesh(Body, [Near, Far]);
        int id = mesh.AddLink(new(NavLinkKind.Jump, new(-1.2f, 6, 1), new(1.4f, 6, 1)));
        Assert.True(mesh.IsOpen(id));
        Assert.True(mesh.FindPath(Here, There)!.Complete);
        Assert.False(mesh.FindPath(There, Here)!.Complete);
        mesh.Update(Far, [Near, Box(3.5f, 0, -3, 8, 6, 3)]);
        Assert.False(mesh.IsOpen(id));
        Assert.False(mesh.FindPath(Here, There)!.Complete);
        mesh.Update(Far, [Near, Far]);
        Assert.True(mesh.IsOpen(id));
        // Something hangs in the way of the jump. The walkable surfaces stay as they are.
        int beam = mesh.AddObstacle(Box(-.2f, 7, -3, .2f, 12, 3));
        Assert.False(mesh.IsOpen(id));
        mesh.RemoveObstacle(beam);
        Assert.True(mesh.FindPath(Here, There)!.Complete);
        mesh.RemoveLink(id);
        Assert.False(mesh.FindPath(Here, There)!.Complete);
        Assert.Throws<ArgumentOutOfRangeException>(() => mesh.IsOpen(id));
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(3.5f, true)]
    [InlineData(4.5f, false)]
    public void ARouteClimbsAWallUpToTheLimitAndDropsBack(float height, bool climbs)
    {
        var mesh = new NavMesh(Body, [Box(-8, -1, -4, 8, 0, 4), Box(0, 0, -4, 8, height, 4)], moves: NavMoves.Default);
        var up = mesh.FindPath(new(-4, 0, .2f), new(4, height, .2f))!;
        Assert.Equal(climbs, up.Complete);
        if (climbs) Assert.Equal(NavLinkKind.Climb, Assert.Single(up.Links).Link.Kind);
        var down = mesh.FindPath(new(4, height, .2f), new(-4, 0, .2f))!;
        Assert.Equal(height <= NavMoves.Default.DropHeight, down.Complete);
        if (down.Complete) Assert.Equal(NavLinkKind.Drop, Assert.Single(down.Links).Link.Kind);
    }

    [Fact]
    public void AgentsWalkAroundWhenThatIsCheaperThanALink()
    {
        // A low wall across a floor that ends on both sides of it.
        PhysicsBox[] solids = [Box(-8, -1, -8, 8, 0, 8), Box(-.5f, 0, -8, .5f, 1, 7)];
        var mesh = new NavMesh(Body, solids, moves: NavMoves.Default);
        Assert.Empty(mesh.FindPath(new(-2, 0, 7), new(2, 0, 7))!.Links);
        Assert.NotEmpty(mesh.FindPath(new(-2, 0, -6), new(2, 0, -6))!.Links);
    }

    // A yard with a wall, a high roof, a gap, a lower roof and the ground again.
    private static readonly PhysicsBox[] Course =
    [
        Box(-12, -1, -4, -4, 0, 4), Box(-4, -1, -4, 1, 3, 4), Box(3, -1, -4, 7, 2.6f, 4), Box(7, -1, -4, 16, 0, 4), Box(9.5f, 0, -4, 9.9f, .9f, 4)
    ];
    private static readonly Vector3 Start = new(-10, 0, 0), End = new(14, 0, 0);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AgentsAndMotorsCrossACourseOfEveryKindOfLink(bool motors)
    {
        var mesh = new NavMesh(Body, Course, moves: NavMoves.Default);
        var crowd = new NavCrowd(mesh);
        int id = crowd.Add(Start, 2.4f);
        crowd.SetGoal(id, End);
        var motor = new CharacterMotor(Start, Motor);
        var kinds = NavLinkKind.None;
        bool hands = false;
        int tick = 0;
        for (; tick < 2400 && !crowd[id].Arrived; tick++)
        {
            var before = crowd[id].Position;
            crowd.Step();
            if (motors)
            {
                hands |= crowd.Follow(id, motor, Course).Hands.Holding;
                Assert.Equal(motor.Feet, crowd[id].Position);
            }
            if (crowd[id].Crossing is { } crossing)
            {
                kinds |= crossing.Link.Kind;
                Assert.InRange(crossing.Progress, 0, 1);
            }
            Assert.True(Vector3.Distance(before, crowd[id].Position) < .2f, $"moved {Vector3.Distance(before, crowd[id].Position)} at tick {tick}");
        }
        Assert.True(crowd[id].Arrived, $"{crowd[id]}");
        Assert.Equal(NavLinkKind.All, kinds);
        Assert.Equal(motors, hands);
    }

    [Fact]
    public void TheRootMotionOfAClipPacesAJump()
    {
        // A clip that crouches first and covers most of its three units in the middle.
        float[] times = [0, .3f, .7f, 1];
        Bone[] bones = [new("root", -1, Vector3.Zero, Quaternion.Identity, Vector3.One)];
        var rig = new SkinnedModel(new Mesh([new(Vector3.Zero, Vector3.UnitY, Vector4.One, default)], []), bones, [0],
            [Matrix4x4.Identity], [new(0, 0, 0, 0, Vector4.UnitX)], []);
        var leap = RootMotion.Extract(rig, new MotionClip("leap", [new(0, TrackPath.Translation, Interpolation.Linear, times,
            [default, new(0, 0, .6f, 0), new(0, 0, 2.7f, 0), new(0, 0, 3, 0)])]), "root").Root!;
        Assert.Equal((0f, 1f), (leap.Share(0), leap.Share(1)));
        Assert.Equal(.2f, leap.Share(.3f), 4);

        PhysicsBox[] solids = [Near, Far];
        var crowd = new NavCrowd(Roofs());
        int id = crowd.Add(new(-3, 6, 0), 2.4f);
        crowd.SetGoal(id, There);
        var motor = new CharacterMotor(new(-3, 6, 0), Motor);
        var paced = 0;
        for (int tick = 0; tick < 600 && !crowd[id].Arrived; tick++)
        {
            crowd.Step();
            var crossing = crowd[id].Crossing;
            float next = crossing is { } c ? (c.Seconds + Physics3D.TickSeconds) / c.Duration : 0;
            crowd.Follow(id, motor, solids, along: crossing is null ? null : leap.Share(next));
            if (crowd[id].Crossing is not { Progress: < .9f } now) continue;
            var (from, to) = (now.Link.From, now.Link.To);
            Assert.Equal(from.X + (to.X - from.X) * leap.Share(now.Progress), motor.Feet.X, .1f);
            paced++;
        }
        Assert.True(crowd[id].Arrived);
        Assert.True(paced > 15, $"{paced}");
    }

    [Fact]
    public void AnAgentFallsWhenTheLedgeBreaksUnderItsJump()
    {
        var street = Box(-8, -1, -3, 8, 3, 3);
        var mesh = Roofs(street);
        var crowd = new NavCrowd(mesh);
        int id = crowd.Add(new(-2, 6, 0), 2.4f);
        crowd.SetGoal(id, There);
        for (int i = 0; i < 300 && !(crowd[id].Crossing is { Progress: > .5f }); i++) crowd.Step();
        Assert.NotNull(crowd[id].Crossing);
        mesh.Update(Far, [Near, street]);
        crowd.Step();
        Assert.Null(crowd[id].Crossing);
        for (int i = 0; i < 120; i++) crowd.Step();
        Assert.Equal(3, crowd[id].Position.Y, 3);
    }

    // A pursuer follows a runner over roofs, and a ledge breaks behind the runner.
    private static (ulong Hash, int Caught, int Jumps) Chase()
    {
        PhysicsBox[] roofs = [Box(-12, 0, -4, -2, 6, 4), Box(0, 0, -4, 6, 6, 4), Box(8.2f, 0, -4, 14, 5.5f, 4), Box(0, 0, 6, 14, 6, 10)];
        var mesh = new NavMesh(Body, roofs, moves: NavMoves.Default);
        var crowd = new NavCrowd(mesh);
        CharacterMotor[] motors = [new(new(-6, 6, 1), Motor), new(new(-10, 6, -1), Motor)];
        foreach (var motor in motors) crowd.Add(motor.Feet, motor == motors[0] ? 2.4f : 3.2f);
        Vector3[] route = [new(12, 5.5f, 0), new(3, 6, 8), new(-10, 6, 0)];
        int next = 0, jumps = 0;
        ulong hash = 14695981039346656037;
        for (int tick = 1; tick <= 3000; tick++)
        {
            if (crowd[0].Arrived) next = (next + 1) % route.Length;
            crowd.SetGoal(0, route[next]);
            crowd.SetGoal(1, crowd[0].Position);
            if (tick == 400)
            {
                roofs[1] = Box(1.5f, 0, -4, 6, 6, 4);
                mesh.Update(Box(0, 0, -4, 6, 6, 4), roofs);
            }
            bool on = crowd[1].Crossing is not null;
            crowd.Step();
            for (int i = 0; i < motors.Length; i++)
            {
                crowd.Follow(i, motors[i], roofs);
                foreach (float v in new[] { motors[i].Feet.X, motors[i].Feet.Y, motors[i].Feet.Z, motors[i].Velocity.Y })
                    hash = (hash ^ BitConverter.SingleToUInt32Bits(v)) * 1099511628211;
            }
            if (!on && crowd[1].Crossing is not null) jumps++;
            if (crowd[1].Crossing is null && crowd[0].Crossing is null && Vector3.Distance(motors[0].Feet, motors[1].Feet) < .9f) return (hash, tick, jumps);
        }
        return (hash, -1, jumps);
    }

    [Fact]
    public void AChaseOverGapsReplaysToTheSameState()
    {
        var first = Chase();
        Assert.True(first.Caught > 0, $"{first}");
        Assert.True(first.Jumps > 0, $"{first}");
        Assert.Equal(first, Chase());
    }

    [Fact]
    public void AnAgentThatMayNotClimbTakesTheStairs()
    {
        PhysicsBox[] solids = [Box(-8, -1, -8, 8, 0, 8), Box(0, 0, -8, 8, 1.5f, 8),
            .. Enumerable.Range(1, 5).Select(i => Box(-2 + i * .33f, 0, 6, 0, i * .25f, 8))];
        var mesh = new NavMesh(Body, solids, moves: NavMoves.Default);
        var crowd = new NavCrowd(mesh);
        int climber = crowd.Add(new(-3, 0, -6), 2.4f), walker = crowd.Add(new(-3, 0, -4), 2.4f);
        crowd.SetLinks(walker, NavLinkKind.None);
        crowd.SetGoal(climber, new(3, 1.5f, -6));
        crowd.SetGoal(walker, new(3, 1.5f, -4));
        for (int i = 0; i < 1500; i++)
        {
            crowd.Step();
            Assert.Null(crowd[walker].Crossing);
        }
        Assert.True(crowd[climber].Arrived);
        Assert.True(crowd[walker].Arrived);
        Assert.Empty(crowd[walker].Path!.Links);
    }

    [Fact]
    public void AgentsTakeTurnsOnALink()
    {
        var mesh = Roofs();
        var crowd = new NavCrowd(mesh);
        for (int i = 0; i < 4; i++) crowd.SetGoal(crowd.Add(Here + new Vector3(i % 2, 0, i * .7f - 1), 2.4f), There + new Vector3(i % 2, 0, i * .7f - 1));
        for (int i = 0; i < 2; i++) crowd.SetGoal(crowd.Add(There + new Vector3(-1, 0, i * .9f), 2.4f), Here + new Vector3(-1, 0, i * .9f));
        for (int tick = 0; tick < 3000 && !Enumerable.Range(0, 6).All(i => crowd[i].Arrived); tick++)
        {
            crowd.Step();
            for (int a = 0; a < 6; a++)
                for (int b = 0; b < a; b++)
                    if (crowd[a].Crossing is not null && crowd[b].Crossing is not null)
                        Assert.True(Vector3.Distance(crowd[a].Position, crowd[b].Position) > .5f);
        }
        Assert.All(Enumerable.Range(0, 6), i => Assert.True(crowd[i].Arrived));
    }

    [Theory]
    [InlineData(-.5f)]
    [InlineData(0)]
    [InlineData(1.2f)]
    public void AChaserDoesNotPushItsRunnerOffTheStartOfALink(float z)
    {
        // The runner slows down to step onto the start. The crowd took that for a reason to make room.
        var mesh = Roofs();
        var crowd = new NavCrowd(mesh);
        PhysicsBox[] solids = [Near, Far];
        CharacterMotor[] motors = [new(new(-4, 6, z), Motor), new(new(-6, 6, -z), Motor)];
        crowd.Add(motors[0].Feet, 2.4f);
        crowd.Add(motors[1].Feet, 2.8f);
        crowd.SetGoal(0, new(6, 6, .3f));
        int tick = 0;
        for (; tick < 180 && motors[0].Feet.X < 1; tick++)
        {
            crowd.SetGoal(1, crowd[0].Position);
            crowd.Step();
            for (int i = 0; i < 2; i++) crowd.Follow(i, motors[i], solids);
        }
        Assert.True(tick < 180, $"Still at {motors[0].Feet}");
    }

    [Fact]
    public void EveryLinkOfARandomLevelCarriesAMotor()
    {
        int taken = 0;
        for (int seed = 0; seed < 12; seed++) taken += TakeLinks(seed);
        Assert.True(taken > 60, $"{taken}");
    }

    private static int TakeLinks(int seed)
    {
        var random = new Random(seed);
        PhysicsBox[] solids = [Box(-10, -1, -10, 10, 0, 10), .. Enumerable.Range(0, 14).Select(_ =>
        {
            float x = random.Next(-18, 16) / 2f, z = random.Next(-18, 16) / 2f;
            return Box(x, 0, z, x + 1 + random.Next(8) / 2f, random.Next(1, 9) / 2f, z + 1 + random.Next(8) / 2f);
        })];
        var mesh = new NavMesh(Body, solids, moves: NavMoves.Default);
        Assert.NotEmpty(mesh.Links);
        // Local updates give the same links as a fresh build.
        var rest = solids.Where((_, i) => i != 5).ToArray();
        mesh.Update(solids[5], rest);
        Assert.Equal(new NavMesh(Body, rest, moves: NavMoves.Default).Links, mesh.Links);
        int taken = 0;
        for (int n = 0; n < 12; n++)
        {
            Vector3 Any() => new(random.Next(-90, 90) / 10f, random.Next(0, 5), random.Next(-90, 90) / 10f);
            if (!mesh.Nearest(Any(), 4, out var from) || !mesh.Nearest(Any(), 4, out var to)) continue;
            taken += Travel(mesh, rest, from, to, seed);
        }
        return taken;
    }

    private static int Travel(NavMesh mesh, PhysicsBox[] solids, Vector3 from, Vector3 to, int seed)
    {
        var path = mesh.FindPath(from, to)!;
        if (!path.Complete || path.Links.Count == 0) return 0;
        var crowd = new NavCrowd(mesh);
        int id = crowd.Add(from, 2.4f);
        crowd.SetGoal(id, to);
        var motor = new CharacterMotor(from, Motor);
        for (int tick = 0; tick < 4000 && !crowd[id].Arrived; tick++)
        {
            crowd.Step();
            crowd.Follow(id, motor, solids);
        }
        Assert.True(crowd[id].Arrived, $"seed {seed} from {from} to {to}: {crowd[id]} {string.Join(' ', path.Links)}");
        return path.Links.Count;
    }
}

public class RigidObstacleTests
{
    [Fact]
    public void ACrateBlocksARouteOnlyWhileItRests()
    {
        PhysicsBox floor = PhysicsBox.FromBounds(new(-6, -1, -6), new(6, 0, 6)),
            left = PhysicsBox.FromBounds(new(-.5f, 0, -6), new(.5f, 3, -1)), right = PhysicsBox.FromBounds(new(-.5f, 0, 1), new(.5f, 3, 6));
        var mesh = new NavMesh(new(new(.3f, .9f, .3f), .25f), [floor, left, right]);
        var world = new RigidWorld();
        foreach (var box in new[] { floor, left, right }) world.Add(RigidMotion.Static, [RigidShape.Box(box.HalfSize)], box.Center);
        int crate = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.4f, .4f, .8f))], new(0, 2, 0));
        var obstacles = new RigidObstacles(mesh, world);
        bool Open() => mesh.FindPath(new(-4, 0, 0), new(4, 0, 0))!.Complete;
        obstacles.Sync();
        Assert.True(Open());
        Assert.Empty(obstacles.Boxes(crate));
        for (int i = 0; i < 300; i++)
        {
            world.Step();
            obstacles.Sync();
        }
        Assert.False(Open());
        var cover = Assert.Single(obstacles.Boxes(crate));
        Assert.Equal(.8f, cover.Max.Y, 1);
        int version = mesh.Version;
        obstacles.Sync();
        Assert.Equal(version, mesh.Version);
        // A push wakes it, and it comes to rest beside the doorway.
        world.SetPose(crate, new(3, .45f, 3), Quaternion.Identity);
        obstacles.Sync();
        Assert.True(Open());
        for (int i = 0; i < 300; i++)
        {
            world.Step();
            obstacles.Sync();
        }
        Assert.NotEmpty(obstacles.AllBoxes);
        Assert.True(Open());
        world.Remove(crate);
        obstacles.Sync();
        Assert.Empty(obstacles.AllBoxes);
    }

    [Fact]
    public void ABodyThatIsLeftOutDoesNotBlock()
    {
        var world = new RigidWorld();
        world.Add(RigidMotion.Static, [RigidShape.Box(new(6, .5f, 6))], new(0, -.5f, 0));
        int ball = world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.5f)], new(0, .5f, 0));
        var mesh = new NavMesh(new(new(.3f, .9f, .3f)), [PhysicsBox.FromBounds(new(-6, -1, -6), new(6, 0, 6))]);
        var all = new RigidObstacles(mesh, world);
        var none = new RigidObstacles(mesh, world, id => id != ball);
        for (int i = 0; i < 200; i++) world.Step();
        all.Sync();
        none.Sync();
        Assert.Single(all.AllBoxes);
        Assert.Empty(none.AllBoxes);
        all.Clear();
        Assert.True(mesh.Walkable(new(-3, 0, 0), new(3, 0, 0)));
    }
}
