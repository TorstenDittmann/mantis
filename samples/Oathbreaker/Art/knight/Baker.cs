using System.Diagnostics;
using System.Numerics;
using System.Text;
using System.Text.Json.Nodes;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject;
using SkinWeight = Flesh.SkinWeight;
using Vec = System.Numerics.Vector3;

/// <summary>
/// Join the compiled plates and measure what a texture painter would mask by hand. The vertex color carries
/// how open each point is to the light, how sharp its edge is, how deep it sits in a crevice, and a number for its plate.
/// </summary>
static partial class Baker
{
    public sealed record Part(string Name, string Model, Vec[] Position, Vec[] Normal, int[] Index, SkinWeight[] Weights)
    {
        /// <summary>The share of its triangles that it needs, against a plate that nobody has cut finer.</summary>
        public float Need { get; init; } = 1;
    }

    /// <param name="ruin">What the years and other people's swords did to the finished plates.</param>
    /// <param name="dense">How many of the triangles stay, against the knight.</param>
    /// <param name="dark">How much light a triangle needs to stay, from 0 to 255.</param>
    public static void Bake(string folder, string name, string[] models, Smith smith, int rays = 64, Flesh.Build? build = null, float cell = .028f, Func<List<Part>, List<Part>>? ruin = null, float dense = 1, Func<Part, int, int>? dark = null)
    {
        var clock = Stopwatch.StartNew();
        var parts = new List<Part>();
        foreach (string model in models)
        {
            using var file = File.OpenRead(Path.Combine(folder, model + ".glb"));
            var scene = Assets.ReadScene(file);
            foreach (var p in scene.Primitives)
            {
                var world = scene.Nodes[p.NodeIndex].World; string part = scene.Nodes[p.NodeIndex].Name; if (part.EndsWith("_L")) part = part[..^2] + ".L";
                var plate = Shade(part, model, [.. p.Mesh.Indices.Select(i => Vec.Transform(p.Mesh.Vertices[(int)i].Position, world))]);
                if (model == "helm") plate = Refine(plate, [.. smith.Fine.Select(f => (new Vec((float)f.At.X, (float)f.At.Z, (float)-f.At.Y), (float)f.Radius))]);
                var (first, second, share) = smith.Bones[part];
                parts.Add(Carry(plate, first, second, (float)share));
                if (part.EndsWith(".L")) parts.Add(Mirror(parts[^1]));
            }
        }
        build ??= Flesh.Build.Knight;
        foreach (var (piece, flesh) in Flesh.Pieces(build))
            foreach (string cover in (string[])["mail", "cloth", "leather"])
            {
                var part = Cut(new($"body_{cover}{piece[4..]}", "flesh", flesh.Position, flesh.Normal, flesh.Index, flesh.Weights), t => build.Cover(piece, (flesh.Position[flesh.Index[t]] + flesh.Position[flesh.Index[t + 1]] + flesh.Position[flesh.Index[t + 2]]) / 3) == cover);
                if (part.Index.Length == 0) continue;
                parts.Add(part); if (piece.EndsWith(".L")) parts.Add(Mirror(part));
            }
        if (ruin != null) parts = ruin(parts);
        // Light is measured with the arms and legs a little apart, so that they do not shade each other for good.
        var stand = Stand(); var posed = parts.Select(p => Move(p, stand)).ToArray();
        Tree Around(Func<Part, bool> which) => new([.. posed.Where(which).SelectMany(p => p.Index.Select(i => p.Position[i]))]);
        // What he carries moves on its own, so it neither shades him nor is shaded by him.
        var body = Around(p => p.Model != "arms"); var arms = parts.Any(p => p.Model == "arms") ? Around(p => p.Model == "arms") : body;
        var colors = parts.Select((p, k) => Masks(p, posed[k], k, p.Model == "arms" ? arms : body, rays)).ToArray();
        // Nobody ever sees the inside of a plate where no light gets in.
        int all = parts.Sum(p => p.Index.Length / 3);
        for (int k = 0; k < parts.Count; k++)
        {
            var (part, color) = (parts[k], colors[k]); if (part.Name.StartsWith("cloth")) continue;
            if (part.Model == "flesh")
            {
                // Skin stays near every joint, where plates part when he moves.
                if (part.Name.EndsWith("_skirt") && dense >= 1) continue;
                var mid = Cut(part, t => !Flesh.Covered(part.Position[part.Index[t]]) || (color[part.Index[t]] & 255) > 8, color, out colors[k]); parts[k] = Thin(mid, ref colors[k], .5f * dense * part.Need); continue;
            }
            var kept = Cut(part, t => Math.Max(color[part.Index[t]] & 255, Math.Max(color[part.Index[t + 1]] & 255, color[part.Index[t + 2]] & 255)) > (dark?.Invoke(part, t) ?? 13), color, out colors[k]); Seep(kept, colors[k]); parts[k] = Thin(kept, ref colors[k], (part.Model == "helm" ? .50f : .55f) * dense * part.Need);
        }
        System.Numerics.Vector2[]? Lay(Part p) => smith.Bands.TryGetValue(p.Name, out var shape) ? Strip(p, shape) : p.Name.EndsWith(".R") && smith.Bands.TryGetValue(p.Name[..^1] + "L", out var other) ? Strip(p with { Position = [.. p.Position.Select(v => v with { X = -v.X })] }, other) : null;
        var strips = parts.Select(Lay).ToArray();
        Write(Path.Combine(folder, name + ".glb"), parts, colors, strips);
        // The same suit for the far side of a hall and for shadows.
        var (fewer, faded) = (new List<Part>(), new List<uint[]>()); var ribbons = new List<System.Numerics.Vector2[]?>(); 
        for (int k = 0; k < parts.Count; k++)
        {
            var color = colors[k]; var small = parts[k];
            // Writing keeps all its points, because each knows its place along the strip.
            if (Kind(small.Name) != "band") small = Far(small, ref color, .055f); fewer.Add(small); faded.Add(color); ribbons.Add(strips[k] == null || small == parts[k] ? strips[k] : Lay(small));
        }
        Write(Path.Combine(folder, name + "_mid.glb"), fewer, [.. faded], [.. ribbons]);
        // And a handful of triangles for shadows and for everyone at the other end of a hall.
        var (few, dim, laces) = Coarse(parts, colors, strips, cell); Write(Path.Combine(folder, name + "_far.glb"), few, dim, laces);
        Console.WriteLine($"{name}_far: {few.Sum(p => p.Index.Length / 3)} triangles");
        Console.WriteLine($"{name}_mid: {fewer.Sum(p => p.Index.Length / 3)} triangles");
        Console.WriteLine($"{name}: {parts.Count} parts, {parts.Sum(p => p.Index.Length / 3)} of {all} triangles, masks in {clock.Elapsed.TotalSeconds:0.0} s");
        foreach (var g in parts.GroupBy(p => p.Model)) Console.WriteLine($"  {g.Key}: {g.Sum(p => p.Index.Length / 3)}");
    }

