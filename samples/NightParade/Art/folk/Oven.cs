using System.Diagnostics;
using System.Numerics;
using System.Text;
using System.Text.Json.Nodes;
using static Forms;
using static System.MathF;

/// <summary>Turns the clay of a person into a model and pictures of the skin.</summary>
static class Oven
{
    const float Top = 116, Low = -206;
    // The front of the head gets more of the picture than the back.
    static float Bend(float t) => 1.4f * t - .4f * t * t; static float Unbend(float b) => (1.4f - Sqrt(1.96f - 1.6f * b)) / .8f;
    public static Vector2 Uv(Vector3 p) { float t = Atan2(p.X, p.Z - Head.Axis(p.Y)) / PI; return new(.5f + .5f * Math.Sign(t) * Bend(Abs(t)), (Top - p.Y * 1000) / (Top - Low)); }

    /// <summary>Distance that remembers which clay matters where.</summary>
    public static Func<Vector3, float> Quick(Clay clay, float room = .01f)
    {
        var rooms = new System.Collections.Concurrent.ConcurrentDictionary<(int, int, int), int[]>();
        return p => clay.At(p, rooms.GetOrAdd(((int)Floor(p.X / room), (int)Floor(p.Y / room), (int)Floor(p.Z / room)), k => clay.Near(new Vector3(k.Item1 + .5f, k.Item2 + .5f, k.Item3 + .5f) * room, room)));
    }

    /// <summary>Unroll the head, and split the triangles at the back where the picture ends.</summary>
    static Hide Unroll(Hide h)
    {
        var at = h.At.ToList(); var normal = h.Normal.ToList(); var uv = h.At.Select(Uv).ToList(); var index = (int[])h.Index.Clone(); var twin = new Dictionary<int, int>();
        for (int t = 0; t < index.Length; t += 3)
        {
            float lo = Min(uv[index[t]].X, Min(uv[index[t + 1]].X, uv[index[t + 2]].X)), hi = Max(uv[index[t]].X, Max(uv[index[t + 1]].X, uv[index[t + 2]].X)); if (hi - lo < .5f || at[index[t]].Z > Head.Axis(at[index[t]].Y)) continue;
            for (int k = 0; k < 3; k++) { int i = index[t + k]; if (uv[i].X > .5f) continue; if (!twin.TryGetValue(i, out int j)) { twin[i] = j = at.Count; at.Add(at[i]); normal.Add(normal[i]); uv.Add(uv[i] + Vector2.UnitX); } index[t + k] = j; }
        }
        return new() { At = [.. at], Normal = [.. normal], Uv = [.. uv], Index = index };
    }

