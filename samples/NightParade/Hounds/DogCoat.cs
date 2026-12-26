using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Hounds.Grain;

namespace MantisProject.Hounds;

using Bone = Mantis.Rendering.Bone;

/// <summary>What the coat needs to know of a body: its bones, how far the hair stands off the skin, and a last push of every point.</summary>
internal sealed record Frame(Bone[] Rest, Func<int, Matrix4x4> At, Func<Vector3, float> Stand, Func<Vector3, Vector3> Mould);

/// <summary>Lets the fur grow on a dog or a hind that Art/hounds/bake.cs has cast. Only this is done when the game begins.</summary>
internal static class DogCoat
{
    /// <summary>The longest fur and the widest hair, in metres. The baked numbers are shares of them.</summary>
    public const float Longest = .075f, Widest = .008f, Broadest = .032f;

    /// <summary>A direction along the skin as two numbers, and back.</summary>
    public static Vector2 Flat(Vector3 lie, Vector3 n) { var (x, y) = Axes(n); return new(.5f + .5f * Vector3.Dot(lie, x), .5f + .5f * Vector3.Dot(lie, y)); }
    private static Vector3 Lie(Vector2 flat, Vector3 n) { var (x, y) = Axes(n); return x * (flat.X * 2 - 1) + y * (flat.Y * 2 - 1); }
    private static (Vector3, Vector3) Axes(Vector3 n) { var x = Vector3.Normalize(Vector3.Cross(n, Abs(n.Y) < .9f ? Vector3.UnitY : Vector3.UnitX)); return (x, Vector3.Cross(n, x)); }

    public static SkinnedModel Grow(IReadOnlyList<SkinPart> cast, int shells, ShaderMaterial skin, ShaderMaterial fur, ShaderMaterial hair, Frame? frame = null, ShaderMaterial? lock_ = null, ShaderMaterial? plush = null)
    {
        frame ??= new(DogBody.Rest, DogBody.At, DogBody.Stand, DogBody.Mould);
        var parts = new List<SkinPart>(); var body = cast.First(p => p.Name == "body");
        // The material's number was put between 0 and 1 to be stored.
        parts.Add(Hold(frame, "body", new Mesh([.. body.Mesh.Vertices.ToArray().Select(v => v with { Color = v.Color with { Z = Round(v.Color.Z * 160) / 10 } })], body.Mesh.Indices) { Shading = skin }, [.. Enumerable.Range(0, body.Influences.Count).Select(i => On(body, i))]));
        if (cast.Where(p => p.Name is not ("body" or "hairs" or "locks" or "plush")).ToArray() is { Length: > 0 } hides) parts.Add(Shells(frame, hides, shells, fur));
        if (cast.FirstOrDefault(p => p.Name == "hairs") is { } hairs) parts.Add(Hairs(frame, hairs, hair));
        if (lock_ != null && cast.FirstOrDefault(p => p.Name == "locks") is { } locks) parts.Add(Locks(frame, locks, lock_));
        if (plush != null && cast.FirstOrDefault(p => p.Name == "plush") is { } face) parts.Add(Locks(frame, face, plush, true));
        return new([.. parts], frame.Rest, []);
    }

    /// <summary>One part held by the dog's own bones. The influences count the bones themselves here, not a palette.</summary>
    private static SkinPart Hold(Frame frame, string name, Mesh mesh, SkinWeights[] weights)
    {
        int[] bones = [.. weights.SelectMany(w => (int[])[w.A, w.B, w.C, w.D]).Distinct().Order()]; var slot = new int[frame.Rest.Length]; for (int i = 0; i < bones.Length; i++) slot[bones[i]] = i;
        return new(name, mesh, bones, [.. bones.Select(b => { Matrix4x4.Invert(frame.At(b), out var m); m.M14 = m.M24 = m.M34 = 0; m.M44 = 1; return m; })], [.. weights.Select(w => new SkinWeights(slot[w.A], slot[w.B], slot[w.C], slot[w.D], w.Weights))]);
    }
    private static SkinWeights On(SkinPart part, int vertex) { var w = part.Influences[vertex]; return new(part.Palette[w.A], part.Palette[w.B], part.Palette[w.C], part.Palette[w.D], w.Weights); }