    static int Bone(string name) => Array.FindIndex(Rig.Joints, j => j.Name == name) is >= 0 and var i ? i : throw new ArgumentException($"No bone '{name}'.");
    static Part Carry(Part part, string first, string second, float share)
    {
        var weight = new SkinWeight(Bone(first), Bone(second), 0, 0, new(1 - share, share, 0, 0)); return part with { Weights = [.. part.Position.Select(_ => weight)] };
    }
    static Part Mirror(Part part)
    {
        static Vec Flip(Vec v) => v with { X = -v.X }; static int Other(int bone) => Rig.Joints[bone].Name is var name && name.EndsWith(".L") ? Bone(name[..^1] + "R") : bone;
        int[] other = [.. Enumerable.Range(0, Rig.Count).Select(Other)];
        var index = part.Index.ToArray(); for (int t = 0; t < index.Length; t += 3) (index[t + 1], index[t + 2]) = (index[t + 2], index[t + 1]);
        return new(part.Name[..^1] + "R", part.Model, [.. part.Position.Select(Flip)], [.. part.Normal.Select(Flip)], index, [.. part.Weights.Select(w => w with { A = other[w.A], B = other[w.B], C = other[w.C], D = other[w.D] })]);
    }
    static Part Cut(Part part, Func<int, bool> keep) => Cut(part, keep, new uint[part.Position.Length], out _);
    static Part Cut(Part part, Func<int, bool> keep, uint[] color, out uint[] kept)
    {
        var map = new Dictionary<int, int>(); var order = new List<int>(); var index = new List<int>();
        for (int t = 0; t < part.Index.Length; t += 3)
            if (keep(t)) for (int c = 0; c < 3; c++) { int i = part.Index[t + c]; if (!map.TryGetValue(i, out int m)) { map[i] = m = order.Count; order.Add(i); } index.Add(m); }
        kept = [.. order.Select(i => color[i])];
        return part with { Position = [.. order.Select(i => part.Position[i])], Normal = [.. order.Select(i => part.Normal[i])], Index = [.. index], Weights = [.. order.Select(i => part.Weights[i])] };
    }
    /// <summary>
    /// A point that lies under another plate is all dirt, and the shader would draw that dirt out to the next point in the open. It takes the look
    /// of the open points beside it instead.
    /// </summary>
    static void Seep(Part part, uint[] color)
    {
        const int Buried = 46; var near = new Dictionary<Vec, HashSet<Vec>>(); var look = new Dictionary<Vec, (int, int, int)>();
        for (int i = 0; i < color.Length; i++) if ((color[i] & 255) > Buried) look[part.Position[i]] = ((int)(color[i] & 255), (int)(color[i] >> 8 & 255), (int)(color[i] >> 16 & 255));
        for (int t = 0; t < part.Index.Length; t++)
        {
            var a = part.Position[part.Index[t]]; var b = part.Position[part.Index[t % 3 == 2 ? t - 2 : t + 1]];
            (near.TryGetValue(a, out var x) ? x : near[a] = []).Add(b); (near.TryGetValue(b, out var y) ? y : near[b] = []).Add(a);
        }
        for (int pass = 0; pass < 3; pass++)
        {
            var found = near.Where(n => !look.ContainsKey(n.Key)).Select(n => (n.Key, Open: n.Value.Where(look.ContainsKey).Select(v => look[v]).ToArray())).Where(n => n.Open.Length > 0).ToArray();
            foreach (var (at, open) in found) look[at] = ((int)open.Average(o => o.Item1), (int)open.Average(o => o.Item2), (int)open.Average(o => o.Item3));
        }
        for (int i = 0; i < color.Length; i++) if (look.TryGetValue(part.Position[i], out var l)) color[i] = color[i] & 0xff000000 | (uint)l.Item1 | (uint)l.Item2 << 8 | (uint)l.Item3 << 16;
    }
    /// <summary>Drop triangles where the plate is nearly flat. Points only disappear, so the rest keep what was measured on them.</summary>
    static Part Thin(Part part, ref uint[] color, float share)
    {
        if (part.Index.Length < 3 * 200) return part;
        var mesh = MeshReducer.Simplify(new Mesh([.. part.Position.Select((p, i) => new Vertex(p, part.Normal[i], new Vector4(i, 0, 0, 0), default))], [.. part.Index.Select(i => (uint)i)]), (int)(part.Index.Length / 3 * share));
        int[] from = [.. mesh.Vertices.Select(v => (int)v.Color.X)]; var old = color; color = [.. from.Select(i => old[i])];
        return part with { Position = [.. from.Select(i => part.Position[i])], Normal = [.. from.Select(i => part.Normal[i])], Index = [.. mesh.Indices.Select(i => (int)i)], Weights = [.. from.Select(i => part.Weights[i])] };
    }
    /// <summary>A part as seen from across a room: creases may go, and the light is smoothed anew over what is left.</summary>
    static Part Far(Part part, ref uint[] color, float share)
    {
        var hull = Hull(part, share, .003f); var at = Enumerable.Range(0, part.Position.Length).GroupBy(i => part.Position[i]).ToDictionary(g => g.Key, g => g.ToArray());
        // Every corner takes the finer model's light from the side of the crease it lies on.
        var smooth = Shade(part.Name, part.Model, [.. hull.Index.Select(i => hull.Position[i])]); int[] from = [.. smooth.Position.Select((p, i) => at[p].MaxBy(k => Vec.Dot(part.Normal[k], smooth.Normal[i])))]; var old = color; color = [.. from.Select(i => old[i])];
        return smooth with { Normal = [.. from.Select(i => part.Normal[i])], Weights = [.. from.Select(i => part.Weights[i])] };
    }
    /// <summary>Only the shape of a part, for depth.</summary>
    static Part Hull(Part part, float share, float stray)
    {
        var at = new Dictionary<Vec, int>(); for (int i = 0; i < part.Position.Length; i++) at.TryAdd(part.Position[i], i);
        var mesh = MeshReducer.ShadowProxy(new Mesh([.. part.Position.Select(p => new Vertex(p, Vec.UnitY, Vector4.One, default))], [.. part.Index.Select(i => (uint)i)]), share, stray); int[] from = [.. mesh.Vertices.Select(v => at[v.Position])];
        return new(part.Name, part.Model, [.. mesh.Vertices.Select(v => v.Position)], [.. from.Select(i => part.Normal[i])], [.. mesh.Indices.Select(i => (int)i)], [.. from.Select(i => part.Weights[i])]);
    }
    /// <summary>
    /// Everything that wears the same surface on the same limb, gathered into cells of a grid. The cells of an arm never take points of the trunk
    /// beside it. The whole lies a little inside the finer models, so that its shadow never falls on them.
    /// </summary>
    static (List<Part>, uint[][], System.Numerics.Vector2[]?[]) Coarse(List<Part> parts, uint[][] colors, System.Numerics.Vector2[]?[] strips, float cell)
    {
        var made = new List<Part>(); var shades = new List<uint[]>(); var laces = new List<System.Numerics.Vector2[]?>();
        static int Limb(SkinWeight w)
        {
            int bone = w.A; float most = w.W.X; if (w.W.Y > most) (bone, most) = (w.B, w.W.Y); if (w.W.Z > most) bone = w.C;
            for (int b = bone; b > 0; b = Rig.Joints[b].Parent) if (b is Rig.ClavL or Rig.ClavR or Rig.ThighL or Rig.ThighR or Rig.Head or Rig.Sword or Rig.Shield) return b; return 0;
        }
        foreach (var kind in Enumerable.Range(0, parts.Count).GroupBy(k => Kind(parts[k].Name)))
        {
            var cells = new Dictionary<(int, int, int, int), int>(); var sum = new List<(Vec At, Vec Out, float Count, int Part, int Point, float Far)>(); var index = new List<int>(); var seen = new HashSet<(int, int, int)>();
            // Two rounds: first the middle of every cell, then the point nearest to it, which gives its weights and its look.
            foreach (int k in kind)
            {
                var part = parts[k]; var own = new int[part.Position.Length];
                for (int i = 0; i < own.Length; i++)
                {
                    var p = part.Position[i]; var key = (Limb(part.Weights[i]), (int)MathF.Floor(p.X / cell + .5f), (int)MathF.Floor(p.Y / cell), (int)MathF.Floor(p.Z / cell + .5f));
                    if (!cells.TryGetValue(key, out own[i])) { cells[key] = own[i] = sum.Count; sum.Add((default, default, 0, k, i, float.MaxValue)); }
                    // The open side of a sheet counts, not the one that lies on the body.
                    var c = sum[own[i]]; float open = (colors[k][i] & 255) / 255f; open = open * open * open + .001f; sum[own[i]] = c with { At = c.At + p * open, Out = c.Out + part.Normal[i] * open, Count = c.Count + open };
                }
                for (int t = 0; t < part.Index.Length; t += 3)
                {
                    int a = own[part.Index[t]], b = own[part.Index[t + 1]], c = own[part.Index[t + 2]]; if (a == b || b == c || c == a) continue;
                    // What lies under a plate is not missed, and of the two sides of a sheet one is enough.
                    if (kind.Key != "blade" && Math.Max(colors[k][part.Index[t]] & 255, Math.Max(colors[k][part.Index[t + 1]] & 255, colors[k][part.Index[t + 2]] & 255)) < 70) continue;
                    while (a > b || a > c) (a, b, c) = (b, c, a); if (!seen.Contains((a, c, b)) && seen.Add((a, b, c))) index.AddRange([a, b, c]);
                }
            }
            foreach (int k in kind) for (int i = 0; i < parts[k].Position.Length; i++)
            {
                var p = parts[k].Position[i]; int at = cells[(Limb(parts[k].Weights[i]), (int)MathF.Floor(p.X / cell + .5f), (int)MathF.Floor(p.Y / cell), (int)MathF.Floor(p.Z / cell + .5f))];
                var c = sum[at]; float far = Vec.DistanceSquared(p, c.At / c.Count) - .00004f * (colors[k][i] & 255); if (far < c.Far) sum[at] = c with { Part = k, Point = i, Far = far };
            }
            bool thin = kind.Key is "vane" or "gilt" or "blade" or "brass"; var normal = sum.Select(c => c.Out.LengthSquared() > 1e-4f * c.Count * c.Count ? Vec.Normalize(c.Out) : parts[c.Part].Normal[c.Point]).ToArray();
            made.Add(new(parts[kind.First()].Name, "", [.. sum.Select((c, i) => c.At / c.Count - (thin ? default : normal[i] * .005f))], normal, [.. index], [.. sum.Select(c => parts[c.Part].Weights[c.Point])]));
            shades.Add([.. sum.Select(c => colors[c.Part][c.Point])]); laces.Add(strips[kind.First()] == null ? null : [.. sum.Select(c => strips[c.Part]![c.Point])]);
        }
        return (made, [.. shades], [.. laces]);
    }
    static Matrix4x4[] Stand()
    {
        var local = Rig.Bind.ToArray();
        void Set(int bone, float x, float z) => local[bone] = local[bone] with { Rotation = Quaternion.CreateFromYawPitchRoll(0, x, z) };
        foreach (int side in (int[])[1, -1])
        {
            Set(side > 0 ? Rig.ArmL : Rig.ArmR, 0, side * .62f); Set(side > 0 ? Rig.CopL : Rig.CopR, 0, side * .28f); Set(side > 0 ? Rig.ForeL : Rig.ForeR, -.35f, 0); Set(side > 0 ? Rig.CouterL : Rig.CouterR, -.18f, 0); Set(side > 0 ? Rig.LameL : Rig.LameR, 0, side * .62f); Set(side > 0 ? Rig.CubitL : Rig.CubitR, -.35f, 0);
            Set(side > 0 ? Rig.ThighL : Rig.ThighR, 0, side * .16f); Set(side > 0 ? Rig.TassetL : Rig.TassetR, 0, side * .14f);
        }
        var world = new JointPose[Rig.Count]; Rig.Resolve(local, default, 0, 1, world);
        return [.. world.Select((w, i) => Matrix4x4.CreateTranslation(-Rig.At(i)) * w.Matrix)];
    }
    static Part Move(Part part, Matrix4x4[] bones)
    {
        var position = new Vec[part.Position.Length]; var normal = new Vec[position.Length];
        Parallel.For(0, position.Length, i =>
        {
            var w = part.Weights[i]; var m = bones[w.A] * w.W.X + bones[w.B] * w.W.Y + bones[w.C] * w.W.Z + bones[w.D] * w.W.W;
            position[i] = Vec.Transform(part.Position[i], m); normal[i] = Vec.Normalize(Vec.TransformNormal(part.Normal[i], m));
        });
        return part with { Position = position, Normal = normal };
    }

