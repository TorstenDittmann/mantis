using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// How a slave of the Old Ones looks on the walls of the city while its story goes on, in five stages that flow into each other: 0 a tidy heap that obeys, 1 it leans
/// toward what it is shown, 2 it has two arms that nobody told it to make, and an eye, 3 it stands up, and its arms are no longer pairs, 4 what comes through the tunnel
/// in chapter 13, drawn with the lines of the carvers. It is a picture and no rule: a history moves its slaves as before and calls <see cref="Draw"/> for the outline.
/// </summary>
internal static class Growth
{
    /// <summary>Half width, height, skirt and lean of the heap, each as a share of the size that the history gives it.</summary>
    private static readonly (float Wide, float Tall, float Skirt, float Lean)[] Heaps = [(1.00f, .74f, .00f, 0), (.88f, 1.02f, .20f, .42f), (.98f, 1.06f, .42f, .16f), (.86f, 1.62f, .60f, .36f), (1.45f, 1.42f, 1.10f, .50f)];
    // An arm: the stage at which it comes, where round the heap it begins and how high up, how far it reaches out and to what height, how far it bends aside, and how thick it is at the root.
    private static readonly (float From, float Round, float Up, float Far, float High, float Bend, float Thick)[] Arms =
    [
        (1.1f, 1.15f, .52f, 1.05f, .95f, -.45f, .19f), (1.3f, -1.15f, .52f, 1.05f, .85f, .45f, .19f),
        (2.2f, .15f, .74f, .80f, 1.60f, .35f, .16f), (2.5f, -1.60f, .40f, .95f, .06f, .40f, .14f), (2.8f, 1.70f, .58f, .75f, 1.05f, -.45f, .12f),
        (3.1f, -.30f, .30f, 1.35f, .05f, .30f, .20f), (3.2f, .90f, .26f, 1.25f, .04f, -.35f, .18f), (3.4f, -1.10f, .70f, 1.05f, 1.60f, .50f, .13f), (3.5f, .45f, .86f, .70f, 1.90f, -.40f, .11f), (3.7f, -2.50f, .34f, .90f, .30f, .20f, .12f)
    ];
    // An eye: the stage at which it opens, where round the heap and how high, and how wide it is. The last ones crowd as they do on the front in the tunnel: three great ones, and small ones between.
    private static readonly (float From, float Round, float Up, float Wide)[] Eyes =
    [
        (1.5f, .12f, .60f, .190f), (2.4f, -.62f, .40f, .105f), (2.7f, .70f, .72f, .085f), (2.9f, -.25f, .82f, .070f), (3.2f, .34f, .30f, .190f), (3.4f, -.48f, .62f, .165f),
        (3.5f, .52f, .52f, .060f), (3.6f, -.05f, .42f, .070f), (3.65f, -.85f, .56f, .055f), (3.7f, .92f, .44f, .075f), (3.75f, .22f, .78f, .055f), (3.8f, -.20f, .24f, .060f), (3.85f, -1.15f, .34f, .070f), (3.9f, .02f, .92f, .050f)
    ];
    private static float Soft(float a, float b, float t) { t = Math.Clamp((t - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }

    /// <summary>How wide and how high the heap of a stage is for one metre of <c>wide</c> and <c>tall</c>. A history that knows the size of the body itself divides by it.</summary>
    public static (float Wide, float Tall) Size(float stage) { stage = Math.Clamp(stage, 0, 4); int low = Math.Min(3, (int)stage); return (float.Lerp(Heaps[low].Wide, Heaps[low + 1].Wide, stage - low), float.Lerp(Heaps[low].Tall, Heaps[low + 1].Tall, stage - low)); }
    /// <summary>How fast a slave of this stage lives. A history whose slaves grow adds up their time itself, and divides it by this.</summary>
    public static float Pace(float stage) => .35f + .4f * Math.Clamp(stage, 0, 4);

    /// <summary>Adds one slave to the flesh of a picture.</summary>
    /// <param name="stage">From 0 to 4, see above. Anything between is on its way from one to the next.</param>
    /// <param name="yaw">Where it looks, as a <see cref="Being"/> does.</param>
    /// <param name="wide">Its half width when it obeys, in metres, and <paramref name="tall"/> its height then.</param>
    /// <param name="look">What its eyes look at.</param>
    /// <param name="eyes">Whether it opens eyes of its own. A history whose player aims at eyes draws them itself.</param>
    /// <param name="block">How far it has made itself a block with edges, as long as it obeys.</param>
    public static void Draw(Living.Flesh flesh, float stage, Vector3 at, float yaw, float wide, float tall, float time, float number, Vector3 look, bool eyes = true, float block = 0)
    {
        stage = Math.Clamp(stage, 0, 4); int low = Math.Min(3, (int)stage); float t = stage - low; var (a, b) = (Heaps[low], Heaps[low + 1]); float w = wide * float.Lerp(a.Wide, b.Wide, t), h = tall * float.Lerp(a.Tall, b.Tall, t), skirt = float.Lerp(a.Skirt, b.Skirt, t), lean = float.Lerp(a.Lean, b.Lean, t);
        var (sin, cos) = MathF.SinCos(yaw); Vector3 ahead = new(sin, 0, -cos), side = new(cos, 0, sin), up = Vector3.UnitY; float live = time * Pace(stage), wild = Soft(1, 4, stage);
        // The shader leans a heap to its own right, so it is turned by a quarter to lean ahead.
        flesh.Stage = stage; flesh.Add(at, yaw - MathF.PI / 2, w, h, skirt, lean, live, number, stage < 1 ? block : 0); Vector3 Out(float round) { var (s, c) = MathF.SinCos(round); return ahead * c + side * s; }
        // A point of the skin, and which way it looks there.
        (Vector3 At, Vector3 Way) Skin(float round, float high) { var out_ = Out(round); float bow = MathF.Sqrt(MathF.Max(0, 1 - high * high)); return (at + out_ * (w * .92f * MathF.Pow(bow, .72f)) + up * (h * high * .95f) + ahead * (lean * h * high * .3f), Vector3.Normalize(out_ * (.25f + bow) + up * high * .8f)); }
        for (int i = 0; i < Arms.Length; i++)
        {
            var arm = Arms[i]; float grown = Soft(arm.From, arm.From + .6f, stage); if (grown < .03f) continue; float wave = MathF.Sin(live * .9f + i * 2.3f) * (.10f + .14f * wild); var (root, way) = Skin(arm.Round, arm.Up); var out_ = Out(arm.Round); var across = Vector3.Cross(up, out_); root -= way * w * .16f;
            var end = root + out_ * (w * arm.Far * grown) + up * (h * (arm.High - arm.Up) * grown + h * wave * .5f) + across * (w * (arm.Bend + wave) * grown); end.Y = MathF.Max(end.Y, at.Y + .06f * h); var first = root + (way * .75f + up * .35f) * (w * .60f * grown); var second = Vector3.Lerp(first, end, .55f) + (up * .34f - across * arm.Bend * .8f) * (w * grown);
            flesh.Reach(root, first, second, end, w * arm.Thick * (.55f + .45f * grown), w * arm.Thick * (.34f - .16f * wild), live, number + 10 + i);
        }
        if (eyes) for (int i = 0; i < Eyes.Length; i++)
        {
            var eye = Eyes[i]; float open = Soft(eye.From, eye.From + .35f, stage); if (open < .04f) continue; float blink = MathF.Sin(live * .37f + i * 1.9f) > .965f ? .12f : 1; var (spot, way) = Skin(eye.Round, eye.Up); var to = look - spot; to = to.LengthSquared() > .01f ? Vector3.Normalize(to) : way; float size = wide * eye.Wide * (.45f + .55f * open);
            flesh.Eye(spot + way * size * .15f, Vector3.Normalize(way * .55f + to * .45f), size, open * blink, 1, number + 30 + i);
        }
    }

#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Turntable()
    {
        var flesh = new Living.Flesh(); var floor = Living.Blocks([(new(-14, -.6f, -9), new(14, 0, 9)), (new(-14, 0, -4.6f), new(14, 7, -4))]);
        Show.Add("growth", (scene, tick) =>
        {
            float t = tick / 60; scene.Batches.Clear(); scene.Batches.Add(Living.Thing(floor, [new(Matrix4x4.Identity, Vector4.One)], 1, "floor")); for (int i = 0; i < 5; i++) Draw(flesh, i, new(-10.3f + i * 4.4f, 0, -.5f), MathF.PI + .5f - i * .15f, 1.35f, 2.1f, t, i + 1, new(0, 2, 9)); for (int i = 0; i < 3; i++) Draw(flesh, i * .4f, new(-9 + i * 4.4f, 0, 4.5f), MathF.PI + .5f, 1.2f, 2.1f, t, i + 6, new(0, 2, 9), true, 1 - i * .3f); flesh.Draw(scene, 1, "slaves");
            scene.ViewProjection = (Studio.Eye ?? new CameraPose(new(0, 2.6f, 16.5f), new(0, 1.7f, 0), .72f)).ViewProjection(16f / 9, .02f, 100); scene.SunLight = default; scene.SunShadows = null; scene.Environment = new EnvironmentLighting(EnvironmentMap.Bake(16, 8, [.. Enumerable.Repeat(new Vector3(.03f, .036f, .04f), 128)])); scene.HdrExposure = .4f;
            scene.LocalLights = [LocalLight.Spot(new(-7, 6.5f, 15), new Vector3(1, .74f, .46f) * 620, 45, Vector3.Normalize(new(7, -5.5f, -15)), .8f, 1.3f, shadows: true), LocalLight.Point(new(12, 1.5f, 6), new Vector3(.25f, .6f, .62f) * 26, 22)];
        });
    }
}
