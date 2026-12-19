using System.Runtime.InteropServices;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    // The engine programs a prepared surface can replace. Color and Transparent swap the fragment
    // stage, and the vertex stage too when the surface has a vertex function. Shadow (sun, local
    // lights and camera depth) and Motion exist only for a vertex function, so a moved vertex lands
    // in the same place in every pass. Others keep the shared depth and motion programs.
    // Prepass is the depth program at the lit sample count, for the camera depth that the opaque pass reuses.
    // Accumulate is the vertex function in the accumulation layer, for RenderPass.Accumulate batches.
    private enum SurfaceProgram { Color, Transparent, Shadow, Prepass, Motion, Accumulate }

    // One program per prepared surface, engine program and vertex layout: meshes with SurfaceMaps
    // use the mapped vertex stage, the fragment variant and the cutout depth program.
    // A program stays resident until it goes unused for EvictionFrames, the world format or
    // sample count changes, or the host closes. Brief culling never forces a recompile.
    private const int EvictionFrames = 300;
    private readonly Dictionary<(SurfaceShader Shader, SurfaceProgram Program, bool Mapped), (nint Handle, long Frame)> _surfacePipelines = [];
    private readonly List<(SurfaceShader, SurfaceProgram, bool)> _staleSurfaces = [];
    private long _surfaceFrame;

    /// <summary>Compiled surface shader programs currently resident.</summary>
    public int SurfacePipelines => _surfacePipelines.Count;

    // Called during uploads, after the frame negotiated its color format and sample count.
    // The camera depth prepass draws color batches with the depth program, so a vertex
    // function needs it for color batches too.
    private void KeepSurface(SurfaceShader shader, RenderPass passes, bool mapped)
    {
        if ((passes & RenderPass.Color) != 0) SurfacePipeline(shader, SurfaceProgram.Color, mapped);
        if ((passes & RenderPass.Transparent) != 0) SurfacePipeline(shader, SurfaceProgram.Transparent, mapped);
        if (shader.Vertex != null && (passes & RenderPass.Shadow) != 0)
            SurfacePipeline(shader, SurfaceProgram.Shadow, mapped);
        if (shader.Vertex != null && (passes & RenderPass.Color) != 0)
            SurfacePipeline(shader, SurfaceProgram.Prepass, mapped);
        if (shader.Vertex != null && passes == RenderPass.Accumulate)
            SurfacePipeline(shader, SurfaceProgram.Accumulate, mapped);
    }

    // Return a resident program, creating it on first use, and mark it used this frame.
    private nint SurfacePipeline(SurfaceShader shader, SurfaceProgram program, bool mapped)
    {
        // Single-sampled, the shadow program already matches the camera depth target.
        if (program == SurfaceProgram.Prepass && LitSamples <= 1) program = SurfaceProgram.Shadow;
        var key = (shader, program, mapped);
        if (_surfacePipelines.TryGetValue(key, out var entry))
        {
            if (entry.Frame != _surfaceFrame) _surfacePipelines[key] = entry with { Frame = _surfaceFrame };
            return entry.Handle;
        }
        var vertex = shader.Vertex;
        if (vertex == null && program is SurfaceProgram.Shadow or SurfaceProgram.Prepass or SurfaceProgram.Motion
            or SurfaceProgram.Accumulate)
            throw new InvalidOperationException($"Surface '{shader.Name}' has no vertex function.");
        var samples = LitSamples switch
        {
            4 => GPUSampleCount.SampleCount4,
            2 => GPUSampleCount.SampleCount2,
            _ => GPUSampleCount.SampleCount1
        };
        nint handle;
        try
        {
            handle = program switch
            {
                SurfaceProgram.Shadow => CreatePipeline(mapped ? "cutout" : "shadow", mapped ? 1u : 0u, depthOnly: true,
                    vertexCode: mapped ? vertex!.Cutout : vertex!.Shadow),
                SurfaceProgram.Prepass => CreatePipeline(mapped ? "cutout" : "shadow", mapped ? 1u : 0u, depthOnly: true,
                    samples: samples, vertexCode: mapped ? vertex!.Cutout : vertex!.Shadow),
                SurfaceProgram.Motion => CreateMotionPipeline(mapped, mapped ? vertex!.MappedMotion : vertex!.Motion),
                SurfaceProgram.Accumulate => AccumulatePipeline(vertex!.Accumulate),
                _ => CreatePipeline(mapped ? "mapped" : "custom", mapped ? MappedSamplers : LitSamplers,
                    samples: samples, transparent: program == SurfaceProgram.Transparent, surface: shader,
                    vertexCode: vertex == null ? null : mapped ? vertex.Mapped : vertex.Color)
            };
        }
        catch (InvalidOperationException e) when (vertex != null && !e.Message.StartsWith("Surface shader", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Vertex function of surface '{shader.Name}' failed to load. {e.Message}", e);
        }
        _surfacePipelines.Add(key, (handle, _surfaceFrame));
        return handle;
    }

    // SDL defers destruction until submitted command buffers finish.
    private void EvictSurfaces()
    {
        _surfaceFrame++;
        foreach (var (key, entry) in _surfacePipelines)
            if (_surfaceFrame - entry.Frame > EvictionFrames) _staleSurfaces.Add(key);
        foreach (var key in _staleSurfaces)
        {
            ReleaseGPUGraphicsPipeline(_device, _surfacePipelines[key].Handle);
            _surfacePipelines.Remove(key);
        }
        _staleSurfaces.Clear();
        EvictScreens();
        EvictResolves();
    }

    private void ReleaseSurfaces()
    {
        foreach (var entry in _surfacePipelines.Values) ReleaseGPUGraphicsPipeline(_device, entry.Handle);
        _surfacePipelines.Clear();
    }

    private static void PushSurface(nint commands, ShaderMaterial material)
    {
        var bytes = MemoryMarshal.AsBytes(material.Values);
        PushGPUFragmentUniformData(commands, 1, bytes, (uint)bytes.Length);
    }

    // A vertex function reads the same parameter block from the second vertex uniform slot.
    private static void PushVertexSurface(nint commands, ShaderMaterial material)
    {
        var bytes = MemoryMarshal.AsBytes(material.Values);
        PushGPUVertexUniformData(commands, 1, bytes, (uint)bytes.Length);
    }
}
