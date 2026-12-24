using System.Numerics;

namespace Mantis.Core;

// A mesh over the geometry of a RigidWorld. Unlike boxes, triangles have no edges to split the floor along, so this looks at
// the world on a grid with the same casts as CharacterCapsule, and joins neighboring places that lie on one plane.
public sealed partial class NavMesh
{
    // Places on one surface may differ this much from its plane.
    private const float Flatness = .04f;
    private const int MostFloors = 32;

    private readonly RigidWorld? _world;
    private readonly RigidFilter _filter;
    private readonly CharacterCapsule? _probe;
    private readonly float _minWalkable, _reach, _low, _high;
    private readonly int _squares;
    private readonly List<MoverContact> _around = [];

    // One square of the grid where the character can stand on the plane through its middle.
    private readonly record struct Spot(int X, int Z, float Y, float Gx, float Gz);

    /// <summary>
    /// Build a mesh from the bodies of a world: tilted boxes, hulls, triangle meshes and terrain. It sees static bodies unless
    /// the filter says otherwise. Every point has room for a <see cref="CharacterCapsule"/> with these settings. The mesh covers
    /// the area, widened to whole tiles. It looks at the ground every <paramref name="spacing"/> units, half a radius by default,
    /// so an opening has to be about that much wider than the character. Call <see cref="Update(PhysicsBox)"/> after a change.
    /// </summary>
    public NavMesh(RigidWorld world, CapsuleSettings body, PhysicsBox area, float spacing = 0, float tileSize = 8, RigidFilter? filter = null)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(body);
        body.Validate();
        CheckBox(area);
        if (!(spacing >= 0) || !float.IsFinite(spacing)) throw new ArgumentOutOfRangeException(nameof(spacing));
        if (spacing == 0) spacing = .5f * body.Radius;
        if (!float.IsFinite(tileSize) || tileSize < MathF.Max(2 * body.Radius, spacing) || tileSize / spacing > 1024) throw new ArgumentOutOfRangeException(nameof(tileSize));
        Moves = NavMoves.Default;
        Body = new(new(body.Radius, .5f * body.Height, body.Radius), body.Climb.StepHeight);
        TileSize = tileSize;
        (_world, _filter) = (world, (filter ?? new() { Kinematic = false, Dynamic = false }) with { Triggers = false });
        _probe = new(world, default, body with { KickShare = 0 }) { Filter = _filter };
        _squares = (int)MathF.Ceiling(tileSize / spacing - 1e-3f);
        // The character may stand in the corner of a square, not only in its middle.
        _reach = body.Radius + .71f * tileSize / _squares;
        (_low, _high) = (area.Min.Y, area.Max.Y);
        _minWalkable = 1 / MathF.Sqrt(1 + body.MaxSlope * body.MaxSlope) - 1e-4f;
        foreach (var key in Range(new(area.Min.X, area.Min.Z, area.Max.X, area.Max.Z)).Keys())
        {
            TileAt(key);
            _dirty.Add(key);
        }
        Refresh();
    }

    /// <summary>Look again at the part of the world around a change, such as a fallen wall. Pass a box that covers it before and after.</summary>
    public void Update(PhysicsBox changed)
    {
        if (_world is null) throw new InvalidOperationException("This mesh does not read a world. Pass the solids around the change.");
        CheckBox(changed);
        var reach = new Vector3(_reach, 0, _reach);
        Vector3 min = changed.Min - reach, max = changed.Max + reach;
        foreach (var key in Range(new(min.X, min.Z, max.X, max.Z)).Keys())
            if (_tiles.TryGetValue(key, out var tile))
            {
                tile.Spots = null;
                _dirty.Add(key);
            }
    }

    private Cell[] Scan(Tile tile, Rect bounds, List<PhysicsBox> obstacles)
    {
        float size = (bounds.X1 - bounds.X0) / _squares;
        float Edge(float from, float to, int i) => i == _squares ? to : from + i * size;
        var spots = tile.Spots ??= Look(bounds, size);
        float tall = 2 * Body.HalfSize.Y;
        // The first spot of each square in the list. Spots of one square follow each other.
        var first = new int[_squares * _squares + 1];
        foreach (var spot in spots) first[spot.Z * _squares + spot.X + 1]++;
        for (int i = 0; i < _squares * _squares; i++) first[i + 1] += first[i];
        var taken = new bool[spots.Count];
        foreach (var obstacle in obstacles)
        {
            var grown = Grow(obstacle);
            for (int i = 0; i < spots.Count; i++)
            {
                var s = spots[i];
                var square = new Rect(Edge(bounds.X0, bounds.X1, s.X), Edge(bounds.Z0, bounds.Z1, s.Z), Edge(bounds.X0, bounds.X1, s.X + 1), Edge(bounds.Z0, bounds.Z1, s.Z + 1));
                taken[i] |= obstacle.Max.Y > s.Y + Tolerance && obstacle.Min.Y < s.Y + tall && !grown.Clip(square).Empty;
            }
        }

        var cells = new List<Cell>();
        var row = new List<int>();
        var joined = new List<int>();
        for (int i = 0; i < spots.Count; i++)
        {
            if (taken[i]) continue;
            var seed = spots[i];
            // Grow along X and then row by row along Z, while everything lies on the plane of the first spot.
            joined.Clear();
            joined.Add(i);
            int x1 = seed.X + 1, z1 = seed.Z + 1;
            for (int next; x1 < _squares && (next = On(seed, x1, seed.Z)) >= 0; x1++) joined.Add(next);
            for (; z1 < _squares; z1++)
            {
                row.Clear();
                for (int x = seed.X, next; x < x1 && (next = On(seed, x, z1)) >= 0; x++) row.Add(next);
                if (row.Count < x1 - seed.X) break;
                joined.AddRange(row);
            }
            foreach (int k in joined) taken[k] = true;
            var r = new Rect(Edge(bounds.X0, bounds.X1, seed.X), Edge(bounds.Z0, bounds.Z1, seed.Z), Edge(bounds.X0, bounds.X1, x1), Edge(bounds.Z0, bounds.Z1, z1));
            cells.Add(new(r, bounds.X0 + (seed.X + .5f) * size, bounds.Z0 + (seed.Z + .5f) * size, seed.Y, seed.Gx, seed.Gz, false));
        }
        return [.. cells];

        int On(in Spot seed, int x, int z)
        {
            float y = seed.Y + (x - seed.X) * size * seed.Gx + (z - seed.Z) * size * seed.Gz;
            for (int i = first[z * _squares + x]; i < first[z * _squares + x + 1]; i++)
                if (!taken[i] && MathF.Abs(spots[i].Y - y) <= Flatness && MathF.Abs(spots[i].Gx - seed.Gx) + MathF.Abs(spots[i].Gz - seed.Gz) < .2f) return i;
            return -1;
        }
    }

    // Every floor under the middle of each square with room for the character.
    private List<Spot> Look(Rect bounds, float size)
    {
        // Everything that faces up in and around the tile, from above in each column.
        int margin = (int)MathF.Ceiling(_reach / size), side = _squares + 2 * margin;
        var view = new MoverView(_filter, -1, 0);
        var surfaces = new List<Surface>();
        var first = new int[side * side + 1];
        for (int z = 0; z < side; z++)
            for (int x = 0; x < side; x++)
            {
                float px = bounds.X0 + (x - margin + .5f) * size, pz = bounds.Z0 + (z - margin + .5f) * size, from = _high;
                for (int floor = 0; floor < MostFloors && from > _low; floor++)
                {
                    if (!_world!.RayMover(new(px, from, pz), new(0, _low - from, 0), view, out var hit)) break;
                    from = hit.Point.Y - .01f;
                    surfaces.Add(new(hit.Point.Y, hit.Normal));
                }
                first[z * side + x + 1] = surfaces.Count;
            }

        var spots = new List<Spot>();
        float step = Body.StepHeight, height = 2 * Body.HalfSize.Y;
        int wide = 2 * margin + 1;
        var seen = new bool[wide * wide];
        var open = new Queue<(int X, int Z, float Y)>();
        Span<Vector3> core = stackalloc Vector3[2];
        for (int z = 0; z < _squares; z++)
            for (int x = 0; x < _squares; x++)
                for (int i = first[(z + margin) * side + x + margin]; i < first[(z + margin) * side + x + margin + 1]; i++)
                {
                    var (y, normal) = surfaces[i];
                    // The inside of a low box is no floor.
                    if (i > first[(z + margin) * side + x + margin] && surfaces[i - 1].Y < y + height) continue;
                    if (normal.Y < _minWalkable || !Clear(x + margin, z + margin, y)) continue;
                    // The character steps over what is lower than a step.
                    var at = new Vector3(bounds.X0 + (x + .5f) * size, y, bounds.Z0 + (z + .5f) * size);
                    float low = y + step + _reach, high = y + height - _reach;
                    core[0] = at with { Y = MathF.Min(low, MathF.Max(high, y + _reach)) };
                    core[1] = at with { Y = MathF.Max(high, core[0].Y) };
                    _world!.TouchMover(core, _reach, 0, view, _around);
                    bool free = true;
                    foreach (var touch in _around) free &= touch.Gap > -CharacterCapsule.Skin;
                    if (free && _probe!.Stands(at)) spots.Add(new(x, z, y, -normal.X / normal.Y, -normal.Z / normal.Y));
                }
        return spots;

        // Whether the character can walk over everything low that is in its reach. An edge to somewhere lower does not matter.
        bool Clear(int atX, int atZ, float y)
        {
            Array.Clear(seen);
            open.Clear();
            open.Enqueue((0, 0, y));
            seen[margin * wide + margin] = true;
            while (open.TryDequeue(out var from))
                for (int way = 0; way < 4; way++)
                {
                    int dx = from.X + (way == 0 ? 1 : way == 1 ? -1 : 0), dz = from.Z + (way == 2 ? 1 : way == 3 ? -1 : 0);
                    if ((dx * dx + dz * dz) * size * size > _reach * _reach) continue;
                    int slot = (dz + margin) * wide + dx + margin;
                    if (seen[slot]) continue;
                    int column = (atZ + dz) * side + atX + dx;
                    for (int i = first[column]; i < first[column + 1]; i++)
                    {
                        var (top, normal) = surfaces[i];
                        // The body of the character has its own check above a step.
                        if (top > from.Y + step + _reach) continue;
                        if (top < from.Y - step) break;
                        if (normal.Y >= _minWalkable ? top > from.Y + step : top > from.Y) return false;
                        if (normal.Y < _minWalkable) break;
                        seen[slot] = true;
                        open.Enqueue((dx, dz, top));
                        break;
                    }
                }
            return true;
        }
    }

    // Something that faces up under the middle of a square.
    private readonly record struct Surface(float Y, Vector3 Normal);
}
