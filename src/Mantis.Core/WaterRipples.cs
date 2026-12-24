using System.Numerics;

namespace Mantis.Core;

/// <summary>
/// Ripples, wakes and foam on a square grid of cells that follows a focus, such as the player's boat. Floating bodies
/// push the water aside through <see cref="Buoyancy"/>, and <see cref="Splash"/> adds an impact. The ripples lie on
/// top of the waves and rivers of a <see cref="Water"/>, drift with the current, bounce off the shore and lift other
/// bodies.
/// </summary>
public sealed class WaterRipples
{
    /// <summary>Ripples never rise or fall further than this.</summary>
    public const float Limit = .8f;
    // The grid moves in blocks, so it is copied rarely.
    private const int Block = 8;
    private const float Tick = 1f / 60, Calm = 1e-5f;

    private readonly int _n;
    private float[] _height, _speed, _foam, _body, _previousBody, _lastHeight, _lastFoam, _spare;
    // The water under each cell, looked up when the grid moves. Ground is only used at sea.
    private float[] _ground;
    private byte[] _kind; // 0 sea, 1 river, 2 dry
    private Vector2[] _drift;
    private bool _drifts, _placed, _stale;
    private (int X, int Z) _moved; // since the last look at the bed and the rivers
    private float _lookLevel = float.NaN;
    private int _x0, _z0;

    /// <param name="cells">Cells along each edge, a multiple of 8.</param>
    /// <param name="cellSize">Edge of a cell. A body should cover a few cells.</param>
    public WaterRipples(int cells = 128, float cellSize = .25f)
    {
        if (cells is < 32 or > 512 || cells % Block != 0) throw new ArgumentOutOfRangeException(nameof(cells), "Expected a multiple of 8 from 32 to 512.");
        if (!(cellSize >= .1f) || !float.IsFinite(cellSize)) throw new ArgumentOutOfRangeException(nameof(cellSize), "Expected at least 0.1.");
        (_n, CellSize) = (cells, cellSize);
        int count = cells * cells;
        (_height, _speed, _foam, _body, _previousBody) = (new float[count], new float[count], new float[count], new float[count], new float[count]);
        (_lastHeight, _lastFoam, _spare, _ground, _kind, _drift) = (new float[count], new float[count], new float[count], new float[count], new byte[count], new Vector2[count]);
    }

    public int Cells => _n;
    public float CellSize { get; }
    /// <summary>Edge of the whole area.</summary>
    public float Size => _n * CellSize;

    /// <summary>How fast ripples travel, in world units per second.</summary>
    public float WaveSpeed { get; init; } = 2.6f;

    /// <summary>Seconds in which ripples and foam fade to about a third.</summary>
    public float Fade { get; init; } = 2.2f;

    /// <summary>
    /// The middle of the area. Set it from the simulation, for example to a boat, and never from the camera, because
    /// ripples move bodies.
    /// </summary>
    public Vector2 Focus { get; set; }

    /// <summary>Lowest X and Z of the area that the grid covers now.</summary>
    public Vector2 Corner => new(_x0 * CellSize, _z0 * CellSize);

    /// <summary>False while the surface is flat and nothing moves it.</summary>
    public bool Active { get; private set; }

