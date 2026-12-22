using System.Numerics;

namespace Mantis.Rendering;

public enum ParameterKind
{
    Float,
    Bool,
    /// <summary>A bool that resets at the end of every <see cref="Animator.Update"/>.</summary>
    Trigger
}

/// <summary>A named input of an animator graph. Bools and triggers hold 0 or 1.</summary>
public readonly record struct AnimatorParameter(string Name, ParameterKind Kind, float Default = 0);

public enum ConditionTest { Greater, Less, True, False }

/// <summary>One test of a transition. Greater and Less compare a float with the threshold.</summary>
public readonly record struct Condition(string Parameter, ConditionTest Test, float Threshold = 0)
{
    public static Condition IsTrue(string parameter) => new(parameter, ConditionTest.True);
    public static Condition IsFalse(string parameter) => new(parameter, ConditionTest.False);
}

/// <summary>Something a state plays: a clip or a blend space. Cycles are synchronized by normalized time.</summary>
public abstract record Motion
{
    private protected Motion() { }
}

/// <summary>A single clip of the rig.</summary>
public sealed record ClipMotion(string Clip) : Motion;

/// <summary>A clip at a position in a blend space.</summary>
public readonly record struct BlendPoint(string Clip, Vector2 Position);

public enum BlendSpaceMode
{
    /// <summary>
    /// Polar gradient bands. Blends by angle around the origin and by distance from it, which suits
    /// directional velocities with an idle clip at the origin.
    /// </summary>
    Directional,
    /// <summary>Cartesian gradient bands for parameters that are not directions, such as lean and aim.</summary>
    Cartesian
}

/// <summary>
/// Clips arranged on two float parameters. Every clip plays at the same normalized time, so feet stay in
/// step. With <see cref="MatchSpeed"/>, positions are root velocities per second and the blended cycle
/// plays faster or slower until its velocity matches the parameters, which removes most foot sliding
/// between samples.
/// </summary>
public sealed record BlendSpace(string X, string Y, BlendPoint[] Points) : Motion
{
    public BlendSpaceMode Mode { get; init; } = BlendSpaceMode.Directional;
    public bool MatchSpeed { get; init; }
}

/// <summary>
/// A state of a layer. A null motion plays nothing: on the base layer that is the bind pose, and on an
/// upper layer it lets the layers below show through.
/// </summary>
public sealed record MotionState(string Name, Motion? Motion)
{
    public float Speed { get; init; } = 1;
    /// <summary>A state that does not loop holds its last frame at normalized time 1.</summary>
    public bool Loop { get; init; } = true;
}

/// <summary>
/// A cross-fade from one state, or from any state when From is null, to another. Every condition must pass.
/// <see cref="ExitTime"/> also waits for the source's normalized time, counted from the start of the state:
/// 1 is one full cycle. Duration is in seconds of animator time.
/// </summary>
public sealed record Transition(string? From, string To, float Duration, params Condition[] Conditions)
{
    public float? ExitTime { get; init; }
    /// <summary>Start the target at the source's phase within its cycle, such as walking into a crouch walk.</summary>
    public bool MatchPhase { get; init; }
}

public enum LayerBlend
{
    /// <summary>Replace the layers below by the layer weight times the bone mask.</summary>
    Override,
    /// <summary>
    /// Add the difference between the layer's pose and the bind pose, scaled by weight and mask, such as
    /// a breathing or recoil clip on top of any stance.
    /// </summary>
    Additive
}

/// <summary>A state machine. Its first state is the entry state.</summary>
public sealed record AnimatorLayer(string Name, MotionState[] States, Transition[] Transitions)
{
    public BoneMask? Mask { get; init; }
    public float Weight { get; init; } = 1;
    public LayerBlend Blend { get; init; } = LayerBlend.Override;
}

/// <summary>
/// Per-bone layer weights. Each entry sets the weight of a bone and all of its descendants. Later
/// entries win, so <c>("spine", .5f), ("chest", 1)</c> fades an upper-body layer in along the spine.
/// </summary>
public sealed class BoneMask
{
    private readonly float[] _weights;
    internal SkinnedModel Model { get; }

    public BoneMask(SkinnedModel model, params (string Bone, float Weight)[] subtrees)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(subtrees);
        Model = model;
        _weights = new float[model.Bones.Count];
        var inside = new bool[_weights.Length];
        foreach (var (bone, weight) in subtrees)
        {
            if (!(weight >= 0 && weight <= 1)) throw new ArgumentOutOfRangeException(nameof(subtrees), "Weights range from 0 to 1.");
            int root = model.FindBone(bone);
            // Parents precede their children, so one pass marks the whole subtree.
            for (int i = 0; i < inside.Length; i++)
            {
                int parent = model.Bones[i].Parent;
                inside[i] = i == root || i > root && parent >= 0 && inside[parent];
                if (inside[i]) _weights[i] = weight;
            }
        }
    }

    public int Count => _weights.Length;
    /// <summary>
    /// How much the layer changes the rig's shapes, from 0 to 1. A mask of bones leaves the face alone unless it says so.
    /// </summary>
    public float Morphs
    {
        get;
        init => field = value is >= 0 and <= 1 ? value : throw new ArgumentOutOfRangeException(nameof(value), "Weights range from 0 to 1.");
    }
    public float this[int bone] => _weights[bone];
}

