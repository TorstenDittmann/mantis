using System.Numerics;
using Mantis.Game;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Yokai.Clay;

namespace MantisProject.Yokai;

/// <summary>The materials and the meshes of the kappa, made once and shared.</summary>
internal static class KappaLook
{
    private static readonly Assets Files = Assets.Load(typeof(ProjectGame).Assembly);
    public static ShaderMaterial Hide => field ??= Files.Surface("yokai_kappa").CreateMaterial(new PbrMaterial(Vector4.One, 0, .4f) { Scatter = new(.3f, .2f, .1f), ScatterDepth = .007f, Translucency = new(.3f), TranslucencyDepth = .02f }, new MaterialState { Blend = MaterialBlend.Opaque });
    private static ShaderMaterial Pool => field ??= Files.Surface("yokai_kappawater").CreateMaterial(new PbrMaterial(Vector4.One, 0, .04f), new MaterialState { Blend = MaterialBlend.Opaque });
    private static readonly PbrMaterial Wet = new(new(.30f, .29f, .24f, 1), 0, .33f) { Hair = new HairShading(Depth: .007f, Backlight: .15f) };

    /// <summary>For a face at arm's length, for a fight, and for the other bank.</summary>
    public static SkinnedModel Near => field ??= Baked("near");
    public static SkinnedModel Middle => field ??= Baked("middle");
    public static SkinnedModel Far => field ??= Baked("far");

    // Art/yokai/bake.cs has cast the body, which takes seconds. A point of the hide remembers where it was in the resting body, a point of the eye where it is on the ball.
    private static SkinnedModel Baked(string name)
    {
        using var file = Assets.Open(typeof(KappaLook).Assembly, $"Yokai/kappa-{name}.cast") ?? throw new InvalidDataException($"kappa-{name} is missing under Assets/Yokai. Run Art/recipes.cs."); var part = Great.Cast.Load(file)[0];
        Vertex[] v = [.. part.Vertices.Select(p => p with { Color = Abs(p.Color.W - KappaBody.Ball) < .01f ? p.Color with { W = KappaBody.Ball } : new(p.Position, p.Color.W) })];
        return new([Flesh.Part("body", Hide, KappaBody.Bind, new(v, part.Indices), part.Joints, part.Weights)], KappaBody.Rest, []);
    }

    /// <summary>The water: a disc a little wider than the dish, so that the bone hides its edge.</summary>
    public static Mesh Water => field ??= Disc();
    private static ShaderMaterial Clear => field ??= Files.Surface("yokai_stream").CreateMaterial(new PbrMaterial(Vector4.One, 0, .04f), new MaterialState { Blend = MaterialBlend.Mix });
    /// <summary>Wet ground, one metre from side to side.</summary>
    public static Mesh Patch => field ??= new([.. ((Vector2[])[new(0, 0), new(1, 0), new(1, 1), new(0, 1)]).Select(q => new Vertex(new(q.X * 2 - 1, 0, q.Y * 2 - 1), Vector3.UnitY, Vector4.One, q))], [0, 2, 1, 0, 3, 2]) { Shading = Clear };
    public const int Rings = 72; public const float Gap = .02f;
    /// <summary>Falling water: a hose of rings that each follow a bone. And a single drop.</summary>
    public static SkinnedModel Stream => field ??= Hose();
    public static Mesh Bead => field ??= Turned(10, 8, (u, v) => { var (a, b) = SinCos(u * Tau); var (h, w) = SinCos((v - .5f) * PI); return new(b * w, h, a * w); }, p => p);
    private static SkinnedModel Hose()
    {
        var flesh = new Flesh(); flesh.Sheet(14, (Rings - 1) * 2, (u, v) => { var (a, b) = SinCos(u * Tau); return new(b, v * (Rings - 1) * Gap, a); }, (_, v) => { float t = v * (Rings - 1); int k = Math.Min(Rings - 2, (int)t); float s = t - k; s = s * s * (3 - 2 * s); return new(k, 1 - s, k + 1, s); }, (_, _, _) => Vector4.One, (u, v) => new(u, v), true);
        (Vector3 At, Quaternion Turn)[] bind = [.. Enumerable.Range(0, Rings).Select(i => (new Vector3(0, i * Gap, 0), Quaternion.Identity))];
        return new([flesh.Part("water", Clear, bind)], [.. bind.Select((b, i) => new Mantis.Rendering.Bone($"w{i}", -1, b.At, b.Turn, Vector3.One))], []);
    }
    private static Mesh Turned(int sides, int rows, Func<float, float, Vector3> at, Func<Vector3, Vector3> normal)
    {
        var v = new List<Vertex>(); var f = new List<uint>(); for (int r = 0; r <= rows; r++) for (int s = 0; s <= sides; s++) { var p = at(s / (float)sides, r / (float)rows); v.Add(new(p, Vector3.Normalize(normal(p) + new Vector3(1e-6f, 0, 0)), Vector4.One, new(s / (float)sides, r / (float)rows))); }
        for (int r = 0; r < rows; r++) for (int s = 0; s < sides; s++) { uint a = (uint)(r * (sides + 1) + s), b = a + 1, c = a + (uint)sides + 1, d = c + 1; f.AddRange([a, c, b, b, c, d]); } return new([.. v], [.. f]) { Shading = Clear };
    }
    private static Mesh Disc()
    {
        const int rings = 14, sides = 48; var v = new List<Vertex> { new(default, Vector3.UnitY, Vector4.One, default) }; var f = new List<uint>();
        for (int r = 1; r <= rings; r++) for (int s = 0; s < sides; s++) { var (a, b) = SinCos(s * Tau / sides); float k = r / (float)rings; v.Add(new(new(b * k, 0, a * k), Vector3.UnitY, Vector4.One, new(b * k, a * k))); }
        for (int s = 0; s < sides; s++) { uint a = (uint)(1 + s), b = (uint)(1 + (s + 1) % sides); f.AddRange([0, b, a]); for (int r = 1; r < rings; r++) { uint c = a + (uint)(r * sides), d = b + (uint)(r * sides), e = c - sides, g = d - sides; f.AddRange([e, g, d, e, d, c]); } }
        return new([.. v], [.. f]) { Shading = Pool };
    }

