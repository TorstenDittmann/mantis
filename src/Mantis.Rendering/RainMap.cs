using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>What falls: rain and snow fall at different speeds, so the same wind slants them differently.</summary>
public enum Precipitation { Rain, Snow }

/// <summary>The straight path of a drop. It passes <paramref name="Ground"/> on X and Z at height zero.</summary>
/// <param name="Slant">Horizontal travel on X and Z per unit it falls.</param>
public readonly record struct RainLine(Vector2 Ground, Vector2 Slant)
{
    /// <summary>The drop's place at a height.</summary>
    public Vector3 At(float height) => new(Ground.X - Slant.X * height, height, Ground.Y - Slant.Y * height);
}

/// <summary>
/// Heights of the scene seen along falling rain and falling snow, around the eye. Falling drops, wetness, puddles
/// and snow cover all read it, and so does <see cref="Weather.Cover(Vector3)"/>, so holes, arches and turned roofs
/// shelter what they really cover. Create one, keep it, and call <see cref="Update(Scene, bool)"/> each frame.
/// See docs/weather.md#shelter-from-the-scene.
/// </summary>
public sealed class RainMap
{
    /// <summary>Texels per side of the squares that redraw on their own.</summary>
    internal const int Tile = 32;
    /// <summary>Slants snap to this step, so a slow change of the wind does not redraw the map every frame.</summary>
    internal const float SlantStep = 1 / 32f;
    /// <summary>The flattest path the map draws, in units sideways per unit down.</summary>
    public const float MaxSlant = 6;
    /// <summary>
    /// Texels a surface point moves away from its surface before the test, so that a slope does not shelter itself.
    /// </summary>
    internal const float Offset = 1.5f;
    private const float Nothing = -1e9f;

    /// <param name="texels">Heights per side: 256, 512, 1024 or 2048.</param>
    /// <param name="spacing">World units between heights. The map spans texels times spacing.</param>
    public RainMap(int texels = 1024, float spacing = .125f)
    {
        if (texels is not (256 or 512 or 1024 or 2048))
            throw new ArgumentOutOfRangeException(nameof(texels), "Expected 256, 512, 1024 or 2048 texels.");
        if (!(spacing is >= .01f and <= 10))
            throw new ArgumentOutOfRangeException(nameof(spacing), "Expected a spacing in [0.01, 10].");
        Texels = texels;
        Spacing = spacing;
    }

    public int Texels { get; }
    public float Spacing { get; }

    /// <summary>
    /// Which batches shelter. Null takes everything opaque that casts a sun shadow, without foliage and cutouts.
    /// Skinned meshes, vertex functions and <see cref="DynamicInstances"/> never shelter.
    /// </summary>
    public Func<Batch, bool>? Casters { get; init; }

    /// <summary>
    /// The game's own answer instead of the scene: the height of the highest surface on a drop's path, or negative
    /// infinity for none. It runs on the calling thread for each height that needs drawing.
    /// Report changes with <see cref="Invalidate"/>.
    /// </summary>
    public Func<RainLine, float>? Lookup { get; init; }

    /// <summary>Main thread milliseconds of the last update.</summary>
    public double UpdateMs { get; private set; }
    /// <summary>Milliseconds spent drawing the heights that were published last, on any thread.</summary>
    public double DrawMs { get; private set; }
    /// <summary>Squares of 32 by 32 heights redrawn since the map was created.</summary>
    public long DrawnTiles { get; private set; }
    /// <summary>Whether a redraw is under way. The map answers from the previous heights until it is done.</summary>
    public bool Pending => _job != null;

    // One drawn set of heights. The texel (x, z) of the world lies at (x mod Texels, z mod Texels), so moving the
    // window leaves the heights that stay in it where they are.
    internal sealed class Layer
    {
        public float[] Heights = [];
        public int X, Z;
        public Vector2 Slant;
        public bool Valid;
        public Page[] Pages = [];
        /// <summary>Grows with each change of the heights. Hosts keep the last version they uploaded.</summary>
        public long Version;
        /// <summary>The squares that changed from the version before.</summary>
        public bool[] Changed = [];
    }

