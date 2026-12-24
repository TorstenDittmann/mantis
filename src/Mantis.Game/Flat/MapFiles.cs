using System.Globalization;
using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace Mantis.Game;

/// <summary>
/// Reads levels that Tiled and LDtk save: .tmx, .tmj, .ldtk and what mantis prepare packs into .map. The files that a map names, such as
/// tile sets and images, load through the same function by their path from the same root. Call it with a path like "Maps/cave.tmx".
/// </summary>
public static class MapFile
{
    /// <summary>What mantis prepare writes: a map with every file it names, one after the other. The map comes first.</summary>
    internal const string Packed = ".map";
    private static ReadOnlySpan<byte> Magic => "MMAP1\n"u8;
    private const int MaxText = 64 << 20;

    /// <summary>Read every level of a file with its images. A Tiled map is one level.</summary>
    public static IReadOnlyList<TileArt> Load(string path, Func<string, Stream?> open)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(open);
        if (path.EndsWith(Packed, StringComparison.OrdinalIgnoreCase))
        {
            using var stream = open(path) ?? throw new InvalidDataException($"'{path}' is missing.");
            using var memory = new MemoryStream();
            stream.CopyTo(memory);
            memory.Position = 0;
            var parts = Unpack(memory, path);
            return Load(parts[0].Name, name => parts.Find(p => p.Name == name) is { Data: { } data } ? new MemoryStream(data, writable: false) : null);
        }
        var files = new Files(open);
        try
        {
            return Path.GetExtension(path).ToLowerInvariant() switch
            {
                ".tmx" or ".tmj" or ".json" => [TiledFile.Read(path, files)],
                ".ldtk" => LdtkFile.Read(path, files),
                _ => throw new InvalidDataException($"'{path}' is not a map. Expected .tmx, .tmj or .ldtk.")
            };
        }
        catch (Exception e) when (e is ArgumentException or OverflowException or FormatException) { throw new InvalidDataException($"'{path}' is damaged. {e.Message}"); }
    }

    internal static byte[] Pack(IReadOnlyCollection<(string Name, byte[] Data)> parts)
    {
        var file = new MemoryStream();
        using var writer = new BinaryWriter(file);
        writer.Write(Magic);
        writer.Write(parts.Count);
        foreach (var (name, data) in parts)
        {
            writer.Write(name);
            writer.Write(data.Length);
            writer.Write(data);
        }
        return file.ToArray();
    }

    private static List<(string Name, byte[] Data)> Unpack(MemoryStream file, string path)
    {
        using var reader = new BinaryReader(file);
        var parts = new List<(string, byte[])>();
        try
        {
            if (!reader.ReadBytes(Magic.Length).AsSpan().SequenceEqual(Magic)) throw new InvalidDataException($"'{path}' is not a prepared map. Run mantis prepare again.");
            int count = reader.ReadInt32();
            for (int i = 0; i < count; i++)
            {
                string name = reader.ReadString();
                int length = reader.ReadInt32();
                if (length < 0 || length > file.Length - file.Position) throw new EndOfStreamException();
                parts.Add((name, reader.ReadBytes(length)));
            }
        }
        catch (Exception e) when (e is EndOfStreamException or FormatException) { throw new InvalidDataException($"'{path}' is damaged."); }
        return parts.Count > 0 && !parts[0].Item1.EndsWith(Packed, StringComparison.OrdinalIgnoreCase) ? parts : throw new InvalidDataException($"'{path}' is damaged.");
    }

    // The files around a map. Images are shared between its levels and tile sets.
    internal sealed class Files(Func<string, Stream?> open)
    {
        private readonly Dictionary<(string, uint?), Atlas> _images = [];

        /// <summary>A path that a file gives from its own folder.</summary>
        public static string Beside(string file, string relative)
        {
            if (relative.Contains(':') || relative.StartsWith('/')) throw new InvalidDataException($"'{file}' names '{relative}'. Expected a path from its own folder.");
            var parts = new List<string>(file.Split('/')[..^1]);
            foreach (string part in relative.Replace('\\', '/').Split('/'))
                if (part == "..")
                {
                    if (parts.Count == 0) throw new InvalidDataException($"'{file}' names '{relative}', which lies outside of the assets.");
                    parts.RemoveAt(parts.Count - 1);
                }
                else if (part is not ("" or ".")) parts.Add(part);
            return string.Join('/', parts);
        }

        public MemoryStream Open(string path)
        {
            using var stream = open(path) ?? throw new InvalidDataException($"'{path}' is missing.");
            var copy = new MemoryStream();
            var part = new byte[81920];
            for (int read; (read = stream.Read(part)) > 0;)
            {
                if (copy.Length + read > MaxText) throw new InvalidDataException($"'{path}' has more than 64 MiB.");
                copy.Write(part, 0, read);
            }
            copy.Position = 0;
            return copy;
        }

        /// <summary>A PNG, or the first frame of an Aseprite file. A key color becomes transparent.</summary>
        public Atlas Image(string path, uint? key = null)
        {
            if (_images.TryGetValue((path, key), out var image)) return image;
            using var stream = Open(path);
            switch (Path.GetExtension(path).ToLowerInvariant())
            {
                case ".png":
                    image = Assets.ReadPng(stream, 8192);
                    break;
                case ".ase" or ".aseprite":
                {
                    var sheet = AsepriteFile.Load(stream);
                    var pixels = new byte[sheet.Width * sheet.Height * 4];
                    var (source, x, y) = sheet.Pictures[0];
                    for (int row = 0; row < source.Height; row++)
                        sheet.Image.Pixels.AsSpan(((source.Y + row) * sheet.Image.Width + source.X) * 4, source.Width * 4).CopyTo(pixels.AsSpan(((y + row) * sheet.Width + x) * 4));
                    image = new(sheet.Width, sheet.Height, pixels);
                    break;
                }
                default: throw new InvalidDataException($"'{path}' is not a PNG or Aseprite image.");
            }
            if (key is { } color)
                for (int i = 0; i < image.Pixels.Length; i += 4)
                    if ((uint)(image.Pixels[i] << 16 | image.Pixels[i + 1] << 8 | image.Pixels[i + 2]) == color) image.Pixels[i + 3] = 0;
            _images.Add((path, key), image);
            return image;
        }
    }

    /// <summary>#RRGGBB or #AARRGGBB, with or without the sign.</summary>
    internal static Vector4 Color(string text)
    {
        string digits = text.TrimStart('#');
        if (digits.Length is not (6 or 8) || !uint.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out uint c)) throw new InvalidDataException($"'{text}' is not a color.");
        if (digits.Length == 6) c |= 0xFF000000;
        return new Vector4(c >> 16 & 255, c >> 8 & 255, c & 255, c >> 24) / 255;
    }

    /// <summary>A shape by the name that a designer writes: solid, ledge, ramp-up, ramp-down and their mirrors on a ceiling.</summary>
    internal static TileShape? Shape(string name) => name.Replace("-", "").Replace("_", "").Replace(" ", "").ToLowerInvariant() switch
    {
        "solid" => TileShape.Solid,
        "ledge" or "oneway" => TileShape.Ledge,
        "rampup" => TileShape.RampUp,
        "rampdown" => TileShape.RampDown,
        "ceilingrampup" => TileShape.RampDown.Flipped(TileFlip.Y),
        "ceilingrampdown" => TileShape.RampUp.Flipped(TileFlip.Y),
        _ => null
    };

    /// <summary>Cut a simple outline into convex pieces.</summary>
    internal static List<Vector2[]> Convex(IReadOnlyList<Vector2> outline)
    {
        var points = new List<Vector2>();
        foreach (var p in outline)
            if (points.Count == 0 || Vector2.Distance(points[^1], p) > 1e-4f) points.Add(p);
        if (points.Count > 1 && Vector2.Distance(points[0], points[^1]) <= 1e-4f) points.RemoveAt(points.Count - 1);
        static float Turn(Vector2 a, Vector2 b, Vector2 c) => (b.X - a.X) * (c.Y - b.Y) - (b.Y - a.Y) * (c.X - b.X);
        float area = 0;
        for (int i = 0; i < points.Count; i++) area += points[i].X * points[(i + 1) % points.Count].Y - points[i].Y * points[(i + 1) % points.Count].X;
        if (area < 0) points.Reverse();
        const float flat = 1e-5f;
        List<Vector2> Clean(List<Vector2> p)
        {
            for (int i = 0; i < p.Count && p.Count > 2;)
                if (MathF.Abs(Turn(p[(i + p.Count - 1) % p.Count], p[i], p[(i + 1) % p.Count])) <= flat) p.RemoveAt(i);
                else i++;
            return p;
        }
        bool Bulges(List<Vector2> p)
        {
            for (int i = 0; i < p.Count; i++)
                if (Turn(p[i], p[(i + 1) % p.Count], p[(i + 2) % p.Count]) <= flat) return false;
            return p.Count <= 8;
        }
        points = Clean(points);
        if (points.Count < 3) return [];
        if (Bulges(points)) return [[.. points]];
        // Cut off one ear after the other, then join neighbors while the result stays convex.
        var pieces = new List<List<Vector2>>();
        var rest = new List<Vector2>(points);
        while (rest.Count > 3)
        {
            int ear = -1;
            for (int i = 0; i < rest.Count && ear < 0; i++)
            {
                Vector2 a = rest[(i + rest.Count - 1) % rest.Count], b = rest[i], c = rest[(i + 1) % rest.Count];
                if (Turn(a, b, c) <= flat) continue;
                bool clear = true;
                foreach (var p in rest)
                    if (p != a && p != b && p != c && Turn(a, b, p) >= 0 && Turn(b, c, p) >= 0 && Turn(c, a, p) >= 0) clear = false;
                if (clear) ear = i;
            }
            if (ear < 0) throw new InvalidDataException("A collision shape crosses itself.");
            pieces.Add([rest[(ear + rest.Count - 1) % rest.Count], rest[ear], rest[(ear + 1) % rest.Count]]);
            rest.RemoveAt(ear);
            Clean(rest);
        }
        if (rest.Count == 3) pieces.Add(rest);
        for (int i = 0; i < pieces.Count; i++)
            for (int j = i + 1; j < pieces.Count; j++)
                if (Joined(pieces[i], pieces[j]) is { } both && Bulges(both))
                {
                    pieces[i] = both;
                    pieces.RemoveAt(j);
                    j = i;
                }
        return [.. pieces.Select(p => p.ToArray())];

        List<Vector2>? Joined(List<Vector2> a, List<Vector2> b)
        {
            for (int i = 0; i < a.Count; i++)
                for (int j = 0; j < b.Count; j++)
                {
                    if (a[i] != b[(j + 1) % b.Count] || a[(i + 1) % a.Count] != b[j]) continue;
                    var both = new List<Vector2>();
                    for (int k = 1; k <= a.Count; k++) both.Add(a[(i + k) % a.Count]);
                    for (int k = 2; k < b.Count; k++) both.Add(b[(j + k) % b.Count]);
                    return Clean(both);
                }
            return null;
        }
    }
}
