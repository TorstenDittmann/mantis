using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// A debug capture shows one channel of the lit world instead of the shaded frame. Every host writes the
/// same encodings, so a pixel decodes to the same value on the desktop and in the browser. See docs/render-debug.md.
/// </summary>
public enum DebugView
{
    /// <summary>The normal frame.</summary>
    None = 0,
    /// <summary>Base color after maps, vertex colors, tints and surface functions, sRGB encoded.</summary>
    Albedo,
    /// <summary>World-space shading normal after normal maps, encoded as 0.5 + 0.5 n.</summary>
    Normals,
    /// <summary>Perceptual roughness as grey. Legacy surfaces report 1.</summary>
    Roughness,
    /// <summary>Distance from the eye on a logarithmic grey scale. See <see cref="RenderDebug.Distance"/>.</summary>
    Depth,
    /// <summary>The index of the draw in Scene.Batches as a color. See <see cref="RenderDebug.DrawOf"/>.</summary>
    ObjectIds,
    /// <summary>Sun and local light reflected by the surface, after shadows and exposure, sRGB encoded.</summary>
    Direct,
    /// <summary>Diffuse light from the environment or the constant ambient term, sRGB encoded.</summary>
    Indirect,
    /// <summary>Specular environment reflection, sRGB encoded. Black without Scene.Environment.</summary>
    Reflections,
    /// <summary>Sun visibility after cascades, contact shadows and cloud shadows. White is fully lit.</summary>
    Shadows,
    /// <summary>Screen motion since the previous frame. See <see cref="RenderDebug.EncodeMotion"/>.</summary>
    Motion,
    /// <summary>
    /// Fragments of world draws that passed the depth test per pixel, as grey rising by
    /// <see cref="RenderDebug.OverdrawSteps"/> per fragment. 63 or more fragments saturate.
    /// </summary>
    Overdraw,
    /// <summary>
    /// Light of the nearest probe of Scene.LiveLight or Scene.BakedLight on a white surface, after exposure, sRGB
    /// encoded. Magenta marks a probe inside a wall. Black without probes.
    /// </summary>
    Probes
}

/// <summary>Names, encodings and the scene settings of debug captures.</summary>
public static class RenderDebug
{
    // The odd multiplier spreads consecutive draws over distinct colors. Its inverse modulo 2^24 decodes them.
    private const uint IdMultiplier = 0x9E3779, IdMask = 0xFFFFFF;
    private static readonly uint IdInverse = Inverse(IdMultiplier);
    /// <summary>Most draws an object ID capture can name. Mapped draws carry the index in a float.</summary>
    public const int MaxDraws = 16383;
    /// <summary>Distance in world units that maps to black in a depth capture.</summary>
    public const float FarDistance = 1024;
    /// <summary>Motion of one pixel per frame moves the red or green channel by this many steps.</summary>
    public const float MotionSteps = 8;
    /// <summary>Steps an overdraw capture adds per fragment.</summary>
    public const int OverdrawSteps = 4;

    private static readonly string[] Names =
        ["none", "albedo", "normals", "roughness", "depth", "ids", "direct", "indirect", "reflections", "shadows",
         "motion", "overdraw", "probes"];

    /// <summary>Command-line names in enum order, without none.</summary>
    public static IReadOnlyList<string> Passes { get; } = Names[1..];

    public static string Name(DebugView view) => (uint)view < Names.Length ? Names[(int)view]
        : throw new ArgumentOutOfRangeException(nameof(view));

    /// <summary>Parse a pass name such as normals or ids. Accepts object-ids as a synonym of ids.</summary>
    public static DebugView Parse(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (name == "object-ids") return DebugView.ObjectIds;
        int index = Array.IndexOf(Names, name);
        return index >= 0 ? (DebugView)index
            : throw new ArgumentException($"Unknown debug pass '{name}'. Expected {string.Join(", ", Passes)}.");
    }

