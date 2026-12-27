using System.Numerics;

namespace Mantis.Core;

/// <summary>
/// Loose sand, snow or mud on top of a <see cref="Terrain"/>. Loads press it down and push it aside, it slides where it is too steep,
/// and ruts stay. The terrain describes the untouched surface, and a depth function says how much of the ground
/// below it is loose. <see cref="Surface"/> is the ground as it lies now, for bodies, characters and rays.
/// Amounts are whole numbers, so nothing is lost or gained and every machine finds the same ground. Memory grows only where something moved.
/// See docs/loose-ground.md.
/// </summary>
public sealed partial class LooseGround
{
    /// <summary>Samples per side of the squares in which the ground is kept.</summary>
    internal const int Size = TerrainTile.Size;
    private const int Area = Size * Size;
    /// <summary>The smallest amount is 1/4096 of a world unit of height on one sample.</summary>
    internal const int Units = 4096;
    /// <summary>The most material that one sample can hold, in world units of height.</summary>
    public const float MaxDepth = (float)ushort.MaxValue / Units;
    // Material that falls on a pressed or untouched surface hides it once it lies this deep.
    private const int Skin = Units / 16;

    // The state of 32 × 32 samples. Exact is the untouched surface and Top the same in units. They and Start follow from the terrain and the depth function.
    internal sealed class Block(int x, int z)
    {
        public readonly int X = x, Z = z;
        public readonly float[] Exact = new float[Area];
        public readonly int[] Top = new int[Area];
        public readonly ushort[] Start = new ushort[Area];
        // Material on the hard ground, the height it lost to packing, and how far it was pressed down.
        public readonly ushort[] Amount = new ushort[Area], Packed = new ushort[Area], Pressed = new ushort[Area];
        public readonly byte[] Loosened = new byte[Area], Kind = new byte[Area];
        // Samples that may slide, one bit each.
        public readonly uint[] Active = new uint[Size];
        public int ActiveRows;
        public bool Awake, Stale;
        // The samples that changed since the last time the listeners heard of it.
        public int X0, Z0, X1, Z1;
        // The underside of what lay on each sample in this tick. Nothing slides in above it.
        public int[]? Roof;

        public int Height(int i) => Top[i] - Start[i] + Amount[i] - Packed[i];
        public int Rise(int i) => Amount[i] - Packed[i] - Start[i];

        public bool Untouched => !Awake && Amount.AsSpan().SequenceEqual(Start) && !Packed.AsSpan().ContainsAnyExcept((ushort)0)
            && !Pressed.AsSpan().ContainsAnyExcept((ushort)0) && !Loosened.AsSpan().ContainsAnyExcept((byte)0);
    }

    private readonly Terrain _ground;
    private readonly Func<float, float, float> _depth;
    private readonly Func<float, float, int>? _place;
    private readonly LooseMaterial[] _materials;
    private readonly Dictionary<(int X, int Z), Block> _blocks = [];
    private Dictionary<(int X, int Z), byte[]> _packed = [];
    private readonly int _limit;

    /// <summary>One material everywhere.</summary>
    /// <param name="ground">The untouched surface. Edits of it move the loose layer up and down.</param>
    /// <param name="depth">How much of the ground below a world XZ position is loose. Must return the same value every time.</param>
    public LooseGround(Terrain ground, LooseMaterial material, Func<float, float, float> depth, int detail = 8, int capacity = 256)
        : this(ground, [material], depth, null, detail, capacity) { }

