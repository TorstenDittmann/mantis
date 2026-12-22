using System.Numerics;
using Mantis.Core;

namespace MantisProject;

internal enum Look { Ashlar, Keystone, Wedge, Plinth, Oak, Bridge, Scale, Block, Iron, Weight, Roof, Belfry, Spire, Nave, Keg, Boulder, Link }
internal enum Banner { None, Red, Blue }

/// <summary>One thing in a level. Id indexes the rigid world. Size is the full extent, or the diameter of a round piece.</summary>
internal readonly record struct Piece(int Id, Look Look, Vector3 Size, Vector3 Home, Quaternion Turn, Banner Banner, bool Loose, bool Counts);

/// <summary>
/// A puzzle as rigid bodies. Red banners have to come down and blue ones have to stay up. No stone is glued to another.
/// </summary>
internal sealed partial class Level
{
    public static readonly Vector3 Pad = new(0, -500, 0);
    public readonly RigidWorld World = new();
    public readonly List<Piece> Pieces = [];
    /// <summary>Kegs that have not gone off yet.</summary>
    public readonly List<int> Kegs = [];
    /// <summary>Every rope segment, and the bodies that cut their ropes when a ball or a blast reaches them.</summary>
    public readonly List<int> Ropes = [];
    public readonly HashSet<int> Links = [];
    public readonly int Index;
    public string Name = "", Aim = "", Hint = "";
    public int Iron, Powder, Gold;
    /// <summary>The share of counted stones that has to fall in a level without red banners.</summary>
    public int Goal;
    public bool Bridge;
    /// <summary>Where the opening camera stands, what it looks at, and where the camera watches a shot from if not from there.</summary>
    public Vector3 Eye = new(-17, 5, 18), Focus = new(0, 4, -3);
    public Vector3? Stand;
    public int Counted { get; private set; }
    private readonly Dictionary<int, int> _pulleys = [];

    public Level(int index)
    {
        Index = index;
        // The gorge: its floor, the hillside, the gun's bluff and both cliffs.
        Solid(new(0, -1, 0), new(800, 2, 800));
        Solid(new(0, Viaduct.Hill / 2, Viaduct.Back - 40), new(400, Viaduct.Hill, 80));
        Solid(new(0, Viaduct.Bluff / 2, Viaduct.Front + 40), new(400, Viaduct.Bluff, 80));
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
            Solid(new(side * (Viaduct.End + Viaduct.Shoulder + 60), Viaduct.Road / 2, 0), new(120, Viaduct.Road, 120));
        Build(index);
        foreach (var piece in Pieces)
            if (piece.Counts) Counted++;
    }

    private int Solid(Vector3 center, Vector3 size) => World.Add(RigidMotion.Static, [RigidShape.Box(size / 2)], center, friction: .8f);

    /// <summary>Masonry or timber that never moves.</summary>
    private int Fixed(Look look, Vector3 center, Vector3 size)
    {
        int id = Solid(center, size);
        Pieces.Add(new(id, look, size, center, Quaternion.Identity, Banner.None, false, false));
        return id;
    }

    /// <summary>A loose box. Heavier materials get a higher density.</summary>
    private int Box(Look look, Vector3 center, Vector3 size, float density = 1, Banner banner = Banner.None, bool counts = false, Quaternion? turn = null) =>
        Add(look, [RigidShape.Box(size / 2, density: density)], center, size, turn ?? Quaternion.Identity, banner, counts);

    private int Add(Look look, ReadOnlySpan<RigidShape> shapes, Vector3 home, Vector3 size, Quaternion turn, Banner banner = Banner.None,
        bool counts = false, float friction = .7f)
    {
        int id = World.Add(RigidMotion.Dynamic, shapes, home, turn, friction);
        Pieces.Add(new(id, look, size, home, turn, banner, true, counts));
        return id;
    }

    private void Keg(float x, float z, float floor = 0)
    {
        int id = Add(Look.Keg, [RigidShape.Box(new(.4f, .6f, .4f))], new(x, floor + .6f, z), new(.8f, 1.2f, .8f), Quaternion.Identity, friction: .8f);
        Kegs.Add(id);
    }

