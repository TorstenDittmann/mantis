using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// One surface a decal lies on, for <see cref="DecalSet.Add(DecalBox, DecalMaterial, int, ReadOnlySpan{DecalSurface})"/>.
/// See docs/decals.md#choose-a-surface.
/// </summary>
public readonly record struct DecalSurface
{
    private enum Kind { None, Batch, World, Handle, Group }

    private Kind Type { get; init; }
    private Mesh? Mesh { get; init; }
    private Matrix4x4 Model { get; init; }
    // A ResidentScene or a ResidentGroups, with the handle in it.
    private object? Owner { get; init; }
    private int Handle { get; init; }
    internal string? Target { get; private init; }
    internal int Instance { get; private init; }

    /// <summary>
    /// Project the decal again when its resident placement or group is replaced, instead of removing it there. The mark
    /// then stays on whatever the replacement still has inside the box, such as ground around a new crater, and a seek
    /// past the replacement gives the same picture as playing through it. Other surfaces ignore this.
    /// </summary>
    public bool Reproject { get; init; }

    /// <summary>An instance of a batch with an ID. The decal follows its model matrix each frame.</summary>
    public static DecalSurface Of(in Batch batch, int instance = 0)
    {
        if (string.IsNullOrEmpty(batch.Id)) throw new ArgumentException("Decals attach to a batch with an ID.", nameof(batch));
        if ((uint)instance >= (uint)batch.Instances.Length) throw new ArgumentOutOfRangeException(nameof(instance));
        return Of(batch.Id, batch.Mesh, batch.Instances[instance].Model, instance);
    }

    internal static DecalSurface Of(string target, Mesh mesh, in Matrix4x4 model, int instance)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        return new() { Type = Kind.Batch, Target = target, Mesh = mesh, Model = model, Instance = instance };
    }

    /// <summary>
    /// Everything registered under a handle of <see cref="ResidentScene.Add(Batch, float, float, BatchBounds?)"/>.
    /// The decal goes when the handle is replaced or removed.
    /// </summary>
    public static DecalSurface Of(ResidentScene scene, int handle)
    {
        ArgumentNullException.ThrowIfNull(scene);
        return new() { Type = Kind.Handle, Owner = scene, Handle = handle };
    }

    /// <summary>
    /// The colour placements of a breakable part, on every level of detail. The decal goes in the frame that shows a
    /// replacement. Cutouts, foliage and meshes with a vertex function are left out, because a mark on them would
    /// cover their gaps or stay behind when they move. A group that draws nothing yet takes no decal.
    /// </summary>
    public static DecalSurface Of(ResidentGroups groups, int group)
    {
        ArgumentNullException.ThrowIfNull(groups);
        return new() { Type = Kind.Group, Owner = groups, Handle = group };
    }

    /// <summary>
    /// Geometry in world space that the decal is not attached to. It draws in every frame, whatever the scene holds,
    /// until it ends or the game removes it.
    /// </summary>
    public static DecalSurface World(Mesh mesh, Matrix4x4 model)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        return new() { Type = Kind.World, Mesh = mesh, Model = model };
    }

    internal bool IsResident => Type is Kind.Handle or Kind.Group;

    // The cell or part that shows now, which is a new object after every replacement. Null when it draws nothing.
    internal object? State(bool required)
    {
        switch (Type)
        {
            case Kind.Handle:
                var cell = ((ResidentScene)Owner!).Find(Handle);
                return cell != null || !required ? cell : throw new ArgumentException($"The resident scene has no handle {Handle}.");
            case Kind.Group:
                bool found = ((ResidentGroups)Owner!).TryShown(Handle, out var part);
                return found || !required ? part : throw new ArgumentException($"There is no group {Handle}.");
            case Kind.None: throw new ArgumentException("Create a decal surface with DecalSurface.Of or DecalSurface.World.");
            default: return null;
        }
    }

    internal List<Decal.Piece> Project(DecalBox box, DecalMaterial material, object? state)
    {
        switch (Type)
        {
            case Kind.Batch:
                return DecalProjector.Project(Mesh!, Model, box, material) is { } mesh ? [new(mesh, Target, null, null)] : [];
            case Kind.World:
                var builder = new DecalProjector.Builder(box, material, world: true);
                builder.Add(Mesh!, Model);
                return builder.Build() is { } placed ? [new(placed, null, null, Bounds(placed, box.Center))] : [];
        }
        var pieces = new List<(ResidentScene Scene, string? Id, ResidentVisibility? Shown, DecalProjector.Builder Builder)>();
        var area = Area(box);
        if (state is ResidentPart part)
        {
            foreach (var entry in part.Entries)
                if (Solid(entry.Cell.Batch.Mesh)) Collect(entry.Scene, entry.Cell);
        }
        else if (state is ResidentScene.Cell cell) Collect((ResidentScene)Owner!, cell);
        var result = new List<Decal.Piece>();
        foreach (var (scene, id, shown, output) in pieces)
            if (output.Build() is { } mesh) result.Add(new(mesh, id, shown, Bounds(mesh, box.Center), scene));
        return result;

        void Collect(ResidentScene scene, ResidentScene.Cell cell)
        {
            var batch = cell.Batch;
            if ((batch.Passes & RenderPass.Color) == 0) return;
            var blocks = InstanceBlocks.Of(batch);
            var (center, radius) = InstanceBlocks.LocalBounds(batch.Mesh);
            for (int block = 0; block < blocks.Count; block++)
            {
                if (!Meets(blocks.Min(block), blocks.Max(block))) continue;
                int end = Math.Min(batch.Instances.Length, (block + 1) * InstanceBlocks.Size);
                for (int i = block * InstanceBlocks.Size; i < end; i++)
                {
                    var model = batch.Instances[i].Model;
                    var middle = Vector3.Transform(center, model);
                    var reach = Vector3.Abs(new(model.M11, model.M12, model.M13)) * radius.X
                        + Vector3.Abs(new(model.M21, model.M22, model.M23)) * radius.Y
                        + Vector3.Abs(new(model.M31, model.M32, model.M33)) * radius.Z;
                    // A flattened instance has no surface to project onto.
                    if (!Meets(middle - reach, middle + reach) || !Matrix4x4.Invert(model, out _)) continue;
                    var shown = ResidentVisibility.Of(cell, model);
                    int at = pieces.FindIndex(p => p.Scene == scene && p.Id == batch.Id && p.Shown == shown);
                    if (at < 0)
                    {
                        at = pieces.Count;
                        pieces.Add((scene, batch.Id, shown, new(box, material, world: true)));
                    }
                    pieces[at].Builder.Add(batch.Mesh, model);
                }
            }
        }

        bool Meets(Vector3 min, Vector3 max) => max.X >= area.Min.X && min.X <= area.Max.X && max.Y >= area.Min.Y
            && min.Y <= area.Max.Y && max.Z >= area.Min.Z && min.Z <= area.Max.Z;
    }

    private static bool Solid(Mesh mesh) => mesh.Surface != Surface.Foliage && mesh.Maps is not { Alpha: AlphaMode.Mask }
        && mesh.Shading?.Shader.Vertex == null;

    private static BatchBounds Area(DecalBox box)
    {
        var world = box.World;
        var reach = .5f * (Vector3.Abs(new(world.M11, world.M12, world.M13)) + Vector3.Abs(new(world.M21, world.M22, world.M23))
            + Vector3.Abs(new(world.M31, world.M32, world.M33)));
        // Rounding must never lose a surface that touches the box.
        reach += (Vector3.Abs(box.Center) + reach) * 1e-5f;
        return new(box.Center - reach, box.Center + reach);
    }

    private static BatchBounds Bounds(Mesh mesh, Vector3 center)
    {
        var (middle, radius) = InstanceBlocks.LocalBounds(mesh);
        return new(center + middle - radius, center + middle + radius);
    }
}
