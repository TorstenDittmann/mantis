using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject.Homes;

/// <summary>
/// Few materials for whole houses. A house is made of up to twenty looks, and each of them was a draw of its own in the picture and in every map of the sun. Now a corner of the mesh knows by its
/// UV which look it has, and a small table holds what each look says. Rope, iron, paper, cloth and all that has small tiles lie on one picture, homes_sheet, so they are one mesh. Wood, clay and
/// stone keep their large pictures while one stands close by, one mesh for each picture. From some steps away they lie on the sheet too, and the house is one mesh, and so is its shadow.
/// </summary>
internal static class Sheet
{
    private static readonly Assets Files = Assets.Load(typeof(ProjectGame).Assembly);
    /// <summary>The cells of the picture, eight in a row: two rows of squares, then two rows half as high. Art/foundry/foundry.cs has the same names in the same order.</summary>
    private static readonly string[] Cells = ["clay", "lime", "loam", "granite", "fieldstone", "ash", "thatch", "reedends", "tatami", "mat", "washi", "tile", "lacquer", "castiron", "glaze", "stoneware", "cedar", "hinoki", "smoked", "floor", "bamboo", "straw", "canvas", "rope", "steel", "brass", "rust", "paint", "drywall"];
    /// <summary>Their pictures are so large that the sheet would blur them from close by.</summary>
    private static readonly HashSet<string> Large = ["clay", "lime", "loam", "granite", "fieldstone", "thatch", "cedar", "hinoki", "smoked", "floor", "tile", "rust", "paint", "drywall"];
    /// <summary>So far apart the looks lie in the UV of a mesh that has several.</summary>
    public const int Wide = 512;
    private const int Most = 1024, Rows = 6, Row = 32, Blank = 31;
    /// <summary>For each look what its material says. Row 0: dirt, edges, moss, wet. 1: kind of cloth, metal, unevenness, relief. 2: colour and how much stays of its own. 3: cell, shift, roughness, glow. 4: metres of a tile. 5: what shines through.</summary>
    private static readonly Atlas Table = new(Most, Rows, new byte[Most * Rows * 4]);
    private static readonly Dictionary<(string, Wear, float, PbrMaterial?), int> Known = [];
    private static readonly Dictionary<(string Picture, bool Both), ShaderMaterial> Made = [];
    private static ShaderMaterial Material(string picture, bool both)
    {
        if (Made.TryGetValue((picture, both), out var made)) return made;
        var state = new MaterialState { Blend = MaterialBlend.Opaque, Cull = both ? MaterialCull.None : MaterialCull.Back }; var table = new TextureMap(Table, MinFilter: 9728, MagFilter: 9728);
        if (picture == "") { var maps = Files.Scene("homes_sheet").Primitives[0].Mesh.Maps!; made = Files.Surface("homes_sheet").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1) { Translucency = Vector3.One, TranslucencyDepth = .05f }, state).With("picture", maps.BaseColor! with { Anisotropy = 8 }).With("facts", maps.MetallicRoughness! with { Anisotropy = 8 }); }
        else { var (color, facts, _) = Matter.Pictures(picture); made = Files.Surface("homes_looks").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), state).With("picture", color).With("facts", facts); }
        return Made[(picture, both)] = made.With("looks", table);
    }

    /// <summary>Whether a look can lie on the sheet. Embers and what has a surface of its own cannot.</summary>
    private static bool Has(Look look) => look.Own == null && (look.Plain is { } plain ? plain.Emissive == default : Array.IndexOf(Cells, look.Name) >= 0);

    /// <summary>How many looks there are, and how many there is room for. Art/looks.cs prints it.</summary>
    public static (int Used, int Most) Room => (Known.Count, Most);
    /// <summary>When the table is full nobody loses the game over it: the look that is most like this one is taken.</summary>
    private static int Nearest((string Name, Wear Wear, float Scale, PbrMaterial? Plain) look)
    {
        Vector4 Hue((string, Wear Wear, float, PbrMaterial? Plain) o) => o.Plain is { } p ? p.BaseColor : o.Wear.Tint; if (Show.Stage != null) Console.Error.WriteLine($"sheet: no room for one more look, {look.Name} gets the nearest");
        return Known.MinBy(k => (k.Key.Item1 == look.Name ? 0 : 100) + (k.Key.Item4 == null == (look.Plain == null) ? 0 : 50) + (k.Key.Item2.Both == look.Wear.Both ? 0 : 10) + Vector4.Distance(Hue(k.Key), Hue(look))).Value;
    }
    private static int Index(Look look)
    {
        var key = (look.Name, look.Wear, look.Scale, look.Plain); if (Known.TryGetValue(key, out int at)) return at; at = Known.Count; if (at >= Most) return Nearest(key); Known[key] = at;
        var wear = look.Wear; Vector2 tile = Vector2.One; bool shift = false; float metal = 0, rough = 1; int cell = Blank; var hue = wear.Tint;
        if (look.Plain is { } plain) { wear = default(Wear) with { Uneven = 0, Relief = 0 }; metal = plain.Metallic; rough = plain.Roughness; hue = plain.BaseColor with { W = 1 }; } else { (tile, metal, shift) = Matter.Tile(look.Name); tile *= look.Scale; cell = Array.IndexOf(Cells, look.Name); }
        void Put(int row, Vector4 v) { for (int k = 0; k < 4; k++) Table.Pixels[(row * Most + at) * 4 + k] = (byte)MathF.Round(Math.Clamp(v[k], 0, 1) * 255); }
        // Dark colours get more steps than bright ones.
        static Vector3 Fine(Vector3 c) => Vector3.SquareRoot(Vector3.Max(c, default) / 4);
        float kind = look.Name == "washi" ? 2 : look.Name == "lime" ? -1 : wear.Thin == default ? 0 : 1;
        Put(0, new(wear.Dirt, wear.Edges, wear.Moss, wear.Wet)); Put(1, new((kind + 1) / 3, metal, wear.Uneven, wear.Relief / 2)); Put(2, new(Fine(hue.AsVector3()), hue.W)); Put(3, new(cell / 255f, shift ? 1 : 0, rough, wear.Glow)); Put(4, new(tile / 4, 0, 0)); Put(5, new(Fine(wear.Thin), 0)); Table.MarkPixelsChanged(); return at;
    }

    /// <summary>
    /// Everything of these parts in as few meshes as it takes. None gets more than <paramref name="most"/> corners from several looks, because Shades keeps large meshes out of the maps of lamps.
    /// A little cloth gets a back of its own, and much straw a mesh that is drawn from both sides.
    /// </summary>
    /// <param name="far">For some steps away: wood, clay and stone go on the sheet too.</param>
    public static Mesh[] Of(IEnumerable<(Look Look, List<Vertex> Points, List<uint> Corners)> parts, bool far, int most)
    {
        var done = new List<Mesh>(); lock (Known)
        {
            // Stone without UV takes its picture from three sides of the world, which only its own material can do.
            string? Where((Look Look, List<Vertex>, List<uint>) p) => !Has(p.Look) || p.Look.Round && !far ? null : p.Look.Plain == null && !far && Large.Contains(p.Look.Name) ? p.Look.Name : "";
            foreach (var group in parts.Where(p => p.Corners.Count > 0).GroupBy(Where))
            {
                if (group.Key == null) { foreach (var (look, points, corners) in group) done.Add(look.On([.. points], [.. corners])); continue; }
                bool much = group.Where(p => p.Look.Wear.Both).Sum(p => p.Corners.Count) > 6000;
                foreach (var side in group.GroupBy(p => much && p.Look.Wear.Both)) Join([.. side.OrderBy(p => p.Corners.Count)], Material(group.Key, side.Key), side.Key, group.Key == "" ? Wide : 64, most, done);
            }
        }
        return [.. done];
    }

    // Cloth that others hang up by itself has the material of its look, as before.
    private static readonly Lazy<Mesh[]> Samples = new(() => { lock (Known) return [.. ((ShaderMaterial[])[Material("", false), Material("", true), Material("cedar", false), Material("cedar", true), Matter.Of("straw", new Wear(0, 0) { Both = true })]).Select(m => new Mesh([new(Vector3.Zero, Vector3.UnitY, Vector4.One, default), new(Vector3.UnitZ, Vector3.UnitY, Vector4.One, default), new(Vector3.UnitX, Vector3.UnitY, Vector4.One, default)], [0, 1, 2]) { Shading = m })]; });
    /// <summary>A crumb of each of its surfaces, so that a picture that is drawn behind the loading bar asks for them in its own light, wherever houses may come into view later.</summary>
    public static void Ready(Canvas canvas)
    {
        var at = Matrix4x4.CreateTranslation(canvas.Eye - Vector3.UnitY * 3); foreach (var (mesh, i) in Samples.Value.Select((m, i) => (m, i))) canvas.Scene.Batches.Add(new(mesh, [new(at, Vector4.One)]) { Id = $"home-sheet-{i}" });
    }

    private static void Join((Look Look, List<Vertex> Points, List<uint> Corners)[] parts, ShaderMaterial material, bool open, int wide, int most, List<Mesh> done)
    {
        List<Vertex> points = []; List<uint> corners = []; void Close() { if (corners.Count > 0) done.Add(new([.. points], [.. corners]) { Shading = material }); points = []; corners = []; }
        foreach (var (look, from, all) in parts)
        {
            bool both = look.Wear.Both && !open; if (corners.Count + all.Count * (both ? 2 : 1) > most) Close();
            Mesh? laid = look.Round ? Matter.Dress(new([.. from], [.. all]), null) : null; ReadOnlySpan<Vertex> at = laid != null ? laid.Vertices : System.Runtime.InteropServices.CollectionsMarshal.AsSpan(from); ReadOnlySpan<uint> each = laid != null ? laid.Indices : System.Runtime.InteropServices.CollectionsMarshal.AsSpan(all);
            int index = Index(look); Vector2 id = new Vector2(index % Row - Row / 2, index / Row - Most / Row / 2) * wide, tile = look.Plain == null ? Matter.Tile(look.Name).Wide * look.Scale : new Vector2(100), off = default, low = new(float.MaxValue), high = new(float.MinValue);
            // Whole tiles are taken off only where the numbers would run into those of the next look, because the clouds of dirt follow them.
            foreach (ref readonly var v in at) { low = Vector2.Min(low, v.UV / tile); high = Vector2.Max(high, v.UV / tile); }
            float end = wide / 2 - .01f; if (low.X < -end || high.X > end) off.X = MathF.Round((low.X + high.X) / 2); if (low.Y < -end || high.Y > end) off.Y = MathF.Round((low.Y + high.Y) / 2);
            if (Show.Stage != null && (high.X - low.X > wide - 1 || high.Y - low.Y > wide - 1)) Console.Error.WriteLine($"sheet: {look.Name} is {high - low} tiles large, more than {wide}");
            for (int side = 0; side < (both ? 2 : 1); side++)
            {
                uint first = (uint)points.Count; foreach (ref readonly var v in at) points.Add(new(v.Position, side == 0 ? v.Normal : -v.Normal, v.Color, Vector2.Clamp(v.UV / tile - off, new(-end), new(end)) + id));
                for (int i = 0; i + 2 < each.Length; i += 3) { corners.Add(first + each[i]); corners.Add(first + each[i + (side == 0 ? 1 : 2)]); corners.Add(first + each[i + (side == 0 ? 2 : 1)]); }
            }
        }
        Close();
    }
}
