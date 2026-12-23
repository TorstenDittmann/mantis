using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>
/// A grid of square blocks with streets between and around them. Every junction has signals, and every street between two
/// blocks has a crossing at each end. Traffic keeps to the right.
/// </summary>
public sealed class City
{
    public const float LaneWidth = 3.2f, Pavement = 6, Notch = 2.4f, CrossingWidth = 3.4f, Limit = 11;
    public const float KerbHeight = .12f;
    private const int Second = 60;
    /// <summary>One street has the lights for half of the cycle: 16 s green, 3 s amber and 2 s of red for everyone.</summary>
    public const int Cycle = 42 * Second;

    public int Blocks { get; }
    public int Lanes { get; }
    public float Block { get; }
    /// <summary>Kerb to kerb.</summary>
    public float Street { get; }
    /// <summary>From the middle of a street to the middle of the next.</summary>
    public float Pitch => Block + Street;
    public RoadMap Map { get; } = new();
    /// <summary>Where people can walk: pavements, and crossings level with the road.</summary>
    public List<PhysicsBox> Floors { get; } = [];
    public List<PhysicsBox> Buildings { get; } = [];
    /// <summary>The ordinary lanes, for placing vehicles.</summary>
    public List<int> Roads { get; } = [];

    public City(int blocks, int lanes = 1, float block = 44)
    {
        (Blocks, Lanes, Block, Street) = (blocks, lanes, block, 2 * lanes * LaneWidth + .8f);
        Pave();
        Lay();
    }

    /// <summary>The middle of a junction. The city is centred on the origin.</summary>
    public Vector3 Junction(int x, int z) => new((x - Blocks / 2f) * Pitch, 0, (z - Blocks / 2f) * Pitch);
    public Vector3 Middle(int x, int z) => Junction(x, z) + new Vector3(Pitch / 2, 0, Pitch / 2);

    private void Pave()
    {
        float h = Block / 2, inner = h - Pavement;
        for (int x = 0; x < Blocks; x++)
            for (int z = 0; z < Blocks; z++)
            {
                var c = Middle(x, z);
                // Corners are cut out so that the kerb can bend there.
                Floor(c, -h + Notch, -h, h - Notch, -h + Notch);
                Floor(c, -h, -h + Notch, h, -inner);
                Floor(c, -h, inner, h, h - Notch);
                Floor(c, -h + Notch, h - Notch, h - Notch, h);
                Floor(c, -h, -inner, -inner, inner);
                Floor(c, inner, -inner, h, inner);
                Buildings.Add(PhysicsBox.FromBounds(c + new Vector3(-inner, -1, -inner), c + new Vector3(inner, 14, inner)));
            }

        void Floor(Vector3 c, float x0, float z0, float x1, float z1) =>
            Floors.Add(PhysicsBox.FromBounds(c + new Vector3(x0, -1, z0), c + new Vector3(x1, KerbHeight, z1)));
    }

    /// <summary>Whether the streets along Z have the lights in the first half of the cycle here.</summary>
    private static int Offset(int x, int z, bool alongZ) => ((x + z) * 7 * Second + (alongZ ? 0 : Cycle / 2)) % Cycle;
    public static RoadSignal Light(int x, int z, bool alongZ) => new(Cycle, Offset(x, z, alongZ), 16 * Second, 3 * Second);

