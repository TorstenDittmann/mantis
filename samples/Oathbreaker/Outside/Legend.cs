using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// What stands around a bell: I call the living, I mourn the dead. Below it somebody has scratched an answer. The picture
/// goes once around: slopes from texel to texel in RG, the raised letters in B and the scratches in A. See Art/outside/bronze.glsl.
/// </summary>
internal static class Legend
{
    public const string Words = "VIVOS · VOCO · MORTVOS · PLANGO · ", Answer = "NO ONE CAME";
    private const int Wide = 2304, Tall = 192, Foot = 77, Cap = 60;

    // Straight cuts on a grid four wide and six high, for a hand that has only a nail.
    private static readonly Dictionary<char, string> Cuts = new()
    {
        ['A'] = "00 26 40|12 32", ['C'] = "45 36 16 05 01 10 30 41", ['E'] = "46 06 00 40|03 33", ['M'] = "00 06 23 46 40", ['N'] = "00 06 40 46", ['O'] = "16 05 01 10 30 41 45 36 16",
    };

    public static Atlas Bake(Font font)
    {
        var ink = new float[Wide * Tall]; var cut = new float[Wide * Tall]; static int Turn(int x) => (x % Wide + Wide) % Wide;
        float em = 100f * Cap / font.Rasterize(font.GlyphIndex('V'), 100).Height, scale = em / font.UnitsPerEm; float Step(char c) => c == ' ' ? .30f * em : c == '·' ? .22f * em : font.Advance(font.GlyphIndex(c)) * scale;
        // The words fill the round, and the first two stand in its middle, which is where the picture begins.
        float loose = (Wide - Words.Sum(Step)) / Words.Length, at = -(Words[..12].Sum(Step) + 11 * loose) / 2;
        foreach (char c in Words)
        {
            float step = Step(c);
            if (c == '·')
            {
                float r = Cap * .13f, x0 = at + step / 2, y0 = Foot - Cap * .48f; for (int y = (int)(y0 - r * 2); y <= y0 + r * 2; y++) for (int x = (int)(x0 - r * 2); x <= x0 + r * 2; x++) { int k = y * Wide + Turn(x); ink[k] = Max(ink[k], Math.Clamp(r + .5f - .72f * (Abs(x - x0) + Abs(y - y0)), 0, 1)); }
            }
            else if (c != ' ')
            {
                var g = font.Rasterize(font.GlyphIndex(c), em); for (int y = 0; y < g.Height; y++) for (int x = 0; x < g.Width; x++) { int row = Foot + g.Top + y; if ((uint)row >= Tall) continue; int k = row * Wide + Turn((int)Round(at) + g.Left + x); ink[k] = Max(ink[k], g.Coverage[y * g.Width + x]); }
            }
            at += step + loose;
        }
        // The nail slipped now and then, and went over some strokes twice.
        var dice = new Dice(4242); float unit = 5.4f, pen = -unit * 5.6f * Answer.Length / 2 + 14; foreach (char c in Answer)
        {
            float drop = dice.Swing(2.4f), lean = dice.Swing(.10f) + .05f; if (Cuts.TryGetValue(c, out var lines)) foreach (var line in lines.Split('|'))
            {
                var points = line.Split(' ').Select(p => { var q = new Vector2(p[0] - '0' + dice.Swing(.20f), p[1] - '0' + dice.Swing(.20f)); return new Vector2(pen + (q.X + lean * q.Y) * unit, 150 + drop - q.Y * unit); }).ToArray();
                for (int k = 1; k < points.Length; k++) for (int again = dice.Chance(.35f) ? 2 : 1; again > 0; again--)
                {
                    Vector2 a = points[k - 1], b = points[k], way = Vector2.Normalize(b - a), off = new Vector2(-way.Y, way.X) * (again - 1) * dice.Range(1.2f, 2.2f); a += off - way * dice.Range(0, 1.6f); b += off + way * dice.Range(0, 3.2f); float thick = dice.Range(.85f, 1.35f), deep = dice.Range(.7f, 1), far = Vector2.Distance(a, b);
                    for (int y = (int)(Min(a.Y, b.Y) - 3); y <= Max(a.Y, b.Y) + 3; y++) for (int x = (int)(Min(a.X, b.X) - 3); x <= Max(a.X, b.X) + 3; x++)
                    {
                        var p = new Vector2(x, y) - a; float t = Math.Clamp(Vector2.Dot(p, way), 0, far), w = deep * Math.Clamp(thick * (.45f + .55f * Relief.Smooth(0, 5, Min(t, far - t))) + .5f - (p - way * t).Length(), 0, 1); if ((uint)y >= Tall) continue; int i = y * Wide + Turn(x); cut[i] = Max(cut[i], w);
                    }
                }
            }
            pen += unit * 5.6f;
        }
        // A mould of loam leaves round letters.
        var high = new float[Wide * Tall]; Parallel.For(0, Tall, y => { for (int x = 0; x < Wide; x++) { float sum = 0, all = 0; for (int j = -3; j <= 3; j++) for (int i = -3; i <= 3; i++) { if ((uint)(y + j) >= Tall) continue; float w = Exp(-(i * i + j * j) / 4.5f); all += w; sum += w * ink[(y + j) * Wide + Turn(x + i)]; } high[y * Wide + x] = sum / all - .30f * cut[y * Wide + x]; } });
        var pixels = new byte[Wide * Tall * 4]; Parallel.For(0, Tall, y =>
        {
            for (int x = 0; x < Wide; x++)
            {
                float High(int u, int v) => high[Math.Clamp(v, 0, Tall - 1) * Wide + Turn(u)]; int k = y * Wide + x; float side = (High(x + 1, y) - High(x - 1, y)) / 2, up = (High(x, y - 1) - High(x, y + 1)) / 2;
                pixels[4 * k] = Pack(.5f + side); pixels[4 * k + 1] = Pack(.5f + up); pixels[4 * k + 2] = Pack(Math.Clamp(high[k] * 1.25f, 0, 1)); pixels[4 * k + 3] = Pack(cut[k]);
            }
        });
        return new(Wide, Tall, pixels);
        static byte Pack(float x) => (byte)Math.Clamp((int)Round(x * 255), 0, 255);
    }
}
