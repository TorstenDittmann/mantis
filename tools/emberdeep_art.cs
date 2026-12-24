// Draw the pixel art of samples/Emberdeep: the tile set as a PNG for Tiled, and the figures as Aseprite files.
// Usage: dotnet run tools/emberdeep_art.cs
#:property PublishAot=false
using System.Buffers.Binary;
using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Text;

string art = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Here())!, "..", "samples", "Emberdeep", "Art"));
Directory.CreateDirectory(Path.Combine(art, "maps"));
File.WriteAllBytes(Path.Combine(art, "maps", "mine.png"), Tiles.Draw().Png());
File.WriteAllBytes(Path.Combine(art, "maps", "far.png"), Tiles.Far().Png());
File.WriteAllBytes(Path.Combine(art, "keeper.aseprite"), Keeper.Draw().Save());
File.WriteAllBytes(Path.Combine(art, "things.aseprite"), Things.Draw().Save());
Console.WriteLine($"Wrote four files under {art}");

static string Here([CallerFilePath] string path = "") => path;

internal static class Ink
{
    public static readonly uint[] Rock = [0x15121F, 0x211C2E, 0x322A40, 0x463B55, 0x64546F, 0x8C7890, 0xB9A3AE];
    public static readonly uint[] Wood = [0x2A1A1C, 0x4A2C26, 0x744632, 0xA06A42, 0xC99A5E];
    public static readonly uint[] Moss = [0x24382F, 0x3C5A3A, 0x68894A, 0xA6BC62];
    public static readonly uint[] Iron = [0x1B1C28, 0x343848, 0x5A6072, 0x8D93A0, 0xC3C8CC];
    public static readonly uint[] Fire = [0x8E2430, 0xDB4B2C, 0xFF8F35, 0xFFCB5C, 0xFFF4C2];
    public static readonly uint[] Brick = [0x14131F, 0x1B1A29, 0x242236, 0x2D2A42];

    // The same number for the same cell every time.
    public static int Hash(int x, int y, int salt = 0)
    {
        uint h = (uint)x * 374761393u + (uint)y * 668265263u + (uint)salt * 2246822519u;
        h = (h ^ h >> 13) * 1274126177u;
        return (int)((h ^ h >> 16) & 0x7FFFFFFF);
    }
}

internal sealed class Picture(int width, int height)
{
    public readonly int Width = width, Height = height;
    public readonly byte[] Pixels = new byte[width * height * 4];

