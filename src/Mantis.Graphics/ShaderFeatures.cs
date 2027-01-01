using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

/// <summary>
/// Lit features a pass leaves off. Bit N is the NO_ constant with id N in lit.frag. A lit, mapped or
/// surface program compiled with a bit set drops that feature's code. Software rasterizers such as
/// SwiftShader and lavapipe pay for every branch a shader keeps, so this matters most there.
/// </summary>
[Flags]
internal enum UnusedFeatures
{
    None = 0,
    Cascades = 1 << 0,
    ContactShadows = 1 << 1,
    CloudShadows = 1 << 2,
    Weather = 1 << 3,
    LocalLights = 1 << 4,
    ScreenReflections = 1 << 5,
    ScreenOcclusion = 1 << 6,
    Probes = 1 << 7,
    Transmission = 1 << 8,
    DebugViews = 1 << 9,
    BakedLight = 1 << 10,
    SmokeShadows = 1 << 13,
    LiveReflections = 1 << 14,
    SpecularAntialiasing = 1 << 15,
    LampPatterns = 1 << 17,
    // These depend on the material of a draw instead of the pass.
    Scatter = 1 << 11,
    Fiber = 1 << 12,
    ClearCoat = 1 << 16
}

public partial class GpuHost
{
    // The texture view dimension is a binding contract, even when MANTIS_SPECIALIZE=0.
    private readonly record struct ShaderVariant(UnusedFeatures Unused, bool LayeredSun, bool Lightmap = false, bool Dissolve = false,
        bool Sharp = false, bool KeepsDepth = false, CutDraw Cut = CutDraw.None)
    {
        public uint DepthArraySlots => LayeredSun ? 1u << 1 : 0;
    }

    private Dictionary<nint, Func<ShaderVariant, nint>> _specializable => _pool.Specializable;
    private Dictionary<(nint Pipeline, ShaderVariant Variant), nint> _specialized => _pool.Specialized;
    private Dictionary<(nint Pipeline, ShaderVariant Variant), nint> _richer => _pool.Richer;
    private ShaderVariant _variant;
    private bool _anyLocalLights, _awaitsHistory;

    /// <summary>Specialized surface and fog programs compiled alongside the general ones and still held.</summary>
    public int SpecializedPipelines => _specialized.Count;

    /// <summary>
    /// Set MANTIS_SPECIALIZE=0 to draw every pass with the general programs, for example to compare
    /// output or timing with and without specialization.
    /// </summary>
    private static readonly bool Specialize = Environment.GetEnvironmentVariable("MANTIS_SPECIALIZE") != "0";

    // The features a program keeps, for its name in reports.
    private static string? FeatureNames(ShaderVariant variant)
    {
        if (variant == default) return null;
        var names = Enum.GetValues<UnusedFeatures>().Where(f => f != 0 && (variant.Unused & f) == 0).Select(f => f.ToString());
        if (variant.LayeredSun) names = names.Append("MovingSunShadows");
        if (variant.Lightmap) names = names.Append("Lightmap");
        if (variant.Dissolve) names = names.Append("Dissolve");
        if (variant.Sharp) names = names.Append("SharpTextures");
        if (variant.Cut != CutDraw.None) names = names.Append($"Cut{variant.Cut}");
        if (variant.KeepsDepth) names = names.Append("DepthDrawnBefore");
        string kept = string.Join(" + ", names);
        return kept.Length == 0 ? "no features" : kept;
    }

    // naga writes `@id(N) override NO_NAME: bool = false;` for each specialization constant. Replace each
    // one with a plain constant, so no backend has to support pipeline-overridable constants.
    private static readonly Regex FeatureConstant =
        new(@"@id\((\d+)\) override (NO_[A-Z_]+): bool = (?:true|false);", RegexOptions.CultureInvariant);

    // The generated shaders use slot 1 for sun depth. Adapt this one binding when the light
    // has two layers. Do it here so existing prepared materials need no new texture slot or
    // asset rebuild. Single-map visibility uses the first layer. Each cascade tap must take
    // the nearer depth *before* the shader filters the comparison results.
    private static readonly Regex SunTexture = new(@"var\s+shadowMapTexture\s*:\s*texture_2d<f32>\s*;");
    private static readonly Regex SunTap = new(@"\btextureSample(Level)?\(\s*shadowMapTexture\s*,\s*shadowMapSampler\s*,\s*");