    internal readonly Layer[] Layers = [new(), new()];
    // The heights of the version before, which the next redraw brings up to date and fills.
    // A redraw that found nothing to change gives its heights back, whatever they hold.
    private readonly (float[]? Heights, bool Previous)[] _spare = new (float[]?, bool)[2];
    private readonly List<BatchBounds> _invalid = [];
    private Page[] _pages = [];
    // What a redraw works with, kept for the next one. Only one job is under way at a time.
    private readonly HashSet<Page> _kept = [];
    private readonly Dictionary<ulong, (int Count, Block Block)> _before = [];
    private readonly List<Block>[] _blocks = [[], []];
    private readonly List<Page> _changed = [];
    private Job? _job;
    private Task? _task;

    /// <summary>
    /// Follow the scene's casters, wind and eye, and attach this map to <see cref="Scene.Weather"/>. Call once per
    /// frame, after the last batch is added and Scene.Weather and Scene.Lighting are set.
    /// <para>
    /// Changes draw on a worker and show a few frames later. With <paramref name="wait"/> they show in this frame.
    /// Use it wherever the picture must depend on the tick alone. Hosts draw captures, seeks and paused
    /// frames with a blend of 1, so a game can pass <c>blend == 1</c>.
    /// </para>
    /// </summary>
    public void Update(Scene scene, bool wait)
    {
        ArgumentNullException.ThrowIfNull(scene);
        if (scene.Weather is not { } weather) return;
        var eye = scene.Lighting.GetValueOrDefault().EyeTime;
        Update(weather, new(eye.X, eye.Y, eye.Z), scene.Batches, wait);
        scene.Weather = weather with { Map = this };
    }

    /// <summary>
    /// Draw the heights around a point from a list of casters, without a scene. For game rules on a server or in a
    /// tick, whose answers must not depend on the camera or the frame rate.
    /// </summary>
    public void Update(Weather weather, Vector3 center, IReadOnlyList<Batch> casters) => Update(weather, center, casters, true);

    /// <summary>Redraw what <see cref="Lookup"/> reports inside a box, from the next update.</summary>
    public void Invalidate(BatchBounds area)
    {
        if (!ResidentScene.Valid(area)) throw new ArgumentException("Expected finite ordered bounds.", nameof(area));
        _invalid.Add(area);
    }

    private void Update(Weather weather, Vector3 center, IReadOnlyList<Batch> casters, bool wait)
    {
        ArgumentNullException.ThrowIfNull(weather);
        ArgumentNullException.ThrowIfNull(casters);
        weather.Validate();
        if (!float.IsFinite(center.X + center.Y + center.Z)) throw new ArgumentException("Expected a finite center.", nameof(center));
        long start = Stopwatch.GetTimestamp();
        try
        {
            Span<bool> used = [weather.UsesRain, weather.UsesSnow];
            if (!used[0] && !used[1]) return;
            if (Lookup == null) Collect(casters);
            Span<Target> wanted = stackalloc Target[2];
            bool jump = false;
            for (int i = 0; i < 2; i++)
            {
                wanted[i] = Aim(weather, (Precipitation)i, center);
                var layer = Layers[i];
                // Nothing near this place is drawn yet. Old heights would answer wrongly for a whole room. Nobody sees
                // that where rain or snow only begins, so the picture does not wait for the first heights there.
                if ((i == 0 ? weather.RainShown : weather.SnowShown) > Begins) jump |= !layer.Valid || Math.Abs(layer.X - wanted[i].X) >= Texels / 2 ||
                    Math.Abs(layer.Z - wanted[i].Z) >= Texels / 2;
            }
            bool now = wait || jump || Lookup != null;
            if (_job != null)
            {
                if (now) Finish();
                else if (Threads) { if (_task!.IsCompleted) Finish(); }
                else if (_job.Run(Slice)) Finish();
                if (_job != null) return;
            }
            var next = new Job(this);
            for (int i = 0; i < 2; i++)
                if (used[i] && Stale(Layers[i], wanted[i])) next.Add(i, wanted[i], _pages, _invalid);
            // Both layers draw again from a lookup that changed. A layer that is not in use starts over later.
            if (_invalid.Count != 0)
            {
                for (int i = 0; i < 2; i++) if (!used[i]) Layers[i].Valid = false;
                _invalid.Clear();
            }
            if (next.Empty) return;
            _job = next;
            if (now) Finish();
            else if (Threads) _task = Task.Run(() => next.Run(long.MaxValue));
        }
        finally { UpdateMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds; }
    }

