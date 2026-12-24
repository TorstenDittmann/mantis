using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The cliff. Art/cliff.py pushed a sheet of points out by the relief of two scans, and this class makes both the mesh and the
/// rules from those points: a hand, a boot or a knee meets exactly the rock on screen. X runs to the right for someone who
/// faces the wall, Y up from the foot of the rock, and Z out of it towards the climber.
/// </summary>
internal static class Wall
{
    public static readonly int Columns, Rows;
    private static readonly float[] Xs, Base, Share, Open;
    // The outline of every column from the foot up and over the top, as Y and Z.
    private static readonly Vector2[] Line;
    private static readonly Vector2[] Sheet;
    private static readonly float Front, Foot, Round, Spacing;
    // Where the ground behind the cliff may begin, for every column.
    private static readonly float[] Behind;
    private static readonly float[] Room;
    private static readonly int RoomColumns, RoomRows;
    private static readonly float RoomX, RoomY, RoomStep;
    /// <summary>How far to the side the rock goes.</summary>
    public static readonly float Half;

    static Wall()
    {
        using var stream = Scenes.Open("wall.bin")!;
        using var r = new BinaryReader(stream);
        (Columns, Rows) = (r.ReadInt32(), r.ReadInt32());
        float lowest = r.ReadSingle(), scale = r.ReadSingle();
        float[] Read(int count)
        {
            var values = new float[count];
            for (int i = 0; i < count; i++) values[i] = r.ReadSingle();
            return values;
        }
        Xs = Read(Columns);
        float[] rim = Read(Columns);
        Base = Read(Columns);
        float[] along = Read(Rows);
        (Front, Round, Foot) = (r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        Half = Xs[^1];
        Spacing = along[1] - along[0];
        Line = new Vector2[Columns * Rows];
        Sheet = new Vector2[Columns * Rows];
        float arc = Round * PI / 2;
        byte[] bumps = r.ReadBytes(Columns * Rows * 2), across = r.ReadBytes(Columns * Rows * 2);
        var (open, share) = (r.ReadBytes(Columns * Rows), r.ReadBytes(Columns * Rows));
        (Open, Share) = (new float[open.Length], new float[open.Length]);
        for (int j = 0; j < Rows; j++)
        {
            float s = along[j] - Foot;
            var (sin, cos) = SinCos(Math.Clamp((s - Front) / Round, 0, PI / 2));
            // Rounded, so that every machine climbs the same rock.
            (sin, cos) = (Round_(sin), Round_(cos));
            for (int i = 0, k = j * Columns; i < Columns; i++, k++)
            {
                float top = rim[i] - Round, bump = lowest + (bumps[k * 2] | bumps[k * 2 + 1] << 8) * scale;
                float y = s < Front ? Foot + s / Front * (top - Foot) : top + Round * sin, z = Base[i] - Round + Round * cos - Max(0, s - Front - arc);
                Line[k] = new(y + sin * bump, z + cos * bump);
                Sheet[k] = new((short)(across[k * 2] | across[k * 2 + 1] << 8) * .001f, along[j]);
                (Open[k], Share[k]) = (open[k] / 255f, share[k] / 255f);
            }
        }
        // Nowhere may the ground of the summit come through the front of the rock, not even in its deepest gully.
        var least = new float[Columns];
        for (int i = 0; i < Columns; i++)
        {
            least[i] = Base[i];
            for (int j = 0; (j + 1) * Spacing < Front; j++) least[i] = Min(least[i], Line[j * Columns + i].Y);
        }
        float[] wide = Spread(least, Enumerable.Min);
        Behind = Spread(wide, Enumerable.Average);
        (RoomColumns, RoomRows, RoomX, RoomY, RoomStep) = (r.ReadInt32(), r.ReadInt32(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        Room = Read(RoomColumns * RoomRows);

        float[] Spread(float[] from, Func<IEnumerable<float>, float> how)
        {
            var to = new float[Columns];
            for (int i = 0, a = 0, b = 0; i < Columns; i++)
            {
                while (Xs[a] < Xs[i] - .8f) a++;
                while (b < Columns && Xs[b] < Xs[i] + .8f) b++;
                to[i] = how(from[a..b]);
            }
            return to;
        }

        static float Round_(float v) => (float)Math.Round(v, 5);
    }

    /// <summary>A part of the cliff as a mesh. Coarser meshes leave out rows and columns.</summary>
    public static Mesh Cut(int from, int to, int step, ShaderMaterial shading)
    {
        // One more column on both sides turns into the rock and closes the gap to a neighbor with another step.
        int wide = (to - from) / step + 3, high = (Rows - 1) / step + 1;
        var vertices = new Vertex[wide * high];
        var indices = new uint[(wide - 1) * (high - 1) * 6];
        int n = 0;
        for (int b = 0; b < high; b++)
            for (int a = 0; a < wide; a++)
            {
                int i = Math.Clamp(from + (a - 1) * step, from, to), j = b * step, k = j * Columns + i;
                int l = Math.Max(i - step, 0), r = Math.Min(i + step, Columns - 1), d = Math.Max(j - step, 0), u = Math.Min(j + step, Rows - 1);
                var side = At(r, j) - At(l, j);
                var up = At(i, u) - At(i, d);
                var into = a == 0 || a == wide - 1 ? new Vector3(0, -.03f, -.10f) : default;
                vertices[b * wide + a] = new(At(i, j) + into, Vector3.Normalize(Vector3.Cross(side, up)), new(Open[k], Share[k], 0, 1), Sheet[k]);
                if (a == 0 || b == 0) continue;
                uint p = (uint)(b * wide + a), q = p - (uint)wide;
                // The shorter diagonal follows ridges and cracks.
                bool other = Vector3.DistanceSquared(vertices[q - 1].Position, vertices[p].Position) > Vector3.DistanceSquared(vertices[q].Position, vertices[p - 1].Position);
                foreach (uint v in other ? (ReadOnlySpan<uint>)[q - 1, q, p - 1, q, p, p - 1] : [q - 1, q, p, q - 1, p, p - 1]) indices[n++] = v;
            }
        return new(vertices, indices) { Shading = shading };
    }

    private static Vector3 At(int i, int j) => new(Xs[i], Line[j * Columns + i].X, Line[j * Columns + i].Y);

    public static int Column(float x)
    {
        int i = Array.BinarySearch(Xs, x);
        return Math.Clamp(i < 0 ? ~i - 1 : i, 0, Columns - 2);
    }

    /// <summary>How far out one column is at a height, or -10 above it.</summary>
    private static float Out(int i, float y)
    {
        // Rows of the front lie at even heights.
        float a = Line[i].X, b = Line[Columns + i].X, at = (y - a) / (b - a);
        int j = Math.Max((int)at, 0);
        if ((j + 1) * Spacing < Front) return float.Lerp(Line[j * Columns + i].Y, Line[(j + 1) * Columns + i].Y, Max(0, at - j));
        // Around the edge the highest point counts.
        for (j = Math.Min(j, (int)(Front / Spacing)); j < Rows - 1; j++)
        {
            var (p, q) = (Line[j * Columns + i], Line[(j + 1) * Columns + i]);
            if (q.X >= y && p.X <= y) return float.Lerp(p.Y, q.Y, q.X > p.X ? (y - p.X) / (q.X - p.X) : 0);
        }
        return -10;
    }

    /// <summary>How far the rock stands out at a place.</summary>
    public static float Face(float x, float y)
    {
        int i = Column(x);
        float p = Out(i, y), q = Out(i + 1, y);
        return Min(p, q) < -9 ? Max(p, q) : float.Lerp(p, q, (x - Xs[i]) / (Xs[i + 1] - Xs[i]));
    }

    /// <summary>The direction out of the rock, over a patch as wide as a hand.</summary>
    public static Vector3 Normal(Vector3 p, float wide = .05f)
    {
        float l = Face(p.X - wide, p.Y), r = Face(p.X + wide, p.Y), d = Face(p.X, p.Y - wide), u = Face(p.X, p.Y + wide);
        return u < -9 || d < -9 ? Vector3.UnitZ : Vector3.Normalize(new(l - r, d - u, 2 * wide));
    }

    /// <summary>How far out the rock around a place is for a part of her body, without its small ledges.</summary>
    public static float Body(float x, float y)
    {
        float a = Math.Clamp((x - RoomX) / RoomStep, 0, RoomColumns - 1.001f), b = Math.Clamp((y - RoomY) / RoomStep, 0, RoomRows - 1.001f);
        int i = (int)a, j = (int)b, k = j * RoomColumns + i;
        (a, b) = (a - i, b - j);
        return float.Lerp(float.Lerp(Room[k], Room[k + 1], a), float.Lerp(Room[k + RoomColumns], Room[k + RoomColumns + 1], a), b);
    }

    /// <summary>Where the ground of the summit takes over from the rock.</summary>
    public static float Back(float x)
    {
        int i = Column(x);
        return float.Lerp(Behind[i], Behind[i + 1], Math.Clamp((x - Xs[i]) / (Xs[i + 1] - Xs[i]), 0, 1)) - .85f;
    }

    /// <summary>The height of the rock seen from above, or null beside it.</summary>
    public static float? Above(float x, float z)
    {
        if (Abs(x) >= Half) return null;
        int i = Column(x);
        i = x - Xs[i] < Xs[i + 1] - x ? i : i + 1;
        for (int j = Rows - 1; j > 0; j--)
        {
            var (q, p) = (Line[j * Columns + i], Line[(j - 1) * Columns + i]);
            if (q.Y <= z && p.Y >= z) return float.Lerp(q.X, p.X, p.Y > q.Y ? (z - q.Y) / (p.Y - q.Y) : 0);
        }
        return null;
    }

    /// <summary>
    /// The best hold near a place: the lip of a ledge, the deeper and the closer the better. Without one it is the bare rock.
    /// </summary>
    /// <param name="wish">Where the hand or foot would like to be.</param>
    /// <param name="radius">How far it may look.</param>
    /// <param name="depth">Where her body needs the rock to be. Holds that stick out far or lie deep in a crack are out of reach.</param>
    /// <param name="joint">Her shoulder or hip.</param>
    /// <param name="length">How far she reaches from there.</param>
    /// <param name="room">How high above the hold the rock has to stay back.</param>
    /// <param name="hand">Whether an arm comes up to it from below.</param>
    /// <param name="but">A hold that does not count, because she lets go of it.</param>
    /// <param name="ledge">How deep the hold is, up to 12 cm.</param>
    public static Vector3 Hold(Vector2 wish, float radius, float depth, Vector3 joint, float length, float room, bool hand, Vector3? but, out float ledge)
    {
        int left = Column(wish.X - radius), right = Column(wish.X + radius);
        float best = float.MaxValue, step = Line[Columns + left].X - Line[left].X;
        var at = new Vector3(wish, Face(wish.X, wish.Y));
        ledge = 0;
        int most = (int)(Front / Spacing) - 5, low = Math.Clamp((int)((wish.Y - radius - Foot) / step), 1, most), high = Math.Clamp((int)((wish.Y + radius - Foot) / step), 1, most);
        for (int i = Math.Max(left, 3); i <= Math.Min(right, Columns - 4); i++)
            for (int j = low; j <= high; j++)
            {
                float Z(int a, int b) => Line[(j + b) * Columns + i + a].Y;
                float a = Z(0, 0);
                if (a < depth - .30f || a > depth + .30f) continue;
                // A hand is eight centimeters wide: the ledge has to go on to both sides.
                float Lip(int x) => Z(x, 0) - Max(Z(x, 2), Z(x, 3));
                float lip = Min(Min(Lip(0), Min(Lip(-2), Lip(2)) + .015f), .12f);
                if (lip < .02f || Z(0, 1) > a - .3f * lip) continue;
                float x = Xs[i], y = Line[j * Columns + i].X, away = Vector2.Distance(new(x, y), wish);
                if (away > radius || but is { } old && Vector2.DistanceSquared(new(x, y), new(old.X, old.Y)) < .01f || Vector3.DistanceSquared(new(x, y, a), joint) > length * length) continue;
                float cost = away / radius - lip * 9 + 1.2f * Abs(a - depth);
                if (cost >= best) continue;
                // Rock that hangs over a hold leaves no room for a hand or a boot.
                float over = 0;
                for (int up = 3; up * step < room && j + up < Rows - 1; up += 2) over = Max(over, Max(Z(0, up), Max(Z(-3, up), Z(3, up))) - a);
                cost += Max(0, over - .015f) * 14;
                if (cost >= best) continue;
                // A forearm would go through a rim in front of a hold that lies far back.
                float rim = 0;
                if (hand) for (int down = 2; down * step < .22f && j - down >= 0; down += 2) rim = Max(rim, Z(0, -down) - a);
                cost += Max(0, rim - .03f) * 25;
                if (cost >= best) continue;
                (best, ledge, at) = (cost, lip, new(x, y + .5f * step, a));
            }
        return at;
    }
}
