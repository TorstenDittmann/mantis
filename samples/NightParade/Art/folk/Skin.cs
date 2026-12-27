using System.Numerics;
using static Forms;
using static System.MathF;

/// <summary>The skin of a face at every place on it: lines, pores, blood, sun and years, all from numbers. Colours are linear.</summary>
sealed class Skin
{
    readonly Clay _clay; readonly List<Shape> _lines = []; readonly Func<Vector3, float> _d;
    public Skin(Clay clay, Func<Vector3, float> distance)
    {
        _clay = clay; _d = distance; var dice = new Random(Who.Is.Seed); float R(float a, float b) => a + (b - a) * dice.NextSingle();
        // A line given as degrees around the head and millimetres of height.
        void Add(float deep, float wide, float hang, Vector3 over, (float A, float Y)[] line, float peak = .5f, float ends = .8f) { if (deep * Who.Is.Lines > .02f) _lines.Add(Head.Line(deep * Who.Is.Lines, wide, hang, over, [.. line.Select(q => Head.Around(_d, q.A, q.Y))], peak, ends)); }
        (float, float)[] Way(int n, Func<float, (float, float)> at) => [.. Enumerable.Range(0, n).Select(i => at(i / (n - 1f)))];

        // The brow, where a face listens. No line runs all the way, and none is straight.
        float[] rows = [35, 41.5f, 48, 55, 61.5f]; float[] deep = [.20f, .34f, .30f, .22f, .12f];
        for (int k = 0; k < rows.Length; k++)
        {
            float half = 27 - Abs(k - 1.5f) * 2.5f, w = R(0, 6), a0 = -half + R(-4, 3), a1 = half + R(-3, 4); Add(deep[k], R(.55f, .8f), .5f, Vector3.UnitY, Way(9, t => { float a = Mix(a0, a1, t); return (a, rows[k] + 2.4f * Cos(a / 11.5f) * (k < 3 ? 1 : .5f) + .8f * Sin(a / 5 + w)); }), R(.35f, .65f));
            for (int j = 0; j < 2; j++) { float m = R(-20, 20), l = R(4, 9), y = rows[k] + 3.2f + R(-.7f, .7f); Add(deep[k] * .4f, .4f, .3f, Vector3.UnitY, Way(5, t => (m + l * (t * 2 - 1), y + .6f * Cos((m + l * (t * 2 - 1)) / 11) + .3f * Sin(t * 5 + w)))); }
        }
        Head.Both(s =>
        {
            Add(.32f, .7f, .4f, new(-s, 0, 0), [(s * 5.4f, 12), (s * 5.8f, 18), (s * 4.6f, 24), (s * 3.6f, 30)], .35f); Add(.14f, .5f, .3f, new(-s, 0, 0), [(s * 8.6f, 14), (s * 9, 20), (s * 8, 27)]);
            // Around the eyes from laughing, which she did, down there.
            for (int k = 0; k < 8; k++)
            {
                float up = Mix(38, -58, k / 7f) + R(-4, 4), l = (k is 0 or 7 ? 8 : 15) * R(.8f, 1.2f), a = up * PI / 180, bow = R(-1.2f, .6f) - .8f; float a0 = 36.5f + R(0, 1.6f), y0 = -1.5f + (3.5f - k) * .9f;
                Add(.24f * R(.7f, 1.2f), R(.42f, .62f), .5f, Vector3.UnitY, Way(6, t => (s * (a0 + l * t * Cos(a) * .95f), y0 + l * t * Sin(a) + bow * 4 * t * (1 - t))), .3f);
                if (k % 2 == 0) Add(.10f, .32f, .3f, Vector3.UnitY, Way(4, t => (s * (a0 + 6 + l * t * .7f), y0 + 1.7f + (5 + l * t * .7f) * Sin(a))));
            }
            // Thin lines below the eye.
            for (int k = 0; k < 6; k++) { float y = -7.5f - k * 1.9f, a0 = 10 + R(0, 4), a1 = 33 + R(-3, 4), dip = 2.4f + k * .25f; Add(.10f * R(.7f, 1.3f), .36f, .3f, Vector3.UnitY, Way(7, t => (s * Mix(a0, a1, t), y - dip * Sin(PI * t) + 2.6f * t + .25f * Sin(t * 14 + k))), R(.3f, .7f)); }
            // Long curves on the cheek, from sun and smiling.
            for (int k = 0; k < 6; k++) { float a0 = 27 + k * 4.4f + R(-1, 1), top = -33 - k * 1.6f + R(-3, 3), l = 27 + R(-7, 9); Add(.085f * R(.5f, 1.4f), R(.45f, 1.3f), .4f, new(s, 0, 0), Way(7, t => (s * (a0 + 5 * Sin(PI * (.15f + t * .8f)) + .35f * Sin(t * 11 + k)), top - l * t)), R(.35f, .6f)); }
            // In front of the ear, and along the jaw.
            for (int k = 0; k < 3; k++) { float a0 = 73 + k * 3.2f; Add(.11f, .8f, .3f, new(s, 0, 0), Way(5, t => (s * (a0 - 2 * Sin(PI * t)), 2 - 9 * k - 34 * t))); }
        });
        // Small upright lines around the lips.
        for (int k = 0; k < 15; k++) { float x = -17.5f + 2.5f * k + R(-.6f, .6f), l = R(4, 8), y0 = -60.2f - .018f * x * x + R(-.5f, 0); Vector3[] q = [.. Enumerable.Range(0, 4).Select(i => Head.Front(clay, x * (1 + .05f * i) + R(-.2f, .2f), y0 + l * i / 3f))]; if (Abs(x) > 3 && Who.Is.Lines > .15f) _lines.Add(Head.Line(Who.Is.Lines * .17f * R(.6f, 1.2f), R(.34f, .5f), .2f, Vector3.UnitX, q, .3f)); }
        for (int k = 0; k < 11; k++) { float x = -16 + 3.2f * k + R(-.8f, .8f), l = R(3, 6), y0 = -74.6f + .012f * x * x; Vector3[] q = [.. Enumerable.Range(0, 4).Select(i => Head.Front(clay, x * (1 + .04f * i), y0 - l * i / 3f))]; if (Who.Is.Lines > .15f) _lines.Add(Head.Line(Who.Is.Lines * .12f * R(.6f, 1.2f), .42f, .2f, Vector3.UnitX, q, .3f)); }
        // Rings around the neck.
        foreach (var (y, d, w) in new[] { (-121f, .17f, 1.6f), (-133, .09f, .8f), (-143, .20f, 1.9f), (-157, .10f, .9f), (-171, .16f, 1.7f) })
        {
            float v = R(0, 6), a = -70 + R(-15, 25), b = 70 + R(-25, 15); Add(d, w, .12f, Vector3.UnitY, Way(11, t => (Mix(a, b, t), y + 7 * Sin(PI * t) - 5 + 2.2f * Sin(t * 8 + v))), R(.3f, .7f), .7f);
            for (int k = 0; k < 4; k++) { float m = R(-65, 65), l = R(7, 16), h = y + R(-7, 7); Add(.13f, .6f, .1f, Vector3.UnitY, Way(5, t => (m + l * (t * 2 - 1), h + 2 * Sin(t * 3 + v)))); }
        }
    }

