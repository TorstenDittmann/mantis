using System.Numerics;
using MantisProject;
using SkinWeight = Flesh.SkinWeight;
using Vec = System.Numerics.Vector3;
using static System.MathF;

/// <summary>
/// What a hundred winters did to finished plates. A wound is a field that is negative where the metal is gone, so that its edge is a clean
/// line through the triangles, and the metal beside it is bent out of the way.
/// </summary>
static partial class Baker
{
    public sealed class Ruin
    {
        /// <summary>Plates that fell off long ago.</summary>
        public HashSet<string> Lost = [];
        public List<(Func<string, bool> On, Func<Vec, float> Field)> Gone = [];
        public List<(Func<string, bool> On, Func<Vec, Vec, Vec> Move)> Bent = [];
        /// <summary>Bones of parts that no single plate can follow, such as a curtain of mail.</summary>
        public Dictionary<string, Func<Vec, SkinWeight>> Hang = [];

        /// <summary>A cut from <paramref name="a"/> to <paramref name="b"/> through a plate that looks along <paramref name="face"/>. Its lips curl.</summary>
        public Ruin Gash(string on, Vec a, Vec b, Vec face, float wide, float curl = .004f, float seed = 0)
        {
            face = Vec.Normalize(face); var along = b - a; float length = along.Length(); along /= length; var side = Vec.Normalize(Vec.Cross(face, along));
            (float T, float S, float Off) In(Vec p) { var d = p - a; return (Vec.Dot(d, along) / length, Vec.Dot(d, side) + .0035f * (Noise(new Vec(Vec.Dot(d, along) * 60, seed, 0)) - .5f), Vec.Dot(d, face)); }
            float Half(float t) => t is <= 0 or >= 1 ? 0 : wide * .5f * Pow(Sin(PI * Pow(t, .7f)), .7f) * (.7f + .6f * Noise(new Vec(t * length * 130, seed, 4)));
            bool Mine(string part) => Match(on, part);
            Gone.Add((Mine, p => { var (t, s, off) = In(p); if (Abs(off) > .06f) return 1; float past = Max(-t, t - 1) * length; return past > 0 ? past + .0005f : Abs(s) - Half(t); }));
            Bent.Add((Mine, (p, n) =>
            {
                var (t, s, off) = In(p); if (Abs(off) > .06f || t is < -.1f or > 1.1f) return p; float window = Sin(PI * Math.Clamp(t, 0, 1)), near = Max(0, Abs(s) - Half(t));
                // The blow drives the metal in, one lip lies deeper than the other.
                return p - face * (window * (curl * (s > 0 ? 1.25f : -.45f) * Exp(-near * near / (.0065f * .0065f)) + 1.2f * curl * Exp(-s * s / (.028f * .028f))));
            })); return this;
        }
        /// <summary>Something went through here and left a star.</summary>
        public Ruin Hole(string on, Vec at, Vec face, float radius, float seed = 0)
        {
            face = Vec.Normalize(face); var side = Vec.Normalize(Vec.Cross(face, Abs(face.Y) < .8f ? Vec.UnitY : Vec.UnitX)); var up = Vec.Cross(side, face); bool Mine(string part) => Match(on, part);
            float Rim(Vec d) { float a = Atan2(Vec.Dot(d, up), Vec.Dot(d, side)); return radius * (.62f + .55f * Noise(new Vec(Cos(a) * 1.9f + seed, Sin(a) * 1.9f, seed)) + .22f * Abs(Sin(a * 2.5f + seed))); }
            Gone.Add((Mine, p => { var d = p - at; if (Abs(Vec.Dot(d, face)) > .05f) return 1; d -= face * Vec.Dot(d, face); return d.Length() - Rim(d); }));
            Bent.Add((Mine, (p, n) => { var d = p - at; if (Abs(Vec.Dot(d, face)) > .05f) return p; d -= face * Vec.Dot(d, face); float out_ = Max(0, d.Length() - Rim(d)); return p - face * (.012f * Exp(-out_ * out_ / (.010f * .010f)) + .006f * Exp(-out_ * out_ / (.03f * .03f))); })); return this;
        }
        /// <summary>Rust ate this part. <paramref name="much"/> says how much of it, from 0 to 1, at a point.</summary>
        public Ruin Eaten(string on, Func<Vec, float> much, float seed = 0, float grain = 34)
        {
            Gone.Add((p => Match(on, p), p => { float m = much(p); return m <= 0 ? 1 : (.62f * Noise(p * grain + new Vec(seed, seed * 3, 0)) + .38f * Noise(p * grain * 2.7f + new Vec(seed)) - m) * .022f; })); return this;
        }
        /// <summary>A dent: the metal gives way along <paramref name="way"/>.</summary>
        public Ruin Dent(string on, Vec at, float radius, Vec way)
        {
            Bent.Add((p => Match(on, p), (p, n) => { float d = Vec.DistanceSquared(p, at) / (radius * radius); return d > 5 ? p : p + way * (Exp(-d * d) * (.86f + .28f * Noise(p * 70))); })); return this;
        }
        public Ruin Lose(params string[] parts) { foreach (string p in parts) Lost.Add(p); return this; }
        private static bool Match(string on, string part) => on.Split(',').Any(o => o.EndsWith('*') ? part.StartsWith(o[..^1]) : o == part);
    }

