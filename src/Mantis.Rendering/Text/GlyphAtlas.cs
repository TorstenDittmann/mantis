namespace Mantis.Rendering;

public enum UiTextureFormat
{
    /// <summary>One byte per texel: a signed distance field for glyphs, 0.5 on the edge.</summary>
    Distance,
    /// <summary>Four bytes per texel: straight RGBA8, such as an icon or a portrait.</summary>
    Rgba
}

/// <summary>
/// A texture the screen interface program samples with linear filtering: a glyph page or an image.
/// Hosts upload the changed parts again whenever <see cref="Revision"/> changes.
/// </summary>
public sealed class UiTexture
{
    public int Width { get; }
    public int Height { get; }
    public UiTextureFormat Format { get; }
    public byte[] Pixels { get; }
    /// <summary>Changes whenever Pixels change. Hosts keep the uploaded copy until it does.</summary>
    public ulong Revision => Changes.Revision;
    internal ImageChanges Changes { get; }
    internal int TexelBytes => Format == UiTextureFormat.Rgba ? 4 : 1;
    /// <summary>The unit quad that every interface batch of this texture draws.</summary>
    internal Mesh Quad { get; }
    /// <summary>The render texture whose GPU copy hosts sample instead of Pixels.</summary>
    internal RenderTexture? Feed { get; private init; }

    public UiTexture(int width, int height, UiTextureFormat format, byte[]? pixels = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        if (width > 8192 || height > 8192) throw new ArgumentOutOfRangeException(nameof(width), "At most 8192 texels per side.");
        int bytes = width * height * (format == UiTextureFormat.Rgba ? 4 : 1);
        if (pixels != null && pixels.Length != bytes)
            throw new ArgumentException($"Expected {bytes} bytes for a {width}×{height} {format} texture.", nameof(pixels));
        (Width, Height, Format, Pixels) = (width, height, format, pixels ?? new byte[bytes]);
        Changes = new(width, height);
        Vertex Corner(float x, float y) => new(new(x, y, 0), Vector3Zero, System.Numerics.Vector4.One, new(x, y));
        Quad = new([Corner(0, 0), Corner(1, 0), Corner(1, 1), Corner(0, 1)], [0, 1, 2, 0, 2, 3]) { Ui = this };
    }

    private static readonly System.Numerics.Vector3 Vector3Zero = default;

    /// <summary>An RGBA image for interface panels, from an atlas or a prepared texture's first level.</summary>
    public static UiTexture FromAtlas(Atlas atlas)
    {
        ArgumentNullException.ThrowIfNull(atlas);
        return new UiTexture(atlas.Width, atlas.Height, UiTextureFormat.Rgba, atlas.Pixels);
    }

    /// <summary>
    /// What a <see cref="CameraView"/> draws into <paramref name="view"/>, for <see cref="Hud"/> and widgets. Every call
    /// returns the same texture. Tools without a GPU see opaque black.
    /// </summary>
    public static UiTexture FromView(RenderTexture view)
    {
        ArgumentNullException.ThrowIfNull(view);
        return view.Interface ??= new UiTexture(view.Width, view.Height, UiTextureFormat.Rgba, view.Image.Pixels) { Feed = view };
    }

    /// <summary>Call after changing Pixels so hosts upload them again.</summary>
    public void MarkChanged() => Changes.Mark();

    /// <summary>Call after changing Pixels inside one rectangle. Hosts upload about that area.</summary>
    public void MarkChanged(ImageRegion region) => Changes.Mark(region);

    /// <summary>
    /// Replace a rectangle of texels. Pixels holds its rows from the top in this texture's format, each
    /// stride bytes after the one before, or tightly packed when stride is zero.
    /// </summary>
    public void Update(ImageRegion region, ReadOnlySpan<byte> pixels, int stride = 0) =>
        Changes.Write(Pixels, TexelBytes, region, pixels, stride);

    /// <summary>A texture for draws that sample nothing, such as panels.</summary>
    public static UiTexture Blank { get; } = new(1, 1, UiTextureFormat.Distance, [255]);
}

/// <summary>Where a rasterized glyph lives and how it sits on the pen position, in ems with Y down.</summary>
internal readonly record struct GlyphSlot(UiTexture Page, int X, int Y, int Width, int Height,
    float Left, float Top, float Right, float Bottom)
{
    public bool Empty => Width == 0;
}

/// <summary>
/// Distance-field glyph pages filled on demand. A glyph rasterizes the first time a layout draws it,
/// so a CJK face costs only what a game shows. When the pages reach the memory budget, the page used
/// least recently is cleared and reused. Pages drawn in the current frame are never cleared.
/// Share one atlas across HUDs to share glyphs.
/// </summary>
public sealed class GlyphAtlas
{
    private sealed class Page(UiTexture texture)
    {
        public readonly UiTexture Texture = texture;
        public int ShelfY, ShelfHeight, CursorX;
        public long LastUsed;
        // The box around the glyphs added since the last upload.
        public ImageRegion? Dirty;
        public readonly List<(Font, int)> Glyphs = [];
    }

    private readonly List<Page> _pages = [];
    private readonly Dictionary<(Font Font, int Glyph), (GlyphSlot Slot, Page? Page)> _slots = [];
    private long _frame = 1;

