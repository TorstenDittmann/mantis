using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Pass;

/// <summary>Both armies as the ice has found them: each man in the middle of what he was doing, with the frost on the side that looked to the door.</summary>
internal static partial class Castle
{
    private enum Arms { None, Spear, Sword, Bow, Banner }
    /// <summary>How a body stands. Metres from the ground between the feet, +Z ahead, +X its left hand's side.</summary>
    private readonly record struct Pose(float Hip, Vector2 Lean, float Twist, Vector3 FootL, Vector3 FootR, Vector3 HandL, Vector3 HandR, Arms Holds, Vector3 Along, float Nod = 0);
    /// <summary>Metres from the middle of the place, and where he looks: 0 is south, 90 is east. <paramref name="Lord"/> is whose side: true for the one in the keep.</summary>
    private readonly record struct Man(float X, float Z, float Turn, int Pose, bool Lord, bool Captain = false, bool Flag = false, float Up = 0);
    private const int Leader = 0, Spearman = 1, Boy = 2, Carrier = 3;
    private static Vector3 Away(float x, float z) { var d = new Vector2(x, z) - Door; d /= Max(.1f, d.Length()); return new(d.X, 0, d.Y); }
    private static Matrix4x4 Stand(Man man) { float t = man.Turn * PI / 180; var at = Matrix4x4.CreateRotationY(t) * Matrix4x4.CreateTranslation(man.X, Court + man.Up, man.Z); if (man.Pose != 11) return at; return Matrix4x4.CreateTranslation(0, -.86f, 0) * Matrix4x4.CreateRotationX(-1.32f) * Matrix4x4.CreateTranslation(0, .20f, 0) * at; }

    private static Vector3 Bent(Vector3 a, Vector3 b, float one, float two, Vector3 hint) { var way = b - a; float l = Min(way.Length(), (one + two) * .995f); way = Vector3.Normalize(way); float along = (one * one - two * two + l * l) / (2 * l), off = Sqrt(Max(0, one * one - along * along)); hint -= way * Vector3.Dot(hint, way); return a + way * along + Vector3.Normalize(hint) * off; }

    private static (Vector3 Hip, Vector3 Up, Vector3 Across, Vector3 Front, Vector3 Neck) Trunk(Pose p) { Vector3 hip = new(0, p.Hip, 0), up = Vector3.Normalize(new(p.Lean.X, 1, p.Lean.Y)), across = Vector3.Normalize(Vector3.Transform(Vector3.UnitX, Matrix4x4.CreateRotationY(-p.Twist))); across = Vector3.Normalize(across - up * Vector3.Dot(across, up)); return (hip, up, across, Vector3.Cross(across, up), hip + up * .50f); }
    /// <summary>The middle of his head, as he stands: X to his left, Y to the crown, Z where he looks.</summary>
    private static Matrix4x4 Skull(Man man)
    {
        var p = Poses[man.Pose]; var (_, up, _, front, neck) = Trunk(p); var look = Vector3.Normalize(front * Cos(p.Nod) - up * Sin(p.Nod)); if (man.Pose is not (11 or 7)) look = Vector3.Normalize(look + new Vector3(0, -.6f * look.Y, .5f)); var crown = Vector3.Normalize(up - look * Vector3.Dot(up, look)); var side = Vector3.Cross(crown, look); var at = neck + up * .155f + look * .02f;
        return new(side.X, side.Y, side.Z, 0, crown.X, crown.Y, crown.Z, 0, look.X, look.Y, look.Z, 0, at.X, at.Y, at.Z, 1);
    }
    private static float Chest(float v) => v < .35f ? float.Lerp(.158f, .150f, v / .35f) : float.Lerp(.150f, .192f, Pow((v - .35f) / .65f, .8f));

