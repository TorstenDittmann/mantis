using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class EngineSystemsTests
{
    [Fact]
    public void SmallParticlePoolsTrackWraparoundAndFallBackForStaleReaders()
    {
        var pool = new DynamicInstances(75);
        var mark = new Instance(Matrix4x4.Identity, Vector4.One);
        ulong first = pool.Revision;
        pool[74] = pool[0] = pool[1] = mark;
        Span<InstanceRange> runs = stackalloc InstanceRange[3];
        Assert.Equal(2, pool.ChangesSince(first, runs));
        Assert.Equal(new InstanceRange(0, 2), runs[0]);
        Assert.Equal(new InstanceRange(74, 1), runs[1]);
        ulong second = pool.Revision;
        for (int i = 2; i < 66; i++) pool[i] = mark;
        Assert.Equal(1, pool.ChangesSince(second, runs));
        Assert.Equal(new InstanceRange(2, 64), runs[0]);
        Assert.Equal(1, pool.ChangesSince(first, runs));
        Assert.Equal(new InstanceRange(0, 75), runs[0]);
    }

    [Fact]
    public void DeferredCommandsKeepStableTiesAndExtremeKeysWhenBatchesAlternate()
    {
        var queue = new TickCommands<string>();
        for (int round = 0; round < 10; round++)
        {
            var sequence = Enumerable.Range(0, round * 73 + 1).Select(i => new TickCommand<string>(
                i % 2 == 0 ? int.MinValue : int.MaxValue, i % 3, i % 5 == 0 ? long.MaxValue : long.MinValue,
                i % 7 - 3, $"{round}-{i}")).ToArray();
            var sorted = sequence.OrderBy(c => c.Phase).ThenBy(c => c.Entity).ThenBy(c => c.Generation).ThenBy(c => c.Issuer).ToArray();
            foreach (var c in round % 2 == 0 ? sequence : sorted) queue.Enqueue(c);
            var batch = queue.Drain();
            queue.Enqueue(new(0, 0, 0, 0, "later"));
            Assert.Equal(sorted, batch.ToArray());
            Assert.Equal("later", queue.Drain()[0].Value);
        }
        queue.Reset();
        Assert.True(queue.Drain().IsEmpty);
    }

    [Fact]
    public void IndependentInstanceReadersCoalesceScatteredEditsAndRecoverAfterHistoryWraps()
    {
        var values = new DynamicInstances(10_000);
        var original = values.Revision;
        var marker = new Instance(Matrix4x4.Identity, Vector4.One);
        values[12] = values[11] = values[5] = marker;
        var second = values.Revision;
        values[11] = default;
        Span<InstanceRange> ranges = stackalloc InstanceRange[3];
        Assert.Equal(2, values.ChangesSince(original, ranges));
        Assert.Equal(new InstanceRange(5, 1), ranges[0]);
        Assert.Equal(new InstanceRange(11, 2), ranges[1]);
        Assert.Equal(1, values.ChangesSince(second, ranges));
        Assert.Equal(new InstanceRange(11, 1), ranges[0]);
        Assert.Equal(0, values.ChangesSince(values.Revision, ranges));
        Assert.Equal(1, values.ChangesSince(original, ranges[..1]));
        Assert.Equal(new InstanceRange(0, 10_000), ranges[0]);
        for (int i = 100; i < 700; i++) values[i] = marker;
        Assert.Equal(1, values.ChangesSince(second, ranges));
        Assert.Equal(new InstanceRange(0, 10_000), ranges[0]);
    }

    [Fact]
    public void SimultaneousClaimsUsePriorityAndOwnerWithGenerationsAcrossRestore()
    {
        var slots = new InteractionSlots();
        var grants = new List<SlotClaim>();
        slots.Request(new(9, 1));
        slots.Request(new(9, 4, 1));
        slots.Request(new(9, 3, 1));
        slots.Request(new(2, 1));
        var before = slots.Save();
        slots.Resolve(grants);
        Assert.Equal([2, 9], grants.Select(g => g.SlotId));
        var old = grants[1];
        Assert.Equal(3, old.OwnerId);
        slots.Restore(before);
        slots.Resolve(grants);
        Assert.Equal(old, grants[1]);
        slots.Restore(slots.Save());
        slots.Request(new(9, 2, 100));
        slots.Resolve(grants);
        Assert.Empty(grants);
        Assert.True(slots.Release(old));
        slots.Request(new(9, 3));
        slots.Resolve(grants);
        Assert.False(slots.Release(old));
        Assert.Equal(Assert.Single(grants), slots.Occupant(9));
    }

    [Fact]
    public void EffectsCrossZeroOnlyOnceAndKeepTheirExpiry()
    {
        var effects = new StatusEffects();
        var poison = effects.Grant(1, 4, 9);
        effects.Grant(1, 7, 12);
        effects.Grant(2, 8, 9);
        Assert.Equal(2, effects.Count(1));
        Assert.Equal(2, effects.Changes.Count);
        effects.ClearChanges();
        var saved = effects.Save();
        Assert.True(effects.Release(poison));
        Assert.False(effects.Release(poison));
        Assert.Empty(effects.Changes);
        effects.Restore(saved);
        effects.Expire(9);
        Assert.Equal(new StatusChange(2, false), Assert.Single(effects.Changes));
        Assert.False(effects.Release(poison));
        Assert.Equal(1, effects.Count(1));
        effects.Expire(12);
        Assert.Equal(0, effects.Count(1));
        Assert.Equal(new StatusChange(1, false), effects.Changes[1]);
    }

    [Fact]
    public void QueueCrossesSeveralPeriodsAndKeepsEqualDeadlinesOrdered()
    {
        var queue = new TickQueue<string>();
        queue.Schedule(new(9, 5, "once"));
        queue.Schedule(new(2, 2, "repeat", 3));
        queue.Schedule(new(1, 1, "cancel"));
        Assert.True(queue.Cancel(1));
        Assert.Throws<ArgumentException>(() => queue.Schedule(new(9, 1, "duplicate")));
        var saved = queue.Save();
        for (int pass = 0; pass < 2; pass++)
        {
            var events = new List<(long, long)>();
            while (queue.TryTake(8, out var e)) events.Add((e.Due, e.Id));
            Assert.Equal([(2L, 2L), (5L, 2L), (5L, 9L), (8L, 2L)], events);
            Assert.True(queue.Cancel(2));
            Assert.False(queue.TryTake(100, out _));
            queue.Restore(saved);
        }
    }

    [Fact]
    public void EachGuardGetsOneTurnInTenTicksIncludingAMidTickSave()
    {
        var budget = new SightBudget(Enumerable.Range(0, 200).Reverse(), 20);
        int[] guards = new int[32];
        for (int tick = 0; tick < 10; tick++)
        {
            Assert.Equal(7, budget.Take(tick, guards.AsSpan(0, 7)));
            var saved = budget.Save();
            Assert.Equal(13, budget.Take(tick, guards.AsSpan(7)));
            Assert.Equal(0, budget.Take(tick, guards));
            budget.Restore(saved);
            Array.Clear(guards, 7, 13);
            Assert.Equal(13, budget.Take(tick, guards.AsSpan(7)));
            Assert.Equal(Enumerable.Range(20 * tick, 20), guards.Take(20));
        }
        Assert.Equal(20, budget.Take(10, guards));
        Assert.Equal(0, guards[0]);
    }

    [Fact]
    public void HearingRetainsThePathAtEmission()
    {
        var rooms = new SoundRooms { WallMuffling = 0 };
        int room = rooms.AddRoom(new(-3, 0, -2), new(0, 2, 2));
        int door = rooms.AddPortal(new(0, 1, 1.5f), room);
        var noise = new Noise(new(-2, 1, 0), 10, 100);
        var heard = Perception.Listen(new(2, 1, 0), noise, rooms);
        var queue = new TickQueue<HearingEvent>();
        Assert.True(Perception.SendNoise(queue, 1, 5, noise, heard, 60));
        rooms.SetOpen(door, 0);
        Assert.False(Perception.SendNoise(queue, 2, 5, noise, Perception.Listen(new(2, 1, 0), noise, rooms)));
        queue.Restore(queue.Save());
        Assert.False(queue.TryTake(104, out _));
        Assert.True(queue.TryTake(105, out var arrived));
        Assert.Equal(heard, arrived.Value.Hearing);
        Assert.Equal(5, arrived.Value.Listener);
    }

    [Fact]
    public void CommandsAreOrderedAndObserversDeferNewWork()
    {
        var commands = new TickCommands<string>();
        commands.Enqueue(new(2, 5, 7, 1, "reuse"));
        commands.Enqueue(new(1, 5, 6, 2, "retire"));
        commands.Enqueue(new(1, 2, 4, 5, "retire"));
        commands.Enqueue(new(1, 2, 4, 5, "drop"));
        var batch = commands.Drain();
        commands.Enqueue(new(1, 5, 6, 1, "late"));
        Assert.Equal(["retire", "drop", "retire", "reuse"], batch.ToArray().Select(c => c.Value));
        long replacement = batch[^1].Generation;
        Assert.True(replacement > commands.Drain()[0].Generation);
        Assert.Empty(commands.Drain().ToArray());
    }

    [Fact]
    public void ReciprocalRetirementsReplayInOrderAndIgnoreAnOldGeneration()
    {
        static int[] Run(bool reverse)
        {
            var batch = new TickCommands<bool>();
            long[] live = [1, 1];
            foreach (int source in reverse ? new[] { 1, 0 } : new[] { 0, 1 })
                batch.Enqueue(new(0, 1 - source, 1, source, false));
            batch.Enqueue(new(1, 0, 2, 1, true));
            var log = new List<int>();
            foreach (var c in batch.Drain())
            {
                if (c.Value)
                {
                    live[c.Entity] = c.Generation;
                    log.Add(c.Entity + 10);
                }
                else if (live[c.Entity] == c.Generation)
                {
                    live[c.Entity] = 0;
                    log.Add(c.Entity);
                    batch.Enqueue(c);
                }
            }
            foreach (var late in batch.Drain()) Assert.NotEqual(late.Generation, live[late.Entity]);
            return log.ToArray();
        }
        Assert.Equal([0, 1, 10], Run(false));
        Assert.Equal(Run(false), Run(true));
    }

    [Fact]
    public void OnlyPureConditionsAreCachedAndInactiveBranchesStillInvalidate()
    {
        int checks = 0, actions = 0;
        bool visible = true;
        var tree = new BehaviorTree<int>(Behavior<int>.Sequence("root",
            Behavior<int>.Condition("even", tick => tick % 2 == 0),
            Behavior<int>.CachedCondition("visible", 2, _ => { checks++; return visible; }),
            Behavior<int>.Action("follow", _ => { actions++; return BehaviorStatus.Running; })));
        tree.Tick(0, 0, 0);
        var saved = tree.Save();
        tree.Tick(2, 2, 1);
        Assert.Equal((1, 2), (checks, actions));
        visible = false;
        tree.Tick(3, 3, 2 | 2);
        Assert.Equal(BehaviorStatus.Failure, tree.Tick(4, 4, 0));
        Assert.Equal(2, checks);
        visible = true;
        tree.Restore(saved);
        Assert.Equal(BehaviorStatus.Running, tree.Tick(6, 6, 0));
        Assert.Equal((3, 3), (checks, actions));
    }

    [Fact]
    public void TwoDistantEditsLeaveTheMiddleRouteAlone()
    {
        var mesh = new NavMesh(new(new(.2f, .8f, .2f)), [PhysicsBox.FromBounds(new(-60, -1, -6), new(60, 0, 6))], tileSize: 2);
        var crowd = new NavCrowd(mesh);
        int id = crowd.Add(new(-4, 0, 0), 1);
        crowd.SetGoal(id, new(4, 0, 0));
        crowd.Step();
        var route = crowd[id].Path;
        Assert.NotNull(route);
        int built = mesh.TilesBuilt;
        foreach (int side in new[] { -40, 40 })
            mesh.AddObstacle(PhysicsBox.FromBounds(new(side - 6, 0, -4), new(side + 6, 2, 4)));
        Assert.True(mesh.TilesBuilt - built > 32);
        crowd.Step();
        Assert.Same(route, crowd[id].Path);
        Assert.Equal(mesh.FindPath(new(-4, 0, 0), new(4, 0, 0))!.Length, route.Length, 4);
        mesh.AddObstacle(PhysicsBox.FromBounds(new(-1, 0, -1), new(1, 2, 1)));
        crowd.Step();
        Assert.NotSame(route, crowd[id].Path);
    }

    [Fact]
    public void SweptShotSpendsOnlyRemainingTimeAndStopsAtItsLimit()
    {
        var world = new RigidWorld();
        foreach (int side in new[] { -1, 1 })
            world.Add(RigidMotion.Static, [RigidShape.Box(new(.5f, 3, 3))], new(side * 2, 0, 0));
        var ball = RigidShape.Sphere(.5f);
        var shot = ProjectileStep.Sweep(world, ball, default, new(4, 0, 0), 1);
        Assert.Equal(2, shot.Impacts);
        Assert.InRange(shot.Position.Length(), 0, .002f);
        Assert.Equal(0, shot.Remaining);
        var stop = ProjectileStep.Sweep(world, ball, default, new(4, 0, 0), 1, maxImpacts: 1);
        Assert.Equal(.75f, stop.Remaining, 3);
        var hit = ProjectileStep.Sweep(world, ball, Vector3.UnitX, Vector3.UnitX, 1, respond: _ => Vector3.Zero);
        Assert.Equal(1, hit.Impacts);
        Assert.Equal(1, hit.Remaining);
        var stuck = ProjectileStep.Sweep(world, ball, Vector3.UnitX, Vector3.UnitX, 1, respond: e => e.Velocity);
        Assert.Equal(Vector3.Zero, stuck.Velocity);
        Assert.Equal(1, stuck.Impacts);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void StairTreadsAndHeadroomFollowBothTurns(int sign)
    {
        var stairs = Solid.SpiralStairs(32, 1, 1, .2f, sign * 720);
        var world = new RigidWorld();
        world.Add(RigidMotion.Static, stairs.Collider(), default);
        Assert.False(world.TestRay(new(0, 10, 0), default));
        for (int i = 0; i < 32; i++)
        {
            float angle = sign * (i + .5f) * MathF.Tau / 16;
            var foot = new Vector3(1.5f * MathF.Cos(angle), (i + 1) * .2f, -1.5f * MathF.Sin(angle));
            Assert.True(world.CastRay(foot + Vector3.UnitY * 2, foot - Vector3.UnitY * .1f, out var hit));
            Assert.Equal(foot.Y, hit.Point.Y, 3);
            Assert.False(world.Overlaps(RigidShape.Box(new(.1f, .9f, .1f)), foot + Vector3.UnitY * .91f));
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void ACapsuleWalksUpAndDownThroughTheSecondTurn(int sign)
    {
        var world = new RigidWorld();
        world.Add(RigidMotion.Static, Solid.SpiralStairs(20, 1, 1, .2f, sign * 450).Collider(), default);
        Vector2 Center(int tread)
        {
            float angle = sign * (tread + .5f) * MathF.Tau / 16;
            return 1.5f * new Vector2(MathF.Cos(angle), -MathF.Sin(angle));
        }
        var start = Center(0);
        var walker = new CharacterCapsule(world, new(start.X, .2f, start.Y), new() { Radius = .16f });
        foreach (int tread in Enumerable.Range(0, 20).Concat(Enumerable.Range(0, 19).Reverse()))
        {
            var target = Center(tread);
            for (int i = 0; i < 24; i++)
            {
                var move = (target - new Vector2(walker.Feet.X, walker.Feet.Z)) * 60;
                if (move.Length() > 2) move = Vector2.Normalize(move) * 2;
                walker.Move(new(move));
                world.Step();
            }
            Assert.True(walker.Grounded);
            Assert.Equal((tread + 1) * .2f, walker.Feet.Y, 2);
        }
    }

    [Fact]
    public void MenuConsumptionBlocksPayloadAndRequiresAFreshPress()
    {
        var map = new ActionMap([new("fire"), new("jump")], [new("Mouse0", "fire", 8), new("Space", "jump")]);
        var input = new ActionInput(map.Remap("Mouse0", "Mouse1"));
        var context = new InputContext(2);
        var output = new ActionFrame(2);
        input.Set("Mouse1", 1);
        input.Set("Space", 1);
        context.Filter(input.Sample(), output, [0]);
        Assert.False(output.Held(0));
        Assert.True(output.Pressed(1));
        Assert.Empty(output.Triggers);
        context.Restore(context.Save());
        context.Filter(input.Sample(), output);
        Assert.False(output.Held(0));
        input.Set("Mouse1", 0);
        context.Filter(input.Sample(), output);
        Assert.False(output.Released(0));
        input.Set("Mouse1", 1);
        context.Filter(input.Sample(), output);
        Assert.True(output.Pressed(0));
        Assert.Equal(8, Assert.Single(output.Triggers).Payload);
    }

    [Fact]
    public void PerEmitterCapKeepsADialogueSlotAndFreesFinishedVoices()
    {
        var clip = new SoundClip([1, 0, 0, 0]);
        var impact = new SpatialSound(clip) { Emitter = 1, EmitterLimit = 2 };
        bool alive = true;
        var starts = new List<int>();
        var player = new AudioPlayer((i, _, _, _) => { starts.Add(i); return true; }, (_, _, _) => alive);
        var mixer = new AudioMixer { VoiceLimit = 3 };
        player.Advance(mixer, default, [new(clip, Group: AudioGroup.Dialogue), .. Enumerable.Repeat(impact, 100)], new());
        Assert.Equal([0, 1, 2], starts);
        Assert.Equal(98, player.EmitterDrops);
        player.Advance(mixer, default, [impact], new());
        Assert.Equal(99, player.EmitterDrops);
        alive = false;
        player.Advance(mixer, default, [impact], new());
        Assert.Equal(4, starts.Count);
        Assert.Equal(0, player.Stolen);
    }

    [Fact]
    public async Task SharedWindowsStageOnceAndPromotePreloadsOnlyAtCommit()
    {
        var world = new VoxelWorld(capacity: 15);
        var reads = new Dictionary<VoxelChunk, TaskCompletionSource<byte[]>>();
        using var stream = new VoxelStream(world, (key, _) =>
        {
            reads.Add(key, new(TaskCreationOptions.RunContinuationsAsynchronously));
            return new(reads[key].Task);
        }, concurrency: 16);
        VoxelWindow[] windows = [new(new(1, 0, 0), 0), new(default, 0), new(default, 0)];
        var request = stream.RequestWindowsAsync(windows, 1);
        Assert.Equal(12, reads.Count);
        foreach (var entry in reads.Reverse()) entry.Value.SetResult(new byte[VoxelChunk.Volume]);
        await request;
        Assert.Equal(0, world.Count);
        Assert.True(stream.TryApply());
        Assert.Equal(2, world.Count);
        Assert.Equal(10, stream.PreloadedCount);
        await stream.RequestWindowsAsync([new(default, 0), new(new(-1, 0, 0), 0)]);
        Assert.False(world.Contains(new(-1, 0, 0)));
        Assert.True(stream.TryApply());
        Assert.True(world.Contains(default));
        Assert.True(world.Contains(new(-1, 0, 0)));
        Assert.False(world.Contains(new(1, 0, 0)));
        Assert.Equal(12, reads.Count);
    }
}
