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
    /// <summary>Named textures one function can declare.</summary>
    public const int TextureLimit = 4;
    /// <summary>Format tag of a prepared screen file.</summary>
    public const string Format = "mantis.screen/2";

    private readonly Vector4[] _defaults;
    private readonly string[] _names;

    /// <summary>Wrap prepared code. Games load it through Assets.Screen rather than calling this.</summary>
    /// <param name="name">Asset ID used in diagnostics.</param>
    /// <param name="parameters">Parameter names in uniform order.</param>
    /// <param name="defaults">One default value per parameter.</param>
    /// <param name="wgsl">WebGPU fragment module for the engine's post-process vertex stage, with entry point main.</param>
    /// <param name="glsl">The GLSL source the module was compiled from, with its parameter macros. Kept for reference.</param>
    /// <param name="textures">Named textures the function samples, in binding order.</param>
    public ScreenShader(string name, IReadOnlyList<string> parameters, IReadOnlyList<Vector4> defaults,
        string wgsl, string glsl, IReadOnlyList<MaterialTextureSlot>? textures = null)
    {
        PreparedProgram.Validate("screen", ParameterLimit, name, parameters, defaults, wgsl, glsl);
        Name = name;
        _names = [.. parameters];
        Parameters = Array.AsReadOnly(_names);
        _defaults = [.. defaults];
        Wgsl = wgsl;
        Glsl = glsl;
        // Functions of the engine's template also reach the world before its grade.
        ReadsPicture = glsl.Contains("screenColor", StringComparison.Ordinal) && !glsl.Contains("mantis", StringComparison.Ordinal);
        textures ??= [];
        if (textures.Count > TextureLimit) throw new ArgumentException($"Expected at most {TextureLimit} textures.", nameof(textures));
        for (int i = 0; i < textures.Count; i++)
        {
            var slot = textures[i];
            if (!SurfaceShader.IsName(slot.Name) || !Enum.IsDefined(slot.Kind))
                throw new ArgumentException($"Invalid screen texture '{slot.Name}'.", nameof(textures));
            if (_names.Contains(slot.Name) || textures.Take(i).Any(t => t.Name == slot.Name))
                throw new ArgumentException($"Duplicate screen name '{slot.Name}'.", nameof(textures));
        }
        Textures = Array.AsReadOnly(textures.ToArray());
    }

    public string Name { get; }
    public IReadOnlyList<string> Parameters { get; }
    /// <summary>Named textures in binding order. Set them on an effect with ScreenEffect.With.</summary>
    public IReadOnlyList<MaterialTextureSlot> Textures { get; }
    public string Wgsl { get; }
    public string Glsl { get; }
    /// <summary>
    /// True when the function reads graded pixels beside its own with screenColor. Hosts then grade an HDR world once into an
    /// image of its own, instead of again for every read.
    /// </summary>
    public bool ReadsPicture { get; }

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

    internal int TextureIndex(string name)
    {
        for (int i = 0; i < Textures.Count; i++)
            if (Textures[i].Name == name) return i;
        throw new KeyNotFoundException($"Screen '{Name}' has no texture '{name}'. Declared: {string.Join(", ", Textures.Select(t => t.Name))}.");
    }

    /// <summary>Write the prepared JSON form read by <see cref="Load"/>.</summary>
    public void Save(Stream output) => PreparedProgram.Save(output, Format, Name, _names, _defaults, Wgsl, Glsl, Textures);

    /// <summary>Read a prepared screen function. Throws InvalidDataException for a malformed file.</summary>
    public static ScreenShader Load(Stream input)
    {
        var (name, names, defaults, wgsl, glsl, textures) = PreparedProgram.Read(input, Format, "screen");
        try { return new ScreenShader(name, names, defaults, wgsl, glsl, textures); }
        catch (ArgumentException e) { throw new InvalidDataException("Invalid prepared screen. " + e.Message, e); }
    }
}

/// <summary>
/// An immutable screen effect: one screen function, its parameter values and its textures. Assign it to
/// <see cref="Lens.Screen"/> on a scene or a camera view. Derive variants with With, for
/// example when a brightness setting changes.
/// </summary>
public sealed class ScreenEffect
{
    private readonly Vector4[] _values;
    // TextureMap for 2D slots and VolumeTexture for 3D ones, by declaration order. Null samples white.
    private readonly object?[] _textures;

    internal ScreenEffect(ScreenShader shader, Vector4[] values, object?[]? textures = null)
    {
        for (int i = 0; i < values.Length; i++) PreparedProgram.Finite(values[i], nameof(values), "screen");
        Shader = shader;
        _values = values;
        _textures = textures ?? new object?[shader.Textures.Count];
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
        return new ScreenEffect(Shader, values, _textures);
    }

    /// <inheritdoc cref="With(string, Vector4)"/>
    public ScreenEffect With(string parameter, float value) => With(parameter, new Vector4(value, 0, 0, 0));

    /// <summary>The TextureMap or VolumeTexture bound to a declared slot, or null for one white texel.</summary>
    public object? Texture(string name) => _textures[Shader.TextureIndex(name)];
    /// <summary>The TextureMap or VolumeTexture in declaration order, or null.</summary>
    public object? TextureAt(int index) => _textures[index];

    /// <summary>
    /// Return a new effect with a 2D texture ("2d" or "color") bound. The image of a <see cref="RenderTexture"/> works too,
    /// in a "color" slot. Null unbinds it.
    /// </summary>
    public ScreenEffect With(string texture, TextureMap? map) => WithTexture(texture, map, volume: false);

    /// <summary>Return a new effect with a 3D texture bound, such as a color lookup table. Null unbinds it.</summary>
    public ScreenEffect With(string texture, VolumeTexture? volume) => WithTexture(texture, volume, volume: true);

    private ScreenEffect WithTexture(string name, object? texture, bool volume)
    {
        int index = Shader.TextureIndex(name);
        if (texture != null && (Shader.Textures[index].Kind == MaterialTextureKind.Volume) != volume)
            throw new ArgumentException($"Texture '{name}' of screen '{Shader.Name}' is {SurfaceShader.KindName(Shader.Textures[index].Kind)}.",
                nameof(name));
        var textures = (object?[])_textures.Clone();
        textures[index] = texture;
        return new ScreenEffect(Shader, _values, textures);
    }

    internal bool Samples(RenderTexture view)
    {
        foreach (var texture in _textures)
            if (texture is TextureMap map && ReferenceEquals(map.Image.Feed, view)) return true;
        return false;
    }

    // The camera views this effect samples.
    internal void AddViews(HashSet<RenderTexture> views)
    {
        foreach (var texture in _textures)
            if (texture is TextureMap { Image.Feed: { } feed }) views.Add(feed);
    }
}
