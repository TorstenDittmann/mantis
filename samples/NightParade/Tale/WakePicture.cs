using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>What one sees of the wake: low tables on straw mats, bowls and cups, the board with the candle, and the eighth lantern on the road.</summary>
internal static class WakePicture
{
    private static readonly Dictionary<string, Mesh> Made = [];
    private static Mesh Make(string name, Func<Mesh> make) => Made.TryGetValue(name, out var known) ? known : Made[name] = make();
    // The recipes look for these names in the text, so each stands beside Matter.
    private static ShaderMaterial Stuff(string name, float dirt = .3f, float edges = .5f, Vector4 tint = default, float moss = 0)
    {
        var wear = tint == default ? new Wear(dirt, edges, moss) : new Wear(dirt, edges, moss) { Tint = tint };
        return name switch { "cedar" => Matter.Of("cedar", wear), "hinoki" => Matter.Of("hinoki", wear), "washi" => Matter.Of("washi", wear), "mat" => Matter.Of("mat", wear), "canvas" => Matter.Of("canvas", wear), "fieldstone" => Matter.Of("fieldstone", wear), "stoneware" => Matter.Of("stoneware", wear), "lacquer" => Matter.Of("lacquer", wear), "glaze" => Matter.Of("glaze", wear), "lime" => Matter.Of("lime", wear), "straw" => Matter.Of("straw", wear), _ => throw new ArgumentException(name) };
    }
    private static Mesh Wood(Vector3 size, float round, string stuff, int seed, bool turn = false) => Matter.Dress(Solid.RoundedBox(size, round, 2).Mesh, Stuff(stuff), seed, turn);
    private static Mesh Pot(string stuff, Vector4 tint, params ReadOnlySpan<Vector2> profile) => Matter.Dress(Solid.Turned(profile, 28).Mesh, Stuff(stuff, .2f, .4f, tint));

    private sealed class Heap(Canvas canvas) { public readonly Dictionary<Mesh, List<Instance>> All = []; public void Put(Mesh mesh, Matrix4x4 at) { if (!All.TryGetValue(mesh, out var list)) All[mesh] = list = []; list.Add(new(at, Vector4.One)); } public void Pour() { foreach (var (mesh, at) in All) canvas.Scene.Batches.Add(new(mesh, [.. at])); } }

    private static Matrix4x4 Set(Vector3 at, Vector3 along, float turn = 0) => Matrix4x4.CreateRotationY(MathF.Atan2(-along.Z, along.X) + turn) * Matrix4x4.CreateTranslation(at);

    public static void Draw(ProjectGame w, Wake.Now n, Canvas canvas)
    {
        var heap = new Heap(canvas);
        if (canvas.Sees(Wake.Lantern, 3, 160)) Eighth(n, canvas, heap);
        if (n.Guests.Length > 0 && canvas.Sees(Wake.On(0, 0), 10, 200)) Name(w, heap);
        heap.Pour();
        if (n.Chiyo is { } c) Body(canvas, c, w); foreach (var g in n.Guests) Body(canvas, g, w); foreach (var g in n.Street) Body(canvas, g, w);
    }

    public static void Body(Canvas canvas, Wake.Guest g, ProjectGame w)
    {
        if (!canvas.Sees(g.Feet, 2, 120)) return; if (Folk.People.Draw(canvas, g, w)) { if (g.Id == "wife") Folk.People.Child(canvas, g); if (g.Id == "sada/broom") { var held = Folk.People.Held(g.Id); float sway = .20f * MathF.Sin(canvas.Time * 2.1f); canvas.Scene.Batches.Add(new(Broom, [new(Matrix4x4.CreateRotationX(.24f) * Matrix4x4.CreateRotationZ(sway) * held, Vector4.One)])); } if (w.Running is Wake) { if (g.Id switch { "otama" => Jug, "suma" or "sada" or "genzo" => Cup, "gonta" => Bowl(0), "wife" => Bowl(1), _ => null } is { } holds && (g.Sits || g.Id == "otama")) canvas.Scene.Batches.Add(new(holds, [new(Matrix4x4.CreateRotationY(.7f) * Folk.People.Held(g.Id), Vector4.One)])); } return; } var at = canvas.Between(g.Before, g.Feet); float goes = Math.Clamp(Far(g.Before, g.Feet) * 50, 0, 1);
        canvas.Person(at - new Vector3(0, (g.Sits ? .52f : 0) + (g.Id is "suzu" or "kichi" ? .42f : 0), 0), g.Ahead, MathF.Sin(canvas.Time * 7) * goes, g.Id switch { "chiyo" => new(.40f, .10f, .08f, 1), "oyuki" => new(.36f, .33f, .28f, 1), "suzu" => new(.16f, .22f, .30f, 1), "tadasuke" => new(.10f, .11f, .14f, 1), _ => new(.17f + g.Id.Length % 3 * .05f, .15f, .15f + g.Id.Length % 2 * .05f, 1) }, g.Id == "jinbei" && !g.Knows ? .32f : .03f);
    }

