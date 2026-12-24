using System.Numerics;
using Mantis.Rendering;
#if WEB
using System.Runtime.InteropServices.JavaScript;
using Mantis.Web;
[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]
#else
using System.Diagnostics;
using System.Text.Json;
using Mantis.Native;
#endif

namespace Mantis.Probe;

// A captured courtyard made up here: a paved floor, a ball whose color depends on the view, and a thin ring. Meshes
// stand behind it, inside it and in front of it. The desktop fixture also draws the same splats on the CPU exactly as
// KHR_gaussian_splatting describes, one after another from the farthest, and compares.
internal static partial class Program
{
    [Flags]
    private enum Look { Splats = 1, Meshes = 2, Hdr = 4, Temporal = 8, Glass = 16, Linear = 32, Depth = 64, Two = 128, Fog = 256, Split = 512 }

    private static readonly SplatSource Source = Courtyard();
    private static readonly SplatCloud Cloud = SplatCloud.Build(Source), LinearCloud = SplatCloud.Build(InLinear(Source));

    private static SplatSource Courtyard()
    {
        var random = new Random(7);
        List<Vector3> positions = [], scales = [], colors = [], harmonics = [];
        List<Quaternion> rotations = [];
        List<float> opacities = [];
        // A flat splat on a surface with a normal.
        void Add(Vector3 at, Vector3 normal, float size, Vector3 color, Vector3 shine)
        {
            var side = Vector3.Normalize(Vector3.Cross(normal, MathF.Abs(normal.Y) < .9f ? Vector3.UnitY : Vector3.UnitX));
            var up = Vector3.Cross(normal, side);
            var turn = new Matrix4x4(side.X, side.Y, side.Z, 0, up.X, up.Y, up.Z, 0, normal.X, normal.Y, normal.Z, 0, 0, 0, 0, 1);
            var spin = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, random.NextSingle() * 3);
            positions.Add(at);
            rotations.Add(Quaternion.Normalize(Quaternion.Concatenate(spin, Quaternion.CreateFromRotationMatrix(turn))));
            scales.Add(new Vector3(size * (.7f + random.NextSingle() * .8f), size * (.5f + random.NextSingle() * .5f), size * .06f));
            colors.Add(color);
            opacities.Add(.45f + .55f * random.NextSingle());
            for (int k = 0; k < 15; k++)
                harmonics.Add(k < 3 ? shine * new[] { -normal.Y, normal.Z, -normal.X }[k] : shine * (random.NextSingle() - .5f) * .3f);
        }
        const int side = 150;
        for (int i = 0; i < side * side; i++)
        {
            var at = new Vector3((i % side + random.NextSingle()) / side * 10 - 5, 0, (i / side + random.NextSingle()) / side * 10 - 5);
            bool dark = ((int)MathF.Floor(at.X) + (int)MathF.Floor(at.Z) & 1) == 0;
            Add(at, Vector3.UnitY, .05f, (dark ? new Vector3(.36f, .33f, .3f) : new(.72f, .66f, .55f)) + new Vector3((random.NextSingle() - .5f) * .1f), default);
        }
        for (int i = 0; i < 12000; i++)
        {
            float y = 1 - 2 * (i + .5f) / 12000, r = MathF.Sqrt(1 - y * y);
            var (sin, cos) = MathF.SinCos(i * 2.3999632f);
            var n = new Vector3(r * cos, y, r * sin);
            Add(new Vector3(0, 1.1f, 0) + n, n, .022f, new Vector3(.5f) + .35f * n, new(.35f, .2f, .1f));
        }
        for (int i = 0; i < 3000; i++)
        {
            var (sin, cos) = MathF.SinCos(i / 3000f * MathF.Tau);
            Add(new(1.8f * cos, 1.1f + .3f * sin, 1.8f * sin), new(cos, 0, sin), .012f, new(.9f, .15f, .1f), default);
        }
        return new([.. positions], [.. rotations], [.. scales], [.. opacities], [.. colors], [.. harmonics]);
    }

    private static Vector3 ToLinear(Vector3 c)
    {
        static float One(float v) => v <= .04045f ? v / 12.92f : MathF.Pow((v + .055f) / 1.055f, 2.4f);
        return new(One(c.X), One(c.Y), One(c.Z));
    }

    // The same base colors in linear light. A view-dependent part has no exact counterpart there, so it stays away.
    private static SplatSource InLinear(SplatSource source) =>
        new(source.Positions, source.Rotations, source.Scales, source.Opacities, Array.ConvertAll(source.Colors, ToLinear)) { Linear = true };

    private static Mesh Box(Vector4 color, bool glass = false) => new(Geometry.Cube.Vertices, Geometry.Cube.Indices)
    {
        Material = new PbrMaterial(color, 0, .8f)
    };

    // In front of the ball, in it and behind it, seen from the first camera.
    private static readonly (Vector3 Low, Vector3 High, Mesh Mesh)[] Boxes =
    [
        (new(-.9f, 0, 1.4f), new(-.6f, 2.4f, 1.7f), Box(new(.1f, .5f, .2f, 1))),
        (new(-.2f, .3f, -1.3f), new(.5f, 2.5f, 1.3f), Box(new(.15f, .25f, .7f, 1))),
        (new(-3, 0, -3), new(3, 1.6f, -2.7f), Box(new(.7f, .6f, .1f, 1)))
    ];
    private static readonly Mesh Pane = Box(new(.4f, .7f, .9f, .4f));

    private static Matrix4x4 Placed(Vector3 low, Vector3 high) =>
        Matrix4x4.CreateScale(high - low) * Matrix4x4.CreateTranslation((low + high) / 2);

    // Eye, target, look, allowed error in pixels, aspect.
    private static Scene Shot(float[] v)
    {
        var eye = new Vector3(v[0], v[1], v[2]);
        var look = (Look)(int)v[6];
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(eye, new(v[3], v[4], v[5]), Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(.9f, v[8], .1f, 200),
            Lighting = new(Matrix4x4.Identity, new(eye, 0), new(Vector3.Normalize(new(.4f, 1, .5f)), 1), default, default),
            ClearColor = new(.5f, .6f, .7f, 1), SplatPixelError = v[7]
        };
        // HDR and display colors only agree on what the splats show, so nothing else may shine.
        if (look.HasFlag(Look.Hdr)) (scene.HdrExposure, scene.ClearColor) = (1.5f, new(0, 0, 0, 1));
        if (look.HasFlag(Look.Temporal)) scene.Temporal = new TemporalAntialiasing();
        if (look.HasFlag(Look.Fog)) scene.Atmosphere = new Atmosphere { Density = .12f };
        var cloud = look.HasFlag(Look.Linear) ? LinearCloud : Cloud;
        if (look.HasFlag(Look.Splats)) scene.Splats.Add(new(cloud));
        // Half the size, turned and shifted, next to the first.
        if (look.HasFlag(Look.Two))
            scene.Splats.Add(new(LinearCloud, Matrix4x4.CreateScale(.5f) * Matrix4x4.CreateRotationY(.8f) * Matrix4x4.CreateTranslation(1.5f, .3f, 2.4f)));
        if (look.HasFlag(Look.Meshes))
            foreach (var (low, high, mesh) in Boxes) scene.Batches.Add(new(mesh, [new(Placed(low, high), Vector4.One)]));
        if (look.HasFlag(Look.Glass)) scene.Batches.Add(new(Pane, [new(Placed(new(-1.5f, .2f, 2), new(1.5f, 2, 2.05f)), Vector4.One)]) { Passes = RenderPass.Transparent });
        // The same picture in the two halves of a split screen, one of which draws the splats of the other a second time.
        if (look.HasFlag(Look.Split))
        {
            var half = v.ToArray();
            half[6] = (int)(look & ~Look.Split);
            half[8] /= 2;
            var areas = PaneArea.Split(2, sideBySide: true);
            var both = new Scene();
            foreach (var area in areas) both.Panes.Add(new(Shot(half), area));
            return both;
        }
        return scene;
    }

