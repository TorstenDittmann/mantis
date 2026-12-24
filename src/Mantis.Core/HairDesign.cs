using System.Numerics;

namespace Mantis.Core;

/// <summary>
/// The style of a head of hair, a mane or a tail: the guide hairs at rest, in the space of the head. Any number of
/// <see cref="Hair"/> can share one. See docs/hair-fur-skin.md.
/// </summary>
public sealed class HairDesign
{
    public const int MaxPoints = 16384;

    private readonly Vector3[] _points;
    // The first point of each guide, and a final end.
    private readonly int[] _first;
    // For the piece that ends at a point: its length, its direction seen from the frame of the piece before, and that frame.
    internal readonly float[] Lengths;
    internal readonly Vector3[] Bends;
    internal readonly Quaternion[] Frames;
    // What holds each point against a downward pull of one, so that the style stays as it was combed.
    internal readonly Vector3[] Support;

    /// <param name="guides">
    /// Places along each guide, root first. Three to 64 per guide. The first two are fixed to the head, so the hair leaves
    /// the skin at its angle. Combed hair hangs here as it does when the head is upright.
    /// </param>
    public HairDesign(IReadOnlyList<Vector3[]> guides)
    {
        ArgumentNullException.ThrowIfNull(guides);
        if (guides.Count == 0) throw new ArgumentException("Expected at least one guide.", nameof(guides));
        _first = new int[guides.Count + 1];
        for (int g = 0; g < guides.Count; g++)
        {
            if (guides[g] is not { Length: >= 3 and <= 64 } || guides[g].Any(p => !ClothDesign.Finite(p)))
                throw new ArgumentException($"Guide {g} needs 3 to 64 finite points.", nameof(guides));
            _first[g + 1] = _first[g] + guides[g].Length;
        }
        int count = _first[^1];
        if (count > MaxPoints) throw new ArgumentException($"Expected at most {MaxPoints} points in all guides.", nameof(guides));
        _points = new Vector3[count];
        (Lengths, Bends, Frames, Support) = (new float[count], new Vector3[count], new Quaternion[count], new Vector3[count]);
        for (int g = 0; g < guides.Count; g++)
        {
            int first = _first[g], end = _first[g + 1];
            guides[g].CopyTo(_points, first);
            var frame = Frames[first] = Quaternion.Identity;
            Vector3 before = default;
            for (int i = first + 1; i < end; i++)
            {
                var way = _points[i] - _points[i - 1];
                Lengths[i] = RigidMath.Length(way);
                if (!(Lengths[i] > 0)) throw new ArgumentException($"Guide {g} has two points in the same place.", nameof(guides));
                way = RigidMath.Scale(way, 1 / Lengths[i]);
                Bends[i] = RigidMath.Rotate(RigidMath.Conjugate(frame), way);
                if (i > first + 1) frame = RigidMath.Normalize(RigidMath.Multiply(RigidMath.Arc(before, way), frame));
                (Frames[i], before) = (frame, way);
            }
            // A hair that hangs straight down carries itself. Any other piece needs a force across it, and passes the rest
            // of the weight on to the one above.
            var load = Vector3.Zero;
            for (int i = end - 1; i > first + 1; i--)
            {
                load.Y -= 1;
                var way = RigidMath.Scale(_points[i] - _points[i - 1], 1 / Lengths[i]);
                var along = RigidMath.Scale(way, RigidMath.Dot(way, load));
                Support[i] = along - load;
                load = along;
            }
        }
    }

    /// <summary>The number of guides.</summary>
    public int Guides => _first.Length - 1;
    /// <summary>The points of all guides at rest, one guide after the other.</summary>
    public ReadOnlySpan<Vector3> Points => _points;
    /// <summary>The points of one guide at rest.</summary>
    public ReadOnlySpan<Vector3> Guide(int guide) => _points.AsSpan(_first[guide], _first[guide + 1] - _first[guide]);
    /// <summary>Where a guide starts in <see cref="Points"/>.</summary>
    public int First(int guide) => _first[guide];
}
