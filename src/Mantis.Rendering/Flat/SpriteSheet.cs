using System.Numerics;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>One picture of a sheet: its texels, and where they lie in the untrimmed picture.</summary>
public readonly record struct SpritePicture(ImageRegion Source, int OffsetX = 0, int OffsetY = 0);

/// <summary>A named rectangle in the pictures of a sheet, such as a hit box, with an optional point.</summary>
public readonly record struct SpriteSlice(ImageRegion Area, Vector2? Pivot = null);

/// <summary>Pictures of one size in one image, with the clips that play them. Read one with Assets.Sheet or build it in code.</summary>
public sealed class SpriteSheet
{
    private readonly SpritePicture[] _pictures;

    public SpriteSheet(Atlas image, int width, int height, IEnumerable<SpritePicture> pictures, IEnumerable<SpriteClip>? clips = null)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentNullException.ThrowIfNull(pictures);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        _pictures = [.. pictures];
        if (_pictures.Length == 0) throw new ArgumentException("Expected at least one picture.", nameof(pictures));
        foreach (var picture in _pictures) picture.Source.Check(image.Width, image.Height);
        (Image, Width, Height) = (image, width, height);
        Clips = (clips ?? []).ToDictionary(c => c.Name, StringComparer.Ordinal);
        foreach (var clip in Clips.Values)
            foreach (var frame in clip.Frames)
                if (frame.Picture >= _pictures.Length) throw new ArgumentException($"Clip '{clip.Name}' shows picture {frame.Picture} of {_pictures.Length}.", nameof(clips));
        Pivot = new(width / 2, height);
    }

    /// <summary>A sheet from an image that is a grid of pictures, counted in rows from the top left.</summary>
    public static SpriteSheet Grid(Atlas image, int width, int height, IEnumerable<SpriteClip>? clips = null)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        var pictures = new List<SpritePicture>();
        for (int y = 0; y + height <= image.Height; y += height)
            for (int x = 0; x + width <= image.Width; x += width) pictures.Add(new(new(x, y, width, height)));
        return new(image, width, height, pictures, clips);
    }

    public Atlas Image { get; }
    /// <summary>The size of a whole picture.</summary>
    public int Width { get; }
    public int Height { get; }
    public ReadOnlySpan<SpritePicture> Pictures => _pictures;
    public IReadOnlyDictionary<string, SpriteClip> Clips { get; }
    public Dictionary<string, SpriteSlice> Slices { get; } = new(StringComparer.Ordinal);
    /// <summary>
    /// The point of a picture that goes where the sprite is drawn, from its top left corner. The middle of the bottom edge by
    /// default, or the pivot of an Aseprite slice named "pivot".
    /// </summary>
    public Vector2 Pivot { get; set; }

    /// <summary>A player for the clips of this sheet.</summary>
    public SpritePlayer Player(string? clip = null)
    {
        var player = new SpritePlayer(Clips);
        if (clip != null) player.Play(clip);
        return player;
    }
}

/// <summary>The images of a <see cref="TileMap"/>: one rectangle of texels for every tile, and the pictures between its layers.</summary>
public sealed class TileArt
{
    /// <summary>Where a tile's texels are.</summary>
    public readonly record struct Cell(Atlas? Image, ImageRegion Source)
    {
        internal Vector2 Offset { get; init; }
    }

    private readonly Cell[][] _cells;

    /// <param name="map">The map to draw.</param>
    /// <param name="cells">For each of its tile sets one entry per tile.</param>
    /// <param name="pictures">The images of its picture layers by their source.</param>
    public TileArt(TileMap map, IReadOnlyList<IReadOnlyList<Cell>> cells, IReadOnlyDictionary<string, Atlas>? pictures = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(cells);
        if (cells.Count != map.Sets.Count) throw new ArgumentException($"Expected images for {map.Sets.Count} tile sets.", nameof(cells));
        _cells = new Cell[cells.Count][];
        for (int i = 0; i < _cells.Length; i++)
        {
            if (cells[i].Count != map.Sets[i].Count) throw new ArgumentException($"Tile set '{map.Sets[i].Name}' has {map.Sets[i].Count} tiles, not {cells[i].Count}.", nameof(cells));
            _cells[i] = [.. cells[i]];
            foreach (var cell in _cells[i])
                if (cell.Image != null) cell.Source.Check(cell.Image.Width, cell.Image.Height);
        }
        Map = map;
        Pictures = pictures ?? new Dictionary<string, Atlas>();
        foreach (var layer in map.Layers.OfType<PictureLayer>())
            if (layer.Source != "" && !Pictures.ContainsKey(layer.Source)) throw new ArgumentException($"Layer '{layer.Name}' needs the image '{layer.Source}'.", nameof(pictures));
    }

    /// <summary>Images that are plain grids: one for each tile set, with its tiles in rows from the top left.</summary>
    public TileArt(TileMap map, params Atlas[] images) : this(map, Grids(map, images)) { }

    private static Cell[][] Grids(TileMap map, Atlas[] images)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(images);
        if (images.Length != map.Sets.Count) throw new ArgumentException($"Expected {map.Sets.Count} images.", nameof(images));
        return [.. map.Sets.Select((set, i) => Enumerable.Range(0, set.Count).Select(t =>
        {
            int columns = Math.Max(1, images[i].Width / set.TileWidth);
            return new Cell(images[i], new(t % columns * set.TileWidth, t / columns * set.TileHeight, set.TileWidth, set.TileHeight));
        }).ToArray())];
    }

    public TileMap Map { get; }
    public IReadOnlyDictionary<string, Atlas> Pictures { get; }

    /// <summary>The same images with a map of its own cells. See <see cref="TileMap.Copy"/>.</summary>
    public TileArt Copy() => new(Map.Copy(), _cells, Pictures);

    /// <summary>What a tile shows at a time in ticks.</summary>
    public Cell At(Tile tile, double ticks)
    {
        if (tile.IsEmpty) return default;
        for (int i = 0; i < _cells.Length; i++)
        {
            var set = Map.Sets[i];
            if (set.Contains(tile.Id)) return _cells[i][set.ShownAt(tile.Id - set.First, ticks)] with { Offset = set.Offset };
        }
        return default;
    }
}
