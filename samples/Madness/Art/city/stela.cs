#!/usr/bin/env dotnet
// Carve the standing stone of chapter 8, which becomes the bridge over the alley. Ten pictures lie one above the other in a frame, cut from the sheets that
// carvings/carve.cs has drawn, with rows of dots between them. Then half a million years go over it.
// Usage: dotnet run -c Release --file samples/Madness/Art/city/stela.cs [-- OUT.png]     Without a picture it writes stela.glb. Art/recipes.cs does that when this file has changed.
// The upper five metres lie in the left half of the picture, the lower ones in the right half. Red and green are the slope, blue is the height, alpha says how open it is.
#:property PublishAot=false
using System.Buffers.Binary;
using System.IO.Compression;
using System.Numerics;
using System.Runtime.CompilerServices;

const int Wide = 768, Tall = 2560; const float Broad = 1.4f, Half = 5, Panel = .6f, Row = .07f, Deep = .044f;
string here = Path.GetDirectoryName(Here())!; string? look = args.FirstOrDefault(); var early = new Sheet(Path.Combine(here, "..", "carvings", "early.glb")); var late = new Sheet(Path.Combine(here, "..", "carvings", "late.glb"));
// Which row of which sheet, and how far along it, in courses. Read from the top: they come from the stars, go down into the sea, build, and live on the land.
(Sheet From, int Row, float At)[][] parts = [[(early, 0, .10f), (early, 0, 3.86f), (early, 1, .10f), (early, 1, 3.16f), (early, 1, 5.80f)], [(early, 4, 3.57f), (early, 5, 2.02f), (early, 4, 5.19f), (late, 3, 1.32f), (late, 3, 5.54f)]];
var high = new float[2][]; var tilt = new Vector2[2][]; var open = new float[2][];
for (int half = 0; half < 2; half++)
{
    var (h, t, o) = (new float[Wide * Tall], new Vector2[Wide * Tall], new float[Wide * Tall]); int side = half; float top = side == 0 ? .45f : 0, foot = side == 0 ? 0 : .55f, each = (Half - top - foot - 6 * Row) / 5;
    Parallel.For(0, Tall, y => { for (int x = 0; x < Wide; x++)
    {
        int n = y * Wide + x; float u = ((x + .5f) / Wide - .5f) * Broad, v = (y + .5f) / Tall * Half, down = v - top - Row, all = u + 3; float own = 40 * side + v; (h[n], t[n], o[n]) = (1, default, 1);
        int k = (int)MathF.Floor(down / (each + Row)); float within = down - k * (each + Row);
        if (down >= 0 && k is >= 0 and < 5 && within < each && MathF.Abs(u) < Panel) { var (from, row, at) = parts[side][k]; float across = at + (u + Panel) / each; (h[n], t[n], o[n]) = from.At(row, across, within / each); }
        else
        {
            // The rows between the pictures: dots in groups of five between two lines, and a line around everything.
            float line = MathF.Min(MathF.Abs(MathF.Abs(u) - .645f), v < top ? 9 : side == 1 && v > Half - foot ? 9 : 9), cut = MathF.Abs(u) < .655f && v > top - .05f && (side == 0 || v < Half - foot + .05f) ? 1 - line / .007f : 0; float middle = down < 0 ? -Row / 2 : k * (each + Row) + each + Row / 2, dy = down - middle;
            if (MathF.Abs(u) < Panel && MathF.Abs(dy) < Row / 2) { float g = MathF.Floor((u + 3) / .20f), q = u + 3 - g * .20f; int dot = (int)(q / .032f); if (dot < 5) { float dx = q - (dot + .5f) * .032f, up = dot % 2 == 0 ? .009f : -.009f; cut = MathF.Max(cut, 1.4f * (1 - ((dx * dx + (dy - up) * (dy - up)) / .000081f))); } }
            h[n] = 1 - .45f * Math.Clamp(cut, 0, 1); t[n] = new(float.NaN, 0); o[n] = 1 - .4f * Math.Clamp(cut, 0, 1);
        }
    } });
    // Frost and wind: broad places have lost their depth, edges are chipped, and one crack runs across.
    float px = Broad / Wide, py = Half / Tall; var soft = Blur(Blur(h, 5), 5); var raw = (float[])h.Clone(); var worn = new float[h.Length];
    Parallel.For(0, Tall, y => { for (int x = 0; x < Wide; x++)
    {
        int n = y * Wide + x; float u = ((x + .5f) / Wide - .5f) * Broad, v = (y + .5f) / Tall * Half + side * Half; float old = Step(.56f, .80f, .6f * Noise(u * 1.9f, v * 1.1f, 3) + .4f * Noise(u * 6, v * 5, 4) + .25f * Step(.45f, .7f, MathF.Abs(u)) + .30f * Step(9.0f, 9.7f, v) + .25f * Step(.9f, .3f, v)); worn[n] = old;
        float edge = MathF.Abs(raw[n] - soft[n]), chip = Step(.60f, .80f, .6f * Noise(u * 30, v * 30, 5) + .4f * Noise(u * 80, v * 80, 6)) * Step(.05f, .3f, edge); h[n] = raw[n] + (soft[n] * .85f + .10f - raw[n]) * old * .8f - .30f * chip;
        float bend = u * .55f + .10f * (Noise(u * 5, 2, 7) - .5f) + .03f * (Noise(u * 23, 2, 8) - .5f), crack = 1 - MathF.Abs(v - 6.93f - bend) / (.004f + .010f * Noise(u * 9, 4, 9)); h[n] -= .7f * Math.Clamp(crack, 0, 1); o[n] = MathF.Min(o[n], 1 - .6f * Math.Clamp(crack, 0, 1)) * (1 - old * .3f) + old * .3f;
        h[n] = Math.Clamp(h[n] + .05f * (Noise(u * 8, v * 8, 10) - .5f), 0, 1);
    } });
    Parallel.For(0, Tall, y => { for (int x = 0; x < Wide; x++)
    {
        int n = y * Wide + x; int l = Math.Max(0, x - 1), r = Math.Min(Wide - 1, x + 1), a = Math.Max(0, y - 1), b = Math.Min(Tall - 1, y + 1); var fell = new Vector2((h[y * Wide + l] - h[y * Wide + r]) / ((r - l) * px), (h[b * Wide + x] - h[a * Wide + x]) / ((b - a) * py)) * Deep;
        // The sheets know their slopes more finely than their heights. Both together are sharp and still take part in the wear.
        t[n] = float.IsNaN(t[n].X) ? fell : Vector2.Lerp(t[n], fell, .35f + .65f * worn[n]);
    } });
    (high[side], tilt[side], open[side]) = (h, t, o);
}
var rgba = new byte[Wide * 2 * Tall * 4]; for (int half = 0; half < 2; half++) for (int y = 0; y < Tall; y++) for (int x = 0; x < Wide; x++) { int n = y * Wide + x, to = (y * Wide * 2 + half * Wide + x) * 4; var q = Vector3.Normalize(new Vector3(tilt[half][n], 1)); rgba[to] = B(q.X * .5f + .5f); rgba[to + 1] = B(q.Y * .5f + .5f); rgba[to + 2] = B(high[half][n]); rgba[to + 3] = B(open[half][n]); }
if (look != null) { var lit = new byte[rgba.Length]; for (int n = 0; n < rgba.Length; n += 4) { float x = rgba[n] / 127.5f - 1, y = rgba[n + 1] / 127.5f - 1, z = MathF.Sqrt(MathF.Max(0, 1 - x * x - y * y)), l = (MathF.Max(0, -.75f * x + .45f * y + .48f * z) * .9f + .12f) * rgba[n + 3] / 255f; lit[n] = lit[n + 1] = lit[n + 2] = B(MathF.Pow(l, 1 / 2.2f)); lit[n + 3] = 255; } File.WriteAllBytes(look, Png.Write(Wide * 2, Tall, lit)); return; }
var glb = new Glb(); glb.Sheet("stela", rgba, Wide * 2, Tall); glb.Save(Path.Combine(here, "stela.glb"));

