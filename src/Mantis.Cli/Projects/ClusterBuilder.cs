using System.Numerics;
using Mantis.Rendering;
using Point = Mantis.Rendering.ScanGeometry.Point;

namespace Mantis.Cli;

/// <summary>
/// Builds the hierarchy of a <see cref="ClusterGeometry"/>. Each round puts neighbouring clusters into groups, simplifies
/// each group to half of its triangles while its border stays, and cuts the result into the clusters of the next round.
/// Other neighbours share a group in the next round, so a border that stayed once can go later.
/// </summary>
internal static class ClusterBuilder
{
    private const int Size = ClusterGeometry.MaxTriangles, GroupSize = 16, SmallGroup = 8, LargestGroup = 32;
    // An edge that was the border of two groups counts more, so that it comes to lie inside the next group.
    private const int OldBorder = 3;

    /// <summary>What the clusters of a scan consist of. Coarsest is the number of triangles that always stay loaded.</summary>
    internal sealed record Cost(int Groups, int Clusters, int Triangles, int Coarsest, long Bytes);

    // Ball has the vertices of a cluster. Below encloses everything finer too, and Error is the largest one below.
    private sealed record Node(int[] Corners, int Finer, Vector4 Ball, Vector4 Below, float Error);
    private sealed record Draft(Node[] Nodes, Vector4 Ball, float Error, int Outputs);

    public static Cost CostOf(IReadOnlyList<ClusterGeometry.Built> built, long bytes) => new(built.Sum(static b => b.Groups.Length),
        built.Sum(static b => b.Clusters.Length), built.Sum(static b => b.Clusters.Sum(static c => c.Triangles)),
        built.Sum(static b => b.Groups.Where(static g => float.IsPositiveInfinity(g.Error)).Sum(static g => g.Indices / 3)), bytes);