    public void Set(int x, int y, uint rgb, int alpha = 255)
    {
        if (x < 0 || y < 0 || x >= Width || y >= Height) return;
        int i = (y * Width + x) * 4;
        (Pixels[i], Pixels[i + 1], Pixels[i + 2], Pixels[i + 3]) = ((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, (byte)alpha);
    }

    public bool Has(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height && Pixels[(y * Width + x) * 4 + 3] != 0;

    public void Fill(int x, int y, int w, int h, uint rgb)
    {
        for (int j = y; j < y + h; j++)
            for (int i = x; i < x + w; i++) Set(i, j, rgb);
    }

    /// <summary>Stamp rows of letters. A dot is empty.</summary>
    public void Stamp(int x, int y, Func<char, uint> ink, params string[] rows)
    {
        for (int j = 0; j < rows.Length; j++)
            for (int i = 0; i < rows[j].Length; i++)
                if (rows[j][i] is not ('.' or ' ')) Set(x + i, y + j, ink(rows[j][i]));
    }

    /// <summary>A dark line around everything, inside the picture.</summary>
    public Picture Outlined(uint rgb)
    {
        var around = new List<(int, int)>();
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                if (!Has(x, y) && (Has(x - 1, y) || Has(x + 1, y) || Has(x, y - 1) || Has(x, y + 1))) around.Add((x, y));
        foreach (var (x, y) in around) Set(x, y, rgb);
        return this;
    }

    public byte[] Png()
    {
        using var file = new MemoryStream();
        file.Write([137, 80, 78, 71, 13, 10, 26, 10]);
        var head = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(head, Width);
        BinaryPrimitives.WriteInt32BigEndian(head.AsSpan(4), Height);
        (head[8], head[9]) = (8, 6);
        Chunk("IHDR", head);
        var rows = new byte[Height * (Width * 4 + 1)];
        for (int y = 0; y < Height; y++) Pixels.AsSpan(y * Width * 4, Width * 4).CopyTo(rows.AsSpan(y * (Width * 4 + 1) + 1));
        Chunk("IDAT", Aseprite.Pack(rows));
        Chunk("IEND", []);
        return file.ToArray();

        void Chunk(string name, byte[] data)
        {
            byte[] body = [.. Encoding.ASCII.GetBytes(name), .. data];
            var number = new byte[4];
            BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
            file.Write(number);
            file.Write(body);
            uint crc = 0xFFFFFFFF;
            foreach (byte b in body)
            {
                crc ^= b;
                for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? crc >> 1 ^ 0xEDB88320 : crc >> 1;
            }
            BinaryPrimitives.WriteUInt32BigEndian(number, ~crc);
            file.Write(number);
        }
    }
}

// The file format: https://github.com/aseprite/aseprite/blob/main/docs/ase-file-specs.md
internal sealed class Aseprite(int width, int height, int pivotX, int pivotY)
{
    private readonly List<(Picture Picture, int Milliseconds, string Events)> _frames = [];
    private readonly List<(string Name, int From, int To, int Repeat)> _tags = [];

    public void Clip(string name, int milliseconds, IEnumerable<Picture> pictures, int repeat = 0, params (int Picture, string Name)[] events)
    {
        int from = _frames.Count, i = 0;
        foreach (var picture in pictures)
        {
            _frames.Add((picture, milliseconds, string.Join(',', events.Where(e => e.Picture == i).Select(e => e.Name))));
            i++;
        }
        _tags.Add((name, from, _frames.Count - 1, repeat));
    }

    public static byte[] Pack(byte[] data)
    {
        using var packed = new MemoryStream();
        using (var zlib = new ZLibStream(packed, CompressionLevel.SmallestSize, leaveOpen: true)) zlib.Write(data);
        return packed.ToArray();
    }

    public byte[] Save()
    {
        using var file = new MemoryStream();
        using var writer = new BinaryWriter(file);
        writer.Write(new byte[128]);
        for (int f = 0; f < _frames.Count; f++)
        {
            var (picture, time, events) = _frames[f];
            var chunks = new List<byte[]>();
            if (f == 0)
            {
                // Visible, editable, a normal layer.
                chunks.Add(Chunk(0x2004, w => { w.Write((ushort)3); w.Write(new byte[8]); w.Write((ushort)0); w.Write((byte)255); w.Write(new byte[3]); Text(w, "art"); }));
                chunks.Add(Chunk(0x2018, w =>
                {
                    w.Write((ushort)_tags.Count);
                    w.Write(new byte[8]);
                    foreach (var tag in _tags)
                    {
                        w.Write((ushort)tag.From);
                        w.Write((ushort)tag.To);
                        w.Write((byte)0);
                        w.Write((ushort)tag.Repeat);
                        w.Write(new byte[10]);
                        Text(w, tag.Name);
                    }
                }));
                chunks.Add(Chunk(0x2022, w =>
                {
                    w.Write(1);
                    w.Write(2);
                    w.Write(0);
                    Text(w, "pivot");
                    foreach (int v in new[] { 0, 0, 0, width, height, pivotX, pivotY }) w.Write(v);
                }));
            }
            chunks.Add(Chunk(0x2005, w =>
            {
                w.Write((ushort)0);
                w.Write((short)0);
                w.Write((short)0);
                w.Write((byte)255);
                w.Write((ushort)2);
                w.Write(new byte[7]);
                w.Write((ushort)picture.Width);
                w.Write((ushort)picture.Height);
                w.Write(Pack(picture.Pixels));
            }));
            if (events != "") chunks.Add(Chunk(0x2020, w => { w.Write(1); Text(w, events); }));
            writer.Write(16 + chunks.Sum(c => c.Length));
            writer.Write((ushort)0xF1FA);
            writer.Write((ushort)chunks.Count);
            writer.Write((ushort)time);
            writer.Write((ushort)0);
            writer.Write(chunks.Count);
            foreach (var chunk in chunks) writer.Write(chunk);
        }
        writer.Flush();
        file.Position = 0;
        writer.Write((uint)file.Length);
        writer.Write((ushort)0xA5E0);
        foreach (int v in new[] { _frames.Count, width, height, 32 }) writer.Write((ushort)v);
        writer.Write(1);
        writer.Write((ushort)100);
        file.Position = 34;
        writer.Write((byte)1);
        writer.Write((byte)1);
        writer.Flush();
        return file.ToArray();

        static void Text(BinaryWriter w, string text)
        {
            w.Write((ushort)Encoding.UTF8.GetByteCount(text));
            w.Write(Encoding.UTF8.GetBytes(text));
        }
        static byte[] Chunk(ushort type, Action<BinaryWriter> fill)
        {
            using var body = new MemoryStream();
            using var w = new BinaryWriter(body);
            w.Write(0);
            w.Write(type);
            fill(w);
            w.Flush();
            body.Position = 0;
            w.Write((int)body.Length);
            w.Flush();
            return body.ToArray();
        }
    }
}

internal static class Tiles
{
    private const int T = 16, Columns = 16;

    public static Picture Draw()
    {
        var sheet = new Picture(Columns * T, 6 * T);
        int tile = 0;
        // The 47 tiles in the order of AutoTile.FromBlob: bits clockwise from the top say where rock goes on.
        for (int sides = 0; sides < 256; sides++)
        {
            bool Whole(int corner, int a, int b) => (sides & corner) == 0 || (sides & a) != 0 && (sides & b) != 0;
            if (Whole(2, 1, 4) && Whole(8, 4, 16) && Whole(32, 16, 64) && Whole(128, 64, 1)) Rock(sheet, tile++, sides);
        }
        for (int i = 0; i < 3; i++) Plank(sheet, 48 + i, i);
        Spikes(sheet, 51);
        for (int i = 0; i < 3; i++) Tuft(sheet, 52 + i, i);
        for (int i = 0; i < 3; i++) Root(sheet, 55 + i, i);
        for (int i = 0; i < 2; i++) Mushroom(sheet, 58 + i, i);
        Chain(sheet, 60);
        Rubble(sheet, 61);
        Ramp(sheet, 62, up: true);
        Ramp(sheet, 63, up: false);
        for (int i = 0; i < 6; i++) Bricks(sheet, 64 + i, i);
        Beam(sheet, 70, upright: true);
        Beam(sheet, 71, upright: false);
        Brace(sheet, 72, left: true);
        Brace(sheet, 73, left: false);
        return sheet;
    }

    // Stones that repeat every 16 pixels: the nearest of a few points, and how close the second one is.
    private static (int Stone, float Gap) Stone(int x, int y)
    {
        float first = 1e9f, second = 1e9f;
        int stone = 0;
        for (int i = 0; i < 6; i++)
        {
            int px = Ink.Hash(i, 1, 5) % 16, py = Ink.Hash(i, 2, 5) % 16;
            int dx = Math.Abs(x - px), dy = Math.Abs(y - py);
            (dx, dy) = (Math.Min(dx, 16 - dx), Math.Min(dy, 16 - dy));
            float d = MathF.Sqrt(dx * dx + dy * dy * 1.6f);
            if (d < first) (second, first, stone) = (first, d, i);
            else if (d < second) second = d;
        }
        return (stone, second - first);
    }

    private static uint RockColor(int x, int y, float depth)
    {
        var (stone, gap) = Stone(x & 15, y & 15);
        // Bright at the rim, then darker with the depth.
        float light = depth < 1 ? 5 : depth < 2 ? 4 : depth < 5 ? 3.1f : depth < 8 ? 2.2f : 1.4f;
        if (depth >= 2) light += gap < 1.1f ? -1.2f : (stone % 3 - 1) * .45f;
        if (Ink.Hash(x, y, 9) % 23 == 0) light -= .8f;
        return Ink.Rock[Math.Clamp((int)MathF.Round(light), 0, 6)];
    }

    private static void Rock(Picture sheet, int tile, int sides)
    {
        int left = tile % Columns * T, top = tile / Columns * T;
        for (int y = 0; y < T; y++)
            for (int x = 0; x < T; x++)
            {
                // The rim wobbles by a pixel, the same on both sides of a seam because it only depends on the way along it.
                float depth = 20;
                int waveX = Ink.Hash(x / 3, 7) % 2, waveY = Ink.Hash(y / 3, 8) % 2;
                if ((sides & 1) == 0) depth = MathF.Min(depth, y - waveX * .5f);
                if ((sides & 16) == 0) depth = MathF.Min(depth, 15 - y);
                if ((sides & 4) == 0) depth = MathF.Min(depth, 15 - x + waveY * .4f);
                if ((sides & 64) == 0) depth = MathF.Min(depth, x + waveY * .4f);
                float Corner(int cx, int cy) => MathF.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                if ((sides & 5) == 5 && (sides & 2) == 0) depth = MathF.Min(depth, Corner(16, -1));
                if ((sides & 20) == 20 && (sides & 8) == 0) depth = MathF.Min(depth, Corner(16, 16));
                if ((sides & 80) == 80 && (sides & 32) == 0) depth = MathF.Min(depth, Corner(-1, 16));
                if ((sides & 65) == 65 && (sides & 128) == 0) depth = MathF.Min(depth, Corner(-1, -1));
                // Free corners are round.
                bool cut = (sides & 65) == 0 && x + y < 2 || (sides & 5) == 0 && 15 - x + y < 2 || (sides & 20) == 0 && 30 - x - y < 2 || (sides & 80) == 0 && x + 15 - y < 2;
                if (cut) continue;
                uint color = RockColor(x, y, depth);
                // Moss grows on top and hangs over the edge.
                int hang = 2 + Ink.Hash(x, 3) % 3;
                if ((sides & 1) == 0 && y < hang) color = Ink.Moss[y == 0 ? 3 : y < hang - 1 ? 2 : 1];
                sheet.Set(left + x, top + y, color);
            }
    }

    private static void Ramp(Picture sheet, int tile, bool up)
    {
        int left = tile % Columns * T, top = tile / Columns * T;
        for (int y = 0; y < T; y++)
            for (int x = 0; x < T; x++)
            {
                int line = up ? 15 - x : x, depth = y - line;
                if (depth < 0) continue;
                int hang = 2 + Ink.Hash(x, 3) % 3;
                sheet.Set(left + x, top + y, depth < hang ? Ink.Moss[depth == 0 ? 3 : depth < hang - 1 ? 2 : 1] : RockColor(x, y, depth * .7f));
            }
    }

    private static void Plank(Picture sheet, int tile, int part)
    {
        int left = tile % Columns * T, top = tile / Columns * T;
        for (int x = 0; x < T; x++)
        {
            if (part == 0 && x < 1 || part == 2 && x > 14) continue;
            for (int y = 0; y < 5; y++)
            {
                int shade = y == 0 ? 4 : y == 1 ? 3 : y < 4 ? 2 : 1;
                if (x % 8 == 7 && y > 0) shade = 1;
                if (Ink.Hash(x / 3, y, part) % 5 == 0 && y is > 0 and < 4) shade--;
                sheet.Set(left + x, top + y, Ink.Wood[shade]);
            }
        }
        // A bracket at both ends.
        if (part != 1)
            for (int i = 0; i < 6; i++) sheet.Fill(left + (part == 0 ? 2 + i / 2 : 12 - i / 2), top + 5 + i, 2, 1, Ink.Wood[i == 0 ? 2 : 1]);
        if (part != 1) sheet.Set(left + (part == 0 ? 3 : 12), top + 2, Ink.Iron[3]);
    }

    private static void Spikes(Picture sheet, int tile)
    {
        int left = tile % Columns * T, top = tile / Columns * T;
        for (int s = 0; s < 4; s++)
        {
            int height = 9 + Ink.Hash(s, 4) % 4;
            for (int y = 0; y < height; y++)
            {
                int half = (y + 2) / 5;
                for (int x = -half; x <= half; x++) sheet.Set(left + 2 + s * 4 + x, top + 16 - height + y, Ink.Iron[x < 0 || half == 0 ? 4 : x == 0 ? 3 : 2]);
            }
        }
        sheet.Fill(left, top + 14, 16, 2, Ink.Iron[1]);
    }

    private static void Tuft(Picture sheet, int tile, int kind)
    {
        int left = tile % Columns * T, top = tile / Columns * T;
        for (int i = 0; i < 7; i++)
        {
            int x = 1 + Ink.Hash(i, kind, 11) % 14, height = 2 + Ink.Hash(i, kind, 12) % (4 + kind), lean = Ink.Hash(i, kind, 13) % 3 - 1;
            for (int y = 0; y < height; y++) sheet.Set(left + x + (y > height / 2 ? lean : 0), top + 15 - y, Ink.Moss[y == height - 1 ? 3 : y > height / 2 ? 2 : 1]);
        }
    }

    private static void Root(Picture sheet, int tile, int kind)
    {
        int left = tile % Columns * T, top = tile / Columns * T;
        for (int i = 0; i < 4; i++)
        {
            int x = 2 + Ink.Hash(i, kind, 21) % 12, length = 5 + Ink.Hash(i, kind, 22) % 10;
            for (int y = 0; y < length; y++)
            {
                if (y % 4 == 3) x += Ink.Hash(i, y, 23 + kind) % 3 - 1;
                sheet.Set(left + x, top + y, y < length - 2 ? Ink.Moss[i % 2] : Ink.Moss[2]);
            }
        }
    }

    private static void Mushroom(Picture sheet, int tile, int kind)
    {
        int left = tile % Columns * T, top = tile / Columns * T;
        uint C(char c) => c switch { 'a' => 0x2C6E78, 'b' => 0x4FB3AE, 'c' => 0xA8F0DC, 's' => 0x8C7890, _ => 0xC9B8C0 };
        if (kind == 0) sheet.Stamp(left + 2, top + 7, C, "...bbb......", "..bcbcb.....", ".abbbbba....", "...sS...bb..", "...sS..bcbb.", "...sS..abba.", "...sS...s...", "...sS...s...", "..ssS...s...");
        else sheet.Stamp(left + 5, top + 11, C, "..bb..", ".bcbb.", ".abba.", "..s...", "..s...");
    }

    private static void Chain(Picture sheet, int tile)
    {
        int left = tile % Columns * T, top = tile / Columns * T;
        for (int y = 0; y < T; y += 4) sheet.Stamp(left + 6, top + y, c => Ink.Iron[c - '0'], ".32.", "3..1", "3..1", ".21.");
    }

    private static void Rubble(Picture sheet, int tile) => sheet.Stamp(tile % Columns * T, tile / Columns * T + 11, c => Ink.Rock[c - '0'],
        "................", ".....454........", "....55443.......", ".4544433333.45..", "444333322333443.");

    private static void Bricks(Picture sheet, int tile, int kind)
    {
        int left = tile % Columns * T, top = tile / Columns * T;
        for (int y = 0; y < T; y++)
            for (int x = 0; x < T; x++)
            {
                int row = y / 4, shift = row % 2 * 4, brick = (x + shift & 15) / 8;
                bool joint = y % 4 == 3 || (x + shift) % 8 == 7;
                int shade = joint ? 0 : 1 + (Ink.Hash(brick, row, 31) % 3 == 0 ? 1 : 0) + (y % 4 == 0 && Ink.Hash(x, y, kind) % 3 == 0 ? 1 : 0);
                // Some bricks are missing.
                if (kind >= 4 && !joint && Ink.Hash(brick, row, 40 + kind) % 3 == 0) shade = 0;
                sheet.Set(left + x, top + y, Ink.Brick[shade]);
            }
    }

    private static void Beam(Picture sheet, int tile, bool upright)
    {
        int left = tile % Columns * T, top = tile / Columns * T;
        for (int along = 0; along < T; along++)
            for (int across = 0; across < 8; across++)
            {
                int shade = across is 0 or 7 ? 0 : across == 1 ? 2 : across < 4 ? 1 : Ink.Hash(across, along / 5, 51) % 4 == 0 ? 0 : 1;
                sheet.Set(left + (upright ? 4 + across : along), top + (upright ? along : 4 + across), Dim(Ink.Wood[shade]));
            }
    }

    private static void Brace(Picture sheet, int tile, bool left)
    {
        int x0 = tile % Columns * T, top = tile / Columns * T;
        for (int y = 0; y < T; y++)
            for (int k = 0; k < 5; k++)
            {
                int x = (left ? 15 - y : y) + k - 2;
                if (x is >= 0 and < T) sheet.Set(x0 + x, top + y, Dim(Ink.Wood[k is 0 or 4 ? 0 : 1]));
            }
    }

    // Behind the play, so darker than the planks that hold.
    private static uint Dim(uint c) => ((c >> 16 & 255) * 3 / 5 << 16) | ((c >> 8 & 255) * 3 / 5 << 8) | (c & 255) * 7 / 10;

    /// <summary>Far columns of rock, which repeat sideways and down.</summary>
    public static Picture Far()
    {
        const int size = 128;
        var picture = new Picture(size, size);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float a = x * MathF.Tau / size, b = y * MathF.Tau / size;
                float wave = MathF.Sin(a * 3 + MathF.Sin(b) * 1.2f) + .6f * MathF.Sin(a * 7 + MathF.Sin(b * 2)) + .25f * MathF.Sin(b * 5 + a * 2);
                picture.Set(x, y, wave > .75f ? 0x1C1930u : wave > .1f ? 0x151325u : 0x100E1Cu);
            }
        return picture;
    }
}

internal static class Keeper
{
    private const uint Line = 0x140F1B;

