using System.Numerics;

namespace Mantis.Rendering;

/// <summary>A sway of one place on a ribbon: <c>Reach * sin(Phase + angle)</c>, with the angle of the draw.</summary>
public readonly record struct HairWave(Vector3 Reach, float Phase);

/// <summary>One place along a ribbon, in the space of the guides.</summary>
/// <param name="Offset">From the guide's point to the middle of the ribbon.</param>
/// <param name="Side">Unit direction across the ribbon.</param>
/// <param name="HalfWidth">Distance from the middle to each edge.</param>
/// <param name="UV">Texture coordinates of both edges.</param>
public readonly record struct RibbonPoint(Vector3 Offset, Vector3 Side, float HalfWidth, Vector2 UV)
{
    /// <summary>Moves with the first angle passed to <see cref="HairRibbons.Pose"/>.</summary>
    public HairWave First { get; init; }
    /// <summary>Moves with the second angle.</summary>
    public HairWave Second { get; init; }
}

/// <summary>
/// Flat ribbons of hair around guides that the game simulates itself. The graphics card builds every vertex from the points
/// of the guides, so a draw uploads 16 bytes for each point however many ribbons follow it. For hair that
/// <see cref="Mantis.Core.Hair"/> simulates, use <see cref="HairMesh"/>. See docs/hair-fur-skin.md#draw-your-own-guides.
/// </summary>
public sealed class HairRibbons
{
    // Rows of the palette before the guide points: the placement and the two angles.
    private const int Head = 2;

    private readonly Vertex[] _bind;
    private readonly SkinWeights[] _follow;
    private readonly GpuSkin _skin;
    private readonly float _reach;
    private Mesh? _expanded;
    private ulong _expandedRevision;