    public static List<ClusterGeometry.Built> Build(Point[] points, int[] corners, int[] owners, int[] ids, int positions, float step,
        Vector2 uvMin, Vector2 uvSize, CancellationToken token)
    {
        // A place that two materials use can never move.
        var owner = new int[positions];
        var held = new bool[positions];
        for (int i = 0; i < corners.Length; i++)
        {
            int id = ids[corners[i]], material = owners[i / 3] + 1;
            if (owner[id] == 0) owner[id] = material;
            else if (owner[id] != material) held[id] = true;
        }
        var known = new Dictionary<Point, int>(points.Length);
        for (int i = 0; i < points.Length; i++) known.Add(points[i], i);
        var result = new List<ClusterGeometry.Built>();
        foreach (var surface in Enumerable.Range(0, owners.Length).GroupBy(t => owners[t]).OrderBy(static g => g.Key))
        {
            int[] own = [.. surface.SelectMany(t => new[] { corners[t * 3], corners[t * 3 + 1], corners[t * 3 + 2] })];
            result.Add(Surface(surface.Key, own));
        }
        return result;

        Vector3 Place(int point) => new Vector3(points[point].X, points[point].Y, points[point].Z) * step;

        ClusterGeometry.Built Surface(int material, int[] own)
        {
            var drafts = new List<Draft>();
            var active = Cut(own, Place, token).Select(c => Leaf(c)).ToList();
            var pinned = new bool[positions];
            var users = new int[positions];
            while (active.Count > 1)
            {
                token.ThrowIfCancellationRequested();
                var groups = Partition(active, ids, Place);
                Array.Clear(users);
                Array.Copy(held, pinned, positions);
                for (int g = 0; g < groups.Count; g++)
                    foreach (var node in groups[g])
                        foreach (int corner in node.Corners)
                        {
                            int id = ids[corner];
                            if (users[id] == 0) users[id] = g + 1;
                            else if (users[id] != g + 1) pinned[id] = true;
                        }
                var simpler = new ScanGeometry.Level?[groups.Count];
                Parallel.For(0, groups.Count, new ParallelOptions { CancellationToken = token }, g =>
                {
                    int[] merged = [.. groups[g].SelectMany(static n => n.Corners)];
                    // It drops a level that saves too little.
                    var levels = new ScanReducer(points, merged, ids, pinned, step, uvMin, uvSize).Levels([.5f], token);
                    if (levels.Length > 1) simpler[g] = levels[1];
                });
                if (simpler.All(static s => s == null)) break;
                var next = new List<Node>();
                for (int g = 0; g < groups.Count; g++)
                {
                    if (simpler[g] is not { } level)
                    {
                        // Other neighbours may help in the next round.
                        next.AddRange(groups[g]);
                        continue;
                    }
                    var ball = Enclose([.. groups[g].Select(static n => n.Below)]);
                    float error = groups[g].Max(static n => n.Error) + level.Error;
                    int[] places = [.. level.Points.Select(p => known[p])];
                    var pieces = Cut([.. level.Indices.Select(i => places[i])], Place, token);
                    foreach (var piece in pieces) next.Add(new(piece, drafts.Count, BallOf(piece), ball, error));
                    drafts.Add(new(groups[g], ball, error, pieces.Count));
                }
                active = next;
            }
            foreach (var group in Partition(active, ids, Place))
                drafts.Add(new(group, Enclose([.. group.Select(static n => n.Below)]), float.PositiveInfinity, 0));

            // The coarsest come first, so every group follows those with its simplified version.
            drafts.Reverse();
            int Number(int draft) => drafts.Count - 1 - draft;
            var all = new List<ClusterGeometry.Cluster>();
            var records = new ClusterGeometry.Group[drafts.Count];
            var data = new ScanGeometry.Level[drafts.Count];
            for (int g = 0; g < records.Length; g++)
            {
                var (nodes, ball, error, outputs) = drafts[g];
                var numbers = new Dictionary<int, int>();
                var vertices = new List<Point>();
                var indices = new List<int>();
                int first = all.Count;
                foreach (var node in nodes)
                {
                    all.Add(new(node.Ball.AsVector3(), node.Ball.W, indices.Count, node.Corners.Length / 3, node.Finer < 0 ? -1 : Number(node.Finer)));
                    foreach (int corner in node.Corners)
                    {
                        if (!numbers.TryGetValue(corner, out int number))
                        {
                            numbers.Add(corner, number = vertices.Count);
                            vertices.Add(points[corner]);
                        }
                        indices.Add(number);
                    }
                }
                records[g] = new(ball.AsVector3(), ball.W, error, first, nodes.Length, vertices.Count, indices.Count, outputs, 0, 0);
                data[g] = new([.. vertices], [.. indices], 0);
            }
            return new(material, records, [.. all], data);
        }

        Node Leaf(int[] corners)
        {
            var ball = BallOf(corners);
            return new(corners, -1, ball, ball, 0);
        }

        Vector4 BallOf(int[] corners)
        {
            Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
            foreach (int c in corners) (min, max) = (Vector3.Min(min, Place(c)), Vector3.Max(max, Place(c)));
            var center = (min + max) / 2;
            return new(center, corners.Max(c => Vector3.Distance(center, Place(c))) * 1.00001f);
        }
    }

    // A ball around balls, a little too large rather than too small.
    private static Vector4 Enclose(Vector4[] balls)
    {
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        foreach (var b in balls) (min, max) = (Vector3.Min(min, b.AsVector3() - new Vector3(b.W)), Vector3.Max(max, b.AsVector3() + new Vector3(b.W)));
        var center = (min + max) / 2;
        return new(center, balls.Max(b => Vector3.Distance(center, b.AsVector3()) + b.W) * 1.00001f);
    }

    // Halve along the longest side until every piece fits, with whole multiples of the size on both sides.
    private static List<int[]> Cut(int[] corners, Func<int, Vector3> place, CancellationToken token)
    {
        var centers = new Vector3[corners.Length / 3];
        for (int i = 0; i < corners.Length; i++) centers[i / 3] += place(corners[i]) / 3;
        var result = new List<int[]>();
        Halve([.. Enumerable.Range(0, centers.Length)]);
        return result;

        void Halve(int[] triangles)
        {
            token.ThrowIfCancellationRequested();
            if (triangles.Length <= Size)
            {
                result.Add([.. triangles.SelectMany(t => new[] { corners[t * 3], corners[t * 3 + 1], corners[t * 3 + 2] })]);
                return;
            }
            Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
            foreach (int t in triangles) (min, max) = (Vector3.Min(min, centers[t]), Vector3.Max(max, centers[t]));
            var size = max - min;
            int axis = size.X >= size.Y && size.X >= size.Z ? 0 : size.Y >= size.Z ? 1 : 2;
            var keys = Array.ConvertAll(triangles, t => (centers[t][axis], t));
            Array.Sort(keys, triangles);
            int pieces = (triangles.Length + Size - 1) / Size;
            int half = (int)((long)triangles.Length * (pieces / 2) / pieces);
            Halve(triangles[..half]);
            Halve(triangles[half..]);
        }
    }

