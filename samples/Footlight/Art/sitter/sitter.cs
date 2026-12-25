#!/usr/bin/env dotnet
#:property PublishAot=false
#:include Model.cs
#:include Grain.cs
#:include Sheet.cs
// Builds the storyteller's rig and the pictures of his skin out of the files in source/. It needs ffmpeg.
//
//   dotnet run Art/sitter/sitter.cs -- [--size 3072] [--rig]
//
// Every texel knows its place in space, so a fold is a line on the face and not in the picture. Metres, Y up, facing +Z.
using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using static System.MathF;
using static Grain;

int size = Array.IndexOf(args, "--size") is >= 0 and var a ? int.Parse(args[a + 1]) : 3072;
string here = Path.GetDirectoryName(Here())!, source = Path.Combine(here, "source"), assets = Path.GetFullPath(Path.Combine(here, "../../Assets"));
static string Here([CallerFilePath] string path = "") => path;
var clock = Stopwatch.StartNew();
void Say(string what) => Console.WriteLine($"{clock.Elapsed.TotalSeconds,6:0.0} s  {what}");

var (parts, joints) = Model.Read(Path.Combine(source, "head.glb"));
var shapes = Model.Read(Path.Combine(source, "shapes.glb")).Parts["skin"];
// The landmarks below were measured on another head with the same points.
var marked = Model.Read(Path.Combine(source, "marks.glb")).Parts["skin"];
Part skin = parts["skin"], teeth = parts["teeth"];

// ---- Landmarks

Vector3 Onto(Vector2 p)
{
    float best = float.NegativeInfinity;
    for (int t = 0; t < marked.Index.Length; t += 3)
    {
        Vector3 i = marked.At[marked.Index[t]], j = marked.At[marked.Index[t + 1]], k = marked.At[marked.Index[t + 2]];
        float area = (j.X - i.X) * (k.Y - i.Y) - (k.X - i.X) * (j.Y - i.Y);
        if (Abs(area) < 1e-12f) continue;
        float v = ((p.X - i.X) * (k.Y - i.Y) - (k.X - i.X) * (p.Y - i.Y)) / area, w = ((j.X - i.X) * (p.Y - i.Y) - (p.X - i.X) * (j.Y - i.Y)) / area;
        if (v < 0 || w < 0 || v + w > 1) continue;
        best = Max(best, i.Z + v * (j.Z - i.Z) + w * (k.Z - i.Z));
    }
    return best > 0 ? new(p, best) : throw new InvalidOperationException($"{p} is not on the face.");
}
Vector3 On(float x, float y) => Onto(new(x, y));
Vector3 Side(float x, float y, float z) => marked.At.MinBy(q => Vector3.DistanceSquared(q, new(x, y, z)));

