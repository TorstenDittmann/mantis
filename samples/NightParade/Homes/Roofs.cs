using System.Numerics;
using static System.MathF;

namespace MantisProject.Homes;

/// <summary>
/// A thatched roof: half a metre of reed on every side, hips that are round like a loaf, a cut edge, a ridge under crossed logs, and a gable at each end
/// where the smoke goes out. The ridge runs along X.
/// </summary>
internal sealed class ThatchRoof
{
    /// <summary>The outer edge at the eaves: half its length and depth, and its height. The height of the ridge and of the foot of the gable.</summary>
    public required float Long, Deep, Eave, Ridge, Gable;
    /// <summary>Half the length of the ridge.</summary>
    public required float Top;
    public float Thick = .50f;
    /// <summary>What it is covered with.</summary>
    public Look Straw = Looks.Thatch;
    private const float Middle = .24f, In = .22f;
    /// <summary>How many metres of straw one step of its shape covers. A roof of large planes needs few.</summary>
    public float Hand = .19f;

    /// <summary>How far the straw of a long side has sunk in at a place: the side, X, and s from the eave to the ridge. For old roofs with holes.</summary>
    public Func<int, float, float, float>? Sinks;

    private float Tan => (Ridge - Eave) / (Deep - Middle);
    private float Wide(float y) => y < Gable ? float.Lerp(Long, Top, (y - Eave) / (Gable - Eave)) : Top;
    private float Far(float y) => float.Lerp(Deep, Middle, (y - Eave) / (Ridge - Eave));

    // Corners are worn round, the eaves lift a little toward them, and nothing a hand has laid is flat.
    private Vector3 Shaped(Vector3 p, float off, float t, float s, int x, int z)
    {
        float corner = p.Y < Gable + .01f ? Exp(-off / .30f) : 0, free = Math.Clamp((Gable - p.Y) / .5f, 0, 1); p += new Vector3(-x * .13f, -.07f, -z * .13f) * corner * free;
        p.Y += .13f * t * t * t * t * (1 - s) * (1 - s) + .10f * Sin(PI * s); p.Y += .030f * (s * 7 + .5f * Maker.Wave(p.X * .5f, s * 7, 8) is var c ? .5f - (c - Floor(c)) : 0) * (1 - s) * Min(1, s * 12); p.Y += .050f * Maker.Wave(p.X * .55f + 3, p.Z * .55f + p.Y * .3f, 3) + .022f * Maker.Wave(p.X * 2.1f, p.Z * 2.1f + p.Y, 4) + .010f * Maker.Wave(p.X * 6.1f, p.Z * 6.1f + p.Y * 2, 7); return p;
    }
    /// <summary>A place on the long side. T runs from -1 to 1 along it, s from the eave to the ridge.</summary>
    public Vector3 Slope(int z, float t, float s) { var p = Whole(z, t, s); if (Sinks != null) p -= Up_(z) * Sinks(z, p.X, s); return p; }
    private Vector3 Whole(int z, float t, float s) { float y = float.Lerp(Eave, Ridge, s), w = Wide(y); return Shaped(new(t * w, y, z * Far(y)), (1 - Abs(t)) * w, t, s, Sign(t), z); }
    /// <summary>The way out of the straw on a long side.</summary>
    public Vector3 Up_(int z) => Vector3.Normalize(new(0, 1, z * Tan));
    /// <summary>A place on a long side by its X, as if nothing had sunk in. And how long the slope is.</summary>
    public Vector3 Upon(int z, float x, float s) => Whole(z, x / Wide(float.Lerp(Eave, Ridge, s)), s);
    public float Slant => Sqrt((Ridge - Eave) * (Ridge - Eave) + (Deep - Middle) * (Deep - Middle));
    /// <summary>A place on the short side.</summary>
    public Vector3 Hip(int x, float t, float s) { float y = float.Lerp(Eave, Gable, s), d = Far(y); return Shaped(new(x * Wide(y), y, t * d), (1 - Abs(t)) * d, t, (y - Eave) / (Ridge - Eave), x, Sign(t)); }
    private static int Sign(float t) => t < 0 ? -1 : 1;

    /// <summary>How high the reed hangs over a place inside, for what stands and hangs below.</summary>
    public float Under(float x, float z)
    {
        float front = Eave - Thick + (Deep - In - Abs(z)) * Tan, run = (Gable - Eave) / (Long - Top), side = Eave - Thick + (Long - In - Abs(x)) * run; return Abs(x) > Top - .4f ? Min(front, side) : front;
    }

