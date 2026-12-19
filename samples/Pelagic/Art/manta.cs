// Generate the skinned part of the Pelagic reef manta, Assets/manta.glb. See crest.sculta for the rigid parts.
// Usage: dotnet run --file samples/Pelagic/Art/manta.cs
//
// The arithmetic and the glTF text follow the earlier Python generator step by step, so the same platform
// math library gives the same bytes.
#:project ../../../tools/Support/Mantis.Tools.csproj
#:property PublishAot=false
using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json.Nodes;
using Mantis.Tools;
using static System.Math;

var nodes = new List<JsonObject>();
var pivots = new List<N[]>();
var positions = new List<double[]>();
var normals = new List<double[]>();
var colors = new List<double[]>();
var joints = new List<int[]>();
var weights = new List<double[]>();
var indices = new List<int>();
var views = new JsonArray();
var accessors = new JsonArray();
var animations = new JsonArray();
var binary = new List<byte>();
var rng = new PyRandom(731);

int Bone(string name, N[] pivot, int? parent = null)
{
    var i = nodes.Count;
    var local = pivot;
    if (parent is { } p)
    {
        if (!nodes[p].ContainsKey("children"))
            nodes[p]["children"] = new JsonArray();
        nodes[p]["children"]!.AsArray().Add(i);
        local = [.. pivot.Zip(pivots[p], (x, y) => x - y)];
    }
    nodes.Add(new JsonObject { ["name"] = name, ["translation"] = new JsonArray([.. local.Select(v => v.Json())]) });
    pivots.Add(pivot);
    return i;
}

var body = Bone("Disc", [0, 0, 0]);
var wings = new Dictionary<int, int[]>();
var horns = new Dictionary<int, int>();
var tail = new List<int>();
foreach (var side in new[] { -1, 1 })
{
    var prefix = side == -1 ? "Port " : "Starboard ";
    var shoulder = Bone(prefix + "root", [.45 * side, 0, .18], body);
    var wing = Bone(prefix + "fin", [1.46 * side, 0, 0], shoulder);
    var tip = Bone(prefix + "tip", [2.68 * side, .04, -.32], wing);
    wings[side] = [body, shoulder, wing, tip];
    horns[side] = Bone(prefix + "lobe", [.45 * side, .02, 1.12], body);
}
for (var i = 0; i < 5; i++)
    tail.Add(Bone($"Tail {i}", [0, .02, -1 - i * .7], tail.Count > 0 ? tail[^1] : body));

void Vertex(double[] p, double[] n, double[] c, (int A, int B, double W) skin)
{
    positions.Add(p);
    normals.Add(Unit(n));
    colors.Add([.. c.Select(Linear)]);
    joints.Add([skin.A, skin.B, 0, 0]);
    weights.Add([1 - skin.W, skin.W, 0, 0]);
}

void Grid(int rows, int columns, Func<double, double, (double[], double[], double[], (int, int, double))> sample)
{
    for (var i = 0; i < rows + 1; i++)
        for (var j = 0; j < columns + 1; j++)
        {
            var index = positions.Count;
            var (p, n, c, skin) = sample((double)i / rows, (double)j / columns);
            Vertex(p, n, c, skin);
            if (i != 0 && j != 0)
            {
                var start = index - columns - 2;
                indices.AddRange([start, index - 1, index, start, index, start + 1]);
            }
        }
}

double[] blue = [22, 97, 159], indigo = [8, 18, 56];
double[] aqua = [65, 216, 232], pearl = [227, 255, 245];

(int, int, double) Rig(double x) => Along(wings[x >= 0 ? 1 : -1], Abs(x), [.22, 1, 2.06, 3.29]);

(int, int, double) Along(IReadOnlyList<int> chain, double d, double[] breaks)
{
    for (var i = 0; i < chain.Count - 1; i++)
        if (d < breaks[i + 1])
            return (chain[i], chain[i + 1], Smooth((d - breaks[i]) / (breaks[i + 1] - breaks[i])));
    return (chain[^1], chain[^1], 0);
}

double[] Disc(double x, double a)
{
    var u = Min(Abs(x) / 3.7, 1);
    var v = (1 - Cos(a)) * .5;
    var front = 1.39 - 1.86 * Pow(u, 1.18) - .13 * Pow(u, 7);
    var rear = -1.56 + .96 * Pow(u, .57) + .31 * Sin(PI * u);
    var z = front + (rear - front) * v;
    var arch = .09 * Cos(a) * (1 - u) + .075 * Pow(Sin(a), 2) + .16 * Pow(u, 4);
    var thick = (.106 + .292 * Exp(-18 * u * u)) * Pow(1 - Pow(u, 8), .6);
    return [x, arch + thick * Sin(a), z];
}