/// <summary>
/// Validated state machines for one rig. Share a graph between characters and create an
/// <see cref="Animator"/> for each. See docs/animation.md#state-machines.
/// </summary>
public sealed class AnimatorGraph
{
    internal readonly SkinnedModel Model;
    internal readonly AnimatorParameter[] Parameters;
    internal readonly Dictionary<string, int> ParameterIndex = new(StringComparer.Ordinal);
    internal readonly CompiledLayer[] Layers;
    internal readonly int MaxPoints;
    // Whether any clip of the graph moves a shape. Otherwise the pose's weights belong to the game.
    internal readonly bool AnimatesMorphs;

    public AnimatorGraph(SkinnedModel model, AnimatorParameter[] parameters, AnimatorLayer[] layers)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(layers);
        if (layers.Length == 0) throw new ArgumentException("Expected at least one layer.", nameof(layers));
        Model = model;
        Parameters = parameters.ToArray();
        for (int i = 0; i < Parameters.Length; i++)
        {
            var p = Parameters[i];
            if (string.IsNullOrWhiteSpace(p.Name) || !Enum.IsDefined(p.Kind) || !float.IsFinite(p.Default) ||
                p.Kind != ParameterKind.Float && p.Default is not (0 or 1) || !ParameterIndex.TryAdd(p.Name, i))
                throw new ArgumentException("Expected uniquely named parameters with finite defaults. Bools are 0 or 1.", nameof(parameters));
        }
        var clips = model.Clips.ToDictionary(c => c.Name, StringComparer.Ordinal);
        var layerNames = new HashSet<string>(StringComparer.Ordinal);
        Layers = new CompiledLayer[layers.Length];
        for (int l = 0; l < layers.Length; l++)
        {
            var layer = layers[l] ?? throw new ArgumentException("Expected layers.", nameof(layers));
            if (string.IsNullOrWhiteSpace(layer.Name) || !layerNames.Add(layer.Name))
                throw new ArgumentException("Expected uniquely named layers.", nameof(layers));
            if (!(layer.Weight >= 0 && layer.Weight <= 1)) throw new ArgumentException($"Layer '{layer.Name}' needs a weight from 0 to 1.", nameof(layers));
            if (layer.Mask != null && layer.Mask.Model != model) throw new ArgumentException($"The mask of layer '{layer.Name}' belongs to another rig.", nameof(layers));
            if (!Enum.IsDefined(layer.Blend) || l == 0 && layer.Blend != LayerBlend.Override)
                throw new ArgumentException("The base layer must override.", nameof(layers));
            Layers[l] = new CompiledLayer(this, layer, clips);
            MaxPoints = Math.Max(MaxPoints, Layers[l].States.Max(s => s.Motion?.Clips.Length ?? 0));
            AnimatesMorphs |= Layers[l].States.Any(s => s.Motion?.Clips.Any(c => c.Morphs.Count != 0) ?? false);
        }
    }

    public IReadOnlyList<AnimatorParameter> ParameterList => Parameters;

    public int Parameter(string name) => ParameterIndex.TryGetValue(name, out int index)
        ? index : throw new KeyNotFoundException($"Unknown animator parameter '{name}'.");

    public int Layer(string name)
    {
        for (int i = 0; i < Layers.Length; i++)
            if (Layers[i].Name == name) return i;
        throw new KeyNotFoundException($"Unknown animator layer '{name}'.");
    }

    public Animator CreateAnimator() => new(this);

    internal sealed class CompiledLayer
    {
        public readonly string Name;
        public readonly float[]? Mask;
        public readonly float Weight, MorphWeight = 1;
        public readonly LayerBlend Blend;
        public readonly CompiledState[] States;
        public readonly CompiledTransition[] Any;
        public readonly CompiledTransition[][] From;

        public CompiledLayer(AnimatorGraph graph, AnimatorLayer layer, Dictionary<string, MotionClip> clips)
        {
            ArgumentNullException.ThrowIfNull(layer.States);
            ArgumentNullException.ThrowIfNull(layer.Transitions);
            if (layer.States.Length == 0) throw new ArgumentException($"Layer '{layer.Name}' needs a state.");
            Name = layer.Name;
            Weight = layer.Weight;
            Blend = layer.Blend;
            if (layer.Mask != null)
            {
                Mask = new float[layer.Mask.Count];
                MorphWeight = layer.Mask.Morphs;
                for (int i = 0; i < Mask.Length; i++) Mask[i] = layer.Mask[i];
            }
            var index = new Dictionary<string, int>(StringComparer.Ordinal);
            States = new CompiledState[layer.States.Length];
            for (int i = 0; i < States.Length; i++)
            {
                var s = layer.States[i];
                if (s == null || string.IsNullOrWhiteSpace(s.Name) || !index.TryAdd(s.Name, i))
                    throw new ArgumentException($"Layer '{layer.Name}' needs uniquely named states.");
                if (!(s.Speed >= 0 && float.IsFinite(s.Speed)))
                    throw new ArgumentException($"State '{s.Name}' needs a finite nonnegative speed.");
                States[i] = new(s.Name, s.Speed, s.Loop, s.Motion == null ? null : new CompiledMotion(graph, s.Motion, clips));
            }
            var any = new List<CompiledTransition>();
            var from = States.Select(_ => new List<CompiledTransition>()).ToArray();
            foreach (var t in layer.Transitions)
            {
                if (t == null) throw new ArgumentException($"Layer '{layer.Name}' has a null transition.");
                if (!index.TryGetValue(t.To, out int to) || t.From != null && !index.ContainsKey(t.From))
                    throw new ArgumentException($"Transition {t.From ?? "any"} -> {t.To} names an unknown state in layer '{layer.Name}'.");
                if (!(t.Duration >= 0 && float.IsFinite(t.Duration)) || t.ExitTime is { } e && !(e >= 0 && float.IsFinite(e)))
                    throw new ArgumentException($"Transition {t.From ?? "any"} -> {t.To} needs a finite nonnegative duration and exit time.");
                ArgumentNullException.ThrowIfNull(t.Conditions);
                var conditions = new (int, ConditionTest, float)[t.Conditions.Length];
                for (int c = 0; c < conditions.Length; c++)
                {
                    var condition = t.Conditions[c];
                    int p = graph.Parameter(condition.Parameter);
                    bool flag = graph.Parameters[p].Kind != ParameterKind.Float;
                    if (!Enum.IsDefined(condition.Test) || !float.IsFinite(condition.Threshold) ||
                        flag != condition.Test is ConditionTest.True or ConditionTest.False)
                        throw new ArgumentException($"Condition on '{condition.Parameter}' must test bools and triggers with True or False and floats with Greater or Less.");
                    conditions[c] = (p, condition.Test, condition.Threshold);
                }
                var compiled = new CompiledTransition(to, t.Duration, t.ExitTime, t.MatchPhase, conditions);
                if (t.From == null) any.Add(compiled);
                else from[index[t.From]].Add(compiled);
            }
            Any = [.. any];
            From = [.. from.Select(f => f.ToArray())];
        }
    }

    internal sealed record CompiledState(string Name, float Speed, bool Loop, CompiledMotion? Motion);

    internal sealed record CompiledTransition(int To, float Duration, float? ExitTime, bool MatchPhase,
        (int Parameter, ConditionTest Test, float Threshold)[] Conditions);

    internal sealed class CompiledMotion
    {
        public readonly MotionClip[] Clips;
        public readonly Vector2[]? Points;
        public readonly int X = -1, Y = -1;
        public readonly BlendSpaceMode Mode;
        public readonly bool MatchSpeed;

        public CompiledMotion(AnimatorGraph graph, Motion motion, Dictionary<string, MotionClip> clips)
        {
            MotionClip Clip(string name) => name != null && clips.TryGetValue(name, out var clip)
                ? clip : throw new ArgumentException($"Unknown motion clip '{name}'.");
            switch (motion)
            {
                case ClipMotion single:
                    Clips = [Clip(single.Clip)];
                    break;
                case BlendSpace space:
                    ArgumentNullException.ThrowIfNull(space.Points);
                    if (space.Points.Length == 0) throw new ArgumentException("A blend space needs at least one point.");
                    if (!Enum.IsDefined(space.Mode)) throw new ArgumentException("Unknown blend space mode.");
                    X = graph.Parameter(space.X);
                    Y = graph.Parameter(space.Y);
                    if (graph.Parameters[X].Kind != ParameterKind.Float || graph.Parameters[Y].Kind != ParameterKind.Float)
                        throw new ArgumentException("Blend space axes must be float parameters.");
                    Clips = [.. space.Points.Select(p => Clip(p.Clip))];
                    Points = [.. space.Points.Select(p => p.Position)];
                    for (int i = 0; i < Points.Length; i++)
                    {
                        if (!float.IsFinite(Points[i].X) || !float.IsFinite(Points[i].Y))
                            throw new ArgumentException("Blend space positions must be finite.");
                        for (int j = 0; j < i; j++)
                            if (Vector2.DistanceSquared(Points[i], Points[j]) < 1e-8f)
                                throw new ArgumentException("Blend space positions must be distinct.");
                    }
                    Mode = space.Mode;
                    MatchSpeed = space.MatchSpeed;
                    break;
                default:
                    throw new ArgumentException("Unknown motion type.");
            }
        }

        /// <summary>Gradient band interpolation (Johansen 2009). Weights are nonnegative and sum to one.</summary>
        public void Weights(Vector2 p, Span<float> weights)
        {
            var points = Points!;
            if (points.Length == 1)
            {
                weights[0] = 1;
                return;
            }
            float sum = 0;
            for (int i = 0; i < points.Length; i++)
            {
                float h = 1;
                for (int j = 0; j < points.Length && h > 0; j++)
                {
                    if (i == j) continue;
                    Vector2 ij, ip;
                    if (Mode == BlendSpaceMode.Cartesian)
                    {
                        ij = points[j] - points[i];
                        ip = p - points[i];
                    }
                    else
                    {
                        float mi = points[i].Length(), mj = points[j].Length(), m = p.Length();
                        float average = (mi + mj) * .5f;
                        // Angles are undefined at the origin, where only the magnitude band applies.
                        float angleIj = mi > 0 && mj > 0 ? Angle(points[i], points[j]) : 0;
                        float angleIp = mi > 0 && m > 0 ? Angle(points[i], p) : 0;
                        const float AngleWeight = 2;
                        ij = new((mj - mi) / average, angleIj * AngleWeight);
                        ip = new((m - mi) / average, angleIp * AngleWeight);
                    }
                    float length = ij.LengthSquared();
                    h = MathF.Min(h, 1 - Vector2.Dot(ip, ij) / length);
                }
                weights[i] = MathF.Max(0, h);
                sum += weights[i];
            }
            if (sum > 1e-6f)
            {
                for (int i = 0; i < points.Length; i++) weights[i] /= sum;
                return;
            }
            // Outside every band: use the nearest sample.
            int nearest = 0;
            for (int i = 1; i < points.Length; i++)
                if (Vector2.DistanceSquared(p, points[i]) < Vector2.DistanceSquared(p, points[nearest])) nearest = i;
            weights.Clear();
            weights[nearest] = 1;
        }

        private static float Angle(Vector2 a, Vector2 b) => MathF.Atan2(a.X * b.Y - a.Y * b.X, Vector2.Dot(a, b));

        /// <summary>Seconds of one cycle at the current parameters.</summary>
        public float Cycle(ReadOnlySpan<float> parameters, Span<float> weights)
        {
            if (Points == null) return Clips[0].Duration;
            var p = new Vector2(parameters[X], parameters[Y]);
            Weights(p, weights);
            float duration = 0;
            var velocity = Vector2.Zero;
            for (int i = 0; i < Clips.Length; i++)
            {
                duration += weights[i] * Clips[i].Duration;
                velocity += weights[i] * Clips[i].Duration * Points[i];
            }
            if (!MatchSpeed) return duration;
            // One cycle covers velocity * seconds / duration at rate one. Play until that distance takes |p|.
            float distance = velocity.Length(), speed = p.Length();
            if (!(distance > 1e-5f && speed > 1e-5f)) return duration;
            return Math.Clamp(distance / speed, duration * .25f, duration * 4);
        }
    }
}

