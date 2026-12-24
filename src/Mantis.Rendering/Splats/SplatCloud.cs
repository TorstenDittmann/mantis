using System.Buffers.Binary;
using System.IO.Compression;
using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>A solid box that a person placed in a captured scene, in the space of the splats.</summary>
public readonly record struct SplatCollider(Vector3 Center, Vector3 HalfSize, Quaternion Rotation)
{
    public SplatCollider(Vector3 center, Vector3 halfSize) : this(center, halfSize, Quaternion.Identity) { }

    /// <summary>The same box after the cloud was placed. The matrix must move, turn or scale evenly.</summary>
    public SplatCollider Placed(in Matrix4x4 model)
    {
        var (scale, rotation) = SplatSource.Decompose(model);
        return new(Vector3.Transform(Center, model), HalfSize * scale, Quaternion.Normalize(Quaternion.Concatenate(Rotation, rotation)));
    }

    /// <summary>The box as a static shape for <see cref="RigidWorld"/>.</summary>
    public RigidShape Shape => RigidShape.Box(HalfSize, Center, Rotation);

    /// <summary>
    /// The box for <see cref="CharacterMotor"/>, which only knows upright boxes. Works for a box turned by quarter turns.
    /// </summary>
    public PhysicsBox Solid()
    {
        var m = Matrix4x4.CreateFromQuaternion(Rotation);
        Vector3 x = Vector3.Abs(new(m.M11, m.M12, m.M13)), y = Vector3.Abs(new(m.M21, m.M22, m.M23)), z = Vector3.Abs(new(m.M31, m.M32, m.M33));
        static float Largest(Vector3 v) => MathF.Max(v.X, MathF.Max(v.Y, v.Z));
        if (Largest(x) < .9999f || Largest(y) < .9999f || Largest(z) < .9999f)
            throw new InvalidOperationException("A character collides with upright boxes only. Use Shape for a turned box, or place it in quarter turns.");
        return new(Center, x * HalfSize.X + y * HalfSize.Y + z * HalfSize.Z);
    }
}

/// <summary>What <see cref="SplatCloud.Build"/> keeps of its source.</summary>
public sealed record SplatOptions
{
    /// <summary>Highest degree of view-dependent color to keep, 0 to 3. Each degree costs memory: 0, 12, 24 and 48 bytes per splat.</summary>
    public int Degree { get; init; } = 3;
    /// <summary>Splats that cover less than this are left out.</summary>
    public float MinOpacity { get; init; } = .005f;
    public IReadOnlyList<SplatCollider> Colliders { get; init; } = [];
}

/// <summary>One step of detail of a cloud. Error is in the units of the cloud.</summary>
public readonly record struct SplatLevel(int Splats, float Error);

/// <summary>
/// A captured scene that is ready to draw: Gaussian splats in compact form, sorted into groups that each have coarser
/// levels. Immutable, and shared by all its instances. See docs/splats.md.
/// </summary>
public sealed class SplatCloud
{
    private const uint Magic = 0x4c50534d; // MSPL
    private const int Version = 1, HeaderSize = 48;
    internal const int BlockSize = 256, BlockWords = 16, SplatWords = 4, GroupSize = 8192, MaxLevels = 4, MaxColliders = 65536;
    /// <summary>Largest size in memory.</summary>
    public const int MaxBytes = 1024 * 1024 * 1024;
    // Groups and colliders come on top.
    internal const int MaxFile = MaxBytes + 32 * 1024 * 1024;

    /// <summary>Blocks of one level of a group. A level without blocks does not exist.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal readonly record struct Level(int First, int Blocks, int Splats, float Error);

    [System.Runtime.CompilerServices.InlineArray(MaxLevels)]
    internal struct Levels { private Level _first; }

    /// <summary>Up to 8192 neighbouring splats. The bounds enclose what they draw, at every level.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct Group
    {
        public BatchBounds Bounds;
        public Levels Levels;
    }

