using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

// Lines, dots and labels of Scene.DebugDraw. They draw last, over the finished picture at the output's size, and test
// the depth that the opaque pass left behind. Without shapes nothing here compiles, allocates or records anything, and
// the passes before are the same either way.
public partial class GpuHost
{
    private nint _shapePipeline, _shapeBuffer, _shapeDepth;
    private int _shapeCapacity;
    private (int Width, int Height) _shapeDepthSize;

    // Matches the Camera block in debug.vert.wgsl.
    [StructLayout(LayoutKind.Sequential)]
    private struct ShapeCamera
    {
        public Matrix4x4 ViewProjection;
        public Vector4 Viewport;
    }

    // Debug captures hold exact values, so they stay free of shapes.
    private bool PrepareDebugShapes(Scene scene)
    {
        if (scene.DebugDraw is not { Count: > 0 } || _debug != DebugView.None || _preparing)
        {
            if (_shapeDepth != 0 && scene.DebugDraw == null) ReleaseDebugShapes(pipeline: false);
            return false;
        }
        if (_shapeDepth != 0 && _shapeDepthSize != (RenderWidth, RenderHeight))
        {
            ReleaseTarget(_shapeDepth);
            _shapeDepth = 0;
        }
        if (_shapeDepth == 0)
        {
            _shapeDepth = Target(RenderWidth, RenderHeight, Depth, GPUTextureUsageFlags.DepthStencilTarget | GPUTextureUsageFlags.Sampler);
            _shapeDepthSize = (RenderWidth, RenderHeight);
        }
        if (_shapePipeline == 0) _shapePipeline = Pooled(new("debug", Format: _outputFormat), BuildShapePipeline);
        return true;
    }

    private void DrawDebugShapes(nint commands, DebugDraw draw, in Matrix4x4 camera)
    {
        var bytes = MemoryMarshal.AsBytes(draw.Shapes);
        if (_shapeCapacity < bytes.Length)
        {
            if (_shapeBuffer != 0) ReleaseGPUBuffer(_device, _shapeBuffer);
            _shapeCapacity = (int)BitOperations.RoundUpToPowerOf2((uint)Math.Max(bytes.Length, 1 << 16));
            _shapeBuffer = Require(CreateGPUBuffer(_device, new GPUBufferCreateInfo { Usage = GPUBufferUsageFlags.Vertex, Size = (uint)_shapeCapacity }));
        }
        var copy = Require(BeginGPUCopyPass(commands));
        bytes.CopyTo(StageGPUBuffer(copy, new GPUBufferRegion { Buffer = _shapeBuffer, Size = (uint)bytes.Length }));
        EndGPUCopyPass(copy);

        ReadOnlySpan<GPUColorTargetInfo> colors = [new() { Texture = Output, LoadOp = GPULoadOp.Load, StoreOp = GPUStoreOp.Store }];
        var pass = Require(BeginGPURenderPass(commands, colors, 1, nint.Zero));
        try
        {
            BindGPUGraphicsPipeline(pass, _shapePipeline);
            Push(commands, new ShapeCamera { ViewProjection = ReversedDepth.Of(camera), Viewport = new(Width, Height, 0, 0) });
            ReadOnlySpan<GPUTextureSamplerBinding> depth = [new() { Texture = _shapeDepth, Sampler = _sampler }];
            BindGPUFragmentSamplers(pass, 0, depth, 1);
            ReadOnlySpan<GPUBufferBinding> shapes = [new() { Buffer = _shapeBuffer }];
            BindGPUVertexBuffers(pass, 0, shapes, 1);
            DrawGPUPrimitives(pass, 6, (uint)draw.Count, 0, 0);
        }
        finally { EndGPURenderPass(pass); }
    }

    private nint BuildShapePipeline()
    {
        nint vertex = EngineShader("debug.vert", GPUShaderStage.Vertex, 0, 1), fragment = 0;
        try
        {
            fragment = EngineShader("debug.frag", GPUShaderStage.Fragment, 1, 0);
            var info = new GPUGraphicsPipelineCreateInfo
            {
                Name = ProgramName("debug", null, GPUSampleCount.SampleCount1, null),
                VertexShader = vertex,
                FragmentShader = fragment,
                PrimitiveType = GPUPrimitiveType.TriangleList,
                RasterizerState = new() { CullMode = GPUCullMode.None, EnableDepthClip = true },
                MultisampleState = new() { SampleCount = GPUSampleCount.SampleCount1 },
                DepthStencilState = new() { EnableDepthTest = false, EnableDepthWrite = false },
                TargetInfo = new() { HasDepthStencilTarget = false }
            };
            GPUVertexBufferDescription[] buffers =
                [new() { Slot = 0, Pitch = (uint)Unsafe.SizeOf<DebugShape>(), InputRate = GPUVertexInputRate.Instance }];
            GPUVertexAttribute[] attributes = [Attribute(0, 0, 0), Attribute(1, 0, 16), Attribute(2, 0, 32), Attribute(3, 0, 48)];
            ReadOnlySpan<GPUColorTargetDescription> targets = [new()
            {
                Format = _outputFormat,
                BlendState = new()
                {
                    EnableBlend = true,
                    SrcColorBlendFactor = GPUBlendFactor.SrcAlpha, DstColorBlendFactor = GPUBlendFactor.OneMinusSrcAlpha,
                    SrcAlphaBlendFactor = GPUBlendFactor.Zero, DstAlphaBlendFactor = GPUBlendFactor.One,
                    ColorBlendOp = GPUBlendOp.Add, AlphaBlendOp = GPUBlendOp.Add
                }
            }];
            return Require(CreateGPUGraphicsPipeline(_device, info, buffers, attributes, targets));
        }
        finally
        {
            ReleaseGPUShader(_device, vertex);
            if (fragment != 0) ReleaseGPUShader(_device, fragment);
        }
    }

    private void ReleaseDebugShapes(bool pipeline)
    {
        ReleaseTarget(_shapeDepth);
        if (_shapeBuffer != 0) ReleaseGPUBuffer(_device, _shapeBuffer);
        _shapeDepth = _shapeBuffer = 0;
        _shapeCapacity = 0;
        if (!pipeline || _shapePipeline == 0) return;
        ReleasePipeline(_shapePipeline);
        _shapePipeline = 0;
    }
}