    /// <param name="ground">The untouched surface. Edits of it move the loose layer up and down.</param>
    /// <param name="materials">Up to 256 materials.</param>
    /// <param name="depth">How much of the ground below a world XZ position is loose. Must return the same value every time.</param>
    /// <param name="material">The index of the material at a world XZ position. What slides across a border becomes the material there.</param>
    /// <param name="detail">Samples for each cell of the terrain along one axis: a power of two up to 32.</param>
    /// <param name="capacity">Most tiles of <see cref="Surface"/> that can be resident at once.</param>
    public LooseGround(Terrain ground, IReadOnlyList<LooseMaterial> materials, Func<float, float, float> depth,
        Func<float, float, int>? material, int detail = 8, int capacity = 256)
    {
        ArgumentNullException.ThrowIfNull(ground);
        ArgumentNullException.ThrowIfNull(materials);
        ArgumentNullException.ThrowIfNull(depth);
        if (ground.Loose is not null) throw new ArgumentException("Loose ground needs a terrain of its own below it.", nameof(ground));
        if (materials.Count is 0 or > 256) throw new ArgumentException("Expected 1 to 256 materials.", nameof(materials));
        if (detail is < 1 or > Size || !BitOperations.IsPow2(detail)) throw new ArgumentOutOfRangeException(nameof(detail), "Expected a power of two up to 32.");
        foreach (var m in materials) m.Check();
        (_ground, _depth, _place, _materials, Detail) = (ground, depth, material, [.. materials], detail);
        CellSize = ground.CellSize / detail;
        // The terrain checks that cells are a multiple of 1/64.
        Surface = new(this, CellSize, capacity, ground.MaxSlope);
        _limit = Surface.Limit;
        _cellArea = CellSize * CellSize;
        _slopes = [.. _materials.Select(m => (Straight: Steepness(m, 1), Diagonal: Steepness(m, MathF.Sqrt(2))))];
        _walls = [.. _materials.Select(m => (int)MathF.Round(m.Cohesion * Units))];
        ground.Changed += Follow;
    }

    private int Steepness(LooseMaterial m, float cells) => Math.Max(1, (int)MathF.Round(m.Repose * CellSize * cells * Units));

    /// <summary>
    /// The ground as it lies now, with <see cref="Detail"/> times finer cells. Pass it to <see cref="RigidWorld.AddTerrain"/>, a character or
    /// anything else that takes a terrain, in place of the terrain below. It cannot be edited directly.
    /// </summary>
    public Terrain Surface { get; }

    /// <summary>The untouched surface.</summary>
    public Terrain Ground => _ground;
    public IReadOnlyList<LooseMaterial> Materials => _materials;
    public int Detail { get; }
    /// <summary>World units between samples.</summary>
    public float CellSize { get; }

    /// <summary>Raised for each square of 32 × 32 samples whose ground changed, after a tick or an edit. Handlers should only mark caches dirty.</summary>
    public event Action<TerrainTile>? Changed;
    // The first and the last samples that changed in one of those squares, for drawing no more than that again.
    internal event Action<int, int, int, int>? Stirred;

    /// <summary>Squares of 32 × 32 samples in memory at full size.</summary>
    public int LiveBlocks => _blocks.Count;
    /// <summary>Touched squares that <see cref="Stream"/> packed away.</summary>
    public int PackedBlocks => _packed.Count;

    /// <summary>
    /// Keep the surface around a position resident, like <see cref="Terrain.Stream"/>, and pack away the ruts beyond it. They come back when something
    /// gets near or presses on them, and the result of a tick does not depend on it. Returns how many tiles are still missing.
    /// </summary>
    public int Stream(Vector2 center, float radius, int maxLoads = int.MaxValue)
    {
        int missing = Surface.Stream(center, radius, maxLoads);
        double size = Size * (double)CellSize, far = radius + size;
        foreach (var block in _blocks.Values.Where(b => !b.Awake).ToArray())
        {
            double dx = (block.X + .5) * size - center.X, dz = (block.Z + .5) * size - center.Y;
            if (dx * dx + dz * dz > far * far) Pack(block);
        }
        return missing;
    }

    // Untouched blocks need no memory at all.
    private void Pack(Block block)
    {
        _blocks.Remove((block.X, block.Z));
        if (_last == block) _last = null;
        if (!block.Untouched) _packed.Add((block.X, block.Z), Write(block));
    }

    /// <summary>What lies at a world XZ position.</summary>
    public LooseSpot At(float x, float z)
    {
        var (sx, sz) = Nearest(x, z);
        return At(Peek(sx >> 5, sz >> 5), sx, sz);
    }

    private LooseSpot At(Block? block, int sx, int sz)
    {
        if (block is null)
        {
            float start = (float)Begin(sx, sz) / Units;
            var untouched = _materials[KindOf(sx, sz)];
            return start > 0 ? new(untouched, start, 0, 0, 0, untouched.Grip) : new(null, 0, 0, 0, 0, 1);
        }
        int i = Index(sx, sz);
        int amount = block.Amount[i];
        var material = amount > 0 ? _materials[block.Kind[i]] : null;
        return new(material, (float)(amount - block.Packed[i]) / Units, (float)block.Rise(i) / Units, (float)block.Pressed[i] / Units,
            block.Loosened[i] / 255f, Grip(block, i));
    }

