using System.IO.Compression;
using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>What a mark on a page is made of.</summary>
internal enum Ink { Pencil, Print, Red }

/// <summary>A drawing made of pencil strokes in the order in which a hand would set them. Art/story/sketch.cs makes them.</summary>
internal sealed class Drawing
{
    public readonly record struct Stroke(float Wide, Vector3[] Points);
    /// <summary>The height of a drawing that is one wide.</summary>
    public float Tall { get; init; }
    /// <summary>Points hold the place, from 0 to 1 of the width, and the pressure.</summary>
    public Stroke[] Strokes { get; init; } = [];
    private static readonly Dictionary<string, Drawing?> Known = [];

    /// <summary>The drawing with this name, or null while nobody has made it.</summary>
    public static Drawing? Of(string name) { lock (Known) return Known.TryGetValue(name, out var drawing) ? drawing : Known[name] = Read(name); }

    private static Drawing? Read(string name)
    {
        using var file = typeof(Drawing).Assembly.GetManifestResourceStream($"sketch/{name}.sketch"); if (file == null) return null;
        using var reader = new BinaryReader(new DeflateStream(file, CompressionMode.Decompress)); float tall = reader.ReadUInt16() / 1000f; var strokes = new Stroke[reader.ReadInt32()];
        for (int i = 0; i < strokes.Length; i++)
        {
            float wide = reader.ReadByte() / 10f; var points = new Vector3[reader.ReadByte()]; int x = reader.ReadUInt16(), y = reader.ReadUInt16();
            for (int k = 0; k < points.Length; k++) { if (k > 0) { x += reader.ReadSByte(); y += reader.ReadSByte(); } points[k] = new(x / 4096f, y / 4096f, reader.ReadByte() / 255f); }
            strokes[i] = new(wide, points);
        }
        return new() { Tall = tall, Strokes = strokes };
    }
}

/// <summary>
/// One page of the notebook while it is being written: pencil in red, printed letters in green, red pencil in blue, and in alpha when each mark
/// appears, so that the shader can let a hand write the page. 0 is always there, 255 only at the end, and the rest is the order of writing.
/// </summary>
internal sealed class Sheet
{
    public const int Wide = 1200, Tall = 1800;
    public byte[] Pixels { get; } = new byte[Wide * Tall * 4];
    /// <summary>The finished sheet as a picture. It lies on these pixels, because a copy of a page takes 8 MB.</summary>
    public Atlas Marks => _picture ??= new(Wide, Tall, Pixels);
    private Atlas? _picture;
    /// <summary>How long a hand needs for all of it, in seconds.</summary>
    public float Seconds { get; private set; }
    private readonly List<(float Time, Action<float, float> Do)> _marks = [];
    private static readonly Dictionary<(Font, int, int), GlyphBitmap> Shapes = [];
    /// <summary>A mark that only appears when the page is finished.</summary>
    public const float Late = -1;

    private void Add(float time, Action<float, float> mark) => _marks.Add((time, mark));

    /// <summary>The hand rests.</summary>
    public void Wait(float seconds) => Add(seconds, (_, _) => { });

    /// <summary>Set all marks in their order. Nothing can be added afterwards.</summary>
    public Sheet Finish()
    {
        float whole = 0, at = 0; foreach (var (time, _) in _marks) whole += Max(0, time); Seconds = whole;
        foreach (var (time, mark) in _marks) { if (time < 0) { mark(255, 255); continue; } if (time == 0) { mark(at > 0 ? 1 + 252 * at / whole : 0, at > 0 ? 1 + 252 * at / whole : 0); continue; } mark(1 + 252 * at / whole, 1 + 252 * (at + time) / whole); at += time; }
        _marks.Clear(); return this;
    }

    /// <summary>Set words. Returns where the next line would begin.</summary>
    /// <param name="pace">Seconds for each letter, 0 for what is always there, or <see cref="Late"/>.</param>
    /// <param name="slope">How far a line sinks or, below zero, climbs, for each pixel.</param>
    public float Write(string text, Typeface face, float x, float y, float size, float wide, Ink ink = Ink.Pencil, float strong = 1, float pace = .021f, TextAlign align = TextAlign.Left, float line = 1.45f, float slope = 0, float shake = 1)
    {
        if (text.Length == 0) return y; text = text.Replace('\'', '\u2019'); var words = TextLayout.Create(text, new(face, size) { Align = align, LineHeight = line }, wide);
        Add(pace <= 0 ? pace : pace * words.Glyphs.Count, (from, to) =>
        {
            int count = words.Glyphs.Count, n = 0, seed = text.Length * 31 + (int)y;
            foreach (var glyph in words.Glyphs)
            {
                float t = from + (to - from) * n / count, wobble = ink == Ink.Print ? 0 : shake * size * .022f * (Noise(n * .7f, seed) * 2 - 1), press = ink == Ink.Print ? 1 : .80f + .30f * Noise(n * .23f, seed + 9); n++;
                GlyphBitmap shape; lock (Shapes) if (!Shapes.TryGetValue((glyph.Font, glyph.Glyph, (int)(glyph.Size * 4)), out shape!)) Shapes[(glyph.Font, glyph.Glyph, (int)(glyph.Size * 4))] = shape = glyph.Font.Rasterize(glyph.Glyph, glyph.Size);
                Stamp(shape, (int)(x + glyph.X) + shape.Left, (int)(y + glyph.Baseline + (glyph.X) * slope + wobble) + shape.Top, ink, strong * press, t);
            }
        });
        return y + words.Height;
    }
    public static float Width(string text, Typeface face, float size) => TextLayout.Create(text, new(face, size)).Width;