const float Lines = .95f, Brow = .55f, Eyes = 1.25f, Cheek = .95f, Bags = 1.1f, Jowl = .9f, Hump = .5f;
List<(Fold Fold, bool Wide)> folds = [];
List<Fold> raise = [], frown = [], smile = [];
int seed = 90;
void Add(float wide, float deep, float lip, (float, float) ends, params ReadOnlySpan<Vector2> points) => folds.Add((new(Onto, wide, deep, lip, ends, seed++, points), wide >= .0013f));
(float, float) soft = (.25f, .35f);
var random = new Random(41);
float Loose(float by) => (random.NextSingle() * 2 - 1) * by;
for (int k = 0; k < 5; k++)
{
    // Four long lines on the brow that never run straight, and a fifth that shows only when he lifts it.
    float y = 1.7225f + .0088f * k, w = ((float[])[.050f, .054f, .049f, .040f, .030f])[k];
    var line = new Vector2[9];
    for (int i = 0; i < 9; i++) { float x = float.Lerp(-w, w * .94f, i / 8f); line[i] = new(x, y + .0032f * Cos(x / w * 2.6f) - .0022f + Loose(.0007f)); }
    if (k < 4) Add(.0021f, .00062f * Brow * ((float[])[.8f, 1.15f, 1, .5f])[k], .3f, (.42f, .42f), line);
    raise.Add(new(Onto, .0023f, .00115f * ((float[])[.8f, 1.1f, 1.1f, .9f, .6f])[k], .75f, (.3f, .3f), 400 + k, line));
}
Add(.0007f, .0003f, .35f, soft, new(-.040f, 1.7268f), new(-.022f, 1.7276f), new(-.008f, 1.7268f));
Add(.0007f, .00034f, .35f, soft, new(.012f, 1.7362f), new(.028f, 1.7368f), new(.041f, 1.7352f));
Add(.0007f, .00028f, .35f, soft, new(-.030f, 1.7452f), new(-.012f, 1.7462f), new(.002f, 1.7450f));
Vector2[] left = [new(-.0088f, 1.6985f), new(-.0096f, 1.7055f), new(-.0082f, 1.7140f), new(-.0068f, 1.7195f)], right = [new(.0078f, 1.6990f), new(.0089f, 1.7050f), new(.0080f, 1.7115f), new(.0072f, 1.7150f)];
Add(.0019f, .00068f * Brow, .35f, (.4f, .6f), left);
Add(.0018f, .00054f * Brow, .35f, (.4f, .6f), right);
frown.Add(new(Onto, .0021f, .0014f, .8f, (.3f, .5f), 410, left));
frown.Add(new(Onto, .0020f, .0012f, .8f, (.3f, .5f), 411, right));
for (int k = 0; k < 3; k++)
{
    float y = 1.6935f - .0034f * k;
    Vector2[] line = [new(-.0095f, y - .001f), new(0, y + .0004f), new(.0092f, y - .0012f)];
    Add(.0009f, ((float[])[.0006f, .00042f, .00028f])[k] * Brow, .4f, soft, line);
    frown.Add(new(Onto, .0011f, .0006f, .6f, (.3f, .3f), 414 + k, line));
}
foreach (int s in (int[])[1, -1])
{
    Vector2 P(float x, float y) => new(s * (x + Loose(.0005f)), y + Loose(.0006f));
    // Crow's feet: a fan from the corner of the eye to the temple.
    for (int k = 0; k < 7; k++)
    {
        float turn = ((float[])[52, 35, 18, 3, -12, -27, -42])[k] * PI / 180 + Loose(.05f), length = ((float[])[.013f, .019f, .023f, .025f, .024f, .020f, .014f])[k] * (1 + Loose(.15f)), x = .0532f + .0012f * random.NextSingle(), y = 1.6885f - .0016f * (k - 3);
        var line = Enumerable.Range(0, 4).Select(i => i / 3f).Select(t => new Vector2(s * (x + length * t * Cos(turn) * .72f), y + length * t * Sin(turn) - .003f * t * t)).ToArray();
        float deep = ((float[])[.6f, .85f, 1, 1, 1, .85f, .6f])[k];
        Add(.0011f, .00040f * Eyes * deep, .5f, (.2f, .6f), line);
        smile.Add(new(Onto, .0014f, .00075f * deep, .8f, (.15f, .55f), 420 + k, line));
    }
    // The fold of the lid, the rims of the bag below it, and thin lines where the cheek pushes up.
    Add(.0010f, .00075f, .3f, (.2f, .2f), P(.0175f, 1.6935f), P(.024f, 1.6985f), P(.033f, 1.7003f), P(.043f, 1.6985f), P(.0515f, 1.6925f));
    Vector2[] bag = [P(.0165f, 1.6838f), P(.022f, 1.6782f), P(.031f, 1.6745f), P(.041f, 1.6758f), P(.0495f, 1.6815f)];
    Add(.0016f, .00080f * Eyes, .5f, (.12f, .4f), bag);
    smile.Add(new(Onto, .0015f, .0007f, .8f, (.2f, .3f), 430, bag));
    foreach (var (deep, line) in ((float, Vector2[])[])[(.0004f, [P(.0205f, 1.6806f), P(.028f, 1.6786f), P(.038f, 1.6790f), P(.046f, 1.6828f)]), (.00036f, [P(.0235f, 1.6720f), P(.033f, 1.6690f), P(.044f, 1.6712f), P(.053f, 1.6765f)]),
        (.00025f, [P(.020f, 1.6822f), P(.028f, 1.6806f), P(.037f, 1.6808f), P(.0445f, 1.6838f)])])
    {
        Add(.0008f, deep * Eyes, .4f, soft, line);
        smile.Add(new(Onto, .0009f, deep * 1.3f, .7f, (.2f, .3f), 433, line));
    }
    // From the wing of the nose to the corner of the mouth, and on down.
    Vector2[] laugh = [P(.0185f, 1.6545f), P(.0232f, 1.6490f), P(.0278f, 1.6400f), P(.0318f, 1.6300f), P(.0335f, 1.6205f), P(.0325f, 1.6120f)];
    Add(.0023f, .0019f * Cheek, .55f, (.10f, .45f), laugh);
    smile.Add(new(Onto, .0026f, .0012f, .8f, (.1f, .4f), 440, laugh));
    Add(.0014f, .00085f * Cheek, .4f, soft, P(.0275f, 1.6185f), P(.0290f, 1.6110f), P(.0288f, 1.6010f));
    // Long creases in the cheek, one before the ear, and the wing of the nose.
    Vector2[] long_ = [P(.0445f, 1.6560f), P(.0480f, 1.6430f), P(.0482f, 1.6290f), P(.0455f, 1.6160f)], outer = [P(.0560f, 1.6640f), P(.0585f, 1.6510f), P(.0575f, 1.6380f)];
    Add(.0020f, .00042f * Lines, .5f, (.4f, .5f), long_);
    Add(.0015f, .00026f * Lines, .5f, (.4f, .5f), outer);
    smile.Add(new(Onto, .0024f, .00030f, .5f, (.4f, .4f), 441, long_));
    smile.Add(new(Onto, .0019f, .00018f, .5f, (.4f, .4f), 442, outer));
    Add(.0012f, .0007f, .2f, soft, new(s * .0118f, 1.6600f), new(s * .0155f, 1.6575f), new(s * .0183f, 1.6520f), new(s * .0182f, 1.6450f));
}
Add(.0022f, .0009f, .3f, (.3f, .3f), new(-.016f, 1.6050f), new(0, 1.6066f), new(.016f, 1.6048f));