(double[] P, double[] N) Surface(double x, double a)
{
    var dx = Sub(Disc(x + .001, a), Disc(x - .001, a));
    var da = Sub(Disc(x, a + .001), Disc(x, a - .001));
    return (Disc(x, a), Unit(Cross(dx, da)));
}

(double[], double[], double[], (int, int, double)) Mantle(double s, double t)
{
    double x = 7.396 * (s - .5), a = Tau * t;
    double u = Abs(x) / 3.7, v = .5 - .5 * Cos(a);
    var (p, n) = Surface(x, a);
    // Swept ivory shoulder patches, indigo saddle and a luminous trailing edge.
    var ink = Mix(indigo, blue, .4 + .34 * Sin(6 * u + 5 * v));
    if (t <= .5)
    {
        var stripe = Exp(-Pow((v - .149 - .081 * Sin(u * 11)) / .068, 2));
        var strength = Smooth((u - .04) / .18) * (.15 + .85 * Exp(-Pow((u - .33) / .16, 2)));
        ink = Mix(ink, pearl, stripe * strength);
        ink = Mix(ink, aqua, .77 * Exp(-Pow((v - .85 + .074 * Sin(6 * u)) / .046, 2)) * Smooth(3 * u));
        // Pale shoulder crescents, a dark trailing band and twin sapphire stripes.
        ink = Mix(ink, indigo, .79 * Exp(-Pow((v - .713 - .079 * Cos(u * 9)) / .109, 2)));
        ink = Mix(ink, aqua, .63 * Exp(-Pow((v - .328 - .082 * Sin(u * 9)) / .039, 2)) * Smooth(6 * u));
        ink = Mix(ink, pearl, .68 * Exp(-Pow((v - .072 - .04 * Sin(u * 8)) / .026, 2)) * Smooth(9 * u));
        ink = Mix(ink, [71, 148, 211], .67 * Exp(-Pow((u - .053 - .029 * v) / .018, 2)));
    }
    else
        ink = Mix(ink, [184, 232, 232], .97 * Smooth(-Sin(a) * 2.8) * (1 - .75 * Pow(u, 3)));
    ink = Mix(ink, aqua, .69 * Smooth(1 - Abs(Sin(a)) * 7));
    return (p, n, ink, Rig(x));
}

Grid(106, 72, Mantle);

void Spot(double x, double a, double radius, double[] color)
{
    // Surface discs are attached to the same pairs of joints as the fin.
    var (p, n) = Surface(x, a);
    p = [.. p.Zip(n, (v, w) => v + w * .009)];
    var e = Unit(Cross(n, [1, 0, 0]));
    var f = Cross(n, e);
    var k = positions.Count;
    for (var i = 0; i < 7; i++)
    {
        var theta = Tau * i / 7;
        double[] q = [.. Enumerable.Range(0, 3).Select(c => p[c] + radius * (Cos(theta) * e[c] + Sin(theta) * f[c]))];
        Vertex(q, n, color, Rig(q[0]));
        if (i >= 2)
            indices.AddRange([k, k + i - 1, k + i]);
    }
}

foreach (var side in new[] { -1, 1 })
{
    // Paired rows taper from the body to each wingtip.
    for (var i = 0; i < 29; i++)
    {
        var x = .31 + i * .111;
        var radius = .013 + .033 * Pow(Sin((i + 3) * .108), 2);
        var a = 1.865 + .27 * Sin(x * 1.86);
        Spot(side * x, a, radius, pearl);
        Spot(side * x, a + .19, radius * .57, aqua);
    }
    for (var i = 0; i < 13; i++)
    {
        var x = .157 + i * .014;
        Spot(side * x, .611 + i * .146, .016 + .014 * Pow(Sin(i * .417), 2), pearl);
    }
    for (var i = 0; i < 85; i++)
    {
        var x = side * rng.Uniform(.21, 3.26);
        var a = rng.Uniform(.58, 2.55);
        var radius = rng.Uniform(.009, .036);
        Spot(x, a, radius, Mix(aqua, pearl, rng.Random()));
    }
    (double[], double[], double[], (int, int, double)) Lobe(double u, double v)
    {
        // Cephalic fins roll inward at the outer end.
        var a = Tau * v;
        var r = .17 * (1 - Pow(u, 2.5)) + .006;
        var angle = side * (.08 + u * 1.68);
        double dx = r * Cos(a), dy = r * .52 * Sin(a);
        var x = side * (.465 + .133 * Sin(PI * u)) + dx * Cos(angle) - dy * Sin(angle);
        var y = -.02 + .10 * u - .115 * Sin(u * PI) + dx * Sin(angle) + dy * Cos(angle);
        var z = 1.068 + .965 * u;
        double[] n = [Cos(a) * Cos(angle) - Sin(a) * Sin(angle), Cos(a) * Sin(angle) + Sin(a) * Cos(angle), .18];
        var c = Mix(blue, pearl, .85 * Smooth(.52 - side * n[0]));
        return ([x, y, z], n, c, (body, horns[side], Smooth(4 * u)));
    }
    Grid(13, 12, Lobe);
    for (var j = 0; j < 5; j++)
    {
        (double[], double[], double[], (int, int, double)) Gill(double u, double v)
        {
            var x = side * (.18 + .36 * u);
            var a = 5.47 - .18 * j + .09 * Sin(u * PI) + .024 * v;
            var (p, n) = Surface(x, a);
            return ([x, p[1] - .007, p[2]], n, blue, Rig(x));
        }
        Grid(7, 1, Gill);
    }
}

