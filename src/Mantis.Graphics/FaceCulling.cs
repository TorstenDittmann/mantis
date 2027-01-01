using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

// Single-sided SurfaceMaps materials discard back faces in the fragment shader, because one draw can mix
// mirrored and unmirrored instances. Those fragments still run, and on tile-based GPUs a program that can
// discard also loses hidden surface removal. When every instance of a batch has the same winding, the
// rasterizer culls the faces the shader would discard: back faces for unmirrored instances and front faces
// for mirrored ones, since the mapped programs read counterclockwise as front. The shader test then never
// fails, so the image is the same. Mixed batches and double-sided materials keep the unculled program.
// Surface shader programs are not culled yet.
public partial class GpuHost
{
    private static readonly bool CullFaces = Environment.GetEnvironmentVariable("MANTIS_CULL_FACES") != "0";

    // Culled variants of the mapped programs, indexed by cull mode. Slot 0 stays empty, because the
    // unculled program is the field the variants belong to, with the same lifetime.
    private readonly nint[] _mappedCulled = new nint[3], _mappedAlphaCulled = new nint[3],
        _cutoutCulled = new nint[3], _prepassCutoutCulled = new nint[3],
        _shadowCulled = new nint[3], _prepassCulled = new nint[3];

    private static GPUCullMode FacesOf(in Batch batch, SurfaceMaps maps) =>
        !CullFaces || maps.DoubleSided ? GPUCullMode.None : InstanceBlocks.Of(batch).Orientation switch
        {
            > 0 => GPUCullMode.Back,
            < 0 => GPUCullMode.Front,
            _ => GPUCullMode.None
        };

    // For depth and motion only coverage matters. When the rasterizer handles winding,
    // an opaque mapped mesh needs neither the base texture nor the second UV stream.
    private static bool PlainCoverage(Mesh mesh, SurfaceMaps maps, GPUCullMode cull) =>
        mesh.Shading == null && mesh.Impostor == null && maps.Alpha == AlphaMode.Opaque
        && (maps.DoubleSided || cull != GPUCullMode.None);

    private nint MappedProgram(RenderPass required, bool camera, in Batch batch, out SurfaceMaps? maps)
    {
        var material = batch.Mesh.Maps!;
        var cull = FacesOf(batch, material);
        if (required == RenderPass.Shadow && PlainCoverage(batch.Mesh, material, cull))
        {
            maps = null;
            if (cull == GPUCullMode.None) return camera ? _prepassPipeline : _shadowPipeline;
            ref nint depth = ref (camera ? _prepassCulled : _shadowCulled)[(int)cull];
            if (depth == 0) depth = CreatePipeline("shadow", 0, depthOnly: true, camera: camera,
                samples: camera ? LitSampleCount : GPUSampleCount.SampleCount1, cull: cull);
            return depth;
        }
        maps = material;
        var (variants, unculled) = required switch
        {
            RenderPass.Shadow => camera ? (_prepassCutoutCulled, _prepassCutoutPipeline) : (_cutoutCulled, _cutoutPipeline),
            RenderPass.Transparent => (_mappedAlphaCulled, _mappedAlphaPipeline),
            _ => (_mappedCulled, _mappedPipeline)
        };
        if (cull == GPUCullMode.None || unculled == 0) return unculled;
        ref nint handle = ref variants[(int)cull];
        if (handle == 0)
            handle = required == RenderPass.Shadow
                ? CreatePipeline("cutout", 1, depthOnly: true, camera: camera,
                    samples: camera ? LitSampleCount : GPUSampleCount.SampleCount1, cull: cull)
                : CreatePipeline("mapped", MappedSamplers, samples: LitSampleCount,
                    transparent: required == RenderPass.Transparent, cull: cull);
        return handle;
    }

    private void ReleaseCulled(nint[] variants)
    {
        for (int i = 0; i < variants.Length; i++)
        {
            if (variants[i] != 0) ReleasePipeline(variants[i]);
            variants[i] = 0;
        }
    }
}
