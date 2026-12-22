using System.Numerics;

namespace Mantis.Rendering;

internal sealed record LodRange(BatchBounds Box, float From, float Until, LodRange? Parent,
    RangeMetric Metric = RangeMetric.Distance, bool Blend = false);

/// <summary>
/// A forest of immutable resident batches. A group replaces all its descendants with one proxy
/// at its distance or projected error threshold. Every level stays uploaded. Camera motion requires no tree rebuild.
/// </summary>
public sealed class LodHierarchy
{
    private sealed class Node(int id)
    {
        public readonly int Id = id;
        public Node? Parent;
        public List<Node>? Children;
        public Func<IReadOnlyList<Batch>, Batch>? Build;
        public BatchBounds? DistanceBox;
        public BatchBounds Bounds;
        public RangeMetric Metric;
        public float From, Until = float.MaxValue;
        public int Depth, Registration;
        public Batch Batch;
        public LodRange? Range;
        public bool Dirty = true;
    }

    private readonly ResidentScene _pages = new();
    private readonly Dictionary<int, Node> _nodes = [];
    private readonly HashSet<Node> _changed = [];
    private int _next;

    /// <summary>Add a leaf. The same immutability and opacity rules as ResidentScene.Add apply.</summary>
    public int Add(Batch batch)
    {
        var bounds = ResidentScene.Validate(batch);
        var node = new Node(checked(++_next)) { Batch = batch, Bounds = bounds };
        _nodes.Add(node.Id, node);
        _changed.Add(node);
        return node.Id;
    }

    /// <summary>
    /// Group independent roots. Starting at <paramref name="from"/>, draw the proxy built from
    /// their current coarsest batches. Distance is measured to the nearest point of the combined
    /// leaf bounds or a supplied box. Optional until clips the whole subtree by its leaf bounds.
    /// Proxies rebuild on the next AppendTo after a child changes. Limit nesting to 16 groups.
    /// </summary>
    public int Group(IEnumerable<int> children, float from, Func<IReadOnlyList<Batch>, Batch> buildProxy,
        BatchBounds? distanceBox = null, float until = float.PositiveInfinity)
        => Group(children, from, buildProxy, distanceBox, until, RangeMetric.Distance);

    /// <summary>
    /// Replace the descendants when the supplied total world-space deviation from the leaves
    /// projects to at most Scene.LodPixelError at the nearest depth of their bounds. Light maps
    /// keep the children by default. Optional until clips the subtree by distance as in Group.
    /// </summary>
    public int GroupByError(IEnumerable<int> children, float worldError, Func<IReadOnlyList<Batch>, Batch> buildProxy,
        float until = float.PositiveInfinity)
        => Group(children, worldError, buildProxy, null, until, RangeMetric.WorldError);

    private int Group(IEnumerable<int> children, float from, Func<IReadOnlyList<Batch>, Batch> buildProxy,
        BatchBounds? distanceBox, float until, RangeMetric metric)
    {
        ArgumentNullException.ThrowIfNull(children);
        ArgumentNullException.ThrowIfNull(buildProxy);
        if (!(from > 0 && from < float.MaxValue && until > 0 && (metric != RangeMetric.Distance || from < until)))
            throw new ArgumentOutOfRangeException(nameof(from));
        if (distanceBox is { } box && !ResidentScene.Valid(box)) throw new ArgumentException("Invalid switch bounds.");
        var roots = new List<Node>();
        var seen = new HashSet<int>();
        foreach (int id in children)
        {
            if (!_nodes.TryGetValue(id, out var child) || child.Parent != null || !seen.Add(id))
                throw new ArgumentException("Children must be distinct roots of this hierarchy.", nameof(children));
            if (child.Depth >= 16) throw new ArgumentException("Too many nested levels.", nameof(children));
            roots.Add(child);
        }
        if (roots.Count == 0) throw new ArgumentException("A group needs at least one child.", nameof(children));
        var node = new Node(checked(++_next))
        {
            Children = roots, Build = buildProxy, Depth = roots.Max(c => c.Depth) + 1,
            DistanceBox = distanceBox, From = from, Until = Math.Min(until, float.MaxValue), Metric = metric
        };
        _nodes.Add(node.Id, node);
        foreach (var root in roots)
        {
            root.Parent = node;
            _changed.Remove(root);
        }
        _changed.Add(node);
        return node.Id;
    }

