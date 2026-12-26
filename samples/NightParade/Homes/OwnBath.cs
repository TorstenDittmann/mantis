using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>
/// The bath beside the hut. The staves lie in the nettles, since the hoops have rusted away. One sets them up in a ring, drives three hoops down over them until nothing moves any more,
/// carries water from the spring, and makes a fire in the pipe of iron that stands in the tub. Then it steams, and one sees it from the road.
/// </summary>
internal static class OwnBath
{
    /// <summary>Set up, three hoops, three buckets.</summary>
    public const int Steps = 7; public const float R = .50f, High = .70f, Stands = .13f; private const int Staves = 26;
    private static readonly Vector2 Mid = new(-4.20f, .30f); private static float Low(float x, float z) => Mountain.Hermit.Low(Mid.X + x, Mid.Y + z) - Mountain.Hermit.Low(Mid.X, Mid.Y); private static float Dice(int k) => Maker.Dice(k, 2620);
    public static Vector3 Middle => new(Mid.X, Mountain.Hermit.Low(Mid.X, Mid.Y), Mid.Y);
    /// <summary>The top of the pipe, from the middle of the tub.</summary>
    public static readonly Vector3 Pipe = new(-.10f, Stands + High + .44f, -R + .155f);
    private static readonly Look Stave = new("hinoki", new Wear(.35f, .25f, .10f) { Uneven = .9f, Relief = 1.2f, Tint = new(.66f, .56f, .46f, 1) }), Band = new("castiron", new Wear(.05f, .1f) { Uneven = .4f, Tint = new(1.35f, 1.30f, 1.28f, .7f) });

