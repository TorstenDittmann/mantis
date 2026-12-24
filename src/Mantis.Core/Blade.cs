using System.Numerics;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

/// <summary>
/// An edge that cuts every piece it sweeps through, such as a sword, a wire or a laser. Give it the ends of the edge
/// once per tick, before the world's step. It cuts along the plane it moves in. One swing cuts a piece once and
/// leaves the halves alone.
/// </summary>
public sealed class Blade(Breakables breakables)
{
    private readonly HashSet<int> _done = [];
    private (Vector3 Hilt, Vector3 Tip)? _last;

    /// <summary>The speed at which the halves part.</summary>
    public float Push { get; set; } = .6f;

    /// <summary>
    /// Move the edge and cut what lies between its last place and this one. The first call of a swing only sets the edge
    /// down. Returns the new pieces.
    /// </summary>
    public IReadOnlyList<int> Sweep(Vector3 hilt, Vector3 tip)
    {
        if (!Physics3D.Finite(hilt)) throw new ArgumentOutOfRangeException(nameof(hilt));
        if (!Physics3D.Finite(tip)) throw new ArgumentOutOfRangeException(nameof(tip));
        var last = _last;
        _last = (hilt, tip);
        if (last is not var (oldHilt, oldTip)) return [];
        // The diagonals of the swept area span its plane also when the edge turns about one end.
        var normal = Cross(tip - oldHilt, hilt - oldTip);
        if (!(Length(normal) > 1e-8f)) return [];
        Vector3 middle = Scale(hilt + tip + oldHilt + oldTip, .25f);
        ReadOnlySpan<Vector3> area = [oldHilt, oldTip, hilt, tip];
        var made = new List<int>();
        foreach (var piece in breakables.Pieces.ToArray())
        {
            if (_done.Contains(piece.Id) || !Touches(piece, area)) continue;
            var halves = breakables.Cut(piece.Id, middle, normal, Push);
            // An edge that starts at the rim may reach the middle later in the swing.
            if (halves.Count == 0) continue;
            foreach (int half in halves) _done.Add(half);
            made.AddRange(halves);
        }
        return made;
    }

    /// <summary>End the swing. The next one can cut the same pieces again.</summary>
    public void Lift()
    {
        _last = null;
        _done.Clear();
    }

    private bool Touches(BreakablePiece piece, ReadOnlySpan<Vector3> area)
    {
        var body = breakables.World[piece.Body];
        foreach (var (_, shape) in piece.Parts)
        {
            var center = body.Position + Rotate(body.Orientation, shape.Position);
            var turn = Multiply(body.Orientation, shape.Rotation);
            Vector3[] corners = shape.Kind switch
            {
                RigidShapeKind.Sphere => [center],
                RigidShapeKind.Capsule => [center + Rotate(turn, new(0, shape.HalfLength, 0)), center - Rotate(turn, new(0, shape.HalfLength, 0))],
                _ => [.. shape.Hull!.Vertices.Select(v => center + Rotate(turn, v))]
            };
            if (RigidDistance.Between(corners, area).Distance <= shape.Radius + 1e-4f) return true;
        }
        return false;
    }
}
