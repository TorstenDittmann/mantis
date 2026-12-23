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

    // Floors hide nothing from the light, and neither do bones that lie in the wall or roots between the ribs of a vault. A candle stand would lay one dark patch around its own foot.
    private static bool Casts(Carving carving) => !(carving.Name.Contains("floor") || carving.Name.StartsWith("runner") || carving.Name.StartsWith("roots") || carving.Name is "stack" or "tree");
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Mesh> Shades = [];
    /// <summary>What casts the shadow of a carving. A shadow needs no chisel marks, so the coarsest detail that keeps the outline to six centimetres loses every corner that moves it by less than one more. Beside a candle more than that would show as a dark band.</summary>
    private static Mesh Shade(Carving carving) => Shades.GetOrAdd(carving.Name, _ =>
    {
        // Iron bars and the legs of a chair are thinner than that.
        bool thin = carving.Name is "crown" or "brazier" or "chair"; int cast = carving.Levels.Length - 1; while (cast > 1 && carving.Errors[cast] > (thin ? .015f : Rough)) cast--;
        var mesh = carving.Levels[cast]; return MeshReducer.ShadowProxy(mesh.Stored is { } stored ? new Mesh(stored) : mesh, thin ? .4f : .12f, thin ? .004f : .012f);
    });

    public void AppendTo(Scene scene)
    {
        if (_dirty.Count > 8) Parallel.ForEach(_dirty.Select(d => d.Item2).DistinctBy(c => c.Name).Where(c => Casts(c) && !Shades.ContainsKey(c.Name)).ToArray(), c => Shade(c));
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
            if (Casts(carving)) handles[^1] = _scene.Add(new Batch(Shade(carving), all) { Passes = RenderPass.Shadow });
        }
        _dirty.Clear(); _scene.AppendTo(scene);
    }
}