    private static float Wide(float y, float splay) => R * (.93f + .07f * y) + splay * y;
    /// <summary>The staves in a ring. The fewer hoops hold them, the more they fall apart.</summary>
    private static void Ring(Maker m, float splay, int hoops)
    {
        for (int i = 0; i < Staves; i++)
        {
            float a = i * Tau / Staves, loose = splay * (.6f + .8f * Dice(i)); var o = new Vector3(Cos(a), 0, Sin(a)); var side = new Vector3(-Sin(a + loose * (Dice(i + 30) - .5f)), 0, Cos(a + loose * (Dice(i + 30) - .5f)));
            m.Timber(Stave, o * Wide(0, 0) + new Vector3(0, Stands - .02f, 0), o * Wide(1, loose) + new Vector3(0, Stands + High + .018f * (Dice(i + 60) - .5f) + loose * .10f * (Dice(i + 90) - .5f), 0), R * Tau / Staves * (.985f - splay * .4f), .026f, side, new Vector3(1, .98f, .95f) * (.74f + .42f * Dice(i + 120)), .0012f, default, .003f);
        }
        m.Sheet(Stave, (u, v) => new(Cos(u * Tau) * v * R * .94f, Stands + .05f, Sin(u * Tau) * v * R * .94f), 40, 2, Vector3.UnitY, (u, v) => new Vector2(Cos(u * Tau), Sin(u * Tau)) * v * R, (_, _) => new(.52f, .50f, .47f, 1));
        for (int h = 0; h < hoops; h++) { float y = h switch { 0 => .14f, 1 => .48f, _ => .84f }, r = Wide(y, splay * .8f) + .016f; m.Tube(Band, [.. Enumerable.Range(0, 61).Select(i => { float a = i * Tau / 60; return new Vector3(Cos(a) * r, Stands + High * y + .003f * Sin(a * 3 + h), Sin(a) * r); })], _ => .015f, new(.75f), 8, (a, _) => .30f + .70f * Abs(Sin(a))); m.Box(Band, new(.05f, .036f, .012f), new Vector3(Cos(.9f + h) * (r + .006f), Stands + High * y, Sin(.9f + h) * (r + .006f)), new(.6f), .003f, -.9f - h + PI / 2); }
        for (int k = 0; k < 5; k++) { float a = k * Tau / 5 + .4f; var p = new Vector3(Cos(a) * R * .72f, 0, Sin(a) * R * .72f); m.Stone(Looks.Field, new(p.X, Low(p.X, p.Z) + .035f, p.Z), new(.27f, .20f, .24f), a, .6f, new(.62f, .63f, .58f), 14); }
        // The pipe of iron in which the fire burns, and three slats before it, so that nobody leans against it.
        var c = Pipe with { Y = 0 }; m.Turned(Looks.Iron, c, [new(.080f, Stands + .05f), new(.082f, Pipe.Y - .06f), new(.094f, Pipe.Y - .05f), new(.094f, Pipe.Y), new(.080f, Pipe.Y), new(.074f, Pipe.Y - .10f), new(.072f, Stands + .30f)], new(.80f, .70f, .62f), 26, null, .02f);
        for (int i = -1; i < 2; i++) m.Timber(Stave, new(c.X + i * .085f, Stands + .06f, c.Z + .135f), new(c.X + i * .085f, Stands + High - .04f, c.Z + .135f), .055f, .016f, Vector3.UnitX, new(.9f, .84f, .76f), .001f); m.Timber(Stave, new(c.X - .26f, Stands + High - .11f, c.Z + .118f), new(c.X + .26f, Stands + High - .11f, c.Z + .118f), .045f, .020f, Vector3.UnitY, new(.85f, .8f, .72f), .001f);
    }
    /// <summary>As it fell apart: like a flower that has opened, with the pipe in its middle, and nettles through all the gaps.</summary>
    private static readonly House Fallen = new("own-bath-fallen", (m, fine, _) =>
    {
        for (int i = 0; i < Staves; i++) { if (i % 9 == 4) continue; float a = i * Tau / Staves + .5f * (Dice(i + 200) - .5f), r0 = R * (.65f + .3f * Dice(i + 230)), r1 = r0 + High * .97f, q = a + .5f * (Dice(i + 260) - .5f); var f = new Vector3(Cos(a) * r0, 0, Sin(a) * r0); var t = f + new Vector3(Cos(q), 0, Sin(q)) * (r1 - r0); f.Y = Low(f.X, f.Z) + .03f + .05f * Dice(i + 290); t.Y = Low(t.X, t.Z) + .02f + .04f * Dice(i + 320); m.Timber(Stave, f, t, R * Tau / Staves, .026f, Vector3.Normalize(new Vector3(-Sin(q), .5f * (Dice(i + 350) - .5f), Cos(q))), new Vector3(.86f, .88f, .80f) * (.55f + .45f * Dice(i + 380)), .0015f, default, .004f); }
        m.Turned(Looks.Iron, new(0, Low(.1f, -.1f) + .09f, 0), [new(.080f, -.58f), new(.082f, .50f), new(.094f, .51f), new(.094f, .56f), new(.080f, .56f), new(.074f, .46f), new(.072f, 0)], new(1.0f, .55f, .36f), 24, Quaternion.CreateFromAxisAngle(Vector3.Normalize(new(1, 0, .4f)), 1.46f), .03f);
        // What is left of the hoops: red crumbs, and one piece that still knows that it was round.
        m.Tube(Looks.Iron, [.. Enumerable.Range(0, 14).Select(i => { float a = 1.2f + i * .16f; float x = Cos(a) * .62f, z = Sin(a) * .62f; return new Vector3(x, Low(x, z) + .055f + .02f * Sin(a * 3), z); })], t => .010f * (1 - .5f * t), new(1.5f, .62f, .34f), 7); for (int i = 0; i < 26; i++) { float a = Dice(i + 400) * Tau, r = .4f + .5f * Dice(i + 430); m.Stone(Looks.Iron, new(Cos(a) * r, Low(Cos(a) * r, Sin(a) * r) + .012f, Sin(a) * r), new(.05f, .012f, .024f), a, .6f, new(1.5f, .6f, .32f), 6); }
        for (int c = 0; c < 46; c++) { float a = Dice(c + 500) * Tau, r = 1.02f * Sqrt(Dice(c + 560)); Nettle(m, fine, Cos(a) * r, Sin(a) * r, .38f + .45f * Dice(c + 620), c); }
    }, 1.3f) { Plain = 8 };
    /// <summary>They stay at the edge. Whoever pulls them out has them back within a week.</summary>
    private static readonly House Edge = new("own-bath-edge", (m, fine, _) => { for (int c = 0; c < 34; c++) { float a = 2.2f + 2.6f * Dice(c + 700), r = .78f + .42f * Dice(c + 740); Nettle(m, fine, Cos(a) * r, Sin(a) * r, .35f + .45f * Dice(c + 780), c + 50); } }, 1.3f);
    private static void Nettle(Maker m, Maker fine, float x, float z, float tall, int k)
    {
        var foot = new Vector3(x, Low(x, z) - .02f, z); var lean = new Vector3(.12f * (Dice(k + 900) - .5f), 1, .12f * (Dice(k + 960) - .5f)) * tall; m.Stalk(Looks.Green, foot, foot + lean, .009f, new(.75f, .85f, .55f), default); int pairs = m.Coarse ? 4 : 7;
        for (int i = 0; i < pairs; i++) for (int s = 0; s < 2; s++) { float t = (i + 1.4f) / (pairs + .6f), a = i * PI / 2 + s * PI + k; OwnGarden.Leaf(i % 2 == 0 ? m : fine, foot + lean * t, a, .115f * (1.15f - .7f * t), .040f * (1.1f - .6f * t), .45f, new Vector3(.62f, .86f, .48f) * (.65f + .5f * Dice(k * 9 + i))); }
    }
    private static readonly House[] Stood = [.. Enumerable.Range(0, 4).Select(h => new House("own-bath-" + h, (m, _, _) => Ring(m, h switch { 0 => .17f, 1 => .10f, 2 => .045f, _ => 0 }, h), 1.0f))];
    /// <summary>Rope that holds them until the first hoop sits.</summary>
    private static readonly House Rope = new("own-bath-rope", (m, _, _) => { for (int k = 0; k < 2; k++) m.Tube(Looks.Rope, [.. Enumerable.Range(0, 49).Select(i => { float a = i * Tau / 48; float r = Wide(.6f, .17f) + .035f + .006f * Sin(a * 13); return new Vector3(Cos(a) * r, Stands + High * .6f + k * .026f + .012f * Sin(a * 5 + k), Sin(a) * r); })], _ => .010f, new(1.05f, .95f, .78f), 6); }, 1.0f),
        Hoops = new("own-bath-hoops", (m, _, _) => { for (int h = 0; h < 3; h++) { float r = .50f + .012f * h; m.Tube(Band, [.. Enumerable.Range(0, 49).Select(i => { float a = i * Tau / 48; return new Vector3(Cos(a) * r, r + Sin(a) * r, .05f * h + .02f * Sin(a)); })], _ => .015f, new(.8f), 8); } }, .8f),
        Water = new("own-bath-water", (m, _, _) => m.Sheet(Looks.Water, (u, v) => { float x = Cos(u * Tau) * v * R * .975f, z = Sin(u * Tau) * v * R * .975f; return new(x, .0016f * Sin(x * 31 + z * 17), z); }, 48, 12, Vector3.UnitY, (u, v) => new Vector2(Cos(u * Tau), Sin(u * Tau)) * v * R), .6f) { Throws = false },
        Bucket = new("own-bucket", (m, _, _) => Tub(m, .135f, .20f, true), .4f), Filled = new("own-bucket-full", (m, _, _) => Tub(m, .135f, .20f, true, .80f), .4f),
        Glow = new("own-bath-glow", (m, _, _) => m.Sheet(Looks.Ember, (u, v) => new(Cos(u * Tau) * v * .072f, -.02f * v, Sin(u * Tau) * v * .072f), 20, 3, Vector3.UnitY, (u, v) => new(u, v)), .2f) { Throws = false, Layers = 1 << 5 },
        Stall = new("own-hoop-stall", (m, _, _) => { m.Log(Looks.Cedar, new(-.62f, -.1f, 0), new(-.62f, 1.25f, 0), .045f, .04f, default, new(.8f, .74f, .66f), .05f, 9); m.Log(Looks.Cedar, new(-.62f, 1.14f, 0), new(-.62f, 1.18f, .24f), .017f, .014f, default, new(.8f, .74f, .66f), .05f, 7); Put(m, new(-.62f, .16f, .05f), .0f, q => { for (int h = 0; h < 3; h++) { float r = .50f + .012f * h; q.Tube(Band, [.. Enumerable.Range(0, 49).Select(i => { float a = i * Tau / 48; return new Vector3(Cos(a) * r, .50f + Sin(a) * r, .035f + .05f * h); })], _ => .015f, new(.8f), 8); } }); OwnDoor.Priced(m, new(.24f, 0, .02f), "二十四文"); }, 1.2f);
    public static House Offers => Stall; public static House[] Pieces => [Fallen, Edge, .. Stood, Rope, Hoops, Water, Bucket, Filled, Glow, Stall];

