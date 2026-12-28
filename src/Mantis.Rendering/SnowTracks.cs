using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>A press into lying snow: a foot from heel to toe, or the stretch that a wheel rolled in one tick.</summary>
/// <param name="Tick">The tick of the contact.</param>
/// <param name="From">The heel, or where the wheel came from, on the ground.</param>
/// <param name="To">The toe, or where the wheel is now. The same point as From gives a round print.</param>
/// <param name="Width">World units across.</param>
/// <param name="Depth">How much of a full cover it presses away, in (0, 1].</param>
public readonly record struct SnowTrack(int Tick, Vector3 From, Vector3 To, float Width, float Depth = 1);

/// <summary>
/// Tracks of feet and wheels in the snow around the eye. Press them from recorded contacts. Snow that falls later fills
/// them again, and they melt with the snow around them. The tracks follow from the contacts and the tick, so a seek shows the same snow. See
/// docs/weather.md#tracks-in-snow.
/// </summary>
public sealed class SnowTracks
{
    /// <summary>Texels per side of the squares that redraw on their own.</summary>
    internal const int Tile = 32;
    /// <summary>A track shows on ground that lies at most this far above or below it.</summary>
    public const float Reach = .6f;
    private readonly List<SnowTrack> _tracks = [];
    // A contact's tick never changes. Defer integration until a contact matters to a query or tile.
    private readonly List<double> _renewal = [];
    private readonly Dictionary<(int X, int Z), List<int>> _tiles = [];
    private readonly HashSet<(int X, int Z)> _stale = [];
    private int _x = int.MinValue, _z = int.MinValue;

    /// <param name="weather">The timeline whose snow fills the tracks and melts.</param>
    /// <param name="texels">Texels per side: 256, 512 or 1024.</param>
    /// <param name="spacing">World units between texels. The map spans texels times spacing around the eye.</param>
    public SnowTracks(WeatherTimeline weather, int texels = 1024, float spacing = .03f)
    {
        ArgumentNullException.ThrowIfNull(weather);
        if (texels is not (256 or 512 or 1024))
            throw new ArgumentOutOfRangeException(nameof(texels), "Expected 256, 512 or 1024 texels.");
        if (!(spacing is >= .01f and <= 1)) throw new ArgumentOutOfRangeException(nameof(spacing), "Expected a spacing in [0.01, 1].");
        (Weather, Texels, Spacing) = (weather, texels, spacing);
        Levels = new Vector2[texels * texels];
        Changed = new bool[texels / Tile * (texels / Tile)];
    }

    public WeatherTimeline Weather { get; }
    public int Texels { get; }
    public float Spacing { get; }
    public IReadOnlyList<SnowTrack> Tracks => _tracks;
    /// <summary>World units between the ground and the top of a full cover, which sets how steep the walls of a track look.</summary>
    public float Thickness { get; init => field = value is >= 0 and <= 2 ? value : throw new ArgumentOutOfRangeException(nameof(value)); } = .1f;

    /// <summary>
    /// For each texel, the value of <see cref="Renewed"/> at which its track is gone, and the height of the ground. The texel (x, z) of the world
    /// lies at (x mod Texels, z mod Texels).
    /// </summary>
    internal Vector2[] Levels { get; }
    /// <summary>The first texel of the map.</summary>
    internal (int X, int Z) Corner => (_x, _z);
    /// <summary>Grows with each change of the map, whose squares <see cref="Changed"/> marks.</summary>
    internal long Version { get; private set; }
    internal bool[] Changed { get; }
    /// <summary>Snow settled and melted until the tick of the last update.</summary>
    internal float Renewed { get; private set; }

