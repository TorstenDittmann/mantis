using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>Which of the view's materials a part of a model wears.</summary>
internal enum Coat { Craft, Trunk, Crown, Flag, OldTrunk, OldCrown }

/// <summary>A handful of stones, tiles or leaves that comes off a building together.</summary>
internal sealed class Chunk
{
    public required Vector3 Center { get; init; }
    public required Vector3 Half { get; init; }
    public required bool Leaves { get; init; }
    /// <summary>Indices into the model's vertices, one list for each coat.</summary>
    public required (int Skin, uint[] Indices)[] Faces { get; init; }
    public float Low => Center.Y - Half.Y;
    public float High => Center.Y + Half.Y;
}

/// <summary>
/// A model taken apart along the stones, beams and tiles it was built from. Neighbors go together, so an edge that breaks
/// is as uneven as the work was.
/// </summary>
internal sealed class Rubble
{
    private const int Most = 54;
    public required (Coat Coat, Vertex[] Vertices)[] Skins { get; init; }
    public required Chunk[] Chunks { get; init; }
    /// <summary>For each chunk the ones that touch it, and whether they lie below, beside or above it.</summary>
    public required (int Other, int Side)[][] Touching { get; init; }

    /// <summary>How far each chunk is from the ground while everything stands.</summary>
    public required float[] Rest { get; init; }

    private const float Never = 99;
    private static readonly Dictionary<(Kind?, int), Rubble> Known = [];

    /// <summary>
    /// The way down to the ground from every chunk. Through what lies below it costs little, sideways more, and hanging
    /// from above the most.
    /// </summary>
    public float[] Reach(Func<int, bool> stands) => Reach(Chunks, Touching, stands);

    private static float[] Reach(Chunk[] chunks, IReadOnlyList<IReadOnlyList<(int Other, int Side)>> touching, Func<int, bool> stands)
    {
        var reach = new float[chunks.Length];
        for (int i = 0; i < reach.Length; i++) reach[i] = stands(i) && chunks[i].Low < .3f ? 0 : Never;
        for (bool more = true; more;)
        {
            more = false;
            for (int i = 0; i < reach.Length; i++)
            {
                if (!stands(i)) continue;
                foreach (var (other, side) in touching[i])
                {
                    float far = reach[other] + (side < 0 ? .12f : side == 0 ? 1 : 1.4f);
                    if (!stands(other) || far >= reach[i] - .001f) continue;
                    reach[i] = far;
                    more = true;
                }
            }
        }
        return reach;
    }

    /// <summary>The parts of a piece, or of the old tree (0), its seat (1) or the bridge (2) without a kind.</summary>
    public static Rubble Of(Kind? kind, int which)
    {
        var key = (kind, kind is null ? which : kind == Kind.House ? which % 3 : 0);
        if (Known.TryGetValue(key, out var known)) return known;
        (Coat, Craft)[] models = kind switch
        {
            Kind.House => [(Coat.Craft, Models.House(key.Item2))],
            Kind.Field => [(Coat.Craft, Models.Field())],
            Kind.Tree => [(Coat.Trunk, Models.PipalTrunk()), (Coat.Crown, Models.PipalCrown())],
            Kind.Tap => [(Coat.Craft, Models.Tap())],
            Kind.Stall => [(Coat.Craft, Models.Stall())],
            Kind.Shed => [(Coat.Craft, Models.Shed())],
            Kind.Stupa => [(Coat.Craft, Models.Stupa()), (Coat.Flag, Models.StupaFlags())],
            Kind.Pagoda => [(Coat.Craft, Models.Pagoda())],
            _ => which switch
            {
                0 => [(Coat.OldTrunk, Models.OldTrunk()), (Coat.OldCrown, Models.OldCrown())],
                1 => [(Coat.Craft, Models.Chautari())],
                _ => [(Coat.Craft, Models.Bridge())]
            }
        };
        return Known[key] = Break(models);
    }

