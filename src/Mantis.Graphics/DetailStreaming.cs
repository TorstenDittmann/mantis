using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

/// <summary>
/// The renderer's side of <see cref="DetailStream"/>: it decides with each draw what the camera needs, loads it on
/// workers, sends it with the streamed areas and draws standbys for what is missing.
/// </summary>
public partial class GpuHost
{
    private sealed record DetailPart(object Source, ulong Revision, GeometryForm Form, byte[]? Data, int Bytes);

    // What a load leaves in memory: packed buffers of a mesh, or the levels of an image.
    private sealed record DetailPayload(DetailPart[] Parts, TextureChain? Chain, GPUTextureFormat Format, long GpuBytes, long CpuBytes, int Levels);

    // One stored mesh, or one stored image in one color space.
    private sealed class StoredDetail(StoredGeometry? stored, ImageKey image) : DetailEntry
    {
        public readonly StoredGeometry? Stored = stored;
        public readonly ImageKey Image = image;
        // Levels to load for where the camera will be, and those it needs now. Zero for meshes.
        public int Levels, LevelsNow;
        // How the batches of this frame draw the mesh.
        public bool Weld, KeepOrder;
        public readonly List<System.Numerics.Vector2[]> Uvs = [];

        public Task<DetailPayload>? Load;
        public CancellationTokenSource? Stop;
        public int LoadLevels;
        public long LoadBytes;
        public DetailPayload? Packed;
        // What draws, and what is on its way to replace it.
        public UploadArea? Shown, Next;
        public DetailPayload? NextPayload;
        public int ShownLevels;
        public long ShownBytes, Known, Since;
        public bool Urgent;
        // Loads that failed in a row, and when to try again.
        public int Failures;
        public long RetryAt;
        // A frame that waits tries again at once, unless a waiting frame already threw.
        public bool Rests(long now, bool waiting) => waiting ? RetryAt == long.MaxValue : RetryAt > now;
        // Whether the packed data went to the GPU before.
        public bool Sent;

        public bool Has(int levels) => Shown != null && ShownLevels >= levels;
        public string Name => Stored != null ? Stored.Name ?? "a stored mesh" : Image.Image.Stored!.Name ?? "a stored image";
    }

    // Keep one insertion order for meshes and images without boxing image keys at every lookup.
    private readonly record struct DetailKey(object Source, bool Srgb = false);
    private readonly Dictionary<DetailKey, StoredDetail> _details = [];
    private readonly List<DetailEntry> _detailOrder = [];
    // Loads that were told to stop. Their memory counts until they have.
    private readonly List<(Task Load, long Bytes)> _stopping = [];
    // Data that a waiting frame uploads with its own batches, and what leaves for good with the next upload.
    private readonly Dictionary<object, DetailPart> _packed = [];
    private readonly HashSet<object> _evicted = [];
    private readonly List<(int Index, Batch Own)> _swapped = [];
    private long _detailFrame;
    private DetailStats _detailStats;

    private StoredDetail DetailOf(StoredGeometry stored)
    {
        if (!_details.TryGetValue(new(stored), out var detail)) _details.Add(new(stored), detail = new(stored, default));
        return detail;
    }

    private StoredDetail DetailOf(ImageKey key)
    {
        var id = new DetailKey(key.Image, key.Srgb);
        if (!_details.TryGetValue(id, out var detail)) _details.Add(id, detail = new(null, key));
        return detail;
    }

    // Choose, load and swap before the frame looks at the scene. EndDetails puts the game's batches back.
    private void BeginDetails(Scene scene)
    {
        _swapped.Clear();
        // A menu may show no stream for minutes, and a stopped load would hold what it read all that time.
        _stopping.RemoveAll(static s => s.Load.IsCompleted);
        if (scene.Details is not { } stream)
        {
            if (!_preparing) DropDetails();
            return;
        }
        bool fresh = stream.Wait;
        if (!_preparing) UpdateDetails(scene, stream, fresh);
        for (int i = 0; i < scene.Batches.Count; i++)
        {
            ref readonly var batch = ref CollectionsMarshal.AsSpan(scene.Batches)[i];
            if (batch.Mesh.Stored == null || batch.Instances.Length == 0) continue;
            var mesh = batch.Mesh;
            while (mesh is { Stored: { } stored } && !Drawable(stored, fresh)) mesh = mesh.Standby;
            if (ReferenceEquals(mesh, batch.Mesh)) continue;
            _swapped.Add((i, batch));
            scene.Batches[i] = StandIn(batch, mesh);
        }
    }

