using System.Numerics;
using Mantis.Core;
using MantisProject.Homes;
using static MantisProject.Homes.Things;
using static System.MathF;

namespace MantisProject.Pass;

/// <summary>What stands along the street of hot water: a bridge that everybody uses, three stone children in red, trees tied up for the winter, radishes that dry in the wind, a sledge, and a man of snow.</summary>
internal static class Street
{
    /// <summary>The channel runs a little toward the north here, and everything beside it looks at it.</summary>
    public const float Turn = .49f;
    private static readonly Look Old = new("cedar", new Wear(.7f, .5f, .2f) { Uneven = 1, Tint = new(.62f, .57f, .52f, 1) }), Stone = new("granite", new Wear(.45f, .55f, .30f) { Tint = new(.80f, .81f, .84f, 1) }, 1, true);
    private static readonly Look Skin = new("canvas", new Wear(.10f, 0) { Uneven = .3f, Tint = new(.78f, .75f, .66f, .45f) });
    private static readonly Vector2 Bridge = new(16.62f, -11.68f);
    private static readonly Vector2[] Tied = [new(9.6f, -1.6f), new(24.9f, -8.9f), new(20.6f, -16.6f)];
    private static readonly Vector2 Children = new(19.2f, -8.6f), Radish = new(12.2f, -14.4f), Sledge = new(23.0f, -8.2f), Man = new(12.6f, -5.0f), Tubs = new(33.2f, -12.7f);
    private static readonly (Vector2 At, float Turn, float X, float Z)[] Houses = [(new(17, -23), 0, 3.64f, 2.73f), (new(29.5f, -27.5f), .25f, 2.73f, 3.64f), (new(14.6f, -.2f), Turn, 2.73f, 2.73f), (new(23.6f, -4.6f), Turn, 3.64f, 3.64f), (new(32.4f, -8.9f), .42f, 2.73f, 2.73f)];
    /// <summary>Metres from the nearest wall.</summary>
    public static float FromHouses(float x, float z) { float best = 99; foreach (var h in Houses) { var (s, c) = SinCos(h.Turn); var d = new Vector2(x, z) - h.At; best = Min(best, new Vector2(Max(0, Abs(d.X * c - d.Y * s) - h.X), Max(0, Abs(d.X * s + d.Y * c) - h.Z)).Length()); } return best; }
    private static float Dice(int i) => Maker.Dice(i, 77);
    private static Vector3 Top(Vector2 at, float up = 0) { var p = BathYard.Stand(at.X, at.Y) - BathYard.On(0, 0); return p + new Vector3(0, up, 0); }
    private static Matrix4x4 Set(Vector3 at, float turn) => Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at);

    private const float Half = 1.55f, Broad = .72f; private static float Arch(float z) => .34f + .17f * (1 - z * z / Half / Half);
    public static void Make(Maker m, Maker fine, Snow snow)
    {
        // The bridge: two bent trunks, planks that feet have hollowed, and a rail on one side only, for the old people.
        var on = BathYard.P(Bridge); Put(m, on, Turn, q =>
        {
            foreach (int s in (int[])[-1, 1]) q.Log(Old, new(s * .52f, Arch(-Half) - .16f, -Half), new(s * .52f, Arch(Half) - .16f, Half), .095f, .09f, new(0, .17f, 0), null, .05f, 12);
            for (int i = 0; i < 15; i++) { float z = -Half + .11f + i * (2 * Half - .22f) / 14; q.Timber(Old, new(-Broad + .04f * Dice(i), Arch(z) - .035f, z), new(Broad - .04f * Dice(i + 20), Arch(z) - .035f, z), .195f, .05f, Vector3.UnitZ, new Vector3(.8f + .5f * Dice(i + 40)), .004f, new(0, -.012f, 0), .008f); }
            foreach (float z in (float[])[-1.42f, 0, 1.42f]) q.Timber(Old, new(-Broad + .05f, Arch(z) - .30f, z), new(-Broad + .05f, Arch(z) + .82f, z), .10f, .10f, Vector3.UnitX, null, .005f, default, .01f);
            q.Log(Old, new(-Broad + .05f, Arch(-Half) + .80f, -Half - .14f), new(-Broad + .05f, Arch(Half) + .80f, Half + .14f), .045f, .042f, new(0, .15f, 0), new(1.2f, 1.1f, 1), .04f, 10); q.Log(Old, new(-Broad + .05f, Arch(-Half) + .40f, -Half), new(-Broad + .05f, Arch(Half) + .40f, Half), .028f, .026f, new(0, .15f, 0), null, .04f, 8);
        });
        snow.At = Set(on, Turn); snow.Load(-Broad - .02f, -Broad + .12f, -Half - .12f, Half + .12f, (_, z) => Arch(z) + .845f, .10f, 1200, null, .07f); foreach (int s in (int[])[-1, 1]) snow.Load(s < 0 ? -Broad - .02f : .50f, s < 0 ? -.52f : Broad + .02f, -Half, Half, (_, z) => Arch(z) - .015f, .09f, 1203 + (uint)(s + 1), (_, z) => .35f + .65f * z * z / Half / Half, .10f);
        // Three stone children with red bibs. Somebody has brushed the snow from their faces, and from nothing else.
        for (int i = 0; i < 3; i++)
        {
            float high = .62f + .12f * (i == 1 ? 1 : Dice(i)); var at = Top(Children + new Vector2(.885f, -.466f) * ((i - 1) * .58f), -.05f); float turn = Turn + PI + .1f * (Dice(i + 60) - .5f); Put(m, at, turn, q =>
            {
                q.Slab(Stone, new(0, .10f, 0), new(.40f, .34f, .36f), 0, new(.8f, .8f, .8f), 5); q.Turned(Stone, new(0, .24f, 0), [new(0, 0), new(.135f, 0), new(.150f, .06f), new(.128f, .22f), new(.140f, .34f), new(.118f, high - .24f), new(.055f, high - .20f), new(0, high - .19f)], new(.95f, .95f, .97f), 22, null, .012f);
                q.Turned(Stone, new(0, .24f + high - .23f, .008f), [new(0, 0), new(.060f, .008f), new(.098f, .062f), new(.104f, .118f), new(.082f, .180f), new(.040f, .210f), new(0, .216f)], new(1.05f, 1.04f, 1.03f), 22, null, .006f);
                // The bib hangs round the neck and has been washed out by eight winters, one more than the other.
                q.Sheet(Looks.Red, (u, v) => { float a = (u - .5f) * 2.5f, r = .118f + .055f * Sin(Min(1, v * 1.3f) * PI / 2); return new(Sin(a) * r, .24f + high - .205f - v * (.20f + .035f * Cos(a)), Cos(a) * r + .010f + .006f * Sin(a * 9) * v); }, 26, 9, Vector3.UnitZ, (u, v) => new(u * .3f, v * .2f), (_, v) => new(new Vector3(1.0f - .18f * v, .72f, .66f) * (.65f + .22f * i), 1)); foreach (int s in (int[])[-1, 1]) q.Box(Looks.Dark, new(.030f, .0045f, .006f), new Vector3(s * .036f, .24f + high - .108f, .108f), null, .002f);
            }); snow.At = Set(at + new Vector3(0, .24f + high - .23f + .185f, 0), turn); snow.Load(-.115f, .115f, -.12f, .09f, (x, z) => -1.6f * (x * x + z * z), .085f + .04f * Dice(i + 70), 1210 + (uint)i, null, .11f); snow.At = Set(at + new Vector3(0, .245f, .16f), turn); snow.Load(-.19f, .19f, -.02f, .10f, (_, _) => 0, .06f, 1220 + (uint)i, null, .05f);
        }
        // Young trees in a coat of straw, and ropes from a pole, so that the snow does not break them.
        for (int i = 0; i < Tied.Length; i++)
        {
            float high = 1.75f + .5f * Dice(i + 80); var at = Top(Tied[i], -.06f); int k = i; Put(m, at, i, q =>
            {
                q.Log(Looks.Bamboo, new(0, 0, 0), new(.02f, high + 1.05f, 0), .030f, .022f, default, null, .02f, 8);
                q.Sheet(Looks.Straw, (u, v) => { float a = u * Tau, r = (.50f - .40f * Pow(v, .8f)) * (1 + .05f * Sin(a * 7 + v * 5) + .02f * Sin(a * 31)) * (1 - .10f * Exp(-Pow((v - .38f) * 18, 2)) - .12f * Exp(-Pow((v - .72f) * 18, 2))); return new(Cos(a) * r, v * high, Sin(a) * r); }, 84, 22, Vector3.UnitY, (u, v) => new(v * high * 1.4f, u * 2.2f), (u, v) => new(new Vector3(.82f, .72f, .52f) * (.55f + .55f * Dice((int)(u * 84) + k * 100)) * (.7f + .3f * v), 1), (u, v, n) => { var o = new Vector3(Cos(u * Tau), .35f, Sin(u * Tau)); return Vector3.Dot(n, o) < 0 ? -n : n; });
                foreach (float v in (float[])[.38f, .72f]) { float r = (.50f - .40f * Pow(v, .8f)) * .93f; q.Tube(Looks.Rope, [.. Enumerable.Range(0, 25).Select(j => new Vector3(Cos(j * Tau / 24) * r, v * high + .01f * Sin(j * 2), Sin(j * Tau / 24) * r))], _ => .014f, null, 6); }
            });
            Put(fine, at, i, q => { for (int j = 0; j < 9; j++) { float a = j * Tau / 9; q.Cord(Looks.Rope, .006f, new Vector3(.02f, high + 1.0f, 0), new Vector3(Cos(a) * .46f, high * .52f, Sin(a) * .46f), new Vector3(Cos(a) * .92f, .10f, Sin(a) * .92f)); } });
            snow.At = Set(at, i); snow.Load(-.24f, .24f, -.24f, .24f, (x, z) => high - .06f - 1.9f * Sqrt(x * x + z * z + .002f), .20f, 1230 + (uint)i, null, .20f);
        }
        // Radishes on two poles, white as candles, and the smoke of the house goes through them.
        Put(m, Top(Radish, -.1f), Turn, q =>
        {
            foreach (int s in (int[])[-1, 1]) { q.Log(Old, new(s * 1.7f, 0, -.42f), new(s * 1.7f, 2.05f, .06f), .040f, .034f, default, null, .05f, 8); q.Log(Old, new(s * 1.7f, 0, .42f), new(s * 1.7f, 2.05f, -.06f), .040f, .034f, default, null, .05f, 8); }
            foreach (float y in (float[])[1.92f, 1.18f]) q.Log(Looks.Bamboo, new(-1.95f, y, y > 1.5f ? 0 : .21f), new(1.95f, y, y > 1.5f ? 0 : .21f), .024f, .022f, new(0, -.04f, 0), null, .02f, 8);
        });
        Put(fine, Top(Radish, -.1f), Turn, q =>
        {
            for (int r = 0; r < 2; r++) for (int i = 0; i < 17; i++)
            {
                if (Dice(i + r * 30 + 100) < .10f) continue; float x = -1.52f + i * .19f + .03f * Dice(i + 130), y = r == 0 ? 1.88f : 1.14f, z = (r == 0 ? 0 : .21f) + (i % 2 == 0 ? .05f : -.05f), l = .34f + .14f * Dice(i + r * 30 + 160), w = .030f + .010f * Dice(i + 190), lean = .10f * (Dice(i + r * 30 + 220) - .5f);
                q.Tube(Skin, [new(x, y - .07f, z), new(x + lean * .3f, y - .10f, z), new(x + lean * .6f, y - .10f - l * .5f, z), new(x + lean, y - .10f - l, z)], t => w * (t < .12f ? .55f + 3.7f * t : 1.02f - .75f * Pow(t, 2.4f)), new Vector3(1.0f, .96f, .86f) * (.75f + .3f * Dice(i + 250)), 9); q.Cord(Looks.Rope, .005f, new Vector3(x, y - .07f, z), new Vector3(x, y + .03f, z * .4f), new Vector3(x, y - .06f, z - (i % 2 == 0 ? .1f : -.1f)));
                for (int k = 0; k < 4; k++) q.Cord(Looks.Leafy, .005f, new Vector3(x, y - .08f, z), new Vector3(x + .05f * (Dice(i + k * 9) - .5f), y - .02f, z + .03f), new Vector3(x + .16f * (Dice(i + k * 7) - .5f), y - .13f, z + .10f * (Dice(i + k * 5) - .5f)));
            }
        });
        snow.At = Set(Top(Radish, -.1f), Turn); snow.Load(-1.93f, 1.93f, -.05f, .05f, (x, _) => 1.905f + .04f * x * x / 3.8f, .085f, 1240, null, .045f);
        // A sledge with wood for somebody who cannot fetch it any more. Its runners are frozen in.
        Put(m, Top(Sledge, -.03f), Turn + 1.9f, q => { foreach (int s in (int[])[-1, 1]) { q.Tube(Old, [new(s * .30f, .05f, -.75f), new(s * .30f, .04f, .5f), new(s * .30f, .12f, .80f), new(s * .30f, .36f, .98f)], _ => .030f, null, 8); foreach (float z in (float[])[-.55f, .35f]) q.Timber(Old, new(s * .30f, .05f, z), new(s * .30f, .28f, z), .05f, .05f, Vector3.UnitX, null, .003f); } for (int i = 0; i < 5; i++) q.Timber(Old, new(-.30f + i * .15f, .29f, -.72f), new(-.30f + i * .15f, .29f, .52f), .12f, .025f, Vector3.UnitX, new Vector3(.8f + .4f * Dice(i + 300)), .003f); }); Put(m, Top(Sledge, .28f), Turn + 1.9f + PI / 2, q => Firewood(q, .95f, .36f, .42f));
        snow.At = Set(Top(Sledge, .64f), Turn + 1.9f); snow.Load(-.22f, .24f, -.92f, .06f, (_, _) => 0, .13f, 1250, null, .16f);
        // Koyuki's man of snow: two balls, eyes of charcoal, and the hat that her grandfather is looking for.
        var man = Top(Man, 0); snow.At = Set(man, 0); void Ball(float y, float r, uint seed) { for (int s = 0; s < 2; s++) { int side = s; snow.Sheet(34, 14, (u, v) => { float a = u * Tau, b = (side == 0 ? v : -v) * PI / 2, q = r * (1 + .075f * Maker.Wave(Cos(a) * 1.7f + b, Sin(a) * 1.7f, seed) + .030f * Maker.Wave(Cos(a) * 5 + b * 3, Sin(a) * 5, seed + 9)); return new(Cos(a) * Cos(b) * q, y + Sin(b) * q * .90f, Sin(a) * Cos(b) * q); }, (_, v) => new(.05f, .55f, 0, side == 0 ? .92f : .92f - .45f * v)); } }
        Ball(.36f, .44f, 1261); Ball(.98f, .29f, 1262); const float face = -1.95f; Put(fine, man, face, q => { foreach (int s in (int[])[-1, 1]) q.Stone(Looks.Coal, new(s * .10f, 1.03f, .265f), new(.045f, .05f, .03f), s, .8f, new(.25f), 10); q.Cord(Looks.Coal, .010f, new Vector3(-.075f, .905f, .262f), new Vector3(0, .885f, .278f), new Vector3(.085f, .915f, .260f)); q.Log(Looks.Cedar, new(.40f, .55f, .02f), new(.80f, .86f, .10f), .014f, .006f, new(0, .05f, 0), null, .1f, 6); q.Log(Looks.Cedar, new(-.40f, .55f, .02f), new(-.78f, .42f, .16f), .014f, .006f, new(0, .05f, 0), null, .1f, 6); }); Put(fine, man + new Vector3(.01f, 1.19f, 0), .4f, q => { var was = q.At; q.At = Matrix4x4.CreateRotationX(-PI / 2 + .12f) * was; Hat(q); q.At = was; });
        // Two tubs for the washing, with a lid of snow.
        Put(m, Top(Tubs, -.04f), .4f, q => Tub(q, .36f, .60f, false, .85f)); Put(m, Top(Tubs + new Vector2(.85f, -.25f), -.04f), 1.4f, q => Tub(q, .27f, .44f, true)); snow.At = Set(Top(Tubs, .56f), .4f); snow.Load(-.36f, .36f, -.36f, .36f, (_, _) => 0, .24f, 1270, (x, z) => x * x + z * z < .13f ? 1 : 0, .30f); snow.At = Matrix4x4.Identity;
        Feet(snow);
    }

    /// <summary>Boots of straw go down the middle of the way and come back. Small ones run to the man of snow and round him.</summary>
    private static void Feet(Snow snow)
    {
        void Walk(Vector2[] way, float step, float wide, float size, int seed)
        {
            var line = Curve.Through([.. way.Select(p => new Vector3(p.X, 0, p.Y))]); int many = (int)(line.Length / step);
            for (int i = 0; i < many; i++)
            {
                float d = (i + .5f) * step; var at = line.At(d).Position; var to = Vector3.Normalize(line.At(Min(line.Length, d + .1f)).Position - line.At(Max(0, d - .1f)).Position); Vector2 way_ = new(to.X, to.Z), side = new(-way_.Y, way_.X); int s = i % 2 * 2 - 1; if (Dice(i + seed) < .07f) continue;
                var foot = new Vector2(at.X, at.Z) + side * (s * wide + .05f * (Dice(i + seed + 40) - .5f)) + way_ * (.08f * (Dice(i + seed + 80) - .5f)); foreach (var (ahead, w, l) in ((float, float, float)[])[(.0f, .056f, .155f)])
                    snow.Sheet(14, 6, (u, v) => { float t = u * Tau; var q = foot + way_ * (ahead * size) + (side * (Cos(t) * w) + way_ * (Sin(t) * l)) * (v * size); return Top(q, .022f + .010f * Snow.Smooth(.45f, .80f, v) - .018f * Snow.Smooth(.80f, 1, v)); }, (_, v) => new(0, .35f, 1 - v * v, .30f + .70f * v));
            }
        }
        Walk([new(-1.4f, -1.0f), new(2.6f, -2.8f), new(8, -4.7f), new(15, -8.8f), new(22, -12.7f), new(30, -15.4f), new(37, -17.5f)], .62f, .10f, 1.15f, 400); Walk([new(36, -17.0f), new(29, -14.5f), new(22, -12.0f), new(16.8f, -9.4f)], .60f, .10f, 1.1f, 600);
        Walk([new(16.0f, -8.7f), new(14.2f, -7.0f), new(13.4f, -4.9f), new(12.6f, -4.2f), new(11.8f, -4.9f), new(12.4f, -6.0f), new(13.8f, -7.4f)], .36f, .07f, .72f, 800);
    }

    public static void Solids(Plan plan)
    {
        Vector4 none = new(1, 1, 1, 0); Vector3 On(Vector2 at) => BathYard.On(at.X, at.Y); var (s, c) = SinCos(Turn); Vector2 To(float x, float z) => Bridge + new Vector2(x * c + z * s, -x * s + z * c);
        for (int i = 0; i < 5; i++) { float z = -1.24f + i * .62f; plan.Box(On(To(0, z)), new(Broad * 2, Arch(z), .64f), Turn, none); } plan.Box(On(To(-Broad + .05f, 0)), new(.12f, 1.3f, Half * 2), Turn, none);
        plan.Box(On(Children), new(1.8f, 1.0f, .4f), Turn, none); foreach (var t in Tied) plan.Post(On(t), .45f, 2); plan.Box(On(Radish), new(3.7f, 2.0f, .5f), Turn, none); plan.Box(On(Sledge), new(.7f, .8f, 1.7f), Turn + 1.9f, none); plan.Post(On(Man), .45f, 1.3f); plan.Post(On(Tubs), .42f, .7f);
    }
}
