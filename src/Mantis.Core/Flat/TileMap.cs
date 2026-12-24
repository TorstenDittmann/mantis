using System.Collections.Frozen;
using System.Globalization;
using System.Numerics;

namespace Mantis.Core;

/// <summary>Named values that a level designer gave a map, layer, tile or object, kept as text.</summary>
public sealed class TileProperties(IEnumerable<KeyValuePair<string, string>>? values = null)
{
    /// <summary>No values.</summary>
    public static TileProperties None { get; } = new();
    private readonly FrozenDictionary<string, string> _values = (values ?? []).ToFrozenDictionary(StringComparer.Ordinal);

    public int Count => _values.Count;
    public IEnumerable<string> Names => _values.Keys.Order(StringComparer.Ordinal);
    public bool Has(string name) => _values.ContainsKey(name);
    /// <summary>The value as text, or the fallback when there is none.</summary>
    public string Text(string name, string fallback = "") => _values.GetValueOrDefault(name, fallback);
    /// <summary>The value as a number, or the fallback when there is none.</summary>
    public float Number(string name, float fallback = 0) => !_values.TryGetValue(name, out var text) ? fallback
        : float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value) && float.IsFinite(value) ? value
        : throw new FormatException($"Property '{name}' is not a number: '{text}'.");
    /// <summary>The value as a whole number, or the fallback when there is none.</summary>
    public int Whole(string name, int fallback = 0) => !_values.TryGetValue(name, out var text) ? fallback
        : int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int value) ? value
        : throw new FormatException($"Property '{name}' is not a whole number: '{text}'.");
    /// <summary>The value as yes or no, or the fallback when there is none.</summary>
    public bool Flag(string name, bool fallback = false) => !_values.TryGetValue(name, out var text) ? fallback
        : bool.TryParse(text, out bool value) ? value : throw new FormatException($"Property '{name}' is not true or false: '{text}'.");
    /// <summary>The value as places in the level, such as the stops of a platform. LDtk has such fields. Tiled uses paths.</summary>
    public Vector2[] Points(string name)
    {
        if (!_values.TryGetValue(name, out var text)) return [];
        return [.. text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(pair => pair.Split(',') is [var a, var b]
            && float.TryParse(a, NumberStyles.Float, CultureInfo.InvariantCulture, out float x) && float.TryParse(b, NumberStyles.Float, CultureInfo.InvariantCulture, out float y)
            ? new Vector2(x, y) : throw new FormatException($"Property '{name}' is not a list of places: '{text}'."))];
    }
}

/// <summary>One picture of an animated tile: a tile of the same set and how long it shows.</summary>
public readonly record struct TileFrame(int Tile, int Milliseconds);

/// <summary>
/// The tiles of one image without the image itself, so a headless run can use it: size, shapes, animations, names and
/// properties. <see cref="First"/> says where its tiles start among all tiles of a map.
/// </summary>
public sealed class TileSet
{
    private readonly TileShape?[] _shapes;
    private readonly Dictionary<int, TileFrame[]> _animations = [];
    private readonly Dictionary<int, TileProperties> _properties = [];
    private readonly Dictionary<int, string> _classes = [];

