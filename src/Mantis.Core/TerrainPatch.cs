namespace Mantis.Core;

public sealed partial class NavMesh
{
    // Feet that stray onto a steep triangle by a hair cannot climb back, so keep this far away from one.
    private const float SteepMargin = .05f;

    /// <summary>A copy of the terrain under one tile, so queries keep matching the mesh until it is rebuilt.</summary>
    private sealed class Patch
    {
        private readonly int _x0, _z0, _w, _d; // Quads.
        private readonly float[] _heights;
        private readonly bool[] _found;
        private readonly float _cell;
        private readonly double _limit;

        private Patch(Terrain terrain, int x0, int z0, int w, int d)
        {
            (_x0, _z0, _w, _d, _cell) = (x0, z0, w, d, terrain.CellSize);
            _limit = (double)terrain.MaxSlope * terrain.MaxSlope;
            _heights = new float[(w + 1) * (d + 1)];
            _found = new bool[w * d];
        }

        public void AddTo(ref Fnv hash)
        {
            foreach (float height in _heights) hash.Add(height);
            foreach (bool found in _found) hash.Add(found ? 1ul : 2ul);
            hash.Add((float)_limit);
        }

        /// <summary>Covers a rectangle and its margin. Returns null if no tile there is resident.</summary>
        public static Patch? Read(Terrain terrain, Rect r)
        {
            r = r.Pad(SteepMargin);
            int x0 = (int)Math.Floor((double)r.X0 / terrain.CellSize), x1 = (int)Math.Ceiling((double)r.X1 / terrain.CellSize);
            int z0 = (int)Math.Floor((double)r.Z0 / terrain.CellSize), z1 = (int)Math.Ceiling((double)r.Z1 / terrain.CellSize);
            bool any = false;
            for (int z = z0 >> 5; z <= (z1 - 1) >> 5 && !any; z++)
                for (int x = x0 >> 5; x <= (x1 - 1) >> 5 && !any; x++) any = terrain.Contains(new(x, z));
            if (!any) return null;
            var patch = new Patch(terrain, x0, z0, x1 - x0, z1 - z0);
            int row = patch._w + 1;
            var current = TerrainTile.FromQuad(x0, z0);
            var samples = terrain.Samples(current);
            for (int z = 0; z < patch._d; z++)
                for (int x = 0; x < patch._w; x++)
                {
                    var tile = TerrainTile.FromQuad(x0 + x, z0 + z);
                    if (tile != current)
                    {
                        current = tile;
                        samples = terrain.Samples(tile);
                    }
                    if (samples.IsEmpty) continue;
                    patch._found[z * patch._w + x] = true;
                    int from = Terrain.Offset(x0 + x, z0 + z), to = z * row + x;
                    patch._heights[to] = samples[from];
                    patch._heights[to + 1] = samples[from + 1];
                    patch._heights[to + row] = samples[from + TerrainTile.Stride];
                    patch._heights[to + row + 1] = samples[from + TerrainTile.Stride + 1];
                }
            return patch;
        }

        public bool Same(Patch? other) =>
            other is not null && _heights.AsSpan().SequenceEqual(other._heights) && _found.AsSpan().SequenceEqual(other._found);

        private TerrainFace Face(int x, int z, bool lower)
        {
            int i = z * (_w + 1) + x;
            return new(_heights[i], _heights[i + 1], _heights[i + _w + 1], _heights[i + _w + 2], lower, _x0 + x, _z0 + z, _cell);
        }

        public double Height(double x, double z)
        {
            double u = x / _cell, v = z / _cell;
            int ix = Math.Clamp((int)Math.Floor(u) - _x0, 0, _w - 1), iz = Math.Clamp((int)Math.Floor(v) - _z0, 0, _d - 1);
            return Face(ix, iz, u - ix - _x0 >= v - iz - _z0).Exact(u, v);
        }

        /// <summary>Steep quads and missing ground with their margin, cut to a rectangle.</summary>
        public IEnumerable<Rect> Steep(Rect r)
        {
            for (int z = 0; z < _d; z++)
                for (int x = 0; x < _w; x++)
                {
                    if (_found[z * _w + x] && Flat(Face(x, z, true)) && Flat(Face(x, z, false))) continue;
                    var area = new Rect((_x0 + x) * _cell, (_z0 + z) * _cell, (_x0 + x + 1) * _cell, (_z0 + z + 1) * _cell).Pad(SteepMargin).Clip(r);
                    if (!area.Empty) yield return area;
                }

            bool Flat(TerrainFace f) => f.Gx * f.Gx + f.Gz * f.Gz <= _limit;
        }

