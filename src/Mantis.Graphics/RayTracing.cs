using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Mantis.Gpu;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

// Prototype for NEXT-02: ray queries for the sun's shadows, reflections and live light. It runs only with MANTIS_RAYS
// and the patched wgpu-native that MANTIS_WGPU names. See docs/ray-tracing.md. Lit programs change as their text loads,
// so neither lit.frag nor prepared surfaces have a copy for it.
public partial class GpuHost
{
    // shadows, reflections, bounce. "raw" leaves out the noise filter, "nomaps" the shadow maps that nothing else then
    // reads, "sharp" traces the middle of the sun and "still" repeats one noise pattern. "rebuild" builds every mesh and "replace" the object structure again in each frame, to time them.
    // "reference" takes 64 rays for each pixel, to judge the noise filter.
    private static readonly HashSet<string> RayWishes =
        [.. (Environment.GetEnvironmentVariable("MANTIS_RAYS") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)];

    [StructLayout(LayoutKind.Sequential)]
    private struct RayFrame
    {
        public Matrix4x4 Inverse, Before;
        // The direction to the sun and the tangent of its radius, its light, the eye and a frame number.
        public Vector4 Sun, Light, Eye;
        // Width, height, whether shadows and reflections are traced.
        public Vector4 Size;
        public Vector4 Forward, ForwardBefore;
        // Whether the running mean holds anything.
        public Vector4 Mean;
    }

    private bool RayShadows => RayWishes.Contains("shadows") && HasGPURays(_device);
    private bool RayReflections => RayWishes.Contains("reflections") && HasGPURays(_device);
    private bool RaysOn => RayShadows || RayReflections;
    private bool RaySkipsMaps => RayShadows && RayWishes.Contains("nomaps");

    private RayWorld? _rayWorld, _rayLight;
    private LightScene? _rayScene;
    private readonly List<LightScene.Entry> _rayEntries = [];
    private readonly List<RayWorld.Skin> _raySkins = [];
    private nint _rayLightLayout, _rayLitLayout, _rayScreenLayout, _rayTrace, _rayMean, _rayFrame, _rayTriangles, _rayObjects, _rayRaw;
    private readonly nint[] _rayFilters = new nint[3];
    private readonly nint[] _rayMeans = new nint[2], _rayFiltered = new nint[2];
    private int _rayTriangleBytes, _rayObjectBytes, _rayRevision = -1, _rayTurn;
    private (int Width, int Height) _rayShape;
    private bool _rayMeanValid;
    private Matrix4x4 _rayCameraBefore;
    private Vector4 _rayForwardBefore;

    /// <summary>Objects and triangles that rays meet, and the triangles whose structures the last frame built.</summary>
    public (int Objects, int Triangles, int Built) RayGeometry =>
        _rayScene == null ? default : (_rayScene.ObjectCount, _rayScene.TriangleCount, _rayWorld!.Built);
    /// <summary>CPU milliseconds of the last frame for collecting the scene and recording its builds.</summary>
    public double RayUpdateMs { get; private set; }

    // Milliseconds of the last frame that live light took to follow its scene, with either tracer.
    private double _raySceneMs;
    private static readonly string? RayLog = Environment.GetEnvironmentVariable("MANTIS_RAYS_LOG");
    private int _rayLogged;