#if WEB
    private static readonly WebRenderer Renderer = new();
    public static void Main() { }

    [JSExport]
    public static void Render(double[] shot) => Renderer.Render(Shot([.. shot.Select(v => (float)v)]));

    [JSExport]
    public static int Drawn() => Renderer.Host.SplatsDrawn;
#else
    // Every pixel separately, in double precision where it matters: far to near, cut at three deviations.
    private static float[] Reference(IEnumerable<(SplatSource Source, Matrix4x4 Model)> clouds, Scene scene, int width, int height, float[] picture, float[] depths, bool linear)
    {
        var view = scene.ViewProjection;
        var eye = scene.Lighting!.Value.EyeTime.AsVector3();
        var all = clouds.Select(c => c.Source.Transformed(c.Model)).SelectMany(c => Enumerable.Range(0, c.Count).Select(i => (Cloud: c, Index: i, Far: Vector3.Distance(c.Positions[i], eye))))
            .OrderByDescending(static s => s.Far).ToArray();
        var basis = new float[15];
        foreach (var (cloud, i, _) in all)
        {
            var clip = Vector4.Transform(new Vector4(cloud.Positions[i], 1), view);
            if (clip.Z <= 0) continue;
            // A splat whose center is farther outside the view than the splat reaches draws nothing. The projection of one next to
            // the plane of the eye would cover the whole picture.
            float reach = 3 * MathF.Max(cloud.Scales[i].X, MathF.Max(cloud.Scales[i].Y, cloud.Scales[i].Z));
            var forward = new Vector3(view.M14, view.M24, view.M34).Length();
            if (MathF.Abs(clip.X) > clip.W + reach * (new Vector3(view.M11, view.M21, view.M31).Length() + forward) ||
                MathF.Abs(clip.Y) > clip.W + reach * (new Vector3(view.M12, view.M22, view.M32).Length() + forward)) continue;
            double w = clip.W, nx = clip.X / w, ny = clip.Y / w;
            var turn = Matrix4x4.CreateFromQuaternion(cloud.Rotations[i]);
            double xx = 0, xy = 0, yy = 0;
            foreach (var (axis, size) in new[] { (new Vector3(turn.M11, turn.M12, turn.M13), cloud.Scales[i].X), (new(turn.M21, turn.M22, turn.M23), cloud.Scales[i].Y), (new(turn.M31, turn.M32, turn.M33), cloud.Scales[i].Z) })
            {
                var step = Vector4.Transform(new Vector4(axis * size, 0), view);
                double x = (step.X - nx * step.W) / w * width / 2, y = (step.Y - ny * step.W) / w * height / 2;
                (xx, xy, yy) = (xx + x * x, xy + x * y, yy + y * y);
            }
            double det = xx * yy - xy * xy;
            if (det < 1e-12) continue;
            var color = cloud.Colors[i];
            int each = cloud.Harmonics.Length / cloud.Count;
            if (each > 0)
            {
                Evaluate(Vector3.Normalize(cloud.Positions[i] - eye), basis);
                for (int k = 0; k < each; k++) color += basis[k] * cloud.Harmonics[i * each + k];
            }
            color = Vector3.Max(color, default);
            if (cloud.Linear && !linear) color = ToDisplay(color);
            double cx = (nx + 1) * width / 2, cy = (1 - ny) * height / 2, rx = 3 * Math.Sqrt(xx), ry = 3 * Math.Sqrt(yy);
            float depth = clip.Z / clip.W;
            for (int py = Math.Max(0, (int)(cy - ry)); py <= Math.Min(height - 1, (int)(cy + ry)); py++)
                for (int px = Math.Max(0, (int)(cx - rx)); px <= Math.Min(width - 1, (int)(cx + rx)); px++)
                {
                    int at = py * width + px;
                    if (depth > depths[at]) continue;
                    double dx = px + .5 - cx, dy = cy - (py + .5);
                    double square = (yy * dx * dx - 2 * xy * dx * dy + xx * dy * dy) / det;
                    if (square > 9) continue;
                    float alpha = cloud.Opacities[i] * (float)Math.Exp(-.5 * square);
                    for (int c = 0; c < 3; c++) picture[3 * at + c] += alpha * (color[c] - picture[3 * at + c]);
                }
        }
        return picture;
    }

    private static Vector3 ToDisplay(Vector3 c)
    {
        static float One(float v) => v <= .0031308f ? v * 12.92f : 1.055f * MathF.Pow(v, 1 / 2.4f) - .055f;
        return new(One(c.X), One(c.Y), One(c.Z));
    }

    // The signs that KHR_gaussian_splatting lists, written out once more.
    private static void Evaluate(Vector3 d, float[] v)
    {
        var (x, y, z) = (d.X, d.Y, d.Z);
        v[0] = -.488603f * y; v[1] = .488603f * z; v[2] = -.488603f * x;
        v[3] = 1.092548f * x * y; v[4] = -1.092548f * y * z; v[5] = .315392f * (3 * z * z - 1); v[6] = -1.092548f * x * z; v[7] = .546274f * (x * x - y * y);
        v[8] = -.590044f * y * (3 * x * x - y * y); v[9] = 2.890611f * x * y * z; v[10] = -.457046f * y * (5 * z * z - 1); v[11] = .373176f * z * (5 * z * z - 3);
        v[12] = -.457046f * x * (5 * z * z - 1); v[13] = 1.445306f * z * (x * x - y * y); v[14] = -.590044f * x * (x * x - 3 * y * y);
    }

    // Where the rays through the pixels first meet a box.
    private static float[] Depths(Scene scene, int width, int height, bool meshes)
    {
        var depths = new float[width * height];
        Array.Fill(depths, 1);
        if (!meshes) return depths;
        Matrix4x4.Invert(scene.ViewProjection, out var inverse);
        var eye = scene.Lighting!.Value.EyeTime.AsVector3();
        for (int i = 0; i < depths.Length; i++)
        {
            var far = Vector4.Transform(new Vector4((i % width + .5f) / width * 2 - 1, 1 - (i / width + .5f) / height * 2, 1, 1), inverse);
            var ray = far.AsVector3() / far.W - eye;
            float nearest = 1;
            foreach (var (low, high, _) in Boxes)
            {
                Vector3 a = (low - eye) / ray, b = (high - eye) / ray, enter = Vector3.Min(a, b), leave = Vector3.Max(a, b);
                float t = MathF.Max(enter.X, MathF.Max(enter.Y, enter.Z)), end = MathF.Min(leave.X, MathF.Min(leave.Y, leave.Z));
                if (t > 0 && t < end) nearest = MathF.Min(nearest, t);
            }
            var clip = Vector4.Transform(new Vector4(eye + ray * nearest, 1), scene.ViewProjection);
            if (nearest < 1) depths[i] = clip.Z / clip.W;
        }
        return depths;
    }

    // WIDTH HEIGHT SAMPLES, then one array of numbers per shot. A tenth number asks for the comparison with the CPU at
    // so many times the size.
    public static void Main(string[] args)
    {
        int width = int.Parse(args[0]), height = int.Parse(args[1]);
        using var host = new NativeHost(width, height, true, "Splats", "review") { AntialiasLitScenes = args[2] == "4", KeepPixels = true, ProfileFrames = true };
        for (int i = 3; i < args.Length; i++)
        {
            float[] shot = [.. JsonDocument.Parse(args[i]).RootElement.EnumerateArray().Select(v => v.GetSingle())];
            var look = (Look)(int)shot[6];
            var clock = Stopwatch.StartNew();
            var scene = Shot(shot);
            for (int frame = look.HasFlag(Look.Temporal) ? 24 : 1; frame > 0; frame--) host.Draw(Shot(shot), frame == 1 ? $"{i - 3}.png" : null);
            var drawn = (host.SplatsDrawn, host.SplatPixelError, host.LitSamples);
            var ms = clock.ElapsedMilliseconds;
            double[]? difference = null;
            if (shot.Length > 9)
            {
                var pixels = (byte[])host.Pixels!.Clone();
                var bare = (float[])shot.Clone();
                bare[6] = (int)(look & ~(Look.Splats | Look.Two));
                host.Draw(Shot(bare));
                int scale = (int)shot[9];
                var picture = new float[width * scale * height * scale * 3];
                bool linear = look.HasFlag(Look.Linear);
                for (int p = 0; p < picture.Length; p++)
                {
                    int x = p / 3 % (width * scale) / scale, y = p / 3 / (width * scale) / scale;
                    float value = host.Pixels![4 * (y * width + x) + p % 3] / 255f;
                    picture[p] = linear ? ToLinear(new(value)).X : value;
                }
                var clouds = new List<(SplatSource, Matrix4x4)>();
                if (look.HasFlag(Look.Splats)) clouds.Add((linear ? InLinear(Source) : Source, Matrix4x4.Identity));
                if (look.HasFlag(Look.Two)) clouds.Add((InLinear(Source), scene.Splats[^1].Model));
                picture = Reference(clouds, scene, width * scale, height * scale, picture, Depths(scene, width * scale, height * scale, look.HasFlag(Look.Meshes)), linear);
                difference = Difference(pixels, picture, width, height, scale, linear, $"{i - 3}-reference.ppm");
            }
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                drawn = drawn.SplatsDrawn, error = drawn.SplatPixelError, samples = drawn.LitSamples, driver = host.Driver, ms, difference
            }));
        }
    }

    // Signal to noise in decibels, and the share of values off by more than 8 of 255.
    private static double[] Difference(byte[] pixels, float[] picture, int width, int height, int scale, bool linear, string file)
    {
        double sum = 0;
        int off = 0;
        var saved = new byte[width * height * 3];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var mean = Vector3.Zero;
                for (int s = 0; s < scale * scale; s++)
                {
                    int at = 3 * ((y * scale + s / scale) * width * scale + x * scale + s % scale);
                    mean += Vector3.Clamp(new(picture[at], picture[at + 1], picture[at + 2]), default, Vector3.One);
                }
                mean /= scale * scale;
                if (linear) mean = ToDisplay(mean);
                for (int c = 0; c < 3; c++)
                {
                    double d = pixels[4 * (y * width + x) + c] - mean[c] * 255;
                    sum += d * d;
                    if (Math.Abs(d) > 8) off++;
                    saved[3 * (y * width + x) + c] = (byte)MathF.Round(mean[c] * 255);
                }
            }
        using var output = File.Create(file);
        output.Write(System.Text.Encoding.ASCII.GetBytes($"P6 {width} {height} 255\n"));
        output.Write(saved);
        return [Math.Round(10 * Math.Log10(255 * 255 / Math.Max(sum / saved.Length, 1e-9)), 2), Math.Round(off / (double)saved.Length, 5)];
    }
#endif
}
