using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

// Passes ask for a program when they first need it and give it back when the world's format, the sample count or the
// scene changes. Compiling is the expensive part, so a program that was given back stays here and the next request for
// the same one returns it: an unlit menu between two lit frames, or a second of clear weather, costs no compile.
public partial class GpuHost
{
    // Everything that makes two programs different. Shader is the project's surface, screen or resolve shader.
    private readonly record struct ProgramKey(string Program, GPUSampleCount Samples = GPUSampleCount.SampleCount1,
        GPUTextureFormat Format = default, object? Shader = null, string? VertexCode = null, bool Transparent = false,
        GPUCullMode Cull = GPUCullMode.None, MaterialState? Material = null, bool DepthOnly = false, bool Overdraw = false,
        uint Samplers = 0, bool Post = false, bool Fog = false, bool Camera = true);

    private sealed class PooledProgram
    {
        public ProgramKey Key;
        public nint Handle;
        public int Owners;
        public long IdleSince;
    }

    // Enough for the programs of several large scenes. Hot reloads replace shaders, so idle programs need a limit.
    private const int IdlePrograms = 512;
    private readonly Dictionary<ProgramKey, PooledProgram> _programs = [];
    private readonly Dictionary<nint, PooledProgram> _pooled = [];
    private int _idlePrograms;
    private long _programClock;

    // The program for this key, compiled only if the host does not hold it. ReleasePipeline gives it back.
    private nint Pooled(in ProgramKey key, Func<nint> create)
    {
        if (!_programs.TryGetValue(key, out var program))
        {
            program = new() { Key = key, Handle = create() };
            _programs.Add(key, program);
            _pooled.Add(program.Handle, program);
        }
        else if (program.Owners == 0) _idlePrograms--;
        program.Owners++;
        return program.Handle;
    }

    // Give a program back, and any specialized copies of it.
    private void ReleasePipeline(nint pipeline)
    {
        if (!_pooled.TryGetValue(pipeline, out var program))
        {
            DestroyPipeline(pipeline);
            return;
        }
        if (--program.Owners > 0) return;
        program.IdleSince = ++_programClock;
        if (++_idlePrograms <= IdlePrograms) return;
        PooledProgram oldest = program;
        foreach (var candidate in _programs.Values)
            if (candidate.Owners == 0 && candidate.IdleSince < oldest.IdleSince) oldest = candidate;
        _programs.Remove(oldest.Key);
        _pooled.Remove(oldest.Handle);
        _idlePrograms--;
        DestroyPipeline(oldest.Handle);
    }

    private void ReleasePrograms()
    {
        foreach (var program in _programs.Values) DestroyPipeline(program.Handle);
        _programs.Clear();
        _pooled.Clear();
        _idlePrograms = 0;
    }

    // Names say what a report's reader needs to tell programs apart: the sample count and format only when unusual.
    private static string ProgramName(string program, string? shader, GPUSampleCount samples, GPUTextureFormat? format,
        bool transparent = false, GPUCullMode cull = GPUCullMode.None, string? features = null)
    {
        var parts = new List<string>();
        if (transparent) parts.Add("transparent");
        if (cull != GPUCullMode.None) parts.Add(cull == GPUCullMode.Back ? "back faces culled" : "front faces culled");
        if (samples != GPUSampleCount.SampleCount1) parts.Add(samples == GPUSampleCount.SampleCount4 ? "4x" : "2x");
        if (format is { } color) parts.Add(color switch
        {
            FloatColor => "rgba16f",
            Rgba => "rgba8",
            _ => color.ToString()
        });
        if (features != null) parts.Add(features);
        string name = shader == null ? program : $"{shader} / {program}";
        return parts.Count == 0 ? name : $"{name} ({string.Join(", ", parts)})";
    }
}
