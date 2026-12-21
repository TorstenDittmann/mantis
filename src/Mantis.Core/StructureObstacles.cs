namespace Mantis.Core;

/// <summary>
/// Keeps a structure's boxes on a <see cref="NavMesh"/>. Standing pieces and resting debris are solid, so agents plan
/// around them, over low rubble and through gaps that open. Moving pieces are absent until they rest.
/// </summary>
public sealed class StructureObstacles(NavMesh mesh)
{
    private Structure? _structure;
    private IReadOnlyList<PhysicsBox>[] _seen = [];
    private int[][] _ids = [];
    private int _version;

    /// <summary>
    /// Apply what changed since the last call. Call it once per tick, before the agents plan. Another structure, such as
    /// one that was streamed in again, replaces the previous one. Null removes everything.
    /// </summary>
    public void Sync(Structure? structure)
    {
        if (structure is not null && ReferenceEquals(structure, _structure) && structure.Version == _version) return;
        int count = structure?.Design.Pieces.Count ?? 0;
        for (int p = count; p < _ids.Length; p++) Clear(p);
        if (_ids.Length != count)
        {
            int old = _ids.Length;
            Array.Resize(ref _ids, count);
            Array.Resize(ref _seen, count);
            for (int p = old; p < count; p++) (_ids[p], _seen[p]) = ([], []);
        }
        for (int p = 0; p < count; p++)
        {
            var boxes = structure!.Boxes(p);
            if (ReferenceEquals(boxes, _seen[p]) || boxes.SequenceEqual(_seen[p])) continue;
            Clear(p);
            _ids[p] = [.. boxes.Select(mesh.AddObstacle)];
            _seen[p] = boxes;
        }
        (_structure, _version) = (structure, structure?.Version ?? 0);
    }

    private void Clear(int piece)
    {
        foreach (int id in _ids[piece]) mesh.RemoveObstacle(id);
        (_ids[piece], _seen[piece]) = ([], []);
    }
}
