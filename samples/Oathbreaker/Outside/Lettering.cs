using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// A picture of words: some printed with the game's capitals, as a founder or a mason would shape them, and some scratched
/// by a hand that has only a nail. With <paramref name="round"/> its right end meets its left one.
/// </summary>
internal sealed class Lettering(int wide, int tall, bool round, int seed)
{
    private readonly float[] _ink = new float[wide * tall], _cut = new float[wide * tall]; private Dice _dice = new(seed);

    // Straight cuts on a grid four wide and six high.
    private static readonly Dictionary<char, string> Cuts = new()
    {
        ['A'] = "00 26 40|12 32", ['C'] = "45 36 16 05 01 10 30 41", ['D'] = "00 06 26 44 42 20 00", ['E'] = "46 06 00 40|03 33", ['F'] = "46 06 00|03 33", ['H'] = "00 06|40 46|03 43", ['I'] = "20 26", ['K'] = "00 06|46 03 40", ['M'] = "00 06 23 46 40",
        ['N'] = "00 06 40 46", ['O'] = "16 05 01 10 30 41 45 36 16", ['R'] = "00 06 36 45 44 33 03|23 40", ['S'] = "45 36 16 05 04 13 33 42 41 30 10 01", ['T'] = "06 46|26 20", ['W'] = "06 10 23 30 46",
    };

    private int Turn(int x) => round ? (x % wide + wide) % wide : Math.Clamp(x, 0, wide - 1);

    /// <summary>Print words between two ends with the same space after every letter. A raised point stands for "·".</summary>
    public void Print(Font font, string words, float from, float to, int foot, int cap)
    {
        float em = 100f * cap / font.Rasterize(font.GlyphIndex('V'), 100).Height, scale = em / font.UnitsPerEm; float Step(char c) => c == ' ' ? .30f * em : c == '·' ? .22f * em : font.Advance(font.GlyphIndex(c)) * scale;
        float loose = (to - from - words.Sum(Step)) / words.Length, at = from + (round ? 0 : loose / 2); foreach (char c in words)
        {
            float step = Step(c);
            if (c == '·')
            {
                float r = cap * .13f, x0 = at + step / 2, y0 = foot - cap * .48f; for (int y = (int)(y0 - r * 2); y <= y0 + r * 2; y++) for (int x = (int)(x0 - r * 2); x <= x0 + r * 2; x++) { int k = y * wide + Turn(x); _ink[k] = Max(_ink[k], Math.Clamp(r + .5f - .72f * (Abs(x - x0) + Abs(y - y0)), 0, 1)); }
            }
            else if (c != ' ')
            {
                var g = font.Rasterize(font.GlyphIndex(c), em); for (int y = 0; y < g.Height; y++) for (int x = 0; x < g.Width; x++) { int row = foot + g.Top + y; if ((uint)row >= tall) continue; int k = row * wide + Turn((int)Round(at) + g.Left + x); _ink[k] = Max(_ink[k], g.Coverage[y * g.Width + x]); }
            }
            at += step + loose;
        }
    }