(double[], double[], double[], (int, int, double)) Whip(double u, double v)
{
    var r = .077 * Pow(1 - u, 2) + .012;
    var a = Tau * v;
    double[] p = [r * Cos(a), .012 + r * Sin(a), -.97 - 3.41 * u];
    return (p, [Cos(a), Sin(a), 0], Mix(blue, indigo, u), Along([body, .. tail], 3.41 * u, [0, .35, 1, 1.7, 2.4, 3.2]));
}

Grid(42, 6, Whip);

// Pack glTF accessors with four-byte aligned buffer views.
int Data<T>(IReadOnlyList<T[]> items, string kind, char code = 'f', bool bounds = false) where T : struct
{
    while (binary.Count % 4 != 0)
        binary.Add(0);
    var start = binary.Count;
    foreach (var item in items)
        foreach (var value in item)
        {
            var number = Convert.ToDouble(value);
            switch (code)
            {
                case 'f':
                    var bytes = new byte[4];
                    BinaryPrimitives.WriteSingleLittleEndian(bytes, (float)number);
                    binary.AddRange(bytes);
                    break;
                case 'H':
                    binary.Add((byte)((int)number & 255));
                    binary.Add((byte)((int)number >> 8));
                    break;
                default:
                    binary.Add((byte)(int)number);
                    break;
            }
        }
    var info = new JsonObject
    {
        ["bufferView"] = views.Count, ["componentType"] = code switch { 'f' => 5126, 'H' => 5123, _ => 5121 },
        ["count"] = items.Count, ["type"] = kind,
    };
    if (bounds)
    {
        // Python's min and max keep the first of equal values, so 0.0 and -0.0 stay as they came.
        var width = items[0].Length;
        var low = new double[width];
        var high = new double[width];
        for (var c = 0; c < width; c++)
        {
            low[c] = high[c] = Convert.ToDouble(items[0][c]);
            foreach (var item in items)
            {
                var value = Convert.ToDouble(item[c]);
                if (value < low[c]) low[c] = value;
                if (value > high[c]) high[c] = value;
            }
        }
        info["min"] = new JsonArray([.. low.Select(v => (JsonNode)v)]);
        info["max"] = new JsonArray([.. high.Select(v => (JsonNode)v)]);
    }
    views.Add(new JsonObject { ["buffer"] = 0, ["byteOffset"] = start, ["byteLength"] = binary.Count - start });
    accessors.Add(info);
    return accessors.Count - 1;
}

var attributes = new JsonObject
{
    ["POSITION"] = Data(positions, "VEC3", bounds: true),
    ["NORMAL"] = Data(normals, "VEC3"),
    ["COLOR_0"] = Data(colors, "VEC3"),
    ["JOINTS_0"] = Data(joints, "VEC4", 'B'),
    ["WEIGHTS_0"] = Data(weights, "VEC4"),
};
var primitive = new JsonObject { ["attributes"] = attributes, ["indices"] = Data(indices.Select(i => new[] { i }).ToList(), "SCALAR", 'H') };
var bind = Data(pivots.Select(p => new double[] { 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, p[0].Negated, p[1].Negated, p[2].Negated, 1 }).ToList(), "MAT4");