static byte B(float v) => (byte)Math.Clamp(v * 255 + .5f, 0, 255);
static float Step(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
static float Hash(int x, int y, int s) { uint h = (uint)(x * 374761393 + y * 668265263 + s * 2147483647); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffffff) / 16777216f; }
static float Noise(float x, float y, int s) { int i = (int)MathF.Floor(x), j = (int)MathF.Floor(y); float u = x - i, v = y - j; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); return (Hash(i, j, s) * (1 - u) + Hash(i + 1, j, s) * u) * (1 - v) + (Hash(i, j + 1, s) * (1 - u) + Hash(i + 1, j + 1, s) * u) * v; }
static float[] Blur(float[] from, int r)
{
    var b = new float[from.Length]; var c = new float[from.Length]; Parallel.For(0, Tall, y => { for (int x = 0; x < Wide; x++) { float s = 0; for (int k = -r; k <= r; k++) s += from[y * Wide + Math.Clamp(x + k, 0, Wide - 1)]; b[y * Wide + x] = s / (2 * r + 1); } });
    Parallel.For(0, Tall, y => { for (int x = 0; x < Wide; x++) { float s = 0; for (int k = -r; k <= r; k++) s += b[Math.Clamp(y + k, 0, Tall - 1) * Wide + x]; c[y * Wide + x] = s / (2 * r + 1); } }); return c;
}
static string Here([CallerFilePath] string path = "") => path;