    private static void Eighth(Wake.Now n, Canvas canvas, Heap heap)
    {
        // Six stones from the field, one on the other, and on top a dish with oil.
        var at = Wake.Lantern; float up = -.05f;
        for (int i = 0; i < 6; i++) { float wide = .27f - .022f * i, high = .13f + .02f * (i % 2); int k = i; var stone = Make("stone" + i, () => Matter.Dress(Solid.Sphere(1, 20, 12).Mesh, Stuff("fieldstone", .35f, .4f, default, k < 2 ? .5f : .1f), k * 7)); heap.Put(stone, Matrix4x4.CreateScale(wide, high * .62f, wide * .82f) * Matrix4x4.CreateRotationY(i * 1.7f) * Matrix4x4.CreateTranslation(at + new Vector3(.025f * MathF.Sin(i * 2.4f), up + high / 2, .025f * MathF.Cos(i * 1.9f)))); up += high * .95f; }
        heap.Put(Dish, Matrix4x4.CreateTranslation(at + new Vector3(0, up, 0))); if (n.Lit) Flame(canvas, at + new Vector3(.035f, up + .055f, 0), 1);
    }
    /// <summary>What she has carried all the way through the night: a rice bowl with water up to its edge and a little over it.</summary>
    public static void Brimful(Canvas canvas, Matrix4x4 at, bool full = true)
    {
        canvas.Scene.Batches.Add(new(Bowl(1), [new(at, Vector4.One)]));
        if (full) canvas.Scene.Batches.Add(new(Brim, [new(at, Vector4.One)]) { Passes = RenderPass.Color });
    }
    private static Mesh Brim => Make("brim", () => { var m = Solid.Turned([new(.0600f, .0598f), new(.0585f, .0612f), new(.050f, .0622f), new(.030f, .0628f), new(0, .0630f)], 40).Mesh; return new(m.Vertices, m.Indices) { Material = new PbrMaterial(new Vector4(.012f, .018f, .022f, 1), 0, .05f) }; });
    /// <summary>A stick and a bundle of twigs, held at a third of its length.</summary>
    private static Mesh Broom => Make("broom", () => Matter.Dress(Solid.Turned([new(0, -.90f), new(.105f, -.88f), new(.075f, -.70f), new(.030f, -.50f), new(.015f, -.46f), new(.013f, .42f), new(0, .43f)], 14).Mesh, Stuff("straw"), 5));
    private static Mesh Dish => Make("dish", () => Pot("stoneware", default, [new(0, .004f), new(.03f, .004f), new(.06f, .026f), new(.066f, .030f), new(.062f, .032f), new(.03f, .012f), new(0, .010f)]));
    private static Mesh Bowl(int kind) => Make("bowl" + kind, () => Pot(kind == 0 ? "lacquer" : "glaze", kind == 0 ? new(.24f, .02f, .015f, .5f) : default, [new(0, 0), new(.028f, 0), new(.030f, .010f), new(.052f, .028f), new(.062f, .060f), new(.059f, .061f), new(.048f, .030f), new(.02f, .016f), new(0, .015f)]));
    private static Mesh Cup => Make("cup", () => Pot("glaze", new(.62f, .60f, .52f, .4f), [new(0, 0), new(.018f, 0), new(.026f, .020f), new(.028f, .036f), new(.0255f, .036f), new(.022f, .018f), new(0, .008f)]));
    private static Mesh Jug => Make("jug", () => Pot("stoneware", default, [new(0, 0), new(.036f, 0), new(.045f, .03f), new(.044f, .09f), new(.020f, .135f), new(.016f, .16f), new(.022f, .175f), new(.018f, .176f), new(.012f, .16f), new(0, .15f)]));

    private static void Flame(Canvas canvas, Vector3 at, float strength)
    {
        float t = canvas.Time, beat = 1 + .10f * MathF.Sin(t * 9 + at.X) + .06f * MathF.Sin(t * 23); canvas.Glow(Matrix4x4.CreateScale(.0065f, .020f * beat, .0065f) * Matrix4x4.CreateTranslation(at + new Vector3(0, .012f, 0)));
        canvas.Lights.Add(LocalLight.Point(at + new Vector3(0, .07f, 0), new Vector3(1, .55f, .22f) * .10f * strength * beat, 3.2f) with { Scatter = .2f });
    }

    /// <summary>Homes builds the tables, see <see cref="Homes.Street"/>. Here is only the paper with the name that one has written, pasted over the word on the board.</summary>
    private static void Name(ProjectGame w, Heap heap)
    {
        if (w.Fact("wake.board") != "" || Written.Person(Wake.Name(w)) is not { Length: > 0 } sign) return;
        var at = Set(Wake.On(6.705f, 0, 1.18f), Wake.Along, .02f); heap.Put(Make("strip", () => Matter.Dress(Solid.RoundedBox(new(.0016f, .46f, .20f), .0005f, 1).Mesh, Stuff("washi", .1f, .2f, new(.95f, .90f, .78f, .9f)))), at);
        heap.Put(Make("sign" + sign, () => Solid.Text(sign, Assets.Load(typeof(ProjectGame).Assembly).Font("brush"), .17f, .0008f, true).With(new PbrMaterial(new(.012f, .010f, .009f, 1), 0, .8f))), Matrix4x4.CreateRotationY(-MathF.PI / 2) * Matrix4x4.CreateTranslation(-.0022f, 0, 0) * at);
    }
}