    /// <summary>Smooth normals weighted by area, so a small cut does not bend the light on the large faces beside it.</summary>
    static Part Shade(string name, string model, Vec[] corners)
    {
        const float Crease = .80f;
        int n = corners.Length; var faces = new Vec[n / 3]; var at = new Dictionary<(int, int, int), List<int>>();
        for (int i = 0; i < n; i++)
        {
            if (i % 3 == 0) faces[i / 3] = Vec.Cross(corners[i + 1] - corners[i], corners[i + 2] - corners[i]);
            var p = corners[i]; var key = ((int)MathF.Round(p.X * 5e4f), (int)MathF.Round(p.Y * 5e4f), (int)MathF.Round(p.Z * 5e4f));
            (at.TryGetValue(key, out var list) ? list : at[key] = []).Add(i);
        }
        var made = new Dictionary<(Vec, Vec), int>(); var position = new List<Vec>(); var normal = new List<Vec>(); var index = new int[n];
        foreach (var group in at.Values) foreach (int i in group)
        {
            var own = faces[i / 3]; float size = own.Length(); if (size < 1e-14f) { own = Vec.UnitY; size = 1; }
            var sum = Vec.Zero;
            foreach (int j in group) { var f = faces[j / 3]; if (Vec.Dot(f, own) >= Crease * f.Length() * size) sum += f; }
            sum = Vec.Normalize(sum.LengthSquared() > 0 ? sum : own); sum = new(MathF.Round(sum.X, 3), MathF.Round(sum.Y, 3), MathF.Round(sum.Z, 3));
            if (!made.TryGetValue((corners[group[0]], sum), out index[i])) { made[(corners[group[0]], sum)] = index[i] = position.Count; position.Add(corners[group[0]]); normal.Add(Vec.Normalize(sum)); }
        }
        return new(name, model, [.. position], [.. normal], index, []);
    }

