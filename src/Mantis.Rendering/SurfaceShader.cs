using System.Numerics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Mantis.Rendering;

/// <summary>
/// A project surface function prepared offline for every backend. The engine's lit template
/// fills a Surface from the material factors and calls the function before lighting.
/// Create instances with <see cref="CreateMaterial"/>. See docs/surface-shaders.md.
/// </summary>
public sealed partial class SurfaceShader
{
    /// <summary>Named vec4 inputs shared by every draw of one material instance.</summary>
    public const int ParameterLimit = 4;
    /// <summary>Named textures one function can declare. Shaders with textures draw without SurfaceMaps.</summary>
    public const int TextureLimit = 4;
    // Draw selector after PbrMaterial (8) and SurfaceMaps (9).
    public const int ShaderId = 10;
    /// <summary>Draw selector for a surface shader on a mesh that also has SurfaceMaps.</summary>
    public const int MappedShaderId = 11;
    // An unlit sky: the mesh follows the camera and sits on the far plane, like Surface.Sky.
    public const int SkyShaderId = 12;

    /// <summary>False for code from an SDK that kept only the environment in its texture.</summary>
    internal bool ReadsBakedLight { get; }
    /// <summary>False for code from an SDK whose sunlight was always white.</summary>
    internal bool ReadsSunLight { get; }
    /// <summary>False for code from an SDK with fixed haze colors and highlights of full strength.</summary>
    internal bool ReadsHazeColors { get; }
    /// <summary>False for a program that finds local shadows in the fixed atlas of four rows.</summary>
    internal bool ReadsShadowPool { get; }
    /// <summary>Whether the prepared code can read the heights of <see cref="Weather.Map"/>.</summary>
    internal bool ReadsRainMap { get; }
    // Scene.SmokeShadows.
    internal bool ReadsSmoke { get; }
    /// <summary>False for a surface prepared before <see cref="Scene.LiveReflections"/>.</summary>
    internal bool ReadsLiveReflections { get; }
    // The map of shadows from a CloudLayer.
    internal bool ReadsCloudMap { get; }
    // PbrMaterial.Translucency, from the draw block.
    internal bool ReadsTranslucency { get; }
    // PbrMaterial.Scatter and Hair, from the draw block.
    internal bool ReadsHairAndSkin { get; }
    // PbrMaterial.ClearCoat, which shares a vector of the draw block with Hair.
    internal bool ReadsClearCoat { get; }
    // LocalLight.Pattern.
    internal bool ReadsLampPatterns { get; }
    // Batch.Layers, from the draw block, and LocalLight's layers, falloff and area lights.
    internal bool ReadsLightLayers { get; }

    private readonly Vector4[] _defaults;
    private readonly string[] _names;

