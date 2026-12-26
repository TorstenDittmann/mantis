using System.Text;
using System.Text.RegularExpressions;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

// What a surface function discards must not stand in the camera depth, or the world behind it fails the depth test and the
// clear color shows. The shared depth programs know nothing of the function. So the camera depth draws such a surface with
// a copy of its color program that ends after the function and writes no color. The copy is made here, so surfaces
// prepared before need no new preparation.
//
// Motion vectors take two draws: that copy leaves the depth of what remains, and then the ordinary motion program
// writes only where it finds the same depth. Shadows still follow the mesh and its mask.
public partial class GpuHost
{
    private enum CutDraw : byte
    {
        None,
        /// <summary>The function's depth in the camera prepass.</summary>
        Depth,
        /// <summary>The same in a pass that also has motion vectors, which it leaves alone.</summary>
        BesideMotion,
        /// <summary>A motion program that writes where the depth is already its own.</summary>
        Motion
    }

    private static readonly UnusedFeatures EveryFeature = Enum.GetValues<UnusedFeatures>().Aggregate((a, b) => a | b);
    private static readonly Regex FunctionCall = new(@"^ +(?:surface|unlit)_u0028_[^;]*;", RegexOptions.Multiline | RegexOptions.CultureInvariant);

    // The copy lights nothing, so it needs no feature and no layered sun.
    private static ShaderVariant CutVariant(CutDraw cut) => new(EveryFeature, false, Cut: cut);

    private static bool Cuts(in Batch batch, bool lit) => lit && batch.Mesh.Shading is { Shader.Discards: true };

    /// <summary>End a surface program after its function. Naga accepts no statement behind a bare return.</summary>
    internal static string CutFragment(string code) =>
        FunctionCall.Replace(code, "$0\n    if (true) {\n        return vec4<f32>();\n    }", 1);

    private static byte[] CutShader(byte[] code) => Encoding.UTF8.GetBytes(CutFragment(Encoding.UTF8.GetString(code)));

    // Draw them all into the open pass. They bind and read what they do in the opaque pass.
    private void DrawCutDepth(nint commands, nint pass, Scene scene, CutDraw cut, bool late)
    {
        if (!scene.Lighting.HasValue) return;
        bool any = false;
        foreach (int index in _shownBatches)
            if (Cuts(scene.Batches[index], true)) { any = true; break; }
        if (!any) return;
        ReadOnlySpan<GPUTextureSamplerBinding> textures = LitTextures;
        BindGPUFragmentSamplers(pass, 0, textures, LitSamplers);
        var uniforms = FragmentUniforms(null, RenderPass.Color);
        PushGPUFragmentUniformData(commands, 0, uniforms, (uint)uniforms.Length);
        DrawBatches(commands, pass, scene, RenderPass.Color, 0, late: late, cut: cut);
    }
}
