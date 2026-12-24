// Compare every pixel of the native and browser material grids with a scalar reference.
// Usage: dotnet run tests/pbr-smoke.cs -- [--out NEW_DIRECTORY]
// CI materials: Compare two lighting directions with the metallic-roughness reference
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

// Adjacent tiles deliberately use the same shader with different constants and regions.
Tile[] swatches =
[
    new("copper", [.96, .59, .43], 1, .21), new("iron", [.56, .57, .58], 1, .43),
    new("gold", [1, .766, .336], 1, .64), new("brass", [.89, .73, .38], .96, .88),
    new("slate", [.085, .109, .138], 0, .51), new("granite", [.22, .24, .21], 0, .76),
    new("sandstone", [.58, .45, .31], 0, .96), new("basalt", [.028, .021, .017], .08, .61),
    new("oak", [.53, .20, .061], 0, .31), new("hickory", [.43, .251, .118], 0, .47),
    new("walnut", [.168, .058, .025], 0, .81), new("embers", [.12, .052, .023], 0, .95, [.62, .18, 0]),
    Mapped("standard"), Mapped("second block", block: 1), Mapped("mirror U", uv: [1, 0, -1, 1]),
    Mapped("mirror V", uv: [0, 1, 1, -1]), Mapped("clamped edges", uv: [-.5, -.5, 2, 2]),
    Mapped("constant UV", uv: [1, 1, 0, 0]), Mapped("zero normal", zero: true),
    Mapped("no AO or perturbation", scale: 0, ao: 0),
];
// Raw 2x2 maps in base, normal, ORM, emission order. Feed the engine unpacked
// texels. The reference samples these directly without knowing the atlas layout.
int[][][][] maps =
[
    [
        [[237, 191, 133], [74, 172, 235], [111, 208, 91], [203, 101, 57]],
        [[202, 84, 222], [77, 169, 220], [52, 48, 226], [182, 198, 192]],
        [[18, 142, 12], [251, 189, 247], [80, 2, 106], [102, 217, 45]],
        [[5, 19, 71], [14, 92, 52], [63, 12, 8], [123, 53, 29]],
    ],
];
maps = [maps[0], [.. maps[0].Select(texels => texels.Reverse().ToArray())]];
double[][] suns = [[.45, .72, .88, .93], [-.64, -.42, .92, 1.21]];
double[] eye = [0, 0, 2.65];
// Each light is a sun with exposure, an eye and the haze color and extinction.
// Haze starts 3 units from the eye, so the hazy lights view the grid from farther away.
// The third one looks toward the sun to cover the in-scattered glow. The last
// has no sun, so its dark haze keeps its own color instead of the sky blue. Then a red evening sets both haze
// colors of the scene, and a gray moonlit fog makes them match the haze with no glow.
Light[] lights =
[
    .. suns.Select(sun => new Light(sun, eye, [0, 0, 0, 0])),
    new(suns[0], [.3, -.2, 4.9], [.91, .835, .69, .41]),
    new([-.18, .31, -.93, 1.08], [-.25, .35, 5.6], [.62, .71, .83, .27]),
    new([0, 0, 0, 1.15], [.2, .1, 5.3], [.07, .045, .1, .38]),
    new([-.18, .31, -.93, 1.08], [-.25, .35, 5.6], [.62, .31, .2, .27], [.42, .12, .16], [.2, .55, .05]),
    new([-.18, .31, -.93, 1.08], [-.25, .35, 5.6], [.4, .41, .42, .27], [.4, .41, .42], [0, 0, 0]),
];
double[] gold = [1, .725, .386];
double[] vertexTint = [.93, .82, .97, 1], instanceTint = [.88, 1, .78, 1];
const int Columns = 4, Cell = 64, Width = Columns * Cell;
var height = swatches.Length / Columns * Cell;

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "pbr-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-pbr-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    var data = Grid();
    RenderProbe.Build(native, "pbr", web: false);
    RenderProbe.NativeWithInput(native, TimeSpan.FromSeconds(90), data.ToJsonString(), $"{Width}", $"{height}", $"{lights.Length}");
    var expected = new List<Rgb>();
    for (var i = 0; i < lights.Length; i++)
    {
        expected.Add(Reference(lights[i]));
        var png = File.ReadAllBytes(Path.Combine(native, $"{i}.png"));
        if (output is not null)
        {
            File.WriteAllBytes(Path.Combine(output, $"sdl-{i}.png"), png);
            File.WriteAllBytes(Path.Combine(output, $"reference-{i}.png"), Png(expected[i]));
        }
        Compare(expected[i], Rgb.FromPng(png), $"SDL light {i}");
    }
    RenderProbe.Build(browser, "pbr", web: true);
    var result = (await RenderProbe.WebGpu(browser, "pbr", [("grid", new JsonObject { ["width"] = Width, ["height"] = height, ["grid"] = data })]))["grid"]!.AsArray();
    Check.Equal(expected.Count, result.Count);
    for (var i = 0; i < result.Count; i++)
    {
        var png = Convert.FromBase64String((string)result[i]!);
        if (output is not null)
            File.WriteAllBytes(Path.Combine(output, $"webgl-{i}.png"), png);
        Compare(expected[i], Rgb.FromPng(png), $"Web light {i}");
    }
});

