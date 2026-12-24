namespace Mantis.Core;

public sealed partial class NavMesh
{
    private const float Tolerance = CharacterMotor.ContactTolerance;
    private const float MinPortal = .001f; // Narrower openings are rounding gaps between touching solids.
    private const float StepMargin = .05f; // The least depth of a tread, and the distance to keep from its corners.

    /// <summary>A convex piece of the mesh: an XZ rectangle on a plane or on the terrain.</summary>
    private sealed class Cell(Rect r, float px, float pz, float y, float gx, float gz, bool ramp, Patch? patch = null)
    {
        public readonly float X0 = r.X0, Z0 = r.Z0, X1 = r.X1, Z1 = r.Z1, Gx = gx, Gz = gz;
        public readonly bool Ramp = ramp;
        public readonly Patch? Patch = patch;
        public Link[] Links = [];
        public int Mark;
        public NavLeap[]? Leaps; // Links that start here. Null until a search asks for them.

        public float Height(double x, double z) => (float)(Patch?.Height(x, z) ?? y + (x - px) * Gx + (z - pz) * Gz);
        public bool Contains(double x, double z) => x >= X0 && x <= X1 && z >= Z0 && z <= Z1;
        public bool Matches(Cell c) => (X0, Z0, X1, Z1, Gx, Gz, Ramp, Patch is null) == (c.X0, c.Z0, c.X1, c.Z1, c.Gx, c.Gz, c.Ramp, c.Patch is null)
            && Height(X0, Z0) == c.Height(X0, Z0);
    }

    /// <summary>
    /// A one-way opening between two cells: the segment from Lo to Hi on the line X = At or Z = At.
    /// Side is the direction of travel along the other axis.
    /// </summary>
    private sealed class Link(Cell from, Cell to, bool alongZ, float at, float lo, float hi, int side, bool climbs)
    {
        public readonly Cell From = from, To = to;
        public readonly bool AlongZ = alongZ;
        public readonly float At = at, Lo = lo, Hi = hi;
        public readonly int Side = side;
        public readonly bool Climbs = climbs;
        public bool CornersKnown, LoCorner, HiCorner;
    }

