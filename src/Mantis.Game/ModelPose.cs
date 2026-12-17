using System.Numerics;
using Mantis.Rendering;

namespace Mantis.Game;

/// <summary>
/// A reusable pose for one visible copy of a model. Edits are coalesced until AppendTo
/// or GetWorld. Consume submitted batches before the next synchronization. For immutable
/// snapshots or static culling use ModelScene.Instantiate instead.
/// </summary>
public sealed class ModelPose
{
    private readonly ModelScene _model;
    private readonly int[] _order;
    private readonly Matrix4x4[] _locals, _worlds;
    private readonly bool[] _dirty;
    private readonly int[] _edits;
    private readonly (int Index, Matrix4x4 World)[] _changes;
    private int _editCount;
    private readonly Batch[] _batches;
    private readonly (int First, DynamicInstances? Buffer, bool Bound)[] _draws;

    public Matrix4x4 Placement { get; private set; } = Matrix4x4.Identity;

    internal ModelPose(ModelScene model, int[] order, Batch[] rest)
    {
        _model = model;
        _order = order;
        int count = model.Nodes.Count;
        _locals = new Matrix4x4[count];
        _worlds = new Matrix4x4[count];
        _dirty = new bool[count];
        _edits = new int[order.Length];
        _changes = new (int, Matrix4x4)[order.Length];
        foreach (int index in order)
        {
            _locals[index] = model.Nodes[index].Local;
            _worlds[index] = model.Nodes[index].World;
        }

        // Keep sharing authored arrays until a node moves. Reserve one private buffer
        // per drawable node now, so even its first update needs no new storage.
        _batches = (Batch[])rest.Clone();
        _draws = new (int, DynamicInstances?, bool)[count];
        for (int i = 0; i < rest.Length; i++)
        {
            int index = model.Primitives[i].NodeIndex;
            if (_draws[index].Buffer == null)
                _draws[index] = (i, new DynamicInstances(rest[i].Instances), false);
        }
    }

    public Matrix4x4 GetLocal(int index)
    {
        ValidateNode(index);
        return _locals[index];
    }

    public Matrix4x4 GetWorld(int index)
    {
        ValidateNode(index);
        Synchronize();
        return _worlds[index];
    }

    public void SetLocal(int index, Matrix4x4 local)
    {
        ValidateNode(index);
        if (local == _locals[index]) return;
        if (!ModelScene.Valid(local))
            throw new ArgumentException("Expected an invertible finite affine transform.", nameof(local));
        _locals[index] = local;
        Queue(index);
    }

    public void SetPlacement(Matrix4x4 placement)
    {
        if (placement == Placement) return;
        if (!ModelScene.Valid(placement))
            throw new ArgumentException("Expected an invertible finite affine placement.", nameof(placement));
        Placement = placement;
        foreach (int index in _order)
            if (_model.Nodes[index].Parent < 0) Queue(index);
    }

    /// <summary>Restore the authored local transforms and identity placement.</summary>
    public void Reset()
    {
        SetPlacement(Matrix4x4.Identity);
        foreach (int index in _order) SetLocal(index, _model.Nodes[index].Local);
    }

    /// <summary>
    /// Report a node and its descendants under one object ID when picked, such as a key of Game.State.
    /// Draws default to their node names. Pass null to restore them.
    /// </summary>
    public void Label(int index, string? objectId)
    {
        ValidateNode(index);
        if (objectId != null) ArgumentException.ThrowIfNullOrWhiteSpace(objectId);
        Visit(index);

        void Visit(int node)
        {
            for (int j = 0; j < _batches.Length; j++)
                if (_model.Primitives[j].NodeIndex == node)
                    _batches[j] = _batches[j] with { Id = objectId ?? _model.Nodes[node].Name };
            foreach (int child in _model.Nodes[node].Children) Visit(child);
        }
    }

    /// <summary>Append live batches in authored order. Reuse the scene list to avoid capacity growth.</summary>
    public void AppendTo(Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        Synchronize();
        scene.Batches.AddRange(_batches);
    }

    private void ValidateNode(int index)
    {
        if ((uint)index >= _locals.Length || !_model.Nodes[index].Active)
            throw new ArgumentOutOfRangeException(nameof(index), "Expected an active node index.");
    }

    private void Queue(int index)
    {
        if (_dirty[index]) return;
        _dirty[index] = true;
        _edits[_editCount++] = index;
    }

    private void Synchronize()
    {
        if (_editCount == 0) return;
        int count = 0;
        for (int i = 0; i < _editCount; i++)
        {
            int index = _edits[i];
            int parent = _model.Nodes[index].Parent;
            // Each subtree is visited once, even when a child was edited before its parent.
            int ancestor = parent;
            while (ancestor >= 0 && !_dirty[ancestor]) ancestor = _model.Nodes[ancestor].Parent;
            if (ancestor < 0) Prepare(index, parent < 0 ? Placement : _worlds[parent], ref count);
        }

        // Publish only after validation of every affected world matrix succeeds.
        for (int i = 0; i < count; i++)
        {
            var (index, world) = _changes[i];
            _worlds[index] = world;
            ref var draw = ref _draws[index];
            if (draw.Buffer == null) continue;
            draw.Buffer[0] = new Instance(world, Vector4.One);
            if (draw.Bound) continue;
            for (int j = draw.First; j < _batches.Length && _model.Primitives[j].NodeIndex == index; j++)
                _batches[j] = draw.Buffer.Bind(_batches[j].Mesh, _batches[j].Passes) with { Id = _batches[j].Id };
            draw.Bound = true;
        }
        for (int i = 0; i < _editCount; i++) _dirty[_edits[i]] = false;
        _editCount = 0;
    }

    // The importer bounds hierarchy depth at 64.
    private void Prepare(int index, in Matrix4x4 parent, ref int count)
    {
        var world = _locals[index] * parent;
        if (world != _worlds[index])
        {
            if (!ModelScene.Valid(world))
                throw new ArgumentException($"Invalid composed world transform at node {index}.");
            _changes[count++] = (index, world);
        }
        var children = _model.Nodes[index].Children;
        for (int i = 0; i < children.Count; i++) Prepare(children[i], world, ref count);
    }
}
