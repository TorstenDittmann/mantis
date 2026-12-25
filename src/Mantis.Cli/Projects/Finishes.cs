using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Mantis.Rendering;

namespace Mantis.Cli;

/// <summary>
/// Bakes seeded, tileable PBR detail maps from <c>Art/finishes.json</c> into compressed
/// <c>Assets/Finishes/&lt;id&gt;.{color,normal,orm}.mtex</c>. The outputs are generated, not committed:
/// a game that finds no finish keeps drawing with its vertex colors and factors.
/// </summary>
internal static class Finishes
{
    // Bump when a pattern, the map layout or encoding changes. Every output name depends on it.
    private const string Filter = "mantis.finish/1";
    private const string Recipe = "finishes.json", Folder = "Finishes", Stamp = "stamp.json";
    internal static readonly string[] Patterns = ["hammered", "cast", "brushed", "glaze", "stone", "grain", "leaf", "plaster", "leather", "cloth"];
    private static readonly string[] Families = ["bc", "astc", "etc2", "rgba8"];

    internal sealed record Finish(string Pattern, int Seed, float Scale, float Relief, float Wear);
    internal sealed record Settings(int Size, string[] Formats, int Anisotropy, SortedDictionary<string, Finish> Items);

    /// <summary>Bake stale finishes for a build target before a host or export embeds Assets/. No recipe, no work.</summary>
    public static void Ensure(string project, string target, CancellationToken token)
    {
        if (File.Exists(Path.Combine(project, "Art", Recipe)))
            Execute(project, ["--target", target is "web" or "phone" ? target : "desktop"], TextWriter.Null, token);
    }