    /// <summary>Record a contact. Ticks never decrease. After a seek call <see cref="Rewind"/> first.</summary>
    public void Press(in SnowTrack track)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(track.Tick);
        if (_tracks.Count > 0 && track.Tick < _tracks[^1].Tick)
            throw new ArgumentException("Expected tracks in the order of their ticks. Call Rewind after a seek.", nameof(track));
        if (!float.IsFinite(track.From.LengthSquared() + track.To.LengthSquared()) || !(track.Width is >= .01f and <= 10) || !(track.Depth is > 0 and <= 1)
            || Vector3.Distance(track.From, track.To) > 100)
            throw new ArgumentException("Expected finite points within 100 units, a width from 0.01 to 10 and a depth in (0, 1].", nameof(track));
        _tracks.Add(track);
        _renewal.Add(-1);
        var (x0, z0, x1, z1) = TilesOf(track);
        for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                if (!_tiles.TryGetValue((x, z), out var list)) _tiles.Add((x, z), list = []);
                list.Add(_tracks.Count - 1);
                _stale.Add((x, z));
            }
    }

    /// <summary>Forget the contacts after a tick, for a seek or a restored checkpoint.</summary>
    public void Rewind(int tick)
    {
        int keep = _tracks.Count;
        while (keep > 0 && _tracks[keep - 1].Tick > tick) keep--;
        for (int i = _tracks.Count - 1; i >= keep; i--)
        {
            var (x0, z0, x1, z1) = TilesOf(_tracks[i]);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    var list = _tiles[(x, z)];
                    list.RemoveAt(list.Count - 1);
                    if (list.Count == 0) _tiles.Remove((x, z));
                    _stale.Add((x, z));
                }
        }
        _tracks.RemoveRange(keep, _tracks.Count - keep);
        _renewal.RemoveRange(keep, _renewal.Count - keep);
    }

    private double Renewal(int index)
    {
        double value = _renewal[index];
        if (value < 0) _renewal[index] = value = Weather.SnowRenewed(_tracks[index].Tick);
        return value;
    }

    /// <summary>
    /// How deep the snow is pressed at a place and a tick, from 0 for untouched snow to 1 for the bare ground, as the
    /// shaders see it. It looks at every contact near the place, not at the map.
    /// </summary>
    public float Depth(Vector3 point, int tick)
    {
        int x = (int)MathF.Floor(point.X / Spacing), z = (int)MathF.Floor(point.Z / Spacing);
        if (!_tiles.TryGetValue((x >> 5, z >> 5), out var list)) return 0;
        double fallen = Weather.SnowRenewed(tick);
        float deepest = 0;
        foreach (int i in list)
        {
            var track = _tracks[i];
            if (track.Tick > tick) break;
            var (depth, height) = Shape(track, new(point.X, point.Z));
            if (depth > 0 && MathF.Abs(height - point.Y) <= Reach)
                deepest = MathF.Max(deepest, depth - (float)(fallen - Renewal(i)));
        }
        return deepest;
    }

    /// <summary>
    /// Show the tracks of a tick around the eye and attach them to <see cref="Scene.Weather"/>. Call it once per frame,
    /// after Scene.Weather and Scene.Lighting are set.
    /// </summary>
    public void Update(Scene scene, int tick)
    {
        ArgumentNullException.ThrowIfNull(scene);
        if (scene.Weather is not { } weather) return;
        var eye = scene.Lighting.GetValueOrDefault().EyeTime;
        Update(tick, new(eye.X, eye.Y, eye.Z));
        scene.Weather = weather with { Tracks = this };
    }

    /// <summary>Bring the map to a tick and an eye. Only squares with new contacts, or that come into range, redraw.</summary>
    internal void Update(int tick, Vector3 eye)
    {
        Renewed = (float)Weather.SnowRenewed(tick);
        int side = Texels / Tile;
        int Origin(float at) => checked((int)MathF.Floor(at / (Spacing * Tile) + .5f)) - side / 2;
        int cx = Origin(eye.X), cz = Origin(eye.Z);
        bool first = _x == int.MinValue;
        int ox = _x >> 5, oz = _z >> 5;
        Array.Clear(Changed);
        bool any = false;
        for (int z = cz; z < cz + side; z++)
            for (int x = cx; x < cx + side; x++)
            {
                bool kept = !first && x >= ox && x < ox + side && z >= oz && z < oz + side;
                if (kept && !_stale.Contains((x, z))) continue;
                Raster(x, z);
                Changed[(z & side - 1) * side + (x & side - 1)] = any = true;
            }
        _stale.Clear();
        (_x, _z) = (cx * Tile, cz * Tile);
        if (any) Version++;
    }

    private void Raster(int tx, int tz)
    {
        int mask = Texels - 1;
        for (int z = 0; z < Tile; z++) Levels.AsSpan((tz * Tile + z & mask) * Texels + (tx * Tile & mask), Tile).Clear();
        if (!_tiles.TryGetValue((tx, tz), out var list)) return;
        foreach (int i in CollectionsMarshal.AsSpan(list))
        {
            var track = _tracks[i];
            float fallen = (float)Renewal(i), pad = track.Width * .55f;
            var low = Vector3.Min(track.From, track.To);
            var high = Vector3.Max(track.From, track.To);
            int x0 = Math.Max(tx * Tile, (int)MathF.Floor((low.X - pad) / Spacing)), x1 = Math.Min(tx * Tile + Tile - 1, (int)MathF.Floor((high.X + pad) / Spacing));
            int z0 = Math.Max(tz * Tile, (int)MathF.Floor((low.Z - pad) / Spacing)), z1 = Math.Min(tz * Tile + Tile - 1, (int)MathF.Floor((high.Z + pad) / Spacing));
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    var (depth, height) = Shape(track, new((x + .5f) * Spacing, (z + .5f) * Spacing));
                    if (depth <= 0) continue;
                    ref var level = ref Levels[(z & mask) * Texels + (x & mask)];
                    // The later contact decides the height, and the one that takes longest to fill decides the depth.
                    level = new(MathF.Max(level.X, fallen + depth), height);
                }
        }
    }

    // The depth of one print at a place, with soft walls, and the height of the ground there.
    private static (float Depth, float Height) Shape(in SnowTrack track, Vector2 at)
    {
        Vector2 a = new(track.From.X, track.From.Z), b = new(track.To.X, track.To.Z), along = b - a;
        float length = along.LengthSquared(), t = length > 1e-12f ? Math.Clamp(Vector2.Dot(at - a, along) / length, 0, 1) : 0;
        float from = Vector2.Distance(at, a + along * t) / (track.Width / 2);
        return (track.Depth * (1 - WeatherShelter.SmoothStep(.7f, 1.05f, from)), track.From.Y + (track.To.Y - track.From.Y) * t);
    }

    private (int X0, int Z0, int X1, int Z1) TilesOf(in SnowTrack track)
    {
        float pad = track.Width * .55f, size = Tile * Spacing;
        var low = Vector3.Min(track.From, track.To);
        var high = Vector3.Max(track.From, track.To);
        return ((int)MathF.Floor((low.X - pad) / size), (int)MathF.Floor((low.Z - pad) / size),
            (int)MathF.Floor((high.X + pad) / size), (int)MathF.Floor((high.Z + pad) / size));
    }
}