    private static List<Node[]> Partition(List<Node> nodes, int[] ids, Func<int, Vector3> place)
    {
        // Clusters are neighbours by the edges they share.
        var edges = new Dictionary<(int, int), int>();
        var links = new Dictionary<int, int>[nodes.Count];
        for (int n = 0; n < links.Length; n++) links[n] = [];
        for (int n = 0; n < nodes.Count; n++)
        {
            var corners = nodes[n].Corners;
            for (int i = 0; i < corners.Length; i++)
            {
                int a = ids[corners[i]], b = ids[corners[i % 3 == 2 ? i - 2 : i + 1]];
                var key = a < b ? (a, b) : (b, a);
                if (edges.TryAdd(key, n) || edges[key] is var other && other == n) continue;
                int weight = nodes[n].Finer != nodes[other].Finer ? OldBorder : 1;
                links[n][other] = links[n].GetValueOrDefault(other) + weight;
                links[other][n] = links[other].GetValueOrDefault(n) + weight;
            }
        }
        var order = Order(nodes);
        var group = new int[nodes.Count];
        Array.Fill(group, -1);
        var members = new List<List<int>>();
        var shared = new Dictionary<int, int>();
        foreach (int seed in order)
        {
            if (group[seed] >= 0) continue;
            var list = new List<int>();
            shared.Clear();
            for (int n = seed; n >= 0;)
            {
                group[n] = members.Count;
                list.Add(n);
                shared.Remove(n);
                foreach (var (other, weight) in links[n]) if (group[other] < 0) shared[other] = shared.GetValueOrDefault(other) + weight;
                n = -1;
                if (list.Count == GroupSize) break;
                // The one that has the largest part of its border in the group.
                float best = 0;
                foreach (var (other, weight) in shared)
                {
                    float share = weight / (float)links[other].Values.Sum();
                    if (share > best || share == best && other < n) (best, n) = (share, other);
                }
            }
            members.Add(list);
        }
        // Leftovers join the neighbour they share the most with, or the one before them in space.
        var rank = new int[nodes.Count];
        for (int i = 0; i < order.Length; i++) rank[order[i]] = i;
        foreach (int g in Enumerable.Range(0, members.Count).OrderBy(g => members[g].Count).ThenBy(static g => g).ToArray())
        {
            if (members[g].Count is 0 or >= SmallGroup) continue;
            var around = new SortedDictionary<int, int>();
            foreach (int n in members[g])
                foreach (var (other, weight) in links[n])
                    if (group[other] != g && members[group[other]].Count + members[g].Count <= LargestGroup)
                        around[group[other]] = around.GetValueOrDefault(group[other]) + weight;
            int into = -1;
            if (around.Count > 0) into = around.MaxBy(static a => a.Value).Key;
            else
                for (int i = rank[members[g][0]] - 1; i >= 0 && into < 0; i--)
                    if (group[order[i]] is var before && before != g && members[before].Count + members[g].Count <= LargestGroup) into = before;
            if (into < 0) continue;
            foreach (int n in members[g]) group[n] = into;
            members[into].AddRange(members[g]);
            members[g].Clear();
        }
        return [.. members.Where(static m => m.Count > 0).Select(m => m.Select(n => nodes[n]).ToArray())];
    }

    // Along a curve that fills space.
    private static int[] Order(List<Node> nodes)
    {
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        foreach (var n in nodes) (min, max) = (Vector3.Min(min, n.Ball.AsVector3()), Vector3.Max(max, n.Ball.AsVector3()));
        var size = max - min;
        float scale = 1023 / MathF.Max(1e-30f, MathF.Max(size.X, MathF.Max(size.Y, size.Z)));
        var keys = nodes.Select((n, i) =>
        {
            var p = (n.Ball.AsVector3() - min) * scale;
            return (ScanReducer.Spread((uint)p.X) | ScanReducer.Spread((uint)p.Y) << 1 | ScanReducer.Spread((uint)p.Z) << 2, i);
        }).ToArray();
        Array.Sort(keys);
        return [.. keys.Select(static k => k.i)];
    }
}