    public static int Execute(string project, string[] args, TextWriter output, CancellationToken token)
    {
        bool check = false;
        int? size = null;
        string target = "desktop";
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--check") check = true;
            else if (args[i] == "--target" && i + 1 < args.Length && args[i + 1] is "desktop" or "web" or "phone") target = args[++i];
            else if (args[i] == "--size" && i + 1 < args.Length && int.TryParse(args[++i], out int s) && int.IsPow2(s) && s is >= 64 and <= 8192)
                size = s;
            else throw new ArgumentException($"Unexpected finishes option '{args[i]}'. Use [--target desktop|web|phone] [--size 64..8192] [--check].");
        }
        string root = Path.GetFullPath(project);
        string recipe = Path.Combine(root, "Art", Recipe);
        if (!File.Exists(recipe)) throw new ArgumentException($"Missing Art/{Recipe} in '{root}'.");
        var settings = Read(File.ReadAllText(recipe), target, size);
        string folder = Path.Combine(root, "Assets", Folder);
        string key = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(
            JsonSerializer.Serialize(new { Filter, target, settings.Size, settings.Formats, settings.Anisotropy, settings.Items }))));
        string stampPath = Path.Combine(folder, Stamp);
        bool fresh = File.Exists(stampPath) && File.ReadAllText(stampPath).Contains(key, StringComparison.Ordinal)
            && settings.Items.Keys.All(id => Outputs(id).All(f => File.Exists(Path.Combine(folder, f))));
        if (check || fresh)
        {
            output.WriteLine(JsonSerializer.Serialize(new { fresh, target, finishes = settings.Items.Count, size = settings.Size }));
            return fresh ? 0 : 1;
        }
        Directory.CreateDirectory(folder);
        foreach (string stale in Directory.EnumerateFiles(folder, "*.mtex"))
            if (!settings.Items.Keys.Any(id => Outputs(id).Contains(Path.GetFileName(stale)))) File.Delete(stale);
        long bytes = 0;
        var started = DateTime.UtcNow;
        foreach (var (id, finish) in settings.Items)
        {
            var maps = Synthesize(finish, settings.Size, token);
            foreach (var (suffix, role, pixels) in new[] { ("color", TextureRole.Color, maps.Color), ("normal", TextureRole.Normal, maps.Normal), ("orm", TextureRole.Data, maps.Orm) })
            {
                var levels = TextureMips.Chain(pixels, settings.Size, settings.Size, role, null, settings.Size, token);
                var chains = new List<TextureChain>();
                foreach (string family in settings.Formats)
                {
                    var format = (family, role) switch
                    {
                        ("bc", TextureRole.Normal) => TextureFormat.Bc5, ("bc", _) => TextureFormat.Bc7,
                        ("etc2", TextureRole.Normal) => TextureFormat.EacRg, ("etc2", _) => TextureFormat.Etc2Rgba,
                        ("astc", _) => TextureFormat.Astc4x4, _ => TextureFormat.Rgba8
                    };
                    using var data = new MemoryStream();
                    foreach (var (w, h, level) in levels) data.Write(TextureEncoder.Encode(format, level, w, h, token));
                    chains.Add(new TextureChain(format, settings.Size, settings.Size, data.ToArray()));
                }
                string file = Path.Combine(folder, $"{id}.{suffix}.mtex");
                using (var stream = File.Create(file))
                    new PreparedTexture(settings.Size, settings.Size, role, settings.Anisotropy, chains).Save(stream);
                bytes += new FileInfo(file).Length;
            }
        }
        File.WriteAllText(stampPath, JsonSerializer.Serialize(new { key, Filter, target, settings.Size, finishes = settings.Items.Keys }));
        output.WriteLine(JsonSerializer.Serialize(new
        {
            fresh = false, target, finishes = settings.Items.Count, size = settings.Size, bytes,
            seconds = Math.Round((DateTime.UtcNow - started).TotalSeconds, 1)
        }));
        return 0;
    }

    private static string[] Outputs(string id) => [$"{id}.color.mtex", $"{id}.normal.mtex", $"{id}.orm.mtex"];

    /// <summary>
    /// Desktop builds default to 4K BC7/BC5. Web exports default to 1K with BC and ASTC so pages stay
    /// loadable on desktop and mobile browsers and fit common 100 MB upload limits.
    /// Phones get 1K ASTC. A "web", "desktop" or "phone" object overrides size and formats.
    /// </summary>
    internal static Settings Read(string json, string target = "desktop", int? size = null)
    {
        using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { AllowDuplicateProperties = false });
        var spec = doc.RootElement;
        if (spec.ValueKind != JsonValueKind.Object) throw new ArgumentException($"Art/{Recipe} must contain an object.");
        foreach (var p in spec.EnumerateObject())
            if (p.Name is not ("size" or "anisotropy" or "finishes" or "license" or "web" or "desktop" or "phone"))
                throw new ArgumentException($"Unknown setting '{p.Name}' in Art/{Recipe}.");
        int edge = spec.TryGetProperty("size", out var s) && s.TryGetInt32(out int n) ? n : 4096;
        string[] formats = target switch { "web" => ["bc", "astc"], "phone" => ["astc"], _ => ["bc"] };
        if (target is "web" or "phone") edge = Math.Min(edge, 1024);
        if (spec.TryGetProperty(target, out var variant))
        {
            foreach (var p in variant.EnumerateObject())
                if (p.Name is not ("size" or "formats")) throw new ArgumentException($"Unknown setting '{target}.{p.Name}'.");
            if (variant.TryGetProperty("size", out var vs)) edge = vs.GetInt32();
            if (variant.TryGetProperty("formats", out var f)) formats = f.EnumerateArray().Select(x => x.GetString() ?? "").ToArray();
        }
        edge = size ?? edge;
        if (!int.IsPow2(edge) || edge is < 64 or > 8192) throw new ArgumentException("Expected a power-of-two 'size' from 64 to 8192.");
        if (formats.Length is < 1 or > 4 || formats.Any(x => !Families.Contains(x)) || formats.Distinct().Count() != formats.Length)
            throw new ArgumentException("Expected 'formats' to list one to four of bc, astc, etc2 and rgba8.");
        int anisotropy = spec.TryGetProperty("anisotropy", out var a) && a.TryGetInt32(out int an) ? an : 8;
        if (anisotropy is < 1 or > 16) throw new ArgumentException("Expected 'anisotropy' from 1 to 16.");
        if (!spec.TryGetProperty("finishes", out var list) || list.ValueKind != JsonValueKind.Object)
            throw new ArgumentException("Expected a 'finishes' object.");
        var items = new SortedDictionary<string, Finish>(StringComparer.Ordinal);
        foreach (var item in list.EnumerateObject())
        {
            if (item.Name.Length is 0 or > 32 || !item.Name.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '-'))
                throw new ArgumentException($"Finish ID '{item.Name}' must use 1-32 lowercase letters, digits and hyphens.");
            var v = item.Value;
            string pattern = v.TryGetProperty("pattern", out var pt) ? pt.GetString() ?? "" : "";
            if (!Patterns.Contains(pattern))
                throw new ArgumentException($"Finish '{item.Name}' needs a pattern: {string.Join(", ", Patterns)}.");
            items[item.Name] = new Finish(pattern,
                v.TryGetProperty("seed", out var sd) ? sd.GetInt32() : 1,
                Clamp(v, "scale", 1, .25f, 8), Clamp(v, "relief", 1, 0, 4), Clamp(v, "wear", .5f, 0, 1));
        }
        if (items.Count == 0) throw new ArgumentException("Expected at least one finish.");
        return new Settings(edge, formats, anisotropy, items);

        static float Clamp(JsonElement e, string name, float fallback, float min, float max)
        {
            if (!e.TryGetProperty(name, out var x)) return fallback;
            float value = x.GetSingle();
            if (!float.IsFinite(value) || value < min || value > max)
                throw new ArgumentException($"Expected '{name}' from {min} to {max}.");
            return value;
        }
    }

    internal sealed record Maps(byte[] Color, byte[] Normal, byte[] Orm);

    /// <summary>
    /// Tileable maps meant to multiply a mesh's vertex colors and material factors. Base color stays near
    /// white so one finish suits every tint, the normal map carries the relief, and ORM holds occlusion,
    /// a roughness multiplier and a metallic multiplier.
    /// </summary>
    internal static Maps Synthesize(Finish finish, int size, CancellationToken token)
    {
        var height = new float[size * size];
        var tone = new float[size * size];
        var rough = new float[size * size];
        int seed = finish.Seed * 7919 + Array.IndexOf(Patterns, finish.Pattern) * 104729;
        float s = finish.Scale;
        int Cells(float n) => Math.Max(1, (int)MathF.Round(n * s));
        Parallel.For(0, size, new ParallelOptions { CancellationToken = token }, y =>
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x + .5f) / size, v = (y + .5f) / size;
                float h, t, r;
                float grain = Fbm(u, v, Cells(64), 4, seed + 11);
                float cloud = Fbm(u, v, Cells(4), 5, seed + 23);
                switch (finish.Pattern)
                {
                    case "hammered":
                    {
                        var (f1, _) = Worley(u, v, Cells(28), seed);
                        float dimple = 1 - Math.Min(1, f1 * f1 * 2.4f);
                        h = -dimple * .8f + grain * .15f;
                        t = .9f + .1f * cloud - .06f * dimple * finish.Wear;
                        r = .8f + .25f * cloud * finish.Wear + .1f * grain;
                        break;
                    }
                    case "cast":
                    {
                        var (f1, _) = Worley(u, v, Cells(90), seed + 5);
                        float pit = f1 < .14f ? (.14f - f1) / .14f : 0;
                        h = grain * .7f + Fbm(u, v, Cells(16), 3, seed + 3) * .3f - pit * .8f;
                        t = .86f + .14f * cloud - .25f * pit * finish.Wear;
                        r = .85f + .3f * cloud * finish.Wear + .2f * pit;
                        break;
                    }
                    case "brushed":
                    {
                        float streak = Fbm(u, v, Cells(6), Cells(600), 3, seed + 31);
                        h = streak * .6f + grain * .08f;
                        t = .92f + .08f * cloud;
                        r = .7f + .3f * streak + .25f * cloud * finish.Wear;
                        break;
                    }
                    case "glaze":
                    {
                        var (f1, f2) = Worley(u, v, Cells(18), seed + 13);
                        float crack = 1 - Math.Clamp((f2 - f1) * 14, 0, 1);
                        h = -crack * .5f + cloud * .2f;
                        t = .93f + .07f * cloud - .45f * crack * finish.Wear;
                        r = .55f + .2f * cloud + .6f * crack;
                        break;
                    }
                    case "stone":
                    {
                        float speck = Hash(x * 3 / 4, y * 3 / 4, seed + 41) > .985f ? 1 : 0;
                        h = cloud * .6f + grain * .4f;
                        t = .72f + .32f * cloud - .12f * grain + .15f * speck;
                        r = .9f + .1f * grain;
                        break;
                    }
                    case "grain":
                    {
                        float warp = Fbm(u, v, Cells(3), 3, seed + 7);
                        float rings = .5f + .5f * MathF.Sin((u * Cells(24) + warp * 6) * MathF.Tau);
                        float fibre = Fbm(u, v, Cells(256), Cells(12), 2, seed + 17);
                        h = rings * .35f + fibre * .5f;
                        t = .72f + .22f * rings + .1f * fibre;
                        r = .85f + .15f * fibre;
                        break;
                    }
                    case "leaf":
                    {
                        float midrib = 1 - Math.Clamp(MathF.Abs(Wrap(u * Cells(6)) - .5f) * 60, 0, 1);
                        float veins = 1 - Math.Clamp(MathF.Abs(Wrap(u * Cells(6) + v * Cells(10)) - .5f) * 30, 0, 1);
                        var (f1, f2) = Worley(u, v, Cells(70), seed + 19);
                        float cells = Math.Clamp((f2 - f1) * 6, 0, 1);
                        h = midrib * .6f + veins * .35f + cells * .2f;
                        t = .82f + .18f * cloud + .14f * (midrib + veins * .6f);
                        r = .6f + .3f * (1 - cells);
                        break;
                    }
                    case "leather":
                    {
                        var (f1, f2) = Worley(u, v, Cells(110), seed + 29);
                        float pebble = Math.Clamp((f2 - f1) * 3, 0, 1);
                        float crease = 1 - Math.Clamp(MathF.Abs(Fbm(u, v, Cells(5), 4, seed + 37) - .5f) * 40, 0, 1);
                        h = pebble * .5f - crease * .6f + grain * .1f;
                        t = .82f + .12f * cloud + .06f * pebble - .2f * crease * finish.Wear;
                        r = .75f + .2f * (1 - pebble) + .3f * cloud * finish.Wear;
                        break;
                    }
                    case "cloth":
                    {
                        // Plain weave: warp threads rise where weft threads dip, alternating every thread.
                        int threads = Cells(160);
                        float wu = u * threads, wv = v * threads;
                        bool over = (((int)MathF.Floor(wu) + (int)MathF.Floor(wv)) & 1) == 0;
                        float across = MathF.Sin(Wrap(wv) * MathF.PI), along = MathF.Sin(Wrap(wu) * MathF.PI);
                        float thread = over ? across : along;
                        float fuzz = Fbm(u, v, Cells(256), 2, seed + 43);
                        h = thread * .7f + fuzz * .15f;
                        t = .8f + .12f * thread + .1f * cloud - .08f * fuzz * finish.Wear;
                        r = 1.05f + .1f * fuzz;
                        break;
                    }
                    default: // plaster
                    {
                        h = cloud * .5f + grain * .5f;
                        t = .84f + .16f * cloud - .05f * grain;
                        r = .95f + .05f * grain;
                        break;
                    }
                }
                int i = y * size + x;
                height[i] = h;
                tone[i] = Math.Clamp(t, 0, 1);
                rough[i] = Math.Clamp(r, .2f, 1.6f);
            }
        });

        var color = new byte[size * size * 4];
        var normal = new byte[size * size * 4];
        var orm = new byte[size * size * 4];
        // Relief is measured in tile widths. Steeper finishes at higher resolution keep the same angle per texel.
        float strength = finish.Relief * size / 512f * 1.5f;
        Parallel.For(0, size, new ParallelOptions { CancellationToken = token }, y =>
        {
            for (int x = 0; x < size; x++)
            {
                int i = y * size + x;
                float H(int dx, int dy) => height[((y + dy + size) % size) * size + (x + dx + size) % size];
                float gx = (H(1, 0) - H(-1, 0)) * .5f * strength, gy = (H(0, 1) - H(0, -1)) * .5f * strength;
                float len = MathF.Sqrt(gx * gx + gy * gy + 1);
                normal[i * 4] = Unit(-gx / len);
                normal[i * 4 + 1] = Unit(gy / len);
                normal[i * 4 + 2] = Unit(1 / len);
                normal[i * 4 + 3] = 255;
                // Cavities collect dirt and lose ambient light.
                float local = (H(-3, 0) + H(3, 0) + H(0, -3) + H(0, 3)) * .25f;
                float cavity = Math.Clamp((local - height[i]) * 3, 0, 1);
                byte c = (byte)Math.Clamp((tone[i] - cavity * .15f * finish.Wear) * 255 + .5f, 0, 255);
                color[i * 4] = color[i * 4 + 1] = color[i * 4 + 2] = c;
                color[i * 4 + 3] = 255;
                orm[i * 4] = (byte)Math.Clamp((1 - cavity * .55f) * 255 + .5f, 0, 255);
                orm[i * 4 + 1] = (byte)Math.Clamp(rough[i] / 1.6f * 255 + .5f, 0, 255);
                orm[i * 4 + 2] = 255;
                orm[i * 4 + 3] = 255;
            }
        });
        return new Maps(color, normal, orm);
    }

    private static byte Unit(float v) => (byte)Math.Clamp((v * .5f + .5f) * 255 + .5f, 0, 255);
    private static float Wrap(float v) => v - MathF.Floor(v);

    private static float Hash(int x, int y, int seed)
    {
        uint h = (uint)x * 0x8da6b343u ^ (uint)y * 0xd8163841u ^ (uint)seed * 0xcb1ab31fu;
        h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15;
        return (h & 0xffffff) / 16777216f;
    }

    // Value noise on a lattice that wraps every `cells` steps, so the tile repeats seamlessly.
    private static float Noise(float u, float v, int cells, int seed) => Noise(u, v, cells, cells, seed);

    private static float Noise(float u, float v, int across, int down, int seed)
    {
        float x = u * across, y = v * down;
        int x0 = (int)MathF.Floor(x), y0 = (int)MathF.Floor(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3 - 2 * fx);
        fy = fy * fy * (3 - 2 * fy);
        int X(int a) => ((a % across) + across) % across;
        int Y(int a) => ((a % down) + down) % down;
        float a00 = Hash(X(x0), Y(y0), seed), a10 = Hash(X(x0 + 1), Y(y0), seed);
        float a01 = Hash(X(x0), Y(y0 + 1), seed), a11 = Hash(X(x0 + 1), Y(y0 + 1), seed);
        return a00 + (a10 - a00) * fx + (a01 - a00) * fy + (a00 - a10 - a01 + a11) * fx * fy;
    }

    private static float Fbm(float u, float v, int cells, int octaves, int seed) => Fbm(u, v, cells, cells, octaves, seed);

    private static float Fbm(float u, float v, int across, int down, int octaves, int seed)
    {
        float sum = 0, weight = 0, amplitude = 1;
        for (int o = 0; o < octaves; o++, across *= 2, down *= 2, amplitude *= .5f)
        {
            sum += Noise(u, v, across, down, seed + o * 101) * amplitude;
            weight += amplitude;
        }
        return sum / weight;
    }

    // Distances to the nearest and second-nearest jittered cell points, in cell units, wrapping at the tile edge.
    private static (float F1, float F2) Worley(float u, float v, int cells, int seed)
    {
        float x = Wrap(u) * cells, y = Wrap(v) * cells;
        int cx = (int)x, cy = (int)y;
        float f1 = 9, f2 = 9;
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int nx = cx + dx, ny = cy + dy;
                int wx = ((nx % cells) + cells) % cells, wy = ((ny % cells) + cells) % cells;
                float px = nx + Hash(wx, wy, seed), py = ny + Hash(wx, wy, seed + 1);
                float d = MathF.Sqrt((px - x) * (px - x) + (py - y) * (py - y));
                if (d < f1) { f2 = f1; f1 = d; }
                else if (d < f2) f2 = d;
            }
        return (f1, f2);
    }
}
