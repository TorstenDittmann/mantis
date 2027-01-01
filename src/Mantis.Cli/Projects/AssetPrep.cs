using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Game;
using Mantis.Rendering;

namespace Mantis.Cli;

/// <summary>Build the runtime manifest and its dependencies without executing project code.</summary>
internal sealed partial class AssetPrep(string project)
{
    private const string Format = "mantis.prepare/1", RecipePath = "Art/prepare.json";
    private const string Manifest = "manifest.json", Texture = "Prepared/atlas.png";
    private const string Report = "Prepared/metadata.json", Receipt = "Prepared/metadata.sha256";
    private const int MiB = 1024 * 1024;
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        AllowDuplicateProperties = false,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true
    };

    private sealed record Dependency(string Sha256, int Bytes, string? License)
    {
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public AssetCredit? Credit { get; init; }
    }
    private sealed record Sprite(string Source, int[] Rect, float[] Uv);
    private sealed record Sheet(int Width, int Height, int Padding, Dictionary<string, Sprite> Sprites);
    private sealed record Metadata(string Format, string Fingerprint, string TextureKey, Sheet? Atlas, string? License,
        Dictionary<string, Dependency> Dependencies, Dictionary<string, string> Files)
    {
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public Dictionary<string, PackedScene>? Scenes { get; init; }
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public Dictionary<string, PackedScene>? Scans { get; init; }
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public Dictionary<string, PackedScene>? Splats { get; init; }
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public Dictionary<string, TextureCost>? Textures { get; init; }
        public string? ToolVersion { get; init; }
        public string? Target { get; init; }
    }

    private readonly string _assets = SafePath(project, "Assets");
    private readonly Dictionary<string, byte[]> _inputs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Dependency> _dependencies = new(StringComparer.Ordinal);
    private readonly Dictionary<string, byte[]> _outputs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _sources = new(StringComparer.Ordinal);

    public static int Execute(string path, string[] options, TextWriter output, CancellationToken token = default)
    {
        var (check, rebuild, target) = Options(options);
        string root = Path.GetFullPath(path);
        // A Game project or a game-owned host (docs/game-loop.md). Preparation never builds or runs either.
        if (!File.Exists(Path.Combine(root, "Game.csproj")) && OwnedHost.Find(root) == null)
            throw new ArgumentException($"Expected Game.csproj or a game-owned host project in '{root}'.");
        if (!check) SafePath(root, "obj/mantis/project.lock");
        using var lease = check ? null : ProjectLease.Acquire(root, token);
        var prep = new AssetPrep(root);
        prep.Recover(check);
        prep.Reconcile(check, rebuild);
        return prep.Build(check, target, output, token);
    }

    /// <summary>
    /// Prepare edited sources for watch mode. The caller already holds the project lease.
    /// Keeps the target of the last preparation and leaves the previous outputs on failure.
    /// </summary>
    internal static void Refresh(string root, CancellationToken token)
    {
        var prep = new AssetPrep(Path.GetFullPath(root));
        prep.Recover(check: false);
        prep.Reconcile(check: false, rebuild: false);
        string target = prep.Previous(prep._assets)?.Target ?? "universal";
        prep.Build(false, target, TextWriter.Null, token);
    }

    private int Build(bool check, string target, TextWriter output, CancellationToken token, Metadata? previous = null)
    {
        string recipe = SafePath(project, RecipePath);
        if (!File.Exists(recipe))
            throw new InvalidDataException($"Create {RecipePath} with sprite, mesh, rig, prefab, scene, scan, splat, environment, surface, screen, resolve, particle, font, sound, sheet, map, text, dialogue, caption or material IDs first.");
        using var doc = ReadRecipe(recipe);
        var spec = SelectTarget(doc.RootElement, target, out var inactive);
        foreach (var entry in spec.EnumerateObject())
            if (entry.Name is not ("sprites" or "materials" or "meshes" or "rigs" or "prefabs" or "environments" or "scenes" or "scans" or "splats" or "surfaces" or "globals" or "screens" or "resolves" or "particles" or "fonts" or "sounds" or "sheets" or "maps" or "texts" or "dialogues" or "captions" or "textures" or "models" or "padding" or "license" or "licenses"))
                throw Error($"Unknown setting '{entry.Name}'.");

        int padding = 1;
        if (spec.TryGetProperty("padding", out var pad) && (pad.ValueKind != JsonValueKind.Number ||
            !pad.TryGetInt32(out padding) || padding is < 0 or > 8))
            throw Error("Expected integer padding from 0 to 8.");
        var sprites = Entries("sprites");
        var materials = Entries("materials");
        var meshes = ReadMeshes(spec, out var settings);
        var rigs = ReadRigs(spec, out var keptMaterials);
        var prefabs = Entries("prefabs");
        var particles = Entries("particles");
        var fonts = Entries("fonts");
        var sheets = Entries("sheets");
        var maps = Entries("maps");
        var texts = Entries("texts");
        var dialogues = Entries("dialogues");
        var captions = Entries("captions");
        var sounds = ReadSounds(spec, out var playback);
        var scenes = ReadScenes(spec, out var streamedScenes);
        var scans = ReadScans(spec, out var scanSettings);
        var splats = ReadSplats(spec, out var splatSettings);
        var environments = ReadEnvironments(spec);
        var surfaces = ReadSurfaces(spec);
        var globals = ReadGlobals(spec, surfaces);
        var screens = ReadScreens(spec);
        var resolves = ReadResolves(spec);
        var licenses = ReadLicenses(spec);
        var textures = ReadTextures(spec, target);
        bool roundModels = ReadModels(spec);
        string? license = spec.TryGetProperty("license", out var text) ? Value("license", text) : null;
        int count = sprites.Count + materials.Count + meshes.Count + rigs.Count + prefabs.Count + environments.Count + scenes.Count
            + surfaces.Count + screens.Count + resolves.Count + particles.Count + fonts.Count + sounds.Count + scans.Count + splats.Count
            + texts.Count + dialogues.Count + captions.Count + sheets.Count + maps.Count;
        if (count is < 1 or > 4096) throw Error("Declare 1 to 4096 assets.");
        Paths(sprites, ".png");
        Paths(meshes, ".obj", ".glb", ".vox", ".sculta");
        Paths(rigs, ".glb");
        Paths(prefabs, ".json");
        Paths(particles, ".json");
        Paths(fonts, ".ttf", ".otf", ".woff", ".woff2");
        Paths(sounds, ".wav", ".ogg");
        Paths(sheets, ".aseprite", ".ase");
        Paths(maps, ".tmx", ".tmj", ".ldtk");
        Paths(texts, ".json");
        Paths(dialogues, ".json");
        Paths(captions, ".vtt", ".srt");
        Paths(scenes, ".glb", ".gltf", ".sculta");
        Paths(scans, ".glb", ".gltf");
        Paths(splats, ".ply", ".glb", ".gltf");
        var old = previous ?? Previous(_assets);
        var compatible = old?.ToolVersion == ToolVersion ? old : null;
        var packed = new List<string>();
        var sceneFiles = ReadSources(sprites.Values.Concat(meshes.Values).Concat(rigs.Values).Concat(prefabs.Values).Concat(particles.Values).Concat(fonts.Values).Concat(sounds.Values)
            .Concat(texts.Values).Concat(dialogues.Values).Concat(captions.Values).Concat(sheets.Values)
            .Concat(environments.Values.Select(e => e.Source)).Concat(surfaces.Values.Select(s => s.Source))
            .Concat(surfaces.Values.Where(s => s.Vertex != null).Select(s => s.Vertex!)).Concat(screens.Values.Select(s => s.Source)).Concat(resolves.Values.Select(s => s.Source)), licenses, inactive, maps, scenes, streamedScenes, scans, scanSettings, splats, splatSettings, textures, target, compatible, packed, token);

        string key = Digest(Encode(new { Format, target, ToolVersion, padding, sprites, materials, meshes, rigs, license, dependencies = _dependencies }));
        // Include the ID mapping and filter settings even when source bytes stay the same.
        bool sculta = meshes.Values.Any(IsSculta) || scenes.Values.Any(IsSculta);
        if (sculta) key = Digest(Encode(new { key, ScultaFilter }));
        if (settings.Count != 0) key = Digest(Encode(new { key, MeshFilter, settings }));
        string[] streamed = [.. settings.Where(s => s.Value.Stream).Select(s => s.Key).Order(StringComparer.Ordinal)];
        if (streamed.Length != 0) key = Digest(Encode(new { key, streamed }));
        if (prefabs.Count != 0) key = Digest(Encode(new { key, prefabs }));
        if (particles.Count != 0) key = Digest(Encode(new { key, particles }));
        if (fonts.Count != 0) key = Digest(Encode(new { key, fonts }));
        if (sheets.Count != 0) key = Digest(Encode(new { key, sheets }));
        if (maps.Count != 0) key = Digest(Encode(new { key, maps }));
        if (sounds.Count != 0) key = Digest(Encode(new { key, sounds }));
        if (texts.Count + dialogues.Count + captions.Count != 0) key = Digest(Encode(new { key, texts, dialogues, captions }));
        if (roundModels) key = Digest(Encode(new { key, ModelRounding.Version }));
        if (keptMaterials.Count != 0) key = Digest(Encode(new { key, keptMaterials }));
        if (playback.Count != 0) key = Digest(Encode(new { key, playback }));
        if (environments.Count != 0)
            key = Digest(Encode(new { key, EnvironmentFilter, environments }));
        if (surfaces.Count != 0)
            key = Digest(Encode(new { key, SurfaceFilter, template = ShaderTools.TemplateDigest, surfaces }));
        foreach (string wind in surfaces.Values.Where(CallsWind).Select(WindDigest).Distinct().Order(StringComparer.Ordinal))
            key = Digest(Encode(new { key, wind }));
        if (globals != null) key = Digest(Encode(new { key, globals }));
        if (screens.Count != 0)
            key = Digest(Encode(new { key, ScreenFilter, template = ShaderKind.Screen.TemplateDigest, screens }));
        if (resolves.Count != 0)
            key = Digest(Encode(new { key, ResolveFilter, template = ShaderKind.Resolve.TemplateDigest, resolves }));
        // A helper edit invalidates the preparation receipt as well as the individual programs that use it.
        foreach (var shader in surfaces.Values.Concat(screens.Values).Concat(resolves.Values))
        {
            LinkPrimitives(shader.Source);
            if (shader.Vertex != null) LinkPrimitives(shader.Vertex);
        }
        if (_primitives.Count != 0) key = Digest(Encode(new { key, primitives = _primitives.Keys.Select(ShaderDigest) }));
        string textureKey = Digest(Encode(new
        {
            Format, padding, sprites, sources = sprites.Values.Select(path => _dependencies[path].Sha256)
        }));
        if (scenes.Count != 0)
            key = Digest(Encode(new { key, scenes, sceneFiles }));
        if (scans.Count != 0)
            key = Digest(Encode(new { key, scans, scanFiles = _scanFiles }));
        if (splats.Count != 0)
            key = Digest(Encode(new { key, splats, splatFiles = _splatFiles }));
        bool cached = key == compatible?.Fingerprint && target == compatible.Target;
        bool reuse = sprites.Count > 0 && textureKey == compatible?.TextureKey;
        Sheet? sheet = old?.Atlas;
        var bakes = new List<string>();
        var meshesBaked = new List<string>();
        var files = old?.Files;
        if (!cached)
        {
            if (reuse) _outputs[Texture] = File.ReadAllBytes(Path.Combine(_assets, Texture));
            else sheet = sprites.Count > 0 ? Pack(sprites, padding) : null;

            var manifest = new Dictionary<string, object>();
            if (sheet != null)
            {
                manifest.Add("atlas", Texture);
                manifest.Add("sprites", sheet.Sprites.ToDictionary(s => s.Key, s => s.Value.Rect));
            }
            if (materials.Count > 0) manifest.Add("materials", materials);
            if (meshes.Count > 0) manifest.Add("meshes", BakeMeshes(meshes, settings, compatible, meshesBaked, token));
            if (rigs.Count > 0) manifest.Add("rigs", CopyRigs(rigs, keptMaterials, roundModels));
            if (prefabs.Count > 0) manifest.Add("prefabs", CopyFiles(prefabs));
            if (particles.Count > 0) manifest.Add("particles", CopyFiles(particles));
            if (fonts.Count > 0) manifest.Add("fonts", CopyFiles(fonts));
            if (sheets.Count > 0) manifest.Add("sheets", CopyFiles(sheets));
            if (maps.Count > 0) manifest.Add("maps", KeepMaps(maps));
            if (texts.Count > 0) manifest.Add("texts", CopyFiles(texts));
            if (dialogues.Count > 0) manifest.Add("dialogues", CopyFiles(dialogues));
            if (captions.Count > 0) manifest.Add("captions", CopyFiles(captions));
            if (sounds.Count > 0) manifest.Add("sounds", CopySounds(sounds, playback));
            if (scenes.Count > 0)
            {
                foreach (var (source, scene) in sceneFiles) KeepScene(source, scene);
                manifest.Add("scenes", scenes.ToDictionary(kv => kv.Key, kv => sceneFiles[kv.Value].Output));
            }

            if (scans.Count > 0)
            {
                foreach (var (id, scan) in _scanFiles) KeepScene(scans[id], scan);
                manifest.Add("scans", _scanFiles.ToDictionary(kv => kv.Key, kv => kv.Value.Output));
            }

            if (splats.Count > 0)
            {
                foreach (var (id, cloud) in _splatFiles) KeepScene(splats[id], cloud);
                manifest.Add("splats", _splatFiles.ToDictionary(kv => kv.Key, kv => kv.Value.Output));
            }

            if (environments.Count > 0)
                manifest.Add("environments", BakeEnvironments(environments, compatible, bakes, token));
            if (surfaces.Count > 0)
                manifest.Add("surfaces", BakeSurfaces(surfaces, globals, compatible, token));
            if (globals != null)
                manifest.Add("globals", globals.Values.ToDictionary(v => v.Name, v => (object)v.Default)
                    .Concat(globals.Textures.ToDictionary(t => t.Name, t => (object)t.Kind)).ToDictionary());
            if (screens.Count > 0)
                manifest.Add("screens", BakeScreens(screens, compatible, token));
            if (resolves.Count > 0)
                manifest.Add("resolves", BakeResolves(resolves, compatible, token));

            AssetCredit[] credits = [.. _dependencies.OrderBy(d => d.Key, StringComparer.Ordinal).Select(d => d.Value.Credit).OfType<AssetCredit>().Distinct()];
            if (credits.Length > 0) manifest.Add("credits", credits);

            _outputs[Manifest] = Encode(manifest);
            // Validate the exact bytes the game will load, including nested prefab references.
            using var stream = new MemoryStream(_outputs[Manifest], writable: false);
            try { Assets.Load(stream, name => _outputs.TryGetValue(name, out var data) ? new MemoryStream(data, false) : null); }
            catch (InvalidDataException e)
            {
                string message = e.Message;
                foreach (var (name, source) in _sources)
                    message = message.Replace("Assets/" + name, "Art/" + source, StringComparison.Ordinal);
                throw Error(message);
            }
            FinishDownloads(token);
            // Cache hits visit paths in a different order from cold builds.
            files = _outputs.OrderBy(f => f.Key, StringComparer.Ordinal).ToDictionary(f => f.Key, f => Digest(f.Value));
            _outputs[Report] = Encode(new Metadata(Format, key, textureKey, sheet, license, _dependencies, files)
                            {
                Target = target, ToolVersion = ToolVersion, Scenes = scenes.Count > 0 ? sceneFiles : null,
                Scans = scans.Count > 0 ? _scanFiles : null, Splats = splats.Count > 0 ? _splatFiles : null,
                Textures = _textureCosts.Count > 0
                    ? _textureCosts.OrderBy(c => c.Key, StringComparer.Ordinal).ToDictionary(c => c.Key, c => c.Value) : null
            });
            if (_outputs[Report].Length > 16 * MiB) throw Error("Generated metadata exceeds 16 MiB. Shorten IDs or credits.");
            _outputs[Receipt] = Encoding.ASCII.GetBytes(Digest(_outputs[Report]) + "\n");
            token.ThrowIfCancellationRequested();
            if (!check) Publish(old, files);
        }

        output.WriteLine(JsonSerializer.Serialize(new
        {
            status = cached ? "current" : check ? "stale" : "prepared",
            target, toolVersion = ToolVersion, outputs = Changes(old?.Files, files!),
            fingerprint = key, cached, atlasReused = reuse,
            manifest = "Assets/" + Manifest, metadata = "Assets/" + Report,
            atlas = sheet == null ? null : new { path = "Assets/" + Texture, sheet.Width, sheet.Height, padding },
            sprites = sprites.Count, materials = materials.Count, meshes = meshes.Count, meshesBaked, rigs = rigs.Count, prefabs = prefabs.Count, particles = particles.Count, fonts = fonts.Count, sounds = sounds.Count, sheets = sheets.Count, maps = maps.Count,
            scenes = scenes.Count, scenesPacked = packed,
            scans = scans.Count == 0 ? null : _scanFiles.ToDictionary(kv => kv.Key, kv => kv.Value.Scan),
            splats = splats.Count == 0 ? null : _splatFiles.ToDictionary(kv => kv.Key, kv => kv.Value.Splats),
            scultaVersion = sculta ? Sculta.RequiredVersion : null, scultaCompiled = _scultaCompiled,
            environments = environments.Count, environmentsBaked = bakes,
            dialogues = dialogues.Count, captions = captions.Count, texts = texts.Count == 0 ? null : Texts(),
            surfaces = surfaces.Count, surfacesCompiled = _surfacesCompiled,
            screens = screens.Count, screensCompiled = _screensCompiled,
            resolves = resolves.Count, resolvesCompiled = _resolvesCompiled, shaderTools = _shaderTools?.Version,
            shaderWarnings = _shaderTools is { Warnings.Count: > 0 } tools ? tools.Warnings : null,
            textures = TextureReport(cached ? old?.Textures : _textureCosts),
            changed = _dependencies.Keys.Union(old?.Dependencies.Keys.AsEnumerable() ?? [])
                .Where(p => _dependencies.GetValueOrDefault(p) != old?.Dependencies.GetValueOrDefault(p)).Order(StringComparer.Ordinal),
            missingLicenses = _dependencies.Where(d => license == null && d.Value.License == null).Select(d => d.Key)
        }, Command.Json));
        return check && !cached ? 1 : 0;

        // A cached run reports the same missing translations as the one that wrote the files.
        TextReport? Texts()
        {
            using var manifest = new MemoryStream(Encode(new { texts, dialogues }));
            return TextReport.Of(Assets.Load(manifest, path => _inputs.TryGetValue(path, out var data) ? new MemoryStream(data, false) : null));
        }

        void KeepScene(string source, PackedScene scene)
        {
            if (!_outputs.ContainsKey(scene.Output))
                _outputs[scene.Output] = ReadSmall(SafePath(_assets, scene.Output), scene.Splats != null ? SplatCloud.MaxFile : scene.Scan == null ? 128 * MiB : ScanGeometry.MaxBytes);
            _sources.TryAdd(scene.Output, source);
            foreach (string texture in scene.Textures ?? [])
            {
                if (!_outputs.ContainsKey(texture)) _outputs[texture] = ReadTexture(texture);
                _sources.TryAdd(texture, source);
                // Freshly encoded textures already have costs. Reused ones keep their recorded costs.
                if (!_textureCosts.ContainsKey(texture)) _textureCosts[texture] = compatible!.Textures![texture];
            }
        }

        SortedDictionary<string, string> Entries(string section)
        {
            var entries = new SortedDictionary<string, string>(StringComparer.Ordinal);
            if (!spec.TryGetProperty(section, out var value)) return entries;
            if (value.ValueKind != JsonValueKind.Object) throw Error($"Expected an object in '{section}'.");
            foreach (var entry in value.EnumerateObject())
                entries.Add(entry.Name, Value($"{section}.{entry.Name}", entry.Value));
            return entries;
        }
    }

    private static JsonDocument ReadRecipe(string path)
    {
        try { return JsonDocument.Parse(ReadSmall(path, MiB), new JsonDocumentOptions { AllowDuplicateProperties = false }); }
        catch (JsonException e) { throw Error(e.Message); }
    }

    private static string Value(string key, JsonElement element) =>
        element.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(element.GetString())
            ? element.GetString()! : throw Error($"Expected a nonempty string for '{key}'.");

    private static void Paths(SortedDictionary<string, string> entries, params string[] allowed)
    {
        foreach (var (id, path) in entries)
            if (!allowed.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
                throw Error($"Asset '{id}' needs {string.Join(" or ", allowed)}. Received '{path}'.");
    }

    private Dictionary<string, string> CopyFiles(SortedDictionary<string, string> files)
    {
        var paths = new Dictionary<string, string>();
        foreach (var (id, path) in files)
        {
            paths.Add(id, CopyFile(path));
        }
        return paths;
    }

    private string CopyFile(string path)
    {
        string name = $"Prepared/{_dependencies[path].Sha256}{Path.GetExtension(path).ToLowerInvariant()}";
        _outputs[name] = _inputs[path];
        _sources.TryAdd(name, path);
        return name;
    }

    // An entry is a path, or { "path": "...", "materials": true } as in the manifest.
    private static SortedDictionary<string, string> ReadRigs(JsonElement recipe, out SortedSet<string> kept)
    {
        var rigs = new SortedDictionary<string, string>(StringComparer.Ordinal);
        kept = new(StringComparer.Ordinal);
        if (!recipe.TryGetProperty("rigs", out var value)) return rigs;
        if (value.ValueKind != JsonValueKind.Object) throw Error("Expected an object in 'rigs'.");
        foreach (var entry in value.EnumerateObject())
        {
            string key = $"rigs.{entry.Name}";
            var path = entry.Value;
            if (path.ValueKind == JsonValueKind.Object)
            {
                path = default;
                foreach (var property in entry.Value.EnumerateObject())
                    switch (property.Name)
                    {
                        case "path": path = property.Value; break;
                        case "materials" when property.Value.ValueKind is JsonValueKind.True or JsonValueKind.False:
                            if (property.Value.GetBoolean()) kept.Add(entry.Name);
                            break;
                        default: throw Error($"'{key}' takes path and materials. Received '{property.Name}': {property.Value.GetRawText()}.");
                    }
                key += ".path";
            }
            rigs.Add(entry.Name, Value(key, path));
        }
        return rigs;
    }

    private Dictionary<string, object> CopyRigs(SortedDictionary<string, string> rigs, SortedSet<string> kept, bool round) =>
        rigs.ToDictionary(r => r.Key, r =>
        {
            string file = round ? RoundFile(r.Value) : CopyFile(r.Value);
            return kept.Contains(r.Key) ? (object)new JsonObject { ["path"] = file, ["materials"] = true } : file;
        });

    // { "round": true } rounds the numbers of every rig. See ModelRounding.
    private static bool ReadModels(JsonElement spec)
    {
        if (!spec.TryGetProperty("models", out var section)) return false;
        if (section.ValueKind != JsonValueKind.Object || section.EnumerateObject().Any(s => s.Name != "round" || s.Value.ValueKind is not (JsonValueKind.True or JsonValueKind.False)))
            throw Error("Expected 'models' to be an object with 'round': true or false.");
        return section.TryGetProperty("round", out var round) && round.GetBoolean();
    }

    private string RoundFile(string path)
    {
        byte[] model;
        try { model = ModelRounding.Round(_inputs[path]); }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or ArgumentException or IndexOutOfRangeException)
        {
            throw Error($"Cannot round the model '{path}'. {e.Message}");
        }
        string name = $"Prepared/{Digest(model)}.glb";
        _outputs[name] = model;
        _sources.TryAdd(name, path);
        return name;
    }

    private static InvalidDataException Error(string message) => new($"{RecipePath} — {message}");

    private static byte[] ReadSmall(string file, int limit)
    {
        using var stream = File.OpenRead(file);
        if (stream.Length > limit)
            throw new InvalidDataException($"Size budget exceeded at '{file}'. Limit the recipe to 1 MiB and source files to 1 GiB total.");
        byte[] data = new byte[(int)stream.Length];
        stream.ReadExactly(data);
        return data;
    }

    private static string SafePath(string root, string path)
    {
        foreach (string part in path.Split('/'))
        {
            if (part is "" or "." or ".." || part.EndsWith('.') || part.EndsWith(' ') ||
                part.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not ('_' or '-' or '.' or ' ')))
                throw Error($"Use a relative path with portable names and forward slashes. Received '{path}'.");
            root = Path.Combine(root, part);
            if (new FileInfo(root).LinkTarget != null)
                throw Error($"Symbolic links are not allowed in '{path}'.");
        }
        return root;
    }

    private static string Digest(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    private static byte[] Encode(object value) =>
        Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value, Json).Replace("\r\n", "\n", StringComparison.Ordinal) + "\n");
}
