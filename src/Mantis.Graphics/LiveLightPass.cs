using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

// Scene.LiveLight. The probes live in storage buffers. After each update they are copied into the image that lit
// programs already read baked light from, so no program changes. See docs/live-light.md.
public partial class GpuHost
{
    [StructLayout(LayoutKind.Sequential)]
    private struct LiveFrame
    {
        public Vector3 Low;
        public float Reach;
        public Vector3 Spacing;
        public int Columns;
        public int CountX, CountY, CountZ;
        public int Lamps;
        public Vector3 Sun;
        public int Objects;
        public Vector3 SunLight;
        public int Placed;
        public Vector4 Sky;
        public uint Round, Fresh, Older, Pad0;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct LiveLamp
    {
        public Vector3 Position;
        public float Range;
        public Vector3 Intensity;
        public float Spot;
        public Vector3 Axis;
        // The exponent of the squared distance that LocalLight.Falloff adds to the inverse square.
        public float Inner, Outer, Falloff, Pad1, Pad2;
    }

    /// <summary>A storage buffer that grows.</summary>
    private struct LiveBuffer { public nint Handle; public int Bytes; }

    // Matches livelight.comp.wgsl: the values of a probe, then the binding order.
    private const int LiveValues = 121, LiveRays = 64, LiveLampBytes = LocalLight.Limit * 64, LiveRoundOffset = 96;
    private const int LiveFrameSlot = 0, LiveSky = 1, LiveNodes = 2, LiveTriangles = 3, LiveObjects = 4, LiveSums = 5, LiveState = 6, LiveTexels = 7;
    private readonly LiveBuffer[] _live = new LiveBuffer[8];
    private readonly nint[] _liveKernels = new nint[3];
    private readonly LightScene _liveScene = new();
    private readonly LiveLightPlan _livePlan = new();
    private readonly List<LightScene.Entry> _liveEntries = [];
    private LiveLamp[] _liveLamps = new LiveLamp[LocalLight.Limit], _liveLampsBefore = new LiveLamp[LocalLight.Limit];
    private LiveLight? _liveLight;
    private LightBaker.ProbeGrid _liveGrid;
    private LiveFrame _liveFrame;
    private EnvironmentMap? _liveSkyMap;
    // The light that the probes gathered last. A sun that crawls adds up against it until the change is worth new rounds.
    private const float LiveNotable = .02f;
    private LiveFrame _liveSeen;
    private Vector3[] _liveFaces = new Vector3[6], _liveFacesSeen = new Vector3[6];
    private EnvironmentMap? _liveFacesOf;
    // What the buffers hold of the scene, and the image that holds the probes.
    private (int Revision, int Layout, int Nodes, int Triangles) _liveUploaded;
    private EnvironmentAtlas? _liveImage;

    /// <summary>Probes of <see cref="Scene.LiveLight"/> in the last frame, zero without it.</summary>
    public int LiveProbes => _liveLight?.Probes ?? 0;
    /// <summary>Probe updates in the last frame. Each traces 64 rays. Zero once a scene rests.</summary>
    public int LiveProbeUpdates { get; private set; }
    /// <summary>Probes whose light still improves after the last change.</summary>
    public int LiveProbesUnsettled => _liveLight == null ? 0 : _livePlan.Unsettled;
    /// <summary>Objects and triangles that live light traces.</summary>
    public (int Objects, int Triangles) LiveGeometry => _liveLight == null ? default : (_liveScene.ObjectCount, _liveScene.TriangleCount);
    /// <summary>GPU memory of live light besides its texels in the environment image.</summary>
    public long LiveLightBytes { get; private set; }

