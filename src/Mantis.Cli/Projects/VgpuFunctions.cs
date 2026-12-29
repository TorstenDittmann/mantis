using System.Text;
using System.Text.RegularExpressions;

namespace Mantis.Cli;

/// <summary>Link just the vGPU functions a project shader names, before its parameter macros.</summary>
internal static partial class VgpuFunctions
{
    private static readonly (string Name, string File)[] Functions =
    [
        ("vgpuBandedDiffuse", "banded-diffuse-ramp"),
        ("vgpuWarmCoolTone", "warm-cool-tone-shading"),
        ("vgpuSteppedGradient", "stepped-gradient"),
        ("vgpuStripeMask", "filtered-stripe-mask"),
        ("vgpuBlackbodyColor", "blackbody-color"),
        ("vgpuInteriorMapping", "interior-mapping"),
        ("vgpuThinFilmFresnel", "thin-film-iridescence"),
        ("vgpuCurlNoise", "curl-noise"),
        ("vgpuBrushedGrain", "brushed-grain"),
        ("vgpuToneRamp", "view-dependent-tone-ramp"),
        ("vgpuTonalHatching", "tonal-art-map-hatching"),
        ("vgpuStylisedHighlight", "stylised-highlight-shapes"),
        ("vgpuOklabFromLinear", "oklab-from-linear"),
        ("vgpuLinearFromOklab", "linear-from-oklab"),
        ("vgpuOklabMix", "oklab-color"),
        ("vgpuXdogSharpen", "xdog-sharpen"),
        ("vgpuXdogThreshold", "xdog-threshold")
    ];

    internal static string For(string source)
    {
        string text = ShaderTools.WithoutComments(source);
        var names = Call().Matches(text).Select(m => m.Groups[1].Value).ToHashSet(StringComparer.Ordinal);
        // Resolve dependencies before emitting the functions in declaration order.
        var local = Declaration().Matches(text).Select(m => m.Groups[1].Value).ToHashSet(StringComparer.Ordinal);
        names.ExceptWith(local);
        var declarations = new StringBuilder();
        void Require(string name, string signature)
        {
            // User functions appear after the library. Forward-declare a local dependency
            // so the caller can still use it when the project supplies the implementation.
            if (local.Contains(name)) declarations.Append(signature).Append('\n');
            else names.Add(name);
        }
        if (names.Contains("vgpuToneRamp"))
            Require("vgpuBandedDiffuse", "float vgpuBandedDiffuse(float, vec3, vec4, float);");
        if (names.Contains("vgpuOklabMix"))
        {
            Require("vgpuOklabFromLinear", "vec3 vgpuOklabFromLinear(vec3);");
            Require("vgpuLinearFromOklab", "vec3 vgpuLinearFromOklab(vec3);");
        }

        var code = new StringBuilder();
        bool needsLattice = true;
        foreach (var (name, file) in Functions)
        {
            if (!names.Contains(name)) continue;
            if (code.Length == 0)
                code.Append("/*\n").Append(ShaderKind.ReadResource("vgpu-LICENSE.txt", "vGPU license")).Append("*/\n").Append(declarations);
            if (needsLattice && name is ("vgpuCurlNoise" or "vgpuBrushedGrain"))
            {
                code.Append(ShaderKind.ReadResource("noise-lattice.glsl", "noise lattice")).Append('\n');
                needsLattice = false;
            }
            code.Append(ShaderKind.ReadResource(file + ".glsl", name)).Append('\n');
        }
        return code.ToString();
    }

    [GeneratedRegex(@"\b(vgpu\w+)\s*\(")]
    private static partial Regex Call();
    [GeneratedRegex(@"\b(?:void|bool|int|uint|float|VgpuInteriorHit|vec[234])\s+(vgpu\w+)\s*\(")]
    private static partial Regex Declaration();
}
