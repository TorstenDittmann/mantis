using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Pass;

/// <summary>
/// The fire of that evening. The winter has stopped it with everything else: baskets beside the gate and the steps, a torch that somebody threw, and a flight of burning arrows over the court. None of them flickers, and none is warm.
/// Against them stands what comes through the seam of the great door, which is cold. When the castle thaws they burn down in one breath, and only the baskets are left.
/// </summary>
internal static partial class Castle
{
    private static readonly Look Stopped = new("washi", new Wear(0, 0) { Both = true, Uneven = .2f, Glow = .95f, Tint = new(1, .92f, .80f, .2f) }), Alight = new("washi", new Wear(.1f, 0) { Uneven = .3f, Both = true, Glow = .85f, Tint = new(1, .72f, .40f, .4f) });
    /// <summary>Beside the steps, inside the gate, and before the dam where the road arrives. The last ones stand on the land and are told their height by it.</summary>
    private static readonly Vector2[] Baskets = [new(-.6f, 3.6f), new(8.6f, 3.4f), new(-26.6f, 11.4f), new(-26.9f, 21.6f), new(-8.6f, 30.2f), new(20.6f, 11.6f), new(-52.4f, 11.2f), new(-52.0f, 21.4f)];
    private static Vector3 Foot(int k) => k < 6 ? At(Baskets[k].X, Court, Baskets[k].Y) : Ground.On(At(Baskets[k].X, 0, Baskets[k].Y));
    private static readonly Vector3 Thrown = new(-6.4f, Court + 3.5f, 11.2f), ThrownWay = Vector3.Normalize(new(.80f, .22f, -.62f));

