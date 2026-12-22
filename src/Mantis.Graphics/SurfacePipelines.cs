using System.Numerics;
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
    // sample count changes, or the host closes. Brief culling never forces a recompile, and the pool keeps
    // evicted programs for when they are drawn again.
    private const int EvictionFrames = 300;
    // The material state and cull mode are part of the key for the color, transparent and prepass programs.
    private readonly Dictionary<(SurfaceShader Shader, SurfaceProgram Program, bool Mapped, MaterialState State, GPUCullMode Cull),
        (nint Handle, long Frame)> _surfacePipelines = [];
    private readonly List<(SurfaceShader, SurfaceProgram, bool, MaterialState, GPUCullMode)> _staleSurfaces = [];
    private long _surfaceFrame;

    /// <summary>Surface shader programs recent frames drew with.</summary>
    public int SurfacePipelines => _surfacePipelines.Count;

    // Called during uploads, after the frame negotiated its color format and sample count.
    // The camera depth prepass draws color batches with the depth program, so a vertex
    // function needs it for color batches too.
    private void KeepSurface(SurfaceShader shader, RenderPass passes, bool mapped, MaterialState state, GPUCullMode cull)
    {
        if ((passes & RenderPass.Color) != 0) SurfacePipeline(shader, SurfaceProgram.Color, mapped, state, cull);
        if ((passes & RenderPass.Transparent) != 0) SurfacePipeline(shader, SurfaceProgram.Transparent, mapped, state, cull);
        if (shader.Vertex != null && (passes & RenderPass.Shadow) != 0)
            SurfacePipeline(shader, SurfaceProgram.Shadow, mapped);
        if (OwnPrepass(shader, state, cull) && (passes & RenderPass.Color) != 0 && state.WritesDepth(RenderPass.Color))
            SurfacePipeline(shader, SurfaceProgram.Prepass, mapped, state, cull);
        if (shader.Vertex != null && passes == RenderPass.Accumulate)
            SurfacePipeline(shader, SurfaceProgram.Accumulate, mapped);
    }

    // A shaded batch draws the camera depth prepass with its own program when a vertex function moves
    // it or its material culls faces. Otherwise the shared depth program draws it.
    private static bool OwnPrepass(SurfaceShader shader, MaterialState state, GPUCullMode cull) =>
        shader.Vertex != null || cull != GPUCullMode.None;

    // The faces a material skips for a batch. Mirrored instances swap them. A batch that mixes both
    // windings cannot cull in the rasterizer, so it draws both faces.
    private static GPUCullMode MaterialFaces(in Batch batch, MaterialState state)
    {
        if (state.Cull == MaterialCull.None) return GPUCullMode.None;
        int orientation = InstanceBlocks.Of(batch).Orientation;
        if (orientation == 0) return GPUCullMode.None;
        bool back = state.Cull == MaterialCull.Back ^ orientation < 0;
        return back ? GPUCullMode.Back : GPUCullMode.Front;
    }

    // Return a resident program, creating it on first use, and mark it used this frame.
    private nint SurfacePipeline(SurfaceShader shader, SurfaceProgram program, bool mapped,
        MaterialState state = default, GPUCullMode cull = GPUCullMode.None)
    {
        // Single-sampled, the shadow program already matches the camera depth target.
        if (program == SurfaceProgram.Prepass && LitSamples <= 1) program = SurfaceProgram.Shadow;
        // Only the fields that change a pipeline belong to the key. Shadows and motion keep the shared state.
        state = program is SurfaceProgram.Color or SurfaceProgram.Transparent
            ? state with { Fog = true, Order = 0, Cull = MaterialCull.None } : default;
        if (program is SurfaceProgram.Motion or SurfaceProgram.Accumulate) cull = GPUCullMode.None;
        var key = (shader, program, mapped, state, cull);
        if (_surfacePipelines.TryGetValue(key, out var entry))
        {
            if (entry.Frame != _surfaceFrame) _surfacePipelines[key] = entry with { Frame = _surfaceFrame };
            return entry.Handle;
        }
        var vertex = shader.Vertex;
        if (vertex == null && (program is SurfaceProgram.Motion or SurfaceProgram.Accumulate
            || program is SurfaceProgram.Shadow or SurfaceProgram.Prepass && cull == GPUCullMode.None))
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
                    vertexCode: mapped ? vertex?.Cutout : vertex?.Shadow, cull: cull),
                SurfaceProgram.Prepass => CreatePipeline(mapped ? "cutout" : "shadow", mapped ? 1u : 0u, depthOnly: true,
                    samples: samples, vertexCode: mapped ? vertex?.Cutout : vertex?.Shadow, cull: cull),
                SurfaceProgram.Motion => CreateMotionPipeline(mapped, mapped ? vertex!.MappedMotion : vertex!.Motion, shader.Name),
                SurfaceProgram.Accumulate => AccumulatePipeline(vertex!.Accumulate, shader.Name),
                _ => CreatePipeline(mapped ? "mapped" : "custom", SurfaceSamplers,
                    samples: samples, transparent: program == SurfaceProgram.Transparent, surface: shader,
                    vertexCode: vertex == null ? null : mapped ? vertex.Mapped : vertex.Color, cull: cull,
                    material: state.IsPassDefault ? null : state)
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
            ReleasePipeline(_surfacePipelines[key].Handle);
            _surfacePipelines.Remove(key);
        }
        _staleSurfaces.Clear();
        EvictScreens();
        EvictResolves();
    }

    private void ReleaseSurfaces()
    {
        foreach (var entry in _surfacePipelines.Values) ReleasePipeline(entry.Handle);
        _surfacePipelines.Clear();
    }

    // Every surface program samples 16 slots. Unmapped: the lit nine, the opaque copy, four material
    // textures and two global textures. Mapped: the mapped fourteen and the two global textures.
    private const uint SurfaceSamplers = 16;

    // The SurfaceParameters block: four parameters, the scene input flags and sixteen global values.
    private readonly Vector4[] _surfaceBlock = new Vector4[SurfaceShader.ParameterLimit + 1 + MaterialGlobals.ValueLimit];
    // Which scene inputs the current pass provides, and the scene's globals.
    private Vector4 _surfaceInputs;
    private MaterialGlobals? _globals;

    private ReadOnlySpan<byte> SurfaceBlock(ShaderMaterial material)
    {
        material.Values.CopyTo(_surfaceBlock);
        _surfaceBlock[SurfaceShader.ParameterLimit] = _surfaceInputs;
        if (_globals != null) _globals.Values.CopyTo(_surfaceBlock.AsSpan(SurfaceShader.ParameterLimit + 1));
        else Array.Clear(_surfaceBlock, SurfaceShader.ParameterLimit + 1, MaterialGlobals.ValueLimit);
        return MemoryMarshal.AsBytes(_surfaceBlock.AsSpan());
    }

    private void PushSurface(nint commands, ShaderMaterial material)
    {
        var bytes = SurfaceBlock(material);
        PushGPUFragmentUniformData(commands, 1, bytes, (uint)bytes.Length);
    }

    // The vertex stage of a prepared vertex function: the pass's block, the parameters and, if it reads them, the wind and textures.
    private nint VertexFunction(string code, bool dissolve = false) => Shader(
        System.Text.Encoding.UTF8.GetBytes(dissolve ? DissolveVertex(code) : code), GPUShaderStage.Vertex,
        SurfaceVertex.SamplesTextures(code) ? VertexSamplers : 0, SurfaceVertex.UsesWind(code) ? 3u : 2u);

    // A vertex function reads the same parameter block from the second vertex uniform slot.
    private void PushVertexSurface(nint commands, ShaderMaterial material)
    {
        var bytes = SurfaceBlock(material);
        PushGPUVertexUniformData(commands, 1, bytes, (uint)bytes.Length);
    }
}