    /// <summary>
    /// The volume that was added to the ground since the start, less the volume that was taken away. Only <see cref="Pour"/>, <see cref="Dig"/> and
    /// a restore change it. Packed material counts with the height it had before.
    /// </summary>
    public double Added => _addedUnits * ((double)_cellArea / Units);

    // Sum of Amount - Start over live and packed samples. Count each write in whole units,
    // so transfers cancel exactly and even a partially completed edit has the right volume.
    private long _addedUnits;

    private void SetAmount(Block block, int i, ushort amount)
    {
        _addedUnits += amount - block.Amount[i];
        block.Amount[i] = amount;
    }

    /// <summary>The squares of 32 × 32 samples where anything ever moved, in no particular order.</summary>
    public IEnumerable<TerrainTile> Touched => _blocks.Values.Where(b => !b.Untouched).Select(b => new TerrainTile(b.X, b.Z)).Concat(_packed.Keys.Select(k => new TerrainTile(k.X, k.Z)));

    /// <summary>Whether anything ever moved in a square of 32 × 32 samples.</summary>
    public bool IsTouched(TerrainTile square) => _packed.ContainsKey((square.X, square.Z)) || _blocks.TryGetValue((square.X, square.Z), out var b) && !b.Untouched;

    /// <summary>Copy how far a square of samples lies above the untouched surface.</summary>
    internal void Rises(int x0, int z0, int side, Span<float> to)
    {
        to[..(side * side)].Clear();
        AddRises(x0, z0, side, side, to);
    }

    /// <summary>
    /// Read every <paramref name="step"/>th sample of a square grid, X fastest, for drawing. Each spot is the average of the samples around it, so
    /// narrow ruts fade with distance instead of flickering. Heights are exact.
    /// </summary>
    /// <param name="x">First sample, in cells of <see cref="CellSize"/>.</param>
    /// <param name="wide">Samples per row.</param>
    /// <param name="deep">Rows to return.</param>
    internal void Gather(int x, int z, int step, int wide, int deep, Span<float> heights, Span<float> rises, Span<LooseSpot> spots)
    {
        for (int j = 0; j < deep; j++)
        {
            int sz = z + j * step, bx = int.MinValue;
            Block? block = null;
            for (int i = 0; i < wide; i++)
            {
                int sx = x + i * step, at = j * wide + i;
                // Resolve a run in the same block once, including runs across untouched ground.
                if ((sx >> 5) != bx)
                {
                    bx = sx >> 5;
                    block = Peek(bx, sz >> 5);
                }
                ref var spot = ref spots[at];
                spot = At(block, sx, sz);
                rises[at] = spot.Rise;
                heights[at] = (block is null ? Height(sx, sz) : block.Exact[Index(sx, sz)]) + spot.Rise;
                if (step > 1) spot = Average(spot, block, sx, sz, step);
            }
        }

        float Height(int x, int z)
        {
            // At a terrain vertex no interpolation is needed. This covers the entire coarsest grid.
            if (((x | z) & (Detail - 1)) == 0) return _ground.Sample(x / Detail, z / Detail);
            Span<float> one = stackalloc float[1];
            Tops(x, z, 1, 1, one);
            return one[0];
        }
    }

    // A coarse sample overlaps at most four blocks. Untouched ground contributes zero to
    // all three sums, but still counts toward the area of the average.
    private LooseSpot Average(in LooseSpot spot, Block? center, int x, int z, int step)
    {
        int x0 = x - step / 2, x1 = x + step / 2, z0 = z - step / 2, z1 = z + step / 2;
        long rise = 0, pressed = 0, loosened = 0;
        for (int bz = z0 >> 5; bz <= (z1 - 1) >> 5; bz++)
            for (int bx = x0 >> 5; bx <= (x1 - 1) >> 5; bx++)
            {
                var block = bx == (x >> 5) && bz == (z >> 5) ? center : Peek(bx, bz);
                if (block == null) continue;
                int left = Math.Max(x0, bx * Size), right = Math.Min(x1, (bx + 1) * Size);
                int top = Math.Max(z0, bz * Size), bottom = Math.Min(z1, (bz + 1) * Size);
                for (int v = top; v < bottom; v++)
                    for (int u = left; u < right; u++)
                    {
                        int k = Index(u, v);
                        rise += block.Rise(k);
                        pressed += block.Pressed[k];
                        loosened += block.Loosened[k];
                    }
            }
        float all = step * step;
        return spot with { Rise = rise / (all * Units), Pressed = pressed / (all * Units), Loosened = loosened / (all * 255) };
    }