    /// <summary>Courses of two blocks, each laid across the one below. It holds together better than a plain column.</summary>
    private void Tower(float x, float z, float width, int courses, float height, Banner banner, float floor = 0)
    {
        for (int i = 0; i < courses; i++)
            for (int half = -1; half <= 1; half += 2)
            {
                bool along = i % 2 == 0;
                var size = along ? new Vector3(width / 2, height, width) : new(width, height, width / 2);
                var offset = along ? new Vector3(half * width / 4, 0, 0) : new(0, 0, half * width / 4);
                Box(Look.Ashlar, new Vector3(x, floor + (i + .5f) * height, z) + offset, size);
            }
        Box(Look.Ashlar, new(x, floor + courses * height + .35f, z), new(width * .8f, .7f, width * .8f), banner: banner);
    }

    /// <summary>A small house of loose blocks. Its banner stands on the roof.</summary>
    private void Cottage(float x, float z)
    {
        for (int course = 0; course < 2; course++)
            for (int side = -1; side <= 1; side += 2)
                Box(Look.Ashlar, new(x + side * 1.25f, course * 1.1f + .55f, z), new(.7f, 1.1f, 2.6f), 2);
        Box(Look.Roof, new(x, 2.45f, z), new(3.7f, .5f, 3), .8f, Banner.Blue);
    }

    /// <summary>
    /// A rope of beads between two bodies. Any bead that is hit cuts it. A rope that runs through a pulley lets go of the
    /// pulley wherever it is cut.
    /// </summary>
    private void Rope(int a, int b, Vector3 from, Vector3 to, int beads, int pulley = -1)
    {
        int last = a;
        var at = from;
        for (int i = 1; i <= beads; i++)
        {
            var next = Vector3.Lerp(from, to, i / (beads + 1f));
            int bead = Add(Look.Link, [RigidShape.Sphere(.16f, density: 9)], next, new(.32f), Quaternion.Identity);
            Links.Add(bead);
            if (pulley >= 0) _pulleys[bead] = pulley;
            Ropes.Add(World.AddRope(last, bead, at, next));
            (last, at) = (bead, next);
        }
        Ropes.Add(World.AddRope(last, b, at, to));
    }

    /// <summary>A target sewn into a rope: a block that is easy to see and cuts the rope when it is hit.</summary>
    private int Pulley(int a, int b, Vector3 from, Vector3 at, Vector3 to, int beads)
    {
        int id = Box(Look.Block, at, new(1, 1, 1), .5f);
        Links.Add(id);
        Rope(a, id, from, at + Vector3.Normalize(from - at) * .5f, beads);
        Rope(id, b, at + Vector3.Normalize(to - at) * .5f, to, beads);
        return id;
    }

    public void Cut(int body)
    {
        if (_pulleys.TryGetValue(body, out int pulley)) Cut(pulley);
        foreach (int rope in Ropes)
        {
            var joint = World.Joint(rope);
            if (!joint.Broken && (joint.BodyA == body || joint.BodyB == body)) World.BreakJoint(rope);
        }
    }

    /// <summary>A banner is down when its stone has dropped or tipped over.</summary>
    public bool Fallen(in Piece piece)
    {
        var body = World[piece.Id];
        var up = Vector3.Transform(Vector3.UnitY, body.Orientation);
        return body.Position.Y < piece.Home.Y - 1 || up.Y < .6f
            || piece.Banner == Banner.Blue && Vector3.DistanceSquared(body.Position, piece.Home) > 1.4f;
    }

    public (int Left, int All) Count(Banner banner)
    {
        int left = 0, all = 0;
        foreach (var piece in Pieces)
            if (piece.Banner == banner)
            {
                all++;
                if (!Fallen(piece)) left++;
            }
        return (left, all);
    }

    public int Percent
    {
        get
        {
            int down = 0;
            foreach (var piece in Pieces)
                if (piece.Counts && World[piece.Id].CenterOfMass.Y < Viaduct.Line) down++;
            return Counted == 0 ? 0 : 100 * down / Counted;
        }
    }

    public bool Cleared => Goal > 0 ? Percent >= Goal : Count(Banner.Red).Left == 0;
}
