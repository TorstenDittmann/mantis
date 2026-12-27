using System.Numerics;
using Mantis.Rendering;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.Homes;

/// <summary>
/// What one sees of a place long before one is there. South of Momiji the smoke of the charcoal burner stands over the trees by day, and by night the monks have a fire basket at the edge of their rock, so that whoever is still
/// on the road knows where the mountain is. Nobody says so. The third thing is the bell between them, which one hears, see <see cref="LoneBell"/>.
/// </summary>
internal static class Beacons
{
    private static readonly Lazy<Vector3> Kiln = new(() => Great.Charcoal.Fire); private static readonly Lazy<Vector3> Basket = new(() => Ground.On(new(-484, 0, -156)));
    public static Vector3 First => Kiln.Value;
    private static ParticleEmitter[]? _smoke, _flame;
    private static readonly Lazy<House> Iron = new(() => new("beacon-basket", (m, _, _) =>
    {
        // Three legs of iron, and a basket of bars in which pine roots burn.
        var iron = new Look("castiron", new Wear(.6f, .5f) { Tint = new(.40f, .30f, .24f, .8f) }); for (int i = 0; i < 3; i++) { var (s, c) = SinCos(i * Tau / 3); m.Log(iron, new(s * .55f, -.2f, c * .55f), new(s * .10f, 1.75f, c * .10f), .022f, .018f, default, null, .0f, 8); }
        for (int i = 0; i < 9; i++) { var (s, c) = SinCos(i * Tau / 9); m.Log(iron, new(s * .10f, 1.62f, c * .10f), new(s * .34f, 2.12f, c * .34f), .010f, .010f, default, null, 0, 6); } foreach (var (y, r) in ((float, float)[])[(1.80f, .19f), (2.10f, .335f)]) for (int i = 0; i < 12; i++) { var (s, c) = SinCos(i * Tau / 12); var (t, d) = SinCos((i + 1) * Tau / 12); m.Log(iron, new(s * r, y, c * r), new(t * r, y, d * r), .011f, .011f, default, null, 0, 6); }
        for (int i = 0; i < 5; i++) { var (s, c) = SinCos(i * 1.3f); m.Log(Looks.Cedar, new(-s * .17f, 1.86f + i * .035f, -c * .17f), new(s * .19f, 1.94f + i * .045f, c * .19f), .032f, .026f, default, null, .01f, 7); }
    }, 1));

    private static readonly ParticleEffect Column = EffectLibrary.Smoke(3, .24f).Layers[0].Effect with { Capacity = 448, Rate = 6, Lifetime = new(56, 70), ShapeSize = new(.5f), Spread = .06f, Speed = new(4, 4.6f), Gravity = new(0, .13f, 0), Drag = .05f, Size = new(6, 8), SizeCurve = new(.5f, 1.4f, 2.5f, 3.8f), Opacity = new(.3f, .95f, .8f, 0) };
    public static void Solids(Plan plan) => plan.Post(Basket.Value, .5f, 1.9f);
    public static IEnumerable<Action> Parts() { yield return () => { while (Iron.Value.Ahead()) { } }; }
    public static bool Stands(Vector3 p, float round) => Exact.Far(p, Basket.Value) < .6f + round;
    /// <summary>The monks keep the slope below the fire free of trees, or nobody would see it from the town.</summary>
    public static bool Open(Vector3 p)
    {
        var o = p - Basket.Value; var d = Exact.Unit(Exact.Flat(new Vector3(-365, 0, -262) - Basket.Value)); float s = o.X * d.X + o.Z * d.Z, a = Abs(o.X * d.Z - o.Z * d.X); return s is > -2.5f and < 44 && a < 2.5f + Max(s, 0) * .22f;
    }
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        var kiln = Kiln.Value; float far = Vector3.Distance(canvas.Eye, kiln), t = canvas.Time; bool dark = w.Hour is > 18.6f or < 5;
        if (!dark && far is > 45 and < 900 && canvas.Sees(kiln + new Vector3(0, 40, 0), 40, 900))
        {
            // Somebody burns coal there for days: a grey column over the trees, which leans with the wind further up. It has stood there all the time, so it begins long before one sees it.
            _smoke ??= [new(Column, 71, kiln + new Vector3(0, 7, 0), t - 90) { Wind = new(1.5f, 0, .5f) }];
            foreach (var one in _smoke) { one.Advance(t); one.Draw(canvas.Scene); }
        }
        var fire = Basket.Value; far = Vector3.Distance(canvas.Eye, fire); if (far > 1100 || !canvas.Sees(fire + new Vector3(0, 2, 0), 5, 1100)) return; if (far < 160) Iron.Value.Draw(canvas, Matrix4x4.CreateTranslation(fire)); if (!dark) return;
        var head = fire + new Vector3(0, 2.05f, 0); float wide = Math.Clamp((far - 50) / 100, 0, 1); _flame ??= [new(EffectLibrary.Flames(.5f), 73, head, 0), new(EffectLibrary.Flames(3.2f), 74, head, 0)]; var burns = _flame[far < 130 ? 0 : 1]; burns.Advance(t); burns.Draw(canvas.Scene);
        // From afar one does not see the flame, one sees the rock and the maples that it lights.
        canvas.Lights.Add(LocalLight.Point(head + new Vector3(0, .35f, 0), new Vector3(1, .46f, .15f) * ((2.6f + .3f * Sin(t * 11) + .2f * Sin(t * 27)) * (1 + 13 * wide)), 18 + 34 * wide) with { Scatter = .8f + 1.4f * wide });
    }
    /// <summary>beacons:smoke from the road south of Momiji, beacons:fire from the road to the monastery.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        bool smoke = words.Length < 2 || words[1] == "smoke"; var from = smoke ? Hounds.Roadside.On(3, 60) : words[1] == "near" ? Basket.Value + new Vector3(-3, 0, 2) : Hounds.Roadside.On(1, 20); from = Ground.On(from); var d = (smoke ? Kiln.Value : Basket.Value) - from; return (from, Math.Atan2(-d.X, -d.Z));
    }
}
