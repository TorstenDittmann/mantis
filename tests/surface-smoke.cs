// Prepare a project surface function, then compare desktop and browser pixels with a scalar reference.
// Usage: dotnet run tests/surface-smoke.cs -- [--out NEW_DIRECTORY]
// CI materials: Prepare a surface shader and compare it with the scalar reference on Vulkan and in the browser
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

// Right halves take the coat color and metallic value times the instance color. Lower halves
// take the finish roughness. Every pixel adds glow times instance alpha, uses finish.y as AO and loses finish.z of its highlight.
const string Source = """
    // Test surface. Each statement replaces one channel.
    void surface(inout Surface s, SurfaceInput i) {
        if (i.uv.x >= .5) {
            s.baseColor = coat.rgb * i.instance.rgb;
            s.metallic = coat.w;
        }
        if (i.uv.y >= .5) s.roughness = finish.x;
        s.emissive += glow.rgb * i.instance.a;
        s.occlusion = finish.y;
        s.specular = 1. - finish.z;
    }

    """;
// The project's parameters and their defaults, in declaration order.
(string Name, double[] Value)[] parameters = [("coat", [.9, .62, .41, 1]), ("finish", [.3, 1]), ("glow", [0, 0, 0])];
double[][] instances = [[1, 1, 1, 0], [.5, .9, 1, 0], [1, .4, .2, .5], [.15, .2, .25, 1]];
Row[] rows =
[
    new([.96, .59, .43], 1, .21, [0, 0, 0], []),
    new([.22, .24, .21], 0, .76, [0, 0, 0], new() { ["coat"] = [.2, .5, .32, 0], ["finish"] = [.9, .6, 1, 0] }),
    new([.53, .2, .061], 0, .31, [.05, .02, 0], new() { ["glow"] = [.3, .12, .04, 0], ["finish"] = [.05, .35, .4, 0] }),
    new([.56, .57, .58], 1, .5, [0, 0, 0], new() { ["coat"] = [1, .77, .34, .6], ["glow"] = [0, .1, .2, 0] }),
    // Surface maps fill the starting values: the top and bottom base texels on the left half and
    // an emissive texel everywhere. Instance colors still reach the function, not the base color.
    new([.9, .8, 1], 0, .6, [.4, .2, .1], new() { ["glow"] = [.05, .1, 0, 0] },
        [200, 120, 40, 255, 30, 90, 180, 255], [128, 64, 255, 255]),
];
// The material grid's eye, suns and vertex tint, shared with pbr-smoke.cs.
double[] eye = [0, 0, 2.65];
double[][] suns = [[.45, .72, .88, .93], [-.64, -.42, .92, 1.21]];
double[] vertexTint = [.93, .82, .97, 1];
const int Cell = 64;
var columns = instances.Length;
int width = columns * Cell, height = rows.Length * Cell;

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "surface-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-surface-");
    var root = scratch.Path;
    var surface = Prepare(root);
    Diagnostics(root);
    var data = Grid(surface);
    var expected = suns.Select(Reference).ToArray();
    string native = Path.Combine(root, "native"), browser = Path.Combine(root, "browser");
    RenderProbe.Build(native, "surface", web: false);
    var stdout = RenderProbe.NativeWithInput(native, TimeSpan.FromSeconds(90), data.ToJsonString(), $"{width}", $"{height}", $"{suns.Length}");
    // Five material instances share one quad. The mapped row needs the second program variant.
    Check.Json("""{"surfacePipelines": 2}""", RenderProbe.Lines(stdout)[^1]);
    for (var i = 0; i < expected.Length; i++)
    {
        var png = File.ReadAllBytes(Path.Combine(native, $"{i}.png"));
        if (output is not null)
        {
            File.WriteAllBytes(Path.Combine(output, $"sdl-{i}.png"), png);
            File.WriteAllBytes(Path.Combine(output, $"reference-{i}.png"), Png(expected[i]));
        }
        Compare(expected[i], Rgb.FromPng(png), $"SDL light {i}");
    }
    RenderProbe.Build(browser, "surface", web: true);
    var pngs = (await RenderProbe.WebGpu(browser, "surface", [("grid", new JsonObject { ["width"] = width, ["height"] = height, ["grid"] = data })]))["grid"]!.AsArray();
    Check.Equal(expected.Length, pngs.Count);
    for (var i = 0; i < pngs.Count; i++)
    {
        var png = Convert.FromBase64String((string)pngs[i]!);
        if (output is not null)
            File.WriteAllBytes(Path.Combine(output, $"webgl-{i}.png"), png);
        Compare(expected[i], Rgb.FromPng(png), $"Web light {i}");
    }
});

