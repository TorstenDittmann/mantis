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
    /// Project <paramref name="material"/> onto the triangles of <paramref name="target"/> drawn with
    /// <paramref name="model"/>. Returns null when no surface facing the projector lies inside the box.
    /// The cost grows with the target's triangle count. Split large static surfaces.
    /// </summary>
    public static Mesh? Project(Mesh target, in Matrix4x4 model, DecalBox box, DecalMaterial material)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(material);
        material.Validate();
        var boxWorld = box.World;
        if (!Matrix4x4.Invert(boxWorld, out var worldToBox) || !Matrix4x4.Invert(model, out var worldToLocal))
            throw new ArgumentException("Expected an invertible model matrix.");
        var toBox = model * worldToBox;
        Matrix4x4.Invert(toBox, out var fromBox);
        var axis = Vector3.Normalize(box.Normal);
        // Normals transform by the inverse transpose. Mirrored models reverse the winding.
        var normalMatrix = Matrix4x4.Transpose(worldToLocal);
        bool mirrored = model.GetDeterminant() < 0;
        var lift = Vector3.TransformNormal(axis * material.Offset, worldToLocal);

        var vertices = target.Vertices;
        var indices = target.Indices;
        if (indices.Length % 3 != 0) throw new ArgumentException("Expected three indices per triangle.", nameof(target));
        var boxed = new Vector3[vertices.Length];
        for (int i = 0; i < vertices.Length; i++) boxed[i] = Vector3.Transform(vertices[i].Position, toBox);

        List<Vertex> output = [];
        List<uint> triangles = [];
        Span<Point> polygon = stackalloc Point[12];
        Span<Point> scratch = stackalloc Point[12];
        for (int t = 0; t < indices.Length; t += 3)
        {
            uint a = indices[t], b = indices[t + 1], c = indices[t + 2];
            if (a >= vertices.Length || b >= vertices.Length || c >= vertices.Length)
                throw new ArgumentException($"Invalid index in triangle {t / 3}.", nameof(target));
            Vector3 pa = boxed[a], pb = boxed[b], pc = boxed[c];
            // Reject triangles entirely outside one face of the box before any other work.
            if (pa.X < -.5f && pb.X < -.5f && pc.X < -.5f || pa.X > .5f && pb.X > .5f && pc.X > .5f
                || pa.Y < -.5f && pb.Y < -.5f && pc.Y < -.5f || pa.Y > .5f && pb.Y > .5f && pc.Y > .5f
                || pa.Z < -.5f && pb.Z < -.5f && pc.Z < -.5f || pa.Z > .5f && pb.Z > .5f && pc.Z > .5f)
                continue;
            var wa = Vector3.Transform(vertices[a].Position, model);
            var face = Vector3.Cross(Vector3.Transform(vertices[b].Position, model) - wa,
                Vector3.Transform(vertices[c].Position, model) - wa);
            if (mirrored) face = -face;
            float area = face.Length();
            if (!(area > 0) || Vector3.Dot(face, axis) / area <= material.Facing.X) continue;

            polygon[0] = new(pa, vertices[a].Normal);
            polygon[1] = new(pb, vertices[b].Normal);
            polygon[2] = new(pc, vertices[c].Normal);
            int count = 3;
            for (int plane = 0; plane < 6 && count > 0; plane++)
            {
                count = Clip(polygon[..count], scratch, plane);
                scratch[..count].CopyTo(polygon);
            }
            if (count < 3) continue;

            uint first = (uint)output.Count;
            for (int i = 0; i < count; i++)
            {
                var p = polygon[i];
                var world = Vector3.Normalize(Vector3.TransformNormal(p.Normal, normalMatrix) is { } n && n != Vector3.Zero
                    ? n : face);
                float facing = Smooth(material.Facing.X, material.Facing.Y, Vector3.Dot(world, axis));
                float depth = material.DepthFade > 0 ? Math.Clamp((.5f - MathF.Abs(p.Box.Z)) / (.5f * material.DepthFade), 0, 1) : 1;
                var uv = new Vector2(material.Region.X + (p.Box.X + .5f) * material.Region.Z,
                    material.Region.Y + (.5f - p.Box.Y) * material.Region.W);
                var normal = p.Normal == Vector3.Zero ? p.Normal : Vector3.Normalize(p.Normal);
                output.Add(new(Vector3.Transform(p.Box, fromBox) + lift, normal, new(1, 1, 1, facing * depth), uv));
            }
            for (int i = 1; i + 1 < count; i++) triangles.AddRange([first, first + (uint)i, first + (uint)i + 1]);
        }
        if (triangles.Count == 0) return null;
        var result = output.ToArray();
        var mesh = new Mesh(result, triangles.ToArray())
        {
            Material = material.Factors, Maps = material.Maps, Uv1 = Array.ConvertAll(result, v => v.UV)
        };
        Projected.Add(mesh, material);
        return mesh;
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