    /// <summary>Move every point of a part. A normal turns with the two directions that lie in the surface.</summary>
    internal static Part Bend(Part part, Func<Vec, Vec> way)
    {
        var position = new Vec[part.Position.Length]; var normal = new Vec[position.Length];
        Parallel.For(0, position.Length, i =>
        {
            var p = part.Position[i]; var n = part.Normal[i]; var a = Vec.Normalize(Vec.Cross(n, MathF.Abs(n.Y) < .8f ? Vec.UnitY : Vec.UnitX)); var b = Vec.Cross(n, a); const float e = .0005f;
            position[i] = way(p); normal[i] = Vec.Normalize(Vec.Cross(way(p + a * e) - way(p - a * e), way(p + b * e) - way(p - b * e)));
        });
        return part with { Position = position, Normal = normal };
    }

    /// <summary>Halve long edges near a cut until none is longer than a millimetre and a half. The shape stays as it is.</summary>
    internal static Part Refine(Part part, (Vec At, float Radius)[] places)
    {
        var position = part.Position.ToList(); var normal = part.Normal.ToList(); var index = part.Index;
        bool Long(int a, int b)
        {
            var p = position[a]; var q = position[b]; if (Vec.DistanceSquared(p, q) < .0015f * .0015f) return false;
            foreach (var (at, radius) in places)
            {
                float t = Math.Clamp(Vec.Dot(at - p, q - p) / Vec.DistanceSquared(p, q), 0, 1);
                if (Vec.DistanceSquared(Vec.Lerp(p, q, t), at) < radius * radius) return true;
            }
            return false;
        }
        for (int pass = 0; pass < 4; pass++)
        {
            var made = new Dictionary<(int, int), int>(); var next = new List<int>(index.Length);
            int Middle(int a, int b)
            {
                if (!Long(a, b)) return -1;
                var key = a < b ? (a, b) : (b, a);
                if (made.TryGetValue(key, out int m)) return m;
                position.Add((position[key.Item1] + position[key.Item2]) / 2); normal.Add(Vec.Normalize(normal[a] + normal[b]));
                return made[key] = position.Count - 1;
            }
            for (int t = 0; t < index.Length; t += 3)
            {
                int a = index[t], b = index[t + 1], c = index[t + 2], x = Middle(a, b), y = Middle(b, c), z = Middle(c, a);
                // Turn the triangle until its first edge is cut and, with two cuts, its last edge is whole.
                for (int k = 0; k < 2 && (x < 0 || (z >= 0 && y < 0)); k++) (a, b, c, x, y, z) = (b, c, a, y, z, x);
                if (x < 0) next.AddRange([a, b, c]);
                else if (y < 0) next.AddRange([a, x, c, x, b, c]);
                else if (z < 0) next.AddRange([x, b, y, a, x, y, a, y, c]);
                else next.AddRange([a, x, z, x, b, y, z, y, c, x, y, z]);
            }
            if (made.Count == 0) break;
            index = [.. next];
        }
        return part with { Position = [.. position], Normal = [.. normal], Index = index };
    }

