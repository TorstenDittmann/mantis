namespace Mantis.Core;

public enum BehaviorStatus { Failure, Success, Running }

/// <summary>A named node in a behavior tree. Build nodes with <see cref="Behavior{T}"/>. Each node belongs to one tree.</summary>
public abstract class BehaviorNode<T>
{
    private protected BehaviorNode(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name;
    }

    public string Name { get; }
    internal int Index { get; set; } = -1;
    internal int Parent { get; set; } = -1;
    internal virtual BehaviorNode<T>[] Children => [];
    internal virtual ulong Facts => 0;
    internal virtual void Invalidate() { }
    internal abstract BehaviorStatus Run(T context, BehaviorTree<T> tree);
}

/// <summary>
/// Builders for behavior tree nodes. With <c>using static Mantis.Core.Behavior&lt;MyAgent&gt;;</c> a tree reads
/// as a nested expression. Conditions are the rules a trace reports; actions are the leaves an agent performs.
/// </summary>
public static class Behavior<T>
{
    /// <summary>Run children in order until one succeeds or is running. Fails when every child fails.</summary>
    public static BehaviorNode<T> Selector(string name, params BehaviorNode<T>[] children) => new Composite(name, children, false);

    /// <summary>Run children in order until one fails or is running. Succeeds when every child succeeds.</summary>
    public static BehaviorNode<T> Sequence(string name, params BehaviorNode<T>[] children) => new Composite(name, children, true);

    /// <summary>
    /// A rule. <paramref name="observe"/> describes what the test looked at, such as a distance or the
    /// wall that blocked a line of sight. The tree calls it only when it records a transition.
    /// </summary>
    public static BehaviorNode<T> Condition(string name, Func<T, bool> test, Func<T, string>? observe = null) =>
        new Check(name, test, observe);

    /// <summary>
    /// Cache a pure condition until one of its fact bits changes. Pass changed bits to Tick, including
    /// changes made while this branch is inactive. Use Condition for rules that read the clock.
    /// </summary>
    public static BehaviorNode<T> CachedCondition(string name, ulong facts, Func<T, bool> test, Func<T, string>? observe = null) =>
        facts == 0 ? throw new ArgumentOutOfRangeException(nameof(facts)) : new Check(name, test, observe, facts);

    /// <summary>A leaf that acts on the context and reports its progress.</summary>
    public static BehaviorNode<T> Action(string name, Func<T, BehaviorStatus> run) => new Act(name, run);

    private sealed class Composite : BehaviorNode<T>
    {
        private readonly BehaviorNode<T>[] _children;
        private readonly bool _sequence;

        public Composite(string name, BehaviorNode<T>[] children, bool sequence) : base(name)
        {
            ArgumentNullException.ThrowIfNull(children);
            if (children.Length == 0) throw new ArgumentException("A composite node needs at least one child.", nameof(children));
            _children = [.. children];
            _sequence = sequence;
        }

        internal override BehaviorNode<T>[] Children => _children;

        internal override BehaviorStatus Run(T context, BehaviorTree<T> tree)
        {
            var stop = _sequence ? BehaviorStatus.Failure : BehaviorStatus.Success;
            foreach (var child in _children)
            {
                var status = tree.Visit(child, context);
                if (status == BehaviorStatus.Running || status == stop) return status;
            }
            return _sequence ? BehaviorStatus.Success : BehaviorStatus.Failure;
        }
    }

    private sealed class Check(string name, Func<T, bool> test, Func<T, string>? observe, ulong facts = 0) : BehaviorNode<T>(name)
    {
        private readonly Func<T, bool> _test = test ?? throw new ArgumentNullException(nameof(test));
        public Func<T, string>? Observe { get; } = observe;
        private bool? _cached;
        internal override ulong Facts => facts;
        internal override void Invalidate() => _cached = null;

        internal override BehaviorStatus Run(T context, BehaviorTree<T> tree)
        {
            bool passed = facts == 0 ? _test(context) : _cached ??= _test(context);
            tree.Checked(this, passed);
            return passed ? BehaviorStatus.Success : BehaviorStatus.Failure;
        }

        internal string Describe(T context) => Observe?.Invoke(context) ?? "";
    }

    private sealed class Act(string name, Func<T, BehaviorStatus> run) : BehaviorNode<T>(name)
    {
        private readonly Func<T, BehaviorStatus> _run = run ?? throw new ArgumentNullException(nameof(run));

        internal override BehaviorStatus Run(T context, BehaviorTree<T> tree)
        {
            var status = _run(context);
            if (status != BehaviorStatus.Failure) tree.Acted();
            return status;
        }
    }

    internal static string Describe(BehaviorNode<T> node, T context) => node is Check check ? check.Describe(context) : "";
}

/// <summary>
/// One condition evaluated on the tick of a transition, with whether it passed and what it observed.
/// </summary>
public readonly record struct BehaviorCheck(string Condition, bool Passed, string Observation)
{
    public override string ToString() =>
        $"{Condition}: {(Passed ? "yes" : "no")}{(Observation.Length > 0 ? $" ({Observation})" : "")}";
}

