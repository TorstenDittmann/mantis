using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Great;

/// <summary>In the evening somebody hangs a paper lamp on each of the three tall fans, and puts one beside the tenth mat. By their light one sees where the fans point, and who comes down between them.</summary>
internal static class YardLamps
{
    private static readonly House Lamp = new("yard-lamp", (shell, _, _) =>
    {
        const float r = .135f, h = .19f; Vector3 At(float u, float v) { float a = u * Tau, y = (v * 2 - 1) * h, w = r * Sqrt(Max(.16f, 1 - .78f * Pow(y / h, 2))) + .004f * Abs(Sin(v * 13 * PI)); return new(w * Cos(a), y, w * Sin(a)); }
        shell.Sheet(Looks.LampPaper, At, 32, 66, Vector3.UnitY, (u, v) => new(u * .85f, v * .40f), null, (u, v, n) => { var o = At(u, v) with { Y = 0 }; return Vector3.Dot(n, o) < 0 ? -n : n; });
        foreach (int s in (int[])[-1, 1]) shell.Turned(Looks.Ebony, new(0, s * h - .012f, 0), [new(.050f, 0), new(.062f, .002f), new(.063f, .022f), new(.050f, .024f)], null, 24);
        shell.Tube(Looks.Iron, [new(-.058f, h, 0), new(-.045f, h + .06f, 0), new(0, h + .09f, 0), new(.045f, h + .06f, 0), new(.058f, h, 0)], _ => .003f, null, 6, null, 0, true);
    }, .6f);
    /// <summary>An arm of iron on the pole. The lamp hangs at its end.</summary>
    private static readonly House Arm = new("yard-arm", (m, _, _) => { m.Tube(Looks.Iron, [new(0, .02f, 0), new(.16f, .10f, 0), new(.32f, .09f, 0), new(.34f, .05f, 0), new(.33f, .025f, 0)], _ => .008f, null, 7, null, 0, true); m.Turned(Looks.Iron, new(0, -.02f, 0), [new(.058f, 0), new(.066f, .004f), new(.066f, .056f), new(.058f, .06f)], null, 14); }, .4f);
    /// <summary>A stand of black wood: a foot, two posts, and paper round a small flame.</summary>
    private static readonly House Stand = new("yard-stand", (m, _, _) =>
    {
        m.Box(Looks.Ebony, new(.27f, .022f, .27f), new Vector3(0, .030f, 0), null, .003f); foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) m.Timber(Looks.Ebony, new(x * .098f, .02f, z * .098f), new(x * .098f, .56f, z * .098f), .015f, .015f, Vector3.UnitX, null, .001f);
        foreach (float y in (float[])[.16f, .55f]) foreach (int s in (int[])[-1, 1]) { m.Timber(Looks.Ebony, new(-.10f, y, s * .098f), new(.10f, y, s * .098f), .013f, .013f, Vector3.UnitY, null, .001f); m.Timber(Looks.Ebony, new(s * .098f, y, -.10f), new(s * .098f, y, .10f), .013f, .013f, Vector3.UnitY, null, .001f); }
    }, .5f), Paper = new("yard-paper", (m, _, _) => { for (int k = 0; k < 4; k++) { var (s, c) = SinCos(k * PI / 2); var out_ = new Vector3(s, 0, c); var side = new Vector3(c, 0, -s); m.Sheet(Looks.LampPaper, (u, v) => out_ * .094f + side * ((u - .5f) * .186f) + new Vector3(0, .165f + .38f * v, 0), 6, 10, out_, (u, v) => new(u * .3f, v * .5f)); } }, .4f);

    private static readonly (float X, float Y, float Z, float R)[] Moons = [(-15, 4.4f, 24, 8), (-6, 4.4f, 24, 8), (6, 4.4f, 24, 8), (15, 4.4f, 24, 8), (-22, 4.4f, 17, 8), (-22, 4.4f, 7, 8), (-22, 4.4f, -3, 8), (22, 4.4f, 17, 8), (22, 4.4f, 7, 8), (22, 4.4f, -3, 8), (-15.2f, 8.5f, 7.5f, 9), (-5.5f, LongHall.Ridge + 3, LongHall.M + 1, 9), (5.5f, LongHall.Ridge + 3, LongHall.M + 1, 9)];
    private static readonly Vector3 Beside = new(-.92f, 0, .75f);
    public static bool Lit(float hour) => hour is > 17.8f and < 23.9f;
    public static Vector3 Hangs(int i) { var p = LongYard.Tall[i]; return LongWind.Home.On(p.X + (i == 1 ? -.33f : .33f), 2.02f, p.Z); }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (Vector3.Distance(canvas.Eye, LongWind.Home.At) > 90 || !Lit(w.Hour)) return; float t = canvas.Time, wind = w.Running is Lesson ? 1.6f : .6f; var way = LongWind.Blows(w); var axis = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, way)); var place = LongWind.Home.Place;
        for (int i = 0; i < 3; i++)
        {
            var p = LongYard.Tall[i]; Arm.Draw(canvas, (i == 1 ? Matrix4x4.CreateRotationY(PI) : Matrix4x4.Identity) * Matrix4x4.CreateTranslation(p.X, 2.26f, p.Z) * place); float swing = wind * (.10f + .07f * Sin(t * 2.3f + i * 2) + .04f * Sin(t * 5.1f + i)); var hook = Hangs(i) + new Vector3(0, .28f, 0); var turn = Matrix4x4.CreateFromAxisAngle(axis, swing);
            float flicker = 1 + .05f * Sin(t * 8.3f + i * 3) + .04f * Sin(t * 19.1f + i); Lamp.Draw(canvas, Matrix4x4.CreateTranslation(0, -.28f, 0) * turn * Matrix4x4.CreateTranslation(hook), RenderPass.Color, moves: true, light: 1.1f * flicker, copy: i);
            canvas.Lights.Add(LocalLight.Point(hook + Vector3.Transform(new Vector3(0, -.28f, 0), turn), new Vector3(1, .56f, .24f) * .75f * flicker, 14, false) with { Scatter = .25f, Falloff = 1.3f });
        }
        // When somebody fights on the roof, one after another puts a light beside himself. From up there it is a row of nine.
        bool ridge = w.Fact("wind.fight") == "ridge"; float since = int.TryParse(w.Fact("wind.lights"), out int lit) ? (w.Tick - lit + canvas.Blend) / 60 : 99;
        // A little moon on the tops of the walls and on the ridges, so that one sees the way round.
        if (ridge || w.Running is Lesson) foreach (var (x, y, z, r) in Moons) canvas.Lights.Add(LocalLight.Point(LongWind.Home.On(x, y, z), new Vector3(.46f, .64f, .95f) * (y > 5 ? 2.2f : 3.4f), r, false) with { Scatter = 0, Falloff = 1 });
        // And on the sand while he argues down there: three pale pools, so that one sees where one steps.
        if (!ridge && w.Running is Lesson) for (int k = -1; k < 2; k++) canvas.Lights.Add(LocalLight.Point(LongWind.Home.On(k * 9, 6.5f, 10 + 5 * Abs(k)), new Vector3(.42f, .60f, .98f) * 3.6f, 14, false) with { Scatter = 0, Falloff = 1, Specular = .1f });
        if (ridge) for (int k = 0; k < 9; k++)
        {
            float burns = Mantis.Core.Easing.Smooth((since - .5f - .42f * k) / .5f); int fan = LongWind.Turns(k); var by = (fan < 0 ? LongYard.Mats[k] + new Vector3(.56f, 0, .10f) : LongWind.Stands(k) + new Vector3(fan == 1 ? .05f : -.05f, 0, .62f)) with { Y = 0 };
            var one = Matrix4x4.CreateRotationY(k * .7f) * Matrix4x4.CreateTranslation(by) * place; float own = burns * (1 + .06f * Sin(t * 7.1f + k * 2) + .05f * Sin(t * 16.7f + k)); Stand.Draw(canvas, one); Paper.Draw(canvas, one, RenderPass.Color, light: 1.5f * own);
            if (burns > 0) canvas.Lights.Add(LocalLight.Point(LongWind.Home.On(by.X, .42f, by.Z), new Vector3(1, .55f, .23f) * .55f * own, 4.5f, false) with { Scatter = .15f, Falloff = 1.3f });
        }
        var at = Matrix4x4.CreateTranslation(Beside) * place; Stand.Draw(canvas, at); float small = 1 + .06f * Sin(t * 7.1f) + .05f * Sin(t * 16.7f); Paper.Draw(canvas, at, RenderPass.Color, light: .9f * small); canvas.Lights.Add(LocalLight.Point(LongWind.Home.On(Beside.X, .36f, Beside.Z), new Vector3(1, .55f, .23f) * .62f * small, 8, false) with { Scatter = .1f, Falloff = 1.4f });
    }
}
