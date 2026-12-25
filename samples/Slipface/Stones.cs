using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// All stones of one shape. Each takes a mesh that fits its size in the picture, and one too small to see is left out. The choice is made anew
/// for every few steps of the camera and follows from its place alone, so a seek shows the same stones.
/// </summary>
internal sealed class Stones(Mesh[] levels, Instance[] large, Instance[] small)
{
    // The camera's field of view makes this many pixels of one unit at a distance of one, 1080 lines high.
    private const float Focus = 1090, Step = 4;
    // The radius in pixels from which a level is used.
    private static readonly float[] From = [90, 24, 8, 1.2f];

    private readonly List<Batch> _batches = [];
    private Vector3 _at = new(float.NaN);

    public void Append(List<Batch> batches, Vector3 eye)
    {
        var at = Vector3.Round(eye / Step) * Step;
        if (at != _at)
        {
            _at = at;
            _batches.Clear();
            Choose(large, 0, RenderPass.Both, "stones");
            // Pebbles cast no shadow and are never seen from so near that they need the finest mesh.
            Choose(small, 1, RenderPass.Color, "pebbles");
        }
        batches.AddRange(_batches);
    }

    private void Choose(Instance[] all, int finest, RenderPass passes, string id)
    {
        foreach (var level in all.GroupBy(Level).OrderBy(g => g.Key))
            if (level.Key < levels.Length) _batches.Add(new(levels[level.Key], [.. level]) { Passes = passes, Id = id, StaticTransforms = true });

        int Level(Instance stone)
        {
            // The camera may be half a step nearer.
            float away = MathF.Max(.5f, Vector3.Distance(stone.Model.Translation, _at) - Step / 2), size = stone.Model.GetRow(0).AsVector3().Length() * Focus / away;
            int level = finest;
            while (level < From.Length && size < From[level]) level++;
            return level;
        }
    }
}
