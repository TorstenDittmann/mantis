using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>The ruined armour of the three fallen brothers, as brothers.cs forged it, dressed in what the years left on it.</summary>
internal static class Relics
{
    private static readonly Dictionary<string, SkinnedModel> Made = [];
    /// <summary>What became of a suit: the metal, its rust and how much of it, and soot, rime, wax and bright edges. Then the brass, the blade, how far down the wax ran, and embers.</summary>
    private sealed record Fate(Vector4 Bare, Vector4 Rust, Vector4 Age, Vector4 Brass, float Blade, float Low = 0, float Embers = 0);
    private static Fate Of(string name) => name switch
    {
        // Pitch and fire at the gate blackened Ilie, and they still smoulder in him. The snow does not melt on him all the same.
        "ilie" => new(new(.250f, .238f, .228f, .34f), new(.095f, .034f, .012f, .78f), new(.84f, .16f, 0, 1.25f), new(.46f, .27f, .10f, .36f), .45f, Embers: 1),
        // The wind on the tower has bleached Matei, and the frost never leaves him.
        "matei" => new(new(.270f, .285f, .300f, .42f), new(.075f, .038f, .021f, .44f), new(.10f, .95f, 0, .7f), new(.30f, .24f, .14f, .45f), .35f),
        // Toma's was the finest, blackened and gilt. A hundred years of candles have burnt down on it.
        _ => new(new(.060f, .056f, .058f, .30f), new(.050f, .021f, .011f, .28f), new(.45f, 0, 1, .9f), new(.72f, .47f, .17f, .27f), .20f, 1.36f),
    };

    /// <summary>Matei's cloak has been a flag in the wind of the tower for so long that hardly any color is left.</summary>
    public static readonly Drape Shroud = new(1.500f, 1.16f, .180f, .62f, 1, 29, new(.150f, .158f, .168f, .93f), new(.20f, .20f, .19f, .15f)) { Lining = new(.075f, .078f, .082f, .93f) };
    /// <summary>Toma still wears the black of the office, with its gold along the hem.</summary>
    public static readonly Drape Vestment = new(1.500f, 1.12f, .180f, .56f, .40f, 43, new(.017f, .014f, .017f, .90f), new(.46f, .30f, .10f, .85f)) { Lining = new(.042f, .012f, .050f, .85f) };

    public static SkinnedModel Suit(string name)
    {
        if (Made.TryGetValue(name, out var made)) return made; var fate = Of(name);
        var assets = Assets.Load(typeof(ProjectGame).Assembly); var metal = new PbrMaterial(Vector4.One, 1, .4f);
        var steel = assets.Surface("foes_plate").CreateMaterial(metal).With("bare", fate.Bare).With("rust", fate.Rust).With("years", fate.Age).With("sort", new Vector4(0, fate.Low, fate.Embers, 0));
        var brass = steel.With("bare", fate.Brass).With("rust", fate.Rust with { X = .040f, Y = .038f, Z = .024f, W = fate.Rust.W * .75f });
        // A blade that kills is wiped, but never clean.
        var blade = steel.With("sort", default(Vector4)).With("bare", new Vector4(.36f, .355f, .35f, .27f)).With("rust", fate.Rust with { W = fate.Blade }).With("years", fate.Age * new Vector4(.35f, .55f, 0, 1.2f));
        var mail = steel.With("sort", new Vector4(1, fate.Low, fate.Embers, 0)).With("bare", fate.Bare with { W = .46f }).With("rust", fate.Rust with { W = Min(1, fate.Rust.W + .10f) });
        var band = assets.Surface("band").CreateMaterial(new PbrMaterial(Vector4.One, 1, .3f)).With("grain", new TextureMap(Grain.Bake(512, 5), Anisotropy: 8)).With("oath", new TextureMap(Inscription.Bake(160), WrapS: 33071, WrapT: 33071, Anisotropy: 8));
        var cloth = assets.Surface("under").CreateMaterial(new PbrMaterial(Vector4.One, 0, .9f)).With("fabric", new Vector4(1, 0, 0, 0)).With("tint", new Vector4(.030f, .024f, .021f, .92f)); Lazy<ShaderMaterial> shield = new(() => Shield(assets));
        var wax = steel.With("sort", new Vector4(2, 0, 0, 0)).With("bare", new Vector4(.60f, .47f, .29f, .36f)).With("rust", new Vector4(1.9f, .62f, .13f, 1)).With("years", new Vector4(.25f, 0, 0, 0));
        var ice = wax.With("bare", new Vector4(.40f, .50f, .58f, .10f)).With("rust", new Vector4(0, 0, 0, 0)).With("years", new Vector4(.5f, 0, 0, 0));
        var whole = Made[name] = Dress(name); MantisProject.Suit.Lesser[whole] = (Dress(name + "_mid"), Dress(name + "_far")); Wicks(name); foreach (string end in (string[])["", "_mid", "_far"]) assets.ReleaseRig(name + end); return whole;

        SkinnedModel Dress(string file)
        {
            var source = assets.Rig(file); var bound = source.CreatePose(SkinningMode.Gpu); int[] joints = [.. Enumerable.Range(0, Rig.Count)];
            SkinPart[] eyes = Eyes(name).Length > 0 ? [new("eyes", Gaze(Eyes(name)), joints, Rig.InverseBind, [.. Enumerable.Repeat(new SkinWeights(Rig.Head, 0, 0, 0, Vector4.UnitX), Eyes(name).Length * Points)])] : [];
            return new([.. source.Parts.Select((part, i) => new SkinPart(part.Name, part.Name switch
            {
                "band" => new Mesh(part.Mesh.Vertices, part.Mesh.Indices) { Shading = band },
                "cap" => new Mesh([.. part.Mesh.Vertices.Select(v => v with { Color = Vector4.One })], part.Mesh.Indices) { Material = new PbrMaterial(new(.004f, .004f, .004f, 1), 0, .95f) },
                "wax" => Lit(part.Mesh, wax, Wicks(name)), "ice" => Dressed(part.Mesh, ice), "wick" => new Mesh(part.Mesh.Vertices, part.Mesh.Indices) { Material = new PbrMaterial(new(.006f, .005f, .004f, 1), 0, .9f) },
                "feather" => new Mesh(part.Mesh.Vertices, part.Mesh.Indices) { Material = new PbrMaterial(new(.13f, .115f, .10f, 1), 0, .88f) },
                "wood" => Grown(part.Mesh, "foes_wood"), "leather" => Grown(part.Mesh, "foes_leather"),
                "brass" => Dressed(part.Mesh, brass), "blade" => Dressed(part.Mesh, blade), "mail" => Dressed(part.Mesh, mail), "cloth" => Dressed(part.Mesh, cloth), "shield" => Dressed(part.Mesh, shield.Value), _ => Dressed(part.Mesh, steel),
            }, joints, Rig.InverseBind, bound.Meshes[i].Skin!.Weights)), .. eyes], Rig.Bind, []);
        }
    }

