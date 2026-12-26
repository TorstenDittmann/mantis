// DOTNET_TieredCompilation=0 dotnet run -c Release benchmarks/engine-systems.cs
// See navigation-edits.cs for the old/new core comparison and tests/geometry-smoke.cs for GPU traffic.
#:project ../src/Mantis.Game/Mantis.Game.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

static void Require(bool ok)
{
    if (!ok) throw new InvalidOperationException("Workload changed");
}

// Warm one batch, then take the median of seven. Setup and printing are outside each sample.
static long Measure(string name, int iterations, Func<int, int> work)
{
    var times = new double[7];
    long sum = 0;
    int index = 0;
    for (int round = -1; round < times.Length; round++)
    {
        long start = Stopwatch.GetTimestamp();
        for (int i = 0; i < iterations; i++) sum += work(index++);
        long elapsed = Stopwatch.GetTimestamp() - start;
        if (round >= 0) times[round] = elapsed * 1e6 / Stopwatch.Frequency / iterations;
    }
    Array.Sort(times);
    Console.WriteLine($"{name,-42} {times[3],9:F3} us     checksum {sum}");
    return sum;
}

var slots = new InteractionSlots();
var granted = new List<SlotClaim>();
Measure("01 200 requests, 50 grants and releases", 2000, _ =>
{
    for (int i = 199; i >= 0; i--) slots.Request(new(i % 50, i, i % 3));
    slots.Resolve(granted);
    foreach (var claim in granted) slots.Release(claim);
    return granted.Count;
});

var effects = new StatusEffects();
Measure("02 100 grants and expirations", 500, i =>
{
    effects.ClearChanges();
    for (int j = 0; j < 100; j++) effects.Grant(j % 10, j, i);
    effects.Expire(i);
    return effects.Changes.Count;
});

var world = new RigidWorld();
foreach (int side in new[] { -1, 1 })
    world.Add(RigidMotion.Static, [RigidShape.Box(new(.5f, 3, 3))], new(side * 2, 0, 0));
int[] guards = Enumerable.Range(0, 200).ToArray(), batch = new int[20];
var sight = new SightBudget(guards, batch.Length);
int Look(ReadOnlySpan<int> ids)
{
    int hits = 0;
    foreach (int id in ids)
        if (world.TestRay(new(0, id * .01f, 0), new(3, 0, 0))) hits++;
    return hits;
}
long all = Measure("03 guards, every tick", 500, _ => Look(guards));
long limited = Measure("03 guards, 20 turns per tick", 500, i => Look(batch.AsSpan(0, sight.Take(i, batch))));
Require(all > 0 && limited * 10 == all);

Measure("05 spiral, mesh and 32 hulls", 50, _ =>
{
    var stairs = Solid.SpiralStairs(32, 1, 1, .2f, 720);
    return stairs.Mesh.Indices.Length + stairs.Collider().Length;
});
var ball = RigidShape.Sphere(.5f);
Measure("06 two impacts and remaining travel", 1000, _ =>
    ProjectileStep.Sweep(world, ball, default, new(4, 0, 0), 1).Impacts);

var map = new ActionMap(Enumerable.Range(0, 64).Select(i => new ActionDefinition($"action{i}")),
    Enumerable.Range(0, 64).Select(i => new ActionBinding($"Key{i}", $"action{i}", i)));
var controls = new ActionInput(map);
for (int i = 0; i < 64; i += 2) controls.Set($"Key{i}", 1);
var frame = controls.Sample();
var output = new ActionFrame(64);
var menu = new InputContext(64);
Measure("07 mask 4 of 64 actions, 32 triggers", 20000, _ =>
{
    menu.Filter(frame, output, [0, 2, 4, 6]);
    return output.Triggers.Count;
});