    /// <summary>How old and how mossy the straw is at a place. The side to the north has the most moss.</summary>
    internal Vector4 Shade(Vector3 p, int side) { float old = .5f + .5f * Maker.Wave(p.X * .4f, p.Z * .4f + p.Y * .4f, 9), low = Math.Clamp((p.Y - Eave) / 2.2f, 0, 1); float tone = .74f + .34f * old; if (Maker.Wave(p.X * .8f + side * 9, p.Y * 1.1f, 10) > .42f) tone *= 1.28f; bool north = side < 0; return new(tone * (north ? .82f : 1), tone * (north ? .86f : .98f), tone * (north ? .74f : .94f), north ? .15f + .5f * old : .55f + .45f * low); }

    public void Build(Maker shell, Maker fine, int stalks)
    {
        // One step for each hand's breadth of straw, however large the roof is: more is under nobody's eyes, for the eaves hang higher than a head.
        float length = Sqrt(1 + 1 / (Tan * Tan)) * (Ridge - Eave), hipRun = (Gable - Eave) / (Long - Top); var hipUp = Vector3.Normalize(new(hipRun, 1, 0));
        foreach (int z in (int[])[-1, 1])
        {
            var out_ = Vector3.Normalize(new(0, 1, z * Tan));
            shell.Sheet(Straw, (u, v) => Slope(z, u * 2 - 1, v), Along(Long), Up(length), out_, (u, v) => new((u * 2 - 1) * Wide(float.Lerp(Eave, Ridge, v)), (1 - v) * length), (u, v) => Shade(Slope(z, u * 2 - 1, v), z),
                (u, v, n) => { float t = u * 2 - 1, y = float.Lerp(Eave, Ridge, v), k = y < Gable ? .5f * Exp(-(1 - Abs(t)) * Wide(y) / .30f) : 0; return Vector3.Normalize(Vector3.Lerp(n, new(Sign(t) * hipUp.X, hipUp.Y, 0), k)); });
            // The verge above the smoke gable, cut like the eaves.
            foreach (int x in (int[])[-1, 1]) shell.Sheet(Looks.Ends, (u, v) => { var p = Slope(z, x, float.Lerp((Gable - Eave) / (Ridge - Eave) - .015f, 1, u)); return p + new Vector3(-x * (.10f * v - .03f * Sin(PI * v)), -Thick * v * .95f, 0); }, 16, 4, new(x, 0, 0), (u, v) => new(u * 2.6f, v * Thick), (u, v) => new(Vector3.One * (1 - .45f * v), 1));
            Edge(shell, u => Slope(z, u * 2 - 1, 0), new(0, 0, z), Long * 2, Along(Long) + 8);
            // From inside: reed black with smoke.
            shell.Sheet(Looks.Reed, (u, v) => { float y = Eave + (Deep - In) * Tan * v, w = Wide(y) - In + .05f; return new((u * 2 - 1) * w, y - Thick, z * (float.Lerp(Deep - In, 0, v) - .01f)); }, 30, 12, -out_, (u, v) => new((u * 2 - 1) * Long, (1 - v) * length));
        }
        foreach (int x in (int[])[-1, 1])
        {
            var out_ = new Vector3(x * hipUp.X, hipUp.Y, 0); float run = Vector2.Distance(new(Long, Eave), new(Top, Gable));
            shell.Sheet(Straw, (u, v) => Hip(x, u * 2 - 1, v), Along(Deep), Up(run), out_, (u, v) => new((u * 2 - 1) * Far(float.Lerp(Eave, Gable, v)), (1 - v) * run), (u, v) => Shade(Hip(x, u * 2 - 1, v), 1),
                (u, v, n) => { float t = u * 2 - 1, k = .5f * Exp(-(1 - Abs(t)) * Far(float.Lerp(Eave, Gable, v)) / .30f) * Math.Clamp((1 - v) * 5, 0, 1); return Vector3.Normalize(Vector3.Lerp(n, Vector3.Normalize(new(0, 1, Sign(t) * Tan)), k)); });
            Edge(shell, u => Hip(x, u * 2 - 1, 0), new(x, 0, 0), Deep * 2, Along(Deep) + 4);
            shell.Sheet(Looks.Reed, (u, v) => { float y = float.Lerp(Eave, Gable, v); return new(x * (float.Lerp(Long, Top, v) - In), y - Thick, (u * 2 - 1) * (Far(y) - In + .06f)); }, 16, 8, -out_, (u, v) => new((u * 2 - 1) * Deep, (1 - v) * run));
            // The small gable: a sill of thatch, a lattice of slats and black behind them. Soot runs down from it.
            float half = Far(Gable), back = Top - .42f;
            shell.Sheet(Straw, (u, v) => { var p = Hip(x, u * 2 - 1, 1); return Vector3.Lerp(p, new(x * back, Gable + .16f, p.Z * .96f), v); }, 24, 3, new(0, 1, 0), (u, v) => new((u * 2 - 1) * half, v * .5f), (_, _) => new(.42f, .38f, .34f, .5f));
            shell.Sheet(Looks.Dark, (u, v) => new(x * (back - .06f), float.Lerp(Gable, Ridge - .1f, v), (u * 2 - 1) * half * (1 - v)), 2, 2, new(x, 0, 0), (u, v) => new(u, v));
            float high = Ridge - Thick * .8f - Gable;
            for (float q = -half + .12f; q < half - .1f; q += .115f) { float top = Gable + .12f + high * (1 - Abs(q) / half) - .05f; if (top > Gable + .22f) shell.Timber(Looks.Cedar, new(x * back, Gable + .08f, q), new(x * back, top, q), .045f, .03f, Vector3.UnitZ, new(.55f, .5f, .45f), .002f); }
            for (int i = 0; i < 3; i++) { float y = Gable + .20f + i * high * .27f, w = half * (1 - (y - Gable) / (high + .2f)); shell.Timber(Looks.Cedar, new(x * (back + .03f), y, -w), new(x * (back + .03f), y, w), .05f, .03f, Vector3.UnitY, new(.6f, .55f, .5f), .002f); }
        }
        RidgeOn(shell, fine);
        Fuzz(fine, stalks);
    }

