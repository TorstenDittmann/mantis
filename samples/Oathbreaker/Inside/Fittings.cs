using System.IO.Compression;
using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// One carved piece at every detail, with the distance in metres that each detail may stray from the finest one. Only the coarsest stays in memory.
/// The others wait in their packed form until the camera needs them, and the next coarser one shows meanwhile.
/// </summary>
internal sealed record Carving(string Name, Mesh[] Levels, float[] Errors, Vector3 Low, Vector3 High)
{
    public Mesh Mesh => Levels[0];
    public Carving With(ShaderMaterial look)
    {
        var levels = new Mesh[Levels.Length];
        for (int l = levels.Length - 1; l >= 0; l--) levels[l] = Levels[l].Stored is { } stored ? new Mesh(stored) { Shading = look, Standby = levels[l + 1] } : new Mesh(Levels[l].Vertices, Levels[l].Indices) { Shading = look };
        return this with { Levels = levels };
    }
}

/// <summary>The pieces that Art/inside/quarry.cs has carved and Art/recipes.cs has packed.</summary>
internal static class Fittings
{
    private static readonly Dictionary<string, Dictionary<string, Carving>> Read = [];

    public static Dictionary<string, Carving> Load(string name)
    {
        lock (Read)
        {
            if (Read.TryGetValue(name, out var known)) return known;
            using var file = Assets.Open(typeof(ProjectGame).Assembly, $"Kits/{name}.kit") ?? throw new InvalidDataException($"Assets/Kits/{name}.kit is missing. Run Art/recipes.cs.");
            return Read[name] = Unpack(file, name is not ("fittings" or "leavings" or "woodwork" or "cloth" or "mural" or "feast" or "wreck"));
        }
    }

    private static Dictionary<string, Carving> Unpack(Stream file, bool beds)
    {
        using var from = new BinaryReader(file); if (!from.ReadBytes(8).AsSpan().SequenceEqual("OATHKIT2"u8)) throw new InvalidDataException("This is not a kit. Run Art/recipes.cs."); var kit = new Dictionary<string, Carving>();
        for (int count = from.ReadInt32(); count > 0; count--)
        {
            string name = from.ReadString(); var levels = new Mesh[from.ReadByte()]; var errors = new float[levels.Length]; Vector3 min = default, max = default; Vector3 Point() => new(from.ReadSingle(), from.ReadSingle(), from.ReadSingle());
            var stored = new StoredGeometry[levels.Length];
            for (int l = 0; l < levels.Length; l++)
            {
                errors[l] = from.ReadSingle(); int given = from.ReadInt32(), corners = from.ReadInt32(), indices = from.ReadInt32(); Vector3 low = Point(), size = Point(); var packed = from.ReadBytes(from.ReadInt32()); if (l == 0) (min, max) = (low, low + size);
                stored[l] = new(corners, indices, new(low, low + size), token => Expand(packed, given, corners, indices, low, size, beds, token), $"{name}, detail {l}");
            }
            for (int l = levels.Length - 1; l >= 0; l--) levels[l] = l < levels.Length - 1 ? new Mesh(stored[l]) { Standby = levels[l + 1] } : new Mesh(new Mesh(stored[l]).Vertices, new Mesh(stored[l]).Indices);
            kit[name] = new(name, levels, errors, min, max);
        }
        return kit;
    }

    private static (Vertex[], uint[]) Expand(byte[] packed, int n, int corners, int indices, Vector3 low, Vector3 size, bool beds, CancellationToken token)
    {
        using var from = new BinaryReader(new ZLibStream(new MemoryStream(packed), CompressionMode.Decompress));
        float[] Shorts() { token.ThrowIfCancellationRequested(); var bytes = from.ReadBytes(2 * n); var run = new float[n]; int last = 0; for (int i = 0; i < n; i++) { int z = bytes[i] | bytes[n + i] << 8; last = last + (z >> 1 ^ -(z & 1)) & 0xffff; run[i] = last / 65535f; } return run; }
        byte[] Bytes() { var run = from.ReadBytes(n); byte last = 0; for (int i = 0; i < n; i++) run[i] = last += run[i]; return run; }
        float[] x = Shorts(), y = Shorts(), z = Shorts(), u = Shorts(), v = Shorts(); byte[] open = Bytes(), edge = Bytes(), id = Bytes(), mix = Bytes(); var index = new uint[indices];
        for (int i = 0, seen = 0; i < index.Length; i++) { int back = from.Read7BitEncodedInt(); index[i] = (uint)(seen - back); if (back == 0) seen++; }
        token.ThrowIfCancellationRequested();
        Vertex Corner(int i, int stone)
        {
            float a = u[i] * 2 - 1, b = v[i] * 2 - 1, c = 1 - Abs(a) - Abs(b); if (c < 0) (a, b) = ((1 - Abs(b)) * (a >= 0 ? 1 : -1), (1 - Abs(a)) * (b >= 0 ? 1 : -1));
            var at = low + new Vector3(x[i], y[i], z[i]) * size;
            // Every stone lies in another bed: move and turn the point that its texture is read from.
            var bed = at; if (!beds) return new(at, Vector3.Normalize(new(a, b, c)), new(at, stone), new(open[i] / 255f, edge[i] / 255f)); if (stone % 3 == 1) bed = new(at.Z, at.Y, -at.X); else if (stone % 3 == 2) bed = new(-at.X, at.Y, -at.Z);
            return new(at, Vector3.Normalize(new(a, b, c)), new(bed + new Vector3(stone * 1.37f, stone * 2.11f, stone * .73f), stone + mix[i] / 256f), new(open[i] / 255f, edge[i] / 255f));
        }
        // A triangle belongs to one stone. Where two meet, each gets corners of its own.
        var vertices = new Vertex[corners]; int next = n; for (int i = 0; i < n; i++) vertices[i] = Corner(i, id[i]); var extra = new Dictionary<(uint, int), uint>();
        for (int t = 0; t < index.Length; t += 3)
        {
            int a = id[index[t]], b = id[index[t + 1]], c = id[index[t + 2]]; if (a == b && b == c) continue; int own = Math.Min(a, Math.Min(b, c));
            for (int k = t; k < t + 3; k++) if (id[index[k]] != own) { var key = (index[k], own); if (!extra.TryGetValue(key, out uint at)) { extra[key] = at = (uint)next; vertices[next++] = Corner((int)index[k], own); } index[k] = at; }
        }
        return (vertices, index);
    }
}