static Tile Mapped(string name, int block = 0, double scale = .78, double ao = .7, double[]? uv = null, bool zero = false) =>
    new(name, [.81, .72, .91], .85, .93, [.32, .58, .21], block, uv ?? [0, 0, 1, 1], scale, ao, zero);

static JsonArray Numbers(IEnumerable<double> values) => [.. values.Select(v => JsonValue.Create(v))];

JsonObject Grid() => new()
{
    ["Columns"] = Columns,
    ["Lights"] = new JsonArray([.. lights.Select(l => new JsonObject { ["Sun"] = Numbers(l.Sun), ["Eye"] = Numbers(l.Eye), ["Haze"] = Numbers(l.Haze),
        ["Away"] = l.Away is null ? null : Numbers(l.Away), ["Glow"] = l.Glow is null ? null : Numbers(l.Glow) })]),
    ["VertexTint"] = Numbers(vertexTint),
    ["InstanceTint"] = Numbers(instanceTint),
    ["Maps"] = new JsonArray([.. maps.Select(block => new JsonArray([.. block.Select(m =>
        JsonValue.Create(Convert.ToBase64String([.. m.SelectMany(p => new[] { (byte)p[0], (byte)p[1], (byte)p[2], (byte)255 })])))]))]),
    ["Swatches"] = new JsonArray([.. swatches.Select(t => new JsonObject
    {
        ["Name"] = t.Name, ["Base"] = Numbers(t.Base), ["Metal"] = t.Metal, ["Rough"] = t.Rough, ["Glow"] = Numbers(t.Glow ?? [0, 0, 0]),
        ["Block"] = t.Block, ["Uv"] = Numbers(t.Uv ?? [0, 0, 1, 1]), ["Scale"] = t.Scale, ["Occlusion"] = t.Occlusion, ["ZeroNormal"] = t.ZeroNormal,
    })]),
};

static double[] Normalize(double x, double y, double z)
{
    var length = Math.Sqrt(x * x + y * y + z * z);
    return [x / length, y / length, z / length];
}

// A unit sun direction, or zero for a scene without a sun.
static double[] Direction(double[] v) => v[..3].Any(c => c != 0) ? Normalize(v[0], v[1], v[2]) : [0, 0, 0];

static double Dot(double[] a, double[] b) => Math.Clamp(a[0] * b[0] + a[1] * b[1] + a[2] * b[2], 0, 1);

static double Linear(double value)
{
    var x = value / 255;
    return x <= .04045 ? x / 12.92 : Math.Pow((x + .055) / 1.055, 2.4);
}

