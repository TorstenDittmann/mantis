using System.Numerics;
using System.Text;
using System.Text.Json;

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
    /// <summary>Draw selector for a surface shader on a mesh that also has SurfaceMaps.</summary>
    public const int MappedShaderId = 11;

    private readonly Vector4[] _defaults;
    private readonly string[] _names;
    private readonly byte[] _spirv;
    private readonly byte[]? _mappedSpirv;

    /// <summary>Wrap prepared code. Games load it through Assets.Surface rather than calling this.</summary>
    /// <param name="name">Asset ID used in diagnostics.</param>
    /// <param name="parameters">Parameter names in uniform order.</param>
    /// <param name="defaults">One default value per parameter.</param>
    /// <param name="spirv">Vulkan fragment module for the engine's custom vertex stage.</param>
    /// <param name="msl">Metal fragment source with entry point main0.</param>
    /// <param name="glsl">Surface function and parameter macros appended to the WebGL template.</param>
    /// <param name="mappedSpirv">Optional Vulkan module compiled with MAPPED, for meshes with SurfaceMaps.</param>
    /// <param name="mappedMsl">Metal source of the mapped module. Give both mapped forms or neither.</param>
    public SurfaceShader(string name, IReadOnlyList<string> parameters, IReadOnlyList<Vector4> defaults,
        byte[] spirv, string msl, string glsl, byte[]? mappedSpirv = null, string? mappedMsl = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(defaults);
        ArgumentNullException.ThrowIfNull(spirv);
        ArgumentException.ThrowIfNullOrWhiteSpace(msl);
        ArgumentException.ThrowIfNullOrWhiteSpace(glsl);
        if (parameters.Count > ParameterLimit || defaults.Count != parameters.Count)
            throw new ArgumentException($"Expected at most {ParameterLimit} parameters, each with one default.");
        for (int i = 0; i < parameters.Count; i++)
        {
            if (!IsName(parameters[i]))
                throw new ArgumentException($"Invalid surface parameter name '{parameters[i]}'.", nameof(parameters));
            for (int j = 0; j < i; j++)
                if (parameters[i] == parameters[j])
                    throw new ArgumentException($"Duplicate surface parameter '{parameters[i]}'.", nameof(parameters));
            Finite(defaults[i], nameof(defaults));
        }
        if (!IsSpirv(spirv))
            throw new ArgumentException("Expected a SPIR-V module.", nameof(spirv));
        if ((mappedSpirv == null) != (mappedMsl == null))
            throw new ArgumentException("Give both mapped forms or neither.", nameof(mappedSpirv));
        if (mappedSpirv != null && !IsSpirv(mappedSpirv))
            throw new ArgumentException("Expected a SPIR-V module.", nameof(mappedSpirv));
        if (mappedMsl != null) ArgumentException.ThrowIfNullOrWhiteSpace(mappedMsl);
        Name = name;
        _names = [.. parameters];
        Parameters = Array.AsReadOnly(_names);
        _defaults = [.. defaults];
        _spirv = [.. spirv];
        Msl = msl;
        Glsl = glsl;
        _mappedSpirv = mappedSpirv == null ? null : [.. mappedSpirv];
        MappedMsl = mappedMsl;
    }

    // SPIR-V starts with the magic number and holds 32-bit words.
    private static bool IsSpirv(byte[] code) =>
        code.Length >= 20 && code.Length % 4 == 0 && BitConverter.ToUInt32(code) == 0x07230203;

    public string Name { get; }
    public IReadOnlyList<string> Parameters { get; }
    public ReadOnlySpan<byte> Spirv => _spirv;
    public string Msl { get; }
    public string Glsl { get; }
    /// <summary>
    /// True when the native forms include the variant that starts from SurfaceMaps samples.
    /// WebGL builds that variant from Glsl. Files prepared before this variant existed lack it.
    /// </summary>
    public bool HasMappedVariant => _mappedSpirv != null;
    public ReadOnlySpan<byte> MappedSpirv => _mappedSpirv;
    public string? MappedMsl { get; }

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
    private const int MaxFileBytes = 4 * 1024 * 1024;

    /// <summary>Write the prepared JSON form read by <see cref="Load"/>.</summary>
    public void Save(Stream output)
    {
        using var json = new Utf8JsonWriter(output, new JsonWriterOptions { Indented = true });
        json.WriteStartObject();
        json.WriteString("format", Format);
        json.WriteString("name", Name);
        json.WriteStartArray("parameters");
        for (int i = 0; i < _names.Length; i++)
        {
            json.WriteStartObject();
            json.WriteString("name", _names[i]);
            json.WriteStartArray("default");
            var d = _defaults[i];
            foreach (float v in (ReadOnlySpan<float>)[d.X, d.Y, d.Z, d.W]) json.WriteNumberValue(v);
            json.WriteEndArray();
            json.WriteEndObject();
        }
        json.WriteEndArray();
        json.WriteString("glsl", Glsl);
        json.WriteString("msl", Msl);
        json.WriteBase64String("spirv", _spirv);
        if (_mappedSpirv != null)
        {
            json.WriteString("mappedMsl", MappedMsl);
            json.WriteBase64String("mappedSpirv", _mappedSpirv);
        }
        json.WriteEndObject();
        json.Flush();
        output.WriteByte((byte)'\n');
    }

    /// <summary>Read a prepared surface. Throws InvalidDataException for a malformed file.</summary>
    public static SurfaceShader Load(Stream input)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int count;
        while ((count = input.Read(chunk)) > 0)
        {
            if (buffer.Length + count > MaxFileBytes) throw new InvalidDataException("Prepared surface exceeds 4 MiB.");
            buffer.Write(chunk, 0, count);
        }
        try
        {
            using var doc = JsonDocument.Parse(buffer.ToArray(), new JsonDocumentOptions { AllowDuplicateProperties = false });
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object || Text(root, "format") != Format)
                throw new InvalidDataException($"Expected a {Format} file.");
            var names = new List<string>();
            var defaults = new List<Vector4>();
            foreach (var parameter in root.GetProperty("parameters").EnumerateArray())
            {
                names.Add(Text(parameter, "name"));
                var values = parameter.GetProperty("default");
                if (values.GetArrayLength() != 4) throw new InvalidDataException("Expected four default values.");
                defaults.Add(new Vector4(values[0].GetSingle(), values[1].GetSingle(), values[2].GetSingle(), values[3].GetSingle()));
            }
            bool mapped = root.TryGetProperty("mappedSpirv", out var mappedSpirv);
            return new SurfaceShader(Text(root, "name"), names, defaults, root.GetProperty("spirv").GetBytesFromBase64(),
                Text(root, "msl"), Text(root, "glsl"), mapped ? mappedSpirv.GetBytesFromBase64() : null,
                mapped || root.TryGetProperty("mappedMsl", out _) ? Text(root, "mappedMsl") : null);
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or FormatException or ArgumentException or InvalidOperationException)
        {
            throw new InvalidDataException("Invalid prepared surface. " + e.Message, e);
        }

        static string Text(JsonElement element, string name) =>
            element.GetProperty(name).GetString() ?? throw new InvalidDataException($"Expected string '{name}'.");
    }

    /// <summary>Lowercase-first ASCII letters and digits. GLSL reserves gl_ and Mantis reserves the mantis prefix.</summary>
    public static bool IsName(string? name) =>
        name is { Length: > 0 and <= 32 } && char.IsAsciiLetterLower(name[0]) &&
        name.All(c => char.IsAsciiLetterOrDigit(c)) &&
        !name.StartsWith("mantis", StringComparison.Ordinal);

    internal static void Finite(Vector4 value, string argument)
    {
        if (!float.IsFinite(value.X) || !float.IsFinite(value.Y) || !float.IsFinite(value.Z) || !float.IsFinite(value.W))
            throw new ArgumentOutOfRangeException(argument, "Expected finite surface parameters.");
    }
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
