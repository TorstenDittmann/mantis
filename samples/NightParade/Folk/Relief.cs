using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Pass;
using static System.MathF;

namespace MantisProject.Folk;

/// <summary>
/// What the street of Yunomori shows of the woman who knocks, without a word. While she comes there are boards across every door and a cup on every step, so that nobody has to open for her, and after dark nobody is outside.
/// Afterwards it follows how it ended. Whoever let her go finds the boards at the wall, a lamp beside each door and lamps of ice along the way, the neighbours outside, and Koyuki, who plays the hunter before the man of snow and spares him.
/// Where she was killed the doors are free and nobody plays. Where she was bound every second house is dark and has kept its boards.
/// </summary>
internal static class Relief
{
    internal enum Mood { Fears, Freed, Killed, Bound }
    public static Mood Of(ProjectGame w) => w.Fact("hunt.water") switch { "settled" => Mood.Freed, "killed" => Mood.Killed, "bound" => Mood.Bound, _ => Mood.Fears };
    public static bool Fears(ProjectGame w) => Tale.Givers.Fears(w, "yunomori") != null;
    /// <summary>The houses whose doors one passes, as places in <see cref="Yunomori.Houses"/>. In the one at the edge of the fields nobody lives, and that of the fishers never shuts.</summary>
    private static readonly int[] Doors = [1, 2, 3, 4, 5, 6, 8, 9];
    private static bool Barred(Mood mood, int house) => mood == Mood.Fears || mood == Mood.Bound && house % 2 == 1;