(Vector3 At, Vector3 Size, float High)[] lumps = [.. ((int[])[1, -1]).SelectMany(s => ((Vector3, Vector3, float)[])
[
    // Heavy bags, the ball of the cheek above the fold, a slack jowl, a bone at the brow, hollows in the temple and the cheek.
    (On(s * .032f, 1.6800f), new(.0135f, .0042f, .02f), .0019f * Bags), (On(s * .036f, 1.6545f), new(.013f, .012f, .02f), .0017f * Cheek), (On(s * .045f, 1.6080f), new(.012f, .013f, .02f), .0020f * Jowl),
    (On(s * .031f, 1.7060f), new(.019f, .0058f, .02f), .0024f), (Side(s * .064f, 1.7150f, .10f), new(.012f, .013f, .016f), -.0016f), (On(s * .050f, 1.6400f), new(.009f, .016f, .02f), -.0014f * Lines),
    (On(s * .0105f, 1.6975f), new(.005f, .007f, .02f), .0009f), (On(s * .034f, 1.6960f), new(.013f, .0035f, .02f), .0010f)
]), (On(.0014f, 1.6755f), new(.0058f, .0075f, .02f), .0017f * Hump), (On(-.0042f, 1.6520f), new(.0042f, .0045f, .01f), .0008f), (On(.0045f, 1.6530f), new(.0042f, .0042f, .01f), .0010f), (On(.0004f, 1.6545f), new(.0012f, .005f, .01f), -.0006f)];
Say($"{folds.Count} folds");