    public TileSet(string name, int count, int tileWidth, int tileHeight, int first = 0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tileWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tileHeight);
        ArgumentOutOfRangeException.ThrowIfNegative(first);
        ArgumentOutOfRangeException.ThrowIfGreaterThan((long)first + count, Tile.MaxId);
        (Name, Count, TileWidth, TileHeight, First) = (name, count, tileWidth, tileHeight, first);
        _shapes = new TileShape?[count];
    }

    public string Name { get; }
    public int Count { get; }
    /// <summary>The id of this set's first tile in a <see cref="Tile"/>.</summary>
    public int First { get; }
    public int TileWidth { get; }
    public int TileHeight { get; }
    /// <summary>How many pixels the tiles are drawn away from their cells.</summary>
    public Vector2 Offset { get; set; }
    public TileProperties Properties { get; set; } = TileProperties.None;
    /// <summary>Rules for automatic edges that came with the set, by name.</summary>
    public Dictionary<string, AutoTile> Edges { get; } = new(StringComparer.Ordinal);

    public bool Contains(int id) => id >= First && id < First + Count;

    /// <summary>What of a tile is solid, by its index in this set. Null is nothing.</summary>
    public TileShape? this[int index]
    {
        get => _shapes[Checked(index)];
        set => _shapes[Checked(index)] = value;
    }

    /// <summary>Set one shape for several tiles.</summary>
    public void SetShape(TileShape? shape, params ReadOnlySpan<int> indices)
    {
        foreach (int index in indices) this[index] = shape;
    }

    /// <summary>The pictures of an animated tile, or nothing for a still one.</summary>
    public ReadOnlySpan<TileFrame> Animation(int index) => _animations.GetValueOrDefault(Checked(index));

    public void SetAnimation(int index, params TileFrame[] frames)
    {
        Checked(index);
        ArgumentNullException.ThrowIfNull(frames);
        foreach (var frame in frames)
        {
            Checked(frame.Tile);
            if (frame.Milliseconds is < 1 or > 600_000) throw new ArgumentOutOfRangeException(nameof(frames), "A picture shows for 1 to 600,000 ms.");
        }
        if (frames.Length == 0) _animations.Remove(index);
        else _animations[index] = [.. frames];
    }

    /// <summary>The tile that shows at a time in ticks. All copies of a tile are in step.</summary>
    public int ShownAt(int index, double ticks)
    {
        if (!_animations.TryGetValue(index, out var frames)) return index;
        long total = 0;
        foreach (var frame in frames) total += frame.Milliseconds;
        long at = (long)Math.Floor(ticks * 50 / 3 + 1e-6) % total;
        if (at < 0) at += total;
        foreach (var frame in frames)
            if ((at -= frame.Milliseconds) < 0) return frame.Tile;
        return index;
    }

    public TileProperties PropertiesOf(int index) => _properties.GetValueOrDefault(Checked(index), TileProperties.None);
    public void SetProperties(int index, TileProperties properties) => _properties[Checked(index)] = properties;
    /// <summary>The class or tags a designer gave a tile, or an empty text.</summary>
    public string ClassOf(int index) => _classes.GetValueOrDefault(Checked(index), "");
    public void SetClass(int index, string name) => _classes[Checked(index)] = name;

    private int Checked(int index) => (uint)index < (uint)Count ? index
        : throw new ArgumentOutOfRangeException(nameof(index), $"Tile set '{Name}' has tiles 0 to {Count - 1}, not {index}.");
}

/// <summary>What the layers of a map share. Positions are in pixels with Y down.</summary>
public abstract class MapLayer
{
    private protected MapLayer(string name) => Name = name;

    public string Name { get; }
    public Vector2 Offset { get; set; }
    /// <summary>How far the layer moves with the camera: 1 with the world, less behind it, 0 fixed to the screen.</summary>
    public Vector2 Parallax { get; set; } = Vector2.One;
    /// <summary>Display color and opacity that multiply the layer.</summary>
    public Vector4 Tint { get; set; } = Vector4.One;
    public bool Visible { get; set; } = true;
    public string Class { get; set; } = "";
    public TileProperties Properties { get; set; } = TileProperties.None;
}

/// <summary>A picture behind or between the tiles, such as a sky.</summary>
public sealed class PictureLayer(string name, string source, int width, int height) : MapLayer(name)
{
    /// <summary>The image as the map names it.</summary>
    public string Source { get; } = source;
    public int Width { get; } = width;
    public int Height { get; } = height;
    public bool RepeatX { get; set; }
    public bool RepeatY { get; set; }
}

/// <summary>Points, areas and paths a designer placed, such as doors and enemies.</summary>
public sealed class ObjectLayer(string name, IReadOnlyList<MapObject> objects) : MapLayer(name)
{
    public IReadOnlyList<MapObject> Objects { get; } = objects;
}

public enum MapObjectKind { Rectangle, Point, Ellipse, Polygon, Path, Tile }

/// <summary>One placed object. Position is the top left corner before it is turned around that corner.</summary>
public sealed record MapObject(string Id, string Name, string Class, MapObjectKind Kind, Vector2 Position, Vector2 Size)
{
    /// <summary>Clockwise turn on screen in degrees.</summary>
    public float Degrees { get; init; }
    /// <summary>The corners of a polygon or path, from <see cref="Position"/>.</summary>
    public IReadOnlyList<Vector2> Points { get; init; } = [];
    /// <summary>The tile that shows it, or an empty one.</summary>
    public Tile Tile { get; init; } = Tile.Empty;
    public bool Visible { get; init; } = true;
    public TileProperties Properties { get; init; } = TileProperties.None;
    public Vector2 Center => Position + Rotation2D.FromDegrees(Degrees).Apply(Size / 2);
}