    public static void Head_(string folder, Clay clay, (string, int, Vector3)[] joints, Vector3 lift, int bone, int neck, int chest)
    {
        var clock = Stopwatch.StartNew(); var d = Quick(clay);
        // The face carries most of the triangles, and the lids and lips most of those.
        static float Care(Vector3 p) { var m = p * 1000; float x = Abs(m.X); float eye = Exp(-((x - 30) * (x - 30) / 380 + m.Y * m.Y / 200)), lips = Exp(-(x * x / 800 + (m.Y + 66) * (m.Y + 66) / 160)), front = Smooth(-60, 0, m.Z); return .25f + 1.2f * front + 26 * (eye + lips) * front; }
        float Open(Vector3 p, Vector3 n) { float open = 0; for (int i = 1; i <= 6; i++) { float e = .0014f * i * i; var q = p + n * e; float c = d(q); foreach (float s in (float[])[1, -1]) c = Min(c, Vector3.Distance(q, Head.Eye with { X = Head.Eye.X * s } / 1000) - Head.Ball / 1000); open += Clamp01(c / e) / 6; } return open; }
        // Between the teeth, and where they stand in the gum, it is dark and brown.
        static float Near(Func<Vector3, float> d, Vector3 p, Vector3 n) { float open = 0; for (int i = 1; i <= 4; i++) { float e = .00032f * i * i; open += Clamp01(d(p + n * e) / e) / 4; } return Mix(.25f, 1, open); }
        Part Finish(string name, Hide h, bool shapes, Func<Vector3, bool>? lower = null, Func<Vector3, float>? row = null, bool few = false)
        {
            var part = new Part(name, h); Parallel.For(0, h.At.Length, i =>
            {
                var p = h.At[i]; float open = name == "skin" ? Open(p, h.Normal[i]) : row != null ? Near(row, p, h.Normal[i]) : 1; part.Paint[i] = new(open, name == "skin" ? (Who.Is.Painted ? Mane.Calm(p) : Mane.Thick(p)) * Mix(1, Smooth(.0008f, .0065f, Abs(p.X)) * .8f + .2f, Smooth(.045f, .060f, p.Y) * Smooth(-.13f, -.10f, p.Z)) : 0, 0, 1);
                // The neck bends over its length and stands on the chest.
                float w = Smooth(-165, -85, p.Y * 1000 - .25f * (p.Z * 1000 + 70)), c = Smooth(-165, -205, p.Y * 1000); part.Joint[i] = (bone, neck, chest, 0); part.Weight[i] = new(w, (1 - w) * (1 - c), (1 - w) * c, 0);
            });
            if (shapes) foreach (var (called, by) in Moves.All()) { if (few && !Seen(called)) continue; var all = new Vector3[h.At.Length]; float most = 0; for (int i = 0; i < all.Length; i++) { var v = lower == null ? by(h.At[i] * 1000) / 1000 : called == "jawOpen" ? Moves.Whole(h.At[i] * 1000) / 1000 : default; if (v.LengthSquared() > 1e-10f) all[i] = v; most = Max(most, all[i].LengthSquared()); } if (most > 1e-8f) part.Shapes.Add((called, all)); }
            for (int i = 0; i < h.At.Length; i++) h.At[i] += lift + (name == "skin" ? Who.Is.Askew(h.At[i]) + Bones.Closed(h.At[i]) : default); return part;
        }
        // Across a room one sees only the large moves of a face.
        static bool Seen(string shape) => shape is "jawOpen" or "browInnerUp" or "mouthPucker" or "mouthFunnel" || new[] { "eyeBlink", "eyeLookDown", "browDown", "mouthSmile", "mouthFrown", "mouthPress", "cheekSquint", "browOuterUp" }.Any(shape.StartsWith);
        bool first = Who.Is.Name == "oyuki" || Who.Is.Bony > 0; var full = Mesher.Cast(clay, Who.Is.Painted ? .0008f : .00055f, Who.Is.Painted ? 4_200 : Who.Is.Bony > 0 ? 30_000 : first ? 24_000 : 15_000, Care); var mid = Mesher.Cast(clay, .0011f, Who.Is.Painted ? 2_000 : 5_000, Care); var far = Mesher.Cast(clay, .0022f, 850, Care); Console.WriteLine($"  cast {clock.Elapsed.TotalSeconds:0.0} s");
        var upper = Mesher.Cast(Inside.Row(true), .0006f, 300); var under = Mesher.Cast(Inside.Row(false), .0006f, 300); var tongue = Mesher.Cast(Inside.Tongue(), .001f, 260);
        var throat = Dress.Throat();
        Glb.Write(Path.Combine(folder, Who.Is.Name + "_head.glb"), joints, [Finish("skin", Unroll(full), true), Finish("teeth", upper, false, null, Oven.Quick(Inside.Row(true), .006f)), Finish("under", under, true, _ => true, Oven.Quick(Inside.Row(false), .006f)), Finish("tongue", tongue, true, _ => true), Eyes(lift, bone), .. Who.Is.Painted ? Array.Empty<Part>() : [Crooked(Mane.Bristles(clay, lift, bone), lift)], Reducer.Thin(throat, 420)]);
        Glb.Write(Path.Combine(folder, Who.Is.Name + "_head_mid.glb"), joints, [Finish("skin", Unroll(mid), true, few: true), Reducer.Thin(Finish("tongue", Mesher.Cast(Inside.Tongue(), .0015f, 120), false), 300), Reducer.Thin(Eyes(lift, bone), 320), Reducer.Thin(throat, 240)]); Glb.Write(Path.Combine(folder, Who.Is.Name + "_head_far.glb"), joints, [Finish("skin", Unroll(far), false)]); Console.WriteLine($"  head {clock.Elapsed.TotalSeconds:0.0} s");
    }

    static Part Crooked(Part part, Vector3 lift) { var at = part.Hide.At; for (int i = 0; i < at.Length; i++) at[i] += Who.Is.Askew(at[i] - lift); return part; }

    public static void Hair(string folder, Clay clay, (string, int, Vector3)[] joints, Vector3 lift, int bone) => Glb.Write(Path.Combine(folder, Who.Is.Name + "_hair.glb"), joints, Who.Is.Hair == Cut.Crown ? [.. Mane.Grow(clay, lift, bone), .. Mane.Comb(lift, bone)] : Mane.Grow(clay, lift, bone));