    /// <summary>All fur in one mesh: copies of the hides, one above the other, with holes between the hairs.</summary>
    private static SkinPart Shells(Frame frame, SkinPart[] hides, int shells, ShaderMaterial fur)
    {
        var vertices = new List<Vertex>(); var indices = new List<uint>(); var weights = new List<SkinWeights>();
        foreach (var hide in hides)
        {
            int layers = hide.Name switch { "paws" => shells < 7 ? Math.Max(3, shells * 2 / 3) : shells / 2, "face" => Math.Max(2, shells * 2 / 3), "chin" => Math.Max(2, shells / 2), _ => shells }; float tiling = hide.Name is "face" or "chin" ? 1 / .022f : 1 / .062f;
            // Three flat maps, one for each axis. Where they meet, the pattern of the hairs jumps, and in fur nobody sees that.
            var skin = hide.Mesh.Vertices.ToArray(); var faces = hide.Mesh.Indices.ToArray(); var roots = new List<(uint V, int Axis)>(); var seen = new Dictionary<(uint, int), uint>(); var triangles = new List<uint>();
            for (int i = 0; i < faces.Length; i += 3)
            {
                // Bare skin gets no layers, or they would lie in it.
                if (Bald(faces[i]) && Bald(faces[i + 1]) && Bald(faces[i + 2])) continue; bool Bald(uint v) => skin[v].Color.W * Longest < .0009f;
                var n = Vector3.Abs(skin[faces[i]].Normal + skin[faces[i + 1]].Normal + skin[faces[i + 2]].Normal); int axis = n.X >= n.Y && n.X >= n.Z ? 0 : n.Y >= n.Z ? 1 : 2;
                for (int k = 0; k < 3; k++) { if (!seen.TryGetValue((faces[i + k], axis), out uint at)) { seen[(faces[i + k], axis)] = at = (uint)roots.Count; roots.Add((faces[i + k], axis)); } triangles.Add(at); }
            }
            uint first = (uint)vertices.Count;
            for (int k = 0; k <= layers; k++) foreach (var (v, axis) in roots)
            {
                var s = skin[v]; float level = k / (float)layers, l = s.Color.W * Longest; var lie = Lie(s.UV, s.Normal); var p = s.Position; var flat = axis == 0 ? new Vector2(p.Z, p.Y) : axis == 1 ? new(p.X, p.Z) : new(p.X, p.Y);
                vertices.Add(new(frame.Mould(p - s.Normal * .0016f * Smooth(.0022f, .0004f, l) + l * (s.Normal * level * (frame.Stand(p) + .6f * (1 - lie.Length())) + lie * 1.05f * level * level)),
                    Vector3.Normalize(s.Normal * .8f + 1.5f * level * lie), new(s.Color.X, s.Color.Y, s.Color.Z + (hide.Name is "face" or "chin" ? 2 : 0), Pow(4, -level)), flat * tiling)); weights.Add(On(hide, (int)v));
            }
            // The outermost first, so that what it hides is never shaded.
            for (int k = layers; k >= 0; k--) foreach (uint i in triangles) indices.Add(first + (uint)(k * roots.Count) + i);
        }
        var map = FurShells.Map(256, 44, .65f, seed: 9);
        return Hold(frame, "fur", new Mesh([.. vertices], [.. indices]) { Shading = fur, Maps = new(new TextureMap(map, Anisotropy: 4), Alpha: AlphaMode.Mask, Cutoff: .25f, DoubleSided: true), Uv1 = new Vector2[vertices.Count] }, [.. weights]);
    }