/// <summary>
/// The runtime of an <see cref="AnimatorGraph"/> for one character. Advance it in the fixed tick with
/// <see cref="Update"/>, then <see cref="Apply"/> it to a pose when drawing or when gameplay needs a
/// joint. <see cref="Capture"/> and <see cref="Restore"/> let a checkpointed replay seek resume
/// mid-transition with the same weights and times.
/// </summary>
public sealed class Animator
{
    private const int MaxActive = 8;
    private const uint Magic = 0x314e4d41; // "AMN1"

    private struct Entry
    {
        public int State;
        public double Time; // Normalized: 1 is one cycle. Unwrapped for looping states.
        public double Before; // Time at the start of the current update.
        public float Weight, From;
    }

    private sealed class LayerRuntime(int entries)
    {
        public readonly Entry[] Entries = new Entry[entries];
        public int Count, Current;
        public float Progress, Duration, Weight;
        public bool Fading;
    }

    private readonly AnimatorGraph _graph;
    private readonly float[] _parameters;
    private readonly LayerRuntime[] _layers;
    private readonly float[] _weights;
    private readonly Bone[] _scratch, _layer, _result;
    private readonly Vector3[] _translation, _scale;
    private readonly Vector4[] _rotation;
    private readonly float[] _morphScratch, _morphSum, _morphResult;