    /// <summary>The RGB color an object ID capture writes for a draw. Black means no draw.</summary>
    public static (byte R, byte G, byte B) DrawColor(int draw)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(draw);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(draw, MaxDraws);
        uint c = (uint)(draw + 1) * IdMultiplier & IdMask;
        return ((byte)(c >> 16), (byte)(c >> 8), (byte)c);
    }

    /// <summary>The draw index behind an object ID color, or -1 for the background and colors no draw writes.</summary>
    public static int DrawOf(byte r, byte g, byte b)
    {
        uint c = (uint)r << 16 | (uint)g << 8 | b;
        if (c == 0) return -1;
        uint id = c * IdInverse & IdMask;
        return id is >= 1 and <= MaxDraws + 1 ? (int)id - 1 : -1;
    }

    /// <summary>Distance from the eye of a depth capture value. Zero is the background, beyond <see cref="FarDistance"/>.</summary>
    public static float Distance(byte grey) =>
        grey == 0 ? float.PositiveInfinity : MathF.Pow(2, (1 - grey / 255f) * MathF.Log2(FarDistance + 1)) - 1;

    /// <summary>
    /// Encode motion vectors as the hosts read them back: four floats per pixel with NDC motion, depth and
    /// coverage, rows in the order given. Red is 128 plus the motion to the right in pixels times
    /// <see cref="MotionSteps"/>, green the same for downward motion, blue the coverage (255 for a
    /// surface with history, 128 without, 0 for the background).
    /// </summary>
    public static void EncodeMotion(ReadOnlySpan<float> vectors, int width, int height, Span<byte> rgba)
    {
        int pixels = checked(width * height);
        if (vectors.Length < pixels * 4 || rgba.Length < pixels * 4)
            throw new ArgumentException("Expected four values per pixel.");
        for (int i = 0; i < pixels * 4; i += 4)
        {
            rgba[i] = Step(128 + vectors[i] * width * .5f * MotionSteps);
            rgba[i + 1] = Step(128 - vectors[i + 1] * height * .5f * MotionSteps);
            rgba[i + 2] = Step(vectors[i + 3] * 255);
            rgba[i + 3] = 255;
        }
    }

    private static byte Step(float value) => (byte)Math.Clamp(MathF.Round(value), 0, 255);

    private static uint Inverse(uint a)
    {
        uint x = a;
        for (int i = 0; i < 5; i++) x *= 2 - a * x;
        return x & IdMask;
    }

    /// <summary>
    /// Change the scene for a debug frame and return what it replaced. Hosts call this inside Draw and
    /// restore the result afterward. Debug frames draw the main camera without HDR, bloom, post effects,
    /// lens, fog or the HUD, single-sampled on black, so every pixel holds an exact encoded value. Motion keeps a
    /// temporal history to measure against.
    /// </summary>
    public static Saved Apply(Scene scene, DebugView view)
    {
        ArgumentNullException.ThrowIfNull(scene);
        if (view == DebugView.None) throw new ArgumentException("Expected a debug view.");
        if (!scene.Lighting.HasValue && scene.Panes.Count == 0)
            throw new ArgumentException("Debug captures need a lit 3D scene with Scene.Lighting.");
        var saved = new Saved(scene.HdrExposure, scene.Bloom, scene.Lens, scene.PostTint, scene.Atmosphere,
            scene.Temporal, scene.ClearColor)
        {
            AutoExposure = scene.AutoExposure,
            Grading = scene.Grading,
            FlowXdog = scene.FlowXdog,
            DepthOfField = scene.DepthOfField,
            MotionBlur = scene.MotionBlur,
            LensFlares = scene.LensFlares,
            Resolve = scene.Resolve,
        };
        // The debug views have no accumulation layer and no splats, which have a color and nothing else to show.
        (scene.Resolve, scene.Debugged) = (null, true);
        scene.Bloom = null;
        scene.AutoExposure = null;
        scene.Grading = null;
        scene.FlowXdog = null;
        scene.DepthOfField = null;
        scene.MotionBlur = null;
        scene.LensFlares = null;
        scene.HdrExposure = null;
        scene.Lens = null;
        scene.Atmosphere = null;
        // An identity tint keeps an offscreen world on both hosts and passes its bytes through unchanged.
        scene.PostTint = Vector3.One;
        scene.Temporal = view == DebugView.Motion ? new TemporalAntialiasing(0) : null;
        scene.ClearColor = new(0, 0, 0, 1);
        return saved;
    }

    /// <summary>Scene settings replaced by <see cref="Apply"/>.</summary>
    public readonly record struct Saved(float? HdrExposure, Bloom? Bloom, Lens? Lens, Vector3? PostTint,
        Atmosphere? Atmosphere, TemporalAntialiasing? Temporal, Vector4 ClearColor)
    {
        public AutoExposure? AutoExposure { get; init; }
        public ColorGrading? Grading { get; init; }
        public FlowXdog? FlowXdog { get; init; }
        public DepthOfField? DepthOfField { get; init; }
        public MotionBlur? MotionBlur { get; init; }
        public LensFlares? LensFlares { get; init; }
        public ResolveEffect? Resolve { get; init; }

        public void Restore(Scene scene)
        {
            scene.AutoExposure = AutoExposure;
            scene.Grading = Grading;
            scene.FlowXdog = FlowXdog;
            scene.DepthOfField = DepthOfField;
            scene.MotionBlur = MotionBlur;
            scene.LensFlares = LensFlares;
            (scene.Resolve, scene.Debugged) = (Resolve, false);
            scene.HdrExposure = HdrExposure;
            scene.Bloom = Bloom;
            scene.Lens = Lens;
            scene.PostTint = PostTint;
            scene.Atmosphere = Atmosphere;
            scene.Temporal = Temporal;
            scene.ClearColor = ClearColor;
        }
    }
}