    // Split every walking height inside the tile into rectangles where the grown solids leave room to stand.
    private Cell[] Decompose(Rect tile, List<PhysicsBox> solids, List<WalkRamp> ramps, Patch? patch)
    {
        float tall = 2 * Body.HalfSize.Y;
        var cells = new List<Cell>();
        var grown = solids.Select(Grow).ToArray();
        var order = Enumerable.Range(0, solids.Count).Where(i => !grown[i].Clip(tile).Empty)
            .OrderBy(i => solids[i].Max.Y).ToArray();
        var floors = new List<Rect>();
        var blocked = new List<Rect>();
        var levels = new float[solids.Count]; // The height at which one stands on each solid.

        for (int i = 0; i < order.Length;)
        {
            int start = i;
            // Floors within the contact tolerance count as one, at the highest of them.
            floors.Clear();
            blocked.Clear();
            float first = solids[order[i]].Max.Y, height = first;
            for (; i < order.Length && solids[order[i]].Max.Y - first <= Tolerance; i++)
            {
                height = solids[order[i]].Max.Y;
                floors.Add(grown[order[i]].Clip(tile));
            }
            foreach (int j in order.AsSpan(start, i - start)) levels[j] = height;
            if (patch is not null)
                foreach (var floor in floors)
                    Separate(patch, height, height, floor, null, blocked);
            foreach (int j in order)
                if (solids[j].Max.Y > height && solids[j].Min.Y < height + tall - Tolerance) blocked.Add(grown[j].Clip(tile));
            // The motor does not collide with the underside of a ramp, but a body has no business inside one.
            foreach (var ramp in ramps)
                Add(blocked, HeightBand(ramp, Footprint(ramp).Clip(tile), height, height + tall - Tolerance));
            Fill(floors, blocked, r => cells.Add(new(r, 0, 0, height, 0, 0, false)));
        }
        foreach (var ramp in ramps)
        {
            floors.Clear();
            blocked.Clear();
            var area = Footprint(ramp).Clip(tile);
            if (area.Empty) continue;
            floors.Add(area);
            // The edge must be the same as that of the floor on top of the solid, or a gap would part them.
            foreach (int j in order)
                Add(blocked, HeightBand(ramp, grown[j].Clip(area), solids[j].Min.Y - tall + Tolerance, levels[j]));
            foreach (var other in ramps)
            {
                var shared = Footprint(other).Clip(area);
                if (other == ramp || shared.Empty) continue;
                float low = float.PositiveInfinity, high = float.NegativeInfinity;
                foreach (var (x, z) in new[] { (shared.X0, shared.Z0), (shared.X1, shared.Z0), (shared.X0, shared.Z1), (shared.X1, shared.Z1) })
                {
                    float gap = other.Height(new(x, 0, z)) - ramp.Height(new(x, 0, z));
                    low = MathF.Min(low, gap);
                    high = MathF.Max(high, gap);
                }
                if (high > Tolerance && low < tall - Tolerance) blocked.Add(shared);
            }
            if (patch is not null)
                foreach (var quad in patch.Quads(area))
                    if (Overlap(patch, ramp, quad).High > Tolerance) blocked.Add(quad);
            Fill(floors, blocked, r => cells.Add(new(r, ramp.Min.X, ramp.Min.Y, ramp.BaseHeight, ramp.Gradient.X, ramp.Gradient.Y, true)));
        }
        if (patch is not null)
        {
            floors.Clear();
            blocked.Clear();
            floors.AddRange(patch.Quads(tile));
            blocked.AddRange(patch.Steep(tile));
            foreach (int j in order) Separate(patch, solids[j].Min.Y, solids[j].Max.Y, grown[j].Clip(tile), blocked, null);
            foreach (var ramp in ramps)
                foreach (var quad in patch.Quads(Footprint(ramp).Clip(tile)))
                {
                    var (low, high) = Overlap(patch, ramp, quad);
                    if (low < -Tolerance && high > Tolerance - tall) blocked.Add(quad);
                }
            Fill(floors, blocked, r => cells.Add(new(r, 0, 0, 0, 0, 0, false, patch)));
        }
        return [.. cells];

        // How far the terrain rises above a ramp inside a quad.
        static (double Low, double High) Overlap(Patch patch, WalkRamp ramp, Rect quad)
        {
            var (low, high) = patch.Heights(quad);
            float a = ramp.Height(new(quad.X0, 0, quad.Z0)), b = ramp.Height(new(quad.X1, 0, quad.Z0));
            float c = ramp.Height(new(quad.X0, 0, quad.Z1)), d = ramp.Height(new(quad.X1, 0, quad.Z1));
            return (low - MathF.Max(MathF.Max(a, b), MathF.Max(c, d)), high - MathF.Min(MathF.Min(a, b), MathF.Min(c, d)));
        }

        static void Add(List<Rect> list, Rect r)
        {
            if (!r.Empty) list.Add(r);
        }
    }

    // The part of an area where the ramp lies strictly between two heights. A ramp that rises along both axes
    // has slanted contours, so any overlap returns the whole area.
    private static Rect HeightBand(WalkRamp ramp, Rect area, float low, float high)
    {
        if (area.Empty) return default;
        var (gx, gz) = (ramp.Gradient.X, ramp.Gradient.Y);
        if (gx != 0 && gz != 0)
        {
            float a = ramp.Height(new(gx > 0 ? area.X0 : area.X1, 0, gz > 0 ? area.Z0 : area.Z1));
            float b = ramp.Height(new(gx > 0 ? area.X1 : area.X0, 0, gz > 0 ? area.Z1 : area.Z0));
            return b > low && a < high ? area : default;
        }
        if (gx == 0 && gz == 0) return ramp.BaseHeight > low && ramp.BaseHeight < high ? area : default;
        float g = gx != 0 ? gx : gz, origin = gx != 0 ? ramp.Min.X : ramp.Min.Y;
        float from = origin + (low - ramp.BaseHeight) / g, to = origin + (high - ramp.BaseHeight) / g;
        if (g < 0) (from, to) = (to, from);
        return area.Clip(gx != 0
            ? new(from, float.NegativeInfinity, to, float.PositiveInfinity)
            : new(float.NegativeInfinity, from, float.PositiveInfinity, to));
    }