    private static uint C(char c) => c switch
    {
        'H' => 0x7C2D34, 'h' => 0xA9433C, 'D' => 0x4E1D2A, 'F' => 0xE2A97C, 'f' => 0xB97A5A, 'E' => 0x241822,
        'C' => 0x7C2D34, 'c' => 0xA9433C, 'd' => 0x4E1D2A, 'B' => 0xC99A5E, 'b' => 0x744632, 'P' => 0x3B4260, 'p' => 0x2A2E48,
        'S' => 0x744632, 's' => 0x4A2C26, _ => 0xFF00FF
    };

    private static readonly string[] Head = ["...hhhh...", "..hHHHHh..", ".hHHDDDDD.", ".HHDFFFFF.", ".HHDFEFEF.", ".HHDFFFFf.", "..HHDffff."];
    private static readonly string[] Coat = ["..CCccc...", ".CCCccccF.", ".dCCCcccFF", ".dCCCCcc..", ".dbbbbBb..", ".dCCCCCc.."];

    // Each leg pose: four rows below the coat.
    private static readonly string[][] Run =
    [
        ["..PPPPP...", ".pp...PP..", "sp.....PS.", "s.......S."],
        ["..PPPP....", "..pPPP....", ".ss.PP....", "....SS...."],
        ["..PPPP....", "...PPp....", "...PP.p...", "...SS.s..."],
        ["..PPPPP...", ".PP...pp..", "SP.....ps.", "S.......s."],
        ["..PPPP....", "..PPpp....", ".SS.pp....", "....ss...."],
        ["..PPPP....", "...ppP....", "...pp.P...", "...ss.S..."]
    ];
    private static readonly string[] Stand = ["..PPPP....", "..PPpp....", "..PP.pp...", "..SS.ss..."];
    private static readonly string[] Rise = ["..PPPPP...", "..pp.PPS..", "..pp......", "..ss......"];
    private static readonly string[] Drop = ["..PPPPP...", ".pp...PP..", ".ss...PS..", ".........."];