    /// <summary>Push the water down in a circle. It swings back as rings, with foam in the middle.</summary>
    public void Splash(Vector2 center, float radius, float depth)
    {
        if (!(radius > 0) || !float.IsFinite(radius) || !float.IsFinite(depth) || !float.IsFinite(center.X) || !float.IsFinite(center.Y))
            throw new ArgumentException("Expected a finite splash with a positive radius.");
        if (!_placed) Place(center);
        radius = MathF.Max(radius, CellSize * 1.5f);
        var (x0, x1, z0, z1) = Around(center.X - radius, center.X + radius, center.Y - radius, center.Y + radius);
        for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                float dx = (_x0 + x + .5f) * CellSize - center.X, dz = (_z0 + z + .5f) * CellSize - center.Y;
                float q = 1 - (dx * dx + dz * dz) / (radius * radius);
                if (q <= 0) continue;
                int i = z * _n + x;
                _height[i] = Math.Clamp(_height[i] - depth * q * q, -Limit, Limit);
                _foam[i] = MathF.Min(1, _foam[i] + MathF.Min(1, MathF.Abs(depth) * 4) * q);
            }
        Active = true;
    }

    internal bool Holds(float x, float z) => _placed && Index(x, _x0) is int i && i >= 0 && i < _n && Index(z, _z0) is int j && j >= 0 && j < _n;

    // First and last cells that a box covers.
    private (int X0, int X1, int Z0, int Z1) Around(float x0, float x1, float z0, float z1) => (Math.Max(0, Index(x0, _x0)),
        Math.Min(_n - 1, Index(x1, _x0)), Math.Max(0, Index(z0, _z0)), Math.Min(_n - 1, Index(z1, _z0)));

    private int Index(float value, int origin) => (int)Math.Clamp(Math.Floor((double)value / CellSize) - origin, -1, _n);

    /// <summary>Ripple height, slope and vertical speed at a point. False outside the area or while all is calm.</summary>
    internal bool Sample(float x, float z, out float height, out Vector2 slope, out float speed)
    {
        (height, slope, speed) = (0, default, 0);
        if (!Active) return false;
        double u = (double)x / CellSize - _x0 - .5, v = (double)z / CellSize - _z0 - .5;
        if (!(u >= 0) || !(v >= 0) || u >= _n - 1 || v >= _n - 1) return false;
        int i = (int)u, j = (int)v, at = j * _n + i;
        float fx = (float)(u - i), fz = (float)(v - j);
        float a = _height[at], b = _height[at + 1], c = _height[at + _n], d = _height[at + _n + 1];
        height = Mix(Mix(a, b, fx), Mix(c, d, fx), fz);
        slope = new(Mix(b - a, d - c, fz) / CellSize, Mix(c - a, d - b, fx) / CellSize);
        speed = Mix(Mix(_speed[at], _speed[at + 1], fx), Mix(_speed[at + _n], _speed[at + _n + 1], fx), fz);
        return true;
    }

    private static float Mix(float a, float b, float t) => a + t * (b - a);

    /// <summary>
    /// Copy height and foam between the previous tick (0) and the current one (1) for drawing, row by row along X
    /// from <see cref="Corner"/>.
    /// </summary>
    public void Read(float blend, Span<float> heights, Span<float> foam)
    {
        for (int i = 0; i < _height.Length; i++)
        {
            heights[i] = Mix(_lastHeight[i], _height[i], blend);
            foam[i] = Mix(_lastFoam[i], _foam[i], blend);
        }
    }

    // Bodies write how thick a column of water they replace in each cell.
    internal void BeginBodies() => Array.Clear(_body);

    internal bool Covers(Vector3 min, Vector3 max) =>
        _placed && Index(max.X, _x0) >= 0 && Index(min.X, _x0) < _n && Index(max.Z, _z0) >= 0 && Index(min.Z, _z0) < _n;

    internal void AddBody(RigidPart part, Vector3 normal, float offset)
    {
        var (x0, x1, z0, z1) = Around(part.Min.X, part.Max.X, part.Min.Z, part.Max.Z);
        for (int row = z0; row <= z1; row++)
            for (int column = x0; column <= x1; column++)
            {
                float x = (_x0 + column + .5f) * CellSize, z = (_z0 + row + .5f) * CellSize;
                float surface = (offset - normal.X * x - normal.Z * z) / normal.Y, thickness = Column(part, x, z, surface, out float top);
                if (thickness <= 0) continue;
                // The water closes over a body that sinks, and what it does farther down hardly shows.
                float cover = (surface - top) / .4f;
                _body[row * _n + column] += thickness / (1 + cover * cover);
                Active = true;
            }
    }

    // Length of a vertical line inside a shape and below a height, and where it ends.
    private static float Column(RigidPart part, float x, float z, float high, out float top)
    {
        top = high;
        if (part.Shape.Hull == null)
        {
            float dx = x - part.Center.X, dz = z - part.Center.Z, square = part.Shape.Radius * part.Shape.Radius - dx * dx - dz * dz;
            if (square <= 0) return 0;
            float half = MathF.Sqrt(square);
            top = MathF.Min(high, part.Center.Y + half);
            return top - (part.Center.Y - half);
        }
        float low = float.NegativeInfinity;
        for (int f = 0; f < part.Normals.Length; f++)
        {
            var n = part.Normals[f];
            float left = part.Offsets[f] - n.X * x - n.Z * z;
            if (n.Y > 1e-4f) high = MathF.Min(high, left / n.Y);
            else if (n.Y < -1e-4f) low = MathF.Max(low, left / n.Y);
            else if (left < 0) return 0;
        }
        top = high;
        return high - low;
    }

    internal void Step(Water water)
    {
        Place(Focus);
        // The tide decides where a river ends and the sea begins.
        if (!(MathF.Abs(water.Level - _lookLevel) <= .1f)) (_lookLevel, _stale) = (water.Level, true);
        if (_stale) Look(water, 0, 0, _n, _n);
        else if (_moved != default) LookAtEdges(water);
        if (_stale || _moved != default) _drifts = _drift.AsSpan().ContainsAnyExcept(Vector2.Zero);
        (_stale, _moved) = (false, default);
        if (!Active) return;
        int n = _n, count = n * n;
        _height.CopyTo(_lastHeight, 0);
        _foam.CopyTo(_lastFoam, 0);

        // Water that a body starts to replace rises around it, and water that it leaves falls.
        var change = _spare;
        for (int i = 0; i < count; i++) change[i] = _body[i] - _previousBody[i];
        _body.CopyTo(_previousBody, 0);
        float cell = CellSize, level = water.Level;
        const float Push = .3f;
        for (int z = 1; z < n - 1; z++)
            for (int x = 1; x < n - 1; x++)
            {
                int i = z * n + x;
                // Smooth over 3 by 3 cells, so a hull that enters a cell does not jerk.
                float c = .25f * change[i] + .125f * (change[i - 1] + change[i + 1] + change[i - n] + change[i + n])
                    + .0625f * (change[i - n - 1] + change[i - n + 1] + change[i + n - 1] + change[i + n + 1]);
                if (c == 0) continue;
                _height[i] = Math.Clamp(_height[i] + Push * c, -Limit, Limit);
                _foam[i] = MathF.Min(1, _foam[i] + MathF.Max(0, MathF.Abs(c) - .004f) * 1.6f);
            }

        if (_drifts) Drift();

        float stiffness = MathF.Min(WaveSpeed * WaveSpeed / (cell * cell) * Tick, .45f / Tick);
        float keep = 1 / (1 + Tick / MathF.Max(Fade, .05f)), damp = keep * keep, spread = .02f;
        bool active = false;
        for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                int i = z * n + x;
                if (!Wet(i, level))
                {
                    (_speed[i], _spare[i]) = (0, 0);
                    continue;
                }
                float h = _height[i], sum = 0;
                // Dry cells reflect, and the outermost ones let ripples leave.
                sum += x > 0 ? Wet(i - 1, level) ? _height[i - 1] - h : 0 : -h;
                sum += x < n - 1 ? Wet(i + 1, level) ? _height[i + 1] - h : 0 : -h;
                sum += z > 0 ? Wet(i - n, level) ? _height[i - n] - h : 0 : -h;
                sum += z < n - 1 ? Wet(i + n, level) ? _height[i + n] - h : 0 : -h;
                int border = Math.Min(Math.Min(x, n - 1 - x), Math.Min(z, n - 1 - z));
                float sponge = border < 8 ? .8f + .025f * border : 1;
                _speed[i] = (_speed[i] + stiffness * sum) * damp * sponge;
                // A little spreading removes ripples that are as short as a cell.
                _spare[i] = sum * spread;
            }
        for (int i = 0; i < count; i++)
        {
            if (!Wet(i, level))
            {
                _height[i] = _foam[i] = 0;
                continue;
            }
            float h = Math.Clamp((_height[i] + _spare[i] + _speed[i] * Tick) * keep, -Limit, Limit);
            float f = _foam[i] * keep + .25f * Tick * Math.Clamp(MathF.Abs(_speed[i]) - .8f, 0, 2);
            if (MathF.Abs(h) < Calm && MathF.Abs(_speed[i]) < Calm * 10) h = _speed[i] = 0;
            if (f < .002f) f = 0;
            (_height[i], _foam[i]) = (h, MathF.Min(f, 1));
            active |= h != 0 || _speed[i] != 0 || f != 0 || _body[i] != 0;
        }
        if (active) return;
        Active = false;
        Array.Clear(_lastHeight);
        Array.Clear(_lastFoam);
    }

    private bool Wet(int i, float level) => _kind[i] == 1 || _kind[i] == 0 && level > _ground[i];

    // Carry ripples along with the current, by looking up where the water of each cell came from.
    private void Drift()
    {
        foreach (var field in (ReadOnlySpan<float[]>)[_height, _speed, _foam])
        {
            field.CopyTo(_spare, 0);
            for (int z = 0; z < _n; z++)
                for (int x = 0; x < _n; x++)
                {
                    var drift = _drift[z * _n + x];
                    if (drift == Vector2.Zero) continue;
                    float u = Math.Clamp(x - drift.X, 0, _n - 1.001f), v = Math.Clamp(z - drift.Y, 0, _n - 1.001f);
                    int i = (int)u, j = (int)v, at = j * _n + i;
                    u -= i;
                    v -= j;
                    field[z * _n + x] = Mix(Mix(_spare[at], _spare[at + 1], u), Mix(_spare[at + _n], _spare[at + _n + 1], u), v);
                }
        }
    }

    // Move the grid so that the focus is near its middle.
    private void Place(Vector2 focus)
    {
        if (!float.IsFinite(focus.X) || !float.IsFinite(focus.Y)) throw new InvalidOperationException("The focus of the ripples is not finite.");
        double cx = focus.X / (double)CellSize, cz = focus.Y / (double)CellSize;
        // Leave some slack, so a boat that bobs at a limit does not move the grid back and forth.
        if (_placed && Math.Abs(cx - (_x0 + _n / 2)) < Block && Math.Abs(cz - (_z0 + _n / 2)) < Block) return;
        int x0 = (int)Math.Floor(cx / Block + .5) * Block - _n / 2, z0 = (int)Math.Floor(cz / Block + .5) * Block - _n / 2;
        int dx = (int)Math.Clamp((long)x0 - _x0, -_n, _n), dz = (int)Math.Clamp((long)z0 - _z0, -_n, _n);
        bool known = _placed && !_stale;
        if (_placed) Shift(dx, dz);
        (_x0, _z0, _placed) = (x0, z0, true);
        if (known) _moved = (dx, dz);
        else _stale = true;
    }

    private void Shift(int dx, int dz)
    {
        foreach (var field in (ReadOnlySpan<float[]>)[_height, _speed, _foam, _body, _previousBody, _lastHeight, _lastFoam])
        {
            field.CopyTo(_spare, 0);
            for (int z = 0; z < _n; z++)
                for (int x = 0; x < _n; x++)
                {
                    long fx = (long)x + dx, fz = (long)z + dz;
                    field[z * _n + x] = fx >= 0 && fz >= 0 && fx < _n && fz < _n ? _spare[fz * _n + fx] : 0;
                }
        }
    }

    // After a move, only the strips that came into the grid are new.
    private void LookAtEdges(Water water)
    {
        var (dx, dz) = _moved;
        ShiftBed(_ground, dx, dz);
        ShiftBed(_kind, dx, dz);
        ShiftBed(_drift, dx, dz);
        // Columns and rows that were already in the grid.
        int left = Math.Clamp(-dx, 0, _n), right = Math.Clamp(_n - dx, 0, _n), top = Math.Clamp(-dz, 0, _n), bottom = Math.Clamp(_n - dz, 0, _n);
        Look(water, 0, 0, _n, top);
        Look(water, 0, bottom, _n, _n);
        Look(water, 0, top, left, bottom);
        Look(water, right, top, _n, bottom);
    }

    // Moves in place, so it walks away from where the values come from.
    private void ShiftBed<T>(T[] field, int dx, int dz)
    {
        int columns = _n - Math.Abs(dx), rows = _n - Math.Abs(dz);
        if (columns <= 0 || rows <= 0) return;
        for (int row = 0; row < rows; row++)
        {
            int z = dz > 0 ? row : _n - 1 - row;
            Array.Copy(field, (z + dz) * _n + Math.Max(dx, 0), field, z * _n + Math.Max(-dx, 0), columns);
        }
    }

    private void Look(Water water, int x0, int z0, int x1, int z1)
    {
        for (int z = z0; z < z1; z++)
            for (int x = x0; x < x1; x++)
            {
                int i = z * _n + x;
                float px = (_x0 + x + .5f) * CellSize, pz = (_z0 + z + .5f) * CellSize;
                _ground[i] = water.Bed is { } bed ? bed.Height(px, pz) : float.NegativeInfinity;
                _drift[i] = default;
                _kind[i] = (byte)(water.HasSea ? 0 : 2);
                foreach (var river in water.Rivers)
                {
                    if (!river.Sample(px, pz, out float height, out var current, out _) || water.HasSea && height <= _lookLevel) continue;
                    _kind[i] = 1;
                    _drift[i] = new(current.X * Tick / CellSize, current.Y * Tick / CellSize);
                }
            }
    }

    internal void Write(BinaryWriter writer)
    {
        writer.Write(_n);
        writer.Write(CellSize);
        writer.Write(Focus.X);
        writer.Write(Focus.Y);
        writer.Write(_placed);
        writer.Write(_x0);
        writer.Write(_z0);
        writer.Write(_lookLevel);
        writer.Write(Active);
        if (!Active) return;
        foreach (var field in (ReadOnlySpan<float[]>)[_height, _speed, _foam, _body, _previousBody, _lastHeight, _lastFoam])
            foreach (float value in field) writer.Write(value);
    }

    internal void Read(BinaryReader reader)
    {
        if (reader.ReadInt32() != _n || reader.ReadSingle() != CellSize) throw new InvalidDataException("The save belongs to ripples of another size.");
        var focus = new Vector2(reader.ReadSingle(), reader.ReadSingle());
        bool placed = reader.ReadBoolean();
        int x0 = reader.ReadInt32(), z0 = reader.ReadInt32();
        float look = reader.ReadSingle();
        bool active = reader.ReadBoolean();
        var fields = new float[7][];
        for (int f = 0; f < fields.Length; f++)
        {
            fields[f] = new float[_n * _n];
            if (active)
                for (int i = 0; i < fields[f].Length; i++) fields[f][i] = reader.ReadSingle();
        }
        (Focus, _placed, _x0, _z0, Active, _stale, _moved, _lookLevel) = (focus, placed, x0, z0, active, placed, default, look);
        (_height, _speed, _foam, _body, _previousBody, _lastHeight, _lastFoam) =
            (fields[0], fields[1], fields[2], fields[3], fields[4], fields[5], fields[6]);
    }
}