var rooms = new SoundRooms();
int room = rooms.AddRoom(new(-3, 0, -2), new(0, 2, 2));
rooms.AddPortal(new(0, 1, 1.5f), room);
var noise = new Noise(new(-2, 1, 0), 10, 100);
var heard = Perception.Listen(new(2, 1, 0), noise, rooms);
var arrivals = new TickQueue<HearingEvent>();
Measure("08 100 routed deliveries, enqueue + take", 500, _ =>
{
    for (int i = 0; i < 100; i++) Perception.SendNoise(arrivals, i, i, noise, heard);
    int delivered = 0;
    while (arrivals.TryTake(200, out var e)) delivered += e.Value.Listener;
    return delivered;
});

foreach (int cap in new[] { 0, 2 })
{
    var clip = new SoundClip([1, 0, 0, 0]);
    var hit = new SpatialSound(clip) { Emitter = 1, EmitterLimit = cap };
    SpatialSound[] sounds = [new(clip, Group: AudioGroup.Dialogue), .. Enumerable.Repeat(hit, 100)];
    int starts = 0;
    var audio = new AudioPlayer((_, _, _, _) => { starts++; return true; }, (_, _, _) => false);
    var mixer = new AudioMixer { VoiceLimit = 3 };
    var loops = new AudioLoops();
    Measure($"09 dialogue + 100 impacts, cap {cap}", 2000, _ =>
    {
        starts = 0;
        audio.Advance(mixer, default, sounds, loops);
        return starts;
    });
    Require(starts == (cap == 0 ? 101 : 3));
    Console.WriteLine($"   {starts} starts per burst");
}

long trace = 0;
foreach (bool cache in new[] { false, true })
{
    int checks = 0;
    bool Visible(int target)
    {
        checks++;
        return world.TestRay(default, new(target, 0, 0));
    }
    var tree = new BehaviorTree<int>(Behavior<int>.Sequence("hunt",
        cache ? Behavior<int>.CachedCondition("sight", 1, Visible) : Behavior<int>.Condition("sight", Visible),
        Behavior<int>.Action("run", _ => BehaviorStatus.Running)));
    long result = Measure($"10 condition, cache {cache}", 50000, i =>
        (int)tree.Tick(i / 20 % 2 * 3, i, i % 20 == 0 ? 1UL : 0) + (tree.Changed ? 4 : 0));
    if (cache) Require(trace == result);
    trace = result;
    Console.WriteLine($"   {checks} condition calls including warmup");
}

var timers = new TickTimer[10000];
var due = new TickQueue<int>();
for (int i = 0; i < timers.Length; i++)
{
    timers[i] = new(i / 20 + 1, 500);
    due.Schedule(new(i, i / 20 + 1, i, 500));
}
long scanned = Measure("11 advance 10000 repeating TickTimers", 2000, _ =>
{
    int sum = 0;
    for (int i = 0; i < timers.Length; i++)
        if (timers[i].Advance() > 0) sum += i;
    return sum;
});
long queued = Measure("11 take 20 of 10000 repeating events", 2000, i =>
{
    int sum = 0;
    while (due.TryTake(i + 1, out var entry)) sum += entry.Value;
    return sum;
});
Require(scanned == queued);

var commands = new TickCommands<int>();
foreach (bool ordered in new[] { false, true })
    Measure($"12 drain 500 commands, ordered {ordered}", 500, _ =>
    {
        for (int i = 0; i < 500; i++) commands.Enqueue(new(0, ordered ? i : i * 71 % 500, 1, 0, i));
        return commands.Drain()[499].Entity;
    });

var emptyChunk = new byte[VoxelChunk.Volume];
VoxelWindow[] windows = [new(default, 3), new(new(2, 0, 0), 3)];
int Stream(ReadOnlySpan<VoxelWindow> sources)
{
    int reads = 0;
    var chunks = new VoxelWorld(capacity: 64);
    using var stream = new VoxelStream(chunks, (_, _) => { reads++; return new(emptyChunk); });
    stream.RequestWindowsAsync(sources).GetAwaiter().GetResult();
    Require(stream.TryApply() && reads == chunks.Count);
    return reads;
}
long separate = Measure("13 two independent cold windows", 50, _ => Stream(windows[..1]) + Stream(windows[1..]));
long together = Measure("13 union of two cold windows", 50, _ => Stream(windows));
Require(separate == 98 * 400 && together == 63 * 400);