/// <summary>A sheet of reliefs that carvings/carve.cs has written: eight rows of eight courses.</summary>
sealed class Sheet
{
    private readonly byte[] _slope, _data; private readonly int _w, _d;
    public Sheet(string path)
    {
        var file = File.ReadAllBytes(path); int json = BitConverter.ToInt32(file, 12), start = 28 + json; using var all = System.Text.Json.JsonDocument.Parse(file.AsMemory(20, json)); var views = all.RootElement.GetProperty("bufferViews"); var pictures = all.RootElement.GetProperty("images").EnumerateArray().Select(i => views[i.GetProperty("bufferView").GetInt32()]).Select(v => Png.Read(file.AsSpan(start + v.GetProperty("byteOffset").GetInt32(), v.GetProperty("byteLength").GetInt32()))).ToArray();
        (_slope, _w) = pictures[0]; (_data, _d) = pictures[1];
    }
    private static float Tap(byte[] from, int w, float x, float y, int c) { x = Math.Clamp(x * w - .5f, 0, w - 1.01f); y = Math.Clamp(y * w - .5f, 0, w - 1.01f); int i = (int)x, j = (int)y; float u = x - i, v = y - j; float P(int a, int b) => from[(b * w + a) * 4 + c] / 255f; return (P(i, j) * (1 - u) + P(i + 1, j) * u) * (1 - v) + (P(i, j + 1) * (1 - u) + P(i + 1, j + 1) * u) * v; }
    public (float High, Vector2 Tilt, float Open) At(int row, float along, float down)
    {
        float x = along / 8, y = (row + Math.Clamp(down, .004f, .996f)) / 8; float a = Tap(_slope, _w, x, y, 0) * 2 - 1, b = Tap(_slope, _w, x, y, 1) * 2 - 1, z = MathF.Sqrt(MathF.Max(.05f, 1 - a * a - b * b)); return (Tap(_data, _d, x, y, 0), new(a / z, b / z), Tap(_data, _d, x, y, 1));
    }
}

sealed class Glb
{
    private readonly MemoryStream _bin = new(); private readonly List<string> _views = [], _images = [], _textures = [], _materials = [], _meshes = [], _nodes = []; private int _shape = -1;
    private int View(byte[] data) { while (_bin.Length % 4 != 0) _bin.WriteByte(0); _views.Add($"{{\"buffer\":0,\"byteOffset\":{_bin.Length},\"byteLength\":{data.Length}}}"); _bin.Write(data); return _views.Count - 1; }
    private int Picture(byte[] png) { _images.Add($"{{\"bufferView\":{View(png)},\"mimeType\":\"image/png\"}}"); _textures.Add($"{{\"source\":{_images.Count - 1}}}"); return _textures.Count - 1; }
    public void Sheet(string name, byte[] rgba, int wide, int tall)
    {
        if (_shape < 0) { float[] f = [0, 0, 0, .01f, 0, 0, 0, .01f, 0, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1]; var b = new byte[96]; Buffer.BlockCopy(f, 0, b, 0, 96); _shape = View(b); }
        _materials.Add($"{{\"name\":\"{name}\",\"pbrMetallicRoughness\":{{\"metallicRoughnessTexture\":{{\"index\":{Picture(Png.Write(wide, tall, rgba))}}}}}}}"); _meshes.Add($"{{\"name\":\"{name}\",\"primitives\":[{{\"attributes\":{{\"POSITION\":0,\"NORMAL\":1,\"TEXCOORD_0\":2}},\"material\":{_materials.Count - 1}}}]}}"); _nodes.Add($"{{\"name\":\"{name}\",\"mesh\":{_meshes.Count - 1}}}");
    }
    public void Save(string path)
    {
        while (_bin.Length % 4 != 0) _bin.WriteByte(0); string J(List<string> l) => string.Join(',', l); string json = $"{{\"asset\":{{\"version\":\"2.0\"}},\"scene\":0,\"scenes\":[{{\"nodes\":[{string.Join(',', Enumerable.Range(0, _nodes.Count))}]}}],\"nodes\":[{J(_nodes)}],\"meshes\":[{J(_meshes)}],\"materials\":[{J(_materials)}],\"textures\":[{J(_textures)}],\"images\":[{J(_images)}],\"buffers\":[{{\"byteLength\":{_bin.Length}}}],\"bufferViews\":[{J(_views)}],\"accessors\":[{{\"bufferView\":{_shape},\"componentType\":5126,\"count\":3,\"type\":\"VEC3\",\"min\":[0,0,0],\"max\":[0.01,0.01,0]}},{{\"bufferView\":{_shape},\"byteOffset\":36,\"componentType\":5126,\"count\":3,\"type\":\"VEC3\"}},{{\"bufferView\":{_shape},\"byteOffset\":72,\"componentType\":5126,\"count\":3,\"type\":\"VEC2\"}}]}}";
        json = json.PadRight((json.Length + 3) / 4 * 4); using var file = new BinaryWriter(File.Create(path)); file.Write(0x46546C67); file.Write(2); file.Write((uint)(12 + 8 + json.Length + 8 + _bin.Length)); file.Write(json.Length); file.Write(0x4E4F534A); file.Write(System.Text.Encoding.ASCII.GetBytes(json)); file.Write((uint)_bin.Length); file.Write(0x004E4942); file.Write(_bin.ToArray());
    }
}

