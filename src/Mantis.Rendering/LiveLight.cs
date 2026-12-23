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

/// <summary>
/// Decides which probes trace in a frame. It depends only on game time and on what changed, so equal ticks give equal
/// light at any frame rate.
/// </summary>
internal sealed class LiveLightPlan
{
    /// <summary>Probes that trace in one tick.</summary>
    public const int Budget = 512;
    /// <summary>A probe that traced this often since the last change rests.</summary>
    public const int Enough = 64;
    /// <summary>How often a probe counts as traced after a change. Few enough that new light soon outweighs the old.</summary>
    private const int Recall = 8;
    // A start fills the whole box in one frame. Large boxes get fewer rounds and improve over the next ticks.
    private const int StartWork = 1 << 17, FewestRounds = 8;
    private const double Rate = 60;
    // Frames of one tick at any display rate. After more of them the clock stands still, and the light follows frames.
    private const int Still = 16;

    /// <summary>One traced probe: its number and age, and how often it traced since the start.</summary>
    public readonly record struct Entry(uint Probe, uint Traced);

    /// <summary>Consecutive rounds that trace the same entries, each one time older.</summary>
    public readonly record struct Step(int First, int Count, int Rounds);

    private byte[] _age = [];
    private uint[] _traced = [];
    private Entry[] _entries = [];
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

    public void Reset() => _started = false;

    public void Next(int probes, float seconds, bool changed)
    {
        Steps.Clear();
        _count = 0;
        Starts = false;
        long tick = (long)Math.Floor(seconds * Rate + .01);
        // A seek or a pause of the program starts again, so the light does not depend on what came before.
        if (!_started || probes != _age.Length || tick < _tick || tick > _tick + Rate / 2)
        {
            if (_age.Length != probes) (_age, _traced, _entries) = (new byte[probes], new uint[probes], new Entry[2 * Math.Max(probes, Budget)]);
            int rounds = Math.Clamp(StartWork / probes, FewestRounds, Enough);
            for (int p = 0; p < probes; p++) _entries[p] = new((uint)p, 0);
            Array.Fill(_age, (byte)rounds);
            Array.Fill(_traced, (uint)rounds);
            _count = probes;
            Steps.Add(new(0, probes, rounds));
            (Starts, _started, _next, _tick, _seconds, _repeats) = (true, true, 0, tick, seconds, 0);
            Count();
            return;
        }
        if (changed)
            foreach (ref byte age in _age.AsSpan()) age = Math.Min(age, (byte)Recall);
        _repeats = seconds == _seconds ? _repeats + 1 : 0;
        long steps = _repeats > Still ? 1 : Math.Min(tick - _tick, 2);
        (_tick, _seconds) = (tick, seconds);
        for (long s = 0; s < steps; s++) Take();
        Count();
    }

    private void Take()
    {
        int first = _count, probes = _age.Length, budget = Math.Min(Budget, probes);
        for (int i = 0; i < probes && _count - first < budget; i++)
        {
            int p = _next;
            _next = _next + 1 == probes ? 0 : _next + 1;
            if (_age[p] >= Enough) continue;
            _entries[_count++] = new((uint)p | (uint)_age[p]++ << 16, _traced[p]++);
        }
        if (_count > first) Steps.Add(new(first, _count - first, 1));
    }

    private void Count()
    {
        Unsettled = 0;
        foreach (byte age in _age) if (age < Enough) Unsettled++;
    }
}