    /// <summary>Metres along a strip from its middle, and 0 to 1 across it.</summary>
    static System.Numerics.Vector2[] Strip(Part part, Func<double, double, P> shape)
    {
        const int Columns = 1200, Lines = 8;
        Vec At(double u, double v) { var p = shape(u, v); return new((float)p.X, (float)p.Z, (float)-p.Y); }
        var grid = new Vec[(Columns + 1) * (Lines + 1)]; var along = new float[Columns + 1];
        for (int i = 0; i <= Columns; i++) for (int j = 0; j <= Lines; j++) grid[j * (Columns + 1) + i] = At((double)i / Columns, (double)j / Lines);
        for (int i = 1; i <= Columns; i++) along[i] = along[i - 1] + Vec.Distance(grid[Lines / 2 * (Columns + 1) + i], grid[Lines / 2 * (Columns + 1) + i - 1]);
        var result = new System.Numerics.Vector2[part.Position.Length];
        Parallel.For(0, result.Length, k =>
        {
            var p = part.Position[k]; int best = 0; float least = float.MaxValue;
            for (int g = 0; g < grid.Length; g++) { float d = Vec.DistanceSquared(grid[g], p); if (d < least) { least = d; best = g; } }
            int i = Math.Clamp(best % (Columns + 1), 1, Columns - 1), j = Math.Clamp(best / (Columns + 1), 1, Lines - 1), c = j * (Columns + 1) + i;
            var a = (grid[c + 1] - grid[c - 1]) / 2; var b = (grid[c + Columns + 1] - grid[c - Columns - 1]) / 2; var r = p - grid[c];
            float aa = a.LengthSquared(), bb = b.LengthSquared(), ab = Vec.Dot(a, b), ar = Vec.Dot(a, r), br = Vec.Dot(b, r), det = aa * bb - ab * ab;
            float s = (ar * bb - br * ab) / det, t = (br * aa - ar * ab) / det;
            result[k] = new(along[i] + s * MathF.Sqrt(aa) - along[^1] / 2, (j + t) / Lines);
        });
        return result;
    }