    private static Rubble Break((Coat Coat, Craft Craft)[] models)
    {
        List<(int Skin, bool Leaves, Vector3 Middle, List<uint> Indices)> parts = [];
        var skins = new (Coat, Vertex[])[models.Length];
        for (int skin = 0; skin < models.Length; skin++)
        {
            var (vertices, indices) = models[skin].Craft.Raw();
            skins[skin] = (models[skin].Coat, vertices);
            bool leaves = models[skin].Coat is Coat.Crown or Coat.OldCrown;
            // Every stone has its own random number. What is larger than a stone comes apart face by face.
            foreach (var part in Enumerable.Range(0, indices.Length / 3).GroupBy(t => vertices[indices[3 * t]].UV))
            {
                Vector3 low = new(float.PositiveInfinity), high = -low;
                foreach (int t in part)
                    for (int k = 0; k < 3; k++) (low, high) = (Vector3.Min(low, vertices[indices[3 * t + k]].Position), Vector3.Max(high, vertices[indices[3 * t + k]].Position));
                if (leaves || (high - low).Length() < 2.6f) parts.Add((skin, leaves, (low + high) / 2, [.. part.SelectMany(t => new[] { indices[3 * t], indices[3 * t + 1], indices[3 * t + 2] })]));
                else
                    foreach (int t in part)
                    {
                        var (a, b, c) = (indices[3 * t], indices[3 * t + 1], indices[3 * t + 2]);
                        parts.Add((skin, leaves, (vertices[a].Position + vertices[b].Position + vertices[c].Position) / 3, [a, b, c]));
                    }
            }
        }
        // Rows of cells, each row shifted against the one below like bricks. Grow them until there are few enough.
        IGrouping<(bool, int, int, int), (int Skin, bool Leaves, Vector3 Middle, List<uint> Indices)>[] cells;
        for (float cell = .85f; ; cell *= 1.12f)
        {
            cells = [.. parts.GroupBy(p =>
            {
                float size = p.Leaves ? cell * 1.5f : cell;
                int row = (int)Floor(p.Middle.Y / (size * .85f) + .02f);
                float shift = (row & 1) * .5f + .25f;
                return (p.Leaves, (int)Floor(p.Middle.X / size + shift), row, (int)Floor(p.Middle.Z / size + shift));
            })];
            if (cells.Length <= Most) break;
        }
        var chunks = cells.Select(c =>
        {
            Vector3 low = new(float.PositiveInfinity), high = -low;
            foreach (var part in c)
                foreach (uint i in part.Indices) (low, high) = (Vector3.Min(low, skins[part.Skin].Item2[i].Position), Vector3.Max(high, skins[part.Skin].Item2[i].Position));
            return new Chunk
            {
                Center = (low + high) / 2, Half = (high - low) / 2, Leaves = c.Key.Item1,
                Faces = [.. c.GroupBy(p => p.Skin).Select(g => (g.Key, g.SelectMany(p => p.Indices).ToArray()))]
            };
        }).ToArray();
        var touching = new List<(int, int)>[chunks.Length];
        for (int i = 0; i < chunks.Length; i++)
        {
            var a = chunks[i];
            List<(int, int)> near = [];
            for (int j = 0; j < chunks.Length; j++)
            {
                var b = chunks[j];
                var gap = Vector3.Abs(a.Center - b.Center) - a.Half - b.Half;
                if (i == j || Max(gap.X, Max(gap.Y, gap.Z)) > .06f) continue;
                float up = b.Center.Y - a.Center.Y;
                near.Add((j, up < -.3f ? -1 : up > .3f ? 1 : 0));
            }
            touching[i] = near;
        }
        // A pot on a wall or a leaf in the air holds on to whatever is nearest.
        while (true)
        {
            var reach = Reach(chunks, touching, _ => true);
            (float Gap, int From, int To) best = (float.PositiveInfinity, -1, -1);
            for (int i = 0; i < chunks.Length; i++)
                for (int j = 0; j < chunks.Length && reach[i] >= Never; j++)
                {
                    if (reach[j] >= Never) continue;
                    float gap = Vector3.Max(Vector3.Abs(chunks[i].Center - chunks[j].Center) - chunks[i].Half - chunks[j].Half, Vector3.Zero).Length();
                    if (gap < best.Gap) best = (gap, i, j);
                }
            if (best.From < 0) break;
            touching[best.From].Add((best.To, 0));
            touching[best.To].Add((best.From, 0));
        }
        return new() { Skins = skins, Chunks = chunks, Touching = [.. touching.Select(t => t.ToArray())], Rest = Reach(chunks, touching, _ => true) };
    }
}

