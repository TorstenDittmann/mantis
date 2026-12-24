using System.Numerics;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>
/// The drawn side of <see cref="Hair"/>: thousands of strands that follow its guides. Each strand moves with the two guides
/// it lies closest to. The graphics card bends the strands, so a head costs the CPU only its guides. Create one for each
/// character on screen with <see cref="Copy"/>, which shares the strands. See docs/hair-fur-skin.md.
/// </summary>
public sealed class HairMesh
{
    private static readonly Instance[] Placed = [new(Matrix4x4.Identity, Vector4.One)];

    private readonly SkinnedModel _model;
    private readonly SkinPose _pose;
    private readonly Bone[] _bones;

    /// <param name="design">The guides, for example from <see cref="HairStrands.Guides"/>.</param>
    /// <param name="strands">All hairs in the space of the head, with roots near those of the guides.</param>
    /// <param name="material">Shades the hair. Its <see cref="PbrMaterial.Hair"/> defaults to <see cref="HairShading"/>.</param>
    /// <param name="keep">Share of the strands to build, as in <see cref="HairStrands.Build"/>.</param>
    /// <param name="segments">Pieces along a strand, or 0 for one between each two points.</param>
    /// <param name="sides">Sides of a tube, from 3.</param>
    /// <param name="shading">A prepared surface to draw the hair with instead of <paramref name="material"/>.</param>
    public HairMesh(HairDesign design, IReadOnlyList<HairStrand> strands, PbrMaterial material, float keep = 1, int segments = 0, int sides = 3, ShaderMaterial? shading = null)
    {
        ArgumentNullException.ThrowIfNull(design);
        Design = design;
        var rings = new List<(int Strand, float Along)>();
        var mesh = HairStrands.Build(strands, material, keep, segments, sides, rings);
        if (rings.Count == 0) throw new ArgumentException("Expected at least one strand.", nameof(strands));
        if (shading != null) mesh = new(mesh.Vertices, mesh.Indices) { Shading = shading };

        // One bone for each piece of a guide. It takes the piece from its place at rest to where it is now.
        var points = design.Points;
        var bones = new List<Bone>();
        var rest = new List<Matrix4x4>();
        for (int g = 0; g < design.Guides; g++)
            for (int k = 0; k + 1 < design.Guide(g).Length; k++)
            {
                var start = points[design.First(g) + k];
                bones.Add(new("hair", -1, start, Quaternion.Identity, Vector3.One));
                rest.Add(Matrix4x4.CreateTranslation(-start));
            }

        var weights = new SkinWeights[mesh.VertexCount];
        var near = new (int Guide, float Off)[3];
        float share = 0;
        for (int r = 0, last = -1; r < rings.Count; r++)
        {
            var (index, along) = rings[r];
            var strand = strands[index].Points;
            if (index != last)
            {
                Nearest(design, strand, near);
                share = Share(near);
                last = index;
            }
            float down = Down(strand, along);
            var (a, b, blend) = Piece(design, near[0].Guide, down);
            var (c, d, other) = Piece(design, near[1].Guide, down);
            var w = new SkinWeights(a, b, c, d, new((1 - share) * (1 - blend), (1 - share) * blend, share * (1 - other), share * other));
            for (int s = 0; s < sides; s++) weights[r * sides + s] = w;
        }
        _bones = [.. bones];
        _model = new(mesh, _bones, [.. Enumerable.Range(0, _bones.Length)], [.. rest], weights, []);
        _pose = _model.CreatePose(SkinningMode.Gpu);
    }

    private HairMesh(HairMesh other)
    {
        (Design, _model, _bones) = (other.Design, other._model, (Bone[])other._bones.Clone());
        _pose = _model.CreatePose(SkinningMode.Gpu);
    }

    /// <summary>The guides for <see cref="Hair"/>.</summary>
    public HairDesign Design { get; }
    /// <summary>The mesh in world space, as <see cref="Draw"/> last left it.</summary>
    public Mesh Mesh => _pose.Mesh;
    /// <summary>
    /// The same hair at rest, in the space of the head. Draw it with the head's placement when the hair does not simulate.
    /// </summary>
    public Mesh Rest => _model.Mesh;