    /// <summary>Two balls that stand still in the head. Their surface function turns the iris, so the lids can shade them. The coordinates are the direction from the middle.</summary>
    static Part Eyes(Vector3 lift, int bone)
    {
        const int A = 22, B = 9; var at = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var ix = new List<int>(); var paint = new List<Vector4>();
        foreach (float s in (float[])[1, -1])
        {
            int start = at.Count; for (int j = 0; j <= B; j++) for (int i = 0; i <= A; i++) { float off = 1.75f * j / B, a = Tau * i / A; var w = new Vector3(Sin(off) * Cos(a), Sin(off) * Sin(a), Cos(off)); at.Add((Head.Eye with { X = Head.Eye.X * s } + w * Head.Ball) / 1000 + lift); n.Add(w); uv.Add(new(w.X * .5f + .5f, w.Y * .5f + .5f)); paint.Add(new(s > 0 ? 1 : 0, Math.Clamp(Who.Is.Open * .5f, 0, .95f), Math.Clamp(Who.Is.Under * .5f, 0, .95f), 1)); }
            for (int j = 0; j < B; j++) for (int i = 0; i < A; i++) { int q = start + j * (A + 1) + i; ix.AddRange([q, q + A + 1, q + 1, q + 1, q + A + 1, q + A + 2]); }
        }
        var part = new Part("eyes", new() { At = [.. at], Normal = [.. n], Uv = [.. uv], Index = [.. ix] }) { Paint = [.. paint] }; return part.On(bone);
    }