    // Cover the floors minus the blocked areas with rectangles whose edges are edges of the input.
    private static void Fill(List<Rect> floors, List<Rect> blocked, Action<Rect> add)
    {
        var xs = Edges(floors, blocked, false);
        var zs = Edges(floors, blocked, true);
        int w = xs.Length - 1, d = zs.Length - 1;
        if (w < 1 || d < 1) return;
        var free = new bool[w * d];
        foreach (var r in floors) Paint(r, true);
        foreach (var r in blocked) Paint(r, false);
        for (int z = 0; z < d; z++)
            for (int x = 0; x < w; x++)
            {
                if (!free[z * w + x]) continue;
                int x1 = x + 1, z1 = z + 1;
                while (x1 < w && free[z * w + x1]) x1++;
                while (z1 < d && !free.AsSpan(z1 * w + x, x1 - x).Contains(false)) z1++;
                for (int row = z; row < z1; row++) free.AsSpan(row * w + x, x1 - x).Clear();
                add(new(xs[x], zs[z], xs[x1], zs[z1]));
            }

        void Paint(Rect r, bool value)
        {
            int x0 = Array.BinarySearch(xs, r.X0), x1 = Array.BinarySearch(xs, r.X1);
            for (int z = Array.BinarySearch(zs, r.Z0), end = Array.BinarySearch(zs, r.Z1); z < end; z++)
                free.AsSpan(z * w + x0, x1 - x0).Fill(value);
        }

        static float[] Edges(List<Rect> floors, List<Rect> blocked, bool alongZ)
        {
            var edges = new float[2 * (floors.Count + blocked.Count)];
            int count = 0;
            foreach (var r in floors) (edges[count++], edges[count++]) = alongZ ? (r.Z0, r.Z1) : (r.X0, r.X1);
            foreach (var r in blocked) (edges[count++], edges[count++]) = alongZ ? (r.Z0, r.Z1) : (r.X0, r.X1);
            Array.Sort(edges);
            count = 0;
            foreach (float edge in edges)
                if (count == 0 || edge != edges[count - 1]) edges[count++] = edge;
            return edges[..count];
        }
    }

