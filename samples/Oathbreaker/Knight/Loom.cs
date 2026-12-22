using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// Weaves the cloth of a cloak: what was sewn on it, and everything that has happened to it since. U runs across from edge to edge and V from the pins
/// to the hem. The color's alpha is where the cloth is gone, so its frayed edge cuts the shadow too. Occlusion says how clean it is.
/// </summary>
internal static class Loom
{
    /// <summary>The parts of a cloak nobody sews: tears that run up from the hem. A tear stands at U and begins at V.</summary>
    public static (float U, float V)[] Tears(Drape cut, int columns)
    {
        var random = new Random(cut.Seed); if (cut.Torn < .4f) return [];
        return [.. Enumerable.Range(0, 4).Select(k => ((5 + k * 8 + random.Next(5)) / (float)columns, .58f + .27f * random.NextSingle()))];
    }

    public static SurfaceMaps Weave(Drape cut, (float U, float V)[] tears, int wide)
    {
        const int Tall = 1024; var random = new Random(cut.Seed * 31 + 7); float fall = cut.Fall, texel = fall / Tall;
        var broad = Grain.Fractal(512, 4, 5, random); var fine = Grain.Fractal(512, 32, 4, random); var lint = Grain.Fractal(512, 8, 6, random);
        // One tile of noise is a metre wide.
        static float At(float[] n, float x, float y)
        {
            x = x * 512 + 5120.5f; y = y * 512 + 5120.5f; int i = (int)x, j = (int)y; float u = x - i, v = y - j; int a = i & 511, b = i + 1 & 511, c = (j & 511) * 512, d = (j + 1 & 511) * 512;
            float top = n[c + a] + (n[c + b] - n[c + a]) * u, low = n[d + a] + (n[d + b] - n[d + a]) * u; return top + (low - top) * v;
        }
        static float Ease(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
        static float Line(float far, float half, float soft = .0008f) => Math.Clamp((half - Abs(far)) / soft + .5f, 0, 1);
        static float Hash(int x, int y = 0) { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ h >> 13) * 1274126177; return (h >> 8 & 0xffff) / 65535f; }
        float Half(float v) => float.Lerp(cut.Pins, cut.Hem, Pow(v, .8f));

        // Swords have been through it, twice mended with coarse thread and once not. Places in metres from the middle and down from the pins.
        (Vector2 From, Vector2 To, bool Sewn)[] cuts = cut.Torn > .4f ? [(new(-.11f, .30f), new(.02f, .41f), true), (new(.20f, .47f), new(.12f, .62f), true), (new(-.27f, .66f), new(-.21f, .79f), false)] : [];
        var holes = Enumerable.Range(0, (int)(26 * cut.Torn)).Select(_ => { float v = .45f + .53f * Sqrt(random.NextSingle()); return (At: new Vector2((random.NextSingle() * 2 - 1) * .95f * Half(v), v * fall), Radius: .003f + .010f * Pow(random.NextSingle(), 3)); }).ToArray();
        // A patch from another cloak, a little askew.
        (Vector2 At, Vector2 Half, float Turn)? patch = cut.Torn > .4f ? (new(.30f, .80f), new(.075f, .058f), .22f) : null;

        var height = new float[wide * Tall]; var paint = new byte[wide * Tall * 4]; var shape = new byte[wide * Tall * 4]; var feel = new byte[wide * Tall * 4];
        Parallel.For(0, Tall, y =>
        {
            float v = (y + .5f) / Tall, down = v * fall, half = Half(v), across = 2 * half / wide;
            for (int x = 0; x < wide; x++)
            {
                float u = (x + .5f) / wide, side = (2 * u - 1) * half, edge = (half - Abs(side)) * .92f; var p = new Vector2(side, down); int i = y * wide + x;
                float b = At(broad, side, down), f = At(fine, side, down), l = At(lint, side * 1.7f, down * .35f);

                // How much cloth is left below this point, straight down. Single threads hang out of the edge.
                float bite = Pow(At(broad, u * .83f, .37f), 1.6f) * .26f + At(fine, u * 1.1f, .71f) * .045f + At(lint, u * 2.3f, .13f) * .03f, left = fall - down - cut.Torn * bite;
                float strand = Hash(x / 2) > .45f ? .034f * Pow(Hash(x / 2, 5), 2.2f) * Min(1, cut.Torn * 2) : 0, hole = Min(left + strand, 1);
                foreach (var (at, from) in tears)
                {
                    if (v < from) continue; float open = (v - from) / (1 - from), middle = (2 * at - 1) * half + (At(fine, .3f, down * .8f) - .5f) * .03f * open, room = (.0015f + .030f * open * open) * (.6f + .9f * At(lint, at * 7, down * 1.3f));
                    float loose = Hash(y / 2, x < at * wide ? 1 : 2) > .5f ? .012f * Hash(y / 2, x < at * wide ? 3 : 4) * Min(1, open * 5) : 0; hole = Min(hole, Abs(side - middle) - room + loose);
                }
                float burnt = 0, stitch = 0, welt = 0, slit = 0;
                foreach (var (at, radius) in holes) { var way = p - at; float far = way.Length(); if (far > .05f) continue; far -= radius * (.6f + .9f * At(fine, at.X + way.X * 3, at.Y + way.Y * 3)); hole = Min(hole, far); burnt = Max(burnt, 1 - Ease(0, .009f, far)); }
                foreach (var (from, to, sewn) in cuts)
                {
                    var way = to - from; float length = way.Length(); way /= length; var q = p - from; float along = Vector2.Dot(q, way), off = q.X * -way.Y + q.Y * way.X; if (along < -.02f || along > length + .02f || Abs(off) > .05f) continue;
                    float t = Math.Clamp(along / length, 0, 1); off += .006f * Sin(t * 9 + from.X * 40);
                    if (!sewn) { hole = Min(hole, Abs(off) - .011f * Sin(PI * t) * (.6f + .8f * At(lint, along * 3, .2f)) + (Hash(y / 2, x / 60) > .6f ? .004f : 0)); continue; }
                    slit = Max(slit, Line(off, .0011f) * (along > 0 && along < length ? 1 : 0)); welt = Max(welt, (1 - Ease(.002f, .016f, Abs(off))) * (along > 0 && along < length ? 1 : 0));
                    float step = along / .0125f, cell = Floor(step), lean = (step - cell - .5f) * .0125f - off * .35f * (Hash((int)cell, 9) - .2f); if (along > .004f && along < length - .004f) stitch = Max(stitch, Line(lean, .0011f, .0007f) * Line(off, .0085f + .004f * Hash((int)cell, 11), .001f));
                }
                float other = 0;
                if (patch is { } sewnOn)
                {
                    var q = Vector2.Transform(p - sewnOn.At, Matrix3x2.CreateRotation(sewnOn.Turn)); q += new Vector2(.004f * Sin(q.Y * 70), .003f * Sin(q.X * 60)); var d = Vector2.Abs(q) - sewnOn.Half; float far = Max(d.X, d.Y); other = Math.Clamp(-far / .0008f + .5f, 0, 1);
                    if (Abs(far) < .012f) { float along = d.X > d.Y ? q.Y : q.X, step = along / .0135f, cell = Floor(step); stitch = Max(stitch, Line((step - cell - .5f) * .0135f - far * .3f, .0011f, .0007f) * Line(far + .001f, .0065f, .001f)); }
                }

                // Two couched lines with a running vine along both edges and the hem, worn away in places.
                float rim = Min(edge, fall - down + .0f), run = edge < fall - down ? down : side; float line = Max(Line(rim - .026f, .0022f), Line(rim - .078f, .0022f)), wave = rim - .052f - .014f * Sin(run * 74);
                float vine = Line(wave, .0016f), turn = run * 74 / PI, bud = Floor(turn) + .5f, lx = (turn - bud) * PI / 74, ly = rim - .052f + .010f * ((int)Abs(bud) % 2 == 0 == bud > 0 ? 1 : -1); float leaf = Math.Clamp((.0068f - Sqrt(lx * lx * .45f + ly * ly)) / .001f + .5f, 0, 1);
                float gold = cut.Border.W <= 0 ? 0 : Max(line, Max(vine, leaf)) * Ease(1.06f - cut.Border.W, .74f - cut.Border.W * .5f, b * .75f + .25f * f) * (down > .02f ? 1 : 0);

                // The raven of the house. The knight unpicked it: the wool under the silver never faded, the needle's holes stayed, and so did a few threads.
                float ghost = 0, needle = 0, silver = 0;
                if (cut.Raven > 0)
                {
                    const float Size = .60f; float bird = Heraldry.Raven(new(side / Size + .5f, (down - .055f) / Size + .08f)) * Size; ghost = Math.Clamp(.5f - (bird + .004f * (l - .5f)) / .003f, 0, 1) * cut.Raven;
                    // Satin threads run up and down in the breast and out along the feathers.
                    float ring = Line(bird, .0013f), beat = Hash((int)Floor((side + down * .6f) / .0055f), (int)Floor((down - side * .6f) / .0055f)), satin = .5f + .5f * Sin((Abs(side) * 1.5f + down) * 1900), kept = Ease(.64f, .76f, At(broad, side * 1.6f + .4f, down * 1.6f) + .25f * (satin - .5f) + .3f * (l - .5f));
                    needle = ring * (beat > .42f ? 1 : 0) * cut.Raven; silver = Max(ghost * kept * (.35f + .65f * satin), ring * Ease(.56f, .64f, At(broad, side * 2.1f, down * 2.1f + .3f)) * (.4f + .6f * beat));
                }

                // The lord wears feathers, black silk on black velvet, each row under the one above it.
                float quill = 0, barb = 0, shade = 0, plume = 0;
                if (cut.Plumage > 0)
                {
                    const float Row = .072f, Long = .31f; const int Count = 21; int top = (int)Floor(down / Row);
                    for (int r = top - 4; r <= top; r++)
                    {
                        // Each keeps its own length, lean and split. Its tip is a point.
                        float g = u * Count + (r & 1) * .5f, s = (g - Floor(g) - .5f) * 2; int which = (int)Floor(g) + r * 57; float t = (down - r * Row) / (Long * (.86f + .22f * Hash(which, 1))); if (t is < 0 or > 1) continue; s += (Hash(which, 2) - .5f) * .35f * t * t;
                        float w = 1.10f * Pow(1 - Pow(t, 3.2f), .62f), split = .45f + .45f * Hash(which, 3); if (Abs(s) > w) continue; float reach = half / Count, inward = (w - Abs(s)) * reach;
                        if (t > .4f && Abs(t - split - .16f * (1 - Abs(s))) * Long < .0016f * Ease(.12f, .5f, Abs(s)) && Hash(which, 4) > .5f) continue;
                        plume = 1; shade = Ease(0, .0045f, inward) * (.35f + .65f * Ease(.15f, .95f, t)); quill = Line(s * reach, .0016f * (1 - .7f * t), .001f) * Ease(1, .8f, t); barb = Sin((t * Long - Abs(s) * reach * 1.5f) * 1150 + Hash(which, 5) * 6); break;
                    }
                }

                // Rain and road climb from the hem in tide lines, and what a horse threw up lies in drops above them.
                float climb = .30f * cut.Torn * (.35f + 1.1f * At(broad, side * .9f + .2f, .6f)) + .05f * (f - .5f), mud = Ease(climb + .02f, climb * .25f, left), tide = Line(left - climb * .8f, .004f, .006f) * .5f; float drop = Ease(.72f, .80f, At(fine, side * 1.9f, down * 1.9f)) * Ease(.62f, .1f, left) * cut.Torn;
                mud = Math.Clamp(Max(mud, Max(tide, drop)) + mud * (l - .5f) * .8f, 0, 1) * Min(1, cut.Torn * 1.6f);
                // Sun has eaten the red where folds stand out and on the shoulders.
                float fold = .5f - .5f * Cos((2 * u - 1) * PI * 11), sun = cut.Torn * Math.Clamp((.85f - down) * .85f + .25f * fold + .7f * (b - .5f) + .5f * (l - .5f), 0, 1);

                var dye = new Vector3(cut.Cloth.X, cut.Cloth.Y, cut.Cloth.Z); var wool = dye * (.74f + .34f * b + .30f * (l - .5f) + .22f * (f - .5f)); float grey = Vector3.Dot(dye, new(.5f, .3f, .2f));
                wool = Vector3.Lerp(wool, Vector3.Lerp(wool, new Vector3(grey), .25f) * 1.45f + new Vector3(.016f, .009f, .003f), sun * .85f * (1 - ghost)); wool = Vector3.Lerp(wool, dye * new Vector3(.62f, .45f, .5f) * (.75f + .4f * f), ghost * .85f);
                wool = Vector3.Lerp(wool, new Vector3(.030f, .024f, .021f) * (.7f + .6f * l), other); wool = Vector3.Lerp(wool, new Vector3(.052f, .037f, .025f) * (.45f + .8f * f + .3f * l), mud * .85f); wool = Vector3.Lerp(wool, new Vector3(.004f, .003f, .003f), Max(burnt * .95f, Max(slit, needle * .8f)));
                if (cut.Plumage > 0) wool = Vector3.Lerp(wool, new Vector3(.0085f, .0095f, .0150f) * (.25f + 1.0f * shade + .5f * quill + .16f * barb * shade), plume * cut.Plumage);
                wool = Vector3.Lerp(wool, new Vector3(.16f, .125f, .085f) * (.6f + .6f * f), stitch); wool = Vector3.Lerp(wool, new Vector3(.20f, .195f, .19f), silver * .85f); wool = Vector3.Lerp(wool, new Vector3(cut.Border.X, cut.Border.Y, cut.Border.Z) * (.55f + .45f * Sin((run + rim * .8f) * 2300)), gold * (1 - mud * .7f));

                float rough = cut.Cloth.W; if (plume > 0) rough = float.Lerp(rough, .78f + .07f * barb + .16f * (1 - shade) - .14f * quill, cut.Plumage); rough = float.Lerp(rough, .45f, Max(gold, silver)); rough = float.Lerp(rough, .97f, mud);
                float crease = 1 - Abs(2 * At(broad, side * .8f + down * .3f, down * .55f + .1f) - 1), small = 1 - Abs(2 * At(fine, side * .45f, down * .30f) - 1), seam = Min(Abs(u - 1 / 3f), Abs(u - 2 / 3f)) * 2 * half;
                height[i] = cut.Torn * (.0050f * Pow(crease, 4) + .0022f * Pow(small, 3)) + .0008f * f + .0012f * Max(gold, silver * .7f) + .0014f * stitch - .0016f * slit + .0016f * welt + .0009f * other - .0009f * needle + .0010f * mud * f + (.0010f * (1 - Ease(.002f, .010f, seam)) - .0012f * Line(seam, .0008f)) * (cut.Plumage > 0 ? 0 : 1)
                    + cut.Plumage * plume * (.0011f * shade + .0008f * quill + .00011f * barb);
                paint[4 * i] = Tone(wool.X); paint[4 * i + 1] = Tone(wool.Y); paint[4 * i + 2] = Tone(wool.Z); paint[4 * i + 3] = Byte(.5f + hole / .004f);
                feel[4 * i] = Byte(1 - mud); feel[4 * i + 1] = Byte(rough); feel[4 * i + 2] = Byte(Max(gold, silver * .8f) * (1 - mud) * .75f); feel[4 * i + 3] = 255;
            }
        });
        Parallel.For(0, Tall, y =>
        {
            float across = 2 * Half((y + .5f) / Tall) / wide;
            for (int x = 0; x < wide; x++)
            {
                int i = y * wide + x, l = Math.Max(x - 1, 0) + y * wide, r = Math.Min(x + 1, wide - 1) + y * wide, a = Math.Max(y - 1, 0) * wide + x, b = Math.Min(y + 1, Tall - 1) * wide + x;
                var n = Vector3.Normalize(new((height[l] - height[r]) / (2 * across), (height[a] - height[b]) / (2 * texel), 1)); shape[4 * i] = Byte(.5f + .5f * n.X); shape[4 * i + 1] = Byte(.5f + .5f * n.Y); shape[4 * i + 2] = Byte(.5f + .5f * n.Z); shape[4 * i + 3] = 255;
            }
        });
        TextureMap Map(byte[] pixels) => new(new Atlas(wide, Tall, pixels), WrapS: 33071, WrapT: 33071, Anisotropy: 8); var touch = Map(feel);
        return new(Map(paint), Map(shape), touch, touch, Alpha: AlphaMode.Mask, DoubleSided: true);
    }

    private static byte Byte(float x) => (byte)Math.Clamp((int)Round(x * 255), 0, 255);
    private static byte Tone(float x) => Byte(Pow(Max(x, 0), 1 / 2.2f));
}
