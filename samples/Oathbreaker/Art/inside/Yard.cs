using System.Collections.Concurrent;
using System.Diagnostics;
using System.Numerics;

/// <summary>Where the pieces of one kit are cut, shaded, thinned out and packed, several at a time.</summary>
sealed class Yard(string folder, bool draft, string[] look, string shots)
{
    readonly Stopwatch _clock = Stopwatch.StartNew(); readonly List<(string Name, Func<Solid[]> Make)> _jobs = [];
    public string Shots => shots; public bool Looking => look.Length > 0; public Dictionary<string, Solid[]> Done { get; } = [];

    /// <summary>
    /// Cut one piece. Levels are shares of its finest triangles or counts above one. Around holds what stands next to it when the light is measured,
    /// and Bare tells which points were hidden by a neighbour and will only show once the piece has fallen.
    /// </summary>
    public void Cut(string name, (Field Field, Func<Vector3, int> Id) shape, Vector3 low, Vector3 high, float cell, float[] levels, float far = .8f, float edge = .016f,
        Func<Solid, IEnumerable<(Solid, Matrix4x4)>>? around = null, Func<Vector3, Vector3, bool>? bare = null, Func<Vector3, Vector3, bool>? hidden = null, Func<Vector3, float>? mix = null, int whole = 0)
    {
        if (Looking && !look.Any(name.StartsWith)) return;
        _jobs.Add((name, () =>
        {
            float c = draft ? cell * 1.8f : cell; var s = Solid.Mesh(name, shape.Field, low - new Vector3(c * 1.7f), high + new Vector3(c * 1.7f), c).Edges(shape.Field, edge).Mark(shape.Id, mix); if (hidden != null) s = s.Without(hidden); if (whole > 0) s = s.Whole(whole);
            var thin = Reducer.Reduce(s, levels); var rough = Reducer.Reduce(thin[^1], [Math.Min(1500, thin[^1].Triangles)])[0];
            foreach (var t in thin)
            {
                var alone = new Tree([(t, Matrix4x4.Identity)]); t.Shade(around == null ? alone : new Tree([(t, Matrix4x4.Identity), .. around(rough)]), far);
                if (bare == null) continue; var open = (float[])t.Open.Clone(); t.Shade(alone, far); for (int i = 0; i < open.Length; i++) if (!bare(t.At[i], t.Out[i])) t.Open[i] = open[i];
            }
            Say($"{name}: {s.Triangles} to {string.Join(", ", thin.Select(t => $"{t.Triangles} ({t.Error * 1000:0.0} mm)"))}"); return thin;
        }));
    }
    /// <summary>A thin sheet that is already made of triangles. With a thickness it gets a second side.</summary>
    public void Lay(string name, Func<Solid> make, float[] levels, float far, float thick = 0)
    {
        if (Looking && !look.Any(name.StartsWith)) return;
        _jobs.Add((name, () =>
        {
            var s = make(); var thin = Reducer.Reduce(s, levels); if (thick > 0) thin = [.. thin.Select(t => t.Doubled(thick))]; foreach (var t in thin) t.Shade(new Tree([(t, Matrix4x4.Identity)]), far);
            Say($"{name}: {s.Triangles} to {string.Join(", ", thin.Select(t => $"{t.Triangles} ({t.Error * 1000:0.0} mm)"))}"); return thin;
        }));
    }
    public void Say(string text) { lock (_clock) Console.WriteLine($"{_clock.Elapsed.TotalSeconds,6:0.0} s  {text}"); }

    public void Pack(string kit)
    {
        var made = new ConcurrentDictionary<string, Solid[]>(); Parallel.ForEach(_jobs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, j => made[j.Name] = j.Make()); foreach (var (name, _) in _jobs) Done[name] = made[name]; _jobs.Clear();
        if (Looking) return; string path = Path.Combine(folder, kit + ".kit"); global::Pack.Write(path, Done.OrderBy(d => d.Key, StringComparer.Ordinal).Select(d => (d.Key, d.Value)));
        Say($"{kit}.kit: {Done.Count} pieces, {Done.Values.Sum(l => l[0].Triangles)} triangles, {new FileInfo(path).Length / 1024} KB");
    }

    /// <summary>Clay pictures of whatever was cut on its own.</summary>
    public void Show()
    {
        if (!Looking) return; foreach (var (name, levels) in Done)
        {
            var s = levels[0]; Vector3 low = s.At.Aggregate(Vector3.Min), high = s.At.Aggregate(Vector3.Max), c = (low + high) / 2; float size = Vector3.Distance(low, high); Preview.Draw($"{shots}/{name}_0.png", [(s, Matrix4x4.Identity)], c + Vector3.Normalize(new(.55f, .28f, 1)) * size * 1.12f, c, 46);
        }
    }
}