    /// <summary>The cut face of the eaves: it leans in toward the wall, and its lower lip is round.</summary>
    private void Edge(Maker maker, Func<float, Vector3> line, Vector3 out_, float length, int steps)
    {
        // As many corners along it as the slope above has, but always all of its rows.
        bool sparing = maker.Across; maker.Across = false; if (sparing) steps = (steps * 3 + 4) / 5;
        maker.Sheet(Looks.Ends, (u, v) =>
        {
            // The first row is tucked in under the straw, the last one in over the reed, and at the corners both faces end in the same line: no sky between them.
            bool tucked = v < .01f, under = v > .99f; v = Math.Clamp((v * 9 - 1) / 7, 0, 1);
            var p = line(u); float corner = Exp(-(1 - Abs(u * 2 - 1)) * length / 2 / .3f), back = In * v * v - .035f * Sin(PI * v) + (tucked ? .07f : under ? .16f : 0);
            if (under) p.Y = Eave + .10f;
            return p + new Vector3(0, tucked ? .025f : -Thick * Sin(v * PI / 2), 0) - out_ * back - new Vector3(Abs(out_.Z) * Sign(p.X), 0, Abs(out_.X) * Sign(p.Z)) * (corner * back) + out_ * (.012f * (1 - corner) * Maker.Wave(u * length * 4, v * 3, 12));
        }, steps, 9, out_ - Vector3.UnitY * .3f, (u, v) => new(u * length, v * (Thick + .1f)), (u, v) => new(new Vector3(1.05f, 1, .92f) * (v < .2f ? .62f : v > .99f ? .3f : 1 - .35f * v), 1));
        maker.Across = sparing;
    }

    private int Along(float half) => Math.Clamp((int)(half * 2 / Hand), Hand > .2f ? 12 : 24, 84);
    private int Up(float length) => Math.Clamp((int)(length / Hand), Hand > .2f ? 7 : 14, 48);

