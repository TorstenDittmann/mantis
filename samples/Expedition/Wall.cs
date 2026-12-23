using System.Numerics;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The scanned cliff as something to climb. Art/rocks.py measured how far it stands out at every 4 cm. Ledges come from that
/// measure alone, so a hand rests on the rock that is drawn. Coordinates are those of the scan: X to the right for someone
/// who faces the wall, Y up from the lowest rock, and Z out of the wall towards the climber.
/// </summary>
internal static class Wall
{
    private const int Coarse = 4;
    private static readonly int Columns, Rows, Wide, Deep;
    private static readonly float Step, Top;
    private static readonly Vector3 Low;
    private static readonly ushort[] Out, Crown;
    // How far the chest and hips must stay out, on a coarser grid.
    private static readonly float[] Room;
    private static readonly int RoomColumns, RoomRows;

    static Wall()
    {
        using var stream = Scenes.Open("wall.bin")!;
        using var r = new BinaryReader(stream);
        (Columns, Rows, Step) = (r.ReadInt32(), r.ReadInt32(), r.ReadSingle());
        Low = new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        Out = Grid(r, Columns * Rows);
        (Wide, Deep, Top) = (r.ReadInt32(), r.ReadInt32(), r.ReadSingle());
        Crown = Grid(r, Wide * Deep);
        (RoomColumns, RoomRows) = (Columns / Coarse, Rows / Coarse);
        Room = new float[RoomColumns * RoomRows];
        for (int j = 0; j < RoomRows; j++)
            for (int i = 0; i < RoomColumns; i++)
            {
                // The mean around the body, pulled towards the place that stands out most.
                float sum = 0, most = -10, count = 0;
                for (int b = -10; b <= 10; b += 2)
                    for (int a = -8; a <= 8; a += 2)
                        if (Cell(i * Coarse + a, j * Coarse + b) is var z && z > -9)
                        {
                            float weight = Exp(-a * a / 40f - b * b / 40f);
                            (sum, count) = (sum + z * weight, count + weight);
                            most = Max(most, z - .35f * (1 - weight));
                        }
                Room[j * RoomColumns + i] = count < .5f ? Low.Z : float.Lerp(sum / count, most, .45f);
            }
    }

    /// <summary>Where the rock ends towards the summit. The scan is a shell, and the ground takes over behind it.</summary>
    public static float Back(float x)
    {
        for (float z = Low.Z; z < 0; z += Top)
            if (Above(x, z) is > 9.2f) return z;
        return -1.2f;
    }

    private static ushort[] Grid(BinaryReader r, int count)
    {
        var values = new ushort[count];
        for (int i = 0; i < count; i++) values[i] = r.ReadUInt16();
        return values;
    }

    /// <summary>Millimetres to metres, or -10 where the scan has no rock.</summary>
    private static float Cell(int i, int j) =>
        (uint)i < (uint)Columns && (uint)j < (uint)Rows && Out[j * Columns + i] is var v and > 0 ? Low.Z + v * .001f : -10;

    /// <summary>How far the rock stands out at a place.</summary>
    public static float Face(float x, float y)
    {
        float a = (x - Low.X) / Step, b = (y - Low.Y) / Step;
        int i = (int)Floor(a), j = (int)Floor(b);
        float p = Cell(i, j), q = Cell(i + 1, j), r = Cell(i, j + 1), s = Cell(i + 1, j + 1);
        float least = Min(Min(p, q), Min(r, s));
        if (least < -9) return Max(Max(p, q), Max(r, s));
        (a, b) = (a - i, b - j);
        return float.Lerp(float.Lerp(p, q, a), float.Lerp(r, s, a), b);
    }

    /// <summary>How far out the rock around a place is for a part of her body, without its small ledges.</summary>
    public static float Body(float x, float y)
    {
        float a = Math.Clamp((x - Low.X) / (Step * Coarse), 0, RoomColumns - 1.001f), b = Math.Clamp((y - Low.Y) / (Step * Coarse), 0, RoomRows - 1.001f);
        int i = (int)a, j = (int)b;
        (a, b) = (a - i, b - j);
        int k = j * RoomColumns + i;
        return float.Lerp(float.Lerp(Room[k], Room[k + 1], a), float.Lerp(Room[k + RoomColumns], Room[k + RoomColumns + 1], a), b);
    }

    /// <summary>The height of the rock seen from above, or null beside it.</summary>
    public static float? Above(float x, float z)
    {
        int i = (int)Round((x - Low.X) / Top), j = (int)Round((z - Low.Z) / Top);
        return (uint)i < (uint)Wide && (uint)j < (uint)Deep && Crown[j * Wide + i] is var v and > 0 ? v * .001f + Low.Y : null;
    }

    /// <summary>
    /// The best hold near a place: the lip of a ledge, the deeper and the closer the better. Without one it is the bare rock.
    /// </summary>
    /// <param name="wish">Where the hand or foot would like to be.</param>
    /// <param name="radius">How far it may look.</param>
    /// <param name="depth">Where her body needs the rock to be. Holds that stick out far or lie deep in a crack are out of reach.</param>
    /// <param name="joint">Her shoulder or hip.</param>
    /// <param name="length">How far she reaches from there.</param>
    /// <param name="ledge">How deep the hold is, up to 12 cm.</param>
    public static Vector3 Hold(Vector2 wish, float radius, float depth, Vector3 joint, float length, out float ledge)
    {
        int ci = (int)Round((wish.X - Low.X) / Step), cj = (int)Round((wish.Y - Low.Y) / Step), n = (int)(radius / Step);
        float best = float.MaxValue;
        var at = new Vector3(wish, Face(wish.X, wish.Y));
        ledge = 0;
        for (int j = cj - n; j <= cj + n; j++)
            for (int i = ci - n; i <= ci + n; i++)
            {
                float a = Cell(i, j), l = Cell(i - 1, j), r = Cell(i + 1, j), up = Max(Cell(i, j + 2), Max(Cell(i - 1, j + 2), Cell(i + 1, j + 2)));
                if (a < depth - .30f || a > depth + .30f || l < -9 || r < -9 || up < -9 || Max(Abs(l - a), Abs(r - a)) > .09f) continue;
                float lip = Min(a - up, .12f);
                if (lip < .025f) continue;
                float x = Low.X + i * Step, y = Low.Y + j * Step, away = Vector2.Distance(new(x, y), wish);
                if (away > radius || Vector3.DistanceSquared(new(x, y, a), joint) > length * length) continue;
                float cost = away / radius - lip * 9 + 1.2f * Abs(a - depth);
                if (cost >= best) continue;
                (best, ledge, at) = (cost, lip, new(x, y + .5f * Step, a));
            }
        return at;
    }
}
