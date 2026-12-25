using System.Numerics;
using Mantis.Rendering;

namespace MantisProject.Homes;

/// <summary>A building that has been made: what one sees from afar, what one sees from close by, and what is inside. It stands still.</summary>
internal sealed class House(string id, Action<Maker, Maker, Maker> build, float radius)
{
    /// <summary>For large things: a plain copy of the outside for the distance, which also throws the shadow. From what distance.</summary>
    public float Plain = float.PositiveInfinity;
    private Mesh[]? _plain;
    private Mesh[] Simple
    {
        get
        {
            if (_plain != null) return _plain; var shell = new Maker { Coarse = true }; build(shell, new() { Coarse = true }, new() { Coarse = true }); _plain = shell.Done(); if (Show.Stage != null) Console.Error.WriteLine($"{id}: {shell.Triangles / 1000}k triangles in the distance, {_plain.Length} draws"); return _plain;
        }
    }
    private (Mesh[] Shell, Mesh[] Fine, Mesh[] Inside)? _made;
    /// <summary>The maps of the sun that it is drawn into, a bit for each, from the nearest to the furthest. What is low or small is not missed in the far ones.</summary>
    public int Casts { get; init; } = Batch.AllCascades;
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

    /// <summary>Makes one of its parts that is still missing, so that a place can be made in steps while one is far away. False when nothing is missing.</summary>
    public bool Ahead() { if (Plain < float.PositiveInfinity && _plain == null) { _ = Simple; return true; } if (_made == null) { _ = Made; return true; } return false; }

    /// <param name="copy">Tells several of one kind apart.</param>
    /// <param name="light">How bright its lit paper is.</param>
    public void Draw(Canvas canvas, Matrix4x4 at, RenderPass passes = RenderPass.Both, bool moves = false, int copy = 0, float light = 1)
    {
        var middle = at.Translation; if (!canvas.Sees(middle, radius * 1.5f, 1400)) return;
        float far = Vector3.Distance(canvas.Eye, middle); Instance[] here = [new(at, new Vector4(light, light, light, 1))];
        void Add(Mesh[] meshes, string part, RenderPass own, int maps = Batch.AllCascades) { for (int i = 0; i < meshes.Length; i++) canvas.Scene.Batches.Add(new(meshes[i], here) { StaticTransforms = !moves, Passes = own & passes, ShadowCascades = maps & Casts, Id = $"home-{id}-{copy}-{part}{i}" }); }
        if (Plain < float.PositiveInfinity) { Add(Simple, "plain", far > Plain ? RenderPass.Both : RenderPass.Shadow); if (far > Plain) return; }
        var (shell, fine, inside) = Made; Add(shell, "shell", Plain < float.PositiveInfinity ? RenderPass.Color : RenderPass.Both);
        if (far < radius + 45) Add(fine, "fine", far < radius + 15 ? RenderPass.Both : RenderPass.Color, 0b0011);
        if (far < radius + 28) Add(inside, "inside", RenderPass.Both, 0b0111);
    }
}
