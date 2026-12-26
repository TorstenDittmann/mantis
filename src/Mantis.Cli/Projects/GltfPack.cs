using System.Buffers.Binary;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Game;
using Mantis.Rendering;

namespace Mantis.Cli;

/// <summary>Resolve glTF resources through the project reader and emit a self-contained GLB 2.0.</summary>
internal static class GltfPack
{
    private const int MaxBytes = 128 * 1024 * 1024, MaxJson = 8 * 1024 * 1024, MaxEntries = 65536;
    // External sources of one glTF file. Prepared textures leave the GLB, so only its output keeps MaxBytes.
    private const int SourceBytes = 512 * 1024 * 1024;
    private const uint Glb = 0x46546c67, Json = 0x4e4f534a, Bin = 0x004e4942;
    /// <summary>MIME type of a prepared texture file stored beside the GLB.</summary>
    public const string PreparedMime = Assets.PreparedMime;
    private const int PngLimit = 4096;

    /// <summary>How materials sample an image. Cutoff is set for alpha-tested base color.</summary>
    internal readonly record struct ImageUse(TextureRole Role, float? Cutoff, string Name = "");

    // The optional transcoder receives the encoded bytes and source MIME type. The optional
    // preparer receives each distinct normalized PNG and its use, and returns a sibling file name.
    public static byte[] Pack(string relativeSource, Func<string, byte[]> read,
        Func<byte[], string, byte[]>? normalizeImage = null, Func<byte[], ImageUse, string>? prepareImage = null)
    {
        try
        {
            string path = Local(relativeSource, false);
            bool binary = Path.GetExtension(path).ToLowerInvariant() switch
            {
                ".glb" => true, ".gltf" => false,
                _ => throw new InvalidDataException("Expected a .gltf or .glb file.")
            };
            var resources = new Resources(path[..(path.LastIndexOf('/') + 1)], read);
            var (root, chunk) = Parse(resources.File(path), binary);
            if (root["asset"]?["version"]?.GetValue<string>() != "2.0" ||
                root["asset"]?["minVersion"]?.GetValue<string>() is not (null or "2.0"))
                throw new InvalidDataException("Expected glTF 2.0 metadata.");
            if (Table(root, "extensionsRequired").Count != 0)
                throw new InvalidDataException($"Unsupported required glTF extension '{Table(root, "extensionsRequired")[0]}'.");
            Validate(root);
            foreach (string name in new[] { "images", "textures", "samplers", "materials" })
                if (Table(root, name).Count > 4096)
                    throw new InvalidDataException($"More than 4096 glTF {name}.");
            var buffers = ReadBuffers(Table(root, "buffers"), chunk, resources);
            var views = Table(root, "bufferViews");
            if (!root.ContainsKey("bufferViews")) root.Add("bufferViews", views);
            var payloads = new List<ReadOnlyMemory<byte>>(views.Count);
            foreach (var item in views)
            {
                var view = Object(item);
                var buffer = buffers[Index(view, "buffer", buffers.Length)];
                int offset = Number(view, "byteOffset", 0), length = Number(view, "byteLength");
                if (offset < 0 || length <= 0 || offset > buffer.Length - length)
                    throw new InvalidDataException("glTF bufferView exceeds its declared buffer.");
                payloads.Add(buffer.Slice(offset, length));
            }

            var images = Table(root, "images");
            foreach (var item in Table(root, "textures")) Index(Object(item), "source", images.Count);
            CheckAccessors(Table(root, "accessors"), images, views.Count);
            // Remember external file names before packing replaces each URI with a bufferView.
            var sources = images.Select(i => i?["uri"]?.GetValue<string>() is { } uri && !uri.StartsWith("data:",
                StringComparison.OrdinalIgnoreCase) ? uri : null).ToArray();
            var packed = PackImages(images, views, payloads, resources, normalizeImage, prepareImage != null);
            if (prepareImage != null) PrepareImages(root, images, views, payloads, packed, sources, prepareImage);
            return Write(root, views, payloads);
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or ArgumentException or FormatException
            or OverflowException or IOException or InvalidDataException)
        {
            throw new InvalidDataException($"Art/{relativeSource}: {e.Message}");
        }
    }

