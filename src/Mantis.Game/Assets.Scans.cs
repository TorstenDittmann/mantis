using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Mantis.Rendering;

namespace Mantis.Game;

/// <summary>
/// Who made a source file and under which terms. Prepared games carry these in their manifest, and
/// <c>mantis export</c> writes them into a text file as well. See docs/scans.md#credits.
/// </summary>
public sealed record AssetCredit(string Title, string Author, string License)
{
    /// <summary>Where the original can be found.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Source { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? LicenseUrl { get; init; }
    /// <summary>What was changed, which several licenses ask for.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Changes { get; init; }

    /// <summary>One line, for example for a credits screen.</summary>
    public override string ToString() => $"{Title} by {Author}, {License}";

    /// <summary>All credits as plain text.</summary>
    public static string Format(IEnumerable<AssetCredit> credits)
    {
        var text = new System.Text.StringBuilder("Assets in this game\n");
        foreach (var credit in credits)
        {
            text.Append($"\n{credit.Title}\n  Author: {credit.Author}\n  License: {credit.License}\n");
            if (credit.LicenseUrl != null) text.Append($"  License text: {credit.LicenseUrl}\n");
            if (credit.Source != null) text.Append($"  Source: {credit.Source}\n");
            if (credit.Changes != null) text.Append($"  Changes: {credit.Changes}\n");
        }
        return text.ToString();
    }
}

/// <summary>
/// A photo scan from the manifest's scans section. Its surface consists of parts, and each part has coarser levels. Add it
/// to a <see cref="ResidentScene"/>, which picks the level of each part by its error on the screen, and set
/// <see cref="Scene.Details"/> to load the finer levels as the camera needs them. See docs/scans.md.
/// </summary>
public sealed class Scan
{
    internal Scan(string id, ScanGeometry geometry, (string Name, PbrMaterial Factors, SurfaceMaps Maps)[] materials)
    {
        (Id, Geometry) = (id, geometry);
        // Every map of a scan uses the first UV set, so all parts share one array for the second.
        var unused = new Vector2[geometry.Parts.Max(static p => p.Levels.Max(static l => l.Vertices)) + 1];
        var meshes = new Mesh[geometry.Parts.Count][];
        for (int i = 0; i < meshes.Length; i++)
        {
            var part = geometry.Parts[i];
            if (part.Material >= materials.Length) throw new InvalidDataException($"Part {i} needs material {part.Material} of {materials.Length}.");
            var (name, factors, maps) = materials[part.Material];
            var levels = meshes[i] = new Mesh[part.Levels.Count];
            levels[^1] = new(part.Coarsest.Vertices, part.Coarsest.Indices) { Material = factors, Maps = maps, Uv1 = unused };
            for (int l = levels.Length - 2; l >= 0; l--)
                levels[l] = new(part.Stored[l]) { Material = factors, Maps = maps, Uv1 = unused, Standby = levels[l + 1] };
            foreach (var level in levels) level.Describe(new(id, $"part {i}", name));
        }
        Meshes = meshes;
        _clusters = new Mesh[geometry.Clusters.Count];
        for (int i = 0; i < _clusters.Length; i++)
        {
            var surface = geometry.Clusters[i];
            if (surface.Material >= materials.Length) throw new InvalidDataException($"Clusters need material {surface.Material} of {materials.Length}.");
            var (name, factors, maps) = materials[surface.Material];
            _clusters[i] = new(surface.Coarse.Vertices, surface.Coarse.Indices)
            {
                Material = factors, Maps = maps, Uv1 = surface.Coarse.VertexCount <= unused.Length ? unused : new Vector2[surface.Coarse.VertexCount]
            };
            _clusters[i].Describe(new(id, "clusters", name));
        }
    }

    private readonly Mesh[] _clusters;

    public string Id { get; }
    public ScanGeometry Geometry { get; }
    public BatchBounds Bounds => Geometry.Bounds;
    /// <summary>Collision, which never waits for a load, or null when the recipe did not ask for it.</summary>
    public MeshCollider? Collider => Geometry.Collider;
    /// <summary>The levels of each part, finest first, each with the next one as its <see cref="Mesh.Standby"/>.</summary>
    public IReadOnlyList<IReadOnlyList<Mesh>> Meshes { get; }