    /// <summary>The pictures of the skin: colour, and slope along both ways of the picture with the roughness.</summary>
    public static void Pictures(string folder, string name, Clay clay, int w, int h)
    {
        var clock = Stopwatch.StartNew(); var d = Quick(clay); var skin = new Skin(clay, d); var at = new Vector3[w * h]; var high = new float[w * h]; var color = new byte[w * h * 3]; var facts = new byte[w * h * 3];
        Parallel.For(0, h, y => { float last = .125f; /* From both edges inward: a row that came out of the mouth would draw its corner too long on one side. */ for (int k = 0; k < w; k++) { int x = k < w / 2 ? k : w - 1 - (k - w / 2); if (k == w / 2) last = .125f; float u = (x + .5f) / w * 2 - 1, a = Math.Sign(u) * Unbend(Abs(u)) * 180, m = Top - (y + .5f) / h * (Top - Low); var p = Head.Around(d, a, m, Min(.125f, last + .02f)); last = new Vector2(p.X, p.Z - Head.Axis(p.Y)).Length(); at[y * w + x] = p; high[y * w + x] = skin.Height(p); } });
        Console.WriteLine($"  relief {clock.Elapsed.TotalSeconds:0.0} s");
        Parallel.For(0, h, y =>
        {
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x, l = y * w + (x + w - 1) % w, r = y * w + (x + 1) % w, t = Math.Max(0, y - 1) * w + x, b = Math.Min(h - 1, y + 1) * w + x; float Slope(int a, int c) { float g = Vector3.Distance(at[a], at[c]); return g > .0035f ? 0 : (high[c] - high[a]) / Max(g, 1e-5f); }
                var (c, rough) = skin.Look(at[i], high[i]); for (int k = 0; k < 3; k++) color[i * 3 + k] = (byte)Round(255 * Srgb(c[k])); facts[i * 3] = (byte)Round(255 * Clamp01(.5f + .5f * Slope(l, r))); facts[i * 3 + 1] = (byte)Round(255 * Clamp01(.5f + .5f * Slope(t, b))); facts[i * 3 + 2] = (byte)Round(255 * rough);
            }
        });
        // Folds and pores are in the slope. Colour is soft and may be half as sharp, except on the one who is looked at longest.
        int half = name.StartsWith("oyuki") || w < 1024 ? 1 : 2; var soft = half == 1 ? color : new byte[w / 2 * (h / 2) * 3]; if (half == 2) for (int y = 0; y < h / 2; y++) for (int x = 0; x < w / 2; x++) for (int k = 0; k < 3; k++) { int o = (y * 2 * w + x * 2) * 3 + k; soft[(y * (w / 2) + x) * 3 + k] = (byte)((color[o] + color[o + 3] + color[o + w * 3] + color[o + w * 3 + 3] + 2) / 4); }
        Png(Path.Combine(folder, name + "_color.png"), soft, w / half, h / half); Png(Path.Combine(folder, name + "_facts.png"), facts, w, h); Console.WriteLine($"  pictures {clock.Elapsed.TotalSeconds:0.0} s");
    }
    static float Srgb(float x) => x <= .0031308f ? x * 12.92f : 1.055f * Pow(Clamp01(x), 1 / 2.4f) - .055f;
    static readonly uint[] Table = [.. Enumerable.Range(0, 256).Select(n => { uint c = (uint)n; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ c >> 1 : c >> 1; return c; })];
    public static void Png(string file, byte[] rgb, int w, int h)
    {
        // Written by hand, since the machines that check the game have no tool for pictures.
        using var raw = new MemoryStream(); using (var z = new System.IO.Compression.ZLibStream(raw, System.IO.Compression.CompressionLevel.Optimal, true))
        {
            var line = new byte[w * 3 + 1]; line[0] = 2; for (int y = 0; y < h; y++) { int o = y * w * 3; for (int i = 0; i < w * 3; i++) line[i + 1] = (byte)(rgb[o + i] - (y > 0 ? rgb[o - w * 3 + i] : 0)); z.Write(line); }
        }
        using var f = File.Create(file); f.Write([137, 80, 78, 71, 13, 10, 26, 10]); Span<byte> head = stackalloc byte[13]; System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(head, w); System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(head[4..], h); head[8] = 8; head[9] = 2; head[10] = head[11] = head[12] = 0; Piece("IHDR", head); Piece("IDAT", raw.GetBuffer().AsSpan(0, (int)raw.Length)); Piece("IEND", []);
        void Piece(string name, ReadOnlySpan<byte> data)
        {
            Span<byte> four = stackalloc byte[4]; System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(four, data.Length); f.Write(four); var called = Encoding.ASCII.GetBytes(name); f.Write(called); f.Write(data);
            uint sum = 0xffffffff; foreach (byte b in called) sum = Table[(byte)(sum ^ b)] ^ sum >> 8; foreach (byte b in data) sum = Table[(byte)(sum ^ b)] ^ sum >> 8; System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(four, ~sum); f.Write(four);
        }
    }

    /// <summary>A flat card that names every picture, because the engine prepares pictures of scenes.</summary>
    public static void Card(string folder, string called, params string[] names)
    {
        var pictures = names.SelectMany(n => new[] { n + "_color.png", n + "_facts.png" }).ToArray(); byte[] data = new byte[4 * 32 + 12]; float[] p = [0, 0, 0, 1, 0, 0, 1, 1, 0, 0, 1, 0]; float[] q = [0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1]; float[] t = [0, 0, 1, 0, 1, 1, 0, 1]; ushort[] x = [0, 1, 2, 0, 2, 3]; Buffer.BlockCopy(p, 0, data, 0, 48); Buffer.BlockCopy(q, 0, data, 48, 48); Buffer.BlockCopy(t, 0, data, 96, 32); Buffer.BlockCopy(x, 0, data, 128, 12);
        JsonObject View(int from, int size) => new() { ["buffer"] = 0, ["byteOffset"] = from, ["byteLength"] = size }; JsonObject Accessor(int view, int component, string type, int count) => new() { ["bufferView"] = view, ["componentType"] = component, ["type"] = type, ["count"] = count }; var place = Accessor(0, 5126, "VEC3", 4); place["min"] = new JsonArray(0, 0, 0); place["max"] = new JsonArray(1, 1, 0);
        var all = new JsonObject
        {
            ["asset"] = new JsonObject { ["version"] = "2.0" }, ["scene"] = 0, ["scenes"] = new JsonArray(new JsonObject { ["nodes"] = new JsonArray(0) }), ["nodes"] = new JsonArray(new JsonObject { ["mesh"] = 0, ["name"] = "looks" }),
            ["meshes"] = new JsonArray(new JsonObject { ["name"] = "looks", ["primitives"] = new JsonArray([.. names.Select((_, i) => (JsonNode)new JsonObject { ["attributes"] = new JsonObject { ["POSITION"] = 0, ["NORMAL"] = 1, ["TEXCOORD_0"] = 2 }, ["indices"] = 3, ["material"] = i })]) }),
            ["materials"] = new JsonArray([.. names.Select((n, i) => (JsonNode)new JsonObject { ["name"] = n, ["pbrMetallicRoughness"] = new JsonObject { ["baseColorTexture"] = new JsonObject { ["index"] = i * 2 }, ["metallicRoughnessTexture"] = new JsonObject { ["index"] = i * 2 + 1 } } })]),
            ["textures"] = new JsonArray([.. pictures.Select((_, i) => (JsonNode)new JsonObject { ["source"] = i, ["sampler"] = 0 })]), ["samplers"] = new JsonArray(new JsonObject { ["magFilter"] = 9729, ["minFilter"] = 9987, ["wrapS"] = 10497, ["wrapT"] = 10497 }), ["images"] = new JsonArray([.. pictures.Select(f => (JsonNode)new JsonObject { ["uri"] = f })]),
            ["buffers"] = new JsonArray(new JsonObject { ["byteLength"] = data.Length, ["uri"] = "data:application/octet-stream;base64," + Convert.ToBase64String(data) }), ["bufferViews"] = new JsonArray(View(0, 48), View(48, 48), View(96, 32), View(128, 12)), ["accessors"] = new JsonArray(place, Accessor(1, 5126, "VEC3", 4), Accessor(2, 5126, "VEC2", 4), Accessor(3, 5123, "SCALAR", 6)),
        };
        File.WriteAllText(Path.Combine(folder, called + ".gltf"), all.ToJsonString());
    }
}
