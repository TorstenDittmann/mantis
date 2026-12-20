using System.Globalization;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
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
    private readonly Dictionary<string, SkinnedModel> _rigs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, MeshDetailSet> _details = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Mesh> _models = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Mesh> _sprites = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Vector4> _materials = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ModelScene> _scenes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, EnvironmentMap> _environments = new(StringComparer.Ordinal);
    private readonly Dictionary<string, SurfaceShader> _surfaces = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ScreenShader> _screens = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ResolveShader> _resolves = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ParticleEffect> _particles = new(StringComparer.Ordinal);
    private readonly Dictionary<string, SoundClip> _sounds = new(StringComparer.Ordinal);
    private readonly List<AssetInfo> _metadata = [];

    private Assets() { }
    public Atlas Atlas { get; private set; } = Atlas.White;
    public IReadOnlyList<AssetInfo> Metadata => _metadata;
    public SkinnedModel Rig(string id) => Lookup(_rigs, "rig", id);
    public MeshDetailSet Details(string id) => Lookup(_details, "prepared mesh", id);
    public Mesh Mesh(string id) => Lookup(_models, "mesh", id);
    public Mesh Sprite(string id) => Lookup(_sprites, "sprite", id);
    public Vector4 Material(string id) => Lookup(_materials, "material", id);
    public ModelScene Scene(string id) => Lookup(_scenes, "scene", id);
    public EnvironmentMap Environment(string id) => Lookup(_environments, "environment", id);
    /// <summary>A prepared surface shader. Create material instances from it once and reuse them.</summary>
    public SurfaceShader Surface(string id) => Lookup(_surfaces, "surface", id);
    /// <summary>A prepared screen function. Create an effect from it once and assign it to a Lens.</summary>
    public ScreenShader Screen(string id) => Lookup(_screens, "screen", id);
    /// <summary>A prepared resolve function. Create an effect from it once and assign it to Scene.Resolve.</summary>
    public ResolveShader Resolve(string id) => Lookup(_resolves, "resolve", id);
    /// <summary>A particle effect from the manifest's particles section. Start emitters from it. See docs/particles.md.</summary>
    public ParticleEffect Particles(string id) => Lookup(_particles, "particle effect", id);
    /// <summary>
    /// An Ogg Vorbis or WAV sound from the manifest's sounds section. Loading reads only headers:
    /// short clips decode on first playback and long ones stream. See docs/audio.md.
    /// </summary>
    public SoundClip Sound(string id) => Lookup(_sounds, "sound", id);
    /// <summary>Every sound asset by ID, for example to preload them on a loading screen.</summary>
    public IReadOnlyDictionary<string, SoundClip> Sounds => _sounds;

    private static T Lookup<T>(Dictionary<string, T> entries, string kind, string id) =>
        entries.TryGetValue(id, out var value) ? value : throw new InvalidDataException($"Unknown {kind} '{id}'.");

    /// <summary>Preflight every resource named by Assets/manifest.json, once per assembly.</summary>
    public static Assets Load(Assembly assembly) => Cache.GetValue(assembly, static source =>
    {
        var resources = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string name in source.GetManifestResourceNames())
        {
            string path = name.Replace('\\', '/');
            if (path.StartsWith("Assets/", StringComparison.Ordinal) && !resources.TryAdd(path[7..], name))
                throw new InvalidDataException($"Duplicate game resource '{path}'.");
        }
        Stream? Open(string path) =>
            resources.TryGetValue(path, out string? name) ? source.GetManifestResourceStream(name) : null;
        using var manifest = Open("manifest.json") ?? throw new InvalidDataException("Missing Assets/manifest.json.");
        return Load(manifest, Open);
    });

    /// <summary>
    /// Load manifest.json and the files it names from a directory, such as a project's Assets
    /// folder while it is being edited. Throws <see cref="InvalidDataException"/> naming the asset.
    /// </summary>
    public static Assets LoadDirectory(string directory)
    {
        string root = Path.GetFullPath(directory);
        Stream? Open(string path)
        {
            string file = Path.Combine(root, path);
            return File.Exists(file) ? File.OpenRead(file) : null;
        }
        using var manifest = Open("manifest.json") ?? throw new InvalidDataException($"Missing manifest.json in '{root}'.");
        return Load(manifest, Open);
    }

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
        try
        {
            using var doc = JsonDocument.Parse(manifest, new JsonDocumentOptions { AllowDuplicateProperties = false });
            var assets = new Assets();
            assets.ReadManifest(doc.RootElement, open);
            return assets;
        }
        catch (JsonException e)
        {
            throw new InvalidDataException($"Invalid Assets/manifest.json. {e.Message}");
        }
    }

    private void ReadManifest(JsonElement root, Func<string, Stream?> open)
    {
        if (root.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("Assets/manifest.json must contain an object.");
        string? atlasPath = null;
        if (root.TryGetProperty("atlas", out var texture))
        {
            atlasPath = PathFor(texture, "atlas", ".png");
            Atlas = Decode("atlas", atlasPath, open, ReadPng);
            _metadata.Add(new("atlas", "atlas", atlasPath, Width: Atlas.Width, Height: Atlas.Height));
        }

        var rigFiles = new Dictionary<string, SkinnedModel>(StringComparer.Ordinal);
        var detailFiles = new Dictionary<string, MeshDetailSet>(StringComparer.Ordinal);
        int detailBudget = MeshDetailSet.MaxBytes;
        var meshFiles = new Dictionary<string, Mesh>(StringComparer.Ordinal);
        var sceneBudget = new SceneBudget();
        var sceneFiles = new Dictionary<string, ModelScene>(StringComparer.Ordinal);
        var sceneTextures = new Dictionary<string, (string Path, PreparedTexture Texture)[]>(StringComparer.Ordinal);
        var environmentFiles = new Dictionary<string, EnvironmentMap>(StringComparer.Ordinal);
        var surfaceFiles = new Dictionary<string, SurfaceShader>(StringComparer.Ordinal);
        var screenFiles = new Dictionary<string, ScreenShader>(StringComparer.Ordinal);
        var resolveFiles = new Dictionary<string, ResolveShader>(StringComparer.Ordinal);
        var prefabs = new Dictionary<string, string>(StringComparer.Ordinal);
        var soundFiles = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        foreach (var section in root.EnumerateObject())
        {
            if (section.Name == "atlas")
                continue;
            if (section.Name is not ("meshes" or "sprites" or "materials" or "rigs" or "prefabs" or "environments" or "scenes" or "surfaces" or "screens" or "resolves" or "particles" or "sounds"))
                throw new InvalidDataException($"Unsupported asset section '{section.Name}'.");
            if (section.Value.ValueKind != JsonValueKind.Object)
                throw new InvalidDataException($"Expected an object of stable IDs in '{section.Name}'.");
            foreach (var entry in section.Value.EnumerateObject())
            {
                string id = entry.Name;
                JsonElement value = entry.Value;
                if (!ValidId(id))
                    throw new InvalidDataException($"Invalid ID '{id}' in '{section.Name}'.");

                switch (section.Name)
                {
                    case "scenes":
                        string scenePath = PathFor(value, id, ".glb");
                        if (!sceneFiles.TryGetValue(scenePath, out var model))
                        {
                            // Prepared textures sit beside the GLB and are shared by every scene that names them.
                            string folder = scenePath[..(scenePath.LastIndexOf('/') + 1)];
                            sceneBudget.Open = name => open(folder + name);
                            sceneBudget.Used.Clear();
                            model = Decode(id, scenePath, open, stream => ReadScene(stream, sceneBudget));
                            sceneFiles.Add(scenePath, model);
                            sceneTextures.Add(scenePath, sceneBudget.Used.Select(name => (folder + name,
                                sceneBudget.Textures[name].Prepared!)).ToArray());
                        }
                        _scenes.Add(id, model);
                        foreach (var part in model.Primitives)
                            part.Mesh.Describe(new(id, part.MeshName, part.MaterialName));
                        var unique = model.Primitives.Select(p => p.Mesh).Distinct().ToArray();
                        _metadata.Add(new("scene", id, scenePath,
                            Vertices: unique.Sum(m => m.Vertices.Length),
                            Triangles: unique.Sum(m => m.Indices.Length / 3))
                        {
                            Nodes = model.Nodes.Count(n => n.Active), Primitives = model.Primitives.Count,
                            Materials = model.Primitives.Select(p => p.MaterialIndex).Distinct().Count(),
                            // Cap names in CLI and MCP responses. Counts above cover the complete scene.
                            NodeNames = model.Nodes.Where(n => n.Active).Select(n => n.Name).Take(128).ToArray(),
                            MaterialNames = model.Primitives.DistinctBy(p => p.MaterialIndex)
                                .Select(p => p.MaterialName).Take(128).ToArray(),
                            Diagnostics = model.Diagnostics,
                            Textures = sceneTextures[scenePath].Length == 0 ? null : sceneTextures[scenePath]
                                .Select(t => TextureInfo.From(t.Path, t.Texture)).ToArray()
                        });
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
                    case "prefabs":
                        if (prefabs.Count >= 4096) throw new InvalidDataException("More than 4096 prefabs.");
                        string source = PathFor(value, id, ".json");
                        prefabs.Add(id, source);
                        _metadata.Add(new("prefab", id, source));
                        break;
                    case "meshes":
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
                        _metadata.Add(new("mesh", id, path, Vertices: mesh.Vertices.Length, Triangles: mesh.Indices.Length / 3)
                        {
                            Levels = details?.Levels.Select(l => new MeshLevelInfo(l.Mesh.Vertices.Length,
                                l.Mesh.Indices.Length / 3, l.Tangents.Length)).ToArray(),
                            CollisionTriangles = details?.Collider?.TriangleCount ?? 0
                        });
                        break;
                    case "rigs":
                        string file = PathFor(value, id, ".glb");
                        if (!rigFiles.TryGetValue(file, out var rig))
                        {
                            rig = Decode(id, file, open, ReadRig);
                            rigFiles.Add(file, rig);
                        }
                        _rigs.Add(id, rig);
                        foreach (var part in rig.Parts)
                            part.Mesh.Describe(rig.Parts.Count == 1 ? new(id) : new(id, Part: part.Name));
                        _metadata.Add(new("rig", id, file, Vertices: rig.VertexCount, Triangles: rig.TriangleCount)
                        {
                            Bones = rig.Bones.Count, Clips = rig.Clips.ToDictionary(c => c.Name, c => c.Duration),
                            Parts = rig.Parts.Count > 1 ? rig.Parts.Select(p => p.Name).ToArray() : null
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
            }
        }
        // Resolve references only after all asset IDs are known.
        if (prefabs.Count != 0) CompilePrefabs(prefabs, open);
    }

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
