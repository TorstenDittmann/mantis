using System.Numerics;
using System.Runtime.CompilerServices;

namespace Mantis.Rendering;

/// <summary>
/// An oriented box that projects a decal onto the surfaces inside it. <see cref="Center"/> lies on the
/// surface and <see cref="Normal"/> points away from it, toward the side the decal is seen from. The decal
/// projects along the opposite direction. Size X spans the image from left to right, Size Y from bottom to
/// top and Size Z is the depth, centered on <see cref="Center"/>. Angle turns the image about the normal in
/// radians. With no angle, the top of the image faces world +Y, or world -Z on floors and ceilings.
/// </summary>
public readonly record struct DecalBox(Vector3 Center, Vector3 Normal, Vector3 Size, float Angle = 0)
{
    /// <summary>Maps the unit cube [-0.5, 0.5]³ to the box in world space. Box Z follows the normal.</summary>
    public Matrix4x4 World
    {
        get
        {
            Validate();
            var normal = Vector3.Normalize(Normal);
            var hint = MathF.Abs(normal.Y) > .99f ? -Vector3.UnitZ : Vector3.UnitY;
            var right = Vector3.Normalize(Vector3.Cross(hint, normal));
            var up = Vector3.Cross(normal, right);
            if (Angle != 0)
            {
                var turn = Quaternion.CreateFromAxisAngle(normal, Angle);
                right = Vector3.Transform(right, turn);
                up = Vector3.Transform(up, turn);
            }
            right *= Size.X;
            up *= Size.Y;
            normal *= Size.Z;
            return new Matrix4x4(right.X, right.Y, right.Z, 0, up.X, up.Y, up.Z, 0,
                normal.X, normal.Y, normal.Z, 0, Center.X, Center.Y, Center.Z, 1);
        }
    }

    internal void Validate()
    {
        static bool Finite(Vector3 v) => float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z);
        if (!Finite(Center) || !Finite(Normal) || Normal.LengthSquared() < 1e-12f || !float.IsFinite(Angle))
            throw new ArgumentException("Expected a finite center, a nonzero normal and a finite angle.");
        if (!Finite(Size) || Size.X <= 0 || Size.Y <= 0 || Size.Z <= 0)
            throw new ArgumentException("Expected a positive, finite decal size.");
    }
}

/// <summary>
/// How a projected decal looks and how long it lasts. Maps must use <see cref="AlphaMode.Blend"/> and
/// UV0. <see cref="Region"/> selects the decal's rectangle in the maps, so several decals can share
/// one sheet. Durations count simulation ticks.
/// </summary>
public sealed record DecalMaterial(PbrMaterial Factors, SurfaceMaps Maps)
{
    /// <summary>Origin XY and size ZW of the image in texture coordinates, origin at the top left.</summary>
    public Vector4 Region { get; init; } = new(0, 0, 1, 1);
    /// <summary>
    /// World distance that lifts the decal toward its projector, so it wins the depth test against the
    /// surface. Every vertex moves the same way, so the decal stays closed across corners.
    /// </summary>
    public float Offset { get; init; } = .002f;
    /// <summary>
    /// Cosines between the surface normal and the box normal where the decal starts to appear (X) and
    /// reaches full opacity (Y). Faces that turn away from the projector fade instead of smearing.
    /// </summary>
    public Vector2 Facing { get; init; } = new(.1f, .35f);
    /// <summary>Fraction of the box half-depth at either end over which the decal fades out.</summary>
    public float DepthFade { get; init; } = .25f;
    /// <summary>Ticks to fade in after placement. Zero appears at once.</summary>
    public int FadeIn { get; init; }
    /// <summary>Ticks from placement until the decal is gone, including <see cref="FadeOut"/>. Zero lasts until removed or evicted.</summary>
    public int Lifetime { get; init; }
    /// <summary>Ticks to fade out at the end of the lifetime or after eviction. Zero vanishes at once.</summary>
    public int FadeOut { get; init; } = 30;

