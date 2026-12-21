using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using N = Mantis.Gpu.Native;

namespace Mantis.Gpu;

public static unsafe partial class Api
{
    private sealed class Device
    {
        public nint Instance, Adapter, Handle, Queue;
        public readonly Queue<ulong> WindowSubmissions = new();
        public string Backend = "unknown", Name = "unknown", Description = "";
        public uint UniformAlignment = 256;
        public ulong MaxUniformBinding = 65536;
        public uint MaxTextureSize = 8192;
        public bool Bc, Astc;
        public readonly ConcurrentQueue<string> Errors = new();
        public GCHandle Self;
        public nint EmptyLayout, EmptyGroup;
        public readonly Dictionary<(N.ShaderStage Stage, int Count), nint> UniformLayouts = [];
        public readonly Dictionary<(N.ShaderStage Stage, ulong Signature, int Count), nint> TextureLayouts = [];
        public readonly Dictionary<(nint, nint, nint, nint), nint> PipelineLayouts = [];
        public nint NearestClamp;
        public readonly Dictionary<(N.TextureFormat Format, bool Linear), nint> Blits = [];
        public nint BlitModule, BlitLayout, BlitLinear;
        public readonly Dictionary<GPUSamplerAddressMode, nint> Unfiltered = [];
        public readonly List<Window> Windows = [];
        // Timestamp queries around render passes, when the adapter offers them. See Api.Timing.cs.
        public bool Timestamps;
        public Timing? Timing;
        // The cache folder for this adapter and the driver it was filled by. See Api.PipelineCache.cs.
        public string AdapterKey = "unknown", DriverStamp = "";
        public PipelineCache? Cache;
        public readonly PipelineCounters Pipelines = new();
    }

    private sealed class Texture
    {
        public nint Handle, View;
        public GPUTextureFormat Format;
        public N.TextureFormat Native;
        public uint Width, Height, Levels, Samples;
        public bool Unfilterable, Depth, Swapchain;
        // A 3D texture with Layers slices, sampled through a 3D view.
        public bool Volume;
        public uint Layers = 1;
        public nint[]? LevelViews;
        public nint ArrayView;
        public nint[]? LayerViews;

        public nint DepthLayer(uint index)
        {
            if (index == 0) return View;
            if (ArrayView == 0 || index >= Layers) throw new ArgumentOutOfRangeException(nameof(index));
            LayerViews ??= new nint[Layers];
            if (LayerViews[index] == 0)
            {
                var info = N.TextureViewDescriptor.Init;
                info.Dimension = N.TextureViewDimension._2D;
                info.BaseArrayLayer = index;
                info.ArrayLayerCount = 1;
                LayerViews[index] = N.Gpu.TextureCreateView(Handle, &info);
            }
            return LayerViews[index];
        }

        public nint LevelView(uint level)
        {
            if (Levels == 1) return View;
            LevelViews ??= new nint[Levels];
            if (LevelViews[level] == 0)
            {
                var info = N.TextureViewDescriptor.Init;
                info.BaseMipLevel = level;
                info.MipLevelCount = 1;
                info.BaseArrayLayer = 0;
                info.ArrayLayerCount = 1;
                info.Dimension = N.TextureViewDimension._2D;
                LevelViews[level] = N.Gpu.TextureCreateView(Handle, &info);
            }
            return LevelViews[level];
        }
    }

    private sealed class Sampler
    {
        public nint Handle;
        public bool Filtering;
        public GPUSamplerAddressMode Address;
    }

    private sealed class Buffer
    {
        public nint Handle;
        public ulong Size;
    }

    private sealed class TransferBuffer
    {
        public byte* Memory;
        public uint Size;
        public GPUTransferBufferUsage Usage;
        public readonly List<Readback> Pending = [];
    }

    private readonly record struct Readback(nint Buffer, uint Offset, uint RowBytes, uint AlignedRowBytes, uint Rows);