float Forms(Vector3 p) => lumps.Sum(l => l.High * Blob(p, l.At, l.Size)) + .0008f * Layers(p, .035f, 2, 5);
float Lines_(Vector3 p, bool all) { float h = 0; foreach (var (fold, wide) in folds) if (all || wide) h += fold.At(p); return h; }

// ---- The rig: the large forms go into the points of the head

Vector3 Joint(string name) => joints.First(j => j.Name == name).At;
(string, int, Vector3)[] bones = [("root", -1, default), ("chest", 0, Joint("spine_03")), ("neck", 1, Joint("neck_01")), ("head", 2, Joint("head")), ("eye.L", 3, Joint("eye_l")), ("eye.R", 3, Joint("eye_r"))];
var bone = joints.Select(j => j.Name switch { "neck_01" => 2, "head" => 3, "eye_l" => 4, "eye_r" => 5, _ => 1 }).ToArray();
var raised = new Vector3[skin.At.Length];
Parallel.For(0, raised.Length, Sheet.Cores, i => raised[i] = new(Forms(marked.At[i]) + Lines_(marked.At[i], false) * .8f, 0, 0));
skin.At = [.. skin.At.Select((p, i) => p + skin.Normal[i] * raised[i].X)];
skin.Shapes = shapes.Shapes;
Say("points");
// Green says where the brows grow and, behind the face, where the hair does. In the source it tells the ears apart.
skin.Paint = [.. skin.Paint.Select((c, i) =>
{
    var p = marked.At[i];
    float x = Abs(p.X), middle = 1.7015f + .0062f * Ease(.012f, .034f, x) - .0085f * Ease(.036f, .056f, x), tall = float.Lerp(.0050f, .0022f, Ease(.022f, .056f, x));
    float brow = Ease(.010f, .015f, x) * Ease(.0585f, .050f, x) * Exp(-Pow((p.Y - middle) / tall, 4)), ear = x > .068f ? Ease(.15f, .30f, c.Y) : 0;
    float line = .101f - .28f * Max(0, 1.705f - p.Y) + .02f * Ease(1.715f, 1.745f, p.Y), hair = Ease(line + .005f, line - .005f, p.Z) * Max(Ease(1.626f, 1.640f, p.Y), Ease(.034f, .022f, p.Z) * Ease(1.612f, 1.628f, p.Y)) * (1 - ear);
    // The source shades the skin below brows and hair that he does not wear.
    return new Vector4(float.Lerp(c.X, 1, Ease(1.696f, 1.702f, p.Y) * Ease(.05f, .07f, p.Z)), p.Z > .115f ? brow : hair, c.Z, 1);
})];
// Red tells how far light reaches into the mouth. The picture of the teeth is darkened by it.
teeth.Paint = [.. teeth.Paint.Select(c => new Vector4(new Vector3(.3f + .7f * c.X), 1))];
foreach (var p in (Part[])[skin, teeth])
{
    if (p == skin) Smooth(p);
    for (int i = 0; i < p.At.Length; i++)
    {
        // One weight for each bone that is left.
        var sum = new float[6];
        for (int k = 0; k < 4; k++) sum[bone[p.Joint[4 * i + k]]] += p.Weight[i][k];
        var top = Enumerable.Range(0, 6).OrderByDescending(b => sum[b]).Take(4).ToArray();
        for (int k = 0; k < 4; k++) { p.Joint[4 * i + k] = top[k]; p.Weight[i][k] = sum[top[k]]; }
        p.Weight[i] /= Vector4.Sum(p.Weight[i]);
    }
}
// The jumper hides the shoulders.
skin.Index = [.. skin.Index.Chunk(3).Where(t => t.Any(i => skin.At[i].Y > (Abs(skin.At[i].X) > .064f ? 1.580f : 1.550f))).SelectMany(t => t)];
Model.Write(Path.Combine(assets, "storyteller.glb"), bones, [skin, teeth]);
if (args.Contains("--rig")) return;

