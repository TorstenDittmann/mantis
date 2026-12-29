using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

// A split screen. Each of Scene.Panes is drawn by a renderer of its own at the pixels it covers, so it has every stage, target
// and history that a window of that size would have, and looks the same. They share the device, the programs and what
// is uploaded, and record into one command buffer. The window's renderer then copies the finished panes into its
// output and draws its own overlay over them. See docs/split-screen.md.
public partial class GpuHost
{
    // The host whose frame this pane belongs to, or null for a host of its own.
    private readonly GpuHost? _parent;
    // The panes of the last frame, in the order of Scene.Panes, and those that go once the next one is submitted.
    private readonly List<GpuHost> _panes = [];
    private readonly List<GpuHost> _leaving = [];
    // The host and its panes. Each looks at the others for an upload before it makes its own.
    private readonly List<GpuHost> _family;
    private Scene? _paneScene;
    private (int X, int Y) _place;
    private nint _commands;
    // How many panes divide the budgets for streamed detail.
    private int _sharers = 1;

    /// <summary>Panes of a split screen in the last frame, or zero without one. See <see cref="Scene.Panes"/>.</summary>
    public int Panes => _panes.Count;

    /// <summary>
    /// The renderer behind a pane, for its statuses and counters. The host's own draw calls, triangles, stage counts and
    /// target bytes include those of its panes. Only the host draws, resizes and disposes them.
    /// </summary>
    public GpuHost Pane(int index) => _panes[index];