    // ---- The hair: a wreath around the dish, wet and in strings, as a monk would wear it who has drowned

    public static readonly HairStrand[] Wreath = Comb(3400);
    public static readonly HairDesign Style = new(HairStrands.Guides(Wreath, 84, 9));
    private static readonly HairMesh?[] _hair = new HairMesh?[3];
    /// <summary>A head of hair for one more kappa. All share the strands.</summary>
    /// <param name="level">0 at arm's length, 1 in a fight, 2 across the pond. The fewer strands there are, the wider each one is.</param>
    public static HairMesh Hair(int level) => (_hair[level] ??= new(Style, Wreath, Wet, level switch { 0 => .20f, 1 => .08f, _ => .035f }, level == 2 ? 3 : 4)).Copy();
    /// <summary>What the hair lies on, in the space of the skull.</summary>
    private static float Scalp(Vector3 p) => Math.Min(Egg(p - (new Vector3(0, .912f, -.088f) - KappaBody.Head), new(.115f, .081f, .111f)), Math.Min(Egg(p - (new Vector3(0, .815f, -.10f) - KappaBody.Head), new(.082f, .06f, .085f)), Vector3.Distance(p with { X = Abs(p.X) }, KappaBody.EyeAt - KappaBody.Head) - .039f));

    private static HairStrand[] Comb(int count)
    {
        var all = new List<HairStrand>(count); float dish = KappaBody.DishWide - .008f; var at = KappaBody.Dish - KappaBody.Head;
        for (int i = 0; i < count; i++)
        {
            float Dice(int n) => Noise.Dice(i, n, 77); float around = Dice(1) * Tau - PI; int lock_ = (int)Floor((around + PI) / Tau * 34); float middle = (lock_ + .5f) / 34 * Tau - PI, one = Noise.Dice(lock_, 2, 78), two = Noise.Dice(lock_, 3, 78);
            // 0 looks ahead, and there the hair is short and thin, so that one sees the face.
            float front = Smooth(1.45f, .75f, Abs(around)); if (one < front * .80f || Dice(2) < front * .35f) continue; float out_ = dish + Dice(3) * .020f; var (s, c) = SinCos(around); var (ms, mc) = SinCos(middle);
            float length = float.Lerp(.115f + .115f * two, .075f + .040f * two, front) * (.75f + .4f * Dice(4)) * (Dice(5) > .93f ? .5f : 1); const int points = 9; var line = new Vector3[points]; var p = at + new Vector3(s * out_, -.022f - Dice(3) * .010f, -c * out_); var way = Vector3.Normalize(new Vector3(s, .10f, -c)); float step = length / (points - 1); line[0] = p - way * .004f;
            var pull = new Vector3(ms * (dish + .012f), 0, -mc * (dish + .012f)) + at; float curl = (one - .5f) * .9f + (Dice(6) - .5f) * .22f;
            for (int k = 1; k < points; k++)
            {
                float t = k / (float)(points - 1); way = Vector3.Normalize(way * (k < 3 ? .75f : .55f) + new Vector3(c * (curl + .35f * Sin(t * 5 + one * 9)), -.80f, s * (curl + .35f * Sin(t * 5 + one * 9))) * (k < 2 ? .8f : 1)); p += way * step;
                // The strings of a lock run together toward the tip.
                var side = new Vector3(c, 0, s); float off = Vector3.Dot(p - pull, side); p -= side * off * (.36f + .60f * t) * (Dice(7) > .10f ? 1 : .12f);
                for (int g = 0; g < 2; g++) { float d = Scalp(p) - .0025f - Dice(8) * .007f; if (d < 0) { const float e = .002f; var n = new Vector3(Scalp(p + new Vector3(e, 0, 0)) - Scalp(p - new Vector3(e, 0, 0)), Scalp(p + new Vector3(0, e, 0)) - Scalp(p - new Vector3(0, e, 0)), Scalp(p + new Vector3(0, 0, e)) - Scalp(p - new Vector3(0, 0, e))); if (n.LengthSquared() > 1e-12f) p -= Vector3.Normalize(n) * d; } }
                line[k] = p;
            }
            // The head is larger than its clay.
            for (int k = 0; k < points; k++) line[k] *= KappaShape.HeadLarge;
            all.Add(new(line, .0016f) { Root = new Vector3(.010f, .010f, .016f), Tip = new Vector3(.035f, .034f, .045f) * (.6f + Dice(9)) });
        }
        return [.. all];
    }
}