    private static JsonObject Object(JsonNode? node) =>
        node as JsonObject ?? throw new InvalidDataException("Expected a glTF object.");

    private static JsonArray Table(JsonObject root, string name) => !root.ContainsKey(name) ? [] :
        root[name] as JsonArray ?? throw new InvalidDataException($"Expected a glTF {name} array.");

    private static int Number(JsonObject obj, string key, int? fallback = null) =>
        !obj.ContainsKey(key) && fallback.HasValue ? fallback.Value :
        obj[key]?.GetValue<int>() ?? throw new InvalidDataException($"Expected glTF '{key}'.");

    private static int Index(JsonObject obj, string key, int count)
    {
        int n = Number(obj, key);
        return (uint)n < count ? n : throw new InvalidDataException($"Invalid glTF {key} index {n}.");
    }

    private static void Validate(JsonNode? node, bool extended = false)
    {
        if (node is JsonArray items)
        {
            if (items.Count > MaxEntries) throw new InvalidDataException("More than 65536 glTF entries.");
            foreach (var item in items) Validate(item, extended);
        }
        else if (node is JsonObject obj)
        {
            foreach (var (name, child) in obj)
            {
                // Optional material/node hints survive for loader diagnostics. We
                // cannot relocate buffers or resolve files owned by an extension.
                if (extended && name is "uri" or "url" or "buffer" or "bufferView" or "source")
                    throw new InvalidDataException($"Unsupported glTF extension resource '{name}'.");
                Validate(child, extended || name == "extensions");
            }
        }
    }

    private static void CheckAccessors(JsonArray accessors, JsonArray images, int viewCount)
    {
        // An appended image view must not make an invalid accessor reference
        // valid. Replacing a JPEG in place must never change geometry bytes.
        var imageViews = new HashSet<int>();
        foreach (var item in images)
            if (Object(item).ContainsKey("bufferView")) imageViews.Add(Index(Object(item), "bufferView", viewCount));
        foreach (var item in accessors)
        {
            var accessor = Object(item);
            if (Number(accessor, "count") is < 1 or > 48_000_000)
                throw new InvalidDataException("Invalid glTF accessor count.");
            if (accessor.ContainsKey("bufferView")) Check(accessor);
            if (accessor["sparse"] is JsonObject sparse)
            {
                Check(Object(sparse["indices"]));
                Check(Object(sparse["values"]));
            }
        }

        void Check(JsonObject entry)
        {
            if (imageViews.Contains(Index(entry, "bufferView", viewCount)))
                throw new InvalidDataException("A glTF image cannot share its bufferView with an accessor.");
        }
    }

    private static (JsonObject, ReadOnlyMemory<byte>) Parse(byte[] source, bool binary)
    {
        ReadOnlySpan<byte> json = source;
        ReadOnlyMemory<byte> chunk = default;
        if (binary)
        {
            uint Word(int i) => BinaryPrimitives.ReadUInt32LittleEndian(source.AsSpan(i));
            if (source.Length < 20 || Word(0) != Glb || Word(4) != 2 || Word(8) != source.Length ||
                Word(12) is 0 or > MaxJson || Word(12) % 4 != 0 || Word(12) > source.Length - 20 || Word(16) != Json)
                throw new InvalidDataException("Invalid GLB header or JSON chunk.");
            int size = (int)Word(12), pos = 20 + size;
            json = source.AsSpan(20, size);
            if (pos != source.Length)
            {
                if (source.Length - pos < 8 || Word(pos) != source.Length - pos - 8 || Word(pos) == 0 ||
                    Word(pos) % 4 != 0 || Word(pos + 4) != Bin)
                    throw new InvalidDataException("Expected one aligned GLB BIN chunk.");
                chunk = source.AsMemory(pos + 8);
            }
        }
        if (json.Length > MaxJson) throw new InvalidDataException("glTF JSON exceeds 8 MiB.");
        return (Object(JsonNode.Parse(json, documentOptions: new() { AllowDuplicateProperties = false })), chunk);
    }

