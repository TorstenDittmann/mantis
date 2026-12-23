using System.Runtime.CompilerServices;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    /// <summary>
    /// Extra GPU bytes to keep between appearances of immutable geometry and material images.
    /// Zero (default) releases unused uploads on the next draw. The limit excludes active
    /// resources, in-flight commands, staging and driver padding. Each entry costs at least 256 bytes.
    /// The cache does not keep a source array or image alive. An upload goes some time after its source was collected.
    /// </summary>
    public long UploadCacheLimit { get; set; }

    /// <summary>Inactive bytes charged against UploadCacheLimit after the last draw.</summary>
    public long UploadCacheBytes { get; private set; }

    /// <summary>Previously inactive buffers and textures reused by the last draw.</summary>
    public int UploadCacheHits { get; private set; }

    /// <summary>
    /// Request the static geometry and 2D material images of upcoming batches on the next draw.
    /// Call during loading. These batches count as active uploads for that draw only. They never
    /// enter visibility, history or render passes. Set UploadCacheLimit to keep them between draws.
    /// </summary>
    public void Preload(IEnumerable<Batch> batches)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        (_preload ??= []).AddRange(batches);
    }

    private List<Batch>? _preload;
    private record struct GeometryUpload(nint Handle, ulong Revision, int Bytes, GeometryForm Form = default)
    {
        /// <summary>The last upload that used the buffer. See <see cref="FirstUse"/>.</summary>
        public ulong Used;
    }

    // An idle upload holds its source weakly. A game that hands over a new array every frame, as an interface does,
    // would otherwise fill the whole budget with buffers that nothing can draw again. SweepUploads releases those.
    private readonly struct UploadKey : IEquatable<UploadKey>
    {
        private readonly object _source;
        private readonly bool _weak, _srgb;
        // A key must still be found after its source has gone.
        private readonly int _hash;

        public UploadKey(object source, bool srgb = false) : this(source, srgb, false, RuntimeHelpers.GetHashCode(source)) { }
        private UploadKey(object source, bool srgb, bool weak, int hash) => (_source, _srgb, _weak, _hash) = (source, srgb, weak, hash);

        /// <summary>The array, geometry or image, or null once it was collected.</summary>
        public object? Source => _weak ? ((WeakReference)_source).Target : _source;
        public UploadKey Weakly() => _weak ? this : new(new WeakReference(_source), _srgb, true, _hash);

        public bool Equals(UploadKey other) => _hash == other._hash && _srgb == other._srgb &&
            (ReferenceEquals(_source, other._source) || Source is { } source && ReferenceEquals(source, other.Source));
        public override bool Equals(object? other) => other is UploadKey key && Equals(key);
        public override int GetHashCode() => _hash;
    }

    private readonly record struct CachedUpload(UploadKey Key, GeometryUpload Buffer, ImageTexture Texture)
    {
        public long Charge => Math.Max(256, Texture.Handle != 0 ? Texture.Bytes : Buffer.Bytes);
    }

    // Only absent resources participate in eviction. Returning to a view takes its entries
    // out of the queue before this frame's departures can evict them.
    private readonly Dictionary<UploadKey, LinkedListNode<CachedUpload>> _idle = [];
    private readonly LinkedList<CachedUpload> _ages = new();

    private bool Retain(CachedUpload upload)
    {
        if (upload.Charge > UploadCacheLimit) return false;
        upload = upload with { Key = upload.Key.Weakly() };
        _idle.Add(upload.Key, _ages.AddLast(upload));
        UploadCacheBytes += upload.Charge;
        return true;
    }

    private bool Reclaim(UploadKey key, out CachedUpload upload)
    {
        if (!_idle.Remove(key, out var node))
        {
            upload = default;
            return false;
        }
        _ages.Remove(node);
        upload = node.Value;
        UploadCacheBytes -= upload.Charge;
        return true;
    }

    private void TrimUploads(long limit)
    {
        while (UploadCacheBytes > limit && _ages.First is { } node)
        {
            Reclaim(node.Value.Key, out var upload);
            ReleaseUpload(upload);
        }
    }

    // A source can only have gone when a collection ran. Look about once a second, not after every collection.
    private void SweepUploads()
    {
        if (_idle.Count == 0 || ++_sinceSweep < 60) return;
        int collections = Collections;
        if (collections == _sweptCollections) return;
        (_sinceSweep, _sweptCollections) = (0, collections);
        for (var node = _ages.First; node != null;)
        {
            var next = node.Next;
            if (node.Value.Key.Source == null)
            {
                Reclaim(node.Value.Key, out var upload);
                ReleaseUpload(upload);
            }
            node = next;
        }
    }

    private int _sinceSweep, _sweptCollections;

    // Moves whenever the runtime collected. The browser's does not count a full collection as one of generation 0.
    private static int Collections => GC.CollectionCount(0) + GC.CollectionCount(GC.MaxGeneration);

    private void ReleaseUpload(in CachedUpload upload)
    {
        if (upload.Texture.Handle != 0) ReleaseGPUTexture(_device, upload.Texture.Handle);
        else ReleaseGPUBuffer(_device, upload.Buffer.Handle);
    }
}