var directory = Directory.CreateTempSubdirectory("mantis-leases-");
try
{
    void Write(string file, string contents) => File.WriteAllText(Path.Combine(directory.FullName, file), contents);
    Write("manifest.json", """{"meshes":{"item":"item.obj"}}""");
    Write("packs.json", """{"groups":{"town":["item.obj"]}}""");
    Write("item.obj", "v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3\n");
    var assets = Assets.LoadDirectory(directory.FullName);
    // Both owners are present. Start the third while the second still needs the group.
    using var a = assets.AcquireGroup("town");
    using var b = assets.AcquireGroup("town");
    a.Dispose();
    var town = b.Task.GetAwaiter().GetResult();
    Require(ReferenceEquals(a.Task, b.Task) && assets.LoadedGroups.Count == 1);
    Measure("14 acquire/release while another holds", 5000, _ =>
    {
        using var lease = assets.AcquireGroup("town");
        Require(ReferenceEquals(town, lease.Task.GetAwaiter().GetResult()));
        return 1;
    });
    b.Dispose();
    Require(assets.LoadedGroups.Count == 0);
    Console.WriteLine("   One shared task, one loaded group, zero left after release.");
}
finally { directory.Delete(true); }

const int bones = 32;
var rig = Enumerable.Range(0, bones).Select(i =>
    new Bone($"bone{i}", i - 1, Vector3.Zero, Quaternion.Identity, Vector3.One)).ToArray();
SkinnedModel Model(params MotionClip[] clips) => new(
    new Mesh([new(Vector3.Zero, Vector3.UnitY, Vector4.One, default)], []), rig, [0], [Matrix4x4.Identity],
    [new(0, 0, 0, 0, Vector4.UnitX)], clips);
var tracks = Enumerable.Range(0, bones).Select(i =>
    new BoneTrack(i, TrackPath.Translation, Interpolation.Linear, [0, 1],
        [default, new(0, 0, i == 0 ? 1 : .1f, 0)])).ToArray();
var reach = RootMotion.Extract(Model(), new MotionClip("reach", tracks), "bone0");
var root = reach.Root!;
Measure("15 steer contact, one interval", 10000, i =>
{
    int n = i % 60;
    var step = root.Approach(n / 60f, (n + 1) / 60f, new(.05f, 1 - n / 60f), .01f);
    return (int)(step.Move.Y * 10000);
});
var rest = new MotionClip("idle", [new(1, TrackPath.Translation, Interpolation.Linear, [0, 1], [default, default])]);
var graph = new AnimatorGraph(Model(reach, rest), [new("stop", ParameterKind.Bool)],
    [new("body", [new("walk", new ClipMotion("reach")), new("idle", new ClipMotion("idle"))],
        [new("walk", "idle", 0, Condition.IsTrue("stop"))])]);
var durations = Enumerable.Repeat(.1f, bones).ToArray();
long travel = 0;
foreach (int interval in new[] { 1, 4 })
{
    var animators = Enumerable.Range(0, 100).Select(_ => graph.CreateAnimator()).ToArray();
    var poses = animators.Select(a => new VisualPose(a, durations)).ToArray();
    int evaluations = 0;
    var check = Measure($"16 100 animators, every {interval} ticks", 120, tick =>
    {
        int distance = 0;
        for (int i = 0; i < animators.Length; i++)
        {
            var animator = animators[i];
            animator.Update(1 / 60f);
            distance += (int)(animator.RootDelta.Move.Y * 1000000);
            if (poses[i].Sample(tick, interval, i % interval)) evaluations++;
        }
        return distance;
    });
    if (interval == 4) Require(check == travel && evaluations == 24075);
    else Require(evaluations == 96000 && check > 0);
    travel = check;
    Console.WriteLine($"   {evaluations} evaluations including cold samples");
}
foreach (bool smooth in new[] { false, true })
{
    var animator = graph.CreateAnimator();
    var visual = new VisualPose(animator, smooth ? durations : []);
    animator.Update(.5f);
    visual.Sample(0);
    var last = visual.Bones[1].Translation;
    animator.SetBool("stop", true);
    float peak = 0;
    for (int i = 1; i <= 10; i++)
    {
        animator.Update(1 / 60f);
        visual.Sample(i);
        var next = visual.Bones[1].Translation;
        peak = Math.Max(peak, Vector3.Distance(last, next));
        last = next;
    }
    Require(last == default);
    Console.WriteLine($"   Peak local step, decay {smooth}: {peak * 1000:F3} mm");
}