    private static Picture Make(string[] legs, int down = 0, int lean = 0, bool blink = false)
    {
        var picture = new Picture(24, 24);
        string[] head = blink ? [.. Head.Select(r => r.Replace('E', 'f'))] : Head;
        picture.Stamp(7 + lean, 6 + down, C, head);
        picture.Stamp(7, 13 + down, C, Coat);
        picture.Stamp(7, 19 + down, C, down > 0 ? legs[..(4 - down)] : legs);
        return picture.Outlined(Line);
    }

    public static Aseprite Draw()
    {
        var file = new Aseprite(24, 24, 12, 23);
        file.Clip("idle", 450, [Make(Stand), Make(Stand, 1), Make(Stand), Make(Stand, 1, 0, true)]);
        file.Clip("run", 80, Run.Select((legs, i) => Make(legs, i % 3 == 1 ? 1 : 0, 1)), 0, (0, "step"), (3, "step"));
        file.Clip("jump", 100, [Make(Rise)]);
        file.Clip("fall", 100, [Make(Drop)]);
        file.Clip("land", 60, [Make(Stand, 2), Make(Stand, 1)], 1);
        return file;
    }
}

internal static class Things
{
    private const int Size = 48;

    private static Picture At(Action<Picture> draw)
    {
        var picture = new Picture(Size, Size);
        draw(picture);
        return picture;
    }