    internal Animator(AnimatorGraph graph)
    {
        _graph = graph;
        _parameters = graph.Parameters.Select(p => p.Default).ToArray();
        _layers = graph.Layers.Select(_ => new LayerRuntime(MaxActive)).ToArray();
        _weights = new float[Math.Max(1, graph.MaxPoints)];
        int bones = graph.Model.Bones.Count;
        _scratch = new Bone[bones];
        _layer = new Bone[bones];
        _result = new Bone[bones];
        _translation = new Vector3[bones];
        _scale = new Vector3[bones];
        _rotation = new Vector4[bones];
        int morphs = graph.Model.Morphs.Count;
        _morphScratch = new float[morphs];
        _morphSum = new float[morphs];
        _morphResult = new float[morphs];
        Reset();
    }

    public AnimatorGraph Graph => _graph;
    /// <summary>Seconds advanced since the last reset or restore.</summary>
    public double Time { get; private set; }

    /// <summary>
    /// Ground travel of the last <see cref="Update"/>, from the base layer's clips with
    /// <see cref="MotionClip.Root"/>, blended by their weights. Zero after a reset or a restore.
    /// </summary>
    public RootStep RootDelta { get; private set; }

    /// <summary>Return every layer to its entry state and every parameter to its default.</summary>
    public void Reset()
    {
        for (int i = 0; i < _parameters.Length; i++) _parameters[i] = _graph.Parameters[i].Default;
        for (int l = 0; l < _layers.Length; l++)
        {
            var layer = _layers[l];
            layer.Entries[0] = new Entry { State = 0, Weight = 1, From = 1 };
            layer.Count = 1;
            layer.Current = 0;
            layer.Fading = false;
            layer.Progress = layer.Duration = 0;
            layer.Weight = _graph.Layers[l].Weight;
        }
        Time = 0;
        RootDelta = default;
    }

