using System.Numerics;
using System.Text;
using System.Text.Json;
using Mantis.Rendering;

namespace Mantis.Cli;

internal sealed partial class AssetPrep
{
    // Bump when the template contract, macro layout or file format changes. The template digest
    // is part of every output name, so an engine template edit recompiles without a bump.
    private const string SurfaceFilter = "mantis.surface/2";
    private const string ScreenFilter = "mantis.screen/2";
    private const string ResolveFilter = "mantis.resolve/1";
    private sealed record SurfaceParameter(string Name, float[] Default);
    private sealed record SurfaceRecipe(string Source, SurfaceParameter[] Parameters);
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
            if (value.ValueKind == JsonValueKind.Object)
            {
                foreach (var key in value.EnumerateObject())
                    if (key.Name is not ("source" or "parameters"))
                        throw Error($"Unknown setting '{path}.{key.Name}'.");
                if (value.TryGetProperty("parameters", out var declared))
                {
                    if (declared.ValueKind != JsonValueKind.Object) throw Error($"Expected an object in '{path}.parameters'.");
                    // Keep document order. It is the uniform order the shader reads.
                    foreach (var parameter in declared.EnumerateObject())
                        parameters.Add(Parameter($"{path}.parameters.{parameter.Name}", parameter.Name, parameter.Value, kind));
                }
                if (!value.TryGetProperty("source", out value)) throw Error($"Missing '{path}.source'.");
            }
            if (parameters.Count > limit)
                throw Error($"'{path}' declares more than {limit} parameters.");
            string source = Value(path + ".source", value);
            if (!source.EndsWith(".glsl", StringComparison.OrdinalIgnoreCase))
                throw Error($"Expected a .glsl {kind.Name} function in '{path}'.");
            entries.Add(entry.Name, new SurfaceRecipe(source, [.. parameters]));
        }
        return entries;

        static SurfaceParameter Parameter(string path, string name, JsonElement value, ShaderKind kind)
        {
            if (!SurfaceShader.IsName(name) || kind.ReservedNames.Contains(name))
                throw Error($"Rename '{path}'. Use a lowercase ASCII identifier not used by the engine template.");
            var numbers = value.ValueKind == JsonValueKind.Number ? [value]
                : value.ValueKind == JsonValueKind.Array ? value.EnumerateArray().ToArray() : [];
            if (numbers.Length is < 1 or > 4 || numbers.Any(n => n.ValueKind != JsonValueKind.Number
                || !n.TryGetSingle(out float f) || !float.IsFinite(f)))
                throw Error($"Expected one to four finite numbers in '{path}'.");
            var values = new float[4];
            for (int i = 0; i < numbers.Length; i++) values[i] = numbers[i].GetSingle();
            return new SurfaceParameter(name, values);
        }
    }

    private Dictionary<string, string> BakeSurfaces(SortedDictionary<string, SurfaceRecipe> surfaces,
        Metadata? old, CancellationToken token)
    {
        var paths = new Dictionary<string, string>();
        foreach (var (id, recipe) in surfaces)
        {
            token.ThrowIfCancellationRequested();
            string hash = Digest(Encode(new
            {
                SurfaceFilter, template = ShaderTools.TemplateDigest, id,
                source = _dependencies[recipe.Source].Sha256, recipe.Parameters
            }));
            string name = $"Prepared/{hash}.surface";
            paths.Add(id, name);
            _sources.TryAdd(name, recipe.Source);
            // Previous verified the receipt and every file hash. Reuse needs no compiler.
            if (old?.Files.ContainsKey(name) == true)
            {
                _outputs[name] = ReadSmall(SafePath(_assets, name), 4 * MiB);
                continue;
            }
            string text = ShaderTools.ValidateSource(_inputs[recipe.Source], recipe.Source);
            _shaderTools ??= ShaderTools.Resolve(token, project);
            var names = recipe.Parameters.Select(p => p.Name).ToArray();
            string body = ShaderTools.Body(text, names);
            var (wgsl, mappedWgsl) = _shaderTools.Compile(body, recipe.Source, token);
            var shader = new SurfaceShader(id, names,
                recipe.Parameters.Select(p => new Vector4(p.Default[0], p.Default[1], p.Default[2], p.Default[3])).ToArray(),
                wgsl, body, mappedWgsl);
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
            (id, names, defaults, wgsl, body) => new ScreenShader(id, names, defaults, wgsl, body).Save);

    private Dictionary<string, string> BakeResolves(SortedDictionary<string, SurfaceRecipe> resolves,
        Metadata? old, CancellationToken token) =>
        BakeFunctions(resolves, old, ShaderKind.Resolve, ResolveFilter, ".resolve", _resolvesCompiled, token,
            (id, names, defaults, wgsl, body) => new ResolveShader(id, names, defaults, wgsl, body).Save);

    // Screen and resolve functions share one WGSL module per function and the prepared file form.
    private Dictionary<string, string> BakeFunctions(SortedDictionary<string, SurfaceRecipe> functions,
        Metadata? old, ShaderKind kind, string filter, string extension, List<string> compiled, CancellationToken token,
        Func<string, string[], Vector4[], string, string, Action<Stream>> create)
    {
        var paths = new Dictionary<string, string>();
        foreach (var (id, recipe) in functions)
        {
            token.ThrowIfCancellationRequested();
            // The anonymous property name stays ScreenFilter so existing screen hashes keep their values.
            string hash = Digest(Encode(new
            {
                ScreenFilter = filter, template = kind.TemplateDigest, id,
                source = _dependencies[recipe.Source].Sha256, recipe.Parameters
            }));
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
            string body = ShaderTools.Body(text, names, kind);
            string wgsl = _shaderTools.Compile(body, recipe.Source, kind, token);
            var save = create(id, names,
                recipe.Parameters.Select(p => new Vector4(p.Default[0], p.Default[1], p.Default[2], p.Default[3])).ToArray(),
                wgsl, body);
            using var output = new MemoryStream();
            save(output);
            _outputs[name] = output.ToArray();
            compiled.Add(id);
        }
        return paths;
    }
}