    public static Aseprite Draw()
    {
        var file = new Aseprite(Size, Size, 24, 48);
        file.Clip("brazier", 100, [At(Brazier)]);
        file.Clip("flame", 90, Enumerable.Range(0, 6).Select(i => At(p => Flame(p, i, 7, 17))));
        file.Clip("torch", 80, Enumerable.Range(0, 6).Select(i => At(p => Flame(p, i, 4, 10))));
        file.Clip("cinder", 110, Enumerable.Range(0, 6).Select(i => At(p => Cinder(p, i))));
        file.Clip("crate", 100, [At(Crate)]);
        file.Clip("lift", 100, [At(Lift)]);
        file.Clip("gate", 100, [At(Gate)]);
        file.Clip("plate", 100, [At(p => Plate(p, 4))]);
        file.Clip("pressed", 100, [At(p => Plate(p, 2))]);
        file.Clip("door", 100, [At(p => Door(p, false))]);
        file.Clip("open", 100, [At(p => Door(p, true))]);
        file.Clip("gloom", 130, Enumerable.Range(0, 6).Select(i => At(p => Gloom(p, i))));
        file.Clip("stick", 100, [At(p => { p.Fill(23, 40, 2, 8, Ink.Wood[2]); p.Fill(23, 40, 1, 8, Ink.Wood[3]); p.Fill(22, 39, 4, 3, Ink.Iron[2]); })]);
        return file;
    }