    // Weaker rain or snow than this shows no missing shelter.
    private const float Begins = .03f;
    // Browser builds have one thread. A redraw then takes a share of each frame.
    private static bool Threads => !OperatingSystem.IsBrowser();
    private static long Slice => Stopwatch.Frequency / 500;

    private bool Stale(Layer layer, in Target target) => !layer.Valid || layer.X != target.X || layer.Z != target.Z ||
        layer.Slant != target.Slant || !ReferenceEquals(layer.Pages, _pages) || _invalid.Count != 0;

    private void Finish()
    {
        var job = _job!;
        _job = null;
        var task = _task;
        _task = null;
        if (task != null) task.GetAwaiter().GetResult();
        else job.Run(long.MaxValue);
        DrawMs = job.Milliseconds;
        foreach (var work in job.Works)
        {
            var layer = Layers[work.Index];
            // Blocks name their casters, which may leave the scene now.
            work.Blocks.Clear();
            layer.X = work.Target.X;
            layer.Z = work.Target.Z;
            layer.Slant = work.Target.Slant;
            layer.Pages = work.Pages;
            layer.Valid = true;
            if (work.Tiles == 0)
            {
                _spare[work.Index] = (work.Heights, work.Previous);
                continue;
            }
            DrawnTiles += work.Tiles;
            _spare[work.Index] = layer.Heights.Length == 0 ? default : (layer.Heights, true);
            layer.Heights = work.Heights;
            layer.Changed = work.Dirty;
            layer.Version++;
        }
    }

    internal readonly record struct Target(int X, int Z, Vector2 Slant);

    internal static Vector2 Snap(Vector2 slant)
    {
        float length = slant.Length();
        if (length > MaxSlant) slant *= MaxSlant / length;
        return new(MathF.Round(slant.X / SlantStep) * SlantStep, MathF.Round(slant.Y / SlantStep) * SlantStep);
    }

    private Target Aim(Weather weather, Precipitation kind, Vector3 center)
    {
        var slant = Snap((weather.SteadyWind ?? weather.Wind) / (kind == Precipitation.Rain ? Weather.RainSpeed : Weather.SnowSpeed));
        int Origin(float at) => checked((int)MathF.Floor(at / (Spacing * Tile) + .5f)) * Tile - Texels / 2;
        return new(Origin(center.X + slant.X * center.Y), Origin(center.Z + slant.Y * center.Y), slant);
    }

    /// <summary>
    /// How sheltered a surface point is, from 0 in open air to 1 under cover, as the shaders see it. The normal
    /// keeps the outside of a wall apart from the inside. Points outside the map are open.
    /// </summary>
    public float Cover(Precipitation kind, Vector3 point, Vector3 normal)
    {
        var layer = Layers[(int)kind];
        if (!layer.Valid) return 0;
        // Raise the point along the drop's path and move it sideways, so the lift does not shift a slanted edge.
        float x = (point.X + layer.Slant.X * point.Y) / Spacing + Offset * normal.X - .5f;
        float z = (point.Z + layer.Slant.Y * point.Y) / Spacing + Offset * normal.Z - .5f;
        float height = point.Y + Offset * Spacing * normal.Y;
        float fx = MathF.Floor(x), fz = MathF.Floor(z);
        float lx = fx - layer.X, lz = fz - layer.Z;
        if (!(lx >= 0 && lz >= 0 && lx < Texels - 1 && lz < Texels - 1)) return 0;
        int ix = (int)fx, iz = (int)fz, mask = Texels - 1;
        float Covered(int tx, int tz) => layer.Heights[(tz & mask) * Texels + (tx & mask)] > height ? 1 : 0;
        x -= fx;
        z -= fz;
        float near = Covered(ix, iz) * (1 - x) + Covered(ix + 1, iz) * x;
        float far = Covered(ix, iz + 1) * (1 - x) + Covered(ix + 1, iz + 1) * x;
        return near * (1 - z) + far * z;
    }