    private void Stamp(GlyphBitmap shape, int left, int top, Ink ink, float strong, float time)
    {
        byte when = (byte)Math.Clamp(time, 0, 255);
        for (int v = -3; v < shape.Height + 3; v++)
        {
            int y = top + v; if (y < 0 || y >= Tall) continue;
            for (int u = -3; u < shape.Width + 3; u++)
            {
                int x = left + u; if (x < 0 || x >= Wide) continue; int i = (y * Wide + x) * 4; float c = (uint)u < shape.Width && (uint)v < shape.Height ? shape.Coverage[v * shape.Width + u] : 0; Mark(i, (int)ink, c * strong, when);
            }
        }
    }
    private void Mark(int i, int channel, float c, byte when)
    {
        // Paper next to a mark takes its time too, so that nothing of it shows before it is written.
        if (c <= .004f) { if (Pixels[i] + Pixels[i + 1] + Pixels[i + 2] == 0 && Pixels[i + 3] == 0) Pixels[i + 3] = when; return; }
        float old = Pixels[i + channel] / 255f; Pixels[i + channel] = (byte)(255 * Min(1, old + (1 - old) * c)); if (old < .25f) Pixels[i + 3] = when;
    }

    /// <summary>A line drawn by hand through points in pixels.</summary>
    public void Line(ReadOnlySpan<Vector2> points, float thick = 4, Ink ink = Ink.Pencil, float strong = .8f, float pace = .25f, float shake = 2)
    {
        var way = points.ToArray(); Add(pace, (from, to) =>
        {
            for (int k = 1; k < way.Length; k++)
            {
                Vector2 a = way[k - 1], b = way[k]; int parts = Math.Max(1, (int)((b - a).Length() / 24)); Vector2 Point(int p) { var q = Vector2.Lerp(a, b, p / (float)parts); return q + new Vector2(Noise(q.X * .02f, q.Y * .02f + 3) - .5f, Noise(q.X * .02f + 40, q.Y * .02f) - .5f) * 2 * shake; }
                for (int p = 0; p < parts; p++) { float t = (k - 1 + p / (float)parts) / (way.Length - 1); Rub(Point(p), Point(p + 1), thick / 2, strong * (.7f + .5f * Noise(p * .3f + k, 5)), strong * (.7f + .5f * Noise((p + 1) * .3f + k, 5)), (int)ink, (byte)Math.Clamp(from + (to - from) * t, 0, 255)); }
            }
        });
    }

    /// <summary>A drawing, from its first stroke to its last.</summary>
    public void Sketch(Drawing drawing, float x, float y, float wide, float seconds, float strong = 1, Ink ink = Ink.Pencil) => Add(seconds, (from, to) =>
    {
        for (int s = 0; s < drawing.Strokes.Length; s++)
        {
            var (thick, points) = drawing.Strokes[s]; byte when = (byte)Math.Clamp(from + (to - from) * s / drawing.Strokes.Length, 0, 255);
            for (int k = 1; k < points.Length; k++) Rub(new(x + points[k - 1].X * wide, y + points[k - 1].Y * wide), new(x + points[k].X * wide, y + points[k].Y * wide), thick * wide / 2000, points[k - 1].Z * strong, points[k].Z * strong, (int)ink, when);
        }
    });

    // A short straight touch of the pencil whose pressure changes from one end to the other.
    private void Rub(Vector2 a, Vector2 b, float half, float strongA, float strongB, int channel, byte when)
    {
        half = Max(half, .6f); var way = b - a; float square = Max(way.LengthSquared(), 1e-4f), reach = half + 3;
        int left = Math.Max(0, (int)(Min(a.X, b.X) - reach)), right = Math.Min(Wide - 1, (int)(Max(a.X, b.X) + reach + 1)), top = Math.Max(0, (int)(Min(a.Y, b.Y) - reach)), low = Math.Min(Tall - 1, (int)(Max(a.Y, b.Y) + reach + 1));
        for (int v = top; v <= low; v++) for (int u = left; u <= right; u++)
        {
            float px = u + .5f - a.X, py = v + .5f - a.Y, t = Math.Clamp((px * way.X + py * way.Y) / square, 0, 1), dx = px - way.X * t, dy = py - way.Y * t, far = Sqrt(dx * dx + dy * dy); if (far > reach) continue;
            Mark((v * Wide + u) * 4, channel, (strongA + (strongB - strongA) * t) * Math.Clamp(half + .5f - far, 0, 1), when);
        }
    }

    public static float Noise(float x, float y)
    {
        int i = (int)Floor(x), j = (int)Floor(y); float u = x - i, v = y - j; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v);
        static float H(int a, int b) { uint h = (uint)(a * 374761393 + b * 668265263); h = (h ^ (h >> 13)) * 1274126177; return (h ^ (h >> 16)) / (float)uint.MaxValue; }
        return (H(i, j) * (1 - u) + H(i + 1, j) * u) * (1 - v) + (H(i, j + 1) * (1 - u) + H(i + 1, j + 1) * u) * v;
    }
}