    private void Connect((int X, int Z) key, Tile tile)
    {
        var links = new List<Link>();
        var breaks = new List<float>();
        var near = Around.SelectMany(o => _tiles.TryGetValue((key.X + o.X, key.Z + o.Z), out var t) ? t.Cells : []).ToArray();
        foreach (var a in tile.Cells)
        {
            links.Clear();
            foreach (var b in near)
            {
                if (a == b) continue;
                if (a.X1 == b.X0) Join(a, b, true, a.X1, 1);
                else if (a.X0 == b.X1) Join(a, b, true, a.X0, -1);
                if (a.Z1 == b.Z0) Join(a, b, false, a.Z1, 1);
                else if (a.Z0 == b.Z1) Join(a, b, false, a.Z0, -1);
            }
            a.Links = [.. links];
        }

        void Join(Cell a, Cell b, bool alongZ, float at, int side)
        {
            float lo = alongZ ? MathF.Max(a.Z0, b.Z0) : MathF.Max(a.X0, b.X0);
            float hi = alongZ ? MathF.Min(a.Z1, b.Z1) : MathF.Min(a.X1, b.X1);
            if (hi - lo < MinPortal) return;
            // Keep the part of the shared edge where the change in height is a step the motor can take.
            // The motor climbs onto solids, but reaches a ramp only from its own height or from above.
            float up = b.Ramp ? Tolerance : Body.StepHeight + Tolerance, down = Body.StepHeight + Tolerance;
            bool entry = b.Ramp && !a.Ramp;
            float from = lo, to = hi;
            // Two pieces of terrain always meet at the same height.
            if (a.Patch is null == b.Patch is null)
            {
                if (Limit()) Open();
                return;
            }
            // Between a solid and terrain the difference in height bends at every quad. Join the pieces that touch.
            breaks.Clear();
            breaks.Add(lo);
            (a.Patch ?? b.Patch)!.Breaks(alongZ, at, lo, hi, breaks);
            breaks.Add(hi);
            breaks.Sort();
            float start = float.NaN, end = float.NaN;
            for (int i = 1; i < breaks.Count; i++)
            {
                (from, to) = (breaks[i - 1], breaks[i]);
                if (from == to || !Limit()) continue;
                if (from != end)
                {
                    Emit();
                    start = from;
                }
                end = to;
            }
            Emit();

            void Emit()
            {
                if (float.IsNaN(start)) return;
                var piece = (from, to);
                (from, to) = (start, end);
                Open();
                (from, to) = piece;
            }

            void Open()
            {
                // Stay clear of the height where the opening ends. The motor misses a ramp by more than its tolerance.
                if (from > lo) from += StepMargin;
                if (to < hi) to -= StepMargin;
                if (to - from < MinPortal || !Treads()) return;
                float margin = MathF.Min(StepMargin, (to - from) / 4);
                if (Meets(from, Rise(from), -1)) from += margin;
                if (Meets(to, Rise(to), 1)) to -= margin;
                links.Add(new(a, b, alongZ, at, from, to, side, entry || Highest() > Tolerance));
            }

            // Whether a step up is deep enough to land on. The motor cannot climb two risers in one tick.
            bool Treads()
            {
                float middle = (from + to) / 2;
                if (b.Ramp || Rise(middle) <= Tolerance) return true;
                var (x, z) = alongZ ? (at + side * StepMargin, middle) : (middle, at + side * StepMargin);
                // A lambda here would put every pair of neighbours on the heap.
                foreach (var c in near)
                    if (c.Contains(x, z) && MathF.Abs(c.Height(x, z) - b.Height(x, z)) <= Tolerance) return true;
                return false;
            }

            // Whether a third height touches the end of a step or of the way onto a ramp. The motor takes one step at
            // a time, so a path must not climb two at the point where they meet, or cut the corner of a ramp.
            bool Meets(float t, float rise, int outward)
            {
                if (!entry && MathF.Abs(rise) <= Tolerance) return false;
                const float probe = .01f;
                float beyond = t + outward * probe;
                Cell? Probe(Cell like, float across)
                {
                    var (x, z) = alongZ ? (at + across, beyond) : (beyond, at + across);
                    float level = like.Height(x, z);
                    Cell? found = null;
                    foreach (var c in near)
                        if (c.Contains(x, z) && MathF.Abs(c.Height(x, z) - level) <= 2 * Body.StepHeight + probe &&
                            (found is null || MathF.Abs(c.Height(x, z) - level) < MathF.Abs(found.Height(x, z) - level))) found = c;
                    return found is not null && (found.Gx, found.Gz) == (like.Gx, like.Gz) &&
                        MathF.Abs(found.Height(x, z) - level) <= Tolerance ? like : found;
                }
                Cell? before = Probe(a, -side * probe), after = Probe(b, side * probe);
                return (before ?? after) is not null && (before != a || after != b);
            }

            float Rise(float t) => alongZ ? b.Height(at, t) - a.Height(at, t) : b.Height(t, at) - a.Height(t, at);

            float Highest()
            {
                float most = MathF.Max(Rise(from), Rise(to));
                if (a.Patch is null != b.Patch is null)
                    foreach (float t in breaks)
                        if (t > from && t < to) most = MathF.Max(most, Rise(t));
                return most;
            }

            // Shorten a stretch over which the rise is linear to where the motor can take it.
            bool Limit()
            {
                float t0 = from, t1 = to, r0 = Rise(t0), r1 = Rise(t1);
                return Cut(up - r0, up - r1) && Cut(r0 + down, r1 + down);

                bool Cut(float f0, float f1)
                {
                    if (f0 < 0 && f1 < 0) return false;
                    if (f0 < 0) from = MathF.Max(from, t0 + (t1 - t0) * (f0 / (f0 - f1)));
                    else if (f1 < 0) to = MathF.Min(to, t0 + (t1 - t0) * (f0 / (f0 - f1)));
                    return true;
                }
            }
        }
    }
}