    /// <summary>A flame that stands still: tongues that lean the way it was blown, yellow at the root and dark orange where they end, with a bead of ice at the longest tips.</summary>
    private static void Still(Maker m, Vector3 root, Vector3 way, float long_, float wide, int tongues, int seed)
    {
        var side = Vector3.Normalize(Vector3.Cross(way, Abs(way.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var over = Vector3.Cross(side, way);
        for (int i = 0; i < tongues; i++)
        {
            float a = i * 2.4f + seed, off = i == 0 ? 0 : wide * .55f, l = long_ * (i == 0 ? 1 : .45f + .40f * Dice(seed * 11 + i, 80)), r = wide * (i == 0 ? .62f : .40f), bend = (Dice(seed * 11 + i, 81) - .5f) * .8f * l; var from = root + side * (Cos(a) * off) + over * (Sin(a) * off);
            Vector3 Way(float v) => from + way * (l * v) + side * (bend * v * v + .10f * l * Sin(v * 6 + i)) + over * (.07f * l * Sin(v * 5 + a));
            m.Sheet(Stopped, (u, v) => { float b = u * Tau, q = r * Pow(Sin(PI * Pow(v * .97f + .015f, .55f)), .8f) * (1 - .35f * v); return Way(v) + side * (Cos(b) * q) + over * (Sin(b) * q); }, 6, 6, over, (u, v) => new(u, v), (_, v) => new(v < .40f ? Vector3.Lerp(new(.95f, .56f, .12f), new(.86f, .27f, .035f), v / .40f) : Vector3.Lerp(new(.86f, .27f, .035f), new(.50f, .10f, .018f), (v - .40f) / .60f), 1), (u, v, n) => { var o = side * Cos(u * Tau) + over * Sin(u * Tau); return Vector3.Dot(n, o) < 0 ? -n : n; });
        }
    }

    private static readonly House Basket = new("pass-castle-basket", (m, _, _) =>
    {
        for (int k = 0; k < 3; k++) { float a = k * Tau / 3 + .3f; m.Tube(Rust, [new(Sin(a) * .62f, -.05f, Cos(a) * .62f), new(Sin(a) * .10f, 1.05f, Cos(a) * .10f), new(-Sin(a) * .34f, 1.62f, -Cos(a) * .34f)], _ => .034f, null, 5); }
        foreach (var (y, r) in ((float, float)[])[(1.20f, .22f), (1.42f, .34f), (1.64f, .42f)]) m.Tube(Rust, [.. Enumerable.Range(0, 13).Select(i => new Vector3(r * Sin(i * Tau / 12), y, r * Cos(i * Tau / 12)))], _ => .026f, null, 5);
        for (int k = 0; k < 9; k++) { float a = k * Tau / 9; m.Tube(Rust, [new(Sin(a) * .15f, 1.10f, Cos(a) * .15f), new(Sin(a) * .36f, 1.42f, Cos(a) * .36f), new(Sin(a) * .47f, 1.76f, Cos(a) * .47f)], _ => .017f, null, 4); }
        for (int k = 0; k < 5; k++) { float a = k * 1.3f; m.Log(Looks.Smoked, new(Sin(a) * .30f, 1.32f + .06f * k, Cos(a) * .30f), new(-Sin(a) * .28f, 1.50f + .05f * k, -Cos(a) * .28f), .06f, .05f, default, new(.55f), .05f, 7); }
    }, 1.8f) { Casts = 0b0001 };
    private static readonly House Fire_ = new("pass-castle-stillfire", (m, _, _) => Still(m, new(0, 1.42f, 0), Vector3.Normalize(new(.16f, 1, -.08f)), 1.55f, .40f, 5, 3), 2.5f) { Throws = false };
    /// <summary>What hangs from it. The winter came over the fire and ran down.</summary>
    private static readonly House Over = new("pass-castle-stillice", (m, _, _) =>
    {
        for (int k = 0; k < 9; k++) { float a = k * Tau / 9 + .2f, l = .25f + .75f * Dice(k, 82), r = .43f; m.Tube(Snow.Ice, [new(Sin(a) * r, 1.72f, Cos(a) * r), new(Sin(a) * r * 1.05f, 1.62f - l * .5f, Cos(a) * r * 1.05f), new(Sin(a) * r, 1.62f - l, Cos(a) * r)], t => .075f * (1 - .92f * t), new(.6f, 0, 0), 5); }
        m.Sheet(Snow.Ice, (u, v) => { float a = u * Tau, r = .85f * v * (1 + .22f * Sin(a * 3) + .12f * Sin(a * 5 + 1)); return new(Sin(a) * r, .26f * (1 - v * v) - .03f, Cos(a) * r); }, 14, 4, Vector3.UnitY, (u, v) => new(u * 4, v), (_, _) => new(.5f, 0, 1, 1));
    }, 1.8f) { Throws = false };

    /// <summary>Burning arrows, from the road and from the men at the gate to the roofs of the keep. Each hangs a little further on its way than the one before. The last three have arrived.</summary>
    private static readonly House Flight = new("pass-castle-flight", (m, _, _) =>
    {
        for (int i = 0; i < 17; i++)
        {
            bool far = i < 6; float t = far ? .20f + .055f * i : i < 14 ? .22f + .078f * (i - 6) + .04f * Dice(i, 83) : 1; var from = far ? new Vector3(-66 + 8 * Dice(i, 84), 1.5f, 12 + 26 * Dice(i, 85)) : new(-27 + 3 * Dice(i, 84), Court + 2, 12 + 12 * Dice(i, 85)); var to = i switch { 14 => new Vector3(-6.2f, Court + 7.4f, .25f), 15 => new(-1.6f, Court + 5.6f, .20f), 16 => new(12.4f, Court + 6.3f, .22f), _ => new(-8 + 22 * Dice(i, 86), Court + 9 + 3 * Dice(i, 87), .5f) }; float high = (far ? 12 : 5) + 3 * Dice(i, 88);
            Vector3 P(float q) => Vector3.Lerp(from, to, q) + new Vector3(0, high * 4 * q * (1 - q), 0); var at = P(t); var way = Vector3.Normalize(P(t) - P(t - .02f)); if (i >= 14) way = Vector3.Normalize(way with { Z = -Max(.8f, Abs(way.Z)) }); var tail = at - way * 1.15f;
            m.Tube(Looks.Bamboo, [tail, at], _ => .022f, new(.7f), 5); foreach (int s in (int[])[0, 1]) { var o = Vector3.Normalize(Vector3.Cross(way, s == 0 ? Vector3.UnitY : new(.7f, .5f, .5f))) * .09f; m.Flat(Looks.Sheet, tail - o, 2 * o, way * .26f, Vector3.UnitY, new(.9f)); }
            // It lags behind the point, as it does in flight.
            Still(m, at - way * .10f, Vector3.Normalize(-way + new Vector3(0, i < 14 ? .35f : 1.6f, 0)), far ? 1.9f : 1.35f, far ? .24f : .19f, 3, 20 + i);
        }
    }, 46) { Throws = false };
    private static readonly House Torch = new("pass-castle-thrown", (m, _, _) => { m.Log(Beam, -ThrownWay * .62f, ThrownWay * .10f, .035f, .045f, default, new(.8f), .03f, 7); m.Lash(Looks.Rope, ThrownWay * .02f, ThrownWay, .06f, .02f, 4); Still(m, ThrownWay * .08f, Vector3.Normalize(-ThrownWay * .8f + new Vector3(0, .75f, 0)), 1.35f, .24f, 4, 41); }, 1.6f) { Throws = false };

    /// <summary>The panes behind which somebody has left the lamp burning: two in the highest storey, which look to the road and to the court. On the side K of a storey and X along it.</summary>
    private static bool Lamp(int seed) => seed is 140 + 7 * 3 + 0 or 140 + 7 * 3 + 1 or 140 + 1;

    private static void DrawFires(Canvas canvas, ProjectGame w, bool thawed, Matrix4x4 here)
    {
        float night = 1 - Smooth(5.6f, 7.2f, w.Hour) * (1 - Smooth(17.0f, 18.6f, w.Hour)), strong = .35f + .65f * night; var warm = new Vector3(1, .50f, .17f);
        for (int k = 0; k < Baskets.Length; k++)
        {
            var at = Foot(k); var set = Matrix4x4.CreateRotationY(k * 1.9f) * Matrix4x4.CreateTranslation(at); if (!canvas.Sees(at, 3, 190)) continue; Basket.Draw(canvas, set, copy: k); if (thawed) continue; Fire_.Draw(canvas, set, RenderPass.Color, copy: k); Over.Draw(canvas, set, RenderPass.Color, copy: k);
            canvas.Lights.Add(LocalLight.Point(at + new Vector3(0, 2.5f, 0), warm * 6.5f * strong, 19, false) with { Scatter = .25f });
        }
        if (thawed) return; Flight.Draw(canvas, here, RenderPass.Color); Torch.Draw(canvas, Matrix4x4.CreateTranslation(Thrown) * here, RenderPass.Color); canvas.Lights.Add(LocalLight.Point(Middle + Thrown + new Vector3(0, .5f, 0), warm * 7 * strong, 17, Vector3.Distance(canvas.Eye, Middle + Thrown) < 26) with { Scatter = .25f });
        canvas.Lights.Add(LocalLight.Point(At(-4.2f, Court + 4.4f, 3.4f), warm * 3 * strong, 13, false)); if (!Open(w)) canvas.Lights.Add(LocalLight.Point(At(KeepAt.X, Court + Rise + 1.5f, 1.5f), new Vector3(.22f, .72f, .86f) * 5 * strong, 13, false) with { Scatter = .5f });
    }

    private static IEnumerable<Handle> Fires(ProjectGame w)
    {
        if (Is(w, "flame")) yield break; for (int k = 0; k < Baskets.Length; k++) { var at = Foot(k) + new Vector3(0, 1.7f, 0); if (Vector3.Distance(w.Hunter.Eyes, at) < 3) yield return new("castle.flame", at, "Hold your hands over the fire", g => { g.Facts["castle.flame"] = "1"; g.Cue("ice-crack", at, .35f); g.Tell("The flame does not move. It is as cold as the iron.", 240); }) { Reach = 2.6f }; }
    }
}