    /// <summary>Replace a leaf and invalidate all proxies that depend on it.</summary>
    public void Replace(int leaf, Batch batch)
    {
        if (!_nodes.TryGetValue(leaf, out var node) || node.Children != null)
            throw new ArgumentOutOfRangeException(nameof(leaf));
        node.Bounds = ResidentScene.Validate(batch);
        node.Batch = batch;
        Invalidate(node);
    }

    /// <summary>Remove a leaf or an entire group. Empty ancestors disappear with their last child.</summary>
    public bool Remove(int handle)
    {
        if (!_nodes.TryGetValue(handle, out var node)) return false;
        var parent = node.Parent;
        Drop(node);
        if (parent != null)
        {
            parent.Children!.Remove(node);
            if (parent.Children.Count == 0) Remove(parent.Id);
            else
            {
                for (var ancestor = parent; ancestor != null; ancestor = ancestor.Parent)
                    ancestor.Depth = ancestor.Children!.Max(c => c.Depth) + 1;
                Invalidate(parent);
            }
        }
        return true;

        void Drop(Node current)
        {
            if (current.Children != null)
                foreach (var child in current.Children) Drop(child);
            _nodes.Remove(current.Id);
            _changed.Remove(current);
            if (current.Registration != 0) _pages.Remove(current.Registration);
        }
    }

    private void Invalidate(Node node)
    {
        node.Dirty = true;
        while (node.Parent != null)
        {
            node = node.Parent;
            node.Dirty = true;
        }
        _changed.Add(node);
    }

    /// <summary>Rebuild edited branches and append all retained pages to the current frame.</summary>
    public void AppendTo(Scene scene)
    {
        Flush();
        _pages.AppendTo(scene);
    }

    // The pages under the hierarchy, where ResidentGroups puts trees it already built.
    internal ResidentScene Pages => _pages;
    internal bool Edited => _changed.Count != 0;

    /// <summary>Rebuild edited branches without drawing them.</summary>
    internal void Flush()
    {
        foreach (var root in _changed)
        {
            Rebuild(root);
            Register(root, null);
        }
        _changed.Clear();
    }

    private static void Rebuild(Node node)
    {
        if (!node.Dirty || node.Children == null) return;
        var sources = new Batch[node.Children.Count];
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        for (int i = 0; i < sources.Length; i++)
        {
            var child = node.Children[i];
            Rebuild(child);
            sources[i] = child.Batch;
            min = Vector3.Min(min, child.Bounds.Min);
            max = Vector3.Max(max, child.Bounds.Max);
        }
        node.Bounds = new(min, max);
        var proxy = node.Build!(sources);
        ResidentScene.Validate(proxy);
        node.Batch = proxy;
    }

    // A group and its children share the very same box and threshold. Exactly one side wins
    // the boundary, even if a child's own switch uses a different metric or reference box.
    private void Register(Node node, LodRange? ancestors)
    {
        if (node.Until < float.MaxValue) ancestors = new(node.Bounds, 0, node.Until, ancestors);
        var range = ancestors;
        if (node.Children != null)
        {
            var box = node.DistanceBox ?? node.Bounds;
            range = new(box, node.From, float.MaxValue, ancestors, node.Metric);
            var near = new LodRange(box, 0, node.From, ancestors, node.Metric);
            foreach (var child in node.Children) Register(child, near);
        }
        if (!node.Dirty && node.Range == range) return;
        node.Registration = _pages.SetLevel(node.Registration, node.Batch, range);
        node.Range = range;
        node.Dirty = false;
    }
}
