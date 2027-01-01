using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// Factors and parameters a draw uses at the picked pixel. Kind is surface (a project surface shader),
/// mapped (independent textures), pbr (factors, optionally packed in the scene atlas) or basic.
/// Colors are linear RGBA. Tint is the per-instance color.
/// </summary>
public sealed record PickMaterial(string Kind, string? Name, string Surface, float[] BaseColor,
    float Metallic, float Roughness, float[] Emissive, float[] Tint, string? Shader = null,
    IReadOnlyDictionary<string, float[]>? Parameters = null, string? AlphaMode = null, bool? DoubleSided = null);

/// <summary>
/// One draw instance under a pixel. Draw indexes Scene.Batches. Stage is world, sky or overlay.
/// ObjectId is Batch.Id, then the mesh's source asset, then draw-N. Pane indexes Scene.Panes in a split screen, and is null
/// for the frame's own draws. Draw then indexes the pane's batches.
/// </summary>
public sealed record PickObject(int Draw, int Instance, string ObjectId, string Stage, MeshSource? Source,
    PickMaterial Material, int? Pane = null);

/// <summary>
/// One surface along the pixel's ray, front to back. Decision is one of visible, blended, occluded,
/// covered, backFace, alphaMask, alphaDiscard or shadowOnly.
/// </summary>
public sealed record PickLayer(PickObject Object, string Decision);

/// <summary>Exact intersection of the visible or front-most blended surface. Depth is clip-space Z over W.</summary>
public sealed record PickPoint(int Triangle, float Depth, float[] Position);

/// <summary>
/// Hit is the front-most surface that reaches the image, visible or blended, or null for the clear color.
/// Truncated means more surfaces crossed the pixel than were kept.
/// </summary>
public sealed record PickResult(int X, int Y, int Width, int Height, PickLayer? Hit, PickLayer[] Layers,
    PickPoint? Point, bool Truncated);

/// <summary>Per-pixel picking for a whole frame. Pixels index Signatures, or hold -1 for the clear color.</summary>
public sealed record PickSignature(PickLayer[] Layers, bool Truncated)
{
    public PickLayer? Hit => ScenePicker.Front(Layers);
}

public sealed record PickMap(int Width, int Height, PickObject[] Objects, PickSignature[] Signatures, int[] Pixels);

/// <summary>
/// Finds the draw behind a pixel on the CPU by intersecting a ray with every triangle of the scene, so it
/// runs without a window or GPU. Pick and Map share each per-pixel test and produce identical layers.
/// Geometry is tested at rest: shader displacement such as foliage sway is ignored. Masked textures are
/// sampled at the nearest texel of the base level, so results can differ from filtered GPU coverage at
/// cutout edges. Depth ties resolve like the renderers' less-or-equal test: the later draw wins.
/// </summary>
public static partial class ScenePicker
{
    /// <summary>Most layers reported per pixel.</summary>
    public const int MaxLayers = 6;
    /// <summary>Most hidden surfaces (occluded or covered) reported behind the visible one.</summary>
    public const int MaxHidden = 2;
    /// <summary>Largest frame Map accepts. Use Pick for single pixels in larger frames.</summary>
    public const int MaxMapPixels = 1280 * 720;

    private const byte Accepted = 0, BackFace = 1, AlphaMask = 2, AlphaDiscard = 3;
    private const int WorldStage = 0, SkyStage = 1, OverlayStage = 2;
    private static readonly string[] StageNames = ["world", "sky", "overlay"];

    /// <summary>Pick the pixel at column x and row y, counted from the top left of a width by height frame.</summary>
    public static PickResult Pick(Scene scene, int width, int height, int x, int y)
    {
        Validate(scene, width, height);
        ArgumentOutOfRangeException.ThrowIfNegative(x);
        ArgumentOutOfRangeException.ThrowIfNegative(y);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(x, width);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(y, height);
        scene.CheckPanes();
        // A later pane is copied over an earlier one.
        for (int i = scene.Panes.Count - 1; i >= 0; i--)
        {
            var (shown, area) = scene.Panes[i];
            var (left, top, columns, rows) = area.Pixels(width, height);
            if (x < left || y < top || x >= left + columns || y >= top + rows) continue;
            var over = PickView(scene, null, width, height, x, y);
            var under = PickView(shown, i, columns, rows, x - left, y - top);
            var (layers, truncated) = Stack(over.Layers, over.Truncated, under.Layers, under.Truncated);
            var hit = Front(layers);
            return new(x, y, width, height, hit, layers, hit == null ? null : hit.Object.Pane == null ? over.Point : under.Point, truncated);
        }
        return PickView(scene, null, width, height, x, y);
    }

