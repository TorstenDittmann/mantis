namespace Mantis.Core;

// A packed pair of 32-bit ids or coordinates. The default hash a ^ b puts
// neighboring bodies and cells along a diagonal in the same few buckets.
internal sealed class PairHash : IEqualityComparer<ulong>
{
    public static readonly PairHash Shared = new();
    public bool Equals(ulong a, ulong b) => a == b;
    public int GetHashCode(ulong key) => (int)((uint)key + (uint)(key >> 32) * 0x9E3779B1u);
}