    internal static byte[] SpecializeShader(byte[] code, UnusedFeatures unused, bool layeredSun = false)
    {
        string text = Encoding.UTF8.GetString(code);
        if (layeredSun && SunTexture.IsMatch(text))
        {
            text = SunTexture.Replace(text, "var shadowMapTexture: texture_2d_array<f32>;");
            text = SunTap.Replace(text, m => m.Groups[1].Success ? "sampleSunLayers(" : "sampleSunBase(")
                + """

                fn sampleSunBase(uv: vec2f) -> vec4f {
                    return textureSampleLevel(shadowMapTexture, shadowMapSampler, uv, 0, 0f);
                }

                fn sampleSunLayers(uv: vec2f, level: f32) -> vec4f {
                    let fixedDepth = textureSampleLevel(shadowMapTexture, shadowMapSampler, uv, 0, level);
                    let movingDepth = textureSampleLevel(shadowMapTexture, shadowMapSampler, uv, 1, level);
                    return min(fixedDepth, movingDepth);
                }
                """;
        }
        else if (!text.Contains("override NO_", StringComparison.Ordinal)) return code;
        text = FeatureConstant.Replace(text, m =>
        {
            bool off = ((int)unused & (1 << int.Parse(m.Groups[1].ValueSpan))) != 0;
            return $"const {m.Groups[2].Value}: bool = {(off ? "true" : "false")};";
        });
        return Encoding.UTF8.GetBytes(text);
    }

    // A world that several frames build at a larger size needs the texture detail of that size, or maps look soft and cutouts
    // such as hair lose their thin parts. The programs of such a scene read finer levels at any scale, so a new scale needs
    // no new program. Prepared materials get it too without another preparation.
    private const string SharpBias = "-.8f";
    private static readonly Regex MaterialTap = new(@"\btextureSample\(\s*(?!shadowMap|localShadowMap|refractionColor|sceneDepth|previousDepth|reflectionHistory|environmentMap|ambientOcclusion|localLightData)");
    private bool _sharp;

    internal static byte[] SharpenTextures(byte[] code)
    {
        string text = Encoding.UTF8.GetString(code);
        var built = new StringBuilder(text.Length + 256);
        int from = 0;
        // Where the taps that are open end, innermost last. One can stand inside the coordinates of another.
        var ends = new PriorityQueue<int, int>();
        foreach (Match tap in MaterialTap.Matches(text))
        {
            int open = tap.Index + "textureSample".Length, depth = 0, end = open;
            for (; end < text.Length; end++)
                if (text[end] == '(') depth++;
                else if (text[end] == ')' && --depth == 0) break;
            CloseBefore(tap.Index);
            built.Append(text, from, open - from).Append("Bias");
            from = open;
            ends.Enqueue(end, end);
        }
        CloseBefore(text.Length);
        return Encoding.UTF8.GetBytes(built.Append(text, from, text.Length - from).ToString());

        void CloseBefore(int at)
        {
            while (ends.TryPeek(out int end, out _) && end < at)
            {
                ends.Dequeue();
                built.Append(text.AsSpan(from, end - from).TrimEnd([',', ' ', '\n', '\r', '\t'])).Append(", " + SharpBias);
                from = end;
            }
        }
    }

    // Mirror the runtime checks in lit.frag on the fragment block this pass pushes. See FragmentUniforms.
    private UnusedFeatures Unused(ReadOnlySpan<float> data)
    {
        if (!Specialize) return UnusedFeatures.None;
        const int cascades = LocalLightBuffer.Floats, clouds = cascades + CascadeBuffer.Floats;
        const int weather = clouds + 8, reflections = weather + WeatherBuffer.Floats + 64;
        const int baked = weather + WeatherBuffer.Floats + ReflectionBuffer.Floats, sky = baked + BakedLight.Floats;
        // Cascade splits, texels, depths, view and settings follow the matrices.
        const int view = cascades + 16 * SunShadows.MaxCascades + 32 + 12, settings = view + 4;
        var unused = UnusedFeatures.Scatter | UnusedFeatures.Fiber | UnusedFeatures.ClearCoat;
        if (data[0] <= .5f) unused |= UnusedFeatures.LocalLights;
        if (data[LocalLightBuffer.RefractionFlag] <= .5f) unused |= UnusedFeatures.Transmission;
        if (data[view + 3] < .5f) unused |= UnusedFeatures.Cascades | UnusedFeatures.ContactShadows;
        if (data[settings + 2] <= 0) unused |= UnusedFeatures.ContactShadows;
        if (data[clouds + 1] <= 0 || data[clouds + 7] <= 0) unused |= UnusedFeatures.CloudShadows;
        // Open wetness, puddles, snow and rain, then sheltered wetness, snow and lightning.
        var open = data.Slice(weather, 4);
        float wet = open[0] * open[0] + open[1] * open[1] + open[2] * open[2] + open[3] * open[3];
        if (wet + data[weather + 4] + data[weather + 5] <= 0 && data[weather + 6] <= 0 && data[weather + 7] <= 0)
            unused |= UnusedFeatures.Weather;
        if ((int)data[reflections + 8] <= 0) unused |= UnusedFeatures.Probes;
        if (data[reflections + 12] < .5f) unused |= UnusedFeatures.ScreenOcclusion;
        // A start or a cut has nothing to reflect for one frame. The programs of the next frame draw it too.
        if (data[reflections + 13] < .5f && !_awaitsHistory) unused |= UnusedFeatures.ScreenReflections;
        if (data[baked + 2] < .5f) unused |= UnusedFeatures.BakedLight;
        if (data[sky + 3] < .5f) unused |= UnusedFeatures.SpecularAntialiasing;
        if (data[^LiveReflection.Floats] < .5f) unused |= UnusedFeatures.LiveReflections;
        // The setting decides, not the number of puffs, so a first puff needs no other program.
        if (!_localLights.Smoke.Active) unused |= UnusedFeatures.SmokeShadows;
        if (_localLights.PatternSlots == 0) unused |= UnusedFeatures.LampPatterns;
        // A lamp out of view now can enter it later. The program with lamps also draws a view without them.
        if (_preparing && _anyLocalLights) unused &= ~UnusedFeatures.LocalLights;
        if (_debug == DebugView.None) unused |= UnusedFeatures.DebugViews;
        return unused;
    }