    private static void Brazier(Picture p)
    {
        for (int y = 0; y < 7; y++)
        {
            int half = 8 - y * y / 9;
            for (int x = -half; x < half; x++) p.Set(24 + x, 32 + y, Ink.Iron[y == 0 ? 3 : x < -half + 2 ? 3 : x > half - 4 ? 1 : 2]);
        }
        p.Fill(17, 32, 14, 1, Ink.Iron[0]);
        p.Fill(23, 39, 3, 6, Ink.Iron[2]);
        p.Fill(23, 39, 1, 6, Ink.Iron[3]);
        for (int i = 0; i < 4; i++)
        {
            p.Set(22 - i, 44 + i, Ink.Iron[2]);
            p.Set(26 + i, 44 + i, Ink.Iron[1]);
            p.Set(24, 44 + i, Ink.Iron[2]);
        }
        p.Outlined(0x110F19);
    }

    private static void Flame(Picture p, int frame, int half, int height)
    {
        float turn = frame * MathF.Tau / 6;
        for (int y = 0; y < height + 3; y++)
            for (int x = -half - 2; x <= half + 2; x++)
            {
                float up = y / (float)height, sway = MathF.Sin(turn + up * 3) * up * half * .45f;
                float width = half * MathF.Sqrt(MathF.Max(0, 1 - up)) * (.72f + .28f * MathF.Sin(up * 5 - turn * 2)) * MathF.Min(1, .55f + up * 3);
                float inside = 1 - MathF.Abs(x + .5f - sway) / MathF.Max(.01f, width);
                if (inside <= 0) continue;
                int heat = inside > .72f && up < .5f ? 4 : inside > .45f && up < .72f ? 3 : inside > .2f ? 2 : 1;
                p.Set(24 + x, 47 - y, Ink.Fire[heat]);
            }
        // A spark that leaves the tip.
        int rise = (frame * 2 + 1) % 7;
        p.Set(24 + (frame % 3 - 1) * 2, 47 - height - rise, Ink.Fire[rise < 4 ? 3 : 1]);
    }

