using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

// Cards of Impostor.Bake have their own color, camera depth and motion programs. The color program is the lit one,
// which finds its surface in the baked views instead of in vertex data.
public partial class GpuHost
{
    private nint _impostorPipeline, _prepassImpostorPipeline;
    // True when this frame draws a card, or a coming one does.
    private bool _impostors;

    private void KeepImpostor(Impostor impostor)
    {
        KeepImage(impostor.ColorMap, true);
        KeepImage(impostor.SurfaceMap, false);
        KeepImage(impostor.MaterialMap, false);
        _impostors = true;
        if (_impostorPipeline == 0) _impostorPipeline = CreatePipeline("impostor", LitSamplers + 3, samples: LitSampleCount);
    }

    // The depth and motion programs read only the first two.
    private void BindImpostor(nint pass, Impostor impostor, uint slot)
    {
        ReadOnlySpan<GPUTextureSamplerBinding> images = [ImageBinding(impostor.ColorMap, true), ImageBinding(impostor.SurfaceMap, false),
            ImageBinding(impostor.MaterialMap, false)];
        BindGPUFragmentSamplers(pass, slot, images, slot == 0 ? 2u : 3u);
    }
}
