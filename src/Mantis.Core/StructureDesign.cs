using System.Numerics;

namespace Mantis.Core;

/// <summary>
/// What a piece is made of. With world units as meters, density is in tonnes per cubic meter and the strengths
/// are in kilopascals, which matches the default <see cref="RigidShape.Density"/> of water. Toughness is the impact
/// momentum per area, in the same units, that breaks a sound bond.
/// </summary>
public readonly record struct StructureMaterial(float Density, float Compression, float Tension, float Shear, float Toughness)
{
    public static StructureMaterial Concrete { get; } = new(2.4f, 30_000, 3_000, 4_000, 25);
    public static StructureMaterial Masonry { get; } = new(1.9f, 8_000, 250, 400, 8);
    public static StructureMaterial Timber { get; } = new(.6f, 20_000, 15_000, 5_000, 20);
    public static StructureMaterial Steel { get; } = new(7.8f, 250_000, 250_000, 150_000, 300);

    internal bool Valid => new[] { Density, Compression, Tension, Shear, Toughness }.All(v => float.IsFinite(v) && v > 0);
}

/// <summary>One convex piece at its place in the intact structure. The hull is centered on its center of mass.</summary>
public sealed record StructurePiece(ConvexHull Hull, Vector3 Position, StructureMaterial Material);

/// <summary>
/// A connection between two pieces that touch, or between the ground and a piece. A is -1 for the ground. The
/// normal points from A to B.
/// </summary>
public readonly record struct StructureBond(int A, int B, Vector3 Point, Vector3 Normal, float Area);

/// <summary>
/// The intact plan of a structure: convex pieces and the ground they stand on. Pieces whose faces touch are
/// bonded over the shared area. Build it once and share it between a <see cref="Structure"/> and its saves.
/// </summary>
public sealed class StructureDesign
{
    private readonly List<StructurePiece> _pieces = [];
    private readonly List<PhysicsBox> _ground = [];
    private Seam[]? _seams;
    private StructureBond[]? _bonds;

    public IReadOnlyList<StructurePiece> Pieces => _pieces;

    public IReadOnlyList<StructureBond> Bonds =>
        _bonds ??= [.. Seams.Select(s => new StructureBond(s.A, s.B, s.Shape.Point, s.Shape.Normal, s.Shape.Area))];

    /// <summary>Add level geometry that carries the structure. Pieces bond to any face of it that they touch.</summary>
    public StructureDesign Ground(PhysicsBox box)
    {
        _ground.Add(box);
        Changed();
        return this;
    }

    /// <summary>Add an upright box as one piece. Returns its id.</summary>
    public int Add(PhysicsBox box, StructureMaterial material) => Add(ConvexHull.Box(box.HalfSize), box.Center, material);

    /// <summary>Add a convex piece. Returns its id. The position is that of the hull's origin.</summary>
    public int Add(ConvexHull hull, Vector3 position, StructureMaterial material)
    {
        ArgumentNullException.ThrowIfNull(hull);
        if (!Physics3D.Finite(position)) throw new ArgumentOutOfRangeException(nameof(position));
        if (!material.Valid) throw new ArgumentException("Every material property must be positive.", nameof(material));
        var center = hull.Centroid;
        if (center.Length() > 1e-6f) hull = hull.Moved(-center);
        else center = default;
        _pieces.Add(new(hull, position + center, material));
        Changed();
        return _pieces.Count - 1;
    }

    /// <summary>Add an upright box that is already divided into shards, which stay together until they are overloaded or hit.</summary>
    public Range AddShattered(PhysicsBox box, int pieces, uint seed, StructureMaterial material)
    {
        int first = _pieces.Count;
        foreach (var shard in Fracture.Shatter(box.HalfSize, pieces, seed)) Add(shard.Hull, box.Center + shard.Position, material);
        return first.._pieces.Count;
    }

    /// <summary>Add an upright box as a grid of equal blocks.</summary>
    public Range AddBlocks(PhysicsBox box, int x, int y, int z, StructureMaterial material)
    {
        if (x < 1 || y < 1 || z < 1) throw new ArgumentOutOfRangeException(nameof(x), "Use at least one block along each axis.");
        int first = _pieces.Count;
        Vector3 half = box.HalfSize / new Vector3(x, y, z);
        for (int j = 0; j < y; j++)
            for (int k = 0; k < z; k++)
                for (int i = 0; i < x; i++)
                    Add(new PhysicsBox(box.Min + half * new Vector3(2 * i + 1, 2 * j + 1, 2 * k + 1), half), material);
        return first.._pieces.Count;
    }

    // A bond with its section and the weaker of the two materials.
    internal readonly record struct Seam(int A, int B, Fracture.Joint Shape, float Compression, float Tension, float Shear, float Toughness);

    internal Seam[] Seams => _seams ??= FindSeams();

    private void Changed()
    {
        _seams = null;
        _bonds = null;
    }

    private Seam[] FindSeams()
    {
        var seams = new List<Seam>();
        var margin = new Vector3(Fracture.Touch);
        var bounds = _pieces.Select(p =>
        {
            Vector3 min = p.Hull.Vertices[0], max = min;
            foreach (var v in p.Hull.Vertices) (min, max) = (Vector3.Min(min, v), Vector3.Max(max, v));
            return (Min: min + p.Position - margin, Max: max + p.Position + margin);
        }).ToArray();
        static bool Apart(Vector3 minA, Vector3 maxA, Vector3 minB, Vector3 maxB) =>
            minA.X > maxB.X || minB.X > maxA.X || minA.Y > maxB.Y || minB.Y > maxA.Y || minA.Z > maxB.Z || minB.Z > maxA.Z;
        foreach (var ground in _ground)
        {
            var hull = ConvexHull.Box(ground.HalfSize);
            for (int b = 0; b < _pieces.Count; b++)
            {
                if (Apart(ground.Min, ground.Max, bounds[b].Min, bounds[b].Max)) continue;
                var m = _pieces[b].Material;
                if (Fracture.Seam(hull, ground.Center, _pieces[b].Hull, _pieces[b].Position) is { } shape)
                    seams.Add(new(-1, b, shape, m.Compression, m.Tension, m.Shear, m.Toughness));
            }
        }
        for (int a = 0; a < _pieces.Count; a++)
            for (int b = a + 1; b < _pieces.Count; b++)
            {
                if (Apart(bounds[a].Min, bounds[a].Max, bounds[b].Min, bounds[b].Max)) continue;
                if (Fracture.Seam(_pieces[a].Hull, _pieces[a].Position, _pieces[b].Hull, _pieces[b].Position) is not { } shape) continue;
                StructureMaterial m = _pieces[a].Material, n = _pieces[b].Material;
                seams.Add(new(a, b, shape, MathF.Min(m.Compression, n.Compression), MathF.Min(m.Tension, n.Tension),
                    MathF.Min(m.Shear, n.Shear), MathF.Min(m.Toughness, n.Toughness)));
            }
        return [.. seams];
    }

    // Identifies the design a save belongs to.
    internal ulong Signature()
    {
        ulong hash = 14695981039346656037;
        void Mix(float value) => hash = (hash ^ BitConverter.SingleToUInt32Bits(value)) * 1099511628211;
        foreach (var p in _pieces)
        {
            Mix(p.Position.X); Mix(p.Position.Y); Mix(p.Position.Z); Mix(p.Hull.Volume); Mix(p.Material.Density); Mix(p.Material.Tension);
        }
        foreach (var s in Seams)
        {
            Mix(s.A); Mix(s.B); Mix(s.Shape.Area);
        }
        return hash;
    }
}
