using System.Numerics;
using Mantis.Core;
using Xunit;
using static Mantis.Core.Behavior<Mantis.Tests.BehaviorTests.Agent>;

namespace Mantis.Tests;

public class BehaviorTests
{
    public sealed class Agent
    {
        public bool Sees, Heard;
        public int Steps;
        public List<string> Log { get; } = [];
    }

    private static BehaviorTree<Agent> Guard() => new(Selector("guard",
        Sequence("pursue",
            Condition("sees", a => a.Sees, a => a.Sees ? "in view" : "blocked by wall"),
            Action("chase", a => { a.Log.Add("chase"); return BehaviorStatus.Running; })),
        Sequence("investigate",
            Condition("heard", a => a.Heard, a => a.Heard ? "noise at 3 m" : "silence"),
            Action("walk to noise", a =>
            {
                a.Log.Add("walk");
                return ++a.Steps < 3 ? BehaviorStatus.Running : BehaviorStatus.Success;
            })),
        Action("patrol", a => { a.Log.Add("patrol"); return BehaviorStatus.Running; })));

    [Fact]
    public void TransitionsRecordTheRuleAndEveryConditionChecked()
    {
        var tree = Guard();
        var agent = new Agent();
        Assert.Equal("none", tree.Active);
        Assert.Null(tree.Transition);

        tree.Tick(agent, 1);
        Assert.True(tree.Changed);
        var start = tree.Transition!;
        Assert.Equal(("none", "patrol", "otherwise", "guard/patrol"), (start.From, start.To, start.Rule, start.Path));
        Assert.Equal("sees: no (blocked by wall); heard: no (silence)", start.Observation);

        tree.Tick(agent, 2);
        Assert.False(tree.Changed);
        Assert.Same(start, tree.Transition);

        agent.Heard = true;
        tree.Tick(agent, 3);
        var heard = tree.Transition!;
        Assert.Equal((3, "patrol", "walk to noise", "heard", "guard/investigate/walk to noise"),
            (heard.Tick, heard.From, heard.To, heard.Rule, heard.Path));
        Assert.Equal([new("sees", false, "blocked by wall"), new("heard", true, "noise at 3 m")], heard.Checks);

        agent.Sees = true;
        tree.Tick(agent, 4);
        Assert.Equal(("walk to noise", "chase", "sees"), (tree.Transition!.From, tree.Transition.To, tree.Transition.Rule));
        Assert.Single(tree.Transition.Checks);
        Assert.Equal(["patrol", "patrol", "walk", "chase"], agent.Log);
    }

    [Fact]
    public void ASucceededActionStaysActiveUntilAnotherActionRuns()
    {
        var tree = Guard();
        var agent = new Agent { Heard = true };
        Assert.Equal(BehaviorStatus.Running, tree.Tick(agent, 1));
        tree.Tick(agent, 2);
        Assert.Equal(BehaviorStatus.Success, tree.Tick(agent, 3));
        Assert.Equal("walk to noise", tree.Active);
        agent.Heard = false;
        tree.Tick(agent, 4);
        Assert.Equal(("walk to noise", "patrol", "otherwise"), (tree.Transition!.From, tree.Transition.To, tree.Transition.Rule));
    }

    [Fact]
    public void FailureLeavesNoActiveActionAndRestoreRewindsTheTrace()
    {
        var tree = new BehaviorTree<Agent>(Sequence("only", Condition("sees", a => a.Sees),
            Action("chase", _ => BehaviorStatus.Running)));
        var agent = new Agent { Sees = true };
        tree.Tick(agent, 1);
        var saved = tree.Save();
        agent.Sees = false;
        Assert.Equal(BehaviorStatus.Failure, tree.Tick(agent, 2));
        Assert.Equal(("chase", "none", "otherwise"), (tree.Transition!.From, tree.Transition.To, tree.Transition.Rule));
        Assert.Equal("sees: no", tree.Transition.Observation);

        tree.Restore(saved);
        Assert.Equal("chase", tree.Active);
        Assert.Equal(1, tree.Transition!.Tick);
        tree.Reset();
        Assert.Equal("none", tree.Active);
        Assert.Null(tree.Transition);
    }

    [Fact]
    public void TreesRejectSharedNodesAndDuplicateNames()
    {
        var shared = Action("act", _ => BehaviorStatus.Success);
        _ = new BehaviorTree<Agent>(Sequence("first", shared));
        Assert.Throws<ArgumentException>(() => new BehaviorTree<Agent>(Sequence("second", shared)));
        Assert.Throws<ArgumentException>(() => new BehaviorTree<Agent>(Selector("same",
            Action("same", _ => BehaviorStatus.Success))));
        Assert.Throws<ArgumentException>(() => Selector("empty"));
    }

    private static readonly PhysicsBox Wall = PhysicsBox.FromBounds(new(2, 0, -1), new(2.2f, 2, 1));
    private static readonly SightCone Cone = new(10, MathF.PI / 4);

