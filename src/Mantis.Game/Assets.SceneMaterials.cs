using System.Numerics;
using System.Text.Json;
using Mantis.Rendering;

namespace Mantis.Game;

public sealed partial class Assets
{
    /// <summary>glTF MIME type of a prepared Mantis texture referenced beside a GLB.</summary>
    public const string PreparedMime = "image/vnd.mantis.texture";
    // Written beside a prepared image that loads its levels as the camera needs them. See StoredLevels.Span.
    internal const string SpanProperty = "mantisSpan";

    private sealed partial class Glb
    {
        private sealed record Slot(string Name, PbrMaterial Factors, SurfaceMaps Maps)
        {
            public static Slot Default { get; } = new("default", new(Vector4.One, 1, 1), new());
        }

        private static bool UnitColor(Vector4 c) => c.X is >= 0 and <= 1 && c.Y is >= 0 and <= 1 &&
            c.Z is >= 0 and <= 1 && c.W is >= 0 and <= 1;

        // With a list for skipped images, a texture that cannot be read is left out and described there.
        private Slot[] SceneMaterials(SceneBudget budget, List<string>? skipped = null)
        {
            var images = Table(root, "images");
            var textures = Table(root, "textures");
            var samplers = Table(root, "samplers");
            if (images.Length > 4096 || textures.Length > 4096 || samplers.Length > 4096 || _materials.Length > 4096)
                throw new InvalidDataException("Limit glTF images, textures, samplers and materials to 4096 each.");
            var decoded = SceneImages(images, budget, skipped);
            var settings = new (int S, int T, int Min, int Mag)[samplers.Length];
            for (int i = 0; i < samplers.Length; i++)
            {
                var sampler = samplers[i];
                int s = Number(sampler, "wrapS", 10497), t = Number(sampler, "wrapT", 10497);
                int min = Number(sampler, "minFilter", 9987), mag = Number(sampler, "magFilter", 9729);
                if (s is not (33071 or 33648 or 10497) || t is not (33071 or 33648 or 10497) ||
                    min is not (9728 or 9729 or >= 9984 and <= 9987) || mag is not (9728 or 9729))
                    throw new InvalidDataException($"Invalid glTF sampler {i}. Check wrap and filter constants.");
                settings[i] = (s, t, min, mag);
            }

            var maps = new TextureMap?[textures.Length];
            for (int i = 0; i < textures.Length; i++)
            {
                var texture = textures[i];
                int source = OptionalIndex(texture, "source", decoded.Length);
                if (source < 0) throw new InvalidDataException($"Missing core glTF image source for texture {i}.");
                int sampler = OptionalIndex(texture, "sampler", settings.Length);
                var spec = sampler < 0 ? (S: 10497, T: 10497, Min: 9987, Mag: 9729) : settings[sampler];
                if (decoded[source] is not { } atlas) continue;
                // Prepared textures carry the anisotropy chosen in the recipe for mip-filtered samplers.
                int anisotropy = atlas.Prepared is { } prepared && spec.Min >= 9984 ? prepared.Anisotropy : 1;
                maps[i] = new TextureMap(atlas, 0, spec.S, spec.T, spec.Min, spec.Mag, anisotropy);
            }

            var slots = new Slot[_materials.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                string name = Name(_materials[i], $"material-{i}");
                try { slots[i] = SceneSlot(name, _materials[i], maps); }
                catch (InvalidDataException e)
                {
                    throw new InvalidDataException($"glTF material {i} '{name}'. {e.Message}");
                }
            }
            return slots;
        }

