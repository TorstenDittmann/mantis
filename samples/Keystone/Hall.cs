using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>The stone hall over the northern passage: a slab roof on six pillars that are already cracked into shards.</summary>
public static class Hall
{
    public const float West = -3.2f, East = 3.2f, North = -5.2f, South = -1.2f, Height = 2.8f, Roof = .35f;

    public static readonly PhysicsBox Ground = PhysicsBox.FromBounds(new(-10, -1, -7), new(10, 0, 7));

    /// <summary>The air that nobody may enter while a charge burns or stones fall.</summary>
    public static readonly PhysicsBox Danger = PhysicsBox.FromBounds(new(West - 2.6f, 0, North - 1), new(East + 2.6f, 2, South + 1));

    // Cut stone, bound well enough to span between the pillars but not across a missing one.
    private static readonly StructureMaterial Stone = new(Density: 2.2f, Compression: 12_000, Tension: 900, Shear: 900, Toughness: 10);

    public static StructureDesign Design { get; } = Build();

    /// <summary>The middle of each pillar, first the northern row from west to east, then the southern row.</summary>
    public static Vector3 Pillar(int index) => new(-2.8f + index % 3 * 2.8f, Height / 2, index < 3 ? North + .35f : South - .35f);

    private static StructureDesign Build()
    {
        var design = new StructureDesign().Ground(Ground);
        for (int i = 0; i < 6; i++)
        {
            var c = Pillar(i);
            design.AddShattered(PhysicsBox.FromBounds(new(c.X - .28f, 0, c.Z - .28f), new(c.X + .28f, Height, c.Z + .28f)), 6, (uint)(i + 1), Stone);
        }
        design.AddBlocks(PhysicsBox.FromBounds(new(West, Height, North), new(East, Height + Roof, South)), 8, 1, 5, Stone);
        // A parapet along both sides adds weight over the pillars.
        design.AddBlocks(PhysicsBox.FromBounds(new(West, Height + Roof, North), new(East, Height + Roof + .3f, North + .4f)), 8, 1, 1, Stone);
        design.AddBlocks(PhysicsBox.FromBounds(new(West, Height + Roof, South - .4f), new(East, Height + Roof + .3f, South)), 8, 1, 1, Stone);
        return design;
    }
}
