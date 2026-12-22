using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using static System.MathF;

/// <summary>A quick clay picture of finished solids, to judge a shape before the game draws it.</summary>
static class Preview
{
    public static void Draw(string path, IReadOnlyList<(Solid Solid, Matrix4x4 Place)> parts, Vector3 eye, Vector3 target, float degrees, int width = 1100, int height = 900, bool lines = false)
    {
        var corner = parts.SelectMany(p => p.Solid.Index.Select(i => Vector3.Transform(p.Solid.At[i], p.Place))).ToArray();
        var normal = parts.SelectMany(p => p.Solid.Index.Select(i => Vector3.TransformNormal(p.Solid.Out[i], p.Place))).ToArray();
        var mask = parts.SelectMany(p => p.Solid.Index.Select(i => new Vector3(p.Solid.Open.Length > 0 ? p.Solid.Open[i] : 1, p.Solid.Edge.Length > 0 ? p.Solid.Edge[i] : .5f, p.Solid.Id.Length > 0 ? p.Solid.Id[i] : 1))).ToArray();
        var tree = new Tree(corner); var look = Vector3.Normalize(target - eye); var side = Vector3.Normalize(Vector3.Cross(look, Vector3.UnitY)); var up = Vector3.Cross(side, look); float t = Tan(degrees * PI / 360);
        var sun = Vector3.Normalize(-look * .25f + up * .75f - side * .8f); var pixels = new byte[width * height * 4];
        Parallel.For(0, height, y =>
        {
            for (int x = 0; x < width; x++)
            {
                var sum = Vector3.Zero;
                for (int s = 0; s < 2; s++)
                {
                    var ray = Vector3.Normalize(look + side * ((x + .25f + .5f * s - width * .5f) / (height * .5f) * t) - up * ((y + .25f + .5f * s - height * .5f) / (height * .5f) * t));
                    float hit = tree.Cast(eye, ray, 500, out int tri); if (tri < 0) { sum += new Vector3(.05f, .055f, .07f); continue; }
                    var p = eye + ray * hit; int k = 3 * tri; Vector3 a = corner[k], b = corner[k + 1], c = corner[k + 2]; var n = Vector3.Cross(b - a, c - a); float area = n.Length();
                    float u = Vector3.Dot(Vector3.Cross(c - b, p - b), n) / (area * area), v = Vector3.Dot(Vector3.Cross(a - c, p - c), n) / (area * area), w = 1 - u - v;
                    var o = Vector3.Normalize(normal[k] * u + normal[k + 1] * v + normal[k + 2] * w); var m = mask[k] * u + mask[k + 1] * v + mask[k + 2] * w;
                    float lit = Max(0, Vector3.Dot(o, sun)); if (lit > 0 && tree.Cast(p + n / area * .003f, sun, 60) < 60) lit = 0;
                    var tone = new Vector3(.62f, .58f, .52f) * (.82f + .3f * ((m.Z * 37 % 11) / 11)) * (1 + .5f * (m.Y - .5f));
                    if (lines && Min(u, Min(v, w)) * area / Max((b - a).Length(), Max((c - b).Length(), (a - c).Length())) < hit * t / height * 1.4f) tone *= .3f;
                    sum += tone * (new Vector3(1.5f, 1.4f, 1.25f) * lit + new Vector3(.34f, .40f, .52f) * m.X * (.7f + .3f * o.Y) + new Vector3(.12f, .1f, .08f) * m.X);
                }
                sum /= 2; int at = (y * width + x) * 4; for (int i = 0; i < 3; i++) { float v = sum[i]; v = v * (2.51f * v + .03f) / (v * (2.43f * v + .59f) + .14f); pixels[at + i] = (byte)(255 * Pow(Math.Clamp(v, 0, 1), 1 / 2.2f)); }
                pixels[at + 3] = 255;
            }
        });
        var shot = new SkiaSharp.SKBitmap(new SkiaSharp.SKImageInfo(width, height, SkiaSharp.SKColorType.Rgba8888, SkiaSharp.SKAlphaType.Opaque)); Marshal.Copy(pixels, 0, shot.GetPixels(), pixels.Length);
        using var image = SkiaSharp.SKImage.FromBitmap(shot); using var data = image.Encode(SkiaSharp.SKEncodedImageFormat.Png, 90); Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!); File.WriteAllBytes(path, data.ToArray());
    }
}
