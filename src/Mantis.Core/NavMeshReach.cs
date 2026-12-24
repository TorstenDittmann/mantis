using System.Numerics;

namespace Mantis.Core;

public sealed partial class NavMesh
{
    /// <summary>
    /// Which of the goals a body can walk to from a start. This is much faster than a <see cref="FindPath"/> to each, for
    /// example to check a whole level. All are false when the start is farther than <see cref="StartDistance"/> from the mesh.
    /// </summary>
    public bool[] Reaches(Vector3 from, params ReadOnlySpan<Vector3> goals)
    {
        Check(from);
        foreach (var goal in goals) Check(goal);
        Refresh();
        var reached = new bool[goals.Length];
        if (Stand(from, StartDistance, out _) is not { } start) return reached;
        Begin(start);
        for (int i = 0; i < _flood.Count; i++)
            foreach (var link in _flood[i].Links) Visit(link.To);
        for (int i = 0; i < reached.Length; i++) reached[i] = CellAt(goals[i])?.Mark == _mark;
        return reached;
    }
}