    /// <param name="guides">Number of guides.</param>
    /// <param name="points">Points along each guide, at least two.</param>
    /// <param name="ribbons">Ribbons around each guide.</param>
    /// <param name="material">Shades the ribbons. Let V run along them if it has <see cref="PbrMaterial.Hair"/>.</param>
    /// <param name="shape">The place of a ribbon at one point, from the guide, the ribbon around it and the point.</param>
    /// <param name="shading">
    /// A prepared surface to draw the ribbons with instead of <paramref name="material"/>. Its function reads the direction of
    /// the hair in the world from the vertex color.
    /// </param>
    public HairRibbons(int guides, int points, int ribbons, PbrMaterial material, Func<int, int, int, RibbonPoint> shape, ShaderMaterial? shading = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(guides, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(points, 2);
        ArgumentOutOfRangeException.ThrowIfLessThan(ribbons, 1);
        ArgumentNullException.ThrowIfNull(shape);
        Points = checked(guides * points);
        _bind = new Vertex[checked(Points * ribbons * 2)];
        _follow = new SkinWeights[_bind.Length];
        var indices = new uint[checked(guides * ribbons * (points - 1) * 6)];
        int at = 0, index = 0;
        for (int g = 0; g < guides; g++)
            for (int r = 0; r < ribbons; r++)
                for (int p = 0; p < points; p++, at += 2)
                {
                    var place = shape(g, r, p);
                    int knot = g * points + p;
                    // The second wave takes the place of the joint weights.
                    var follow = new SkinWeights(knot, p > 0 ? knot - 1 : knot, p < points - 1 ? knot + 1 : knot, 0, Packed(place.Second));
                    for (int edge = 0; edge < 2; edge++)
                    {
                        var offset = place.Offset + place.Side * (edge == 0 ? -place.HalfWidth : place.HalfWidth);
                        _bind[at + edge] = new(offset, place.Side, Packed(place.First), place.UV);
                        _follow[at + edge] = follow;
                        float reach = offset.Length() + place.First.Reach.Length() + place.Second.Reach.Length();
                        if (!float.IsFinite(reach + place.Side.LengthSquared() + place.First.Phase + place.Second.Phase + place.UV.X + place.UV.Y))
                            throw new ArgumentException("Expected finite ribbons.", nameof(shape));
                        _reach = MathF.Max(_reach, reach);
                    }
                    if (p == points - 1) continue;
                    uint a = (uint)at, b = a + 2;
                    foreach (uint corner in (ReadOnlySpan<uint>)[a, a + 1, b, b, a + 1, b + 1]) indices[index++] = corner;
                }
        var bind = new Mesh(_bind, indices);
        _skin = new(this, bind.VertexStore, GeometryStore<SkinWeights>.Of(_follow), Head + (Points + 3) / 4);
        Mesh = shading != null ? new(bind.VertexStore, bind.IndexStore) { Shading = shading, Skin = _skin }
            : new(bind.VertexStore, bind.IndexStore) { Material = material, Skin = _skin };
        Pose(new Vector3[Points], Matrix4x4.Identity);
    }

    /// <summary>Points of all guides.</summary>
    public int Points { get; }
    /// <summary>The ribbons as <see cref="Pose"/> last left them, in world space. The renderer builds them.</summary>
    public Mesh Mesh { get; }
    /// <summary>Bytes that one changed pose uploads.</summary>
    public int PoseBytes => _skin.Palette.Length * 64;

    /// <summary>Move the ribbons to the guides.</summary>
    /// <param name="points">Every point of the first guide from its root on, then those of the next one.</param>
    /// <param name="placement">From the space of the guides to the world. It may turn, shift and scale evenly.</param>
    /// <param name="first">Angle of the first wave in radians.</param>
    /// <param name="second">Angle of the second wave in radians.</param>
    public void Pose(ReadOnlySpan<Vector3> points, Matrix4x4 placement, float first = 0, float second = 0)
    {
        if (points.Length != Points) throw new ArgumentException($"Expected {Points} points.", nameof(points));
        if (!SkinnedModel.Finite(placement) || !float.IsFinite(first + second)) throw new ArgumentException("Expected a finite pose.", nameof(placement));
        var min = new Vector3(float.PositiveInfinity);
        var max = new Vector3(float.NegativeInfinity);
        foreach (ref readonly var point in points)
        {
            var at = Vector3.Transform(point, placement);
            if (!SkinnedModel.Finite(at)) throw new ArgumentException("Expected finite points.", nameof(points));
            min = Vector3.Min(min, at);
            max = Vector3.Max(max, at);
        }
        var palette = _skin.Palette;
        bool changed = _skin.Revision == 0 || palette[0] != placement;
        palette[0] = placement;
        // Sines of large angles lose their precision on a graphics card. A material would tint the hair with its direction.
        var angles = new Vector4(Wrapped(first), Wrapped(second), Mesh.Shading != null ? 1 : 0, 0);
        changed |= palette[1].GetRow(0) != angles;
        palette[1] = default(Matrix4x4).WithRow(0, angles);
        var rows = System.Runtime.InteropServices.MemoryMarshal.Cast<Matrix4x4, Vector4>(palette.AsSpan(Head));
        for (int i = 0; i < points.Length; i++)
        {
            var row = new Vector4(points[i], 1);
            changed |= rows[i] != row;
            rows[i] = row;
        }
        if (!changed) return;
        float scale = MathF.Sqrt(MathF.Max(placement.GetRow(0).AsVector3().LengthSquared(),
            MathF.Max(placement.GetRow(1).AsVector3().LengthSquared(), placement.GetRow(2).AsVector3().LengthSquared())));
        var room = new Vector3(_reach * scale);
        (_skin.Min, _skin.Max) = (min - room, max + room);
        _skin.Revision++;
    }

    /// <summary>
    /// The same ribbons built on the CPU, to compare pictures with. A renderer uploads all vertices of this mesh after each change.
    /// </summary>
    public Mesh Expand()
    {
        var vertices = _skin.Deformed();
        _expanded ??= Mesh.Shading != null ? new(vertices, Mesh.Indices) { Shading = Mesh.Shading }
            : new(vertices, Mesh.Indices) { Material = Mesh.Material };
        if (_expandedRevision != _skin.Revision) _expanded.MarkVerticesChanged();
        _expandedRevision = _skin.Revision;
        return _expanded;
    }

    // The CPU reference of ribbons.comp.wgsl, step for step.
    internal void Deform(ReadOnlySpan<Matrix4x4> palette, Span<Vertex> output)
    {
        var placement = palette[0];
        var angles = palette[1].GetRow(0);
        var points = System.Runtime.InteropServices.MemoryMarshal.Cast<Matrix4x4, Vector4>(palette[Head..]);
        for (int i = 0; i < output.Length; i++)
        {
            ref readonly var v = ref _bind[i];
            ref readonly var f = ref _follow[i];
            var position = points[f.A].AsVector3() + v.Position
                + v.Color.AsVector3() * MathF.Sin(v.Color.W + angles.X)
                + f.Weights.AsVector3() * MathF.Sin(f.Weights.W + angles.Y);
            // The small terms give hair without a length or a side a direction too.
            var along = Vector3.Normalize(points[f.C].AsVector3() - points[f.B].AsVector3() + new Vector3(0, 1e-5f, 0));
            var normal = Vector3.Normalize(Vector3.Cross(v.Normal, along) + new Vector3(0, 1e-7f, 0));
            output[i] = new(Vector3.Transform(position, placement), Vector3.Normalize(Vector3.TransformNormal(normal, placement)),
                angles.Z != 0 ? new(Vector3.Normalize(Vector3.TransformNormal(along, placement)), 1) : Vector4.One, v.UV);
        }
    }

    private static Vector4 Packed(HairWave wave) => new(wave.Reach, Wrapped(wave.Phase));
    private static float Wrapped(float angle) => MathF.IEEERemainder(angle, MathF.Tau);
}