        private Atlas?[] SceneImages(JsonElement[] images, SceneBudget budget, List<string>? skipped)
        {
            // Several textures may use one image with different sampler or UV settings.
            var cache = new Dictionary<(int, int, string), Atlas>();
            var result = new Atlas?[images.Length];
            for (int i = 0; i < images.Length; i++)
            {
                try { result[i] = Read(i); }
                catch (InvalidDataException) when (skipped != null)
                {
                    string kind = images[i].TryGetProperty("mimeType", out var tag) ? $" ({tag.GetString()})" : "";
                    skipped.Add($"Skipped glTF image {i}{kind}. Rigs keep embedded JPEGs and non-interlaced 8-bit PNGs of up to " +
                        "4096 pixels per side and 128 MiB of decoded pixels in total.");
                }
            }
            return result;

            Atlas Read(int i)
            {
                var image = images[i];
                string? mime = image.TryGetProperty("mimeType", out var tag) ? tag.GetString() : null;
                if (mime == PreparedMime && image.TryGetProperty("uri", out var uri) && !image.TryGetProperty("bufferView", out _))
                {
                    float span = 0;
                    if (image.TryGetProperty("extras", out var extras) && extras.ValueKind == JsonValueKind.Object
                        && extras.TryGetProperty(SpanProperty, out var units) && !(units.TryGetSingle(out span) && span > 0 && float.IsFinite(span)))
                        throw new InvalidDataException($"Invalid {SpanProperty} on glTF image {i}.");
                    try { return ReadPreparedImage(uri.GetString() ?? "", span, budget); }
                    catch (Exception e) when (e is InvalidDataException or IOException or ArgumentException)
                    {
                        throw new InvalidDataException($"glTF image {i} (prepared texture). {e.Message}");
                    }
                }
                if (image.TryGetProperty("uri", out _) || !image.TryGetProperty("bufferView", out _))
                    throw new InvalidDataException($"glTF image {i} requires an embedded bufferView. Prepare external assets first.");
                if (mime is not ("image/png" or "image/jpeg"))
                    throw new InvalidDataException($"Unsupported MIME type '{mime}' for glTF image {i}. Expected PNG or JPEG.");
                var view = _views[OptionalIndex(image, "bufferView", _views.Length)];
                int offset = Number(view, "byteOffset"), length = Number(view, "byteLength");
                if (Number(view, "buffer", -1) != 0 || view.TryGetProperty("byteStride", out _) ||
                    offset < 0 || length <= 0 || offset > _bufferSize - length)
                    throw new InvalidDataException($"Invalid glTF image {i} buffer range.");
                var key = (offset, length, mime);
                if (!cache.TryGetValue(key, out var atlas))
                {
                    if ((budget.EncodedBytes -= length) < 0)
                        throw new InvalidDataException("Encoded glTF images exceed 128 MiB.");
                    try { atlas = ReadSceneImage(data, offset, length, mime, budget); }
                    catch (Exception e) when (e is InvalidDataException or IOException)
                    {
                        throw new InvalidDataException($"glTF image {i} ({mime}). {e.Message}");
                    }
                    cache.Add(key, atlas);
                }
                return atlas;
            }
        }

