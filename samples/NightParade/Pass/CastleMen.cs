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
    /// <summary>A narrow waist and a broad breast, so that one sees from afar where he turns.</summary>
    private static float Chest(float v) => v < .30f ? float.Lerp(.150f, .146f, v / .30f) : v < .78f ? float.Lerp(.146f, .222f, Easing.Smooth((v - .30f) / .48f)) : float.Lerp(.222f, .188f, (v - .78f) / .22f);

    /// <summary>A limb that swells and narrows on its way, closed at both ends. The size is how wide (X) and how deep (Y) it is there, and <paramref name="front"/> is where its deep side looks.</summary>
    internal static void Limb(Maker m, Look look, Vector3 a, Vector3 b, Vector3 front, Func<float, Vector2> size, Vector3 tint, int sides = 8, int rows = 6, Vector3 bow = default)
    {
        var way = Vector3.Normalize(b - a); var z = Vector3.Normalize(front - way * Vector3.Dot(front, way)); var x = Vector3.Cross(z, way); float l = Vector3.Distance(a, b);
        m.Sheet(look, (u, v) => { var r = size(v); float t = u * Tau; return Vector3.Lerp(a, b, v) + bow * Sin(v * PI) + x * (Sin(t) * r.X) + z * (Cos(t) * r.Y); }, sides, rows, z, (u, v) => new(u * .5f, v * l), (_, v) => new(tint * (1.12f - .3f * v), 1), (u, v, _) => { float t = u * Tau; float d = (size(Min(1, v + .05f)).X - size(Max(0, v - .05f)).X) / (.1f * l); return Vector3.Normalize(x * Sin(t) + z * Cos(t) - way * Math.Clamp(d, -1.5f, 1.5f)); });
    }
    /// <summary>A few large plates that hang one over the other from <paramref name="top"/>, bent round what they cover. The lower edge of each stands off, and a cord runs along it.</summary>
    private static void Plates(Maker m, Look look, Vector3 cord, Vector3 top, Vector3 across, Vector3 down, Vector3 off, float wide, float tall, float bend, float flare, int many, float grows = 0)
    {
        for (int k = 0; k < many; k++)
        {
            float from = (float)k / many, to = (k + 1.22f) / many; int n = k;
            m.Sheet(look, (u, v) => { float q = float.Lerp(from, Min(to, 1.02f), v), s = u * 2 - 1, w = wide * (1 + grows * q); return top + across * (s * w / 2) + down * (tall * q) + off * (flare * q * q + .020f * v - bend * s * s - .004f * n); }, 4, 3, off, (u, v) => new(u * wide, v * tall / many), (u, v) => new(v > .80f ? cord : new Vector3(1.25f - .35f * v) * (1 - .10f * (n & 1)), 1));
        }
    }
    /// <summary>A hand in iron and leather. Closed it is a fist with a thumb over it, open its fingers stand apart.</summary>
    private static void Hand(Maker m, Look side, Vector3 at, Vector3 way, Vector3 grip, bool closed)
    {
        way = Vector3.Normalize(way); grip = Vector3.Normalize(grip - way * Vector3.Dot(grip, way) + Vector3.UnitX * .001f); var back = Vector3.Cross(grip, way); var skin = new Vector3(.95f);
        Limb(m, Skin, at - way * .055f, at + way * .040f, back, t => new Vector2(.050f, .034f) * (.72f + .42f * Sin(t * 2.4f)), skin, 8, 4);
        for (int i = 0; i < 4; i++) { var root = at + way * .030f + grip * (.036f - .024f * i); if (closed) m.Tube(Skin, [root, root + way * .034f - back * .016f, root + way * .020f - back * .056f, root - way * .008f - back * .052f], t => .0155f - .003f * t, skin, 5, null, 0, true); else m.Tube(Skin, [root, root + way * (.045f + .008f * (i is 1 or 2 ? 1 : 0)) + grip * (.008f * (1.5f - i)), root + way * .085f + grip * (.022f * (1.5f - i)) - back * .022f], t => .0145f - .007f * t, skin, 5, null, 0, true); }
        m.Tube(Skin, closed ? [at + grip * .045f, at + grip * .058f + way * .030f - back * .030f, at + grip * .030f + way * .036f - back * .062f] : [at + grip * .040f, at + grip * .080f + way * .022f, at + grip * .098f + way * .055f - back * .015f], t => .0185f - .006f * t, skin, 5, null, 0, true);
        m.Sheet(side, (u, v) => { float s = u * 2 - 1; return at + way * (-.060f + .098f * v) + grip * (s * (.050f + .008f * v)) + back * (.046f - .020f * s * s - .010f * v); }, 4, 2, back, (u, v) => new(u * .1f, v * .1f), (_, _) => new(1.3f, 1.3f, 1.3f, 1));
    }

    private static void Soldier(Maker m, Maker fine, Man man, int seed)
    {
        // Two armies that one tells apart by the outline alone: the lord's are tall, dark and pointed, those from outside are broad and rust brown below flat hats.
        var p = Poses[man.Pose]; bool lord = man.Lord; var side = lord ? Lacquer : Oxblood; var cloth = lord ? Looks.Hemp : Looks.Indigo; var cord = lord ? new Vector3(9f, 11f, 13f) : new(3.8f, 5.6f, 3.6f); var dye = lord ? new Vector3(.46f, .50f, .62f) : new(.80f, .82f, .72f); var was = m.At; m.At = Matrix4x4.CreateScale(.97f + .08f * Dice(seed, 40)) * Stand(man) * was; if (!ReferenceEquals(m, fine)) fine.At = m.At; m.Steep = man.Pose == 11 ? .15f : .30f; Matrix4x4.Invert(Stand(man), out var back);
        var (hip, up, across, front, neck) = Trunk(p); float broad = lord ? .94f : 1.08f;
        Matrix4x4 Frame(Vector3 at, Vector3 x, Vector3 y, Vector3 z) => new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, at.X, at.Y, at.Z, 1);
        // Legs: trousers that bag over the knee and are bound below it, a plate with an edge on the shin, a broad sandal.
        foreach (int s in (int[])[-1, 1])
        {
            var from = hip + across * (s * .095f); var foot = (s > 0 ? p.FootL : p.FootR) + new Vector3(0, .07f, 0); var knee = Bent(from, foot, .43f, .43f, new(s * .25f, .1f, 1)); var ahead = new Vector3(s * .22f, 0, 1); var shin = Vector3.Normalize(foot - knee);
            Limb(m, cloth, from + new Vector3(0, .06f, 0), knee + shin * .10f, ahead, t => new Vector2(1, 1.08f) * ((t < .62f ? float.Lerp(.120f, .158f, Easing.Smooth(t / .62f)) : float.Lerp(.158f, .060f, Pow((t - .62f) / .38f, 1.7f))) * broad), dye, 9, 8);
            m.Tube(Looks.Rope, [.. Enumerable.Range(0, 8).Select(i => { float a = i * Tau / 7; var z = Vector3.Normalize(ahead - shin * Vector3.Dot(ahead, shin)); var x = Vector3.Cross(z, shin); return knee + shin * .085f + (x * Sin(a) + z * Cos(a)) * .070f; })], _ => .014f, new(.8f), 5);
            Limb(m, cloth, knee + shin * .07f, foot, ahead, t => new Vector2(1, 1.15f) * (t < .3f ? float.Lerp(.058f, .074f, t / .3f) : float.Lerp(.074f, .042f, (t - .3f) / .7f)), dye * .8f, 7, 4);
            { var z = Vector3.Normalize(ahead - shin * Vector3.Dot(ahead, shin)); var x = Vector3.Cross(z, shin); float calf = Vector3.Distance(knee, foot); m.Sheet(side, (u, v) => { float q = u * 2 - 1, w = float.Lerp(.082f, .050f, v); return knee + shin * (calf * (.02f + .84f * v) - .05f * (1 - v) * (1 - Abs(q))) + x * (q * w) + z * ((.105f - .034f * v) * (1 - .55f * q * q) + .012f * (1 - Abs(q))); }, 4, 3, z, (u, v) => new(u * .2f, v * .35f), (u, v) => new(v > .9f ? cord * .7f : new Vector3(1.5f - .7f * v), 1)); }
            var toe = Vector3.Normalize(ahead); var sole = foot + new Vector3(0, -.052f, 0); Limb(m, Looks.Straw, sole - toe * .10f, sole + toe * .20f, Vector3.UnitY, t => new Vector2(.040f + .030f * Sin(t * 2.6f), .016f), new(.75f), 8, 5); Limb(m, cloth, foot - toe * .055f, foot + toe * .165f + new Vector3(0, -.030f, 0), Vector3.UnitY, t => new Vector2(.036f + .020f * Sin(t * 2.7f), .046f - .024f * t), dye * .75f, 7, 4); m.Tube(Looks.Rope, [foot + toe * .16f + new Vector3(0, -.02f, 0), foot + toe * .05f + new Vector3(0, .030f, 0), foot - toe * .05f + new Vector3(0, .02f, 0)], _ => .010f, null, 4);
        }
        var body = Frame(hip, across * broad, up, front);
        In(m, body, () =>
        {
            // The coat below the plates, then the breast in three large steps, then the shoulders.
            m.Sheet(cloth, (u, v) => { float a = u * Tau, r = .150f + .125f * v + .018f * Sin(a * 5 + seed) * v; return new(Sin(a) * r * 1.12f, .06f - .33f * v, Cos(a) * r * .92f); }, 15, 3, Vector3.UnitZ, (u, v) => new(u * 1.3f, v * .4f), (_, v) => new(dye * (.95f - .35f * v), 1), (u, v, _) => new(Sin(u * Tau), .1f, Cos(u * Tau)));
            for (int k = 0; k < 3; k++) { float low = k * .145f, high = low + .165f; int n = k; m.Sheet(side, (u, v) => { float a = u * Tau, q = float.Lerp(low, high, v), r = Chest(q / .45f) + .024f * (1 - v); float dip = n == 2 ? -.055f * Pow(Max(0, Cos(a)), 6) * v : 0; return new(Sin(a) * r * 1.12f, .02f + q + dip, Cos(a) * r * (.88f + .06f * Cos(a))); }, 14, 3, Vector3.UnitZ, (u, v) => new(u * 1.1f, v * .15f), (u, v) => new(v < .22f ? cord : new Vector3(.9f + .5f * v), 1), (u, v, _) => new(Sin(u * Tau), .25f, Cos(u * Tau))); }
            m.Sheet(cloth, (u, v) => { float a = u * Tau, r = float.Lerp(.196f, .070f, Pow(v, .8f)); return new(Sin(a) * r * 1.15f, .455f + .075f * v, Cos(a) * r * .84f); }, 12, 3, Vector3.UnitY, (u, v) => new(u, v * .2f), (_, _) => new(dye, 1));
            // A sash as thick as an arm, with its knot at the side.
            var sash = lord ? new Vector3(1.25f, 1.3f, 1.4f) : new(1.05f, .86f, .55f); m.Sheet(Looks.Hemp, (u, v) => { float a = u * Tau, r = .160f + .030f * Sin(v * PI); return new(Sin(a) * r * 1.12f, -.012f + .100f * v + .018f * Sin(a), Cos(a) * r * .94f); }, 14, 4, Vector3.UnitZ, (u, v) => new(u * 1.1f, v * .06f), (_, v) => new(sash * (.7f + .5f * v), 1)); Limb(m, Looks.Hemp, new(-.17f, .05f, .11f), new(-.20f, -.24f, .20f), Vector3.UnitZ, t => new Vector2(.022f + .030f * t, .012f), sash * .95f, 6, 4);
            // Two swords in it, one clearly the longer. Whoever has drawn wears an empty sheath.
            for (int k = 0; k < (man.Captain ? 2 : 1); k++) { Vector3 a = new(.185f, .07f - .03f * k, .13f), b = new(.30f + .05f * k, -.02f - .08f * k, k == 0 ? -.70f : -.34f); m.Tube(Looks.Black, [a, (a * 2 + b) / 3 + new Vector3(0, .045f, 0), (a + b * 2) / 3 + new Vector3(0, .045f, 0), b], t => .024f - .005f * t, null, 6, null, 0, true); if (man.Pose is not (2 or 3 or 8) || k > 0) { var w = Vector3.Normalize(a - b); m.Tube(Gilt, [a + w * .004f, a + w * .016f], _ => .046f, null, 8, null, 0, true); m.Tube(Looks.Hemp, [a + w * .012f, a + w * (k == 0 ? .15f : .10f), a + w * (k == 0 ? .28f : .17f)], t => .021f - .010f * Sin(t * PI) * .6f, new(.8f), 6, null, 0, true); } }
            // Five long plates over the thighs. They swing apart, so the light falls through between them.
            for (int i = 0; i < 6; i++) { float mid = (i + .5f) / 6 * Tau, swing = .07f * (Dice(seed * 7 + i, 41) - .25f); var o = new Vector3(Sin(mid), 0, Cos(mid)); Plates(m, side, cord, new(o.X * .185f * 1.12f, .035f, o.Z * .185f * .95f), new(o.Z, 0, -o.X), -Vector3.UnitY, o, .175f, .30f + .05f * Dice(seed + i, 43), .018f, .125f + swing, 3, .32f); }
        });
        // Arms: a wide sleeve, an iron forearm and large hands. The plates on the shoulders are the widest thing on him.
        foreach (int s in (int[])[-1, 1])
        {
            var shoulder = neck - up * .055f + across * (s * .185f * broad); var hand = s > 0 ? p.HandL : p.HandR; var far = hand - shoulder; if (far.Length() > .57f) hand = shoulder + Vector3.Normalize(far) * .57f; var elbow = Bent(shoulder, hand, .29f, .28f, man.Pose == 2 ? new Vector3(s, .1f, .25f) : new Vector3(s * .7f, -.8f, -.35f)); var arm = Vector3.Normalize(elbow - shoulder); var fore = Vector3.Normalize(hand - elbow); var out_ = across * s + up * .1f;
            Limb(m, cloth, shoulder - arm * .05f, elbow + arm * .055f, out_, t => new Vector2(1, .92f) * (t < .7f ? float.Lerp(.072f, .098f, Easing.Smooth(t / .7f)) : float.Lerp(.098f, .046f, Pow((t - .7f) / .3f, 1.6f))), dye * 1.05f, 8, 7);
            Limb(m, cloth, elbow - fore * .04f, hand - fore * .02f, out_, t => new Vector2(1, .9f) * (t < .35f ? float.Lerp(.050f, .070f, t / .35f) : float.Lerp(.070f, .036f, (t - .35f) / .65f)), dye * .85f, 7, 5);
            { var o = Vector3.Normalize(out_ - fore * Vector3.Dot(out_, fore)); var x = Vector3.Cross(fore, o); float reach = Vector3.Distance(elbow, hand); m.Sheet(side, (u, v) => { float q = u * 2 - 1, w = float.Lerp(.070f, .048f, v); return elbow + fore * (reach * (.08f + .74f * v)) + x * (q * w) + o * ((.088f - .030f * v) * (1 - .6f * q * q)); }, 4, 3, o, (u, v) => new(u * .15f, v * .22f), (_, v) => new(v is > .86f or < .12f ? cord * .8f : new Vector3(1.2f), 1)); }
            // Whoever holds something closes his hand round it.
            var held = p.Holds is Arms.Sword or Arms.Banner ? Vector3.Normalize(p.Along) : p.Holds == Arms.Spear ? Vector3.Normalize(p.HandL - p.HandR) : up; bool closed = p.Holds is Arms.Spear || p.Holds is Arms.Bow || p.Holds is Arms.Sword or Arms.Banner && Vector3.Distance(p.HandL, p.HandR) < .45f || p.Holds is Arms.Sword or Arms.Banner && s < 0 || man.Pose is 10 or 12; var points = Vector3.Normalize(fore + Vector3.Cross(held, out_) * .001f); if (Abs(Vector3.Dot(points, held)) > .9f) points = Vector3.Normalize(points + front * .6f); Hand(m, side, hand, points, held, closed);
            var off = Vector3.Normalize(across * s + up * .30f - arm * Vector3.Dot(across * s + up * .30f, arm)); var wide = Vector3.Cross(off, arm); Plates(m, side, cord, shoulder + off * .085f - arm * .085f, wide, arm, off, .275f, .335f, .062f, .085f, 4, .16f);
        }
        // The head. Those without a face of their own have one of few planes: brows, nose and jaw, or a half mask of iron with a moustache.
        bool own = seed < 3; m.Tube(Skin, [neck - up * .04f, neck + up * .10f], t => .064f - .010f * t, new(.8f), 7); m.Tube(Looks.Hemp, [.. Enumerable.Range(0, 11).Select(i => { float a = i * Tau / 10; return neck + up * (.022f + .016f * Cos(a)) + across * (.082f * Sin(a)) + front * (.076f * Cos(a) + .008f); })], t => .030f + .008f * Sin(t * 20 + seed), lord ? new(.75f, .8f, .95f) : new(.95f, .72f, .48f), 6);
        In(m, (own ? Matrix4x4.Identity : Matrix4x4.CreateScale(1.14f)) * Skull(man), () =>
        {
            if (!own)
            {
                bool mask = man.Captain || Dice(seed, 42) < .45f; var dark = new Vector3(.35f); m.Stone(Skin, new(0, .02f, -.01f), new(.160f, .190f, .190f), 0, .1f, null, 10); Limb(m, Skin, new(0, .03f, .035f), new(0, -.118f, .058f), Vector3.UnitZ, t => new Vector2(.070f - .034f * t * t, .050f - .018f * t), new(1), 8, 5);
                if (mask) { m.Sheet(side, (u, v) => { float q = u * 2 - 1, w = .080f - .030f * v; return new(q * w, -.020f - .115f * v, .100f + .016f * Sin(v * 3) - .075f * q * q + .018f * (1 - Abs(q)) * (1 - v)); }, 6, 4, Vector3.UnitZ, (u, v) => new(u * .2f, v * .1f), (_, v) => new(new Vector3(1.6f - .6f * v), 1)); foreach (int s in (int[])[-1, 1]) m.Tube(Looks.Hemp, [new(s * .008f, -.050f, .126f), new(s * .045f, -.062f, .112f), new(s * .078f, -.100f, .082f)], t => .012f * (1 - .85f * t), new(1.2f), 5, null, 0, true); m.Sheet(Looks.Dark, (u, v) => new((u - .5f) * .060f, -.068f - .020f * v, .124f - .05f * Abs(u - .5f)), 2, 1, Vector3.UnitZ, (u, v) => new(u * .1f, v * .1f)); }
                else { Limb(m, Skin, new(0, .024f, .085f), new(0, -.034f, .112f), Vector3.UnitZ, t => new Vector2(.011f + .012f * t, .012f + .010f * t), new(1.1f), 6, 3); m.Sheet(Looks.Dark, (u, v) => new((u - .5f) * .052f, -.066f - .022f * v - .012f * Abs(u - .5f), .099f - .04f * Abs(u - .5f)), 2, 1, Vector3.UnitZ, (u, v) => new(u * .1f, v * .1f)); }
                foreach (int s in (int[])[-1, 1]) { m.Sheet(Looks.Dark, (u, v) => new(s * (.018f + .036f * u), .000f + .018f * v + .006f * u, .093f - .018f * u * u), 2, 1, Vector3.UnitZ, (u, v) => new(u * .1f, v * .1f)); m.Tube(Looks.Dark, [new(s * .012f, .024f, .098f), new(s * .038f, .040f, .094f), new(s * .068f, .032f, .072f)], t => .0095f * (1 - .5f * t), null, 5, null, 0, true); }
            }
            if (man.Captain)
            {
                // A bowl, a brim, a neck guard like a skirt, and before all of it horns that one sees across the court. The lord's captains bear a moon.
                m.Turned(side, new(0, .045f, -.005f), [new(.122f, 0), new(.128f, .03f), new(.118f, .080f), new(.080f, .125f), new(.030f, .146f), new(0, .148f)], new(1.4f), 12); for (int k = 0; k < 3; k++) { int n = k; m.Sheet(side, (u, v) => { float a = PI + (u - .5f) * 4.2f, r = .122f + .040f * n + .052f * v; return new(Sin(a) * r, .065f - .050f * n - .060f * v, Cos(a) * r); }, 12, 2, Vector3.UnitY, (u, v) => new(u * .5f, v * .1f), (_, v) => new(v > .7f ? cord : new Vector3(1.2f), 1), (u, _, _) => { float a = PI + (u - .5f) * 4.2f; return Vector3.Normalize(new Vector3(Sin(a), .8f, Cos(a))); }); }
                foreach (int s in (int[])[-1, 1]) m.Sheet(side, (u, v) => new(s * (.112f + .070f * u), .055f - .075f * v + .045f * u, .075f - .02f * u - .06f * v), 2, 2, Vector3.UnitZ, (u, v) => new(u * .1f, v * .1f), (u, _) => new(u > .7f ? cord : new Vector3(1.3f), 1));
                m.Sheet(side, (u, v) => { float a = (u - .5f) * 2.3f; return new(Sin(a) * (.122f + .045f * v), .066f - .018f * v, Cos(a) * (.122f + .070f * v)); }, 8, 1, Vector3.UnitY, (u, v) => new(u * .2f, v * .04f), (_, v) => new(v > .5f ? cord : new Vector3(1.2f), 1));
                float sweep = lord ? 1.45f : 1; foreach (int s in (int[])[-1, 1]) m.Sheet(Gilt, (u, v) => { float a = u * 1.75f, r = lord ? .200f : .30f; float w = (.052f * (1 - u) + .004f) * (v - .5f); var way = new Vector2(Sin(a), 1 - Cos(a)); return lord ? new(s * (Sin(a * sweep) * r + w * Sin(a * sweep)), .135f + (1 - Cos(a * sweep)) * r * .95f - w * Cos(a * sweep), .125f - .02f * u) : new(s * (.020f + r * .62f * way.X + w), .105f + r * 1.15f * Pow(u, 1.25f), .128f - .03f * u); }, 8, 2, Vector3.UnitZ, (u, v) => new(u * .3f, v * .05f), (_, v) => new(new Vector3(.8f + .7f * v), 1));
                m.Turned(Gilt, new(0, .118f, .118f), [new(.030f, 0), new(.026f, .012f), new(0, .016f)], null, 7, Quaternion.CreateFromAxisAngle(Vector3.UnitX, PI / 2));
            }
            else if (man.Pose != 11)
            {
                if (lord) m.Turned(side, new(0, .050f, -.008f), [new(.196f, -.036f), new(.202f, -.026f), new(.150f, .040f), new(.092f, .118f), new(.040f, .205f), new(.012f, .240f), new(0, .243f)], new(1.5f), 11); else m.Turned(side, new(0, .070f, -.008f), [new(.275f, -.040f), new(.282f, -.028f), new(.200f, .012f), new(.105f, .050f), new(.040f, .084f), new(0, .092f)], new(1.4f), 12);
                m.Turned(Looks.Hemp, new(0, lord ? .078f : .070f, -.008f), lord ? [new(.171f, 0), new(.164f, .014f), new(.156f, .012f)] : [new(.215f, .008f), new(.206f, .020f), new(.196f, .016f)], lord ? new(1.2f) : new(1.3f, 1f, .5f), 11); foreach (int s in (int[])[-1, 1]) m.Tube(Looks.Rope, [new(s * .112f, .055f, .0f), new(s * .088f, -.05f, .05f), new(s * .012f, -.135f, .082f)], _ => .008f, null, 4);
            }
        });
        var wind = Vector3.TransformNormal(Away(man.X, man.Z), back); wind = Vector3.Normalize(wind);
        void Cloth(Look look_, Vector3 top, Vector3 low, float wide, int k, bool sign) { var down = low - top; var sway = Vector3.Normalize(Vector3.Cross(wind, down)); m.Sheet(look_, (u, v) => top + down * v + wind * (wide * u * (1 - .10f * v)) + sway * (.085f * Sin(u * 6 + v * 4 + k) * u + .05f * Sin(v * 7 + k) * u) - down * (.10f * u * Sin(v * 3 + k)), 6, 9, sway, (u, v) => new(u * wide, v * down.Length()), (u, v) => new(sign && Vector2.Distance(new(u, v * down.Length() / wide), new(.52f, .55f)) is < .34f and > .20f || v > .93f ? new Vector3(.16f) : new Vector3(1.0f) * (1 - .25f * v), 1), null, (u, v) => v > .72f && u > .5f && Maker.Wave(u * 4, v * 6 + k, 3260) > .35f); }
        if (man.Flag) { Vector3 a = hip + up * .10f - front * .205f, b = a + (up + new Vector3(0, .25f, 0)) * 1.42f; m.Log(Looks.Bamboo, a, b, .020f, .013f, default, new(.7f), .02f, 6); m.Tube(Looks.Bamboo, [b, b + wind * .46f], _ => .010f, new(.7f), 5); Cloth(lord ? White : Rust_, b, b - (b - a) * .74f, .44f, seed, true); }
        // What the hands hold.
        var along = p.Along == default ? Vector3.UnitZ : Vector3.Normalize(p.Along); Vector3 l = p.HandL, r = p.HandR; { var so = neck - up * .055f; Vector3 Near(Vector3 h, int s) { var o = so + across * (s * .185f * broad); var d = h - o; return d.Length() > .57f ? o + Vector3.Normalize(d) * .57f : h; } l = Near(l, 1); r = Near(r, -1); }
        switch (p.Holds)
        {
            case Arms.Spear: { var way = Vector3.Normalize(l - r); Pike(m, r - way * .85f, way, 3.3f); break; }
            case Arms.Sword: Katana(m, r, along, man.Pose == 3 ? Vector3.UnitY : -Vector3.Normalize(Vector3.Cross(Vector3.Cross(along, Vector3.UnitZ + .001f * Vector3.UnitX), along))); break;
            case Arms.Banner: { var foot = r - along * .55f; var top = foot + along * 4.3f; m.Log(Looks.Bamboo, foot, top, .034f, .020f, default, new(.8f), .02f, 8); m.Tube(Looks.Bamboo, [top - along * .06f, top - along * .06f + wind * .78f], _ => .016f, new(.8f), 6); Cloth(lord ? White : Rust_, top - along * .06f, top - along * 2.5f, .74f, seed, true); break; }
            case Arms.Bow:
            {
                var way = Vector3.Normalize(l - r); var tall = Vector3.Normalize(Vector3.UnitY - way * way.Y); m.Tube(Looks.Black, [.. Enumerable.Range(0, 13).Select(i => { float q = i / 12f * 2 - 1; return l + tall * (q * .92f + .22f) + way * (.10f - .42f * q * q + .06f * Pow(q, 4)); })], t => .010f + .016f * Sin(t * PI), null, 6); Vector3 e0 = l + tall * (.92f + .22f) + way * -.26f, e1 = l + tall * (-.92f + .22f) + way * -.26f; m.Tube(Looks.Thread, [e0, r, e1], _ => .004f, null, 4); Arrow(m, r, way); break;
            }
        }
        m.At = was; m.Steep = 1; if (!ReferenceEquals(m, fine)) fine.At = was;
    }
    /// <summary>A spear from its end along its shaft.</summary>
    private static void Pike(Maker m, Vector3 from, Vector3 way, float length)
    {
        var tip = from + way * length; m.Log(Lacquer, from, tip, .0225f, .0165f, default, new(2.2f, 1.5f, 1.2f), .01f, 7); m.Tube(Gilt, [tip - way * .26f, tip - way * .20f], _ => .030f, null, 7); m.Tube(Looks.Steel, [tip, tip + way * .06f, tip + way * .19f, tip + way * .34f], t => t < .25f ? .016f + .07f * t : .040f * (1 - t) + .001f, null, 4);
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
        /* Whoever takes a step has left this behind. */ if (man.Pose <= FirstDrill) ice.Sheet(Snow.Ice, (u, v) => { float a = u * Tau, lee = .5f + .5f * Cos(a), r = v * (.42f + .75f * Pow(lee, 2.5f) + .16f * Maker.Wave(Cos(a) * 2.6f + seed, Sin(a) * 2.6f, 3270)) * (lies ? 1.35f : man.Lord ? 1.45f : 1), h = (.36f + .16f * Dice(seed, 44)) * (lies ? .35f : 1) * Pow(1 - v, 1.5f) * (1 + .3f * Maker.Wave(Cos(a) * v * 5 + seed, Sin(a) * v * 5, 3271)); return at + away * (Cos(a) * r) + side * (Sin(a) * r * .8f) + new Vector3(0, h - .02f, 0); }, 15, 4, Vector3.UnitY, (u, v) => new(u, v), (_, v) => new(.4f + .4f * v, .001f, .8f, 1));
        var stand = Stand(man); Vector3 T(Vector3 p) => Vector3.Transform(p, stand); var up = Vector3.Normalize(new Vector3(pose.Lean.X, 1, pose.Lean.Y)); var hip = new Vector3(0, pose.Hip, 0); var neck = hip + up * .5f; int n = 0;
        // Feathers of ice on arms, shoulders and knees.
        // Few and heavy: each stands on a thick root, bends once and ends in a point, and one of them is always much longer than its neighbours.
        void Feathers(Vector3 a, Vector3 b, int many, float long_) { int most = (int)(Dice(seed * 60 + n, 49) * many); for (int i = 0; i < many; i++) { int k = seed * 60 + n++; var p = T(Vector3.Lerp(a, b, (i + .2f + .6f * Dice(k, 45)) / many)) + away * .03f; float l = long_ * (i == most ? 1.45f : .35f + .35f * Dice(k, 46)); ice.Tube(Snow.Ice, [p - away * .08f, p + away * (l * .22f) + new Vector3(0, .02f * l, 0), p + away * (l * .6f) - new Vector3(0, .05f * l, 0) + side * (.10f * l * (Dice(k, 47) - .5f)), p + away * l - new Vector3(0, .26f * l, 0)], t => (.022f + .085f * l) * (1.02f - t) * (1 - .35f * t), new(.8f, .001f, 0), 5); } }
        Feathers(neck + new Vector3(.2f, 0, 0), pose.HandL, 3, .36f); Feathers(neck - new Vector3(.2f, 0, 0), pose.HandR, 3, .36f); Feathers(hip + new Vector3(.18f, 0, 0), hip - new Vector3(.18f, 0, 0), 3, .34f); if (!lies) Feathers(neck + up * .22f + new Vector3(.12f, 0, 0), neck + up * .22f - new Vector3(.12f, 0, 0), 2, .26f);
        // The dark men stand on dark ice. Snow round their feet and on their shoulders lifts them off it.
        if (man.Lord && !lies)
        {
            snow.Sheet(14, 4, (u, v) => { float a = u * Tau, lee = .5f + .5f * Cos(a), r = v * (.62f + 1.05f * Pow(lee, 2) + .18f * Maker.Wave(Cos(a) * 2 + seed, Sin(a) * 2, 3275)); return at + away * (Cos(a) * r) + side * (Sin(a) * r * .85f) + new Vector3(0, (.30f + .12f * Dice(seed, 50)) * Pow(Max(0, Cos(v * PI / 2)), 1.6f) - .03f * v, 0); });
            foreach (int s in (int[])[-1, 1]) { var p = T(neck + new Vector3(s * .23f, .015f, 0)); snow.Sheet(8, 3, (u, v) => { float a = u * Tau; return p + new Vector3(Cos(a) * .17f * v, .085f * Sqrt(Max(0, 1 - v * v)) - .05f * v, Sin(a) * .15f * v) + away * (.04f * v); }); }
        }
        // A crust on the side to the door, on breast or back, whichever he turned to it.
        var (root, spine, across, front, _) = Trunk(pose); Matrix4x4.Invert(stand, out var back); var wind = Vector3.TransformNormal(-away, back); float from = Atan2(Vector3.Dot(wind, across), Vector3.Dot(wind, front)); 
var iced = ice.At; ice.At = stand * iced; if (!lies) ice.Sheet(Snow.Ice, (u, v) => { float a = from + (u - .5f) * 3.0f, q = 1.04f * (1 - v), off = new Vector2(2 * u - 1, 2 * v - 1).Length() + .42f * Maker.Wave(u * 5 + seed * 3, v * 3, 3273) + .16f * Maker.Wave(u * 13, v * 8 + seed, 3274), thick = .046f * Smooth(.95f, .25f, off) * (1 + .5f * Maker.Wave(u * 9 + seed, v * 3, 3272)) - .030f * Smooth(.70f, 1.0f, off); float r = Chest(Math.Clamp(q, 0, 1)) + .022f + thick; return root + across * (Sin(a) * r * 1.10f) + spine * (.02f + .42f * q) + front * (Cos(a) * r * (.84f + .05f * Cos(a))); }, 11, 8, new Vector3(0, .001f, 0) + across * Sin(from) + front * Cos(from), (u, v) => new(u, v), (_, v) => new(.55f, 0, 0, 1)); ice.At = iced;
    }
}
