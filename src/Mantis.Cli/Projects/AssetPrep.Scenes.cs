namespace Mantis.Cli;

internal sealed partial class AssetPrep
{
    private const string SceneFormat = "mantis.gltf/1";
    private sealed record PackedScene(string Format, string[] Sources, string Output)
    {
        /// <summary>Prepared texture files the GLB references, relative to Assets.</summary>
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public string[]? Textures { get; init; }
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public ScanCost? Scan { get; init; }
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public SplatCost? Splats { get; init; }
    }

    // A glTF file can name external buffers and images. Track them exactly like direct recipe inputs.
    private Dictionary<string, PackedScene> ReadSources(IEnumerable<string> paths,
        SortedDictionary<string, License> licenses, HashSet<string> inactive, SortedDictionary<string, string> maps, SortedDictionary<string, string> scenes, HashSet<string> streamed,
        SortedDictionary<string, string> scans, Dictionary<string, ScanBuilder.Settings> scanSettings,
        SortedDictionary<string, string> splats, Dictionary<string, SplatSettings> splatSettings,
        TextureSettings? textures, string target, Metadata? old, List<string> packed, CancellationToken token)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var files = new Dictionary<string, PackedScene>(StringComparer.Ordinal);
        // Texture sources can reach 8192 pixels on a side, so the source budget covers several large PNGs.
        int remaining = 1024 * MiB;
        long outputBytes = 0;
        var outputs = new HashSet<string>(StringComparer.Ordinal);
        foreach (string path in paths.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal))
            Read(path);
        PackMaps(maps.Values, Read, token);
        foreach (string path in scenes.Values.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal))
        {
            Read(path);
            PackedScene scene;
            var prior = old?.Scenes?.GetValueOrDefault(path);
            // Only the root document can name dependencies. If it changed, discard the old list
            // before opening anything so a removed texture can be deleted in the same edit.
            string format = IsSculta(path) ? ScultaFilter : SceneFormat;
            // Texture settings change every packed scene, including its prepared texture names.
            if (textures != null) format += $";{TextureFilter};{Digest(Encode(textures))}";
            if (streamed.Contains(path)) format += ";" + StreamFormat;
            if (Current(prior, path, format, ".glb"))
            {
                scene = prior!;
                if (IsSculta(path)) _priorModels.TryAdd(_dependencies[path].Sha256, scene.Output);
            }
            else
            {
                var sources = new HashSet<string>(StringComparer.Ordinal) { path };
                var prepared = new SortedSet<string>(StringComparer.Ordinal);
                Func<byte[], GltfPack.ImageUse, string>? prepare = textures == null ? null : (png, use) =>
                {
                    string file = PrepareTexture(path, png, use, textures, old, token);
                    prepared.Add("Prepared/" + file);
                    return file;
                };
                byte[] glb = IsSculta(path) ? ModelBytes(path, token) : Pack(path, sources, prepare);
                if (streamed.Contains(path)) glb = GltfPack.Stream(glb, SpansOf(path, glb, out _));
                scene = new(format, sources.Order(StringComparer.Ordinal).ToArray(), $"Prepared/{Digest(glb)}.glb")
                {
                    Textures = prepared.Count > 0 ? [.. prepared] : null
                };
                _outputs.TryAdd(scene.Output, glb);
                packed.Add(path);
            }
            if (outputs.Add(scene.Output))
            {
                outputBytes += _outputs.TryGetValue(scene.Output, out var data)
                    ? data.Length : new FileInfo(SafePath(_assets, scene.Output)).Length;
                if (outputBytes > 128 * MiB) throw Error("Packed glTF scenes exceed 128 MiB.");
            }
            files.Add(path, scene);
        }

        PackScans(scans, scanSettings, textures ?? DefaultTextures(target), old, packed, Pack, Current, token);
        PackSplats(splats, splatSettings, old, packed, Read, Current, token);

        foreach (string path in licenses.Keys)
            if (!_inputs.ContainsKey(path) && !inactive.Contains(path)) throw Error($"License for unused source '{path}'.");
        foreach (var scan in _scanFiles.Values)
            foreach (string source in scan.Sources)
                // One entry for the document also covers the buffers and images that belong to it.
                _dependencies[source] = _dependencies[source] with { License = _dependencies[source].License ?? scan.Scan!.License };
        foreach (var cloud in _splatFiles.Values)
            foreach (string source in cloud.Sources)
                _dependencies[source] = _dependencies[source] with { License = _dependencies[source].License ?? cloud.Splats!.License };
        if (files.Count != 0 || scans.Count != 0 || splats.Count != 0)
        {
            // Cold loads visit views in file order. Cache hits visit sorted paths.
            var sorted = _dependencies.OrderBy(pair => pair.Key, StringComparer.Ordinal).ToArray();
            _dependencies.Clear();
            foreach (var pair in sorted) _dependencies.Add(pair.Key, pair.Value);
        }
        return files;

        byte[] Pack(string path, HashSet<string> sources, Func<byte[], GltfPack.ImageUse, string>? prepare) =>
            GltfPack.Pack(path, name => { sources.Add(name); return Read(name); }, (bytes, type) =>
            {
                token.ThrowIfCancellationRequested();
                return GltfImages.Normalize(bytes, type);
            }, prepare);

        bool Current(PackedScene? prior, string path, string format, string extension) =>
            prior?.Format == format && Unchanged(path) && prior.Sources.Contains(path)
                && prior.Sources.All(Unchanged) && old!.Files.TryGetValue(prior.Output, out var digest)
                && prior.Output == $"Prepared/{digest}{extension}" && (prior.Textures ?? []).All(t =>
                    old.Files.ContainsKey(t) && old.Textures?.GetValueOrDefault(t) is { } cost && !Uneven(cost));

        bool Unchanged(string name)
        {
            Read(name);
            return old!.Dependencies.GetValueOrDefault(name)?.Sha256 == _dependencies[name].Sha256;
        }

        byte[] Read(string path)
        {
            token.ThrowIfCancellationRequested();
            if (_inputs.TryGetValue(path, out var input)) return input;
            if (!names.Add(path)) throw Error($"Case collision for source '{path}'.");
            string file = SafePath(project, "Art/" + path);
            if (!File.Exists(file)) throw Error($"Missing source 'Art/{path}'. Check filename case.");
            byte[] data = ReadSmall(file, remaining);
            remaining -= data.Length;
            _inputs.Add(path, data);
            _dependencies.Add(path, new(Digest(data), data.Length, licenses.GetValueOrDefault(path)?.Name) { Credit = licenses.GetValueOrDefault(path)?.Credit });
            return data;
        }
    }
}
