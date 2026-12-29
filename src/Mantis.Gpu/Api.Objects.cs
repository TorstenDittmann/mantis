using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using N = Mantis.Gpu.Native;

namespace Mantis.Gpu;

public static unsafe partial class Api
{
    private sealed class Device
    {
        public nint Instance, Adapter, Handle, Queue;
        // Render passes that ended, ready for the next ones.
        public readonly Stack<RenderPass> IdlePasses = [];
        public readonly Queue<ulong> WindowSubmissions = new();
        public string Backend = "unknown", Name = "unknown", Description = "";
        public uint UniformAlignment = 256;
        // The submit thread returns chunks to it, so lock it.
        public readonly Stack<UniformChunkBuffer> UniformPool = [];
        // A single spare pair of CPU staging areas. The submit thread can return them.
        public UniformStage? SpareVertex, SpareFragment;
        public Submitter? Submitter;
        public uint StagingChunk = SmallStagingChunk;
        // Upload chunks that are mapped and ready, and those that could not be mapped again. Lock the pool to use either.
        public readonly List<StagingChunkBuffer> StagingPool = [], StagingFailed = [];
        public long StagingBytes;
        public int StagingMapping;
        // Lock it to use it: buffers can be created on loader threads.
        public readonly List<SharedChunk> SharedChunks = [];
        public ulong MaxUniformBinding = 65536;
        public uint MaxTextureSize = 8192;
        public uint Varyings = 16;
        public long MaxStorageBinding = 128 << 20;
        public bool Bc, Astc;
        // Whether the arguments of an indirect draw may name a first instance.
        public bool IndirectFirstInstance;
        public bool EarlyDepth;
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
        // Texture bind groups live until a texture or sampler they name is released, so a frame that binds the same
        // materials as the last one creates none. Lock it to use it: textures can be released on loader threads.
        public readonly Dictionary<GroupKey, nint> TextureGroups = new(GroupComparer.Instance);
        public readonly List<Window> Windows = [];
        // Timestamp queries around render passes, when the adapter offers them. See Api.Timing.cs.
        public bool Timestamps;
        public Timing? Timing;
        // The cache folder for this adapter and the driver it was filled by. See Api.PipelineCache.cs.
        public string AdapterKey = "unknown", DriverStamp = "";
        public PipelineCache? Cache;
        public readonly PipelineCounters Pipelines = new();
        // Pipelines found but not compiled yet. See Api.Prepare.cs.
        public readonly PipelinePlan Plan = new();
        // Threads that compile pipelines while frames continue. See Api.Builder.cs.
        public readonly PipelineBuilder Builder = new();
        // Vertex modules rewritten for compact vertices or indexed instances, by the hash of the original text. Lock it to use it, since builder
        // threads share it.
        public readonly Dictionary<(string Hash, GPUVertexLayout Layout, GPUInstanceLayout Instances), ShaderSource> CompactModules = [];
    }

    // Something bind groups name, with the groups to drop when it goes.
    private abstract class Bindable
    {
        public Device? GroupsOn;
        public List<GroupKey>? Groups;
    }

    private sealed class Texture : Bindable
    {
        public nint Handle, View;
        // Hosts that draw the same images together each hold them.
        public int Holders = 1;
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

    private sealed class Sampler : Bindable
    {
        public nint Handle;
        public bool Filtering;
        public GPUSamplerAddressMode Address;
    }

    private sealed class Buffer : Bindable
    {
        public nint Handle;
        public ulong Size;
        // Where it starts in the chunk it shares with others. See Api.SharedBuffers.cs.
        public ulong Offset;
        public SharedChunk? Shared;
        // Hosts that draw the same geometry together each hold it.
        public int Holders = 1;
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
        // Set instead of Module for a shader that loads its module when a pipeline needs it. See Api.Builder.cs.
        public ShaderSource? Source;
        // The WGSL text of a vertex stage, from which compact layouts are derived.
        public byte[]? Code;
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
        public bool Released;
        // Whether it draws engine vertices, which can be compact.
        public bool DrawsVertices;
        // Whether it draws engine instances, which can be indices.
        public bool DrawsInstances;
    }