    /// <summary>
    /// Where the drop or flake that passes a point lands: the highest surface on its path. It lies above the point when
    /// that is sheltered. False outside the map, where nothing is below, and before the first update with this kind of
    /// weather. The answer is as fine as <see cref="Spacing"/> and knows nothing of <see cref="Weather.Shelters"/>.
    /// Terrain can answer too low by the error of its shadow grid.
    /// </summary>
    public bool Land(Precipitation kind, Vector3 from, out Vector3 point)
    {
        point = default;
        var layer = Layers[(int)kind];
        if (!layer.Valid) return false;
        var line = new RainLine(new(from.X + layer.Slant.X * from.Y, from.Z + layer.Slant.Y * from.Y), layer.Slant);
        float x = MathF.Floor(line.Ground.X / Spacing), z = MathF.Floor(line.Ground.Y / Spacing);
        float lx = x - layer.X, lz = z - layer.Z;
        if (!(lx >= 0 && lz >= 0 && lx < Texels && lz < Texels)) return false;
        int mask = Texels - 1;
        float height = layer.Heights[((int)z & mask) * Texels + ((int)x & mask)];
        if (height <= Nothing) return false;
        point = line.At(height);
        return true;
    }

    /// <summary>One batch as it was submitted. Its blocks are measured by the first job that needs them.</summary>
    internal sealed class Page(in Batch batch)
    {
        public readonly Mesh Mesh = batch.Mesh;
        public readonly Instance[] Instances = batch.Instances;
        public readonly ulong Revision = batch.Mesh.VertexRevision;
        /// <summary>Coarse ground lies above the drawn one in places and would shelter it, so it counts as this much lower.</summary>
        public readonly float Lower = batch.HeightError;
        private readonly Batch _batch = batch;
        private Block[]? _blocks;

        public bool Same(in Batch other) => ReferenceEquals(Mesh.VertexStore, other.Mesh.VertexStore) &&
            ReferenceEquals(Mesh.IndexStore, other.Mesh.IndexStore) && Revision == other.Mesh.VertexRevision && Lower == other.HeightError &&
            (ReferenceEquals(Instances, other.Instances) || _batch.Resident == null && other.Resident == null &&
                Instances.Length == other.Instances.Length &&
                MemoryMarshal.AsBytes(Instances.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(other.Instances.AsSpan())));

        public Block[] Blocks => _blocks ??= Measure();

        private Block[] Measure()
        {
            var id = Meshes.GetValue(Mesh.VertexStore, static _ => new Identity()).Value * 0x9E3779B97F4A7C15ul
                ^ Meshes.GetValue(Mesh.IndexStore, static _ => new Identity()).Value * 0xC2B2AE3D27D4EB4Ful ^ Revision ^ (ulong)BitConverter.SingleToUInt32Bits(Lower) << 32;
            var lower = new Vector3(0, Lower, 0);
            if (_batch.Resident is { } resident)
            {
                // Levels of detail share a page. Rain falls on the finest one.
                var all = resident.Blocks.AsSpan(0, resident.BlockCount);
                int finest = 0, next = 0;
                foreach (ref readonly var block in all) if (Finest(resident, block)) finest++;
                var chosen = new Block[finest];
                foreach (ref readonly var block in all)
                    if (Finest(resident, block)) chosen[next++] = new(this, block.First, block.Count, block.Min - lower, block.Max - lower,
                        Hash(id, Instances.AsSpan(block.First, block.Count)));
                return chosen;
            }
            var bounds = InstanceBlocks.Of(_batch);
            var blocks = new Block[bounds.Count];
            for (int i = 0; i < blocks.Length; i++)
            {
                int first = i * InstanceBlocks.Size, count = Math.Min(InstanceBlocks.Size, Instances.Length - first);
                blocks[i] = new(this, first, count, bounds.Min(i) - lower, bounds.Max(i) - lower, Hash(id, Instances.AsSpan(first, count)));
            }
            return blocks;
        }

