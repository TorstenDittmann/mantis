using System.Numerics;
using Mantis.Core;

namespace MantisProject;

internal enum Part { Voussoir, Keystone, PierLong, PierWide, Column, Slab, Parapet, TowerBlock, Belfry, Spire, Keg }

/// <summary>One loose piece of masonry. Id indexes the rigid world.</summary>
internal readonly record struct Stone(int Id, Part Part, Vector3 Home, bool Counts);

/// <summary>
/// The gorge as rigid bodies. No stone is glued: the arches stand because their wedges press on each other, and each
/// pier stands because the arches on both sides push it equally. Take one arch away and its neighbor pushes the pier over.
/// </summary>
internal sealed class Viaduct
{
    public const int Spans = 4, Wedges = 9, Courses = 7;
    public const float Inner = 3, Outer = 3.9f, PierWidth = 2.4f, Depth = 2, Course = 1;
    public const float Pitch = 2 * Inner + PierWidth, Springing = Courses * Course, Deck = Springing + Outer;
    /// <summary>The hillside's foot, the bluff's edge and height, the gap between viaduct and cliffs, and the hill's height.</summary>
    public const float Back = -36, Front = 26.5f, Bluff = 6.4f, Shoulder = 5, Hill = 10;
    public const float SlabHeight = .45f, End = Spans * Pitch / 2, Road = Deck + SlabHeight;
    /// <summary>A stone that starts above this height and ends below it is down.</summary>
    public const float Line = Springing;
    public static readonly Vector3 Tower = new(4.4f, 1.2f, -10);
    public static readonly Vector3 WedgeCenter = new(0, (Inner + Outer) / 2, 0);

    public static readonly ConvexHull Wedge = MakeWedge();
    public static readonly ConvexHull SpireHull = ConvexHull.FromPoints(
        [new(-1, 0, -1), new(1, 0, -1), new(1, 0, 1), new(-1, 0, 1), new(0, 2.4f, 0)]);

    private static readonly Vector3 Vault = new(0, -500, 0);

    public readonly RigidWorld World = new();
    public readonly List<Stone> Stones = [];
    /// <summary>Kegs that have not gone off yet.</summary>
    public readonly List<int> Kegs = [];
    public readonly int[] KegIds = new int[3];
    public int Counted { get; private set; }
    public int BellId { get; private set; }
    private Vector3 _bell;
    private int _retired;

    public static float ArchX(int span) => (span - (Spans - 1) / 2f) * Pitch;
    public static float PierX(int pier) => (pier - (Spans - 2) / 2f) * Pitch;

    private static ConvexHull MakeWedge()
    {
        // The sector's straight-sided wedge, centered on the +Y axis and moved to its own origin.
        var (s, c) = Exact.SinCos(Math.PI / Wedges / 2);
        Span<Vector3> points = stackalloc Vector3[8];
        for (int i = 0; i < 8; i++)
        {
            float r = (i & 1) == 0 ? Inner : Outer, side = (i & 2) == 0 ? -1 : 1, z = (i & 4) == 0 ? -Depth / 2 : Depth / 2;
            points[i] = new Vector3(side * r * (float)s, r * (float)c, z) - WedgeCenter;
        }
        return ConvexHull.FromPoints(points);
    }

