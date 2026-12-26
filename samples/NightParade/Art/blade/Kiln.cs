using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json.Nodes;
using static System.MathF;

/// <summary>One bone as the skin sees it: a line inside the limb, and how thick the limb is around it.</summary>
readonly record struct Marrow(string Bone, Vector3 A, Vector3 B, float Thick);

/// <summary>A sculpture on its way to the game: parts, the bones that carry them, and the surface each one wears.</summary>
sealed class Kiln(string name, (string Name, int Parent, Vector3 At)[] joints, Marrow[] marrow)
{
    /// <summary>Parts that only one of the two arms wears. They leave no shadow on what lies under them.</summary>
    public HashSet<string> Sometimes { get; } = [];
    sealed record Part(string Name, string Surface, Hide Hide, float[] Paint, float[] Dark, (int, int, int, int)[] Joint, Vector4[] Weight, int Limb);
    readonly List<Part> _parts = [];
    /// <summary>1 for the model seen up close. Smaller values thin everything out for the distance.</summary>
    public float Detail { get; init; } = 1;
    /// <summary>How far the arms are lifted to the side while the body is made, in radians. They hang again when it leaves the kiln.</summary>
    public float Spread { get; init; }
    /// <summary>Where a bone stands while the body is made.</summary>
    public Matrix4x4 Lifted(int bone)
    {
        // Tools are made where they hang from the lowered hand.
        if (joints[bone].Name is "sword" or "shield") return Matrix4x4.Identity;
        for (int b = bone; b >= 0; b = joints[b].Parent) if (joints[b].Name is "arm.L" or "arm.R" or "couter.L" or "couter.R") { var name = joints[b].Name; var at = At(name.EndsWith('L') ? "arm.L" : "arm.R"); return Matrix4x4.CreateTranslation(-at) * Matrix4x4.CreateRotationZ(name.EndsWith('L') ? Spread : -Spread) * Matrix4x4.CreateTranslation(at); }
        return Matrix4x4.Identity;
    }
    public Matrix4x4 Lifted(string bone) => Lifted(Bone(bone));
    public int Count(int triangles) => Math.Max(24, (int)(triangles * Detail));
    /// <summary>Columns or rows of a sheet at this detail.</summary>
    public int Lines(int n) => Math.Max(Math.Min(n, 4), (int)Round(n * Sqrt(Detail)));

    public int Bone(string bone) => Array.FindIndex(joints, j => j.Name == bone) is >= 0 and var i ? i : throw new ArgumentException($"No bone '{bone}'.");
    public Vector3 At(string bone) => joints[Bone(bone)].At;

    /// <summary>Clay, cast and skinned to the given bones, or to all of them.</summary>
    public void Clay(string part, string surface, Clay clay, float cell, int budget, string[]? bones = null, float soft = .035f, Func<Vector3, float>? care = null, Func<Vector3, Vector3, float>? paint = null, Func<Vector3, Vector3, float>? dark = null) =>
        Add(part, surface, Mesher.Cast(clay, Detail >= 1 ? cell : cell / Pow(Detail, .35f), Count(budget), care), bones, soft, paint, dark: dark);

