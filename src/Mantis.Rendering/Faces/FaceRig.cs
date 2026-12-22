namespace Mantis.Rendering;

/// <summary>
/// The face reaches an expression at a time in seconds. A null expression is the resting face, and a weight from 0
/// to 1 scales it.
/// </summary>
public readonly record struct ExpressionKey(float Seconds, string? Expression, float Weight = 1);

/// <summary>
/// The expressions and mouth shapes of one rig by name. Share it between characters. <see cref="Act"/> and
/// <see cref="Speak"/> make ordinary clips that move only the face, and <see cref="CreateFace"/> drives a character
/// in gameplay. See docs/faces.md.
/// </summary>
public sealed class FaceRig
{
    // Changes from the default weights, one entry per shape of the rig.
    private readonly Dictionary<string, int> _index = new(StringComparer.Ordinal);
    private readonly float[][] _expressions;
    private readonly float[]?[] _mouth = new float[]?[Enum.GetValues<Viseme>().Length];
    private readonly int[] _mouthMorphs;

    public SkinnedModel Model { get; }
    /// <summary>Names of the expressions.</summary>
    public IReadOnlyList<string> Expressions { get; }

    /// <summary>
    /// Without expressions or mouth shapes of its own, a rig uses the common ones its shape names match. See
    /// <see cref="FaceShapes"/>.
    /// </summary>
    public FaceRig(SkinnedModel model, IReadOnlyDictionary<string, FaceShape>? expressions = null,
        IReadOnlyDictionary<Viseme, FaceShape>? mouth = null)
    {
        ArgumentNullException.ThrowIfNull(model);
        Model = model;
        expressions ??= FaceShapes.FindExpressions(model) ?? new Dictionary<string, FaceShape>();
        mouth ??= FaceShapes.FindMouth(model) ?? new Dictionary<Viseme, FaceShape>();
        _expressions = new float[expressions.Count][];
        foreach (var (name, shape) in expressions)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Expected named expressions.", nameof(expressions));
            _expressions[_index.Count] = Changes(shape);
            _index.Add(name, _index.Count);
        }
        Expressions = Array.AsReadOnly(_index.Keys.ToArray());
        foreach (var (viseme, shape) in mouth)
        {
            if (!Enum.IsDefined(viseme)) throw new ArgumentException("Unknown mouth shape.", nameof(mouth));
            _mouth[(int)viseme] = Changes(shape);
        }
        _mouthMorphs = Used(_mouth);