/// <summary>
/// A change of the running action. <see cref="Rule"/> is the last condition that passed on the path to the new
/// action, or "otherwise" when the action was reached only because earlier branches failed. <see cref="Checks"/>
/// lists every condition evaluated on that tick in evaluation order, so a trace shows why each rule held or not.
/// </summary>
public sealed record BehaviorTransition(int Tick, string From, string To, string Path, string Rule,
    IReadOnlyList<BehaviorCheck> Checks)
{
    /// <summary>The checks joined into one line, for a state field or log.</summary>
    public string Observation => string.Join("; ", Checks);
}

/// <summary>The part of a tree's state that a checkpoint must keep.</summary>
public readonly record struct BehaviorMemory(int Leaf, BehaviorStatus Status, BehaviorTransition? Transition);

/// <summary>
/// A behavior tree evaluated from the root on every tick. Cached conditions store derived values only,
/// discarded on restore. The agent's own state determines every decision. When the action that
/// runs changes, the tree records a <see cref="BehaviorTransition"/> with the rule and observations behind it.
/// Evaluation allocates only on a transition.
/// </summary>
public sealed class BehaviorTree<T>
{
    private const string Nothing = "none";
    private readonly BehaviorNode<T>[] _nodes;
    private readonly BehaviorNode<T>[] _cached;
    private readonly List<(int Node, bool Passed)> _checks = new();
    private readonly List<int> _stack = new();
    private readonly List<int> _path = new();
    private int _leaf = -1;

    public BehaviorTree(BehaviorNode<T> root)
    {
        ArgumentNullException.ThrowIfNull(root);
        var nodes = new List<BehaviorNode<T>>();
        var names = new HashSet<string>(StringComparer.Ordinal);
        void Add(BehaviorNode<T> node, int parent)
        {
            if (node.Index >= 0 || nodes.Contains(node))
                throw new ArgumentException($"Node '{node.Name}' already belongs to a tree.", nameof(root));
            if (!names.Add(node.Name)) throw new ArgumentException($"Duplicate node name '{node.Name}'.", nameof(root));
            node.Index = nodes.Count;
            node.Parent = parent;
            nodes.Add(node);
            foreach (var child in node.Children) Add(child ?? throw new ArgumentException("Null child node.", nameof(root)), node.Index);
        }
        Add(root, -1);
        _nodes = [.. nodes];
        _cached = [.. nodes.Where(node => node.Facts != 0)];
    }

    public BehaviorNode<T> Root => _nodes[0];
    /// <summary>The status the root returned on the last tick.</summary>
    public BehaviorStatus Status { get; private set; } = BehaviorStatus.Failure;
    /// <summary>The name of the action that last succeeded or kept running, or "none".</summary>
    public string Active => _leaf < 0 ? Nothing : _nodes[_leaf].Name;
    /// <summary>The most recent change of action. Null until the first tick that runs an action.</summary>
    public BehaviorTransition? Transition { get; private set; }
    /// <summary>Whether the last tick recorded a new transition.</summary>
    public bool Changed { get; private set; }

    /// <summary>Evaluate the tree once. Pass the simulation tick so transitions can be found in a trace.</summary>
    public BehaviorStatus Tick(T context, int tick) => Tick(context, tick, ulong.MaxValue);

    /// <summary>OR together all facts that changed since the last evaluation. Actions still run every tick.</summary>
    public BehaviorStatus Tick(T context, int tick, ulong changedFacts)
    {
        if (changedFacts != 0)
            foreach (var node in _cached)
                if ((node.Facts & changedFacts) != 0) node.Invalidate();
        _checks.Clear();
        _stack.Clear();
        _path.Clear();
        Status = Visit(_nodes[0], context);
        int leaf = _path.Count == 0 || Status == BehaviorStatus.Failure ? -1 : _path[^1];
        Changed = leaf != _leaf;
        if (Changed)
        {
            var checks = new BehaviorCheck[_checks.Count];
            string rule = "otherwise";
            for (int i = 0; i < checks.Length; i++)
            {
                var (node, passed) = _checks[i];
                checks[i] = new(_nodes[node].Name, passed, Behavior<T>.Describe(_nodes[node], context));
                if (passed && _path.Contains(_nodes[node].Parent)) rule = _nodes[node].Name;
            }
            string path = string.Join('/', _path.Select(i => _nodes[i].Name));
            Transition = new(tick, Active, leaf < 0 ? Nothing : _nodes[leaf].Name, path, leaf < 0 ? "otherwise" : rule, checks);
            _leaf = leaf;
        }
        return Status;
    }

    /// <summary>Forget the active action and the last transition, as at tick zero.</summary>
    public void Reset() => Restore(new(-1, BehaviorStatus.Failure, null));

    public BehaviorMemory Save() => new(_leaf, Status, Transition);

    public void Restore(BehaviorMemory memory)
    {
        if (memory.Leaf < -1 || memory.Leaf >= _nodes.Length) throw new ArgumentOutOfRangeException(nameof(memory));
        foreach (var node in _cached) node.Invalidate();
        _leaf = memory.Leaf;
        Status = memory.Status;
        Transition = memory.Transition;
        Changed = false;
    }

    internal BehaviorStatus Visit(BehaviorNode<T> node, T context)
    {
        _stack.Add(node.Index);
        try { return node.Run(context, this); }
        finally { _stack.RemoveAt(_stack.Count - 1); }
    }

    internal void Checked(BehaviorNode<T> node, bool passed) => _checks.Add((node.Index, passed));

    internal void Acted()
    {
        _path.Clear();
        _path.AddRange(_stack);
    }
}