    internal void Validate()
    {
        ArgumentNullException.ThrowIfNull(Maps);
        Factors.ValidateMapped();
        if (Maps.Alpha != AlphaMode.Blend || Maps.Transmits)
            throw new ArgumentException("Decal maps must blend and must not transmit.");
        for (int i = 0; i < 5; i++)
            if (Maps[i] is { TexCoord: not 0 })
                throw new ArgumentException("Decal maps read UV0.");
        static bool Unit(float n) => n is >= 0 and <= 1;
        if (!Unit(Region.X) || !Unit(Region.Y) || !(Region.Z > 0) || !(Region.W > 0)
            || Region.X + Region.Z > 1.0001f || Region.Y + Region.W > 1.0001f)
            throw new ArgumentException("Expected a decal region inside the unit square.");
        if (!float.IsFinite(Offset) || Offset < 0 || !(DepthFade is >= 0 and <= 1))
            throw new ArgumentException("Expected a finite nonnegative offset and a depth fade in [0, 1].");
        if (!(Facing.X is >= 0 and < 1) || !(Facing.Y > Facing.X && Facing.Y <= 1))
            throw new ArgumentException("Expected facing cosines with 0 <= X < Y <= 1.");
        if (FadeIn < 0 || Lifetime < 0 || FadeOut < 0 || Lifetime > 0 && FadeIn + FadeOut > Lifetime)
            throw new ArgumentException("Expected nonnegative durations with fades that fit in the lifetime.");
    }
}

/// <summary>
/// Clips surface geometry to a <see cref="DecalBox"/>. The result is a mesh in the target's own space that
/// draws with the target's model matrix, so it stays attached when the surface moves.
/// </summary>
public static class DecalProjector
{
    private readonly record struct Point(Vector3 Box, Vector3 Normal);
    private static readonly ConditionalWeakTable<Mesh, object> Projected = new();

    /// <summary>
    /// True for a mesh made by <see cref="Project"/>. Transparent sorting leaves these batches in place,
    /// so decals keep their placement order beneath other transparent layers.
    /// </summary>
    public static bool IsDecal(Mesh mesh) => mesh != null && Projected.TryGetValue(mesh, out _);

