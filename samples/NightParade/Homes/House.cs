using System.Numerics;
using Mantis.Rendering;

namespace MantisProject.Homes;

/// <summary>A building that has been made: what one sees from afar, what one sees from close by, and what is inside. It stands still.</summary>
internal sealed class House(string id, Action<Maker, Maker, Maker> build, float radius)
{
    /// <summary>For large things: a plain copy of the outside for the distance, which also throws the shadow. From what distance.</summary>
    public float Plain = float.PositiveInfinity;
    /// <summary>What was made and how long each took, for Art/loading.cs. Null as long as nobody asks.</summary>
    internal static System.Collections.Concurrent.ConcurrentBag<(string Id, string What, double Ms, int Thousands)>? Took;
    /// <summary>From this distance on all its looks lie on one picture, so that it is one mesh instead of one for each look. Its shadow always is, when it has a plain copy.</summary>
    public float Joined = radius + 20;
    /// <summary>For a copy that is never seen from nearer than so many metres: its one mesh has no more corners than one tells apart from there.</summary>
    public float From;
    // Places that are still far away are made beside the game, so each copy is behind one reference, and all behind one lock.
    private sealed record Copy((Mesh[] Shell, Mesh[] Fine, Mesh[] Inside) Meshes);
    private Copy? _plain, _joined, _whole, _made;
    // What only the graphics card needs is not kept here a second time. The rain asks what throws shadows where it is dry, so that stays, packed.
    private (Mesh[] Shell, Mesh[] Fine, Mesh[] Inside) Once(ref Copy? copy, string what, bool coarse, bool far, bool casts)
    {
        if (Volatile.Read(ref copy) is { } was) return was.Meshes;
        lock (this)
        {
            if (copy is { } now) return now.Meshes; long began = System.Diagnostics.Stopwatch.GetTimestamp(); Maker shell = new() { Coarse = coarse }, fine = new() { Coarse = coarse }, inside = new() { Coarse = coarse }; build(shell, fine, inside); Mesh[] Ready(Maker m) { var all = m.Done(far, casts); return far && From > 0 ? [.. all.Select(one => Lean.Distant(one, From))] : all; } var ready = new Copy((Ready(shell), Ready(fine), Ready(inside))); foreach (var mesh in (Mesh[])[.. ready.Meshes.Shell, .. ready.Meshes.Fine, .. ready.Meshes.Inside]) if (casts || far) mesh.CompressCpuCopy(); else mesh.DropCpuCopy(); Volatile.Write(ref copy, ready); if (Weight.Took != null) Weight.Waited(id + " " + what, began);
            Took?.Add((id, what, System.Diagnostics.Stopwatch.GetElapsedTime(began).TotalMilliseconds, (shell.Triangles + fine.Triangles + inside.Triangles) / 1000));
            if (Show.Stage != null) Console.Error.WriteLine($"{id}, {what}: {shell.Triangles / 1000}k triangles outside, {fine.Triangles / 1000}k fine, {inside.Triangles / 1000}k inside, {ready.Meshes.Shell.Length + ready.Meshes.Fine.Length + ready.Meshes.Inside.Length} draws"); return ready.Meshes;
        }
    }
    /// <summary>For things without a plain copy: the same shapes as close by, in one mesh.</summary>
    private (Mesh[] Shell, Mesh[] Fine, Mesh[] Inside) Whole => Once(ref _whole, "joined", false, true, Throws);
    /// <summary>The plain copy for the shadow and for afar.</summary>
    private (Mesh[] Shell, Mesh[] Fine, Mesh[] Inside) Simple => Once(ref _joined, "plain and joined", true, true, true);
    private (Mesh[] Shell, Mesh[] Fine, Mesh[] Inside) Looks => Once(ref _plain, "plain", true, false, true);
    private (Mesh[] Shell, Mesh[] Fine, Mesh[] Inside) Made => Once(ref _made, "whole", false, false, Throws && Plain == float.PositiveInfinity);
    /// <summary>What the two far maps of the sun get: one bare shape that lies nowhere further than a hand's breadth from the house. Their points are larger than that.</summary>
    private Mesh[]? _dim; private const int Dimly = 0b1100, Worth = 900;
    private Mesh[] Dim { get { if (Volatile.Read(ref _dim) is { } was) return was; lock (this) { if (_dim is { } now) return now; var from = Plain < float.PositiveInfinity ? Simple.Shell : Made.Shell; Mesh[] made = from.Sum(m => m.IndexCount) / 3 < Worth ? [] : [Lean.Shadow(from.Select(m => Lean.Broad(m, radius > 5 ? 1.3f : .5f)), .22f, .07f)]; Volatile.Write(ref _dim, made); return made; } } }
    /// <summary>From so far away a picture has no point for a bar, a peg or a cord, and the brush lays one stroke over a whole wall. So small things are left out there, and the rest has few corners.</summary>
    private readonly float _small = 60 + 8 * radius; private Mesh[]? _tiny;
    private Mesh[] Tiny { get { if (Volatile.Read(ref _tiny) is { } was) return was; lock (this) { if (_tiny is { } now) return now; var made = (Plain < float.PositiveInfinity ? Simple : Whole).Shell.Select(m => Lean.Distant(m, _small)).ToArray(); foreach (var m in made) m.CompressCpuCopy(); Volatile.Write(ref _tiny, made); return made; } } }
    private bool Dims => (Casts & Dimly) != 0 && (Throws || Plain < float.PositiveInfinity);
    /// <summary>The maps of the sun that it is drawn into, a bit for each, from the nearest to the furthest. What is low or small is not missed in the far ones.</summary>
    public int Casts { get; init; } = radius < .8f ? 0b0001 : radius < 2 ? 0b0011 : radius < 4.5f ? 0b0111 : Batch.AllCascades;
    /// <summary>Whether it throws shadows itself. What does not is made of fewer meshes.</summary>
    public bool Throws { get; init; } = true;
    /// <summary>For what glows by itself: the lamps that stand for its light leave this layer out, or they would burn it white from close by.</summary>
    public int Layers { get; init; } = 1;
    /// <summary>A layer of its own for small things and for the room, for a house that stands before a mirror.</summary>
    public int Within { get; init; }
    /// <summary>The layer of its fine things, when they shall stay out of the mirror inside the room. Zero for the layer of the house.</summary>
    public int FineLayer { get; init; }
    /// <summary>Makes one of its parts that is still missing, so that a place can be made in steps while one is far away. False when nothing is missing.</summary>
    public bool Ahead()
    {
        bool copied = Plain < float.PositiveInfinity; if (copied && _joined == null) { _ = Simple; return true; } if (copied && _plain == null && Joined > radius + 2) { _ = Looks; return true; }
        if (!copied && _whole == null && Joined < float.PositiveInfinity) { _ = Whole; return true; } if (_made == null && (copied || Joined > 0)) { _ = Made; return true; } if (_dim == null && Dims && (copied || _made != null)) { _ = Dim; return true; } return false;
    }

