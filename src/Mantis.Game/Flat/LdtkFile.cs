using System.Globalization;
using System.Numerics;
using System.Text.Json;
using Mantis.Core;
using Mantis.Rendering;

namespace Mantis.Game;

// LDtk projects from version 1.0 on, with levels in the project or in files of their own.
internal static class LdtkFile
{
    public static IReadOnlyList<TileArt> Read(string path, MapFile.Files files)
    {
        try
        {
            using var doc = JsonDocument.Parse(files.Open(path));
            var root = doc.RootElement;
            string version = root.TryGetProperty("jsonVersion", out var v) ? v.GetString() ?? "" : "";
            if (!int.TryParse(version.Split('.')[0], NumberStyles.None, CultureInfo.InvariantCulture, out int major) || major < 1)
                throw new InvalidDataException($"'{path}' is from LDtk {(version == "" ? "of an unknown version" : version)}. Save it again with 1.0 or later.");
            var (sets, cells) = ReadSets(root.GetProperty("defs"), path, files);
            var values = root.GetProperty("defs").GetProperty("layers").EnumerateArray().ToDictionary(d => d.GetProperty("uid").GetInt32(), d => d.Clone());
            var levels = root.GetProperty("levels").EnumerateArray().ToList();
            // A project with several worlds keeps the levels there.
            if (levels.Count == 0 && root.TryGetProperty("worlds", out var worlds))
                foreach (var world in worlds.EnumerateArray()) levels.AddRange(world.GetProperty("levels").EnumerateArray());
            if (levels.Count == 0) throw new InvalidDataException($"'{path}' has no levels.");
            int grid = root.TryGetProperty("defaultGridSize", out var size) ? size.GetInt32() : 16;
            var result = new List<TileArt>();
            foreach (var entry in levels)
            {
                if (entry.GetProperty("layerInstances").ValueKind == JsonValueKind.Null)
                {
                    string own = MapFile.Files.Beside(path, String(entry, "externalRelPath"));
                    using var part = JsonDocument.Parse(files.Open(own));
                    result.Add(ReadLevel(part.RootElement, path, files, sets, cells, values, grid));
                }
                else result.Add(ReadLevel(entry, path, files, sets, cells, values, grid));
            }
            return result;
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            throw new InvalidDataException($"'{path}' is damaged. {e.Message}");
        }
    }

    private static string String(JsonElement value, string name) =>
        value.TryGetProperty(name, out var text) && text.ValueKind == JsonValueKind.String ? text.GetString()! : "";

    private static Dictionary<int, TileSet> Known(IEnumerable<(int Uid, TileSet Set)> sets) => sets.ToDictionary(s => s.Uid, s => s.Set);

    private static (List<(int Uid, TileSet Set)>, List<IReadOnlyList<TileArt.Cell>>) ReadSets(JsonElement defs, string path, MapFile.Files files)
    {
        var sets = new List<(int, TileSet)>();
        var cells = new List<IReadOnlyList<TileArt.Cell>>();
        int first = 0;
        foreach (var def in defs.GetProperty("tilesets").EnumerateArray())
        {
            string source = String(def, "relPath");
            // LDtk's own icons are not part of a game.
            if (source == "") continue;
            var image = files.Image(MapFile.Files.Beside(path, source));
            int grid = def.GetProperty("tileGridSize").GetInt32(), padding = def.GetProperty("padding").GetInt32(), spacing = def.GetProperty("spacing").GetInt32();
            int columns = Math.Max(1, (def.GetProperty("pxWid").GetInt32() - 2 * padding + spacing) / (grid + spacing)),
                rows = Math.Max(1, (def.GetProperty("pxHei").GetInt32() - 2 * padding + spacing) / (grid + spacing));
            var set = new TileSet(def.GetProperty("identifier").GetString()!, columns * rows, grid, grid, first);
            first += set.Count;
            var art = new TileArt.Cell[set.Count];
            for (int i = 0; i < art.Length; i++)
            {
                var area = new ImageRegion(padding + i % columns * (grid + spacing), padding + i / columns * (grid + spacing), grid, grid);
                if (area.X + grid <= image.Width && area.Y + grid <= image.Height) art[i] = new(image, area);
            }
            var tags = new Dictionary<int, List<string>>();
            if (def.TryGetProperty("enumTags", out var enums))
                foreach (var tag in enums.EnumerateArray())
                {
                    string name = tag.GetProperty("enumValueId").GetString()!;
                    foreach (var id in tag.GetProperty("tileIds").EnumerateArray())
                    {
                        int tile = id.GetInt32();
                        if ((uint)tile >= (uint)set.Count) continue;
                        set[tile] ??= MapFile.Shape(name);
                        if (!tags.TryGetValue(tile, out var list)) tags.Add(tile, list = []);
                        list.Add(name);
                    }
                }
            foreach (var (tile, names) in tags) set.SetClass(tile, string.Join(',', names));
            if (def.TryGetProperty("customData", out var data))
                foreach (var entry in data.EnumerateArray())
                    if (entry.GetProperty("tileId").GetInt32() is var tile && (uint)tile < (uint)set.Count)
                        set.SetProperties(tile, new([new("data", String(entry, "data"))]));
            sets.Add((def.GetProperty("uid").GetInt32(), set));
            cells.Add(art);
        }
        return (sets, cells);
    }

