#!/usr/bin/env dotnet
// Join Art/recipes/*.json into Art/prepare.json, so that every part of the game keeps its own recipe.
// Usage: dotnet run samples/Oathbreaker/Art/recipes.cs
#:property PublishAot=false
using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;

var here = Path.GetDirectoryName(Here())!;
var whole = new JsonObject();
foreach (string file in Directory.GetFiles(Path.Combine(here, "recipes"), "*.json").Order(StringComparer.Ordinal))
    foreach (var (section, value) in JsonNode.Parse(File.ReadAllText(file))!.AsObject().ToArray())
    {
        if (value is not JsonObject entries) throw new InvalidDataException($"{Path.GetFileName(file)}: '{section}' must be an object.");
        var target = whole[section] as JsonObject; if (target == null) whole[section] = target = [];
        foreach (var (name, entry) in entries)
            if (!target.TryAdd(name, entry?.DeepClone())) throw new InvalidDataException($"{Path.GetFileName(file)}: '{section}.{name}' is already taken.");
    }
// Packed geometry has a reader of its own in the game and needs no preparation.
string kits = Path.Combine(here, "..", "Assets", "Kits"); Directory.CreateDirectory(kits);
Parallel.ForEach(Directory.GetFiles(here, "*.kit", SearchOption.AllDirectories), kit =>
{
    // What is newer than its source and this file is as good as new.
    string to = Path.Combine(kits, Path.GetFileName(kit)); if (File.Exists(to) && File.GetLastWriteTimeUtc(to) > File.GetLastWriteTimeUtc(kit) && File.GetLastWriteTimeUtc(to) > File.GetLastWriteTimeUtc(Here())) return;
    var whole = File.ReadAllBytes(kit); File.WriteAllBytes(to, whole.AsSpan(0, 8).SequenceEqual("OATHKIT1"u8) ? Apart(whole) : whole);
});
whole["license"] = "Original models, sounds and surface functions by the Mantis authors, MIT";
File.WriteAllText(Path.Combine(here, "prepare.json"), whole.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");

// A quarry's kit is one long stream. The game wants every detail of every piece by itself, and to know its size without unpacking it.
static byte[] Apart(byte[] kit)
{
    using var from = new BinaryReader(new ZLibStream(new MemoryStream(kit, 8, kit.Length - 8), CompressionMode.Decompress)); var file = new MemoryStream(); using var to = new BinaryWriter(file); to.Write("OATHKIT2"u8); int pieces = from.ReadInt32(); to.Write(pieces);
    for (; pieces > 0; pieces--)
    {
        to.Write(from.ReadString()); byte levels = from.ReadByte(); to.Write(levels);
        for (; levels > 0; levels--)
        {
            to.Write(from.ReadSingle()); int n = from.ReadInt32(), indices = from.ReadInt32(); var box = from.ReadBytes(24); var numbers = from.ReadBytes(14 * n); Settle(numbers, n, box); var body = new MemoryStream(); using var pack = new BinaryWriter(body); pack.Write(numbers);
            var stone = new byte[n]; byte last = 0; for (int i = 0; i < n; i++) stone[i] = last += numbers[12 * n + i]; var index = new int[indices]; for (int i = 0, seen = 0; i < indices; i++) { int back = from.Read7BitEncodedInt(); pack.Write7BitEncodedInt(back); index[i] = seen - back; if (back == 0) seen++; }
            // Where two stones meet, each gets corners of its own.
            var extra = new HashSet<(int, int)>(); for (int t = 0; t < indices; t += 3) { int own = Math.Min(stone[index[t]], Math.Min(stone[index[t + 1]], stone[index[t + 2]])); for (int k = t; k < t + 3; k++) if (stone[index[k]] != own) extra.Add((index[k], own)); }
            var small = new MemoryStream(); using (var zip = new ZLibStream(small, CompressionLevel.SmallestSize, true)) zip.Write(body.GetBuffer(), 0, (int)body.Length);
            to.Write(n); to.Write(n + extra.Count); to.Write(indices); to.Write(box); to.Write((int)small.Length); to.Write(small.GetBuffer(), 0, (int)small.Length);
        }
    }
    return file.ToArray();
}

// A quarry measures with 65536 steps along each side of a piece, which is finer than anybody sees and packs badly. A quarter of a millimetre is enough
// for places, and a tenth of a degree for normals.
static void Settle(byte[] numbers, int n, byte[] box)
{
    for (int run = 0; run < 5; run++)
    {
        int step = 64; if (run < 3) { float size = BitConverter.ToSingle(box, 12 + 4 * run); while (step > 1 && step * size / 65535 > .00025f) step >>= 1; }
        var bytes = numbers.AsSpan(2 * n * run, 2 * n);
        for (int i = 0, last = 0, put = 0; i < n; i++)
        {
            int z = bytes[i] | bytes[n + i] << 8; last = last + (z >> 1 ^ -(z & 1)) & 0xffff;
            int near = Math.Min((last + step / 2) / step * step, 65535 / step * step), d = (short)(near - put); put = near; d = (d << 1 ^ d >> 31) & 0xffff; bytes[i] = (byte)d; bytes[n + i] = (byte)(d >> 8);
        }
    }
}

static string Here([CallerFilePath] string path = "") => path;