    /// <summary>
    /// Build the triangle index of a mesh now, for example on the worker that builds a breakable part. Projection then
    /// costs about the same on a large mesh as on a small one. Without this, the first projection onto a large mesh
    /// scans it and starts building the index in the background. The picture is the same either way. Meshes that are
    /// small or change in place have no index. Safe to call from any thread.
    /// </summary>
    public static void Prepare(Mesh mesh)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        TriangleIndex.Prepare(mesh);
    }

    /// <summary>
    /// Project <paramref name="material"/> onto the triangles of <paramref name="target"/> drawn with
    /// <paramref name="model"/>. Returns null when no surface facing the projector lies inside the box.
    /// A triangle faces the side its vertex normals point to, or its winding when it has none.
    /// </summary>
    public static Mesh? Project(Mesh target, in Matrix4x4 model, DecalBox box, DecalMaterial material)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(material);
        material.Validate();
        var output = new Builder(box, material, world: false);
        output.Add(target, model);
        return output.Build();
    }

    /// <summary>
    /// Collects the clipped triangles of one or more meshes. In world mode the result is in world space relative to
    /// the center of the box, so it draws with a translation to that center.
    /// </summary>
    internal sealed class Builder
    {
        private readonly DecalMaterial _material;
        private readonly bool _world;
        private readonly Vector3 _axis;
        private readonly Matrix4x4 _boxWorld, _worldToBox;
        private readonly List<Vertex> _output = [];
        private readonly List<uint> _triangles = [];

        public Builder(DecalBox box, DecalMaterial material, bool world)
        {
            (_material, _world) = (material, world);
            _boxWorld = box.World;
            if (!Matrix4x4.Invert(_boxWorld, out _worldToBox)) throw new ArgumentException("Expected an invertible decal box.");
            _axis = Vector3.Normalize(box.Normal);
        }

        public void Add(Mesh target, in Matrix4x4 model)
        {
            var material = _material;
            var axis = _axis;
            var toBox = model * _worldToBox;
            if (!Matrix4x4.Invert(model, out var worldToLocal) || !Matrix4x4.Invert(toBox, out var fromBox))
                throw new ArgumentException("Expected an invertible model matrix.");
            // Normals transform by the inverse transpose. Mirrored models reverse the winding.
            var normalMatrix = Matrix4x4.Transpose(worldToLocal);
            bool mirrored = model.GetDeterminant() < 0;
            var lift = _world ? axis * material.Offset : Vector3.TransformNormal(axis * material.Offset, worldToLocal);

            var vertices = target.Vertices;
            var indices = target.Indices;
            Span<Point> polygon = stackalloc Point[12];
            Span<Point> scratch = stackalloc Point[12];
            foreach (int t in TriangleIndex.Near(target, fromBox))
            {
                ref readonly var a = ref vertices[indices[t]];
                ref readonly var b = ref vertices[indices[t + 1]];
                ref readonly var c = ref vertices[indices[t + 2]];
                Vector3 pa = Vector3.Transform(a.Position, toBox), pb = Vector3.Transform(b.Position, toBox),
                    pc = Vector3.Transform(c.Position, toBox);
                // Reject triangles entirely outside one face of the box before any other work.
                if (pa.X < -.5f && pb.X < -.5f && pc.X < -.5f || pa.X > .5f && pb.X > .5f && pc.X > .5f
                    || pa.Y < -.5f && pb.Y < -.5f && pc.Y < -.5f || pa.Y > .5f && pb.Y > .5f && pc.Y > .5f
                    || pa.Z < -.5f && pb.Z < -.5f && pc.Z < -.5f || pa.Z > .5f && pb.Z > .5f && pc.Z > .5f)
                    continue;
                var wa = Vector3.Transform(a.Position, model);
                var face = Vector3.Cross(Vector3.Transform(b.Position, model) - wa, Vector3.Transform(c.Position, model) - wa);
                if (mirrored) face = -face;
                // Some sources wind their triangles the other way round. The normals say which side is lit.
                bool reversed = Vector3.Dot(Vector3.Cross(b.Position - a.Position, c.Position - a.Position),
                    a.Normal + b.Normal + c.Normal) < 0;
                if (reversed) face = -face;
                float area = face.Length();
                if (!(area > 0) || Vector3.Dot(face, axis) / area <= material.Facing.X) continue;

                polygon[0] = new(pa, a.Normal);
                polygon[1] = new(pb, b.Normal);
                polygon[2] = new(pc, c.Normal);
                int count = 3;
                for (int plane = 0; plane < 6 && count > 0; plane++)
                {
                    count = Clip(polygon[..count], scratch, plane);
                    scratch[..count].CopyTo(polygon);
                }
                if (count < 3) continue;

                uint first = (uint)_output.Count;
                for (int i = 0; i < count; i++)
                {
                    var p = polygon[i];
                    var world = Vector3.Normalize(Vector3.TransformNormal(p.Normal, normalMatrix) is { } n && n != Vector3.Zero
                        ? n : face);
                    float facing = Smooth(material.Facing.X, material.Facing.Y, Vector3.Dot(world, axis));
                    float depth = material.DepthFade > 0 ? Math.Clamp((.5f - MathF.Abs(p.Box.Z)) / (.5f * material.DepthFade), 0, 1) : 1;
                    var uv = new Vector2(material.Region.X + (p.Box.X + .5f) * material.Region.Z,
                        material.Region.Y + (.5f - p.Box.Y) * material.Region.W);
                    var normal = p.Normal == Vector3.Zero ? p.Normal : _world ? world : Vector3.Normalize(p.Normal);
                    var position = _world ? Vector3.TransformNormal(p.Box, _boxWorld) : Vector3.Transform(p.Box, fromBox);
                    _output.Add(new(position + lift, normal, new(1, 1, 1, facing * depth), uv));
                }
                // The decal faces the projector. World space has no mirrored model to turn it back.
                uint flip = reversed != (_world && mirrored) ? 1u : 0;
                for (uint i = 1; i + 1 < count; i++)
                    _triangles.AddRange([first, first + i + flip, first + i + 1 - flip]);
            }
        }

        public Mesh? Build()
        {
            if (_triangles.Count == 0) return null;
            var result = _output.ToArray();
            var mesh = new Mesh(result, _triangles.ToArray())
            {
                Material = _material.Factors, Maps = _material.Maps, Uv1 = Array.ConvertAll(result, v => v.UV)
            };
            Projected.Add(mesh, _material);
            return mesh;
        }
    }

    private static float Smooth(float edge0, float edge1, float x)
    {
        float t = Math.Clamp((x - edge0) / (edge1 - edge0), 0, 1);
        return t * t * (3 - 2 * t);
    }

    // Signed distance inside one face of the unit box: planes 0-5 are -X, +X, -Y, +Y, -Z, +Z.
    private static float Inside(Vector3 p, int plane) => plane switch
    {
        0 => p.X + .5f, 1 => .5f - p.X, 2 => p.Y + .5f, 3 => .5f - p.Y, 4 => p.Z + .5f, _ => .5f - p.Z
    };

    private static int Clip(ReadOnlySpan<Point> input, Span<Point> output, int plane)
    {
        int count = 0;
        for (int i = 0; i < input.Length; i++)
        {
            var current = input[i];
            var next = input[(i + 1) % input.Length];
            float dc = Inside(current.Box, plane), dn = Inside(next.Box, plane);
            if (dc >= 0) output[count++] = current;
            if (dc >= 0 != dn >= 0) output[count++] = Cut(current, dc, next, dn);
        }
        return count;
    }

    // Neighboring triangles walk a shared edge in opposite directions. Interpolating from the same
    // endpoint both times gives bit-identical points, so the decal has no cracks along mesh edges.
    private static Point Cut(Point a, float da, Point b, float db)
    {
        if (Before(b.Box, a.Box)) (a, da, b, db) = (b, db, a, da);
        float t = da / (da - db);
        return new(Vector3.Lerp(a.Box, b.Box, t), Vector3.Lerp(a.Normal, b.Normal, t));
    }

    private static bool Before(Vector3 x, Vector3 y) =>
        x.X != y.X ? x.X < y.X : x.Y != y.Y ? x.Y < y.Y : x.Z < y.Z;
}

