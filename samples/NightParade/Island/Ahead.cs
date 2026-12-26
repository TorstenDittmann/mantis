using System.IO.Compression;
using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Core;
using Mantis.Game;

namespace MantisProject.Island;

/// <summary>
/// What takes seconds to compute and never changes: the heights of the island at every second metre, and the place of every wild tree and boulder.
/// Art/island/ahead.cs writes it to Assets/Baked/island.ahead when prepare.sh runs. Without the file the game computes all of it, as slowly as before.
/// It is only for the picture. What a tick asks comes from <see cref="Ground"/> and <see cref="Forest"/>, which give the same places.
/// </summary>
internal static class Ahead
{
    public const string File = "Baked/island.ahead";
    private const int Version = 16, Left = -1152, Back = -704, Columns = 1536, Rows = 1504, Low = -48;
    private const float Fine = 128;
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private readonly record struct Tree(float X, float Z, ushort Foot, Half Radius, Half Height, Half Red, Half Green, Half Blue, ushort Turn, ushort Rank);

    private static readonly Lazy<(ushort[] Heights, byte[] Off, Tree[][] Trees)?> Made = new(Read);
    public static bool Ready => Made.Value != null;

    /// <summary>The land between its points at every second metre.</summary>
    public static float Height(float x, float z)
    {
        float u = x / 2 - Left, v = z / 2 - Back; int i = (int)u, k = (int)v;
        if (Made.Value is not { } made || !(u >= 0 && v >= 0 && i < Columns - 1 && k < Rows - 1)) return Isle.Shape(x, z);
        var h = made.Heights; int at = k * Columns + i; u -= i; v -= k; if (u == 0 && v == 0) return h[at] / Fine + Low;
        float a = h[at] + u * (h[at + 1] - h[at]), b = h[at + Columns] + u * (h[at + Columns + 1] - h[at + Columns]); return (a + v * (b - a)) / Fine + Low;
    }

    /// <summary>Metres from the edge of what feet keep free, up to twelve.</summary>
    public static float Off(float x, float z)
    {
        float u = x / 2 - Left, v = z / 2 - Back; int i = (int)u, k = (int)v; if (Made.Value is not { } made || !(u >= 0 && v >= 0 && i < Columns - 1 && k < Rows - 1)) return Woods.Free(x, z);
        var h = made.Off; int at = k * Columns + i; u -= i; v -= k; float a = h[at] + u * (h[at + 1] - h[at]), b = h[at + Columns] + u * (h[at + Columns + 1] - h[at + Columns]); return (a + v * (b - a)) / 20;
    }

    /// <summary>The places of one kind of tree, for a shape that is this wide and this tall, and those that somebody chose by hand. Together they cost one draw where two lists cost two.</summary>
    public static ScatterSource Places(int kind, float radius, float height, Func<ScatterPoint, ScatterPoint> more, bool stone = false, PlacedPlant[]? own = null)
    {
        if (Made.Value is not { } made) return Forest.Of(kind, radius, height, more);
        return new PlacedPlants([.. own ?? [], .. made.Trees[kind].Select(t =>
        {
            float r = (float)t.Radius, tall = (float)t.Height / height * radius / r, rank = t.Rank / 65535f; Vector3 tint = new((float)t.Red, (float)t.Green, (float)t.Blue);
            if (stone) (tall, tint) = more(new ScatterPoint(new(t.X, 0, t.Z), Vector3.UnitY, 0, r, rank) { Stretch = tall }) is var p ? (p.Stretch, p.Tint) : default;
            return new PlacedPlant(t.X, t.Z) { Height = t.Foot / Fine + Low, Turn = t.Turn / 65536f, Scale = r / radius, Stretch = tall, Rank = rank, Tint = tint, Rotation = stone ? null : Homes.LongWind.Leans(t.X, t.Z, t.Turn / 65536f) };
        })]);
    }

