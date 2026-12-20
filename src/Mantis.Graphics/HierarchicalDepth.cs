using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    /// <summary>True when this camera split depth to cull resident detail against current occluders.</summary>
    public bool HierarchicalDepthActive { get; private set; }
    /// <summary>Bytes of maximum depth levels, already included in ResidentScratchBytes.</summary>
    public long HierarchicalDepthBytes { get; private set; }
    private nint _hierarchy;
    private readonly nint[] _depthKernels = new nint[4];

    internal static int HierarchySize(int width, int height)
    {
        // Header: full resolution and eight (offset, row stride) pairs. Sizes round up on odd edges.
        int words = 2 + 8 * 2;
        for (int i = 0; i < 8; i++)
        {
            width = (width + 1) / 2;
            height = (height + 1) / 2;
            words = checked(words + width * height);
        }
        return checked(words * sizeof(float));
    }

    private void PrepareHierarchy()
    {
        int bytes = HierarchicalDepthActive ? HierarchySize(RenderWidth, RenderHeight) : 0;
        ResidentScratchBytes += bytes;
        if (HierarchicalDepthBytes == bytes) return;
        foreach (var target in _residentFrame)
        {
            if (!target.Late) continue;
            ReleaseGPUComputeBindings(target.Bindings);
            target.Bindings = 0;
        }
        ReleaseGPUBuffer(_device, _hierarchy);
        _hierarchy = 0;
        HierarchicalDepthBytes = bytes;
        if (bytes != 0)
            _hierarchy = Require(CreateGPUBuffer(_device, new GPUBufferCreateInfo
                { Size = (uint)bytes, Usage = GPUBufferUsageFlags.Storage }));
    }

    private void BuildHierarchy(nint commands)
    {
        // Resolve with max over *all* coverage samples. The usual nearest depth resolve can hide
        // a visible edge. Each dispatch reduces a 16x16 tile to four packed levels.
        bool multi = _multisampleDepth != 0;
        int first = multi ? 2 : 0;
        for (int i = 0; i < 2; i++)
        {
            if (_depthKernels[first + i] != 0) continue;
            string text = ShaderText("hierarchy.comp");
            if (multi)
                text = text.Replace("texture_2d<f32>", "texture_multisampled_2d<f32>")
                    .Replace("const samples = 1u;", "let samples = textureNumSamples(depth);");
            _depthKernels[first + i] = Require(CreateGPUComputePipeline(_device, text,
                i == 0 ? "fine" : "coarse", 0, 1, multi));
        }
        var pass = Require(BeginGPUComputePass(commands));
        try
        {
            for (int i = 0; i < 2; i++)
            {
                int tile = i == 0 ? 16 : 256;
                BindGPUComputePipeline(pass, _depthKernels[first + i]);
                BindDepthReduction(pass, _hierarchy, WorldDepth);
                DispatchGPUCompute(pass, (uint)((RenderWidth + tile - 1) / tile),
                    (uint)((RenderHeight + tile - 1) / tile), 1);
            }
        }
        finally { EndGPUComputePass(pass); }
    }

    private void ReleaseHierarchy()
    {
        ReleaseGPUBuffer(_device, _hierarchy);
        _hierarchy = 0;
        HierarchicalDepthBytes = 0;
        for (int i = 0; i < _depthKernels.Length; i++)
        {
            ReleaseGPUComputePipeline(_device, _depthKernels[i]);
            _depthKernels[i] = 0;
        }
    }
}
