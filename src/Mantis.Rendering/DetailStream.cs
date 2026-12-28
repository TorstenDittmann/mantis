using System.Buffers;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>
/// Loads <see cref="StoredGeometry"/> and <see cref="StoredLevels"/> in the background, nearest to the camera first, and
/// keeps what it loaded within two memory budgets. Until a mesh is there its <see cref="Mesh.Standby"/> draws, and a
/// texture shows its preview. Keep one object for the whole game and set it on every scene as
/// <see cref="Scene.Details"/>. Gameplay must not read it: what has loaded depends on the speed of the machine.
/// See docs/detail-streaming.md.
/// </summary>
public sealed class DetailStream
{
    /// <summary>
    /// Most graphics memory for loaded detail, 256 MiB by default. Standbys and previews are not part of it. When the
    /// view needs more, the farthest detail keeps its standby.
    /// </summary>
    public long GpuBytes
    {
        get;
        set => field = value >= 0 ? value : throw new ArgumentOutOfRangeException(nameof(value));
    } = 256L << 20;

    /// <summary>
    /// Most processor memory for detail that is loading or waits for its upload, 64 MiB by default. What is left keeps
    /// uploaded detail ready for a return. A single detail that needs more loads alone.
    /// </summary>
    public long CpuBytes
    {
        get;
        set => field = value >= 0 ? value : throw new ArgumentOutOfRangeException(nameof(value));
    } = 64L << 20;

    /// <summary>Details that load at the same time, two by default. A browser build loads one with each frame.</summary>
    public int Loads
    {
        get;
        set => field = value is >= 1 and <= 16 ? value : throw new ArgumentOutOfRangeException(nameof(value));
    } = 2;

    /// <summary>Optional likely next camera. Live terrain uses its view and lights to warm weight maps.
    /// Foliage uses its eye to prepare plants within the existing retention distance.</summary>
    public Scene? TerrainPrefetch { get; set; }

    /// <summary>Weight texels or scatter candidates per live call on the drawing thread, per terrain or
    /// foliage set. A row of weights can finish. Complete-detail draws ignore this limit.</summary>
    public int TerrainSamples
    {
        get;
        set => field = value > 0 ? value : throw new ArgumentOutOfRangeException(nameof(value));
    } = 2048;

    /// <summary>Bytes of new weight maps or repacked plant pages per live call, per terrain or foliage set.
    /// One larger upload can proceed alone. Does not include mesh changes or renderer cache misses.</summary>
    public long TerrainUploadBytes
    {
        get;
        set => field = value > 0 ? value : throw new ArgumentOutOfRangeException(nameof(value));
    } = 2L << 20;

    /// <summary>
    /// How far ahead of the camera detail starts to load, in world units. Use at least the distance the camera covers
    /// while a detail loads. It applies to the ranges of a <see cref="ResidentScene"/> and to textures.
    /// </summary>
    public float Ahead
    {
        get;
        set => field = value >= 0 && float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(nameof(value));
    } = 16;

    /// <summary>
    /// Finish everything the frame needs before drawing it. Set it wherever the picture must depend on the tick alone:
    /// captures, seeks, paused and replayed frames. Hosts draw those with a blend of 1, so a game can set
    /// <c>Wait = blend == 1</c>. The budgets still apply.
    /// </summary>
    public bool Wait { get; set; }

    /// <summary>
    /// The last load that failed, with the name of the detail, or null. The standby draws on, and the load runs again
    /// after 2 and 10 seconds and then every minute, because a network or a disk can come back. The first failure of
    /// each detail also prints a line. A frame that must <see cref="Wait"/> throws instead.
    /// </summary>
    public Exception? Error { get; internal set; }

    /// <summary>What the renderer did up to the last draw. For displays and measurements only.</summary>
    public DetailStats Stats { get; internal set; }
}

