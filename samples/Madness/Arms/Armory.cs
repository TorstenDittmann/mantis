using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The models of the weapons, whose parts move. Art/arms/forge.cs makes them. A weapon lies in its own space: metres, X to the right, Y up, -Z toward
/// the muzzle, and the origin in the middle of the right palm.
/// </summary>
internal static class Armory
{
    private readonly record struct Piece(Mesh Mesh, Vector3 Pivot);
    private static readonly Dictionary<string, Dictionary<string, Piece>> Kits = [];
    private static readonly Dictionary<string, ShaderMaterial> Stuffs = [];
    private static ShaderMaterial Stuff(string name)
    {
        if (Stuffs.TryGetValue(name, out var made)) return made; var wear = name switch { "steel" => new Vector4(.62f, .5f, 0, 0), "worn" => new(.8f, .45f, 0, 0), "bright" => new(.8f, .25f, 0, 0), "brass" => new(.62f, .6f, 0, 0), _ => new(.6f, .5f, 0, 0) };
        return Stuffs[name] = Stock.Core.Surface("arms_" + name).CreateMaterial(new PbrMaterial(Vector4.One, name is "wood" or "stock" or "paper" ? 0 : 1, .4f), new MaterialState { Blend = MaterialBlend.Opaque }).With("wear", wear);
    }
    /// <summary>What weapons, lamps and axes are made of. Whoever shows all of it once has its shaders.</summary>
    public static IEnumerable<ShaderMaterial> Everything() =>
    [
        .. ((string[])["wood", "stock", "steel", "worn", "bright", "brass", "copper", "lead", "paper"]).Select(Stuff),
        .. ((string[])["metal", "wood"]).Select(name => Stock.Core.Surface("hands_" + name).CreateMaterial(new PbrMaterial(Vector4.One, 1, .3f), new MaterialState { Blend = MaterialBlend.Opaque }))
    ];
    /// <summary>Unpack every weapon and show all its parts once, open and loaded, or the first one in a hand stops the picture for a quarter of a second.</summary>
    public static IEnumerable<Action> Every(Scene scene, Matrix4x4 at)
    {
        if (Stock.Named("arms")) foreach (string weapon in (string[])["rifle", "revolver", "flare"]) yield return () => Add(scene, weapon, at, new(Open: 1, Star: 1, Turn: 0, Hammer: 0, Trigger: 0, Round: 0), 2, 1);
        if (Stock.Named("tools")) yield return () => IceAxe.Draw(scene, at);
    }
    /// <summary>What a chapter names in its Packs when somebody has a weapon.</summary>
    public static string[] Packs(int chapter) => chapter is 4 or 6 or 8 or > 9 ? ["arms"] : [];
    private static Dictionary<string, Piece> Kit(string weapon)
    {
        if (Kits.TryGetValue(weapon, out var kit)) return kit; kit = [];
        foreach (var part in Forging.Read(weapon)) kit[part.Name] = new(new Mesh(part.Vertices, part.Indices) { Shading = Stuff(part.Stuff) }.Drawn(), part.Pivot);
        return Kits[weapon] = kit;
    }

    // Where the bores and the hinges are, in metres. The same numbers stand in Art/arms/forge.cs.
    private static Vector3 V(float ahead, float up, float right = 0) => new Vector3(right, up, -ahead) / 1000;
    /// <summary>How far the handle of the bolt turns up, in radians, and the knob that the hand takes.</summary>
    public const float BoltTurn = 1.18f;
    public static Vector3 Knob(in Parts parts) { var (s, c) = MathF.SinCos(BoltTurn * parts.Turn); const float x = .062f, y = -.037f; return new(x * c - y * s, .075f + x * s + y * c, -.045f + .095f * parts.Open); }
    /// <summary>Where the shot leaves.</summary>
    public static Vector3 Muzzle(string weapon) => weapon switch { "revolver" => V(210, 75), "flare" => V(166, 75), "rifle" => V(720, 75), _ => V(150, 60) };

