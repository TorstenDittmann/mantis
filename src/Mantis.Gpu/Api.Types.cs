namespace Mantis.Gpu;

// Descriptors for the passes, over a WebGPU device. Their names follow the SDL GPU API that the renderer first used.
// Only what Mantis uses is defined.
public static partial class Api
{
    public enum GPUShaderFormat : uint { Invalid = 0, WGSL = 1 }
    public enum GPUShaderStage { Vertex, Fragment }
    /// <summary>What a stubbed window surface reports instead of an image: a zero-sized drawable, a timeout or occlusion.</summary>
    public enum GPUSwapchainStub { None, ZeroSize, Timeout, Occluded }
    public enum GPUPrimitiveType { TriangleList, TriangleStrip, LineList, LineStrip, PointList }
    public enum GPUCullMode { None, Front, Back }
    public enum GPUFrontFace { CounterClockwise, Clockwise }
    public enum GPUCompareOp { Invalid, Never, Less, Equal, LessOrEqual, Greater, NotEqual, GreaterOrEqual, Always }
    public enum GPUBlendFactor
    {
        Invalid, Zero, One, SrcColor, OneMinusSrcColor, DstColor, OneMinusDstColor, SrcAlpha, OneMinusSrcAlpha,
        DstAlpha, OneMinusDstAlpha, ConstantColor, OneMinusConstantColor, SrcAlphaSaturate
    }
    public enum GPUBlendOp { Invalid, Add, Subtract, ReverseSubtract, Min, Max }
    [Flags] public enum GPUColorComponentFlags : byte { R = 1, G = 2, B = 4, A = 8 }
    public enum GPUSampleCount { SampleCount1, SampleCount2, SampleCount4, SampleCount8 }
    public enum GPULoadOp { Load, Clear, DontCare }
    public enum GPUStoreOp { Store, DontCare, Resolve, ResolveAndStore }
    public enum GPUFilter { Nearest, Linear }
    public enum GPUSamplerMipmapMode { Nearest, Linear }
    public enum GPUSamplerAddressMode { Repeat, MirroredRepeat, ClampToEdge }
    public enum GPUIndexElementSize { IndexElementSize16Bit, IndexElementSize32Bit }
    public enum GPUVertexInputRate { Vertex, Instance }
    public enum GPUVertexElementFormat { Invalid, Float = 9, Float2 = 10, Float3 = 11, Float4 = 12 }
    public enum GPUTextureType { TextureType2D, TextureType2DArray, TextureType3D, TextureTypeCube }
    [Flags] public enum GPUTextureUsageFlags : uint { Sampler = 1, ColorTarget = 2, DepthStencilTarget = 4 }
    [Flags] public enum GPUBufferUsageFlags : uint { Vertex = 1, Index = 2, Storage = 4, Indirect = 8 }
    public enum GPUTransferBufferUsage { Upload, Download }
    public enum GPUTextureFormat
    {
        Invalid,
        R8G8B8A8Unorm,
        R8G8B8A8UnormSRGB,
        B8G8R8A8Unorm,
        R16G16B16A16Float,
        R16G16Float,
        R32G32B32A32Float,
        D32Float,
        BC5RGUnorm,
        BC7RGBAUnorm,
        BC7RGBAUnormSRGB,
        ASTC4X4Unorm,
        ASTC4X4UnormSRGB,
        R8Unorm
    }

    public struct FColor { public float R, G, B, A; }

    public struct GPUTextureCreateInfo
    {
        public GPUTextureType Type;
        public GPUTextureFormat Format;
        public GPUTextureUsageFlags Usage;
        public uint Width, Height, LayerCountOrDepth, NumLevels;
        public GPUSampleCount SampleCount;
    }

    public struct GPUSamplerCreateInfo
    {
        public GPUFilter MinFilter, MagFilter;
        public GPUSamplerMipmapMode MipmapMode;
        public GPUSamplerAddressMode AddressModeU, AddressModeV, AddressModeW;
        public float MipLodBias, MaxAnisotropy;
        public GPUCompareOp CompareOp;
        public float MinLod, MaxLod;
        public bool EnableAnisotropy, EnableCompare;
    }

    public struct GPUBufferCreateInfo
    {
        public GPUBufferUsageFlags Usage;
        public uint Size;
        /// <summary>
        /// Bytes of one element of a vertex or index buffer, or 0. With a stride the buffer may become a part of a larger
        /// one that draws can keep bound. Compute passes cannot bind it.
        /// </summary>
        public uint Stride;
    }
    public struct GPUTransferBufferCreateInfo { public GPUTransferBufferUsage Usage; public uint Size; }

