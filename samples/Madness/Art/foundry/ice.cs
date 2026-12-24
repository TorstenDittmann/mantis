using System.Numerics;
using static System.MathF;
using static Noise;

static class IceWorks
{
    public static readonly Recipe[] All = [new("glacier", "ice.cs", 2.5f, 2.5f, 2048, Glacier), new("clearice", "ice.cs", 2f, 2f, 2048, Clear), new("rubble", "ice.cs", 2f, 2f, 2048, Rubble)];

    /// <summary>Old ice that wind and sun have licked into shallow cups with sharp rims between them, white with old air and blue in the hollows.</summary>
    private static void Glacier(Matter m)
    {
        var cups = m.Grow((u, v) => { float a = u + .022f * Fbm(u, v, 6, 4, 1), b = v + .022f * Fbm(u, v, 6, 4, 2); var c = Cells(a, b, 8, 11, 3, .9f); var d = Cells(a, b, 19, 26, 4, .9f); return .72f * c.Near * c.Near + .28f * d.Near * d.Near; }); var firn = m.Grow((u, v) => Fbm(u, v, 40, 5, 5, .62f)); var grain = m.Grow((u, v) => { var c = Cells(u, v, 260, 260, 6); return Of(c.Id, 1) * .6f + .5f - c.Near; }); var layer = m.Grow((u, v) => { float p = v * 17 + 1.5f * Wave(u, v, 1, 2, 7) + .5f * Fbm(u, v, 5, 4, 8); int k = (int)Floor(p); return float.Lerp(Dice((k % 17 + 17) % 17, 0, 9), Dice(((k + 1) % 17 + 17) % 17, 0, 9), Smooth(0, 1, p - k)); }); var crack = m.Grow((u, v) => { float a = u + .012f * Fbm(u, v, 9, 4, 11), b = v + .012f * Fbm(u, v, 9, 4, 12); return (1 - Smooth(.003f, .014f, Abs(Wave(a, b, 2, 3, 13)))) * Smooth(0, .4f, Wave(u, v, 4, 4, 14)); });
        m.Each((u, v, at) => m.Height.V[at] = cups.V[at] * .085f + firn.V[at] * .004f + grain.V[at] * .0012f - crack.V[at] * .010f + layer.V[at] * .005f); var low = m.Hollow(.10f); var edge = m.Crest(.02f); var cloud = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 3, 6, 20, .55f)).Even();
        Vector3 white = Matter.Hex(0xe3ecf0), blue = Matter.Hex(0x9cc4d6), deep = Matter.Hex(0x4f8ba6), dust = Matter.Hex(0xa39d8f);
        m.Each((u, v, at) => { float c = cloud.V[at], d = low.V[at], e = Smooth(.1f, .8f, edge.V[at]); var col = Vector3.Lerp(white, blue, Math.Clamp(.15f + .55f * d + .45f * (c - .4f) + .25f * (layer.V[at] - .5f), 0, 1)); col = Vector3.Lerp(col, deep, Math.Clamp(crack.V[at] * .8f + Smooth(.6f, 1, d) * .35f, 0, 1)); col = Vector3.Lerp(col, white, e * .7f); col = Vector3.Lerp(col, dust, Smooth(.78f, 1, layer.V[at]) * .22f); m.Color[at] = col * (.95f + .06f * grain.V[at]); m.Rough.V[at] = Math.Clamp(.26f + .30f * e + .22f * (1 - c) + .10f * firn.V[at] + .10f * grain.V[at] - .10f * d, .06f, 1); });
    }

    /// <summary>Clear ice of a frozen floor or wall: dark, with white sheets of cracks that hang inside it, strings of bubbles and frost on top.</summary>
    private static void Clear(Matter m)
    {
        float Sheet(float u, float v, int fx, int fy, int seed, float side, float wide) { float a = u + .02f * Fbm(u, v, 7, 5, seed + 1), b = v + .02f * Fbm(u, v, 7, 5, seed + 2), w = Wave(a, b, fx, fy, seed) * side; return Smooth(-.1f, .3f, Wave(u, v, fx + 2, fy + 1, seed + 3)) * (w > 0 ? Exp(-w / wide) * (.55f + .45f * Fbm(u, v, 90, 3, seed + 4)) : Exp(w / .006f)); }
        var sheets = m.Grow((u, v) => { float s = 0; for (int k = 0; k < 5; k++) s = Max(s, Sheet(u, v, 1 + k, 2 + k * 2 % 5, 30 + k * 11, (k & 1) * 2 - 1, .10f / (1 + k * .6f)) * (1 - k * .12f)); return s; }); var bubbles = m.Grow((u, v) => { float s = 0; for (int k = 0; k < 3; k++) { int n = 34 << k; var c = Cells(u, v, n, n, 50 + k); float r = .08f + .20f * Of(c.Id, 2); if (Of(c.Id, 1) > .93f - .35f * Smooth(.1f, .5f, Fbm(u, v, 5, 4, 60))) s = Max(s, Smooth(r, r * .8f, c.Near) * (.35f + .65f * Smooth(r * .3f, r, c.Near))); } return s; }); var frost = m.Grow((u, v) => Smooth(.12f, .55f, Fbm(u, v, 5, 7, 70, .62f))); var wave = m.Grow((u, v) => Fbm(u, v, 5, 4, 80)); var scratch = m.Grow((u, v) => Scratches(u, v, 9, 90, .012f, .6f)); var grit = m.Grow((u, v) => Fbm(u, v, 220, 2, 91, .7f));
        Vector3 deep = Matter.Hex(0x16303a), blue = Matter.Hex(0x4d8296), white = Matter.Hex(0xdfe9ec); var cloud = m.Grow((u, v) => .5f + .5f * Fbm(u, v, 3, 5, 92)).Even();
        m.Each((u, v, at) => { float s = Math.Clamp(sheets.V[at], 0, 1), f = frost.V[at], b = bubbles.V[at]; m.Height.V[at] = wave.V[at] * .010f + f * (.0010f + .0009f * grit.V[at]) - scratch.V[at] * .0006f; var col = Vector3.Lerp(deep, blue, cloud.V[at] * .6f); col = Vector3.Lerp(col, white, Math.Clamp(s * .75f + b * .5f * (1 - s) + f * .55f + scratch.V[at] * .3f, 0, 1)); m.Color[at] = col; m.Rough.V[at] = Math.Clamp(.05f + .52f * f + .10f * s + .25f * scratch.V[at], .04f, 1); });
    }

    /// <summary>Broken stone on the ground: pieces from fist to gravel, thrown over each other, with dust between them.</summary>
    private static void Rubble(Matter m)
    {
        var tone = new Field(m.Size); var dust = m.Grow((u, v) => Fbm(u, v, 9, 6, 1) * .004f + Fbm(u, v, 120, 3, 2, .7f) * .0012f);
        m.Each((u, v, at) =>
        {
            float best = dust.V[at] + .004f, own = -1; float a0 = u + .0035f * Fbm(u, v, 40, 4, 3), b0 = v + .0035f * Fbm(u, v, 40, 4, 4);
            for (int level = 0; level < 5; level++)
            {
                int n = 7 * (int)Pow(1.9f, level); float cell = m.Recipe.Wide / n, x = a0 * n, y = b0 * n; int ix = (int)Floor(x), iy = (int)Floor(y);
                for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
                {
                    int cx = ((ix + i) % n + n) % n, cy = ((iy + j) % n + n) % n, s = 100 + level * 50; if (Dice(cx, cy, s) > .82f + level * .03f) continue; float dx = x - (ix + i + .2f + .6f * Dice(cx, cy, s + 1)), dy = y - (iy + j + .2f + .6f * Dice(cx, cy, s + 2)), size = .40f + .42f * Dice(cx, cy, s + 3), h = 9; if (dx * dx + dy * dy > 1.4f) continue;
                    // A stone is what several cuts have left: the lowest of a few tilted planes.
                    for (int k = 0; k < 9; k++) { float turn = Tau * (k + Dice(cx * 9 + k, cy, s + 4)) / 9, steep = k < 6 ? 1.5f + 2.2f * Dice(cx * 9 + k, cy, s + 5) : .12f + .35f * Dice(cx * 9 + k, cy, s + 5), far = k < 6 ? size * (.75f + .5f * Dice(cx * 9 + k, cy, s + 6)) : size * 1.4f; h = Min(h, (far - (dx * Cos(turn) + dy * Sin(turn))) * steep); }
                    h = Min(h, size * (.62f + .4f * Dice(cx, cy, s + 7))); h = h * cell * .62f - cell * .10f; if (h > best) { best = h; own = Dice(cx, cy, s + 8); }
                }
            }
            m.Height.V[at] = best; tone.V[at] = own;
        });
        m.Height = m.Height.Blur(1); var fine = m.Grow((u, v) => Fbm(u, v, 60, 5, 5, .65f)); m.Each((u, v, at) => { if (tone.V[at] >= 0) m.Height.V[at] += fine.V[at] * .0022f; }); var low = m.Hollow(.05f); var tiny = m.Hollow(.012f); var edge = m.Crest(.006f);
        Vector3 blue = Matter.Hex(0x3f4245), brown = Matter.Hex(0x554d43), pale = Matter.Hex(0x8b887f), ground = Matter.Hex(0x4c463d), dark = Matter.Hex(0x12110f);
        m.Each((u, v, at) => { float o = tone.V[at], f = fine.V[at]; var col = o < 0 ? ground * (.9f + .4f * f) : Vector3.Lerp(blue, brown, Smooth(.3f, .9f, o)) * (.62f + .75f * (o * 7 % 1) + .35f * f); col = Vector3.Lerp(col, dark, Math.Clamp(low.V[at] * .55f + tiny.V[at] * .45f, 0, .93f)); col = Vector3.Lerp(col, pale, Smooth(.25f, .9f, edge.V[at]) * .3f); m.Color[at] = Vector3.Max(col, new(.006f)); m.Rough.V[at] = Math.Clamp(.80f + .14f * f, .5f, 1); });
    }
}