/// <summary>
/// A grid of tiles. Cells count from <see cref="Left"/> and <see cref="Top"/>, which are negative for maps that grew to
/// the left or up. Reading outside gives an empty tile.
/// </summary>
public sealed class TileLayer : MapLayer
{
    private readonly int[] _cells;

    public TileLayer(string name, int width, int height, float tileWidth, float tileHeight, int left = 0, int top = 0) : base(name)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        if ((long)width * height > 1 << 26) throw new ArgumentOutOfRangeException(nameof(width), "A layer has at most 67 million cells.");
        if (!(tileWidth > 0 && tileHeight > 0 && float.IsFinite(tileWidth + tileHeight))) throw new ArgumentOutOfRangeException(nameof(tileWidth));
        (Width, Height, TileWidth, TileHeight, Left, Top) = (width, height, tileWidth, tileHeight, left, top);
        _cells = new int[width * height];
    }

    public int Width { get; }
    public int Height { get; }
    public int Left { get; }
    public int Top { get; }
    public float TileWidth { get; }
    public float TileHeight { get; }
    /// <summary>Numbers a designer painted per cell in place of tiles, row by row, or null. LDtk calls them an IntGrid.</summary>
    public int[]? Values { get; init; }
    /// <summary>Goes up with every change.</summary>
    public ulong Revision { get; private set; }

    public bool Contains(int x, int y) => (uint)(x - Left) < (uint)Width && (uint)(y - Top) < (uint)Height;

    public Tile this[int x, int y]
    {
        get => Contains(x, y) ? Tile.Unpack(_cells[(y - Top) * Width + x - Left]) : Tile.Empty;
        set
        {
            if (!Contains(x, y)) throw new ArgumentOutOfRangeException(nameof(x), $"Cell ({x}, {y}) lies outside layer '{Name}'.");
            ref int cell = ref _cells[(y - Top) * Width + x - Left];
            if (cell == value.Packed) return;
            cell = value.Packed;
            Revision++;
        }
    }

    /// <summary>The painted number of a cell, or 0 outside and without <see cref="Values"/>.</summary>
    public int Value(int x, int y) => Values != null && Contains(x, y) ? Values[(y - Top) * Width + x - Left] : 0;

    /// <summary>The cell at a position in the layer.</summary>
    public (int X, int Y) CellAt(Vector2 position) =>
        ((int)MathF.Floor((position.X - Offset.X) / TileWidth), (int)MathF.Floor((position.Y - Offset.Y) / TileHeight));

    /// <summary>The top left corner of a cell.</summary>
    public Vector2 PositionOf(int x, int y) => new(x * TileWidth + Offset.X, y * TileHeight + Offset.Y);

    internal ReadOnlySpan<int> Cells => _cells;

    /// <summary>Every cell for a checkpoint, in rows from the top left.</summary>
    public int[] Capture() => [.. _cells];

    /// <summary>Return to captured cells.</summary>
    public void Restore(ReadOnlySpan<int> cells)
    {
        if (cells.Length != _cells.Length) throw new ArgumentException($"Expected {_cells.Length} cells.", nameof(cells));
        if (cells.SequenceEqual(_cells)) return;
        cells.CopyTo(_cells);
        Revision++;
    }
}

/// <summary>
/// A level made of tiles: its tile sets, its layers from back to front and the objects placed in it. Coordinates are
/// pixels with Y down, as in the editors. Read one with Assets.Map or build it in code.
/// </summary>
public sealed class TileMap
{
    public TileMap(string name, int width, int height, int tileWidth, int tileHeight,
        IReadOnlyList<TileSet> sets, IReadOnlyList<MapLayer> layers)
    {
        ArgumentNullException.ThrowIfNull(sets);
        ArgumentNullException.ThrowIfNull(layers);
        for (int i = 1; i < sets.Count; i++)
            if (sets[i].First < sets[i - 1].First + sets[i - 1].Count) throw new ArgumentException("Tile sets must be in order and must not share ids.", nameof(sets));
        (Name, Width, Height, TileWidth, TileHeight, Sets, Layers) = (name, width, height, tileWidth, tileHeight, sets, layers);
    }