    static (float Near, float Second, float Id) Cells(Vector3 p)
    {
        int x = (int)Floor(p.X), y = (int)Floor(p.Y), z = (int)Floor(p.Z); float a = 9, b = 9, id = 0;
        for (int k = -1; k <= 1; k++) for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { int X = x + i, Y = y + j, Z = z + k; var c = new Vector3(X + Hash(X, Y, Z), Y + Hash(X + 71, Y, Z), Z + Hash(X, Y + 37, Z)); float d = Vector3.DistanceSquared(p, c); if (d < a) { b = a; a = d; id = Hash(X, Y, Z + 91); } else if (d < b) b = d; }
        return (Sqrt(a), Sqrt(b), id);
    }
    static float Crack(Vector3 p) => 1 - Smooth(0, .11f, Abs(Noise(p) - .5f));

    /// <summary>Where on the face a place is, each from 0 to 1.</summary>
    readonly record struct Region(float Lips, float Lid, float Nose, float Cheek, float Eye, float Front);
    static Region Of(Vector3 m)
    {
        float x = Abs(m.X), y = m.Y, z = m.Z, seam = Head.Seam(x), wide = Smooth(25.5f, 21, x), up = 6.8f - .0045f * x * x - 1.1f * Bell(x, 1.8f) - 4.2f * Smooth(12, 25, x), down = 8.4f - 5.6f * Smooth(8, 25, x);
        float lips = wide * (y > seam ? Smooth(up + .5f, up - .5f, y - seam) : Smooth(down + .7f, down - .7f, seam - y)) * Smooth(-4, -1, z + .2f * x);
        var e = new Vector2(x - Head.Eye.X, y); float lid = Smooth(1.15f, .8f, (e with { Y = e.Y - 1 }) is var q ? new Vector2(q.X / 17, q.Y / 9).Length() : 0) * Smooth(-22, -16, z);
        float eye = Exp(-Pow(new Vector2(e.X / 21, (e.Y + 4) / 14).Length(), 4)) * Smooth(-26, -16, z);
        return new(lips, lid, Math.Clamp(Exp(-(x * x / 190 + (y + 37) * (y + 37) / 110)) + .7f * Exp(-(x * x / 60 + (y + 20) * (y + 20) / 300)), 0, 1) * Smooth(0, 6, z), Exp(-((x - 41) * (x - 41) / 330 + (y + 31) * (y + 31) / 220)), eye, Smooth(-70, -25, z));
    }