    /// <summary>Many of it at once, each with its own light, for lanterns and other small things. They throw no shadow.</summary>
    public void Many(Canvas canvas, Instance[] at, string name, RenderPass passes = RenderPass.Color) { if (at.Length > 0) foreach (var (mesh, i) in Made.Shell.Select((m, i) => (m, i))) canvas.Scene.Batches.Add(new(mesh, at) { Passes = passes, Layers = Layers, Id = $"home-{id}-{name}-shell{i}" }); }

    /// <summary>Its meshes as they are close by, for whoever draws them in front of the eye.</summary>
    internal Mesh[] Near => [.. Made.Shell, .. Made.Fine];

    private Task? _coming;
    /// <summary>Has all of it made beside the game, so that no picture waits for it. True while something is missing. A browser has no second thread and makes one part in each picture.</summary>
    public bool Beside()
    {
        if (OperatingSystem.IsBrowser()) return Ahead();
        _coming ??= Backstage.Parts(Copies(), later: false); if (_coming.IsFaulted) _coming.GetAwaiter().GetResult(); return !_coming.IsCompleted;
    }

    /// <summary>So many metres before its shapes are needed as they are close by they begin to be made. Whoever runs has twenty seconds until then, and most of them take less than one.</summary>
    private const float Comes = 120; private Task? _afar;
    /// <summary>The same for what one sees from further away than that. Of most of what stands on the island nobody ever comes closer.</summary>
    private bool Afar(bool copied) { _afar ??= Backstage.Parts([() => _ = copied ? Simple : Whole, () => { if (copied && Dims) _ = Dim; }, () => _ = Tiny], later: false); if (_afar.IsFaulted) _afar.GetAwaiter().GetResult(); return Volatile.Read(ref copied ? ref _joined : ref _whole) == null; }