    private GpuHost(GpuHost parent, int width, int height)
    {
        (_parent, _device, _trace, _pool, _family) = (parent, parent._device, parent._trace, parent._pool, parent._family);
        (Quality, Driver, DriverVersion) = (parent.Quality, parent.Driver, parent.DriverVersion);
        (_antialias, _antialiasFixed, _sampleCap, ProfileFrames) = (parent._antialias, parent._antialiasFixed, parent._sampleCap, parent.ProfileFrames);
        _resolution = parent._resolution;
        try
        {
            (Width, Height) = (width, height);
            (RenderWidth, RenderHeight) = ResolutionSettings.Size(width, height, _resolution.Scale);
            RenderScale = _resolution.Scale;
            _outputFormat = parent._outputFormat;
            SmoothEdges = parent.SmoothEdges;
            _color = Target(RenderWidth, RenderHeight, Rgba, GPUTextureUsageFlags.ColorTarget | GPUTextureUsageFlags.Sampler);
            _depth = Target(RenderWidth, RenderHeight, Depth, GPUTextureUsageFlags.DepthStencilTarget | GPUTextureUsageFlags.Sampler);
            ResizeOutput();
            _sampler = NearestSampler();
            _pipeline = CreatePipeline("scene", 1);
            _family.Add(this);
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    // The highest sample count that a frame shows.
    private int ShownSamples => _panes.Count == 0 ? LitSamples : _panes.Max(static pane => pane.LitSamples);

    // Find or make a renderer for each pane. One follows its scene, and with it that player's histories.
    private void PreparePanes(Scene scene)
    {
        scene.CheckPanes();
        int count = scene.Panes.Count;
        if (count == 0 && _panes.Count == 0) return;
        if (count > 0 && (CaptureMotion || DebugMotion))
            throw new NotSupportedException("Motion vectors are captured for one view. Draw a pane's scene alone.");

        var free = new List<(GpuHost Host, int Index)>();
        for (int i = 0; i < _panes.Count; i++) free.Add((_panes[i], i));
        var chosen = new GpuHost?[count];
        for (int i = 0; i < count; i++) Take(i, f => f.Host._paneScene == scene.Panes[i].Scene);
        // A game may hand over new scenes for every frame.
        for (int i = 0; i < count; i++)
            if (chosen[i] == null) Take(i, f => f.Index == i);

        _panes.Clear();
        for (int i = 0; i < count; i++)
        {
            var (shown, area) = scene.Panes[i];
            var (x, y, width, height) = area.Pixels(Width, Height);
            var pane = chosen[i] ?? new GpuHost(this, width, height);
            pane.Follow(shown, width, height, count);
            pane._place = (x, y);
            _panes.Add(pane);
        }
        // A planned frame shows nothing, so the panes on screen stay for the next real one.
        if (_preparing) _panes.AddRange(free.Select(static f => f.Host));
        else _leaving.AddRange(free.Select(static f => f.Host));

        void Take(int index, Predicate<(GpuHost Host, int Index)> fits)
        {
            int found = free.FindIndex(fits);
            if (found < 0) return;
            chosen[index] = free[found].Host;
            free.RemoveAt(found);
        }
    }

    // Take over the window's settings, which a game or a tool can change between frames.
    private void Follow(Scene scene, int width, int height, int panes)
    {
        var parent = _parent!;
        (_paneScene, _sharers) = (scene, panes);
        Debug = parent._debug;
        CompactGeometry = parent.CompactGeometry;
        ReuseDepthVertices = parent.ReuseDepthVertices;
        CullInstances = parent.CullInstances;
        GpuDriven = parent.GpuDriven;
        GpuDrivenViews = parent.GpuDrivenViews;
        ViewScratchLimit = parent.ViewScratchLimit;
        GpuDrivenShadows = parent.GpuDrivenShadows;
        ShadowScratchLimit = parent.ShadowScratchLimit;
        CaptureResidentCounts = parent.CaptureResidentCounts;
        CacheLocalShadows = parent.CacheLocalShadows;
        FuseMotion = parent.FuseMotion;
        TemporalUpscaling = parent.TemporalUpscaling;
        SmoothEdges = parent.SmoothEdges;
        _headroom = parent._headroom;
        SetOutputFormat(parent._outputFormat);
        Clusters = parent.Clusters;
        UploadCacheLimit = parent.UploadCacheLimit / panes;
        StreamBytesPerFrame = Math.Max(64 * 1024, parent.StreamBytesPerFrame / panes);
        _refinements = parent._refinements;
        _resolution = parent._resolution;
        int cap = parent._pendingCap != 0 ? parent._pendingCap : parent._sampleCap;
        if (cap != _sampleCap) _pendingCap = cap;
        if (width != Width || height != Height) Resize(width, height);
    }

    // Record every pane into the frame's commands.
    private void DrawPanes(Scene scene)
    {
        for (int i = 0; i < scene.Panes.Count; i++)
        {
            var pane = _panes[i];
            if (i == 0 && _preload is { } hints) (pane._preload, _preload) = (hints, null);
            (pane._preparing, pane._planMovers) = (_preparing, _planMovers);
            pane._drawStart = _drawStart;
            pane.ClearCounts();
            pane.DrawWorld(scene.Panes[i].Scene, null);
        }
    }

    // Copy the finished panes to their places in the output.
    private bool JoinPanes(nint commands)
    {
        if (_preparing) return true;
        nint pass = Require(BeginGPUCopyPass(commands));
        foreach (var pane in _panes)
        {
            var (x, y) = pane._place;
            CopyGPUTextureToTexture(pass, new GPUTextureLocation { Texture = pane.Output },
                new GPUTextureLocation { Texture = Output, X = (uint)x, Y = (uint)y }, (uint)pane.Width, (uint)pane.Height, 1, false);
        }
        EndGPUCopyPass(pass);
        return true;
    }

    // Add what the panes did to the counts of the frame.
    private void CountPanes()
    {
        foreach (var pane in _panes)
        {
            pane.ReadResidentCounts();
            DrawCalls += pane.DrawCalls;
            Triangles += pane.Triangles;
            CulledInstances += pane.CulledInstances;
            UploadedBytes += pane.UploadedBytes;
            PaletteUploadBytes += pane.PaletteUploadBytes;
            InstanceUploadBytes += pane.InstanceUploadBytes;
            InstanceUploadCopies += pane.InstanceUploadCopies;
            _paneLightBytes.Add(pane.LocalLightBytes);
            LocalLightBytes += pane.LocalLightBytes;
            SplatsDrawn += pane.SplatsDrawn;
            for (int i = 0; i < _stats.Length; i++)
                _stats[i] = new(_stats[i].DrawCalls + pane._stats[i].DrawCalls, _stats[i].Triangles + pane._stats[i].Triangles);
        }
    }

    private void EndPlanning()
    {
        _preparing = _planMovers = false;
        ReleaseStaticCascades();
        ReleaseLocalAtlas();
    }

    // The panes that the submitted frame no longer has. It took over what it still draws of theirs.
    private void ReleaseLeavingPanes()
    {
        foreach (var pane in _leaving)
        {
            // Nothing can upload these meshes again, so their buffers stay with the window.
            foreach (var (key, buffer) in pane._buffers) Inherit(key, buffer);
            foreach (var (key, pinned) in pane._pinned) Inherit(key, pinned.Buffer);
            pane.Dispose();
        }
        _leaving.Clear();

        void Inherit(object key, in GeometryUpload buffer)
        {
            if (buffer.Handle == 0 || key is not GeometryStore { Resident: false, Dropped.CanReload: false }) return;
            if (_buffers.ContainsKey(key) || _pinned.TryGetValue(key, out _)) return;
            Pin(key, buffer with { Handle = HoldGPUBuffer(buffer.Handle) });
        }
    }

    // Draw a buffer that another pane has already, instead of sending the same bytes again.
    private bool Borrow(object source, in GeometryUpload existing, int bytes, ulong revision, GeometryForm form)
    {
        if (_family.Count == 1) return false;
        foreach (var other in _family)
        {
            if (other == this || !other._buffers.TryGetValue(source, out var lent)) continue;
            if (lent.Revision != revision || lent.Bytes != bytes || lent.Form != form) continue;
            // A compute pass cannot read part of a larger buffer.
            if (source is GeometryStore { Computed: true } && IsGPUBufferShared(lent.Handle)) continue;
            if (lent.Handle != existing.Handle)
            {
                HoldGPUBuffer(lent.Handle);
                if (existing.Handle != 0)
                {
                    if (_previousBuffers.Remove(source, out var older)) ReleaseGPUBuffer(_device, older.Handle);
                    if (KeepsPose(source) && existing.Bytes == bytes && existing.Form == form)
                    {
                        _previousBuffers.Add(source, (existing.Handle, existing.Revision));
                        _changedThisFrame.Add(source);
                    }
                    else ReleaseGPUBuffer(_device, existing.Handle);
                }
            }
            _buffers[source] = new(lent.Handle, revision, bytes, form) { Used = _uploads };
            return true;
        }
        return false;
    }

    // The same for a mesh that nothing can upload again.
    private bool BorrowPinned(GeometryStore store, out GeometryUpload buffer)
    {
        foreach (var other in _family)
        {
            if (other == this) continue;
            if (!other._buffers.TryGetValue(store, out buffer))
            {
                if (!other._pinned.TryGetValue(store, out var pinned)) continue;
                buffer = pinned.Buffer;
            }
            if (buffer.Handle == 0) continue;
            _buffers.Add(store, buffer = buffer with { Handle = HoldGPUBuffer(buffer.Handle), Used = _uploads });
            return true;
        }
        buffer = default;
        return false;
    }

    private ImageTexture? BorrowImage(ImageKey key, int levels, bool exact)
    {
        foreach (var other in _family)
        {
            if (other == this || !other._images.TryGetValue(key, out var lent) || lent.Streamed) continue;
            if (exact ? lent.Levels != levels : lent.Levels < levels) continue;
            HoldGPUTexture(lent.Handle);
            return lent;
        }
        return null;
    }

    private bool KeepsPose(object source) => _motionActive && _motion != 0 && source is GeometryStore<Vertex> { Still: false } or Instance[];

    // Whether no other pane draws this buffer as the current contents of the array.
    private bool Exclusive(object source, nint handle)
    {
        foreach (var other in _family)
            if (other != this && other._buffers.TryGetValue(source, out var held) && held.Handle == handle) return false;
        return true;
    }

    // Whether new contents can go into the buffer an array has. A pane with motion vectors that has yet to draw this
    // frame needs the old ones as its previous pose.
    private bool Overwritable(object source, in GeometryUpload existing, GeometryForm form)
    {
        if (_family.Count == 1) return true;
        if (existing.Form == form && (KeepsPose(source) || !_family.Exists(static other => other._motionActive))) return true;
        return Exclusive(source, existing.Handle);
    }

    // Tell the other panes that a buffer they share has the new contents.
    private void Relabel(object source, nint handle, ulong revision)
    {
        foreach (var other in _family)
        {
            if (other == this) continue;
            if (other._buffers.TryGetValue(source, out var held) && held.Handle == handle)
                other._buffers[source] = held with { Revision = revision };
            if (other._previousBuffers.TryGetValue(source, out var pose) && pose.Handle == handle)
                other._previousBuffers[source] = (handle, revision);
        }
    }
}