/// <summary>Materials of the inside, made once.</summary>
internal static class Finish
{
    private static readonly Assets Files = Assets.Load(typeof(ProjectGame).Assembly);
    private static readonly Dictionary<string, SurfaceMaps> Sheets = Files.Scene("inside_maps").Primitives.ToDictionary(p => p.MeshName, p => p.Mesh.Maps!);
    private static TextureMap Relief(string name) => Sheets[name].MetallicRoughness! with { Anisotropy = 8 };
    private static ShaderMaterial Make(string surface, string map) => Files.Surface(surface).CreateMaterial(new PbrMaterial(Vector4.One, 0, .8f)).With("relief", Relief(map));
    private static TextureMap Pane(string name) => Sheets[name].BaseColor! with { WrapS = 33071, WrapT = 33071, Anisotropy = 8 };
    private static ShaderMaterial Stone() => Make("inside_stone", "stone").With("rose", Pane("rose")).With("lancet", Pane("lancet0"));
    /// <summary>The pale limestone of the hall, dark with candle smoke. Light from the rose window colors it.</summary>
    public static readonly ShaderMaterial Limestone = Stone().With("shaft", new Vector4(Night.ToRose, .9f));

    /// <summary>The same limestone in the chapel, where the moon comes through what is left of the eastern windows.</summary>
    public static readonly ShaderMaterial Chapel = Make("inside_stone", "stone").With("rose", Pane("lancet3")).With("lancet", Pane("lancet2")).With("shaft", new Vector4(Night.ToSide, .35f));

    /// <summary>The older stone of the crypt: greener, dirtier, and wet from the ground up.</summary>
    public static readonly ShaderMaterial Cellar = Stone().With("tone", new Vector4(.335f, .325f, .285f, .86f)).With("worn", new Vector4(.95f, .30f, 1.15f, .62f)).With("dust", new Vector4(.095f, .105f, .070f, Layout.CryptFloor + 1.5f));
    /// <summary>Water that stands on the crypt's floor.</summary>
    public static readonly ShaderMaterial Water = Files.Surface("inside_water").CreateMaterial(new PbrMaterial(Vector4.One, 0, .05f));

    /// <summary>Values that every surface can read, set once per frame.</summary>
    public static MaterialGlobals Shared() => Files.CreateGlobals();

    /// <summary>Oak, iron, wax, gold and cloth in one, told apart by the part's number.</summary>
    public static readonly ShaderMaterial Fitting = Make("inside_fitting", "stone").With("oak", Relief("oak")).With("iron", Relief("iron")).With("cloth", Relief("cloth"));

    private static ShaderMaterial Woven(string picture, Vector4 cover) => Make("inside_weave", "cloth").With("picture", Sheets[picture].BaseColor! with { Anisotropy = 8 }).With("rose", Pane("rose")).With("extent", cover).With("shaft", new Vector4(Night.ToRose, cover.Z * .9f)).With("tone", cover.Z > 0 ? new Vector4(1, 1, 1, .9f) : new Vector4(1.7f, 1.6f, 1.6f, .85f));
    /// <summary>The lord's red velvet with the sign of his house, and the carpet to his throne.</summary>
    public static readonly ShaderMaterial Banner = Woven("banner", new(1.3f, 5.2f, 0, .5f)), Carpet = Woven("runner", new(2.6f, 4, 1, .95f));

    /// <summary>The wall paintings on the stairs to the hall: how death was put in chains, and who went up to drink.</summary>
    public static readonly ShaderMaterial[] Murals = [.. new[] { "bargain", "procession" }.Select(name => Make("inside_mural", "plaster").With("picture", Pane(name)).With("extent", new Vector4(ChapelPlan.PaintTo - ChapelPlan.PaintFrom, ChapelPlan.PaintTall, ChapelPlan.PaintFoot, ChapelPlan.PaintFrom)))];

    private static readonly ShaderMaterial Panes = Files.Surface("inside_glass").CreateMaterial(new PbrMaterial(Vector4.One, 0, .1f));
    /// <summary>A sheet of painted glass on its own plane, facing +Z.</summary>
    public static Mesh Glass(string name, Vector2 low, Vector2 high) => new([new(new(low, 0), Vector3.UnitZ, Vector4.One, new(0, 1)), new(new(high.X, low.Y, 0), Vector3.UnitZ, Vector4.One, new(1, 1)), new(new(high, 0), Vector3.UnitZ, Vector4.One, new(1, 0)), new(new(low.X, high.Y, 0), Vector3.UnitZ, Vector4.One, default)], [0, 1, 2, 0, 2, 3])
    { Shading = Panes, Uv1 = [new(0, 1), new(1, 1), new(1, 0), default], Maps = new SurfaceMaps(BaseColor: Pane(name), Alpha: AlphaMode.Mask, DoubleSided: true) };
}