/// <summary>A decal placed in a <see cref="DecalSet"/>. It can lie on several surfaces.</summary>
public sealed class Decal
{
    // One draw: the part of the decal on one batch instance, or on resident placements that show and hide together.
    internal sealed class Piece(Mesh mesh, string? id, ResidentVisibility? shown, BatchBounds? bounds, ResidentScene? scene = null)
    {
        public readonly Mesh Mesh = mesh;
        public readonly string? Id = id;
        public readonly ResidentScene? Scene = scene;
        public readonly ResidentVisibility? Shown = shown;
        public readonly BatchBounds? Bounds = bounds;
        public readonly DynamicInstances Slot = new(1);
    }

    internal sealed class Attachment(DecalSurface surface)
    {
        public readonly DecalSurface Surface = surface;
        // What a resident surface showed when it was projected onto. Null for other surfaces.
        public object? State;
        public List<Piece> Pieces = [];
    }

    internal Decal(DecalBox box, DecalMaterial material, int placed)
    {
        Box = box;
        Material = material;
        Placed = placed;
    }

    internal readonly List<Attachment> Attachments = [];

    // Whether the decal still lies on anything. A decal that does not keeps describing its last surface.
    internal bool Lies()
    {
        if (Attachments.Find(static a => a.Pieces.Count != 0) is not { } first) return false;
        (Target, Instance, Mesh) = (first.Surface.Target, first.Surface.Instance, first.Pieces[0].Mesh);
        return true;
    }