    private static void Soldier(Maker m, Maker fine, Man man, int seed)
    {
        var p = Poses[man.Pose]; var side = man.Lord ? Lacquer : Oxblood; var cloth = man.Lord ? Looks.Hemp : Looks.Indigo; var cord = man.Lord ? new Vector3(.6f, .62f, .66f) : new(.9f, .55f, .3f); var was = m.At; m.At = Matrix4x4.CreateScale(.97f + .08f * Dice(seed, 40)) * Stand(man) * was; if (!ReferenceEquals(m, fine)) fine.At = m.At; m.Steep = man.Pose == 11 ? .25f : .6f; Matrix4x4.Invert(Stand(man), out var back);
        var (hip, up, across, front, neck) = Trunk(p); int more = man.Captain || seed < 5 ? 2 : 1;
        Matrix4x4 Frame(Vector3 at, Vector3 x, Vector3 y, Vector3 z) => new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, at.X, at.Y, at.Z, 1);
        // Legs: wide trousers bound under the knee, plates on the shins, sandals of straw.
        foreach (int s in (int[])[-1, 1])
        {
            var from = hip + new Vector3(s * .10f, -.02f, 0); var foot = (s > 0 ? p.FootL : p.FootR) + new Vector3(0, .06f, 0); var knee = Bent(from, foot, .43f, .43f, new(s * .25f, .1f, 1)); m.Tube(cloth, [from, (from + knee) / 2 + new Vector3(0, 0, .02f), knee], t => .112f - .026f * t + .012f * Sin(t * PI), new(man.Lord ? .55f : .8f), 12, (t, a) => 1 + .05f * Sin(a * 5 + seed + t * 3) + .03f * Sin(t * 14 + a * 2), seed); m.Tube(cloth, [knee, foot], t => .080f - .030f * t, new(man.Lord ? .5f : .7f), 8);
            var shin = Vector3.Normalize(foot - knee); var ahead = Vector3.Normalize(new Vector3(s * .1f, 0, 1) - shin * Vector3.Dot(new(s * .1f, 0, 1), shin)); var right = Vector3.Cross(ahead, shin); m.Sheet(side, (u, v) => { float a = (u - .5f) * 2.5f, r = .088f - .026f * v; return Vector3.Lerp(knee, foot, .05f + .78f * v) + (ahead * Cos(a) + right * Sin(a)) * r; }, 6, 2, ahead, (u, v) => new(u * .2f, v * .35f), (_, v) => new(new Vector3(1.1f - .3f * v), 1)); m.Stone(Looks.Straw, foot + new Vector3(0, -.022f, .05f), new(.115f, .085f, .27f), 0, .3f, new(.8f), 9);
        }
        var body = Frame(hip, across, up, front);
        In(m, body, () =>
        {
            m.Sheet(cloth, (u, v) => { float a = u * Tau, r = .165f + .075f * v + .012f * Sin(a * 6 + seed) * v; return new(Sin(a) * r * 1.15f, .06f - .36f * v, Cos(a) * r * .92f); }, 16, 3, Vector3.UnitY * .01f + Vector3.UnitZ, (u, v) => new(u * 1.3f, v * .4f), (_, v) => new(new Vector3(man.Lord ? .5f : .75f) * (1 - .25f * v), 1), (u, v, _) => new(Sin(u * Tau), .1f, Cos(u * Tau)));
            // The cuirass: lames, laced one over the other.
            m.Sheet(side, (u, v) => { float a = u * Tau, r = Chest(v) + .008f * (1 - Fract(v * 6.001f)); return new(Sin(a) * r * 1.10f, .03f + .42f * v, Cos(a) * r * (.84f + .05f * Cos(a))); }, 18 * more, 24, Vector3.UnitZ, (u, v) => new(u * 1.1f, v * .45f), (u, v) => new(Fract(v * 6.001f) is < .3f and > .05f && (more == 1 || Fract(u * 18) < .5f) ? cord * 2 : new Vector3(1), 1), (u, v, _) => new(Sin(u * Tau), .15f - .3f * v * 0, Cos(u * Tau)));
            m.Sheet(cloth, (u, v) => { float a = u * Tau, r = float.Lerp(.185f, .062f, Pow(v, .7f)); return new(Sin(a) * r * 1.12f, .445f + .075f * v, Cos(a) * r * .86f); }, 14, 3, Vector3.UnitY, (u, v) => new(u, v * .2f), (_, _) => new(new Vector3(.7f), 1));
            m.Sheet(cloth, (u, v) => { float a = u * Tau, r = .176f + .006f * Sin(v * PI) + .003f * Sin(v * 25); return new(Sin(a) * r * 1.12f, .015f + .065f * v, Cos(a) * r * .92f); }, 16, 4, Vector3.UnitZ, (u, v) => new(u * 1.1f, v * .06f), (_, _) => new(man.Lord ? .35f : 1.5f, man.Lord ? .36f : 1.4f, man.Lord ? .42f : 1.2f, 1), (u, _, _) => new(Sin(u * Tau), 0, Cos(u * Tau)));
            for (int k = 0; k < (man.Captain ? 2 : 1); k++) { Vector3 a = new(.185f, .07f - .03f * k, .13f), b = new(.27f + .05f * k, -.06f - .08f * k, k == 0 ? -.60f : -.34f); m.Tube(Looks.Black, [a, (a + b) / 2 + new Vector3(0, .035f, 0), b], _ => .0185f, null, 8, null, 0, true); if (man.Pose is not (2 or 3 or 8) || k > 0) { var w = Vector3.Normalize(a - b); m.Tube(Gilt, [a + w * .004f, a + w * .012f], _ => .036f, null, 10, null, 0, true); m.Tube(Looks.Black, [a + w * .012f, a + w * (k == 0 ? .25f : .15f)], _ => .0165f, new(1.3f), 7, (t, _) => 1 + .05f * Sin(t * 60), 0, true); } }
            for (int i = 0; i < 7; i++) { float mid = (i + .5f) / 7 * Tau, swing = .05f * (Dice(seed * 7 + i, 41) - .3f); m.Sheet(side, (u, v) => { float a = mid + (u - .5f) * .74f, r = .185f + (.115f + swing) * v + .008f * (1 - Fract(v * 4.001f)); return new(Sin(a) * r * 1.12f, .025f - .27f * v, Cos(a) * r * .92f); }, 3, 8, new(Sin(mid), .1f, Cos(mid)), (u, v) => new(u * .2f, v * .3f), (_, v) => new(v is > .9f or < .1f ? cord * 1.6f : new Vector3(1), 1), (u, v, _) => { float a = mid + (u - .5f) * .74f; return new(Sin(a), -.05f + .5f * (Fract(v * 4.001f) - .5f), Cos(a)); }); }
        });
        // Arms, with plates that hang from the shoulders.
        foreach (int s in (int[])[-1, 1])
        {
            var shoulder = neck - up * .055f + across * (s * .185f); var hand = s > 0 ? p.HandL : p.HandR; var far = hand - shoulder; if (far.Length() > .57f) hand = shoulder + Vector3.Normalize(far) * .57f; var elbow = Bent(shoulder, hand, .29f, .28f, man.Pose == 2 ? new Vector3(s, .1f, .25f) : new Vector3(s * .7f, -.8f, -.35f));
            m.Tube(cloth, [shoulder, Vector3.Lerp(shoulder, elbow, .33f), Vector3.Lerp(shoulder, elbow, .66f), elbow], t => .070f - .012f * t, new(man.Lord ? .6f : .8f), 10, (t, a) => 1 + .07f * Sin(t * 19 + a), seed); m.Tube(cloth, [elbow, hand], t => .058f - .024f * t, new(man.Lord ? .55f : .7f), 8); m.Tube(side, [Vector3.Lerp(elbow, hand, .25f), Vector3.Lerp(elbow, hand, .88f)], t => .056f - .014f * t, null, 7); m.Stone(Skin, hand, new(.085f, .085f, .095f), 0, .4f, null, 8);
            var arm = Vector3.Normalize(elbow - shoulder); var off = Vector3.Normalize(across * s + up * .25f - arm * Vector3.Dot(across * s + up * .25f, arm)); var wide = Vector3.Cross(off, arm); m.Sheet(side, (u, v) => shoulder + off * (.080f + .006f * (1 - Fract(v * 5.001f)) - .05f * Pow(u * 2 - 1, 2)) + wide * ((u - .5f) * .27f) + arm * (-.07f + .29f * v), 6, 10, off, (u, v) => new(u * .23f, v * .27f), (_, v) => new(v is > .92f or < .08f ? cord * 1.6f : new Vector3(1), 1));
        }
        // The head. Half a mask of iron, and above it eyes that nobody has closed.
        bool own = seed < 3; m.Tube(Skin, [neck - up * .03f, neck + up * .10f], _ => .052f, new(.8f), 7); m.Tube(cloth, [.. Enumerable.Range(0, 13).Select(i => { float a = i * Tau / 12; return neck + up * (.022f + .012f * Cos(a)) + across * (.072f * Sin(a)) + front * (.066f * Cos(a) + .008f); })], t => .024f + .004f * Sin(t * 40), new(man.Lord ? .5f : .7f), 7);
        In(m, Skull(man), () =>
        {
            if (!own) { m.Stone(Skin, default, new(.158f, .225f, .195f), 0, .12f, null, 12); if (man.Captain || Dice(seed, 42) < .4f) m.Sheet(side, (u, v) => { float a = (u - .5f) * 2.8f, r = .092f + .012f * Exp(-Pow((v - .15f) / .14f, 2)) * Exp(-a * a * 6); return new(Sin(a) * r * .95f, -.015f - .105f * v, Cos(a) * r * (1.10f - .12f * v)); }, 10, 5, Vector3.UnitZ, (u, v) => new(u * .2f, v * .1f), (_, _) => new(1.2f, 1.2f, 1.2f, 1)); else { m.Stone(Skin, new(0, -.022f, .100f), new(.026f, .045f, .034f), 0, .1f, null, 6); m.Stone(Looks.Dark, new(0, -.062f, .088f), new(.040f, .022f, .020f), 0, .1f, null, 6); }
            foreach (int s in (int[])[-1, 1]) { m.Stone(Looks.Dark, new(s * .032f, .012f, .087f), new(.028f, .013f, .016f), 0, .1f, null, 6); m.Stone(Skin, new(s * .032f, .032f, .088f), new(.045f, .014f, .022f), 0, .1f, new(.6f), 6); } }
            if (man.Captain)
            {
                m.Turned(side, new(0, .045f, -.005f), [new(.118f, 0), new(.120f, .02f), new(.112f, .065f), new(.080f, .108f), new(.030f, .128f), new(0, .130f)], new(1.1f), 14); m.Sheet(side, (u, v) => { float a = PI + (u - .5f) * 4.1f, r = .118f + .085f * v + .006f * (1 - Fract(v * 4.001f)); return new(Sin(a) * r, .05f - .12f * v, Cos(a) * r); }, 14, 4, -Vector3.UnitZ + Vector3.UnitY * .4f, (u, v) => new(u * .5f, v * .15f), (_, v) => new(v > .9f ? cord * 1.6f : new Vector3(1), 1), (u, v, _) => { float a = PI + (u - .5f) * 4.1f; return new(Sin(a), .7f, Cos(a)); });
                m.Sheet(side, (u, v) => { float a = (u - .5f) * 2.2f; return new(Sin(a) * (.118f + .035f * v), .060f - .014f * v, Cos(a) * (.118f + .045f * v)); }, 8, 1, Vector3.UnitY, (u, v) => new(u * .2f, v * .04f)); foreach (int s in (int[])[-1, 1]) m.Tube(Gilt, [new(s * .012f, .085f, .118f), new(s * .075f, .15f, .125f), new(s * .105f, .25f, .110f), new(s * .080f, .33f, .10f)], t => .013f * (1 - .8f * t), null, 5);
            }
            else if (man.Pose != 11) m.Turned(man.Lord ? Lacquer : Oxblood, new(0, .055f, -.008f), [new(.212f, -.006f), new(.214f, 0), new(.150f, .040f), new(.070f, .098f), new(.020f, .118f), new(0, .119f)], new(1.1f), 15);
        });
        var wind = Vector3.TransformNormal(Away(man.X, man.Z), back); wind = Vector3.Normalize(wind);
        void Cloth(Look look_, Vector3 top, Vector3 low, float wide, int k, bool sign) { var down = low - top; var sway = Vector3.Normalize(Vector3.Cross(wind, down)); m.Sheet(look_, (u, v) => top + down * v + wind * (wide * u * (1 - .10f * v)) + sway * (.075f * Sin(u * 7 + v * 4 + k) * u + .05f * Sin(v * 9 + k) * u) - down * (.10f * u * Sin(v * 3 + k)), 9, 14, sway, (u, v) => new(u * wide, v * down.Length()), (u, v) => new(sign && Vector2.Distance(new(u, v * down.Length() / wide), new(.52f, .55f)) is < .34f and > .20f || v > .93f ? new Vector3(.16f) : new Vector3(1.0f) * (1 - .25f * v), 1), null, (u, v) => v > .72f && u > .5f && Maker.Wave(u * 4, v * 6 + k, 3260) > .35f); }
        if (man.Flag) { Vector3 a = hip + up * .10f - front * .185f, b = a + (up + new Vector3(0, .25f, 0)) * 1.32f; m.Log(Looks.Bamboo, a, b, .014f, .011f, default, new(.7f), .02f, 6); m.Tube(Looks.Bamboo, [b, b + wind * .40f], _ => .007f, new(.7f), 5); Cloth(man.Lord ? White : Rust_, b, b - (b - a) * .74f, .38f, seed, true); }
        // What the hands hold.
        var along = p.Along == default ? Vector3.UnitZ : Vector3.Normalize(p.Along); Vector3 l = p.HandL, r = p.HandR; { var so = neck - up * .055f; Vector3 Near(Vector3 h, int s) { var o = so + across * (s * .185f); var d = h - o; return d.Length() > .57f ? o + Vector3.Normalize(d) * .57f : h; } l = Near(l, 1); r = Near(r, -1); }
        switch (p.Holds)
        {
            case Arms.Spear: { var way = Vector3.Normalize(l - r); Pike(m, r - way * .85f, way, 3.3f); break; }
            case Arms.Sword: Katana(m, r, along, man.Pose == 3 ? Vector3.UnitY : -Vector3.Normalize(Vector3.Cross(Vector3.Cross(along, Vector3.UnitZ + .001f * Vector3.UnitX), along))); break;
            case Arms.Banner: { var foot = r - along * .55f; var top = foot + along * 4.3f; m.Log(Looks.Bamboo, foot, top, .024f, .017f, default, new(.8f), .02f, 8); m.Tube(Looks.Bamboo, [top - along * .06f, top - along * .06f + wind * .78f], _ => .012f, new(.8f), 6); Cloth(man.Lord ? White : Rust_, top - along * .06f, top - along * 2.5f, .74f, seed, true); break; }
            case Arms.Bow:
            {
                var way = Vector3.Normalize(l - r); var tall = Vector3.Normalize(Vector3.UnitY - way * way.Y); m.Tube(Looks.Black, [.. Enumerable.Range(0, 13).Select(i => { float q = i / 12f * 2 - 1; return l + tall * (q * .92f + .22f) + way * (.10f - .42f * q * q + .06f * Pow(q, 4)); })], t => .010f + .008f * Sin(t * PI), null, 6); Vector3 e0 = l + tall * (.92f + .22f) + way * -.26f, e1 = l + tall * (-.92f + .22f) + way * -.26f; m.Tube(Looks.Thread, [e0, r, e1], _ => .003f, null, 4); Arrow(m, r, way); break;
            }
        }
        m.At = was; m.Steep = 1; if (!ReferenceEquals(m, fine)) fine.At = was;
    }
    /// <summary>A spear from its end along its shaft.</summary>
    private static void Pike(Maker m, Vector3 from, Vector3 way, float length)
    {
        var tip = from + way * length; m.Log(Lacquer, from, tip, .0165f, .0145f, default, new(2.2f, 1.5f, 1.2f), .01f, 7); m.Tube(Gilt, [tip - way * .26f, tip - way * .20f], _ => .021f, null, 7); m.Tube(Looks.Steel, [tip, tip + way * .05f, tip + way * .16f, tip + way * .27f], t => t < .25f ? .012f + .03f * t : .020f * (1 - t) + .001f, null, 4);
    }
    /// <summary>A sword from the hand that is nearer to its guard. <paramref name="spine"/> is the side of its back.</summary>
    private static void Katana(Maker m, Vector3 hand, Vector3 way, Vector3 spine)
    {
        spine = Vector3.Normalize(spine - way * Vector3.Dot(spine, way)); var flat = Vector3.Cross(way, spine); m.Tube(Looks.Black, [hand - way * .20f, hand + way * .06f], _ => .016f, null, 7); m.Tube(Gilt, [hand + way * .062f, hand + way * .070f], _ => .038f, null, 10, null, 0, true); Vector3 At(float t) => hand + way * (.07f + .70f * t) + spine * (.030f * (Pow(t * 2 - 1, 2) - 1) + .02f * t);
        foreach (int s in (int[])[-1, 1]) { int side = s; m.Sheet(Looks.Steel, (u, v) => { float w = .030f * (u > .93f ? Max(0, 1 - (u - .93f) / .07f) : 1); return At(u) + spine * (.004f - w * v) + flat * (side * .0035f * (1 - v)); }, 12, 1, flat * s, (u, v) => new(u * .7f, v * .03f), (_, v) => new(new Vector3(.8f + .5f * v), 1)); }
    }
    private static void Arrow(Maker m, Vector3 nock, Vector3 way)
    {
        m.Tube(Looks.Bamboo, [nock, nock + way * .84f], _ => .0045f, new(.8f), 5); m.Tube(Looks.Steel, [nock + way * .83f, nock + way * .87f, nock + way * .93f], t => .009f * (1 - t) + .0005f, null, 4); var a = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); var b = Vector3.Cross(way, a); for (int i = 0; i < 3; i++) { float t = i * Tau / 3; var o = a * Cos(t) + b * Sin(t); var n = Vector3.Cross(way, o); m.Quad(White, nock + way * .04f, nock + way * .20f, nock + way * .18f + o * .022f, nock + way * .03f + o * .022f, n, new(.8f, .8f, .8f, 1), default, new(.1f, 0), new(.1f, .1f), new(0, .1f)); m.Quad(White, nock + way * .04f, nock + way * .20f, nock + way * .18f + o * .022f, nock + way * .03f + o * .022f, -n, new(.8f, .8f, .8f, 1), default, new(.1f, 0), new(.1f, .1f), new(0, .1f)); }
    }

    /// <summary>What has grown on a man: a foot of ice, and feathers of it that all point away from the door.</summary>
    private static void Rimed(Maker ice, Snow snow, Man man, int seed)
    {
        var away = Away(man.X, man.Z); var side = new Vector3(-away.Z, 0, away.X); var at = new Vector3(man.X, Court + man.Up, man.Z); float turn = Atan2(-away.Z, away.X); var pose = Poses[man.Pose]; bool lies = man.Pose == 11; float tall = lies ? .45f : pose.Hip + .55f;
        ice.Sheet(Snow.Ice, (u, v) => { float a = u * Tau, lee = .5f + .5f * Cos(a), r = v * (.42f + .75f * Pow(lee, 2.5f) + .16f * Maker.Wave(Cos(a) * 2.6f + seed, Sin(a) * 2.6f, 3270)) * (lies ? 1.35f : 1), h = (.36f + .16f * Dice(seed, 44)) * (lies ? .35f : 1) * Pow(1 - v, 1.5f) * (1 + .3f * Maker.Wave(Cos(a) * v * 5 + seed, Sin(a) * v * 5, 3271)); return at + away * (Cos(a) * r) + side * (Sin(a) * r * .8f) + new Vector3(0, h - .02f, 0); }, 26, 7, Vector3.UnitY, (u, v) => new(u, v), (_, v) => new(.4f + .4f * v, .001f, .8f, 1));
        var stand = Stand(man); Vector3 T(Vector3 p) => Vector3.Transform(p, stand); var up = Vector3.Normalize(new Vector3(pose.Lean.X, 1, pose.Lean.Y)); var hip = new Vector3(0, pose.Hip, 0); var neck = hip + up * .5f; int n = 0;
        // Feathers of ice on arms, shoulders and knees.
        void Feathers(Vector3 a, Vector3 b, int many, float long_) { for (int i = 0; i < many; i++) { int k = seed * 60 + n++; var p = T(Vector3.Lerp(a, b, (i + Dice(k, 45)) / many)) + away * .05f; float l = long_ * (.35f + .65f * Pow(Dice(k, 46), 1.5f)); ice.Tube(Snow.Ice, [p - away * .05f, p + away * (l * .5f) - new Vector3(0, .03f * l, 0) + side * (.06f * (Dice(k, 47) - .5f)), p + away * l - new Vector3(0, .22f * l, 0)], t => (.016f + .012f * l) * (1 - .93f * t), new(.8f, .001f, 0), 5); } }
        Feathers(neck + new Vector3(.2f, 0, 0), pose.HandL, 6, .34f); Feathers(neck - new Vector3(.2f, 0, 0), pose.HandR, 6, .34f); Feathers(hip + new Vector3(.18f, 0, 0), hip - new Vector3(.18f, 0, 0), 5, .30f); Feathers(neck + up * .22f + new Vector3(.12f, 0, 0), neck + up * .22f - new Vector3(.12f, 0, 0), 4, .22f);
        // A crust on the side to the door, on breast or back, whichever he turned to it.
        var (root, spine, across, front, _) = Trunk(pose); Matrix4x4.Invert(stand, out var back); var wind = Vector3.TransformNormal(-away, back); float from = Atan2(Vector3.Dot(wind, across), Vector3.Dot(wind, front)); 
var iced = ice.At; ice.At = stand * iced; if (!lies) ice.Sheet(Snow.Ice, (u, v) => { float a = from + (u - .5f) * 3.0f, q = 1.04f * (1 - v), off = new Vector2(2 * u - 1, 2 * v - 1).Length() + .42f * Maker.Wave(u * 5 + seed * 3, v * 3, 3273) + .16f * Maker.Wave(u * 13, v * 8 + seed, 3274), thick = .046f * Smooth(.95f, .25f, off) * (1 + .5f * Maker.Wave(u * 9 + seed, v * 3, 3272)) - .030f * Smooth(.70f, 1.0f, off); float r = Chest(Math.Clamp(q, 0, 1)) + .004f + thick; return root + across * (Sin(a) * r * 1.10f) + spine * (.02f + .42f * q) + front * (Cos(a) * r * (.84f + .05f * Cos(a))); }, 18, 14, new Vector3(0, .001f, 0) + across * Sin(from) + front * Cos(from), (u, v) => new(u, v), (_, v) => new(.55f, 0, 0, 1)); ice.At = iced;
    }
}