    private sealed class Shader
    {
        public nint Module;
        public GPUShaderStage Stage;
        public uint Samplers, Uniforms, Multisampled, Volumes, DepthArrays;
        public string Entry = "main";
        // The SHA-256 of the WGSL text, kept only while a pipeline cache is open.
        public string? Hash;
    }

    private sealed class Pipeline
    {
        public Device Device = null!;
        public Shader Vertex = null!, Fragment = null!;
        public GPUGraphicsPipelineCreateInfo Info;
        public GPUVertexBufferDescription[] Buffers = [];
        public GPUVertexAttribute[] Attributes = [];
        public GPUColorTargetDescription[] Targets = [];
        public nint VertexUniforms, FragmentUniforms;
        public readonly Dictionary<(ulong, ulong), Variant> Variants = [];
        // Shader identities and fixed-function state, when a pipeline cache is open.
        public byte[]? Recipe;
    }

    private sealed class Variant
    {
        public nint Handle;
        public nint VertexTextures, FragmentTextures;
    }

    private sealed class Window
    {
        public nint Surface;
        public Func<(uint Width, uint Height)> Size = null!;
        public N.TextureFormat Format;
        public uint Width, Height;
        public bool Vsync = true;
        /// <summary>The surface's present modes, or empty when unknown, as for a canvas.</summary>
        public N.PresentMode[] PresentModes = [];
        public GPUSwapchainStub Stub;
    }

    private sealed class CommandBuffer
    {
        public bool WindowFrame;
        public Device Device = null!;
        public nint Encoder;
        public readonly List<(nint Buffer, nint Memory, uint Capacity, uint Used)> Staging = [];
        public readonly byte[][] VertexUniforms = new byte[4][], FragmentUniforms = new byte[4][];
        public readonly int[] VertexLengths = new int[4], FragmentLengths = new int[4];
        public int UniformVersion;
        public nint UniformBuffer;
        public byte[] UniformData = [];
        public int UniformUsed;
        public readonly List<nint> Groups = [];
        public readonly Dictionary<GroupKey, nint> GroupCache = [];
        public readonly List<(Window Window, Texture Texture)> Presents = [];
        public readonly List<nint> PresentHandles = [];
        public readonly List<nint> Released = [];
        public TimingFrame? Timing;
        public int TimingSlot = -1;
    }

    private sealed class RenderPass
    {
        public CommandBuffer Commands = null!;
        public nint Handle;
        public Pipeline? Pipeline;
        public Variant? Variant;
        public readonly GPUTextureSamplerBinding[] FragmentTextures = new GPUTextureSamplerBinding[16];
        public readonly GPUTextureSamplerBinding[] VertexTextures = new GPUTextureSamplerBinding[16];
        public bool TexturesDirty = true;
        public int UniformVersion = -1;
        public uint SampleCount;
    }

    private sealed class CopyPass
    {
        public CommandBuffer Commands = null!;
    }

    // A bind group key: its layout and up to sixteen bound objects.
    private readonly struct GroupKey(nint layout, ReadOnlySpan<nint> items) : IEquatable<GroupKey>
    {
        private readonly nint _layout = layout;
        private readonly nint[] _items = items.ToArray();
        private readonly int _hash = Hash(layout, items);

        private static int Hash(nint layout, ReadOnlySpan<nint> items)
        {
            var hash = new HashCode();
            hash.Add(layout);
            foreach (var item in items) hash.Add(item);
            return hash.ToHashCode();
        }

        public bool Equals(GroupKey other) => _layout == other._layout && _items.AsSpan().SequenceEqual(other._items);
        public override bool Equals(object? obj) => obj is GroupKey other && Equals(other);
        public override int GetHashCode() => _hash;
    }

    private static nint Handle(object value) => GCHandle.ToIntPtr(GCHandle.Alloc(value));
    private static T Get<T>(nint handle) where T : class => (T)GCHandle.FromIntPtr(handle).Target!;
    private static void Free(nint handle) => GCHandle.FromIntPtr(handle).Free();
}
