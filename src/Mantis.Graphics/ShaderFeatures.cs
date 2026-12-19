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
    DebugViews = 1 << 9
}

public partial class GpuHost
{
    // The lit, mapped and surface programs that can be specialized, and the arguments that rebuild them.
    private readonly Dictionary<nint, Func<UnusedFeatures, nint>> _specializable = [];
    private readonly Dictionary<(nint Pipeline, UnusedFeatures Unused), nint> _specialized = [];
    private UnusedFeatures _unused;

    /// <summary>Specialized lit programs currently resident, beside the general ones.</summary>
    public int SpecializedPipelines => _specialized.Count;

    /// <summary>
    /// Set MANTIS_SPECIALIZE=0 to draw every pass with the general programs, for example to compare
    /// output or timing with and without specialization.
    /// </summary>
    private static readonly bool Specialize = Environment.GetEnvironmentVariable("MANTIS_SPECIALIZE") != "0";

    // naga writes `@id(N) override NO_NAME: bool = false;` for each specialization constant. Replace each
    // one with a plain constant, so no backend has to support pipeline-overridable constants.
    private static readonly Regex FeatureConstant =
        new(@"@id\((\d+)\) override (NO_[A-Z_]+): bool = (?:true|false);", RegexOptions.CultureInvariant);

    internal static byte[] SpecializeShader(byte[] code, UnusedFeatures unused)
    {
        string text = Encoding.UTF8.GetString(code);
        if (!text.Contains("override NO_", StringComparison.Ordinal)) return code;
        text = FeatureConstant.Replace(text, m =>
        {
            bool off = ((int)unused & (1 << int.Parse(m.Groups[1].ValueSpan))) != 0;
            return $"const {m.Groups[2].Value}: bool = {(off ? "true" : "false")};";
        });
        return Encoding.UTF8.GetBytes(text);
    }

    // Mirror the runtime checks in lit.frag on the fragment block this pass pushes. See FragmentUniforms.
    private UnusedFeatures Unused(ReadOnlySpan<float> data)
    {
        if (!Specialize) return UnusedFeatures.None;
        const int cascades = LocalLightBuffer.Floats, clouds = cascades + CascadeBuffer.Floats;
        const int weather = clouds + 8, reflections = weather + WeatherBuffer.Floats + 64;
        // Cascade splits, texels, depths, view and settings follow the matrices.
        const int view = cascades + 16 * SunShadows.MaxCascades + 32 + 12, settings = view + 4;
        var unused = UnusedFeatures.None;
        if (data[0] <= .5f) unused |= UnusedFeatures.LocalLights;
        if (data[11] <= .5f) unused |= UnusedFeatures.Transmission;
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
        if (data[reflections + 13] < .5f) unused |= UnusedFeatures.ScreenReflections;
        if (_debug == DebugView.None) unused |= UnusedFeatures.DebugViews;
        return unused;
    }

    // Remember how to rebuild a general lit program with some features left out.
    private void RegisterSpecializable(nint pipeline, Func<UnusedFeatures, nint> create) =>
        _specializable[pipeline] = create;

    // The program to bind for this pass. Programs that cannot be specialized come back unchanged.
    private nint Specialized(nint pipeline)
    {
        if (_unused == UnusedFeatures.None || !_specializable.TryGetValue(pipeline, out var create)) return pipeline;
        if (!_specialized.TryGetValue((pipeline, _unused), out var handle))
            _specialized.Add((pipeline, _unused), handle = create(_unused));
        return handle;
    }

    // Release a program and any specialized copies of it.
    private void ReleasePipeline(nint pipeline)
    {
        if (_specializable.Remove(pipeline))
            foreach (var key in _specialized.Keys.Where(k => k.Pipeline == pipeline).ToList())
            {
                ReleaseGPUGraphicsPipeline(_device, _specialized[key]);
                _specialized.Remove(key);
            }
        ReleaseGPUGraphicsPipeline(_device, pipeline);
    }
}