    private static TileArt ReadLevel(JsonElement level, string path, MapFile.Files files, List<(int Uid, TileSet Set)> sets,
        List<IReadOnlyList<TileArt.Cell>> cells, Dictionary<int, JsonElement> defs, int grid)
    {
        string name = level.GetProperty("identifier").GetString()!;
        int width = level.GetProperty("pxWid").GetInt32(), height = level.GetProperty("pxHei").GetInt32();
        var known = Known(sets);
        var layers = new List<MapLayer>();
        var pictures = new Dictionary<string, Atlas>();
        if (String(level, "bgRelPath") is { Length: > 0 } background)
        {
            string source = MapFile.Files.Beside(path, background);
            var image = pictures[source] = files.Image(source);
            var layer = new PictureLayer("background", source, image.Width, image.Height);
            if (level.TryGetProperty("__bgPos", out var place) && place.ValueKind == JsonValueKind.Object)
            {
                float[] corner = [.. place.GetProperty("topLeftPx").EnumerateArray().Select(e => e.GetSingle())], scale = [.. place.GetProperty("scale").EnumerateArray().Select(e => e.GetSingle())];
                if (scale[0] != 1 || scale[1] != 1) throw new InvalidDataException($"The background of level '{name}' is scaled. Use the unscaled or repeated mode.");
                layer.Offset = new(corner[0], corner[1]);
            }
            layers.Add(layer);
        }
        // LDtk lists the front layer first.
        foreach (var node in level.GetProperty("layerInstances").EnumerateArray().Reverse())
        {
            var made = String(node, "__type") == "Entities" ? [ReadEntities(node, known)] : ReadTiles(node, known, defs);
            var offset = new Vector2(node.GetProperty("__pxTotalOffsetX").GetSingle(), node.GetProperty("__pxTotalOffsetY").GetSingle());
            foreach (var layer in made)
            {
                layer.Offset += offset;
                layer.Tint *= new Vector4(1, 1, 1, node.GetProperty("__opacity").GetSingle());
                layer.Visible = node.GetProperty("visible").GetBoolean();
                if (defs.TryGetValue(node.GetProperty("layerDefUid").GetInt32(), out var def) && def.TryGetProperty("parallaxFactorX", out var px))
                    layer.Parallax = new(1 - px.GetSingle(), 1 - def.GetProperty("parallaxFactorY").GetSingle());
                layers.Add(layer);
            }
        }
        grid = layers.OfType<TileLayer>().Select(l => (int)l.TileWidth).FirstOrDefault(grid);
        var map = new TileMap(name, (width + grid - 1) / grid, (height + grid - 1) / grid, grid, grid, [.. sets.Select(s => s.Set)], layers)
        {
            WorldPosition = new(level.GetProperty("worldX").GetSingle(), level.GetProperty("worldY").GetSingle()),
            Background = String(level, "__bgColor") is { Length: > 0 } color ? MapFile.Color(color) : null,
            Properties = Fields(level.GetProperty("fieldInstances"), Vector2.One * grid)
        };
        return new(map, cells, pictures);
    }

