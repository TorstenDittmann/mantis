using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>
/// Indirect light that the GPU computes while the game runs. A grid of probes fills a box. Every tick some of them
/// trace rays through the scene, so walls, doors and lamps can change and the bounced light follows. Assign it to
/// <see cref="Scene.LiveLight"/> and keep the object between frames. See docs/live-light.md.
/// </summary>
public sealed class LiveLight
{
    /// <summary>Probes in one box.</summary>
    public const int ProbeLimit = 1 << 14;

    /// <param name="box">World box that holds the lit rooms. Outside it surfaces fade to the light of the environment.</param>
    /// <param name="spacing">Largest distance between probes in meters. Rooms need at least two probes across.</param>
    public LiveLight(BatchBounds box, float spacing = 1)
    {
        if (!float.IsFinite((box.Max - box.Min).LengthSquared()) || !(box.Max.X >= box.Min.X && box.Max.Y >= box.Min.Y && box.Max.Z >= box.Min.Z))
            throw new ArgumentException("Expected a finite box from Min to Max.", nameof(box));
        if (!(spacing > 0 && float.IsFinite(spacing))) throw new ArgumentOutOfRangeException(nameof(spacing), "Expected a positive spacing.");
        var grid = LightBaker.Grid(box, spacing);
        if (grid.Probes > ProbeLimit)
            throw new ArgumentException($"The box needs {grid.Probes} probes, more than {ProbeLimit}. Raise the spacing or shrink the box.");
        (Box, Spacing, Grid) = (box, spacing, grid);
        // About square, and as wide as the rows of a buffer that the GPU copies to an image.
        int width = 64;
        while (width < Rows(width)) width *= 2;
        Size = (width, Rows(width));
    }

    public BatchBounds Box { get; }
    public float Spacing { get; }
    /// <summary>
    /// Meters around the box in which objects block and reflect light. Rays that go further find the environment.
    /// </summary>
    public float Reach
    {
        get;
        init => field = value >= 0 && float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(nameof(value));
    } = 16;
    public int Probes => (int)Grid.Probes;

    internal LightBaker.ProbeGrid Grid { get; }
    /// <summary>Texels of the probes in the shared image, in the layout of <see cref="BakedLight"/>.</summary>
    internal (int Width, int Height) Size { get; }
    private readonly List<LightScene.Entry> _entries = [];

    private int Rows(int width) => (Probes + width / LightBaker.ProbeWidth - 1) / (width / LightBaker.ProbeWidth) * LightBaker.ProbeHeight;

    /// <summary>
    /// Give the light its own geometry. Without any it uses the batches of the scene, which is right as long as the game
    /// submits everything near the box. Add the geometry when the game leaves out what the camera does not see, for
    /// example through <see cref="StaticGeometry"/>, or to trace simpler shapes than it draws. Only opaque batches that
    /// cast shadows take part, without skinned meshes.
    /// </summary>
    /// <param name="batch">Move its instances through <see cref="DynamicInstances"/>.</param>
    /// <param name="albedo">
    /// Linear color it reflects. Needed when a project surface function computes the color. The light otherwise reads
    /// the material.
    /// </param>
    public LiveLight Add(Batch batch, Vector3? albedo = null)
    {
        ArgumentNullException.ThrowIfNull(batch.Mesh);
        ArgumentNullException.ThrowIfNull(batch.Instances);
        if (albedo is { } c && !(float.IsFinite(c.LengthSquared()) && c.X >= 0 && c.Y >= 0 && c.Z >= 0))
            throw new ArgumentException("Expected a finite nonnegative albedo.", nameof(albedo));
        _entries.Add(new(batch, albedo));
        return this;
    }

    public LiveLight Add(IEnumerable<Batch> batches)
    {
        ArgumentNullException.ThrowIfNull(batches);
        foreach (var batch in batches) Add(batch);
        return this;
    }

    /// <summary>Take out all geometry, for example before adding a changed set.</summary>
    public void Clear() => _entries.Clear();