    private sealed class Variant
    {
        public nint Handle;
        public nint VertexTextures, FragmentTextures;
        // One-based until first use. A cache hit has no build in this run.
        public int BuildNumber;
    }

    private sealed class Window
    {
        public nint Surface;
        public Func<(uint Width, uint Height)> Size = null!;
        public N.TextureFormat Format;
        /// <summary>The 8-bit format chosen when the window was claimed, and whether the window shows RGBA16F instead.</summary>
        public N.TextureFormat Standard;
        public bool Hdr, Canvas;
        public uint Width, Height;
        public bool Vsync = true;
        /// <summary>The surface's present modes, or empty when unknown, as for a canvas.</summary>
        public N.PresentMode[] PresentModes = [];
        public GPUSwapchainStub Stub;
    }

    // CPU scratch, its GPU buffer and the bind groups over that buffer. Command buffers borrow one at a time.
    private sealed class UniformChunkBuffer(nint buffer, byte[] data)
    {
        public readonly nint Buffer = buffer;
        public readonly byte[] Data = data;
        public readonly Dictionary<GroupKey, nint> Groups = new(GroupComparer.Instance);
    }

    // The binding keeps its largest size for the encoder, even after a smaller push.
    // Only the bytes of the last push can be nonzero within that range.
    internal struct UniformData
    {
        private byte[]? _data;
        private int _length, _written;
        public readonly int Size => (Math.Max(_length, UniformFloor) + 15) & ~15;
        public readonly ReadOnlySpan<byte> Bytes => _data.AsSpan(0, _length);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Push(ReadOnlySpan<byte> data)
        {
            if (_length >= data.Length && data.SequenceEqual(_data.AsSpan(0, data.Length)) &&
                (_written <= data.Length || !_data.AsSpan(data.Length, _written - data.Length).ContainsAnyExcept((byte)0)))
            {
                _written = data.Length;
                return false;
            }
            if (_data == null || _data.Length < data.Length) _data = new byte[Math.Max(data.Length, UniformFloor)];
            data.CopyTo(_data);
            if (_written > data.Length) _data.AsSpan(data.Length, _written - data.Length).Clear();
            _length = Math.Max(_length, data.Length);
            _written = data.Length;
            return true;
        }

        public void Reset() => _length = _written = 0;
    }

    // The last data pushed to a slot, and where the current buffer holds it.
    private struct UniformSlot
    {
        public UniformData Data;
        public int PlacedSize;
        public UniformChunkBuffer? Placed;
        public uint Offset;
        public readonly int Size => Data.Size;
    }

    private sealed class UniformStage
    {
        public readonly UniformSlot[] Slots = new UniformSlot[4];
        public int Version;

        public void Return(ref UniformStage? spare)
        {
            // Keep capacity only. Bindings, versions and lengths belong to the old encoder.
            foreach (ref var slot in Slots.AsSpan())
            {
                slot.Data.Reset();
                slot = new() { Data = slot.Data };
            }
            Version = 0;
            Interlocked.CompareExchange(ref spare, this, null);
        }
    }