    static uint[] Masks(Part part, Part posed, int number, Tree tree, int rays)
    {
        int n = part.Position.Length;
        // Weld by position: Sculta splits vertices along creases, and an edge needs both of its sides.
        var weld = new int[n]; var first = new Dictionary<(int, int, int), int>(); var spots = new List<Vec>();
        for (int i = 0; i < n; i++)
        {
            var p = part.Position[i];
            var key = ((int)MathF.Round(p.X * 5e4f), (int)MathF.Round(p.Y * 5e4f), (int)MathF.Round(p.Z * 5e4f));
            if (!first.TryGetValue(key, out weld[i])) { first[key] = weld[i] = spots.Count; spots.Add(p); }
        }
        var normal = new Vec[spots.Count];
        var near = new HashSet<int>[spots.Count];
        for (int i = 0; i < near.Length; i++) near[i] = [];
        for (int t = 0; t < part.Index.Length; t += 3)
        {
            int a = weld[part.Index[t]], b = weld[part.Index[t + 1]], c = weld[part.Index[t + 2]];
            if (a == b || b == c || a == c) continue;
            var face = Vec.Cross(spots[b] - spots[a], spots[c] - spots[a]);
            normal[a] += face; normal[b] += face; normal[c] += face;
            near[a].Add(b); near[a].Add(c); near[b].Add(a); near[b].Add(c); near[c].Add(a); near[c].Add(b);
        }
        for (int i = 0; i < normal.Length; i++) normal[i] = Vec.Normalize(normal[i] + new Vec(1e-12f));
        // Bend per metre along the surface, positive over an edge and negative in a groove.
        var bend = new float[spots.Count];
        for (int i = 0; i < bend.Length; i++)
        {
            float sum = 0, weight = 0;
            foreach (int j in near[i])
            {
                var d = spots[j] - spots[i]; float l = d.Length();
                if (l < 1e-6f) continue;
                sum += Vec.Dot(normal[j] - normal[i], d) / (l * l) * l; weight += l;
            }
            bend[i] = weight > 0 ? Math.Clamp(sum / weight, -900, 900) : 0;
        }
        // Spread over about two millimetres so that wear has a soft border.
        for (int pass = 0; pass < 3; pass++)
        {
            var next = new float[bend.Length];
            for (int i = 0; i < bend.Length; i++)
            {
                float sum = bend[i], weight = 1;
                foreach (int j in near[i])
                {
                    float w = MathF.Exp(-Vec.DistanceSquared(spots[i], spots[j]) / (.0011f * .0011f));
                    sum += w * bend[j]; weight += w;
                }
                next[i] = sum / weight;
            }
            bend = next;
        }
        var result = new uint[n];
        Parallel.For(0, n, i =>
        {
            const float Far = .16f, Near = .014f;
            var up = posed.Normal[i]; var at = posed.Position[i] + up * .0004f;
            var side = Vec.Normalize(MathF.Abs(up.Y) < .9f ? Vec.Cross(up, Vec.UnitY) : Vec.Cross(up, Vec.UnitX));
            var other = Vec.Cross(up, side);
            float open = 0, free = 0;
            float turn = (uint)HashCode.Combine(weld[i] * 7919) % 1000 * .00628f;
            turn = (weld[i] * 2.399963f) % MathF.Tau;
            for (int r = 0; r < rays; r++)
            {
                float u = (r + .5f) / rays, radius = MathF.Sqrt(u), angle = r * 2.399963f + turn;
                var ray = side * (radius * MathF.Cos(angle)) + other * (radius * MathF.Sin(angle)) + up * MathF.Sqrt(1 - u);
                float hit = tree.Cast(at, ray, Far);
                open += hit >= Far ? 1 : .35f * hit / Far;
                free += Math.Min(1, hit / Near);
            }
            float curve = Math.Clamp(.5f + bend[weld[i]] / 700, 0, 1);
            result[i] = Pack(open / rays) | Pack(curve) << 8 | Pack(1 - free / rays) << 16 | (uint)(number * 37 % 251 + 2) << 24;
        });
        return result;
    }
    /// <summary>The surface that a part wears, from the first word of its name.</summary>
    static string Kind(string part) => part.StartsWith("body_") ? part.Split('_')[1].Split('.')[0] : part[..part.IndexOf('_')] is var kind && kind is "brass" or "band" or "vane" or "gilt" or "leather" or "wool" or "blade" or "shield" ? kind : part == "cloth_cap" ? "cap" : "steel";
    static byte[] Shares(Vector4 w)
    {
        // Four bytes that add up to exactly one.
        byte y = (byte)MathF.Round(w.Y * 255), z = (byte)MathF.Round(w.Z * 255), last = (byte)MathF.Round(w.W * 255); return [(byte)(255 - y - z - last), y, z, last];
    }
    static uint Pack(float x) => (uint)Math.Clamp((int)MathF.Round(x * 255), 0, 255);