    /// <summary>How far the skin stands out beyond what the clay shows, in metres.</summary>
    public float Height(Vector3 p)
    {
        if (Who.Is.Painted) return 0; float h = 0; foreach (var l in _lines) if (Vector3.DistanceSquared(p, l.Center) < l.Radius * l.Radius) h += l.At(p);
        var m = p * 1000; var r = Of(m); var bent = m + 1.2f * new Vector3(Noise(m * .31f), Noise(m * .31f + new Vector3(9)), Noise(m * .31f + new Vector3(17)));
        var pore = Cells(m * 1.08f); float soft = 1 - .85f * r.Lid; h -= .000105f * (.45f + .55f * Who.Is.Rough) * Exp(-pore.Near * pore.Near / .075f) * (.3f + .9f * pore.Id) * Math.Clamp(.35f + .9f * r.Nose + .7f * r.Cheek, 0, 1.3f) * (1 - r.Lips) * soft;
        // The net of thin lines that all skin has, and the crossing ones that sun adds.
        var net = Cells(bent * 1.9f); h -= .000042f * (1 - Smooth(0, .2f, net.Second - net.Near)) * (1 - r.Lips) * (.5f + .5f * r.Front);
        float dry = (.35f + 1.0f * r.Eye + .5f * r.Cheek) * Clamp01(Who.Is.Lines + .1f); h -= (Crack(bent * new Vector3(.22f, .5f, .3f)) * .00007f + Crack(bent * new Vector3(.4f, .2f, .3f) + new Vector3(31)) * .000055f) * dry * (1 - r.Lips);
        h += .00010f * (Noise(m * .42f) - .5f) * soft + .00022f * Who.Is.Rough * (Cloud(m * .11f, 2) - .5f);
        // Lips crack across.
        if (r.Lips > 0) h -= r.Lips * (.25f + .75f * Clamp01(Who.Is.Lines + Who.Is.Tired)) * (.00017f * Crack(new Vector3(m.X * .62f + .8f * Noise(m * .4f), m.Y * .10f, 3)) + .00008f * Crack(new Vector3(m.X * 1.5f, m.Y * .22f, 9)));
        return h;
    }