    /// <param name="loaded">Rounds in the cylinder or the barrel, and how many of them are empty cases.</param>
    /// <param name="look">Frost, heat.</param>
    public static void Add(Scene scene, string weapon, Matrix4x4 at, in Parts parts, int loaded, int spent, Vector2 look = default, bool first = false)
    {
        if (!Kits.ContainsKey(weapon) && !Stock.Here("arms")) return; var kit = Kit(weapon); var color = new Vector4(look, 0, 1); var passes = first ? RenderPass.Color : RenderPass.Color | RenderPass.Shadow; bool near = first;
        void Put(string name, params ReadOnlySpan<Matrix4x4> places) { if (places.Length == 0) return; var many = new Instance[places.Length]; for (int i = 0; i < many.Length; i++) many[i] = new(places[i], color); scene.Batches.Add(new(kit[name].Mesh, many) { Id = "arms-" + name, FirstPerson = near, Passes = passes }); }
        // Turned around its pivot, and then with whatever carries it.
        Matrix4x4 On(string name, Matrix4x4 turn, Matrix4x4 with) => turn * Matrix4x4.CreateTranslation(kit[name].Pivot) * with; static Matrix4x4 X(float degrees) => Matrix4x4.CreateRotationX(degrees * MathF.PI / 180);
        if (weapon == "rifle")
        {
            foreach (string still in (ReadOnlySpan<string>)["stock", "barrel", "receiver", "guard", "plate", "bands"]) Put(still, On(still, Matrix4x4.Identity, at)); float back = .095f * parts.Open;
            Put("bolt", On("bolt", Matrix4x4.CreateRotationZ(BoltTurn * parts.Turn) * Matrix4x4.CreateTranslation(0, 0, back), at)); Put("shroud", On("shroud", Matrix4x4.CreateTranslation(0, 0, back), at)); Put("trigger", On("trigger", X(12 * parts.Trigger), at));
            // The rounds in the magazine show only while it is open.
            if (parts.Open > .02f) { if (loaded > 0) { Span<Matrix4x4> lie = stackalloc Matrix4x4[Math.Min(2, loaded)]; for (int i = 0; i < lie.Length; i++) lie[i] = Matrix4x4.CreateTranslation(V(71, 61.5f - i * 9.5f, i == loaded % 2 ? 2.6f : -2.6f)) * at; Put("case", lie); Put("bullet", lie); } else Put("follower", On("follower", Matrix4x4.CreateTranslation(0, .012f, 0), at)); }
            return;
        }
        foreach (string still in (ReadOnlySpan<string>)["frame", "wood", "pins", "ring"]) Put(still, On(still, Matrix4x4.Identity, at));
        if (weapon == "revolver")
        {
            var hinge = kit["barrel"].Pivot; var tipped = Matrix4x4.CreateTranslation(-hinge) * X(-78 * parts.Open) * Matrix4x4.CreateTranslation(hinge) * at; Put("barrel", On("barrel", Matrix4x4.Identity, tipped));
            var turned = Matrix4x4.CreateRotationZ(-parts.Turn * MathF.Tau / 6) * Matrix4x4.CreateTranslation(kit["cylinder"].Pivot) * tipped; Put("cylinder", turned); float lift = parts.Star * .019f; var star = Matrix4x4.CreateTranslation(0, 0, lift) * turned; Put("star", star);
            Put("hammer", On("hammer", X(-3 + 38 * parts.Hammer), at)); Put("trigger", On("trigger", X(16 * parts.Trigger - 9 * parts.Hammer), at));
            Span<Matrix4x4> cases = stackalloc Matrix4x4[6], bullets = stackalloc Matrix4x4[6]; int n = 0, b = 0; for (int i = 0; i < Math.Min(6, loaded + spent); i++) { float a = i * MathF.Tau / 6; var chamber = Matrix4x4.CreateTranslation(V(-19.6f, 13.5f * MathF.Cos(a), 13.5f * MathF.Sin(a))) * (parts.Star > 0 ? star : turned); cases[n++] = chamber; if (i >= spent) bullets[b++] = chamber; }
            Put("case", cases[..n]); Put("bullet", bullets[..b]); return;
        }
        {
            var hinge = kit["barrel"].Pivot; var tipped = Matrix4x4.CreateTranslation(-hinge) * X(-62 * parts.Open) * Matrix4x4.CreateTranslation(hinge) * at; Put("barrel", On("barrel", Matrix4x4.Identity, tipped)); Put("hammer", On("hammer", X(-4 + 34 * parts.Hammer), at)); Put("trigger", On("trigger", X(16 * parts.Trigger), at));
            if (loaded + spent > 0) { var shell = Matrix4x4.CreateTranslation(V(42, 75) + new Vector3(0, 0, parts.Star * .03f)) * tipped; Put("base", shell); Put("paper", shell); }
        }
    }
    /// <summary>One cartridge, in a hand or in the snow. Its base is at the origin and it points along -Z.</summary>
    public static void Round(Scene scene, string weapon, Matrix4x4 at, bool empty, bool first = false)
    {
        if (!Kits.ContainsKey(weapon) && !Stock.Here("arms")) return; var kit = Kit(weapon); foreach (string name in weapon == "flare" ? (string[])["base", "paper"] : empty ? ["case"] : ["case", "bullet"]) scene.Batches.Add(new(kit[name].Mesh, [new(at, new(0, 0, 0, 1))]) { Id = "arms-" + name, FirstPerson = first, Passes = first ? RenderPass.Color : RenderPass.Color | RenderPass.Shadow });
    }

    [ModuleInitializer]
    internal static void Turntable()
    {
        void One(string weapon, string name, Parts parts, int loaded, int spent, float up = .16f, float size = .30f) => Show.Add(name, (scene, tick) => Add(scene, weapon, Matrix4x4.CreateRotationY(MathF.PI / 2) * Matrix4x4.CreateTranslation(-.04f, up, 0), parts, loaded, spent), size);
        One("revolver", "revolver", new(0, 0, 0, 1, 0, -1), 6, 0); One("revolver", "revolver-open", new(1, .9f, 0, 0, 0, -1), 2, 4, .2f, .36f); One("flare", "flare", new(0, 0, 0, 0, 0, -1), 1, 0); foreach (var (name, parts) in ((string, Parts)[])[("rifle", new(0, 0, 0, 0, 0, -1)), ("rifle-open", new(1, 0, 1, 0, 0, -1))]) Show.Add(name, (scene, tick) => Add(scene, "rifle", Matrix4x4.CreateRotationY(MathF.PI / 2) * Matrix4x4.CreateTranslation(.21f, .36f, 0), parts, 3, 0), .72f);
        One("flare", "flare-open", new(1, .7f, 0, 0, 0, -1), 1, 0, .2f, .36f);
    }
}