    // What a pane shows below the frame's own interface.
    private static (PickLayer[] Layers, bool Truncated) Stack(PickLayer[] frame, bool frameTruncated, PickLayer[] pane, bool paneTruncated)
    {
        var over = frame.Where(l => l.Object.Stage == StageNames[OverlayStage]).ToList();
        if (!over.Exists(l => l.Decision == "visible"))
            return ([.. over.Concat(pane).Take(MaxLayers)], paneTruncated || frameTruncated && over.Count == frame.Length || over.Count + pane.Length > MaxLayers);
        var covered = pane.Where(l => l.Decision is "visible" or "blended" && l.Object.Stage != StageNames[SkyStage]).Take(MaxHidden);
        return ([.. over.Concat(covered.Select(l => l with { Decision = "covered" })).Take(MaxLayers)], false);
    }

    private static PickResult PickView(Scene scene, int? pane, int width, int height, int x, int y)
    {
        var walk = new Walk(scene, width, height, x, y, 1, 1);
        walk.Run();
        var layers = walk.Resolve(0, out bool truncated, out int front);
        var objects = new Dictionary<(int, int, int), PickObject>();
        var result = layers.Select(l => new PickLayer(Describe(scene, pane, l.Draw, l.Instance, l.Stage, objects), l.Decision)).ToArray();
        PickPoint? point = null;
        if (front >= 0 && layers[front].Stage != SkyStage)
        {
            var entry = layers[front];
            var (origin, direction) = walk.Ray(entry.Stage, x, y);
            var p = origin + entry.T * direction;
            var clip = Vector4.Transform(new Vector3((float)p.X, (float)p.Y, (float)p.Z),
                entry.Stage == OverlayStage ? Matrix4x4.Identity : scene.ViewProjection);
            point = new(entry.Triangle, MathF.Round(clip.Z / clip.W, 6),
                [Round((float)p.X), Round((float)p.Y), Round((float)p.Z)]);
        }
        return new(x, y, width, height, Front(result), result, point, truncated);
    }

    /// <summary>
    /// Pick every pixel of a frame up to <see cref="MaxMapPixels"/>. Pixel (x, y) is at index y * width + x.
    /// Identical layer lists share one signature.
    /// </summary>
    public static PickMap Map(Scene scene, int width, int height)
    {
        Validate(scene, width, height);
        if ((long)width * height > MaxMapPixels)
            throw new ArgumentException($"Pick maps hold at most {MaxMapPixels} pixels. Pick single pixels instead.");
        scene.CheckPanes();
        var frame = MapView(scene, null, width, height);
        if (scene.Panes.Count == 0) return frame;

        // The frame and its panes have signatures of their own. A pixel's is that of the pane below the frame's interface.
        var panes = scene.Panes.Select((p, i) =>
        {
            var place = p.Area.Pixels(width, height);
            return (Place: place, Map: MapView(p.Scene, i, place.Width, place.Height));
        }).ToArray();
        var signatures = new List<PickSignature>();
        var known = new Dictionary<(int Pane, int Over, int Under), int>();
        var pixels = new int[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int at = y * width + x, over = frame.Pixels[at], under = -1;
                int pane = Array.FindLastIndex(panes, p => x >= p.Place.X && y >= p.Place.Y
                    && x < p.Place.X + p.Place.Width && y < p.Place.Y + p.Place.Height);
                if (pane >= 0)
                {
                    var (place, map) = panes[pane];
                    under = map.Pixels[(y - place.Y) * place.Width + x - place.X];
                }
                if (!known.TryGetValue((pane, over, under), out int index))
                {
                    var top = over < 0 ? new([], false) : frame.Signatures[over];
                    if (pane >= 0)
                    {
                        var below = under < 0 ? new([], false) : panes[pane].Map.Signatures[under];
                        var (layers, truncated) = Stack(top.Layers, top.Truncated, below.Layers, below.Truncated);
                        top = new(layers, truncated);
                    }
                    index = top.Layers.Length == 0 && !top.Truncated ? -1 : signatures.Count;
                    if (index >= 0) signatures.Add(top);
                    known.Add((pane, over, under), index);
                }
                pixels[at] = index;
            }
        PickObject[] objects = [.. signatures.SelectMany(s => s.Layers).Select(l => l.Object).Distinct<PickObject>(ReferenceEqualityComparer.Instance)];
        return new(width, height, objects, [.. signatures], pixels);
    }