    public float Get(string parameter) => _parameters[_graph.Parameter(parameter)];
    public void SetFloat(string parameter, float value) => Set(_graph.Parameter(parameter), value, ParameterKind.Float);
    public void SetBool(string parameter, bool value) => Set(_graph.Parameter(parameter), value ? 1 : 0, ParameterKind.Bool);
    /// <summary>Fire a trigger for the next update only.</summary>
    public void SetTrigger(string parameter) => Set(_graph.Parameter(parameter), 1, ParameterKind.Trigger);

    private void Set(int index, float value, ParameterKind kind)
    {
        if (_graph.Parameters[index].Kind != kind)
            throw new ArgumentException($"Parameter '{_graph.Parameters[index].Name}' is a {_graph.Parameters[index].Kind}.");
        if (!float.IsFinite(value)) throw new ArgumentOutOfRangeException(nameof(value));
        _parameters[index] = value;
    }

    /// <summary>Scale an upper layer at runtime, such as lowering a weapon layer while climbing.</summary>
    public void SetLayerWeight(int layer, float weight)
    {
        if (!(weight >= 0 && weight <= 1)) throw new ArgumentOutOfRangeException(nameof(weight));
        _layers[layer].Weight = weight;
    }

    public float LayerWeight(int layer) => _layers[layer].Weight;

    /// <summary>The state the layer is in or fading into.</summary>
    public string State(int layer = 0) => _graph.Layers[layer].States[_layers[layer].Current].Name;

    /// <summary>Normalized time of the current state since it began. Looping states keep counting past 1.</summary>
    public double StateTime(int layer = 0)
    {
        var l = _layers[layer];
        for (int i = 0; i < l.Count; i++)
            if (l.Entries[i].State == l.Current) return l.Entries[i].Time;
        return 0;
    }

    public bool InTransition(int layer = 0) => _layers[layer].Fading;

    /// <summary>States with nonzero weight in a layer, for inspection.</summary>
    public IEnumerable<(string State, float Weight)> Active(int layer = 0)
    {
        var l = _layers[layer];
        var states = _graph.Layers[layer].States;
        for (int i = 0; i < l.Count; i++) yield return (states[l.Entries[i].State].Name, l.Entries[i].Weight);
    }

    /// <summary>Advance by seconds of game time, fade, then take at most one transition per layer.</summary>
    public void Update(float seconds)
    {
        if (!(seconds >= 0 && float.IsFinite(seconds))) throw new ArgumentOutOfRangeException(nameof(seconds));
        Time += seconds;
        for (int l = 0; l < _layers.Length; l++)
        {
            var layer = _layers[l];
            var compiled = _graph.Layers[l];
            for (int i = 0; i < layer.Count; i++)
            {
                ref var entry = ref layer.Entries[i];
                var state = compiled.States[entry.State];
                float cycle = state.Motion?.Cycle(_parameters, _weights) ?? 0;
                double step = cycle > 1e-6f ? seconds * state.Speed / cycle : state.Loop ? 0 : 1;
                entry.Before = entry.Time;
                entry.Time = state.Loop ? entry.Time + step : Math.Min(1, entry.Time + step);
            }
            if (layer.Fading)
            {
                layer.Progress = Math.Min(1, layer.Progress + seconds / layer.Duration);
                Fade(layer);
            }
            if (l == 0) RootDelta = Travel(compiled, layer);
            if (Choose(compiled, layer) is { } transition) Begin(layer, transition);
        }
        for (int i = 0; i < _parameters.Length; i++)
            if (_graph.Parameters[i].Kind == ParameterKind.Trigger) _parameters[i] = 0;
    }

    private RootStep Travel(AnimatorGraph.CompiledLayer compiled, LayerRuntime layer)
    {
        var move = Vector2.Zero;
        float turn = 0;
        void Add(MotionClip clip, in Entry entry, float weight)
        {
            if (clip.Root == null || weight <= 0) return;
            var step = clip.Root.Between(entry.Before, entry.Time);
            move += step.Move * weight;
            turn += step.Turn * weight;
        }
        for (int i = 0; i < layer.Count; i++)
        {
            ref readonly var entry = ref layer.Entries[i];
            if (compiled.States[entry.State].Motion is not { } motion) continue;
            if (motion.Points == null)
            {
                Add(motion.Clips[0], entry, entry.Weight);
                continue;
            }
            motion.Weights(new(_parameters[motion.X], _parameters[motion.Y]), _weights);
            for (int c = 0; c < motion.Clips.Length; c++) Add(motion.Clips[c], entry, entry.Weight * _weights[c]);
        }
        return new(move, turn);
    }

    private AnimatorGraph.CompiledTransition? Choose(AnimatorGraph.CompiledLayer compiled, LayerRuntime layer)
    {
        double time = 0;
        for (int i = 0; i < layer.Count; i++)
            if (layer.Entries[i].State == layer.Current) time = layer.Entries[i].Time;
        // Any-state transitions take priority and never restart the current state.
        foreach (var t in compiled.Any)
            if (t.To != layer.Current && Passes(t, time)) return t;
        foreach (var t in compiled.From[layer.Current])
            if (Passes(t, time)) return t;
        return null;
    }

