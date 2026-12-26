namespace Mantis.Rendering;

/// <summary>How a shader material's color combines with the world already drawn behind it.</summary>
public enum MaterialBlend
{
    /// <summary>
    /// The pass's own state, as for every material before blend control: alpha blended like Mix in both
    /// passes, writing depth in RenderPass.Color and not in RenderPass.Transparent.
    /// </summary>
    Pass,
    /// <summary>Replace the destination. The function's alpha is ignored.</summary>
    Opaque,
    /// <summary>Ordinary alpha blending: color × alpha + destination × (1 − alpha).</summary>
    Mix,
    /// <summary>Add color × alpha to the destination. Order does not matter. Glow, sparks, beams.</summary>
    Add,
    /// <summary>Color is already multiplied by alpha: color + destination × (1 − alpha). Alpha zero adds light.</summary>
    Premultiplied
}

/// <summary>Which triangle faces a shader material skips. Counterclockwise triangles face the camera.</summary>
public enum MaterialCull
{
    /// <summary>Draw both faces.</summary>
    None,
    /// <summary>Skip faces that point away from the camera.</summary>
    Back,
    /// <summary>Skip faces that point toward the camera, for example the inside of a dome or a beam's far wall.</summary>
    Front
}

/// <summary>
/// Fixed-function state of a <see cref="ShaderMaterial"/>: blending, depth test and write, face culling,
/// fog and draw order. The default value keeps the pass's own state, so existing materials draw as before.
/// See docs/surface-shaders.md#blend-depth-and-culling.
/// </summary>
public readonly record struct MaterialState
{
    // Stored inverted, so default(MaterialState) tests depth and applies fog.
    private readonly bool _noDepthTest, _noFog;

    /// <summary>How the color combines with the destination.</summary>
    public MaterialBlend Blend { get; init; }

    /// <summary>Compare with the depth buffer and hide behind nearer surfaces. Default true.</summary>
    public bool DepthTest { get => !_noDepthTest; init => _noDepthTest = !value; }

    /// <summary>
    /// Write depth. Null follows the pass and the blend: Pass and Opaque blends in RenderPass.Color write,
    /// other blends and RenderPass.Transparent do not. A draw that does not write depth stays out of the camera
    /// depth prepass and the motion vectors.
    /// </summary>
    public bool? DepthWrite { get; init; }

    /// <summary>Faces to skip. Mirrored instances swap faces. A batch that mixes mirrored and unmirrored instances draws both.</summary>
    public MaterialCull Cull { get; init; }

    /// <summary>
    /// Fade the color into the scene's haze with distance. Default true. Unlit materials only: lit surfaces
    /// always receive haze. Added and premultiplied colors fade toward nothing instead of the haze color.
    /// </summary>
    public bool Fog { get => !_noFog; init => _noFog = !value; }

    /// <summary>
    /// Draw order among transparent batches. <see cref="Scene.SortTransparent"/> draws lower values first and
    /// sorts back to front only within one value. Batches without a shader material use zero.
    /// </summary>
    public int Order { get; init; }

    // Hosts look pipelines up by this for every draw. The equality that a record gets asks a comparer for each field, and a browser
    // interprets those.
    public bool Equals(MaterialState other) => Blend == other.Blend && Cull == other.Cull && _noDepthTest == other._noDepthTest
        && _noFog == other._noFog && DepthWrite == other.DepthWrite && Order == other.Order;

    public override int GetHashCode() => ((int)Blend | (int)Cull << 8 | (_noDepthTest ? 1 << 16 : 0) | (_noFog ? 1 << 17 : 0)
        | (DepthWrite is { } writes ? writes ? 1 << 18 : 1 << 19 : 0)) * 397 ^ Order;

    /// <summary>The blend a draw uses in the given pass, with Pass resolved to Mix.</summary>
    public MaterialBlend BlendIn(RenderPass pass) => Blend == MaterialBlend.Pass ? MaterialBlend.Mix : Blend;

    /// <summary>Whether a draw in the given pass writes depth.</summary>
    public bool WritesDepth(RenderPass pass) =>
        DepthWrite ?? (pass != RenderPass.Transparent && Blend is MaterialBlend.Pass or MaterialBlend.Opaque);

    /// <summary>True when the state matches the pass defaults in every field that changes a pipeline.</summary>
    public bool IsPassDefault => Blend == MaterialBlend.Pass && DepthTest && DepthWrite == null && Cull == MaterialCull.None;

    internal void Validate()
    {
        if (!Enum.IsDefined(Blend)) throw new ArgumentOutOfRangeException(nameof(Blend), Blend, "Unknown blend mode.");
        if (!Enum.IsDefined(Cull)) throw new ArgumentOutOfRangeException(nameof(Cull), Cull, "Unknown cull mode.");
    }
}
