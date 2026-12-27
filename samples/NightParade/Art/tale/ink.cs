#!/usr/bin/env dotnet
// Paint a yokai the way the old books do: from three captures of its model on the turntable, albedo, normals and depth, it makes a picture in ink and five flat colours
// on nothing, so that it can lie on any paper. shoot.sh makes the captures and calls this.
// Usage: dotnet run -c Release --file samples/NightParade/Art/tale/ink.cs -- FOLDER NAME OUT.png [height] [tone: how dark it is, 1 as it is]
#:property PublishAot=false
#:property ExperimentalFileBasedProgramEnableIncludeDirective=true
#:include ../../../../tools/Support/Zip.cs
#:include ../../../../tools/Support/Png.cs
using Mantis.Tools;

string from = Path.Combine(args[0], args[1]); int high = args.Length > 3 ? int.Parse(args[3]) : 640; float dark = args.Length > 4 ? float.Parse(args[4], System.Globalization.CultureInfo.InvariantCulture) : 1;
PngImage albedo = Png.Read(File.ReadAllBytes(from + "-albedo.png")), normals = Png.Read(File.ReadAllBytes(from + "-normals.png")), depth = Png.Read(File.ReadAllBytes(from + "-depth.png"));
int W = albedo.Width, H = albedo.Height, N = W * H; float A(int i, int k) => albedo.Pixels[i * albedo.Channels + k] / 255f; float M(int i, int k) => normals.Pixels[i * normals.Channels + k] / 127.5f - 1; float D(int i) => depth.Pixels[i * depth.Channels] / 255f;

// What belongs to the figure: neither the empty sky nor the grey board that it stands on.
var body = new float[N]; for (int i = 0; i < N; i++) { bool sky = normals.Pixels[i * normals.Channels + 2] < 4 && Math.Abs(M(i, 0)) < .02f && Math.Abs(M(i, 1)) < .02f, board = M(i, 1) > .985f && Math.Abs(A(i, 0) - .50f) < .06f && Math.Abs(A(i, 2) - .52f) < .06f; float flat = MathF.Max(Math.Abs(M(i, 0)), MathF.Max(Math.Abs(M(i, 1)), Math.Abs(M(i, 2)))); sky |= flat > .985f && A(i, 0) + A(i, 1) + A(i, 2) < .24f; board |= flat > .985f && Math.Abs(A(i, 0) - .50f) < .03f && Math.Abs(A(i, 1) - .50f) < .03f && Math.Abs(A(i, 2) - .52f) < .03f; body[i] = sky || board ? 0 : 1; }
// Far behind the middle of the picture there is only weather: the ring of mist, clouds and stars.
var mids = Enumerable.Range(0, N).Where(i => body[i] > 0 && Math.Abs(i % W - W / 2) < W / 8 && Math.Abs(i / W - H / 2) < H / 8).Select(D).Order().ToArray(); float back = mids.Length > 0 ? mids[mids.Length / 2] - .085f : .48f; for (int i = 0; i < N; i++) if (D(i) < back) body[i] = 0;
// The seam between the board and the night is one or two pixels wide. It is no figure, and nothing may run along it.
{ var was = (float[])body.Clone(); for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) if (was[y * W + x] > 0) { int up = 0, across = 0; for (int d = 1; d <= 3; d++) { up += y >= d && was[(y - d) * W + x] > 0 ? 1 : 0; up += y + d < H && was[(y + d) * W + x] > 0 ? 1 : 0; across += x >= d && was[y * W + x - d] > 0 ? 1 : 0; across += x + d < W && was[y * W + x + d] > 0 ? 1 : 0; } if (up < 2 || across < 2) body[y * W + x] = 0; } }
// Whatever runs out of the picture to the left or right stood there by accident.
var stack = new Stack<int>(); for (int y = 0; y < H; y++) foreach (int x in new[] { 0, W - 1 }) stack.Push(y * W + x);
while (stack.TryPop(out int i)) { if (body[i] == 0) continue; body[i] = 0; int x = i % W, y = i / W; if (x > 0) stack.Push(i - 1); if (x < W - 1) stack.Push(i + 1); if (y > 0) stack.Push(i - W); if (y < H - 1) stack.Push(i + W); }
// What floats by, petals and flakes, is small beside the figure and hangs on nothing.
{
    var piece = new int[N]; var sizes = new List<int> { 0 }; for (int s = 0; s < N; s++) if (body[s] > 0 && piece[s] == 0) { int size = 0; stack.Push(s); piece[s] = sizes.Count; while (stack.TryPop(out int i)) { size++; int x = i % W, y = i / W; void To(int k) { if (body[k] > 0 && piece[k] == 0) { piece[k] = sizes.Count; stack.Push(k); } } if (x > 0) To(i - 1); if (x < W - 1) To(i + 1); if (y > 0) To(i - W); if (y < H - 1) To(i + W); } sizes.Add(size); }
    int whole = sizes.Max(); for (int i = 0; i < N; i++) if (sizes[piece[i]] < whole * .12f) body[i] = 0;
}
int left = W, right = 0, top = H, low = 0; for (int i = 0; i < N; i++) if (body[i] > 0) { int x = i % W, y = i / W; left = Math.Min(left, x); right = Math.Max(right, x); top = Math.Min(top, y); low = Math.Max(low, y); }