static int Srgb(double value)
{
    var x = Math.Clamp(value, 0, 1);
    return (int)Math.Round(255 * (x <= .0031308 ? x * 12.92 : 1.055 * Math.Pow(x, 1 / 2.4) - .055));
}

(double[] Base, double[] Glow, double Metal, double Rough, double Ao, double[] N) Material(Tile tile, double u, double v)
{
    double[] color = [.. Enumerable.Range(0, 3).Select(c => tile.Base[c] * vertexTint[c] * instanceTint[c])];
    double[] glow = tile.Glow ?? [0, 0, 0];
    double metal = tile.Metal, rough = tile.Rough;
    double[] n = tile.ZeroNormal ? [0, 1, 0] : [0, 0, 1];
    var ao = 1.0;
    if (tile.Block >= 0)
    {
        var uv = tile.Uv ?? [0, 0, 1, 1];
        var (x, y, du, dv) = (uv[0], uv[1], uv[2], uv[3]);
        // Nearest sampling a clamped 2x2 page depends only on which half we're in.
        var index = (x + du * u >= .5 ? 1 : 0) + 2 * (y + dv * v >= .5 ? 1 : 0);
        var page = maps[tile.Block];
        int[] albedo = page[0][index], normal = page[1][index], orm = page[2][index], emission = page[3][index];
        color = [.. color.Select((b, c) => b * Linear(albedo[c]))];
        glow = [.. glow.Select((g, c) => g * Linear(emission[c]))];
        ao = 1 - tile.Occlusion * (1 - orm[0] / 255.0);
        rough *= orm[1] / 255.0;
        metal *= orm[2] / 255.0;
        // Top-left UVs give +X and -Y on this plane. A collapsed derivative
        // or a normal parallel to the V axis leaves no tangent frame.
        if (du != 0 && dv != 0 && !tile.ZeroNormal)
        {
            var q = normal.Select(c => 2 * c / 255.0 - 1).ToArray();
            n = Normalize(q[0] * Math.CopySign(tile.Scale, du), -q[1] * Math.CopySign(tile.Scale, dv), q[2]);
        }
    }
    return (color, glow, metal, Math.Max(.045, rough), ao, n);
}

// Blend linear radiance toward the decoded haze color, like the legacy shader.
double[] Haze(double[] rgb, Light light, double[] eye, double[] world)
{
    var density = light.Haze[3];
    if (density <= 0)
        return rgb;
    var sun = Direction(light.Sun);
    double[] path = [world[0] - eye[0], world[1] - eye[1], world[2] - eye[2]];
    var distance = Math.Sqrt(path.Sum(p => p * p));
    var toward = Math.Max(0, (path[0] * sun[0] + path[1] * sun[1] + path[2] * sun[2]) / distance);
    var heightFade = .86 + .14 * Math.Clamp(1 - world[1] * .05, 0, 1);
    var air = 1 - Math.Exp(-density * Math.Max(0, distance - 3) * heightFade);
    var glow = .42 * Math.Pow(toward, 38) + .29 * Math.Pow(toward, 7);
    // Without a sun the haze keeps its color. With one, it turns sky blue away from the sun.
    var away = sun.Any(c => c != 0) ? .74 * (1 - Math.Pow(toward, 4)) : 0;
    var sky = light.Away ?? [.53, .645, .728];
    var halo = light.Glow ?? gold;
    return [.. rgb.Select((c, i) =>
    {
        var far = light.Haze[i] + (sky[i] - light.Haze[i]) * away + halo[i] * glow;
        return c + (Linear(255 * far) - c) * air;
    })];
}