    // A waiting frame must not show what only an earlier frame needed.
    private bool Drawable(StoredGeometry stored, bool fresh) => _details.TryGetValue(new(stored), out var detail)
        && (detail.Shown != null || detail.Urgent) && (!fresh || detail is { Wanted: true, Urgency: <= DetailUrgency.Near });

    private void EndDetails(Scene scene)
    {
        foreach (var (index, own) in _swapped) scene.Batches[index] = own;
        _swapped.Clear();
    }

    // Pages with another mesh share the instances and blocks of the real one, so a swap uploads neither.
    private static readonly ConditionalWeakTable<ResidentPage, Dictionary<Mesh, ResidentPage>> StandInPages = new();

    private static Batch StandIn(in Batch batch, Mesh? mesh)
    {
        // A card has no shadow of its own.
        var passes = mesh?.Impostor != null ? batch.Passes & RenderPass.Color : batch.Passes;
        if (mesh == null || passes == RenderPass.None) return new(batch.Mesh, []);
        // Baked coordinates belong to the vertices of the real mesh.
        var stand = batch with { Mesh = mesh, Passes = passes, Lightmap = null };
        if (batch.Resident is not { } page) return stand;
        var pages = StandInPages.GetOrCreateValue(page);
        if (!pages.TryGetValue(mesh, out var copy))
            pages.Add(mesh, copy = new(page.Owner, stand with { Resident = null }, page.Blocks, page.BlockCount,
                page.Bounds, page.Occluder, page.Refine, page.Slack, page.Reaches, page.Spans));
        return stand with { Resident = copy };
    }

    private void UpdateDetails(Scene scene, DetailStream stream, bool fresh)
    {
        long now = Stopwatch.GetTimestamp();
        _detailFrame++;
        foreach (var detail in _details.Values)
        {
            (detail.Urgency, detail.Distance, detail.Levels, detail.LevelsNow) = (DetailUrgency.None, float.PositiveInfinity, 0, 0);
            (detail.Weld, detail.KeepOrder) = (false, false);
            if (detail.Next is { Done: true }) Show(detail);
        }
        FindDetails(scene, stream.Ahead);
        TakeLoads(stream, now, throws: fresh);

        _detailOrder.Clear();
        foreach (var detail in _details.Values)
        {
            detail.Held = detail.ShownBytes + (detail.NextPayload?.GpuBytes ?? 0);
            detail.Wanted = false;
            if (detail.Urgency == DetailUrgency.None || detail.Rests(now, fresh)) continue;
            // A waiting frame must choose alike whether or not an earlier one found the exact size.
            detail.Bytes = detail.Stored == null ? ImageBytes(detail, fresh ? detail.LevelsNow : detail.Levels)
                : fresh || detail.Known == 0 ? MeshBytes(detail.Stored) + detail.Uvs.Count * 8L * detail.Stored.VertexCount : detail.Known;
            _detailOrder.Add(detail);
        }
        DetailEntry.Choose(_detailOrder, DetailBudget(stream), fresh);
        foreach (var detail in _details.Values)
        {
            if (detail.Wanted) detail.Used = _detailFrame;
            else Cancel(detail);
        }
        if (fresh) FinishDetails(stream, now);
        else StartDetails(stream);
        CountDetails(stream, now);
    }

