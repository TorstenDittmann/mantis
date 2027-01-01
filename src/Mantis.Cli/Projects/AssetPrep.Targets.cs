using System.Text.Json;
using System.Text.Json.Nodes;

namespace Mantis.Cli;

internal sealed partial class AssetPrep
{
    // Prepared files stay current through patch releases, so only the first two numbers count, as in 0.4. A patch release
    // must not change what preparation writes. When it has to, raise the filter of that kind of asset, such as MeshFilter.
    private static readonly string ToolVersion = string.Join('.', Command.PackageVersion.Split('.', '-')[..2]);

    private static (bool Check, bool Rebuild, string Target) Options(string[] options)
    {
        bool check = false, rebuild = false;
        string? target = null;
        for (int i = 0; i < options.Length; i++)
        {
            if (!check && options[i] == "--check") check = true;
            else if (!rebuild && options[i] == "--rebuild") rebuild = true;
            else if (target == null && options[i] == "--target" && i + 1 < options.Length &&
                     options[i + 1] is "universal" or "web" or "desktop" or "phone")
                target = options[++i];
            else throw new ArgumentException("Expected prepare --project DIR [--target universal|web|desktop|phone] [--check | --rebuild].");
        }
        if (check && rebuild) throw new ArgumentException("--rebuild writes files, so it does not go with --check.");
        return (check, rebuild, target ?? "universal");
    }

    private static JsonElement SelectTarget(JsonElement recipe, string target, out HashSet<string> inactive)
    {
        inactive = new(StringComparer.Ordinal);
        if (recipe.ValueKind != JsonValueKind.Object) throw Error("Expected a JSON object.");
        if (!recipe.TryGetProperty("targets", out var variants)) return recipe;
        if (variants.ValueKind != JsonValueKind.Object)
            throw Error("Expected a targets object with web, desktop or phone overrides.");
        var effective = JsonObject.Create(recipe)!;
        effective.Remove("targets");
        foreach (var variant in variants.EnumerateObject())
        {
            if (variant.Name is not ("web" or "desktop" or "phone") || variant.Value.ValueKind != JsonValueKind.Object)
                throw Error($"Expected web, desktop or phone settings in targets. Received '{variant.Name}'.");
            foreach (var section in variant.Value.EnumerateObject())
            {
                bool selected = variant.Name == target;
                if (section.Name == "textures")
                {
                    // One complete textures object replaces the base settings for this target.
                    if (section.Value.ValueKind != JsonValueKind.Object)
                        throw Error($"Expected an object in 'targets.{variant.Name}.textures'.");
                    if (selected) effective["textures"] = JsonNode.Parse(section.Value.GetRawText());
                    continue;
                }
                if (section.Name == "padding")
                {
                    if (section.Value.ValueKind != JsonValueKind.Number || !section.Value.TryGetInt32(out int n)
                        || n is < 0 or > 8) throw Error("Expected target padding from 0 to 8.");
                    if (selected) effective["padding"] = n;
                    continue;
                }
                if (section.Name is not ("sprites" or "materials" or "meshes" or "rigs" or "prefabs" or "particles" or "fonts" or "sheets" or "maps" or
                    "scenes" or "scans" or "splats" or "environments" or "licenses") || section.Value.ValueKind != JsonValueKind.Object)
                    throw Error($"Invalid target setting 'targets.{variant.Name}.{section.Name}'.");
                if (effective.ContainsKey(section.Name) && effective[section.Name] is not JsonObject)
                    throw Error($"Expected an object in '{section.Name}'.");
                if (selected) effective[section.Name] ??= new JsonObject();
                foreach (var entry in section.Value.EnumerateObject())
                {
                    // Each value replaces one complete entry, including environment filter settings.
                    var value = entry.Value;
                    if ((section.Name is "environments" or "meshes" or "scenes" or "scans" or "splats") && value.ValueKind == JsonValueKind.Object &&
                        !value.TryGetProperty("source", out value))
                        throw Error($"Missing source in targets.{variant.Name}.{section.Name}.{entry.Name}.");
                    if (section.Name == "rigs" && value.ValueKind == JsonValueKind.Object && !value.TryGetProperty("path", out value))
                        throw Error($"Missing path in targets.{variant.Name}.rigs.{entry.Name}.");
                    // Credits can be an object, which ReadLicenses checks.
                    if (section.Name == "licenses" && value.ValueKind == JsonValueKind.Object)
                    {
                        if (selected) effective[section.Name]![entry.Name] = JsonNode.Parse(value.GetRawText());
                        continue;
                    }
                    string text = Value($"targets.{variant.Name}.{section.Name}.{entry.Name}", value);
                    if (section.Name is not ("materials" or "licenses"))
                    {
                        if (!selected) inactive.Add(text);
                        else if (recipe.TryGetProperty(section.Name, out var defaults)
                            && defaults.TryGetProperty(entry.Name, out var replaced))
                        {
                            if (replaced.ValueKind == JsonValueKind.Object &&
                                (replaced.TryGetProperty("source", out var source) || section.Name == "rigs" && replaced.TryGetProperty("path", out source))) replaced = source;
                            inactive.Add(Value($"{section.Name}.{entry.Name}", replaced));
                        }
                    }
                    if (selected) effective[section.Name]![entry.Name] = JsonNode.Parse(entry.Value.GetRawText());
                }
            }
        }
        return JsonSerializer.SerializeToElement(effective);
    }

    private static object Changes(Dictionary<string, string>? previous, Dictionary<string, string> current)
    {
        bool Reused(string path) => previous?.GetValueOrDefault(path) == current[path];
        return new
        {
            written = current.Keys.Where(p => !Reused(p)).Order(StringComparer.Ordinal),
            reused = current.Keys.Where(Reused).Order(StringComparer.Ordinal),
            removed = previous?.Keys.Where(p => !current.ContainsKey(p)).Order(StringComparer.Ordinal)
                ?? Enumerable.Empty<string>()
        };
    }

    // A target-specific manifest belongs to one platform. A portable project can ship the
    // prepared pair on a machine without Art, as long as its output hashes still match.
    internal static void CheckExport(string root, string target, CancellationToken token) => CheckPrepared(root, target, token);

    /// <summary>
    /// Require current prepared assets without writing or compiling anything that is unchanged. Returns the
    /// target they were prepared for, or null when the project has no recipe and no prepared assets. With a
    /// target, assets prepared for another platform are refused.
    /// </summary>
    internal static string? CheckPrepared(string root, string? target, CancellationToken token)
    {
        var prep = new AssetPrep(root);
        prep.Recover(check: true);
        prep.Reconcile(check: true, rebuild: false);
        bool recipe = File.Exists(SafePath(root, RecipePath));
        string run = target == null ? "prepare" : $"prepare --target {target}";
        string before = target == null ? "" : " before exporting";
        if (!File.Exists(SafePath(prep._assets, Receipt)))
        {
            if (recipe || File.Exists(SafePath(prep._assets, Report)))
                throw Error($"Missing asset preparation receipt. Run {run}{before}.");
            return null;
        }
        var prior = prep.Previous(prep._assets) ?? throw Error("Missing prepared assets. Run prepare.");
        var active = prior.Target ?? "universal";
        if (target != null && active != "universal" && active != target)
            throw Error($"Assets were prepared for {active}. Run prepare --target {target} before exporting.");
        if (recipe && prep.Build(true, active, TextWriter.Null, token, prior) != 0)
            throw Error($"Prepared assets are stale. Run prepare --target {active}{before}.");
        return active;
    }
}