    // Something still looks out of the dark behind the visor. Matei has pulled his mail over his face.
    private static Vector3[] Eyes(string name) => name switch { "ilie" => [new(-.044f, 1.7575f, .097f), new(.044f, 1.7575f, .097f)], "toma" => [new(-.034f, 1.760f, .090f), new(.034f, 1.760f, .090f)], _ => [] };
    private const int Around = 14, Along = 8, Points = (Around + 1) * (Along + 1);
    private static Mesh Gaze(Vector3[] eyes)
    {
        var points = new List<Vertex>(); var index = new List<uint>();
        foreach (var at in eyes)
        {
            uint first = (uint)points.Count; for (int j = 0; j <= Along; j++) for (int i = 0; i <= Around; i++) { float a = i * Tau / Around, b = j * PI / Along; var n = new Vector3(Cos(a) * Sin(b), Sin(a) * Sin(b), -Cos(b)); points.Add(new(at + n * .0098f, n, new(at + n * .0098f, .5f), new(1, .5f + .5f * n.Z))); }
            for (uint j = 0; j < Along; j++) for (uint i = 0; i < Around; i++) { uint p = first + j * (Around + 1) + i; index.AddRange([p, p + Around + 2, p + 1, p, p + Around + 1, p + Around + 2]); }
        }
        return new([.. points], [.. index]) { Shading = Wardrobe.Shared["foes_gaze"] };
    }

    /// <summary>The point on the unposed armour goes where the shader looks for it, because a file cannot hold it in a color.</summary>
    private static Mesh Dressed(Mesh source, ShaderMaterial look) => new([.. source.Vertices.Select(v => v with { Color = new(v.Position, Round(v.Color.W * 255)), UV = new(v.Color.X, v.Color.Y) })], source.Indices) { Shading = look };
    private static Mesh Grown(Mesh source, string look) => new([.. source.Vertices.Select(v => v with { Color = new(v.Position, Round(v.Color.W * 255) * 4 + v.Color.Y), UV = new(v.Color.X, .5f) })], source.Indices) { Shading = Wardrobe.Shared[look] };

    /// <summary>Wax that says at every point how near the next flame is.</summary>
    private static Mesh Lit(Mesh source, ShaderMaterial look, (int, Vector3 At)[] wicks) => new([.. source.Vertices.Select(v => v with { Color = new(v.Position, Round(v.Color.W * 255)), UV = new(v.Color.X, wicks.Length == 0 ? 0 : wicks.Max(w => Exp(-Vector3.Distance(w.At, v.Position) / .021f))) })], source.Indices) { Shading = look };

    private static readonly Dictionary<string, (int Bone, Vector3 At)[]> Tips = [];
    /// <summary>The tips of the wicks on somebody's armour: the bone that carries each of them, and its place on the unposed body.</summary>
    public static (int Bone, Vector3 At)[] Wicks(string name)
    {
        if (Tips.TryGetValue(name, out var tips)) return tips; var source = Assets.Load(typeof(ProjectGame).Assembly).Rig(name); var bound = source.CreatePose(SkinningMode.Gpu); int k = source.Parts.ToList().FindIndex(p => p.Name == "wick"); if (k < 0) return Tips[name] = [];
        // Every wick has a number of its own, which is all that is left of its name.
        return Tips[name] = [.. source.Parts[k].Mesh.Vertices.Select((v, i) => (Number: (int)Round(v.Color.W * 255), v.Position, bound.Meshes[k].Skin!.Weights[i].A)).GroupBy(v => v.Number).Select(g => g.MaxBy(v => v.Position.Y)).Select(v => (source.Parts[k].Palette[(int)v.A], v.Position))];
    }

    /// <summary>Toma's shield still shows the raven that the knight scraped off his own.</summary>
    private static ShaderMaterial Shield(Assets assets)
    {
        var (paint, shape) = Heraldry.Bake(1024, whole: true); var at = Rig.At(Rig.Shield);
        return assets.Surface("shield").CreateMaterial(new PbrMaterial(Vector4.One, 0, .6f)).With("paint", new TextureMap(paint, WrapS: 33071, WrapT: 33071, Anisotropy: 8)).With("relief", new TextureMap(shape, WrapS: 33071, WrapT: 33071, Anisotropy: 8)).With("frame", new Vector4(at.X, at.Y + Heraldry.Top, Heraldry.Wide, Heraldry.Tall));
    }
}