internal enum Hold { Stands, Loose, Rests, Gone }

/// <summary>One building, tree or bridge while somebody shoots at it.</summary>
internal sealed class Wreck
{
    public sealed class Bit
    {
        public Hold Hold;
        public int Body = -1, Since, Hits;
        public Vector3 At, LastAt;
        public Quaternion Turn = Quaternion.Identity, LastTurn = Quaternion.Identity;
        /// <summary>The tick at which it lets go, once nothing holds it.</summary>
        public int Drops = int.MaxValue;
    }

    public required Rubble Rubble { get; init; }
    public required Bit[] Bits { get; init; }
    public required Piece? Piece { get; init; }
    public required int Which { get; init; }
    public required Vector3 Foot { get; init; }
    public required float Angle { get; init; }
    public Matrix4x4 Stand { get; private init; }
    public Matrix4x4 Back { get; private init; }
    public Quaternion Turn { get; private init; }
    /// <summary>A sphere around everything that can break.</summary>
    public Vector3 Middle { get; private init; }
    public float Radius { get; private init; }
    /// <summary>Changes whenever something comes off or comes to rest.</summary>
    public int Version;
    public int Standing;
    public int Breakable { get; private init; }
    public float Share => Standing / (float)Math.Max(1, Breakable);
    public bool Down;
    public bool Building => Piece is { Kind: not Kind.Field and not Kind.Tree };

    public static Wreck Of(Piece? piece, int which, Vector3 foot, float angle)
    {
        var rubble = Rubble.Of(piece?.Kind, which);
        var stand = Matrix4x4.CreateRotationY(angle) * Matrix4x4.CreateTranslation(foot);
        Matrix4x4.Invert(stand, out var back);
        Vector3 low = new(float.PositiveInfinity), high = -low;
        int breakable = 0;
        foreach (var c in rubble.Chunks)
        {
            if (Firm(c)) continue;
            breakable++;
            (low, high) = (Vector3.Min(low, c.Center - c.Half), Vector3.Max(high, c.Center + c.Half));
        }
        return new()
        {
            Rubble = rubble, Bits = [.. rubble.Chunks.Select(_ => new Bit())], Piece = piece, Which = which, Foot = foot, Angle = angle, Stand = stand, Back = back,
            Turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, angle), Middle = Vector3.Transform((low + high) / 2, stand), Radius = (high - low).Length() / 2, Breakable = breakable, Standing = breakable
        };
    }

    /// <summary>What lies in the ground stays there.</summary>
    public static bool Firm(Chunk c) => c.High < .12f;

    /// <summary>What has lost its way down to the ground, or has to take one that is much longer than before.</summary>
    public List<int> Unheld()
    {
        int walls = 0, left = 0;
        for (int i = 0; i < Bits.Length; i++)
        {
            var c = Rubble.Chunks[i];
            if (Firm(c) || c.Low >= .3f || c.High < .5f) continue;
            walls++;
            if (Bits[i].Hold == Hold.Stands) left++;
        }
        // With most of its lowest row gone, nothing carries the rest.
        bool sinks = walls > 0 && left < walls * .5f;
        var reach = Rubble.Reach(i => Bits[i].Hold == Hold.Stands);
        List<int> unheld = [];
        for (int i = 0; i < Bits.Length; i++)
            if (Bits[i].Hold == Hold.Stands && !Firm(Rubble.Chunks[i]) && (reach[i] > Rubble.Rest[i] + 1.3f || sinks && Rubble.Chunks[i].Low >= .3f)) unheld.Add(i);
        return unheld;
    }
}
