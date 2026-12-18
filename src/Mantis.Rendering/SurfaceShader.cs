using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// A project surface function prepared offline for every backend. The engine's lit template
/// fills a Surface from the material factors and calls the function before lighting.
/// Create instances with <see cref="CreateMaterial"/>. See docs/surface-shaders.md.
/// </summary>
public sealed class SurfaceShader
{
    /// <summary>Named vec4 inputs shared by every draw of one material instance.</summary>
    public const int ParameterLimit = 4;
    // Draw selector after PbrMaterial (8) and SurfaceMaps (9).
    public const int ShaderId = 10;

    private readonly Vector4[] _defaults;
    private readonly string[] _names;
    private readonly byte[] _spirv;

    /// <summary>Wrap prepared code. Games load it through Assets.Surface rather than calling this.</summary>
    /// <param name="name">Asset ID used in diagnostics.</param>
    /// <param name="parameters">Parameter names in uniform order.</param>
    /// <param name="defaults">One default value per parameter.</param>
    /// <param name="spirv">Vulkan fragment module for the engine's custom vertex stage.</param>
    /// <param name="msl">Metal fragment source with entry point main0.</param>
    /// <param name="glsl">Surface function and parameter macros appended to the WebGL template.</param>
    public SurfaceShader(string name, IReadOnlyList<string> parameters, IReadOnlyList<Vector4> defaults,
        byte[] spirv, string msl, string glsl)
    {
        PreparedProgram.Validate("surface", ParameterLimit, name, parameters, defaults, spirv, msl, glsl);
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

    /// <summary>The value a new material instance assigns to a parameter.</summary>
    public Vector4 Default(string parameter) => _defaults[IndexOf(parameter)];

    /// <summary>Create a reusable material instance with default parameters.</summary>
    public ShaderMaterial CreateMaterial(PbrMaterial factors)
    {
        var values = new Vector4[ParameterLimit];
        _defaults.CopyTo(values, 0);
        return new ShaderMaterial(this, factors, values);
    }

    internal int IndexOf(string parameter)
    {
        int index = Array.IndexOf(_names, parameter);
        return index >= 0 ? index : throw new KeyNotFoundException(
            $"Surface '{Name}' has no parameter '{parameter}'. Declared: {string.Join(", ", Parameters)}.");
    }

    /// <summary>Format tag of a prepared surface file.</summary>
    public const string Format = "mantis.surface/1";

    /// <summary>Write the prepared JSON form read by <see cref="Load"/>.</summary>
    public void Save(Stream output) => PreparedProgram.Save(output, Format, Name, _names, _defaults, _spirv, Msl, Glsl);

    /// <summary>Read a prepared surface. Throws InvalidDataException for a malformed file.</summary>
    public static SurfaceShader Load(Stream input)
    {
        var (name, names, defaults, spirv, msl, glsl) = PreparedProgram.Read(input, Format, "surface");
        try { return new SurfaceShader(name, names, defaults, spirv, msl, glsl); }
        catch (ArgumentException e) { throw new InvalidDataException("Invalid prepared surface. " + e.Message, e); }
    }

    /// <summary>Lowercase-first ASCII letters and digits. GLSL reserves gl_ and Mantis reserves the mantis prefix.</summary>
    public static bool IsName(string? name) =>
        name is { Length: > 0 and <= 32 } && char.IsAsciiLetterLower(name[0]) &&
        name.All(c => char.IsAsciiLetterOrDigit(c)) &&
        !name.StartsWith("mantis", StringComparison.Ordinal);

    internal static void Finite(Vector4 value, string argument) => PreparedProgram.Finite(value, argument, "surface");
}

/// <summary>
/// An immutable material instance: one surface shader, its PBR factors and parameter values.
/// Share an instance across meshes and derive variants with With. Each draw's Instance.Color
/// reaches the surface function separately as a per-instance override.
/// </summary>
public sealed class ShaderMaterial
{
    private readonly Vector4[] _values;

    internal ShaderMaterial(SurfaceShader shader, PbrMaterial factors, Vector4[] values)
    {
        if (factors.Region is null) factors.Validate(Atlas.White);
        for (int i = 0; i < values.Length; i++) SurfaceShader.Finite(values[i], nameof(values));
        Shader = shader;
        Factors = factors;
        _values = values;
    }

    public SurfaceShader Shader { get; }
    /// <summary>Starting values for the Surface struct, including an optional packed atlas region.</summary>
    public PbrMaterial Factors { get; }

    public Vector4 this[string parameter] => _values[Shader.IndexOf(parameter)];

    /// <summary>Four vec4 values in uniform order. Unused entries are zero.</summary>
    public ReadOnlySpan<Vector4> Values => _values;

    /// <summary>Return a new instance with one parameter replaced. This instance is unchanged.</summary>
    public ShaderMaterial With(string parameter, Vector4 value)
    {
        var values = (Vector4[])_values.Clone();
        values[Shader.IndexOf(parameter)] = value;
        return new ShaderMaterial(Shader, Factors, values);
    }

    /// <inheritdoc cref="With(string, Vector4)"/>
    public ShaderMaterial With(string parameter, float value) => With(parameter, new Vector4(value, 0, 0, 0));

    /// <summary>Return a new instance with different factors and the same parameters.</summary>
    public ShaderMaterial With(PbrMaterial factors) => new(Shader, factors, (Vector4[])_values.Clone());
}
