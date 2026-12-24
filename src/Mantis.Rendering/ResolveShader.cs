using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// A project resolve function prepared offline for every backend. The engine runs it on every
/// pixel of the main camera after the transparent pass and before the atmosphere and
/// post-processing. It reads the accumulation layer that <see cref="RenderPass.Accumulate"/>
/// batches add into, the camera depth and the view ray, and blends its result over the world.
/// Create effects with <see cref="CreateEffect"/> and assign one to <see cref="Scene.Resolve"/>.
/// See docs/accumulation.md.
/// </summary>
public sealed class ResolveShader
{
    /// <summary>Named vec4 inputs of one effect.</summary>
    public const int ParameterLimit = 8;
    /// <summary>Format tag of a prepared resolve file.</summary>
    public const string Format = "mantis.resolve/2";

    private readonly Vector4[] _defaults;
    private readonly string[] _names;

    /// <summary>Wrap prepared code. Games load it through Assets.Resolve rather than calling this.</summary>
    /// <param name="name">Asset ID used in diagnostics.</param>
    /// <param name="parameters">Parameter names in uniform order.</param>
    /// <param name="defaults">One default value per parameter.</param>
    /// <param name="wgsl">WebGPU fragment module for the engine's full-screen vertex stage, with entry point main.</param>
    /// <param name="glsl">Resolve function and parameter macros appended to the engine template.</param>
    public ResolveShader(string name, IReadOnlyList<string> parameters, IReadOnlyList<Vector4> defaults,
        string wgsl, string glsl)
    {
        PreparedProgram.Validate("resolve", ParameterLimit, name, parameters, defaults, wgsl, glsl);
        Name = name;
        _names = [.. parameters];
        Parameters = Array.AsReadOnly(_names);
        _defaults = [.. defaults];
        Wgsl = wgsl;
        Glsl = glsl;
    }

    public string Name { get; }
    public IReadOnlyList<string> Parameters { get; }
    public string Wgsl { get; }
    public string Glsl { get; }

    /// <summary>The value a new effect assigns to a parameter.</summary>
    public Vector4 Default(string parameter) => _defaults[IndexOf(parameter)];

    /// <summary>Create a reusable effect with default parameters.</summary>
    public ResolveEffect CreateEffect()
    {
        var values = new Vector4[ParameterLimit];
        _defaults.CopyTo(values, 0);
        return new ResolveEffect(this, values);
    }

    internal int IndexOf(string parameter)
    {
        int index = Array.IndexOf(_names, parameter);
        return index >= 0 ? index : throw new KeyNotFoundException(
            $"Resolve '{Name}' has no parameter '{parameter}'. Declared: {string.Join(", ", Parameters)}.");
    }

    /// <summary>Write the prepared JSON form read by <see cref="Load"/>.</summary>
    public void Save(Stream output) => PreparedProgram.Save(output, Format, Name, _names, _defaults, Wgsl, Glsl);

    /// <summary>Read a prepared resolve function. Throws InvalidDataException for a malformed file.</summary>
    public static ResolveShader Load(Stream input)
    {
        var (name, names, defaults, wgsl, glsl, _) = PreparedProgram.Read(input, Format, "resolve");
        try { return new ResolveShader(name, names, defaults, wgsl, glsl); }
        catch (ArgumentException e) { throw new InvalidDataException("Invalid prepared resolve. " + e.Message, e); }
    }
}

/// <summary>
/// An immutable resolve effect: one resolve function and its parameter values. Assign it to
/// <see cref="Scene.Resolve"/>. Derive variants with With, for example when the flow changes.
/// </summary>
public sealed class ResolveEffect
{
    private readonly Vector4[] _values;

    internal ResolveEffect(ResolveShader shader, Vector4[] values, int distanceLayer = 0)
    {
        for (int i = 0; i < values.Length; i++) PreparedProgram.Finite(values[i], nameof(values), "resolve");
        Shader = shader;
        _values = values;
        DistanceLayer = distanceLayer;
    }

    public ResolveShader Shader { get; }

    public Vector4 this[string parameter] => _values[Shader.IndexOf(parameter)];

    /// <summary>Eight vec4 values in uniform order. Unused entries are zero.</summary>
    public ReadOnlySpan<Vector4> Values => _values;

    /// <summary>Return a new effect with one parameter replaced. This effect is unchanged.</summary>
    public ResolveEffect With(string parameter, Vector4 value)
    {
        var values = (Vector4[])_values.Clone();
        values[Shader.IndexOf(parameter)] = value;
        return new ResolveEffect(Shader, values, DistanceLayer);
    }

    /// <inheritdoc cref="With(string, Vector4)"/>
    public ResolveEffect With(string parameter, float value) => With(parameter, new Vector4(value, 0, 0, 0));

    /// <summary>
    /// Return a new effect that takes the fog of <see cref="Scene.Atmosphere"/> at its own distance. Without this it takes
    /// the fog of the opaque surface behind it, so smoke in front of a distant hill fades with the hill. One channel of the
    /// accumulation layer holds a weight and another the weight times the distance from the eye, summed over the splats.
    /// </summary>
    /// <param name="distance">The channel of weight times distance, 0 to 3.</param>
    /// <param name="weight">The channel of the weight, 0 to 3.</param>
    public ResolveEffect AtDistance(int distance = 1, int weight = 0)
    {
        if (distance is < 0 or > 3) throw new ArgumentOutOfRangeException(nameof(distance), "Expected a channel from 0 to 3.");
        if (weight is < 0 or > 3) throw new ArgumentOutOfRangeException(nameof(weight), "Expected a channel from 0 to 3.");
        if (distance == weight) throw new ArgumentException("The distance and the weight need channels of their own.");
        return new ResolveEffect(Shader, _values, 1 + distance + 4 * weight);
    }

    // Zero, or the two channels of AtDistance as the fog program reads them.
    internal int DistanceLayer { get; }
}