    /// <summary>Where a beard grows, and how thickly: most at the chin and over the lip, less along the jaw, and nowhere does it end at a line.</summary>
    static float Bristly(Vector3 m)
    {
        static float Bump(float a, float b) => Exp(-a * a - b * b); float x = Abs(m.X), ragged = 5 * (Cloud(m * .09f + new Vector3(21), 2) - .5f);
        float chin = .78f * Bump(x / 25, (m.Y + 97 + ragged) / 17), lip = .70f * Bump(x / 21, (m.Y + 58.5f) / 7.5f), jaw = .46f * Exp(-Pow((m.Y + 99 - .42f * Max(0, x - 18) + ragged) / 19, 2)) * Smooth(14, 34, x) * Smooth(-82, -50, m.Z);
        return Clamp01(Max(chin, Max(lip, jaw)));
    }
    public (Vector3 Color, float Rough) Look(Vector3 p, float height)
    {
        if (Who.Is.Painted) return (Bold.Look(p * 1000), .78f);
        var m = p * 1000; var r = Of(m); float patch = Cloud(m * .045f + new Vector3(3), 4) - .5f, spot = Cloud(m * .16f + new Vector3(11), 3) - .5f, fine = Noise(m * 1.3f) - .5f;
        var who = Who.Is; var c = who.Tone * (1 + ((who.Bony > 0 ? .26f : .46f) * patch + .26f * spot) * (.35f + .65f * who.Spots) + .12f * fine);
        // Blood under thin skin, and a sun that she saw again only lately: pale, with old spots.
        c = Vector3.Lerp(c, Vector3.Lerp(who.Blood, new(.30f, .13f, .13f), .45f), who.Tired * .55f * r.Eye * (.7f + .6f * patch)); // a night without sleep
        // Only the cold, rice wine and many summers make cheeks and a nose really red. Everybody else has a breath of it.
        float red = who.Flush * (.22f + .78f * Smooth(1.75f, 2.2f, who.Flush));
        c = Vector3.Lerp(c, who.Blood, Clamp01(red * .30f * r.Cheek * (.75f + 2.2f * spot) + red * .27f * r.Nose * Smooth(-18, -34, m.Y) + .12f * Smooth(-86, -96, m.Y) * r.Front));
        // Ears are thin, and the blood in them shows.
        c = Vector3.Lerp(c, new(.56f, .185f, .125f), .55f * Smooth(66, 71, Abs(m.X)) * Smooth(-48, -30, m.Y) * Smooth(24, 8, m.Y));
        c = Vector3.Lerp(c, who.Tone * new Vector3(1.01f, 1.06f, 1.02f), .4f * Smooth(28, 45, m.Y)); c = Vector3.Lerp(c, who.Tone * new Vector3(.93f, .89f, .86f), .35f * Smooth(-100, -125, m.Y));
        c = Vector3.Lerp(c, who.Tone * (who.Bony > 0 ? new Vector3(.72f, .53f, .47f) : new Vector3(.62f, .49f, .53f)), (.25f + .75f * who.Folds) * (who.Bony > 0 ? .30f : 1) * (.45f * r.Lid + .33f * r.Eye * (1 - r.Lid) * Smooth(0, -9, m.Y)));
        float dark = 0; for (int k = 0; k < 2; k++) { var f = Cells(m * (k == 0 ? .085f : .21f) + new Vector3(5 + k * 13)); float edge = f.Near + .5f * (Noise(m * .5f) - .5f) + .25f * fine; dark = Max(dark, Smooth(.36f, .16f, edge) * Smooth(k == 0 ? .74f : .80f, k == 0 ? .92f : .95f, f.Id) * (k == 0 ? .55f : .42f)); }
        c = Vector3.Lerp(c, new(.250f, .125f, .062f), who.Spots * dark * (1 - r.Lips) * (.35f + .65f * Smooth(12, 30, Abs(m.X))) * Smooth(-150, -90, m.Y)); 
        float vein = Smooth(.055f, 0, Abs(Noise(m * .23f + new Vector3(2 * Noise(m * .4f))) - .5f)) * Smooth(.45f, .65f, Noise(m * .12f + new Vector3(77))); c = Vector3.Lerp(c, new(.42f, .10f, .08f), vein * Clamp01(r.Cheek * .5f + r.Nose * .5f) * .4f * who.Spots);
        c = Vector3.Lerp(c, new(.36f, .25f, .22f), Smooth(.05f, .0f, Abs(Noise(m * .075f + new Vector3(41)) - .5f)) * Smooth(48, 60, Abs(m.X)) * Smooth(0, 15, m.Y) * .4f * Clamp01(who.Folds));
        // Lips that have faded, darker where they meet.
        c = Vector3.Lerp(c, who.Lips * (who.Bony > 0 ? new Vector3(1.16f, .98f, .92f) : Vector3.One) * (1 + .3f * spot + .3f * fine), r.Lips * .8f);
        // The wet rim of the lids and the inner corner.
        var e = new Vector2(Abs(m.X) - Head.Eye.X, m.Y); float into = Math.Clamp(e.X, -13.2f, 13), rim = Max(e.Y - Head.Upper(into), Head.Lower(into) - e.Y); float near = Smooth(1.0f, -.1f, rim) * Smooth(15.5f, 13.6f, Abs(e.X)) * Smooth(-15, -10, m.Z); c = Vector3.Lerp(c, new(.46f, .16f, .125f), near * (who.Bony > 0 ? .45f : .75f));
        // Below the hairs of a brow lies one soft stroke, for between them the roots show. It follows the same bow as in Mane.Bristles.
        {
            float t = (Abs(m.X) - 14.5f) / 32.5f, mid = Head.Arch + Head.Bow(t), tall = Mix(4.3f, 1.7f, Clamp01(t)), off = (m.Y - mid) / tall + .5f * (Noise(new Vector3(m.X * 1.1f, m.Y * .5f, 3)) - .5f);
            float brow = Smooth(-.10f, .14f, t) * Smooth(1.04f, .72f, t) * Exp(-off * off * 1.5f) * Smooth(-30, -10, m.Z) * Clamp01(who.Brows / 560f); var ink = who.Brows < 350 ? new Vector3(.22f, .17f, .14f) : new Vector3(.085f, .055f, .042f); c = Vector3.Lerp(c, ink, (who.Bony > 0 ? .58f : .62f) * brow);
        }
        // Where a beard was shaved it is blue.
        if (who.Beard > 0) c = Vector3.Lerp(c, new(.150f, .143f, .148f), who.Beard * (1 - r.Lips) * Bristly(m) * (.30f + .95f * Smooth(.42f, .74f, Noise(m * .95f))));
        // Lines keep dirt and shade.
        float low = Clamp01(-height / .00026f); c *= 1 - .26f * low; c = Vector3.Lerp(c, new(.30f, .125f, .08f), low * .16f);
        // The holes of the nose are dark from their edge on.
        float hole = 1; if (m.Z > -4 && Abs(m.X) < 16 && m.Y is < -28 and > -54)
        {
            float up = Head.Short, w = who.NoseWide; var q = m with { X = Abs(m.X) }; Vector3 a = new(w * 6, -48 + up, 8), b = new(w * 6.2f, -43.6f + up, 8), to = new(w * 5, -37 + up, 4.4f); if (who.Bony > 0) (a, b, to) = (new(Mix(1, w, .5f) * 6.7f, -49.8f + up, 8.2f + Bones.Small), new(Mix(1, w, .5f) * 6.5f, -48.2f + up, 7 + Bones.Small), new(Mix(1, w, .5f) * 5.6f, -45.5f + up, 5 + Bones.Small));
            static float Off(Vector3 p, Vector3 a, Vector3 b) { var ab = b - a; return Vector3.Distance(p, a + ab * Clamp01(Vector3.Dot(p - a, ab) / ab.LengthSquared())); } float off = Min(Off(q, a, b), Off(q, b, to)); hole = who.Bony > 0 ? Smooth(.4f, 2.9f, off) : Smooth(2.2f, 3.3f, off); c = Vector3.Lerp(who.Bony > 0 ? new(.105f, .028f, .017f) : new(.030f, .010f, .007f), c, hole);
        }
        float rough = .52f - .10f * r.Nose - .05f * Smooth(25, 40, m.Y) * Smooth(35, 10, Abs(m.X)) + .05f * r.Eye + .16f * spot + .12f * fine + .07f * low - .06f * r.Lips - .30f * near + .4f * (1 - hole);
        return (Vector3.Clamp(c, new(.01f), Vector3.One), Math.Clamp(rough, .16f, .85f));
    }
    public (Vector3, float, Vector3) Shade(Vector3 p, Vector3 n)
    {
        const float E = .00011f; var u = Vector3.Normalize(Vector3.Cross(Abs(n.Y) < .9f ? Vector3.UnitY : Vector3.UnitX, n)); var v = Vector3.Cross(n, u); float h = Height(p); var (c, r) = Look(p, h);
        return (c, r, Vector3.Normalize(n - u * ((Height(p + u * E) - Height(p - u * E)) / (2 * E)) - v * ((Height(p + v * E) - Height(p - v * E)) / (2 * E))));
    }
}