    public static float Noise(Vec p)
    {
        static float Hash(int x, int y, int z) { uint h = (uint)(x * 374761393 + y * 668265263 + z * 1274126177); h = (h ^ h >> 13) * 1274126177; return ((h ^ h >> 16) & 0xffffff) / 16777215f; }
        int x = (int)Floor(p.X), y = (int)Floor(p.Y), z = (int)Floor(p.Z); float u = p.X - x, v = p.Y - y, w = p.Z - z; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); w = w * w * (3 - 2 * w);
        float L(int b, int c) => float.Lerp(Hash(x, y + b, z + c), Hash(x + 1, y + b, z + c), u); return float.Lerp(float.Lerp(L(0, 0), L(1, 0), v), float.Lerp(L(0, 1), L(1, 1), v), w);
    }

    /// <summary>Let the years at the finished plates. A rough break is for the model that is seen across a room.</summary>
    public static List<Part> Break(List<Part> parts, Ruin ruin, bool rough = false)
    {
        var made = new Part?[parts.Count];
        Parallel.For(0, parts.Count, k =>
        {
            var part = parts[k]; if (ruin.Lost.Contains(part.Name)) return;
            var fields = ruin.Gone.Where(g => g.On(part.Name)).Select(g => g.Field).ToArray(); var moves = ruin.Bent.Where(g => g.On(part.Name)).Select(g => g.Move).ToArray();
            if (fields.Length > 0) part = Tear(part, p => { float f = 1; foreach (var g in fields) f = Min(f, g(p)); return f; }, rough); part = part with { Need = Min(1, 1.15f * parts[k].Index.Length / Max(1, part.Index.Length)) };
            if (moves.Length > 0 && part.Index.Length > 0)
            {
                var position = part.Position.Select((p, i) => { foreach (var m in moves) p = m(p, part.Normal[i]); return p; }).ToArray(); var weight = new Dictionary<Vec, SkinWeight>(); for (int i = 0; i < position.Length; i++) weight[position[i]] = part.Weights[i];
                var shaded = Shade(part.Name, part.Model, [.. part.Index.Select(i => position[i])]); part = shaded with { Need = part.Need, Weights = [.. shaded.Position.Select(p => weight.TryGetValue(p, out var w) ? w : part.Weights[0])] };
            }
            if (ruin.Hang.TryGetValue(part.Name, out var hang)) part = part with { Weights = [.. part.Position.Select(hang)] };
            made[k] = Sink(part);
        });
        return [.. made.Where(p => p is { Index.Length: > 0 }).Select(p => p!)];
    }

    /// <summary>The plates of some models as they came from the forge, to be felt with rays.</summary>
    internal static Tree Touch(string folder, string[] models) => new([.. models.SelectMany(model =>
    {
        using var file = File.OpenRead(Path.Combine(folder, model + ".glb")); var scene = Mantis.Game.Assets.ReadScene(file); var all = new List<Vec>();
        foreach (var p in scene.Primitives)
        {
            var node = scene.Nodes[p.NodeIndex]; bool twin = node.Name.EndsWith("_L"); var points = p.Mesh.Indices.Select(i => Vec.Transform(p.Mesh.Vertices[(int)i].Position, node.World)).ToArray(); all.AddRange(points); if (twin) all.AddRange(points.Select(q => q with { X = -q.X }));
        }
        return all;
    })]);

    /// <summary>The inner side of a plate stays only where somebody can look at it.</summary>
    internal static int Dark(Part part, int t) => Dark(part, t, 74);
    internal static int Dark(Part part, int t, int least) => part.Model is not ("arms" or "relics") && Inner(part, part.Index[t]) && Inner(part, part.Index[t + 1]) && Inner(part, part.Index[t + 2]) ? least : 13;
    private static bool Inner(Part part, int i)
    {
        float side = part.Model == "arm" ? .195f : part.Model == "leg" ? .100f : 0; if (part.Name.EndsWith('R')) side = -side; var p = part.Position[i]; 
        // Shoulders and feet are closed at one end, so their inner side looks down as well as inward.
        float up = part.Model == "helm" ? (p.Y - 1.75f) * .8f : part.Model == "arm" ? MathF.Max(0, p.Y - 1.43f) * 1.2f : part.Model == "leg" && p.Y < .12f ? (p.Y - .030f) * 1.6f : 0; var out_ = new Vec(p.X - side, up, part.Model == "leg" && p.Y < .12f ? (p.Z - .08f) * .35f : p.Z); return Vec.Dot(part.Normal[i], Vec.Normalize(out_ + new Vec(1e-6f))) < -.35f;
    }
    // Fewer triangles follow a plate less closely, so its inner side moves away from the outer one before it can show through it.
    private static Part Sink(Part part)
    {
        if (part.Name.StartsWith("body_wax"))
        {
            // Nobody sees into a candle, only into the hollow at its top.
            var middle = new Vec(part.Position.Average(p => p.X), 0, part.Position.Average(p => p.Z)); float top = part.Position.Max(p => p.Y) - .007f;
            return Pack(part with { Index = [.. Enumerable.Range(0, part.Index.Length / 3).Where(t => part.Position[part.Index[3 * t]].Y > top || Enumerable.Range(0, 3).Any(k => { int i = part.Index[3 * t + k]; return Vec.Dot(part.Normal[i], (part.Position[i] - middle) with { Y = 0 }) > 0; })).SelectMany(t => part.Index[(3 * t)..(3 * t + 3)])] });
        }
        return part.Model is "flesh" or "arms" or "relics" ? part : part with { Position = [.. part.Position.Select((p, i) => Inner(part, i) ? p + part.Normal[i] * .0016f : p)] };
    }

    // Halve long edges near the border of what is gone, then cut the triangles along it.
    private static Part Tear(Part part, Func<Vec, float> field, bool rough)
    {
        var position = part.Position.ToList(); var normal = part.Normal.ToList(); var weight = part.Weights.ToList(); var index = part.Index; var value = position.Select(field).ToList(); if (value.TrueForAll(v => v > .05f)) return part;
        int Add(int a, int b, float t) { position.Add(Vec.Lerp(position[a], position[b], t)); normal.Add(Vec.Normalize(Vec.Lerp(normal[a], normal[b], t))); weight.Add(weight[a]); value.Add(field(position[^1])); return position.Count - 1; }
        // Mail frays coarser than steel tears.
        float fine = rough ? .016f : part.Name.StartsWith("body_") ? .012f : part.Name.StartsWith("helm_") || part.Name.StartsWith("blade") ? .0026f : .0042f;
        for (int pass = 0; pass < 4; pass++)
        {
            var made = new Dictionary<(int, int), int>(); var next = new List<int>(index.Length);
            int Middle(int a, int b)
            {
                float long_ = Vec.Distance(position[a], position[b]); if (long_ < fine || Min(Abs(value[a]), Abs(value[b])) > long_ && value[a] * value[b] > 0) return -1; var key = a < b ? (a, b) : (b, a);
                return made.TryGetValue(key, out int m) ? m : made[key] = Add(key.Item1, key.Item2, .5f);
            }
            for (int t = 0; t < index.Length; t += 3)
            {
                int a = index[t], b = index[t + 1], c = index[t + 2], x = Middle(a, b), y = Middle(b, c), z = Middle(c, a); for (int k = 0; k < 2 && (x < 0 || (z >= 0 && y < 0)); k++) (a, b, c, x, y, z) = (b, c, a, y, z, x);
                if (x < 0) next.AddRange([a, b, c]); else if (y < 0) next.AddRange([a, x, c, x, b, c]); else if (z < 0) next.AddRange([x, b, y, a, x, y, a, y, c]); else next.AddRange([a, x, z, x, b, y, z, y, c, x, y, z]);
            }
            if (made.Count == 0) break; index = [.. next];
        }
        var edge = new Dictionary<(int, int), int>(); var kept = new List<int>(index.Length); var rim = new HashSet<int>();
        int Cross(int a, int b) { var key = a < b ? (a, b) : (b, a); if (edge.TryGetValue(key, out int m)) return m; float u = value[key.Item1], v = value[key.Item2]; m = edge[key] = Add(key.Item1, key.Item2, Math.Clamp(u / (u - v), .02f, .98f)); rim.Add(m); return m; }
        for (int t = 0; t < index.Length; t += 3)
        {
            int a = index[t], b = index[t + 1], c = index[t + 2]; bool A = value[a] >= 0, B = value[b] >= 0, C = value[c] >= 0; if (A && B && C) { kept.AddRange([a, b, c]); continue; } if (!A && !B && !C) continue;
            // Turn it until the first corner is the one that differs.
            while (B != C) { (a, b, c) = (b, c, a); (A, B, C) = (B, C, A); }
            int p = Cross(a, b), q = Cross(a, c); if (A) kept.AddRange([a, p, q]); else kept.AddRange([p, b, c, p, c, q]);
        }
        // Both sides of the sheet meet in the middle of its thickness, which closes the torn edge.
        foreach (int i in rim) position[i] -= normal[i] * .0006f;
        return Pack(part with { Position = [.. position], Normal = [.. normal], Weights = [.. weight], Index = [.. kept] });
    }
    private static Part Pack(Part part) => Cut(part, _ => true);
}