        private static Slot SceneSlot(string name, JsonElement material, TextureMap?[] textures)
        {
            static float Factor(JsonElement obj, string key, float fallback = 1, float max = 1, float min = 0)
            {
                if (!obj.TryGetProperty(key, out var value)) return fallback;
                float n = value.GetSingle();
                if (!float.IsFinite(n) || n < min || n > max)
                    throw new InvalidDataException($"Invalid glTF {key}.");
                return n;
            }

            TextureMap? Map(JsonElement obj, string key)
            {
                if (!obj.TryGetProperty(key, out var info)) return null;
                int index = OptionalIndex(info, "index", textures.Length);
                if (index < 0) throw new InvalidDataException($"Missing texture index in {key}.");
                int uv = Number(info, "texCoord");
                if (uv is not (0 or 1)) throw new InvalidDataException($"Unsupported texCoord {uv} in {key}.");
                return uv == 0 || textures[index] is not { } map ? textures[index] : map with { TexCoord = 1 };
            }

            Vector4 color = Vector4.One;
            Vector3 emission = Vector3.Zero;
            TextureMap? baseColor = null, metallicRoughness = null;
            float metal = 1, roughness = 1;
            if (material.TryGetProperty("pbrMetallicRoughness", out var pbr))
            {
                if (pbr.TryGetProperty("baseColorFactor", out var value))
                {
                    color = new Vector4(Values(value, 4));
                    if (!UnitColor(color)) throw new InvalidDataException("Invalid glTF baseColorFactor.");
                }
                metal = Factor(pbr, "metallicFactor");
                roughness = Factor(pbr, "roughnessFactor");
                baseColor = Map(pbr, "baseColorTexture");
                metallicRoughness = Map(pbr, "metallicRoughnessTexture");
            }
            if (material.TryGetProperty("emissiveFactor", out var emissive))
            {
                emission = new Vector3(Values(emissive, 3));
                if (!UnitColor(new Vector4(emission, 1))) throw new InvalidDataException("Invalid glTF emissiveFactor.");
            }
            float scale = material.TryGetProperty("normalTexture", out var n) ? Factor(n, "scale", 1, float.MaxValue, float.MinValue) : 1;
            float strength = material.TryGetProperty("occlusionTexture", out var o) ? Factor(o, "strength") : 1;
            var mode = material.TryGetProperty("alphaMode", out var alpha) ? alpha.GetString() : "OPAQUE";
            var opacity = mode switch
            {
                "OPAQUE" => AlphaMode.Opaque,
                "MASK" => AlphaMode.Mask,
                "BLEND" => AlphaMode.Blend,
                _ => throw new InvalidDataException($"Unknown glTF alphaMode '{mode}'.")
            };
            // KHR_materials_transmission, KHR_materials_ior, the thickness of KHR_materials_volume and the factors of
            // KHR_materials_clearcoat.
            float transmission = 0, ior = 1.5f, thickness = 0, coat = 0, coatRoughness = 0;
            if (material.TryGetProperty("extensions", out var extensions) && extensions.ValueKind == JsonValueKind.Object)
            {
                if (extensions.TryGetProperty("KHR_materials_transmission", out var transmits))
                    transmission = Factor(transmits, "transmissionFactor", 0);
                if (extensions.TryGetProperty("KHR_materials_ior", out var refractive))
                {
                    ior = Factor(refractive, "ior", 1.5f, float.MaxValue);
                    // glTF allows zero for full reflection and values above the engine range.
                    if (ior is not (>= 1 and <= 3)) ior = ior == 0 ? 1 : Math.Clamp(ior, 1, 3);
                }
                if (extensions.TryGetProperty("KHR_materials_volume", out var volume))
                    thickness = Factor(volume, "thicknessFactor", 0, float.MaxValue);
                if (extensions.TryGetProperty("KHR_materials_clearcoat", out var clear))
                {
                    coat = Factor(clear, "clearcoatFactor", 0);
                    coatRoughness = Factor(clear, "clearcoatRoughnessFactor", 0);
                }
            }
            var glow = Map(material, "emissiveTexture");
            // These factors scale a texture. Without the texture they would turn the whole surface to metal or light.
            if (metallicRoughness == null && pbr.ValueKind == JsonValueKind.Object && pbr.TryGetProperty("metallicRoughnessTexture", out _)) metal = 0;
            if (glow == null && material.TryGetProperty("emissiveTexture", out _)) emission = Vector3.Zero;
            var maps = new SurfaceMaps(baseColor, Map(material, "normalTexture"), metallicRoughness,
                Map(material, "occlusionTexture"), glow, opacity,
                Factor(material, "alphaCutoff", .5f, float.MaxValue),
                material.TryGetProperty("doubleSided", out var both) && both.GetBoolean())
            {
                Transmission = transmission, Ior = ior, Thickness = thickness
            };
            return new(name, new PbrMaterial(color, metal, roughness, emission, scale, strength) { ClearCoat = coat, ClearCoatRoughness = coatRoughness }, maps);
        }
    }
}