    private sealed class CommandBuffer(Device device)
    {
        public GPUTransfers Transfers;
        public bool WindowFrame;
        public readonly Device Device = device;
        public nint Encoder;
        public readonly List<StagingChunkBuffer> Staging = [];
        public readonly UniformStage VertexUniforms = Interlocked.Exchange(ref device.SpareVertex, null) ?? new();
        public readonly UniformStage FragmentUniforms = Interlocked.Exchange(ref device.SpareFragment, null) ?? new();
        public UniformChunkBuffer? Uniforms;
        public int UniformUsed;
        public readonly List<nint> Groups = [];
        public readonly Dictionary<GroupKey, nint> GroupCache = new(GroupComparer.Instance);
        public readonly List<(Window Window, Texture Texture)> Presents = [];
        public readonly List<nint> PresentHandles = [];
        // Full chunks that earlier draws of this command buffer still read.
        public readonly List<UniformChunkBuffer> FilledUniforms = [];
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
        public int VertexVersion = -1, FragmentVersion = -1;
        public uint SampleCount;
        public GPUVertexLayout Layout;
        public GPUInstanceLayout InstanceLayout;
        // What the indices of the next draw name.
        public (nint Handle, Buffer? Buffer) Instances;
        // What the encoder already has bound. Draws of one mesh share its buffers.
        public readonly (nint Handle, ulong Offset)[] BoundVertexBuffers = new (nint, ulong)[8];
        public (nint Handle, ulong Offset, GPUIndexElementSize Size) BoundIndexBuffer;
        // What the next draw reads.
        public readonly (nint Handle, Buffer? Buffer, uint Offset)[] VertexBuffers = new (nint, Buffer?, uint)[8];
        public (nint Handle, Buffer? Buffer, uint Offset, GPUIndexElementSize Size) IndexBuffer;
        public bool BuffersDirty = true, BuffersDirect;
        public GPUIndirectStart BuffersStart;
        // Where the bound buffers start inside their chunks. See Api.SharedBuffers.cs.
        public int BaseVertex;
        public uint BaseIndex, BaseInstance;
        // The bind groups in place, with their dynamic offsets. A stage has at most four uniform slots.
        public readonly (nint Group, uint A, uint B, uint C, uint D)[] BoundGroups = new (nint, uint, uint, uint, uint)[4];

        // As new, for the next pass to use. A frame has dozens, and each would leave its arrays to the collector.
        public void Reset()
        {
            (Commands, Handle, Pipeline, Variant) = (null!, 0, null, null);
            Array.Clear(FragmentTextures);
            Array.Clear(VertexTextures);
            Array.Clear(BoundVertexBuffers);
            Array.Clear(VertexBuffers);
            Array.Clear(BoundGroups);
            (BoundIndexBuffer, IndexBuffer) = (default, default);
            (TexturesDirty, BuffersDirty, BuffersDirect) = (true, true, false);
            (VertexVersion, FragmentVersion) = (-1, -1);
            (SampleCount, Layout, BuffersStart) = (0, default, default);
            (InstanceLayout, Instances) = (default, default);
            (BaseVertex, BaseIndex, BaseInstance) = (0, 0, 0);
        }
    }

    private sealed class CopyPass
    {
        public CommandBuffer Commands = null!;
    }

    // A bind group key: its layout and up to sixteen bound objects.
    private sealed class GroupKey(nint layout, nint[] items)
    {
        public readonly nint Layout = layout;
        public readonly nint[] Items = items;
    }

    // The same key without an array, so finding an existing group allocates nothing.
    private readonly ref struct GroupItems(nint layout, ReadOnlySpan<nint> items)
    {
        public readonly nint Layout = layout;
        public readonly ReadOnlySpan<nint> Items = items;
    }

    private sealed class GroupComparer : IEqualityComparer<GroupKey>, IAlternateEqualityComparer<GroupItems, GroupKey>
    {
        public static readonly GroupComparer Instance = new();

        public bool Equals(GroupKey? a, GroupKey? b) =>
            ReferenceEquals(a, b) || a != null && b != null && a.Layout == b.Layout && a.Items.AsSpan().SequenceEqual(b.Items);
        public bool Equals(GroupItems alternate, GroupKey other) =>
            alternate.Layout == other.Layout && alternate.Items.SequenceEqual(other.Items);
        public int GetHashCode(GroupKey key) => GetHashCode(new GroupItems(key.Layout, key.Items));
        public GroupKey Create(GroupItems alternate) => new(alternate.Layout, alternate.Items.ToArray());

        public int GetHashCode(GroupItems key)
        {
            var hash = new HashCode();
            hash.Add(key.Layout);
            foreach (var item in key.Items) hash.Add(item);
            return hash.ToHashCode();
        }
    }

    private static nint Handle(object value) => GCHandle.ToIntPtr(GCHandle.Alloc(value));
    private static T Get<T>(nint handle) where T : class => (T)GCHandle.FromIntPtr(handle).Target!;
    private static void Free(nint handle) => GCHandle.FromIntPtr(handle).Free();
}