float Hash(int x, int y, int s) { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1274126177); h = (h ^ h >> 13) * 1274126177; return ((h ^ h >> 16) & 0xffffff) / 16777216f; }
float Noise(float x, float y, int s) { int a = (int)MathF.Floor(x), b = (int)MathF.Floor(y); float u = x - a, v = y - b; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); return (Hash(a, b, s) * (1 - u) + Hash(a + 1, b, s) * u) * (1 - v) + (Hash(a, b + 1, s) * (1 - u) + Hash(a + 1, b + 1, s) * u) * v; }
float Cloud(float x, float y, int s) => Noise(x, y, s) * .55f + Noise(x * 2.1f, y * 2.1f, s + 1) * .3f + Noise(x * 4.3f, y * 4.3f, s + 2) * .15f;
float Step(float a, float b, float t) { t = Math.Clamp((t - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
float[] Soft(float[] f, int r, bool inside) // A blur that does not leave the figure.
{
    var weight = inside ? body : [.. Enumerable.Repeat(1f, N)]; float[] Pass(float[] v, float[] w, bool across) { var o = new float[N]; Parallel.For(0, across ? H : W, line => { int n = across ? W : H, step = across ? 1 : W, at = across ? line * W : line; float sum = 0, all = 0; for (int k = -r; k < n; k++) { int add = k + r, gone = k - r - 1; if (add < n) { sum += v[at + add * step]; all++; } if (gone >= 0) { sum -= v[at + gone * step]; all--; } if (k >= 0) o[at + k * step] = sum / MathF.Max(1, all); } }); return o; }
    var top1 = f.Zip(weight, (a, b) => a * b).ToArray(); var w1 = weight; for (int k = 0; k < 2; k++) { top1 = Pass(Pass(top1, w1, true), w1, false); w1 = Pass(Pass(w1, w1, true), w1, false); } return [.. top1.Zip(w1, (a, b) => b > .001f ? a / b : 0)];
}

// How much ink each place wants: dark skin and the side that looks away from the light, which comes from the upper left.
var light = new float[N]; var want = new float[N]; for (int i = 0; i < N; i++) light[i] = A(i, 0) * .3f + A(i, 1) * .59f + A(i, 2) * .11f;
var sorted = light.Where((_, i) => body[i] > 0).Order().ToArray(); float least = sorted[sorted.Length / 20], most = sorted[^(sorted.Length / 40)];
for (int i = 0; i < N; i++) { float n = -.42f * M(i, 0) + .62f * M(i, 1) + .5f * M(i, 2); want[i] = body[i] * Math.Clamp((.62f * (1 - Math.Clamp((light[i] - least) / (most - least), 0, 1)) + .46f * (.5f - .5f * n)) * dark, 0, 1); }
var wide = Soft(want, 9, true); var close = Soft(want, 2, true); var near = Soft(want, 5, true);

// The brush follows the edges of the form: where the depth jumps the line is thick, where the skin folds it is thin, and it breaks where the hand was quick.
var edge = new float[N]; var fold = new float[N]; Parallel.For(3, H - 3, y => { for (int x = 3; x < W - 3; x++)
{
    int i = y * W + x; if (body[i] == 0 && body[i - 2] == 0 && body[i + 2] == 0 && body[i - 2 * W] == 0 && body[i + 2 * W] == 0) continue; float jump = 0, turn = 0;
    foreach (int s in (int[])[1, W, W + 1, W - 1]) { int a = i - s, b = i + s; jump = MathF.Max(jump, MathF.Abs(body[a] - body[b])); if (body[a] * body[b] > 0) { jump = MathF.Max(jump, MathF.Abs(D(a) + D(b) - 2 * D(i)) * 60 + MathF.Max(0, MathF.Abs(D(a) - D(b)) * 34 - .5f)); turn = MathF.Max(turn, 1 - (M(a, 0) * M(b, 0) + M(a, 1) * M(b, 1) + M(a, 2) * M(b, 2))); } }
    edge[i] = Step(.45f, 1, jump); fold[i] = Step(.10f, .75f, turn);
} });
var crowd = Soft(edge, 7, false); var thick = new float[N]; Parallel.For(6, H - 6, y => { for (int x = 6; x < W - 6; x++)
{
    // The line swells and thins out as a loaded brush does.
    float reach = .35f + 4.2f * MathF.Pow(Cloud(x / 46f, y / 46f, 5), 1.7f) * Step(.42f, .16f, crowd[y * W + x]); int r = (int)MathF.Ceiling(reach); float best = 0; for (int dy = -r; dy <= r; dy++) for (int dx = -r; dx <= r; dx++) { float e = edge[(y + dy) * W + x + dx]; if (e > .3f) best = MathF.Max(best, e * Math.Clamp(reach + .5f - MathF.Sqrt(dx * dx + dy * dy), 0, 1)); } thick[y * W + x] = best;
} });

// The five colours of the old books: vermilion, malachite, indigo, ochre, and white from shells. Each lies flat, and only where the thing itself has it.
(float R, float G, float B, float Strong)[] pots = [(.72f, .17f, .10f, .62f), (.25f, .43f, .27f, .58f), (.18f, .27f, .48f, .56f), (.78f, .50f, .13f, .60f), (.95f, .92f, .85f, .70f)];
int Pot(int i)
{
    float r = A(i, 0), g = A(i, 1), b = A(i, 2), most = MathF.Max(r, MathF.Max(g, b)), least = MathF.Min(r, MathF.Min(g, b)), s = most > .01f ? (most - least) / most : 0; if (r - MathF.Max(g, b) > .16f && g < r * .40f && r > .34f) return 0; if (s < .24f) return most > .60f ? 4 : -1; if (most < .13f) return -1;
    float hue = most == r ? 60 * (g - b) / (most - least) : most == g ? 60 * (2 + (b - r) / (most - least)) : 60 * (4 + (r - g) / (most - least)); if (hue < 0) hue += 360; return hue < 13 ? s > .60f && most > .34f ? 0 : -1 : hue < 68 ? s > .38f && most > .32f ? 3 : -1 : hue < 196 ? 1 : hue < 285 ? 2 : -1;
}
var ink = new float[N]; var paint = new float[pots.Length][]; for (int k = 0; k < paint.Length; k++) paint[k] = new float[N];
Parallel.For(0, H, y => { for (int x = 0; x < W; x++)
{
    int i = y * W + x; float cloud = Cloud(x / 60f, y / 60f, 11) - .5f, grain = Cloud(x / 3.1f, y / 3.1f, 21), fine = Noise(x / 1.4f, y / 1.4f, 31);
    // Three washes, each with a dark rim where it dried.
    float w = wide[i] * .72f + close[i] * .28f + cloud * .13f, wash = 0; foreach (var (at, add) in ((float, float)[])[(.30f, .10f), (.46f, .22f), (.61f, .34f), (.74f, .30f)]) { float s = Step(at - .025f, at + .03f, w); wash += add * s + .30f * add * s * Step(at + .11f, at + .02f, w); }
    wash *= body[i] * (.93f + .14f * grain); float drawn = MathF.Max(thick[i] * (.80f + .3f * grain), body[i] * fold[i] * (.30f + .55f * Step(.25f, .7f, close[i])) * Step(.22f, .42f, Cloud(x / 15f, y / 15f, 41)));
    float local = want[i] - near[i], hair = body[i] * Step(.015f, .11f, local) * (.25f + .6f * Step(.2f, .6f, wide[i])), bare = body[i] * Step(.03f, .15f, -local) * .55f; wash *= 1 - bare; float all = MathF.Max(MathF.Max(drawn, hair), 1 - (1 - wash) * (1 - drawn * .85f) * (1 - hair * .8f)); ink[i] = Math.Clamp(all * (1 - .16f * Step(.66f, .9f, fine)), 0, .97f);
    if (body[i] > 0 && Pot(i) is >= 0 and var pot) paint[pot][i] = 1;
} });
// The brush for colour is broad: small spots run together, and single ones vanish.
for (int k = 0; k < paint.Length; k++) paint[k] = [.. Soft(paint[k], 3, false).Select((v, i) => Step(.36f, .58f, v) * Step(0, .5f, body[i]))];

// Out of the brush: a few drops, more on the side that it moves away from.
var drops = new List<(float X, float Y, float R, float S)>(); for (int k = 0; k < 26; k++) { float a = Hash(k, 1, 61) * MathF.Tau, f = .40f + .30f * MathF.Pow(Hash(k, 2, 61), 2); drops.Add(((left + right) / 2f + MathF.Cos(a) * f * (right - left), (top + low) / 2f + MathF.Sin(a) * f * (low - top) * .9f, .7f + 3.6f * MathF.Pow(Hash(k, 3, 61), 5), .4f + .5f * Hash(k, 4, 61))); }

const int Rim = 26; int x0 = Math.Max(0, left - Rim), y0 = Math.Max(0, top - Rim), cw = Math.Min(W, right + Rim) - x0, ch = Math.Min(H, low + Rim) - y0; float scale = ch / (float)high; int ow = (int)(cw / scale), oh = high; var o = new byte[ow * oh * 4];
Parallel.For(0, oh, y => { for (int x = 0; x < ow; x++)
{
    float black = 0, n = 0; var v = new float[pots.Length]; for (float sy = (y) * scale; sy < (y + 1) * scale; sy += .5f) for (float sx = x * scale; sx < (x + 1) * scale; sx += .5f) { int i = Math.Min(H - 1, y0 + (int)sy) * W + Math.Min(W - 1, x0 + (int)sx); black += ink[i]; for (int k = 0; k < v.Length; k++) v[k] += paint[k][i]; n++; }
    black /= n; float px = x0 + x * scale, py = y0 + y * scale; foreach (var d in drops) { float f = MathF.Sqrt((px - d.X) * (px - d.X) + (py - d.Y) * (py - d.Y)); black = MathF.Max(black, d.S * Math.Clamp(d.R + .6f - f, 0, 1)); }
    // The colours lie under the ink. Where both are, the ink wins.
    float under = 0; var tone = System.Numerics.Vector3.Zero; for (int k = 0; k < v.Length; k++) { float w = v[k] / n * (pots[k].Strong + .2f * Cloud(px / 40, py / 40, 71 + k)); under += w; tone += new System.Numerics.Vector3(pots[k].R, pots[k].G, pots[k].B) * w; } if (under > 0) tone /= under; under = Math.Min(under, .95f);
    float cover = 1 - (1 - black) * (1 - under), share = cover > .001f ? black / cover : 0; int q = (y * ow + x) * 4; var c = new System.Numerics.Vector3(.075f, .06f, .055f) * share + tone * (1 - share);
    o[q] = (byte)(255 * c.X); o[q + 1] = (byte)(255 * c.Y); o[q + 2] = (byte)(255 * c.Z); o[q + 3] = (byte)(255 * cover);
} });
File.WriteAllBytes(args[2], Png.Write(new(ow, oh, 4, o))); Console.WriteLine($"{args[2]}: {ow} by {oh}");