    internal readonly Group[] Groups;
    /// <summary>16 words per block: see <see cref="Header"/>. Splat i of block b is at 4 * (256 * b + i).</summary>
    internal readonly uint[] Blocks;
    internal readonly uint[] Splats;
    internal readonly uint[] Harmonics;
    internal readonly BatchBounds[] BlockBounds;

    // The ranges that the packed values of a block refer to.
    [StructLayout(LayoutKind.Sequential)]
    internal record struct Header(Vector3 Min, float ScaleMin, Vector3 Size, float ScaleRange, Vector3 ColorMin, float HarmonicRange, Vector3 ColorSize, uint Count);

    private SplatCloud(Group[] groups, uint[] blocks, uint[] splats, uint[] harmonics, int degree, bool linear, SplatCollider[] colliders)
    {
        (Groups, Blocks, Splats, Harmonics, Degree, Linear, Colliders) = (groups, blocks, splats, harmonics, degree, linear, colliders);
        var headers = MemoryMarshal.Cast<uint, Header>(blocks);
        BlockBounds = new BatchBounds[headers.Length];
        for (int i = 0; i < headers.Length; i++)
        {
            var reach = new Vector3(3 * MathF.Exp(headers[i].ScaleMin + headers[i].ScaleRange));
            BlockBounds[i] = new(headers[i].Min - reach, headers[i].Min + headers[i].Size + reach);
        }
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        var levels = new List<SplatLevel>();
        for (int l = 0; l < MaxLevels; l++)
        {
            int count = 0;
            float error = 0;
            foreach (var group in groups)
            {
                // A small group has fewer levels. Its last one stands in for the ones it lacks.
                int own = l;
                while (group.Levels[own].Blocks == 0) own--;
                count += group.Levels[own].Splats;
                error = MathF.Max(error, group.Levels[own].Error);
            }
            if (l == 0 || count < levels[^1].Splats) levels.Add(new(count, error));
        }
        foreach (var group in groups) (min, max) = (Vector3.Min(min, group.Bounds.Min), Vector3.Max(max, group.Bounds.Max));
        (Bounds, Detail) = (new(min, max), levels);
    }

    /// <summary>Splats at full detail.</summary>
    public int Count => Detail[0].Splats;
    /// <summary>Finest first. Each group chooses its own level for the distance to the camera.</summary>
    public IReadOnlyList<SplatLevel> Detail { get; }
    public int Degree { get; }
    public bool Linear { get; }
    public BatchBounds Bounds { get; }
    public IReadOnlyList<SplatCollider> Colliders { get; }
    /// <summary>Size in main memory and once more in graphics memory.</summary>
    public long Bytes => 4L * (Blocks.Length + Splats.Length + Harmonics.Length);

    /// <summary>Words per splat for a degree of view-dependent color, at one byte per value.</summary>
    internal static int HarmonicWords(int degree) => degree switch { 0 => 0, 1 => 3, 2 => 6, _ => 12 };