    /// <summary>Wrap prepared code. Games load it through Assets.Surface rather than calling this.</summary>
    /// <param name="name">Asset ID used in diagnostics.</param>
    /// <param name="parameters">Parameter names in uniform order.</param>
    /// <param name="defaults">One default value per parameter.</param>
    /// <param name="wgsl">WebGPU fragment module for the engine's custom vertex stage, with entry point main.</param>
    /// <param name="glsl">The GLSL source the module was compiled from, with its parameter macros. It tells which scene copies the function reads.</param>
    /// <param name="mappedWgsl">Optional module compiled with MAPPED, for meshes with SurfaceMaps.</param>
    /// <param name="vertex">Optional vertex function compiled into every program that draws the mesh.</param>
    /// <param name="unlit">True when the code is an unlit function, void unlit(inout Unlit u, SurfaceInput i).</param>
    /// <param name="textures">Named textures the function samples, in binding order.</param>
    public SurfaceShader(string name, IReadOnlyList<string> parameters, IReadOnlyList<Vector4> defaults,
        string wgsl, string glsl, string? mappedWgsl = null, SurfaceVertex? vertex = null, bool unlit = false,
        IReadOnlyList<MaterialTextureSlot>? textures = null)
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
        Program = new(wgsl);
        TakesDraw = Takes(wgsl);
        ReadsBakedLight = wgsl.Contains("bakedLight", StringComparison.Ordinal);
        ReadsSunLight = wgsl.Contains("skyLight", StringComparison.Ordinal);
        ReadsHazeColors = wgsl.Contains("hazeColors", StringComparison.Ordinal);
        ReadsTranslucency = unlit || wgsl.Contains("drawThin", StringComparison.Ordinal);
        ReadsHairAndSkin = unlit || wgsl.Contains("drawScatter", StringComparison.Ordinal);
        // The constants keep their names, unlike most functions and variables.
        ReadsClearCoat = unlit || wgsl.Contains("NO_CLEAR_COAT", StringComparison.Ordinal);
        ReadsLampPatterns = unlit || wgsl.Contains("NO_LAMP_PATTERNS", StringComparison.Ordinal);
        ReadsLightLayers = unlit || wgsl.Contains("drawLayers", StringComparison.Ordinal);
        ReadsShadowPool = wgsl.Contains("localShadowMatrix", StringComparison.Ordinal);
        ReadsRainMap = wgsl.Contains("rainMap", StringComparison.Ordinal);
        ReadsLiveReflections = wgsl.Contains("liveProbes", StringComparison.Ordinal);
        ReadsSmoke = wgsl.Contains("smokeMap", StringComparison.Ordinal);
        ReadsCloudMap = wgsl.Contains("cloudMap", StringComparison.Ordinal);
        CutsOut = wgsl.Contains("discard", StringComparison.Ordinal);
        Glsl = glsl;
        if (mappedWgsl != null)
        {
            MappedProgram = new(mappedWgsl);
            MappedTakesDraw = Takes(mappedWgsl);
        }
        Vertex = vertex;
        Unlit = unlit;
        textures ??= [];
        if (textures.Count > TextureLimit) throw new ArgumentException($"Expected at most {TextureLimit} textures.", nameof(textures));
        for (int i = 0; i < textures.Count; i++)
        {
            var slot = textures[i];
            if (!IsName(slot.Name) || !Enum.IsDefined(slot.Kind))
                throw new ArgumentException($"Invalid surface texture '{slot.Name}'.", nameof(textures));
            if (_names.Contains(slot.Name) || textures.Take(i).Any(t => t.Name == slot.Name))
                throw new ArgumentException($"Duplicate surface name '{slot.Name}'.", nameof(textures));
        }
        if (textures.Count > 0 && mappedWgsl != null)
            throw new ArgumentException("A surface with textures has no SurfaceMaps variant.", nameof(mappedWgsl));
        Textures = Array.AsReadOnly(textures.ToArray());
        // The prepared body holds the project source after its line marker.
        string source = glsl[(glsl.IndexOf("#line 1 1\n", StringComparison.Ordinal) is var at and >= 0 ? at : 0)..];
        ReadsSceneDepth = SceneDistanceCall().IsMatch(source);
        Discards = DiscardWord().IsMatch(source);
        ReadsSceneColor = SceneColorCall().IsMatch(source);
    }

    /// <summary>Named textures in binding order. Set them on a material with ShaderMaterial.With.</summary>
    public IReadOnlyList<MaterialTextureSlot> Textures { get; }
    /// <summary>True when the function calls sceneDistance, so a transparent draw schedules the camera depth.</summary>
    public bool ReadsSceneDepth { get; }
    /// <summary>True when the function calls sceneColor, so a transparent draw schedules a copy of the opaque world.</summary>
    public bool ReadsSceneColor { get; }

    /// <summary>True when the function leaves pixels out itself, so the camera depth has to run it too.</summary>
    internal bool Discards { get; }

    [GeneratedRegex(@"\bdiscard\b")]
    private static partial Regex DiscardWord();
    [GeneratedRegex(@"\bsceneDistance\s*\(")]
    private static partial Regex SceneDistanceCall();
    [GeneratedRegex(@"\bsceneColor\s*\(")]
    private static partial Regex SceneColorCall();

    internal int TextureIndex(string name)
    {
        for (int i = 0; i < Textures.Count; i++)
            if (Textures[i].Name == name) return i;
        throw new KeyNotFoundException($"Surface '{Name}' has no texture '{name}'. Declared: {string.Join(", ", Textures.Select(t => t.Name))}.");
    }

    public string Name { get; }
    public IReadOnlyList<string> Parameters { get; }
    public string Wgsl => Program.ToString();
    public string Glsl { get; }
    /// <summary>True when the prepared code includes the variant that starts from SurfaceMaps samples.</summary>
    public bool HasMappedVariant => MappedProgram != null;
    public string? MappedWgsl => MappedProgram?.ToString();
    /// <summary>Whether the function leaves pixels out. The variant for SurfaceMaps always can.</summary>
    internal bool CutsOut { get; }
    internal PackedText Program { get; }
    internal PackedText? MappedProgram { get; }
    /// <summary>Whether the program reads the constants of a draw from its block. Those of an early engine got them from the vertex stage.</summary>
    internal bool TakesDraw { get; }
    internal bool MappedTakesDraw { get; }
    private static bool Takes(string wgsl) => wgsl.Contains("struct MantisDraw {", StringComparison.Ordinal);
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
    public const string Format = "mantis.surface/3";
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
        if (Textures.Count > 0)
        {
            json.WriteStartArray("textures");
            foreach (var slot in Textures)
            {
                json.WriteStartObject();
                json.WriteString("name", slot.Name);
                json.WriteString("kind", KindName(slot.Kind));
                json.WriteEndObject();
            }
            json.WriteEndArray();
        }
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
            var textures = new List<MaterialTextureSlot>();
            if (root.TryGetProperty("textures", out var declared))
                foreach (var slot in declared.EnumerateArray())
                    textures.Add(new(Text(slot, "name"), ParseKind(Text(slot, "kind"))
                        ?? throw new InvalidDataException("Unknown texture kind. Run mantis prepare again.")));
            SurfaceVertex? vertex = null;
            if (root.TryGetProperty("vertex", out var stage))
            {
                var programs = SurfaceVertex.Keys.Select(key => Text(stage, key)).ToArray();
                vertex = new SurfaceVertex(Text(stage, "glsl"), programs[0], programs[1], programs[2], programs[3],
                    programs[4], programs[5], programs[6]);
            }
            return new SurfaceShader(Text(root, "name"), names, defaults, Text(root, "wgsl"), Text(root, "glsl"),
                root.TryGetProperty("mappedWgsl", out _) ? Text(root, "mappedWgsl") : null, vertex, unlit, textures);
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or FormatException or ArgumentException or InvalidOperationException)
        {
            throw new InvalidDataException("Invalid prepared surface. " + e.Message, e);
        }

        static string Text(JsonElement element, string name) =>
            element.GetProperty(name).GetString() ?? throw new InvalidDataException($"Expected string '{name}'.");
    }

    /// <summary>The recipe and file name of a texture kind: "2d", "color" or "3d".</summary>
    public static string KindName(MaterialTextureKind kind) => kind switch
    {
        MaterialTextureKind.Color => "color",
        MaterialTextureKind.Volume => "3d",
        _ => "2d"
    };

    /// <summary>The kind a recipe names, or null.</summary>
    public static MaterialTextureKind? ParseKind(string? name) => name switch
    {
        "2d" => MaterialTextureKind.Data,
        "color" => MaterialTextureKind.Color,
        "3d" => MaterialTextureKind.Volume,
        _ => null
    };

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
        SupportsMotionDepth = Motion.Contains("rasterProjection:", StringComparison.Ordinal)
            && MappedMotion.Contains("rasterProjection:", StringComparison.Ordinal);
        Accumulate = Check(accumulate, nameof(accumulate));
        ReadsTextures = SamplesTextures(Color);
        ReadsWind = UsesWind(Color);
        ReadsData = Shadow.Contains("mantisData", StringComparison.Ordinal);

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
    // Older prepared vertex programs apply jitter after projection, which can round
    // differently from opaque depth. They keep the separate motion pass.
    internal bool SupportsMotionDepth { get; }
    public string Accumulate { get; }
    /// <summary>True when the function reads the surface's own or the project's global 2D textures.</summary>
    public bool ReadsTextures { get; }

    /// <summary>True when the function reads Scene.Wind or Scene.PlantContacts through windAt, windBend or windFlag.</summary>
    public bool ReadsWind { get; }

    /// <summary>True when the function may read <see cref="Batch.Data"/> as i.data.</summary>
    public bool ReadsData { get; }

    // The wind block follows the pass's own block and the surface parameters.
    internal static bool UsesWind(string wgsl) => wgsl.Contains("@group(1) @binding(2)", StringComparison.Ordinal);

    // Bind group 0 holds only the vertex stage's textures and samplers.
    internal static bool SamplesTextures(string wgsl) => wgsl.Contains("@group(0)", StringComparison.Ordinal);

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
    // TextureMap for 2D slots and VolumeTexture for 3D ones, by declaration order. Null samples white.
    private readonly object?[] _textures;

    internal ShaderMaterial(SurfaceShader shader, PbrMaterial factors, Vector4[] values, MaterialState state = default,
        object?[]? textures = null)
    {
        if (factors.Region is null) factors.Validate(Atlas.White);
        for (int i = 0; i < values.Length; i++) SurfaceShader.Finite(values[i], nameof(values));
        state.Validate();
        Shader = shader;
        Factors = factors;
        _values = values;
        State = state;
        _textures = textures ?? new object?[shader.Textures.Count];
    }

    /// <summary>The texture bound to a declared slot, or null for one white texel.</summary>
    public object? Texture(string name) => _textures[Shader.TextureIndex(name)];
    /// <summary>The TextureMap or VolumeTexture in declaration order, or null.</summary>
    public object? TextureAt(int index) => _textures[index];

    /// <summary>Return a new instance with a 2D texture (Data or Color slot) bound. Null unbinds it.</summary>
    public ShaderMaterial With(string texture, TextureMap? map) => WithTexture(texture, map, volume: false);

    /// <summary>Return a new instance with a 3D texture (Volume slot) bound. Null unbinds it.</summary>
    public ShaderMaterial With(string texture, VolumeTexture? volume) => WithTexture(texture, volume, volume: true);

    private ShaderMaterial WithTexture(string name, object? texture, bool volume)
    {
        int index = Shader.TextureIndex(name);
        if (texture != null && (Shader.Textures[index].Kind == MaterialTextureKind.Volume) != volume)
            throw new ArgumentException($"Texture '{name}' of surface '{Shader.Name}' is " +
                $"{SurfaceShader.KindName(Shader.Textures[index].Kind)}.", nameof(name));
        var textures = (object?[])_textures.Clone();
        textures[index] = texture;
        return new ShaderMaterial(Shader, Factors, (Vector4[])_values.Clone(), State, textures);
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
        return new ShaderMaterial(Shader, Factors, values, State, _textures);
    }

    /// <inheritdoc cref="With(string, Vector4)"/>
    public ShaderMaterial With(string parameter, float value) => With(parameter, new Vector4(value, 0, 0, 0));

    /// <summary>Return a new instance with different factors and the same parameters.</summary>
    public ShaderMaterial With(PbrMaterial factors) => new(Shader, factors, (Vector4[])_values.Clone(), State, _textures);

    /// <summary>Return a new instance with different blending, depth, culling, fog or order.</summary>
    public ShaderMaterial With(MaterialState state) => new(Shader, Factors, (Vector4[])_values.Clone(), state, _textures);
}