    /// <summary>The same hair for another character.</summary>
    public HairMesh Copy() => new(this);

    /// <summary>Move the strands to the hair between the previous tick (blend 0) and the current one (1), and return their draw.</summary>
    public Batch Draw(Hair hair, float blend = 1)
    {
        ArgumentNullException.ThrowIfNull(hair);
        if (hair.Design != Design) throw new ArgumentException("Expected hair of this mesh's design.", nameof(hair));
        int bone = 0;
        for (int g = 0; g < Design.Guides; g++)
        {
            int first = Design.First(g), length = Design.Guide(g).Length;
            var (turn, from, before) = (hair.Turn(g, blend), hair.At(first, blend), Vector3.Zero);
            for (int k = 1; k < length; k++)
            {
                var to = hair.At(first + k, blend);
                var way = RigidMath.Normalize(to - from);
                // The first piece turns with the skin, and each one after it bends from the one before without a twist.
                if (k > 1 && way != default && before != default) turn = RigidMath.Normalize(RigidMath.Multiply(RigidMath.Arc(before, way), turn));
                var now = RigidMath.Multiply(turn, RigidMath.Conjugate(Design.Frames[first + k]));
                _bones[bone] = _bones[bone] with { Translation = from, Rotation = RigidMath.Normalize(now) };
                (from, before, bone) = (to, way == default ? before : way, bone + 1);
            }
        }
        _pose.SetLocal(_bones);
        return new(Mesh, Placed) { Passes = RenderPass.Both };
    }

    // The three guides whose roots are closest and that go the same way, so that hair on both sides of a parting stays apart.
    private static void Nearest(HairDesign design, Vector3[] strand, (int Guide, float Off)[] near)
    {
        Array.Fill(near, (-1, float.PositiveInfinity));
        var way = strand[^1] - strand[0];
        for (int g = 0; g < design.Guides; g++)
        {
            var guide = design.Guide(g);
            float off = Vector3.Distance(guide[0], strand[0]) + .3f * Vector3.Distance(guide[^1] - guide[0], way);
            for (int k = 0; k < near.Length; k++)
            {
                if (off >= near[k].Off) continue;
                for (int j = near.Length - 1; j > k; j--) near[j] = near[j - 1];
                near[k] = (g, off);
                break;
            }
        }
        if (near[1].Guide < 0) near[1] = near[0];
    }

    // The part of the second guide. It fades out where a third one takes its place, or neighbors would tear apart there.
    private static float Share((int Guide, float Off)[] near)
    {
        if (near[1].Guide == near[0].Guide) return 0;
        float last = float.IsFinite(near[2].Off) ? 1 / MathF.Max(near[2].Off, 1e-6f) : 0;
        float a = 1 / MathF.Max(near[0].Off, 1e-6f) - last, b = 1 / MathF.Max(near[1].Off, 1e-6f) - last;
        return a + b > 0 ? b / (a + b) : 0;
    }

    // How far down a strand a place lies.
    private static float Down(Vector3[] strand, float along)
    {
        float place = along * (strand.Length - 1), sum = 0;
        for (int k = 0; k + 1 < strand.Length && k < place; k++) sum += MathF.Min(1, place - k) * Vector3.Distance(strand[k], strand[k + 1]);
        return sum;
    }

    // The two pieces of a guide around a place. Each counts alone in its middle, so that a strand bends evenly.
    private static (int, int, float) Piece(HairDesign design, int guide, float down)
    {
        int first = design.First(guide), last = design.Guide(guide).Length - 2, bones = first - guide, k = 0;
        float length = design.Lengths[first + 1];
        while (k < last && down > length)
        {
            down -= length;
            length = design.Lengths[first + ++k + 1];
        }
        float t = MathF.Min(1, down / length);
        if (t < .5f && k > 0) return (bones + k, bones + k - 1, .5f - t);
        if (t > .5f && k < last) return (bones + k, bones + k + 1, t - .5f);
        return (bones + k, bones + k, 0);
    }
}
