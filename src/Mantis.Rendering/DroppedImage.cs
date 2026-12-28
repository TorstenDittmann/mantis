namespace Mantis.Rendering;

/// <summary>The bytes of an image that gave up its CPU copy, read again when something needs them.</summary>
internal sealed class DroppedImage(int length, Func<byte[]> reload) : GeometryCompression.IWaiting
{
    private readonly object _gate = new();
    private readonly WeakReference<byte[]> _data = new(null!);
    // Readers index the pixels through the image, so a reload stays for a moment.
    private byte[]? _held;
    public Func<byte[]> Reload = reload;

    void GeometryCompression.IWaiting.Idle()
    {
        lock (_gate) _held = null;
    }

    public byte[] Read()
    {
        lock (_gate)
        {
            if (_held is { } held) return held;
            if (!_data.TryGetTarget(out var data))
            {
                data = Reload();
                if (data?.Length != length)
                    throw new InvalidOperationException($"Reloading an image returned {data?.Length ?? 0} bytes, but the dropped copy had {length}.");
                _data.SetTarget(data);
            }
            _held = data;
            GeometryCompression.Later(this);
            return data;
        }
    }
}