        private static bool Finest(ResidentPage page, in ResidentBlock block)
        {
            if (block.From > 0) return false;
            for (int i = block.Parent; i != 0; i = page.Blocks[i].Parent)
                if (page.Blocks[i].From > 0) return false;
            return true;
        }

        private static ulong Hash(ulong seed, ReadOnlySpan<Instance> instances)
        {
            ulong h = seed;
            foreach (ulong word in MemoryMarshal.Cast<Instance, ulong>(instances))
                h = (BitOperations.RotateLeft(h, 27) ^ word) * 0x9FB21C651E98DF25ul;
            return h ^ h >> 32;
        }

        private sealed class Identity
        {
            private static long _next;
            public readonly ulong Value = (ulong)Interlocked.Increment(ref _next);
        }
        private static readonly ConditionalWeakTable<object, Identity> Meshes = new();
    }

    internal readonly record struct Block(Page Page, int First, int Count, Vector3 Min, Vector3 Max, ulong Hash);

    // Keep the previous array while the casters are the same, which makes a still scene cost one comparison each.
    private void Collect(IReadOnlyList<Batch> batches)
    {
        int n = 0;
        List<Page>? changed = null;
        for (int i = 0; i < batches.Count; i++)
        {
            var batch = batches[i];
            if (!Shelters(batch)) continue;
            bool same = n < _pages.Length && _pages[n].Same(batch);
            if (!same && changed == null) (changed = _changed).AddRange(_pages.AsSpan(0, n));
            changed?.Add(same ? _pages[n] : new Page(batch));
            n++;
        }
        if (changed != null)
        {
            _pages = [.. changed];
            changed.Clear();
        }
        else if (n != _pages.Length) _pages = _pages[..n];
    }

    private bool Shelters(in Batch batch)
    {
        var mesh = batch.Mesh;
        if (batch.Instances.Length == 0 || mesh.IndexCount == 0 || mesh.Skin != null || batch.InstanceRevision != 0
            || mesh.Shading?.Shader.Vertex != null) return false;
        if (Casters != null) return Casters(batch);
        return (batch.Passes & RenderPass.Shadow) != 0 && (batch.ShadowCascades & 1) != 0 && mesh.Surface != Surface.Foliage
            && mesh.Maps is not { Alpha: not AlphaMode.Opaque };
    }

    private sealed class Work(int index, Target target, Page[] pages, float[] heights, bool[] dirty, List<Block> blocks)
    {
        public readonly int Index = index;
        public readonly Target Target = target;
        public readonly Page[] Pages = pages;
        public readonly float[] Heights = heights;
        public readonly bool[] Dirty = dirty;
        public int Tiles;
        public readonly List<Block> Blocks = blocks;
        public int Next;
        public bool Started;
        // Everything to fill in before the first step.
        public Layer Old = null!;
        public BatchBounds[] Invalid = [];
        /// <summary>Whether Heights still holds the version before the layer's.</summary>
        public bool Previous;
    }

    private sealed class Job(RainMap map)
    {
        public readonly List<Work> Works = [];
        public double Milliseconds;
        public bool Empty => Works.Count == 0;
        private readonly int _texels = map.Texels, _side = map.Texels / Tile;
        private readonly float _spacing = map.Spacing;
        private (float X, float Z, float Y)[] _corners = [];

        public void Add(int index, Target target, Page[] pages, List<BatchBounds> invalid)
        {
            int size = _texels * _texels;
            var (spare, previous) = map._spare[index];
            map._spare[index] = default;
            Works.Add(new(index, target, pages, spare ?? new float[size], new bool[_side * _side], map._blocks[index])
                { Old = map.Layers[index], Invalid = [.. invalid], Previous = previous });
        }