    private bool Passes(AnimatorGraph.CompiledTransition t, double time)
    {
        if (t.ExitTime is { } exit && time < exit) return false;
        foreach (var (p, test, threshold) in t.Conditions)
        {
            float v = _parameters[p];
            bool pass = test switch
            {
                ConditionTest.Greater => v > threshold,
                ConditionTest.Less => v < threshold,
                ConditionTest.True => v >= .5f,
                _ => v < .5f
            };
            if (!pass) return false;
        }
        return true;
    }

    private static void Begin(LayerRuntime layer, AnimatorGraph.CompiledTransition t)
    {
        double phase = 0;
        if (t.MatchPhase)
            for (int i = 0; i < layer.Count; i++)
                if (layer.Entries[i].State == layer.Current) phase = layer.Entries[i].Time - Math.Floor(layer.Entries[i].Time);
        int target = -1;
        for (int i = 0; i < layer.Count; i++)
            if (layer.Entries[i].State == t.To) target = i;
        if (target < 0)
        {
            if (layer.Count == layer.Entries.Length)
            {
                // Drop the faintest fading state and give its weight to the rest.
                int faint = 0;
                for (int i = 1; i < layer.Count; i++)
                    if (layer.Entries[i].Weight < layer.Entries[faint].Weight) faint = i;
                float lost = layer.Entries[faint].Weight;
                layer.Entries[faint] = layer.Entries[--layer.Count];
                for (int i = 0; i < layer.Count; i++) layer.Entries[i].Weight /= 1 - lost;
            }
            target = layer.Count++;
            layer.Entries[target] = new Entry { State = t.To, Time = phase, Weight = 0 };
        }
        layer.Current = t.To;
        for (int i = 0; i < layer.Count; i++) layer.Entries[i].From = layer.Entries[i].Weight;
        layer.Progress = 0;
        layer.Duration = t.Duration;
        layer.Fading = true;
        if (t.Duration == 0)
        {
            layer.Progress = 1;
            Fade(layer);
        }
    }

    private static void Fade(LayerRuntime layer)
    {
        // A smoothstep ramp starts and ends each fade with zero slope. Weights always sum to one, and a
        // fade that interrupts another continues from the weights it found.
        float s = layer.Progress * layer.Progress * (3 - 2 * layer.Progress);
        for (int i = 0; i < layer.Count; i++)
        {
            ref var e = ref layer.Entries[i];
            e.Weight = e.State == layer.Current ? e.From + (1 - e.From) * s : e.From * (1 - s);
        }
        if (layer.Progress < 1) return;
        int kept = 0;
        for (int i = 0; i < layer.Count; i++)
            if (layer.Entries[i].State == layer.Current) layer.Entries[kept++] = layer.Entries[i] with { Weight = 1, From = 1 };
        layer.Count = kept;
        layer.Fading = false;
    }

    /// <summary>
    /// Write the blended local pose into a pose of the same rig and deform it. The pose keeps its shape weights
    /// unless a clip of the graph moves a shape.
    /// </summary>
    public void Apply(SkinPose pose)
    {
        ArgumentNullException.ThrowIfNull(pose);
        if (pose.Model != _graph.Model) throw new ArgumentException("The pose belongs to another rig.", nameof(pose));
        Evaluate();
        if (_graph.AnimatesMorphs) pose.SetLocal(_result, _morphResult);
        else pose.SetLocal(_result);
    }

    /// <summary>Copy the blended local transforms, one per bone, without deforming anything.</summary>
    public void Evaluate(Span<Bone> local)
    {
        if (local.Length != _result.Length) throw new ArgumentException("Expected one transform per bone.", nameof(local));
        Evaluate();
        _result.CopyTo(local);
    }

    /// <summary>Copy the blended local transforms and the weights of the rig's <see cref="SkinnedModel.Morphs"/>.</summary>
    public void Evaluate(Span<Bone> local, Span<float> morphs)
    {
        if (morphs.Length != _morphResult.Length) throw new ArgumentException("Expected one weight per shape of the rig.", nameof(morphs));
        Evaluate(local);
        _morphResult.CopyTo(morphs);
    }