    /// <summary>
    /// Place the scan. Each part of each instance draws the coarsest level whose error stays within
    /// <see cref="Scene.LodPixelError"/>. Returns the handles for <see cref="ResidentScene.Remove"/>.
    /// </summary>
    /// <param name="blend">Dissolve between levels instead of switching at once. See <see cref="ResidentRange.Blend"/>.</param>
    public int[] AddTo(ResidentScene scene, Instance[] instances, RenderPass passes = RenderPass.Both, bool blend = false)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(instances);
        var handles = new List<int>();
        for (int i = 0; i < Meshes.Count; i++)
        {
            var part = Geometry.Parts[i];
            for (int l = 0; l < part.Levels.Count; l++)
            {
                float next = l + 1 < part.Levels.Count ? part.Levels[l + 1].Error : float.PositiveInfinity;
                var range = ResidentRange.Detail(part.Bounds, part.Levels[l].Error, next, perInstance: true) with { Blend = blend };
                handles.Add(scene.Add(new Batch(Meshes[i][l], instances) { Passes = passes, Id = Id }, [range]));
            }
        }
        return [.. handles];
    }

    /// <summary>
    /// Place the scan as clusters (experimental), for recipes with <c>"clusters": true</c>. The ordinary levels stand by for
    /// hosts that do not draw clusters. See docs/clusters.md.
    /// </summary>
    public void AddTo(ClusterScene scene, Instance[] instances, RenderPass passes = RenderPass.Both)
    {
        ArgumentNullException.ThrowIfNull(scene);
        if (_clusters.Length == 0) throw new InvalidOperationException($"Scan '{Id}' has no clusters. Set \"clusters\": true in Art/prepare.json.");
        for (int i = 0; i < _clusters.Length; i++) scene.Add(Geometry.Clusters[i], _clusters[i], instances, passes, Id);
        AddTo(scene.Fallback, instances, passes);
    }

    /// <summary>One copy at a place.</summary>
    public int[] AddTo(ResidentScene scene, in Matrix4x4 placement) => AddTo(scene, [new Instance(placement, Vector4.One)]);
}

public sealed partial class Assets
{
    private readonly Dictionary<string, Scan> _scans = new(StringComparer.Ordinal);
    private AssetCredit[] _credits = [];

    /// <summary>A photo scan from the manifest's scans section. See docs/scans.md.</summary>
    public Scan Scan(string id) => Lookup(static a => a._scans, "scan", id);

    /// <summary>
    /// The credits that the project's recipe lists under "licenses" with an author, also in an exported game. Show them
    /// where the player can find them.
    /// </summary>
    public IReadOnlyList<AssetCredit> Credits => Parent?.Credits ?? _credits;

    private void ReadCredits(JsonElement section) => _credits = CreditsOf(section);

    // Read by hand, because a trimmed game has no reflection for the serializer.
    internal static AssetCredit[] CreditsOf(JsonElement section)
    {
        if (section.ValueKind != JsonValueKind.Array || section.GetArrayLength() > 65536) throw new InvalidDataException("Expected an array in 'credits'.");
        return [.. section.EnumerateArray().Select(static (entry, i) =>
        {
            string? Text(string name) => entry.ValueKind == JsonValueKind.Object && entry.TryGetProperty(name, out var value) ? value.ValueKind == JsonValueKind.String
                ? value.GetString() : throw new InvalidDataException($"Expected a text for '{name}' of credit {i}.") : null;
            string Needed(string name) => Text(name) is { Length: > 0 } text ? text : throw new InvalidDataException($"Missing '{name}' of credit {i}.");
            return new AssetCredit(Needed("title"), Needed("author"), Needed("license"))
            {
                Source = Text("source"), LicenseUrl = Text("licenseUrl"), Changes = Text("changes")
            };
        })];
    }

    private static TextureInfo[] Infos(string folder, SceneBudget budget) =>
        [.. budget.Used.Select(used => budget.Textures[used].Info with { Path = folder + used.Name })];