    private readonly float _cellArea;

    private (int X, int Z) Nearest(float x, float z)
    {
        var (u, v) = Surface.Lattice(x, z);
        return ((int)Math.Floor(u + .5), (int)Math.Floor(v + .5));
    }

    private static int Index(int x, int z) => (z & 31) << 5 | x & 31;

    // The share of friction that is left. A dusting changes little.
    private float Grip(Block b, int i)
    {
        if (b.Amount[i] == 0) return 1;
        var m = _materials[b.Kind[i]];
        float grip = m.Grip + (m.PackedGrip - m.Grip) * MathF.Min(1, b.Pressed[i] / (Units * .05f));
        return 1 + (grip - 1) * MathF.Min(1, b.Amount[i] / (Units * .02f));
    }

    /// <summary>The share of the ground's friction that is left under a contact.</summary>
    internal float GripAt(Vector3 point)
    {
        if (!(MathF.Max(MathF.Abs(point.X), MathF.Abs(point.Z)) < Terrain.MaxExtent - 1)) return 1;
        return At(point.X, point.Z).Grip;
    }

    private Block? _last;

    // The block if it was ever touched. Reading does not create any.
    private Block? Peek(int x, int z)
    {
        if (_last is { } last && last.X == x && last.Z == z) return last;
        if (_blocks.TryGetValue((x, z), out var block)) return _last = block;
        return _packed.ContainsKey((x, z)) ? Live(x, z) : null;
    }

    private Block Live(int x, int z)
    {
        if (_last is { } last && last.X == x && last.Z == z) return last;
        if (_blocks.TryGetValue((x, z), out var block)) return _last = block;
        if (_packed.TryGetValue((x, z), out var data))
        {
            // A terrain callback can fail. Keep the packed material until its replacement is ready.
            block = Unpack(x, z, data);
            _packed.Remove((x, z));
        }
        else block = Create(x, z);
        _blocks.Add((x, z), block);
        return _last = block;
    }

    private Block Create(int x, int z)
    {
        var block = new Block(x, z);
        Tops(x * Size, z * Size, Size, Size, block.Exact);
        for (int i = 0; i < Area; i++)
        {
            int sx = x * Size + (i & 31), sz = z * Size + (i >> 5);
            block.Top[i] = Whole(block.Exact[i]);
            block.Start[i] = block.Amount[i] = Begin(sx, sz);
            block.Kind[i] = (byte)KindOf(sx, sz);
        }
        return block;
    }

    private static int Whole(float height) => (int)MathF.Round(height * Units);

    private ushort Begin(int x, int z)
    {
        float depth = _depth(x * CellSize, z * CellSize);
        if (!(depth <= MaxDepth)) throw new InvalidDataException($"The depth function returned {depth} at ({x * CellSize}, {z * CellSize}). The most is {MaxDepth}.");
        return depth > 0 ? (ushort)MathF.Round(depth * Units) : (ushort)0;
    }

    private int KindOf(int x, int z)
    {
        if (_place is null) return 0;
        int kind = _place(x * CellSize, z * CellSize);
        return (uint)kind < (uint)_materials.Length ? kind : throw new InvalidDataException($"The material function returned {kind}.");
    }

    // Heights of the untouched surface, which are exactly those of the terrain's triangles.
    private void Tops(int x0, int z0, int width, int depth, Span<float> to)
    {
        int shift = BitOperations.Log2((uint)Detail), cx0 = x0 >> shift, cz0 = z0 >> shift;
        int w = (x0 + width - 1 >> shift) - cx0 + 2, d = (z0 + depth - 1 >> shift) - cz0 + 2;
        if (_coarse.Length < w * d) _coarse = new float[w * d];
        var coarse = _coarse.AsSpan(0, w * d);
        _ground.Read(cx0, cz0, w, coarse);
        for (int z = z0; z < z0 + depth; z++)
            for (int x = x0; x < x0 + width; x++)
            {
                int cx = x >> shift, cz = z >> shift, i = (cz - cz0) * w + cx - cx0, u = x - (cx << shift), v = z - (cz << shift);
                to[(z - z0) * width + x - x0] = u == 0 && v == 0 ? coarse[i]
                    : new TerrainFace(coarse[i], coarse[i + 1], coarse[i + w], coarse[i + w + 1], u >= v, cx, cz, _ground.CellSize)
                        .Height(cx + (double)u / Detail, cz + (double)v / Detail);
            }
    }

