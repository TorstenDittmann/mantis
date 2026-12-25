using System.Numerics;
using static System.MathF;

namespace MantisProject;

/// <summary>What Lake leaves behind: his spectacles, and one boot that lies in the rip, laced, as if the foot had been drawn out of it.</summary>
internal static class Relics
{
    /// <summary>Where they lie, from the middle of the tent of <see cref="Plan.Lab"/>. The rip is in the wall to the east.</summary>
    public static readonly Matrix4x4 BootAt = Matrix4x4.CreateRotationZ(1.36f) * Matrix4x4.CreateRotationY(2.2f) * Matrix4x4.CreateTranslation(1.90f, .085f, -1.28f), GlassesAt = Matrix4x4.CreateRotationY(.7f) * Matrix4x4.CreateRotationX(.05f) * Matrix4x4.CreateTranslation(1.16f, .075f, .92f);

    /// <summary>A leather boot that stands: the toe to -Z, 31 cm long and 34 high.</summary>
    public static Maker Boot()
    {
        var m = new Maker(); Vector3 hide = Maker.Tone(0x7a5638), dark = Maker.Tone(0x1d1813), lace = Maker.Tone(0xb39f7c);
        // Along the middle of the foot, up over the ankle and to the top. Half the width and half the height of each ring stand in the last two numbers.
        (Vector3 At, float Wide, float High, float Lean)[] rings =
        [
            (new(.004f, .040f, -.205f), .010f, .012f, 0), (new(.004f, .044f, -.196f), .030f, .024f, 0), (new(.004f, .047f, -.172f), .043f, .032f, 0), (new(.003f, .050f, -.130f), .049f, .038f, .05f), (new(.001f, .056f, -.080f), .047f, .046f, .18f), (new(0, .070f, -.030f), .043f, .058f, .42f),
            (new(0, .092f, .010f), .042f, .068f, .80f), (new(0, .128f, .036f), .043f, .062f, 1.15f), (new(0, .170f, .044f), .044f, .054f, 1.42f), (new(0, .215f, .046f), .048f, .054f, 1.55f), (new(.002f, .262f, .047f), .053f, .058f, 1.57f), (new(.004f, .310f, .049f), .057f, .062f, 1.57f), (new(.005f, .338f, .050f), .059f, .064f, 1.57f),
        ];
        Vector3 Hull(float v, float turn, float grow)
        {
            float x = v * (rings.Length - 1); int i = Math.Clamp((int)x, 0, rings.Length - 2); float t = x - i; var (p, q, r, s) = (rings[Math.Max(0, i - 1)], rings[i], rings[i + 1], rings[Math.Min(rings.Length - 1, i + 2)]); float Mix(float a, float b, float c, float d) => .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
            var at = new Vector3(Mix(p.At.X, q.At.X, r.At.X, s.At.X), Mix(p.At.Y, q.At.Y, r.At.Y, s.At.Y), Mix(p.At.Z, q.At.Z, r.At.Z, s.At.Z)); float wide = Mix(p.Wide, q.Wide, r.Wide, s.Wide) + grow, high = Mix(p.High, q.High, r.High, s.High) + grow, lean = Mix(p.Lean, q.Lean, r.Lean, s.Lean); var (sn, cs) = SinCos(turn);
            // Folds where it bends at the ankle and over the toes, and a shaft that has sunk to one side.
            float fold = .0035f * Sin(v * 95) * Exp(-Pow((v - .60f) / .09f, 2)) + .0022f * Sin(v * 130 + turn * 2) * Exp(-Pow((v - .27f) / .05f, 2)) * Max(0, cs) + .002f * Sin(v * 31 + turn * 3); wide += fold; high += fold; var up = new Vector3(0, Cos(lean), -Sin(lean)); var place = at + Vector3.UnitX * (sn * wide) + up * (cs * high) + new Vector3(.03f * Max(0, v - .7f), 0, 0); if (lean < .7f) place.Y = Max(place.Y, .022f - grow); return place;
        }
        m.Sheet(Finish.Leather, (u, v) => Hull(v, u * Tau, 0), new(.32f, .55f), 44, 96, hide); m.Sheet(Finish.Leather, (u, v) => Hull(1 - v * .75f, -u * Tau, -.004f), new(.32f, .42f), 36, 40, dark);
        // The sole with its welt, and the heel.
        Vector3 Sole(float turn, float y, float grow) { var (s, c) = SinCos(turn); float z = -.068f - c * (.142f + grow), narrow = z > -.06f ? .82f : 1 - .1f * Max(0, -.16f - z) * 6, waist = 1 - .16f * Exp(-Pow((z + .035f) / .035f, 2)); return new(.002f + s * (.050f + grow) * narrow * waist, y, z); }
        m.Sheet(Finish.Leather, (u, v) => Sole(u * Tau, .012f + v * .013f, .006f), new(.62f, .02f), 72, 2, dark).Sheet(Finish.Leather, (u, v) => Vector3.Lerp(Sole(u * Tau, .025f, .006f), Sole(u * Tau, .027f, -.02f), v), new(.62f, .02f), 72, 3, hide * .8f).Sheet(Finish.Leather, (u, v) => Vector3.Lerp(Sole(-u * Tau, .012f, .006f), new(0, .012f, -.068f), v), new(.62f, .05f), 72, 4, dark);
        Vector3 Heel(float turn, float y) { var (s, c) = SinCos(turn); return new(s * .036f, y, .032f - c * .034f); } m.Sheet(Finish.Leather, (u, v) => Heel(u * Tau, -.012f + v * .026f), new(.22f, .026f), 36, 2, dark).Sheet(Finish.Leather, (u, v) => Vector3.Lerp(Heel(-u * Tau, -.012f), new(0, -.012f, .032f), v), new(.22f, .03f), 36, 2, dark);
        // The tongue, the laces that cross over it, and hooks of brass.
        m.Sheet(Finish.Leather, (u, v) => Hull(.36f + v * .60f, (u - .5f) * .62f, .003f), new(.05f, .24f), 10, 40, hide * .8f);
        for (int i = 0; i < 7; i++)
        {
            float v = .42f + i * .075f; Vector3 L(float t, float side) => Hull(v + t * .075f, side * float.Lerp(-.42f, .42f, t), .006f + .003f * Sin(t * PI));
            foreach (float side in (ReadOnlySpan<float>)[-1, 1]) { if (i < 6) for (int k = 0; k < 6; k++) m.Beam(Finish.Rope, L(k / 6f, side), L((k + 1) / 6f, side), .0032f, .0022f, lace); var at = Hull(v, side * .42f, .003f); m.Add(Finish.Brass, Mantis.Rendering.Solid.Cylinder(.0042f, .005f, 12), Matrix4x4.CreateTranslation(at), Maker.Tone(0xa8853f)); }
        }
        return m;
    }