    // What each batch of the scene could draw soon.
    private void FindDetails(Scene scene, float ahead)
    {
        var view = new DetailView(scene, RenderWidth, RenderHeight);
        bool lit = scene.Lighting.HasValue;
        foreach (ref readonly var batch in CollectionsMarshal.AsSpan(scene.Batches))
        {
            var mesh = batch.Mesh;
            if (batch.Instances.Length == 0 || mesh.IndexCount == 0 || mesh.Ui != null) continue;
            bool images = Atlas.AnyStored && HasStored(mesh, lit);
            if (mesh.Stored == null && !images) continue;
            var (urgency, distance, scale) = view.Of(batch, ahead);
            if (mesh.Stored is { } stored)
            {
                var detail = DetailOf(stored);
                detail.Need(urgency, distance);
                detail.Weld |= Welds(mesh);
                detail.KeepOrder |= !Reorders(mesh, batch.Passes, lit);
                // A longer array serves several meshes and stays with the ordinary uploads.
                if (mesh.Maps != null && mesh.Uv1 is { } uv && uv.Length == stored.VertexCount && !detail.Uvs.Contains(uv)) detail.Uvs.Add(uv);
                if (CompactGeometry) RequirePrecision(mesh);
            }
            if (!images || urgency == DetailUrgency.None) continue;
            if (mesh.Maps is { } maps)
                for (int slot = 0; slot < 5; slot++) Image(maps[slot], slot is 0 or 4);
            if (mesh.Shading is { } shading && lit)
                for (int i = 0; i < shading.Shader.Textures.Count; i++)
                    Image(shading.TextureAt(i) as TextureMap, shading.Shader.Textures[i].Kind == MaterialTextureKind.Color);

            void Image(TextureMap? map, bool srgb)
            {
                if (map?.Image.Stored is not { } levels) return;
                Need(new(map.Image, srgb), levels, urgency, distance, scale);
            }
        }
        // Nothing says where a global texture lies, so it counts as right in front of the camera.
        if (Atlas.AnyStored && lit && scene.Globals is { } globals)
            for (int i = 0; i < globals.Textures.Count; i++)
                if (globals.TextureAt(i) is { Image.Stored: { } levels } map)
                    Need(new(map.Image, globals.IsColor(i)), levels, DetailUrgency.Visible, 0, 1);

        void Need(ImageKey key, StoredLevels levels, DetailUrgency urgency, float distance, float scale)
        {
            var detail = DetailOf(key);
            int least = key.Image.Prepared!.Levels;
            detail.Need(urgency, distance);
            if (urgency <= DetailUrgency.Near)
                detail.LevelsNow = Math.Max(detail.LevelsNow, levels.LevelsFor(view.Pixels(levels.Span * scale, distance), least));
            detail.Levels = Math.Max(detail.Levels, levels.LevelsFor(view.Pixels(levels.Span * scale, MathF.Max(0, distance - ahead)), least));
        }
    }

    private static bool HasStored(Mesh mesh, bool lit)
    {
        if (mesh.Maps is { } maps)
            for (int slot = 0; slot < 5; slot++)
                if (maps[slot]?.Image.Stored != null) return true;
        if (mesh.Shading is not { } shading || !lit) return false;
        for (int i = 0; i < shading.Shader.Textures.Count; i++)
            if ((shading.TextureAt(i) as TextureMap)?.Image.Stored != null) return true;
        return false;
    }

    // The most a mesh can take on the GPU, before a load tells.
    private long MeshBytes(StoredGeometry stored)
    {
        long vertex = CompactGeometry ? 32 : 48, index = CompactGeometry && stored.VertexCount <= 65536 ? 2 : 4;
        return stored.VertexCount * vertex + stored.IndexCount * index * (ReuseDepthVertices ? 2 : 1);
    }

    private long ImageBytes(StoredDetail detail, int levels)
    {
        var (image, preview) = (detail.Image.Image, detail.Image.Image.Prepared!);
        // The preview draws without the stream.
        if (levels <= preview.Levels) return 0;
        var (stored, first) = (image.Stored!, image.Stored!.Levels - levels);
        var format = DetailEncoding(preview, stored);
        return PreparedTexture.ChainBytes(format, Math.Max(1, stored.Width >> first), Math.Max(1, stored.Height >> first));
    }

    // Same preference and fallback as PreferredEncoding, using the full size and the existing preview chains.
    private TextureFormat DetailEncoding(PreparedTexture preview, StoredLevels stored)
    {
        var chains = preview.Chains;
        for (int i = 0; i < chains.Count; i++)
            if (Samples(chains[i].Format, false, stored.Width, stored.Height, out _)) return chains[i].Format;
        return chains[0].Format;
    }

    private bool Satisfied(StoredDetail detail, bool now)
    {
        int levels = now ? detail.LevelsNow : detail.Levels;
        return detail.Has(levels) || detail.Stored == null && levels <= detail.Image.Image.Prepared!.Levels;
    }