        /// <summary>Draw until done or for a number of stopwatch ticks. True when done.</summary>
        public bool Run(long budget)
        {
            long start = Stopwatch.GetTimestamp();
            try
            {
                foreach (var work in Works)
                {
                    if (!work.Started)
                    {
                        Start(work);
                        work.Started = true;
                    }
                    while (work.Next < work.Blocks.Count)
                    {
                        if (budget != long.MaxValue && Stopwatch.GetTimestamp() - start >= budget) return false;
                        Draw(work, work.Blocks[work.Next++]);
                    }
                }
                return true;
            }
            finally { Milliseconds += Stopwatch.GetElapsedTime(start).TotalMilliseconds; }
        }

        private void Start(Work work)
        {
            var (old, target) = (work.Old, work.Target);
            work.Blocks.Clear();
            if (!old.Valid || old.Slant != target.Slant) Array.Fill(work.Dirty, true);
            else
            {
                // Squares that enter the window.
                for (int z = target.Z / Tile; z < target.Z / Tile + _side; z++)
                    for (int x = target.X / Tile; x < target.X / Tile + _side; x++)
                        if (x * Tile < old.X || z * Tile < old.Z || x * Tile >= old.X + _texels || z * Tile >= old.Z + _texels)
                            work.Dirty[Index(x, z)] = true;
                // Then whatever changed below, above or in place of a caster.
                if (!ReferenceEquals(old.Pages, work.Pages))
                {
                    var (kept, before) = (map._kept, map._before);
                    // A redraw that failed may have left something.
                    kept.Clear();
                    before.Clear();
                    foreach (var page in work.Pages) kept.Add(page);
                    foreach (var page in old.Pages)
                    {
                        if (kept.Remove(page)) continue;
                        foreach (var block in page.Blocks)
                        {
                            ref var entry = ref CollectionsMarshal.GetValueRefOrAddDefault(before, block.Hash, out _);
                            entry = (entry.Count + 1, block);
                        }
                    }
                    foreach (var page in work.Pages)
                    {
                        if (!kept.Contains(page)) continue;
                        foreach (var block in page.Blocks)
                        {
                            ref var entry = ref CollectionsMarshal.GetValueRefOrNullRef(before, block.Hash);
                            if (!Unsafe.IsNullRef(ref entry) && entry.Count > 0) entry.Count--;
                            else Mark(work, block.Min, block.Max);
                        }
                    }
                    foreach (var (count, block) in before.Values)
                        if (count > 0) Mark(work, block.Min, block.Max);
                    kept.Clear();
                    before.Clear();
                }
                foreach (var area in work.Invalid) Mark(work, area.Min, area.Max);
            }
            work.Tiles = work.Dirty.Count(static d => d);
            if (work.Tiles == 0) return;
            for (int tile = 0; tile < work.Dirty.Length; tile++)
            {
                if (!work.Dirty[tile] && work.Previous && !old.Changed[tile]) continue;
                for (int row = 0; row < Tile; row++)
                {
                    int at = (tile / _side * Tile + row) * _texels + tile % _side * Tile;
                    var heights = work.Heights.AsSpan(at, Tile);
                    if (work.Dirty[tile]) heights.Fill(Nothing);
                    else old.Heights.AsSpan(at, Tile).CopyTo(heights);
                }
            }
            if (map.Lookup is { } lookup)
            {
                Ask(work, lookup);
                return;
            }
            foreach (var page in work.Pages)
                foreach (var block in page.Blocks)
                    if (Touches(work, block.Min, block.Max)) work.Blocks.Add(block);
        }

        private int Index(int tileX, int tileZ) => (tileZ & (_side - 1)) * _side + (tileX & (_side - 1));