    /// <summary>Compute it all and write it.</summary>
    public static int Write(Stream to)
    {
        var heights = new ushort[Columns * Rows]; Backstage.For(0, Rows, k => { for (int i = 0; i < Columns; i++) heights[k * Columns + i] = Whole(Isle.Shape((i + Left) * 2, (k + Back) * 2)); });
        var off = new byte[heights.Length]; Backstage.For(0, Rows, k => { for (int i = 0; i < Columns; i++) off[k * Columns + i] = (byte)Math.Clamp(MathF.Round(Woods.Free((i + Left) * 2, (k + Back) * 2) * 20), 0, 240); });
        var trees = new Tree[Forest.Kinds][]; float[] flat = new float[TerrainTile.Stride * TerrainTile.Stride];
        Backstage.For(0, Forest.Kinds, kind =>
        {
            var found = new List<ScatterPoint>(); var places = Forest.Of(kind, 1, 1, kind < Forest.Boulders ? p => p with { Tint = Woods.Wear(kind, p) } : null);
            for (int z = Back / 16; z < (Back + Rows) / 16; z++) for (int x = Left / 16; x < (Left + Columns) / 16; x++) places.Collect(flat, new(x, z), 1, found);
            trees[kind] = [.. found.Select(p => new Tree(p.Position.X, p.Position.Z, Whole(Ground.Height(p.Position.X, p.Position.Z)), (Half)p.Scale, (Half)(p.Scale * p.Stretch), (Half)p.Tint.X, (Half)p.Tint.Y, (Half)p.Tint.Z, (ushort)(p.Turn * 65536), (ushort)MathF.Round(p.Rank * 65535)))];
        });
        // Each point only says how far it is from where its neighbors lead. Low and high bytes apart pack better.
        var low = new byte[heights.Length]; var high = new byte[heights.Length];
        for (int k = 0; k < Rows; k++) for (int i = 0; i < Columns; i++) { int at = k * Columns + i, d = heights[at] - Guess(heights, i, k); d = (short)d; d = d << 1 ^ d >> 31; (low[at], high[at]) = ((byte)d, (byte)(d >> 8)); }
        using var pack = new DeflateStream(to, CompressionLevel.SmallestSize, true); using var w = new BinaryWriter(pack); w.Write(Version); w.Write(low); w.Write(high); w.Write(off);
        foreach (var kind in trees) { w.Write(kind.Length); w.Write(MemoryMarshal.AsBytes(kind.AsSpan())); }
        return trees.Sum(t => t.Length);
    }

    private static ushort Whole(float height) => (ushort)Math.Clamp(MathF.Round((height - Low) * Fine), 0, 65535);
    private static int Guess(ushort[] h, int i, int k) { int at = k * Columns + i; return i == 0 ? k == 0 ? 0 : h[at - Columns] : k == 0 ? h[at - 1] : h[at - 1] + h[at - Columns] - h[at - Columns - 1]; }

    private static (ushort[], byte[], Tree[][])? Read()
    {
        using var file = Assets.Open(typeof(ProjectGame).Assembly, File); if (file == null) return null;
        using var pack = new DeflateStream(file, CompressionMode.Decompress); using var r = new BinaryReader(pack); if (r.ReadInt32() != Version) return null;
        var low = r.ReadBytes(Columns * Rows); var high = r.ReadBytes(Columns * Rows); var off = r.ReadBytes(Columns * Rows); var heights = new ushort[low.Length];
        for (int k = 0; k < Rows; k++) for (int i = 0; i < Columns; i++) { int at = k * Columns + i, d = low[at] | high[at] << 8; heights[at] = (ushort)(Guess(heights, i, k) + (d >> 1 ^ -(d & 1))); }
        var trees = new Tree[Forest.Kinds][]; foreach (ref var kind in trees.AsSpan()) { kind = new Tree[r.ReadInt32()]; pack.ReadExactly(MemoryMarshal.AsBytes(kind.AsSpan())); }
        return (heights, off, trees);
    }
}
