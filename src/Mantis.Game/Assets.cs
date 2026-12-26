using System.Globalization;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using Mantis.Core;
using Mantis.Rendering;

namespace Mantis.Game;

public sealed record MeshLevelInfo(int Vertices, int Triangles, int Tangents);

/// <summary>The format of a sound asset. Frames are samples per channel.</summary>
public sealed record SoundInfo(int Rate, int Channels, int Frames, float Duration, bool Streamed, int LoopStart, int LoopEnd);

/// <summary>One prepared texture. FallbackBytes is the RGBA8 chain a host keeps without any listed encoding.</summary>
public sealed record TextureInfo(string Path, string Role, int Width, int Height, int Levels, int Anisotropy,
    IReadOnlyDictionary<string, long> Formats, long FallbackBytes)
{
    internal static TextureInfo From(string path, PreparedTexture texture) => new(path, texture.Role.ToString().ToLowerInvariant(),
        texture.Width, texture.Height, texture.Levels, texture.Anisotropy,
        texture.Chains.ToDictionary(c => c.Format.ToString().ToLowerInvariant(), c => (long)c.Data.Length),
        PreparedTexture.ChainBytes(TextureFormat.Rgba8, texture.Width, texture.Height));
}

/// <summary>Small, inspectable asset descriptors. Pixel rectangles use a top-left origin.</summary>
public sealed record AssetInfo(string Kind, string Id, string? Source = null,
    int X = 0, int Y = 0, int Width = 0, int Height = 0, int Vertices = 0, int Triangles = 0, string? Tint = null)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<MeshLevelInfo>? Levels { get; init; }
    /// <summary>Splats of a captured scene at each level of detail, finest first.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<int>? Splats { get; init; }
    /// <summary>The asset group from Assets/packs.json, when not the core group.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Group { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int CollisionTriangles { get; init; }
    public int Bones { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int Nodes { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int Primitives { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int Materials { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Diagnostics { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? NodeNames { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? MaterialNames { get; init; }
    /// <summary>Mesh names of a rig with more than one mesh, in pose order.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Parts { get; init; }
    /// <summary>Names of the shapes a rig can blend, such as facial expressions.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Morphs { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Parameters { get; init; }
    public IReadOnlyDictionary<string, float>? Clips { get; init; }
    /// <summary>Prepared textures of a scene with the bytes of each encoding. Hosts keep one encoding resident.</summary>
    public IReadOnlyList<TextureInfo>? Textures { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public SoundInfo? Sound { get; init; }
}

/// <summary>Validated game assets. Meshes and atlas pixels are shared across draws and sessions.</summary>
public sealed partial class Assets
{
    private static readonly ConditionalWeakTable<Assembly, Assets> Cache = new();
    private readonly Dictionary<string, RigFile> _rigs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, MeshDetailSet> _details = new(StringComparer.Ordinal);
    private readonly Dictionary<string, StreamedMesh> _streamed = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Mesh> _models = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Mesh> _sprites = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Vector4> _materials = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ModelScene> _scenes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Atlas> _sceneImages = new(StringComparer.Ordinal);

    /// <summary>Resolve a shared prepared scene texture by manifest-relative path for streaming.</summary>
    public Atlas SceneImage(string path) => Lookup(static a => a._sceneImages, "scene image", path);
    private readonly Dictionary<string, EnvironmentMap> _environments = new(StringComparer.Ordinal);
    private readonly Dictionary<string, SurfaceShader> _surfaces = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ScreenShader> _screens = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ResolveShader> _resolves = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ParticleEffect> _particles = new(StringComparer.Ordinal);
    private readonly Dictionary<string, SoundClip> _sounds = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Font> _fonts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, BakedLight?> _bakedLights = new(StringComparer.Ordinal);
    private readonly List<AssetInfo> _metadata = [];
    private readonly List<string> _globalNames = [];
    private readonly List<Vector4> _globalDefaults = [];
    private readonly List<MaterialTextureSlot> _globalTextures = [];

    private Atlas? _atlas;
    /// <summary>The scene atlas. A group without its own atlas uses the core atlas.</summary>
    public Atlas Atlas { get => _atlas ?? Parent?.Atlas ?? Atlas.White; private set => _atlas = value; }
    public IReadOnlyList<AssetInfo> Metadata => _metadata;
    public SkinnedModel Rig(string id) => Lookup(static a => a._rigs, "rig", id).Model;

    /// <summary>
    /// Let go of a rig's meshes, weights and clips once the game has built its own models from them. Models the game
    /// still holds stay intact. The next <see cref="Rig"/> call for this file reads it again. See docs/mesh-memory.md.
    /// </summary>
    public void ReleaseRig(string id) => Lookup(static a => a._rigs, "rig", id).Release();

    /// <summary>One .glb in the rigs section, which several IDs can share.</summary>
    private sealed class RigFile(string id, string path, bool materials, Func<string, Stream?> open, SkinnedModel model)
    {
        private SkinnedModel? _model = model;

        internal SkinnedModel Model
        {
            get
            {
                lock (this) return _model ??= Named(id, Decode(id, path, open, stream => ReadRig(stream, materials)));
            }
        }

        internal void Release()
        {
            lock (this) _model = null;
        }

        internal static SkinnedModel Named(string id, SkinnedModel rig)
        {
            foreach (var part in rig.Parts)
                part.Mesh.Describe(rig.Parts.Count == 1 ? new(id) : new(id, Part: part.Name));
            return rig;
        }
    }

    public MeshDetailSet Details(string id) => Lookup(static a => a._details, "prepared mesh", id);
    /// <summary>A prepared mesh with <c>"stream": true</c>, whose finer levels load as the camera needs them. See docs/detail-streaming.md.</summary>
    public StreamedMesh Streamed(string id) => Lookup(static a => a._streamed, "streamed mesh", id);
    public Mesh Mesh(string id) => Lookup(static a => a._models, "mesh", id);
    public Mesh Sprite(string id) => Lookup(static a => a._sprites, "sprite", id);
    public Vector4 Material(string id) => Lookup(static a => a._materials, "material", id);
    public ModelScene Scene(string id) => Lookup(static a => a._scenes, "scene", id);
    public EnvironmentMap Environment(string id) => Lookup(static a => a._environments, "environment", id);
    /// <summary>A prepared surface shader. Create material instances from it once and reuse them.</summary>
    public SurfaceShader Surface(string id) => Lookup(static a => a._surfaces, "surface", id);
    /// <summary>A prepared screen function. Create an effect from it once and assign it to a Lens.</summary>
    public ScreenShader Screen(string id) => Lookup(static a => a._screens, "screen", id);
    /// <summary>A prepared resolve function. Create an effect from it once and assign it to Scene.Resolve.</summary>
    public ResolveShader Resolve(string id) => Lookup(static a => a._resolves, "resolve", id);
    /// <summary>A particle effect from the manifest's particles section. Start emitters from it. See docs/particles.md.</summary>
    public ParticleEffect Particles(string id) => Lookup(static a => a._particles, "particle effect", id);
    /// <summary>
    /// Light that mantis bake wrote to Assets/Baked/ID.mlight, or null before the first bake, so a game can draw
    /// without it. It needs no manifest entry. See docs/baked-light.md.
    /// </summary>
    public BakedLight? BakedLight(string id)
    {
        lock (_bakedLights)
        {
            if (_bakedLights.TryGetValue(id, out var known)) return known;
            string path = Rendering.BakedLight.PathFor(id);
            bool baked;
            using (var stream = _source.Open(path)) baked = stream != null;
            return _bakedLights[id] = baked ? Decode(id, path, _source.Open, Rendering.BakedLight.Load) : null;
        }
    }

    /// <summary>
    /// The impostor that mantis bake wrote to Assets/Baked/ID.impostor. Without a file, or when its options or the shape
    /// of its meshes changed, this draws it now, which can take minutes in an interpreted browser build. List the same
    /// description in <see cref="Game.ImpostorBakes"/>. Keep the result. See docs/impostors.md.
    /// </summary>
    public Impostor Impostor(ImpostorBake bake)
    {
        ArgumentNullException.ThrowIfNull(bake);
        string path = Rendering.Impostor.PathFor(bake.Id);
        bool baked;
        using (var stream = _source.Open(path)) baked = stream != null;
        return (baked ? Decode(bake.Id, path, _source.Open, stream => Rendering.Impostor.Load(stream, bake)) : null) ?? Rendering.Impostor.Bake(bake);
    }

    /// <summary>
    /// An Ogg Vorbis or WAV sound from the manifest's sounds section. Loading reads only headers:
    /// short clips decode on first playback and long ones stream. See docs/audio.md.
    /// </summary>
    public SoundClip Sound(string id) => Lookup(static a => a._sounds, "sound", id);
    /// <summary>This set's sound assets by ID, for example to preload them on a loading screen.</summary>
    public IReadOnlyDictionary<string, SoundClip> Sounds => _sounds;
    /// <summary>A TTF, OTF, WOFF or WOFF2 face from the manifest's fonts section. Build a Typeface from it. See docs/fonts.md.</summary>
    public Font Font(string id) => Lookup(static a => a._fonts, "font", id);

    /// <summary>
    /// New globals with the names and defaults the project declares under "globals", for <see cref="Scene.Globals"/>.
    /// Create them once and set values each frame. See docs/surface-shaders.md#share-global-values.
    /// Globals belong to the core assets, so a group creates the core set.
    /// </summary>
    public MaterialGlobals CreateGlobals() => Parent?.CreateGlobals() ?? new(_globalNames, _globalDefaults, _globalTextures);

    // A group falls back to the assets it was loaded from, so its prefabs and code can name core IDs.
    private T Lookup<T>(Func<Assets, Dictionary<string, T>> entries, string kind, string id)
    {
        for (var assets = this; assets != null; assets = assets.Parent)
            if (entries(assets).TryGetValue(id, out var value)) return value;
        throw new InvalidDataException(Group == AssetGroups.Core
            ? $"Unknown {kind} '{id}'." : $"Unknown {kind} '{id}' in asset group '{Group}' and the core assets.");
    }

    /// <summary>
    /// Preflight every core resource named by Assets/manifest.json, once per assembly. Assets come from the
    /// assembly's embedded resources, or from asset packs beside the executable when the game was exported
    /// with packs. Both give the same IDs. Groups declared in Assets/packs.json load later with <see cref="LoadGroup"/>.
    /// </summary>
    public static Assets Load(Assembly assembly) => Cache.GetValue(assembly, static source => Load(SourceOf(source)));

    /// <summary>
    /// Open any file under Assets/ of a game, such as raw data without a manifest entry, or null when it does not
    /// exist. This works for embedded assets and for every kind of export. A file of a group opens once the group
    /// has loaded.
    /// </summary>
    public static Stream? Open(Assembly assembly, string path) => SourceOf(assembly).Open(path);

    /// <summary>
    /// Load a prepared texture (.mtex) whose sharper levels stay in its file until the camera needs them. See
    /// docs/detail-streaming.md. A web export with separate files loads those levels in its own way instead.
    /// </summary>
    /// <param name="path">The file relative to Assets/.</param>
    /// <param name="span">World units that the whole image covers at an instance scale of one.</param>
    /// <param name="preview">Longest side in texels of the levels that are always in memory.</param>
    public static Atlas StreamedImage(Assembly assembly, string path, float span, int preview = 64)
    {
        var source = SourceOf(assembly);
        return Decode(path, path, source.Open, stream =>
        {
            var texture = PreparedTexture.Load(stream);
            if (stream is not AssetStream { Preview: true }) return texture.Stream((at, bytes) => source.ReadPart(path, at, bytes), span, preview, path);
            var image = new Atlas(texture);
            AssetStream.Loaded(stream, image);
            return image;
        });
    }

    internal static AssetSource SourceOf(Assembly source)
    {
        var resources = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string name in source.GetManifestResourceNames())
        {
            string path = name.Replace('\\', '/');
            if (path.StartsWith("Assets/", StringComparison.Ordinal) && !resources.TryAdd(path[7..], name))
                throw new InvalidDataException($"Duplicate game resource '{path}'.");
        }
        if (!resources.ContainsKey("manifest.json") && AssetPacks.Find() is { } packs)
            return packs;
        return new ResourceSource(source, resources);
    }

    /// <summary>
    /// Load manifest.json and the files it names from a directory, such as a project's Assets
    /// folder while it is being edited. Throws <see cref="InvalidDataException"/> naming the asset.
    /// </summary>
    public static Assets LoadDirectory(string directory) => Load(new DirectorySource(Path.GetFullPath(directory)));

    /// <summary>Load core.mpak and the group packs in a directory written by <see cref="AssetPacks.Write"/>.</summary>
    public static Assets LoadPacks(string directory) => Load(DiskPacks.Mount(Path.GetFullPath(directory)));

    /// <summary>
    /// Make <see cref="Load(Assembly)"/> return these assets for the assembly from now on. Hot reload
    /// installs a new version, rebuilds the game and reinstalls the previous version if that fails.
    /// Objects the game cached from the earlier version keep their old data.
    /// </summary>
    public static void Replace(Assembly assembly, Assets assets)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentNullException.ThrowIfNull(assets);
        Cache.AddOrUpdate(assembly, assets);
    }

    /// <summary>
    /// The caller owns the manifest. The loader disposes streams returned by open,
    /// which receives paths relative to the manifest's directory.
    /// </summary>
    public static Assets Load(Stream manifest, Func<string, Stream?> open)
    {
        using var copy = new MemoryStream();
        manifest.CopyTo(copy);
        return Load(new CallbackSource(copy.ToArray(), open));
    }

    private static Assets Load(AssetSource source)
    {
        byte[] manifest;
        using (var stream = source.Open("manifest.json") ?? throw new InvalidDataException(source.MissingManifest))
        {
            using var copy = new MemoryStream();
            stream.CopyTo(copy);
            manifest = copy.ToArray();
        }
        AssetGroups groups;
        // Callers of Load(manifest, open) answer every path, so that form loads one set without groups.
        using (var rules = source is CallbackSource ? null : source.Open(AssetGroups.FileName)) groups = AssetGroups.Read(rules);
        var assets = new Assets(source, manifest, groups, null, AssetGroups.Core);
        try { assets.Read(null, default); }
        catch (InvalidDataException core) when (assets._broken && !source.Remote && !OperatingSystem.IsBrowser())
        {
            // Name what is wrong in the groups too. A browser cannot wait for them.
            try { assets.LoadAllGroups(); }
            catch (InvalidDataException groupFailures) { throw Failed([core.Message, groupFailures.Message]); }
            throw;
        }
        return assets;
    }

    private void Read(Action<string?>? decoded, CancellationToken token)
    {
        try
        {
            using var doc = JsonDocument.Parse(_manifest, new JsonDocumentOptions { AllowDuplicateProperties = false });
            ReadManifest(doc.RootElement, _source.Open, decoded, token);
        }
        catch (JsonException e)
        {
            throw new InvalidDataException($"Invalid Assets/manifest.json. {e.Message}");
        }
    }

    // Values are one to four numbers, textures "2d" or "color", in uniform and binding order.
    private void ReadGlobals(JsonElement section)
    {
        if (section.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("Expected an object of names in 'globals'.");
        foreach (var entry in section.EnumerateObject())
        {
            var value = entry.Value;
            if (value.ValueKind == JsonValueKind.String)
            {
                var kind = SurfaceShader.ParseKind(value.GetString());
                if (kind is not (MaterialTextureKind.Data or MaterialTextureKind.Color))
                    throw new InvalidDataException($"Expected \"2d\" or \"color\" for global '{entry.Name}'.");
                _globalTextures.Add(new(entry.Name, kind.Value));
                continue;
            }
            var numbers = value.ValueKind == JsonValueKind.Array ? value.EnumerateArray().ToArray() : [];
            if (numbers.Length is < 1 or > 4 || numbers.Any(n => n.ValueKind != JsonValueKind.Number
                || !n.TryGetSingle(out float f) || !float.IsFinite(f)))
                throw new InvalidDataException($"Expected one to four finite numbers for global '{entry.Name}'.");
            var v = new float[4];
            for (int i = 0; i < numbers.Length; i++) v[i] = numbers[i].GetSingle();
            _globalNames.Add(entry.Name);
            _globalDefaults.Add(new Vector4(v[0], v[1], v[2], v[3]));
        }
        try { _ = CreateGlobals(); }
        catch (ArgumentException e) { throw new InvalidDataException($"Invalid 'globals'. {e.Message}"); }
    }

    private void ReadManifest(JsonElement root, Func<string, Stream?> open, Action<string?>? decoded, CancellationToken token)
    {
        if (root.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("Assets/manifest.json must contain an object.");
        // One broken asset does not hide the next one. References between assets wait until every file has loaded.
        var failures = new List<string>();
        string? atlasPath = null;
        bool noAtlas = false;
        if (root.TryGetProperty("atlas", out var texture) && Mine(texture))
        {
            try
            {
                atlasPath = PathFor(texture, "atlas", ".png");
                Atlas = Decode("atlas", atlasPath, open, ReadPng);
                _metadata.Add(new("atlas", "atlas", atlasPath, Width: Atlas.Width, Height: Atlas.Height));
                decoded?.Invoke(atlasPath);
            }
            catch (InvalidDataException e)
            {
                failures.Add(e.Message);
                noAtlas = true;
            }
        }

        var rigFiles = new Dictionary<(string Path, bool Materials), RigFile>();
        var detailFiles = new Dictionary<string, MeshDetailSet>(StringComparer.Ordinal);
        int detailBudget = MeshDetailSet.MaxBytes;
        var streamedFiles = new Dictionary<string, StreamedMesh>(StringComparer.Ordinal);
        var meshFiles = new Dictionary<string, Mesh>(StringComparer.Ordinal);
        var sceneBudget = new SceneBudget();
        var rigBudget = new SceneBudget();
        var sceneFiles = new Dictionary<string, ModelScene>(StringComparer.Ordinal);
        var sceneTextures = new Dictionary<string, TextureInfo[]>(StringComparer.Ordinal);
        var scanFiles = new Dictionary<string, Scan>(StringComparer.Ordinal);
        var splatFiles = new Dictionary<string, SplatCloud>(StringComparer.Ordinal);
        var environmentFiles = new Dictionary<string, EnvironmentMap>(StringComparer.Ordinal);
        var surfaceFiles = new Dictionary<string, SurfaceShader>(StringComparer.Ordinal);
        var screenFiles = new Dictionary<string, ScreenShader>(StringComparer.Ordinal);
        var resolveFiles = new Dictionary<string, ResolveShader>(StringComparer.Ordinal);
        var prefabs = new Dictionary<string, string>(StringComparer.Ordinal);
        var textTables = new List<TextTable>();
        var soundFiles = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        var sheetFiles = new Dictionary<string, SpriteSheet>(StringComparer.Ordinal);
        foreach (var section in root.EnumerateObject())
        {
            if (section.Name == "atlas")
                continue;
            if (section.Name == "credits")
            {
                if (Group == AssetGroups.Core) ReadCredits(section.Value);
                continue;
            }
            if (section.Name == "globals")
            {
                // Globals are shared by every group and live with the core assets.
                if (Group == AssetGroups.Core) ReadGlobals(section.Value);
                continue;
            }
            if (section.Name is not ("meshes" or "sprites" or "materials" or "rigs" or "prefabs" or "environments" or "scenes" or "surfaces" or "screens" or "resolves" or "particles" or "sounds" or "fonts" or "scans" or "splats" or "sheets" or "maps" or "texts" or "dialogues" or "captions"))
                throw new InvalidDataException($"Unsupported asset section '{section.Name}'.");
            if (section.Value.ValueKind != JsonValueKind.Object)
                throw new InvalidDataException($"Expected an object of stable IDs in '{section.Name}'.");
            foreach (var entry in section.Value.EnumerateObject())
            {
                string id = entry.Name;
                JsonElement value = entry.Value;
                if (!ValidId(id))
                    throw new InvalidDataException($"Invalid ID '{id}' in '{section.Name}'.");
                // Sprites follow the atlas and materials stay in the core group. Other entries follow their file.
                if (!(section.Name switch
                    {
                        "materials" => Group == AssetGroups.Core,
                        "sprites" => Mine(texture),
                        _ => Mine(value)
                    }))
                    continue;
                token.ThrowIfCancellationRequested();
                // The sprites of a broken atlas have nothing wrong themselves.
                if (noAtlas && section.Name == "sprites") continue;

                var limits = (sceneBudget.Limits, rigBudget.Limits);
                try
                {
                    switch (section.Name)
                    {
                        case "scenes":
                            string scenePath = PathFor(value, id, ".glb");
                            if (!sceneFiles.TryGetValue(scenePath, out var model))
                            {
                                // Prepared textures sit beside the GLB and are shared by every scene that names them.
                                string folder = scenePath[..(scenePath.LastIndexOf('/') + 1)];
                                sceneBudget.Open = name => open(folder + name);
                                sceneBudget.Part = name => (at, bytes) => _source.ReadPart(folder + name, at, bytes);
                                sceneBudget.Used.Clear();
                                model = Decode(id, scenePath, open, stream => ReadScene(stream, sceneBudget));
                                sceneFiles.Add(scenePath, model);
                                foreach (var used in sceneBudget.Used)
                                    _sceneImages.TryAdd(folder + used.Name, sceneBudget.Textures[used].Image);
                                sceneTextures.Add(scenePath, Infos(folder, sceneBudget));
                            }
                            _scenes.Add(id, model);
                            foreach (var part in model.Primitives)
                                part.Mesh.Describe(new(id, part.MeshName, part.MaterialName));
                            var unique = model.Primitives.Select(p => p.Mesh).Distinct().ToArray();
                            _metadata.Add(new("scene", id, scenePath,
                                Vertices: unique.Sum(m => m.VertexCount),
                                Triangles: unique.Sum(m => m.IndexCount / 3))
                            {
                                Nodes = model.Nodes.Count(n => n.Active), Primitives = model.Primitives.Count,
                                Materials = model.Primitives.Select(p => p.MaterialIndex).Distinct().Count(),
                                // Cap names in CLI and MCP responses. Counts above cover the complete scene.
                                NodeNames = model.Nodes.Where(n => n.Active).Select(n => n.Name).Take(128).ToArray(),
                                MaterialNames = model.Primitives.DistinctBy(p => p.MaterialIndex)
                                    .Select(p => p.MaterialName).Take(128).ToArray(),
                                Diagnostics = model.Diagnostics,
                                Textures = sceneTextures[scenePath].Length == 0 ? null : sceneTextures[scenePath]
                            });
                            break;
                        case "scans":
                            AddScan(id, value, open, sceneBudget, scanFiles);
                            break;
                        case "splats":
                            AddSplats(id, value, open, splatFiles);
                            break;
                        case "environments":
                            string mapPath = PathFor(value, id, ".mibl");
                            if (!environmentFiles.TryGetValue(mapPath, out var map))
                            {
                                map = Decode(id, mapPath, open, EnvironmentMap.Load);
                                environmentFiles.Add(mapPath, map);
                            }
                            _environments.Add(id, map);
                            _metadata.Add(new("environment", id, mapPath, Width: map.Width, Height: map.Height));
                            break;
                        case "surfaces":
                            string surfacePath = PathFor(value, id, ".surface");
                            if (!surfaceFiles.TryGetValue(surfacePath, out var shader))
                            {
                                shader = Decode(id, surfacePath, open, SurfaceShader.Load);
                                surfaceFiles.Add(surfacePath, shader);
                            }
                            _surfaces.Add(id, shader);
                            _metadata.Add(new("surface", id, surfacePath) { Parameters = [.. shader.Parameters] });
                            break;
                        case "screens":
                            string screenPath = PathFor(value, id, ".screen");
                            if (!screenFiles.TryGetValue(screenPath, out var screen))
                            {
                                screen = Decode(id, screenPath, open, ScreenShader.Load);
                                screenFiles.Add(screenPath, screen);
                            }
                            _screens.Add(id, screen);
                            _metadata.Add(new("screen", id, screenPath) { Parameters = [.. screen.Parameters] });
                            break;
                        case "resolves":
                            string resolvePath = PathFor(value, id, ".resolve");
                            if (!resolveFiles.TryGetValue(resolvePath, out var resolve))
                            {
                                resolve = Decode(id, resolvePath, open, ResolveShader.Load);
                                resolveFiles.Add(resolvePath, resolve);
                            }
                            _resolves.Add(id, resolve);
                            _metadata.Add(new("resolve", id, resolvePath) { Parameters = [.. resolve.Parameters] });
                            break;
                        case "sounds":
                            AddSound(id, value, open, soundFiles);
                            break;
                        case "particles":
                            string effectPath = PathFor(value, id, ".json");
                            var effect = Decode(id, effectPath, open, ParticleEffect.Load);
                            _particles.Add(id, effect);
                            _metadata.Add(new("particles", id, effectPath));
                            break;
                        case "fonts":
                            string fontPath = PathFor(value, id, ".ttf", ".otf", ".woff", ".woff2");
                            var font = Decode(id, fontPath, open, stream => Rendering.Font.Load(stream));
                            _fonts.Add(id, font);
                            _metadata.Add(new("font", id, fontPath));
                            break;
                        case "sheets":
                            AddSheet(id, value, open, sheetFiles);
                            break;
                        case "maps":
                            AddMap(id, value, open);
                            break;
                        case "texts":
                            string textPath = PathFor(value, id, ".json");
                            textTables.Add(Decode(id, textPath, open, stream => TextTable.Load(id, stream)));
                            _metadata.Add(new("texts", id, textPath));
                            break;
                        case "dialogues":
                            string talkPath = PathFor(value, id, ".json");
                            _dialogues.Add(id, Decode(id, talkPath, open, Core.Dialogue.Load));
                            _metadata.Add(new("dialogue", id, talkPath));
                            break;
                        case "captions":
                            string captionPath = PathFor(value, id, ".vtt", ".srt");
                            _captions.Add(id, Decode(id, captionPath, open, Rendering.Captions.Load));
                            _metadata.Add(new("captions", id, captionPath));
                            break;
                        case "prefabs":
                            if (prefabs.Count >= 4096) throw new InvalidDataException("More than 4096 prefabs.");
                            string source = PathFor(value, id, ".json");
                            prefabs.Add(id, source);
                            _metadata.Add(new("prefab", id, source));
                            break;
                        case "meshes":
                            if (value.ValueKind == JsonValueKind.Object)
                            {
                                AddStreamed(id, value, open, streamedFiles);
                                break;
                            }
                            string path = PathFor(value, id, ".obj", ".glb", ".vox", ".mlod");
                            MeshDetailSet? details = null;
                            Mesh? mesh;
                            if (path.EndsWith(".mlod", StringComparison.OrdinalIgnoreCase))
                            {
                                if (!detailFiles.TryGetValue(path, out details))
                                {
                                    details = Decode(id, path, open, s => MeshDetailSet.Read(s, detailBudget));
                                    detailBudget -= details.EncodedSize;
                                    detailFiles.Add(path, details);
                                }
                                _details.Add(id, details);
                                mesh = details.Levels[0].Mesh;
                            }
                            else if (!meshFiles.TryGetValue(path, out mesh))
                            {
                                mesh = Path.GetExtension(path).ToLowerInvariant() switch
                                {
                                    ".glb" => Decode(id, path, open, ReadGlb),
                                    ".vox" => Decode(id, path, open, ReadVox),
                                    _ => Decode(id, path, open, ReadObj)
                                };
                                meshFiles.Add(path, mesh);
                            }
                            _models.Add(id, mesh);
                            if (details != null)
                                foreach (var level in details.Levels) level.Mesh.Describe(new(id));
                            else mesh.Describe(new(id));
                            _metadata.Add(new("mesh", id, path, Vertices: mesh.VertexCount, Triangles: mesh.IndexCount / 3)
                            {
                                Levels = details?.Levels.Select(l => new MeshLevelInfo(l.Mesh.VertexCount,
                                    l.Mesh.IndexCount / 3, l.Tangents.Length)).ToArray(),
                                CollisionTriangles = details?.Collider?.TriangleCount ?? 0
                            });
                            break;
                        case "rigs":
                            var (file, materials) = RigEntry(id, value);
                            if (!rigFiles.TryGetValue((file, materials), out var rigFile))
                            {
                                rigFile = new(id, file, materials, open, Decode(id, file, open, stream => ReadRig(stream, rigBudget, materials)));
                                rigFiles.Add((file, materials), rigFile);
                            }
                            _rigs.Add(id, rigFile);
                            var rig = RigFile.Named(id, rigFile.Model);
                            _metadata.Add(new("rig", id, file, Vertices: rig.VertexCount, Triangles: rig.TriangleCount)
                            {
                                Bones = rig.Bones.Count, Clips = rig.Clips.ToDictionary(c => c.Name, c => c.Duration),
                                Morphs = rig.Morphs.Count > 0 ? rig.Morphs : null,
                                Parts = rig.Parts.Count > 1 ? rig.Parts.Select(p => p.Name).ToArray() : null,
                                Diagnostics = rig.Diagnostics.Count > 0 ? rig.Diagnostics : null
                            });
                            break;
                        case "sprites":
                            if (atlasPath == null)
                                throw new InvalidDataException($"Sprite '{id}' requires an atlas.");
                            AddSprite(id, value, atlasPath);
                            break;
                        case "materials":
                            string? hex = value.ValueKind == JsonValueKind.String ? value.GetString() : null;
                            if (hex is not { Length: 7 or 9 } || hex[0] != '#' ||
                                !uint.TryParse(hex.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out uint tint))
                                throw new InvalidDataException($"Material '{id}' needs #RRGGBB or #RRGGBBAA.");
                            if (hex.Length == 7)
                                tint = (tint << 8) | 255;
                            _materials.Add(id, new Vector4(tint >> 24, tint >> 16 & 255, tint >> 8 & 255, tint & 255) / 255);
                            _metadata.Add(new("material", id, Tint: hex));
                            break;
                    }
                    if (section.Name != "prefabs") decoded?.Invoke(EntryPath(section.Name, value));
                }
                catch (InvalidDataException e)
                {
                    failures.Add(e.Message);
                    // Files that load later do not pay for this one.
                    (sceneBudget.Limits, rigBudget.Limits) = limits;
                }
            }
        }
        if (failures.Count > 0)
        {
            _broken = true;
            throw Failed(failures);
        }
        // The core assets are broken, and this group only looks for more failures of its own.
        if (Parent is { _broken: true }) return;
        if (textTables.Count > 0) ReadTexts(textTables);
        CheckDialogues();
        // Resolve references only after all asset IDs are known.
        if (prefabs.Count != 0) CompilePrefabs(prefabs, open);
        foreach (var source in prefabs.Values) decoded?.Invoke(source);
    }

    private static InvalidDataException Failed(IEnumerable<string> messages) => new(string.Join(System.Environment.NewLine, messages));

    private static bool ValidId(string id) => id.Length > 0 && char.IsAsciiLetterOrDigit(id[0]) &&
        id.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-' or '.');

    private static string PathFor(JsonElement value, string id, params string[] suffixes)
    {
        string? path = value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        if (string.IsNullOrWhiteSpace(path) || path.Contains('\\') || path.Contains(':') ||
            path.Split('/').Any(part => part is "" or "." or "..") ||
            !suffixes.Any(suffix => path.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidDataException($"Asset '{id}' needs a relative {string.Join(" or ", suffixes)} path. Received '{path}'.");
        return path;
    }

    // A path, or { "path": "...", "materials": true } to keep the materials of parts without textures.
    private static (string Path, bool Materials) RigEntry(string id, JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Object) return (PathFor(value, id, ".glb"), false);
        bool materials = false;
        foreach (var property in value.EnumerateObject())
            if (property.Name == "materials" && property.Value.ValueKind is (JsonValueKind.True or JsonValueKind.False)) materials = property.Value.GetBoolean();
            else if (property.Name != "path") throw new InvalidDataException($"Rig '{id}' takes a path and \"materials\": true. Received '{property.Name}': {property.Value.GetRawText()}.");
        return (PathFor(value.TryGetProperty("path", out var path) ? path : default, id, ".glb"), materials);
    }

    private static T Decode<T>(string id, string path, Func<string, Stream?> open, Func<Stream, T> read)
    {
        try
        {
            using var stream = open(path) ?? throw new InvalidDataException("Resource is missing.");
            return read(stream);
        }
        catch (Exception e) when (e is IOException or InvalidDataException)
        {
            // The project host reports the base exception, including during static initialization.
            throw new InvalidDataException($"Asset '{id}' (Assets/{path}) failed to load. {e.Message}");
        }
    }

    // { "path": "Prepared/….mlod", "stream": true }. The whole file is read and checked here, and its finer levels are
    // let go again, so it does not count toward the limit of prepared meshes.
    private void AddStreamed(string id, JsonElement value, Func<string, Stream?> open, Dictionary<string, StreamedMesh> files)
    {
        foreach (var property in value.EnumerateObject())
            if (property.Name is not ("path" or "stream") || property.Name == "stream" && property.Value.ValueKind != JsonValueKind.True)
                throw new InvalidDataException($"Mesh '{id}' has an invalid property '{property.Name}'. Expected a path and \"stream\": true.");
        string path = PathFor(value.TryGetProperty("path", out var file) ? file : default, id, ".mlod");
        if (!files.TryGetValue(path, out var mesh))
            files.Add(path, mesh = Decode(id, path, open, s =>
                new StreamedMesh(MeshDetailSet.Read(s), (at, bytes) => _source.ReadPart(path, at, bytes), path)));
        _streamed.Add(id, mesh);
        var levels = mesh.Levels();
        foreach (var level in levels) level.Describe(new(id));
        _models.Add(id, levels[0]);
        _metadata.Add(new("mesh", id, path, Vertices: mesh.Sizes[0].Vertices, Triangles: mesh.Sizes[0].Triangles)
        {
            Levels = [.. mesh.Sizes.Select(static s => new MeshLevelInfo(s.Vertices, s.Triangles, s.Vertices))],
            CollisionTriangles = mesh.Collider?.TriangleCount ?? 0
        });
    }

    // A path, or { "path": "...", "stream": true, "loopStart": 1.5, "loopEnd": 9 } with times in seconds.
    private void AddSound(string id, JsonElement value, Func<string, Stream?> open, Dictionary<string, byte[]> files)
    {
        bool? stream = null;
        float? loopStart = null, loopEnd = null;
        JsonElement pathValue = value;
        if (value.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in value.EnumerateObject())
                switch (property.Name)
                {
                    case "path": pathValue = property.Value; break;
                    case "stream" when property.Value.ValueKind is JsonValueKind.True or JsonValueKind.False:
                        stream = property.Value.GetBoolean();
                        break;
                    case "loopStart" when property.Value.TryGetSingle(out float start): loopStart = start; break;
                    case "loopEnd" when property.Value.TryGetSingle(out float end): loopEnd = end; break;
                    default: throw new InvalidDataException($"Sound '{id}' has an invalid property '{property.Name}'.");
                }
            if (pathValue.ValueKind == JsonValueKind.Object) throw new InvalidDataException($"Sound '{id}' needs a path.");
        }
        string path = PathFor(pathValue, id, ".ogg", ".wav");
        if (!files.TryGetValue(path, out var bytes))
        {
            bytes = Decode(id, path, open, ReadAll);
            files.Add(path, bytes);
        }
        var clip = Decode(id, path, _ => SoundClip.Load(bytes, stream));
        if (loopStart != null || loopEnd != null)
        {
            try
            {
                clip = clip.WithLoop(loopStart ?? 0, loopEnd);
            }
            catch (ArgumentOutOfRangeException)
            {
                throw new InvalidDataException($"Sound '{id}' needs 0 <= loopStart < loopEnd <= its duration of {clip.Duration:0.###} s.");
            }
        }
        _sounds.Add(id, clip);
        _metadata.Add(new("sound", id, path)
        {
            Sound = new(clip.Rate, clip.Channels, clip.Frames, clip.Duration, clip.Streamed, clip.LoopStart, clip.LoopEnd)
        });
    }

    private static byte[] ReadAll(Stream stream)
    {
        if (stream.CanSeek && stream.Length > SoundFileLimit) throw new InvalidDataException("Sound files are limited to 512 MB.");
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        if (copy.Length > SoundFileLimit) throw new InvalidDataException("Sound files are limited to 512 MB.");
        return copy.ToArray();
    }

    private const long SoundFileLimit = 512L << 20;

    private static T Decode<T>(string id, string path, Func<string, T> read)
    {
        try
        {
            return read(path);
        }
        catch (Exception e) when (e is IOException or InvalidDataException)
        {
            throw new InvalidDataException($"Asset '{id}' (Assets/{path}) failed to load. {e.Message}");
        }
    }

    private void AddSprite(string id, JsonElement value, string atlasPath)
    {
        if (value.ValueKind != JsonValueKind.Array || value.GetArrayLength() != 4 ||
            value.EnumerateArray().Any(v => v.ValueKind != JsonValueKind.Number || !v.TryGetInt32(out _)))
            throw new InvalidDataException($"Sprite '{id}' needs [x, y, width, height] in whole pixels.");
        int x = value[0].GetInt32(), y = value[1].GetInt32(), w = value[2].GetInt32(), h = value[3].GetInt32();
        if (x < 0 || y < 0 || w <= 0 || h <= 0 || x > Atlas.Width - w || y > Atlas.Height - h)
            throw new InvalidDataException($"Sprite '{id}' lies outside '{atlasPath}' or has empty dimensions.");
        Vertex Corner(int u, int v) => new(new(u - .5f, .5f - v, 0), Vector3.Zero, Vector4.One,
            new((x + u * w) / (float)Atlas.Width, (y + v * h) / (float)Atlas.Height));
        var sprite = new Mesh([Corner(0, 0), Corner(0, 1), Corner(1, 1), Corner(1, 0)], [0, 1, 2, 0, 2, 3]);
        sprite.Describe(new(id));
        _sprites.Add(id, sprite);
        _metadata.Add(new("sprite", id, atlasPath, x, y, w, h, 4, 2));
    }
}
