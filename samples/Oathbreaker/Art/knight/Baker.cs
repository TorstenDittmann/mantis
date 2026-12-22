using System.Diagnostics;
using System.Numerics;
using System.Text;
using System.Text.Json.Nodes;
using Mantis.Game;
using Mantis.Rendering;
using Vec = System.Numerics.Vector3;

/// <summary>
/// Join the compiled plates and measure what a texture painter would mask by hand. The vertex color carries
/// how open each point is to the light, how sharp its edge is, how deep it sits in a crevice, and a number for its plate.
/// </summary>
static class Baker
{
    sealed record Part(string Name, string Model, Vec[] Position, Vec[] Normal, int[] Index);

    public static void Bake(string folder, string name, string[] models, Smith smith)
    {
        var clock = Stopwatch.StartNew();
        var parts = new List<Part>();
        foreach (string model in models)
        {
            using var file = File.OpenRead(Path.Combine(folder, model + ".glb"));
            var scene = Assets.ReadScene(file);
            foreach (var p in scene.Primitives)
            {
                var world = scene.Nodes[p.NodeIndex].World;
                parts.Add(Shade(scene.Nodes[p.NodeIndex].Name, model, [.. p.Mesh.Indices.Select(i => Vec.Transform(p.Mesh.Vertices[(int)i].Position, world))]));
            }
        }
        for (int i = 0; i < parts.Count; i++) parts[i] = Refine(parts[i], [.. smith.Fine.Select(f => (new Vec((float)f.At.X, (float)f.At.Z, (float)-f.At.Y), (float)f.Radius))]);
        var tree = new Tree([.. parts.SelectMany(p => p.Index.Select(i => p.Position[i]))]);
        var colors = parts.Select((p, k) => Masks(p, k, tree)).ToArray();
        var strips = parts.Select(p => smith.Bands.TryGetValue(p.Name, out var shape) ? Strip(p, shape) : null).ToArray();
        Write(Path.Combine(folder, name + ".glb"), parts, colors, strips);
        Console.WriteLine($"{name}: {parts.Count} plates, {parts.Sum(p => p.Index.Length / 3)} triangles, masks in {clock.Elapsed.TotalSeconds:0.0} s");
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
        return new(name, model, [.. position], [.. normal], index);
    }

    /// <summary>Halve long edges near a cut until none is longer than a millimetre and a half. The shape stays as it is.</summary>
    static Part Refine(Part part, (Vec At, float Radius)[] places)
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

    static uint[] Masks(Part part, int number, Tree tree)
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
            const int Rays = 64; const float Far = .16f, Near = .014f;
            var up = part.Normal[i]; var at = part.Position[i] + up * .0004f;
            var side = Vec.Normalize(MathF.Abs(up.Y) < .9f ? Vec.Cross(up, Vec.UnitY) : Vec.Cross(up, Vec.UnitX));
            var other = Vec.Cross(up, side);
            float open = 0, free = 0;
            float turn = (uint)HashCode.Combine(weld[i] * 7919) % 1000 * .00628f;
            turn = (weld[i] * 2.399963f) % MathF.Tau;
            for (int r = 0; r < Rays; r++)
            {
                float u = (r + .5f) / Rays, radius = MathF.Sqrt(u), angle = r * 2.399963f + turn;
                var ray = side * (radius * MathF.Cos(angle)) + other * (radius * MathF.Sin(angle)) + up * MathF.Sqrt(1 - u);
                float hit = tree.Cast(at, ray, Far);
                open += hit >= Far ? 1 : .35f * hit / Far;
                free += Math.Min(1, hit / Near);
            }
            float curve = Math.Clamp(.5f + bend[weld[i]] / 700, 0, 1);
            result[i] = Pack(open / Rays) | Pack(curve) << 8 | Pack(1 - free / Rays) << 16 | (uint)(number * 37 % 251 + 2) << 24;
        });
        return result;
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
        foreach (var (part, color, strip) in parts.Zip(colors, strips))
        {
            var low = part.Position.Aggregate(Vec.Min); var high = part.Position.Aggregate(Vec.Max);
            var attributes = new JsonObject
            {
                ["POSITION"] = Store(part.Position, 5126, "VEC3", part.Position.Length, false, new JsonArray(low.X, low.Y, low.Z), new JsonArray(high.X, high.Y, high.Z)),
                ["NORMAL"] = Store(part.Normal, 5126, "VEC3", part.Normal.Length),
                ["COLOR_0"] = Store(color, 5121, "VEC4", color.Length, true),
            };
            if (strip != null) attributes["TEXCOORD_0"] = Store(strip, 5126, "VEC2", strip.Length);
            int indices = Store([.. part.Index.Select(i => (uint)i)], 5125, "SCALAR", part.Index.Length);
            meshes.Add(new JsonObject { ["name"] = part.Name, ["primitives"] = new JsonArray(new JsonObject { ["attributes"] = attributes, ["indices"] = indices, ["material"] = 0 }) });
            nodes.Add(new JsonObject { ["name"] = part.Name, ["mesh"] = meshes.Count - 1 });
        }
        var document = new JsonObject
        {
            ["asset"] = new JsonObject { ["version"] = "2.0", ["generator"] = "Oathbreaker armory" },
            ["scene"] = 0, ["scenes"] = new JsonArray(new JsonObject { ["nodes"] = new JsonArray([.. Enumerable.Range(0, nodes.Count).Select(i => (JsonNode)i)]) }),
            ["nodes"] = nodes, ["meshes"] = meshes,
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
    sealed class Tree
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