    private void Show(StoredDetail detail)
    {
        var payload = detail.NextPayload!;
        detail.Shown?.Dispose();
        // A waiting frame uploads the buffers itself.
        CountUpload(detail.Urgent ? payload.GpuBytes : detail.Next!.UploadedBytes);
        (detail.Shown, detail.ShownLevels, detail.ShownBytes) = (detail.Next, payload.Levels, payload.GpuBytes);
        (detail.Next, detail.NextPayload, detail.Urgent) = (null, null, false);
        RedrawCutouts(detail);
    }

    private void CountUpload(long bytes) => _detailStats = _detailStats with { UploadedBytes = _detailStats.UploadedBytes + bytes };

    // Cached sun depth holds cutouts drawn with the levels before.
    private void RedrawCutouts(StoredDetail detail)
    {
        if (detail.Stored == null && detail.Image.Image.Prepared!.Role == TextureRole.Color) _staticValid = 0;
    }

    private void Cancel(StoredDetail detail)
    {
        if (detail.Load is { } load)
        {
            detail.Stop!.Cancel();
            if (!load.IsCompleted) _stopping.Add((load, detail.LoadBytes));
            (detail.Load, detail.Stop) = (null, null);
            _detailStats = _detailStats with { Cancelled = _detailStats.Cancelled + 1 };
        }
        if (detail.Next == null) return;
        CountUpload(detail.Next.UploadedBytes);
        Leave(detail.Next);
        (detail.Next, detail.NextPayload, detail.Urgent) = (null, null, false);
        _detailStats = _detailStats with { Cancelled = _detailStats.Cancelled + 1 };
    }

    private void Evict(StoredDetail detail)
    {
        Leave(detail.Shown!);
        (detail.Shown, detail.ShownLevels, detail.ShownBytes) = (null, 0, 0);
        RedrawCutouts(detail);
        _detailStats = _detailStats with { Evicted = _detailStats.Evicted + 1 };
    }

    // The upload cache has a budget of its own. Detail that made room must not move there.
    private void Leave(UploadArea area)
    {
        foreach (var key in area.Work?.Held ?? []) _evicted.Add(key);
        area.Dispose();
    }

    // Panes load on their own, so they share the budget.
    private long DetailBudget(DetailStream stream) => stream.GpuBytes / _sharers;

    private long DetailCpu()
    {
        long total = 0;
        foreach (var (_, bytes) in _stopping) total += bytes;
        foreach (var detail in _details.Values)
        {
            total += detail.Load != null ? detail.LoadBytes : 0;
            total += detail.Packed?.CpuBytes ?? 0;
            if (detail.NextPayload is { } next && next != detail.Packed) total += next.CpuBytes;
        }
        return total;
    }

    private long DetailGpu()
    {
        long total = 0;
        foreach (var detail in _details.Values) total += detail.ShownBytes + (detail.NextPayload?.GpuBytes ?? 0) + (detail.Load != null ? detail.Bytes : 0);
        return total;
    }

    // Let go of data that is kept for a return. What the view wants is safe on the GPU, so it goes first, and then the
    // longest unused. What still has to go to the GPU stays, but not an image with fewer levels than needed now: it would
    // hold the memory that its sharper self waits for.
    private bool TrimDetails(long limit)
    {
        long total = DetailCpu();
        while (total > limit)
        {
            StoredDetail? leaves = null;
            foreach (var detail in _details.Values)
            {
                if (detail.Packed == null || detail.Packed == detail.NextPayload) continue;
                if (detail.Wanted && !Satisfied(detail, now: false) && detail.Packed.Levels >= detail.Levels) continue;
                if (leaves == null || detail.Wanted && !leaves.Wanted || detail.Wanted == leaves.Wanted && detail.Used < leaves.Used) leaves = detail;
            }
            if (leaves == null) return false;
            total -= leaves.Packed!.CpuBytes;
            leaves.Packed = null;
        }
        return true;
    }

    // Make room on the GPU: first what nothing wants, the longest unused first, then images that are sharper than needed.
    private bool MakeRoom(StoredDetail wanted, long budget)
    {
        while (DetailGpu() - (wanted.Load != null ? wanted.Bytes : 0) + wanted.Bytes > budget)
        {
            StoredDetail? leaves = null;
            foreach (var detail in _details.Values)
                if (detail.Shown != null && detail != wanted && !detail.Wanted && (leaves == null || detail.Used < leaves.Used)) leaves = detail;
            if (leaves == null)
                foreach (var detail in _details.Values)
                    if (detail is { Shown: not null, Stored: null } && detail != wanted && detail.ShownBytes > detail.Bytes
                        && (leaves == null || detail.Distance > leaves.Distance)) leaves = detail;
            // An image that cannot stand next to its sharper self shows its preview meanwhile, once nothing else is on its way.
            if (leaves == null && wanted.Shown != null && !_details.Values.Any(static d => d.Load != null || d.Next != null)) leaves = wanted;
            if (leaves == null) return false;
            Evict(leaves);
        }
        return true;
    }