    /// <summary>The batch ID of the first surface the decal lies on, or null when that is resident or in world space.</summary>
    public string? Target { get; private set; }
    /// <summary>The instance of the target batch whose model matrix carries the decal.</summary>
    public int Instance { get; private set; }
    /// <summary>
    /// The clipped geometry on the first surface. It is in the target's space for a batch, and in world space relative
    /// to the center of <see cref="Box"/> otherwise.
    /// </summary>
    public Mesh Mesh { get; private set; } = null!;
    /// <summary>The clipped geometry on every surface, one mesh per draw.</summary>
    public IEnumerable<Mesh> Meshes => Attachments.SelectMany(static a => a.Pieces).Select(static p => p.Mesh);
    /// <summary>Where the decal was projected.</summary>
    public DecalBox Box { get; }
    public DecalMaterial Material { get; }
    /// <summary>The tick the decal was placed.</summary>
    public int Placed { get; }
    /// <summary>The tick eviction started its fade, or null.</summary>
    public int? Evicted { get; internal set; }

    /// <summary>The tick at which the decal disappears, or null while it lasts until removed.</summary>
    public int? Ends
    {
        get
        {
            int? end = Material.Lifetime > 0 ? Placed + Material.Lifetime : null;
            if (Evicted is int start) end = Math.Min(end ?? int.MaxValue, start + Material.FadeOut);
            return end;
        }
    }

    /// <summary>Opacity at a tick, which may be fractional, from the fade in, the lifetime and any eviction, in [0, 1].</summary>
    public float Opacity(float tick)
    {
        float age = tick - Placed;
        float opacity = Material.FadeIn > 0 ? Math.Clamp(age / Material.FadeIn, 0, 1) : age >= 0 ? 1 : 0;
        if (Ends is int end)
            opacity *= Material.FadeOut > 0 ? Math.Clamp((end - tick) / (float)Material.FadeOut, 0, 1) : tick < end ? 1 : 0;
        return opacity;
    }
}

/// <summary>
/// A bounded set of decals attached to batches by ID, to resident placements, to breakable groups or to the world. Place
/// decals from game state during a tick or a draw, then call <see cref="Submit"/> once per frame. When more than
/// <see cref="Capacity"/> decals are live, the oldest fades out over its material's FadeOut. Remove a batch's decals when
/// it is destroyed. Decals on resident surfaces leave when their surface is replaced.
/// </summary>
public sealed class DecalSet
{
    private readonly List<Decal> _decals = [];
    private readonly Dictionary<string, Batch> _targets = new(StringComparer.Ordinal);
    private readonly HashSet<ResidentScene> _shown = [];