    // One line for each frame, for the timings in docs/ray-tracing.md. It works without MANTIS_RAYS too.
    private void LogRays(FrameTimings t)
    {
        if (RayLog == null) return;
        var g = RayGeometry;
        double Stage(int slot) => _gpuStagesReady && slot < _gpuStageMs.Length ? _gpuStageMs[slot] : 0;
        if (_rayLogged++ == 0)
            File.AppendAllText(RayLog, "frame,objects,triangles,built,refitted,lightBuilt,updateMs,lightSceneMs,submitMs,waitMs,gpuStages\n");
        File.AppendAllText(RayLog, string.Create(System.Globalization.CultureInfo.InvariantCulture,
            $"{_rayLogged},{g.Objects},{g.Triangles},{g.Built},{_rayWorld?.Refitted ?? 0},{_rayLight?.Built ?? 0},{RayUpdateMs:0.000},{_raySceneMs:0.000},{t.SubmissionMs:0.000},{t.WaitMs:0.000},")
            + string.Join(' ', Enumerable.Range(0, _gpuStageMs.Length).Select(i => Stage(i).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture))) + "\n");
    }

    // Live light then traces its own box of the scene with ray queries.
    private void PrepareRayLight()
    {
        if (_rayLight != null || !RayWishes.Contains("bounce") || !HasGPURays(_device)) return;
        _rayLight = new(_device);
        Console.Error.WriteLine("Live light traces with ray queries.");
        _liveScene = new() { Hardware = true };
        _rayLightLayout = Require(CreateGPURayLayout(_device, [GPURaySlot.Read, GPURaySlot.Read, GPURaySlot.Scene, GPURaySlot.Read,
            GPURaySlot.Read, GPURaySlot.Write, GPURaySlot.Write, GPURaySlot.Write], fragment: false));
    }

    private nint RayLightKernel(string name)
    {
        string text = ShaderText("livelight.comp");
        int start = text.IndexOf("// The nearest hit before the limit", StringComparison.Ordinal);
        int end = text.IndexOf("fn skyTexel(", StringComparison.Ordinal);
        text = "enable wgpu_ray_query;\n" + text[..start] + """
            fn find(origin: vec3f, direction: vec3f, limit: f32, quick: bool) -> Hit {
                var hit = Hit(limit, 0xffffffffu, 0u);
                if (frame.objects == 0u) { return hit; }
                var query: ray_query;
                rayQueryInitialize(&query, rtScene, RayDesc(select(RAY_FLAG_FORCE_OPAQUE, RAY_FLAG_FORCE_OPAQUE | RAY_FLAG_TERMINATE_ON_FIRST_HIT, quick),
                    0xffu, 1e-5, limit, origin, direction));
                rayQueryProceed(&query);
                let found = rayQueryGetCommittedIntersection(&query);
                if (found.kind != RAY_QUERY_INTERSECTION_NONE) {
                    hit = Hit(found.t, found.instance_custom_data + found.primitive_index, found.instance_index);
                }
                return hit;
            }

            """ + text[end..];
        text = text.Replace("var<storage, read> nodes: array<vec4u>;", "var rtScene: acceleration_structure;");
        return Require(CreateGPURayPipeline(_device, _rayLightLayout, text, name));
    }

    // Lit programs ask the traced image and scene first. Every one holds the functions under the names that naga gave them.
    private byte[] RayShader(byte[] code)
    {
        if (!RaysOn) return code;
        string text = Encoding.UTF8.GetString(code);
        var cascades = Regex.Match(text, @"fn (cascadedVisibility\w*)\([^)]*\) -> f32 \{");
        if (!cascades.Success) return code;
        if (_rayLitLayout == 0)
            _rayLitLayout = Require(CreateGPURayLayout(_device, [GPURaySlot.Read, GPURaySlot.Scene, GPURaySlot.Read, GPURaySlot.Read, GPURaySlot.Texture], fragment: true));
        text = text.Insert(cascades.Index + cascades.Length,
            "\n    if (rtFrame.size.z > 0.5) { return textureLoad(rtShadow, vec2i(gl_FragCoord_1.xy), 0).x; }\n");
        var contact = Regex.Match(text, @"fn (contactShadow\w*)\([^)]*\) -> f32 \{");
        if (contact.Success) text = text.Insert(contact.Index + contact.Length, "\n    if (rtFrame.size.z > 0.5) { return 1.0; }\n");
        var mirror = Regex.Match(text, @"fn (screenReflection\w*)\((\w+): ptr<function, vec3<f32>>, (\w+): ptr<function, vec3<f32>>, (\w+): ptr<function, f32>\) -> vec4<f32> \{");
        string traced = ShaderText("raylit");
        if (RayWishes.Contains("reference")) traced = traced.Replace("rtRays = 1", "rtRays = 64");
        if (RayWishes.Contains("nohistory")) traced = traced.Replace("history.z > 0.5", "false");
        // The generated names differ from program to program.
        foreach (var name in (ReadOnlySpan<string>)["environmentFace", "layerDiffuse", "bakedIrradiance"])
        {
            var found = Regex.Match(text, $@"fn ({name}\w*)\(");
            if (!found.Success) mirror = Match.Empty;
            traced = traced.Replace(name + "(", found.Groups[1].Value + "(");
        }
        if (!mirror.Success && text.Contains("fn screenReflection")) throw new InvalidOperationException("A lit program has no place for traced reflections.");
        if (mirror.Success)
            text = text.Insert(mirror.Index + mirror.Length, $"\n    if (rtFrame.size.w > 0.5) {{ return rtReflection(*{mirror.Groups[2]}, *{mirror.Groups[3]}, *{mirror.Groups[4]}); }}\n") + traced;
        text = "enable wgpu_ray_query;\n" + text + ShaderText("rayscene").Replace("GROUP", "4");
        return Encoding.UTF8.GetBytes(text);
    }

    // After the uploads and before any pass that traces.
    private void UpdateRays(nint commands, Scene scene)
    {
        if (!RaysOn || !scene.Lighting.HasValue || _preparing) return;
        long start = System.Diagnostics.Stopwatch.GetTimestamp();
        _rayWorld ??= new(_device);
        _rayScene ??= new() { Hardware = true };
        _rayEntries.Clear();
        foreach (ref readonly var batch in CollectionsMarshal.AsSpan(scene.Batches))
            if (batch.Resident is not { Finest: false }) _rayEntries.Add(new(batch));
        var all = new Vector3(1e6f);
        _rayScene.Update(CollectionsMarshal.AsSpan(_rayEntries), scene.Texture, -all, all);
        if (_rayRevision != _rayScene.Revision)
        {
            var copy = Require(BeginGPUCopyPass(commands));
            Fill(copy, ref _rayTriangles, ref _rayTriangleBytes, MemoryMarshal.AsBytes(_rayScene.Triangles.AsSpan(0, _rayScene.TriangleCount)), _rayWorld, _rayScene);
            Fill(copy, ref _rayObjects, ref _rayObjectBytes, MemoryMarshal.AsBytes(_rayScene.Objects.AsSpan(0, _rayScene.ObjectCount)), null, null);
            EndGPUCopyPass(copy);
            _rayRevision = _rayScene.Revision;
        }
        _raySkins.Clear();
        foreach (ref readonly var batch in CollectionsMarshal.AsSpan(scene.Batches))
            if (batch.Mesh.Skin is { } skin && (batch.Passes & RenderPass.Both) == RenderPass.Both && _skins.TryGetValue(skin, out var pose) && pose.Revision != 0)
                foreach (ref readonly var instance in batch.Instances.AsSpan())
                    // Its place may change without its pose, so it always counts as moved.
                    _raySkins.Add(new(batch.Mesh, instance.Model, pose.Output, true));
        _rayWorld.Update(commands, _rayScene, CollectionsMarshal.AsSpan(_raySkins), RayWishes.Contains("rebuild"), RayWishes.Contains("replace"));
        RayUpdateMs = System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    }

    private (int Layout, int Count) _rayUploaded;

    // Triangles only ever join at the end, so a moving object uploads none again.
    private void Fill(nint copy, ref nint buffer, ref int size, ReadOnlySpan<byte> data, RayWorld? world, LightScene? scene)
    {
        bool grew = false;
        if (size < data.Length || buffer == 0)
        {
            ReleaseGPUBuffer(_device, buffer);
            size = Math.Max(256, data.Length + data.Length / 2) & ~15;
            buffer = Require(CreateGPUBuffer(_device, new GPUBufferCreateInfo { Size = (uint)size, Usage = GPUBufferUsageFlags.Storage }));
            grew = true;
        }
        int from = 0;
        if (scene != null)
        {
            if (!grew && _rayUploaded.Layout == scene.Layout) from = _rayUploaded.Count * 48;
            _rayUploaded = (scene.Layout, scene.TriangleCount);
        }
        if (from < data.Length)
            data[from..].CopyTo(StageGPUBuffer(copy, new GPUBufferRegion { Buffer = buffer, Offset = (uint)from, Size = (uint)(data.Length - from) }));
    }

    private void TraceRays(nint commands, Scene scene)
    {
        if (!RaysOn || _preparing || _rayWorld == null) return;
        if (_rayShape != (RenderWidth, RenderHeight))
        {
            ReleaseRayImages();
            _rayShape = (RenderWidth, RenderHeight);
            _rayRaw = Image();
            for (int i = 0; i < 2; i++) (_rayMeans[i], _rayFiltered[i]) = (Image(), Image());
            _rayMeanValid = false;
        }
        nint Image() => Target(RenderWidth, RenderHeight, FloatColor, GPUTextureUsageFlags.Sampler | GPUTextureUsageFlags.Storage);
        if (_rayFrame == 0)
            _rayFrame = Require(CreateGPUBuffer(_device, new GPUBufferCreateInfo { Size = (uint)Marshal.SizeOf<RayFrame>(), Usage = GPUBufferUsageFlags.Storage }));
        var lighting = scene.Lighting!.Value;
        var sun = new Vector3(lighting.SunExposure.X, lighting.SunExposure.Y, lighting.SunExposure.Z);
        bool shadows = RayShadows && sun != Vector3.Zero && _cascades.Count > 0 && _sceneDepth != 0;
        Matrix4x4.Invert(scene.ViewProjection, out var inverse);
        // Depth along the view, from the clip w of a point.
        var m = scene.ViewProjection;
        var forward = new Vector4(m.M14, m.M24, m.M34, m.M44);
        if (!RayWishes.Contains("still")) _rayTurn++;
        var frame = new RayFrame
        {
            Inverse = inverse, Before = _rayCameraBefore, Sun = new(shadows ? Vector3.Normalize(sun) : default, RayWishes.Contains("sharp") ? 0 : .00465f),
            Light = new(shadows ? scene.SunLight : sun == default ? default : scene.SunLight, 0), Eye = lighting.EyeTime with { W = _rayTurn & 1023 },
            Size = new(RenderWidth, RenderHeight, shadows ? 1 : 0, RayReflections ? 1 : 0),
            Forward = forward, ForwardBefore = _rayForwardBefore, Mean = new(_rayMeanValid && !HeldFrame ? 1 : 0, 0, 0, 0)
        };
        var copy = Require(BeginGPUCopyPass(commands));
        MemoryMarshal.AsBytes(new ReadOnlySpan<RayFrame>(in frame)).CopyTo(StageGPUBuffer(copy, new GPUBufferRegion { Buffer = _rayFrame, Size = (uint)Marshal.SizeOf<RayFrame>() }));
        EndGPUCopyPass(copy);
        nint result = _rayRaw;
        if (shadows)
        {
            if (_rayScreenLayout == 0)
            {
                _rayScreenLayout = Require(CreateGPURayLayout(_device, [GPURaySlot.Read, GPURaySlot.Scene, GPURaySlot.Texture, GPURaySlot.Texture,
                    GPURaySlot.Texture, GPURaySlot.Image], fragment: false));
                string text = ShaderText("rayshadow.comp");
                if (RayWishes.Contains("reference")) text = text.Replace("RAYS = 1", "RAYS = 64");
                _rayTrace = Require(CreateGPURayPipeline(_device, _rayScreenLayout, text, "trace"));
                _rayMean = Require(CreateGPURayPipeline(_device, _rayScreenLayout, text, "mean"));
                for (int i = 0; i < 3; i++) _rayFilters[i] = Require(CreateGPURayPipeline(_device, _rayScreenLayout, text.Replace("STEP = 1", $"STEP = {1 << i}"), "smooth_"));
            }
            uint x = ((uint)RenderWidth + 7) / 8, y = ((uint)RenderHeight + 7) / 8;
            var pass = Require(BeginGPUComputePass(commands, ComputeTimingSlot));
            Run(_rayTrace, _rayMeans[0], _rayMeans[1], _rayRaw);
            if (!RayWishes.Contains("raw"))
            {
                (_rayMeans[0], _rayMeans[1]) = (_rayMeans[1], _rayMeans[0]);
                Run(_rayMean, _rayRaw, _rayMeans[1], _rayMeans[0]);
                Run(_rayFilters[0], _rayRaw, _rayMeans[0], _rayFiltered[0]);
                Run(_rayFilters[1], _rayRaw, _rayFiltered[0], _rayFiltered[1]);
                Run(_rayFilters[2], _rayRaw, _rayFiltered[1], _rayFiltered[0]);
                result = _rayFiltered[0];
                _rayMeanValid = true;
            }
            EndGPUComputePass(pass);

            void Run(nint kernel, nint a, nint b, nint output) =>
                DispatchGPURays(pass, kernel, GPURayGroup(commands, _rayScreenLayout, [_rayFrame, _rayWorld.Scene, _sceneDepth, a, b, output]), x, y);
        }
        (_rayCameraBefore, _rayForwardBefore) = (scene.ViewProjection, forward);
        if (_rayLitLayout != 0) SetGPURayGroup(commands, GPURayGroup(commands, _rayLitLayout, [_rayFrame, _rayWorld.Scene, _rayTriangles, _rayObjects, result]));
    }

    private void ReleaseRayImages()
    {
        ReleaseTarget(_rayRaw);
        foreach (nint image in _rayMeans) ReleaseTarget(image);
        foreach (nint image in _rayFiltered) ReleaseTarget(image);
        _rayRaw = 0;
        _rayMeans.AsSpan().Clear();
        _rayFiltered.AsSpan().Clear();
        _rayShape = default;
    }

    private void ReleaseRays()
    {
        _rayLight?.Release();
        _rayWorld?.Release();
        ReleaseRayImages();
        ReleaseGPUBuffer(_device, _rayFrame);
        ReleaseGPUBuffer(_device, _rayTriangles);
        ReleaseGPUBuffer(_device, _rayObjects);
        _rayFrame = _rayTriangles = _rayObjects = 0;
    }
}
