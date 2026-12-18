using System.Runtime.InteropServices;
using Mantis.Rendering;
using static SDL3.SDL;

namespace Mantis.Sdl;

public sealed partial class SdlHost
{
    // One opaque and one blended program per prepared surface. Shadows use the shared depth program.
    // A program stays resident until it goes unused for EvictionFrames, the world format or
    // sample count changes, or the host closes. Brief culling never forces a recompile.
    private const int EvictionFrames = 300;
    private readonly Dictionary<(SurfaceShader Shader, bool Transparent), (nint Handle, long Frame)> _surfacePipelines = [];
    private readonly List<(SurfaceShader, bool)> _staleSurfaces = [];
    private long _surfaceFrame;

    /// <summary>Compiled surface shader programs currently resident.</summary>
    public int SurfacePipelines => _surfacePipelines.Count;

    // Called during uploads, after the frame negotiated its color format and sample count.
    private void KeepSurface(SurfaceShader shader, RenderPass passes)
    {
        if ((passes & RenderPass.Color) != 0) Ensure(false);
        if ((passes & RenderPass.Transparent) != 0) Ensure(true);

        void Ensure(bool transparent)
        {
            var key = (shader, transparent);
            if (_surfacePipelines.TryGetValue(key, out var entry))
            {
                _surfacePipelines[key] = entry with { Frame = _surfaceFrame };
                return;
            }
            var samples = LitSamples switch
            {
                4 => GPUSampleCount.SampleCount4,
                2 => GPUSampleCount.SampleCount2,
                _ => GPUSampleCount.SampleCount1
            };
            _surfacePipelines.Add(key, (CreatePipeline("custom", LitSamplers, samples: samples, transparent: transparent,
                surface: shader), _surfaceFrame));
        }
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
}
