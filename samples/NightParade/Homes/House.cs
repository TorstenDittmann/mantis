using System.Numerics;
using Mantis.Rendering;

namespace MantisProject.Homes;

/// <summary>A building that has been made: what one sees from afar, what one sees from close by, and what is inside. It stands still.</summary>
internal sealed class House(string id, Action<Maker, Maker, Maker> build, float radius)
{
    /// <summary>For large things: a plain copy of the outside for the distance, which also throws the shadow. From what distance.</summary>
    public float Plain = float.PositiveInfinity;
    // Places that are still far away are made beside the game, so both are behind one reference and one lock.
    private volatile Tuple<Mesh[], Mesh[], Mesh[]>? _plain;
    private (Mesh[] Shell, Mesh[] Fine, Mesh[] Inside) Simple
    {
        get
        {
            if (_plain is { } was) return was.ToValueTuple(); lock (this) { if (_plain is { } now) return now.ToValueTuple(); (Mesh[], Mesh[], Mesh[]) ready; Maker shell = new() { Coarse = true }, fine = new() { Coarse = true }, inside = new() { Coarse = true }; build(shell, fine, inside); ready = (shell.Done(), fine.Done(), inside.Done()); _plain = ready.ToTuple();
            if (Show.Stage != null) Console.Error.WriteLine($"{id}: {shell.Triangles / 1000}k triangles in the plain copy, {fine.Triangles / 1000}k fine, {inside.Triangles / 1000}k inside"); return ready; }
        }
    }
    private volatile Tuple<Mesh[], Mesh[], Mesh[]>? _made;
    /// <summary>The maps of the sun that it is drawn into, a bit for each, from the nearest to the furthest. What is low or small is not missed in the far ones.</summary>
    public int Casts { get; init; } = Batch.AllCascades;
    /// <summary>For what glows by itself: the lamps that stand for its light leave this layer out, or they would burn it white from close by.</summary>
    public int Layers { get; init; } = 1;
    /// <summary>A layer of its own for small things and for the room, for a house that stands before a mirror.</summary>
    public int Within { get; init; }
    /// <summary>The layer of its fine things, when they shall stay out of the mirror inside the room. Zero for the layer of the house.</summary>
    public int FineLayer { get; init; }
    private (Mesh[] Shell, Mesh[] Fine, Mesh[] Inside) Made
    {
        get
        {
            if (_made is { } was) return was.ToValueTuple(); lock (this) { if (_made is { } now) return now.ToValueTuple(); (Mesh[], Mesh[], Mesh[]) ready;
            Maker shell = new(), fine = new(), inside = new(); build(shell, fine, inside); ready = (shell.Done(), fine.Done(), inside.Done()); _made = ready.ToTuple();
            if (Show.Stage != null) Console.Error.WriteLine($"{id}: {shell.Triangles / 1000}k triangles outside, {fine.Triangles / 1000}k fine, {inside.Triangles / 1000}k inside, {ready.Item1.Length + ready.Item2.Length + ready.Item3.Length} draws");
            return ready; }
        }
    }

    /// <summary>Makes one of its parts that is still missing, so that a place can be made in steps while one is far away. False when nothing is missing.</summary>
    public bool Ahead() { if (Plain < float.PositiveInfinity && _plain == null) { _ = Simple; return true; } if (_made == null) { _ = Made; return true; } return false; }

    private Task<(Maker[] Plain, Maker[] Whole)>? _coming;
    /// <summary>The same, but the shapes are worked out beside the game, so that no picture waits for them. A browser has no second thread and makes them in steps.</summary>
    public bool Beside()
    {
        if (OperatingSystem.IsBrowser()) return Ahead(); bool copied = Plain < float.PositiveInfinity; if (_made != null && (_plain != null || !copied)) return false;
        Maker[] Work(bool coarse) { Maker[] all = [new() { Coarse = coarse }, new() { Coarse = coarse }, new() { Coarse = coarse }]; build(all[0], all[1], all[2]); return all; }
        _coming ??= Task.Run(() => (copied ? Work(true) : [], Work(false))); if (!_coming.IsCompleted) return true; var (plain, whole) = _coming.GetAwaiter().GetResult();
        if (copied && _plain == null) { _plain = (plain[0].Done(), plain[1].Done(), plain[2].Done()); return true; } _made ??= (whole[0].Done(), whole[1].Done(), whole[2].Done()); _coming = null; return false;
    }

    /// <param name="copy">Tells several of one kind apart.</param>
    /// <param name="light">How bright its lit paper is.</param>
    public void Draw(Canvas canvas, Matrix4x4 at, RenderPass passes = RenderPass.Both, bool moves = false, int copy = 0, float light = 1)
    {
        var middle = at.Translation; if (!canvas.Sees(middle, radius * 1.5f, 1400)) return;
        float far = Vector3.Distance(canvas.Eye, middle); if (far > radius + 200) passes &= ~RenderPass.Shadow; if (passes == 0) return; Instance[] here = [new(at, new Vector4(light, light, light, 1))];
        void Add(Mesh[] meshes, string part, RenderPass own, int maps = Batch.AllCascades, int layers = 0) { for (int i = 0; i < meshes.Length; i++) canvas.Scene.Batches.Add(new(meshes[i], here) { StaticTransforms = !moves, Passes = own & passes, ShadowCascades = maps & Casts, Layers = layers == 0 ? Layers : layers, Id = $"home-{id}-{copy}-{part}{i}" }); }
        // A plain copy throws the shadows: that of the walls into all maps, and that of small things and of what stands inside only into the nearest.
        bool copied = Plain < float.PositiveInfinity;
        // While one stands outside, no lamp throws the shadow of bowls and shelves: it would draw the whole room for each of its sides.
        int still = far > radius + 1 && Layers == 1 ? Shades.Fine : 0;
        if (copied) { Add(Simple.Shell, "plain", far > Plain ? RenderPass.Both : RenderPass.Shadow, layers: radius > 8 && far > radius + 4 && Layers == 1 ? Shades.Walls : 0); if (far > Plain && Plain > radius + 10) return; if (far < radius + 15) Add(Simple.Fine, "plain-fine", RenderPass.Shadow, 0b0001, still); if (far < radius + 10) Add(Simple.Inside, "plain-inside", RenderPass.Shadow, 0b0001, still); }
        var (shell, fine, inside) = Made; if (far <= Plain) Add(shell, "shell", copied ? RenderPass.Color : RenderPass.Both, layers: Within != 0 && far < radius ? Shades.Around : 0);
        // From some steps away the plain copy of small things and of the room looks the same, for a quarter of the triangles.
        if (copied && far >= radius + 3 && far < radius + 45) Add(Simple.Fine, "far-fine", RenderPass.Color, layers: Within); if (copied && far >= radius + 2 && far < radius + 28) Add(Simple.Inside, "far-inside", RenderPass.Color, layers: Within);
        if (far < radius + (copied ? 3 : 45)) Add(fine, "fine", far < radius + 15 && !copied ? RenderPass.Both : RenderPass.Color, 0b0011, Within != 0 ? Within : FineLayer);
        if (far < radius + (copied ? 2 : 28)) Add(inside, "inside", copied ? RenderPass.Color : RenderPass.Both, 0b0011, Within);
    }
}
