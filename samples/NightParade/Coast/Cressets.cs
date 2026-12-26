using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;
using static MantisProject.Exact;

namespace MantisProject.Coast;

/// <summary>Iron baskets on three legs, in which Amagaura burns driftwood from evening to morning, so that whoever is on the water finds home in a night without a moon.</summary>
internal static class Cressets
{
    private const float High = 1.72f;
    /// <summary>Beside the foot of the pier, between the nets, and at the end of the beach.</summary>
    private static readonly Vector3[] At = [.. new[] { Amagaura.On(3.6f, 0, -33.0f), Amagaura.On(-6.5f, 0, -29.5f), Amagaura.On(21.0f, 0, -31.0f) }.Select(p => p with { Y = Ground.Height(p.X, p.Z) })];
    private static readonly House Basket = new("coast-cresset", (m, fine, _) =>
    {
        for (int i = 0; i < 3; i++) { float a = i * Tau / 3 + .3f; var o = new Vector3(Cos(a), 0, Sin(a)); m.Log(Looks.Damp, o * .74f - new Vector3(0, .25f, 0), o * -.16f + new Vector3(0, High + .06f, 0), .050f, .038f, new(0, 0, 0), new(.75f, .66f, .56f), .06f, 7); }
        fine.Lash(Looks.Rope, new(0, High - .16f, 0), Vector3.UnitY, .10f, .016f, 3);
        // Broad straps, wider above than below.
        for (int i = 0; i < 8; i++) { float a = i * Tau / 8; Vector3 P(float r, float y) => new(Cos(a) * r, High + y, Sin(a) * r); m.Tube(Looks.Iron, [P(.05f, .02f), P(.19f, .06f), P(.27f, .22f), P(.31f, .44f)], _ => .015f, new(.7f), 4); }
        foreach (var (r, y) in ((float, float)[])[(.27f, .22f), (.31f, .43f)]) m.Tube(Looks.Iron, [.. Enumerable.Range(0, 17).Select(i => new Vector3(r * Cos(i * Tau / 16), High + y, r * Sin(i * Tau / 16)))], _ => .018f, new(.7f), 4);
        for (int i = 0; i < 6; i++) { float a = i * 2.4f; var o = new Vector3(Cos(a), 0, Sin(a)); m.Log(Looks.Smoked, o * .20f + new Vector3(0, High + .10f, 0), o * -.17f + new Vector3(0, High + .40f + .10f * Maker.Dice(i, 4801), 0), .045f, .035f, default, new(.35f, .28f, .24f), .1f, 6); }
        // What will burn next lies below.
        for (int i = 0; i < 7; i++) { float a = i * .9f, y = .06f + .10f * (i / 3); m.Log(Looks.Damp, new(-.42f + .06f * i, y, .55f - .05f * i), new(.34f + .04f * i, y + .03f, .72f - .11f * (i % 3)), .055f, .040f, new(0, .02f, 0), new Vector3(1.1f, 1.02f, .92f) * (.8f + .3f * Maker.Dice(i, 4802)), .08f, 7); }
    }, 1.5f) { Plain = 14 };
    private static readonly ParticleEmitter[]?[] Fires = new ParticleEmitter[]?[At.Length];

    public static void Solids(Plan plan) { foreach (var p in At) plan.Post(p - new Vector3(0, .2f, 0), .34f, High + .5f); }
    public static IEnumerable<Action> Parts() { yield return () => { while (Basket.Ahead()) { } }; }

    public static void Draw(Canvas canvas, float hour)
    {
        // Lit when the light goes, and burnt down when the boats come back.
        float burns = Easing(17.4f, 18.4f, hour < 12 ? hour + 24 : hour) * (1 - Easing(29.2f, 30.4f, hour < 12 ? hour + 24 : hour)), t = canvas.Time;
        for (int i = 0; i < At.Length; i++)
        {
            float far = Vector3.Distance(canvas.Eye, At[i]); if (far > 260) continue; Basket.Draw(canvas, Matrix4x4.CreateRotationY(i * 1.7f) * Matrix4x4.CreateTranslation(At[i]), copy: i); if (burns <= .02f) continue;
            var fire = At[i] + new Vector3(0, High + .26f, 0); if (canvas.Sees(fire, 2, 260)) foreach (var one in Fires[i] ??= [new(EffectLibrary.Flames(.46f), 4810 + (uint)i, fire, 0), new(EffectLibrary.Embers(.30f), 4820 + (uint)i, fire, 0)]) { one.Advance(t); one.Draw(canvas.Scene); }
            float flicker = 1 + .09f * Sin(t * 8.1f + i * 2) + .07f * Sin(t * 19.7f + i); canvas.Lights.Add(LocalLight.Point(fire + new Vector3(.03f * Sin(t * 6), .85f, .03f * Cos(t * 5)), new Vector3(1, .46f, .16f) * 1.05f * burns * flicker, 19, far < 22) with { Scatter = .22f, Falloff = 1.25f });
        }
    }
    private static float Easing(float a, float b, float x) => Mantis.Core.Easing.Smooth(Math.Clamp((x - a) / (b - a), 0, 1));
}