static JsonArray Numbers(IEnumerable<double> values) => [.. values.Select(v => JsonValue.Create(v))];

static double[] Pad(double[] value) => [.. value.Concat([0, 0, 0, 0]).Take(4)];

JsonObject Defaults() => new(parameters.Select(p => KeyValuePair.Create(p.Name, (JsonNode?)Numbers(p.Value))));

string Project(string root, string source = Source, JsonObject? custom = null)
{
    var folder = Path.Combine(root, "project");
    if (Directory.Exists(folder))
        Directory.Delete(folder, recursive: true);
    Directory.CreateDirectory(Path.Combine(folder, "Art"));
    File.WriteAllText(Path.Combine(folder, "Game.csproj"), "<Project />");
    File.WriteAllText(Path.Combine(folder, "Art", "test.glsl"), source);
    var recipe = new JsonObject
    {
        ["surfaces"] = new JsonObject { ["test"] = new JsonObject { ["source"] = "test.glsl", ["parameters"] = custom ?? Defaults() } },
        ["license"] = "Test fixture",
    };
    File.WriteAllText(Path.Combine(folder, "Art", "prepare.json"), recipe.ToJsonString());
    return folder;
}

byte[] Prepare(string root)
{
    var folder = Project(root);
    var report = Cli.Json("prepare", "--project", folder);
    Check.That((string?)report["status"] == "prepared" && report["surfacesCompiled"]!.ToJsonString() == """["test"]""", report.ToJsonString());
    Check.That(((string?)report["shaderTools"])?.StartsWith("glslang") == true, report.ToJsonString());
    var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(folder, "Assets", "manifest.json")))!;
    var surface = Path.Combine(folder, "Assets", (string)manifest["surfaces"]!["test"]!);
    var data = JsonNode.Parse(File.ReadAllText(surface))!;
    var names = data["parameters"]!.AsArray().Select(p => (string)p!["name"]!).ToArray();
    Check.That((string?)data["format"] == "mantis.surface/3" && names.SequenceEqual(parameters.Select(p => p.Name)), ((string?)data["format"], string.Join(",", names)));
    Check.That(((string)data["wgsl"]!).Contains("fn main(") && ((string)data["mappedWgsl"]!).Contains("fn main("), "wgsl entry points");
    Check.Json("[0.3, 1, 0, 0]", data["parameters"]![1]!["default"]);

    // A constant table read with a changing index compiles, and the report says what it costs. A constant index is free.
    Check.That(report["shaderWarnings"] is null, report.ToJsonString());
    const string table = "const vec3 TINTS[8] = vec3[8](vec3(.1), vec3(.2), vec3(.3), vec3(.4), vec3(.5), vec3(.6), vec3(.7), vec3(.8));\n";
    foreach (var (index, warnings) in new[] { ("int(i.uv.x * 7.)", 1), ("3", 0) })
    {
        var tinted = Project(Path.Combine(root, "table"), table + Source.Replace("s.occlusion = finish.y;", $"s.occlusion = finish.y * TINTS[{index}].x;"));
        var told = Cli.Json("prepare", "--project", tinted)["shaderWarnings"]?.AsArray();
        Check.Equal(warnings, told?.Count ?? 0);
        if (warnings == 1) Check.That(((string)told![0]!).StartsWith("Art/test.glsl: reads a constant table of 8 vec3 (96 bytes)"), told.ToJsonString());
    }

    // A verified unchanged preparation needs no compiler, also when a check runs.
    var bare = new Dictionary<string, string> { ["PATH"] = "/nonexistent", ["MANTIS_GLSLANG"] = "", ["MANTIS_SPIRV_CROSS"] = "" };
    foreach (var command in new[] { new[] { "prepare", "--check" }, ["prepare"] })
    {
        var (code, stdout, stderr) = Cli.Run(bare, command.Append("--project").Append(folder).ToArray());
        Check.That(code == 0, (stdout, stderr));
        report = JsonNode.Parse(stdout)!;
        Check.That((string?)report["status"] == "current" && report["shaderTools"] is null, report.ToJsonString());
    }
    Console.WriteLine("prepare: compiled once, reused without tools");
    return File.ReadAllBytes(surface);
}