    // After the uploads, which may have made a new image, and before any lit pass.
    private void UpdateLiveLight(nint commands, Scene scene)
    {
        LiveProbeUpdates = 0;
        _liveLight = scene.Lighting.HasValue ? scene.LiveLight : null;
        if (_liveLight is not { } light)
        {
            ReleaseLiveLight(pipelines: false);
            return;
        }
        ReadOnlySpan<string> names = ["trace", "blend", "publish"];
        for (int i = 0; i < names.Length; i++)
            if (_liveKernels[i] == 0)
                _liveKernels[i] = Kernel(ShaderText("livelight.comp"), names[i], 5, 3);
        if (_preparing) return;

        var (width, height) = light.Size;
        var reach = new Vector3(light.Reach);
        // Something smaller than a cell between probes hardly shows in them.
        _liveScene.Notable = .5f * light.Spacing * light.Spacing;
        _liveScene.Update(light.Entries(scene, _liveEntries), scene.Texture, light.Box.Min - reach, light.Box.Max + reach);
        var change = LiveLights(light, scene);
        // Another sun or lamp reaches everything it shines on, so only geometry has a place.
        BatchBounds? where = change < _liveScene.Change ? _liveScene.Changed : null;
        if (_liveScene.Change > change) change = _liveScene.Change;
        if (_liveGrid != light.Grid) _livePlan.Reset();
        _liveGrid = light.Grid;

        // Probes in new buffers start again.
        int probes = light.Probes;
        bool grown = Fit(LiveSums, probes * LiveValues * 4) | Fit(LiveState, probes * LiveValues * 4) | Fit(LiveTexels, width * height * 8);
        if (grown) _livePlan.Reset();
        _livePlan.Next(light.Grid, scene.Lighting!.Value.EyeTime.W, change, where);

        var copy = Require(BeginGPUCopyPass(commands));
        try
        {
            UploadLiveScene(copy, scene.Environment?.Map);
            if (_livePlan.Steps.Count > 0)
            {
                Fit(LiveFrameSlot, Unsafe.SizeOf<LiveFrame>() + LiveLampBytes + Math.Max(LiveLightPlan.Budget, probes) * 8);
                Stage(copy, LiveFrameSlot, 0, MemoryMarshal.AsBytes(new ReadOnlySpan<LiveFrame>(in _liveFrame)));
                if (_liveFrame.Lamps > 0) Stage(copy, LiveFrameSlot, Unsafe.SizeOf<LiveFrame>(), MemoryMarshal.AsBytes(_liveLamps.AsSpan(0, _liveFrame.Lamps)));
            }
        }
        finally { EndGPUCopyPass(copy); }

        foreach (var step in _livePlan.Steps)
            for (int round = 0; round < step.Rounds; round++)
            {
                copy = Require(BeginGPUCopyPass(commands));
                try
                {
                    if (round == 0)
                        Stage(copy, LiveFrameSlot, Unsafe.SizeOf<LiveFrame>() + LiveLampBytes,
                            MemoryMarshal.AsBytes(_livePlan.Entries.Slice(step.First, step.Count)));
                    ReadOnlySpan<uint> turn = [(uint)round, _livePlan.Starts && round == 0 ? 1u : 0, _livePlan.Starts ? (uint)LiveLightPlan.AgeIn(round) : 0];
                    Stage(copy, LiveFrameSlot, LiveRoundOffset, MemoryMarshal.AsBytes(turn));
                }
                finally { EndGPUCopyPass(copy); }
                TraceLiveLight(commands, step.Count);
                LiveProbeUpdates += step.Count;
            }

        if (LiveProbeUpdates > 0 || _liveImage != _environmentMap)
        {
            _liveImage = _environmentMap;
            var (x, y) = _environmentMap!.Baked;
            copy = Require(BeginGPUCopyPass(commands));
            CopyGPUBufferToTexture(copy, _live[LiveTexels].Handle,
                new GPUTextureRegion { Texture = _environment, X = (uint)x, Y = (uint)y, W = (uint)width, H = (uint)height, D = 1 });
            EndGPUCopyPass(copy);
        }
        LiveLightBytes = 0;
        foreach (ref readonly var buffer in _live.AsSpan()) LiveLightBytes += buffer.Bytes;
    }

    private void TraceLiveLight(nint commands, int probes)
    {
        var pass = Require(BeginGPUComputePass(commands, ComputeTimingSlot));
        try
        {
            Span<nint> buffers = stackalloc nint[_live.Length];
            for (int i = 0; i < buffers.Length; i++) buffers[i] = _live[i].Handle;
            foreach (nint kernel in _liveKernels)
            {
                BindGPUComputePipeline(pass, kernel);
                BindGPUComputeStorageBuffers(pass, buffers);
                DispatchGPUCompute(pass, (uint)probes, 1, 1);
            }
        }
        finally { EndGPUComputePass(pass); }
    }

