using System.Numerics;
using System.Runtime.CompilerServices;

namespace Mantis.Rendering;

/// <summary>
/// Everything one breakable part draws: placements in any number of <see cref="ResidentScene"/> and
/// <see cref="LodHierarchy"/> instances. Fill it on any thread, then hand it to <see cref="ResidentGroups"/>, which
/// takes it over. The real scenes stay untouched until then.
/// </summary>
public sealed class ResidentPart
{
    private readonly Dictionary<ResidentScene, ResidentScene> _scenes = [];
    private readonly Dictionary<LodHierarchy, LodHierarchy> _hierarchies = [];
    private bool _taken;

    /// <summary>
    /// Anything the game keeps with this part, such as its colliders or triangle count.
    /// <see cref="ResidentGroups.Current"/> returns it from the moment the part shows.
    /// </summary>
    public object? Tag { get; init; }

    /// <summary>
    /// A scratch scene that stands for <paramref name="target"/>. Add placements to it as you would to the target,
    /// with the same ranges. Its handles are only valid inside this part.
    /// </summary>
    public ResidentScene In(ResidentScene target) => Scratch(_scenes, target);

    /// <summary>
    /// A scratch hierarchy that stands for <paramref name="target"/>. Add leaves and group them as you would in the
    /// target. The proxy builders run where the part is prepared. A group cannot include nodes of another part.
    /// </summary>
    public LodHierarchy In(LodHierarchy target) => Scratch(_hierarchies, target);

    private T Scratch<T>(Dictionary<T, T> all, T target) where T : class, new()
    {
        ArgumentNullException.ThrowIfNull(target);
        if (_taken) throw new InvalidOperationException("This part already belongs to a group. Fill a new one to change it.");
        if (!all.TryGetValue(target, out var scratch)) all.Add(target, scratch = new T());
        return scratch;
    }

    internal readonly record struct Entry(ResidentScene Scene, ResidentScene.Key Key, ResidentScene.Cell Cell);
    internal Entry[] Entries = [];
    internal LodHierarchy[] Trees = [];
    internal BatchBounds? Bounds;

    // Build proxies, measure and list the cells. Runs once, usually on a worker.
    internal ResidentPart Freeze()
    {
        if (_taken) throw new InvalidOperationException("A part can fill one group once.");
        _taken = true;
        var entries = new List<Entry>();
        foreach (var (target, scratch) in _scenes)
            foreach (var (key, cell) in scratch.Cells()) entries.Add(new(target, key, cell));
        foreach (var (target, scratch) in _hierarchies)
        {
            scratch.Flush();
            foreach (var (key, cell) in scratch.Pages.Cells()) entries.Add(new(target.Pages, key, cell));
        }
        Trees = [.. _hierarchies.Keys];
        _scenes.Clear();
        _hierarchies.Clear();
        var meshes = new HashSet<Mesh>();
        foreach (var entry in entries)
        {
            var batch = entry.Cell.Batch;
            Bounds = Union(Bounds, batch.Bounds ?? entry.Cell.Bounds.Box);
            if (meshes.Add(batch.Mesh)) ResidentGroups.PrepareUpload?.Invoke(batch.Mesh);
        }
        Entries = [.. entries];
        return this;
    }

    internal static BatchBounds? Union(BatchBounds? a, BatchBounds? b) => a is not { } x ? b : b is not { } y ? a :
        new(Vector3.Min(x.Min, y.Min), Vector3.Max(x.Max, y.Max));
}

/// <summary>Limits on the work <see cref="ResidentGroups.Update"/> does in one frame while it does not wait.</summary>
public sealed record ResidentBudget
{
    /// <summary>
    /// Geometry to upload ahead of a swap, in bytes per frame. A single larger page still uploads in one frame.
    /// </summary>
    public long UploadBytes { get; init; } = 4L << 20;
    /// <summary>
    /// Groups that swap together. Groups on the same pages share one repack, so a small limit repeats that work.
    /// </summary>
    public int Swaps { get; init; } = 32;
    /// <summary>Groups prepared at the same time on worker threads.</summary>
    public int Workers { get; init; } = Math.Clamp(Environment.ProcessorCount - 2, 1, 4);