    public DecalSet(int capacity = 64)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        Capacity = capacity;
    }

    /// <summary>Most decals that stay at full lifetime. Evicted decals fading out are not counted.</summary>
    public int Capacity { get; }
    /// <summary>Every decal still drawn, in placement order, including those fading after eviction.</summary>
    public IReadOnlyList<Decal> Decals => _decals;
    /// <summary>Decals not yet evicted.</summary>
    public int Live { get; private set; }
    /// <summary>Totals since construction: evicted by capacity, expired by lifetime and removed with their surface.</summary>
    public long EvictedCount { get; private set; }
    public long ExpiredCount { get; private set; }
    public long RemovedCount { get; private set; }
    // The latest tick at which a decal ended that is no longer here. Before it, the set lacks that decal.
    internal int LastEnd { get; private set; } = int.MinValue;

    /// <summary>
    /// Project a decal onto instance <paramref name="instance"/> of <paramref name="target"/>, which must
    /// carry an ID. Returns null when the box misses every surface that faces it.
    /// </summary>
    public Decal? Add(Batch target, DecalBox box, DecalMaterial material, int tick, int instance = 0)
    {
        if (string.IsNullOrEmpty(target.Id))
            throw new ArgumentException("Decals attach to a batch with an ID.", nameof(target));
        if ((uint)instance >= (uint)target.Instances.Length) throw new ArgumentOutOfRangeException(nameof(instance));
        return Add(target.Id, target.Mesh, target.Instances[instance].Model, box, material, tick, instance);
    }

    /// <summary>Project onto <paramref name="mesh"/> drawn with <paramref name="model"/> by the batch with ID <paramref name="target"/>.</summary>
    public Decal? Add(string target, Mesh mesh, Matrix4x4 model, DecalBox box, DecalMaterial material, int tick, int instance = 0)
    {
        ArgumentException.ThrowIfNullOrEmpty(target);
        ArgumentOutOfRangeException.ThrowIfNegative(instance);
        return Add(box, material, tick, DecalSurface.Of(target, mesh, model, instance));
    }

    /// <summary>
    /// Project one decal onto all <paramref name="surfaces"/> inside the box, for example a burn that lies on ground,
    /// road and wall. It counts once against <see cref="Capacity"/> and meets without a seam where the surfaces do.
    /// Returns null when the box misses every surface that faces it.
    /// </summary>
    public Decal? Add(DecalBox box, DecalMaterial material, int tick, params ReadOnlySpan<DecalSurface> surfaces)
    {
        ArgumentNullException.ThrowIfNull(material);
        material.Validate();
        box.Validate();
        var decal = new Decal(box, material, tick);
        foreach (var surface in surfaces)
        {
            var attachment = new Decal.Attachment(surface) { State = surface.State(required: true) };
            attachment.Pieces = surface.Project(box, material, attachment.State);
            if (attachment.Pieces.Count != 0 || surface.Reproject) decal.Attachments.Add(attachment);
        }
        if (!decal.Lies()) return null;
        Refresh();
        _decals.Add(decal);
        Live++;
        while (Live > Capacity)
        {
            var oldest = _decals.First(d => d.Evicted == null);
            oldest.Evicted = tick;
            Live--;
            EvictedCount++;
        }
        // Fading decals may briefly double the set. Beyond that the oldest disappear at once.
        int fading = _decals.Count - Live;
        for (int i = 0; fading > Capacity && i < _decals.Count; i++)
            if (_decals[i].Evicted != null)
            {
                LastEnd = Math.Max(LastEnd, _decals[i].Ends ?? int.MinValue);
                _decals.RemoveAt(i--);
                fading--;
            }
        return decal;
    }

    // Take decals off resident surfaces that no longer show what they were projected onto, or project them again.
    private void Refresh()
    {
        for (int i = _decals.Count - 1; i >= 0; i--)
        {
            var decal = _decals[i];
            foreach (var attachment in decal.Attachments)
            {
                if (!attachment.Surface.IsResident) continue;
                var state = attachment.Surface.State(required: false);
                if (ReferenceEquals(state, attachment.State)) continue;
                attachment.State = state;
                attachment.Pieces = attachment.Surface.Reproject && state != null
                    ? attachment.Surface.Project(decal.Box, decal.Material, state) : [];
            }
            if (decal.Lies()) continue;
            Drop(i);
            RemovedCount++;
        }
    }

    /// <summary>
    /// Take every decal off the batch with this ID, for example when a wall is destroyed. A decal that also lies on other
    /// surfaces stays there. Returns the number of decals that lay on it.
    /// </summary>
    public int Remove(string target)
    {
        int touched = 0;
        for (int i = _decals.Count - 1; i >= 0; i--)
        {
            if (_decals[i].Attachments.RemoveAll(a => a.Surface.Target == target) == 0) continue;
            touched++;
            if (_decals[i].Lies()) continue;
            Drop(i);
            RemovedCount++;
        }
        return touched;
    }

    public bool Remove(Decal decal)
    {
        int index = _decals.IndexOf(decal);
        if (index < 0) return false;
        Drop(index);
        RemovedCount++;
        return true;
    }

    public void Clear()
    {
        RemovedCount += _decals.Count;
        _decals.Clear();
        Live = 0;
        LastEnd = int.MinValue;
    }

    private void Drop(int index)
    {
        if (_decals[index].Evicted == null) Live--;
        _decals.RemoveAt(index);
    }

    /// <summary>
    /// Forget decals that have ended by <paramref name="tick"/>. <see cref="Submit"/> calls this.
    /// Returns the number removed.
    /// </summary>
    public int Expire(int tick)
    {
        int removed = 0;
        for (int i = _decals.Count - 1; i >= 0; i--)
        {
            if (_decals[i].Ends is not int end || tick < end) continue;
            if (_decals[i].Evicted == null) ExpiredCount++;
            LastEnd = Math.Max(LastEnd, end);
            Drop(i);
            removed++;
        }
        return removed;
    }

    /// <summary>
    /// Expire finished decals and draw the rest at <paramref name="tick"/>, which may be fractional. Call it after
    /// everything the decals lie on is in <paramref name="scene"/>, including resident scenes. A decal on a batch follows
    /// the batch's current model matrix. One on a resident surface draws while its placement is in range, and leaves in
    /// the frame that shows a replacement. A decal whose surface is absent this frame, for example culled, is skipped but
    /// kept. Decals draw in the transparent pass in placement
    /// order, after decals already submitted and before the scene's other transparent batches.
    /// <see cref="Scene.SortTransparent"/> leaves them in place. Returns the number of decals drawn.
    /// </summary>
    public int Submit(Scene scene, float tick)
    {
        ArgumentNullException.ThrowIfNull(scene);
        Expire((int)MathF.Floor(tick));
        Refresh();
        if (_decals.Count == 0) return 0;
        var batches = scene.Batches;
        _targets.Clear();
        _shown.Clear();
        int insert = batches.Count;
        for (int i = 0; i < batches.Count; i++)
        {
            var batch = batches[i];
            if (insert == batches.Count && (batch.Passes & RenderPass.Transparent) != 0 && batch.Instances.Length > 0
                && !DecalProjector.IsDecal(batch.Mesh))
                insert = i;
            if (batch.Resident is { } page) _shown.Add(page.Owner);
            if (batch.Id != null && (batch.Passes & RenderPass.Color) != 0) _targets.TryAdd(batch.Id, batch);
        }
        int drawn = 0;
        foreach (var decal in _decals)
        {
            float opacity = decal.Opacity(tick);
            if (opacity <= 0) continue;
            var color = new Vector4(1, 1, 1, opacity);
            int first = insert;
            foreach (var attachment in decal.Attachments)
            {
                Matrix4x4 model;
                if (attachment.Surface.Target is { } id)
                {
                    if (!_targets.TryGetValue(id, out var target) || attachment.Surface.Instance >= target.Instances.Length) continue;
                    model = target.Instances[attachment.Surface.Instance].Model;
                }
                else model = Matrix4x4.CreateTranslation(decal.Box.Center);
                foreach (var piece in attachment.Pieces)
                {
                    if (piece.Scene != null && !_shown.Contains(piece.Scene)) continue;
                    piece.Slot[0] = new(model, color);
                    batches.Insert(insert++, piece.Slot.Bind(piece.Mesh, RenderPass.Transparent) with
                    {
                        Id = piece.Id, Bounds = piece.Bounds, Shown = piece.Shown
                    });
                }
            }
            if (insert != first) drawn++;
        }
        return drawn;
    }
}