    private void Evaluate()
    {
        var bind = _graph.Model.Bones;
        var rested = _graph.Model.MorphDefaults;
        for (int l = 0; l < _layers.Length; l++)
        {
            var layer = _layers[l];
            var compiled = _graph.Layers[l];
            Clear();
            float total = 0;
            for (int i = 0; i < layer.Count; i++)
            {
                ref readonly var e = ref layer.Entries[i];
                var state = compiled.States[e.State];
                if (e.Weight <= 0 || state.Motion == null && l > 0) continue;
                total += e.Weight;
                if (state.Motion == null)
                {
                    _graph.Model.Reset(_scratch);
                    _graph.Model.Reset(_morphScratch);
                    Add(e.Weight);
                }
                else Accumulate(state, e.Time, e.Weight);
            }
            var target = l == 0 ? _result : _layer;
            Resolve(target);
            float alpha = l == 0 ? 1 : Math.Min(1, total) * layer.Weight;
            if (alpha <= 0) continue;
            for (int m = 0; m < _morphResult.Length; m++)
            {
                float above = _total > 0 ? _morphSum[m] / _total : rested[m], a = alpha * compiled.MorphWeight;
                if (l == 0) _morphResult[m] = above;
                else if (compiled.Blend == LayerBlend.Additive) _morphResult[m] += (above - rested[m]) * a;
                else _morphResult[m] = float.Lerp(_morphResult[m], above, a);
            }
            if (l == 0) continue;
            var mask = compiled.Mask;
            for (int b = 0; b < _result.Length; b++)
            {
                float a = alpha * (mask?[b] ?? 1);
                if (a <= 0) continue;
                var below = _result[b];
                var above = _layer[b];
                if (compiled.Blend == LayerBlend.Additive)
                {
                    var rest = bind[b];
                    var delta = Quaternion.Normalize(Quaternion.Slerp(Quaternion.Identity,
                        Quaternion.Inverse(rest.Rotation) * above.Rotation, a));
                    _result[b] = below with
                    {
                        Translation = below.Translation + (above.Translation - rest.Translation) * a,
                        Rotation = Quaternion.Normalize(below.Rotation * delta),
                        Scale = below.Scale * Vector3.Lerp(Vector3.One, above.Scale / Safe(rest.Scale), a)
                    };
                }
                else
                {
                    _result[b] = below with
                    {
                        Translation = Vector3.Lerp(below.Translation, above.Translation, a),
                        Rotation = Quaternion.Normalize(Quaternion.Slerp(below.Rotation, above.Rotation, a)),
                        Scale = Vector3.Lerp(below.Scale, above.Scale, a)
                    };
                }
            }
        }
    }

    private static Vector3 Safe(Vector3 v) => new(v.X == 0 ? 1 : v.X, v.Y == 0 ? 1 : v.Y, v.Z == 0 ? 1 : v.Z);

    private void Accumulate(AnimatorGraph.CompiledState state, double time, float weight)
    {
        var motion = state.Motion!;
        double phase = state.Loop ? time - Math.Floor(time) : Math.Clamp(time, 0, 1);
        if (motion.Points == null)
        {
            Sample(motion.Clips[0], phase);
            Add(weight);
            return;
        }
        motion.Weights(new(_parameters[motion.X], _parameters[motion.Y]), _weights);
        for (int i = 0; i < motion.Clips.Length; i++)
        {
            float w = _weights[i];
            if (w < 1e-5f) continue;
            Sample(motion.Clips[i], phase);
            Add(weight * w);
        }
    }

    private void Sample(MotionClip clip, double phase)
    {
        _graph.Model.Reset(_scratch);
        _graph.Model.Reset(_morphScratch);
        clip.Sample(_scratch, _morphScratch, (float)(phase * clip.Duration), loop: false);
    }

    private float _total;

    private void Clear()
    {
        Array.Clear(_translation);
        Array.Clear(_scale);
        Array.Clear(_rotation);
        Array.Clear(_morphSum);
        _total = 0;
    }

    private void Add(float weight)
    {
        _total += weight;
        for (int m = 0; m < _morphSum.Length; m++) _morphSum[m] += _morphScratch[m] * weight;
        for (int b = 0; b < _scratch.Length; b++)
        {
            ref readonly var bone = ref _scratch[b];
            _translation[b] += bone.Translation * weight;
            _scale[b] += bone.Scale * weight;
            var q = bone.Rotation.AsVector4();
            // Keep every sample in the hemisphere of the first so opposite signs do not cancel.
            if (Vector4.Dot(_rotation[b], q) < 0) q = -q;
            _rotation[b] += q * weight;
        }
    }

    private void Resolve(Bone[] output)
    {
        var bind = _graph.Model.Bones;
        for (int b = 0; b < output.Length; b++)
        {
            var rest = bind[b];
            if (_total <= 0)
            {
                output[b] = rest;
                continue;
            }
            float length = _rotation[b].Length();
            output[b] = rest with
            {
                Translation = _translation[b] / _total,
                Scale = _scale[b] / _total,
                Rotation = length > 1e-6f ? (_rotation[b] / length).AsQuaternion() : rest.Rotation
            };
        }
    }

    /// <summary>Save parameters, states, times and fades. Restore into an animator of the same graph.</summary>
    public byte[] Capture()
    {
        using var stream = new MemoryStream();
        using (var w = new BinaryWriter(stream))
        {
            w.Write(Magic);
            w.Write(Time);
            w.Write(_parameters.Length);
            foreach (float p in _parameters) w.Write(p);
            w.Write(_layers.Length);
            foreach (var layer in _layers)
            {
                w.Write(layer.Current);
                w.Write(layer.Progress);
                w.Write(layer.Duration);
                w.Write(layer.Weight);
                w.Write(layer.Fading);
                w.Write(layer.Count);
                for (int i = 0; i < layer.Count; i++)
                {
                    ref readonly var e = ref layer.Entries[i];
                    w.Write(e.State);
                    w.Write(e.Time);
                    w.Write(e.Weight);
                    w.Write(e.From);
                }
            }
        }
        return stream.ToArray();
    }