    private static void Cinder(Picture p, int frame)
    {
        int bright = Math.Abs(frame - 3);
        for (int y = -4; y <= 4; y++)
            for (int x = -3; x <= 3; x++)
            {
                float d = MathF.Abs(x) / 3f + MathF.Abs(y) / 4f;
                if (d > 1.05f) continue;
                p.Set(24 + x, 42 + y, Ink.Fire[Math.Clamp((d > .8f ? 1 : x + y < -1 ? 4 : 3) - (bright > 1 && d < .8f ? 1 : 0), 0, 4)]);
            }
        p.Outlined(0x3A1220);
    }

    private static void Crate(Picture p)
    {
        p.Fill(17, 34, 14, 14, Ink.Wood[2]);
        for (int i = 0; i < 14; i++)
        {
            p.Set(17 + i, 34 + i, Ink.Wood[3]);
            p.Set(18 + i, 34 + i, Ink.Wood[1]);
        }
        for (int i = 0; i < 14; i++)
            foreach (int k in new[] { 0, 1, 12, 13 })
            {
                p.Set(17 + i, 34 + k, Ink.Wood[k is 0 ? 4 : k == 13 ? 1 : 3]);
                p.Set(17 + k, 34 + i, Ink.Wood[k is 0 ? 4 : k == 13 ? 1 : 3]);
            }
        foreach (var (x, y) in new[] { (18, 35), (29, 35), (18, 46), (29, 46) }) p.Set(x, y, Ink.Iron[4]);
    }

