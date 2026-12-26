using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Tale;
using static System.MathF;

namespace MantisProject.Yokai;

/// <summary>What one sees of <see cref="MillHouse"/>: the four things before the door, the shutter, the people, and the two finds at the pond that lead elsewhere.</summary>
internal static class MillHousePicture
{
    private static float Dice(int k) => Maker.Dice(k, 611);
    private static readonly House[] Things_ =
    [
        new("miller-broom", (m, _, _) => { m.Spare = true; Things.Broom(m); }, 1) { Plain = 6 }, new("miller-tub", (m, _, _) => Things.Tub(m, .23f, .27f, true, .55f), 1) { Plain = 6 },
        // A stool that somebody has made in an hour and used for twenty years.
        new("miller-stool", (m, _, _) =>
        {
            for (int i = 0; i < 2; i++) m.Timber(Looks.Rubbed, new(-.21f, .30f, -.07f + i * .142f), new(.21f, .305f, -.07f + i * .142f), .138f, .032f, Vector3.UnitZ, new Vector3(.92f, .82f, .70f) * (1 - .12f * i), .006f);
            foreach (int s in (int[])[-1, 1]) { m.Timber(Looks.Cedar, new(s * .165f, 0, 0), new(s * .150f, .287f, 0), .24f, .030f, Vector3.UnitZ, new(.80f, .72f, .62f), .004f); } m.Timber(Looks.Cedar, new(-.19f, .12f, 0), new(.19f, .125f, 0), .055f, .024f, Vector3.UnitY, new(.74f, .66f, .57f), .003f);
        }, 1),
        new("miller-basket", (m, _, _) => { m.Spare = true; Things.Basket(m, .22f, .20f); }, 1) { Plain = 6 }
    ];
    // Six boards, a rail behind them, and a hollow where the hand pulls.
    private static readonly House Board = new("miller-shutter", (m, _, _) =>
    {
        for (int i = 0; i < 6; i++) m.Timber(Looks.Cedar, new(-.72f + i * .288f, .22f, 0), new(-.72f + i * .288f, 2.31f, 0), .284f, .022f, Vector3.UnitX, new Vector3(.82f, .74f, .66f) * (.86f + .22f * Dice(i)), .002f);
        foreach (float y in (float[])[.55f, 1.25f, 1.95f]) m.Timber(Looks.Cedar, new(-.10f, y, .020f), new(.85f, y, .020f), .07f, .018f, Vector3.UnitY, new(.66f, .60f, .54f), .002f);
        m.Turned(Looks.Iron, new(.74f, 1.12f, .013f), [new(0, 0), new(.028f, 0), new(.032f, .004f), new(.028f, .007f), new(0, .007f)], null, 18, Quaternion.CreateFromAxisAngle(Vector3.UnitX, PI / 2));
    }, 1.5f), Log = new("miller-log", (m, _, _) =>
    {
        // Half a trunk on two stones, polished in the middle by whoever has sat here in the evening.
        m.Log(Looks.Damp, new(-.92f, .30f, 0), new(.92f, .32f, .02f), .17f, .155f, default, new(.86f, .78f, .68f), .05f, 16); m.Timber(Looks.Rubbed, new(-.86f, .452f, 0), new(.84f, .462f, .01f), .225f, .02f, Vector3.UnitZ, new(.96f, .88f, .76f), .006f);
        foreach (int s in (int[])[-1, 1]) m.Stone(Looks.Field, new(s * .58f, .06f, .01f), new(.36f, .32f, .42f), s * 2.1f, .6f, new(.72f, .70f, .64f), 14);
    }, 1.2f), Pair = new("suzu-sandals", (m, _, _) => { foreach (int s in (int[])[-1, 1]) Things.Put(m, new(s * .055f, 0, 0), -PI / 2 + .04f * s, q => Things.Sandal(q, .17f)); }, .3f), One = new("suzu-cucumber", (shell, _, _) => Cucumber.Grow(shell, .22f, 5), .3f);

