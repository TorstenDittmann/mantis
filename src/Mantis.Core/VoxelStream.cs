namespace Mantis.Core;

/// <summary>One player's window of active chunks, with inclusive radii.</summary>
public readonly record struct VoxelWindow(VoxelChunk Center, int RadiusXZ, int RadiusY = 0);

/// <summary>
/// Stage a cuboid of chunks asynchronously, then publish the newest complete request on a tick.
/// Call RequestAsync, TryApply and Dispose from the world's owner thread. Sources must support
/// concurrent reads and must not access the live world.
/// </summary>
public sealed class VoxelStream : IDisposable
{
    private readonly VoxelWorld _world;
    private readonly Func<VoxelChunk, CancellationToken, ValueTask<byte[]>> _read;
    private readonly SemaphoreSlim _slots;
    private CancellationTokenSource? _cancel;
    private sealed record Window(Dictionary<VoxelChunk, byte[]?> Active, Dictionary<VoxelChunk, byte[]> Warm);
    private Task<Window>? _pending;
    private Dictionary<VoxelChunk, byte[]> _warm = [];
    public int PreloadedCount => _warm.Count;
    private bool _disposed;

    public VoxelStream(VoxelWorld world, Func<VoxelChunk, CancellationToken, ValueTask<byte[]>> read,
        int concurrency = 4)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(read);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(concurrency);
        _world = world;
        _read = read;
        _slots = new SemaphoreSlim(concurrency);
    }

    /// <summary>
    /// Request all chunks within inclusive radii, retaining overlapping residents. Replaces any
    /// pending request. Await the returned task to observe source failures or cancellation.
    /// </summary>
    public Task RequestAsync(VoxelChunk center, int radiusXZ, int radiusY = 0,
        CancellationToken cancellationToken = default) =>
        RequestWindowsAsync([new(center, radiusXZ, radiusY)], cancellationToken: cancellationToken);

    /// <summary>
    /// Stage the union of all windows in coordinate order. An optional horizontal margin keeps private
    /// base bytes ready for a future request, invisible to gameplay. Both sets together must fit Capacity.
    /// Commit with TryApply at a game-selected tick. An empty request removes all residents when applied.
    /// </summary>
    public Task RequestWindowsAsync(ReadOnlySpan<VoxelWindow> sources, int preload = 0,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentOutOfRangeException.ThrowIfNegative(preload);
        // One box is already in coordinate order and contains no duplicates.
        Dictionary<VoxelChunk, bool>? wanted = sources.Length == 1 && preload == 0 ? null : [];
        var window = new Window([], []);
        var missing = new List<VoxelChunk>();
        foreach (var (center, radiusXZ, radiusY) in sources)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(radiusXZ);
            ArgumentOutOfRangeException.ThrowIfNegative(radiusY);
            double width = 2d * (radiusXZ + (double)preload) + 1;
            if (width * width * (2d * radiusY + 1) > _world.Capacity)
                throw new ArgumentException("The requested window exceeds world capacity.");
            center.Validate();
            int reach = radiusXZ + preload;
            var min = new VoxelChunk(center.X - reach, checked(center.Y - radiusY), center.Z - reach);
            var max = new VoxelChunk(center.X + reach, checked(center.Y + radiusY), center.Z + reach);
            min.Validate();
            max.Validate();
            for (int z = min.Z; z <= max.Z; z++)
                for (int y = min.Y; y <= max.Y; y++)
                    for (int x = min.X; x <= max.X; x++)
                    {
                        var key = new VoxelChunk(x, y, z);
                        if (wanted == null)
                        {
                            Stage(key, true);
                            continue;
                        }
                        wanted[key] = Math.Abs(x - center.X) <= radiusXZ && Math.Abs(z - center.Z) <= radiusXZ
                            || wanted.GetValueOrDefault(key);
                        if (wanted.Count > _world.Capacity) throw new ArgumentException("The combined windows exceed world capacity.");
                    }
        }

        Cancel();
        if (wanted != null)
            foreach (var key in wanted.Keys.OrderBy(c => (c.Z, c.Y, c.X))) Stage(key, wanted[key]);
        _cancel = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _pending = PrepareAsync(window, missing, _cancel.Token);
        return _pending;

        void Stage(VoxelChunk key, bool active)
        {
            if (active)
            {
                window.Active.Add(key, null);
                if (_world.Contains(key)) return;
                if (_warm.TryGetValue(key, out var bytes))
                {
                    // ApplyEdits modifies a staged buffer. Preserve the old cache if validation fails.
                    window.Active[key] = (byte[])bytes.Clone();
                    return;
                }
            }
            else if (_warm.TryGetValue(key, out var cached))
            {
                window.Warm.Add(key, cached);
                return;
            }
            missing.Add(key);
        }
    }

    private async Task<Window> PrepareAsync(Window window, List<VoxelChunk> missing, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var data = await Task.WhenAll(missing.Select(chunk => ReadAsync(chunk, token))).ConfigureAwait(false);
        token.ThrowIfCancellationRequested();
        for (int i = 0; i < missing.Count; i++)
        {
            var key = missing[i];
            if (window.Active.ContainsKey(key)) window.Active[key] = data[i];
            else window.Warm.Add(key, data[i]);
        }
        return window;
    }

    private async Task<byte[]> ReadAsync(VoxelChunk chunk, CancellationToken token)
    {
        await _slots.WaitAsync(token).ConfigureAwait(false);
        try
        {
            // A slot can be released while a canceled waiter is still queued.
            token.ThrowIfCancellationRequested();
            var data = await _read(chunk, token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            if (data is not { Length: VoxelChunk.Volume })
                throw new InvalidDataException($"Expected {VoxelChunk.Volume} bytes for chunk {chunk}.");
            return (byte[])data.Clone();
        }
        finally
        {
            _slots.Release();
        }
    }

    /// <summary>
    /// Commit the latest successful request once. Local edits win over staged data. If a retained
    /// chunk was explicitly unloaded in the meantime, issue a new request to read it back.
    /// </summary>
    public bool TryApply()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_pending is not { IsCompletedSuccessfully: true } || _cancel!.IsCancellationRequested)
            return false;
        var (window, warm) = _pending.Result;
        _pending = null;
        _cancel.Dispose();
        _cancel = null;
        foreach (var (chunk, data) in window)
            if (data is null && !_world.Contains(chunk)) return false;

        // Reads stage private base bytes only. Apply the latest edits on the owner thread,
        // validating the entire window before an incompatible source can evict any residents.
        if (_world.EditCount != 0)
            foreach (var (chunk, data) in window)
                if (data is not null && !_world.Contains(chunk)) _world.ApplyEdits(chunk, data);
        foreach (var chunk in _world.Chunks.Where(k => !window.ContainsKey(k)).ToArray())
            _world.Unload(chunk);
        foreach (var (chunk, data) in window)
            if (data is not null && !_world.Contains(chunk)) _world.Publish(chunk, data);
        _warm = warm;
        return true;
    }

    public void Cancel()
    {
        if (_cancel is null) return;
        var stop = _cancel;
        var task = _pending!;
        _cancel = null;
        _pending = null;
        stop.Cancel();
        // A source may still hold registrations or be finishing a non-cancelable I/O operation.
        _ = task.ContinueWith(t =>
        {
            _ = t.Exception;
            stop.Dispose();
        }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
    }

    public void Dispose()
    {
        _disposed = true;
        _warm.Clear();
        Cancel();
    }
}
