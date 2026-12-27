using System.Numerics;
namespace MantisProject;

/// <summary>
/// Whether two keys are the same, for a Dictionary that a browser asks often. A browser has the code of the game compiled ahead of time, but not the comparers
/// that .NET makes for a tuple or a vector: those run in the interpreter, ten to twenty times as slow. These here are ordinary classes, so they are compiled.
/// </summary>
internal sealed class Same : IEqualityComparer<(int, int)>, IEqualityComparer<(int, int, int)>, IEqualityComparer<Vector3>
{
    public static readonly Same Keys = new();
    private static int Mix(int a, int b) => (int)System.Numerics.BitOperations.RotateLeft((uint)a * 0x9E3779B1, 13) * 5 ^ (int)((uint)b * 0x85EBCA77);
    public bool Equals((int, int) a, (int, int) b) => a.Item1 == b.Item1 && a.Item2 == b.Item2;
    public int GetHashCode((int, int) k) { int h = Mix(k.Item1, k.Item2); return h ^ h >>> 15; }
    public bool Equals((int, int, int) a, (int, int, int) b) => a.Item1 == b.Item1 && a.Item2 == b.Item2 && a.Item3 == b.Item3;
    public int GetHashCode((int, int, int) k) { int h = Mix(Mix(k.Item1, k.Item2), k.Item3); return h ^ h >>> 15; }
    public bool Equals(Vector3 a, Vector3 b) => a == b;
    // The two zeros are the same number.
    public int GetHashCode(Vector3 k) { k += Vector3.Zero; int h = Mix(Mix(BitConverter.SingleToInt32Bits(k.X), BitConverter.SingleToInt32Bits(k.Y)), BitConverter.SingleToInt32Bits(k.Z)); return h ^ h >>> 15; }

    /// <summary>For every point the first one that lies in the same place, and looks the same way if <paramref name="ways"/> counts in halves. Points that are split for the texture come together again.</summary>
    public static int[] First(ReadOnlySpan<Mantis.Rendering.Vertex> points, bool ways = false)
    {
        var first = new int[points.Length]; int size = (int)BitOperations.RoundUpToPowerOf2((uint)Math.Max(4, points.Length * 2)); var table = new int[size]; var turn = new (int X, int Y, int Z)[ways ? points.Length : 0];
        for (int i = 0; i < points.Length; i++)
        {
            var p = points[i].Position; int h = Keys.GetHashCode(p); if (ways) { var n = points[i].Normal; turn[i] = ((int)MathF.Round(n.X * 2), (int)MathF.Round(n.Y * 2), (int)MathF.Round(n.Z * 2)); h = Mix(h, Keys.GetHashCode(turn[i])); }
            int at = (h ^ h >>> 17) & size - 1; while (table[at] is > 0 and var k && !(points[k - 1].Position == p && (!ways || Keys.Equals(turn[k - 1], turn[i])))) at = at + 1 & size - 1; if (table[at] == 0) table[at] = i + 1; first[i] = table[at] - 1;
        }
        return first;
    }
}