/// <summary>A decal placed in a <see cref="DecalSet"/>.</summary>
public sealed class Decal
{
    internal Decal(string target, int instance, Mesh mesh, DecalMaterial material, int placed, long sequence)
    {
        Target = target;
        Instance = instance;
        Mesh = mesh;
        Material = material;
        Placed = placed;
        Sequence = sequence;
        Slot = new DynamicInstances(1);
    }

    /// <summary>The batch ID of the surface the decal is attached to.</summary>
    public string Target { get; }
    /// <summary>The instance of the target batch whose model matrix carries the decal.</summary>
    public int Instance { get; }
    /// <summary>The clipped geometry in the target's space.</summary>
    public Mesh Mesh { get; }
    public DecalMaterial Material { get; }
    /// <summary>The tick the decal was placed.</summary>
    public int Placed { get; }
    /// <summary>The tick eviction started its fade, or null.</summary>
    public int? Evicted { get; internal set; }
    internal long Sequence { get; }
    internal DynamicInstances Slot { get; }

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
/// A bounded set of decals attached to batches by ID. Place decals from game state during a tick or a
/// draw, then call <see cref="Submit"/> once per frame. When more than <see cref="Capacity"/> decals are
/// live, the oldest fades out over its material's FadeOut. Remove a surface's decals when it is destroyed.
/// </summary>
public sealed class DecalSet
{
    private readonly List<Decal> _decals = [];
    private readonly Dictionary<string, Batch> _targets = new(StringComparer.Ordinal);
    private long _sequence;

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
        var geometry = DecalProjector.Project(mesh, model, box, material);
        if (geometry == null) return null;
        var decal = new Decal(target, instance, geometry, material, tick, _sequence++);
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
                _decals.RemoveAt(i--);
                fading--;
            }
        return decal;
    }

    /// <summary>Remove every decal on a surface, for example when a wall is destroyed. Returns the count.</summary>
    public int Remove(string target)
    {
        int removed = 0;
        for (int i = _decals.Count - 1; i >= 0; i--)
        {
            if (_decals[i].Target != target) continue;
            Drop(i);
            removed++;
        }
        RemovedCount += removed;
        return removed;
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
            Drop(i);
            removed++;
        }
        return removed;
    }

    /// <summary>
    /// Expire finished decals and draw the rest at <paramref name="tick"/>, which may be fractional. Each decal follows the current
    /// model matrix of its target batch in <paramref name="scene"/>. A decal whose target is absent this
    /// frame, for example culled, is skipped but kept. Decals draw in the transparent pass in placement
    /// order, after decals already submitted and before the scene's other transparent batches.
    /// <see cref="Scene.SortTransparent"/> leaves them in place. Returns the number of decals drawn.
    /// </summary>
    public int Submit(Scene scene, float tick)
    {
        ArgumentNullException.ThrowIfNull(scene);
        Expire((int)MathF.Floor(tick));
        if (_decals.Count == 0) return 0;
        var batches = scene.Batches;
        _targets.Clear();
        int insert = batches.Count;
        for (int i = 0; i < batches.Count; i++)
        {
            var batch = batches[i];
            if (insert == batches.Count && (batch.Passes & RenderPass.Transparent) != 0 && batch.Instances.Length > 0
                && !DecalProjector.IsDecal(batch.Mesh))
                insert = i;
            if (batch.Id != null && (batch.Passes & RenderPass.Color) != 0) _targets.TryAdd(batch.Id, batch);
        }
        int drawn = 0;
        foreach (var decal in _decals)
        {
            if (!_targets.TryGetValue(decal.Target, out var target) || decal.Instance >= target.Instances.Length) continue;
            float opacity = decal.Opacity(tick);
            if (opacity <= 0) continue;
            var instance = target.Instances[decal.Instance];
            decal.Slot[0] = new(instance.Model, new(1, 1, 1, opacity));
            batches.Insert(insert + drawn++, decal.Slot.Bind(decal.Mesh, RenderPass.Transparent) with { Id = decal.Target });
        }
        return drawn;
    }
}
