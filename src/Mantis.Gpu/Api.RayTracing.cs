using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using N = Mantis.Gpu.Native;
using W = Mantis.Gpu.Native.Gpu;

namespace Mantis.Gpu.Native
{
    // Prototype for NEXT-02. Only the patched wgpu-native in tools/ray-query has these functions, see docs/ray-tracing.md.
    public static unsafe partial class Wgpu
    {
        public const FeatureName RayQuery = (FeatureName)0x0003001C;
        internal const SType RayLayout = (SType)0x000F0001, RayEntry = (SType)0x000F0002;

        [StructLayout(LayoutKind.Sequential)]
        internal struct TlasEntry { public ChainedStruct Chain; public nint Tlas; }

        [StructLayout(LayoutKind.Sequential)]
        internal struct BlasBuild { public nint Blas, Vertices, Indices; public ulong Stride; public uint FirstVertex, FirstIndex; }

        [StructLayout(LayoutKind.Sequential)]
        internal struct RayInstance { public nint Blas; public Vector4 X, Y, Z; public uint Custom, Mask; }

        [LibraryImport(Library, EntryPoint = "mantisDeviceCreateBlas")]
        internal static partial nint CreateBlas(nint device, uint vertices, uint indices, byte flags);
        [LibraryImport(Library, EntryPoint = "mantisDeviceCreateTlas")]
        internal static partial nint CreateTlas(nint device, uint instances, byte flags);
        [LibraryImport(Library, EntryPoint = "mantisCommandEncoderBuild")]
        internal static partial void BuildRays(nint encoder, nuint count, BlasBuild* blas, nint tlas, nuint instanceCount, RayInstance* instances);
        [LibraryImport(Library, EntryPoint = "mantisBlasRelease")]
        internal static partial void ReleaseBlas(nint blas);
        [LibraryImport(Library, EntryPoint = "mantisTlasRelease")]
        internal static partial void ReleaseTlas(nint tlas);
    }
}

namespace Mantis.Gpu
{
    /// <summary>What a slot of a ray program holds. Images are rgba16f and written, textures are read without filtering.</summary>
    internal enum GPURaySlot { Read, Write, Scene, Texture, Image }

    /// <summary>Vertices are three floats at the start of each stride. Without indices three of them make a triangle.</summary>
    internal readonly record struct GPURayMesh(nint Blas, nint Vertices, uint Stride, uint FirstVertex = 0, nint Indices = 0, uint FirstIndex = 0);

    public static unsafe partial class Api
    {
        private sealed class RayLayout { public nint Handle; public GPURaySlot[] Slots = []; }
        private sealed class RayPipeline { public nint Handle, Layout; }

        internal const byte RayUpdate = 1, RayCompact = 2, RayFastTrace = 4, RayFastBuild = 8;

        /// <summary>Set before the device opens to ask for ray queries.</summary>
        internal static bool WantGPURays { get; set; } = Environment.GetEnvironmentVariable("MANTIS_RAYS") is { Length: > 0 };

        internal static bool HasGPURays(nint device) => Get<Device>(device).Rays;

        internal static nint CreateGPUBlas(nint device, uint vertices, uint indices, byte flags) => N.Wgpu.CreateBlas(Get<Device>(device).Handle, vertices, indices, flags);
        internal static nint CreateGPUTlas(nint device, uint instances, byte flags) => N.Wgpu.CreateTlas(Get<Device>(device).Handle, instances, flags);
        internal static void ReleaseGPUBlas(nint blas) { if (blas != 0) N.Wgpu.ReleaseBlas(blas); }
        internal static void ReleaseGPUTlas(nint tlas) { if (tlas != 0) N.Wgpu.ReleaseTlas(tlas); }

        /// <summary>Build meshes, then the scene over the instances. Call it outside of passes.</summary>
        internal static void BuildGPURays(nint commandBuffer, ReadOnlySpan<GPURayMesh> meshes, nint tlas, ReadOnlySpan<N.Wgpu.RayInstance> instances)
        {
            var builds = new N.Wgpu.BlasBuild[meshes.Length];
            for (int i = 0; i < builds.Length; i++)
            {
                var mesh = meshes[i];
                builds[i] = new()
                {
                    Blas = mesh.Blas, Vertices = Whole(Get<Buffer>(mesh.Vertices)), Stride = mesh.Stride, FirstVertex = mesh.FirstVertex,
                    Indices = mesh.Indices == 0 ? 0 : Whole(Get<Buffer>(mesh.Indices)), FirstIndex = mesh.FirstIndex
                };
            }
            fixed (N.Wgpu.BlasBuild* build = builds)
            fixed (N.Wgpu.RayInstance* instance = instances)
                N.Wgpu.BuildRays(Get<CommandBuffer>(commandBuffer).Encoder, (nuint)builds.Length, build, tlas, (nuint)instances.Length, instance);
        }