    /// <summary>Square page size in texels.</summary>
    public int PageSize { get; }
    /// <summary>Raster size of one em in texels. Larger keeps finer detail at large sizes and costs more memory.</summary>
    public int EmSize { get; }
    /// <summary>The page bytes the atlas tries to stay within. At least one page is always allowed.</summary>
    public long BudgetBytes { get; }
    /// <summary>Glyph pages in allocation order. Hosts draw them as interface textures.</summary>
    public IReadOnlyList<UiTexture> Pages => _pages.Select(p => p.Texture).ToArray();
    public long ResidentBytes => (long)_pages.Count * PageSize * PageSize;
    /// <summary>Glyphs rasterized since the atlas was created, including ones rasterized again after eviction.</summary>
    public int Rasterized { get; private set; }
    /// <summary>Pages cleared to make room under the budget.</summary>
    public int Evictions { get; private set; }
    /// <summary>Glyphs currently resident.</summary>
    public int Count => _slots.Count;
    /// <summary>The distance in texels from the edge to either end of the stored range.</summary>
    public static int Spread => GlyphRaster.Spread;

    public GlyphAtlas(int pageSize = 1024, int emSize = 48, long budgetBytes = 16L << 20)
    {
        if (pageSize is < 64 or > 4096) throw new ArgumentOutOfRangeException(nameof(pageSize));
        if (emSize is < 8 or > 256 || emSize * 2 > pageSize) throw new ArgumentOutOfRangeException(nameof(emSize));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(budgetBytes);
        (PageSize, EmSize, BudgetBytes) = (pageSize, emSize, budgetBytes);
    }

    /// <summary>
    /// Start a frame for eviction bookkeeping. Hud.Begin calls it. Glyphs placed after this call keep
    /// their pages until the next call.
    /// </summary>
    public void NextFrame() => _frame++;

    /// <summary>Upload the new glyphs of every page that changed since the last call. Hud.AppendTo calls it.</summary>
    internal void Publish()
    {
        foreach (var page in _pages)
            if (page.Dirty is { } region)
            {
                page.Texture.MarkChanged(region);
                page.Dirty = null;
            }
    }

    internal GlyphSlot Get(Font font, int glyph)
    {
        if (_slots.TryGetValue((font, glyph), out var found))
        {
            if (found.Page != null) found.Page.LastUsed = _frame;
            return found.Slot;
        }
        var outline = font.Outline(glyph);
        float scale = (float)EmSize / font.UnitsPerEm;
        var field = GlyphRaster.Render(outline, scale);
        font.ForgetOutline(glyph);
        Rasterized++;
        if (field is not { } f)
        {
            var empty = new GlyphSlot(UiTexture.Blank, 0, 0, 0, 0, 0, 0, 0, 0);
            _slots[(font, glyph)] = (empty, null);
            return empty;
        }
        if (f.Width + 2 > PageSize || f.Height + 2 > PageSize) throw new InvalidOperationException("The glyph does not fit an atlas page.");
        var (page, x, y) = Place(f.Width + 1, f.Height + 1);
        for (int row = 0; row < f.Height; row++)
            f.Values.AsSpan(row * f.Width, f.Width).CopyTo(page.Texture.Pixels.AsSpan((y + row) * PageSize + x));
        var added = new ImageRegion(x, y, f.Width, f.Height);
        page.Dirty = page.Dirty?.Union(added) ?? added;
        page.LastUsed = _frame;
        page.Glyphs.Add((font, glyph));
        float em = EmSize;
        var slot = new GlyphSlot(page.Texture, x, y, f.Width, f.Height,
            f.Left / em, f.Top / em, (f.Left + f.Width) / em, (f.Top + f.Height) / em);
        _slots[(font, glyph)] = (slot, page);
        return slot;
    }

    private (Page Page, int X, int Y) Place(int width, int height)
    {
        foreach (var page in _pages)
            if (TryPlace(page, width, height, out int x, out int y)) return (page, x, y);
        long pageBytes = (long)PageSize * PageSize;
        if (_pages.Count == 0 || (_pages.Count + 1) * pageBytes <= BudgetBytes)
        {
            var created = new Page(new UiTexture(PageSize, PageSize, UiTextureFormat.Distance));
            _pages.Add(created);
            if (!TryPlace(created, width, height, out int x, out int y)) throw new InvalidOperationException("The glyph does not fit an atlas page.");
            return (created, x, y);
        }
        // Reuse the page drawn least recently, unless every page is in use this frame.
        var oldest = _pages.Where(p => p.LastUsed < _frame).MinBy(p => p.LastUsed);
        if (oldest == null)
        {
            var extra = new Page(new UiTexture(PageSize, PageSize, UiTextureFormat.Distance));
            _pages.Add(extra);
            TryPlace(extra, width, height, out int ex, out int ey);
            return (extra, ex, ey);
        }
        foreach (var key in oldest.Glyphs) _slots.Remove(key);
        oldest.Glyphs.Clear();
        Array.Clear(oldest.Texture.Pixels);
        (oldest.ShelfY, oldest.ShelfHeight, oldest.CursorX) = (0, 0, 0);
        oldest.Dirty = new(0, 0, PageSize, PageSize);
        Evictions++;
        TryPlace(oldest, width, height, out int ox, out int oy);
        return (oldest, ox, oy);
    }

    // Shelf packing: glyphs fill rows left to right, and a row is as tall as its tallest glyph.
    private bool TryPlace(Page page, int width, int height, out int x, out int y)
    {
        (x, y) = (0, 0);
        if (page.CursorX + width > PageSize || height > page.ShelfHeight && page.CursorX > 0 && page.ShelfHeight > 0
            && height > page.ShelfHeight * 5 / 4)
        {
            page.ShelfY += page.ShelfHeight;
            page.ShelfHeight = 0;
            page.CursorX = 0;
        }
        if (page.ShelfY + height > PageSize || width > PageSize) return false;
        (x, y) = (page.CursorX, page.ShelfY);
        page.CursorX += width;
        page.ShelfHeight = Math.Max(page.ShelfHeight, height);
        return true;
    }
}