    /// <summary>A saw for snow. The grip lies along X in the origin. The blade is bent from it toward -Z, where its teeth are, so that the wrist stays straight.</summary>
    public static Maker SnowSaw()
    {
        var m = new Maker(); Vector3 wood = Maker.Tone(0x8a6238), steel = Maker.Tone(0x8d9296); const int teeth = 26;
        Vector3 Blade(float u, float v, float y) { float back = .030f - .016f * u, front = -.044f + .010f * u, t = u * teeth, tooth = .011f * MathF.Abs(t - Floor(t) - .5f) * 2; if (u > .97f) front += (u - .97f) * 1.2f; float along = -.012f - u * .47f, across = float.Lerp(back, front - tooth, v); return new(-.052f + along * .80f + across * .60f, y + .0015f * Sin(u * 5), along * .60f - across * -.80f); }
        m.Sheet(Finish.Steel, (u, v) => Blade(u, v, .0011f), new(.47f, .08f), teeth * 4, 3, steel).Sheet(Finish.Steel, (u, v) => Blade(1 - u, v, -.0011f), new(.47f, .08f), teeth * 4, 3, steel);
        // The grip swells toward its end, and a cord goes round where the blade is let in.
        m.Sheet(Finish.Timber, (u, v) => { var (sn, cs) = SinCos(u * Tau); float x = .078f - v * .150f, r = .0155f + .0035f * Sin(v * 9) + .004f * Exp(-Pow(v / .1f, 2)); if (v < .02f || v > .98f) r = .001f; return new(x, -sn * r, cs * r * 1.35f); }, new(.10f, .15f), 28, 50, wood);
        for (int k = 0; k < 5; k++) for (int i = 0; i < 14; i++) { Vector3 P(int j) { var (sn, cs) = SinCos(j / 14f * Tau); return new(-.046f - k * .0042f, sn * .0195f, cs * .0255f); } m.Beam(Finish.Rope, P(i), P(i + 1), .0044f, .0044f, Maker.Tone(0xa8936c)); }
        return m;
    }
}