        internal static nint CreateGPURayLayout(nint device, ReadOnlySpan<GPURaySlot> slots, bool fragment)
        {
            var owner = Get<Device>(device);
            var mark = new N.ChainedStruct { SType = N.Wgpu.RayLayout };
            var entries = stackalloc N.BindGroupLayoutEntry[slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                entries[i] = N.BindGroupLayoutEntry.Init;
                entries[i].Binding = (uint)i;
                entries[i].Visibility = fragment ? N.ShaderStage.Fragment : N.ShaderStage.Compute;
                switch (slots[i])
                {
                    case GPURaySlot.Scene: entries[i].NextInChain = &mark; break;
                    case GPURaySlot.Texture:
                        entries[i].Texture = new() { SampleType = N.TextureSampleType.UnfilterableFloat, ViewDimension = N.TextureViewDimension._2D };
                        break;
                    case GPURaySlot.Image:
                        entries[i].StorageTexture = new()
                        {
                            Access = N.StorageTextureAccess.WriteOnly, Format = N.TextureFormat.RGBA16Float, ViewDimension = N.TextureViewDimension._2D
                        };
                        break;
                    default:
                        entries[i].Buffer = new() { Type = slots[i] == GPURaySlot.Read ? N.BufferBindingType.ReadOnlyStorage : N.BufferBindingType.Storage };
                        break;
                }
            }
            var descriptor = N.BindGroupLayoutDescriptor.Init;
            descriptor.EntryCount = (nuint)slots.Length;
            descriptor.Entries = entries;
            nint layout = W.DeviceCreateBindGroupLayout(owner.Handle, &descriptor);
            // Lit programs that trace read this group after their own four.
            if (fragment) owner.RayLayout = layout;
            return layout == 0 ? 0 : Handle(new RayLayout { Handle = layout, Slots = slots.ToArray() });
        }

        internal static nint CreateGPURayPipeline(nint device, nint rayLayout, string wgsl, string entrypoint)
        {
            var owner = Get<Device>(device);
            nint group = Get<RayLayout>(rayLayout).Handle, module;
            var code = Encoding.UTF8.GetBytes(wgsl);
            fixed (byte* text = code)
            {
                var source = new N.ShaderSourceWGSL { Chain = new() { SType = N.SType.ShaderSourceWGSL }, Code = W.Text(text, code.Length) };
                var descriptor = N.ShaderModuleDescriptor.Init;
                descriptor.NextInChain = &source.Chain;
                module = PopScopes(owner, PushScopes(owner) ? W.DeviceCreateShaderModule(owner.Handle, &descriptor) : 0, W.ShaderModuleRelease);
            }
            if (module == 0) return 0;
            var layoutDescriptor = N.PipelineLayoutDescriptor.Init;
            layoutDescriptor.BindGroupLayoutCount = 1;
            layoutDescriptor.BindGroupLayouts = &group;
            nint layout = W.DeviceCreatePipelineLayout(owner.Handle, &layoutDescriptor), pipeline;
            var entry = Encoding.UTF8.GetBytes(entrypoint);
            fixed (byte* name = entry)
            {
                var descriptor = N.ComputePipelineDescriptor.Init;
                descriptor.Layout = layout;
                descriptor.Compute.Module = module;
                descriptor.Compute.EntryPoint = W.Text(name, entry.Length);
                pipeline = PopScopes(owner, PushScopes(owner) ? W.DeviceCreateComputePipeline(owner.Handle, &descriptor) : 0, W.ComputePipelineRelease);
            }
            W.ShaderModuleRelease(module);
            return pipeline == 0 ? 0 : Handle(new RayPipeline { Handle = pipeline, Layout = layout });
        }

        /// <summary>The group lives until the command buffer ends. A scene slot takes the structure, others take handles.</summary>
        internal static nint GPURayGroup(nint commandBuffer, nint rayLayout, ReadOnlySpan<nint> resources)
        {
            var commands = Get<CommandBuffer>(commandBuffer);
            var layout = Get<RayLayout>(rayLayout);
            if (resources.Length != layout.Slots.Length) throw new ArgumentException("Wrong number of ray resources.");
            var scene = new N.Wgpu.TlasEntry { Chain = new() { SType = N.Wgpu.RayEntry } };
            var entries = stackalloc N.BindGroupEntry[resources.Length];
            for (int i = 0; i < resources.Length; i++)
            {
                entries[i] = N.BindGroupEntry.Init;
                entries[i].Binding = (uint)i;
                switch (layout.Slots[i])
                {
                    case GPURaySlot.Scene:
                        scene.Tlas = resources[i];
                        entries[i].NextInChain = &scene.Chain;
                        break;
                    case GPURaySlot.Texture or GPURaySlot.Image: entries[i].TextureView = Get<Texture>(resources[i]).View; break;
                    default: entries[i].Buffer = Whole(Get<Buffer>(resources[i])); break;
                }
            }
            var descriptor = N.BindGroupDescriptor.Init;
            descriptor.Layout = layout.Handle;
            descriptor.EntryCount = (nuint)resources.Length;
            descriptor.Entries = entries;
            nint group = W.DeviceCreateBindGroup(commands.Device.Handle, &descriptor);
            commands.Groups.Add(group);
            return group;
        }

        internal static void DispatchGPURays(nint computePass, nint pipeline, nint group, uint x, uint y)
        {
            var pass = Get<ComputePass>(computePass);
            W.ComputePassEncoderSetPipeline(pass.Handle, Get<RayPipeline>(pipeline).Handle);
            W.ComputePassEncoderSetBindGroup(pass.Handle, 0, group);
            W.ComputePassEncoderDispatchWorkgroups(pass.Handle, x, y, 1);
        }

        /// <summary>The group that lit programs of this command buffer trace with.</summary>
        internal static void SetGPURayGroup(nint commandBuffer, nint group) => Get<CommandBuffer>(commandBuffer).RayGroup = group;
    }
}