    private static PickMap MapView(Scene scene, int? pane, int width, int height)
    {
        var walk = new Walk(scene, width, height, 0, 0, width, height);
        walk.Run();
        var objects = new Dictionary<(int, int, int), PickObject>();
        var objectIndex = new Dictionary<PickObject, int>(ReferenceEqualityComparer.Instance);
        var signatures = new List<PickSignature>();
        var known = new Dictionary<string, int>(StringComparer.Ordinal);
        var pixels = new int[width * height];
        var key = new System.Text.StringBuilder();
        for (int i = 0; i < pixels.Length; i++)
        {
            var layers = walk.Resolve(i, out bool truncated, out _);
            if (layers.Count == 0 && !truncated)
            {
                pixels[i] = -1;
                continue;
            }
            key.Clear().Append(truncated ? 'T' : 'F');
            foreach (var l in layers)
                key.Append(l.Draw).Append(',').Append(l.Instance).Append(',').Append(l.Stage).Append(',').Append(l.Decision).Append(';');
            string text = key.ToString();
            if (!known.TryGetValue(text, out int index))
            {
                index = signatures.Count;
                known.Add(text, index);
                signatures.Add(new(layers.Select(l =>
                {
                    var o = Describe(scene, pane, l.Draw, l.Instance, l.Stage, objects);
                    objectIndex.TryAdd(o, objectIndex.Count);
                    return new PickLayer(o, l.Decision);
                }).ToArray(), truncated));
            }
            pixels[i] = index;
        }
        var table = new PickObject[objectIndex.Count];
        foreach (var (o, i) in objectIndex) table[i] = o;
        return new(width, height, table, [.. signatures], pixels);
    }