void Rejected(string root, string source, JsonObject? custom, string fragment)
{
    var folder = Project(root, source, custom);
    var (code, stdout, stderr) = Cli.Run(null, "prepare", "--project", folder);
    Check.That(code != 0 && (stderr + stdout).Contains(fragment), (fragment, stdout, stderr));
    Check.That(!File.Exists(Path.Combine(folder, "Assets", "manifest.json")), folder);
}

void Diagnostics(string root)
{
    var broken = Source.Replace("s.occlusion = finish.y;", "s.occlusion = finish.y\n    s.alpha = 1.;");
    Rejected(root, broken, null, "Art/test.glsl:10:");
    Rejected(root, "#version 450\n" + Source, null, "line 1: remove '#version'");
    Rejected(root, "void main() {}\n", null, "must define 'void surface(inout Surface s, SurfaceInput i)'");
    Rejected(root, Source, new JsonObject { ["camera"] = new JsonArray(1) }, "Rename 'surfaces.test.parameters.camera'");
    Rejected(root, Source, new JsonObject(Enumerable.Range(0, 5).Select(n => KeyValuePair.Create($"extra{n}", (JsonNode?)new JsonArray(1)))),
        "more than 4 parameters");
    Rejected(root, Source.Replace("glow.rgb", "unknownValue.rgb"), null, "'unknownValue' : undeclared identifier");
    Console.WriteLine("prepare: diagnostics name the source line and leave no outputs");
}

JsonObject Grid(byte[] surface) => new()
{
    ["Columns"] = columns,
    ["Eye"] = Numbers(eye),
    ["Suns"] = new JsonArray([.. suns.Select(s => Numbers(s))]),
    ["VertexTint"] = Numbers(vertexTint),
    ["Surface"] = Convert.ToBase64String(surface),
    ["Rows"] = new JsonArray([.. rows.Select(row =>
    {
        var json = new JsonObject
        {
            ["Base"] = Numbers(row.Base), ["Metal"] = row.Metal, ["Rough"] = row.Rough, ["Glow"] = Numbers(row.Glow),
            ["Parameters"] = new JsonObject(row.Parameters.Select(p => KeyValuePair.Create(p.Key, (JsonNode?)Numbers(Pad(p.Value))))),
        };
        if (row.BaseMap is not null)
        {
            json["BaseMap"] = new JsonArray([.. row.BaseMap.Select(b => JsonValue.Create(b))]);
            json["EmissiveMap"] = new JsonArray([.. row.EmissiveMap!.Select(b => JsonValue.Create(b))]);
        }
        json["Instances"] = new JsonArray([.. instances.Select(i => Numbers(i))]);
        return json;
    })]),
};

static double[] Normalize(double x, double y, double z)
{
    var length = Math.Sqrt(x * x + y * y + z * z);
    return [x / length, y / length, z / length];
}

static double Dot(double[] a, double[] b) => Math.Clamp(a[0] * b[0] + a[1] * b[1] + a[2] * b[2], 0, 1);

static double Linear(int value)
{
    var c = value / 255.0;
    return c <= .04045 ? c / 12.92 : Math.Pow((c + .055) / 1.055, 2.4);
}

static int Srgb(double value)
{
    var x = Math.Clamp(value, 0, 1);
    return (int)Math.Round(255 * (x <= .0031308 ? x * 12.92 : 1.055 * Math.Pow(x, 1 / 2.4) - .055));
}