    public struct GPUShaderCreateInfo
    {
        public GPUShaderFormat Format;
        public GPUShaderStage Stage;
        public uint NumSamplers, NumUniformBuffers;
        /// <summary>Bit n marks sampler slot n as a texture_multisampled_2d&lt;f32&gt;, read with textureLoad.</summary>
        public uint MultisampledSlots;
        /// <summary>Bit n marks sampler slot n as a texture_3d&lt;f32&gt;.</summary>
        public uint VolumeSlots;
        /// <summary>Bit n samples all layers of a 2D depth array in slot n. Ordinary 2D slots see layer zero.</summary>
        public uint DepthArraySlots;
        /// <summary>Compile the text when the first pipeline needs it, for a program that a run may never draw.</summary>
        public bool AtFirstUse;
    }

    public struct GPUVertexBufferDescription
    {
        public uint Slot, Pitch;
        public GPUVertexInputRate InputRate;
        public uint InstanceStepRate;
    }

    public struct GPUVertexAttribute
    {
        public uint Location, BufferSlot;
        public GPUVertexElementFormat Format;
        public uint Offset;
    }

    public struct GPURasterizerState
    {
        public GPUCullMode CullMode;
        public GPUFrontFace FrontFace;
        public float DepthBiasConstantFactor, DepthBiasClamp, DepthBiasSlopeFactor;
        public bool EnableDepthBias, EnableDepthClip;
    }

    public struct GPUMultisampleState { public GPUSampleCount SampleCount; }

    public struct GPUDepthStencilState
    {
        public GPUCompareOp CompareOp;
        public bool EnableDepthTest, EnableDepthWrite;
    }

    public struct GPUGraphicsPipelineTargetInfo
    {
        public GPUTextureFormat DepthStencilFormat;
        public bool HasDepthStencilTarget;
    }

    public struct GPUColorTargetBlendState
    {
        public GPUBlendFactor SrcColorBlendFactor, DstColorBlendFactor;
        public GPUBlendOp ColorBlendOp;
        public GPUBlendFactor SrcAlphaBlendFactor, DstAlphaBlendFactor;
        public GPUBlendOp AlphaBlendOp;
        public GPUColorComponentFlags ColorWriteMask;
        public bool EnableBlend, EnableColorWriteMask;
    }

    public struct GPUColorTargetDescription
    {
        public GPUTextureFormat Format;
        public GPUColorTargetBlendState BlendState;
    }

    public struct GPUGraphicsPipelineCreateInfo
    {
        /// <summary>What reports call this pipeline. It is not part of its identity.</summary>
        public string? Name;
        /// <summary>
        /// Compile at the first draw, for the textures bound there, instead of also compiling a variant now to validate
        /// the state. For a pipeline whose state another one already proved.
        /// </summary>
        public bool AtFirstDraw;
        public nint VertexShader, FragmentShader;
        public GPUPrimitiveType PrimitiveType;
        public GPURasterizerState RasterizerState;
        public GPUMultisampleState MultisampleState;
        public GPUDepthStencilState DepthStencilState;
        public GPUGraphicsPipelineTargetInfo TargetInfo;
        /// <summary>The vertex layout to compile first. Others compile when a draw uses them.</summary>
        public GPUVertexLayout FirstLayout;
    }

    public struct GPUColorTargetInfo
    {
        public nint Texture;
        public uint MipLevel, LayerOrDepthPlane;
        public FColor ClearColor;
        public GPULoadOp LoadOp;
        public GPUStoreOp StoreOp;
        public nint ResolveTexture;
        public uint ResolveMipLevel, ResolveLayer;
        public bool Cycle;
    }

    public struct GPUDepthStencilTargetInfo
    {
        public nint Texture;
        public uint Layer;
        public float ClearDepth;
        public GPULoadOp LoadOp, StencilLoadOp;
        public GPUStoreOp StoreOp, StencilStoreOp;
        public bool Cycle;
    }

    public struct GPUTextureSamplerBinding { public nint Texture, Sampler; }
    public struct GPUBufferBinding { public nint Buffer; public uint Offset; }
    /// <summary>The first index, base vertex and first instance in the arguments of an indirect draw.</summary>
    public readonly record struct GPUIndirectStart(uint Index, uint Vertex, uint Instance);
    public struct GPUBufferLocation { public nint Buffer; public uint Offset; }
    public struct GPUBufferRegion { public nint Buffer; public uint Offset, Size; }
    public struct GPUTransferBufferLocation { public nint TransferBuffer; public uint Offset; }
    public struct GPUTextureTransferInfo { public nint TransferBuffer; public uint Offset, PixelsPerRow, RowsPerLayer; }
    public struct GPUTextureLocation { public nint Texture; public uint MipLevel, Layer, X, Y, Z; }
    public struct GPUTextureRegion { public nint Texture; public uint MipLevel, Layer, X, Y, Z, W, H, D; }
    public struct GPUViewport { public float X, Y, W, H, MinDepth, MaxDepth; }
    public struct GPUBlitRegion { public nint Texture; public uint MipLevel, LayerOrDepthPlane, X, Y, W, H; }

    public struct GPUBlitInfo
    {
        public GPUBlitRegion Source, Destination;
        public GPULoadOp LoadOp;
        public FColor ClearColor;
        public GPUFilter Filter;
    }
}