    /// <summary>
    /// Describe a draw of the scene as a pick would, for example the draw an object ID capture names.
    /// Sky surfaces report the sky stage and overlays the overlay stage.
    /// </summary>
    public static PickObject DescribeDraw(Scene scene, int draw, int instance = 0)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentOutOfRangeException.ThrowIfNegative(draw);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(draw, scene.Batches.Count);
        var batch = scene.Batches[draw];
        ArgumentOutOfRangeException.ThrowIfNegative(instance);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(instance, batch.Instances.Length);
        int stage = (batch.Passes & RenderPass.Overlay) != 0 ? OverlayStage
            : batch.Mesh.Surface == Surface.Sky ? SkyStage : WorldStage;
        return Describe(scene, null, draw, instance, stage, []);
    }

    internal static PickLayer? Front(PickLayer[] layers) =>
        layers.FirstOrDefault(l => l.Decision is "visible" or "blended");

    private static void Validate(Scene scene, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
    }

    private static float Round(float value) => MathF.Round(value, 5);

    private static PickObject Describe(Scene scene, int? pane, int draw, int instance, int stage,
        Dictionary<(int, int, int), PickObject> cache)
    {
        if (cache.TryGetValue((draw, instance, stage), out var known)) return known;
        var batch = scene.Batches[draw];
        var mesh = batch.Mesh;
        var source = mesh.Source;
        string id = batch.Id ?? source?.Asset ?? $"draw-{draw}";
        var o = new PickObject(draw, instance, id, StageNames[stage], source,
            DescribeMaterial(scene, mesh, batch.Instances[instance].Color, stage), pane);
        cache.Add((draw, instance, stage), o);
        return o;
    }

    private static PickMaterial DescribeMaterial(Scene scene, Mesh mesh, Vector4 tint, int stage)
    {
        static float[] Four(Vector4 v) => [Round(v.X), Round(v.Y), Round(v.Z), Round(v.W)];
        string surface = mesh.Surface.ToString();
        surface = char.ToLowerInvariant(surface[0]) + surface[1..];
        bool lit = stage == WorldStage && scene.Lighting.HasValue;
        if (!lit || mesh.Material is not PbrMaterial factors)
            return new("basic", mesh.Source?.Material, surface, Four(Vector4.One), 0, 1, [0, 0, 0], Four(tint));
        float[] emissive = [Round(factors.Emissive.X), Round(factors.Emissive.Y), Round(factors.Emissive.Z)];
        var maps = mesh.Maps;
        string alpha = maps?.Alpha.ToString() ?? "Opaque";
        if (mesh.Shading is { } shading)
        {
            var parameters = new Dictionary<string, float[]>(StringComparer.Ordinal);
            for (int i = 0; i < shading.Shader.Parameters.Count; i++)
                parameters[shading.Shader.Parameters[i]] = Four(shading.Values[i]);
            return new("surface", mesh.Source?.Material, surface, Four(factors.BaseColor), Round(factors.Metallic),
                Round(factors.Roughness), emissive, Four(tint), shading.Shader.Name, parameters,
                maps != null ? char.ToLowerInvariant(alpha[0]) + alpha[1..] : null, maps?.DoubleSided);
        }
        return new(maps != null ? "mapped" : "pbr", mesh.Source?.Material, surface, Four(factors.BaseColor),
            Round(factors.Metallic), Round(factors.Roughness), emissive, Four(tint),
            AlphaMode: maps != null ? char.ToLowerInvariant(alpha[0]) + alpha[1..] : null, DoubleSided: maps?.DoubleSided);
    }

    // One candidate surface. A draw instance keeps only its nearest accepted hit and its nearest
    // rejected hit in each pixel, so a closed mesh does not fill the list with its own back.
    private struct Entry
    {
        public float T;
        public int Draw, Instance, Triangle;
        public byte Stage, Kind;
    }

    private readonly record struct Layer(int Draw, int Instance, int Stage, string Decision, float T, int Triangle);

    private sealed class Walk
    {
        private const int Slots = MaxLayers + 1;
        private readonly Scene _scene;
        private readonly LodProjection _lod;
        private readonly int _width, _height, _left, _top, _columns, _rows;
        private readonly Entry[] _world, _overlay;
        private readonly byte[] _worldCount, _overlayCount;
        private readonly bool[] _worldFull, _overlayFull;
        private readonly bool _cameraValid;
        private readonly Matrix4x4 _inverse;
        private readonly Vector3D[] _origins, _directions;

        // Solid keeps only opaque draws, for Facing.
        private readonly bool _solid;

        public Walk(Scene scene, int width, int height, int left, int top, int columns, int rows, bool solid = false)
        {
            _solid = solid;
            _scene = scene;
            _lod = LodProjection.Create(scene.ViewProjection, width, height, scene.LodPixelError);
            _width = width;
            _height = height;
            _left = left;
            _top = top;
            _columns = columns;
            _rows = rows;
            int n = columns * rows;
            _world = new Entry[n * Slots];
            _overlay = new Entry[n * 2];
            _worldCount = new byte[n];
            _overlayCount = new byte[n];
            _worldFull = new bool[n];
            _overlayFull = new bool[n];
            _cameraValid = Matrix4x4.Invert(scene.ViewProjection, out _inverse) && Finite(_inverse);
            // Cache world rays for the window. Pick and Map compute each one with the same arithmetic.
            _origins = new Vector3D[_cameraValid ? n : 0];
            _directions = new Vector3D[_origins.Length];
            for (int i = 0; i < _origins.Length; i++)
                (_origins[i], _directions[i]) = Compute(WorldStage, left + i % columns, top + i / columns);
        }

        public void Run()
        {
            for (int draw = 0; draw < _scene.Batches.Count; draw++)
            {
                var batch = _scene.Batches[draw];
                var mesh = batch.Mesh;
                if (mesh?.Vertices == null || mesh.Indices == null || batch.Instances == null) continue;
                // Interface draws encode panels and glyphs in their instances. UI widgets do their own hit tests.
                if (mesh.Ui != null) continue;
                bool overlay = batch.Passes.HasFlag(RenderPass.Overlay);
                bool world = (batch.Passes & ~RenderPass.Overlay) != 0;
                bool sky = mesh.Surface == Surface.Sky && _scene.Lighting.HasValue;
                if (_solid && (sky || !world || !Solid(batch))) continue;
                if (world && _cameraValid) Draw(draw, batch, sky ? SkyStage : WorldStage);
                if (overlay && !_solid) Draw(draw, batch, OverlayStage);
            }
        }

        private static bool Solid(Batch batch) =>
            (batch.Passes & RenderPass.Color) != 0 && (batch.Passes & RenderPass.Transparent) == 0
            && (batch.Mesh.Maps?.Alpha ?? AlphaMode.Opaque) == AlphaMode.Opaque
            && batch.Mesh.Shading?.State is not { Blend: not (MaterialBlend.Pass or MaterialBlend.Opaque) }
            // Its program places a particle or bends the geometry far from where it lies at rest.
            && batch.Bounds == null;

        /// <summary>The nearest surface of a pixel, in a walk over solid draws. Null where there is none.</summary>
        public (int Draw, int Instance, bool Back, bool Averted)? Nearest(int pixel)
        {
            if (_worldCount[pixel] == 0) return null;
            var e = _world[pixel * Slots];
            if (e.Kind == BackFace)
            {
                // A sheet with a front on both sides hides nothing, and neither does a back that lies on another surface.
                int next = 1;
                while (next < _worldCount[pixel] && _world[pixel * Slots + next].Kind != Accepted) next++;
                if (next == _worldCount[pixel] || _world[pixel * Slots + next].T - e.T > .01f * e.T) return (e.Draw, e.Instance, true, false);
                e = _world[pixel * Slots + next];
            }
            var batch = _scene.Batches[e.Draw];
            var vertices = batch.Mesh.Skin?.Deformed() ?? batch.Mesh.Vertices;
            var indices = batch.Mesh.Indices;
            var normal = vertices[indices[3 * e.Triangle]].Normal + vertices[indices[3 * e.Triangle + 1]].Normal + vertices[indices[3 * e.Triangle + 2]].Normal;
            var model = batch.Instances[e.Instance].Model;
            model.M44 = 1;
            // The shader turns the normals of a mapped surface that shows its back, and a vertex function may make its own.
            if (batch.Mesh.Maps != null || batch.Mesh.Shading?.Shader.Vertex != null || normal == Vector3.Zero || !Matrix4x4.Invert(model, out var inverse)) return (e.Draw, e.Instance, false, false);
            var (_, direction) = Ray(WorldStage, _left + pixel % _columns, _top + pixel / _columns);
            var world = Vector3.Normalize(Vector3.TransformNormal(normal, Matrix4x4.Transpose(inverse)));
            var away = Vector3.Normalize(new((float)direction.X, (float)direction.Y, (float)direction.Z));
            return (e.Draw, e.Instance, false, Vector3.Dot(world, away) > .3f);
        }

        /// <summary>The nearest surface that is drawn at a pixel, in a walk over solid draws.</summary>
        public (Vector3 At, bool Level)? Standing(int pixel)
        {
            for (int i = 0; i < _worldCount[pixel]; i++)
            {
                var e = _world[pixel * Slots + i];
                if (e.Kind != Accepted) continue;
                var batch = _scene.Batches[e.Draw];
                var vertices = batch.Mesh.Skin?.Deformed() ?? batch.Mesh.Vertices;
                var model = batch.Instances[e.Instance].Model;
                if (batch.Resident != null) model.M44 = 1;
                Vector3 Corner(int n) => Vector3.Transform(vertices[batch.Mesh.Indices[3 * e.Triangle + n]].Position, model);
                var (origin, direction) = Ray(WorldStage, _left + pixel % _columns, _top + pixel / _columns);
                var at = origin + e.T * direction;
                var up = Vector3.Cross(Corner(1) - Corner(0), Corner(2) - Corner(0));
                return (new((float)at.X, (float)at.Y, (float)at.Z), MathF.Abs(up.Y) > .7f * up.Length());
            }
            return null;
        }

        public (Vector3D Origin, Vector3D Direction) Ray(int stage, int x, int y)
        {
            if (stage == OverlayStage || !_cameraValid) return Compute(stage, x, y);
            int i = (y - _top) * _columns + (x - _left);
            return (_origins[i], _directions[i]);
        }

        private (Vector3D Origin, Vector3D Direction) Compute(int stage, int x, int y)
        {
            double nx = (x + .5) / _width * 2 - 1, ny = 1 - (y + .5) / _height * 2;
            if (stage == OverlayStage) return (new(nx, ny, 0), new(0, 0, 1));
            var near = Unproject(nx, ny, 0);
            var far = Unproject(nx, ny, 1);
            return (near, far - near);
        }

        private Vector3D Unproject(double x, double y, double z)
        {
            ref readonly var m = ref _inverse;
            double px = x * m.M11 + y * m.M21 + z * m.M31 + m.M41;
            double py = x * m.M12 + y * m.M22 + z * m.M32 + m.M42;
            double pz = x * m.M13 + y * m.M23 + z * m.M33 + m.M43;
            double pw = x * m.M14 + y * m.M24 + z * m.M34 + m.M44;
            return new(px / pw, py / pw, pz / pw);
        }

        private void Draw(int draw, Batch batch, int stage)
        {
            var mesh = batch.Mesh;
            // A GPU pose is picked as the hosts draw it.
            var vertices = mesh.Skin?.Deformed() ?? mesh.Vertices;
            var indices = mesh.Indices;
            var view = stage == OverlayStage ? Matrix4x4.Identity : _scene.ViewProjection;
            bool shaded = stage == WorldStage && _scene.Lighting.HasValue;
            var maps = shaded && mesh.Material.HasValue ? mesh.Maps : null;
            bool cull = maps is { DoubleSided: false };
            // The faces a surface material leaves out. A batch that mixes mirrored instances with others draws both.
            var faces = shaded && mesh.Shading is { } shading && InstanceBlocks.Of(batch).Orientation != 0 ? shading.State.Cull : MaterialCull.None;
            bool mask = maps is { Alpha: AlphaMode.Mask };
            // A surface shader receives the instance color as a parameter. It does not scale coverage.
            bool shadedTint = maps != null && mesh.Shading != null;
            // Overlays and unlit worlds use the basic shader, which discards texels below 1% alpha.
            bool discard = !shaded && stage != SkyStage;
            var camera = _scene.Lighting.GetValueOrDefault().EyeTime;
            if (batch.Shown is { } shown && !shown.InRange(new(camera.X, camera.Y, camera.Z), _lod)) return;
            int nextBlock = 0;
            for (int instance = 0; instance < batch.Instances.Length; instance++)
            {
                if (batch.Resident is { Ranged: true } page)
                {
                    if (nextBlock + 1 < page.BlockCount && instance == page.Blocks[nextBlock + 1].First) nextBlock++;
                    ref readonly var block = ref page.Blocks[nextBlock];
                    if ((page.PerInstance || instance == block.First) &&
                        !page.InRange(block, new(camera.X, camera.Y, camera.Z), _lod, instance))
                    {
                        if (!page.PerInstance) instance += block.Count - 1;
                        continue;
                    }
                }
                var item = batch.Instances[instance];
                var model = item.Model;
                if (batch.Resident != null) model.M44 = 1;
                if (!Finite(model)) continue;
                bool mirrored = Determinant3(model) < 0;
                var clipTransform = model * view;
                for (int j = 0; j + 2 < indices.Length; j += 3)
                {
                    uint ia = indices[j], ib = indices[j + 1], ic = indices[j + 2];
                    if (ia >= vertices.Length || ib >= vertices.Length || ic >= vertices.Length) continue;
                    var a = vertices[ia].Position;
                    var b = vertices[ib].Position;
                    var c = vertices[ic].Position;
                    var pa = Vector4.Transform(a, clipTransform);
                    var pb = Vector4.Transform(b, clipTransform);
                    var pc = Vector4.Transform(c, clipTransform);
                    if (!Bounds(pa, pb, pc, stage, out int x0, out int y0, out int x1, out int y1)) continue;
                    var wa = Vector3D.From(Vector3.Transform(a, model));
                    var wb = Vector3D.From(Vector3.Transform(b, model));
                    var wc = Vector3D.From(Vector3.Transform(c, model));
                    var e1 = wb - wa;
                    var e2 = wc - wa;
                    for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        var (origin, direction) = Ray(stage, x, y);
                        if (!Intersect(origin, direction, wa, e1, e2, stage == SkyStage, out double t, out double u, out double v, out double det))
                            continue;
                        byte kind = Accepted;
                        // Determinant sign gives the window winding. Mirrored instances flip the front face.
                        bool back = det > 0 == mirrored;
                        if (cull && back || faces == MaterialCull.Back && back || faces == MaterialCull.Front && !back) kind = BackFace;
                        else if (mask || discard)
                        {
                            float alpha = Alpha(mesh, vertices[ia], vertices[ib], vertices[ic], ia, ib, ic,
                                (float)u, (float)v, shadedTint ? Vector4.One : item.Color, maps, discard);
                            if (mask && alpha < maps!.Cutoff) kind = AlphaMask;
                            else if (discard && alpha < .01f) kind = AlphaDiscard;
                        }
                        Offer((y - _top) * _columns + (x - _left), new Entry
                        {
                            T = stage == SkyStage ? float.MaxValue : (float)t, Draw = draw, Instance = instance,
                            Triangle = j / 3, Stage = (byte)stage, Kind = kind
                        });
                    }
                }
            }
        }

        private float Alpha(Mesh mesh, in Vertex a, in Vertex b, in Vertex c, uint ia, uint ib, uint ic,
            float u, float v, Vector4 tint, SurfaceMaps? maps, bool basic)
        {
            float w = 1 - u - v;
            float alpha = (w * a.Color.W + u * b.Color.W + v * c.Color.W) * tint.W;
            if (basic)
            {
                var uv = w * a.UV + u * b.UV + v * c.UV;
                return alpha * Texel(_scene.Texture, uv, clamp: true);
            }
            alpha *= mesh.Material!.Value.BaseColor.W;
            if (maps!.BaseColor is not { } map) return alpha;
            var coord = map.TexCoord == 1 && mesh.Uv1 is { } uv1 && uv1.Length == mesh.Vertices.Length
                ? w * uv1[ia] + u * uv1[ib] + v * uv1[ic]
                : w * a.UV + u * b.UV + v * c.UV;
            return alpha * Texel(map.Image, coord, clamp: false, map.WrapS, map.WrapT);
        }

        private static float Texel(Atlas image, Vector2 uv, bool clamp, int wrapS = 33071, int wrapT = 33071)
        {
            if (image.Width <= 0 || image.Height <= 0 || image.Pixels.Length < image.Width * image.Height * 4) return 1;
            int x = Wrap(uv.X, image.Width, clamp ? 33071 : wrapS);
            int y = Wrap(uv.Y, image.Height, clamp ? 33071 : wrapT);
            return image.Pixels[(y * image.Width + x) * 4 + 3] / 255f;

            static int Wrap(float coordinate, int size, int mode)
            {
                if (!float.IsFinite(coordinate)) return 0;
                double texel = Math.Floor(coordinate * (double)size);
                if (mode == 10497) texel -= Math.Floor(texel / size) * size;
                else if (mode == 33648)
                {
                    double period = Math.Floor(texel / size);
                    texel -= period * size;
                    if (((long)period & 1) != 0) texel = size - 1 - texel;
                }
                return (int)Math.Clamp(texel, 0, size - 1);
            }
        }

        // Pixel rectangle that can contain a hit, clipped to this walk's window. Hits lie beyond the near
        // plane, so clip the triangle there first. The ray test is exact. These bounds only skip work.
        private bool Bounds(Vector4 a, Vector4 b, Vector4 c, int stage, out int x0, out int y0, out int x1, out int y1)
        {
            x0 = _left; y0 = _top; x1 = _left + _columns - 1; y1 = _top + _rows - 1;
            if (!Finite(a) || !Finite(b) || !Finite(c)) return false;
            bool depth = stage != SkyStage;
            if ((Outside(a, depth) & Outside(b, depth) & Outside(c, depth)) != 0) return false;
            Span<Vector4> polygon = [a, b, c, default];
            int count = 3;
            if (Near(a, depth) < 0 || Near(b, depth) < 0 || Near(c, depth) < 0)
            {
                Span<Vector4> input = [a, b, c];
                count = 0;
                for (int i = 0; i < 3; i++)
                {
                    var from = input[i];
                    var to = input[(i + 1) % 3];
                    double da = Near(from, depth), db = Near(to, depth);
                    if (da >= 0) polygon[count++] = from;
                    if (da >= 0 != db >= 0)
                    {
                        float s = (float)(da / (da - db));
                        polygon[count++] = from + s * (to - from);
                    }
                }
                if (count < 3) return false;
            }
            double minX = double.MaxValue, maxX = double.MinValue, minY = double.MaxValue, maxY = double.MinValue;
            for (int i = 0; i < count; i++)
            {
                var p = polygon[i];
                // Rounding at the clipped edge can leave W near zero. Fall back to the whole window.
                if (!(p.W > 1e-7f)) return true;
                double x = (double)p.X / p.W, y = (double)p.Y / p.W;
                minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
                minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
            }
            // Pixel centers sit at (x + 0.5) / width * 2 - 1. Pad by a pixel for rounding.
            x0 = Math.Max(x0, (int)Math.Clamp(Math.Floor((minX + 1) * .5 * _width - .5) - 1, -1, _width));
            x1 = Math.Min(x1, (int)Math.Clamp(Math.Ceiling((maxX + 1) * .5 * _width - .5) + 1, -1, _width));
            y0 = Math.Max(y0, (int)Math.Clamp(Math.Floor((1 - maxY) * .5 * _height - .5) - 1, -1, _height));
            y1 = Math.Min(y1, (int)Math.Clamp(Math.Ceiling((1 - minY) * .5 * _height - .5) + 1, -1, _height));
            return x0 <= x1 && y0 <= y1;
        }

        // Signed distance to the near plane. Sky draws ignore depth, so only the eye plane applies.
        private static double Near(Vector4 p, bool depth) => depth ? p.Z : p.W - 1e-6;

        private static int Outside(Vector4 p, bool depth) => (p.X < -p.W ? 1 : 0) | (p.X > p.W ? 2 : 0)
            | (p.Y < -p.W ? 4 : 0) | (p.Y > p.W ? 8 : 0)
            | (depth && p.Z < 0 ? 16 : 0) | (depth && p.Z > p.W ? 32 : 0);

        // Möller-Trumbore in double precision. World rays run from the near plane (t = 0) to the far
        // plane (t = 1). Sky geometry is drawn at the far plane, so its rays are unbounded.
        private static bool Intersect(Vector3D origin, Vector3D direction, Vector3D a, Vector3D e1, Vector3D e2,
            bool unbounded, out double t, out double u, out double v, out double det)
        {
            t = u = v = 0;
            var p = Vector3D.Cross(direction, e2);
            det = Vector3D.Dot(e1, p);
            if (!(Math.Abs(det) > 1e-30)) return false;
            double inverse = 1 / det;
            var s = origin - a;
            u = Vector3D.Dot(s, p) * inverse;
            if (u < 0 || u > 1) return false;
            var q = Vector3D.Cross(s, e1);
            v = Vector3D.Dot(direction, q) * inverse;
            if (v < 0 || u + v > 1) return false;
            t = Vector3D.Dot(e2, q) * inverse;
            return t >= 0 && (unbounded || t <= 1);
        }

        // Keep the nearest entries per pixel in a fixed array. Ordering is a total order on
        // (T, later draw, later instance, kind), so the result does not depend on visiting order.
        private void Offer(int pixel, in Entry entry)
        {
            bool overlay = entry.Stage == OverlayStage;
            var list = overlay ? _overlay : _world;
            var counts = overlay ? _overlayCount : _worldCount;
            int slots = overlay ? 2 : Slots;
            int start = pixel * slots, count = counts[pixel];
            bool rejected = entry.Kind != Accepted;
            for (int i = 0; i < count; i++)
            {
                ref var e = ref list[start + i];
                if (e.Draw != entry.Draw || e.Instance != entry.Instance || e.Stage != entry.Stage || (e.Kind != Accepted) != rejected)
                    continue;
                if (!Before(entry, e)) return;
                // Remove the farther copy, then insert below.
                Array.Copy(list, start + i + 1, list, start + i, count - i - 1);
                count--;
                break;
            }
            if (count == slots)
            {
                if (!Before(entry, list[start + count - 1]))
                {
                    (overlay ? _overlayFull : _worldFull)[pixel] = true;
                    return;
                }
                count--;
                (overlay ? _overlayFull : _worldFull)[pixel] = true;
            }
            int at = count;
            while (at > 0 && Before(entry, list[start + at - 1]))
            {
                list[start + at] = list[start + at - 1];
                at--;
            }
            list[start + at] = entry;
            counts[pixel] = (byte)(count + 1);
        }

        private static bool Before(in Entry a, in Entry b)
        {
            if (a.T != b.T) return a.T < b.T;
            if (a.Draw != b.Draw) return a.Draw > b.Draw;
            if (a.Instance != b.Instance) return a.Instance > b.Instance;
            if (a.Kind != b.Kind) return a.Kind < b.Kind;
            return a.Triangle > b.Triangle;
        }

        public List<Layer> Resolve(int pixel, out bool truncated, out int front)
        {
            var result = new List<Layer>();
            front = -1;
            bool covered = false;
            int overlayCount = _overlayCount[pixel];
            for (int i = 0; i < overlayCount; i++)
            {
                var e = _overlay[pixel * 2 + i];
                string? decision = Decide(e, covered: false, ref covered);
                if (decision != null) Add(e, decision, ref front, result);
            }
            truncated = _overlayFull[pixel] && !covered;
            bool overlayOnTop = covered;
            covered = false;
            int count = _worldCount[pixel], hiddenLayers = 0;
            for (int i = 0; i < count && result.Count < MaxLayers; i++)
            {
                var e = _world[pixel * Slots + i];
                string? decision = Decide(e, overlayOnTop, ref covered);
                if (decision is "occluded" or "covered" && ++hiddenLayers > MaxHidden) break;
                if (decision != null) Add(e, decision, ref front, result);
            }
            // A full list without an opaque surface may have dropped the visible one.
            truncated |= _worldFull[pixel] && !covered && !overlayOnTop;
            return result;
        }

        private static void Add(in Entry e, string decision, ref int front, List<Layer> result)
        {
            if (front < 0 && decision is "visible" or "blended") front = result.Count;
            result.Add(new(e.Draw, e.Instance, e.Stage, decision, e.T, e.Triangle));
        }

        // covered becomes true after the first opaque surface that writes depth. Rejected and
        // shadow-only surfaces behind it are omitted. Surfaces behind it are occluded.
        private string? Decide(in Entry e, bool covered, ref bool hidden)
        {
            var passes = _scene.Batches[e.Draw].Passes;
            bool transparent = e.Stage != OverlayStage && passes.HasFlag(RenderPass.Transparent);
            bool drawn = e.Stage == OverlayStage || (passes & (RenderPass.Color | RenderPass.Transparent)) != 0;
            if (e.Kind != Accepted || !drawn)
            {
                if (hidden || covered) return null;
                return !drawn ? "shadowOnly" : e.Kind switch { BackFace => "backFace", AlphaMask => "alphaMask", _ => "alphaDiscard" };
            }
            if (covered) return e.Stage == SkyStage ? null : "covered";
            if (hidden) return e.Stage == SkyStage ? null : "occluded";
            if (transparent) return "blended";
            hidden = true;
            return "visible";
        }
    }

    private static bool Finite(Vector4 v) => Vector4.AllWhereAllBitsSet(Vector4.IsFinite(v));
    private static bool Finite(in Matrix4x4 m) =>
        Finite(new Vector4(m.M11, m.M12, m.M13, m.M14)) && Finite(new Vector4(m.M21, m.M22, m.M23, m.M24)) &&
        Finite(new Vector4(m.M31, m.M32, m.M33, m.M34)) && Finite(new Vector4(m.M41, m.M42, m.M43, m.M44));

    private static float Determinant3(in Matrix4x4 m) =>
        m.M11 * (m.M22 * m.M33 - m.M23 * m.M32) - m.M12 * (m.M21 * m.M33 - m.M23 * m.M31)
        + m.M13 * (m.M21 * m.M32 - m.M22 * m.M31);

    private readonly record struct Vector3D(double X, double Y, double Z)
    {
        public static Vector3D From(Vector3 v) => new(v.X, v.Y, v.Z);
        public static Vector3D operator -(Vector3D a, Vector3D b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vector3D operator +(Vector3D a, Vector3D b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vector3D operator *(double s, Vector3D a) => new(s * a.X, s * a.Y, s * a.Z);
        public static double Dot(Vector3D a, Vector3D b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        public static Vector3D Cross(Vector3D a, Vector3D b) =>
            new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
    }
}