    private void StartDetails(DetailStream stream)
    {
        int busy = 0;
        bool unused = false;
        foreach (var detail in _details.Values)
        {
            if (detail.Load != null) busy++;
            if (detail.Shown != null && !detail.Wanted) unused = true;
        }
        int limit = OperatingSystem.IsBrowser() ? 1 : stream.Loads;
        foreach (var entry in _detailOrder)
        {
            var detail = (StoredDetail)entry;
            if (!detail.Wanted || detail.Urgency >= DetailUrgency.Keep || detail.Load != null || detail.Next != null || Satisfied(detail, now: false)) continue;
            // Sharper levels than needed only go back when there is room, or the two sizes would replace each other.
            if (detail.Packed is { } packed && (packed.Levels == detail.Levels
                || packed.Levels > detail.Levels && DetailGpu() + packed.GpuBytes <= DetailBudget(stream)))
            {
                if (!MakeRoom(detail, DetailBudget(stream))) break;
                Send(detail, packed, urgent: false);
                continue;
            }
            if (busy >= limit) break;
            long cost = LoadCost(detail, detail.Levels);
            // Nearer detail first, so nothing smaller may pass one that waits for memory.
            if (!TrimDetails(Math.Max(0, (stream.CpuBytes / _sharers) - cost)) && DetailCpu() != 0 || !MakeRoom(detail, DetailBudget(stream))) break;
            Read(detail, detail.Levels, cost);
            busy++;
        }
        TrimDetails((stream.CpuBytes / _sharers));
        // A smaller budget takes effect at once. Only sort when needed, and charge each departure once.
        if (!unused) return;
        long excess = DetailGpu() - DetailBudget(stream);
        if (excess <= 0) return;
        foreach (var entry in _details.Values.Where(static d => d.Shown != null && !d.Wanted).OrderBy(static d => d.Used))
        {
            excess -= entry.ShownBytes;
            Evict(entry);
            if (excess <= 0) break;
        }
    }

    // Load everything this frame draws and hand it to the frame's own upload.
    private void FinishDetails(DetailStream stream, long now)
    {
        List<StoredDetail>? needed = null;
        foreach (StoredDetail detail in _detailOrder)
            if (detail is { Wanted: true, Urgency: <= DetailUrgency.Near } && !Satisfied(detail, now: true))
                (needed ??= []).Add(detail);
        // What the budget excludes must not show because an earlier frame had room for it.
        foreach (var detail in _details.Values)
            if (detail is { Shown: not null, Stored: null, Wanted: false } && detail.Urgency <= DetailUrgency.Near) Evict(detail);
        if (needed == null)
        {
            TrimDetails(stream.CpuBytes / _sharers);
            return;
        }
        foreach (var detail in needed) MakeRoom(detail, DetailBudget(stream));
        foreach (var batch in needed.Chunk(OperatingSystem.IsBrowser() ? 1 : Math.Max(stream.Loads, 4)))
        {
            foreach (var detail in batch)
            {
                if (detail.NextPayload?.Levels >= detail.LevelsNow || detail.Packed?.Levels >= detail.LevelsNow) continue;
                if (detail.Load != null && detail.LoadLevels >= detail.LevelsNow) continue;
                Cancel(detail);
                Read(detail, detail.LevelsNow, LoadCost(detail, detail.LevelsNow));
            }
            // Errors surface when the results are taken.
            if (!OperatingSystem.IsBrowser())
                Task.WhenAll(batch.Where(d => d.Load != null).Select(d => d.Load!)).ContinueWith(static _ => { }, TaskScheduler.Default).Wait();
            TakeLoads(stream, now, throws: true);
            foreach (var detail in batch)
            {
                if (detail.Rests(now, waiting: true)) continue;
                var payload = detail.NextPayload?.Levels >= detail.LevelsNow ? detail.NextPayload : detail.Packed!;
                if (detail.Next != null) Leave(detail.Next);
                Send(detail, payload, urgent: true);
            }
        }
        TrimDetails((stream.CpuBytes / _sharers));
    }