var times = Data(Enumerable.Range(0, 33).Select(i => new[] { i / 8.0 }).ToList(), "SCALAR", bounds: true);
foreach (var (name, effort) in new[] { ("glide", .23), ("stroke", 1.0) })
{
    var samplers = new JsonArray();
    var channels = new JsonArray();
    void Rotate(int joint, Func<double, (double, double)> angles)
    {
        var values = new List<double[]>();
        for (var i = 0; i < 33; i++)
        {
            var (first, second) = angles(i / 32.0 * Tau);
            double a = first * (PI / 180) * .5, b = second * (PI / 180) * .5;
            values.Add([Sin(a) * Cos(b), -Sin(a) * Sin(b), Cos(a) * Sin(b), Cos(a) * Cos(b)]);
        }
        channels.Add(new JsonObject { ["sampler"] = samplers.Count, ["target"] = new JsonObject { ["node"] = joint, ["path"] = "rotation" } });
        samplers.Add(new JsonObject { ["input"] = times, ["output"] = Data(values, "VEC4"), ["interpolation"] = "LINEAR" });
    }
    foreach (var side in new[] { -1, 1 })
    {
        // The wave travels from the shoulder through the outer wing.
        foreach (var (i, joint) in wings[side][1..].Index())
            Rotate(joint, a => (3 * effort * Sin(a + .64 * i), side * (2 + effort * new[] { 12, 21, 29 }[i] * Cos(a + .38 - .53 * i))));
        Rotate(horns[side], a => (6 * Sin(a + .74), side * 6 * effort * Cos(a)));
    }
    foreach (var (i, joint) in tail.Index())
        Rotate(joint, a => (4 * Sin(a - .71 * i), 0));
    animations.Add(new JsonObject { ["name"] = name, ["channels"] = channels, ["samplers"] = samplers });
}

nodes.Add(new JsonObject { ["name"] = "Reef manta", ["skin"] = 0, ["mesh"] = 0 });
var scene = new JsonObject
{
    ["asset"] = new JsonObject { ["version"] = "2.0", ["generator"] = "Mantis Pelagic" }, ["scene"] = 0,
    ["scenes"] = new JsonArray(new JsonObject { ["nodes"] = new JsonArray(0, nodes.Count - 1) }),
    ["nodes"] = new JsonArray([.. nodes]), ["meshes"] = new JsonArray(new JsonObject { ["primitives"] = new JsonArray(primitive) }),
    ["skins"] = new JsonArray(new JsonObject
    {
        ["inverseBindMatrices"] = bind, ["skeleton"] = 0, ["joints"] = new JsonArray([.. Enumerable.Range(0, pivots.Count).Select(i => (JsonNode)i)]),
    }),
    ["animations"] = animations, ["buffers"] = new JsonArray(new JsonObject { ["byteLength"] = binary.Count }),
    ["bufferViews"] = views, ["accessors"] = accessors,
};

byte[] Chunk(string tag, byte[] data, byte pad)
{
    var padded = data.Concat(Enumerable.Repeat(pad, (4 - data.Length % 4) % 4)).ToArray();
    var header = new byte[8];
    BinaryPrimitives.WriteInt32LittleEndian(header, padded.Length);
    Encoding.ASCII.GetBytes(tag, header.AsSpan(4));
    return [.. header, .. padded];
}

byte[] content = [.. Chunk("JSON", Encoding.UTF8.GetBytes(PyJson.Compact(scene)), (byte)' '), .. Chunk("BIN\0", [.. binary], 0)];
var start = new byte[12];
Encoding.ASCII.GetBytes("glTF", start);
BinaryPrimitives.WriteInt32LittleEndian(start.AsSpan(4), 2);
BinaryPrimitives.WriteInt32LittleEndian(start.AsSpan(8), 12 + content.Length);
var output = Path.Combine(Path.GetDirectoryName(Here())!, "..", "Assets", "manta.glb");
File.WriteAllBytes(output, [.. start, .. content]);
Console.WriteLine($"{positions.Count} vertices, {indices.Count / 3} triangles, {pivots.Count} bones, {content.Length + 12} bytes");

static string Here([CallerFilePath] string path = "") => path;

static double[] Sub(double[] a, double[] b) => [.. a.Zip(b, (x, y) => x - y)];

static double[] Cross(double[] a, double[] b) =>
    [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];

static double[] Unit(double[] v)
{
    var length = Sqrt(0 + v[0] * v[0] + v[1] * v[1] + v[2] * v[2]);
    return [.. v.Select(a => a / length)];
}

static double[] Mix(double[] a, double[] b, double t) => [.. a.Zip(b, (x, y) => x + (y - x) * t)];

static double Smooth(double t)
{
    t = Max(0, Min(1, t));
    return t * t * (3 - 2 * t);
}

static double Linear(double c)
{
    c /= 255;
    return c < .04045 ? c / 12.92 : Pow((c + .055) / 1.055, 2.4);
}

/// <summary>A number as the Python generator held it: an int serializes without a fraction.</summary>
readonly record struct N(double V, bool IsInt)
{
    public static implicit operator N(int value) => new(value, true);
    public static implicit operator N(double value) => new(value, false);
    public static N operator -(N a, N b) => new(a.V - b.V, a.IsInt && b.IsInt);
    // Python negates an int 0 to 0, which packs as +0.0 rather than -0.0.
    public double Negated => IsInt ? -(long)V : -V;
    public JsonNode Json() => IsInt ? JsonValue.Create((long)V) : JsonValue.Create(V);
}