    static void Write(string path, List<Part> parts, uint[][] colors, System.Numerics.Vector2[]?[] strips)
    {
        using var binary = new MemoryStream();
        var views = new JsonArray(); var accessors = new JsonArray(); var meshes = new JsonArray(); var nodes = new JsonArray();
        int Store<T>(T[] data, int component, string type, int count, bool normalized = false, JsonArray? min = null, JsonArray? max = null) where T : unmanaged
        {
            int start = (int)binary.Position;
            binary.Write(System.Runtime.InteropServices.MemoryMarshal.AsBytes(data.AsSpan()));
            views.Add(new JsonObject { ["buffer"] = 0, ["byteOffset"] = start, ["byteLength"] = (int)binary.Position - start });
            while (binary.Position % 4 != 0) binary.WriteByte(0);
            var accessor = new JsonObject { ["bufferView"] = views.Count - 1, ["componentType"] = component, ["count"] = count, ["type"] = type };
            if (normalized) accessor["normalized"] = true;
            if (min != null) { accessor["min"] = min; accessor["max"] = max; }
            accessors.Add(accessor);
            return accessors.Count - 1;
        }
        // The skeleton first, then one skinned mesh for each kind of surface.
        for (int i = 0; i < Rig.Count; i++)
        {
            var bind = Rig.Bind[i]; var node = new JsonObject { ["name"] = bind.Name, ["translation"] = new JsonArray(bind.Translation.X, bind.Translation.Y, bind.Translation.Z) };
            int[] children = [.. Enumerable.Range(0, Rig.Count).Where(c => Rig.Bind[c].Parent == i)];
            if (children.Length > 0) node["children"] = new JsonArray([.. children.Select(c => (JsonNode)c)]);
            nodes.Add(node);
        }
        int inverse = Store([.. Rig.InverseBind], 5126, "MAT4", Rig.Count);
        foreach (var kind in Enumerable.Range(0, parts.Count).GroupBy(k => Kind(parts[k].Name)))
        {
            int offset = 0; var index = new List<uint>(); foreach (int k in kind) { index.AddRange(parts[k].Index.Select(i => (uint)(i + offset))); offset += parts[k].Position.Length; }
            Vec[] position = [.. kind.SelectMany(k => parts[k].Position)], normal = [.. kind.SelectMany(k => parts[k].Normal)]; SkinWeight[] weight = [.. kind.SelectMany(k => parts[k].Weights)]; uint[] color = [.. kind.SelectMany(k => colors[k])];
            var low = position.Aggregate(Vec.Min); var high = position.Aggregate(Vec.Max);
            var attributes = new JsonObject
            {
                ["POSITION"] = Store(position, 5126, "VEC3", offset, false, new JsonArray(low.X, low.Y, low.Z), new JsonArray(high.X, high.Y, high.Z)),
                ["NORMAL"] = Store(normal, 5126, "VEC3", offset), ["COLOR_0"] = Store(color, 5121, "VEC4", offset, true),
                ["JOINTS_0"] = Store([.. weight.SelectMany(w => (byte[])[(byte)w.A, (byte)w.B, (byte)w.C, (byte)w.D])], 5121, "VEC4", offset), ["WEIGHTS_0"] = Store([.. weight.SelectMany(w => Shares(w.W))], 5121, "VEC4", offset, true),
            };
            if (kind.Key is "band" or "vane" or "gilt") attributes["TEXCOORD_0"] = Store([.. kind.SelectMany(k => strips[k]!)], 5126, "VEC2", offset);
            meshes.Add(new JsonObject { ["name"] = kind.Key, ["primitives"] = new JsonArray(new JsonObject { ["attributes"] = attributes, ["indices"] = Store([.. index], 5125, "SCALAR", index.Count), ["material"] = 0 }) });
            nodes.Add(new JsonObject { ["name"] = kind.Key, ["mesh"] = meshes.Count - 1, ["skin"] = 0 });
        }
        var document = new JsonObject
        {
            ["asset"] = new JsonObject { ["version"] = "2.0", ["generator"] = "Oathbreaker armory" },
            ["scene"] = 0, ["scenes"] = new JsonArray(new JsonObject { ["nodes"] = new JsonArray([0, .. Enumerable.Range(Rig.Count, meshes.Count).Select(i => (JsonNode)i)]) }),
            ["nodes"] = nodes, ["meshes"] = meshes,
            ["skins"] = new JsonArray(new JsonObject { ["joints"] = new JsonArray([.. Enumerable.Range(0, Rig.Count).Select(i => (JsonNode)i)]), ["inverseBindMatrices"] = inverse, ["skeleton"] = 0 }),
            ["materials"] = new JsonArray(new JsonObject { ["name"] = "Armour", ["pbrMetallicRoughness"] = new JsonObject() }),
            ["accessors"] = accessors, ["bufferViews"] = views, ["buffers"] = new JsonArray(new JsonObject { ["byteLength"] = (int)binary.Length }),
        };
        byte[] json = Encoding.UTF8.GetBytes(document.ToJsonString());
        int padded = (json.Length + 3) & ~3;
        using var file = new BinaryWriter(File.Create(path));
        file.Write(0x46546C67u); file.Write(2u); file.Write((uint)(28 + padded + binary.Length));
        file.Write((uint)padded); file.Write(0x4E4F534Au); file.Write(json); for (int i = json.Length; i < padded; i++) file.Write((byte)' ');
        file.Write((uint)binary.Length); file.Write(0x004E4942u); file.Write(binary.ToArray());
    }