    public void Restore(ReadOnlySpan<byte> data)
    {
        using var r = new BinaryReader(new MemoryStream(data.ToArray()));
        try
        {
            if (r.ReadUInt32() != Magic) throw new InvalidDataException("Not an animator snapshot.");
            double time = r.ReadDouble();
            if (!(time >= 0 && double.IsFinite(time)) || r.ReadInt32() != _parameters.Length)
                throw new InvalidDataException("The snapshot belongs to another graph.");
            var parameters = new float[_parameters.Length];
            for (int i = 0; i < parameters.Length; i++)
                if (!float.IsFinite(parameters[i] = r.ReadSingle())) throw new InvalidDataException("Invalid parameter.");
            if (r.ReadInt32() != _layers.Length) throw new InvalidDataException("The snapshot belongs to another graph.");
            var layers = new (int Current, float Progress, float Duration, float Weight, bool Fading, Entry[] Entries)[_layers.Length];
            for (int l = 0; l < layers.Length; l++)
            {
                int states = _graph.Layers[l].States.Length;
                int current = r.ReadInt32();
                float progress = r.ReadSingle(), duration = r.ReadSingle(), weight = r.ReadSingle();
                bool fading = r.ReadBoolean();
                int count = r.ReadInt32();
                if ((uint)current >= states || (uint)(count - 1) >= MaxActive || !(progress is >= 0 and <= 1) ||
                    !(weight is >= 0 and <= 1) || fading && !(duration > 0))
                    throw new InvalidDataException("Invalid animator layer.");
                var entries = new Entry[count];
                for (int i = 0; i < count; i++)
                {
                    entries[i] = new Entry { State = r.ReadInt32(), Time = r.ReadDouble(), Weight = r.ReadSingle(), From = r.ReadSingle() };
                    if ((uint)entries[i].State >= states || !double.IsFinite(entries[i].Time) ||
                        !(entries[i].Weight is >= 0 and <= 1) || !(entries[i].From is >= 0 and <= 1))
                        throw new InvalidDataException("Invalid animator state.");
                }
                layers[l] = (current, progress, duration, weight, fading, entries);
            }
            if (r.BaseStream.Position != r.BaseStream.Length) throw new InvalidDataException("Trailing animator data.");
            parameters.CopyTo(_parameters, 0);
            for (int l = 0; l < layers.Length; l++)
            {
                var (current, progress, duration, weight, fading, entries) = layers[l];
                var layer = _layers[l];
                layer.Current = current;
                layer.Progress = progress;
                layer.Duration = duration;
                layer.Weight = weight;
                layer.Fading = fading;
                layer.Count = entries.Length;
                entries.CopyTo(layer.Entries, 0);
            }
            Time = time;
            RootDelta = default;
        }
        catch (EndOfStreamException)
        {
            throw new InvalidDataException("Truncated animator snapshot.");
        }
    }
}

/// <summary>
/// Measures how far a foot slides while it should be planted. Feed it the foot's world position every
/// tick. A foot is in contact while it is at or below <see cref="ContactHeight"/> above the ground plane
/// and its height changes no faster than <see cref="VerticalSpeed"/>, which excludes the tick a fast
/// foot touches down or lifts off between two samples.
/// </summary>
public sealed class FootSlide(float contactHeight, float ground = 0, float verticalSpeed = .25f)
{
    private Vector3 _last;
    private bool _planted;

    public float ContactHeight { get; } = contactHeight;
    public float VerticalSpeed { get; } = verticalSpeed;
    /// <summary>Horizontal distance travelled while in contact on consecutive samples.</summary>
    public float Distance { get; private set; }
    /// <summary>The largest horizontal speed in contact, in units per second.</summary>
    public float MaxSpeed { get; private set; }
    public int ContactSamples { get; private set; }

    /// <summary>Whether the last sample counted as contact with the one before it.</summary>
    public bool InContact { get; private set; }

    public void Add(Vector3 position, float seconds)
    {
        if (!(seconds > 0)) throw new ArgumentOutOfRangeException(nameof(seconds));
        bool planted = position.Y - ground <= ContactHeight;
        InContact = planted && _planted && MathF.Abs(position.Y - _last.Y) <= VerticalSpeed * seconds;
        if (InContact)
        {
            float d = new Vector2(position.X - _last.X, position.Z - _last.Z).Length();
            Distance += d;
            MaxSpeed = MathF.Max(MaxSpeed, d / seconds);
            ContactSamples++;
        }
        _planted = planted;
        _last = position;
    }

    /// <summary>Everything the meter remembers, for checkpoints.</summary>
    public FootSlideState Snapshot
    {
        get => new(_last, _planted, InContact, Distance, MaxSpeed, ContactSamples);
        set => (_last, _planted, InContact, Distance, MaxSpeed, ContactSamples) = value;
    }

    /// <summary>Forget the last sample, such as after a teleport or seek, but keep the totals.</summary>
    public void Break() => _planted = InContact = false;

    public void Clear()
    {
        Distance = MaxSpeed = 0;
        ContactSamples = 0;
        _planted = InContact = false;
    }
}

public readonly record struct FootSlideState(Vector3 Last, bool Planted, bool InContact, float Distance, float MaxSpeed,
    int ContactSamples);
