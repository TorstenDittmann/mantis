using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>A carving set in its place. The tint carries a seed, soot, dust and wetness to the stone's surface function.</summary>
internal readonly record struct Block(Carving Carving, Matrix4x4 Place, Vector4 Tint);

/// <summary>Standing masonry, drawn from resident pages at the detail that the picture needs. Pieces can be taken out when they fall.</summary>
internal sealed class Stonework
{
    private sealed record Heap(List<Block> Blocks, int[] Handles);
    private readonly ResidentScene _scene = new();
    private readonly Dictionary<(int Cell, Carving Carving), Heap> _heaps = [];

    /// <summary>Set a stone. Stones of one cell are drawn and dropped together, so a cell is about one bay.</summary>
    public void Set(int cell, in Block block)
    {
        if (!_heaps.TryGetValue((cell, block.Carving), out var heap)) _heaps[(cell, block.Carving)] = heap = new([], [.. block.Carving.Levels.Select(_ => -1), -1]);
        heap.Blocks.Add(block); _dirty.Add((cell, block.Carving));
    }
    public void Take(int cell, in Block block) { if (_heaps[(cell, block.Carving)].Blocks.Remove(block)) _dirty.Add((cell, block.Carving)); }
    public IEnumerable<Block> Blocks(int cell) => _heaps.Where(h => h.Key.Cell == cell).SelectMany(h => h.Value.Blocks);
    public void Clear() { foreach (var key in _heaps.Keys) { _heaps[key].Blocks.Clear(); _dirty.Add(key); } }
    private readonly HashSet<(int, Carving)> _dirty = []; private const float Rough = .06f;

    public void AppendTo(Scene scene)
    {
        foreach (var key in _dirty)
        {
            var (blocks, handles) = _heaps[key]; var carving = key.Item2; Instance[] all = [.. blocks.Select(b => new Instance(b.Place, b.Tint))]; var pad = new Vector3(carving.Errors[^1]); var box = new BatchBounds(carving.Low - pad, carving.High + pad);
            for (int l = 0; l < handles.Length; l++) if (handles[l] >= 0) { _scene.Remove(handles[l]); handles[l] = -1; }
            if (all.Length == 0) continue; int last = carving.Levels.Length - 1;
            for (int l = 0; l <= last; l++)
            {
                if (l < last && carving.Errors[l + 1] <= (l == 0 ? 0 : carving.Errors[l])) continue;
                handles[l] = _scene.Add(new Batch(carving.Levels[l], all) { Passes = RenderPass.Color }, [ResidentRange.Detail(box, l == 0 ? 0 : carving.Errors[l], l < last ? carving.Errors[l + 1] : float.PositiveInfinity, perInstance: true)]);
            }
            // Shadows need no chisel marks: the coarsest piece that keeps the outline to six centimetres casts them.
            // Floors hide nothing from the light.
            if (carving.Name.Contains("floor") || carving.Name.StartsWith("runner")) continue; int cast = last; while (cast > 1 && carving.Errors[cast] > Rough) cast--; handles[^1] = _scene.Add(new Batch(carving.Levels[cast], all) { Passes = RenderPass.Shadow });
        }
        _dirty.Clear(); _scene.AppendTo(scene);
    }
}