    internal void Validate()
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(UploadBytes);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(Swaps);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(Workers);
    }
}

/// <summary>A group whose drawing changed, with the box around what it drew before and draws now.</summary>
public readonly record struct ResidentChange(int Group, BatchBounds Area);

/// <summary>
/// Owns the resident placements of breakable parts, and replaces all placements of a part at once in every scene
/// they are in. A replacement can be prepared on a worker thread: the old part draws until the new one is meshed,
/// packed and uploaded. Call every member on the thread that draws. See docs/visibility.md#breakable-parts.
/// </summary>
public sealed class ResidentGroups
{
    private sealed class Group(int id)
    {
        public readonly int Id = id;
        public ResidentPart? Part;
        public BatchBounds? Near;
        // At most one preparation runs per group. A newer request waits behind it, so a wall that breaks every
        // frame still shows progress.
        public Func<ResidentPart>? Next;
        public Task<ResidentPart>? Running;
        public ResidentPart? Ready;
        public bool Idle => Next == null && Running == null && Ready == null;
    }

    private readonly Dictionary<int, Group> _groups = [];
    private readonly HashSet<Group> _pending = [];
    private readonly HashSet<LodHierarchy> _hierarchies = [];
    private readonly List<ResidentChange> _changes = [], _collected = [];
    private int _next;

    // One swap at a time: its groups are already in the scenes, which draw their old pages until Show.
    private sealed class Swap
    {
        public readonly HashSet<ResidentScene> Scenes = [];
        public readonly List<ResidentChange> Changes = [];
        public (ResidentScene Scene, ResidentScene.Page Page)[] Pages = [];
        public Task<Batch>[] Packs = [];
        public readonly List<Batch> Uploads = [];
        public int Sent;
        public bool Packed => Array.TrueForAll(Packs, static t => t.IsCompleted);
    }
    private Swap? _swap;

    /// <summary>The renderer's own work on a new mesh, such as its triangle order. Set by the first GPU host.</summary>
    internal static Action<Mesh>? PrepareUpload;

    // Browser builds have one thread. Preparation then runs inside Update, one group per frame.
    private static bool Threads => !OperatingSystem.IsBrowser();