    /// <summary>Order, simplify and pack. Runs for seconds on a large source, so do it when preparing assets.</summary>
    public static SplatCloud Build(SplatSource source, SplatOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        options ??= new();
        if (options.Degree is < 0 or > 3) throw new ArgumentOutOfRangeException(nameof(options), "Expected degree 0 to 3.");
        if (!(options.MinOpacity is >= 0 and < 1)) throw new ArgumentOutOfRangeException(nameof(options), "Expected a minimum opacity from 0 to 1.");
        if (options.Colliders.Count > MaxColliders) throw new ArgumentException($"A cloud has at most {MaxColliders} colliders.");
        foreach (var box in options.Colliders) Check(box);
        source = SplatSource.Checked(source).Where(i => source.Opacities[i] >= options.MinOpacity)
            ?? throw new InvalidDataException("Every splat is transparent.");
        int degree = Math.Min(options.Degree, source.Degree);
        source = source.Ordered(SplatMerge.Order(source.Positions));

        int count = (source.Count + GroupSize - 1) / GroupSize;
        var built = new (SplatSource Splats, float Error)[count][];
        Parallel.For(0, count, g =>
        {
            int first = g * GroupSize;
            var part = source.Ordered([.. Enumerable.Range(first, Math.Min(GroupSize, source.Count - first))]);
            var levels = new List<(SplatSource, float)> { (part, 0) };
            // Below half a block, a group draws no faster.
            for (float error = 0; levels.Count < MaxLevels && part.Count > BlockSize / 2;)
            {
                (part, float moved) = SplatMerge.Merge(part);
                error += moved;
                levels.Add((part, error));
            }
            built[g] = [.. levels];
        });

        var groups = new Group[count];
        int blocks = 0;
        for (int g = 0; g < count; g++)
            for (int l = 0; l < built[g].Length; l++)
            {
                int own = (built[g][l].Splats.Count + BlockSize - 1) / BlockSize;
                groups[g].Levels[l] = new(blocks, own, built[g][l].Splats.Count, built[g][l].Error);
                blocks += own;
            }
        int words = HarmonicWords(degree);
        if ((long)blocks * (BlockWords + BlockSize * (SplatWords + words)) * 4 > MaxBytes)
            throw new InvalidDataException("The splats need more than 1 GiB. Crop the scene, or keep less view-dependent color.");
        var (headers, splats, harmonics) = (new uint[blocks * BlockWords], new uint[blocks * BlockSize * SplatWords], new uint[blocks * BlockSize * words]);
        Parallel.For(0, count, g =>
        {
            for (int l = 0; l < built[g].Length; l++)
                for (int b = 0; b < groups[g].Levels[l].Blocks; b++)
                    SplatPacking.Pack(built[g][l].Splats, b * BlockSize, degree, groups[g].Levels[l].First + b, headers, splats, harmonics);
        });
        for (int g = 0; g < count; g++) groups[g].Bounds = Enclose(groups[g], headers);
        return new(groups, headers, splats, harmonics, degree, source.Linear, [.. options.Colliders]);
    }

    private static BatchBounds Enclose(Group group, uint[] blocks)
    {
        var headers = MemoryMarshal.Cast<uint, Header>(blocks);
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        foreach (var level in group.Levels)
            foreach (ref readonly var h in headers.Slice(level.First, level.Blocks))
            {
                var reach = new Vector3(3 * MathF.Exp(h.ScaleMin + h.ScaleRange));
                (min, max) = (Vector3.Min(min, h.Min - reach), Vector3.Max(max, h.Min + h.Size + reach));
            }
        return new(min, max);
    }

    /// <summary>The splats of one level as the renderer sees them, after packing.</summary>
    public SplatSource Unpack(int level = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(level);
        return SplatPacking.Unpack(this, level);
    }

    private static void Check(in SplatCollider box)
    {
        bool finite = float.IsFinite(box.Center.X + box.Center.Y + box.Center.Z + box.HalfSize.X + box.HalfSize.Y + box.HalfSize.Z);
        if (!finite || !(box.HalfSize.X > 0 && box.HalfSize.Y > 0 && box.HalfSize.Z > 0) || !(MathF.Abs(box.Rotation.LengthSquared() - 1) < .001f))
            throw new ArgumentException("A collider needs a finite center, a positive half size and a unit rotation.");
    }

