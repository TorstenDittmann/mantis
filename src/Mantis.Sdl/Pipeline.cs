using System.Runtime.CompilerServices;
using Mantis.Rendering;
using Vertex = Mantis.Rendering.Vertex;
using static SDL3.SDL;

namespace Mantis.Sdl;

public sealed partial class SdlHost
{
    private nint CreatePipeline()
    {
        var vertex = Shader("vert", GPUShaderStage.Vertex);
        nint fragment = 0;
        try
        {
            fragment = Shader("frag", GPUShaderStage.Fragment);
            var info = new GPUGraphicsPipelineCreateInfo
            {
                VertexShader = vertex,
                FragmentShader = fragment,
                PrimitiveType = GPUPrimitiveType.TriangleList,
                RasterizerState = new() { CullMode = GPUCullMode.None, EnableDepthClip = true },
                DepthStencilState = new()
                {
                    EnableDepthTest = true,
                    EnableDepthWrite = true,
                    CompareOp = GPUCompareOp.LessOrEqual
                },
                TargetInfo = new() { HasDepthStencilTarget = true, DepthStencilFormat = Depth }
            };
            GPUVertexBufferDescription[] buffers =
            [
                new() { Slot = 0, Pitch = (uint)Unsafe.SizeOf<Vertex>(), InputRate = GPUVertexInputRate.Vertex },
                new() { Slot = 1, Pitch = (uint)Unsafe.SizeOf<Instance>(), InputRate = GPUVertexInputRate.Instance }
            ];
            GPUVertexAttribute[] attributes =
            [
                Attribute(0, 0, 0, GPUVertexElementFormat.Float3),
                Attribute(1, 0, 12, GPUVertexElementFormat.Float3),
                Attribute(2, 0, 24), Attribute(3, 0, 40, GPUVertexElementFormat.Float2),
                Attribute(4, 1, 0), Attribute(5, 1, 16), Attribute(6, 1, 32), Attribute(7, 1, 48),
                Attribute(8, 1, 64)
            ];
            var target = new GPUColorTargetDescription
            {
                Format = Rgba,
                BlendState = new()
                {
                    EnableBlend = true,
                    SrcColorBlendFactor = GPUBlendFactor.SrcAlpha,
                    DstColorBlendFactor = GPUBlendFactor.OneMinusSrcAlpha,
                    SrcAlphaBlendFactor = GPUBlendFactor.One,
                    DstAlphaBlendFactor = GPUBlendFactor.OneMinusSrcAlpha,
                    ColorBlendOp = GPUBlendOp.Add,
                    AlphaBlendOp = GPUBlendOp.Add
                }
            };
            return Require(CreateGPUGraphicsPipeline(_device, info, buffers, attributes, [target]));
        }
        finally
        {
            ReleaseGPUShader(_device, vertex);
            if (fragment != 0) ReleaseGPUShader(_device, fragment);
        }
    }

    private static GPUVertexAttribute Attribute(uint location, uint slot, uint offset,
        GPUVertexElementFormat format = GPUVertexElementFormat.Float4) =>
        new() { Location = location, BufferSlot = slot, Offset = offset, Format = format };

    private nint Shader(string name, GPUShaderStage stage)
    {
        bool metal = OperatingSystem.IsMacOS();
        string resource = $"Mantis.Sdl.Shaders.scene.{name}.{(metal ? "metal" : "spv")}";
        using var stream = typeof(SdlHost).Assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException($"Missing shader {resource}");
        byte[] code = new byte[stream.Length + (metal ? 1 : 0)];
        stream.ReadExactly(code.AsSpan(0, (int)stream.Length));
        var info = new GPUShaderCreateInfo
        {
            Stage = stage,
            Format = metal ? GPUShaderFormat.MSL : GPUShaderFormat.SPIRV,
            NumUniformBuffers = stage == GPUShaderStage.Vertex ? 1u : 0,
            NumSamplers = stage == GPUShaderStage.Fragment ? 1u : 0
        };
        return Require(CreateGPUShader(_device, info, code, metal ? "main0" : "main"));
    }
}
