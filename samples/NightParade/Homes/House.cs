using System.Numerics;
using Mantis.Rendering;

namespace MantisProject.Homes;

/// <summary>A building that has been made: what one sees from afar, what one sees from close by, and what is inside. It stands still.</summary>
internal sealed class House(string id, Action<Maker, Maker, Maker> build, float radius)
{
    private (Mesh[] Shell, Mesh[] Fine, Mesh[] Inside)? _made;
    private (Mesh[] Shell, Mesh[] Fine, Mesh[] Inside) Made
    {
        get
        {
            if (_made is { } ready) return ready;
            Maker shell = new(), fine = new(), inside = new(); build(shell, fine, inside); _made = ready = (shell.Done(), fine.Done(), inside.Done());
            if (Show.Stage != null) Console.Error.WriteLine($"{id}: {shell.Triangles / 1000}k triangles outside, {fine.Triangles / 1000}k fine, {inside.Triangles / 1000}k inside, {ready.Item1.Length + ready.Item2.Length + ready.Item3.Length} draws");
            return ready;
        }
    }

    /// <param name="copy">Tells several of one kind apart.</param>
    /// <param name="light">How bright its lit paper is.</param>
    public void Draw(Canvas canvas, Matrix4x4 at, RenderPass passes = RenderPass.Both, bool moves = false, int copy = 0, float light = 1)
    {
        var middle = at.Translation; if (!canvas.Sees(middle, radius * 1.5f, 1400)) return;
        float far = Vector3.Distance(canvas.Eye, middle); Instance[] here = [new(at, new Vector4(light, light, light, 1))]; var (shell, fine, inside) = Made;
        void Add(Mesh[] meshes, string part, RenderPass own) { for (int i = 0; i < meshes.Length; i++) canvas.Scene.Batches.Add(new(meshes[i], here) { StaticTransforms = !moves, Passes = own & passes, Id = $"home-{id}-{copy}-{part}{i}" }); }
        Add(shell, "shell", RenderPass.Both);
        if (far < radius + 45) Add(fine, "fine", far < radius + 15 ? RenderPass.Both : RenderPass.Color);
        if (far < radius + 28) Add(inside, "inside", RenderPass.Both);
    }
}