    /// <summary>
    /// Count what the light traces in a scene, without a GPU. Throws when that is more than it can hold.
    /// </summary>
    public (int Objects, int Triangles) Measure(Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        var traced = new LightScene();
        var reach = new Vector3(Reach);
        traced.Update(Entries(scene, []), scene.Texture, Box.Min - reach, Box.Max + reach);
        return (traced.ObjectCount, traced.TriangleCount);
    }

    /// <summary>What to trace. The list serves batches that come from the scene.</summary>
    internal ReadOnlySpan<LightScene.Entry> Entries(Scene scene, List<LightScene.Entry> found)
    {
        if (_entries.Count > 0) return CollectionsMarshal.AsSpan(_entries);
        found.Clear();
        foreach (ref readonly var batch in CollectionsMarshal.AsSpan(scene.Batches))
            // One level of detail stands for all.
            if (batch.Resident is not { Finest: false }) found.Add(new(batch));
        return CollectionsMarshal.AsSpan(found);
    }
}

/// <summary>What happened to the scene that a light traces since the last tick.</summary>
internal enum LightChange { None, Gradual, Sudden }

/// <summary>
/// Decides which probes trace in a frame. It depends only on game time and on what changed, so equal ticks give equal
/// light at any frame rate.
/// </summary>
internal sealed class LiveLightPlan
{
    /// <summary>Probe updates in one tick.</summary>
    public const int Budget = 512;
    /// <summary>A probe of this age rests.</summary>
    public const int Enough = 48;
    // The age of a probe sets the weight of its next round, 2 / (age + 2). After a change probes stay at a lower age for
    // some rounds, because light needs rounds to bounce on and a mean over all of them would hold on to the first ones.
    // Then they grow older, and the noise falls. A wall that breaks calls for speed. Something that moves all the time
    // calls for a calm picture.
    private const int SuddenAge = 2, SuddenRounds = 24, GradualAge = 12, GradualRounds = 48;
    // Boxes of more probes than one tick can trace keep a part of the budget for those around a change.
    private const int NearBudget = Budget / 2;
    // Small boxes react faster than one round per tick, within the budget.
    private const int RoundsPerTick = 2;
    // A start fills the whole box in one frame. Large boxes get fewer rounds and improve over the next ticks.
    private const int StartWork = 1 << 17, FewestRounds = 8, MostRounds = SuddenRounds + Enough - SuddenAge;
    private const double Rate = 60;
    // Frames of one tick at any display rate. After more of them the clock stands still, and the light follows frames.
    private const int Still = 16;

    /// <summary>One traced probe: its number and age, and how often it traced since the start.</summary>
    public readonly record struct Entry(uint Probe, uint Traced);

    /// <summary>Consecutive rounds that trace the same entries. Only a start has more than one.</summary>
    public readonly record struct Step(int First, int Count, int Rounds);

    // Left counts the rounds until the age grows.
    private byte[] _age = [], _left = [];
    private uint[] _traced = [];
    private Entry[] _entries = [];
    private readonly List<int> _near = [];
    private int _next, _count, _repeats;
    private long _tick;
    private float _seconds;
    private bool _started;

    public ReadOnlySpan<Entry> Entries => _entries.AsSpan(0, _count);
    public List<Step> Steps { get; } = [];
    /// <summary>The first step replaces all light.</summary>
    public bool Starts { get; private set; }
    /// <summary>Probes that still improve.</summary>
    public int Unsettled { get; private set; }

    /// <summary>The age of a probe in a round of a start.</summary>
    public static int AgeIn(int round) => round < SuddenRounds ? Math.Min(round, SuddenAge) : SuddenAge + round - SuddenRounds;

    public void Reset() => _started = false;