static void Smooth(Part p)
{
    // Points on a seam of the unwrapping share a place and so a normal.
    var sum = new Dictionary<Vector3, Vector3>();
    for (int t = 0; t < p.Index.Length; t += 3)
    {
        Vector3 a = p.At[p.Index[t]], b = p.At[p.Index[t + 1]], c = p.At[p.Index[t + 2]], n = Vector3.Cross(b - a, c - a);
        foreach (var at in (Vector3[])[a, b, c]) sum[Key(at)] = sum.GetValueOrDefault(Key(at)) + n;
    }
    p.Normal = [.. p.At.Select((at, i) => sum.TryGetValue(Key(at), out var n) && n.LengthSquared() > 0 ? Vector3.Normalize(n) : p.Normal[i])];
    static Vector3 Key(Vector3 v) => new(Round(v.X * 1e5f), Round(v.Y * 1e5f), Round(v.Z * 1e5f));
}

// ---- The pictures hold the part of the unwrapping with the face, as skin.glsl reads it

Vector2 from = new(.7180f, .3000f), span = new(.2820f, .4280f);
var sheet = new Sheet(size, from, span, skin, marked.At);
Say($"texels {sheet.Full.Count(f => f)}");
var carried = new Sheet(size, from, span, skin, raised).Mark;

// The photograph: its color without its light, and its fine light and dark, which is relief.
const int Photo = 1024;
var photo = Decode(Path.Combine(source, "skin.jpg"), Photo);
var broad = Blur(photo, 14);
static Vector3[] Decode(string path, int side)
{
    using var ffmpeg = Process.Start(new ProcessStartInfo("ffmpeg", ["-v", "error", "-i", path, "-f", "rawvideo", "-pix_fmt", "rgb24", "-"]) { RedirectStandardOutput = true })!;
    using var bytes = new MemoryStream();
    ffmpeg.StandardOutput.BaseStream.CopyTo(bytes);
    var b = bytes.ToArray();
    if (b.Length != side * side * 3) throw new InvalidOperationException($"{path}: {b.Length} bytes");
    return [.. Enumerable.Range(0, side * side).Select(i => new Vector3(Sheet.Light(b[3 * i] / 255f), Sheet.Light(b[3 * i + 1] / 255f), Sheet.Light(b[3 * i + 2] / 255f)))];
}
static Vector3[] Blur(Vector3[] image, int radius)
{
    foreach (int step in (int[])[1, Photo, 1, Photo])
    {
        var next = new Vector3[image.Length];
        Parallel.For(0, Photo, Sheet.Cores, line =>
        {
            int start = step == 1 ? line * Photo : line;
            Vector3 sum = default;
            for (int k = -radius; k < Photo; k++)
            {
                if (k + radius < Photo) sum += image[start + (k + radius) * step];
                if (k - radius - 1 >= 0) sum -= image[start + (k - radius - 1) * step];
                if (k >= 0) next[start + k * step] = sum / (Math.Min(Photo - 1, k + radius) - Math.Max(0, k - radius) + 1);
            }
        });
        image = next;
    }
    return image;
}
Vector3 At(Vector3[] image, int texel)
{
    Vector2 uv = from + new Vector2(texel % size + .5f, texel / size + .5f) / size * span, p = (uv - new Vector2(.63574f, .16992f)) / new Vector2(.36426f, .68604f) * Photo - new Vector2(.5f);
    int x = (int)Floor(p.X), y = (int)Floor(p.Y);
    static Vector4 Weights(float t) => new Vector4((1 - t) * (1 - t) * (1 - t), 3 * t * t * t - 6 * t * t + 4, -3 * t * t * t + 3 * t * t + 3 * t + 1, t * t * t) / 6;
    Vector4 wx = Weights(p.X - x), wy = Weights(p.Y - y);
    Vector3 sum = default;
    for (int j = 0; j < 4; j++) for (int i = 0; i < 4; i++) sum += wx[i] * wy[j] * image[Math.Clamp(y + j - 1, 0, Photo - 1) * Photo + Math.Clamp(x + i - 1, 0, Photo - 1)];
    return sum;
}

