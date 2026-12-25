#!/usr/bin/env dotnet
// Small pictures of the shared surfaces, 256 points wide, for the few things of the camp that lie far from it, beside the plane at the city. The large ones would cost a page ten times as much.
// Usage: dotnet run -c Release --file samples/Madness/Art/camp/small.cs     Art/recipes.cs does it by itself, after the foundry. Everything goes to small/ and stays out of Git.
#:property PublishAot=false
#:project ../../../../src/Mantis.Game/Mantis.Game.csproj
using System.Buffers.Binary;
using System.IO.Compression;
using System.Runtime.CompilerServices;
using Mantis.Game;

const int Size = 256; string here = Path.GetDirectoryName(Here())!, made = Path.Combine(here, "..", "foundry", "made"), to = Path.Combine(here, "small"); Directory.CreateDirectory(to);
foreach (string name in (string[])["blanket", "rope", "pine", "gunsteel", "leather", "brass", "canvas"])
{
    foreach (string part in (string[])["color", "facts"])
    {
        using var file = File.OpenRead(Path.Combine(made, $"{name}-{part}.png")); var from = Assets.ReadPng(file); var rgba = from.Pixels; int step = from.Width / Size, down = from.Height / Size; var small = new byte[Size * Size * 4];
        // Colours are averaged as light, and everything else as the number that it is.
        for (int y = 0; y < Size; y++) for (int x = 0; x < Size; x++) for (int c = 0; c < 4; c++)
        {
            bool light = part == "color" && c < 3; double sum = 0; for (int v = 0; v < down; v++) for (int u = 0; u < step; u++) { double n = rgba[((y * down + v) * from.Width + x * step + u) * 4 + c]; sum += light ? Math.Pow(n, 2.2) : n; }
            sum /= step * down; small[(y * Size + x) * 4 + c] = (byte)Math.Round(light ? Math.Pow(sum, 1 / 2.2) : sum);
        }
        Write(Path.Combine(to, $"{name}-{part}.png"), small);
    }
    File.WriteAllText(Path.Combine(to, name + ".gltf"), File.ReadAllText(Path.Combine(made, name + ".gltf")));
}

static void Write(string path, byte[] rgba)
{
    var raw = new MemoryStream(); using (var z = new ZLibStream(raw, CompressionLevel.Fastest, true)) for (int y = 0; y < Size; y++) { z.WriteByte(0); z.Write(rgba, y * Size * 4, Size * 4); }
    using var file = File.Create(path); file.Write([137, 80, 78, 71, 13, 10, 26, 10]); var head = new byte[13]; BinaryPrimitives.WriteInt32BigEndian(head, Size); BinaryPrimitives.WriteInt32BigEndian(head.AsSpan(4), Size); head[8] = 8; head[9] = 6; Chunk("IHDR", head); Chunk("IDAT", raw.ToArray()); Chunk("IEND", []);
    void Chunk(string kind, byte[] data)
    {
        var all = new byte[data.Length + 4]; System.Text.Encoding.ASCII.GetBytes(kind, all); data.CopyTo(all, 4); uint crc = uint.MaxValue; foreach (byte b in all) { crc ^= b; for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? 0xEDB88320u ^ crc >> 1 : crc >> 1; }
        var n = new byte[4]; BinaryPrimitives.WriteInt32BigEndian(n, data.Length); file.Write(n); file.Write(all); BinaryPrimitives.WriteUInt32BigEndian(n, ~crc); file.Write(n);
    }
}
static string Here([CallerFilePath] string path = "") => path;
