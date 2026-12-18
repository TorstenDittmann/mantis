using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// A project screen function prepared offline for every backend. The engine's post-process
/// template grades the world, applies the lens, then calls the function on every output pixel.
/// Create effects with <see cref="CreateEffect"/> and assign one to <see cref="Lens.Screen"/>.
/// See docs/screen-shaders.md.
/// </summary>
public sealed class ScreenShader
{
    /// <summary>Named vec4 inputs of one effect.</summary>
    public const int ParameterLimit = 8;
    /// <summary>Format tag of a prepared screen file.</summary>
    public const string Format = "mantis.screen/1";

    private readonly Vector4[] _defaults;
    private readonly string[] _names;
    private readonly byte[] _spirv;

    /// <summary>Wrap prepared code. Games load it through Assets.Screen rather than calling this.</summary>
    /// <param name="name">Asset ID used in diagnostics.</param>
    /// <param name="parameters">Parameter names in uniform order.</param>
    /// <param name="defaults">One default value per parameter.</param>
    /// <param name="spirv">Vulkan fragment module for the engine's post-process vertex stage.</param>
    /// <param name="msl">Metal fragment source with entry point main0.</param>
    /// <param name="glsl">Screen function and parameter macros appended to the WebGL template.</param>
    public ScreenShader(string name, IReadOnlyList<string> parameters, IReadOnlyList<Vector4> defaults,
        byte[] spirv, string msl, string glsl)
    {
        PreparedProgram.Validate("screen", ParameterLimit, name, parameters, defaults, spirv, msl, glsl);
        Name = name;
        _names = [.. parameters];
        Parameters = Array.AsReadOnly(_names);
        _defaults = [.. defaults];
        _spirv = [.. spirv];
        Msl = msl;
        Glsl = glsl;
    }

    public string Name { get; }
    public IReadOnlyList<string> Parameters { get; }
    public ReadOnlySpan<byte> Spirv => _spirv;
    public string Msl { get; }
    public string Glsl { get; }

    /// <summary>The value a new effect assigns to a parameter.</summary>
    public Vector4 Default(string parameter) => _defaults[IndexOf(parameter)];

    /// <summary>Create a reusable effect with default parameters.</summary>
    public ScreenEffect CreateEffect()
    {
        var values = new Vector4[ParameterLimit];
        _defaults.CopyTo(values, 0);
        return new ScreenEffect(this, values);
    }

    internal int IndexOf(string parameter)
    {
        int index = Array.IndexOf(_names, parameter);
        return index >= 0 ? index : throw new KeyNotFoundException(
            $"Screen '{Name}' has no parameter '{parameter}'. Declared: {string.Join(", ", Parameters)}.");
    }

    /// <summary>Write the prepared JSON form read by <see cref="Load"/>.</summary>
    public void Save(Stream output) => PreparedProgram.Save(output, Format, Name, _names, _defaults, _spirv, Msl, Glsl);

    /// <summary>Read a prepared screen function. Throws InvalidDataException for a malformed file.</summary>
    public static ScreenShader Load(Stream input)
    {
        var (name, names, defaults, spirv, msl, glsl) = PreparedProgram.Read(input, Format, "screen");
        try { return new ScreenShader(name, names, defaults, spirv, msl, glsl); }
        catch (ArgumentException e) { throw new InvalidDataException("Invalid prepared screen. " + e.Message, e); }
    }
}

/// <summary>
/// An immutable screen effect: one screen function and its parameter values. Assign it to
/// <see cref="Lens.Screen"/> on a scene or a camera view. Derive variants with With, for
/// example when a brightness setting changes.
/// </summary>
public sealed class ScreenEffect
{
    private readonly Vector4[] _values;

    internal ScreenEffect(ScreenShader shader, Vector4[] values)
    {
        for (int i = 0; i < values.Length; i++) PreparedProgram.Finite(values[i], nameof(values), "screen");
        Shader = shader;
        _values = values;
    }

    public ScreenShader Shader { get; }

    public Vector4 this[string parameter] => _values[Shader.IndexOf(parameter)];

    /// <summary>Eight vec4 values in uniform order. Unused entries are zero.</summary>
    public ReadOnlySpan<Vector4> Values => _values;

    /// <summary>Return a new effect with one parameter replaced. This effect is unchanged.</summary>
    public ScreenEffect With(string parameter, Vector4 value)
    {
        var values = (Vector4[])_values.Clone();
        values[Shader.IndexOf(parameter)] = value;
        return new ScreenEffect(Shader, values);
    }

    /// <inheritdoc cref="With(string, Vector4)"/>
    public ScreenEffect With(string parameter, float value) => With(parameter, new Vector4(value, 0, 0, 0));
}