    private long LoadCost(StoredDetail detail, int levels) => detail.Stored is { } stored
        // The arrays, the sorted and the welded indices, and the packed buffers.
        ? stored.ArrayBytes + stored.IndexCount * 8L + MeshBytes(stored)
        // What the load returns, and the chain that adds the preview to it.
        : 2 * ImageBytes(detail, levels);

    private void Read(StoredDetail detail, int levels, long cost)
    {
        var stop = detail.Stop = new();
        (detail.LoadLevels, detail.LoadBytes) = (levels, cost);
        _detailStats = _detailStats with { Reads = _detailStats.Reads + 1 };
        Func<DetailPayload> work;
        if (detail.Stored is { } stored)
        {
            var (weld, sort, uvs) = (detail.Weld && ReuseDepthVertices, !detail.KeepOrder, detail.Uvs.ToArray());
            work = () => PackMesh(stored, sort, weld, uvs, stop.Token);
        }
        else
        {
            var key = detail.Image;
            var preview = key.Image.Prepared!;
            var storedLevels = key.Image.Stored!;
            var format = DetailEncoding(preview, storedLevels);
            work = () =>
            {
                var (chain, native) = ChooseEncoding(storedLevels.Load(preview, format, levels, stop.Token), key.Srgb);
                return new([], chain, native, chain.Bytes, chain.Bytes, levels);
            };
        }
        if (!OperatingSystem.IsBrowser())
        {
            detail.Load = Task.Run(work, stop.Token);
            return;
        }
        try { detail.Load = Task.FromResult(work()); }
        catch (Exception error) { detail.Load = Task.FromException<DetailPayload>(error); }
    }

    // Everything QueueStore would do for the mesh, without leaving the arrays anywhere. Runs on a worker.
    private DetailPayload PackMesh(StoredGeometry stored, bool sort, bool weld, System.Numerics.Vector2[][] uvs, CancellationToken token)
    {
        var (vertices, indices) = stored.Load(token);
        token.ThrowIfCancellationRequested();
        var parts = new List<DetailPart>();
        CompactVertices.Learn(stored.Vertices, vertices);
        CompactVertices.Learn(stored.Indices, indices);
        var layout = FormOf(stored.Vertices);
        var data = new byte[BytesOf(stored.Vertices, layout)];
        CompactVertices.Pack(vertices, layout.Layout, data);
        parts.Add(new(stored.Vertices, 0, layout, data, data.Length));
        token.ThrowIfCancellationRequested();
        Pack(stored.Indices, sort ? 1ul : 0, sort ? VertexCacheOrder.Of(indices, vertices.Length) : indices);
        if (weld)
        {
            token.ThrowIfCancellationRequested();
            var (store, welded) = WeldStored(stored, vertices, indices);
            if (store != stored.Indices)
            {
                CompactVertices.Learn(store, welded);
                Pack(store, 0, welded);
            }
        }
        long cpu = parts.Sum(static p => (long)p.Bytes);
        foreach (var uv in uvs) parts.Add(new(uv, 0, default, null, uv.Length * 8));
        return new([.. parts], null, default, parts.Sum(static p => (long)p.Bytes), cpu, 0);

        void Pack(GeometryStore<uint> store, ulong revision, uint[] source)
        {
            var form = FormOf(store);
            var bytes = new byte[BytesOf(store, form)];
            CompactVertices.Pack(source, form.Short, bytes);
            parts.Add(new(store, revision, form, bytes, bytes.Length));
        }
    }