/// <summary>Counters of a <see cref="DetailStream"/>. Totals count from the renderer's first frame with it.</summary>
public readonly record struct DetailStats
{
    /// <summary>Graphics memory that loaded detail holds, including what is on its way there.</summary>
    public long GpuBytes { get; init; }
    public long PeakGpuBytes { get; init; }
    /// <summary>Processor memory of detail that loads, waits for its upload or is kept for a return.</summary>
    public long CpuBytes { get; init; }
    public long PeakCpuBytes { get; init; }
    /// <summary>Bytes sent to the graphics memory in total.</summary>
    public long UploadedBytes { get; init; }
    /// <summary>Meshes and images in view that the last frame drew with a standby or too few levels.</summary>
    public int Fallbacks { get; init; }
    /// <summary>Fallbacks that ended, because the detail arrived or left the view.</summary>
    public int EndedFallbacks { get; init; }
    /// <summary>The longest time that one detail in view was missing, and the sum over all of them.</summary>
    public TimeSpan LongestFallback { get; init; }
    public TimeSpan TotalFallback { get; init; }
    /// <summary>Details that load or upload now.</summary>
    public int Loading { get; init; }
    /// <summary>Reads from storage, loads that stopped early, and details that made room for others.</summary>
    public int Reads { get; init; }
    public int Cancelled { get; init; }
    public int Evicted { get; init; }
    /// <summary>Loads that failed. See <see cref="DetailStream.Error"/>.</summary>
    public int Failed { get; init; }
    /// <summary>Details that came back from processor memory without a read.</summary>
    public int Returned { get; init; }
}

/// <summary>How soon a detail is needed. Smaller values come first.</summary>
internal enum DetailUrgency : byte
{
    /// <summary>In range and inside the camera's view.</summary>
    Visible,
    /// <summary>In range, but the camera looks elsewhere.</summary>
    Near,
    /// <summary>In range once the camera moved by <see cref="DetailStream.Ahead"/>.</summary>
    Ahead,
    /// <summary>A little beyond that. It keeps what it has and starts nothing.</summary>
    Keep,
    None
}

/// <summary>One thing the budgets decide about.</summary>
internal class DetailEntry
{
    public DetailUrgency Urgency = DetailUrgency.None;
    public float Distance = float.PositiveInfinity;
    /// <summary>Graphics memory of what the view needs, and of what is there.</summary>
    public long Bytes, Held;
    public bool Wanted;
    /// <summary>The last frame in which something wanted it.</summary>
    public long Used;

    public void Need(DetailUrgency urgency, float distance)
    {
        if (urgency > Urgency || urgency == Urgency && distance >= Distance) return;
        (Urgency, Distance) = (urgency, distance);
    }

    // Keep equal priorities in input order, including ties introduced by the discount on held detail.
    private readonly record struct Priority(DetailUrgency Urgency, float Rank, int Index) : IComparable<Priority>
    {
        public int CompareTo(Priority other)
        {
            if (Urgency != other.Urgency) return (int)Urgency - (int)other.Urgency;
            int distance = Rank.CompareTo(other.Rank);
            return distance != 0 ? distance : Index.CompareTo(other.Index);
        }
    }

    /// <summary>
    /// Sort by need and mark what fits into the budget. What is there already counts as a little nearer, so that two
    /// details at the edge of the budget do not replace each other over and over. A frame that must depend on the view
    /// alone passes <paramref name="fresh"/> to leave that out.
    /// </summary>
    public static void Choose(List<DetailEntry> entries, long budget, bool fresh)
    {
        var order = CollectionsMarshal.AsSpan(entries);
        if (order.Length > 1)
        {
            var rented = order.Length > 128 ? ArrayPool<Priority>.Shared.Rent(order.Length) : null;
            try
            {
                Span<Priority> keys = rented == null ? stackalloc Priority[order.Length] : rented.AsSpan(0, order.Length);
                bool sorted = true;
                for (int i = 0; i < order.Length; i++)
                {
                    var e = order[i];
                    keys[i] = new(e.Urgency, !fresh && e.Held != 0 ? e.Distance * .8f : e.Distance, i);
                    if (sorted && i > 0 && keys[i].CompareTo(keys[i - 1]) < 0) sorted = false;
                }
                if (!sorted) keys.Sort(order);
            }
            finally { if (rented != null) ArrayPool<Priority>.Shared.Return(rented); }
        }
        long left = budget;
        foreach (var entry in order)
        {
            entry.Wanted = entry.Urgency != DetailUrgency.None && entry.Bytes <= left;
            if (entry.Wanted) left -= entry.Bytes;
        }
    }
}

