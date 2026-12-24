using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    // One program per prepared screen function and output: the screen or an sRGB view
    // texture. Programs unused for EvictionFrames are released, like surface programs.
    private readonly Dictionary<(ScreenShader Shader, bool View), (nint Handle, long Frame)> _screenPipelines = [];
    // The world, the bloom chain and the automatic exposure. A screen function's own textures follow.
    private const uint PostSamplers = 3;
    private readonly List<(ScreenShader, bool)> _staleScreens = [];
    // Eight parameters, then Lens.Time. Reused so a frame allocates nothing.
    private readonly Vector4[] _screenUniforms = new Vector4[ScreenShader.ParameterLimit + 1];

    /// <summary>Compiled screen function programs currently resident.</summary>
    public int ScreenPipelines => _screenPipelines.Count;

    private nint ScreenPipeline(ScreenShader shader, bool view)
    {
        var key = (shader, view);
        if (_screenPipelines.TryGetValue(key, out var entry))
        {
            _screenPipelines[key] = entry with { Frame = _surfaceFrame };
            return entry.Handle;
        }
        nint handle = CreatePipeline("post", PostSamplers + (uint)shader.Textures.Count, post: true, format: view ? SrgbColor : _outputFormat, screen: shader);
        _screenPipelines.Add(key, (handle, _surfaceFrame));
        return handle;
    }

    private void EvictScreens()
    {
        foreach (var (key, entry) in _screenPipelines)
            if (_surfaceFrame - entry.Frame > EvictionFrames) _staleScreens.Add(key);
        foreach (var key in _staleScreens)
        {
            ReleasePipeline(_screenPipelines[key].Handle);
            _screenPipelines.Remove(key);
        }
        _staleScreens.Clear();
    }

    private void ReleaseScreens()
    {
        foreach (var entry in _screenPipelines.Values) ReleasePipeline(entry.Handle);
        _screenPipelines.Clear();
    }

    private void PushScreen(nint commands, ScreenEffect effect, float time)
    {
        effect.Values.CopyTo(_screenUniforms);
        _screenUniforms[ScreenShader.ParameterLimit] = new(time, 0, 0, 0);
        var bytes = MemoryMarshal.AsBytes(_screenUniforms.AsSpan());
        PushGPUFragmentUniformData(commands, 0, bytes, (uint)bytes.Length);
    }

    // A prepared screen function samples the world, the bloom chain and the automatic exposure and reads its own parameter block.
    private nint ScreenFragment(ScreenShader screen)
    {
        byte[] code = System.Text.Encoding.UTF8.GetBytes(screen.Wgsl);
        uint volumes = 0;
        for (int i = 0; i < screen.Textures.Count; i++)
            if (screen.Textures[i].Kind == MaterialTextureKind.Volume) volumes |= 1u << (int)(PostSamplers + i);
        try { return Shader(code, GPUShaderStage.Fragment, PostSamplers + (uint)screen.Textures.Count, 1, volumes: volumes); }
        catch (InvalidOperationException e)
        {
            throw new InvalidOperationException($"Screen shader '{screen.Name}' failed to load. {e.Message}", e);
        }
    }
}