Vector3 nostrils = On(0, 1.6440f), noseTip = On(0, 1.653f), noseBridge = On(0, 1.675f), browMiddle = On(0, 1.722f), browOil = On(0, 1.728f);
Vector3[] cheekAt = [On(.040f, 1.664f), On(-.040f, 1.664f)], underEye = [On(.031f, 1.679f), On(-.031f, 1.679f)];
Vector3 moleA = On(.0365f, 1.6500f), moleB = On(-.0245f, 1.7305f), moleC = On(-.047f, 1.668f);
var rough = new float[size * size];
var color = new Vector3[size * size];
float Pair(Vector3 p, float x, float y, float wide, float tall, float power)
{
    float s = Pow(((Abs(p.X) - x) / wide) * ((Abs(p.X) - x) / wide) + ((p.Y - y) / tall) * ((p.Y - y) / tall), power);
    return Exp(-s);
}
var height = sheet.Fill(i =>
{
    var p = sheet.Mark[i];
    float side = Abs(p.X);
    // Where what is
    float nose = Math.Clamp(Blob(p, noseTip, new(.019f, .015f, .03f)) + Blob(p, noseBridge, new(.010f, .016f, .02f)), 0, 1), cheeks = Math.Clamp(cheekAt.Sum(c => Blob(p, c, new(.020f, .018f, .03f))), 0, 1);
    float lips = p.Z > .135f ? Exp(-Pow(new Vector2(p.X / .0285f, (p.Y - 1.6205f) / .0088f).Length(), 4)) : 0, lid = p.Z > .12f ? Pair(p, .0325f, 1.6895f, .0225f, .0125f, 2) : 0;
    float ears = Ease(.070f, .080f, side) * Ease(1.635f, 1.645f, p.Y) * (p.Z < .09f ? 1 : 0), front = Ease(.06f, .11f, p.Z), eye = p.Z > .09f ? Pair(p, .040f, 1.6830f, .030f, .020f, 2) : 0;
    float rim = p.Z > .12f ? Exp(-Pow((new Vector2((side - .033f) / .0178f, (p.Y - 1.6893f) / .0068f).Length() - 1) / .13f, 2)) : 0;
    float scalp = Ease(1.752f, 1.764f, p.Y + .010f * Ease(.03f, .06f, side));

    // Relief: folds, then the photograph's own lines, then pores and the net of the skin
    float big = Forms(p) + Lines_(p, true);
    Vector3 seen = At(photo, i), wide = At(broad, i);
    float light = Vector3.Dot(seen, new(.3f, .5f, .2f)) / Max(.02f, Vector3.Dot(wide, new(.3f, .5f, .2f)));
    // Eyes, nostrils, lips and hair in the picture are not skin.
    float browHair = p.Z > .115f ? Ease(.006f, .012f, side) * Ease(.064f, .054f, side) * Exp(-Pow((p.Y - 1.7035f) / .0105f, 4)) : 0;
    float skinOnly = front * (1 - browHair) * (1 - lips) * (1 - Ease(.2f, .6f, lid)) * (1 - scalp) * (1 - Ease(.5f, .9f, Blob(p, nostrils, new(.012f, .006f, .02f))));
    var pore = Cells(p * new Vector3(1, .82f, 1), .00078f, 3);
    float open = Exp(-(pore.Near / .30f) * (pore.Near / .30f)) * (.35f + .9f * pore.Who) * Math.Clamp(.40f + 1.0f * nose + .8f * cheeks + .3f * front, 0, 1.5f) * (1 - lips) * (1 - .85f * lid);
    var grain = Cells(p, .00052f, 9);
    float net = Ease(0, .16f, grain.Next - grain.Near) - 1, soft2 = Layers(p, .0028f, 3, 21), lump = Layers(p, .009f, 3, 33);
    float crack = Noise(p * new Vector3(1, .16f, 1), .0011f, 71) * .6f + Noise(p * new Vector3(1, .2f, 1), .0006f, 72) * .4f;
    Vector3 bent = p + .0006f * new Vector3(soft2, soft2, lump);
    float crepe = Math.Min(0, .16f - Abs(Noise(bent * new Vector3(.42f, 1, .6f), .0024f, 83))) + Math.Min(0, .16f - Abs(Noise(bent * new Vector3(1, .45f, .6f), .0021f, 85)));
    float fine = -.000050f * open + .000020f * net * (1 - lips) + .00005f * soft2 + .00011f * lump * (1 - lid) + lips * .00011f * crack
        + .00004f * Noise(p * new Vector3(.25f, 1, 1), .0009f, 81) * lid - (1.4f * crepe + .6f) * .00006f * (.25f + 1.2f * eye + .5f * cheeks) * (1 - lips)
        + .00055f * Math.Clamp(light - 1, -.35f, .25f) * skinOnly;

    // Color, linear: a base, blood where it is near the surface, then what the photograph knows better
    float patch = Layers(p, .022f, 4, 101), spots = Layers(p, .006f, 3, 107);
    Vector3 c = new(.450f, .268f, .196f);
    void Mix(float r, float g, float b, float amount) => c = Vector3.Lerp(c, new(r, g, b), Math.Clamp(amount, 0, 1));
    Mix(.520f, .330f, .215f, Ease(1.705f, 1.735f, p.Y) * .55f);
    Mix(.400f, .215f, .150f, Ease(1.605f, 1.580f, p.Y) * .5f);
    c *= (1 + .13f * patch + .12f * spots + .05f * soft2) * (Vector3.One + new Vector3(-.02f, .05f, .07f) * Layers(p, .012f, 3, 113));
    float burn = front * (.24f + .34f * cheeks + .52f * nose + .22f * patch + .15f * Blob(p, browMiddle, new(.05f, .012f, .05f))) + .3f * ears;
    Mix(.400f, .130f, .092f, burn * .80f);
    Mix(.270f, .125f, .118f, lid * .28f + underEye.Sum(u => Blob(p, u, new(.013f, .0045f, .02f))) * .26f);
    Mix(.42f, .14f, .11f, rim * .28f);
    Mix(.460f, .160f, .115f, ears * .55f);
    float hue = wide.X + wide.Y + wide.Z;
    c = Vector3.Lerp(c, wide / Max(.1f, hue) * (c.X + c.Y + c.Z), .30f * skinOnly);
    c *= Pow(Math.Clamp(light, .55f, 1.5f), .85f * 1.5f * skinOnly);
    // A net of tiny blotches, as blood under old skin makes it.
    float blotch = Layers(p, .0034f, 2, 171);
    c *= Vector3.One + new Vector3(.03f, .13f, .14f) * blotch * front;
    var way = p + .0012f * new Vector3(Noise(p, .003f, 121), Noise(p, .003f, 122), Noise(p, .003f, 123));
    float vein = Ease(.085f, 0, Abs(Noise(way, .0052f, 125))) * Ease(.05f, .45f, Layers(p, .013f, 2, 127)) + .8f * Ease(.07f, 0, Abs(Noise(way, .0028f, 129))) * Ease(.1f, .5f, Layers(p, .008f, 2, 130));
    Mix(.40f, .065f, .055f, vein * Math.Clamp(nose * .9f + cheeks * .85f, 0, 1) * .72f);
    var age = Cells(p, .0125f, 131);
    Mix(.290f, .150f, .088f, Ease(.24f, .08f, age.Near + .16f * spots + .05f * soft2) * (age.Who > .55f ? 1 : 0) * Ease(1.690f, 1.72f, p.Y) * .5f);
    age = Cells(p, .009f, 133);
    Mix(.270f, .135f, .075f, Ease(.24f, .10f, age.Near + .12f * spots) * (age.Who > .7f ? 1 : 0) * Ease(.045f, .06f, side) * front * .5f);
    var freckle = Cells(p, .0042f, 137);
    Mix(.280f, .130f, .075f, Ease(.24f, .10f, freckle.Near) * (freckle.Who > .72f ? 1 : 0) * (cheeks + .4f * Ease(1.70f, 1.73f, p.Y)) * .45f);
    foreach (var (at, wideMole) in ((Vector3, float)[])[(moleA, .0011f), (moleB, .0008f), (moleC, .0007f)])
        Mix(.100f, .045f, .028f, Ease(1.25f, .7f, Vector3.Distance(p, at) / wideMole + .2f * soft2) * .85f);
    Mix(.385f, .150f, .125f, lips * .80f);
    Mix(.52f, .33f, .27f, lips * Ease(.2f, .55f, Layers(p, .0016f, 2, 151)) * .25f);
    Mix(.170f, .035f, .028f, lips * Ease(.10f, 0, Abs(Noise(p * new Vector3(1, .10f, 1), .0042f, 153))) * Ease(.2f, .5f, Noise(p, .008f, 155)) * .5f);
    // Blood and shade sit in the folds and pores.
    float low = Math.Clamp((-big + .0002f) / .0014f, 0, 1);
    c *= 1 - .26f * low * (1 - lips);
    Mix(.24f, .085f, .058f, low * .20f);
    c *= (1 - .20f * Math.Clamp(open, 0, 1)) * (1 + .07f * net);
    color[i] = c;
    // Oil on nose and brow, dry cheeks, wet rims of the eyes and damp lips
    rough[i] = Math.Clamp(.66f - .15f * nose - .07f * Blob(p, browOil, new(.035f, .022f, .05f)) + .03f * cheeks + .10f * spots + .08f * blotch + .08f * open - .12f * lips - .16f * rim + .05f * net, .2f, .95f);
    return big + fine - carried[i].X;
});
Say("skin");
sheet.Store(Path.Combine(assets, "face-color.jpg"), color, 4, true);
// Finer steps for flatter slopes, as the shader reads them.
static float Pack(float slope) => .5f + .5f * Sign(slope) * Sqrt(Abs(slope) / 1.5f);
var slopes = sheet.Slopes(height);
sheet.Store(Path.Combine(assets, "face-relief.jpg"), sheet.Fill(i => new Vector3(Pack(slopes[i].X), Pack(slopes[i].Y), rough[i])), 5, false);
Say("relief");

// ---- What a raised brow, a frown and a smile fold. Blue tells which of them owns a place.

int half = size / 2;
var less = new Sheet(half, from, span, skin, marked.At);
Fold[] all = [.. raise, .. frown, .. smile];
var creases = less.Slopes(less.Fill(i => all.Sum(f => f.At(less.Mark[i]))));
less.Store(Path.Combine(assets, "face-creases.jpg"), less.Fill(i =>
{
    var p = less.Mark[i];
    float brow = Ease(1.7165f, 1.7205f, p.Y), between = Ease(.0155f, .0125f, Abs(p.X)) * Ease(1.682f, 1.685f, p.Y);
    return new Vector3(Pack(creases[i].X), Pack(creases[i].Y), Max(brow, .5f * between));
}), 3, false);
Say("creases");