    /// <summary>How high the water stands over the ground, after so many buckets.</summary>
    public static float Level(int done, bool within) => Stands + .05f + (High - .13f) * Math.Clamp(done - 4, 0, 3) / 3f * (within ? 1.06f : .90f);
    /// <param name="hit">Ticks since something was done with it.</param>
    public static void Draw(Canvas canvas, Matrix4x4 here, int done, bool hoops, bool hot, bool carried, bool within, float hit)
    {
        var at = Matrix4x4.CreateTranslation(Middle) * here; if (done == 0) { Fallen.Draw(canvas, at); if (hoops) Hoops.Draw(canvas, Matrix4x4.CreateRotationX(-.20f) * Matrix4x4.CreateRotationY(-.9f) * Matrix4x4.CreateTranslation(1.02f, Low(1.02f, .75f) - .01f, .75f) * at); return; }
        Edge.Draw(canvas, at); int h = Math.Clamp(done - 1, 0, 3); float shakes = hit < 30 ? Exp(-hit / 7) * Sin(hit * 1.9f) : 0; Stood[h].Draw(canvas, Matrix4x4.CreateScale(1 + .010f * shakes, 1, 1 - .010f * shakes) * at, moves: hit < 30, copy: 1); if (h == 0) Rope.Draw(canvas, at);
        if (hoops && h < 3) Hoops.Draw(canvas, Matrix4x4.CreateRotationX(-.20f) * Matrix4x4.CreateRotationY(-.9f) * Matrix4x4.CreateTranslation(1.02f, Low(1.02f, .75f) - .01f, .75f) * at);
        if (done > 4) { float was = Level(done - 1, within), now = Level(done, within), s = done <= Steps && hit < 50 ? Math.Clamp(hit / 50, 0, 1) : 1; Water.Draw(canvas, Matrix4x4.CreateScale(1, 1 + 3 * Exp(-hit / 40), 1) * Matrix4x4.CreateTranslation(0, float.Lerp(was, now, s), 0) * at, RenderPass.Color, moves: true); }
        if (hot) Glow.Draw(canvas, Matrix4x4.CreateTranslation(Pipe - new Vector3(0, .12f, 0)) * at, RenderPass.Color, light: Homestead.Glow(canvas) * (1 + .2f * Sin(canvas.Time * 6)));
        if (!carried && done >= 4) Bucket.Draw(canvas, Matrix4x4.CreateRotationY(.7f) * Matrix4x4.CreateTranslation(.86f, Low(.86f, .30f) + .005f, .30f) * at, copy: 2);
    }
    /// <summary>In the right hand, on the way from the spring.</summary>
    public static void Carried(Canvas canvas, float walked)
    {
        var ahead = Vector3.Normalize(canvas.Front with { Y = 0 }); var right = new Vector3(-ahead.Z, 0, ahead.X); var at = canvas.Eye + ahead * .42f + right * .30f + new Vector3(0, -.62f + .012f * Sin(walked * 4.2f), 0);
        Filled.Draw(canvas, Matrix4x4.CreateRotationZ(.05f * Sin(walked * 2.1f)) * Matrix4x4.CreateRotationY(Atan2(right.X, right.Z) + PI / 2) * Matrix4x4.CreateTranslation(at), RenderPass.Color, moves: true, copy: 3);
    }
}