    private void AddScan(string id, JsonElement value, Func<string, Stream?> open, SceneBudget budget, Dictionary<string, Scan> files)
    {
        string path = PathFor(value, id, ".mscan"), folder = path[..(path.LastIndexOf('/') + 1)];
        budget.Open = name => open(folder + name);
        budget.Part = name => (at, bytes) => _source.ReadPart(folder + name, at, bytes);
        budget.Used.Clear();
        if (!files.TryGetValue(path, out var scan))
        {
            scan = Decode(id, path, open, stream =>
            {
                var geometry = ScanGeometry.Read(stream, (at, bytes) => _source.ReadPart(path, at, bytes), path);
                return new Scan(id, geometry, ScanMaterials(geometry.Materials, budget));
            });
            files.Add(path, scan);
            foreach (var used in budget.Used) _sceneImages.TryAdd(folder + used.Name, budget.Textures[used].Image);
        }
        _scans.Add(id, scan);
        var parts = scan.Geometry.Parts;
        int most = parts.Max(static p => p.Levels.Count);
        MeshLevelInfo Level(int l)
        {
            var levels = parts.Select(p => p.Levels[Math.Min(l, p.Levels.Count - 1)]).ToArray();
            return new(levels.Sum(static v => v.Vertices), levels.Sum(static v => v.Triangles), 0);
        }
        var infos = Infos(folder, budget);
        _metadata.Add(new("scan", id, path, Vertices: Level(0).Vertices, Triangles: Level(0).Triangles)
        {
            Primitives = parts.Count, Materials = parts.Select(static p => p.Material).Distinct().Count(),
            Levels = [.. Enumerable.Range(0, most).Select(Level)], CollisionTriangles = scan.Collider?.TriangleCount ?? 0,
            Textures = infos.Length == 0 ? null : infos
        });
    }

    // The material tables of a scan are those of its glTF source, so one reader serves both.
    private static (string, PbrMaterial, SurfaceMaps)[] ScanMaterials(ReadOnlyMemory<byte> json, SceneBudget budget)
    {
        try
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { AllowDuplicateProperties = false });
            return new Glb(doc.RootElement, []).Materials(budget);
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or KeyNotFoundException or IndexOutOfRangeException
            or FormatException or OverflowException or ArgumentException)
        {
            throw new InvalidDataException($"Invalid scan materials. {e.Message}");
        }
    }

    private sealed partial class Glb
    {
        // A surface without a material uses glTF's default, which follows the others.
        public (string, PbrMaterial, SurfaceMaps)[] Materials(SceneBudget budget) =>
            [.. SceneMaterials(budget).Append(Slot.Default).Select(static s => (s.Name, s.Factors, s.Maps))];
    }

    /// <summary>
    /// For each prepared texture of a scene, how many world units one repeat of it covers where it is stretched the most.
    /// The largest hundredth of the surface is left out, because single triangles of an unwrap are often far off.
    /// Preparation reads its sources here too, so the limits are higher than for a scene that a game keeps in memory.
    /// </summary>
    internal static Dictionary<string, float> TextureSpans(Stream glb, Func<string, Stream?> open, out ModelScene scene)
    {
        var budget = new SceneBudget { Open = open, Vertices = 16_000_000, Indices = 48_000_000 };
        scene = ReadScene(glb, budget);
        var names = budget.Textures.ToDictionary(static t => t.Value.Image, static t => t.Key.Name);
        var found = new Dictionary<string, List<(float Span, double Area)>>(StringComparer.Ordinal);
        foreach (var part in scene.Primitives)
        {
            var mesh = part.Mesh;
            var world = scene.Nodes[part.NodeIndex].World;
            for (int set = 0; set < 2; set++)
            {
                string[] images = [.. Enumerable.Range(0, 5).Select(i => mesh.Maps![i]).Where(m => m?.TexCoord == set)
                    .Select(m => names[m!.Image]).Distinct()];
                if (images.Length == 0) continue;
                for (int i = 0; i + 2 < mesh.IndexCount; i += 3)
                {
                    uint a = mesh.Indices[i], b = mesh.Indices[i + 1], c = mesh.Indices[i + 2];
                    Vector2 Uv(uint v) => set == 0 ? mesh.Vertices[v].UV : mesh.Uv1![v];
                    Vector2 u = Uv(b) - Uv(a), v = Uv(c) - Uv(a);
                    var p = Vector3.Transform(mesh.Vertices[a].Position, world);
                    double area = Vector3.Cross(Vector3.Transform(mesh.Vertices[b].Position, world) - p,
                        Vector3.Transform(mesh.Vertices[c].Position, world) - p).Length(), chart = Math.Abs((double)u.X * v.Y - (double)u.Y * v.X);
                    if (!(area > 0) || !(chart > 0)) continue;
                    foreach (string name in images)
                    {
                        if (!found.TryGetValue(name, out var list)) found.Add(name, list = []);
                        list.Add(((float)Math.Sqrt(area / chart), area));
                    }
                }
            }
        }
        var spans = new Dictionary<string, float>(StringComparer.Ordinal);
        foreach (var (name, list) in found)
        {
            list.Sort(static (x, y) => x.Span.CompareTo(y.Span));
            double left = list.Sum(static l => l.Area) * .99;
            foreach (var (span, area) in list)
            {
                spans[name] = span;
                if ((left -= area) <= 0) break;
            }
        }
        return spans;
    }
}