    private static Vector3 Land(Vector2 p, float up = 0) => Ground.On(MillPond.Middle + new Vector3(p.X, 0, p.Y), up);
    /// <summary>Where the otter goes into the water: a trough that a wet belly has polished, a hand wide at the top, with a lip of clay, and scales that catch the light.</summary>
    private static readonly House Slide = new("otter-slide", (m, fine, _) =>
    {
        var o = Land(MillersDaughter.Slide); var down = Vector2.Normalize(-MillersDaughter.Slide); var side = new Vector2(-down.Y, down.X); Vector3 At(float along, float across, float up) => Land(MillersDaughter.Slide + down * (along + .10f * Sin(along * 1.7f)) + side * across, up) - o;
        m.Sheet(Looks.Loam, (u, v) => { float a = (v - .22f) * 4.6f, c = (u - .5f) * 1.7f, ends = Smooth(0, .12f, v) * (1 - Smooth(.90f, 1, v)), lip = Exp(-Pow((Abs(c) - .27f) / .12f, 2)) * (.034f + .022f * Maker.Wave(a * 2.2f, Sign(c), 621)), bed = Exp(-Pow(c / .17f, 4)); return At(a, c, .012f + (lip - .008f * bed) * ends - .03f * (1 - ends) - .060f * Smooth(.36f, .72f, Abs(c) + .10f * Maker.Wave(a * 2.3f, Sign(c), 633) + .07f * Maker.Wave(a * 9, c * 6, 634))); }, 34, 40, Vector3.UnitY, (u, v) => new(u * 1.7f, v * 4.6f), (u, v) => { float c = Abs(u - .5f) * 1.7f, bed = Exp(-Pow(c / .19f, 4)), dry = Smooth(.30f, .62f, c); return new(.62f - .24f * bed + .62f * dry, .56f - .22f * bed + .52f * dry, .48f - .19f * bed + .38f * dry, 1 - .95f * bed); });
        // The wet bed itself, a skin of water over clay.
        m.Sheet(Looks.Water, (u, v) => { float a = (v - .19f) * 4.3f; return At(a, (u - .5f) * .25f * Sin(PI * Math.Clamp(v, .05f, .97f)), .0125f + .004f * Sin(a * 9 + u * 5)); }, 6, 30, Vector3.UnitY, (_, _) => default, (_, _) => new(1.3f, 1.2f, 1.0f, 1));
        for (int i = 0; i < 30; i++) { float a = -.85f + 3.6f * Dice(i + 10), c = (Dice(i + 60) - .5f) * .52f; var p = At(a, c, .020f + (Abs(c) > .17f ? .035f : 0)); float turn = Dice(i + 110) * Tau, s = .0045f + .004f * Dice(i + 160); fine.Turned(Looks.Celadon, p, [new(0, 0), new(s, .0004f), new(s * .8f, .0014f), new(0, .0018f)], new Vector3(.95f, 1.0f, 1.05f), 8, Quaternion.CreateFromYawPitchRoll(turn, .35f * (Dice(i + 210) - .5f), .35f)); }
        // The tail that it did not want.
        Things.Put(fine, At(-1.05f, .36f, .018f), 1.9f, Watermill.Fish, 0, 0, .8f);
        // Webs between short toes, beside the trough, and only on the way up.
        for (int i = 0; i < 6; i++) { float a = 1.0f - i * .34f, c = (i % 2 == 0 ? .40f : .47f); for (int k = 0; k < 5; k++) { float q = (k - 2) * .42f; var toe = At(a - .030f * Cos(q), c + .034f * Sin(q), .013f); fine.Turned(Looks.Dark, toe, [new(0, .002f), new(.0085f, .0015f), new(.0095f, 0)], new(1.7f, 1.6f, 1.4f), 7); } fine.Turned(Looks.Dark, At(a + .012f, c, .012f), [new(0, .002f), new(.019f, .0015f), new(.021f, 0)], new(1.7f, 1.6f, 1.4f), 9); }
    }, 2.4f) { Throws = false };
    /// <summary>An arrow in the mud. It did not get here through the air: it fell off something, and its point is bent like a finger.</summary>
    private static readonly House Shaft = new("bent-arrow", (m, fine, _) =>
    {
        var foot = new Vector3(0, -.02f, 0); var way = Vector3.Normalize(new Vector3(.62f, .50f, -.35f)); var tip = foot + way * .86f; Vector3 side = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)), up = Vector3.Cross(side, way);
        m.Tube(Looks.Bamboo, [foot, foot + way * .43f + up * .012f, tip], _ => .0062f, new(.40f, .16f, .10f), 8, null, 0, true, .02f); m.Lash(Looks.Thread, foot + way * .80f, way, .0052f, .0011f, 9);
        // It lies with the feathers in the mud and the point out of it, so that one sees at once what is wrong with it.
        m.Tube(Looks.Iron, [tip - way * .02f, tip + way * .035f, tip + way * .060f + up * .012f, tip + way * .058f + up * .036f, tip + way * .036f + up * .050f], t => t < .3f ? .0042f : .0068f * (1.15f - t), new(1.1f, .82f, .62f), 8, null, 0, true);
        // Three vanes, cut slanting, white with a dark bar, one of them torn.
        for (int i = 0; i < 3; i++) { float a = i * Tau / 3 + .4f; var o = side * Cos(a) + up * Sin(a); int k = i; foreach (int face in (int[])[-1, 1]) m.Sheet(Looks.Linen, (u, v) => foot + way * (.12f + .17f * v - .030f * u) + o * (.005f + .034f * u * Smooth(0, .16f, v) * (1 - Smooth(.90f, 1, v)) * (k == 1 && v is > .52f and < .72f ? .35f : 1)) + Vector3.Cross(o, way) * (face * .0006f), 4, 24, Vector3.Cross(o, way) * face, (_, _) => default, (u, v) => v is > .34f and < .50f or > .82f ? new(.16f, .14f, .13f, 1) : new(1.05f, 1.02f, .95f, 1)); }
        for (int i = 0; i < 7; i++) { float a = i * Tau / 7; m.Stone(Looks.Loam, new Vector3(Cos(a) * .045f, .004f, Sin(a) * .045f), new Vector3(.055f, .030f, .05f) * (.6f + .7f * Dice(i + 400)), i, .4f, new(.55f, .50f, .44f), 8); }
    }, .8f);
    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }

    /// <summary>The place of a thing that stands there or lies in the arms.</summary>
    private static Matrix4x4 Place(int i, bool inside)
    {
        var (x, z, inX, inZ) = MillHouse.Stands[i]; if (inside) (x, z) = (inX, inZ); float turn = Homestead.Mill.Turn + (inside ? .5f * i : i * 1.1f - .8f); var at = MillHouse.On(x, z);
        return (i == 0 ? Matrix4x4.CreateRotationY(PI / 2) * Matrix4x4.CreateRotationX(inside ? 0 : -.16f) * Matrix4x4.CreateRotationY(Homestead.Mill.Turn) : Matrix4x4.CreateRotationY(turn)) * Matrix4x4.CreateTranslation(at);
    }
    private static Matrix4x4 Held(int i) => i switch { 0 => Matrix4x4.CreateTranslation(0, -.75f, 0) * Matrix4x4.CreateRotationZ(1.05f), 1 => Matrix4x4.CreateTranslation(0, -.13f, .16f), 2 => Matrix4x4.CreateTranslation(0, -.15f, .12f), _ => Matrix4x4.CreateTranslation(0, -.08f, .15f) } * Folk.People.Held("miller");

    public static IEnumerable<Action> Parts()
    {
        foreach (var house in (House[])[.. Things_, Board, Log, Pair, One, Slide, Shaft]) yield return () => { while (house.Ahead()) { } };
        foreach (var part in Folk.People.Ahead(("miller", Folk.Likeness.Kind.Out, false), ("miller", Folk.Likeness.Kind.Out, true), ("suzu", Folk.Likeness.Kind.Out, false), ("suzu", Folk.Likeness.Kind.Out, true))) yield return part;
    }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        var n = MillHouse.Of(w); string mill = w.Fact("hunt.mill"); var home = Homestead.Mill; float far = Vector3.Distance(canvas.Eye, home.On(MillHouse.Middle, 1, 3.6f));
        if (n.Miller is { } miller)
        {
            var at = canvas.Between(miller.Before, miller.Feet); if (!n.Climbs) WakePicture.Body(canvas, miller, w);
            // He goes up a wheel that comes down to him. His hands are on nothing.
            else if (canvas.Sees(at, 2, 160)) Folk.People.Draw(canvas, new Folk.People.Moment("miller", at, miller.Ahead, miller.Look, Lean: .05f * Sin(canvas.Time * 2.1f), Bow: .16f, Barefoot: true, Marches: n.Treads > 0 ? n.Treads : .4f));
        }
        if (n.Girl is { } girl) { WakePicture.Body(canvas, girl, w); if (n.Bites > 0 && girl.Holds) for (int i = 0; i < 3; i++) One.Draw(canvas, Matrix4x4.CreateRotationY(PI / 2 + .12f * (i - 1)) * Matrix4x4.CreateTranslation(0, .02f + .012f * (i % 2), .03f * (i - 1)) * Folk.People.Held("suzu"), RenderPass.Color, true); }
        if (n.It is { } it && canvas.Sees(it.Feet, 2, 140))
        {
            KappaPicture.Of(it.Motion).Draw(canvas, it.Motion, it.Age, 0);
            if (it.Act == "eat" && it.Goal == null) { var (a, b) = (KappaJoints.Between(it.Motion.Before, it.Motion.Now, canvas.Blend) is var j ? (j.LeftArm.D, j.RightArm.D) : default); var way = Vector3.Normalize(new Vector3(-it.Ahead.Z, .18f, it.Ahead.X)); One.Draw(canvas, Turned(way) * Matrix4x4.CreateTranslation((a + b) / 2 + it.Ahead * .012f), RenderPass.Color, true); }
        }
        // Low and small things are for whoever is near.
        var log = MillHouse.Log; if (canvas.Sees(log, 2, 90)) Log.Draw(canvas, Matrix4x4.CreateRotationY(Atan2(MillPond.Middle.X - log.X, MillPond.Middle.Z - log.Z) + .35f) * Matrix4x4.CreateTranslation(log));
        if (canvas.Sees(Land(MillersDaughter.Slide), 3, 60)) Slide.Draw(canvas, Matrix4x4.CreateTranslation(Land(MillersDaughter.Slide))); if (mill is "" or "asked" or "signs" or "evening" && canvas.Sees(Land(MillersDaughter.Arrow), 1.5f, 45)) Shaft.Draw(canvas, Matrix4x4.CreateTranslation(Land(MillersDaughter.Arrow)));
        if (n.Sandals && canvas.Sees(Shoes, 1, 50)) Pair.Draw(canvas, Matrix4x4.CreateRotationY(Atan2(MillPond.Middle.X - Shoes.X, MillPond.Middle.Z - Shoes.Z)) * Matrix4x4.CreateTranslation(Shoes));
        int laid = Math.Min(4, MillHouse.Laid(w)); if (laid > 0 && canvas.Sees(MillHouse.Stone, 2, 50)) for (int i = 0; i < laid * 3; i++) One.Draw(canvas, Matrix4x4.CreateRotationY(.35f + .25f * (Dice(i + 500) - .5f) + i / 3 * .5f) * Matrix4x4.CreateTranslation(MillHouse.Stone + new Vector3(-.10f + .22f * (i / 3) - .12f, .035f + .012f * (i % 2), .46f + .055f * (i % 3) + .05f * (i / 3))));
        if (far > 80) return;
        for (int i = 0; i < MillHouse.Things; i++) if (n.Holds == i) { if (n.Miller != null) Things_[i].Draw(canvas, Held(i), RenderPass.Color, true); } else if (i >= n.In || far < 14) Things_[i].Draw(canvas, Place(i, i < n.In));
        float shut = Easing_(float.Lerp(n.ShutBefore, n.Shut, canvas.Blend)); Board.Draw(canvas, Matrix4x4.CreateTranslation(MillHouse.Middle + .03f + 1.74f * (1 - shut), 0, 3.705f) * home.Place, RenderPass.Both, n.Shut != n.ShutBefore);
    }
    private static float Easing_(float t) => t * t * (3 - 2 * t);
    /// <summary>On the boards of the pier, a hand apart from its edge.</summary>
    private static Vector3 Shoes => Ground.On(MillPond.Middle + new Vector3(6.55f, 0, 4.85f), .30f);
    /// <summary>Turns something that lies along X into a direction.</summary>
    private static Matrix4x4 Turned(Vector3 z) { var x = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, z)); var y = Vector3.Cross(z, x); return new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1); }
}
