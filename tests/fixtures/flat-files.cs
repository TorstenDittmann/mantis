// Write the Aseprite and LDtk fixtures of the 2D import tests, byte by byte after the published descriptions of both formats:
// https://github.com/aseprite/aseprite/blob/main/docs/ase-file-specs.md and https://ldtk.io/json
// Usage: dotnet run tests/fixtures/flat-files.cs
#:project ../Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

string root = Path.GetDirectoryName(Here())!, aseprite = Path.Combine(root, "aseprite"), ldtk = Path.Combine(root, "ldtk");
Directory.CreateDirectory(aseprite);
Directory.CreateDirectory(Path.Combine(ldtk, "apart"));
void Save(string name, Sprite sprite) => File.WriteAllBytes(Path.Combine(aseprite, name + ".aseprite"), sprite.Save());

// A walker of 14 frames: a body and a face in a group, with a step in the walks and a frame that links to an earlier one.
{
    var file = new Sprite(24, 24, 32);
    file.Layer("walker", kind: 1);
    file.Layer("body", level: 1);
    file.Layer("face", level: 1);
    file.Tag("idle", 0, 1);
    file.Tag("walk-down", 2, 5);
    file.Tag("walk-right", 6, 9, direction: 2, repeat: 1);
    file.Tag("walk-up", 10, 13);
    for (int f = 0; f < 14; f++)
    {
        file.Frame(f < 2 ? 200 : 100);
        int lift = f % 2;
        if (f == 12) file.Link(1, 10);
        else file.Cel(1, 6, 5 + lift, 12, 18 - lift, (x, y) => y < 12 ? 0xFF3F7A5Cu : (x / 3 + f) % 2 == 0 ? 0xFF2A3A4Cu : 0);
        if (f >= 2 && f % 2 == 0) file.UserData("step, dust");
        // No face from behind.
        if (f < 10) file.Cel(2, f is >= 6 and < 10 ? 11 : 9, 8 + lift, 6, 3, (x, y) => y == 1 && x is 1 or 4 ? 0xFF201818u : 0xFFE2A97Cu);
    }
    Save("player", file);
}
{
    var file = new Sprite(16, 16, 32);
    file.Layer("ball");
    file.Tag("squash", 0, 3, direction: 3);
    file.Tag("rest", 3, 3, direction: 1);
    for (int f = 0; f < 4; f++)
    {
        file.Frame(80);
        int flat = f;
        file.Cel(0, 2 - flat / 2, 2 + flat * 2, 12 + flat, 12 - flat * 2, (_, _) => 0xFFDB4B2C, compressed: f % 2 == 0);
    }
    Save("ball", file);
}
{
    var file = new Sprite(32, 32, 32);
    file.Layer("shapes");
    file.Frame(100);
    file.Cel(0, 0, 0, 32, 32, (x, y) => 0xFF506070);
    file.Slice("body", 2, 3, 12, 18);
    file.Slice("sword", 16, 5, 16, 20, pivot: (8, 16));
    Save("slices", file);
}
// Each column is a layer with a blend mode over the same ground. The test knows what must come out.
{
    var file = new Sprite(8, 8, 32);
    file.Layer("ground");
    file.Layer("multiply", blend: 1);
    file.Layer("screen", blend: 2);
    file.Layer("darken", blend: 4);
    file.Layer("addition", blend: 16);
    file.Layer("subtract", blend: 17);
    file.Layer("half", opacity: 128);
    file.Layer("hidden", flags: 0);
    file.Layer("reference", flags: 1 | 64);
    file.Frame(100);
    file.Cel(0, 0, 0, 7, 8, (_, _) => 0xFFC86432);
    for (int i = 1; i <= 6; i++) file.Cel(i, i, 0, 1, 8, (_, _) => 0xFF80FF00);
    file.Cel(7, 0, 0, 8, 8, (_, _) => 0xFFFF00FF);
    file.Cel(8, 0, 0, 8, 8, (_, _) => 0xFFFF00FF);
    Save("blend", file);
}
// Tiles of 4 pixels: nothing, an arrow head in the top left corner, and the same mirrored by each flag.
{
    var file = new Sprite(16, 8, 32);
    file.TileSet(0, 4, 4, 2, (tile, x, y) => tile == 1 && x + y < 3 ? x > y ? 0xFF40C0FFu : 0xFFFFC040u : 0);
    file.Layer("map", kind: 2, tileSet: 0);
    file.Frame(100);
    file.Tiles(0, 0, 0, 4, 2, [1, 1 | Sprite.FlipX, 1 | Sprite.FlipY, 1 | Sprite.FlipDiagonal, 0, 1, 0, 0]);
    Save("tiles", file);
}
{
    var file = new Sprite(8, 8, 8, transparent: 2);
    file.Palette(0xFF000000, 0xFFAC3232, 0xFFFFFFFF, 0xFF37946E);
    file.Layer("dots");
    file.Frame(100);
    file.Cel(0, 1, 1, 3, 3, (x, y) => x == 1 ? 1u : y == 0 ? 3u : 2u);
    Save("indexed", file);
}
{
    var file = new Sprite(8, 8, 16);
    file.Layer("gray");
    file.Frame(100);
    file.Cel(0, -1, 0, 4, 4, (x, _) => 0x8000u | (uint)(x * 50));
    Save("gray", file);
}