    // Fill the header and the lamps, and tell how the light that enters the scene changed.
    private LightChange LiveLights(LiveLight light, Scene scene)
    {
        var grid = light.Grid;
        var sun = scene.Lighting!.Value.SunExposure;
        var direction = new Vector3(sun.X, sun.Y, sun.Z);
        var reach = new Vector3(light.Reach);
        Vector3 low = light.Box.Min - reach, high = light.Box.Max + reach;
        int count = 0;
        foreach (ref readonly var lamp in scene.LocalLights.AsSpan())
        {
            // The walls belong to the default layer.
            if (lamp.Intensity == Vector3.Zero || (lamp.Layers & 1) == 0) continue;
            var closest = Vector3.Clamp(lamp.Position, low, high);
            if (Vector3.DistanceSquared(closest, lamp.Position) >= lamp.Range * lamp.Range) continue;
            _liveLamps[count++] = new()
            {
                Position = lamp.Position, Range = lamp.Range,
                // Probes are coarser than most pictures, so the lamp shines evenly with its average color.
                Intensity = lamp.Intensity * (lamp.Pattern?.Mean(lamp) ?? Vector3.One), Spot = lamp.IsAimed ? 1 : 0,
                Axis = lamp.IsAimed ? Vector3.Normalize(lamp.Direction) : default,
                Inner = lamp.InnerCosine, Outer = lamp.OuterCosine, Falloff = lamp.OwnFalloff
            };
        }
        var (sin, cos) = MathF.SinCos(scene.Environment?.Rotation ?? 0);
        var frame = new LiveFrame
        {
            Low = grid.Min, Reach = grid.Reach, Spacing = grid.Spacing, Columns = light.Size.Width / LightBaker.ProbeWidth,
            CountX = grid.Count.X, CountY = grid.Count.Y, CountZ = grid.Count.Z, Lamps = count, Sun = direction == Vector3.Zero ? default : Vector3.Normalize(direction),
            SunLight = direction == Vector3.Zero ? default : scene.SunLight,
            Objects = _liveScene.ObjectCount, Placed = 2 * _liveScene.ObjectNodes.Length,
            Sky = scene.Environment is { } sky ? new(cos, sin, sky.Intensity, sky.Map.Size) : default
        };
        ref readonly var before = ref _liveSeen;
        if (scene.Environment?.Map is var map && map != _liveFacesOf)
        {
            LiveFaces(map, _liveFaces);
            _liveFacesOf = map;
        }
        float share = 0, most = 0;
        for (int i = 0; i < 6; i++)
        {
            Vector3 a = _liveFacesSeen[i], b = _liveFaces[i];
            most = MathF.Max(most, MathF.Max(MathF.Max(a.X, b.X), MathF.Max(MathF.Max(a.Y, b.Y), MathF.Max(a.Z, b.Z))));
            var apart = Vector3.Abs(a - b);
            share = MathF.Max(share, MathF.Max(apart.X, MathF.Max(apart.Y, apart.Z)));
        }
        share = most > 0 ? share / most : 0;
        // How much of a light is new. A sun that turns by half a radian shines on other walls.
        share = MathF.Max(share, MathF.Max(Part(before.SunLight, frame.SunLight), 2 * Vector3.Distance(before.Sun, frame.Sun)
            * (frame.SunLight == Vector3.Zero ? 0 : 1)));
        share = MathF.Max(share, MathF.Max(Part(new(before.Sky.Z), new(frame.Sky.Z)), 2 * MathF.Abs(before.Sky.X - frame.Sky.X) + 2 * MathF.Abs(before.Sky.Y - frame.Sky.Y)));
        if (before.Lamps != count) share = 1;
        for (int i = 0; i < count && share < 1; i++)
        {
            ref readonly var a = ref _liveLampsBefore[i];
            ref readonly var b = ref _liveLamps[i];
            share = MathF.Max(share, MathF.Max(Part(a.Intensity, b.Intensity), 2 * Vector3.Distance(a.Position, b.Position) / b.Range));
            share = MathF.Max(share, MathF.Max(MathF.Abs(a.Range - b.Range) / b.Range, 2 * Vector3.Distance(a.Axis, b.Axis)
                + MathF.Abs(a.Inner - b.Inner) + MathF.Abs(a.Outer - b.Outer) + MathF.Abs(a.Spot - b.Spot) + MathF.Abs(a.Falloff - b.Falloff)));
        }
        _liveFrame = frame;
        if (share < LiveNotable) return LightChange.None;
        _liveSeen = frame;
        _liveLamps.AsSpan(0, count).CopyTo(_liveLampsBefore);
        _liveFaces.CopyTo(_liveFacesSeen, 0);
        return share >= .5f ? LightChange.Sudden : LightChange.Gradual;

        // The mean light of the six faces of the row that probes read.
        static void LiveFaces(EnvironmentMap? map, Span<Vector3> faces)
        {
            faces.Clear();
            if (map == null) return;
            int side = map.Size + 2, row = side * map.Width * 4;
            for (int y = 1; y <= map.Size; y++)
                for (int face = 0; face < 6; face++)
                    for (int x = 1; x <= map.Size; x++)
                    {
                        var texel = map.Pixels.AsSpan(row + (y * map.Width + face * side + x) * 4, 3);
                        faces[face] += new Vector3((float)texel[0], (float)texel[1], (float)texel[2]);
                    }
            foreach (ref var face in faces) face /= map.Size * map.Size;
        }

        static float Part(Vector3 a, Vector3 b)
        {
            var most = Vector3.Max(a, b);
            float largest = MathF.Max(most.X, MathF.Max(most.Y, most.Z));
            var difference = Vector3.Abs(a - b);
            return largest > 0 ? MathF.Max(difference.X, MathF.Max(difference.Y, difference.Z)) / largest : 0;
        }
    }