    /// <summary>Add a finished hide. One bone carries it rigidly, several share it by how near they are.</summary>
    public void Add(string part, string surface, Hide hide, string[]? bones = null, float soft = .035f, Func<Vector3, Vector3, float>? paint = null, Func<Vector3, Vector3>? weighAt = null, Func<Vector3, Vector3, float>? dark = null)
    {
        int n = hide.At.Length; var joint = new (int, int, int, int)[n]; var weight = new Vector4[n]; var limbs = new int[8];
        if (bones is { Length: 1 }) { int b = Bone(bones[0]); Array.Fill(joint, (b, b, b, b)); Array.Fill(weight, Vector4.UnitX); limbs[Limb(b)]++; }
        else
        {
            var use = marrow.Where(m => bones == null || bones.Contains(m.Bone)).Select(m => { int b = Bone(m.Bone); var lift = Lifted(b); return (Bone: b, A: Vector3.Transform(m.A, lift), B: Vector3.Transform(m.B, lift), m.Thick); }).ToArray(); if (use.Length == 0) throw new ArgumentException($"{part} has no bones.");
            Parallel.For(0, n, i =>
            {
                var p = weighAt?.Invoke(hide.At[i]) ?? hide.At[i]; Span<(int Bone, float D)> near = stackalloc (int, float)[use.Length]; float least = 99; int count = 0;
                foreach (var m in use)
                {
                    var ab = m.B - m.A; float t = Math.Clamp(Vector3.Dot(p - m.A, ab) / Max(ab.LengthSquared(), 1e-9f), 0, 1), d = Vector3.Distance(p, m.A + ab * t) - m.Thick; int at = -1;
                    for (int k = 0; k < count; k++) if (near[k].Bone == m.Bone) at = k; if (at < 0) near[count++] = (m.Bone, d); else if (d < near[at].D) near[at] = (m.Bone, d); least = Min(least, d);
                }
                near = near[..count]; Span<(int Bone, float W)> best = stackalloc (int, float)[4]; best.Clear();
                foreach (var (b, d) in near) { float w = Forms.Clamp01(1 - (d - least) / soft); w = w * w * (3 - 2 * w); for (int k = 0; k < 4; k++) if (w > best[k].W) { for (int j = 3; j > k; j--) best[j] = best[j - 1]; best[k] = (b, w); break; } }
                float sum = best[0].W + best[1].W + best[2].W + best[3].W; joint[i] = (best[0].Bone, best[1].Bone, best[2].Bone, best[3].Bone); weight[i] = new Vector4(best[0].W, best[1].W, best[2].W, best[3].W) / sum;
            });
            foreach (var j in joint) limbs[Limb(j.Item1)]++;
        }
        _parts.Add(new(part, surface, hide, [.. hide.At.Select((p, i) => Forms.Clamp01(paint?.Invoke(p, hide.Normal[i]) ?? 0))], [.. hide.At.Select((p, i) => dark?.Invoke(p, hide.Normal[i]) ?? 0)], joint, weight, Array.IndexOf(limbs, limbs.Max())));
    }

    // Arms and legs move away from the body, so they must not leave their shadow on it.
    int Limb(int bone)
    {
        for (int b = bone; b >= 0; b = joints[b].Parent) { string s = joints[b].Name; if (s.StartsWith("arm.") || s.StartsWith("cop.")) return s.EndsWith('L') ? 1 : 2; if (s.StartsWith("thigh.") || s.StartsWith("knee.")) return s.EndsWith('L') ? 3 : 4; }
        return 0;
    }