    private const int Kinds = 4; private static Atlas? _tufts, _short; private static readonly Lock Gate = new();
    /// <summary>Four locks side by side, with their roots at the top: many fine hairs that end in a few soft points. Red varies the hairs, alpha cuts them out.</summary>
    private static Atlas Tufts()
    {
        lock (Gate)
        {
            if (_tufts != null) return _tufts; const int Wide = 128, High = 256; var pixels = new byte[Wide * Kinds * High * 4]; var much = new float[Wide * Kinds * High]; var tone = new float[much.Length];
            for (int kind = 0; kind < Kinds; kind++)
            {
                var random = new Random(kind * 17 + 3); int points = 5 + kind % 3;
                for (int h = 0; h < 62; h++)
                {
                    float root = (h + random.NextSingle()) / 62 * .90f + .05f, point = (Floor(root * points) + .5f) / points * .72f + .14f + (random.NextSingle() - .5f) * .07f, end = float.Lerp(root, point, .35f + .40f * random.NextSingle()), length = .50f + .50f * Sqrt(random.NextSingle()), wave = (random.NextSingle() - .5f) * .05f, phase = random.NextSingle() * Tau, dark = .55f + .45f * random.NextSingle(), thick = 1.0f + .55f * random.NextSingle();
                    for (int y = 0; y < length * High; y++)
                    {
                        float t = y / (length * High), x = (float.Lerp(root, end, t * t) + wave * Sin(t * 4 + phase) * t) * Wide, r = thick * (1 - .75f * t * t) + .10f;
                        for (int i = (int)(x - r - 1); i <= x + r + 1; i++) { if (i < 1 || i >= Wide - 1) continue; float a = Math.Clamp(r - Abs(i + .5f - x) + .5f, 0, 1); int at = y * Wide * Kinds + kind * Wide + i; if (a > much[at]) { much[at] = a; tone[at] = dark; } }
                    }
                }
            }
            for (int i = 0; i < much.Length; i++) { pixels[i * 4] = pixels[i * 4 + 1] = pixels[i * 4 + 2] = (byte)(255 * (much[i] > 0 ? tone[i] : .75f)); pixels[i * 4 + 3] = (byte)(255 * much[i]); }
            return _tufts = new(Wide * Kinds, High, pixels);
        }
    }

    /// <summary>The same for a face: hairs so close that no skin shows between them, and only the end of the card is ragged.</summary>
    private static Atlas Short()
    {
        lock (Gate)
        {
            if (_short != null) return _short; const int Wide = 96, High = 128; var pixels = new byte[Wide * Kinds * High * 4];
            for (int kind = 0; kind < Kinds; kind++)
            {
                var random = new Random(kind * 29 + 5); var ends = new float[Wide]; var tones = new float[Wide];
                for (int h = 0; h < 30; h++) { float at = (h + random.NextSingle()) / 30 * Wide, end = .62f + .38f * random.NextSingle(), tone = .70f + .30f * random.NextSingle(), middle = 1 - MathF.Pow(MathF.Abs(at / Wide * 2 - 1), 3) * .45f; for (int x = 0; x < Wide; x++) { float d = MathF.Abs(x - at) / 2.6f; if (d > 1) continue; float to = end * middle * (1 - d * d * .28f); if (to > ends[x]) (ends[x], tones[x]) = (to, tone * (1 - .16f * d * d)); } }
                for (int y = 0; y < High; y++) for (int x = 0; x < Wide; x++) { int i = (y * Wide * Kinds + kind * Wide + x) * 4; float t = (y + .5f) / High, side = MathF.Min(x, Wide - 1 - x) / 5f; pixels[i] = pixels[i + 1] = pixels[i + 2] = (byte)(255 * (tones[x] > 0 ? tones[x] : .8f)); pixels[i + 3] = (byte)(255 * Math.Clamp((ends[x] - t) * 14 + .5f, 0, 1) * Math.Clamp(side, 0, 1)); }
            }
            return _short = new(Wide * Kinds, High, pixels);
        }
    }