    private void RidgeOn(Maker m, Maker fine)
    {
        bool spare = m.Spare; m.Spare = true;
        // Bark and reed wrapped over the top, poles of bamboo along it, and logs astride that hold all of it down.
        float wide = .62f, y0 = Ridge - .30f; Vector3 At(float u, float v) { float a = (v - .5f) * PI * 1.06f, x = (u * 2 - 1) * (Top + .13f); return new(x, y0 + .50f * Cos(a) + .035f * Maker.Wave(x * 1.4f, v * 2, 15) - .05f * (1 - Pow(Abs(u * 2 - 1), 3)), Sin(a) * (wide + .02f * Maker.Wave(x * 3, v * 5, 16))); }
        m.Sheet(Looks.Thatch, At, Along(Top) + 4, 10, Vector3.UnitY, (u, v) => new(u * Top * 2 + 3, v * 1.7f), (u, v) => new(.62f, .54f, .46f, .3f + .3f * Maker.Wave(u * 9, v * 3, 17)));
        foreach (int x in (int[])[-1, 1]) m.Sheet(Looks.Ends, (u, v) => Vector3.Lerp(At(x < 0 ? 0 : 1, u), new(x * (Top + .10f), y0 - .02f, 0), v), 14, 3, new(x, 0, 0), (u, v) => new(u, v * .5f), (_, _) => new(.8f, .74f, .66f, 1));
        foreach (float a in (float[])[-1.30f, -.88f, 0, .88f, 1.30f]) for (int part = 0; part < 2; part++) { float x0 = part == 0 ? -Top - .42f : -.35f, x1 = part == 0 ? .30f : Top + .38f, lift = part * .05f; var o = new Vector3(0, Cos(a) * .53f, Sin(a) * (wide + .05f)); m.Bamboo(Looks.Bamboo, new Vector3(x0, y0 + lift, 0) + o, new Vector3(x1, y0 + lift - .02f, 0) + o, .037f - .005f * part); }
        int many = Math.Max((int)(Top * 2 / 1.45f), 1);
        for (int i = 0; i <= many; i++)
        {
            float x = float.Lerp(-Top + .25f, Top - .25f, i / (float)many) + .08f * (Maker.Dice(i, 31) - .5f);
            foreach (int z in (int[])[-1, 1]) { float over = .42f + .16f * Maker.Dice(i * 2 + z, 32); var top = new Vector3(x + z * .045f, y0 + .53f + over, -z * over * .62f); var foot = new Vector3(x + z * .045f, y0 - .42f, z * (wide + .30f)); var knee = new Vector3(x + z * .045f, y0 + .60f, z * .06f); m.Tube(Looks.Cedar, [foot, Vector3.Lerp(foot, knee, .5f) + new Vector3(0, .06f, z * .05f), knee, top], t => .062f - .012f * t, new(.72f, .68f, .62f), 9, (t, turn) => 1 + .07f * Maker.Wave(t * 5 + Cos(turn), Sin(turn) + i, 33), i * 5 + z + 90, true); }
            m.Lash(Looks.Rope, new(x, y0 + .62f, 0), Vector3.UnitX, .075f, .013f, 4); m.Lash(Looks.Rope, new(x + .05f, y0 + .33f, .52f), Vector3.UnitX, .05f, .009f, 3, false); m.Lash(Looks.Rope, new(x - .05f, y0 + .33f, -.52f), Vector3.UnitX, .05f, .009f, 3, false);
        }
        m.Spare = spare;
        // Irises and grass grow up there. Their roots hold the ridge together.
        for (int i = 0; i < 64; i++)
        {
            float x = (Maker.Dice(i, 41) * 2 - 1) * Top * .96f; if (Maker.Wave(x * .9f, 5, 42) < -.15f) continue; float z = (Maker.Dice(i, 43) - .5f) * .7f; var at = new Vector3(x, y0 + .47f - z * z * .5f, z); int blades = 4 + (int)(5 * Maker.Dice(i, 44)); bool dry = Maker.Dice(i, 45) > .45f;
            for (int k = 0; k < blades; k++) { float a = Maker.Dice(i * 9 + k, 46) * Tau, l = .16f + .26f * Maker.Dice(i * 9 + k, 47); fine.Stalk(dry ? Looks.Straw : Looks.Green, at, at + new Vector3(Cos(a) * l * .55f, l, Sin(a) * l * .55f), .013f, dry ? new(.8f, .66f, .42f) : new(.9f, 1, .7f), new(Cos(a) * l * .15f, -l * .12f, Sin(a) * l * .15f)); }
        }
    }

    /// <summary>Single stalks that stand out, along the cut edge and on the slopes. They make the outline of straw.</summary>
    private void Fuzz(Maker m, int stalks)
    {
        // Few and broad, as a brush sets them.
        for (int i = 0; i < stalks / 3; i++)
        { float pick = Maker.Dice(i, 51) * (Long + Deep) * 2, t; Vector3 p, out_; bool edge = i % 5 < 2; float s = edge ? 0 : Maker.Dice(i, 52); int side = Maker.Dice(i, 53) < .5f ? -1 : 1; Vector3 down;
            if (pick < Long * 2) { t = pick / Long - 1; p = Slope(side, t, s); out_ = Vector3.Normalize(new(0, 1, side * Tan)); down = Vector3.Normalize(new(0, -Tan, side)); } else { t = (pick - Long * 2) / Deep - 1; p = Hip(side, t, s); out_ = Vector3.Normalize(new(side * 1.3f, 1, 0)); down = Vector3.Normalize(new(side, -1.3f, 0)); }
            float length = .12f + .20f * Maker.Dice(i, 54); var tone = Vector3.One * (.55f + .75f * Maker.Dice(i, 55)); var way = new Vector3(Maker.Dice(i, 56) - .5f, Maker.Dice(i, 57) - .5f, Maker.Dice(i, 58) - .5f) * .55f;
            if (edge) { float k = Maker.Dice(i, 59); var flat = pick < Long * 2 ? new Vector3(0, 0, side) : new Vector3(side, 0, 0); p += new Vector3(0, -Thick * k, 0) - flat * (In * k * k + .02f); m.Stalk(Maker.Dice(i, 60) > .4f ? Looks.Straw : Looks.Grey, p, p + Vector3.Normalize(down + flat * .4f + way) * length * (.45f + .4f * (1 - k)), .017f, tone); }
            else m.Stalk(Looks.Grey, p - down * length * .5f - out_ * .01f, p + down * length + out_ * (.012f + .05f * Maker.Dice(i, 61)) + way * .05f, .017f, tone * 1.1f);
        }
    }
}