    /// <param name="where">The part of the world that changed. Without it the change is everywhere.</param>
    public void Next(in LightBaker.ProbeGrid grid, float seconds, LightChange change, BatchBounds? where = null)
    {
        int probes = (int)grid.Probes;
        Steps.Clear();
        _count = 0;
        Starts = false;
        long tick = (long)Math.Floor(seconds * Rate + .01);
        // A seek or a pause of the program starts again, so the light does not depend on what came before.
        if (!_started || probes != _age.Length || tick < _tick || tick > _tick + Rate / 2)
        {
            if (_age.Length != probes)
                (_age, _left, _traced, _entries) = (new byte[probes], new byte[probes], new uint[probes], new Entry[2 * Math.Max(probes, Budget)]);
            int rounds = Math.Clamp(StartWork / probes, FewestRounds, MostRounds);
            for (int p = 0; p < probes; p++) _entries[p] = new((uint)p, 0);
            Array.Fill(_age, (byte)AgeIn(rounds));
            Array.Fill(_left, (byte)Math.Max(0, SuddenRounds - rounds));
            Array.Fill(_traced, (uint)rounds);
            _near.Clear();
            _count = probes;
            Steps.Add(new(0, probes, rounds));
            (Starts, _started, _next, _tick, _seconds, _repeats) = (true, true, 0, tick, seconds, 0);
            Count();
            return;
        }
        if (change != LightChange.None)
        {
            var (age, rounds) = change == LightChange.Sudden ? (SuddenAge, SuddenRounds) : (GradualAge, GradualRounds);
            for (int p = 0; p < probes; p++)
                // Movement after a sudden change must not end its fast rounds.
                if (_age[p] >= age) (_age[p], _left[p]) = ((byte)age, (byte)rounds);
            if (probes > Budget && where is { } box) Surround(grid, box);
        }
        _repeats = seconds == _seconds ? _repeats + 1 : 0;
        long steps = _repeats > Still ? 1 : Math.Min(tick - _tick, 2);
        (_tick, _seconds) = (tick, seconds);
        for (long s = 0; s < steps; s++) Take();
        Count();
    }

    // The probes in and around a box, as many cells to each side as the budget allows.
    private void Surround(in LightBaker.ProbeGrid grid, BatchBounds box)
    {
        var last = new Vector3(grid.Count.X - 1, grid.Count.Y - 1, grid.Count.Z - 1);
        Vector3 low = (box.Min - grid.Min) / grid.Spacing, high = (box.Max - grid.Min) / grid.Spacing;
        Vector3 from = default, to = default;
        int found = 0;
        for (int around = 1; ; around++)
        {
            Vector3 a = Vector3.Clamp(Each(low, MathF.Floor) - new Vector3(around - 1), Vector3.Zero, last);
            Vector3 b = Vector3.Clamp(Each(high, MathF.Ceiling) + new Vector3(around - 1), Vector3.Zero, last);
            var n = b - a + Vector3.One;
            int count = (int)(n.X * n.Y * n.Z);
            // A change that covers more than the budget gets as much of it as fits.
            if (found > 0 && (count > NearBudget || count == found && around > last.X + last.Y + last.Z)) break;
            (from, to, found) = (a, b, count);
            if (count > NearBudget) break;
        }
        _near.Clear();
        for (int z = (int)from.Z; z <= to.Z; z++)
            for (int y = (int)from.Y; y <= to.Y; y++)
                for (int x = (int)from.X; x <= to.X && _near.Count < NearBudget; x++) _near.Add((z * grid.Count.Y + y) * grid.Count.X + x);

        static Vector3 Each(Vector3 v, Func<float, float> round) => new(round(v.X), round(v.Y), round(v.Z));
    }

    private void Take()
    {
        int end = _count + Budget, start = _count;
        foreach (int p in _near)
            if (_left[p] > 0) Trace(p);
        if (_count > start) Steps.Add(new(start, _count - start, 1));
        for (int round = 0; round < RoundsPerTick && _count < end; round++)
        {
            int first = _count;
            for (int i = 0; i < _age.Length && _count < end; i++)
            {
                int p = _next;
                _next = _next + 1 == _age.Length ? 0 : _next + 1;
                if (_age[p] >= Enough || round > 0 && _left[p] == 0) continue;
                Trace(p);
            }
            if (_count > first) Steps.Add(new(first, _count - first, 1));
        }

        void Trace(int p)
        {
            _entries[_count++] = new((uint)p | (uint)_age[p] << 16, _traced[p]++);
            if (_left[p] > 0) _left[p]--;
            else _age[p]++;
        }
    }

    private void Count()
    {
        Unsettled = 0;
        foreach (byte age in _age) if (age < Enough) Unsettled++;
    }
}
