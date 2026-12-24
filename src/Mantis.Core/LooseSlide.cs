namespace Mantis.Core;

// Material that lies too steep slides to its neighbors.
public sealed partial class LooseGround
{
    private readonly (int Straight, int Diagonal)[] _slopes;
    private readonly int[] _walls;
    // Awake blocks, and those of the tick in progress.
    private List<Block> _awake = [], _sliding = [];
    private readonly List<(Block From, Block To, ushort Source, ushort Target, ushort Amount)> _flows = [];
    private readonly Block[] _around = new Block[9];
    // Slopes steeper by less than this rest, so that a pile comes to a stop.
    private const int Rest = 6;

    /// <summary>Samples that slid in the latest tick.</summary>
    public int Sliding { get; private set; }
    /// <summary>True while anything may still slide.</summary>
    public bool Settling => _awake.Count > 0;

    /// <summary>
    /// Advance one tick without a rigid world: what is too steep slides. Call it once per tick, after digging, pouring and
    /// pressing.
    /// </summary>
    public void Step()
    {
        _presses.Clear();
        _presses.AddRange(_pending);
        _pending.Clear();
        Slide();
        foreach (var block in _roofed) block.Roof = null;
        _roofed.Clear();
        Publish();
    }

    // Mark a sample whose height changed, and look at it and its neighbors in the next tick.
    private void Stir(int x, int z)
    {
        var block = Live(x >> 5, z >> 5);
        if (!block.Stale)
        {
            block.Stale = true;
            _stale.Add(block);
            (block.X0, block.Z0, block.X1, block.Z1) = (31, 31, 0, 0);
        }
        int cx = x & 31, cz = z & 31;
        (block.X0, block.Z0, block.X1, block.Z1) = (Math.Min(block.X0, cx), Math.Min(block.Z0, cz), Math.Max(block.X1, cx), Math.Max(block.Z1, cz));
        if (cx is > 0 and < 31 && cz is > 0 and < 31)
        {
            uint bits = 7u << cx - 1;
            Wake(block, cz - 1, bits);
            Wake(block, cz, bits);
            Wake(block, cz + 1, bits);
            return;
        }
        for (int dz = -1; dz <= 1; dz++)
            for (int dx = -1; dx <= 1; dx++)
                if (Inside(x + dx, z + dz)) Wake(Live(x + dx >> 5, z + dz >> 5), z + dz & 31, 1u << (x + dx & 31));
    }

    private readonly List<Block> _roofed = [];

    private void Shelter(Block block, int i, int under)
    {
        if (block.Roof is null)
        {
            block.Roof = new int[Area];
            Array.Fill(block.Roof, int.MaxValue);
            _roofed.Add(block);
        }
        block.Roof[i] = Math.Min(block.Roof[i], under);
    }

    private bool Inside(int x, int z) => Math.Max(Math.Abs(x), Math.Abs(z)) < _limit;

    private void Wake(Block block, int row, uint bits)
    {
        block.Active[row] |= bits;
        if (block.Awake) return;
        block.Awake = true;
        _awake.Add(block);
    }

    private void Slide()
    {
        Sliding = 0;
        if (_awake.Count == 0) return;
        (_sliding, _awake) = (_awake, _sliding);
        _sliding.Sort(static (a, b) => a.Z != b.Z ? a.Z.CompareTo(b.Z) : a.X.CompareTo(b.X));
        _flows.Clear();
        // Decide every flow from the same heights first, so the order of samples makes no difference.
        foreach (var block in _sliding) Decide(block);
        foreach (var (from, to, source, target, amount) in _flows)
        {
            if (to.Amount[target] + amount > ushort.MaxValue) continue;
            Take(from, source, amount);
            Give(to, target, amount);
            Stir(from.X * Size + (source & 31), from.Z * Size + (source >> 5));
            Stir(to.X * Size + (target & 31), to.Z * Size + (target >> 5));
        }
        _sliding.Clear();
    }

    private void Decide(Block block)
    {
        Span<uint> active = stackalloc uint[Size];
        block.Active.CopyTo(active);
        Array.Clear(block.Active);
        block.Awake = false;
        bool ready = false;
        Span<int> excess = stackalloc int[8];
        for (int z = 0; z < Size; z++)
            for (uint bits = active[z]; bits != 0; bits &= bits - 1)
            {
                int x = System.Numerics.BitOperations.TrailingZeroCount(bits), i = z << 5 | x;
                int amount = block.Amount[i];
                if (amount == 0) continue;
                bool inner = x is > 0 and < 31 && z is > 0 and < 31;
                if (!inner && !ready)
                {
                    for (int k = 0; k < 9; k++) _around[k] = Live(block.X + k % 3 - 1, block.Z + k / 3 - 1);
                    ready = true;
                }
                int kind = block.Kind[i], height = block.Height(i);
                var (straight, diagonal) = _slopes[kind];
                int wall = _walls[kind] * (255 - block.Loosened[i]) / 255;
                int most = 0;
                long sum = 0;
                for (int d = 0; d < 8; d++)
                {
                    var (dx, dz) = Directions[d];
                    int nx = x + dx, nz = z + dz;
                    var other = inner ? block : _around[((nz >> 5) + 1) * 3 + (nx >> 5) + 1];
                    int j = Index(nx, nz), there = other.Height(j);
                    int over = height - there - ((d & 1) == 0 ? straight : diagonal) - wall;
                    // The body on it leaves this much room.
                    if (other.Roof is { } roof) over = Math.Min(over, roof[j] - there);
                    excess[d] = over > Rest ? over : 0;
                    most = Math.Max(most, excess[d]);
                    sum += excess[d];
                }
                if (most == 0) continue;
                if (!Inside(block.X * Size + x, block.Z * Size + z)) continue;
                Sliding++;
                // Half of the difference would level the steepest pair. Several samples may feed the same one, so move less.
                int total = Math.Min(amount, Math.Max(1, (int)(most * _materials[kind].Flow * .3f)));
                long left = total;
                for (int d = 0; d < 8 && left > 0; d++)
                {
                    if (excess[d] == 0) continue;
                    // Rounding up hands out the remainder in a fixed order.
                    long share = Math.Min(left, (excess[d] * (long)total + sum - 1) / sum);
                    left -= share;
                    var (dx, dz) = Directions[d];
                    int nx = x + dx, nz = z + dz;
                    var other = inner ? block : _around[((nz >> 5) + 1) * 3 + (nx >> 5) + 1];
                    _flows.Add((block, other, (ushort)i, (ushort)Index(nx, nz), (ushort)share));
                }
            }
    }

    // Straight and diagonal neighbors take turns.
    private static readonly (int X, int Z)[] Directions = [(1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1), (0, -1), (1, -1)];

    // Material leaves with its share of the packing, so what stays is as dense as before.
    private static void Take(Block b, int i, int amount)
    {
        int before = b.Amount[i], after = before - amount;
        b.Amount[i] = (ushort)after;
        b.Packed[i] = (ushort)((long)b.Packed[i] * after / before);
        b.Pressed[i] = (ushort)Math.Max(0, b.Pressed[i] - amount);
        Loosen(b, i, amount);
    }

    private static void Give(Block b, int i, int amount)
    {
        b.Amount[i] = (ushort)(b.Amount[i] + amount);
        b.Pressed[i] = (ushort)Math.Max(0, b.Pressed[i] - amount);
        Loosen(b, i, amount);
    }

    private static void Loosen(Block b, int i, int amount) =>
        b.Loosened[i] = (byte)Math.Min(255, b.Loosened[i] + Math.Max(1, amount * 255 / Skin));
}