/// <summary>The camera of one frame, as far as the choice of detail needs it.</summary>
internal readonly struct DetailView
{
    public readonly Vector3 Eye;
    public readonly Matrix4x4 ViewProjection;
    private readonly LodProjection _lod;
    // Pixels per world unit at depth one, and the smallest ratio of depth to distance inside the view.
    private readonly float _focal, _depth;
    private readonly bool _flat;

    public DetailView(Scene scene, int width, int height)
    {
        var eye = scene.Lighting.GetValueOrDefault().EyeTime;
        Eye = new(eye.X, eye.Y, eye.Z);
        var m = ViewProjection = scene.ViewProjection;
        _lod = LodProjection.Create(m, width, height, scene.LodPixelError);
        Vector3 axis = new(m.M14, m.M24, m.M34), x = new(m.M11, m.M21, m.M31), y = new(m.M12, m.M22, m.M32);
        float norm = axis.LengthSquared();
        bool flat = _flat = !(norm > 1e-12f);
        float Scale(Vector3 column) => (flat ? column : column - axis * (Vector3.Dot(column, axis) / norm)).Length();
        float sx = Scale(x), sy = Scale(y);
        _focal = .5f * MathF.Max(width * sx, height * sy);
        float length = MathF.Sqrt(norm);
        _depth = _flat ? 1 : length / MathF.Sqrt(1 + norm / (sx * sx) + norm / (sy * sy));
        if (!float.IsFinite(_depth)) _depth = 0;
    }

    /// <summary>The most pixels that a length can cover at a distance from the eye, wherever the camera turns.</summary>
    public float Pixels(float length, float distance) => _flat ? length * _focal : length * _focal / MathF.Max(distance * _depth, 1e-3f);

    // Stretch of the instances in each block of a page, for errors in mesh units.
    private static readonly ConditionalWeakTable<ResidentPage, Vector2[]> Stretches = new();

    private static float Stretch(in Matrix4x4 m) =>
        LodProjection.Stretch(new(m.M11, m.M12, m.M13), new(m.M21, m.M22, m.M23), new(m.M31, m.M32, m.M33));

    private static Vector2[] StretchOf(ResidentPage page) => Stretches.GetValue(page, static page =>
    {
        var result = new Vector2[page.BlockCount];
        for (int i = 0; i < result.Length; i++)
        {
            var (low, high) = (float.PositiveInfinity, 0f);
            foreach (ref readonly var instance in page.Instances.AsSpan(page.Blocks[i].First, page.Blocks[i].Count))
            {
                float s = Stretch(instance.Model);
                (low, high) = (MathF.Min(low, s), MathF.Max(high, s));
            }
            result[i] = new(low, high);
        }
        return result;
    });

    /// <summary>
    /// How soon a batch can draw its own mesh, how close that is to the eye, and the largest scale of its instances.
    /// </summary>
    public (DetailUrgency Urgency, float Distance, float Scale) Of(in Batch batch, float ahead)
    {
        var urgency = DetailUrgency.None;
        float distance = float.PositiveInfinity, scale = 0;
        if (batch.Resident is not { } page)
        {
            // The game chose this mesh itself, so it is in range.
            var box = batch.Bounds;
            var blocks = box == null ? InstanceBlocks.Of(batch) : null;
            for (int i = 0; i < (blocks?.Count ?? 1); i++)
            {
                var (min, max) = blocks == null ? (box!.Value.Min, box.Value.Max) : (blocks.Min(i), blocks.Max(i));
                Add(Geometry.Visible(min, max, ViewProjection) ? DetailUrgency.Visible : DetailUrgency.Near, Away(min, max));
            }
            foreach (ref readonly var instance in batch.Instances.AsSpan()) scale = MathF.Max(scale, Stretch(instance.Model));
            return (urgency, distance, scale);
        }
        var stretches = StretchOf(page);
        for (int i = 0; i < page.BlockCount; i++)
        {
            ref readonly var block = ref page.Blocks[i];
            float away = Away(block.Min, block.Max);
            scale = MathF.Max(scale, stretches[i].Y);
            if (urgency == DetailUrgency.Visible && away >= distance) continue;
            if (!page.Ranged)
            {
                Add(Geometry.Visible(block.Min, block.Max, ViewProjection) ? DetailUrgency.Visible : DetailUrgency.Near, away);
                continue;
            }
            // Start with the widest margin, which rejects most blocks.
            if (!Overlaps(page, block, stretches[i], away, ahead * 1.5f, false)) continue;
            var found = DetailUrgency.Keep;
            if (Overlaps(page, block, stretches[i], away, ahead, false))
            {
                bool visible = Geometry.Visible(block.Min, block.Max, ViewProjection);
                found = !Overlaps(page, block, stretches[i], away, 0, visible) ? DetailUrgency.Ahead
                    : !visible ? DetailUrgency.Near : Selected(page, block) ? DetailUrgency.Visible : DetailUrgency.Ahead;
            }
            Add(found, away);
        }
        return (urgency, distance, scale);

        void Add(DetailUrgency found, float away)
        {
            if (found > urgency || found == urgency && away >= distance) return;
            (urgency, distance) = (found, away);
        }
    }

    private float Away(Vector3 min, Vector3 max) => float.IsFinite(min.X + max.X) ? Vector3.Distance(Eye, Vector3.Clamp(Eye, min, max)) : 0;

    // Exactly what the renderer draws of a block in view.
    private bool Selected(ResidentPage page, in ResidentBlock block)
    {
        for (int i = block.First; i < block.First + block.Count; i++)
        {
            if (page.InRange(block, Eye, _lod, i, blend: true)) return true;
            if (!page.PerInstance) return false;
        }
        return false;
    }

    // Whether the ranges of a block can hold for an eye within a margin, looking anywhere.
    private bool Overlaps(ResidentPage page, in ResidentBlock block, Vector2 stretch, float away, float margin, bool visible)
    {
        if (!Test(block, block, stretch, away, margin, visible)) return false;
        for (int i = block.Parent; i != 0; i = page.Blocks[i].Parent)
            if (!Test(page.Blocks[i], block, stretch, away, margin, visible)) return false;
        return true;
    }

    private bool Test(in ResidentBlock range, in ResidentBlock block, Vector2 stretch, float away, float margin, bool visible)
    {
        float low, high;
        if (range.Metric == RangeMetric.Distance)
        {
            float d = Away(range.Low, range.High);
            (low, high) = (d - margin, d + margin);
        }
        else
        {
            // Errors compare with depth, which lies between the distance and its smallest share inside the view.
            float unit = _lod.ErrorPerW;
            bool local = range.Metric == RangeMetric.LocalError;
            var (min, max) = local ? (block.Min, block.Max) : (range.Low, range.High);
            if (_flat) low = high = unit;
            else
            {
                float near = local ? away : Away(min, max);
                float far = Vector3.Distance(Eye, (min + max) * .5f) + Vector3.Distance(min, max) * .5f;
                low = MathF.Max(0, near - margin) * _depth * unit;
                high = (far + margin) * unit * MathF.Max(1, new Vector3(ViewProjection.M14, ViewProjection.M24, ViewProjection.M34).Length());
                if (visible) low = MathF.Min(low, _lod.Limit((min + max) * .5f, (max - min) * .5f));
            }
            if (local) (low, high) = (stretch.Y > 0 ? low / stretch.Y : 0, stretch.X > 0 ? high / stretch.X : float.MaxValue);
        }
        return high >= range.From && (range.Until == float.MaxValue || low < range.BlendUntil);
    }
}