    public string Name { get; }
    /// <summary>Size in cells.</summary>
    public int Width { get; }
    public int Height { get; }
    public int TileWidth { get; }
    public int TileHeight { get; }
    public Vector2 PixelSize => new(Width * TileWidth, Height * TileHeight);
    /// <summary>Where the level lies in its world, for editors that place levels next to each other.</summary>
    public Vector2 WorldPosition { get; init; }
    /// <summary>The color behind the layers, or null.</summary>
    public Vector4? Background { get; init; }
    public IReadOnlyList<TileSet> Sets { get; }
    /// <summary>From back to front.</summary>
    public IReadOnlyList<MapLayer> Layers { get; }
    public TileProperties Properties { get; init; } = TileProperties.None;

    /// <summary>The same map with cells of its own, for a level that a game changes. Tile sets and objects are shared.</summary>
    public TileMap Copy() => new(Name, Width, Height, TileWidth, TileHeight, Sets, [.. Layers.Select(layer =>
    {
        MapLayer copy;
        if (layer is TileLayer tiles)
        {
            var cells = new TileLayer(tiles.Name, tiles.Width, tiles.Height, tiles.TileWidth, tiles.TileHeight, tiles.Left, tiles.Top) { Values = tiles.Values };
            cells.Restore(tiles.Cells);
            copy = cells;
        }
        else if (layer is PictureLayer picture)
            copy = new PictureLayer(picture.Name, picture.Source, picture.Width, picture.Height) { RepeatX = picture.RepeatX, RepeatY = picture.RepeatY };
        else copy = new ObjectLayer(layer.Name, ((ObjectLayer)layer).Objects);
        (copy.Offset, copy.Parallax, copy.Tint, copy.Visible, copy.Class, copy.Properties) =
            (layer.Offset, layer.Parallax, layer.Tint, layer.Visible, layer.Class, layer.Properties);
        return copy;
    })]) { WorldPosition = WorldPosition, Background = Background, Properties = Properties };

    /// <summary>The objects of every object layer.</summary>
    public IEnumerable<MapObject> Objects => Layers.OfType<ObjectLayer>().SelectMany(l => l.Objects);

    /// <summary>A tile layer by its name.</summary>
    public MapLayer Layer(string name) => Layers.FirstOrDefault(l => l.Name == name)
        ?? throw new KeyNotFoundException($"Map '{Name}' has no layer '{name}'. It has: {string.Join(", ", Layers.Select(l => l.Name))}.");

    /// <summary>The first tile layer with a name.</summary>
    public TileLayer Tiles(string layer) => Layers.OfType<TileLayer>().FirstOrDefault(l => l.Name == layer)
        ?? throw new KeyNotFoundException($"Map '{Name}' has no tile layer '{layer}'. It has: {string.Join(", ", Layers.OfType<TileLayer>().Select(l => l.Name))}.");

    /// <summary>The only object with this name.</summary>
    public MapObject Object(string name)
    {
        var found = Objects.Where(o => o.Name == name).Take(2).ToArray();
        return found.Length == 1 ? found[0]
            : throw new KeyNotFoundException($"Map '{Name}' has {(found.Length == 0 ? "no object" : "several objects")} named '{name}'.");
    }

    /// <summary>The objects of a class, such as "enemy".</summary>
    public IEnumerable<MapObject> ObjectsOf(string type) => Objects.Where(o => o.Class == type);

    /// <summary>The set a tile belongs to, or null.</summary>
    public TileSet? SetOf(int id)
    {
        foreach (var set in Sets)
            if (set.Contains(id)) return set;
        return null;
    }

    /// <summary>What of a tile is solid, mirrored like the tile, or null.</summary>
    public TileShape? ShapeOf(Tile tile) =>
        tile.IsEmpty || SetOf(tile.Id) is not { } set ? null : set[tile.Id - set.First]?.Flipped(tile.Flip);

    /// <summary>
    /// The solid parts of one or more layers with the same grid, as <see cref="World2D.AddTiles"/> takes them. The first
    /// layer with a solid tile in a cell decides. It follows later changes of the layers.
    /// </summary>
    public TileCollider Collider(params TileLayer[] layers)
    {
        ArgumentNullException.ThrowIfNull(layers);
        return new(layers, (layer, x, y) => ShapeOf(layer[x, y]));
    }
}
