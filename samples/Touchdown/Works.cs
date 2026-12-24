namespace MantisProject;

/// <summary>Builds structures out of breakable pieces and draws them.</summary>
public sealed partial class Works
{
    public readonly Pieces Pieces = new();
    public readonly Stock Stock;
    public readonly Look Look;
    readonly List<(int Heap, int Slot, Vector3 Scale)> _drawn = [];
    public Dice Dice;
    public int Building;
    public const float Never = 1e9f;

    public Works(Look look, uint seed) { Look = look; Stock = new(look); Dice = new(seed); }

    static readonly (Vertex[], uint[])[] Boards = [Forms.Board(0), Forms.Board(1), Forms.Board(2), Forms.Board(3)];
    static readonly (Vertex[], uint[])[] Lumps = [Forms.Lump(1), Forms.Lump(2), Forms.Lump(3)];
    static readonly (Vertex[], uint[]) Frame = Forms.Window(), Pipe = Forms.Tube(14), Smooth = Forms.Box(.012f), Placard = Forms.Placard();
    static readonly float[] Rings = [0, .42f, .72f, 1]; static readonly (Vertex[], uint[])[] Gores = [.. Enumerable.Range(0, 3).Select(r => Forms.Gore(Rings[r], Rings[r + 1]))];

    int Place((Vertex[], uint[]) form, Stuff stuff, Vector3 at, Quaternion turn, Vector3 scale, Vector3 size, float mass, float strength, int support, Vector4 tint, Vector4 data)
    {
        int i = Pieces.Add(at, turn, size, mass, strength, Building, support, (int)stuff), heap = Stock.Heap(form, stuff);
        _drawn.Add((heap, Stock.Put(heap, Model(scale, turn, at), tint, data), scale));
        return i;
    }

    internal static Matrix4x4 Model(Vector3 scale, Quaternion turn, Vector3 at)
    {
        var m = Matrix4x4.CreateFromQuaternion(turn);
        m.M11 *= scale.X; m.M12 *= scale.X; m.M13 *= scale.X; m.M21 *= scale.Y; m.M22 *= scale.Y; m.M23 *= scale.Y; m.M31 *= scale.Z; m.M32 *= scale.Z; m.M33 *= scale.Z;
        m.M41 = at.X; m.M42 = at.Y; m.M43 = at.Z; return m;
    }