    // What the same pass of the main camera leaves out, from a copy of its uniforms.
    private UnusedFeatures MainUnused(RenderPass pass)
    {
        int bit = _liveBit;
        _liveBit = 0;
        try { return Unused(MemoryMarshal.Cast<byte, float>(FragmentUniforms(null, pass))); }
        finally { _liveBit = bit; }
    }

    // Skin, hair and clear coats need code that no other draw should pay for, so their batches use copies that keep it.
    private static UnusedFeatures MaterialFeatures(PbrMaterial? material) => material is not { } m ? UnusedFeatures.None
        : (m.Hair != null ? UnusedFeatures.Fiber : m.Scatter != default ? UnusedFeatures.Scatter : UnusedFeatures.None)
            | (m.ClearCoat > 0 ? UnusedFeatures.ClearCoat : UnusedFeatures.None);

    // Remember how to rebuild a program with another feature set or sun texture layout.
    private void RegisterSpecializable(nint pipeline, Func<ShaderVariant, nint> create, bool cutsOut = false)
    {
        _specializable[pipeline] = create;
        if (cutsOut) _pool.CutsOut.Add(pipeline);
    }

    // The program to bind for this pass. Programs that cannot be specialized come back unchanged.
    // Lightmapped batches bring two more vertex attributes, so they need their own vertex stage.
    // Depth and motion programs only have a copy for instances that dissolve.
    // A program that leaves pixels out and writes depth is tested after it ran, at least on some graphics cards. Drawn
    // says that the prepass has the depth of this draw, so its copy only compares and hidden pixels cost no light.
    private nint Specialized(nint pipeline, bool lightmap = false, bool dissolve = false, bool depth = false,
        UnusedFeatures keep = UnusedFeatures.None, bool sharp = false, bool drawn = false, CutDraw cut = CutDraw.None)
    {
        var variant = (depth ? default : _variant) with
        {
            Lightmap = lightmap, Dissolve = dissolve, KeepsDepth = drawn && (dissolve || _pool.CutsOut.Contains(pipeline))
        };
        variant = cut is CutDraw.Depth or CutDraw.BesideMotion ? CutVariant(cut) with { Lightmap = lightmap, Dissolve = dissolve }
            : variant with { Unused = variant.Unused & ~keep, Cut = cut };
        if (sharp) variant = variant with { Sharp = true };
        if (variant == default) return pipeline;
        if (!_specializable.TryGetValue(pipeline, out var create))
            // Without its copy both levels would fill every pixel.
            return dissolve ? throw new InvalidOperationException("This program cannot dissolve.") : pipeline;
        if (_specialized.TryGetValue((pipeline, variant), out var handle) || _richer.TryGetValue((pipeline, variant), out handle)) return handle;

        // A dry interval, the last light or water leaving the view or a player who
        // turns reflections off should not compile another copy of every material. Those
        // branches already test the frame uniforms. Only reuse in the richer -> simpler
        // direction and keep the exact binding layout, including the sun's array dimension.
        var disabled = variant.Unused & Tested;
        for (var subset = disabled; subset != 0; subset = (subset - 1) & disabled)
        {
            var richer = variant with { Unused = variant.Unused & ~subset };
            if (!_specialized.TryGetValue((pipeline, richer), out handle)) continue;
            _richer.Add((pipeline, variant), handle);
            return handle;
        }
        // The cache of an earlier run has no program that a richer one stood in for there, so take that one as well.
        if (RememberedFeatures(pipeline, variant) is { } features && features != variant.Unused)
        {
            var richer = variant with { Unused = features };
            _specialized.Add((pipeline, richer), handle = create(richer));
            _richer.Add((pipeline, variant), handle);
            return handle;
        }
        handle = create(variant);
        _specialized.Add((pipeline, variant), handle);
        return handle;
    }

