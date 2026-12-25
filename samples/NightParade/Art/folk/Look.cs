using System.Collections.Concurrent;
using System.Diagnostics;
using System.Numerics;
using static System.MathF;
using static Forms;

/// <summary>Looks straight at clay, without triangles and without the engine, so that a change to a face is seen seconds later.</summary>
static class Look
{
    /// <param name="turn">Degrees around the head, positive to her left side.</param>
    public readonly record struct View(float Turn, float Tilt, Vector3 At, float High, float Sun = 40, float Back = 0);
    public static void Sheet(string file, Clay clay, View[] views, int w, int h, int columns, Func<Vector3, Vector3, (Vector3 Color, float Rough, Vector3 Normal)>? skin = null, bool eyes = true)
    {
        var clock = Stopwatch.StartNew(); int rows = (views.Length + columns - 1) / columns, W = w * columns, H = h * rows; var pixel = new byte[W * H * 3]; const float Room = .012f; var rooms = new ConcurrentDictionary<(int, int, int), int[]>();
        var (low, high) = clay.Bounds(); var mid = (low + high) / 2; float reach = Vector3.Distance(low, high) / 2;
        float D(Vector3 p) { var k = ((int)Floor(p.X / Room), (int)Floor(p.Y / Room), (int)Floor(p.Z / Room)); return clay.At(p, rooms.GetOrAdd(k, q => clay.Near(new Vector3(q.Item1 + .5f, q.Item2 + .5f, q.Item3 + .5f) * Room, Room))); }
        for (int n = 0; n < views.Length; n++)
        {
            var view = views[n]; float a = view.Turn * PI / 180, b = view.Tilt * PI / 180; var back = new Vector3(Sin(a) * Cos(b), Sin(b), Cos(a) * Cos(b)); var right = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, back)); var up = Vector3.Cross(back, right);
            const float Away = 1.1f; var eye = view.At + back * Away; float s = a + view.Sun * PI / 180; var key = Vector3.Normalize(new Vector3(Sin(s), .55f, Cos(s))); var fill = Vector3.Normalize(back - right * .8f + up * .1f);
            Parallel.For(0, h, y =>
            {
                for (int x = 0; x < w; x++)
                {
                    var target = view.At + right * ((x + .5f - w * .5f) / h * view.High) + up * ((h * .5f - y - .5f) / h * view.High); var ray = Vector3.Normalize(target - eye); var color = new Vector3(.10f, .105f, .115f);
                    var o = eye - mid; float m = Vector3.Dot(o, ray), q = m * m - o.LengthSquared() + reach * reach; bool hit = false; float t = 0;
                    if (q > 0) { t = Max(0, -m - Sqrt(q)); float end = -m + Sqrt(q); for (int i = 0; i < 220 && t < end; i++) { float d = D(eye + ray * t); if (d < 4e-5f) { hit = true; break; } t += Clamp(d * .75f, 4e-5f, .012f); } }
                    float ball = 99; Vector3 center = default; if (eyes) foreach (float side in (float[])[1, -1]) { var c = Head.Eye with { X = Head.Eye.X * side } / 1000; var e = eye - c; float f = Vector3.Dot(e, ray), g = f * f - e.LengthSquared() + Head.Ball * Head.Ball * 1e-6f; if (g > 0 && -f - Sqrt(g) is var u && u < ball) { ball = u; center = c; } }
                    if (ball < (hit ? t : 99)) { var p = eye + ray * ball; color = Shade(p, Vector3.Normalize(p - center), Iris(Vector3.Normalize(p - center)), .08f, true); }
                    else if (hit)
                    {
                        var p = eye + ray * t; const float E = .00016f; var normal = Vector3.Normalize(new Vector3(D(p + new Vector3(E, 0, 0)) - D(p - new Vector3(E, 0, 0)), D(p + new Vector3(0, E, 0)) - D(p - new Vector3(0, E, 0)), D(p + new Vector3(0, 0, E)) - D(p - new Vector3(0, 0, E))));
                        var (albedo, rough, bent) = skin == null ? (new Vector3(.24f, .22f, .20f), .5f, normal) : skin(p, normal); color = Shade(p, bent, albedo, rough, false);
                    }
                    Vector3 Shade(Vector3 p, Vector3 n, Vector3 albedo, float rough, bool wet)
                    {
                        float open = 0; for (int i = 1; i <= 5; i++) { float e = .0016f * i * i; open += Clamp01(D(p + n * e) / e) / 5; } open = open * open;
                        float Shadow(Vector3 l) { float light = 1, d = .0015f; for (int i = 0; i < 40 && d < .2f; i++) { float c = D(p + n * .0004f + l * d); if (c < 2e-5f) return 0; light = Min(light, 14 * c / d); d += Clamp(c, .0006f, .012f); } return light; }
                        var sum = Vector3.Zero;
                        foreach (var (l, tint, casts) in new[] { (key, new Vector3(2.7f, 2.5f, 2.2f), true), (fill, new Vector3(.28f, .34f, .46f), false) })
                        {
                            float nl = Vector3.Dot(n, l), shade = casts ? Shadow(l) : open; var wrap = wet || skin == null ? new Vector3(Max(nl, 0)) : new Vector3(Clamp01((nl + .28f) / 1.28f), Clamp01((nl + .12f) / 1.12f), Clamp01((nl + .05f) / 1.05f)); var half = Vector3.Normalize(l - ray);
                            float a2 = Pow(rough, 4), nh = Max(Vector3.Dot(n, half), 0), k = nh * nh * (a2 - 1) + 1, spec = nl > 0 ? .035f * a2 / (4 * k * k) / Max(.2f, Vector3.Dot(l, half)) : 0;
                            sum += tint * shade * (albedo * wrap + new Vector3(Min(spec, 6) * Max(nl, 0)));
                        }
                        return sum + albedo * open * (new Vector3(.32f, .34f, .38f) * (.6f + .4f * n.Y));
                    }
                    int at = ((n / columns * h + y) * W + n % columns * w + x) * 3; for (int c = 0; c < 3; c++) { float v = color[c]; v = v * (2.51f * v + .03f) / (v * (2.43f * v + .59f) + .14f); pixel[at + c] = (byte)(255 * Pow(Clamp01(v), 1 / 2.2f)); }
                }
            });
        }
        var ppm = Path.ChangeExtension(file, ".ppm"); using (var f = File.Create(ppm)) { f.Write(System.Text.Encoding.ASCII.GetBytes($"P6 {W} {H} 255\n")); f.Write(pixel); }
        Process.Start("ffmpeg", ["-v", "error", "-y", "-i", ppm, file]).WaitForExit(); File.Delete(ppm); Console.WriteLine($"{file} {clock.Elapsed.TotalSeconds:0.0} s");
    }
    static float Clamp(float x, float a, float b) => Math.Clamp(x, a, b);
    static Vector3 Iris(Vector3 n) { float off = Acos(Math.Clamp(n.Z, -1, 1)); return off < .15f ? new(.004f) : off < .46f ? Vector3.Lerp(new(.06f, .028f, .012f), new(.012f, .007f, .005f), Smooth(.36f, .46f, off)) : off < .5f ? new(.12f, .1f, .09f) : new(.52f, .46f, .40f); }
}
