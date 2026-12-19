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

    /// <summary>Wrap prepared code. Games load it through Assets.Surface rather than calling this.</summary>
    /// <param name="name">Asset ID used in diagnostics.</param>
    /// <param name="parameters">Parameter names in uniform order.</param>
    /// <param name="defaults">One default value per parameter.</param>
    /// <param name="wgsl">WebGPU fragment module for the engine's custom vertex stage, with entry point main.</param>
    /// <param name="glsl">Surface function and parameter macros appended to the WebGL template.</param>
    /// <param name="mappedWgsl">Optional module compiled with MAPPED, for meshes with SurfaceMaps.</param>
    /// <param name="vertex">Optional vertex function compiled into every program that draws the mesh.</param>
    /// <param name="unlit">True when the code is an unlit function, void unlit(inout Unlit u, SurfaceInput i).</param>
    public SurfaceShader(string name, IReadOnlyList<string> parameters, IReadOnlyList<Vector4> defaults,
        string wgsl, string glsl, string? mappedWgsl = null, SurfaceVertex? vertex = null, bool unlit = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(defaults);
        ArgumentException.ThrowIfNullOrWhiteSpace(glsl);
        PreparedProgram.CheckWgsl(wgsl, nameof(wgsl));
        if (mappedWgsl != null) PreparedProgram.CheckWgsl(mappedWgsl, nameof(mappedWgsl));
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
        Name = name;
        _names = [.. parameters];
        Parameters = Array.AsReadOnly(_names);
        _defaults = [.. defaults];
        Wgsl = wgsl;
        Glsl = glsl;
        MappedWgsl = mappedWgsl;
        Vertex = vertex;
        Unlit = unlit;
    }

    public string Name { get; }
    public IReadOnlyList<string> Parameters { get; }
    public string Wgsl { get; }
    public string Glsl { get; }
    /// <summary>
    /// True when the native forms include the variant that starts from SurfaceMaps samples.
    /// WebGL builds that variant from Glsl.
    /// </summary>
    public bool HasMappedVariant => MappedWgsl != null;
    public string? MappedWgsl { get; }
    /// <summary>
    /// The project vertex function, or null when the mesh keeps the engine's vertex stage.
    /// It moves vertices in the color, transparent, shadow, depth and motion programs alike.
    /// </summary>
    public SurfaceVertex? Vertex { get; }
    /// <summary>
    /// True for an unlit function. Its color skips the sun, local lights, shadows, the environment and
    /// weather, and reaches the image scaled only by exposure and, if the material state asks, haze.
    /// </summary>
    public bool Unlit { get; }

    /// <summary>The value a new material instance assigns to a parameter.</summary>
    public Vector4 Default(string parameter) => _defaults[IndexOf(parameter)];

    /// <summary>Create a reusable material instance with default parameters.</summary>
    public ShaderMaterial CreateMaterial(PbrMaterial factors, MaterialState state = default)
    {
        var values = new Vector4[ParameterLimit];
        _defaults.CopyTo(values, 0);
        return new ShaderMaterial(this, factors, values, state);
    }

    internal int IndexOf(string parameter)
    {
        int index = Array.IndexOf(_names, parameter);
        return index >= 0 ? index : throw new KeyNotFoundException(
            $"Surface '{Name}' has no parameter '{parameter}'. Declared: {string.Join(", ", Parameters)}.");
    }

    /// <summary>Format tag of a prepared surface file.</summary>
    public const string Format = "mantis.surface/2";
    private const int MaxFileBytes = 4 * 1024 * 1024;

    /// <summary>Write the prepared JSON form read by <see cref="Load"/>.</summary>
    public void Save(Stream output)
    {
        using var json = new Utf8JsonWriter(output, new JsonWriterOptions { Indented = true });
        json.WriteStartObject();
        json.WriteString("format", Format);
        json.WriteString("name", Name);
        // Lit files keep their exact bytes. An SDK that predates unlit functions rejects the field.
        if (Unlit) json.WriteString("lighting", "unlit");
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
        json.WriteString("wgsl", Wgsl);
        if (MappedWgsl != null) json.WriteString("mappedWgsl", MappedWgsl);
        if (Vertex != null)
        {
            json.WriteStartObject("vertex");
            json.WriteString("glsl", Vertex.Glsl);
            foreach (var (key, code) in Vertex.Programs) json.WriteString(key, code);
            json.WriteEndObject();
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
                throw new InvalidDataException($"Expected a {Format} file. Run mantis prepare again.");
            var names = new List<string>();
            var defaults = new List<Vector4>();
            foreach (var parameter in root.GetProperty("parameters").EnumerateArray())
            {
                names.Add(Text(parameter, "name"));
                var values = parameter.GetProperty("default");
                if (values.GetArrayLength() != 4) throw new InvalidDataException("Expected four default values.");
                defaults.Add(new Vector4(values[0].GetSingle(), values[1].GetSingle(), values[2].GetSingle(), values[3].GetSingle()));
            }
            bool unlit = false;
            if (root.TryGetProperty("lighting", out _))
                unlit = Text(root, "lighting") == "unlit"
                    ? true : throw new InvalidDataException("Expected lighting 'unlit'. Run mantis prepare again.");
            SurfaceVertex? vertex = null;
            if (root.TryGetProperty("vertex", out var stage))
            {
                var programs = SurfaceVertex.Keys.Select(key => Text(stage, key)).ToArray();
                vertex = new SurfaceVertex(Text(stage, "glsl"), programs[0], programs[1], programs[2], programs[3],
                    programs[4], programs[5], programs[6]);
            }
            return new SurfaceShader(Text(root, "name"), names, defaults, Text(root, "wgsl"), Text(root, "glsl"),
                root.TryGetProperty("mappedWgsl", out _) ? Text(root, "mappedWgsl") : null, vertex, unlit);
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
/// A prepared project vertex function: void vertex(inout Vertex v, VertexInput i). One WGSL vertex
/// module per engine program, so a moved vertex lands in the same place in every pass.
/// </summary>
public sealed class SurfaceVertex
{
    /// <summary>JSON keys of the programs in a prepared surface file, in constructor order.</summary>
    internal static readonly string[] Keys = ["color", "mapped", "shadow", "cutout", "motion", "mappedMotion", "accumulate"];

    /// <param name="glsl">The vertex function and parameter macros, as appended to the template.</param>
    /// <param name="color">Vertex stage of the color and transparent programs.</param>
    /// <param name="mapped">Vertex stage of the color and transparent programs with SurfaceMaps.</param>
    /// <param name="shadow">Vertex stage of sun, local light and camera depth.</param>
    /// <param name="cutout">Vertex stage of depth with SurfaceMaps cutouts.</param>
    /// <param name="motion">Vertex stage of the motion vector pass.</param>
    /// <param name="mappedMotion">Vertex stage of the motion vector pass with SurfaceMaps.</param>
    /// <param name="accumulate">Vertex stage of the accumulation layer, for RenderPass.Accumulate batches.</param>
    public SurfaceVertex(string glsl, string color, string mapped, string shadow, string cutout, string motion,
        string mappedMotion, string accumulate)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(glsl);
        Glsl = glsl;
        Color = Check(color, nameof(color));
        Mapped = Check(mapped, nameof(mapped));
        Shadow = Check(shadow, nameof(shadow));
        Cutout = Check(cutout, nameof(cutout));
        Motion = Check(motion, nameof(motion));
        MappedMotion = Check(mappedMotion, nameof(mappedMotion));
        Accumulate = Check(accumulate, nameof(accumulate));

        static string Check(string wgsl, string argument)
        {
            PreparedProgram.CheckWgsl(wgsl, argument, "vertex");
            return wgsl;
        }
    }

    public string Glsl { get; }
    public string Color { get; }
    public string Mapped { get; }
    public string Shadow { get; }
    public string Cutout { get; }
    public string Motion { get; }
    public string MappedMotion { get; }
    public string Accumulate { get; }

    internal IEnumerable<(string Key, string Code)> Programs =>
        Keys.Zip([Color, Mapped, Shadow, Cutout, Motion, MappedMotion, Accumulate]);
}

/// <summary>
/// An immutable material instance: one surface shader, its PBR factors and parameter values.
/// Share an instance across meshes and derive variants with With. Each draw's Instance.Color
/// reaches the surface function separately as a per-instance override.
/// </summary>
public sealed class ShaderMaterial
{
    private readonly Vector4[] _values;

    internal ShaderMaterial(SurfaceShader shader, PbrMaterial factors, Vector4[] values, MaterialState state = default)
    {
        if (factors.Region is null) factors.Validate(Atlas.White);
        for (int i = 0; i < values.Length; i++) SurfaceShader.Finite(values[i], nameof(values));
        state.Validate();
        Shader = shader;
        Factors = factors;
        _values = values;
        State = state;
    }

    public SurfaceShader Shader { get; }
    /// <summary>Blending, depth, culling, fog and draw order. The default keeps the pass's state.</summary>
    public MaterialState State { get; }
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
        return new ShaderMaterial(Shader, Factors, values, State);
    }

    /// <inheritdoc cref="With(string, Vector4)"/>
    public ShaderMaterial With(string parameter, float value) => With(parameter, new Vector4(value, 0, 0, 0));

    /// <summary>Return a new instance with different factors and the same parameters.</summary>
    public ShaderMaterial With(PbrMaterial factors) => new(Shader, factors, (Vector4[])_values.Clone(), State);

    /// <summary>Return a new instance with different blending, depth, culling, fog or order.</summary>
    public ShaderMaterial With(MaterialState state) => new(Shader, Factors, (Vector4[])_values.Clone(), state);
}