    // The programs that an earlier run built for all looks of this game, once this run relies on them: for each general
    // program and layout what its copies leave out.
    private IReadOnlyDictionary<string, int[]>? _remembered;

    private static string? CopiesOf(nint pipeline, ShaderVariant variant) =>
        GetGPUPipelineRecipe(pipeline) is { } recipe ? $"{recipe} {variant with { Unused = UnusedFeatures.None }}" : null;

    private Dictionary<string, int[]> Copies() => _specialized.Keys.Select(k => (Name: CopiesOf(k.Pipeline, k.Variant), Unused: (int)k.Variant.Unused))
        .Where(c => c.Name != null).GroupBy(c => c.Name!).ToDictionary(g => g.Key, g => g.Select(c => c.Unused).Distinct().Order().ToArray());

    // The copy that is in the cache and draws this one, itself if it is there, otherwise the plainest richer one.
    private UnusedFeatures? RememberedFeatures(nint pipeline, ShaderVariant variant)
    {
        if (_remembered == null || CopiesOf(pipeline, variant) is not { } name || !_remembered.TryGetValue(name, out var copies)) return null;
        UnusedFeatures? best = null;
        foreach (int copy in copies)
        {
            var unused = (UnusedFeatures)copy;
            if ((unused & ~variant.Unused) == 0 && (variant.Unused & ~unused & ~Tested) == 0
                && (best == null || int.PopCount(copy) > int.PopCount((int)best))) best = unused;
        }
        return best;
    }

    // Features that every program with their code tests at run time, so it also draws without them.
    private const UnusedFeatures Tested = UnusedFeatures.CloudShadows | UnusedFeatures.Weather | UnusedFeatures.LocalLights | UnusedFeatures.ScreenReflections
        | UnusedFeatures.ContactShadows | UnusedFeatures.Transmission | UnusedFeatures.SmokeShadows | UnusedFeatures.LiveReflections
        | UnusedFeatures.LampPatterns;

    // The opening looks may each need something the others lack. Keep the union of their runtime-tested features,
    // leaving out only what every look disables. The base program fixes the material, target and sample count.
    // Keep every other variant choice exact, including the sun texture dimension and depth state.
    private void MergePlannedPrograms()
    {
        var groups = _specialized.GroupBy(p => (p.Key.Pipeline, Variant: p.Key.Variant with
        {
            Unused = p.Key.Variant.Unused & ~Tested
        }));
        foreach (var group in groups.Where(g => g.Skip(1).Any()).ToList())
        {
            // Prefer an existing superset, even one the cache has already built. Only combine remaining requests
            // that have draws in the queue. Never broaden a program that is in use or on a compiler thread.
            var pending = group.Where(p => IsGPUPlannedPipeline(_device, p.Value)).ToList();
            foreach (var candidate in pending.ToArray())
            {
                var unused = candidate.Key.Variant.Unused;
                var existing = group.FirstOrDefault(p => p.Value != candidate.Value && _specialized.ContainsKey(p.Key)
                    && (p.Key.Variant.Unused & ~unused) == 0);
                if (existing.Value == 0) continue;
                Replace(candidate.Key, candidate.Value, existing.Value);
                pending.Remove(candidate);
            }
            if (pending.Count < 2) continue;
            var (pipeline, variant) = group.Key;
            var combined = variant with { Unused = pending.Select(p => p.Key.Variant.Unused).Aggregate((a, b) => a & b) };
            nint richer = _specializable[pipeline](combined);
            _specialized.Add((pipeline, combined), richer);
            foreach (var (key, handle) in pending) Replace(key, handle, richer);
        }

        void Replace((nint Pipeline, ShaderVariant Variant) key, nint handle, nint richer)
        {
            if (!ReplaceGPUPlannedPipeline(_device, handle, richer)) return;
            _specialized.Remove(key);
            _richer[key] = richer;
            foreach (var other in _richer.Where(r => r.Value == handle).Select(r => r.Key).ToList()) _richer[other] = richer;
        }
    }

    // Destroy a program and any specialized copies of it. ReleasePipeline keeps it for a later request instead.
    private void DestroyPipeline(nint pipeline)
    {
        if (_specializable.Remove(pipeline))
        {
            _pool.CutsOut.Remove(pipeline);
            foreach (var key in _specialized.Keys.Where(k => k.Pipeline == pipeline).ToList())
            {
                ReleaseGPUGraphicsPipeline(_device, _specialized[key]);
                _specialized.Remove(key);
            }
            foreach (var key in _richer.Keys.Where(k => k.Pipeline == pipeline).ToList()) _richer.Remove(key);
        }
        ReleaseGPUGraphicsPipeline(_device, pipeline);
    }
}