    // Decode each URI segment independently. Escaped path separators, literal
    // percent signs, schemes, traversal, query strings and fragments are invalid.
    private static string Local(string path, bool uri)
    {
        if (path.Length > 4096) throw new InvalidDataException("glTF path is too long.");
        var parts = path.Split('/');
        for (int i = 0; i < parts.Length; i++)
        {
            string part = uri ? Uri.UnescapeDataString(parts[i]) : parts[i];
            if (part.Length is 0 or > 255 || part.EndsWith('.') || part.EndsWith(' ') || Device(part) ||
                part.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not ('_' or '-' or '.' or ' ')))
                throw new InvalidDataException($"Expected a safe, relative glTF path. Received '{path}'.");
            parts[i] = part;
        }
        return string.Join('/', parts);

        static bool Device(string part)
        {
            string stem = part.Split('.', 2)[0].TrimEnd().ToUpperInvariant();
            return stem is "CON" or "PRN" or "AUX" or "NUL" ||
                stem.Length == 4 && (stem[..3] is "COM" or "LPT") && stem[3] is >= '1' and <= '9';
        }
    }

    private sealed class Resources(string folder, Func<string, byte[]> read)
    {
        private readonly Dictionary<string, byte[]> _files = new(StringComparer.Ordinal);
        private int _remaining = SourceBytes;

        public byte[] File(string path)
        {
            if (_files.TryGetValue(path, out var bytes)) return bytes;
            bytes = read(path) ?? throw new InvalidDataException($"Missing resource Art/{path}.");
            if (bytes.Length > _remaining) throw new InvalidDataException("glTF sources exceed 512 MiB.");
            _remaining -= bytes.Length;
            _files.Add(path, bytes);
            return bytes;
        }

        public byte[] Resolve(string uri, bool image, out string? mime)
        {
            mime = null;
            if (!uri.StartsWith("data:", StringComparison.OrdinalIgnoreCase)) return File(folder + Local(uri, true));
            int comma = uri.IndexOf(',');
            if (comma is < 13 or > 64 || !uri.AsSpan(0, comma).EndsWith(";base64", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Expected a base64 glTF data URI.");
            mime = uri[5..(comma - 7)].ToLowerInvariant();
            if (image ? mime is not ("image/png" or "image/jpeg") :
                mime is not ("application/octet-stream" or "application/gltf-buffer"))
                throw new InvalidDataException($"Unsupported glTF data URI type '{mime}'.");
            return Convert.FromBase64String(uri[(comma + 1)..]);
        }
    }

    private static ReadOnlyMemory<byte>[] ReadBuffers(JsonArray entries, ReadOnlyMemory<byte> chunk, Resources resources)
    {
        var buffers = new ReadOnlyMemory<byte>[entries.Count];
        for (int i = 0; i < entries.Count; i++)
        {
            var entry = Object(entries[i]);
            int length = Number(entry, "byteLength");
            if (length <= 0 || length > MaxBytes) throw new InvalidDataException($"Invalid glTF buffer {i} length.");
            if (entry.ContainsKey("uri"))
            {
                string uri = entry["uri"]?.GetValue<string>() ?? throw new InvalidDataException("Invalid buffer URI.");
                buffers[i] = resources.Resolve(uri, false, out _);
                if (buffers[i].Length != length) throw new InvalidDataException($"Length mismatch for glTF buffer {i}.");
            }
            else
            {
                if (i != 0 || chunk.Length < length || chunk.Length - length > 3 ||
                    chunk.Span[length..].ContainsAnyExcept((byte)0))
                    throw new InvalidDataException("Missing or inconsistent GLB binary buffer.");
                buffers[i] = chunk[..length];
                chunk = default;
            }
        }
        if (!chunk.IsEmpty) throw new InvalidDataException("Unreferenced GLB binary chunk.");
        return buffers;
    }

    // Returns the bufferView of each image. Prepared images are decoded later by the preparer,
    // which applies its own budget, so only runtime PNGs count against the decoded limit.
    private static int[] PackImages(JsonArray images, JsonArray views, List<ReadOnlyMemory<byte>> payloads,
        Resources resources, Func<byte[], string, byte[]>? normalize, bool prepared)
    {
        int existing = views.Count, encodedBudget = MaxBytes, decodedBudget = MaxBytes;
        var result = new int[images.Count];
        int position = 0;
        var converted = prepared && normalize != null ? ConvertImages(images, payloads, normalize) : [];
        var seen = new Dictionary<string, (int View, string Mime)>(StringComparer.Ordinal);
        foreach (var item in images)
        {
            var image = Object(item);
            bool external = image.ContainsKey("uri");
            if (external == image.ContainsKey("bufferView"))
                throw new InvalidDataException("Expected exactly one image URI or bufferView.");
            string? mime = image["mimeType"]?.GetValue<string>()?.ToLowerInvariant();
            if (mime is not (null or "image/png" or "image/jpeg") || !external && mime == null)
                throw new InvalidDataException("Expected an image/png or image/jpeg MIME type.");
            int index = external ? -1 : Index(image, "bufferView", existing);
            string? uri = image["uri"]?.GetValue<string>();
            if (external && uri == null) throw new InvalidDataException("Invalid image URI.");
            string key = external ? "uri:" + uri : $"view:{index}";
            if (!seen.TryGetValue(key, out var packed))
            {
                byte[] bytes;
                if (uri != null)
                {
                    bytes = resources.Resolve(uri, true, out var media);
                    if (mime != null && media != null && mime != media)
                        throw new InvalidDataException("Image MIME type differs from its data URI.");
                    mime ??= media;
                }
                else
                {
                    var view = Object(views[index]);
                    if (view.ContainsKey("byteStride") || view.ContainsKey("target"))
                        throw new InvalidDataException("Invalid image bufferView layout.");
                    bytes = Embedded(payloads[index]);
                }

                string format = IsPng(bytes) ? "image/png" :
                    bytes is [255, 216, 255, ..] ? "image/jpeg" :
                    throw new InvalidDataException("Expected PNG or JPEG image bytes.");
                if (mime != null && mime != format)
                    throw new InvalidDataException("Image MIME type differs from its contents.");
                if (format == "image/jpeg" || NeedsConversion(bytes))
                {
                    if (normalize == null)
                        throw new InvalidDataException($"A {format} image needs conversion to 8-bit RGB or RGBA PNG.");
                    bytes = converted.GetValueOrDefault(index) ?? normalize(bytes, format) ?? throw new InvalidDataException("No converted image data.");
                    if (NeedsConversion(bytes))
                        throw new InvalidDataException("Expected a converted 8-bit RGB or RGBA PNG.");
                }
                if (!prepared && (encodedBudget -= bytes.Length) < 0)
                    throw new InvalidDataException("Packed glTF images exceed 128 MiB.");
                if (!prepared && Math.Max(BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16)),
                        BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20))) > PngLimit)
                    throw new InvalidDataException(
                        $"Images larger than {PngLimit} pixels need the textures section of prepare.json.");
                using var stream = new MemoryStream(bytes, false);
                var decoded = Assets.ReadPng(stream, PreparedTexture.MaxSize);
                if (!prepared && (decodedBudget -= decoded.Pixels.Length) < 0)
                    throw new InvalidDataException("Decoded glTF images exceed 128 MiB.");
                if (external)
                {
                    if (views.Count == MaxEntries) throw new InvalidDataException("Too many packed glTF bufferViews.");
                    index = views.Count;
                    views.Add(new JsonObject());
                    payloads.Add(bytes);
                }
                else payloads[index] = bytes;
                packed = (index, format);
                seen.Add(key, packed);
            }
            if (mime != null && mime != packed.Mime)
                throw new InvalidDataException("Image MIME type differs from its contents.");
            image.Remove("uri");
            image["bufferView"] = packed.View;
            image["mimeType"] = "image/png";
            result[position++] = packed.View;
        }
        return result;
    }

    private static byte[] Embedded(ReadOnlyMemory<byte> image) =>
        (IsPng(image.Span) ? image[..Assets.UnpaddedPng(image.Span)] : image).ToArray();

    // Conversion is most of the time spent on a large scene, so embedded images convert side by side.
    // A failure is left out: the ordered pass converts that image again and reports the first error.
    private static Dictionary<int, byte[]> ConvertImages(JsonArray images, List<ReadOnlyMemory<byte>> payloads, Func<byte[], string, byte[]> normalize)
    {
        int[] views = images.OfType<JsonObject>().Select(i => i["bufferView"] is JsonValue v && v.TryGetValue(out int view) ? view : -1)
            .Where(v => v >= 0 && v < payloads.Count).Distinct().ToArray();
        var results = new byte[]?[views.Length];
        Parallel.For(0, views.Length, i =>
        {
            try
            {
                byte[] bytes = Embedded(payloads[views[i]]);
                if (IsPng(bytes) ? NeedsConversion(bytes) : bytes is [255, 216, 255, ..])
                    results[i] = normalize(bytes, IsPng(bytes) ? "image/png" : "image/jpeg");
            }
            catch (Exception) { }
        });
        return Enumerable.Range(0, views.Length).Where(i => results[i] != null).ToDictionary(i => views[i], i => results[i]!);
    }

    // Materials decide how an image is filtered. Mixed normal and other uses fall back to plain data.
    private static ImageUse[] Uses(JsonObject root, int count)
    {
        var textures = Table(root, "textures");
        var roles = new TextureRole?[count];
        var cutoffs = new float?[count];
        foreach (var item in Table(root, "materials"))
        {
            var material = Object(item);
            bool mask = material["alphaMode"]?.GetValue<string>() == "MASK";
            float cutoff = material.ContainsKey("alphaCutoff") ? material["alphaCutoff"]!.GetValue<float>() : .5f;
            var pbr = material["pbrMetallicRoughness"] as JsonObject;
            Use(pbr?["baseColorTexture"], TextureRole.Color, mask ? cutoff : null);
            Use(pbr?["metallicRoughnessTexture"], TextureRole.Data, null);
            Use(material["normalTexture"], TextureRole.Normal, null);
            Use(material["occlusionTexture"], TextureRole.Data, null);
            Use(material["emissiveTexture"], TextureRole.Color, null);
        }
        return Enumerable.Range(0, count).Select(i => new ImageUse(roles[i] ?? TextureRole.Data, cutoffs[i])).ToArray();

        void Use(JsonNode? info, TextureRole role, float? cutoff)
        {
            if (info is not JsonObject reference || !reference.ContainsKey("index")) return;
            int image = Index(Object(textures[Index(reference, "index", textures.Count)]), "source", count);
            roles[image] = roles[image] switch
            {
                null => role,
                var current when current == role => role,
                TextureRole.Normal => TextureRole.Data,
                _ when role == TextureRole.Normal => TextureRole.Data,
                _ => TextureRole.Color
            };
            if (cutoff != null) cutoffs[image] ??= cutoff;
        }
    }

    // Replace each embedded PNG by a prepared sibling file, then drop the PNG bytes from the BIN.
    private static void PrepareImages(JsonObject root, JsonArray images, JsonArray views, List<ReadOnlyMemory<byte>> payloads,
        int[] packed, string?[] sources, Func<byte[], ImageUse, string> prepare)
    {
        var uses = Uses(root, images.Count);
        var names = new Dictionary<int, string>();
        foreach (int view in packed.Distinct().Order())
        {
            var merged = Enumerable.Range(0, packed.Length).Where(i => packed[i] == view).Select(i => uses[i]).ToArray();
            var roles = merged.Select(u => u.Role).Distinct().ToArray();
            var role = roles.Length == 1 ? roles[0] : roles.Contains(TextureRole.Normal) ? TextureRole.Data : TextureRole.Color;
            var cutoff = role == TextureRole.Color ? merged.Select(u => u.Cutoff).FirstOrDefault(c => c != null) : null;
            // Name the first image entry by its source file or glTF name for cost reports.
            var first = Object(images[Array.IndexOf(packed, view)]);
            string label = sources[Array.IndexOf(packed, view)] ?? first["name"]?.GetValue<string>() ?? $"image {Array.IndexOf(packed, view)}";
            names.Add(view, prepare(payloads[view].ToArray(), new ImageUse(role, cutoff, label)));
        }
        for (int i = 0; i < images.Count; i++)
        {
            var image = Object(images[i]);
            image.Remove("bufferView");
            image["uri"] = names[packed[i]];
            image["mimeType"] = PreparedMime;
        }
        // Renumber the remaining views. Only accessors can still reference them.
        var removed = names.Keys.ToHashSet();
        var map = new int[views.Count];
        for (int i = 0, next = 0; i < map.Length; i++) map[i] = removed.Contains(i) ? -1 : next++;
        foreach (int view in removed.OrderDescending())
        {
            views.RemoveAt(view);
            payloads.RemoveAt(view);
        }
        foreach (var item in Table(root, "accessors"))
        {
            var accessor = Object(item);
            Remap(accessor);
            if (accessor["sparse"] is JsonObject sparse)
            {
                Remap(Object(sparse["indices"]));
                Remap(Object(sparse["values"]));
            }
        }

        void Remap(JsonObject entry)
        {
            if (entry.ContainsKey("bufferView")) entry["bufferView"] = map[Number(entry, "bufferView")];
        }
    }

    /// <summary>Record how many world units each prepared image covers, which makes the game load its levels as needed.</summary>
    public static byte[] Stream(byte[] glb, IReadOnlyDictionary<string, float> spans)
    {
        var (root, chunk) = Parse(glb, binary: true);
        Stamp(root, spans);
        int length = Number(Object(Table(root, "buffers")[0]), "byteLength");
        return Assemble(root, length, [chunk]);
    }

    /// <summary>The materials of a packed scene without its geometry.</summary>
    public static byte[] Materials(byte[] glb, IReadOnlyDictionary<string, float> spans)
    {
        var (root, _) = Parse(glb, binary: true);
        Stamp(root, spans);
        foreach (string name in root.Select(static p => p.Key).Where(static k => k is not ("asset" or "images" or "textures" or "samplers" or "materials")).ToArray())
            root.Remove(name);
        return JsonSerializer.SerializeToUtf8Bytes(root);
    }

    private static void Stamp(JsonObject root, IReadOnlyDictionary<string, float> spans)
    {
        foreach (var item in Table(root, "images"))
        {
            var image = Object(item);
            // Extras belong to the tool that exported the file. A value from there must not reach the game.
            var extras = image["extras"] as JsonObject;
            extras?.Remove(Assets.SpanProperty);
            if (image["uri"]?.GetValue<string>() is not { } uri || !spans.TryGetValue(uri, out float span)) continue;
            if (extras == null) image["extras"] = extras = [];
            extras[Assets.SpanProperty] = span;
        }
    }

    private static bool IsPng(ReadOnlySpan<byte> data) =>
        data.Length >= 8 && BinaryPrimitives.ReadUInt64BigEndian(data) == 0x89504e470d0a1a0a;

    // Inspect the entire PNG before handing unsupported pixel formats to an
    // optional decoder. Never silently turn an animation into its first frame.
    internal static bool NeedsConversion(ReadOnlySpan<byte> data)
    {
        if (!IsPng(data) || data.Length < 33 || BinaryPrimitives.ReadInt32BigEndian(data[8..]) != 13 ||
            !data.Slice(12, 4).SequenceEqual("IHDR"u8))
            throw new InvalidDataException("Missing PNG header.");
        if (BinaryPrimitives.ReadInt32BigEndian(data[16..]) is < 1 or > PreparedTexture.MaxSize ||
            BinaryPrimitives.ReadInt32BigEndian(data[20..]) is < 1 or > PreparedTexture.MaxSize)
            throw new InvalidDataException("PNG dimensions must be between 1 and 8192 pixels.");
        bool convert = data[24] != 8 || data[25] is not (2 or 3 or 6) || data[28] != 0;
        bool pixels = false;
        for (int offset = 8; offset <= data.Length - 12;)
        {
            int count = BinaryPrimitives.ReadInt32BigEndian(data[offset..]);
            if (count < 0 || count > data.Length - offset - 12)
                throw new InvalidDataException("Invalid PNG chunk length.");
            var type = data.Slice(offset + 4, 4);
            if (type.SequenceEqual("acTL"u8) || type.SequenceEqual("fcTL"u8) || type.SequenceEqual("fdAT"u8))
                throw new InvalidDataException("Animated PNG images are unsupported.");
            if (type.SequenceEqual("tRNS"u8) && data[25] != 3)
            {
                if (data[24] == 16 && data[25] == 2)
                    throw new InvalidDataException("Export 16-bit RGB PNGs with a transparency key as RGBA to preserve alpha.");
                convert = true;
            }
            if (type.SequenceEqual("IDAT"u8) && count > 0) pixels = true;
            offset += 12 + count;
            if (type.SequenceEqual("IEND"u8))
            {
                if (!pixels || count != 0 || offset != data.Length) break;
                return convert;
            }
        }
        throw new InvalidDataException("Invalid PNG ending or missing pixels.");
    }

    private static int Align(int bytes) => (bytes + 3) & ~3;

    private static byte[] Write(JsonObject root, JsonArray views, List<ReadOnlyMemory<byte>> payloads)
    {
        // Preserve view indices, names, strides and targets. Only referenced view
        // bytes travel into the BIN, so converted images leave no original copy.
        int size = 0;
        for (int i = 0; i < payloads.Count; i++)
        {
            var view = Object(views[i]);
            view["buffer"] = 0;
            view["byteOffset"] = size;
            view["byteLength"] = payloads[i].Length;
            size += Align(payloads[i].Length);
            if (size > MaxBytes) throw new InvalidDataException("Packed glTF buffer exceeds 128 MiB.");
        }
        if (size == 0) throw new InvalidDataException("No glTF bufferViews or images to pack.");
        root["buffers"] = new JsonArray(new JsonObject { ["byteLength"] = size });
        return Assemble(root, size, payloads);
    }

    private static byte[] Assemble(JsonObject root, int size, List<ReadOnlyMemory<byte>> payloads)
    {
        byte[] json = JsonSerializer.SerializeToUtf8Bytes(root);
        int padded = Align(json.Length);
        if (padded > MaxJson || 28 + padded + size > MaxBytes)
            throw new InvalidDataException("Packed GLB exceeds 8 MiB JSON or 128 MiB total.");
        byte[] result = new byte[28 + padded + size];
        void Word(int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(offset), value);
        Word(0, Glb);
        Word(4, 2);
        Word(8, (uint)result.Length);
        Word(12, (uint)padded);
        Word(16, Json);
        json.CopyTo(result, 20);
        result.AsSpan(20 + json.Length, padded - json.Length).Fill(32);
        Word(20 + padded, (uint)size);
        Word(24 + padded, Bin);
        int at = 28 + padded;
        foreach (var part in payloads)
        {
            part.Span.CopyTo(result.AsSpan(at));
            at += Align(part.Length);
        }
        return result;
    }
}