    private static float Door(Cottage c) => (Array.IndexOf(c.House.Front, Opening.Door) + .5f) * Townhouse.Ken - c.House.X;
    private const float Out = .17f; private static readonly Vector3 New = new(.80f, .84f, .88f);
    // Three boards from this winter, nailed on in a hurry, and a strip of paper under the middle one. The origin is on the ground in the middle of the door.
    private static readonly House Boards = new("relief-boards", (m, fine, _) =>
    {
        foreach (var (y, tilt, wide) in ((float, float, float)[])[(.86f, .10f, 1.98f), (1.30f, -.17f, 2.06f), (1.78f, .07f, 1.94f)])
        {
            var along = new Vector3(Cos(tilt), Sin(tilt), 0) * wide / 2; m.Timber(Looks.Hinoki, new Vector3(0, y, Out) - along, new Vector3(0, y, Out) + along, .185f, .034f, Vector3.UnitY, New, .005f);
            foreach (int s in (int[])[-1, 1]) for (int i = 0; i < 2; i++) fine.Slab(Looks.Black, new Vector3(s * .06f * i, (i - .5f) * .08f, .020f) + new Vector3(0, y, Out) + along * (s * .93f), new(.022f, .022f, .012f), .2f);
        }
        m.Flat(Looks.Paper, new(.20f, 1.58f, Out + .030f), new(.13f, .01f, 0), new(-.015f, -.40f, .004f), Vector3.UnitZ);
    }, 1.5f),
        // The same boards, taken off and leaned against the wall for the stove.
        Leaned = new("relief-leaned", (m, _, _) => { for (int i = 0; i < 3; i++) m.Timber(Looks.Hinoki, new(1.15f + .17f * i, .04f, Out + .34f - .05f * i), new(1.22f + .14f * i, 1.88f - .07f * i, Out + .02f), .185f, .034f, Vector3.UnitX, New, .005f); }, 1.5f),
        // A cup on the step: before, with a lid of ice on it. Afterwards it is full to the brim every evening.
        Ice = new("relief-ice", (m, _, _) => Cup(m, new(.80f, .92f, 1.05f), true), 1), Full = new("relief-full", (m, _, _) => Cup(m, new(.16f, .25f, .30f), false), 1),
        Lit = new("relief-lamp", (m, _, _) => Dress.Lantern(m, default, .15f, Looks.Lit, .26f), 1), Out_ = new("relief-lamp-out", (m, _, _) => Dress.Lantern(m, default, .15f, Looks.Pane, .26f), 1),
        // Water frozen in a bucket and turned out of it, with a light in the hollow. Every child in the mountains can make one.
        Glows = new("relief-ice-lamp", (m, _, _) => m.Sheet(Looks.Lit, Bucket, 20, 8, Vector3.UnitY, (u, v) => new(u * .6f, v * .3f), (u, v) => new(Vector3.Lerp(new(.26f, .36f, .52f), new(1, .78f, .50f), Exp(-Pow((v - .40f) * 2.7f, 2))) * (.86f + .14f * Sin(u * Tau * 5)), 1)), 1),
        Dull = new("relief-ice-dull", (m, _, _) => m.Sheet(Looks.Pane, Bucket, 20, 8, Vector3.UnitY, (u, v) => new(u * .6f, v * .3f), (_, v) => new(.55f, .78f + .1f * v, .95f, 1)), 1),
        Stick = new("relief-stick", (m, _, _) => { m.Log(Looks.Hinoki, new(0, 0, -.10f), new(0, 0, .62f), .016f, .011f, new(.012f, .008f, 0), new(1.0f, .74f, .48f), .10f, 8); m.Tube(Looks.Red, [new(-.017f, 0, .055f), new(0, .017f, .055f), new(.017f, 0, .055f), new(0, -.017f, .055f), new(-.017f, 0, .055f)], _ => .006f, null, 5); }, 1);
    private static Vector3 Bucket(float u, float v) { float a = u * Tau, up = v < .85f ? v / .85f : 1, r = (.125f + .035f * up) * (v < .85f ? 1 : 1 - .55f * (v - .85f) / .15f); return new(Cos(a) * r, -.03f + .30f * up - (v < .85f ? 0 : .03f * (v - .85f) / .15f), -Sin(a) * r); }
    /// <summary>Where the ice lamps stand along the street, on the side of the houses, and those that throw light.</summary>
    private static readonly (Vector2 At, bool Throws)[] Lamps = [(new(6.3f, -2.5f), true), (new(8.0f, -3.2f), false), (new(9.6f, -4.1f), true), (new(11.1f, -5.0f), false), (new(14.4f, -7.0f), true), (new(16.2f, -8.0f), false), (new(18.2f, -9.3f), true), (new(20.4f, -10.4f), false), (new(22.8f, -11.2f), true)];
    private static void Cup(Maker m, Vector3 holds, bool frozen)
    {
        m.Slab(Looks.Smoked, new(0, .010f, 0), new(.30f, .018f, .22f), 0); m.Turned(Looks.Celadon, new(0, .019f, 0), [new(0, 0), new(.045f, 0), new(.060f, .05f), new(.066f, .10f), new(.060f, .10f), new(.056f, .088f)], new(1.5f, 1.5f, 1.45f), 18);
        m.Turned(Looks.Celadon, new(0, .019f, 0), [new(.060f, .092f), new(.03f, frozen ? .112f : .094f), new(0, frozen ? .120f : .094f)], holds, 18);
    }

    public static IEnumerable<Action> Parts()
    {
        foreach (var thing in (House[])[Boards, Leaned, Ice, Full, Lit, Out_, Glows, Dull, Stick]) yield return () => { while (thing.Ahead()) { } };
        foreach (var part in People.Ahead(("goro", default, false), ("tami", default, false))) yield return part;
    }