    private float[] _coarse = [];

    /// <summary>Copy the part of one square that lies in a tile of the surface.</summary>
    internal void Copy(int bx, int bz, int x0, int z0, int stride, Span<float> to)
    {
        var block = Live(bx, bz);
        int left = Math.Max(x0, bx * Size), right = Math.Min(x0 + stride, (bx + 1) * Size);
        for (int z = Math.Max(z0, bz * Size); z < Math.Min(z0 + stride, (bz + 1) * Size); z++)
            for (int x = left; x < right; x++)
            {
                int i = Index(x, z);
                to[(z - z0) * stride + x - x0] = block.Exact[i] + (float)block.Rise(i) / Units;
            }
    }

    /// <summary>Copy heights of the surface as it lies now, X fastest.</summary>
    internal void Read(int x0, int z0, int width, int depth, Span<float> to)
    {
        Tops(x0, z0, width, depth, to);
        AddRises(x0, z0, width, depth, to);
    }

    private void AddRises(int x0, int z0, int width, int depth, Span<float> to)
    {
        for (int bz = z0 >> 5; bz <= z0 + depth - 1 >> 5; bz++)
            for (int bx = x0 >> 5; bx <= x0 + width - 1 >> 5; bx++)
            {
                if (Peek(bx, bz) is not { } block) continue;
                for (int z = Math.Max(z0, bz * Size); z < Math.Min(z0 + depth, (bz + 1) * Size); z++)
                    for (int x = Math.Max(x0, bx * Size); x < Math.Min(x0 + width, (bx + 1) * Size); x++)
                        if (block.Rise(Index(x, z)) is var rise and not 0) to[(z - z0) * width + x - x0] += (float)rise / Units;
            }
    }

    // The terrain below was dug or raised. The loose layer moves with it and may start to slide.
    private void Follow(TerrainArea area)
    {
        if (!area.Edit) return;
        int x0 = Math.Max(area.X0 * Detail, -_limit), z0 = Math.Max(area.Z0 * Detail, -_limit);
        int x1 = Math.Min(area.X1 * Detail, _limit), z1 = Math.Min(area.Z1 * Detail, _limit);
        for (int bz = z0 >> 5; bz <= z1 >> 5; bz++)
            for (int bx = x0 >> 5; bx <= x1 >> 5; bx++)
            {
                var block = Live(bx, bz);
                Tops(bx * Size, bz * Size, Size, Size, block.Exact);
                for (int i = 0; i < Area; i++) block.Top[i] = Whole(block.Exact[i]);
                // All of it, because a block that was not in memory cannot tell what is new.
                for (int z = Math.Max(z0, bz * Size); z <= Math.Min(z1, bz * Size + Size - 1); z++)
                    for (int x = Math.Max(x0, bx * Size); x <= Math.Min(x1, bx * Size + Size - 1); x++) Stir(x, z);
            }
        Publish();
    }

    // Tell the surface and the listeners what changed since the last time.
    private void Publish()
    {
        if (_stale.Count == 0) return;
        _stale.Sort(static (a, b) => a.Z != b.Z ? a.Z.CompareTo(b.Z) : a.X.CompareTo(b.X));
        foreach (var block in _stale)
        {
            block.Stale = false;
            Surface.Refresh(block.X, block.Z);
        }
        foreach (var block in _stale)
        {
            Stirred?.Invoke(block.X * Size + block.X0, block.Z * Size + block.Z0, block.X * Size + block.X1, block.Z * Size + block.Z1);
            Changed?.Invoke(new(block.X, block.Z));
        }
        _stale.Clear();
    }

    private readonly List<Block> _stale = [];

    /// <summary>Hash of everything that a later tick depends on.</summary>
    public ulong Digest() => Fnv.Of(Capture());
}
