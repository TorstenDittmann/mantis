using System.Buffers.Binary;
using System.Globalization;
using System.IO.Compression;
using System.Numerics;
using System.Text.Json;
using System.Xml;
using Mantis.Core;
using Mantis.Rendering;

namespace Mantis.Game;

// Tiled's maps and tile sets. The XML and the JSON files say the same in two ways, so both become the same nodes first.
internal static class TiledFile
{
    private sealed class Node(string name)
    {
        public readonly string Name = name;
        public readonly Dictionary<string, string> Values = new(StringComparer.Ordinal);
        public readonly List<Node> Nodes = [];
        public string Text = "";

        public Node? this[string name] => Nodes.Find(n => n.Name == name);
        public IEnumerable<Node> All(string name) => Nodes.Where(n => n.Name == name);
        public bool Has(string name) => Values.ContainsKey(name);
        public string String(string name, string fallback = "") => Values.GetValueOrDefault(name, fallback);
        public float Number(string name, float fallback = 0) => !Values.TryGetValue(name, out var text) ? fallback
            : float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value) && float.IsFinite(value) ? value
            : throw new InvalidDataException($"'{name}' of a {Name} is not a number: '{text}'.");
        public int Int(string name, int fallback = 0) => !Values.TryGetValue(name, out var text) ? fallback
            : long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long value) ? unchecked((int)value)
            : (int)Number(name);
        public bool Flag(string name, bool fallback = false) => !Values.TryGetValue(name, out var text) ? fallback : text is "1" or "true";
        /// <summary>Since 1.9 a class goes by either name, depending on the version.</summary>
        public string Class => Has("class") ? String("class") : String("type");
    }

    private static Node Open(string path, MapFile.Files files, string root)
    {
        using var stream = files.Open(path);
        try
        {
            int first = stream.ReadByte();
            while (first is ' ' or '\n' or '\r' or '\t' or 0xEF or 0xBB or 0xBF) first = stream.ReadByte();
            stream.Position = 0;
            var node = first == '{' ? ReadJson(stream, root) : ReadXml(stream);
            return node.Name == root ? node : throw new InvalidDataException($"'{path}' holds a {node.Name}, not a {root}.");
        }
        catch (Exception e) when (e is XmlException or JsonException) { throw new InvalidDataException($"'{path}' is damaged. {e.Message}"); }
    }

    private static Node ReadXml(Stream stream)
    {
        using var reader = XmlReader.Create(stream, new() { IgnoreComments = true, IgnoreWhitespace = true, DtdProcessing = DtdProcessing.Ignore, XmlResolver = null });
        var open = new Stack<Node>();
        Node? root = null;
        while (reader.Read())
            switch (reader.NodeType)
            {
                case XmlNodeType.Element:
                    var node = new Node(reader.LocalName);
                    bool empty = reader.IsEmptyElement;
                    while (reader.MoveToNextAttribute()) node.Values[reader.LocalName] = reader.Value;
                    if (open.Count > 64) throw new InvalidDataException("The file nests too deeply.");
                    if (open.TryPeek(out var parent)) parent.Nodes.Add(node);
                    root ??= node;
                    if (!empty) open.Push(node);
                    break;
                case XmlNodeType.Text or XmlNodeType.CDATA:
                    open.Peek().Text += reader.Value;
                    break;
                case XmlNodeType.EndElement:
                    open.Pop();
                    break;
            }
        return root ?? throw new InvalidDataException("The file is empty.");
    }

    private static Node ReadJson(Stream stream, string root)
    {
        using var doc = JsonDocument.Parse(stream);
        string type = doc.RootElement.TryGetProperty("type", out var named) ? named.GetString() ?? "" : root;
        return FromJson(type, doc.RootElement);
    }

    // The names that lists have in the XML.
    private static Node FromJson(string name, JsonElement value)
    {
        var node = new Node(name);
        foreach (var p in value.EnumerateObject())
        {
            var v = p.Value;
            switch (p.Name, v.ValueKind)
            {
                case ("layers", JsonValueKind.Array):
                    foreach (var layer in v.EnumerateArray())
                        node.Nodes.Add(FromJson(layer.GetProperty("type").GetString() switch { "tilelayer" => "layer", "objectgroup" => "objectgroup", "imagelayer" => "imagelayer", "group" => "group", var other => other ?? "" }, layer));
                    break;
                case ("data", JsonValueKind.Array):
                {
                    var data = new Node("data") { Text = string.Join(',', v.EnumerateArray().Select(e => e.GetRawText())) };
                    data.Values["encoding"] = "csv";
                    node.Nodes.Add(data);
                    break;
                }
                case ("data", JsonValueKind.String) when name == "layer":
                    node.Nodes.Add(Packed(new("data") { Text = v.GetString()! }, value));
                    break;
                case ("chunks", JsonValueKind.Array):
                {
                    var data = Packed(new("data"), value);
                    foreach (var chunk in v.EnumerateArray())
                    {
                        var part = FromJson("chunk", chunk);
                        if (chunk.GetProperty("data") is { ValueKind: JsonValueKind.String } text) part.Text = text.GetString()!;
                        else part.Text = part["data"]!.Text;
                        data.Nodes.Add(part);
                    }
                    if (!data.Has("encoding")) data.Values["encoding"] = "csv";
                    node.Nodes.Add(data);
                    break;
                }
                case ("properties", JsonValueKind.Array):
                {
                    var list = new Node("properties");
                    foreach (var property in v.EnumerateArray())
                    {
                        var entry = new Node("property");
                        entry.Values["name"] = property.GetProperty("name").GetString() ?? "";
                        entry.Values["value"] = Scalar(property.GetProperty("value"));
                        list.Nodes.Add(entry);
                    }
                    node.Nodes.Add(list);
                    break;
                }
                case ("polygon" or "polyline", JsonValueKind.Array):
                {
                    var shape = new Node(p.Name);
                    shape.Values["points"] = string.Join(' ', v.EnumerateArray().Select(q => $"{q.GetProperty("x").GetRawText()},{q.GetProperty("y").GetRawText()}"));
                    node.Nodes.Add(shape);
                    break;
                }
                case ("ellipse" or "point", JsonValueKind.True):
                    node.Nodes.Add(new(p.Name));
                    break;
                case ("image", JsonValueKind.String):
                {
                    var image = new Node("image");
                    image.Values["source"] = v.GetString()!;
                    if (value.TryGetProperty("transparentcolor", out var key)) image.Values["trans"] = key.GetString()!;
                    node.Nodes.Add(image);
                    break;
                }
                case ("animation", JsonValueKind.Array):
                {
                    var animation = new Node("animation");
                    foreach (var frame in v.EnumerateArray()) animation.Nodes.Add(FromJson("frame", frame));
                    node.Nodes.Add(animation);
                    break;
                }
                case ("wangsets", JsonValueKind.Array):
                {
                    var sets = new Node("wangsets");
                    foreach (var set in v.EnumerateArray()) sets.Nodes.Add(FromJson("wangset", set));
                    node.Nodes.Add(sets);
                    break;
                }
                case ("wangid", JsonValueKind.Array):
                    node.Values["wangid"] = string.Join(',', v.EnumerateArray().Select(e => e.GetRawText()));
                    break;
                case ("tilesets" or "tiles" or "objects" or "colors" or "wangtiles", JsonValueKind.Array):
                    string child = p.Name switch { "colors" => "wangcolor", _ => p.Name[..^1] };
                    foreach (var entry in v.EnumerateArray()) node.Nodes.Add(FromJson(child, entry));
                    break;
                case (_, JsonValueKind.Object):
                    node.Nodes.Add(FromJson(p.Name, v));
                    break;
                case (_, JsonValueKind.String or JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False):
                    // "class" wins over the "type" of a layer, which only says what kind it is.
                    if (p.Name != "type" || name is "object" or "tile") node.Values[p.Name] = Scalar(v);
                    break;
            }
        }
        return node;

        static Node Packed(Node data, JsonElement layer)
        {
            if (layer.TryGetProperty("encoding", out var encoding)) data.Values["encoding"] = encoding.GetString() ?? "";
            if (layer.TryGetProperty("compression", out var compression)) data.Values["compression"] = compression.GetString() ?? "";
            return data;
        }

        static string Scalar(JsonElement v) => v.ValueKind == JsonValueKind.String ? v.GetString()! : v.GetRawText();
    }

    private sealed class Map
    {
        public required string Path;
        public required MapFile.Files Files;
        public int TileWidth, TileHeight;
        public (int X, int Y, int Width, int Height) Area;
        public readonly List<TileSet> Sets = [];
        public readonly List<string> Sources = [];
        public readonly List<IReadOnlyList<TileArt.Cell>> Cells = [];
        public readonly Dictionary<string, Atlas> Pictures = [];
        public readonly List<MapLayer> Layers = [];
    }

    public static TileArt Read(string path, MapFile.Files files)
    {
        var root = Open(path, files, "map");
        if (root.String("orientation", "orthogonal") != "orthogonal")
            throw new InvalidDataException($"'{path}' is {root.String("orientation")}. Only orthogonal maps are supported.");
        var map = new Map { Path = path, Files = files, TileWidth = root.Int("tilewidth"), TileHeight = root.Int("tileheight") };
        if (map.TileWidth <= 0 || map.TileHeight <= 0) throw new InvalidDataException($"'{path}' has no tile size.");
        foreach (var set in root.All("tileset"))
        {
            int first = set.Int("firstgid", 1) - 1;
            string source = set.String("source");
            string at = source == "" ? path : MapFile.Files.Beside(path, source);
            ReadSet(source == "" ? set : Open(at, files, "tileset"), at, first, map);
            map.Sources.Add(at);
        }
        map.Area = root.Flag("infinite") ? Chunks(root) : (0, 0, root.Int("width"), root.Int("height"));
        if (map.Area.Width <= 0 || map.Area.Height <= 0) map.Area = (0, 0, Math.Max(1, map.Area.Width), Math.Max(1, map.Area.Height));
        ReadLayers(root, map, new());
        var result = new TileMap(System.IO.Path.GetFileNameWithoutExtension(path), map.Area.Width, map.Area.Height, map.TileWidth, map.TileHeight, map.Sets, map.Layers)
        {
            Properties = Properties(root), Background = root.Has("backgroundcolor") ? MapFile.Color(root.String("backgroundcolor")) : null
        };
        return new(result, map.Cells, map.Pictures);
    }

    private static TileProperties Properties(Node node)
    {
        if (node["properties"] is not { } list) return TileProperties.None;
        // A long text stands in the element instead of the attribute. A class holds properties of its own.
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        void Add(Node properties, string prefix)
        {
            foreach (var p in properties.All("property"))
                if (p["properties"] is { } inner) Add(inner, prefix + p.String("name") + ".");
                else values[prefix + p.String("name")] = p.Has("value") ? p.String("value") : p.Text;
        }
        Add(list, "");
        return new(values);
    }

    private static uint? Key(Node image) => image.Has("trans") ? Convert.ToUInt32(image.String("trans").TrimStart('#'), 16) & 0xFFFFFF : null;

    private static void ReadSet(Node node, string path, int first, Map map)
    {
        string name = node.String("name", System.IO.Path.GetFileNameWithoutExtension(path));
        int width = node.Int("tilewidth"), height = node.Int("tileheight"), count = node.Int("tilecount"), columns = node.Int("columns");
        if (node["grid"] is { } grid && grid.String("orientation", "orthogonal") != "orthogonal") throw new InvalidDataException($"Tile set '{name}' is not orthogonal.");
        TileArt.Cell[] cells;
        if (node["image"] is { } image)
        {
            var atlas = map.Files.Image(MapFile.Files.Beside(path, image.String("source")), Key(image));
            int margin = node.Int("margin"), spacing = node.Int("spacing");
            if (width <= 0 || height <= 0) throw new InvalidDataException($"Tile set '{name}' has no tile size.");
            if (columns <= 0) columns = (atlas.Width - 2 * margin + spacing) / (width + spacing);
            if (count <= 0) count = columns * ((atlas.Height - 2 * margin + spacing) / (height + spacing));
            if (columns <= 0 || count <= 0) throw new InvalidDataException($"Tile set '{name}' has no tiles.");
            cells = new TileArt.Cell[count];
            for (int i = 0; i < count; i++)
            {
                var area = new ImageRegion(margin + i % columns * (width + spacing), margin + i / columns * (height + spacing), width, height);
                if (area.X + width <= atlas.Width && area.Y + height <= atlas.Height) cells[i] = new(atlas, area);
            }
        }
        else
        {
            // Every tile has an image of its own, and removed tiles leave holes in the numbers.
            count = node.All("tile").Select(t => t.Int("id") + 1).DefaultIfEmpty(0).Max();
            if (count is <= 0 or > 1 << 20) throw new InvalidDataException($"Tile set '{name}' has no tiles.");
            cells = new TileArt.Cell[count];
            foreach (var tile in node.All("tile"))
            {
                if (tile["image"] is not { } own) continue;
                var atlas = map.Files.Image(MapFile.Files.Beside(path, own.String("source")), Key(own));
                var area = new ImageRegion(tile.Int("x"), tile.Int("y"), tile.Int("width", atlas.Width), tile.Int("height", atlas.Height));
                if (area.X < 0 || area.Y < 0 || area.Width <= 0 || area.Height <= 0 || area.X + area.Width > atlas.Width || area.Y + area.Height > atlas.Height)
                    throw new InvalidDataException($"Tile {tile.Int("id")} of '{name}' lies outside of its image.");
                cells[tile.Int("id")] = new(atlas, area);
            }
            if (width <= 0) width = Math.Max(1, cells.Max(c => c.Source.Width));
            if (height <= 0) height = Math.Max(1, cells.Max(c => c.Source.Height));
        }
        var set = new TileSet(name, count, width, height, first) { Properties = Properties(node) };
        if (node["tileoffset"] is { } offset) set.Offset = new(offset.Number("x"), offset.Number("y"));
        foreach (var tile in node.All("tile"))
        {
            int id = tile.Int("id");
            if (!set.Contains(first + id)) throw new InvalidDataException($"Tile set '{name}' has no tile {id}.");
            var properties = Properties(tile);
            if (properties.Count > 0) set.SetProperties(id, properties);
            if (tile.Class != "") set.SetClass(id, tile.Class);
            if (tile["animation"] is { } animation)
                set.SetAnimation(id, [.. animation.All("frame").Select(f => new TileFrame(f.Int("tileid"), Math.Max(1, f.Int("duration", 100))))]);
            var source = cells[id].Source;
            var size = source.Width > 0 ? new Vector2(source.Width, source.Height) : new(width, height);
            set[id] = tile["objectgroup"] is { } shapes ? Shape(shapes, size, $"tile {id} of '{name}'") : null;
            set[id] ??= MapFile.Shape(tile.Class);
        }
        if (node["wangsets"] is { } wangs)
            foreach (var wang in wangs.All("wangset")) ReadEdges(wang, node, set);
        map.Sets.Add(set);
        map.Cells.Add(cells);
    }

    private static Vector2[] Points(Node shape) => [.. shape.String("points").Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(pair =>
        pair.Split(',') is [var a, var b] && float.TryParse(a, NumberStyles.Float, CultureInfo.InvariantCulture, out float x) && float.TryParse(b, NumberStyles.Float, CultureInfo.InvariantCulture, out float y)
            ? new Vector2(x, y) : throw new InvalidDataException($"'{pair}' is not a point."))];

    private static TileShape? Shape(Node group, Vector2 size, string what)
    {
        var pieces = new List<Vector2[]>();
        foreach (var o in group.All("object"))
        {
            var at = new Vector2(o.Number("x"), o.Number("y"));
            Vector2 whole = new(o.Number("width"), o.Number("height"));
            var turn = Rotation2D.FromDegrees(o.Number("rotation"));
            Vector2[] points;
            if ((o["polygon"] ?? o["polyline"]) is { } line) points = Points(line);
            else if (o["ellipse"] != null) points = [.. Enumerable.Range(0, 8).Select(i => (Rotation2D.FromDegrees(i * 45 + 22.5f).Apply(new(1, 0)) / 2 + new Vector2(.5f, .5f)) * whole)];
            else if (o["point"] != null || whole == default) continue;
            else points = [new(0, 0), new(whole.X, 0), whole, new(0, whole.Y)];
            var placed = points.Select(p => Vector2.Clamp((at + turn.Apply(p)) / size, Vector2.Zero, Vector2.One)).ToArray();
            string kind = o.Class.ToLowerInvariant();
            if (kind is "ledge" or "oneway" || o["polyline"] != null || Properties(o).Flag("oneway") || Properties(o).Flag("ledge"))
                return TileShape.LedgeAt(placed.Min(p => p.Y));
            try { pieces.AddRange(MapFile.Convex(placed)); }
            catch (InvalidDataException e) { throw new InvalidDataException($"{what}: {e.Message}"); }
        }
        if (pieces.Count > 16) throw new InvalidDataException($"The collision shape of {what} is too detailed.");
        return pieces.Count == 0 ? null : pieces is [{ Length: 4 } box] && box.All(p => p.X is 0 or 1 && p.Y is 0 or 1) ? TileShape.Solid : TileShape.Convex([.. pieces]);
    }

    // A terrain set names a color for the eight sides of every tile, clockwise from the top, like TileSides.
    private static void ReadEdges(Node wang, Node setNode, TileSet set)
    {
        var colors = wang.All("wangcolor").ToArray();
        var cares = wang.String("type") switch { "corner" => TileSides.Corners, "edge" => TileSides.Edges, _ => TileSides.All };
        var chance = setNode.All("tile").ToDictionary(t => t.Int("id"), t => t.Number("probability", 1));
        for (int color = 1; color <= colors.Length; color++)
        {
            var rules = new List<AutoTile.Rule>();
            foreach (var tile in wang.All("wangtile"))
            {
                var sides = tile.String("wangid").Split(',');
                // Files before 1.5 write one number.
                if (sides.Length != 8) throw new InvalidDataException($"Terrain set '{wang.String("name")}' is from an old version. Save the tile set again with Tiled 1.5 or later.");
                int open = 0;
                bool mine = false;
                for (int i = 0; i < 8; i++)
                    if (sides[i].Trim() == color.ToString(CultureInfo.InvariantCulture)) (open, mine) = (open | 1 << i, true);
                int id = tile.Int("tileid");
                if (mine) rules.Add(new((TileSides)open, set.First + id, chance.GetValueOrDefault(id, 1)));
            }
            if (rules.Count == 0) continue;
            string name = colors[color - 1].String("name");
            if (name == "" || set.Edges.ContainsKey(name)) name = colors.Length == 1 ? wang.String("name") : $"{wang.String("name")} {name}".Trim();
            set.Edges[name] = new(rules, cares);
        }
    }

    private static (int, int, int, int) Chunks(Node root)
    {
        int left = int.MaxValue, top = int.MaxValue, right = int.MinValue, bottom = int.MinValue;
        void Look(Node node)
        {
            foreach (var group in node.All("group")) Look(group);
            foreach (var layer in node.All("layer"))
                foreach (var chunk in layer["data"]?.All("chunk") ?? [])
                {
                    (left, top) = (Math.Min(left, chunk.Int("x")), Math.Min(top, chunk.Int("y")));
                    (right, bottom) = (Math.Max(right, chunk.Int("x") + chunk.Int("width")), Math.Max(bottom, chunk.Int("y") + chunk.Int("height")));
                }
        }
        Look(root);
        if (left > right) return default;
        if ((long)(right - left) * (bottom - top) > 1 << 26) throw new InvalidDataException("The map has more than 67 million cells.");
        return (left, top, right - left, bottom - top);
    }

    // What a group passes on to its layers.
    private readonly record struct Above(Vector2 Offset, Vector2 Parallax, Vector4 Tint, bool Hidden)
    {
        public Above() : this(default, Vector2.One, Vector4.One, false) { }
    }

    private static void ReadLayers(Node parent, Map map, Above above)
    {
        foreach (var node in parent.Nodes)
        {
            if (node.Name is not ("layer" or "objectgroup" or "imagelayer" or "group")) continue;
            var tint = node.Has("tintcolor") ? MapFile.Color(node.String("tintcolor")) : Vector4.One;
            tint.W *= node.Number("opacity", 1);
            var mine = new Above(above.Offset + new Vector2(node.Number("offsetx"), node.Number("offsety")),
                above.Parallax * new Vector2(node.Number("parallaxx", 1), node.Number("parallaxy", 1)), above.Tint * tint, above.Hidden || !node.Flag("visible", true));
            string name = node.String("name");
            MapLayer layer;
            if (node.Name == "group")
            {
                ReadLayers(node, map, mine);
                continue;
            }
            if (node.Name == "layer") layer = ReadTiles(node, name, map);
            else if (node.Name == "objectgroup") layer = new ObjectLayer(name, [.. node.All("object").Select(o => ReadObject(o, map))]);
            else if (node["image"] is { } image && image.String("source") != "")
            {
                string source = MapFile.Files.Beside(map.Path, image.String("source"));
                var picture = map.Pictures[source] = map.Files.Image(source, Key(image));
                layer = new PictureLayer(name, source, picture.Width, picture.Height) { RepeatX = node.Flag("repeatx"), RepeatY = node.Flag("repeaty") };
            }
            else layer = new PictureLayer(name, "", 0, 0);
            (layer.Offset, layer.Parallax, layer.Tint, layer.Visible, layer.Class, layer.Properties) =
                (mine.Offset, mine.Parallax, mine.Tint, !mine.Hidden, node.String("class"), Properties(node));
            map.Layers.Add(layer);
        }
    }

    private static TileLayer ReadTiles(Node node, string name, Map map)
    {
        var (left, top, width, height) = map.Area;
        var layer = new TileLayer(name, width, height, map.TileWidth, map.TileHeight, left, top);
        if (node["data"] is not { } data) return layer;
        string encoding = data.String("encoding"), compression = data.String("compression");
        void Fill(Node part, int x0, int y0, int columns, int rows)
        {
            uint[] cells = Cells(part, encoding, compression, checked(columns * rows), name);
            for (int i = 0; i < cells.Length; i++)
                if (cells[i] != 0) layer[x0 + i % columns, y0 + i / columns] = Tile(cells[i], map);
        }
        if (data["chunk"] == null) Fill(data, left, top, width, height);
        else
            foreach (var chunk in data.All("chunk")) Fill(chunk, chunk.Int("x"), chunk.Int("y"), chunk.Int("width"), chunk.Int("height"));
        return layer;
    }

    private static Tile Tile(uint cell, Map map)
    {
        // The highest bits mirror. The fourth turns hexagons and means nothing here.
        int id = (int)(cell & 0x0FFFFFFF) - 1;
        if (id < 0) return default;
        if (!map.Sets.Exists(s => s.Contains(id))) throw new InvalidDataException($"Tile {id + 1} belongs to none of the map's tile sets.");
        return new(id, ((cell & 0x80000000) != 0 ? TileFlip.X : 0) | ((cell & 0x40000000) != 0 ? TileFlip.Y : 0) | ((cell & 0x20000000) != 0 ? TileFlip.Diagonal : 0));
    }

    private static uint[] Cells(Node data, string encoding, string compression, int count, string layer)
    {
        uint[] cells;
        if (encoding == "") cells = [.. data.All("tile").Select(t => unchecked((uint)t.Int("gid")))];
        else if (encoding == "csv")
            cells = data.Text.AsSpan().Trim().IsEmpty ? [] : [.. data.Text.Split(',').Select(t => uint.TryParse(t, NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite, CultureInfo.InvariantCulture, out uint cell) ? cell
                : throw new InvalidDataException($"Layer '{layer}' holds '{t.Trim()}' instead of a tile."))];
        else if (encoding == "base64")
        {
            byte[] bytes;
            try { bytes = Convert.FromBase64String(data.Text.Trim()); }
            catch (FormatException) { throw new InvalidDataException($"The tiles of layer '{layer}' are damaged."); }
            if (compression != "")
            {
                using var packed = new MemoryStream(bytes);
                using Stream unpack = compression switch
                {
                    "zlib" => new ZLibStream(packed, CompressionMode.Decompress),
                    "gzip" => new GZipStream(packed, CompressionMode.Decompress),
                    _ => throw new InvalidDataException($"Layer '{layer}' uses {compression}. Choose zlib, gzip or CSV as the tile layer format of the map.")
                };
                bytes = new byte[count * 4];
                try { unpack.ReadExactly(bytes); }
                catch (EndOfStreamException) { throw new InvalidDataException($"Layer '{layer}' has too few tiles."); }
            }
            cells = new uint[bytes.Length / 4];
            for (int i = 0; i < cells.Length; i++) cells[i] = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(i * 4));
        }
        else throw new InvalidDataException($"Layer '{layer}' has the unknown encoding '{encoding}'.");
        return cells.Length == count ? cells : throw new InvalidDataException($"Layer '{layer}' has {cells.Length} tiles instead of {count}.");
    }

    private static MapObject ReadObject(Node node, Map map)
    {
        int shift = 0;
        if (node.Has("template"))
        {
            string path = MapFile.Files.Beside(map.Path, node.String("template"));
            var template = Open(path, map.Files, "template");
            if (template["object"] is not { } model) throw new InvalidDataException($"'{path}' has no object.");
            // The object only holds what differs from its template.
            foreach (var (key, value) in model.Values)
                if (key is not ("id" or "x" or "y") && node.Values.TryAdd(key, value) && key == "gid" && template["tileset"] is { } used)
                {
                    string source = MapFile.Files.Beside(path, used.String("source"));
                    int set = map.Sources.IndexOf(source);
                    if (set < 0)
                    {
                        // The map may use other tile sets or hold a copy of this one. Its tiles then follow the others.
                        set = map.Sets.Count;
                        ReadSet(Open(source, map.Files, "tileset"), source, map.Sets.Select(s => s.First + s.Count).DefaultIfEmpty(0).Max(), map);
                        map.Sources.Add(source);
                    }
                    shift = map.Sets[set].First + 1 - used.Int("firstgid", 1);
                }
            foreach (var child in model.Nodes)
                if (child.Name == "properties" && node["properties"] is { } own)
                    own.Nodes.AddRange(child.Nodes.Where(p => !own.Nodes.Exists(q => q.String("name") == p.String("name"))));
                else if (node[child.Name] == null) node.Nodes.Add(child);
        }
        var at = new Vector2(node.Number("x"), node.Number("y"));
        var size = new Vector2(node.Number("width"), node.Number("height"));
        float degrees = node.Number("rotation");
        var kind = MapObjectKind.Rectangle;
        Tile tile = default;
        Vector2[] points = [];
        if (node.Has("gid"))
        {
            (kind, tile) = (MapObjectKind.Tile, Tile(unchecked((uint)node.Int("gid") + (uint)shift), map));
            // Tiled counts these from their bottom left corner.
            at -= Rotation2D.FromDegrees(degrees).Apply(new(0, size.Y));
        }
        else if (node["polygon"] is { } polygon) (kind, points) = (MapObjectKind.Polygon, Points(polygon));
        else if (node["polyline"] is { } line) (kind, points) = (MapObjectKind.Path, Points(line));
        else if (node["ellipse"] != null) kind = MapObjectKind.Ellipse;
        else if (node["point"] != null) kind = MapObjectKind.Point;
        var properties = Properties(node);
        string type = node.Class;
        if (type == "" && !tile.IsEmpty)
        {
            // An object made from a tile takes over its class.
            var set = map.Sets.Find(s => s.Contains(tile.Id))!;
            type = set.ClassOf(tile.Id - set.First);
        }
        return new(node.String("id"), node.String("name"), type, kind, at, size)
        {
            Degrees = degrees, Points = points, Tile = tile, Visible = node.Flag("visible", true), Properties = properties
        };
    }
}
