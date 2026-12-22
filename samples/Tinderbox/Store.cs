using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>The powder store: four stone walls with a doorway and a timber roof, ready to come apart.</summary>
public static class Store
{
    public static readonly Vector3 Center = new(3.2f, 0, -2);
    public const float HalfWidth = 1.7f, HalfDepth = 1.5f, Height = 2.3f, Wall = .36f;

    public static readonly PhysicsBox Ground = PhysicsBox.FromBounds(new(-16, -1, -16), new(16, 0, 16));

    // Old mortar. It holds the walls up and little more.
    private static readonly StructureMaterial Stone = new(Density: 2.1f, Compression: 8_000, Tension: 300, Shear: 350, Toughness: 6);

    public static StructureDesign Design { get; } = Build();
    /// <summary>Pieces from this one on are roof timbers.</summary>
    public static int FirstTimber { get; private set; }

    private static StructureDesign Build()
    {
        var design = new StructureDesign().Ground(Ground);
        float w = Center.X - HalfWidth, e = Center.X + HalfWidth, n = Center.Z - HalfDepth, s = Center.Z + HalfDepth;
        void Stones(float x0, float y0, float z0, float x1, float y1, float z1, int count, uint seed) =>
            design.AddShattered(PhysicsBox.FromBounds(new(x0, y0, z0), new(x1, y1, z1)), count, seed, Stone);
        Stones(w, 0, n, e, Height, n + Wall, 12, 1);                                     // north
        Stones(w, 0, n + Wall, w + Wall, Height, s - Wall, 9, 2);                         // west
        Stones(e - Wall, 0, n + Wall, e, Height, s - Wall, 9, 3);                         // east
        Stones(w, 0, s - Wall, Center.X - .5f, Height, s, 6, 4);                          // south, on both sides of the door
        Stones(Center.X + .5f, 0, s - Wall, e, Height, s, 6, 5);
        FirstTimber = design.Pieces.Count;
        design.AddBlocks(PhysicsBox.FromBounds(new(w - .2f, Height, n - .2f), new(e + .2f, Height + .16f, s + .2f)), 7, 1, 2, StructureMaterial.Timber);
        return design;
    }
}