        /// <summary>The quads with ground inside a rectangle, each cut to it.</summary>
        public IEnumerable<Rect> Quads(Rect r)
        {
            int x0 = Math.Max(0, (int)Math.Floor((double)r.X0 / _cell) - _x0), x1 = Math.Min(_w, (int)Math.Ceiling((double)r.X1 / _cell) - _x0);
            int z0 = Math.Max(0, (int)Math.Floor((double)r.Z0 / _cell) - _z0), z1 = Math.Min(_d, (int)Math.Ceiling((double)r.Z1 / _cell) - _z0);
            for (int z = z0; z < z1; z++)
                for (int x = x0; x < x1; x++)
                {
                    if (!_found[z * _w + x]) continue;
                    var area = new Rect((_x0 + x) * _cell, (_z0 + z) * _cell, (_x0 + x + 1) * _cell, (_z0 + z + 1) * _cell).Clip(r);
                    if (!area.Empty) yield return area;
                }
        }

        /// <summary>Lowest and highest point over a rectangle inside one quad.</summary>
        public (double Low, double High) Heights(Rect r)
        {
            double low = double.PositiveInfinity, high = double.NegativeInfinity;
            Add(r.X0, r.Z0);
            Add(r.X1, r.Z0);
            Add(r.X0, r.Z1);
            Add(r.X1, r.Z1);
            // The quad's diagonal can hold a crest or a valley between the corners.
            double shift = (Math.Floor((double)r.Z0 / _cell) - Math.Floor((double)r.X0 / _cell)) * _cell;
            double from = Math.Max(r.X0, r.Z0 - shift), to = Math.Min(r.X1, r.Z1 - shift);
            if (from < to)
            {
                Add(from, from + shift);
                Add(to, to + shift);
            }
            return (low, high);

            void Add(double x, double z)
            {
                double h = Height(x, z);
                (low, high) = (Math.Min(low, h), Math.Max(high, h));
            }
        }

        /// <summary>Where the slope changes along a segment on the line X = at or Z = at, ends included.</summary>
        public void Breaks(bool alongZ, float at, float lo, float hi, List<float> breaks)
        {
            double cross = (double)at / _cell - Math.Floor((double)at / _cell);
            for (double i = Math.Floor((double)lo / _cell); i * _cell < hi; i++)
            {
                Add((float)(i * _cell));
                // The diagonal crosses at the same offset in both directions.
                if (cross > 0) Add((float)((i + cross) * _cell));
            }

            void Add(float t)
            {
                if (t > lo && t < hi) breaks.Add(t);
            }
        }
    }

    private readonly Terrain? _terrain;

    private void MarkTerrain(TerrainArea area)
    {
        float cell = _terrain!.CellSize;
        int x0 = (int)Math.Floor(((double)area.X0 * cell - SteepMargin) / TileSize), x1 = (int)Math.Ceiling(((double)area.X1 * cell + SteepMargin) / TileSize);
        int z0 = (int)Math.Floor(((double)area.Z0 * cell - SteepMargin) / TileSize), z1 = (int)Math.Ceiling(((double)area.Z1 * cell + SteepMargin) / TileSize);
        for (int z = z0; z < z1; z++)
            for (int x = x0; x < x1; x++) _dirty.Add((x, z));
    }

    /// <summary>Stop following the terrain. Needed only when the terrain outlives the mesh.</summary>
    public void Dispose()
    {
        if (_terrain is not null) _terrain.Changed -= MarkTerrain;
    }

    // Decide who carries the feet where a solid and the terrain overlap. The motor stands on whichever is higher, so
    // a difference of up to a step does not matter. A quad where neither fits blocks both.
    private void Separate(Patch patch, float bottom, float top, Rect area, List<Rect>? terrain, List<Rect>? floor)
    {
        float tall = 2 * Body.HalfSize.Y;
        foreach (var quad in patch.Quads(area))
        {
            var (low, high) = patch.Heights(quad);
            bool above = low >= top - Body.StepHeight - Tolerance && (low + high) / 2 >= top;
            bool under = high <= top + Body.StepHeight + Tolerance && !above;
            if (!above && bottom < high + tall - Tolerance) terrain?.Add(quad);
            if (!under && high > top) floor?.Add(quad);
        }
    }
}