// Double-precision metallic-roughness BRDF, with white radiance pi.
//
// Khronos glTF Sample Renderer at 82d229b66428194190e5d8d99c406c4651cdd4c5
// https://github.com/KhronosGroup/glTF-Sample-Renderer
// source/Renderer/shaders/brdf.glsl lines 74–99 (V_GGX, D_GGX)
// source/Renderer/shaders/pbr.frag lines 503–643 (dielectric and metal)
//
// Evaluate the height-correlated Smith masking function via the two lambda
// terms. The pi in the GGX distribution and Lambertian cancels the sun.
Rgb Reference(Light light)
{
    var sun = Direction(light.Sun);
    var exposure = light.Sun[3];
    var pixels = new byte[Width * height * 3];
    for (var y = 0; y < height; y++)
        for (var x = 0; x < Width; x++)
        {
            var swatch = swatches[y / Cell * Columns + x / Cell];
            double u = (x % Cell + .5) / Cell, v = (y % Cell + .5) / Cell;
            var (color, glow, metal, rough, ao, n) = Material(swatch, u, v);
            double[] world = [-1 + (2.0 * x + 1) / Width, 1 - (2.0 * y + 1) / height, .4];
            var view = Normalize(light.Eye[0] - world[0], light.Eye[1] - world[1], light.Eye[2] - world[2]);
            var half = Normalize(sun[0] + view[0], sun[1] + view[1], sun[2] + view[2]);
            double nl = Dot(n, sun), nv = Dot(n, view), nh = Dot(n, half), vh = Dot(view, half);
            Check.That(nv > 0, (x, y));
            var specular = 0.0;
            if (nl > 0)
            {
                var alpha2 = Math.Pow(rough, 4);
                double Masking(double cosine) => (Math.Sqrt(1 + alpha2 * (1 / (cosine * cosine) - 1)) - 1) / 2;
                var smith = 1 / (1 + Masking(nv) + Masking(nl));
                var distribution = alpha2 / Math.Pow(1 - (1 - alpha2) * nh * nh, 2);
                specular = distribution * smith / (4 * nv * nl);
            }
            var grazing = Math.Pow(1 - vh, 5);
            var f0 = .04 + .96 * grazing;
            double[] radiance = [.. color.Select((b, c) =>
            {
                var dielectric = (1 - f0) * b + f0 * specular;
                var conductor = (b + (1 - b) * grazing) * specular;
                var direct = nl * ((1 - metal) * dielectric + metal * conductor);
                var ambient = .12 * b * (1 - metal) * ao;
                return direct + ambient + glow[c];
            })];
            var hazed = Haze(radiance, light, light.Eye, world);
            for (var c = 0; c < 3; c++)
                pixels[(y * Width + x) * 3 + c] = (byte)Srgb(hazed[c] * exposure);
        }
    return new Rgb(Width, height, pixels);
}

void Compare(Rgb expected, Rgb actual, string label)
{
    Check.That(actual.Width == expected.Width && actual.Height == expected.Height, (label, actual.Width, actual.Height));
    var worst = expected.MaxChannelDifference(actual);
    if (worst > 2)
        for (var y = 0; y < height; y++)
            for (var x = 0; x < Width; x++)
            {
                var (e, a) = (expected.Pixel(x, y), actual.Pixel(x, y));
                if (Math.Max(Math.Max(Math.Abs(e.R - a.R), Math.Abs(e.G - a.G)), Math.Abs(e.B - a.B)) == worst)
                    Check.That(false, (label, swatches[y / Cell * Columns + x / Cell].Name, x, y, e, a));
            }
    Console.WriteLine($"{label}: maximum channel error {worst}/255");
}

static byte[] Png(Rgb image)
{
    var rgba = new byte[image.Width * image.Height * 4];
    for (var p = 0; p < image.Width * image.Height; p++)
        (rgba[p * 4], rgba[p * 4 + 1], rgba[p * 4 + 2], rgba[p * 4 + 3]) = (image.Pixels[p * 3], image.Pixels[p * 3 + 1], image.Pixels[p * 3 + 2], 255);
    return PngWriter.Encode(image.Width, image.Height, rgba);
}

record Tile(string Name, double[] Base, double Metal, double Rough, double[]? Glow = null, int Block = -1, double[]? Uv = null,
    double Scale = 1, double Occlusion = 1, bool ZeroNormal = false);

record Light(double[] Sun, double[] Eye, double[] Haze, double[]? Away = null, double[]? Glow = null);