    private static void Lift(Picture p)
    {
        for (int x = 0; x < 48; x++)
            for (int y = 0; y < 7; y++) p.Set(x, 41 + y, y == 0 ? Ink.Wood[4] : y == 6 ? Ink.Wood[0] : x % 12 == 11 ? Ink.Wood[1] : Ink.Wood[y < 3 ? 3 : 2]);
        foreach (int x in new[] { 0, 22, 44 }) p.Fill(x, 41, 4, 7, Ink.Iron[2]);
        foreach (int x in new[] { 1, 23, 45 }) p.Set(x, 43, Ink.Iron[4]);
    }

    private static void Gate(Picture p)
    {
        for (int bar = 0; bar < 3; bar++)
        {
            p.Fill(18 + bar * 5, 0, 3, 48, Ink.Iron[2]);
            p.Fill(18 + bar * 5, 0, 1, 48, Ink.Iron[3]);
            p.Fill(20 + bar * 5, 0, 1, 48, Ink.Iron[1]);
        }
        foreach (int y in new[] { 4, 20, 36 }) p.Fill(16, y, 16, 3, Ink.Iron[1]);
        foreach (int y in new[] { 4, 20, 36 }) p.Fill(16, y, 16, 1, Ink.Iron[3]);
    }

    private static void Plate(Picture p, int height)
    {
        p.Fill(16, 48 - height, 16, height, Ink.Iron[2]);
        p.Fill(16, 48 - height, 16, 1, Ink.Fire[2]);
    }

    private static void Door(Picture p, bool open)
    {
        for (int y = 0; y < 48; y++)
            for (int x = 0; x < 48; x++)
            {
                // An arch of stone around two wings.
                float dx = x - 23.5f, dy = MathF.Min(0, y - 23.5f), d = MathF.Sqrt(dx * dx + dy * dy);
                if (d > 23.9f) continue;
                if (d > 17) p.Set(x, y, (y / 6 + (d > 20 ? 1 : 0)) % 2 == 0 ? Ink.Rock[4] : Ink.Rock[3]);
                else if (!open) p.Set(x, y, x is 23 or 24 ? Ink.Wood[0] : y % 14 < 2 ? Ink.Iron[2] : x % 5 == 0 ? Ink.Wood[1] : Ink.Wood[2]);
                else p.Set(x, y, y > 30 - (int)(dx * dx / 12) ? 0xFFE9B0u : y > 18 ? 0xFFC46Bu : 0xE8874Au);
                if (d is > 16 and <= 17) p.Set(x, y, Ink.Rock[0]);
            }
        if (open) return;
        // Six cold stones, which the game lights.
        for (int i = 0; i < 6; i++) p.Fill(9 + i * 5 + (i > 2 ? 1 : 0), 26, 3, 3, Ink.Rock[1]);
    }

    private static void Gloom(Picture p, int frame)
    {
        float turn = frame * MathF.Tau / 6;
        for (int y = 0; y < 20; y++)
            for (int x = -10; x <= 10; x++)
            {
                float half = y < 9 ? MathF.Sqrt(81 - (9 - y) * (9 - y)) * .9f : 8 + MathF.Sin(turn + y * .9f);
                int hem = 15 + (int)MathF.Round(2.4f * MathF.Sin(x * 1.1f + turn));
                if (MathF.Abs(x) > half || y > hem) continue;
                p.Set(24 + x, 26 + y, MathF.Abs(x) > half - 1.5f || y > hem - 2 ? 0x33264Au : 0x0D0A16u);
            }
    }
}
