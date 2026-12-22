namespace Mantis.Rendering;

/// <summary>A rectangle of texels in an image, from its top left corner.</summary>
public readonly record struct ImageRegion(int X, int Y, int Width, int Height)
{
    internal long Area => (long)Width * Height;

    internal ImageRegion Union(ImageRegion other)
    {
        int x = Math.Min(X, other.X), y = Math.Min(Y, other.Y);
        return new(x, y, Math.Max(X + Width, other.X + other.Width) - x, Math.Max(Y + Height, other.Y + other.Height) - y);
    }

    internal void Check(int width, int height)
    {
        if (X < 0 || Y < 0 || Width < 0 || Height < 0 || X > width - Width || Y > height - Height)
            throw new ArgumentOutOfRangeException("region", $"{this} does not fit a {width}×{height} image.");
    }

    /// <summary>
    /// The texels of the next smaller mip level that a linear downsample computes from this region. The two
    /// texels next to each side cover levels with an odd size, which do not halve exactly.
    /// </summary>
    internal ImageRegion NextLevel(int width, int height)
    {
        int w = Math.Max(1, width >> 1), h = Math.Max(1, height >> 1);
        var (x, right) = Span(X, Width, width, w);
        var (y, bottom) = Span(Y, Height, height, h);
        return new(x, y, right - x, bottom - y);

        static (int, int) Span(int start, int length, int from, int to) =>
            ((int)Math.Max(0, (long)start * to / from - 1), (int)Math.Min(to, ((long)(start + length) * to + from - 1) / from + 1));
    }
}

/// <summary>
/// Which parts of an image changed at which revision. Every host remembers the revision it uploaded, so
/// several hosts can catch up from different points.
/// </summary>
internal sealed class ImageChanges(int width, int height)
{
    private const int Limit = 16;
    private readonly List<(ulong Revision, ImageRegion Region)> _regions = [];
    private ulong _whole;

    public ulong Revision { get; private set; }

    public void Mark()
    {
        _whole = ++Revision;
        _regions.Clear();
    }

    public void Mark(ImageRegion region)
    {
        region.Check(width, height);
        if (region.Area == 0) return;
        Revision++;
        if (_regions.Count == Limit) JoinClosest();
        _regions.Add((Revision, region));
    }

    // Make room by joining the two entries whose common box adds the least. The pair keeps the newer revision,
    // so a host that has only the older change copies a little more than it has to.
    private void JoinClosest()
    {
        var (first, second, least) = (0, 1, long.MaxValue);
        for (int i = 0; i < _regions.Count; i++)
            for (int j = i + 1; j < _regions.Count; j++)
            {
                var (a, b) = (_regions[i].Region, _regions[j].Region);
                long added = a.Union(b).Area - a.Area - b.Area;
                if (added < least) (first, second, least) = (i, j, added);
            }
        _regions[second] = (_regions[second].Revision, _regions[first].Region.Union(_regions[second].Region));
        _regions.RemoveAt(first);
    }

    /// <summary>Replace the list with the regions that changed after a revision, or with the whole image.</summary>
    public void Since(ulong revision, List<ImageRegion> regions)
    {
        regions.Clear();
        if (revision >= _whole)
        {
            long area = 0;
            foreach (var (changed, region) in _regions)
                if (changed > revision) Join(regions, region);
            foreach (var region in regions) area += region.Area;
            if (area < (long)width * height) return;
            regions.Clear();
        }
        regions.Add(new(0, 0, width, height));
    }

    // Merge regions while one box around both is no larger than the two apart.
    private static void Join(List<ImageRegion> regions, ImageRegion region)
    {
        for (int i = 0; i < regions.Count; i++)
        {
            var both = regions[i].Union(region);
            if (both.Area > regions[i].Area + region.Area) continue;
            region = both;
            regions.RemoveAt(i);
            i = -1;
        }
        regions.Add(region);
    }

    /// <summary>Copy tightly packed or strided rows into the image, then mark them changed.</summary>
    public void Write(byte[] target, int texelBytes, ImageRegion region, ReadOnlySpan<byte> pixels, int stride)
    {
        region.Check(width, height);
        if (region.Area == 0) return;
        int row = region.Width * texelBytes;
        if (stride == 0) stride = row;
        if (stride < row) throw new ArgumentOutOfRangeException(nameof(stride), $"A row holds {row} bytes.");
        long needed = (long)stride * (region.Height - 1) + row;
        if (pixels.Length < needed) throw new ArgumentException($"Expected at least {needed} bytes for {region}.", nameof(pixels));
        for (int y = 0; y < region.Height; y++)
            pixels.Slice(y * stride, row).CopyTo(target.AsSpan(((region.Y + y) * width + region.X) * texelBytes));
        Mark(region);
    }
}
