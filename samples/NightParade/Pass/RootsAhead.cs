using System.IO.Compression;
using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject.Pass;

/// <summary>
/// The skin of the hall of roots, computed once. It takes one processor a quarter of a minute, and nobody shall stand before a hill without a door for so long. Art/island/ahead.cs writes it beside the island
/// when prepare.sh runs, and without the file the game computes it as before. prepare.sh knows from the words "float Stands(" that it has to look at this file, RootsShape.cs, RootsLook.cs and Grown.cs.
/// </summary>
internal static class RootsAhead
{
    public const string File = "Baked/island-roots.ahead";
    private const int Version = 1; private static readonly Vector3 Low = new(-24, -3, -16), Size = new(48, 18, 36);
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private readonly record struct Point(ushort X, ushort Y, ushort Z, short Nx, short Ny, short Nz, byte R, byte G, byte B, byte A, Half U, Half V);
    private static readonly Lazy<(Vertex[], uint[])[][]?> Made = new(Read);
    public static bool Ready => Made.Value != null;

    /// <summary>All pieces of one skin, or nothing if they have not been made ahead.</summary>
    public static (Vertex[] Points, uint[] Corners)[]? Of(bool outside, bool rough) => Made.Value?[(outside ? 1 : 0) + (rough ? 2 : 0)];

    public static void Write(Stream to)
    {
        using var pack = new DeflateStream(to, CompressionLevel.SmallestSize, true); using var w = new BinaryWriter(pack); w.Write(Version); static ushort Whole(float a, float low, float size) => (ushort)Math.Clamp(MathF.Round((a - low) / size * 65535), 0, 65535); static byte Eight(float c) => (byte)Math.Clamp(MathF.Round(c * 255), 0, 255);
        for (int which = 0; which < 4; which++)
        {
            var all = Roots.Skins((which & 1) != 0, (which & 2) != 0); w.Write(all.Length); foreach (var (points, corners) in all)
            {
                w.Write(points.Length); Columns(w, [.. points.Select(p => new Point(Whole(p.Position.X, Low.X, Size.X), Whole(p.Position.Y, Low.Y, Size.Y), Whole(p.Position.Z, Low.Z, Size.Z), (short)(p.Normal.X * 32767), (short)(p.Normal.Y * 32767), (short)(p.Normal.Z * 32767), Eight(p.Color.X), Eight(p.Color.Y), Eight(p.Color.Z), Eight(p.Color.W), (Half)p.UV.X, (Half)p.UV.Y))]);
                w.Write(corners.Length); int last = 0; foreach (uint c in corners) { w.Write7BitEncodedInt(((int)c - last) << 1 ^ ((int)c - last) >> 31); last = (int)c; }
            }
        }
    }
    // Neighbours are alike, so the same byte of all points lies together, each as the step from the one before. That packs better.
    private static void Columns(BinaryWriter w, Point[] points)
    {
        var raw = MemoryMarshal.AsBytes(points.AsSpan()).ToArray(); int wide = Marshal.SizeOf<Point>(); var to = new byte[raw.Length]; for (int c = 0; c < wide; c++) { byte last = 0; for (int i = 0; i < points.Length; i++) { byte now = raw[i * wide + c]; to[c * points.Length + i] = (byte)(now - last); last = now; } } w.Write(to);
    }

    private static (Vertex[], uint[])[][]? Read()
    {
        using var file = Assets.Open(typeof(ProjectGame).Assembly, File); if (file == null) return null; using var pack = new DeflateStream(file, CompressionMode.Decompress); using var r = new BinaryReader(new BufferedStream(pack, 1 << 16)); if (r.ReadInt32() != Version) return null; int wide = Marshal.SizeOf<Point>(); var made = new (Vertex[], uint[])[4][];
        for (int which = 0; which < 4; which++)
        {
            made[which] = new (Vertex[], uint[])[r.ReadInt32()]; for (int piece = 0; piece < made[which].Length; piece++)
            {
                int n = r.ReadInt32(); var bytes = r.ReadBytes(n * wide); var raw = new byte[bytes.Length]; for (int c = 0; c < wide; c++) { byte last = 0; for (int i = 0; i < n; i++) raw[i * wide + c] = last += bytes[c * n + i]; } var points = new Vertex[n]; var from = MemoryMarshal.Cast<byte, Point>(raw);
                for (int i = 0; i < n; i++) { var p = from[i]; points[i] = new(Low + new Vector3(p.X, p.Y, p.Z) / 65535 * Size, Vector3.Normalize(new Vector3(p.Nx, p.Ny, p.Nz)), new Vector4(p.R, p.G, p.B, p.A) / 255, new((float)p.U, (float)p.V)); }
                var corners = new uint[r.ReadInt32()]; int at = 0; for (int i = 0; i < corners.Length; i++) { int d = r.Read7BitEncodedInt(); at += (int)((uint)d >> 1) ^ -(d & 1); corners[i] = (uint)at; } made[which][piece] = (points, corners);
            }
        }
        return made;
    }
}