    // Rules can put several tiles into one cell and move them by pixels. Each such stack becomes a layer of its own.
    private static List<MapLayer> ReadTiles(JsonElement node, Dictionary<int, TileSet> sets, Dictionary<int, JsonElement> defs)
    {
        string name = node.GetProperty("__identifier").GetString()!;
        int columns = node.GetProperty("__cWid").GetInt32(), rows = node.GetProperty("__cHei").GetInt32(), grid = node.GetProperty("__gridSize").GetInt32();
        var values = node.GetProperty("intGridCsv").EnumerateArray().Select(e => e.GetInt32()).ToArray();
        TileLayer Layer(bool numbers) => new(name, columns, rows, grid, grid) { Values = numbers && values.Length == columns * rows ? values : null };
        var first = Layer(true);
        if (values.Length > 0 && defs.TryGetValue(node.GetProperty("layerDefUid").GetInt32(), out var def))
            first.Properties = new(def.GetProperty("intGridValues").EnumerateArray().Where(e => String(e, "identifier") != "")
                .Select(e => new KeyValuePair<string, string>(String(e, "identifier"), e.GetProperty("value").GetInt32().ToString(CultureInfo.InvariantCulture))));
        var layers = new List<MapLayer> { first };
        if (node.GetProperty("__tilesetDefUid").ValueKind != JsonValueKind.Number || !sets.TryGetValue(node.GetProperty("__tilesetDefUid").GetInt32(), out var set)) return layers;
        var stacks = new List<(Vector2 Offset, float Alpha, TileLayer Layer)>();
        foreach (string list in new[] { "gridTiles", "autoLayerTiles" })
            foreach (var tile in node.GetProperty(list).EnumerateArray())
            {
                int x = tile.GetProperty("px")[0].GetInt32(), y = tile.GetProperty("px")[1].GetInt32(), flip = tile.GetProperty("f").GetInt32(), id = tile.GetProperty("t").GetInt32();
                float alpha = tile.TryGetProperty("a", out var a) ? a.GetSingle() : 1;
                if ((uint)id >= (uint)set.Count) throw new InvalidDataException($"Layer '{name}' shows tile {id}, which '{set.Name}' does not have.");
                int cx = (int)MathF.Floor((float)x / grid), cy = (int)MathF.Floor((float)y / grid);
                if (cx < 0 || cy < 0 || cx >= columns || cy >= rows) (cx, cy) = (Math.Clamp(cx, 0, columns - 1), Math.Clamp(cy, 0, rows - 1));
                // Tiles stand on the bottom of their cell here, and LDtk counts from the top.
                var offset = new Vector2(x - cx * grid, y - cy * grid + set.TileHeight - grid);
                // A tile covers the ones before it, so it must not go below the topmost layer that has this cell.
                int at = 0;
                for (int i = stacks.Count - 1; i >= 0 && at == 0; i--)
                    if (!stacks[i].Layer[cx, cy].IsEmpty) at = i + 1;
                while (at < stacks.Count && (stacks[at].Offset != offset || stacks[at].Alpha != alpha)) at++;
                if (at == stacks.Count)
                {
                    var layer = stacks.Count == 0 && offset == default && alpha == 1 ? first : Layer(false);
                    (layer.Offset, layer.Tint) = (offset, new(1, 1, 1, alpha));
                    if (layer != first) layers.Add(layer);
                    stacks.Add((offset, alpha, layer));
                    if (stacks.Count > 64) throw new InvalidDataException($"Layer '{name}' has too many tiles on top of each other.");
                }
                stacks[at].Layer[cx, cy] = new(set.First + id, (TileFlip)(flip & 3));
            }
        return layers;
    }

    private static ObjectLayer ReadEntities(JsonElement node, Dictionary<int, TileSet> sets)
    {
        int grid = node.GetProperty("__gridSize").GetInt32();
        var objects = new List<MapObject>();
        foreach (var entity in node.GetProperty("entityInstances").EnumerateArray())
        {
            var size = new Vector2(entity.GetProperty("width").GetSingle(), entity.GetProperty("height").GetSingle());
            var pivot = new Vector2(entity.GetProperty("__pivot")[0].GetSingle(), entity.GetProperty("__pivot")[1].GetSingle());
            var at = new Vector2(entity.GetProperty("px")[0].GetSingle(), entity.GetProperty("px")[1].GetSingle());
            string type = entity.GetProperty("__identifier").GetString()!;
            var fields = Fields(entity.GetProperty("fieldInstances"), new(grid, grid));
            objects.Add(new(String(entity, "iid"), fields.Text("name", type), type, MapObjectKind.Rectangle, at - pivot * size, size) { Properties = fields });
        }
        return new(node.GetProperty("__identifier").GetString()!, objects);
    }

    private static TileProperties Fields(JsonElement fields, Vector2 grid)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var field in fields.EnumerateArray())
        {
            var value = field.GetProperty("__value");
            // A field without a value takes the fallback of the code.
            if (value.ValueKind == JsonValueKind.Null) continue;
            string type = field.GetProperty("__type").GetString()!;
            bool list = value.ValueKind == JsonValueKind.Array;
            var parts = (list ? value.EnumerateArray().ToArray() : [value]).Where(e => e.ValueKind != JsonValueKind.Null).Select(One);
            values[field.GetProperty("__identifier").GetString()!] = string.Join(type.Contains("Point") ? ' ' : ',', parts);
        }
        return new(values);

        string One(JsonElement value)
        {
            if (value.ValueKind == JsonValueKind.String) return value.GetString()!;
            if (value.ValueKind != JsonValueKind.Object) return value.GetRawText();
            // The middle of a cell, or the entity that a reference names.
            if (value.TryGetProperty("cx", out var x))
                return string.Create(CultureInfo.InvariantCulture, $"{(x.GetInt32() + .5f) * grid.X},{(value.GetProperty("cy").GetInt32() + .5f) * grid.Y}");
            return value.TryGetProperty("entityIid", out var entity) ? entity.GetString()! : value.GetRawText();
        }
    }
}
