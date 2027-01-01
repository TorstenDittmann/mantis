using System.Numerics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Mantis.Rendering;

namespace Mantis.Cli;

internal sealed partial class AssetPrep
{
    // Bump when the template contract, macro layout or file format changes. The template digest
    // is part of every output name, so an engine template edit recompiles without a bump.
    private const string SurfaceFilter = "mantis.surface/3";
    private const string ScreenFilter = "mantis.screen/2";
    private const string ResolveFilter = "mantis.resolve/2";
    private sealed record SurfaceParameter(string Name, float[] Default);
    // Vertex is the optional vertex function next to a surface. Leaving it out of the JSON keeps
    // the fingerprints of projects without one unchanged.
    // Lighting is "unlit" for an unlit function and null for a lit one, which keeps lit fingerprints unchanged.
    private sealed record SurfaceRecipe(string Source, SurfaceParameter[] Parameters,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Vertex = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Lighting = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] SurfaceTexture[]? Textures = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string[]? Defines = null);
    // A texture a surface declares: its GLSL name and "2d", "color" or "3d".
    private sealed record SurfaceTexture(string Name, string Kind);
    // Project globals: named vec4 values and up to two 2D textures every material can read.
    private sealed record GlobalsRecipe(SurfaceParameter[] Values, SurfaceTexture[] Textures);
    private readonly List<string> _surfacesCompiled = [];
    private readonly List<string> _screensCompiled = [];
    private readonly List<string> _resolvesCompiled = [];
    private ShaderTools? _shaderTools;

    private static SortedDictionary<string, SurfaceRecipe> ReadSurfaces(JsonElement recipe) =>
        ReadFunctions(recipe, "surfaces", ShaderKind.Surface, SurfaceShader.ParameterLimit);

    private static SortedDictionary<string, SurfaceRecipe> ReadScreens(JsonElement recipe) =>
        ReadFunctions(recipe, "screens", ShaderKind.Screen, ScreenShader.ParameterLimit);

    private static SortedDictionary<string, SurfaceRecipe> ReadResolves(JsonElement recipe) =>
        ReadFunctions(recipe, "resolves", ShaderKind.Resolve, ResolveShader.ParameterLimit);

    private static SortedDictionary<string, SurfaceRecipe> ReadFunctions(JsonElement recipe, string sectionName,
        ShaderKind kind, int limit)
    {
        var entries = new SortedDictionary<string, SurfaceRecipe>(StringComparer.Ordinal);
        if (!recipe.TryGetProperty(sectionName, out var section)) return entries;
        if (section.ValueKind != JsonValueKind.Object) throw Error($"Expected an object in '{sectionName}'.");
        foreach (var entry in section.EnumerateObject())
        {
            string path = sectionName + "." + entry.Name;
            var value = entry.Value;
            var parameters = new List<SurfaceParameter>();
            var textures = new List<SurfaceTexture>();
            string? vertex = null, lighting = null;
            string[]? defines = null;
            if (value.ValueKind == JsonValueKind.Object)
            {
                foreach (var key in value.EnumerateObject())
                    if (key.Name is not ("source" or "parameters")
                        && !(key.Name is "vertex" or "lighting" or "textures" or "defines" && kind == ShaderKind.Surface)
                        && !(key.Name == "textures" && kind == ShaderKind.Screen))
                        throw Error($"Unknown setting '{path}.{key.Name}'.");
                if (value.TryGetProperty("defines", out var flags))
                    defines = ReadDefines(path + ".defines", flags);
                if (value.TryGetProperty("lighting", out var mode))
                {
                    lighting = Value(path + ".lighting", mode) switch
                    {
                        "lit" => null,
                        "unlit" => "unlit",
                        _ => throw Error($"Expected \"lit\" or \"unlit\" in '{path}.lighting'.")
                    };
                }
                if (value.TryGetProperty("vertex", out var stage))
                {
                    vertex = Value(path + ".vertex", stage);
                    if (!vertex.EndsWith(".glsl", StringComparison.OrdinalIgnoreCase))
                        throw Error($"Expected a .glsl vertex function in '{path}.vertex'.");
                }
                if (value.TryGetProperty("parameters", out var declared))
                {
                    if (declared.ValueKind != JsonValueKind.Object) throw Error($"Expected an object in '{path}.parameters'.");
                    // Keep document order. It is the uniform order the shader reads.
                    foreach (var parameter in declared.EnumerateObject())
                        parameters.Add(Parameter($"{path}.parameters.{parameter.Name}", parameter.Name, parameter.Value, kind));
                }
                if (value.TryGetProperty("textures", out var images))
                {
                    if (images.ValueKind != JsonValueKind.Object) throw Error($"Expected an object in '{path}.textures'.");
                    // Document order is the binding order.
                    foreach (var image in images.EnumerateObject())
                    {
                        string imagePath = $"{path}.textures.{image.Name}";
                        CheckName(imagePath, image.Name, kind);
                        string imageKind = Value(imagePath, image.Value);
                        if (imageKind is not ("2d" or "color" or "3d"))
                            throw Error($"Expected \"2d\", \"color\" or \"3d\" in '{imagePath}'.");
                        textures.Add(new SurfaceTexture(image.Name, imageKind));
                    }
                    // ScreenShader.TextureLimit is the same.
                    if (textures.Count > SurfaceShader.TextureLimit)
                        throw Error($"'{path}' declares more than {SurfaceShader.TextureLimit} textures.");
                }
                if (!value.TryGetProperty("source", out value)) throw Error($"Missing '{path}.source'.");
            }
            if (parameters.Count > limit)
                throw Error($"'{path}' declares more than {limit} parameters.");
            string source = Value(path + ".source", value);
            if (!source.EndsWith(".glsl", StringComparison.OrdinalIgnoreCase))
                throw Error($"Expected a .glsl {kind.Name} function in '{path}'.");
            if (vertex != null)
            {
                foreach (var parameter in parameters)
                    if (VertexTemplates.ReservedNames.Contains(parameter.Name))
                        throw Error($"Rename '{path}.parameters.{parameter.Name}'. The vertex template uses that name.");
                foreach (var texture in textures)
                    if (VertexTemplates.ReservedNames.Contains(texture.Name))
                        throw Error($"Rename '{path}.textures.{texture.Name}'. The vertex template uses that name.");
            }
            foreach (var texture in textures)
                if (parameters.Any(p => p.Name == texture.Name))
                    throw Error($"Rename '{path}.textures.{texture.Name}'. A parameter has that name.");
            entries.Add(entry.Name, new SurfaceRecipe(source, [.. parameters], vertex, lighting,
                textures.Count == 0 ? null : [.. textures], defines));
        }
        return entries;
    }

    // Only flags in a separate namespace. Never interpolate arbitrary recipe text into GLSL.
    private static string[]? ReadDefines(string path, JsonElement flags)
    {
        if (flags.ValueKind != JsonValueKind.Array || flags.GetArrayLength() > 32)
            throw Error($"Expected an array of at most 32 flags in '{path}'.");
        var names = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var flag in flags.EnumerateArray())
        {
            string name = Value(path, flag);
            if (name.Length is < 1 or > 32 || !char.IsAsciiLetterUpper(name[0])
                || !name.All(c => char.IsAsciiLetterUpper(c) || char.IsAsciiDigit(c)))
                throw Error($"Use 1 to 32 uppercase ASCII letters or digits starting with a letter in '{path}'.");
            if (!names.Add(name)) throw Error($"Duplicate flag '{name}' in '{path}'.");
        }
        return names.Count == 0 ? null : [.. names];
    }

    private static void CheckName(string path, string name, ShaderKind kind)
    {
        if (!SurfaceShader.IsName(name) || kind.ReservedNames.Contains(name))
            throw Error($"Rename '{path}'. Use a lowercase ASCII identifier not used by the engine template.");
    }

    private static SurfaceParameter Parameter(string path, string name, JsonElement value, ShaderKind kind)
    {
        CheckName(path, name, kind);
        var numbers = value.ValueKind == JsonValueKind.Number ? [value]
            : value.ValueKind == JsonValueKind.Array ? value.EnumerateArray().ToArray() : [];
        if (numbers.Length is < 1 or > 4 || numbers.Any(n => n.ValueKind != JsonValueKind.Number
            || !n.TryGetSingle(out float f) || !float.IsFinite(f)))
            throw Error($"Expected one to four finite numbers in '{path}'.");
        var values = new float[4];
        for (int i = 0; i < numbers.Length; i++) values[i] = numbers[i].GetSingle();
        return new SurfaceParameter(name, values);
    }

    // "globals": { "wind": [1, 0, 0], "heat": "2d" }. Numbers are values with their defaults, strings name
    // a texture kind. Document order is the uniform and binding order.
    private static GlobalsRecipe? ReadGlobals(JsonElement recipe, SortedDictionary<string, SurfaceRecipe> surfaces)
    {
        if (!recipe.TryGetProperty("globals", out var section)) return null;
        if (section.ValueKind != JsonValueKind.Object) throw Error("Expected an object in 'globals'.");
        var values = new List<SurfaceParameter>();
        var textures = new List<SurfaceTexture>();
        foreach (var entry in section.EnumerateObject())
        {
            string path = "globals." + entry.Name;
            if (VertexTemplates.ReservedNames.Contains(entry.Name))
                throw Error($"Rename '{path}'. The vertex template uses that name.");
            if (entry.Value.ValueKind == JsonValueKind.String)
            {
                CheckName(path, entry.Name, ShaderKind.Surface);
                string kind = entry.Value.GetString()!;
                if (kind is not ("2d" or "color"))
                    throw Error($"Expected \"2d\" or \"color\" in '{path}'. Global textures are 2D.");
                textures.Add(new SurfaceTexture(entry.Name, kind));
            }
            else values.Add(Parameter(path, entry.Name, entry.Value, ShaderKind.Surface));
        }
        if (values.Count > MaterialGlobals.ValueLimit)
            throw Error($"Declare at most {MaterialGlobals.ValueLimit} global values.");
        if (textures.Count > MaterialGlobals.TextureLimit)
            throw Error($"Declare at most {MaterialGlobals.TextureLimit} global textures.");
        // Globals are macros in every function, so a parameter or texture may not reuse a name.
        foreach (var (id, surface) in surfaces)
            foreach (string name in surface.Parameters.Select(p => p.Name).Concat(surface.Textures?.Select(t => t.Name) ?? []))
                if (values.Any(v => v.Name == name) || textures.Any(t => t.Name == name))
                    throw Error($"Rename 'surfaces.{id}' input '{name}'. A global has that name.");
        return values.Count + textures.Count == 0 ? null : new GlobalsRecipe([.. values], [.. textures]);
    }

    private static MaterialTextureSlot[] Slots(SurfaceTexture[]? textures) =>
        textures?.Select(t => new MaterialTextureSlot(t.Name, SurfaceShader.ParseKind(t.Kind)!.Value)).ToArray() ?? [];

    // Macros that name the globals, before a function body. VertexTextures names the textures for a vertex function.
    private static string GlobalMacros(GlobalsRecipe? globals, bool textures)
    {
        if (globals == null) return "";
        var text = new StringBuilder();
        for (int i = 0; i < globals.Values.Length; i++) text.Append($"#define {globals.Values[i].Name} mantisGlobals[{i}]\n");
        if (textures)
            for (int i = 0; i < globals.Textures.Length; i++)
                text.Append($"#define {globals.Textures[i].Name} mantisGlobalTexture{i}\n");
        return text.ToString();
    }

    // Declarations of a function's own textures from a slot on, 10 for a surface and 3 for a screen, as the texture
    // and sampler pairs that WGSL needs.
    private static string TextureDeclarations(SurfaceTexture[]? textures, int first)
    {
        if (textures == null) return "";
        var text = new StringBuilder();
        for (int i = 0; i < textures.Length; i++)
        {
            int slot = first + i;
            string type = textures[i].Kind == "3d" ? "3D" : "2D", name = textures[i].Name;
            text.Append($"layout(set=2, binding={2 * slot}) uniform texture{type} mantisTexture{i}; ")
                .Append($"layout(set=2, binding={2 * slot + 1}) uniform sampler mantisSampler{i};\n")
                .Append($"#define {name} sampler{type}(mantisTexture{i}, mantisSampler{i})\n");
        }
        return text.ToString();
    }

    // Declarations of the 2D textures a vertex function names, in the slots GpuHost.BindVertexTextures fills: the
    // surface's own, then the globals. A function that names none keeps a program without texture bindings.
    internal static string VertexTextures(string source, IReadOnlyList<MaterialTextureSlot> textures,
        IReadOnlyList<MaterialTextureSlot> globals)
    {
        var used = ShaderTools.Identifiers(source).ToHashSet(StringComparer.Ordinal);
        var text = new StringBuilder();
        for (int i = 0; i < textures.Count; i++) Declare(textures[i], i);
        for (int i = 0; i < globals.Count; i++) Declare(globals[i], SurfaceShader.TextureLimit + i);
        return text.ToString();

        void Declare(MaterialTextureSlot texture, int slot)
        {
            if (texture.Kind == MaterialTextureKind.Volume || !used.Contains(texture.Name)) return;
            text.Append($"layout(set=0, binding={2 * slot}) uniform texture2D mantisVertexTexture{slot}; ")
                .Append($"layout(set=0, binding={2 * slot + 1}) uniform sampler mantisVertexSampler{slot};\n")
                .Append($"#define {texture.Name} sampler2D(mantisVertexTexture{slot}, mantisVertexSampler{slot})\n");
        }
    }

    private bool CallsWind(SurfaceRecipe recipe) =>
        recipe.Vertex != null && WindFunctions.For(Encoding.UTF8.GetString(_inputs[recipe.Vertex])) != "";

    private string WindDigest(SurfaceRecipe recipe) => WindFunctions.Digest(Encoding.UTF8.GetString(_inputs[recipe.Vertex!]));

    private readonly SortedDictionary<string, string> _primitives = new(StringComparer.Ordinal);

    private void LinkPrimitives(string path)
    {
        var input = _inputs[path];
        if (input.Length > ShaderTools.MaxSourceBytes || input.AsSpan().IndexOf("vgpu"u8) < 0 || _primitives.ContainsKey(path)) return;
        string code = VgpuFunctions.For(Encoding.UTF8.GetString(input));
        if (code.Length != 0) _primitives.Add(path, code);
    }

    private string ShaderDigest(string path)
    {
        string source = _dependencies[path].Sha256;
        return _primitives.TryGetValue(path, out string? primitives) ? Digest(Encode(new { source, primitives })) : source;
    }

    private Dictionary<string, string> BakeSurfaces(SortedDictionary<string, SurfaceRecipe> surfaces,
        GlobalsRecipe? globals, Metadata? old, CancellationToken token)
    {
        var paths = new Dictionary<string, string>();
        foreach (var (id, recipe) in surfaces)
        {
            token.ThrowIfCancellationRequested();
            string hash = Digest(Encode(new
            {
                SurfaceFilter, template = ShaderTools.TemplateDigest, id,
                source = ShaderDigest(recipe.Source), recipe.Parameters
            }));
            // A vertex function adds its source and the vertex templates. Surfaces without one keep their names.
            if (recipe.Vertex != null)
                hash = Digest(Encode(new
                {
                    hash, vertexTemplate = VertexTemplates.Digest, vertex = ShaderDigest(recipe.Vertex)
                }));
            // The engine's wind and season functions are part of the vertex functions that call them.
            if (CallsWind(recipe))
                hash = Digest(Encode(new { hash, wind = WindDigest(recipe) }));
            bool unlit = recipe.Lighting == "unlit";
            if (unlit) hash = Digest(Encode(new { hash, lighting = recipe.Lighting }));
            // Only include optional shader inputs in the cache key when present.
            if (recipe.Defines != null) hash = Digest(Encode(new { hash, recipe.Defines }));
            if (recipe.Textures != null) hash = Digest(Encode(new { hash, recipe.Textures }));
            if (globals != null) hash = Digest(Encode(new { hash, globals }));
            string name = $"Prepared/{hash}.surface";
            paths.Add(id, name);
            _sources.TryAdd(name, recipe.Source);
            // Previous verified the receipt and every file hash. Reuse needs no compiler.
            if (old?.Files.ContainsKey(name) == true)
            {
                _outputs[name] = ReadSmall(SafePath(_assets, name), 4 * MiB);
                continue;
            }
            string text = ShaderTools.ValidateSource(_inputs[recipe.Source], recipe.Source,
                unlit ? ShaderKind.Unlit : ShaderKind.Surface);
            _shaderTools ??= ShaderTools.Resolve(token, project);
            var names = recipe.Parameters.Select(p => p.Name).ToArray();
            string defines = string.Concat((recipe.Defines ?? []).Select(name => $"#define MATERIAL_{name} 1\n"));
            string body = _primitives.GetValueOrDefault(recipe.Source) + defines + GlobalMacros(globals, true)
                + TextureDeclarations(recipe.Textures, 10) + ShaderTools.Body(text, names);
            // A material with its own textures draws without SurfaceMaps, whose maps fill those slots.
            var (wgsl, mappedWgsl) = _shaderTools.Compile(body, recipe.Source, token, unlit, mapped: recipe.Textures == null);
            SurfaceVertex? vertex = null;
            if (recipe.Vertex != null)
            {
                string vertexText = ShaderTools.ValidateVertexSource(_inputs[recipe.Vertex], recipe.Vertex);
                vertex = _shaderTools.CompileVertex(_primitives.GetValueOrDefault(recipe.Vertex) + WindFunctions.For(vertexText)
                    + defines + GlobalMacros(globals, false)
                    + VertexTextures(vertexText, Slots(recipe.Textures), Slots(globals?.Textures)) + ShaderTools.Body(vertexText, names),
                    recipe.Vertex, token);
            }
            var shader = new SurfaceShader(id, names,
                recipe.Parameters.Select(p => new Vector4(p.Default[0], p.Default[1], p.Default[2], p.Default[3])).ToArray(),
                wgsl, body, mappedWgsl, vertex, unlit, Slots(recipe.Textures));
            using var output = new MemoryStream();
            shader.Save(output);
            _outputs[name] = output.ToArray();
            _surfacesCompiled.Add(id);
        }
        return paths;
    }

    private Dictionary<string, string> BakeScreens(SortedDictionary<string, SurfaceRecipe> screens,
        Metadata? old, CancellationToken token) =>
        BakeFunctions(screens, old, ShaderKind.Screen, ScreenFilter, ".screen", _screensCompiled, token,
            (id, names, defaults, wgsl, body, textures) => new ScreenShader(id, names, defaults, wgsl, body, textures).Save);

    private Dictionary<string, string> BakeResolves(SortedDictionary<string, SurfaceRecipe> resolves,
        Metadata? old, CancellationToken token) =>
        BakeFunctions(resolves, old, ShaderKind.Resolve, ResolveFilter, ".resolve", _resolvesCompiled, token,
            (id, names, defaults, wgsl, body, _) => new ResolveShader(id, names, defaults, wgsl, body).Save);

    // Screen and resolve functions share one WGSL module per function and the prepared file form.
    private Dictionary<string, string> BakeFunctions(SortedDictionary<string, SurfaceRecipe> functions,
        Metadata? old, ShaderKind kind, string filter, string extension, List<string> compiled, CancellationToken token,
        Func<string, string[], Vector4[], string, string, MaterialTextureSlot[], Action<Stream>> create)
    {
        var paths = new Dictionary<string, string>();
        foreach (var (id, recipe) in functions)
        {
            token.ThrowIfCancellationRequested();
            // The anonymous property name stays ScreenFilter so existing screen hashes keep their values.
            string hash = Digest(Encode(new
            {
                ScreenFilter = filter, template = kind.TemplateDigest, id,
                source = ShaderDigest(recipe.Source), recipe.Parameters
            }));
            if (recipe.Textures != null) hash = Digest(Encode(new { hash, recipe.Textures }));
            string name = $"Prepared/{hash}{extension}";
            paths.Add(id, name);
            _sources.TryAdd(name, recipe.Source);
            if (old?.Files.ContainsKey(name) == true)
            {
                _outputs[name] = ReadSmall(SafePath(_assets, name), 4 * MiB);
                continue;
            }
            string text = ShaderTools.ValidateSource(_inputs[recipe.Source], recipe.Source, kind);
            _shaderTools ??= ShaderTools.Resolve(token, project);
            var names = recipe.Parameters.Select(p => p.Name).ToArray();
            string body = _primitives.GetValueOrDefault(recipe.Source) + TextureDeclarations(recipe.Textures, 3)
                + ShaderTools.Body(text, names, kind);
            string wgsl = _shaderTools.Compile(body, recipe.Source, kind, token);
            var save = create(id, names,
                recipe.Parameters.Select(p => new Vector4(p.Default[0], p.Default[1], p.Default[2], p.Default[3])).ToArray(),
                wgsl, body, Slots(recipe.Textures));
            using var output = new MemoryStream();
            save(output);
            _outputs[name] = output.ToArray();
            compiled.Add(id);
        }
        return paths;
    }
}
