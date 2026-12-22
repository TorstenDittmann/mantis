using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    /// <summary>
    /// Extra GPU bytes to keep between appearances of immutable geometry and material images.
    /// Zero (default) releases unused uploads on the next draw. The limit excludes active
    /// resources, in-flight commands, staging and driver padding. Each entry costs at least 256 bytes.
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
    private readonly record struct GeometryUpload(nint Handle, ulong Revision, int Bytes, GeometryForm Form = default);
    private readonly record struct UploadKey(object Source, bool Srgb = false);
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
            if (upload.Texture.Handle != 0) ReleaseGPUTexture(_device, upload.Texture.Handle);
            else ReleaseGPUBuffer(_device, upload.Buffer.Handle);
        }
    }
}