(double[] Base, double[] Glow, double Metal, double Rough, double Ao, double Kept) Channels(Row row, double[] instance, double u, double v)
{
    var values = parameters.ToDictionary(p => p.Name, p => Pad(p.Value));
    foreach (var (key, value) in row.Parameters)
        values[key] = Pad(value);
    var (coat, finish, glow) = (values["coat"], values["finish"], values["glow"]);
    double[] color = [.. row.Base.Select((b, c) => b * vertexTint[c])];
    var emission = row.Glow.ToArray();
    if (row.BaseMap is { } baseMap)
    {
        var texel = v < .5 ? baseMap[..3] : baseMap[4..7];
        color = [.. color.Select((b, c) => b * Linear(texel[c]))];
        emission = [.. emission.Select((e, c) => e * Linear(row.EmissiveMap![c]))];
    }
    double metal = row.Metal, rough = row.Rough;
    if (u >= .5)
    {
        color = [.. coat[..3].Select((c, k) => c * instance[k])];
        metal = coat[3];
    }
    if (v >= .5)
        rough = finish[0];
    emission = [.. emission.Select((g, c) => g + glow[c] * instance[3])];
    static double Clamp(double x) => Math.Clamp(x, 0, 1);
    return ([.. color.Select(Clamp)], emission, Clamp(metal), Math.Max(.045, Clamp(rough)), Clamp(finish[1]), Clamp(1 - finish[2]));
}

Rgb Reference(double[] sun)
{
    var light = Normalize(sun[0], sun[1], sun[2]);
    var exposure = sun[3];
    var pixels = new byte[width * height * 3];
    double[] n = [0, 0, 1];
    for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            var (row, instance) = (rows[y / Cell], instances[x / Cell]);
            double u = (x % Cell + .5) / Cell, v = (y % Cell + .5) / Cell;
            var (color, glow, metal, rough, ao, kept) = Channels(row, instance, u, v);
            var view = Normalize(eye[0] + 1 - (2.0 * x + 1) / width, eye[1] - 1 + (2.0 * y + 1) / height, eye[2] - .4);
            var half = Normalize(light[0] + view[0], light[1] + view[1], light[2] + view[2]);
            double nl = Dot(n, light), nv = Dot(n, view), nh = Dot(n, half), vh = Dot(view, half);
            var specular = 0.0;
            if (nl > 0)
            {
                var alpha2 = Math.Pow(rough, 4);
                double Masking(double cosine) => (Math.Pow(1 + alpha2 * (1 / (cosine * cosine) - 1), .5) - 1) / 2;
                var smith = 1 / (1 + Masking(nv) + Masking(nl));
                var distribution = alpha2 / Math.Pow(1 - (1 - alpha2) * nh * nh, 2);
                specular = distribution * smith / (4 * nv * nl);
            }
            var grazing = Math.Pow(1 - vh, 5);
            var f0 = kept * (.04 + .96 * grazing);
            for (var c = 0; c < 3; c++)
            {
                var b = color[c];
                var dielectric = (1 - f0) * b + f0 * specular;
                var conductor = (b + (1 - b) * grazing) * specular;
                var direct = nl * ((1 - metal) * dielectric + metal * conductor);
                var ambient = .12 * b * (1 - metal) * ao;
                pixels[(y * width + x) * 3 + c] = (byte)Srgb((direct + ambient + glow[c]) * exposure);
            }
        }
    return new Rgb(width, height, pixels);
}

void Compare(Rgb expected, Rgb actual, string label)
{
    Check.That(actual.Width == expected.Width && actual.Height == expected.Height, (label, actual.Width, actual.Height));
    var worst = expected.MaxChannelDifference(actual);
    if (worst > 2)
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var (e, a) = (expected.Pixel(x, y), actual.Pixel(x, y));
                if (Math.Max(Math.Max(Math.Abs(e.R - a.R), Math.Abs(e.G - a.G)), Math.Abs(e.B - a.B)) == worst)
                    Check.That(false, (label, y / Cell, x / Cell, x, y, e, a));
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

record Row(double[] Base, double Metal, double Rough, double[] Glow, Dictionary<string, double[]> Parameters,
    int[]? BaseMap = null, int[]? EmissiveMap = null);