    private void Lay()
    {
        // Lanes end where the kerb starts to bend. arrive[x, z, d, lane] leads to a junction in direction d, leave away from it.
        float edge = Street / 2 + Notch;
        var arrive = new Dictionary<(int, int, int, int), int>();
        var leave = new Dictionary<(int, int, int, int), int>();
        for (int x = 0; x <= Blocks; x++)
            for (int z = 0; z <= Blocks; z++)
                for (int d = 0; d < 4; d++)
                {
                    var way = Way(d);
                    int nx = x + (int)way.X, nz = z + (int)way.Z;
                    if (nx < 0 || nz < 0 || nx > Blocks || nz > Blocks) continue;
                    for (int lane = 0; lane < Lanes; lane++)
                    {
                        var side = Way(d + 1) * ((lane + .5f) * LaneWidth);
                        int id = Map.AddLane([Junction(x, z) + way * edge + side, Junction(nx, nz) - way * edge + side], Limit);
                        leave[(x, z, d, lane)] = arrive[(nx, nz, d, lane)] = id;
                        Roads.Add(id);
                    }
                }
        for (int x = 0; x <= Blocks; x++)
            for (int z = 0; z <= Blocks; z++)
                for (int d = 0; d < 4; d++)
                {
                    var light = Light(x, z, Way(d).Z != 0);
                    for (int lane = 0; lane < Lanes; lane++)
                    {
                        if (!arrive.TryGetValue((x, z, d, lane), out int from)) continue;
                        // The outer lane turns right, the inner one turns left and both go straight on.
                        if (leave.TryGetValue((x, z, d, lane), out int on)) Map.AddTurn(from, on, light, 1, weight: 3);
                        // At the edge of the city every lane takes what is left.
                        bool cross = leave.ContainsKey((x, z, d, 0)), l = leave.ContainsKey((x, z, (d + 3) % 4, 0)), r = leave.ContainsKey((x, z, (d + 1) % 4, 0));
                        if ((lane == Lanes - 1 || !cross && !l) && leave.TryGetValue((x, z, (d + 1) % 4, lane), out int right)) Map.AddTurn(from, right, light, 1);
                        if ((lane == 0 || !cross && !r) && leave.TryGetValue((x, z, (d + 3) % 4, lane), out int left)) Map.AddTurn(from, left, light);
                    }
                }
        // Crossings, just outside the bend of the kerb.
        float at = edge + .3f + CrossingWidth / 2, half = Street / 2;
        for (int x = 0; x <= Blocks; x++)
            for (int z = 0; z <= Blocks; z++)
                for (int d = 0; d < 4; d++)
                {
                    var way = Way(d);
                    int nx = x + (int)way.X, nz = z + (int)way.Z;
                    if (nx < 0 || nz < 0 || nx > Blocks || nz > Blocks) continue;
                    bool alongZ = way.Z != 0;
                    if ((alongZ ? x : z) is 0 || (alongZ ? x : z) == Blocks) continue; // Nothing on the other side.
                    Vector3 c = Junction(x, z) + way * at, side = Way(d + 1) * half;
                    // People walk with the parallel traffic. Whoever starts is across before the cars get amber.
                    Map.AddCrossing(c - side, c + side, CrossingWidth, new(Cycle, Offset(x, z, !alongZ), 8 * Second, 8 * Second));
                    var along = way * (CrossingWidth / 2);
                    Vector3 a = Vector3.Min(c - side - along, c + side - along), b = Vector3.Max(c - side + along, c + side + along);
                    a = Vector3.Min(a, b); b = Vector3.Max(b, Vector3.Max(c - side + along, c + side - along));
                    a = Vector3.Min(a, Vector3.Min(c - side + along, c + side - along));
                    Floors.Add(PhysicsBox.FromBounds(a with { Y = -1 }, b with { Y = 0 }));
                }
    }

    /// <summary>The four directions, each to the right of the one before: north (-Z), east, south and west.</summary>
    public static Vector3 Way(int d) => (d % 4) switch { 0 => new(0, 0, -1), 1 => new(1, 0, 0), 2 => new(0, 0, 1), _ => new(-1, 0, 0) };

    /// <summary>A random place on the pavement around a block.</summary>
    public Vector3 Place(Random random, int x, int z)
    {
        float h = Block / 2, along = (random.NextSingle() * 2 - 1) * (h - Pavement), depth = h - .8f - random.NextSingle() * (Pavement - 1.6f);
        var way = Way(random.Next(4));
        return Middle(x, z) + way * depth + new Vector3(way.Z, 0, way.X) * along + new Vector3(0, KerbHeight, 0);
    }
}