    /// <summary>A lock is a card of two pieces, a little round across, that lies on the ones behind it.</summary>
    private static SkinPart Locks(Frame frame, SkinPart cast, ShaderMaterial hair, bool face = false)
    {
        var from = cast.Mesh.Vertices.ToArray(); int count = from.Length / 3; var vertices = new Vertex[count * 6]; var indices = new uint[count * 12]; var weights = new SkinWeights[vertices.Length];
        for (int i = 0; i < count; i++)
        {
            var (a, b, c) = (from[i * 3], from[i * 3 + 1], from[i * 3 + 2]); var n = a.Normal; float half = a.Color.W * Broadest * .5f, dice = a.Color.Z; int v = i * 6, kind = (int)(dice * 977) % Kinds; var hold = On(cast, i * 3);
            var side = Vector3.Cross(Vector3.Normalize(c.Position - a.Position), n); side = side.LengthSquared() < 1e-6f ? Vector3.UnitX : Vector3.Normalize(side); float left = (kind + .01f) / Kinds, right = (kind + .99f) / Kinds; if (dice * 53 % 1 > .5f) (left, right) = (right, left);
            for (int k = 0; k < 3; k++) { var at = k == 0 ? a.Position : k == 1 ? b.Position : c.Position; float wide = half * (k == 1 ? 1.05f : k == 0 ? .85f : .80f); for (int s = 0; s < 2; s++) { vertices[v + k * 2 + s] = new(frame.Mould(at + side * wide * (s * 2 - 1)), Vector3.Normalize(n + side * (s * 2 - 1) * .30f), a.Color with { W = 1 }, new(s == 0 ? left : right, k * .5f)); weights[v + k * 2 + s] = hold; } }
            uint o = (uint)v; ((uint[])[o, o + 1, o + 3, o, o + 3, o + 2, o + 2, o + 3, o + 5, o + 2, o + 5, o + 4]).CopyTo(indices, i * 12);
        }
        return Hold(frame, face ? "plush" : "locks", new Mesh(vertices, indices) { Shading = hair, Maps = new(new TextureMap(face ? Short() : Tufts(), WrapS: 33071, WrapT: 33071, Anisotropy: 4), Alpha: AlphaMode.Mask, Cutoff: .35f, DoubleSided: true), Uv1 = new Vector2[vertices.Length] }, weights);
    }

    /// <summary>A hair is a flat blade of three triangles whose edges are shaded as if it were round.</summary>
    private static SkinPart Hairs(Frame frame, SkinPart cast, ShaderMaterial hair)
    {
        var from = cast.Mesh.Vertices.ToArray(); int count = from.Length / 3; var vertices = new Vertex[count * 5]; var indices = new uint[count * 9]; var weights = new SkinWeights[vertices.Length];
        for (int i = 0; i < count; i++)
        {
            var (a, b, c) = (from[i * 3], from[i * 3 + 1], from[i * 3 + 2]); var n = a.Normal; float half = a.Color.W * Widest * .5f; var color = a.Color with { W = 1 }; int v = i * 5;
            var side = Vector3.Cross(Vector3.Normalize(c.Position - a.Position), n); side = side.LengthSquared() < 1e-6f ? Vector3.UnitX : Vector3.Normalize(side);
            Put(0, a.Position - side * half, n - side, 0, 0); Put(1, a.Position + side * half, n + side, 1, 0); Put(2, b.Position - side * half * .8f, n - side, 0, .5f); Put(3, b.Position + side * half * .8f, n + side, 1, .5f); Put(4, c.Position, n, .5f, 1);
            uint o = (uint)v; ((uint[])[o, o + 1, o + 3, o, o + 3, o + 2, o + 2, o + 3, o + 4]).CopyTo(indices, i * 9);
            void Put(int k, Vector3 at, Vector3 normal, float x, float y) { vertices[v + k] = new(frame.Mould(at), Vector3.Normalize(normal), color, new(x, y)); weights[v + k] = On(cast, i * 3); }
        }
        return Hold(frame, "hairs", new Mesh(vertices, indices) { Shading = hair, Maps = new(new TextureMap(Atlas.White), DoubleSided: true), Uv1 = new Vector2[vertices.Length] }, weights);
    }
}