    // One copy after the other, so that between two of them somebody else gets a turn.
    private IEnumerable<Action> Copies() { bool more = true; while (more) yield return () => more = Ahead(); }

    private bool Missing(bool copied) => Volatile.Read(ref _made) == null || (copied ? Volatile.Read(ref _joined) == null || _plain == null && Joined > radius + 2 : _whole == null && Joined < float.PositiveInfinity);

    /// <param name="copy">Tells several of one kind apart.</param>
    /// <param name="light">How bright its lit paper is.</param>
    public void Draw(Canvas canvas, Matrix4x4 at, RenderPass passes = RenderPass.Both, bool moves = false, int copy = 0, float light = 1)
    {
        var middle = at.Translation; if (!canvas.Sees(middle, radius * 1.5f, 1400)) return;
        float far = Vector3.Distance(canvas.Eye, middle); if (far > MathF.Min(radius + 200, 15 + radius * 30) || !Throws && Plain == float.PositiveInfinity) passes &= ~RenderPass.Shadow; /* What throws none has given up its shapes, and the rain would ask for them. */ if (passes == 0) return; Instance[] here = [new(at, new Vector4(light, light, light, 1))];
        void Add(Mesh[] meshes, string part, RenderPass own, int maps = Batch.AllCascades, int layers = 0) { for (int i = 0; i < meshes.Length; i++) canvas.Scene.Batches.Add(new(meshes[i], here) { StaticTransforms = !moves, Passes = own & passes, ShadowCascades = maps & Casts, Layers = layers == 0 ? Layers : layers, Id = $"home-{id}-{copy}-{part}{i}" }); }
        // While its bare shape is not made yet, it throws the shadow of all it has into the far maps too.
        int full = Batch.AllCascades; void Walls(Mesh[] meshes, string part, RenderPass own, int layers = 0) { Add(meshes, part, own, full, layers); }
        void Dimmed() { if ((passes & RenderPass.Shadow) == 0 || !Dims) return; if (Show.Still || OperatingSystem.IsBrowser()) _ = Dim; if (Volatile.Read(ref _dim) is not [var one]) return; full = ~Dimly & Batch.AllCascades; canvas.Scene.Batches.Add(new(one, here) { StaticTransforms = !moves, Passes = RenderPass.Shadow, ShadowCascades = Casts & Dimly, Layers = Shades.Fine, Id = $"home-{id}-{copy}-dim" }); }
        // A plain copy throws the shadows: that of the walls into all maps, and that of small things and of what stands inside only into the nearest.
        bool copied = Plain < float.PositiveInfinity;
        // No picture waits for a house. It is made beside the game, and until then its plain copy stands there, or nothing if one is still some steps away.
        bool close = far < MathF.Max(MathF.Max(radius, copied ? Plain : 0), Joined - 20) + Comes; if (!Show.Still && !OperatingSystem.IsBrowser() && !close && Missing(copied) && Afar(copied)) return;
        if (!Show.Still && !OperatingSystem.IsBrowser() && close && Missing(copied) && Beside())
        {
            var some = Volatile.Read(ref copied ? ref _joined : ref _whole);
            if (some != null) { Add(some.Meshes.Shell, "plain", RenderPass.Both); if (far < radius + 45) Add(some.Meshes.Fine, "far-fine", RenderPass.Color, layers: Within); if (far < radius + 28) Add(some.Meshes.Inside, "far-inside", RenderPass.Color, layers: Within); return; }
            if (far > radius + 8 || radius > 3 && !Backstage.Sudden) return;
        }
        if (far > _small && !OperatingSystem.IsBrowser()) { if (Show.Still) _ = Tiny; else if (Volatile.Read(ref _tiny) == null) _ = Afar(copied); }
        if (far > _small && Volatile.Read(ref _tiny) is { } tiny) { Dimmed(); Walls(tiny, "tiny", RenderPass.Both, layers: radius > 8 && Layers == 1 ? Shades.Walls : 0); return; }
        // While one stands outside, no lamp throws the shadow of bowls and shelves: it would draw the whole room for each of its sides.
        int still = far > radius + 1 && Layers == 1 ? Shades.Fine : 0;
        Dimmed(); if (copied) { bool one = far > Joined || far <= Plain; Walls(one ? Simple.Shell : Looks.Shell, "plain", far > Plain ? RenderPass.Both : RenderPass.Shadow, layers: radius > 8 && far > radius + 4 && Layers == 1 ? Shades.Walls : 0); if (far > Plain && (Plain > radius + 10 || !close)) return; if (far < radius + 15) Add(Simple.Fine, "plain-fine", RenderPass.Shadow, 0b0001, still); if (far < radius + 10) Add(Simple.Inside, "plain-inside", RenderPass.Shadow, 0b0001, still); }
        var (shell, fine, inside) = !copied && far > Joined ? Whole : Made; if (far <= Plain) Walls(shell, "shell", copied ? RenderPass.Color : RenderPass.Both, layers: Within != 0 && far < radius ? Shades.Around : 0);
        // From some steps away the plain copy of small things and of the room looks the same, for a quarter of the triangles.
        if (copied && far >= radius + 3 && far < radius + 45) Add(far > Joined ? Simple.Fine : Looks.Fine, "far-fine", RenderPass.Color, layers: Within); if (copied && far >= radius + 2 && far < radius + 28) Add(far > Joined ? Simple.Inside : Looks.Inside, "far-inside", RenderPass.Color, layers: Within);
        if (far < radius + (copied ? 3 : 45)) Add(fine, "fine", far < radius + 15 && !copied ? RenderPass.Both : RenderPass.Color, 0b0011, Within != 0 ? Within : FineLayer);
        if (far < radius + (copied ? 2 : 28)) Add(inside, "inside", copied ? RenderPass.Color : RenderPass.Both, 0b0011, Within);
    }
}

/// <summary>
/// What several parts of a house take their shapes from. It is large and nobody needs it after the meshes are made, so only the last few are kept and it is made again if somebody asks later.
/// </summary>
internal sealed class Draft<T>(Func<T> make)
{
    private WeakReference? _made;
    public T Value { get { lock (this) { if (_made?.Target is T ready) return ready; object value = make()!; _made = new(value); Drafts.Keep(value); return (T)value; } } }
}

internal static class Drafts
{
    private static readonly object?[] Last = new object?[3]; private static int _next; private static long _since;
    public static void Keep(object made) { lock (Last) { Last[_next] = made; _next = (_next + 1) % Last.Length; _since = Environment.TickCount64; } }
    /// <summary>The place is far away. What was made in the last seconds stays, since another place may be in the making.</summary>
    public static void Clear() { if (Last[0] != null && Environment.TickCount64 - Volatile.Read(ref _since) > 5000) lock (Last) Array.Clear(Last); }
}