    private void TakeLoads(DetailStream stream, long now, bool throws)
    {
        foreach (var detail in _details.Values)
        {
            if (detail.Load is not { IsCompleted: true } load) continue;
            (detail.Load, detail.Stop) = (null, null);
            if (load.IsCompletedSuccessfully)
            {
                var payload = load.Result;
                (detail.Packed, detail.Known, detail.Sent, detail.Failures) = (payload, payload.GpuBytes, false, 0);
                // A waiting frame sends it on its own terms.
                continue;
            }
            // It keeps its standby. A picture that must be complete cannot, but a game in play goes on.
            var cause = load.Exception?.InnerException;
            var error = new InvalidOperationException($"Loading {detail.Name} failed: {cause?.Message ?? "the load stopped without being asked to."}", cause);
            _detailStats = _detailStats with { Failed = _detailStats.Failed + 1 };
            stream.Error = error;
            detail.Failures++;
            if (throws)
            {
                detail.RetryAt = long.MaxValue;
                throw error;
            }
            if (detail.Failures == 1) Console.Error.WriteLine($"Mantis: {error.Message}");
            detail.RetryAt = now + Stopwatch.Frequency * (detail.Failures switch { 1 => 2, 2 => 10, _ => 60 });
        }
    }

    private void Send(StoredDetail detail, DetailPayload payload, bool urgent)
    {
        var items = payload.Chain == null
            ? payload.Parts.Select(static p => new AreaItem { Source = p.Source, Revision = p.Revision, Form = p.Form, Encoded = p.Data, Bytes = p.Bytes }).ToArray()
            : [new AreaItem { Image = detail.Image, Mips = true, Chain = payload.Chain, Format = payload.Format }];
        if (detail.Sent && payload == detail.Packed) _detailStats = _detailStats with { Returned = _detailStats.Returned + 1 };
        detail.Sent = true;
        var area = new UploadArea([]) { Work = AreaWork.Of(items), Urgent = urgent };
        _areas.Add(area);
        (detail.Next, detail.NextPayload, detail.Urgent) = (area, payload, urgent);
        if (!urgent) return;
        foreach (var part in payload.Parts) if (part.Data != null) _packed[part.Source] = part;
    }

    // Whether the levels on the GPU are the ones a detail put there.
    private bool HoldsImage(ImageKey key) => _details.TryGetValue(new(key.Image, key.Srgb), out var detail) && (detail.Shown != null || detail.Next is { Done: true });

    private void CountDetails(DetailStream stream, long now)
    {
        int missing = 0, loading = 0;
        var stats = _detailStats;
        foreach (var detail in _details.Values)
        {
            if (detail.Load != null || detail.Next != null) loading++;
            bool lacks = detail.Urgency == DetailUrgency.Visible && !detail.Urgent && !Satisfied(detail, now: true);
            if (lacks) missing++;
            if (lacks && detail.Since == 0) detail.Since = now;
            else if (!lacks && detail.Since != 0)
            {
                var time = Stopwatch.GetElapsedTime(detail.Since, now);
                detail.Since = 0;
                stats = stats with
                {
                    EndedFallbacks = stats.EndedFallbacks + 1, TotalFallback = stats.TotalFallback + time,
                    LongestFallback = time > stats.LongestFallback ? time : stats.LongestFallback
                };
            }
        }
        long gpu = DetailGpu(), cpu = DetailCpu();
        stream.Stats = _detailStats = stats with
        {
            Fallbacks = missing, Loading = loading, GpuBytes = gpu, CpuBytes = cpu,
            PeakGpuBytes = Math.Max(stats.PeakGpuBytes, gpu), PeakCpuBytes = Math.Max(stats.PeakCpuBytes, cpu)
        };
        // A world has many more details than are near at once.
        if (_detailFrame % 600 != 0) return;
        foreach (var (key, detail) in _details)
            if (detail is { Shown: null, Next: null, Load: null, Packed: null, Failures: 0, Since: 0 } && detail.Used < _detailFrame - 600) _details.Remove(key);
    }

    // Nothing asks for detail any more.
    private void DropDetails()
    {
        if (_details.Count == 0) return;
        foreach (var detail in _details.Values)
        {
            Cancel(detail);
            if (detail.Shown != null) Evict(detail);
        }
        _details.Clear();
    }

    // A failed frame lost every upload. What is still packed goes again.
    private void ResetDetails(bool closing)
    {
        foreach (var detail in _details.Values)
        {
            if (closing) detail.Stop?.Cancel();
            foreach (var area in new[] { detail.Shown, detail.Next })
                if (area != null) _areas.Remove(area);
            (detail.Shown, detail.Next, detail.NextPayload, detail.Urgent) = (null, null, null, false);
            (detail.ShownLevels, detail.ShownBytes) = (0, 0);
        }
        _packed.Clear();
        _evicted.Clear();
        if (closing) _details.Clear();
    }
}
