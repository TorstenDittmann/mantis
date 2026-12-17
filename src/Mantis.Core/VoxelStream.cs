namespace Mantis.Core;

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
    private Task<Dictionary<VoxelChunk, byte[]?>>? _pending;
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
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentOutOfRangeException.ThrowIfNegative(radiusXZ);
        ArgumentOutOfRangeException.ThrowIfNegative(radiusY);
        double width = 2d * radiusXZ + 1;
        if (width * width * (2d * radiusY + 1) > _world.Capacity)
            throw new ArgumentException("The requested window exceeds world capacity.");
        center.Validate();
        var min = new VoxelChunk(center.X - radiusXZ, checked(center.Y - radiusY), center.Z - radiusXZ);
        var max = new VoxelChunk(center.X + radiusXZ, checked(center.Y + radiusY), center.Z + radiusXZ);
        min.Validate();
        max.Validate();

        Cancel();
        var window = new Dictionary<VoxelChunk, byte[]?>();
        var missing = new List<VoxelChunk>();
        for (int z = min.Z; z <= max.Z; z++)
            for (int y = min.Y; y <= max.Y; y++)
                for (int x = min.X; x <= max.X; x++)
                {
                    var key = new VoxelChunk(x, y, z);
                    window.Add(key, null);
                    if (!_world.Contains(key)) missing.Add(key);
                }
        _cancel = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _pending = PrepareAsync(window, missing, _cancel.Token);
        return _pending;
    }

    private async Task<Dictionary<VoxelChunk, byte[]?>> PrepareAsync(
        Dictionary<VoxelChunk, byte[]?> window, List<VoxelChunk> missing, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var data = await Task.WhenAll(missing.Select(chunk => ReadAsync(chunk, token))).ConfigureAwait(false);
        token.ThrowIfCancellationRequested();
        // Publish in coordinate order, independent of I/O completion order.
        for (int i = 0; i < missing.Count; i++) window[missing[i]] = data[i];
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
        var window = _pending.Result;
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
        Cancel();
    }
}