    /// <summary>Per-frame limits. Waiting updates ignore them.</summary>
    public ResidentBudget Budget
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            value.Validate();
            field = value;
        }
    } = new();

    /// <summary>Number of groups, including ones that draw nothing yet.</summary>
    public int Count => _groups.Count;

    /// <summary>Groups with a replacement that does not show yet.</summary>
    public int Pending => _pending.Count + _replaced.Keys.Count(group => !_pending.Contains(group));

    /// <summary>
    /// Groups whose drawing changed from the previous <see cref="Update"/> to the last one, such as walls that
    /// opened, in the order they changed. Later immediate replacements appear after the next update.
    /// </summary>
    public IReadOnlyList<ResidentChange> Changes => _changes;

    /// <summary>Add a part and draw it from the next append.</summary>
    public int Add(ResidentPart part)
    {
        ArgumentNullException.ThrowIfNull(part);
        part.Freeze();
        Check(part);
        var group = new Group(checked(++_next));
        _groups.Add(group.Id, group);
        Apply(group, part);
        return group.Id;
    }

    /// <summary>
    /// Add a group that draws nothing until <paramref name="prepare"/> has run on a worker. The box decides its
    /// place in the queue.
    /// </summary>
    public int Add(BatchBounds near, Func<ResidentPart> prepare)
    {
        ArgumentNullException.ThrowIfNull(prepare);
        if (!ResidentScene.Valid(near)) throw new ArgumentException("Expected finite ordered bounds.", nameof(near));
        var group = new Group(checked(++_next)) { Near = near, Next = prepare };
        _groups.Add(group.Id, group);
        _pending.Add(group);
        return group.Id;
    }

    /// <summary>
    /// Replace everything the group draws, from the next append. This costs the preparation, the repack and the
    /// upload in one frame. Use it where the old part must not show again, such as a wall that no longer stops bullets.
    /// It drops earlier replacements of the group that do not show yet.
    /// </summary>
    public void Replace(int group, ResidentPart part)
    {
        ArgumentNullException.ThrowIfNull(part);
        var target = Find(group);
        part.Freeze();
        Check(part);
        Cancel(target);
        Apply(target, part);
    }

    /// <summary>
    /// Replace everything the group draws once <paramref name="prepare"/> has run on a worker and its result is
    /// uploaded. The function must read only data that no longer changes, so copy the state of the wall first.
    /// Requesting again before that replaces a request that has not started. Return an empty part to draw nothing.
    /// </summary>
    public void Replace(int group, Func<ResidentPart> prepare)
    {
        ArgumentNullException.ThrowIfNull(prepare);
        var target = Find(group);
        target.Next = prepare;
        _pending.Add(target);
    }

    /// <summary>Remove a group with everything it draws or was about to draw, from the next append.</summary>
    public bool Remove(int group)
    {
        if (!_groups.TryGetValue(group, out var target)) return false;
        Cancel(target);
        Apply(target, null);
        _groups.Remove(group);
        return true;
    }

    /// <summary>The part a group draws now, or null before its first one shows.</summary>
    public ResidentPart? Current(int group)
    {
        // A swap in progress has already filed its parts. What shows is still the one before.
        var target = Find(group);
        return _replaced.TryGetValue(target, out var shown) ? shown : target.Part;
    }

    // The same for a group that may be gone.
    internal bool TryShown(int group, out ResidentPart? part)
    {
        part = null;
        if (!_groups.ContainsKey(group)) return false;
        part = Current(group);
        return true;
    }

    /// <summary>Whether a replacement of the group does not show yet.</summary>
    public bool IsPending(int group)
    {
        var target = Find(group);
        return !target.Idle || _replaced.ContainsKey(target);
    }

    private readonly Dictionary<Group, ResidentPart?> _replaced = [];

    /// <summary>
    /// Advance preparation, uploads and swaps. Call once per frame after setting Scene.Lighting and before appending
    /// the scenes and hierarchies that hold the parts.
    /// <para>
    /// With <paramref name="wait"/>, block until every requested replacement shows, whatever the budget. Use it
    /// wherever the picture must depend on the tick alone: captures, seeks, paused and replayed frames. Hosts draw
    /// those with a blend of 1, so a game can pass <c>blend == 1</c>.
    /// </para>
    /// </summary>
    public void Update(Scene scene, bool wait)
    {
        ArgumentNullException.ThrowIfNull(scene);
        var camera = scene.Lighting.GetValueOrDefault().EyeTime;
        var eye = new Vector3(camera.X, camera.Y, camera.Z);
        // A direct edit of a hierarchy settles the swap in progress. Do it now, before any scene is appended.
        foreach (var hierarchy in _hierarchies)
            if (hierarchy.Edited) hierarchy.Flush();
        try
        {
            if (wait) Finish();
            else Advance(eye);
        }
        finally
        {
            if (_swap is { Sent: > 0 } swap) scene.Upcoming[this] = swap.Uploads.GetRange(0, swap.Sent);
            else scene.Upcoming.Remove(this);
            _changes.Clear();
            _changes.AddRange(_collected);
            _collected.Clear();
        }
    }

    private void Finish()
    {
        Settle();
        while (_pending.Count != 0)
        {
            // Requests behind a running preparation take another round, so the newest always wins.
            foreach (var group in _pending)
                if (group is { Running: null, Next: { } prepare })
                {
                    group.Next = null;
                    group.Running = Start(prepare);
                    group.Ready = null;
                }
            if (Threads) Task.WhenAll(_pending.Where(g => g.Running != null).Select(g => g.Running!))
                .ContinueWith(static _ => { }, TaskScheduler.Default).Wait();
            Collect();
            var ready = _pending.Where(static g => g.Ready != null && g.Next == null).ToList();
            if (ready.Count == 0) continue;
            Open(ready);
            Settle();
        }
    }

    private void Advance(Vector3 eye)
    {
        Collect();
        if (_swap is { Packed: true } swap)
        {
            if (swap.Uploads.Count == 0) foreach (var pack in swap.Packs) swap.Uploads.Add(pack.Result);
            // Everything went out with an earlier frame, so nothing is left to upload on the frame that shows it.
            if (swap.Sent == swap.Uploads.Count) Settle();
            else Send(swap);
        }
        if (_pending.Count == 0) return;
        var queue = _pending.OrderBy(g => Distance(eye, ResidentPart.Union(g.Part?.Bounds ?? g.Near, g.Ready?.Bounds)))
            .ThenBy(static g => g.Id).ToList();
        if (_swap == null)
        {
            var ready = queue.Where(static g => g.Ready != null).Take(Budget.Swaps).ToList();
            if (ready.Count != 0) Open(ready);
        }
        int running = queue.Count(static g => g.Running != null);
        int workers = Threads ? Budget.Workers : 1;
        foreach (var group in queue)
        {
            if (running >= workers) break;
            // Show the last result before preparing another.
            if (group.Next is not { } prepare || group.Running != null || group.Ready != null) continue;
            group.Next = null;
            group.Running = Start(prepare);
            running++;
        }
    }

    private static Task<ResidentPart> Start(Func<ResidentPart> prepare)
    {
        ResidentPart Run() => (prepare() ?? throw new InvalidOperationException("Expected a part.")).Freeze();
        if (Threads) return Task.Run(Run);
        try { return Task.FromResult(Run()); }
        catch (Exception error) { return Task.FromException<ResidentPart>(error); }
    }

    // Take finished preparations. A failed one leaves its group as it was and surfaces here.
    private void Collect()
    {
        List<Exception>? errors = null;
        foreach (var group in _pending.ToArray())
        {
            if (group.Running is not { IsCompleted: true } task) continue;
            group.Running = null;
            try
            {
                var part = task.GetAwaiter().GetResult();
                Check(part);
                group.Ready = part;
            }
            catch (Exception error)
            {
                if (group.Idle) _pending.Remove(group);
                (errors ??= []).Add(new InvalidOperationException($"Preparing group {group.Id} failed: {error.Message}", error));
            }
        }
        if (errors != null) throw errors.Count == 1 ? errors[0] : new AggregateException(errors);
    }

    // File the new parts in the scenes, which keep drawing their old pages, and repack the pages that changed.
    private void Open(List<Group> ready)
    {
        // The order within a page must not depend on which worker finished first.
        ready.Sort(static (a, b) => a.Id.CompareTo(b.Id));
        var swap = new Swap();
        foreach (var group in ready)
        {
            foreach (var entry in group.Part?.Entries ?? []) swap.Scenes.Add(entry.Scene);
            foreach (var entry in group.Ready!.Entries) swap.Scenes.Add(entry.Scene);
        }
        foreach (var group in ready) Claim(group.Ready!);
        foreach (var scene in swap.Scenes) scene.Hold();
        foreach (var group in ready)
        {
            var part = group.Ready!;
            _replaced.Add(group, group.Part);
            if (ResidentPart.Union(group.Part?.Bounds, part.Bounds) is { } area) swap.Changes.Add(new(group.Id, area));
            File(group, part);
            group.Ready = null;
            if (group.Idle) _pending.Remove(group);
        }
        // The scenes are not touched until every pack is taken. Edits settle the swap first.
        swap.Pages = [.. swap.Scenes.SelectMany(static scene => scene.Unpacked().Select(page => (scene, page)))];
        swap.Packs = new Task<Batch>[swap.Pages.Length];
        // Levels and parts of the same objects share one copy of their instances, as they do when a scene packs them.
        var packs = new Dictionary<(object, float[]?), int>();
        for (int i = 0; i < swap.Packs.Length; i++)
        {
            var (scene, page) = swap.Pages[i];
            var lowest = page.Cells.Values.First();
            bool sameBoxes = false;
            Task<Batch>? like = null;
            if (packs.TryGetValue((lowest.Origin, lowest.Reaches), out int other) && ResidentScene.SamePlants(page, swap.Pages[other].Page, out sameBoxes))
                like = swap.Packs[other];
            else packs[(lowest.Origin, lowest.Reaches)] = i;
            Batch Pack()
            {
                var batch = scene.Pack(page, like?.GetAwaiter().GetResult().Resident, sameBoxes);
                // The renderer asks for the winding of a page. Measure it here.
                InstanceBlocks.Measure(batch);
                return batch;
            }
            swap.Packs[i] = !Threads ? Task.FromResult(Pack()) : like == null ? Task.Run(Pack) : like.ContinueWith(_ => Pack(), TaskScheduler.Default);
        }
        _swap = swap;
    }

    private void Send(Swap swap)
    {
        long left = Budget.UploadBytes;
        while (swap.Sent < swap.Uploads.Count)
        {
            var batch = swap.Uploads[swap.Sent];
            long bytes = Bytes(batch);
            // One page can exceed the whole budget. It then goes alone.
            if (bytes > left && left != Budget.UploadBytes) break;
            left -= bytes;
            swap.Sent++;
            if (left <= 0) break;
        }
    }

    private static long Bytes(in Batch batch) =>
        batch.Mesh.VertexCount * Unsafe.SizeOf<Vertex>() + batch.Mesh.IndexCount * sizeof(uint)
        + batch.Instances.LongLength * Unsafe.SizeOf<Instance>() + (batch.Data?.LongLength ?? 0) * Unsafe.SizeOf<Vector4>()
        + batch.Resident!.Blocks.LongLength * Unsafe.SizeOf<ResidentBlock>();

    /// <summary>Show the swap in progress now. Whatever it did not upload yet uploads with the next draw.</summary>
    internal void Settle()
    {
        if (_swap is not { } swap) return;
        // The cells move into the packed pages, so every worker must be done with them.
        var packs = Array.ConvertAll(swap.Packs, static pack => pack.GetAwaiter().GetResult());
        for (int i = 0; i < packs.Length; i++) swap.Pages[i].Page.Show(packs[i]);
        foreach (var scene in swap.Scenes) scene.Show();
        _collected.AddRange(swap.Changes);
        _replaced.Clear();
        _swap = null;
    }

    private void Apply(Group group, ResidentPart? part)
    {
        Settle();
        if (part != null) Claim(part);
        if (ResidentPart.Union(group.Part?.Bounds, part?.Bounds) is { } area) _collected.Add(new(group.Id, area));
        File(group, part);
    }

    private static void File(Group group, ResidentPart? part)
    {
        var old = group.Part?.Entries ?? [];
        var entries = part?.Entries ?? [];
        // Slots repeat for each replacement of a group, so page order depends on what is drawn and not on history.
        for (int i = entries.Length; i < old.Length; i++) old[i].Scene.Take(Slot(group, i));
        for (int i = 0; i < entries.Length; i++)
        {
            if (i < old.Length && old[i].Scene != entries[i].Scene) old[i].Scene.Take(Slot(group, i));
            entries[i].Scene.Put(Slot(group, i), entries[i].Key, entries[i].Cell);
        }
        group.Part = part;
        group.Near = null;
    }

    private static long Slot(Group group, int entry) => (long)group.Id << 32 | (uint)entry;

    private void Cancel(Group group)
    {
        group.Next = null;
        group.Running = null;
        group.Ready = null;
        _pending.Remove(group);
    }

    private void Claim(ResidentPart part)
    {
        foreach (var entry in part.Entries) entry.Scene.Claim(this);
        foreach (var tree in part.Trees) _hierarchies.Add(tree);
    }

    private void Check(ResidentPart part)
    {
        foreach (var entry in part.Entries)
            if (!entry.Scene.Claimable(this))
                throw new InvalidOperationException("A resident scene can hold parts of one ResidentGroups only.");
    }

    private Group Find(int group) => _groups.TryGetValue(group, out var found) ? found :
        throw new ArgumentOutOfRangeException(nameof(group), "No such group.");

    private static float Distance(Vector3 eye, BatchBounds? box) =>
        box is { } b ? Vector3.DistanceSquared(eye, Vector3.Clamp(eye, b.Min, b.Max)) : float.PositiveInfinity;
}