    [Fact]
    public void FocusChoosesByAngleDistanceThenIdAndSkipsHiddenTargets()
    {
        var eye = Vector3.Zero;
        var forward = Vector3.UnitZ;
        var wall = PhysicsBox.FromBounds(new(-.2f, -1, 2), new(.2f, 1, 3));
        FocusTarget[] candidates =
        [
            new(1, new(0, 0, 11)), new(2, new(1, 0, 0)), new(3, new(0, 0, 5)),
            new(4, new(4, 0, 8)), new(9, new(-2, 0, 4)), new(8, new(2, 0, 4)), new(5, new(1, 0, 1))
        ];
        Assert.Equal(3, Perception.Focus(eye, forward, Cone, candidates)?.Id);
        Assert.Equal(8, Perception.Focus(eye, forward, Cone, candidates, [wall])?.Id);
        Assert.Null(Perception.Focus(eye, forward, Cone, candidates.AsSpan(0, 3), [wall]));
        Array.Reverse(candidates);
        Assert.Equal(8, Perception.Focus(eye, forward, Cone, candidates, [wall])?.Id);
        Assert.Null(Perception.Focus(eye, forward, Cone, []));
        Assert.Throws<ArgumentException>(() => Perception.Focus(eye, default, Cone, candidates));
    }

    [Fact]
    public void RigidFocusUsesBlockingLayersAndTheCurrentPose()
    {
        var world = new RigidWorld();
        int door = world.Add(RigidMotion.Kinematic, [RigidShape.Box(new(.2f, 1, .5f))], new(0, 0, 2));
        FocusTarget[] targets = [new(1, new(0, 0, 4)), new(2, new(2, 0, 4))];
        int? Pick(RigidFilter? filter = null) => Perception.Focus(default, Vector3.UnitZ, Cone, targets, world, filter)?.Id;
        Assert.Equal(2, Pick());
        Assert.Equal(1, Pick(new() { Except = door }));
        Assert.Equal(1, Pick(new() { Layers = RigidFilter.Only(1) }));
        world.SetPose(door, new(3, 0, 2), Quaternion.Identity);
        Assert.Equal(1, Pick());
        world.SetPose(door, new(0, 0, 2), Quaternion.Identity);
        Assert.Equal(2, Pick());
    }

    [Fact]
    public void SightReportsRangeConeAndTheBlockingWall()
    {
        var eye = new Vector3(0, 1.5f, 0);
        PhysicsBox[] walls = [Wall];
        var seen = Perception.Look(eye, Vector3.UnitZ, Cone, new(0, 1.5f, 5), walls);
        Assert.Equal((SightResult.Seen, 5f, 0f, -1), (seen.Result, seen.Distance, seen.Angle, seen.Occluder));
        Assert.Equal(SightResult.OutOfRange, Perception.Look(eye, Vector3.UnitZ, Cone, new(0, 1.5f, 11), walls).Result);

        var side = Perception.Look(eye, Vector3.UnitZ, Cone, new(4, 1.5f, 0), walls);
        Assert.Equal(SightResult.OutsideView, side.Result);
        Assert.Equal(MathF.PI / 2, side.Angle, 4);

        var blocked = Perception.Look(eye, Vector3.UnitX, Cone, new(4, 1.5f, 0), walls);
        Assert.Equal((SightResult.Occluded, 0), (blocked.Result, blocked.Occluder));
        Assert.InRange(Vector3.Distance(new(2, 1.5f, 0), blocked.Point), 0, 1e-5f);
        // A line over the top of the wall is clear.
        Assert.True(Perception.Look(eye with { Y = 2.5f }, Vector3.UnitX, Cone, new(4, 2.5f, 0), walls).Seen);
        // A box around the eye or the target never hides it.
        Assert.True(Perception.Look(new(2.1f, 1, 0), Vector3.UnitX, Cone, new(4, 1, 0), walls).Seen);
    }

    [Fact]
    public void HearingIsMuffledByEachWallBetween()
    {
        PhysicsBox[] walls = [Wall, Wall with { Center = Wall.Center + new Vector3(1, 0, 0) }];
        var noise = new Noise(new(0, 1, 0), 8, 5);
        var open = Perception.Listen(new(0, 1, 4), noise, walls);
        Assert.Equal((true, 4f, .5f, 0), (open.Heard, open.Distance, open.Loudness, open.Walls));
        var oneWall = Perception.Listen(new(3, 1, 0), noise, walls[..1]);
        Assert.Equal((true, 1, .25f), (oneWall.Heard, oneWall.Walls, oneWall.Loudness));
        var twoWalls = Perception.Listen(new(4, 1, 0), noise, walls);
        Assert.Equal((false, 2, 0f), (twoWalls.Heard, twoWalls.Walls, twoWalls.Loudness));
        Assert.True(Perception.Listen(new(4, 1, 0), noise, walls, muffling: 1).Heard);
    }

    [Fact]
    public void MemoryKeepsTheLastSightingUntilForgotten()
    {
        var memory = new TargetMemory();
        // Before the first look nobody has been seen.
        Assert.False(default(Sighting).Seen);
        memory.Observe(default, new(1, 0, 0), 5);
        Assert.False(memory.Known);
        Assert.Equal(int.MaxValue, memory.Age(10));
        memory.Observe(new Sighting(SightResult.Seen, 3, 0, -1, default), new(1, 0, 2), 10);
        memory.Observe(new Sighting(SightResult.Occluded, 3, 0, 0, default), new(5, 0, 5), 11);
        Assert.Equal((true, new Vector3(1, 0, 2), 10), (memory.Known, memory.LastSeen, memory.LastSeenTick));
        Assert.True(memory.Recalls(40, 30));
        Assert.False(memory.Recalls(41, 30));
        memory.Forget();
        Assert.False(memory.Known);
    }
}