    private void UploadLiveScene(nint copy, EnvironmentMap? map)
    {
        if (_live[LiveSky].Handle == 0 || map != _liveSkyMap)
        {
            // The slightly blurred second row, see LightTracer.Sky.
            int row = map == null ? 0 : (map.Size + 2) * map.Width * 4;
            Fit(LiveSky, Math.Max(row * 2, 8));
            if (map != null) Stage(copy, LiveSky, 0, MemoryMarshal.AsBytes(map.Pixels.AsSpan(row, row)));
            _liveSkyMap = map;
        }
        var scene = _liveScene;
        if (_liveUploaded.Revision == scene.Revision) return;
        // New meshes go to the end, so only they upload.
        bool all = _liveUploaded.Layout != scene.Layout
            | Fit(LiveNodes, Math.Max(1, scene.MeshNodeCount) * 32) | Fit(LiveTriangles, Math.Max(1, scene.TriangleCount) * 48);
        int nodes = all ? 0 : _liveUploaded.Nodes, triangles = all ? 0 : _liveUploaded.Triangles;
        if (nodes < scene.MeshNodeCount)
            Stage(copy, LiveNodes, nodes * 32, MemoryMarshal.AsBytes(scene.MeshNodes.AsSpan(nodes, scene.MeshNodeCount - nodes)));
        if (triangles < scene.TriangleCount)
            Stage(copy, LiveTriangles, triangles * 48, MemoryMarshal.AsBytes(scene.Triangles.AsSpan(triangles, scene.TriangleCount - triangles)));
        var tree = MemoryMarshal.AsBytes(scene.ObjectNodes);
        var placed = MemoryMarshal.AsBytes(scene.Objects.AsSpan(0, scene.ObjectCount));
        Fit(LiveObjects, tree.Length + placed.Length);
        Stage(copy, LiveObjects, 0, tree);
        if (placed.Length > 0) Stage(copy, LiveObjects, tree.Length, placed);
        _liveUploaded = (scene.Revision, scene.Layout, scene.MeshNodeCount, scene.TriangleCount);
    }

    private void Stage(nint copy, int slot, int offset, ReadOnlySpan<byte> data) =>
        data.CopyTo(StageGPUBuffer(copy, new GPUBufferRegion { Buffer = _live[slot].Handle, Offset = (uint)offset, Size = (uint)data.Length }));

    // Align only the spare capacity. Probe state uses 121 floats per probe and may end between rows.
    internal static int LiveCapacity(int current, int required) =>
        Math.Max(required, (int)Math.Min(current * 3L / 2, int.MaxValue) & ~15);

    // True when the buffer is new, so what it held is gone.
    private bool Fit(int slot, int bytes)
    {
        ref var buffer = ref _live[slot];
        if (buffer.Bytes >= bytes) return false;
        // Geometry grows step by step while a level loads.
        if (buffer.Handle != 0)
        {
            bytes = LiveCapacity(buffer.Bytes, bytes);
            ReleaseGPUBuffer(_device, buffer.Handle);
        }
        buffer = default;
        buffer.Handle = Require(CreateGPUBuffer(_device, new GPUBufferCreateInfo { Size = (uint)bytes, Usage = GPUBufferUsageFlags.Storage }));
        buffer.Bytes = bytes;
        return true;
    }

    // Also after a failed frame, whose uploads and dispatches never ran.
    private void ReleaseLiveLight(bool pipelines)
    {
        foreach (ref var buffer in _live.AsSpan())
        {
            ReleaseGPUBuffer(_device, buffer.Handle);
            buffer = default;
        }
        _livePlan.Reset();
        _liveUploaded = default;
        _liveImage = null;
        _liveSkyMap = null;
        LiveLightBytes = 0;
        if (!pipelines) return;
        foreach (ref nint kernel in _liveKernels.AsSpan())
        {
            ReleaseGPUComputePipeline(_device, kernel);
            kernel = 0;
        }
    }
}