    public static Quaternion Axes(Vector3 x, Vector3 y)
    {
        x = Vector3.Normalize(x); var z = Vector3.Normalize(Vector3.Cross(x, y)); y = Vector3.Cross(z, x);
        return Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1)));
    }

    static readonly Vector4 Plain = Vector4.One;

    /// <summary>
    /// A flat surface of plates, each cracked into shards. x runs along it, y up it, and the outside faces cross(x, y).
    /// The filter gives false where there is an opening. Returns a grid of one piece per plate, for supports.
    /// </summary>
    public int[,] Skin(Vector3 corner, Vector3 x, Vector3 y, float thick, Stuff stuff, Vector4 tint, float strength, float density,
        Func<float, float, bool>? solid = null, float plate = 1.35f, int cells = 4, int rows = 2, Func<float, float, int>? support = null, Vector2 offset = default)
    {
        float w = x.Length(), h = y.Length(); int nx = Math.Max(1, (int)Round(w / plate)), ny = Math.Max(1, (int)Round(h / plate));
        return Skin(corner, x, y, thick, stuff, tint, strength, density, Enumerable.Range(0, nx + 1).Select(i => w * i / nx).ToArray(), Enumerable.Range(0, ny + 1).Select(i => h * i / ny).ToArray(), solid, cells, rows, support, offset);
    }

    public int[,] Skin(Vector3 corner, Vector3 x, Vector3 y, float thick, Stuff stuff, Vector4 tint, float strength, float density,
        float[] xs, float[] ys, Func<float, float, bool>? solid, int cells, int rows, Func<float, float, int>? support, Vector2 offset = default)
    {
        Vector3 ex = Vector3.Normalize(x), ey = Vector3.Normalize(y), ez = Vector3.Cross(ex, ey); var turn = Axes(ex, ey);
        var grid = new int[xs.Length - 1, ys.Length - 1];
        float shift = Dice.In(0, 40), tone = Dice.Next();
        for (int j = 0; j < ys.Length - 1; j++)
        for (int i = 0; i < xs.Length - 1; i++)
        {
            grid[i, j] = -1;
            float w = xs[i + 1] - xs[i], h = ys[j + 1] - ys[j], cx = xs[i] + w * .5f, cy = ys[j] + h * .5f;
            if (w < .02f || h < .02f || solid != null && !solid(cx, cy)) continue;
            bool small = w < .5f || h < .5f;
            var shards = stuff == Stuff.Corrugated && cells == 1 ? Forms.Leaf : Forms.Plate(small ? 0 : Dice.Pick(3), small ? 1 : cells, small ? 1 : rows);
            int hold = support?.Invoke(cx, cy) ?? (j > 0 ? grid[i, j - 1] : -1);
            foreach (var s in shards)
            {
                float u = xs[i] + s.Centre.X * w, v = ys[j] + s.Centre.Y * h;
                var at = corner + ex * u + ey * v - ez * (thick * .5f);
                float area = s.Share * w * h;
                int k = Place(s.Form, stuff, at, turn, new(w, h, thick), new(s.Half.X * 1.6f * w, s.Half.Y * 1.6f * h, Max(thick, .03f)), Max(area * thick * density, .3f),
                    strength * Dice.In(.8f, 1.25f), hold, tint, new(u + shift + offset.X, v + offset.Y, at.Y, tone));
                grid[i, j] = k;
            }
        }
        return grid;
    }

    /// <summary>A sawn beam between two points. Width lies along the side vector.</summary>
    public int Beam(Vector3 a, Vector3 b, float width, float depth, Stuff stuff, float strength, int support = -1, Vector3? side = null, Vector4? tint = null, bool splinter = true, float density = 520)
    {
        var y = b - a; float length = y.Length(); var s = side ?? (Abs(y.Y) > length * .9f ? Vector3.UnitX : Vector3.UnitY);
        var x = Vector3.Cross(Vector3.Cross(y, s), y); if (x.LengthSquared() < 1e-6f) x = Vector3.UnitZ;
        return Place(splinter ? Boards[1 + Dice.Pick(3)] : Smooth, stuff, (a + b) * .5f, Axes(x, y), new(width, length, depth), new(width, length, depth),
            width * depth * length * density, strength * Dice.In(.8f, 1.25f), support, tint ?? Plain, new(0, 0, (a.Y + b.Y) * .5f, Dice.Next()));
    }

    public int Pole(Vector3 a, Vector3 b, float wide, Stuff stuff, float strength, int support = -1, Vector4? tint = null, float density = 700)
    {
        var y = b - a; float length = y.Length(); var x = Abs(y.Y) > length * .9f ? Vector3.UnitX : Vector3.UnitY; x = Vector3.Normalize(Vector3.Cross(Vector3.Cross(y, x), y));
        return Place(Pipe, stuff, (a + b) * .5f, Axes(x, y), new(wide, length, wide), new(wide * .8f, length, wide * .8f), wide * wide * .78f * length * density, strength * Dice.In(.85f, 1.2f), support, tint ?? Plain, new(0, 0, 0, Dice.Next()));
    }

    /// <summary>A shallow cone of twelve times three sheets, such as the roof or the belly of a tank. A negative height points down.</summary>
    public void Disc(Vector3 at, float wide, float high, Stuff stuff, Vector4 tint, float strength)
    {
        var flip = high > 0 ? Quaternion.Identity : Quaternion.CreateFromAxisAngle(Vector3.UnitZ, PI); at.Y += high * .5f; high = Abs(high);
        for (int i = 0; i < 12; i++) for (int r = 0; r < 3; r++)
        {
            var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, i * PI / 6) * flip; float t = (Rings[r] + Rings[r + 1]) * .5f, deep = Rings[r + 1] - Rings[r];
            Place(Gores[r], stuff, at + Vector3.Transform(Forms.GoreMiddle(Rings[r], Rings[r + 1]) * new Vector3(wide, high, wide), turn), turn, new(wide, high, wide), new(wide * .27f * t, Max(high * deep * .6f, .1f), wide * .5f * deep), wide * wide * 6 * deep * t * 2, strength, -1, tint, new(i * 1.7f + r * 2.9f, i * 2.3f + r, at.Y, Dice.Next()));
        }
    }

    public int Block(Vector3 at, Vector3 size, Quaternion turn, Stuff stuff, float strength, int support = -1, Vector4? tint = null, float density = 300) =>
        Place(Smooth, stuff, at, turn, size, size, size.X * size.Y * size.Z * density, strength, support, tint ?? Plain, new(0, 0, at.Y - size.Y * .5f, Dice.Next()));

    public int Rock(Vector3 at, float size, Stuff stuff, Quaternion? turn = null)
    {
        var s = new Vector3(size * Dice.In(.7f, 1.3f), size * Dice.In(.5f, .9f), size * Dice.In(.7f, 1.2f));
        return Place(Lumps[Dice.Pick(3)], stuff, at, turn ?? Quaternion.CreateFromYawPitchRoll(Dice.In(0, 6), Dice.In(0, 6), 0), s, s * .8f, s.X * s.Y * s.Z * 900, Never, -1, Plain, new(0, 0, 0, Dice.Next()));
    }

    public int Sign(Vector3 at, Vector3 x, Vector3 y, float thick, Vector4 sheet, bool neon, float strength, float glow = 1, int support = -1)
    {
        var size = new Vector3(x.Length(), y.Length(), thick);
        return Place(Placard, neon ? Stuff.Neon : Stuff.Sign, at, Axes(x, y), size, size, size.X * size.Y * 14, strength, support, new(glow, 1, 1, 1), sheet);
    }

    public int Lamp(Vector3 at, Quaternion turn, Vector3 size, Vector3 color, float glow) => Place(Smooth, Stuff.Lamp, at, turn, size, size, 1, Never, -1, new(color, glow), default);

    /// <summary>A window with frame and glass in an opening whose middle and size are given on the wall.</summary>
    public void Window(Vector3 at, Vector3 x, Vector3 y, float w, float h, float strength, Vector4 trim, Vector4 light, Stuff glass = Stuff.Clear, int support = -1, int shards = 7)
    {
        var turn = Axes(x, y); var n = Vector3.Cross(Vector3.Normalize(x), Vector3.Normalize(y));
        int frame = Place(Frame, Stuff.Trim, at, turn, new(w, h, .11f), new(w, h, .1f), 18 * w * h, strength * 1.5f, support, trim, new(0, 0, at.Y, Dice.Next()));
        Glass(at + n * .008f, x, y, w * .98f, h * .98f, strength, light, glass, frame, shards);
    }

    public void Glass(Vector3 at, Vector3 x, Vector3 y, float w, float h, float strength, Vector4 light, Stuff stuff, int support, int shards = 7)
    {
        var turn = Axes(x, y); x = Vector3.Normalize(x); y = Vector3.Normalize(y); float seed = Dice.Next();
        // Rooms start at the left edge of the pane, floors at its foot.
        foreach (var s in Forms.Plate(5, shards, 1))
        {
            float u = (s.Centre.X - .5f) * w, v = (s.Centre.Y - .5f) * h;
            Place(s.Form, stuff, at + x * u + y * v, turn, new(w, h, .012f), new(s.Half.X * 1.5f * w, s.Half.Y * 1.5f * h, .02f), Max(s.Share * w * h * 14, .25f), strength * Dice.In(.8f, 1.2f), support, light, new(u + w * .5f, v + h * .5f + (stuff == Stuff.Shop ? .5f : .7f), at.Y, seed));
        }
    }

    // -------------------------------------------------------------------------------------------------------------

    /// <summary>A wooden house with a gable roof. The ridge runs along its x axis.</summary>
    public int House(Vector3 at, float yaw, float length, float depth, int floors, Stuff cladding, Vector3 paint, Vector3 shingles, float hold = 1, bool detailed = true, bool slides = false, bool far = false)
    {
        Building = Pieces.NewBuilding(); int first = Pieces.Count;
        var q = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw);
        Vector3 X = Vector3.Transform(Vector3.UnitX, q), Z = Vector3.Transform(Vector3.UnitZ, q), Y = Vector3.UnitY;
        Vector3 P(float x, float y, float z) => at + X * x + Y * y + Z * z;
        float l = length * .5f, d = depth * .5f, f = .45f, storey = 2.75f, eave = f + floors * storey, rise = d * .66f, plate = far ? 2.6f : 1.35f; int cells = detailed ? 4 : far ? 1 : 2;
        var tint = new Vector4(paint, 1); var trim = new Vector4(.95f, .95f, .93f, 1);
        var lit = new Vector4(Dice.Next() < .6f ? 1.1f : 0, .55f, .1f, 1);
        // Foundation and floor stay behind.
        Block(P(0, f * .5f - .1f, 0), new(length, f + .2f, depth), q, Stuff.Concrete, Never); Block(P(0, f + .02f, 0), new(length - .3f, .04f, depth - .3f), q, Stuff.Floor, Never);

        // Openings on each wall: middle, sill height, width, height.
        List<(float U, float V, float W, float H, bool Door)> Openings(float w, bool front)
        {
            var list = new List<(float, float, float, float, bool)>(); int n = Math.Max(1, (int)(w / 3.1f));
            for (int s = 0; s < floors; s++) for (int i = 0; i < n; i++)
            {
                float u = w * (i + .5f) / n; bool door = front && s == 0 && i == n / 2;
                list.Add(door ? (u, 1.07f, 1.02f, 2.12f, true) : (u, s * storey + 1.55f, 1.12f, 1.42f, false));
            }
            return list;
        }

        var posts = new List<(Vector3 At, int Piece)>();
        int Near(Vector3 p) { int best = -1; float m = 1e9f; foreach (var (a, i) in posts) { float e = (a.X - p.X) * (a.X - p.X) + (a.Z - p.Z) * (a.Z - p.Z) + (a.Y - p.Y) * (a.Y - p.Y) * .1f; if (e < m) (m, best) = (e, i); } return best; }

        void Wall(Vector3 corner, Vector3 x, float w, bool front)
        {
            var n = Vector3.Cross(x, Y); var open = Openings(w, front);
            for (int s = 0; s < floors; s++)
            {
                float y0 = s * storey;
                // Studs, plates and the drywall inside.
                int count = (int)(w / (detailed ? .82f : far ? 3.2f : 1.6f));
                for (int i = 0; i <= count; i++)
                {
                    float u = w * i / count; if (open.Any(o => Abs(o.U - u) < o.W * .5f && o.V > y0 && o.V < y0 + storey)) continue;
                    var a = corner + x * u - n * .075f + Y * y0; int below = s > 0 ? Near(a) : -1;
                    int k = Beam(a, a + Y * storey, .05f, .1f, Stuff.Lumber, 5600 * hold, below, x); posts.Add((a + Y * storey, k));
                }
            }
            var xs = Cuts(w, plate, open.Select(o => (o.U - o.W * .5f, o.U + o.W * .5f))); var ys = Cuts(floors * storey, plate, open.Select(o => (o.V - o.H * .5f, o.V + o.H * .5f)));
            bool Solid(float u, float v) => !open.Any(o => Abs(u - o.U) < o.W * .5f - .01f && Abs(v - o.V) < o.H * .5f - .01f);
            Skin(corner, x * w, Y * (floors * storey), .03f, cladding, tint, 3300 * hold, 420, xs, ys, Solid, cells, far ? 1 : 4, (u, v) => Near(corner + x * u + Y * v));
            if (detailed) Skin(corner - n * .13f + x * w, -x * w, Y * (floors * storey), .015f, Stuff.Drywall, new(.95f, .92f, .86f, 1), 3000 * hold, 600, xs.Select(v => w - v).Reverse().ToArray(), ys, (u, v) => Solid(w - u, v), 3, 1, (u, v) => Near(corner + x * (w - u) + Y * v));
            foreach (var o in open)
            {
                var m = corner + x * o.U + Y * o.V;
                if (!o.Door) { Window(m - n * .02f, x, Y, o.W, o.H, 1500 * hold, trim, lit, far ? Stuff.Glass : Stuff.Clear, -1, far ? 2 : 7); continue; }
                Block(m - n * .03f, new(o.W * .94f, o.H * .97f, .05f), Axes(x, Y), Stuff.Trim, 2600 * hold, -1, new(paint.X * .3f + .1f, paint.Y * .25f, paint.Z * .25f, 1));
                for (int s = -1; s <= 1; s += 2) Beam(m + x * (o.W * .52f * s) - Y * (o.H * .5f), m + x * (o.W * .52f * s) + Y * (o.H * .52f), .11f, .05f, Stuff.Trim, 2600 * hold, -1, x, trim, false);
                Beam(m + Y * (o.H * .53f) - x * (o.W * .6f), m + Y * (o.H * .53f) + x * (o.W * .6f), .13f, .06f, Stuff.Trim, 2600 * hold, -1, Y, trim, false);
            }
            // Corner boards.
            Beam(corner + n * .012f + x * .05f, corner + n * .012f + x * .05f + Y * (floors * storey), .12f, .03f, Stuff.Trim, 3000 * hold, -1, x, trim, false);
            Beam(corner + n * .012f + x * (w - .05f), corner + n * .012f + x * (w - .05f) + Y * (floors * storey), .12f, .03f, Stuff.Trim, 3000 * hold, -1, x, trim, false);
        }
        Wall(P(-l, f, d), X, length, true); Wall(P(l, f, -d), -X, length, false);
        Wall(P(l, f, d), -Z, depth, false); Wall(P(-l, f, -d), Z, depth, false);

        // Rafters, ridge, ceiling joists.
        float over = .5f; int pairs = Math.Max(3, (int)(length / (detailed ? 1.0f : far ? 3 : 2)));
        var rafters = new List<(float X, int S, int I)>();
        for (int i = 0; i <= pairs; i++)
        {
            float x = -l + length * i / pairs * .996f + .02f;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 foot = P(x, eave - .02f, d * s), top = P(x, eave + rise, 0), mid = (foot + top) * .5f;
                int a = Beam(foot, mid, .05f, .15f, Stuff.Lumber, 4300 * hold, Near(foot), X), b = Beam(top, mid, .05f, .15f, Stuff.Lumber, 4100 * hold, a, X);
                rafters.Add((x, s, a)); rafters.Add((x, s, b));
            }
            if (detailed || i % 2 == 0) Beam(P(x, eave, -d), P(x, eave, d), .05f, .15f, Stuff.Lumber, 5200 * hold, Near(P(x, eave, d)), X);
        }
        // Roof planes: decking with shingles on it, torn off from the edges and the ridge.
        float slope = Sqrt(d * d + rise * rise), extra = over * slope / d;
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 up = Vector3.Normalize(P(0, rise, -d * s) - P(0, 0, 0)), ax = X * s; var corner = P(-l * s, eave, d * s) - ax * over - up * extra; var n = Vector3.Cross(ax, up);
            int side = s; float w = length + 2 * over, h = slope + extra;
            Skin(corner + n * .12f, ax * w, up * h, .035f, Stuff.Roof, new(shingles, 1), 2050 * hold, 560, null, far ? 1.9f : 1.3f, far ? 2 : cells, 2,
                (u, v) => { float x = (u - over - l) * side; int best = -1; float m = 9; bool high = v > (h + extra) * .5f; for (int k = high ? 1 : 0; k < rafters.Count; k += 2) if (rafters[k].S == side && Abs(rafters[k].X - x) < m) (m, best) = (Abs(rafters[k].X - x), rafters[k].I); return best; });
            // Gutter board.
            int runs = far ? 3 : 6; for (int g = 0; g < runs; g++) Beam(corner + n * .06f + ax * (w * g / runs), corner + n * .06f + ax * (w * (g + 1) / runs), .16f, .03f, Stuff.Trim, 2100 * hold, -1, Y, trim, false);
            for (int e = 0; e < 2; e++) Beam(corner + ax * (w * e) + n * .05f, corner + ax * (w * e) + up * h + n * .05f, .18f, .03f, Stuff.Trim, 2000 * hold, -1, n, trim, false);
        }
        // Gables: rows that get narrower.
        for (int s = -1; s <= 1; s += 2)
        {
            int rows = Math.Max(2, (int)(rise / (far ? .7f : .45f))); Vector3 x = Z * -s;
            for (int r = 0; r < rows; r++)
            {
                float y0 = rise * r / rows, y1 = rise * (r + 1) / rows, half = d * (1 - (y0 + y1) * .5f / rise) + .06f; if (half < .15f) continue;
                Skin(P(l * s, eave + y0, half * s), x * (half * 2), Y * (y1 - y0), .03f, cladding, tint, 2700 * hold, 420, null, 1.5f, 1, 1, (_, _) => Near(P(l * s, eave, 0)));
            }
        }
        if (floors == 1 && Dice.Next() < .7f || detailed)
        {
            // Porch: deck, posts and a low roof.
            float w = length * .46f, z = d + 2.1f, py = f + 2.35f;
            Block(P(0, f * .5f, d + 1.05f), new(w, f, 2.1f), q, Stuff.Board, Never);
            var pp = new int[3];
            for (int i = 0; i < 3; i++) pp[i] = Beam(P(w * (i - 1) * .47f, f, z - .1f), P(w * (i - 1) * .47f, py, z - .1f), .12f, .12f, Stuff.Trim, 3000 * hold, -1, X, trim, false);
            Vector3 up = Vector3.Normalize(new Vector3(0, .5f, 0) + Z * -2.3f);
            Skin(P(-w * .5f - .2f, py + .05f, z + .2f), X * (w + .4f), up * 2.36f, .05f, Stuff.Roof, new(shingles, 1), 1700 * hold, 450, null, 1.3f, cells, 2, (u, _) => pp[Math.Clamp((int)(u / w * 3), 0, 2)]);
            Beam(P(-w * .5f, py, z - .1f), P(w * .5f, py, z - .1f), .16f, .1f, Stuff.Trim, 2800 * hold, pp[1], Y, trim, false);
            Block(P(0, .12f, z + .35f), new(1.5f, .24f, .7f), q, Stuff.Concrete, Never);
        }
        // Chimney.
        float cx = l * (Dice.Next() < .5f ? .55f : -.5f); int stack = -1;
        for (int i = 0; i < 5; i++) stack = Block(P(cx, eave + rise * .3f + i * .52f + .2f, d * .28f), new(.72f, .53f, .72f), q, Stuff.Brick, (6200 - i * 450) * hold, stack, null, 1500);
        if (!far) Furnish(at, q, l, d, f, floors, storey, hold, detailed);
        int id = Building; Building = 0; BraceHouse(first, id, at, q, length, depth, floors, hold, slides); return id;
    }

    /// <summary>Positions where plates end: every border of an opening, and steps of about one plate between them.</summary>
    static float[] Cuts(float length, float plate, IEnumerable<(float, float)> openings)
    {
        var marks = new SortedSet<float> { 0, length };
        foreach (var (a, b) in openings) { marks.Add(MathF.Round(Max(a, 0) * 1000) / 1000); marks.Add(MathF.Round(Min(b, length) * 1000) / 1000); }
        var list = new List<float>(); float last = 0; list.Add(0);
        foreach (float m in marks.Skip(1)) { int n = Math.Max(1, (int)Round((m - last) / plate)); for (int i = 1; i <= n; i++) list.Add(last + (m - last) * i / n); last = m; }
        return [.. list];
    }

    /// <summary>
    /// A brick shop on a street. x runs along its front, the street lies toward cross(x, up). Shop front below,
    /// windows with stone sills above, and a cornice.
    /// </summary>
    public int Shop(Vector3 at, Vector3 x, float width, float depth, int floors, Stuff brick, Vector3 trimColor, Vector4 sign, Vector3 cloth, float hold = 1, float light = 1, bool awning = true, int trade = 0, bool far = false)
    {
        Building = Pieces.NewBuilding(); int first = Pieces.Count; x = Vector3.Normalize(x);
        Vector3 Y = Vector3.UnitY, n = Vector3.Cross(x, Y); float ground = 3.9f, storey = 3.3f, top = ground + (floors - 1) * storey + 1.1f; var q = Axes(x, Y);
        Vector3 P(float u, float v, float back) => at + x * u + Y * v - n * back;
        var trim = new Vector4(trimColor, 1); var stone = new Vector4(1.1f, 1.06f, .98f, 1);
        var open = new List<(float U, float V, float W, float H)>(); int bays = Math.Max(2, (int)Round(width / 2.4f));
        for (int f = 1; f < floors; f++) for (int i = 0; i < bays; i++) open.Add((width * (i + .5f) / bays, ground + (f - 1) * storey + 1.65f, 1.05f, 1.9f));
        const float pier = .5f; float front = width - 2 * pier, door = 1.15f, mid = width * .5f, glassTop = 2.95f;
        bool Solid(float u, float v) => !(v < ground - .15f && u > pier && u < width - pier) && !open.Any(o => Abs(u - o.U) < o.W * .5f - .01f && Abs(v - o.V) < o.H * .5f - .01f);
        float plate = far ? 2.5f : 1.25f; int cells = far ? 3 : 8; var xs = Cuts(width, plate, open.Select(o => (o.U - o.W * .5f, o.U + o.W * .5f)).Append((pier, width - pier))); var ys = Cuts(top, plate, open.Select(o => (o.V - o.H * .5f, o.V + o.H * .5f)).Append((0, ground - .15f)));
        var tint = new Vector4(Dice.In(.85f, 1.1f), Dice.In(.85f, 1.05f), Dice.In(.85f, 1.05f), 1);
        Skin(P(0, 0, 0), x * width, Y * top, .24f, brick, tint, 4300 * hold, 1700, xs, ys, Solid, cells, far ? 2 : 4, null);
        // Side and back walls, plain.
        float coarse = far ? 3 : 1.6f; int side = far ? 3 : 7; Skin(P(width, 0, 0), -n * depth, Y * (top - .3f), .22f, brick, tint, 5200 * hold, 1700, null, coarse, side, 3);
        Skin(P(0, 0, depth), n * depth, Y * (top - .3f), .22f, brick, tint, 5200 * hold, 1700, null, coarse, side, 3);
        Skin(P(width, 0, depth), -x * width, Y * (top - .3f), .22f, brick, tint, 5200 * hold, 1700, null, far ? 3 : 1.8f, 3, 2);
        // Flat roof on joists, below the parapet, and floors inside.
        for (int f = 0; f <= floors - 1; f++)
        {
            float y = f == floors - 1 ? top - 1 : ground + f * storey - .1f;
            Skin(P(.1f, y, .2f), x * (width - .2f), -n * (depth - .4f), .06f, f == floors - 1 ? Stuff.Dark : Stuff.Floor, Plain, (f == floors - 1 ? 2300 : 6000) * hold, 420, null, far ? 3 : 1.8f, 2, 1, (_, _) => -1);
            for (float u = .5f; u < width; u += far ? 3.6f : 1.2f) Beam(P(u, y - .14f, .2f), P(u, y - .14f, depth - .2f), .08f, .2f, Stuff.Lumber, 5200 * hold, -1, x);
        }
        Block(P(width * .5f, .03f, depth * .5f), new(width - .4f, .1f, depth - .4f), q, Stuff.Floor, Never);
        foreach (var o in open)
        {
            var m = P(o.U, o.V, .10f); var on = new Vector4(light * (Dice.Next() < .45f ? .8f : 0), .7f, Dice.Next() < .3f ? 1 : .1f, 1);
            Window(m, x, Y, o.W, o.H, 1700 * hold, trim, on, far ? Stuff.Glass : Stuff.Clear, -1, far ? 2 : 7);
            Block(P(o.U, o.V - o.H * .5f - .08f, -.03f), new(o.W + .3f, .15f, .22f), q, Stuff.Concrete, 5000 * hold, -1, stone, 1900);
            Block(P(o.U, o.V + o.H * .5f + .13f, -.01f), new(o.W + .36f, .27f, .14f), q, Stuff.Concrete, 5000 * hold, -1, stone, 1900);
        }
        // Cornice in layers, with brackets.
        for (int k = 0; k < 3; k++)
            for (float u = 0; u < width - .1f; u += 2.2f) { float w = Min(2.2f, width - u); Block(P(u + w * .5f, top - .42f + k * .15f, -.05f - k * .09f), new(w - .004f, .15f, .22f + k * .18f), q, Stuff.Trim, 2900 * hold, -1, trim, 260); }
        if (!far) for (float u = .3f; u < width; u += .62f) Block(P(u, top - .62f, -.08f), new(.12f, .3f, .2f), q, Stuff.Trim, 2900 * hold, -1, trim, 260);
        // Shop front: bulkhead, posts, glass, recessed door and the fascia with the name.
        for (int s = 0; s < 2; s++)
        {
            float a = s == 0 ? pier : mid + door * .5f + .1f, b = s == 0 ? mid - door * .5f - .1f : width - pier, w = b - a, c = (a + b) * .5f;
            Block(P(c, .3f, .16f), new(w, .56f, .12f), q, Stuff.Trim, 3400 * hold, -1, trim, 300);
            Block(P(c, .585f, .12f), new(w + .04f, .06f, .24f), q, Stuff.Trim, 3400 * hold, -1, trim, 300);
            int panes = Math.Max(1, (int)Round(w / 1.7f));
            for (int i = 0; i <= panes; i++) Beam(P(a + w * i / panes, .58f, .15f), P(a + w * i / panes, glassTop, .15f), .07f, .1f, Stuff.Trim, 2900 * hold, -1, x, trim, false);
            for (int i = 0; i < panes; i++)
            {
                float u = a + w * (i + .5f) / panes, h = glassTop - .62f;
                Glass(P(u, .62f + h * .5f, .16f), x, Y, w / panes - .07f, h, 1350 * hold, new(light * 1.5f, 1, .15f, 2), far ? Stuff.Shop : Stuff.Clear, -1, far ? 3 : 7);
            }
        }
        Glass(P(mid, 1.35f, .75f), x, Y, door - .2f, 2.1f, 1800 * hold, new(light * 1.2f, 1, .15f, 2), far ? Stuff.Shop : Stuff.Clear, -1, far ? 2 : 7);
        for (int s = -1; s <= 1; s += 2) { Beam(P(mid + s * door * .46f, .1f, .74f), P(mid + s * door * .46f, 2.5f, .74f), .09f, .06f, Stuff.Trim, 3000 * hold, -1, x, trim, false); Block(P(mid + s * (door * .5f + .06f), 1.5f, .45f), new(.06f, 2.9f, .6f), q, Stuff.Trim, 3300 * hold, -1, trim); }
        Beam(P(mid - door * .5f, 2.48f, .74f), P(mid + door * .5f, 2.48f, .74f), .1f, .07f, Stuff.Trim, 3000 * hold, -1, Y, trim, false);
        Block(P(width * .5f, glassTop + .04f, .13f), new(front, .1f, .16f), q, Stuff.Trim, 3000 * hold, -1, trim);
        if (sign.Z > 0) Sign(P(width * .5f, glassTop + .5f, .03f), x * front, Y * .78f, .12f, sign, false, 2600 * hold);
        else Block(P(width * .5f, glassTop + .5f, .06f), new(front, .82f, .16f), q, Stuff.Trim, 2600 * hold, -1, trim);
        for (int s = 0; s < 2; s++) Block(P(s == 0 ? pier * .5f : width - pier * .5f, ground - .28f, -.04f), new(pier + .06f, .24f, .12f), q, Stuff.Concrete, 5000 * hold, -1, stone, 1900);
        if (awning)
        {
            // Canvas on a frame, in stripes.
            float w = front + .3f; Vector3 down = Vector3.Normalize(n * 1.5f - Y * .62f); int stripes = (int)(w / .42f);
            for (int i = 0; i < stripes; i++)
            {
                var c = i % 2 == 0 ? new Vector4(cloth, 1) : new(1.15f, 1.12f, 1.02f, 1); float u = pier - .15f + w * i / stripes;
                int k = Skin(P(u + w / stripes, glassTop + .1f, -.05f), -x * (w / stripes), down * 1.5f, .012f, Stuff.Trim, c, 900 * hold, 90, null, 1.5f, 1, 1, (_, _) => -1)[0, 0];
                Block(P(u + w / stripes * .5f, glassTop + .1f, -.05f) + down * 1.5f - Y * .11f, new(w / stripes, .24f, .01f), q, Stuff.Trim, 900 * hold, k, c, 90);
            }
        }
        if (!far) Stocked(at, x, n, width, depth, floors, trade, first, light);
        int id = Building; Building = 0; BraceShop(first, id, at, x, n, width, depth, floors, top, hold); return id;
    }

    /// <summary>A long shed: timber frames in metal sheets that the wind takes one by one. The ridge runs along x.</summary>
    public int Shed(Vector3 at, Quaternion q, float length, float depth, Vector3 paint, float hold)
    {
        int id = Building = Pieces.NewBuilding(); Vector3 X = Vector3.Transform(Vector3.UnitX, q), Z = Vector3.Transform(Vector3.UnitZ, q), Y = Vector3.UnitY; Vector3 P(float x, float y, float z) => at + X * x + Y * y + Z * z;
        const float high = 5.5f; float l = length * .5f, d = depth * .5f, rise = d * .5f, slope = Sqrt(d * d + rise * rise) + .4f; var tint = new Vector4(paint, 1); var frames = new List<(float X, int I)>(); int bays = Math.Max(2, (int)Round(length / 4));
        Block(P(0, .05f, 0), new(length, .3f, depth), q, Stuff.Concrete, Never);
        for (int i = 0; i <= bays; i++) for (int s = -1; s <= 1; s += 2)
        {
            float x = (-l + length * i / bays) * .985f; int post = Beam(P(x, 0, s * (d - .15f)), P(x, high, s * (d - .15f)), .18f, .18f, Stuff.Lumber, 9500 * hold, -1, X); frames.Add((x, post));
            Beam(P(x, high, s * d), P(x, high + rise, 0), .09f, .24f, Stuff.Lumber, 7400 * hold, post, X);
        }
        int Near(float x) { int best = -1; float m = 1e9f; foreach (var (a, i) in frames) if (Abs(a - x) < m) (m, best) = (Abs(a - x), i); return best; }
        float[] Steps(float a, float b) { int n = Math.Max(1, (int)Round(a / b)); return [.. Enumerable.Range(0, n + 1).Select(i => a * i / n)]; }
        for (int s = -1; s <= 1; s += 2)
        {
            Skin(P(-l * s, 0, d * s), X * (length * s), Y * high, .03f, Stuff.Corrugated, tint, 3300 * hold, 1400, Steps(length, 2), Steps(high, 2.8f), null, 1, 1, (u, _) => Near((u - l) * s));
            Skin(P(l * s, 0, d * s), Z * (-depth * s), Y * high, .03f, Stuff.Corrugated, tint, 3300 * hold, 1400, Steps(depth, 2), Steps(high, 2.8f), null, 1, 1, (_, _) => Near(l * s));
            Vector3 up = Vector3.Normalize(Y * rise - Z * (d * s)); Skin(P(-(l + .3f) * s, high, d * s) - up * .4f, X * ((length + .6f) * s), up * slope, .03f, Stuff.Corrugated, new(.78f, .8f, .82f, 1), 2300 * hold, 1400, Steps(length + .6f, 2), Steps(slope, 3), null, 1, 1, (u, _) => Near((u - l) * s));
            for (int r = 0; r < 3; r++) { float half = d * (1 - (r + .5f) / 3); Skin(P(l * s, high + rise * r / 3, half * s), Z * (-half * 2 * s), Y * (rise / 3), .03f, Stuff.Corrugated, tint, 3000 * hold, 1400, Steps(half * 2, 2), [0, rise / 3], null, 1, 1, (_, _) => Near(l * s)); }
        }
        Building = 0; return id;
    }

    /// <summary>A church steeple on its own foot. It leans over as one.</summary>
    public void Steeple(Vector3 at, Quaternion q, Vector3 white, Vector3 slate, float hold)
    {
        int first = Pieces.Count, id = Building = Pieces.NewBuilding(); var tint = new Vector4(white, 1); Vector3 Y = Vector3.UnitY;
        void Shaft(float y, float h, float w) { for (int s = 0; s < 4; s++) { var t = q * Quaternion.CreateFromAxisAngle(Y, s * PI / 2); Vector3 x = Vector3.Transform(Vector3.UnitX, t), n = Vector3.Transform(Vector3.UnitZ, t); Skin(at + Y * y + n * (w * .5f) - x * (w * .5f), x * w, Y * h, .1f, Stuff.Clapboard, tint, 6000, 420, null, 2.3f, 2, 2); } }
        void Window(float y, float w, float h, float off) { for (int s = 0; s < 4; s++) { var t = q * Quaternion.CreateFromAxisAngle(Y, s * PI / 2); this.Window(at + Y * y + Vector3.Transform(Vector3.UnitZ, t) * off, Vector3.Transform(Vector3.UnitX, t), Y, w, h, 2500 * hold, tint, new(0, .7f, .1f, 1), Stuff.Glass, -1, 2); } }
        Shaft(0, 16, 4.6f); Block(at + Y * 16.1f, new(5.2f, .4f, 5.2f), q, Stuff.Trim, 6000, -1, tint); Shaft(16.3f, 3.8f, 3.6f); Block(at + Y * 20.2f, new(4.1f, .3f, 4.1f), q, Stuff.Trim, 6000, -1, tint); Window(18.2f, 1.2f, 2.2f, 1.85f); Window(11, 1.1f, 2.4f, 2.35f);
        Place(Spire, Stuff.Roof, at + Y * 26.3f, q * Quaternion.CreateFromAxisAngle(Y, PI / 4), new(4.9f, 12, 4.9f), new(2.4f, 11, 2.4f), 2600, 6000, -1, new(slate, 1), new(0, 0, 20, .4f));
        Building = 0; Topple(first, Pieces.Count, id, at, 3000 * hold, static _ => true);
    }
    static readonly (Vertex[], uint[]) Spire = Forms.Tube(4, .02f);

    // -------------------------------------------------------------------------------------------------------------

    public void Ready() { Stock.Freeze(); Pieces.Ready(); }

    int _settled = -1;
    /// <summary>Move the instances of everything that moves, blended between two ticks.</summary>
    public void Pose(float blend, int tick)
    {
        for (int i = 0; i < Pieces.Count; i++)
        {
            ref var p = ref Pieces.All[i];
            if (p.State == Pieces.Mode.Held || p.State == Pieces.Mode.Rest && p.Was == p.At && p.Turn == p.Turned && _settled >= 0) continue;
            var (heap, slot, scale) = _drawn[i];
            var model = p.State == Pieces.Mode.Gone ? Model(new(.0001f), Quaternion.Identity, new(0, -50, 0)) : Model(scale, Quaternion.Slerp(p.Turned, p.Turn, blend), Vector3.Lerp(p.Was, p.At, blend));
            Stock.Set(heap, slot, model, p.Curl); if ((Stuff)p.Look == Stuff.Thing && _more.TryGetValue(i, out var more)) foreach (var (h, k) in more) Stock.Set(h, k, model);
        }
        _settled = tick;
    }
}