static class Png
{
    /// <summary>Read a picture that <see cref="Write"/> has made.</summary>
    public static (byte[] Rgba, int Wide) Read(ReadOnlySpan<byte> file)
    {
        int width = BinaryPrimitives.ReadInt32BigEndian(file[16..]), height = BinaryPrimitives.ReadInt32BigEndian(file[20..]); using var packed = new MemoryStream(); for (int at = 8; at < file.Length;) { int size = BinaryPrimitives.ReadInt32BigEndian(file[at..]); if (file.Slice(at + 4, 4).SequenceEqual("IDAT"u8)) packed.Write(file.Slice(at + 8, size)); at += size + 12; }
        packed.Position = 0; using var z = new ZLibStream(packed, CompressionMode.Decompress); var rgba = new byte[width * height * 4]; var line = new byte[width * 4 + 1]; for (int y = 0; y < height; y++) { z.ReadExactly(line); if (line[0] != 2) throw new InvalidDataException("This picture was packed by somebody else."); for (int i = 0; i < width * 4; i++) rgba[y * width * 4 + i] = (byte)(line[i + 1] + (y > 0 ? rgba[(y - 1) * width * 4 + i] : 0)); }
        return (rgba, width);
    }
    public static byte[] Write(int width, int height, byte[] rgba)
    {
        using var output = new MemoryStream(); output.Write([137, 80, 78, 71, 13, 10, 26, 10]); var head = new byte[13]; BinaryPrimitives.WriteInt32BigEndian(head, width); BinaryPrimitives.WriteInt32BigEndian(head.AsSpan(4), height); head[8] = 8; head[9] = 6; Chunk("IHDR"u8, head);
        // Each row as the difference to the one above it, which suits smooth heights.
        using var packed = new MemoryStream(); using (var z = new ZLibStream(packed, CompressionLevel.Optimal, true)) { var line = new byte[width * 4 + 1]; line[0] = 2; for (int y = 0; y < height; y++) { for (int i = 0; i < width * 4; i++) line[i + 1] = (byte)(rgba[y * width * 4 + i] - (y > 0 ? rgba[(y - 1) * width * 4 + i] : 0)); z.Write(line); } }
        Chunk("IDAT"u8, packed.ToArray()); Chunk("IEND"u8, []); return output.ToArray();
        void Chunk(ReadOnlySpan<byte> type, ReadOnlySpan<byte> data) { Span<byte> word = stackalloc byte[4]; BinaryPrimitives.WriteInt32BigEndian(word, data.Length); output.Write(word); output.Write(type); output.Write(data); uint c = ~0u; foreach (byte b in type) c = Crc(c, b); foreach (byte b in data) c = Crc(c, b); BinaryPrimitives.WriteUInt32BigEndian(word, ~c); output.Write(word); }
    }
    private static readonly uint[] Table = [.. Enumerable.Range(0, 256).Select(n => { uint c = (uint)n; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1; return c; })];
    private static uint Crc(uint c, byte b) => Table[(c ^ b) & 255] ^ (c >> 8);
}