// LDtk projects. The fields are the ones that every LDtk project has.
var sheet = new byte[32 * 16 * 4];
for (int y = 0; y < 16; y++)
    for (int x = 0; x < 32; x++)
    {
        int tile = y / 8 * 4 + x / 8, at = (y * 32 + x) * 4;
        bool rim = x % 8 is 0 or 7 || y % 8 is 0 or 7;
        (sheet[at], sheet[at + 1], sheet[at + 2], sheet[at + 3]) = ((byte)(60 + tile * 20), (byte)(rim ? 90 : 50), 80, 255);
    }
File.WriteAllBytes(Path.Combine(ldtk, "stone.png"), PngWriter.Encode(32, 16, sheet));

static JsonObject Layer(string name, string type, int uid, int columns, int rows, int grid, int? set = null) => new()
{
    ["__identifier"] = name, ["__type"] = type, ["__cWid"] = columns, ["__cHei"] = rows, ["__gridSize"] = grid, ["__opacity"] = 1,
    ["__pxTotalOffsetX"] = 0, ["__pxTotalOffsetY"] = 0, ["__tilesetDefUid"] = set, ["__tilesetRelPath"] = set == null ? null : "stone.png",
    ["iid"] = $"{name.ToLowerInvariant()}-{uid}", ["layerDefUid"] = uid, ["visible"] = true, ["intGridCsv"] = new JsonArray(),
    ["autoLayerTiles"] = new JsonArray(), ["gridTiles"] = new JsonArray(), ["entityInstances"] = new JsonArray()
};
static JsonObject Level(string name, int uid, int width, int height, int x, params JsonNode[] layers) => new()
{
    ["identifier"] = name, ["iid"] = $"level-{uid}", ["uid"] = uid, ["worldX"] = x, ["worldY"] = 0, ["worldDepth"] = 0, ["pxWid"] = width, ["pxHei"] = height,
    ["__bgColor"] = "#1A1B2C", ["bgRelPath"] = null, ["__bgPos"] = null, ["externalRelPath"] = null, ["fieldInstances"] = new JsonArray(),
    ["layerInstances"] = new JsonArray(layers), ["__neighbours"] = new JsonArray()
};
static JsonObject Project(bool apart, params JsonNode[] levels) => new()
{
    ["jsonVersion"] = "1.5.3", ["worldLayout"] = "Free", ["defaultGridSize"] = 8, ["bgColor"] = "#40465B", ["externalLevels"] = apart,
    ["defs"] = new JsonObject
    {
        ["layers"] = new JsonArray(
            new JsonObject { ["identifier"] = "Things", ["type"] = "Entities", ["uid"] = 1, ["gridSize"] = 8, ["parallaxFactorX"] = 0, ["parallaxFactorY"] = 0, ["intGridValues"] = new JsonArray() },
            new JsonObject
            {
                ["identifier"] = "Walls", ["type"] = "IntGrid", ["uid"] = 2, ["gridSize"] = 8, ["parallaxFactorX"] = 0, ["parallaxFactorY"] = 0,
                ["intGridValues"] = new JsonArray(new JsonObject { ["value"] = 1, ["identifier"] = "walls", ["color"] = "#FFFFFF" }, new JsonObject { ["value"] = 2, ["identifier"] = "water", ["color"] = "#0000FF" })
            },
            new JsonObject { ["identifier"] = "Sky", ["type"] = "Tiles", ["uid"] = 3, ["gridSize"] = 8, ["parallaxFactorX"] = .5, ["parallaxFactorY"] = 0, ["intGridValues"] = new JsonArray() }),
        ["entities"] = new JsonArray(),
        ["tilesets"] = new JsonArray(new JsonObject
        {
            ["identifier"] = "Stone", ["uid"] = 4, ["relPath"] = "stone.png", ["pxWid"] = 32, ["pxHei"] = 16, ["tileGridSize"] = 8, ["spacing"] = 0, ["padding"] = 0,
            ["enumTags"] = new JsonArray(new JsonObject { ["enumValueId"] = "Solid", ["tileIds"] = new JsonArray(0, 1, 2) }), ["customData"] = new JsonArray()
        }),
        ["enums"] = new JsonArray(), ["externalEnums"] = new JsonArray(), ["levelFields"] = new JsonArray()
    },
    ["levels"] = new JsonArray(levels), ["worlds"] = new JsonArray()
};
// Walls around a room, a pool in the floor, and a tile for each wall as a rule would place it.
static JsonObject Walls(int columns, int rows, int seed)
{
    var layer = Layer("Walls", "IntGrid", 2, columns, rows, 8, 4);
    for (int i = 0; i < columns * rows; i++)
    {
        int x = i % columns, y = i / columns;
        int value = x == 0 || y == 0 || x == columns - 1 || y == rows - 1 || y == rows - 3 && (x + seed) % 5 < 2 ? 1 : y == rows - 2 && x is 3 or 4 ? 2 : 0;
        layer["intGridCsv"]!.AsArray().Add(value);
        if (value == 1) layer["autoLayerTiles"]!.AsArray().Add(new JsonObject { ["px"] = new JsonArray(x * 8, y * 8), ["src"] = new JsonArray((x + y) % 3 * 8, 0), ["f"] = x == columns - 1 ? 1 : 0, ["t"] = (x + y) % 3, ["d"] = new JsonArray(1, i), ["a"] = 1 });
    }
    return layer;
}
static void Write(string path, JsonNode json) => File.WriteAllText(path, json.ToJsonString(new() { WriteIndented = true }).ReplaceLineEndings("\n") + "\n");
{
    var things = Layer("Things", "Entities", 1, 20, 12, 8);
    foreach (var (name, x, y, color) in new[] { ("Bird", 40, 16, "#EA0CCC"), ("Bird", 96, 24, "#0CCCEA"), ("Player", 20, 88, "#FFFFFF") })
        things["entityInstances"]!.AsArray().Add(new JsonObject
        {
            ["__identifier"] = name, ["__grid"] = new JsonArray(x / 8, y / 8), ["__pivot"] = name == "Player" ? new JsonArray(.5, 1) : new JsonArray(0, 0), ["iid"] = $"{name}-{x}",
            ["width"] = 8, ["height"] = name == "Player" ? 16 : 8, ["defUid"] = 9, ["px"] = new JsonArray(x, y),
            ["fieldInstances"] = new JsonArray(new JsonObject { ["__identifier"] = "color", ["__type"] = "Color", ["__value"] = color, ["defUid"] = 10 })
        });
    var sky = Layer("Sky", "Tiles", 3, 20, 12, 8, 4);
    for (int x = 0; x < 20; x += 3) sky["gridTiles"]!.AsArray().Add(new JsonObject { ["px"] = new JsonArray(x * 8, 24), ["src"] = new JsonArray(16, 8), ["f"] = 0, ["t"] = 6, ["d"] = new JsonArray(60 + x), ["a"] = 1 });
    Write(Path.Combine(ldtk, "room.ldtk"), Project(false, Level("Room", 20, 160, 96, 0, things, Walls(20, 12, 0), sky)));
}
{
    var levels = new List<JsonNode>();
    foreach (var (name, i) in new[] { "Level_A", "Level_B", "Level_C" }.Select((n, i) => (n, i)))
    {
        var level = Level(name, 30 + i, 120, 112, i * 136, Walls(15, 14, i));
        Write(Path.Combine(ldtk, "apart", name + ".ldtkl"), level.DeepClone());
        level["layerInstances"] = null;
        level["externalRelPath"] = $"apart/{name}.ldtkl";
        levels.Add(level);
    }
    Write(Path.Combine(ldtk, "apart.ldtk"), Project(true, [.. levels]));
}
Console.WriteLine($"Wrote the fixtures in {aseprite} and {ldtk}");