        float[] Changes(FaceShape shape)
        {
            ArgumentNullException.ThrowIfNull(shape);
            var changes = new float[model.Morphs.Count];
            foreach (var (morph, weight) in shape.Morphs)
            {
                if (!float.IsFinite(weight)) throw new ArgumentException($"Shape '{morph}' needs a finite weight.");
                int m = model.FindMorph(morph);
                changes[m] = weight - model.MorphDefaults[m];
            }
            return changes;
        }
    }

    private static int[] Used(IEnumerable<float[]?> shapes) => [.. shapes.Where(s => s != null)
        .SelectMany(s => Enumerable.Range(0, s!.Length).Where(m => s[m] != 0)).Distinct().Order()];

    internal int Find(string expression) => _index.TryGetValue(expression, out int index)
        ? index : throw new KeyNotFoundException($"Unknown expression '{expression}'.");

    internal ReadOnlySpan<float> Shape(int expression) => _expressions[expression];

    /// <summary>
    /// A clip that moves the mouth through the cues of a spoken line. Second 0 of the clip is the start of the
    /// recording, so play both from the same moment without looping. The mouth takes about <paramref name="blend"/>
    /// seconds from one shape to the next, half of it before the cue, as lips move ahead of the sound. The clip ends at
    /// rest at <paramref name="seconds"/>, or at the last cue.
    /// </summary>
    public MotionClip Speak(string name, IReadOnlyList<MouthCue> cues, float? seconds = null, float blend = .1f)
    {
        ArgumentNullException.ThrowIfNull(cues);
        if (_mouthMorphs.Length == 0) throw new InvalidOperationException("The rig has no mouth shapes. Name them when creating the FaceRig.");
        if (!(blend >= 0 && float.IsFinite(blend))) throw new ArgumentOutOfRangeException(nameof(blend));
        // Two keys need some time between them, also for a mouth that snaps.
        blend = MathF.Max(blend, .002f);
        var line = new List<MouthCue>(cues.Count + 2);
        foreach (var cue in cues)
        {
            if (!float.IsFinite(cue.Seconds) || cue.Seconds < 0 || line.Count > 0 && cue.Seconds <= line[^1].Seconds ||
                !Enum.IsDefined(cue.Shape) || !(cue.Strength >= 0 && float.IsFinite(cue.Strength)))
                throw new ArgumentException("Expected mouth cues with increasing times and nonnegative strengths.", nameof(cues));
            if (line.Count == 0 && cue.Seconds > 0) line.Add(new(0, Viseme.Rest));
            line.Add(cue);
        }
        float end = seconds ?? (line.Count > 0 ? line[^1].Seconds : 0);
        if (!(end > 0 && float.IsFinite(end)) || line.Count > 0 && line[^1].Seconds > end)
            throw new ArgumentException("Expected a positive length that includes every cue.", nameof(seconds));
        if (line.Count == 0) line.Add(new(0, Viseme.Rest));
        // The last cue often marks the end itself. The closing blend finishes there instead of being centered on it.
        if (line[^1].Seconds == end) line.RemoveAt(line.Count - 1);

        var times = new List<float>();
        var shapes = new List<MouthCue>();
        void Key(float time, MouthCue shape)
        {
            // Neighboring blends of a short cue meet in one key.
            if (times.Count > 0 && time <= times[^1] + 1e-4f) return;
            times.Add(time);
            shapes.Add(shape);
        }
        Key(0, line[0]);
        for (int i = 0; i < line.Count; i++)
        {
            float length = (i + 1 < line.Count ? line[i + 1].Seconds : end) - line[i].Seconds;
            if (i + 1 == line.Count)
            {
                Key(end - MathF.Min(blend, length * .5f), line[i]);
                break;
            }
            float next = (i + 2 < line.Count ? line[i + 2].Seconds : end) - line[i + 1].Seconds;
            float half = .5f * MathF.Min(blend, MathF.Min(length, next));
            Key(line[i + 1].Seconds - half, line[i]);
            Key(line[i + 1].Seconds + half, line[i + 1]);
        }
        Key(end, new(end, Viseme.Rest));
        var keys = times.ToArray();
        return new MotionClip(name, [], [.. _mouthMorphs.Select(m => new MorphTrack(m, Interpolation.Linear, keys,
            [.. shapes.Select(s => Model.MorphDefaults[m] + (_mouth[(int)s.Shape]?[m] ?? 0) * s.Strength)]))]);
    }

    /// <summary>
    /// A clip that eases the face from one expression to the next. It moves only the shapes its expressions use.
    /// Repeat a key to hold an expression.
    /// </summary>
    public MotionClip Act(string name, params ExpressionKey[] keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        var faces = new float[]?[keys.Length];
        for (int k = 0; k < keys.Length; k++)
        {
            if (!(keys[k].Weight is >= 0 and <= 1)) throw new ArgumentException("Expected weights from 0 to 1.", nameof(keys));
            if (keys[k].Expression is { } expression) faces[k] = _expressions[Find(expression)];
        }
        float[] times = [.. keys.Select(k => k.Seconds)];
        // Flat tangents ease in and out of every key.
        return new MotionClip(name, [], [.. Used(faces).Select(m => new MorphTrack(m, Interpolation.CubicSpline, times,
            [.. keys.SelectMany((key, k) => new[] { 0, Model.MorphDefaults[m] + (faces[k]?[m] ?? 0) * key.Weight, 0 })]))]);
    }

    /// <summary>A face for one character, with the lines it can say, such as clips from <see cref="Speak"/>.</summary>
    public Face CreateFace(Blinking? blinking = null, params MotionClip[] lines) => new(this, blinking, lines);
}