        // The texels whose centers a box can cover, clipped to the window. Paths lean, so the height widens it.
        private bool Span(Work work, Vector3 min, Vector3 max, out int x0, out int x1, out int z0, out int z1)
        {
            var (s, target) = (work.Target.Slant, work.Target);
            float ax = min.X + MathF.Min(s.X * min.Y, s.X * max.Y), bx = max.X + MathF.Max(s.X * min.Y, s.X * max.Y);
            float az = min.Z + MathF.Min(s.Y * min.Y, s.Y * max.Y), bz = max.Z + MathF.Max(s.Y * min.Y, s.Y * max.Y);
            // Boxes come from another calculation than the triangles, so leave room for rounding.
            x0 = Clamp(ax / _spacing - 1, target.X);
            x1 = Clamp(bx / _spacing + 1, target.X);
            z0 = Clamp(az / _spacing - 1, target.Z);
            z1 = Clamp(bz / _spacing + 1, target.Z);
            // An empty mesh or one without finite bounds shelters nothing.
            return x0 < x1 && z0 < z1;
        }

        private int Clamp(float texel, int origin) =>
            float.IsNaN(texel) ? origin : (int)MathF.Floor(Math.Clamp(texel, origin, origin + _texels));

        private void Mark(Work work, Vector3 min, Vector3 max)
        {
            if (!Span(work, min, max, out int x0, out int x1, out int z0, out int z1)) return;
            for (int z = z0 >> 5; z <= (z1 - 1) >> 5; z++)
                for (int x = x0 >> 5; x <= (x1 - 1) >> 5; x++) work.Dirty[Index(x, z)] = true;
        }

        private bool Touches(Work work, Vector3 min, Vector3 max)
        {
            if (!Span(work, min, max, out int x0, out int x1, out int z0, out int z1)) return false;
            for (int z = z0 >> 5; z <= (z1 - 1) >> 5; z++)
                for (int x = x0 >> 5; x <= (x1 - 1) >> 5; x++)
                    if (work.Dirty[Index(x, z)]) return true;
            return false;
        }

        private void Ask(Work work, Func<RainLine, float> lookup)
        {
            var target = work.Target;
            for (int z = target.Z; z < target.Z + _texels; z++)
                for (int x = target.X; x < target.X + _texels; x++)
                {
                    if (!work.Dirty[Index(x >> 5, z >> 5)]) continue;
                    float height = lookup(new(new((x + .5f) * _spacing, (z + .5f) * _spacing), target.Slant));
                    if (float.IsNaN(height)) throw new InvalidOperationException("The rain lookup returned no number.");
                    work.Heights[(z & (_texels - 1)) * _texels + (x & (_texels - 1))] = MathF.Max(height, Nothing);
                }
        }

        // The highest surface wins whatever the order, and heights do not depend on where the window starts. So a
        // map that followed the eye equals one drawn from nothing.
        private void Draw(Work work, in Block block)
        {
            var mesh = block.Page.Mesh;
            var vertices = mesh.Vertices;
            var indices = mesh.Indices;
            if (_corners.Length < vertices.Length) _corners = new (float, float, float)[vertices.Length];
            var (center, radius) = InstanceBlocks.LocalBounds(mesh);
            var slant = work.Target.Slant;
            float scale = 1 / _spacing, lower = block.Page.Lower;
            foreach (ref readonly var instance in block.Page.Instances.AsSpan(block.First, block.Count))
            {
                var m = instance.Model;
                if (block.Count > 1)
                {
                    var c = new Vector3(center.X * m.M11 + center.Y * m.M21 + center.Z * m.M31 + m.M41,
                        center.X * m.M12 + center.Y * m.M22 + center.Z * m.M32 + m.M42 - lower,
                        center.X * m.M13 + center.Y * m.M23 + center.Z * m.M33 + m.M43);
                    var r = new Vector3(
                        radius.X * MathF.Abs(m.M11) + radius.Y * MathF.Abs(m.M21) + radius.Z * MathF.Abs(m.M31),
                        radius.X * MathF.Abs(m.M12) + radius.Y * MathF.Abs(m.M22) + radius.Z * MathF.Abs(m.M32),
                        radius.X * MathF.Abs(m.M13) + radius.Y * MathF.Abs(m.M23) + radius.Z * MathF.Abs(m.M33));
                    if (!Touches(work, c - r, c + r)) continue;
                }
                // Along the slant, a drop keeps x + slant * y. Plain sums keep every machine at the same heights.
                for (int i = 0; i < vertices.Length; i++)
                {
                    var p = vertices[i].Position;
                    float x = p.X * m.M11 + p.Y * m.M21 + p.Z * m.M31 + m.M41;
                    float y = p.X * m.M12 + p.Y * m.M22 + p.Z * m.M32 + m.M42 - lower;
                    float z = p.X * m.M13 + p.Y * m.M23 + p.Z * m.M33 + m.M43;
                    _corners[i] = ((x + slant.X * y) * scale, (z + slant.Y * y) * scale, y);
                }
                for (int i = 0; i + 2 < indices.Length; i += 3)
                    Triangle(work, _corners[indices[i]], _corners[indices[i + 1]], _corners[indices[i + 2]]);
            }
        }