static string Here([CallerFilePath] string path = "") => path;

// Colors are 0xAARRGGBB, or the number of a color in an indexed file, or 0xAAVV in a gray one.
internal sealed class Sprite(int width, int height, int depth, int transparent = 0)
{
    public const uint FlipX = 0x80000000, FlipY = 0x40000000, FlipDiagonal = 0x20000000;
    // Chunks before the first frame belong to it.
    private readonly List<(int Milliseconds, List<byte[]> Chunks)> _frames = [];
    private readonly List<byte[]> _first = [];
    private readonly List<(string Name, int From, int To, int Direction, int Repeat)> _tags = [];

    private void Add(int type, Action<BinaryWriter> fill)
    {
        using var body = new MemoryStream();
        using var w = new BinaryWriter(body);
        w.Write(0);
        w.Write((ushort)type);
        fill(w);
        w.Flush();
        body.Position = 0;
        w.Write((int)body.Length);
        w.Flush();
        (_frames.Count == 0 ? _first : _frames[^1].Chunks).Add(body.ToArray());
    }

    private static void Text(BinaryWriter w, string text)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(text);
        w.Write((ushort)bytes.Length);
        w.Write(bytes);
    }

    private static byte[] Pack(byte[] data)
    {
        using var packed = new MemoryStream();
        using (var zlib = new ZLibStream(packed, CompressionLevel.Optimal, leaveOpen: true)) zlib.Write(data);
        return packed.ToArray();
    }

    private byte[] Pixels(int w, int h, Func<int, int, uint> color)
    {
        var bytes = new List<byte>();
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                uint c = color(x, y);
                if (depth == 8) bytes.Add((byte)c);
                else if (depth == 16) bytes.AddRange([(byte)c, (byte)(c >> 8)]);
                else bytes.AddRange([(byte)(c >> 16), (byte)(c >> 8), (byte)c, (byte)(c >> 24)]);
            }
        return [.. bytes];
    }

    public void Frame(int milliseconds) => _frames.Add((milliseconds, []));

    public void Tag(string name, int from, int to, int direction = 0, int repeat = 0) => _tags.Add((name, from, to, direction, repeat));

    public void Layer(string name, int kind = 0, int level = 0, int blend = 0, int opacity = 255, int flags = 3, int tileSet = 0) => Add(0x2004, w =>
    {
        foreach (int v in new[] { flags, kind, level, 0, 0, blend }) w.Write((ushort)v);
        w.Write((byte)opacity);
        w.Write(new byte[3]);
        Text(w, name);
        if (kind == 2) w.Write(tileSet);
    });

    private static void Place(BinaryWriter w, int layer, int x, int y, int kind)
    {
        w.Write((ushort)layer);
        w.Write((short)x);
        w.Write((short)y);
        w.Write((byte)255);
        w.Write((ushort)kind);
        w.Write(new byte[7]);
    }

    public void Cel(int layer, int x, int y, int w, int h, Func<int, int, uint> color, bool compressed = true) => Add(0x2005, o =>
    {
        Place(o, layer, x, y, compressed ? 2 : 0);
        o.Write((ushort)w);
        o.Write((ushort)h);
        o.Write(compressed ? Pack(Pixels(w, h, color)) : Pixels(w, h, color));
    });

    public void Link(int layer, int frame) => Add(0x2005, w =>
    {
        Place(w, layer, 6, 5, 1);
        w.Write((ushort)frame);
    });

    public void Tiles(int layer, int x, int y, int columns, int rows, uint[] tiles) => Add(0x2005, w =>
    {
        Place(w, layer, x, y, 3);
        w.Write((ushort)columns);
        w.Write((ushort)rows);
        w.Write((ushort)32);
        foreach (uint mask in new uint[] { 0x1FFFFFFF, FlipX, FlipY, FlipDiagonal }) w.Write(mask);
        w.Write(new byte[10]);
        w.Write(Pack([.. tiles.SelectMany(BitConverter.GetBytes)]));
    });

    public void TileSet(int id, int w, int h, int count, Func<int, int, int, uint> color) => Add(0x2023, o =>
    {
        o.Write(id);
        // The pixels are in this file, and tile 0 is empty.
        o.Write(2 | 4);
        o.Write(count);
        o.Write((ushort)w);
        o.Write((ushort)h);
        o.Write((short)1);
        o.Write(new byte[14]);
        Text(o, "tiles");
        byte[] data = Pack(Pixels(w, h * count, (x, y) => color(y / h, x, y % h)));
        o.Write(data.Length);
        o.Write(data);
    });

    public void UserData(string text) => Add(0x2020, w =>
    {
        w.Write(1);
        Text(w, text);
    });

    public void Slice(string name, int x, int y, int w, int h, (int X, int Y)? pivot = null) => Add(0x2022, o =>
    {
        o.Write(1);
        o.Write(pivot == null ? 0 : 2);
        o.Write(0);
        Text(o, name);
        foreach (int v in new[] { 0, x, y, w, h }) o.Write(v);
        if (pivot is not { } p) return;
        o.Write(p.X);
        o.Write(p.Y);
    });

    public void Palette(params uint[] colors) => Add(0x2019, w =>
    {
        w.Write(colors.Length);
        w.Write(0);
        w.Write(colors.Length - 1);
        w.Write(new byte[8]);
        foreach (uint c in colors)
        {
            w.Write((ushort)0);
            w.Write([(byte)(c >> 16), (byte)(c >> 8), (byte)c, (byte)(c >> 24)]);
        }
    });

    public byte[] Save()
    {
        if (_tags.Count > 0)
        {
            var frames = _frames.ToArray();
            _frames.Clear();
            Add(0x2018, w =>
            {
                w.Write((ushort)_tags.Count);
                w.Write(new byte[8]);
                foreach (var tag in _tags)
                {
                    w.Write((ushort)tag.From);
                    w.Write((ushort)tag.To);
                    w.Write((byte)tag.Direction);
                    w.Write((ushort)tag.Repeat);
                    w.Write(new byte[10]);
                    Text(w, tag.Name);
                }
            });
            _frames.AddRange(frames);
        }
        _frames[0].Chunks.InsertRange(0, _first);
        using var file = new MemoryStream();
        using var o = new BinaryWriter(file);
        o.Write(new byte[128]);
        foreach (var (milliseconds, chunks) in _frames)
        {
            o.Write(16 + chunks.Sum(c => c.Length));
            foreach (int v in new[] { 0xF1FA, chunks.Count, milliseconds, 0 }) o.Write((ushort)v);
            o.Write(chunks.Count);
            foreach (var chunk in chunks) o.Write(chunk);
        }
        o.Flush();
        file.Position = 0;
        o.Write((int)file.Length);
        foreach (int v in new[] { 0xA5E0, _frames.Count, width, height, depth }) o.Write((ushort)v);
        o.Write(1);
        o.Write((ushort)100);
        file.Position = 28;
        o.Write((byte)transparent);
        file.Position = 34;
        o.Write((byte)1);
        o.Write((byte)1);
        o.Flush();
        return file.ToArray();
    }
}