    /// <summary>Scratch words around a middle. The nail slips now and then, and goes over some strokes twice. <paramref name="unit"/> is a sixth of a letter's height.</summary>
    public void Scratch(string words, float middle, float foot, float unit, float thick = 1)
    {
        float pen = middle - unit * 5.6f * words.Length / 2; foreach (char c in words)
        {
            float drop = _dice.Swing(.45f) * unit, lean = _dice.Swing(.10f) + .05f; if (Cuts.TryGetValue(c, out var lines)) foreach (var line in lines.Split('|'))
            {
                var points = line.Split(' ').Select(p => { var q = new Vector2(p[0] - '0' + _dice.Swing(.20f), p[1] - '0' + _dice.Swing(.20f)); return new Vector2(pen + (q.X + lean * q.Y) * unit, foot + drop - q.Y * unit); }).ToArray();
                for (int k = 1; k < points.Length; k++) for (int again = _dice.Chance(.35f) ? 2 : 1; again > 0; again--)
                {
                    Vector2 a = points[k - 1], b = points[k], way = Vector2.Normalize(b - a), off = new Vector2(-way.Y, way.X) * (again - 1) * _dice.Range(1.2f, 2.2f) * thick; a += off - way * _dice.Range(0, .3f) * unit; b += off + way * _dice.Range(0, .6f) * unit; float half = _dice.Range(.85f, 1.35f) * thick, deep = _dice.Range(.7f, 1), far = Vector2.Distance(a, b), rim = 2 + half;
                    for (int y = (int)(Min(a.Y, b.Y) - rim); y <= Max(a.Y, b.Y) + rim; y++) for (int x = (int)(Min(a.X, b.X) - rim); x <= Max(a.X, b.X) + rim; x++)
                    {
                        if ((uint)y >= tall) continue; var p = new Vector2(x, y) - a; float t = Math.Clamp(Vector2.Dot(p, way), 0, far), w = deep * Math.Clamp(half * (.45f + .55f * Relief.Smooth(0, unit, Min(t, far - t))) + .5f - (p - way * t).Length(), 0, 1); int i = y * wide + Turn(x); _cut[i] = Max(_cut[i], w);
                    }
                }
            }
            pen += unit * 5.6f;
        }
    }

    /// <summary>Slopes from texel to texel in RG, print in B and scratches in A. Print rises by <paramref name="rise"/> and scratches by <paramref name="nail"/>, or sinks.</summary>
    public Atlas Finish(float rise, float nail, float soft)
    {
        // Corners are never sharp, whether loam or a chisel made them.
        var high = new float[wide * tall]; var print = new float[wide * tall]; int reach = (int)Ceiling(soft * 2);
        Parallel.For(0, tall, y => { for (int x = 0; x < wide; x++) { float sum = 0, all = 0; for (int j = -reach; j <= reach; j++) for (int i = -reach; i <= reach; i++) { if ((uint)(y + j) >= tall) continue; float w = Exp(-(i * i + j * j) / (2 * soft * soft)); all += w; sum += w * _ink[(y + j) * wide + Turn(x + i)]; } int k = y * wide + x; print[k] = sum / all; high[k] = rise * print[k] + nail * _cut[k]; } });
        var pixels = new byte[wide * tall * 4]; Parallel.For(0, tall, y =>
        {
            for (int x = 0; x < wide; x++)
            {
                float High(int u, int v) => high[Math.Clamp(v, 0, tall - 1) * wide + Turn(u)]; int k = y * wide + x; float side = (High(x + 1, y) - High(x - 1, y)) / 2, up = (High(x, y - 1) - High(x, y + 1)) / 2;
                pixels[4 * k] = Pack(.5f + side); pixels[4 * k + 1] = Pack(.5f + up); pixels[4 * k + 2] = Pack(Math.Clamp(print[k] * 1.25f, 0, 1)); pixels[4 * k + 3] = Pack(_cut[k]);
            }
        });
        return new(wide, tall, pixels);
        static byte Pack(float x) => (byte)Math.Clamp((int)Round(x * 255), 0, 255);
    }

    /// <summary>
    /// What stands around a bell: I call the living, I mourn the dead. Below it somebody has scratched an answer. The first
    /// two words stand in the middle of the front, which is where the picture begins. See Art/outside/bronze.glsl.
    /// </summary>
    public static Atlas Bell(Font font)
    {
        const int wide = 2304; var all = new Lettering(wide, 192, true, 4242); all.Print(font, "VIVOS · VOCO · MORTVOS · PLANGO · ", -.182f * wide, .818f * wide, 77, 60); all.Scratch("NO ONE CAME", 14, 150, 5.4f); return all.Finish(1, -.30f, 1.5f);
    }
}
