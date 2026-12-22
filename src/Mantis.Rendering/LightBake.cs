using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// What an offline light bake sees: static geometry, the lights that shine on it and where movable objects go.
/// The bake stores light that arrives after at least one bounce, sky light with its occlusion and emissive
/// light. Direct sun and local light stay live, so their shadows still move. See docs/baked-light.md.
/// </summary>
public sealed class LightBake
{
    internal readonly record struct Entry(Batch Batch, bool Lightmap, Vector3? Albedo);
    internal List<Entry> Entries { get; } = [];

    /// <summary>Names the result: Assets/Baked/ID.mlight. Letters, digits, '-' and '_'.</summary>
    public string Id { get; }

    public LightBake(string id)
    {
        CheckId(id);
        Id = id;
    }

    internal static void CheckId(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        if (id.Length > 64 || id.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not ('-' or '_')))
            throw new ArgumentException("Expected up to 64 letters, digits, '-' or '_'.", nameof(id));
    }

    /// <summary>Unit direction to the sun. Zero turns it off. Copy it from Lighting.SunExposure.</summary>
    public Vector3 Sun { get; init; }
    /// <summary>Linear color and brightness of the sun. Copy it from <see cref="Scene.SunLight"/>.</summary>
    public Vector3 SunLight { get; init; } = Vector3.One;
    /// <summary>The scene's environment. Null bakes the constant ambient light that such a scene draws with.</summary>
    public EnvironmentLighting? Environment { get; init; }
    /// <summary>Local lights that never change. Their bounces are baked. Leave out lights that flicker or move.</summary>
    public IReadOnlyList<LocalLight> LocalLights { get; init; } = [];
    /// <summary>The scene atlas, read by packed material regions and by meshes without a physical material.</summary>
    public Atlas Texture { get; init; } = Atlas.White;
    /// <summary>
    /// World box that movable objects visit. Null bakes no probes. Batches without a lightmap read probes too.
    /// </summary>
    public BatchBounds? ProbeVolume { get; init; }
    /// <summary>Largest distance between probes in meters. Rooms need at least two probes across.</summary>
    public float ProbeSpacing { get; init; } = 1.5f;
    /// <summary>Lightmap density. Walls that separate light from dark should be at least one texel thick.</summary>
    public float TexelsPerMeter { get; init; } = 4;
    /// <summary>Paths per texel and per probe.</summary>
    public int Samples { get; init; } = 512;
    /// <summary>Surfaces each path can visit.</summary>
    public int Bounces { get; init; } = 4;

    /// <summary>
    /// Add static geometry that blocks and reflects light. Only opaque batches that cast shadows take part.
    /// </summary>
    /// <param name="batch">Draw the same batch at run time through <see cref="BakedLight.Apply"/>.</param>
    /// <param name="lightmap">
    /// Give its surfaces a lightmap. Turn it off for small or detailed props, which then read the probes.
    /// Cutouts, double-sided and shader-deformed meshes always do.
    /// </param>
    /// <param name="albedo">
    /// Linear color this batch reflects. Needed when a project surface function computes the color,
    /// because the bake runs without a GPU and otherwise reads the material's factors.
    /// </param>
    public LightBake Add(Batch batch, bool lightmap = true, Vector3? albedo = null)
    {
        ArgumentNullException.ThrowIfNull(batch.Mesh);
        ArgumentNullException.ThrowIfNull(batch.Instances);
        if ((batch.Passes & RenderPass.Both) == RenderPass.Both && batch.Mesh.Surface is not (Surface.Sky or Surface.Smoke or Surface.Water))
            Entries.Add(new(batch, lightmap && Lightmappable(batch), albedo));
        return this;
    }

    public LightBake Add(IEnumerable<Batch> batches, bool lightmap = true)
    {
        ArgumentNullException.ThrowIfNull(batches);
        foreach (var batch in batches) Add(batch, lightmap);
        return this;
    }

    /// <summary>True for geometry that a lightmap can cover: physical materials whose vertices never move.</summary>
    internal static bool Lightmappable(Batch batch) =>
        batch.Mesh is { Material: not null, Skin: null, VertexRevision: 0, Ui: null, Impostor: null } mesh && batch.InstanceRevision == 0
        && mesh.Shading?.Shader.Vertex == null && mesh.Maps is not ({ DoubleSided: true } or { Alpha: not AlphaMode.Opaque });

    internal void Validate()
    {
        static bool Finite(Vector3 v) => float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z);
        if (!Finite(Sun) || Sun != Vector3.Zero && MathF.Abs(Sun.Length() - 1) > .01f)
            throw new ArgumentException($"Light bake '{Id}': expected a unit sun direction or zero.");
        if (!Finite(SunLight) || SunLight.X < 0 || SunLight.Y < 0 || SunLight.Z < 0)
            throw new ArgumentException($"Light bake '{Id}': expected finite nonnegative sunlight.");
        if (!(TexelsPerMeter is > 0 and <= 64)) throw new ArgumentException($"Light bake '{Id}': expected TexelsPerMeter in (0, 64].");
        if (Samples is < 16 or > 65536) throw new ArgumentException($"Light bake '{Id}': expected Samples in [16, 65536].");
        if (Bounces is < 1 or > 16) throw new ArgumentException($"Light bake '{Id}': expected Bounces in [1, 16].");
        foreach (var light in LocalLights) light.Validate();
        if (Environment is { } env && !(env.Intensity >= 0 && float.IsFinite(env.Intensity) && float.IsFinite(env.Rotation)))
            throw new ArgumentException($"Light bake '{Id}': expected a finite environment intensity and rotation.");
        if (ProbeVolume is { } box)
        {
            if (!Finite(box.Min) || !Finite(box.Max) || !(box.Max.X >= box.Min.X && box.Max.Y >= box.Min.Y && box.Max.Z >= box.Min.Z))
                throw new ArgumentException($"Light bake '{Id}': expected a finite probe volume from Min to Max.");
            if (!(ProbeSpacing > 0 && float.IsFinite(ProbeSpacing)))
                throw new ArgumentException($"Light bake '{Id}': expected a positive ProbeSpacing.");
        }
        foreach (var (batch, _, albedo) in Entries)
        {
            if (batch.Mesh.IndexCount % 3 != 0 || batch.Mesh.Indices.Any(i => i >= batch.Mesh.VertexCount))
                throw new ArgumentException($"Light bake '{Id}': a mesh has invalid indices.");
            if (albedo is { } c && !(Finite(c) && c.X >= 0 && c.Y >= 0 && c.Z >= 0))
                throw new ArgumentException($"Light bake '{Id}': expected a nonnegative albedo.");
        }
    }
}

/// <summary>What one bake did. Blocks are 16 by 16 lightmap texels or one probe.</summary>
public sealed record LightBakeReport(string Id, int Triangles, int LightmapInstances, int LightmapTexels, int Probes,
    int InvalidProbes, int Blocks, int BlocksBaked, double Milliseconds, string InputHash);
