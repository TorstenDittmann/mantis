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
        return name switch { "cedar" => Matter.Of("cedar", wear), "hinoki" => Matter.Of("hinoki", wear), "mat" => Matter.Of("mat", wear), "canvas" => Matter.Of("canvas", wear), "fieldstone" => Matter.Of("fieldstone", wear), "stoneware" => Matter.Of("stoneware", wear), "lacquer" => Matter.Of("lacquer", wear), "glaze" => Matter.Of("glaze", wear), "lime" => Matter.Of("lime", wear), "straw" => Matter.Of("straw", wear), _ => throw new ArgumentException(name) };
    }
    private static Mesh Wood(Vector3 size, float round, string stuff, int seed, bool turn = false) => Matter.Dress(Solid.RoundedBox(size, round, 2).Mesh, Stuff(stuff), seed, turn);
    private static Mesh Pot(string stuff, Vector4 tint, params ReadOnlySpan<Vector2> profile) => Matter.Dress(Solid.Turned(profile, 28).Mesh, Stuff(stuff, .2f, .4f, tint));

    private sealed class Heap(Canvas canvas) { public readonly Dictionary<Mesh, List<Instance>> All = []; public void Put(Mesh mesh, Matrix4x4 at) { if (!All.TryGetValue(mesh, out var list)) All[mesh] = list = []; list.Add(new(at, Vector4.One)); } public void Pour() { foreach (var (mesh, at) in All) canvas.Scene.Batches.Add(new(mesh, [.. at])); } }

    private static Matrix4x4 Set(Vector3 at, Vector3 along, float turn = 0) => Matrix4x4.CreateRotationY(MathF.Atan2(-along.Z, along.X) + turn) * Matrix4x4.CreateTranslation(at);

    public static void Draw(ProjectGame w, Wake.Now n, Canvas canvas)
    {
        var heap = new Heap(canvas);
        if (canvas.Sees(Wake.Lantern, 3, 160)) Eighth(n, canvas, heap);
        if (n.Guests.Length > 0 && canvas.Sees(Wake.On(0, 0), 10, 200)) Tables(w, n, canvas, heap);
        heap.Pour();
        if (n.Chiyo is { } c) Body(canvas, c, w); foreach (var g in n.Guests) Body(canvas, g, w);
    }

    public static void Body(Canvas canvas, Wake.Guest g, ProjectGame w)
    {
        if (!canvas.Sees(g.Feet, 2, 120)) return; if (Folk.People.Draw(canvas, g, w)) { if (g.Id is "otama" or "suma" && w.Running is Wake) canvas.Scene.Batches.Add(new(g.Id == "otama" ? Jug : Cup, [new(Matrix4x4.CreateRotationY(.7f) * Folk.People.Held(g.Id), Vector4.One)])); return; } var at = canvas.Between(g.Before, g.Feet); float goes = Math.Clamp(Far(g.Before, g.Feet) * 50, 0, 1);
        canvas.Person(at - new Vector3(0, g.Sits ? .52f : 0, 0), g.Ahead, MathF.Sin(canvas.Time * 7) * goes, g.Id switch { "chiyo" => new(.40f, .10f, .08f, 1), "oyuki" => new(.36f, .33f, .28f, 1), "tadasuke" => new(.10f, .11f, .14f, 1), _ => new(.17f + g.Id.Length % 3 * .05f, .15f, .15f + g.Id.Length % 2 * .05f, 1) }, g.Id == "jinbei" && !g.Knows ? .32f : .03f);
    }

    private static void Eighth(Wake.Now n, Canvas canvas, Heap heap)
    {
        // Six stones from the field, one on the other, and on top a dish with oil.
        var at = Wake.Lantern; float up = -.05f;
        for (int i = 0; i < 6; i++) { float wide = .27f - .022f * i, high = .13f + .02f * (i % 2); int k = i; var stone = Make("stone" + i, () => Matter.Dress(Solid.Sphere(1, 20, 12).Mesh, Stuff("fieldstone", .35f, .4f, default, k < 2 ? .5f : .1f), k * 7)); heap.Put(stone, Matrix4x4.CreateScale(wide, high * .62f, wide * .82f) * Matrix4x4.CreateRotationY(i * 1.7f) * Matrix4x4.CreateTranslation(at + new Vector3(.025f * MathF.Sin(i * 2.4f), up + high / 2, .025f * MathF.Cos(i * 1.9f)))); up += high * .95f; }
        heap.Put(Dish, Matrix4x4.CreateTranslation(at + new Vector3(0, up, 0))); if (n.Lit) Flame(canvas, at + new Vector3(.035f, up + .055f, 0), 1);
    }
    private static Mesh Dish => Make("dish", () => Pot("stoneware", default, [new(0, .004f), new(.03f, .004f), new(.06f, .026f), new(.066f, .030f), new(.062f, .032f), new(.03f, .012f), new(0, .010f)]));
    private static Mesh Bowl(int kind) => Make("bowl" + kind, () => Pot(kind == 0 ? "lacquer" : "glaze", kind == 0 ? new(.24f, .02f, .015f, .5f) : default, [new(0, 0), new(.028f, 0), new(.030f, .010f), new(.052f, .028f), new(.062f, .060f), new(.059f, .061f), new(.048f, .030f), new(.02f, .016f), new(0, .015f)]));
    private static Mesh Cup => Make("cup", () => Pot("glaze", new(.62f, .60f, .52f, .4f), [new(0, 0), new(.018f, 0), new(.026f, .020f), new(.028f, .036f), new(.0255f, .036f), new(.022f, .018f), new(0, .008f)]));
    private static Mesh Jug => Make("jug", () => Pot("stoneware", default, [new(0, 0), new(.036f, 0), new(.045f, .03f), new(.044f, .09f), new(.020f, .135f), new(.016f, .16f), new(.022f, .175f), new(.018f, .176f), new(.012f, .16f), new(0, .15f)]));

    private static void Flame(Canvas canvas, Vector3 at, float strength)
    {
        float t = canvas.Time, beat = 1 + .10f * MathF.Sin(t * 9 + at.X) + .06f * MathF.Sin(t * 23); canvas.Glow(Matrix4x4.CreateScale(.0065f, .020f * beat, .0065f) * Matrix4x4.CreateTranslation(at + new Vector3(0, .012f, 0)));
        canvas.Lights.Add(LocalLight.Point(at + new Vector3(0, .07f, 0), new Vector3(1, .55f, .22f) * .10f * strength * beat, 3.2f) with { Scatter = .2f });
    }

    private static void Tables(ProjectGame w, Wake.Now n, Canvas canvas, Heap heap)
    {
        var u = Wake.Along; Mesh top = Make("top", () => Wood(new(1.9f, .035f, .56f), .006f, "cedar", 3)), leg = Make("leg", () => Wood(new(.045f, .30f, .46f), .008f, "cedar", 9)), mat = Make("mat", () => Matter.Dress(Solid.RoundedBox(new(2.1f, .022f, 1.0f), .008f, 2).Mesh, Stuff("mat", .5f, .6f), 5));
        for (int side = -1; side <= 1; side += 2) for (int i = 0; i < 3; i++)
        {
            float x = -3.3f + i * 2.15f, v = side * 1.95f; var foot = Wake.On(x, v); heap.Put(top, Set(foot + new Vector3(0, .325f, 0), u)); foreach (float k in (float[])[-.78f, .78f]) heap.Put(leg, Set(Wake.On(x + k, v, .15f) with { Y = foot.Y + .15f }, u));
            heap.Put(mat, Set(Wake.On(x, side * 2.85f, .012f), u, .01f * i)); if (side < 0 && i == 0) heap.Put(mat, Set(Wake.On(x, -1.2f, .012f), u, .04f));
            for (int k = 0; k < 4; k++)
            {
                float roll = (k * 37 + i * 61 + side * 17) % 10 / 10f; Vector3 P(float along, float over) { var p = Wake.On(x + along, v + over * side); return p with { Y = foot.Y + .343f }; }
                heap.Put(Bowl(k % 2), Set(P(-.68f + k * .45f, .13f + .03f * roll), u)); if (roll < .75f) heap.Put(Cup, Set(P(-.54f + k * .45f, .08f - .22f * roll), u)); else heap.Put(Cup, Matrix4x4.CreateRotationZ(1.57f) * Set(P(-.54f + k * .45f, -.1f) + new Vector3(0, .027f, 0), u, roll * 9));
                if (k == 1) heap.Put(Jug, Set(P(-.1f, -.14f), u));
            }
        }
        // At the end of the street side: a box with a white cloth, the board, rice with the chopsticks standing in it, and a candle.
        var end = Wake.On(6.1f, 0); heap.Put(Make("box", () => Wood(new(.62f, .52f, 1.5f), .01f, "hinoki", 2)), Set(end + new Vector3(0, .26f, 0), u)); heap.Put(Make("cloth", () => Matter.Dress(Solid.RoundedBox(new(.66f, .012f, 1.56f), .005f, 2).Mesh, Stuff("canvas", .2f, .3f, new(.78f, .77f, .73f, .9f)))), Set(end + new Vector3(0, .526f, 0), u));
        Vector3 Q(float along, float over, float high) => Wake.On(6.1f + along, over) with { Y = end.Y + .532f + high };
        heap.Put(Bowl(1), Set(Q(-.12f, -.25f, 0), u)); if (w.Fact("wake.rice") == "") { heap.Put(Make("rice", () => Matter.Dress(Solid.Sphere(.052f, 20, 12).Mesh, Stuff("lime", 0, 0, new(.86f, .85f, .80f, .8f)))), Matrix4x4.CreateScale(1, .8f, 1) * Matrix4x4.CreateTranslation(Q(-.12f, -.25f, .058f))); foreach (float k in (float[])[-.008f, .008f]) heap.Put(Make("stick", () => Matter.Dress(Solid.Cylinder(.0030f, .20f, 8).Mesh, Stuff("hinoki"))), Matrix4x4.CreateRotationX(k * 3) * Matrix4x4.CreateTranslation(Q(-.12f + k, -.25f, .17f))); }
        heap.Put(Dish, Set(Q(-.05f, -.55f, 0), u)); Flame(canvas, Q(-.02f, -.55f, .05f), 1.1f);
        if (w.Fact("wake.board") == "")
        {
            var stand = Set(Q(.10f, .45f, 0), u); heap.Put(Make("foot", () => Wood(new(.16f, .045f, .34f), .008f, "hinoki", 5)), Matrix4x4.CreateTranslation(0, .022f, 0) * stand); heap.Put(Make("board", () => Wood(new(.028f, .92f, .24f), .010f, "hinoki", 6, true)), Matrix4x4.CreateTranslation(0, .50f, 0) * stand);
            string signs = Written.Person(Wake.Name(w)) is { Length: > 0 } own ? own : "狩人"; for (int i = 0; i < signs.Length; i++) { string sign = signs[i].ToString(); heap.Put(Make("sign" + sign, () => Solid.Text(sign, Assets.Load(typeof(ProjectGame).Assembly).Font("brush"), .17f, .0015f, true).With(new PbrMaterial(new(.012f, .010f, .009f, 1), 0, .75f))), Matrix4x4.CreateRotationY(-MathF.PI / 2) * Matrix4x4.CreateTranslation(-.0150f, signs.Length == 1 ? .56f : .70f - i * .21f, 0) * stand); }
        }
        // Two sandals, because there was nobody to lay down.
        foreach (float k in (float[])[-.055f, .055f]) heap.Put(Make("sandal", () => Matter.Dress(Solid.RoundedBox(new(.24f, .018f, .085f), .0085f, 3).Mesh, Stuff("straw", .6f, .8f))), Set(Q(-.62f, .30f + k, -.522f), u, k));
    }
}