    public Viaduct()
    {
        // Gorge floor, the two cliffs that take the outer arches' thrust, and the floor that keeps spent shells.
        Fixed(new(0, -1, 0), new(400, 1, 400));
        // Hillside, gun bluff and both cliffs keep whatever a blast throws inside the gorge.
        Fixed(new(0, Hill / 2, Back - 40), new(200, Hill / 2, 40));
        Fixed(new(0, Bluff / 2, Front + 40), new(200, Bluff / 2, 40));
        Fixed(Vault - Vector3.UnitY, new(200, 1, 50));
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
        {
            Fixed(new(side * (End + Shoulder + 60), Road / 2, 0), new(60, Road / 2, 60));
            Fixed(new(side * (End + 5 - PierWidth / 2), Springing / 2, 0), new(5, Springing / 2, 3));
            Fixed(new(side * (End + 4.55f), (Springing + Deck) / 2, 0), new(5, (Deck - Springing) / 2, 3));
            // The road carries on from the last slab to the cliff top.
            Fixed(new(side * (End + 2.63f), Deck + SlabHeight / 2, 0), new(2.6f, SlabHeight / 2, Depth / 2 + .2f));
        }

        for (int pier = 0; pier < Spans - 1; pier++)
        {
            for (int course = 0; course < Courses; course++)
                for (int half = -1; half <= 1; half += 2)
                {
                    bool along = course % 2 == 0;
                    var size = along ? new Vector3(PierWidth / 2, Course, Depth) : new(PierWidth, Course, Depth / 2);
                    var offset = along ? new Vector3(half * PierWidth / 4, 0, 0) : new(0, 0, half * Depth / 4);
                    Box(along ? Part.PierWide : Part.PierLong, new Vector3(PierX(pier), (course + .5f) * Course, 0) + offset, size, false);
                }
            for (int i = 0; i < 3; i++)
                Box(Part.Column, new(PierX(pier), Springing + (i + .5f) * Outer / 3, 0), new(PierWidth - 1.9f, Outer / 3, Depth), true);
        }

        for (int span = 0; span < Spans; span++)
        {
            for (int i = 0; i < Wedges; i++)
            {
                double angle = (i - (Wedges - 1) / 2) * Math.PI / Wedges;
                var (s, c) = Exact.SinCos(angle);
                float r = WedgeCenter.Y;
                var home = new Vector3(ArchX(span) - r * (float)s, Springing + r * (float)c, 0);
                Add(i == Wedges / 2 ? Part.Keystone : Part.Voussoir, [RigidShape.Convex(Wedge)], home, Exact.Roll(angle), true);
            }
            for (int half = -1; half <= 1; half += 2)
            {
                float x = ArchX(span) + half * Pitch / 4;
                Box(Part.Slab, new(x, Deck + SlabHeight / 2, 0), new(Pitch / 2 - .01f, SlabHeight, Depth + .4f), true);
                for (int i = -1; i <= 1; i++)
                    for (int side = -1; side <= 1; side += 2)
                        Box(Part.Parapet, new(x + i * Pitch / 6, Deck + SlabHeight + .35f, side * (Depth / 2 + .02f)),
                            new(Pitch / 6 - .04f, .7f, .34f), true);
            }
        }

        // The chapel stands behind the third arch, so a shot that misses the ring flies on towards it.
        Fixed(Tower + new Vector3(1.6f, -Tower.Y / 2, -1), new(5, Tower.Y / 2, 3.6f));
        Fixed(Tower + new Vector3(3.6f, 1.5f, -.6f), new(2.5f, 1.5f, 1.6f));
        for (int i = 0; i < 4; i++)
            Box(Part.TowerBlock, Tower + new Vector3(0, (i + .5f) * 1.25f, 0), new(1.8f, 1.25f, 1.8f), false);
        List<RigidShape> frame = [RigidShape.Box(new(.95f, .12f, .95f), new(0, 1.32f, 0))];
        for (int i = 0; i < 4; i++)
            frame.Add(RigidShape.Box(new(.16f, .6f, .16f), new((i & 1) == 0 ? -.7f : .7f, .6f, (i & 2) == 0 ? -.7f : .7f)));
        _bell = Tower + new Vector3(0, 5, 0);
        BellId = Add(Part.Belfry, [.. frame], _bell, Quaternion.Identity, false);
        Add(Part.Spire, [RigidShape.Convex(SpireHull)], _bell + new Vector3(0, 1.44f, 0), Quaternion.Identity, false);

        // The demolition crew before you left three kegs against the second pier.
        for (int i = 0; i < KegIds.Length; i++)
        {
            var at = new Vector3(PierX(1) + (i - 1) * .85f, .5f, Depth / 2 + .5f);
            Kegs.Add(KegIds[i] = World.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.32f, .5f, .32f))], at, friction: .8f));
        }
    }

    private void Fixed(Vector3 center, Vector3 half) => World.Add(RigidMotion.Static, [RigidShape.Box(half)], center, friction: .8f);

    private int Box(Part part, Vector3 center, Vector3 size, bool counts) =>
        Add(part, [RigidShape.Box(size / 2)], center, Quaternion.Identity, counts);

    private int Add(Part part, ReadOnlySpan<RigidShape> shapes, Vector3 home, Quaternion turn, bool counts)
    {
        int id = World.Add(RigidMotion.Dynamic, shapes, home, turn, friction: .7f);
        Stones.Add(new(id, part, home, counts));
        if (counts) Counted++;
        return id;
    }

    /// <summary>The solver has no removal, so spent powder leaves for a shelf far below the gorge.</summary>
    public void Retire(int id)
    {
        World.SetVelocity(id, default);
        World.SetPose(id, Vault + new Vector3(_retired++ * 3 - 150, 1, 0), Quaternion.Identity);
    }

    public int Down()
    {
        int down = 0;
        foreach (var stone in Stones)
            if (stone.Counts && World[stone.Id].CenterOfMass.Y < Line) down++;
        return down;
    }

    public bool BellFallen => Vector3.DistanceSquared(World[BellId].Position, _bell) > 1.2f;
}