foreach (bool cache in new[] { false, true })
{
    var items = Enumerable.Range(0, 400).Select(_ => new Item()).ToArray();
    var grid = new Grid(20, items);
    var screen = new UiScreen(new UiTheme(default!), grid) { CacheMeasurements = cache };
    var input = new UiInput();
    screen.Update(input, 1000, 900);
    int start = items[0].Measures;
    Measure($"18 400 static cells, cache {cache}", 500, _ =>
    {
        screen.Update(input, 1000, 900);
        return (int)items[^1].Bounds.X;
    });
    Console.WriteLine($"   {(items[0].Measures - start) * items.Length / 4000} cells measured per update");
}

// Worst single reverse step and the median of seven worst steps. Leave GC and scheduling in the measurement.
foreach (int every in new[] { 1, 8 })
{
    var peaks = new double[7];
    var forward = new double[peaks.Length];
    long bytes = 0;
    for (int run = -1; run < peaks.Length; run++)
    {
        var game = new Inventory(every);
        var session = new GameSession(game);
        long play = Stopwatch.GetTimestamp();
        for (int i = 0; i < 600; i++) session.Step(GameInput.None);
        if (run >= 0) forward[run] = (Stopwatch.GetTimestamp() - play) * 1e6 / Stopwatch.Frequency / 600;
        bytes = session.RewindBytes;
        for (int i = 0; i < 600; i++)
        {
            long start = Stopwatch.GetTimestamp();
            session.Step(GameInput.Use);
            long elapsed = Stopwatch.GetTimestamp() - start;
            if (run >= 0) peaks[run] = Math.Max(peaks[run], elapsed * 1e6 / Stopwatch.Frequency);
            Require(game.Tick == 600 - i && game.Slots[0] == game.Tick % 3);
        }
    }
    Array.Sort(peaks);
    Array.Sort(forward);
    Console.WriteLine($"19 full every {every}, {bytes} B live, {forward[3]:F2} us/play tick, " +
        $"peak reverse step {peaks[^1]:F2} us, median peak {peaks[3]:F2} us");
}

sealed class Item : UiElement
{
    public int Measures;
    protected override Vector2 MeasureContent(Vector2 available)
    {
        Measures++;
        return new(24, 24);
    }
}

sealed class Inventory(int fullEvery) : Game, IDeltaRewindGame
{
    public byte[] Slots { get; } = new byte[16384];
    public override string Title => "Inventory";
    public override bool IsComplete => false;
    public override Replay<GameInput> Replay { get; } = new([]);
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();
    public override JsonObject State => new() { ["slot"] = Slots[0] };
    public RewindSettings Rewinding => new() { FullEvery = fullEvery, Interval = 1 };
    protected override void OnReset() => Array.Clear(Slots);
    protected override void OnTick(GameInput input) => Slots[0] = (byte)(Tick % 3);
    public byte[] CaptureCheckpoint() => Slots;
    public void RestoreCheckpoint(ReadOnlySpan<byte> data) => data.CopyTo(Slots);
    public byte[]? CaptureDelta(ReadOnlySpan<byte> basis) => CheckpointDelta.Encode(basis, Slots);
    public void RestoreDelta(ReadOnlySpan<byte> basis, ReadOnlySpan<byte> changes) => CheckpointDelta.Apply(basis, changes, Slots);
    public void Direct(TimeControl time) { if (time.Input == GameInput.Use) time.Rewind(); }
}