    /// <summary>Measure light and edges, then write the parts as one skinned model with a mesh for each surface.</summary>
    public void Fire(string folder)
    {
        var clock = Stopwatch.StartNew(); var corners = new List<Vector3>(); var limb = new List<int>();
        foreach (var p in _parts) if (!Sometimes.Contains(p.Name)) foreach (int i in p.Hide.Index) { corners.Add(p.Hide.At[i]); if (corners.Count % 3 == 0) limb.Add(p.Joint.Length > 0 ? Limb(p.Joint[i].Item1) : 0); }
        var tree = new Tree([.. corners], [.. limb]); int number = 0; var lift = Enumerable.Range(0, joints.Length).Select(Lifted).ToArray();
        var groups = _parts.GroupBy(p => p.Surface).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g =>
        {
            var at = new List<Vector3>(); var normal = new List<Vector3>(); var uv = new List<Vector2>(); var mask = new List<ushort>(); var joint = new List<byte>(); var weight = new List<byte>(); var index = new List<uint>();
            foreach (var p in g)
            {
                int start = at.Count, id = ++number;
                // Let the arms hang: undo for every point the move that its bones made together.
                for (int i = 0; i < p.Hide.At.Length; i++)
                {
                    var (a, b, c, d) = p.Joint[i]; var w = p.Weight[i]; var m = lift[a] * w.X + lift[b] * w.Y + lift[c] * w.Z + lift[d] * w.W; m.M44 = 1; Matrix4x4.Invert(m, out var back);
                    at.Add(Vector3.Transform(p.Hide.At[i], back)); normal.Add(Vector3.Normalize(Vector3.TransformNormal(p.Hide.Normal[i], Matrix4x4.Transpose(m))));
                } uv.AddRange(p.Hide.Uv.Length > 0 ? p.Hide.Uv : p.Hide.At.Select(q => new Vector2(q.X, q.Z)));
                int row = 0; foreach (var m in Masks(p, id, tree, Limb)) { mask.Add(Linear(m.X)); mask.Add(Linear(m.Y)); mask.Add(Linear(m.Z)); mask.Add((ushort)Round(65535 * Forms.Clamp01(p.Hide.At[row].Y + .5f))); row++; }
                for (int i = 0; i < p.Joint.Length; i++)
                {
                    var (a, b, c, d) = p.Joint[i]; joint.AddRange([(byte)a, (byte)b, (byte)c, (byte)d]); var w = p.Weight[i] * 255; int y = (int)Round(w.Y), z = (int)Round(w.Z), v = (int)Round(w.W); weight.AddRange([(byte)Math.Clamp(255 - y - z - v, 0, 255), (byte)y, (byte)z, (byte)v]);
                }
                index.AddRange(p.Hide.Index.Select(i => (uint)(i + start)));
            }
            return (g.Key, At: at.ToArray(), Normal: normal.ToArray(), Uv: uv.ToArray(), Mask: mask.ToArray(), Joint: joint.ToArray(), Weight: weight.ToArray(), Index: index.ToArray());
        }).ToArray();
        string path = Path.Combine(folder, name + ".glb"); Write(path, groups);
        Console.WriteLine($"{name}: {_parts.Count} parts, {groups.Length} surfaces, {_parts.Sum(p => p.Hide.Triangles) / 1000}k triangles, {_parts.Sum(p => p.Hide.At.Length) / 1000}k points, {new FileInfo(path).Length / 1024} KB, fired in {clock.Elapsed.TotalSeconds:0.0} s");
        foreach (var p in _parts.OrderByDescending(p => p.Hide.Triangles).Take(8)) Console.WriteLine($"    {p.Name,-18} {p.Hide.Triangles,7}");
    }
    // The loader reads vertex colors as linear light and encodes them, so undo that here.
    static ushort Linear(float x) { x = Forms.Clamp01(x); return (ushort)Round(65535 * (x <= .04045f ? x / 12.92f : Pow((x + .055f) / 1.055f, 2.4f))); }

    static Vector3[] Masks(Part part, int id, Tree tree, Func<int, int> limb)
    {
        var hide = part.Hide; int n = hide.At.Length; var weld = new int[n]; var first = new Dictionary<(int, int, int), int>(); var spot = new List<Vector3>();
        for (int i = 0; i < n; i++) { var p = hide.At[i]; var key = ((int)Round(p.X * 2e4f), (int)Round(p.Y * 2e4f), (int)Round(p.Z * 2e4f)); if (!first.TryGetValue(key, out weld[i])) { first[key] = weld[i] = spot.Count; spot.Add(p); } }
        var normal = new Vector3[spot.Count]; var near = new HashSet<int>[spot.Count]; for (int i = 0; i < near.Length; i++) near[i] = [];
        for (int t = 0; t < hide.Index.Length; t += 3)
        {
            int a = weld[hide.Index[t]], b = weld[hide.Index[t + 1]], c = weld[hide.Index[t + 2]]; if (a == b || b == c || a == c) continue;
            var face = Vector3.Cross(spot[b] - spot[a], spot[c] - spot[a]); normal[a] += face; normal[b] += face; normal[c] += face; near[a].Add(b); near[a].Add(c); near[b].Add(a); near[b].Add(c); near[c].Add(a); near[c].Add(b);
        }
        for (int i = 0; i < normal.Length; i++) normal[i] = Vector3.Normalize(normal[i] + new Vector3(1e-12f));
        // Bend per metre along the surface, positive over an edge and negative in a groove.
        var bend = new float[spot.Count];
        for (int i = 0; i < bend.Length; i++) { float sum = 0, all = 0; foreach (int j in near[i]) { var d = spot[j] - spot[i]; float l = d.Length(); if (l < 1e-6f) continue; sum += Vector3.Dot(normal[j] - normal[i], d) / l; all += l; } bend[i] = all > 0 ? Math.Clamp(sum / all, -900, 900) : 0; }
        for (int pass = 0; pass < 2; pass++)
        {
            var next = new float[bend.Length]; for (int i = 0; i < next.Length; i++) { float sum = bend[i], all = 1; foreach (int j in near[i]) { float w = Exp(-Vector3.DistanceSquared(spot[i], spot[j]) / (.003f * .003f)); sum += w * bend[j]; all += w; } next[i] = sum / all; } bend = next;
        }
        var result = new Vector3[n];
        Parallel.For(0, n, i =>
        {
            const int Rays = 72; const float Far = .06f; var up = hide.Normal[i]; var at = hide.At[i] + up * .0012f; var side = Vector3.Normalize(Abs(up.Y) < .9f ? Vector3.Cross(up, Vector3.UnitY) : Vector3.Cross(up, Vector3.UnitX)); var other = Vector3.Cross(up, side);
            float open = 0, turn = weld[i] * 2.399963f % Tau; int own = limb(part.Joint[i].Item1);
            for (int r = 0; r < Rays; r++) { float u = (r + .5f) / Rays, s = Sqrt(u), angle = r * 2.399963f + turn; float hit = tree.Cast(at, side * (s * Cos(angle)) + other * (s * Sin(angle)) + up * Sqrt(1 - u), Far, own, out bool foreign); open += hit >= Far ? 1 : foreign ? .62f : .45f * hit / Far; }
            result[i] = new(open / Rays * (1 - part.Dark[i]), Math.Clamp(.5f + bend[weld[i]] / 900, 0, 1), part.Paint[i]);
        });
        return result;
    }

    void Write(string path, (string Name, Vector3[] At, Vector3[] Normal, Vector2[] Uv, ushort[] Mask, byte[] Joint, byte[] Weight, uint[] Index)[] groups)
    {
        using var binary = new MemoryStream(); var views = new JsonArray(); var accessors = new JsonArray(); var meshes = new JsonArray(); var nodes = new JsonArray();
        int Store<T>(T[] data, int component, string type, int count, bool normalized = false, JsonArray? min = null, JsonArray? max = null) where T : unmanaged
        {
            int start = (int)binary.Position; binary.Write(MemoryMarshal.AsBytes(data.AsSpan())); views.Add(new JsonObject { ["buffer"] = 0, ["byteOffset"] = start, ["byteLength"] = (int)binary.Position - start }); while (binary.Position % 4 != 0) binary.WriteByte(0);
            var a = new JsonObject { ["bufferView"] = views.Count - 1, ["componentType"] = component, ["count"] = count, ["type"] = type }; if (normalized) a["normalized"] = true; if (min != null) { a["min"] = min; a["max"] = max; } accessors.Add(a); return accessors.Count - 1;
        }
        for (int j = 0; j < joints.Length; j++)
        {
            var (bone, parent, at) = joints[j]; var t = at - (parent < 0 ? default : joints[parent].At); var node = new JsonObject { ["name"] = bone, ["translation"] = new JsonArray(t.X, t.Y, t.Z) };
            var children = Enumerable.Range(0, joints.Length).Where(k => joints[k].Parent == j).Select(k => (JsonNode)k).ToArray(); if (children.Length > 0) node["children"] = new JsonArray(children); nodes.Add(node);
        }
        int inverse = Store(joints.Select(j => Matrix4x4.CreateTranslation(-j.At)).ToArray(), 5126, "MAT4", joints.Length);
        foreach (var g in groups)
        {
            var low = g.At.Aggregate(Vector3.Min); var high = g.At.Aggregate(Vector3.Max); int n = g.At.Length;
            var attributes = new JsonObject
            {
                ["POSITION"] = Store(g.At, 5126, "VEC3", n, false, new JsonArray(low.X, low.Y, low.Z), new JsonArray(high.X, high.Y, high.Z)), ["NORMAL"] = Store(g.Normal, 5126, "VEC3", n),
                ["COLOR_0"] = Store(g.Mask, 5123, "VEC4", n, true), ["TEXCOORD_0"] = Store(g.Uv, 5126, "VEC2", n), ["JOINTS_0"] = Store(g.Joint, 5121, "VEC4", n), ["WEIGHTS_0"] = Store(g.Weight, 5121, "VEC4", n, true),
            };
            meshes.Add(new JsonObject { ["name"] = g.Name, ["primitives"] = new JsonArray(new JsonObject { ["attributes"] = attributes, ["indices"] = Store(g.Index, 5125, "SCALAR", g.Index.Length) }) });
            nodes.Add(new JsonObject { ["name"] = g.Name, ["mesh"] = meshes.Count - 1, ["skin"] = 0 });
        }
        var document = new JsonObject
        {
            ["asset"] = new JsonObject { ["version"] = "2.0", ["generator"] = "Night Parade blade" }, ["scene"] = 0,
            ["scenes"] = new JsonArray(new JsonObject { ["nodes"] = new JsonArray([0, .. Enumerable.Range(joints.Length, groups.Length).Select(i => (JsonNode)i)]) }), ["nodes"] = nodes, ["meshes"] = meshes,
            ["skins"] = new JsonArray(new JsonObject { ["joints"] = new JsonArray([.. Enumerable.Range(0, joints.Length).Select(i => (JsonNode)i)]), ["inverseBindMatrices"] = inverse }),
            ["accessors"] = accessors, ["bufferViews"] = views, ["buffers"] = new JsonArray(new JsonObject { ["byteLength"] = (int)binary.Length }),
        };
        byte[] json = Encoding.UTF8.GetBytes(document.ToJsonString()); int padded = (json.Length + 3) & ~3; using var file = new BinaryWriter(File.Create(path));
        file.Write(0x46546C67u); file.Write(2u); file.Write((uint)(28 + padded + binary.Length)); file.Write((uint)padded); file.Write(0x4E4F534Au); file.Write(json); for (int i = json.Length; i < padded; i++) file.Write((byte)' ');
        file.Write((uint)binary.Length); file.Write(0x004E4942u); file.Write(binary.ToArray());
    }

    /// <summary>A bounding volume tree over loose triangles, for rays that only need the nearest distance.</summary>
    sealed class Tree
    {
        readonly Vector3[] _corner; readonly int[] _order, _limb; readonly List<(Vector3 Min, Vector3 Max, int Start, int Count, int Right)> _nodes = [];
        public Tree(Vector3[] corners, int[] limb)
        {
            _corner = corners; _limb = limb; int n = corners.Length / 3; _order = [.. Enumerable.Range(0, n)]; var center = new Vector3[n]; for (int i = 0; i < n; i++) center[i] = (corners[3 * i] + corners[3 * i + 1] + corners[3 * i + 2]) / 3; Build(0, n, center);
        }
        int Build(int start, int count, Vector3[] center)
        {
            Vector3 min = new(9999), max = new(-9999), low = min, high = max;
            for (int i = start; i < start + count; i++) { int t = _order[i]; low = Vector3.Min(low, center[t]); high = Vector3.Max(high, center[t]); for (int k = 0; k < 3; k++) { var p = _corner[3 * t + k]; min = Vector3.Min(min, p); max = Vector3.Max(max, p); } }
            int node = _nodes.Count; _nodes.Add((min, max, start, count, 0)); if (count <= 4) return node;
            var size = high - low; int axis = size.X > size.Y && size.X > size.Z ? 0 : size.Y > size.Z ? 1 : 2; Array.Sort(_order, start, count, Comparer<int>.Create((a, b) => center[a][axis].CompareTo(center[b][axis])));
            int half = count / 2; Build(start, half, center); int right = Build(start + half, count - half, center); _nodes[node] = (min, max, start, 0, right); return node;
        }
        public float Cast(Vector3 from, Vector3 ray, float far, int limb, out bool other)
        {
            other = false; Span<int> stack = stackalloc int[64]; int top = 0; stack[top++] = 0; var inverse = Vector3.One / new Vector3(Safe(ray.X), Safe(ray.Y), Safe(ray.Z)); var nodes = CollectionsMarshal.AsSpan(_nodes);
            while (top > 0)
            {
                int index = stack[--top]; ref readonly var node = ref nodes[index]; var a = (node.Min - from) * inverse; var b = (node.Max - from) * inverse; var low = Vector3.Min(a, b); var high = Vector3.Max(a, b);
                float enter = Max(0, Max(low.X, Max(low.Y, low.Z))), leave = Min(far, Min(high.X, Min(high.Y, high.Z))); if (enter > leave) continue;
                if (node.Count == 0) { stack[top++] = index + 1; stack[top++] = node.Right; continue; }
                for (int i = node.Start; i < node.Start + node.Count; i++)
                {
                    int t = _order[i]; var p = _corner[3 * t]; var e = _corner[3 * t + 1] - p; var f = _corner[3 * t + 2] - p; var h = Vector3.Cross(ray, f); float d = Vector3.Dot(e, h); if (Abs(d) < 1e-14f) continue;
                    var s = from - p; float u = Vector3.Dot(s, h) / d; if (u < 0 || u > 1) continue; var q = Vector3.Cross(s, e); float v = Vector3.Dot(ray, q) / d; if (v < 0 || u + v > 1) continue;
                    float hit = Vector3.Dot(f, q) / d; if (hit > 0 && hit < far && (_limb[t] == limb || hit < .022f)) { far = hit; other = _limb[t] != limb; }
                }
            }
            return far;
        }
        static float Safe(float x) => Abs(x) < 1e-12f ? 1e-12f : x;
    }
}