    private static bool Free(ProjectGame w) => Lane.Free(w) && !ColdWater.Night(w) && !Tale.Quiet.Here(w);
    /// <summary>Whether Koyuki has the street to herself and plays.</summary>
    public static bool Plays(ProjectGame w) => Of(w) == Mood.Freed && Free(w) && w.Hour is > 7.8f and < 14.9f;
    /// <summary>Whether the neighbours stand outside. While she comes they do not.</summary>
    private static bool Outside(ProjectGame w) => Of(w) is Mood.Freed or Mood.Killed && Free(w) && w.Hour is > 7.4f and < 21.2f;

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!canvas.Sees(BathYard.On(14, -8), 45, 140)) return; var mood = Of(w); float glow = Homestead.Glow(canvas); bool lit = w.Hour is > 16 or < 7 && !ColdWater.Dark(w);
        foreach (int i in Doors)
        {
            var c = Yunomori.Houses[i]; float x = Door(c), z = c.House.Z; var ground = c.At.On(x, 0, z); if (!canvas.Sees(ground, 3, 90)) continue; Matrix4x4 At(float dx, float y, float dz) => Matrix4x4.CreateRotationY(c.At.Turn) * Matrix4x4.CreateTranslation(c.At.On(x + dx, y, z + dz)); bool barred = Barred(mood, i);
            (barred ? Boards : Leaned).Draw(canvas, At(0, 0, 0)); if (canvas.Sees(ground, 2, 30) && mood != Mood.Killed) (barred ? Ice : Full).Draw(canvas, At(-.45f, Step, .52f), RenderPass.Color);
            if (mood != Mood.Freed) continue; float sway = .04f * Sin(canvas.Time * 1.2f + i); (lit ? Lit : Out_).Draw(canvas, Matrix4x4.CreateTranslation(0, -.4f, 0) * Matrix4x4.CreateRotationZ(sway) * Matrix4x4.CreateTranslation(0, .4f, 0) * At(-1.12f, 1.92f, .42f), RenderPass.Color, true, i, lit ? glow * .85f : .7f);
            if (lit && i is 2 or 3) canvas.Lights.Add(LocalLight.Point(c.At.On(x - 1.12f, 1.9f, z + .5f), new Vector3(1, .56f, .24f) * 1.1f * Math.Clamp(glow * 1.6f, .3f, 1), 7, false) with { Scatter = .12f, Falloff = 1.3f });
        }
        if (mood == Mood.Freed) for (int i = 0; i < Lamps.Length; i++)
        {
            var at = BathYard.Stand(Lamps[i].At.X, Lamps[i].At.Y); if (!canvas.Sees(at, 1, 70)) continue; float burns = 1 + .05f * Sin(canvas.Time * 7.3f + i * 2) + .04f * Sin(canvas.Time * 17.9f + i); (lit ? Glows : Dull).Draw(canvas, Matrix4x4.CreateRotationY(i * 1.7f) * Matrix4x4.CreateTranslation(at), RenderPass.Color, true, i, lit ? glow * .9f * burns : 1);
            if (lit && Lamps[i].Throws && canvas.Sees(at, 4, 45)) canvas.Lights.Add(LocalLight.Point(at + new Vector3(0, .42f, 0), new Vector3(1, .55f, .24f) * .26f * burns * Math.Clamp(glow * 1.6f, .3f, 1), 5, false) with { Scatter = .06f, Falloff = 1.3f });
        }
        if (Outside(w)) Neighbours_(canvas, mood); if (Plays(w)) Play(canvas); else if (mood == Mood.Killed && Free(w) && w.Hour is > 7.8f and < 14.9f) Alone(canvas);
    }
    private const float Step = .30f;

    // Goro leans on the staff that has pushed the snow aside, and Tami tells him something. Where she was killed they have nothing to say to each other, and look at the hands of whoever did it.
    private static void Neighbours_(Canvas canvas, Mood mood)
    {
        var c = Yunomori.Houses[2]; float x = Door(c), z = c.House.Z; Vector3 a = Stand(c.At.On(x + .95f, 0, z + 1.75f)), b = Stand(c.At.On(x - .15f, 0, z + 1.95f)); if (!canvas.Sees(a, 3, 100)) return; var open = Vector3.Normalize(c.At.On(0, 0, 1) - c.At.On(0, 0, 0)); bool good = mood == Mood.Freed; float t = canvas.Time;
        var across = Vector3.Normalize((b - a) with { Y = 0 }); Vector3 his = a + new Vector3(0, 1.45f, 0), hers = b + new Vector3(0, 1.35f, 0); Vector3 Low(Vector3 at) => at + open * 1.1f + new Vector3(0, .2f, 0);
        People.Draw(canvas, new("goro/street", a, Vector3.Normalize(across + open * .7f), good ? hers : Low(a), Does: Work.Leans, Hears: good, Idles: false));
        People.Draw(canvas, new("tami/street", b, Vector3.Normalize(open * .7f - across), good ? his : Low(b), Lean: good ? .05f : 0, Idles: false, Stance: good ? s => Tells(s, t) : null));
    }
    private static Vector3 Stand(Vector3 at) { var o = BathYard.On(0, 0); return BathYard.Stand(at.X - o.X, at.Z - o.Z); }
    /// <summary>She shows how large it was.</summary>
    internal static void Tells(Stance s, float t)
    {
        float much = Smooth(2, 3, t % 9) * Smooth(7.5f, 6.5f, t % 9), wide = .13f + .09f * Smooth(3.4f, 4.4f, t % 9); if (much <= 0) return;
        s.Part(much, b => b.Arm(true, new(wide, 1.02f + .02f * Sin(t * 5), .27f), new(.1f, .5f, .85f), new(-1, 0, 0), .15f).Arm(false, new(-wide, 1.02f + .02f * Sin(t * 5 + 1), .27f), new(-.1f, .5f, .85f), new(1, 0, 0), .15f));
    }

    // ---------------------------------------------------------------- the child who plays the hunter

    private static readonly Vector2 Snowman = new(12.6f, -5.0f);
    private static (Vector3 At, Vector3 Way) Before(float far) { var man = BathYard.Stand(Snowman.X, Snowman.Y); var way = Vector3.Normalize(BathYard.On(-.62f, -.78f) - BathYard.On(0, 0)) with { Y = 0 }; var at = man + way * far - BathYard.On(0, 0); return (BathYard.Stand(at.X, at.Z), Vector3.Normalize(-way)); }

    private const float Turn = 15;
    /// <summary>Where the stick is at a moment: its grip and its tip, in the measures of <see cref="Stance"/>. From the hip over the head and down, across, up again. There it stays, and comes down slowly and hits nothing.</summary>
    private static (Vector3 Grip, Vector3 Tip) Swings(float t)
    {
        Vector3 hip = new(.06f, .80f, .19f), back = new(.50f, .10f, -.85f), high = new(-.03f, 1.42f, .10f), over = new(.10f, .75f, -.60f), low = new(0, .86f, .36f), front = new(0, -.10f, 1), side = new(-.24f, 1.05f, .22f), wide = new(-.85f, .35f, -.10f), past = new(.18f, .95f, .30f), gone = new(.85f, .05f, .45f);
        ReadOnlySpan<(float T, Vector3 At, Vector3 To)> way = [(0, hip, back), (1.2f, hip, back), (1.7f, high, over), (2.3f, high, over), (2.52f, low, front), (3.0f, low, front), (3.6f, side, wide), (4.0f, side, wide), (4.22f, past, gone), (4.8f, past, gone), (5.5f, high, over), (7.6f, high, over), (9.0f, low, front), (9.6f, low, front), (10.4f, hip, back), (Turn, hip, back)];
        int i = 0; while (i < way.Length - 2 && t > way[i + 1].T) i++; float k = Smooth(way[i].T, way[i + 1].T, t); return (Vector3.Lerp(way[i].At, way[i + 1].At, k), Vector3.Normalize(Vector3.Lerp(way[i].To, way[i + 1].To, k)));
    }
    private static void Play(Canvas canvas) { var (feet, way) = Before(1.02f); Hunts(canvas, "koyuki", feet, way, 0); }
    /// <summary>A child with a stick who stands a step before something and is the hunter. Whoever comes near has seen it: the child turns round, and the stick is only a stick. Gives back how hard the thing was just hit.</summary>
    internal static float Hunts(Canvas canvas, string who, Vector3 feet, Vector3 way, float later, bool spares = true)
    {
        if (!canvas.Sees(feet, 2, 90)) return 0; float t = (canvas.Time + later) % Turn, seen = Smooth(4.6f, 3.4f, Vector3.Distance(canvas.Eye, feet)); if (seen > .5f) t = 0; else if (!spares && t > 7.6f) t = 2.3f + (t - 7.6f) is var falls and < 3.2f ? falls : t; var (grip, tip) = Swings(t); string id = who + "/plays";
        float down = Smooth(2.3f, 2.52f, t) * Smooth(3.4f, 3.0f, t) + Smooth(4.0f, 4.22f, t) * Smooth(5.2f, 4.7f, t), bows = seen > .5f || !spares ? 0 : .62f * Smooth(10.9f, 11.6f, t) * Smooth(13.4f, 12.6f, t), stands = Smooth(1.0f, 1.5f, t) * Smooth(10.4f, 9.6f, t), holds = Smooth(5.6f, 6.0f, t) * Smooth(7.6f, 7.2f, t); grip.X += .006f * holds * Sin(canvas.Time * 31);
        var to_ = canvas.Eye - feet; var faces = Vector3.Normalize(Vector3.Transform(way, Matrix4x4.CreateRotationY(seen * Near(Atan2(to_.X, to_.Z) - Atan2(way.X, way.Z))))); var man = feet + way * 1.0f + new Vector3(0, .95f, 0);
        People.Draw(canvas, new(id, feet, faces, seen > .5f ? canvas.Eye : man, Bow: bows, Idles: false, Stance: s =>
        {
            s.Hips(new(0, -.07f * stands - .07f * down, .05f * down), 0, .06f * stands + .10f * down).Bend("spine", 0, .16f * down); if (stands > .02f) s.Part(stands, b => b.Leg(true, new(.10f, .06f, .20f), new(.10f, 0, 1), new(.10f, 0, 1)).Leg(false, new(-.12f, .06f, -.16f), new(-.25f, 0, 1), new(-.45f, 0, 1)));
            s.Hold(false, grip + tip * .035f, tip, new(.45f, .1f, .85f), 1, new(-.6f, -.8f, -.1f)); s.Hold(true, grip - tip * .045f, tip, new(-.45f, .1f, .85f), 1, new(.6f, -.8f, -.1f));
        }));
        if (!People.Has(who)) return 0; var body = People.Place(id); var (left, right) = People.Tools(id); var to = Vector3.Normalize(right.Translation - left.Translation); var up = Vector3.Normalize(Vector3.Cross(to, Vector3.Normalize(body.Right()))); var x = Vector3.Cross(up, to); var mid = (left.Translation + right.Translation) / 2;
        Stick.Draw(canvas, new Matrix4x4(x.X, x.Y, x.Z, 0, up.X, up.Y, up.Z, 0, to.X, to.Y, to.Z, 0, mid.X, mid.Y, mid.Z, 1), moves: true);
        static float Hit(float t, float at) => t < at ? 0 : Exp(-(t - at) * 2.4f); return Hit(t, 2.45f) + Hit(t, 4.15f);
    }
    private static float Near(float turn) => turn - Tau * Round(turn / Tau);
    private static Vector3 Right(this Matrix4x4 m) => new(m.M11, m.M12, m.M13);
    /// <summary>She stands before the man of snow with a stick that hangs down, and does nothing.</summary>
    private static void Alone(Canvas canvas) { var (feet, way) = Before(1.3f); if (canvas.Sees(feet, 2, 90)) People.Draw(canvas, new("koyuki/plays", feet, way, feet + way * .9f + new Vector3(0, .15f, 0), Idles: false)); }

    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
}