    /// <summary>Write a .msplat file. The caller owns the stream.</summary>
    public void Save(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        Span<int> head = stackalloc int[HeaderSize / 4];
        (head[0], head[1], head[2], head[3]) = ((int)Magic, Version, Groups.Length, Blocks.Length / BlockWords);
        (head[4], head[5], head[6]) = (Degree, Linear ? 1 : 0, Colliders.Count);
        stream.Write(MemoryMarshal.AsBytes(head));
        stream.Write(MemoryMarshal.AsBytes<Group>(Groups));
        stream.Write(MemoryMarshal.AsBytes<uint>(Blocks));
        stream.Write(MemoryMarshal.AsBytes<SplatCollider>((SplatCollider[])Colliders));
        stream.Write(MemoryMarshal.AsBytes<uint>(Splats));
        stream.Write(MemoryMarshal.AsBytes<uint>(Harmonics));
    }

    /// <summary>Read a .msplat file. The caller owns the stream.</summary>
    /// <param name="name">What errors call it, for example a path.</param>
    public static SplatCloud Load(Stream stream, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(stream);
        try
        {
            Span<int> head = stackalloc int[HeaderSize / 4];
            stream.ReadExactly(MemoryMarshal.AsBytes(head));
            if (head[0] != (int)Magic || head[1] != Version) throw new InvalidDataException("Expected splats of version 1.");
            var (groupCount, blockCount, degree, linear, boxes) = (head[2], head[3], head[4], head[5], head[6]);
            const int smallest = 4 * (BlockWords + BlockSize * SplatWords);
            if (degree is < 0 or > 3 || linear is < 0 or > 1 || boxes is < 0 or > MaxColliders || blockCount is < 1 or > MaxBytes / smallest ||
                groupCount < 1 || groupCount > blockCount || (long)blockCount * (smallest + 4 * BlockSize * HarmonicWords(degree)) > MaxBytes)
                throw new InvalidDataException("Invalid sizes.");
            var groups = Fill<Group>(stream, groupCount);
            var blocks = Fill<uint>(stream, blockCount * BlockWords);
            var colliders = Fill<SplatCollider>(stream, boxes);
            foreach (var h in MemoryMarshal.Cast<uint, Header>(blocks))
            {
                var sum = h.Min + h.Size + h.ColorMin + h.ColorSize;
                if (h.Count is < 1 or > BlockSize || !float.IsFinite(sum.X + sum.Y + sum.Z + h.ScaleMin + h.ScaleRange + h.HarmonicRange) || h.ScaleMin + h.ScaleRange > 40)
                    throw new InvalidDataException("Invalid block.");
            }
            foreach (ref var group in groups.AsSpan())
            {
                bool ended = false;
                foreach (var level in group.Levels)
                {
                    if (level.First < 0 || level.Blocks < 0 || level.First > blockCount - level.Blocks || level.Blocks > GroupSize / BlockSize ||
                        level.Splats != Counted(blocks, level) || !(level.Error >= 0 && float.IsFinite(level.Error)) || ended && level.Blocks > 0)
                        throw new InvalidDataException("Invalid level.");
                    ended = level.Blocks == 0;
                }
                if (group.Levels[0].Blocks == 0) throw new InvalidDataException("Empty group.");
                group.Bounds = Enclose(group, blocks);
            }
            foreach (var box in colliders) Check(box);
            return new(groups, blocks, Fill<uint>(stream, blockCount * BlockSize * SplatWords), Fill<uint>(stream, blockCount * BlockSize * HarmonicWords(degree)),
                degree, linear == 1, colliders);
        }
        catch (Exception e) when (e is InvalidDataException or EndOfStreamException or ArgumentException or OverflowException)
        {
            throw new InvalidDataException($"Invalid splats{(name is null ? "" : $" in '{name}'")}. {e.Message}", e);
        }
    }

    private static int Counted(uint[] blocks, Level level)
    {
        int count = 0;
        foreach (var h in MemoryMarshal.Cast<uint, Header>(blocks).Slice(level.First, level.Blocks)) count += (int)h.Count;
        return count;
    }

    private static T[] Fill<T>(Stream stream, int count) where T : unmanaged
    {
        var data = new T[count];
        stream.ReadExactly(MemoryMarshal.AsBytes<T>(data));
        return data;
    }
}