        private void Triangle(Work work, (float X, float Z, float Y) a, (float X, float Z, float Y) b, (float X, float Z, float Y) c)
        {
            if (a.Z > b.Z) (a, b) = (b, a);
            if (b.Z > c.Z) (b, c) = (c, b);
            if (a.Z > b.Z) (a, b) = (b, a);
            var target = work.Target;
            // Texel z has its center at z + .5. Half-open rows and spans give a shared edge to one triangle.
            int z0 = Clamp(MathF.Ceiling(a.Z - .5f), target.Z), z1 = Clamp(MathF.Ceiling(c.Z - .5f), target.Z);
            if (z0 >= z1) return;
            float area = (b.X - a.X) * (c.Z - a.Z) - (c.X - a.X) * (b.Z - a.Z);
            if (area == 0 || !float.IsFinite(area)) return;
            float dx = ((b.Y - a.Y) * (c.Z - a.Z) - (c.Y - a.Y) * (b.Z - a.Z)) / area;
            float dz = ((c.Y - a.Y) * (b.X - a.X) - (b.Y - a.Y) * (c.X - a.X)) / area;
            float low = MathF.Min(a.Y, MathF.Min(b.Y, c.Y)), high = MathF.Max(a.Y, MathF.Max(b.Y, c.Y));
            int mask = _texels - 1;
            for (int z = z0; z < z1; z++)
            {
                float at = z + .5f;
                float full = Cross(a, c, at), half = at < b.Z ? Cross(a, b, at) : Cross(b, c, at);
                int x0 = Clamp(MathF.Ceiling(MathF.Min(full, half) - .5f), target.X);
                int x1 = Clamp(MathF.Ceiling(MathF.Max(full, half) - .5f), target.X);
                if (x0 >= x1) continue;
                float row = a.Y + dz * (at - a.Z);
                int line = (z & mask) * _texels;
                int tiles = ((z >> 5) & (_side - 1)) * _side;
                // Ground under the whole map costs only the squares that are drawn.
                for (int next; x0 < x1; x0 = next)
                {
                    next = Math.Min(x1, (x0 | (Tile - 1)) + 1);
                    if (!work.Dirty[tiles + ((x0 >> 5) & (_side - 1))]) continue;
                    var heights = work.Heights.AsSpan(line + (x0 & mask), next - x0);
                    for (int i = 0; i < heights.Length; i++)
                    {
                        float y = Math.Clamp(row + dx * (x0 + i + .5f - a.X), low, high);
                        if (y > heights[i]) heights[i] = y;
                    }
                }
            }
        }

        // Both triangles of an edge see its ends in the same order, so they agree on the crossing.
        private static float Cross((float X, float Z, float Y) from, (float X, float Z, float Y) to, float z)
        {
            if (from.Z == to.Z && from.X > to.X) (from, to) = (to, from);
            return from.Z == to.Z ? from.X : from.X + (to.X - from.X) * ((z - from.Z) / (to.Z - from.Z));
        }
    }
}