    /// <summary>A bounding volume tree over loose triangles, for rays that only need the nearest distance.</summary>
    internal sealed class Tree
    {
        readonly Vec[] _corner; readonly int[] _order; readonly List<(Vec Min, Vec Max, int Start, int Count, int Right)> _nodes = [];
        public Tree(Vec[] corners)
        {
            _corner = corners; int n = corners.Length / 3; _order = [.. Enumerable.Range(0, n)];
            var center = Enumerable.Range(0, n).Select(i => (corners[3 * i] + corners[3 * i + 1] + corners[3 * i + 2]) / 3).ToArray();
            Build(0, n, center);
        }
        int Build(int start, int count, Vec[] center)
        {
            Vec min = new(float.MaxValue), max = new(float.MinValue);
            for (int i = start; i < start + count; i++) for (int k = 0; k < 3; k++)
            {
                var p = _corner[3 * _order[i] + k]; min = Vec.Min(min, p); max = Vec.Max(max, p);
            }
            int node = _nodes.Count; _nodes.Add((min, max, start, count, 0));
            if (count <= 4) return node;
            var size = max - min; int axis = size.X > size.Y && size.X > size.Z ? 0 : size.Y > size.Z ? 1 : 2;
            Array.Sort(_order, start, count, Comparer<int>.Create((a, b) => center[a][axis].CompareTo(center[b][axis])));
            int half = count / 2;
            Build(start, half, center);
            int right = Build(start + half, count - half, center);
            _nodes[node] = (min, max, start, 0, right);
            return node;
        }
        public float Cast(Vec from, Vec ray, float far)
        {
            Span<int> stack = stackalloc int[64]; int top = 0; stack[top++] = 0;
            var inverse = Vec.One / new Vec(Safe(ray.X), Safe(ray.Y), Safe(ray.Z));
            var nodes = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_nodes);
            while (top > 0)
            {
                int index = stack[--top]; ref readonly var node = ref nodes[index];
                var a = (node.Min - from) * inverse; var b = (node.Max - from) * inverse;
                var low = Vec.Min(a, b); var high = Vec.Max(a, b);
                float enter = MathF.Max(0, MathF.Max(low.X, MathF.Max(low.Y, low.Z))), leave = MathF.Min(far, MathF.Min(high.X, MathF.Min(high.Y, high.Z)));
                if (enter > leave) continue;
                if (node.Count == 0) { stack[top++] = index + 1; stack[top++] = node.Right; continue; }
                for (int i = node.Start; i < node.Start + node.Count; i++)
                {
                    int t = 3 * _order[i]; var p = _corner[t]; var e = _corner[t + 1] - p; var f = _corner[t + 2] - p;
                    var h = Vec.Cross(ray, f); float d = Vec.Dot(e, h);
                    if (MathF.Abs(d) < 1e-14f) continue;
                    var s = from - p; float u = Vec.Dot(s, h) / d; if (u < 0 || u > 1) continue;
                    var q = Vec.Cross(s, e); float v = Vec.Dot(ray, q) / d; if (v < 0 || u + v > 1) continue;
                    float hit = Vec.Dot(f, q) / d; if (hit > 0 && hit < far) far = hit;
                }
            }
            return far;
        }
        static float Safe(float x) => MathF.Abs(x) < 1e-12f ? 1e-12f : x;
    }
}
