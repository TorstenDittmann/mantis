// Generate explicit Sculta loft profiles for the knight (pilgrim) and the forest (wild). Coordinates in metres, facing +Y.
// Usage, from samples/FirstLight: dotnet run Art/forge.cs
//
// Writes Art/pilgrim.sculta and Art/wild.sculta, then compiles each to a GLB with Sculta. Set SCULTA to the
// compiler command (default: bunx sculta-3d@0.4.7). Numbers are written exactly as the earlier Python
// generator wrote them, including the seeded random jitter, so unchanged shapes keep their bytes.
#:project ../../../tools/Support/Mantis.Tools.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using Mantis.Tools;
using static System.Math;

const double tau = Math.Tau;
var random = new PyRandom(428);
var lines = new List<string>();

string Num(N n) => n.IsInt ? ((long)n.V).ToString(CultureInfo.InvariantCulture)
    : PyJson.Float(double.Parse(n.V.ToString("F6", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture));
string Vec(params N[] a) => "(" + string.Join(",", a.Select(Num)) + ")";
void Part(string name, string expr) => lines.Add(name + " = " + expr + " | smooth(48) | pivot(\"origin\")");
void Loft(string name, N[][] rows, int n = 40, double flute = 0, double facets = 12)
{
    var rings = new List<string>();
    foreach (var row in rows)
    {
        double w = row[1], d = row[2];
        double x = row.Length > 3 ? row[3] : 0, y = row.Length > 3 ? row[4] : 0;
        string Pt(double t)
        {
            var f = 1 + flute * Cos(t * facets);
            return Vec(x + w * Cos(t) * f, y + d * Sin(t) * f);
        }
        rings.Add("(" + Num(row[0]) + ",[" + string.Join(",", Enumerable.Range(0, n).Select(i => Pt(tau * i / n))) + "])");
    }
    Part(name, "loft([" + string.Join(",\n", rings) + "],exact=true)");
}
void Ball(string name, N x, N y, N z, N a, N b, N c) =>
    Part(name, "sphere(1,segs=32,rings=18) | scale" + Vec(a, b, c) + " | move" + Vec(x, y, z));
void Cord(string name, IEnumerable<N[]> pts, N r) =>
    Part(name, "tube([" + string.Join(",", pts.Select(p => Vec(p))) + "],r=" + Num(r) + ")");
string Join(IEnumerable<string> items) => string.Join(",", items);
IEnumerable<int> Range(int start, int end) => Enumerable.Range(start, end - start);
void Save(string name)
{
    var path = "Art/" + name + ".sculta";
    File.WriteAllText(path, string.Join("\n", lines) + "\n");
    lines.Clear();
    var command = (Environment.GetEnvironmentVariable("SCULTA") ?? "bunx sculta-3d@0.4.7").Split(' ', StringSplitOptions.RemoveEmptyEntries);
    var start = new ProcessStartInfo(command[0], [.. command[1..], "eval", path, "--scene", "--strict", "--out", "Art/" + name + ".glb"]);
    using var process = Process.Start(start)!;
    process.WaitForExit();
    if (process.ExitCode != 0)
        throw new InvalidOperationException($"Sculta exited with {process.ExitCode} for {path}");
}
static N[] R(params N[] values) => values;

// Sallet, bevor and brass-edged, fluted field harness
Loft("skull", [R(1.57, .085, .10), R(1.72, .115, .137), R(1.78, .11, .12), R(1.84, .04, .05)]);
// Raised visor, swept cheek plates and a pair of chased feather fans
Loft("helm", [R(1.685, .13, .154, 0, -.028), R(1.719, .138, .179, 0, -.018), R(1.727, .14, .186, 0, -.019), R(1.733, .136, .177, 0, -.015), R(1.76, .131, .149), R(1.793, .121, .137), R(1.825, .104, .121), R(1.85, .073, .095), R(1.864, .042, .067), R(1.871, .012, .027)], 112, .006);
Loft("goldbrow", [R(1.713, .139, .183, 0, -.016), R(1.719, .143, .187, 0, -.016), R(1.724, .144, .19, 0, -.016), R(1.729, .139, .186, 0, -.016)], 96);
Loft("mask", [R(1.534, .061, .061, 0, .06), R(1.55, .082, .086, 0, .059), R(1.603, .113, .132, 0, .044), R(1.657, .129, .179, 0, .032), R(1.671, .132, .184, 0, .029), R(1.685, .135, .174, 0, .018), R(1.69, .135, .166, 0, .013)], 96, .009);
Loft("goldbeak", [R(1.662, .132, .184, 0, .029), R(1.666, .134, .187, 0, .029), R(1.67, .133, .185, 0, .029)], 96, .009);
Cord("goldkeel", [R(0, .123, 1.535), R(0, .177, 1.604), R(0, .218, 1.667), R(0, .169, 1.73), R(0, .129, 1.818), R(0, .084, 1.859), R(0, .033, 1.877), R(0, -.066, 1.866), R(0, -.161, 1.754)], .006);
foreach (var s in new[] { -1, 1 })
{
    var k = s < 0 ? "L" : "R";
    for (var j = 0; j < 7; j++)
    {
        var height = .264 - j * .026;
        (double, double, double) Feather(double u) =>
            (s * (.13 + .039 * u + .012 * Sin(u * 3) + j * .003), -.007 - .014 * j - (.19 + j * .012) * Pow(u, 1.62), 1.671 + height * u);
        var rows = new List<N[]>();
        for (var l = 0; l < 16; l++)
        {
            var u = l / 15.0;
            var (x, y, z) = Feather(u);
            rows.Add(R(z, .0011 + .009 * Pow(Sin(u * 3.14159), .59), .002 + .036 * Pow(Sin(u * 3.14159), .6), x, y));
        }
        Loft("goldwing" + k + j, [.. rows], 16, .07, 4);
        Cord("helmquill" + k + j, Range(2, 13).Select(l => R(Feather(l / 13.0).Item1 + s * .009, Feather(l / 13.0).Item2, Feather(l / 13.0).Item3)), .002);
        for (var g = 0; g < 4; g++)
        {
            var u = .43 + g * .1;
            var (x, y, z) = Feather(u);
            Cord("helmbarb" + k + j + "n" + g, [R(x + .009 * s, y, z), R(x + .012 * s, y - .045, z + .012)], .0011);
        }
    }
    foreach (var (j, (r, dx, tag)) in new[] { (.047, .141, "gold"), (.039, .148, "helm"), (.031, .153, "gold"), (.022, .16, "ruby") }.Index())
        Ball(tag + "pin" + k + j, dx * s, -.009, 1.69, .009, r, r);
    for (var j = 0; j < 12; j++)
    {
        var a = tau * j / 12;
        Ball("goldpinseed" + k + j, .156 * s, -.009 + .035 * Sin(a), 1.69 + .035 * Cos(a), .004, .004, .004);
    }
    for (var j = 0; j < 8; j++)
    {
        var a = .256 + j * .127;
        Cord("slit" + k + j, [R(s * .113 * Sin(a), .134 * Cos(a) + .045, 1.605 + j * .002), R(s * .131 * Sin(a), .181 * Cos(a) + .033, 1.653)], .0034);
    }
    for (var j = 0; j < 3; j++)
    {
        var a = .4 + j * .53;
        N[][] flute = [R(1.73, .14, .185, -.019), R(1.76, .133, .151, 0), R(1.793, .123, .139, 0), R(1.825, .106, .123, 0), R(1.85, .074, .097, 0), R(1.864, .044, .069, 0), R(1.872, .013, .029, 0)];
        Cord("goldwflute" + k + j, flute.Select(p => R(s * p[1] * Sin(a), p[3] + p[2] * Cos(a), p[0])), .0023);
    }
}
// Recessed sight band and rolled upper and lower lips follow the visor curve.
foreach (var (z, w, d, y, r, material) in new[] { (1.699, .134, .174, .008, .012, "slit"), (1.688, .136, .17, .016, .003, "helm"), (1.709, .138, .179, .001, .002, "goldw") })
    Cord(material + "sight", Range(-25, 26).Select(t => R(w * Sin(t / 20.0), d * Cos(t / 20.0) + y, z + .004 * Cos(t / 12.0))), r);
for (var j = 0; j < 15; j++)
{
    var a = (j - 7) * .193;
    Ball("goldbrowstud" + j, .139 * Sin(a), .184 * Cos(a) - .014, 1.72, .0036, .0042, .0038);
}
Loft("mailneck", [R(1.38, .11, .105), R(1.66, .093, .093)]);
Loft("cuirass", [R(1.102, .165, .131), R(1.122, .168, .134), R(1.18, .194, .146), R(1.30, .244, .193), R(1.36, .236, .186), R(1.45, .188, .132), R(1.5, .123, .108)], 96, .024, 20);
// Short floating waist lames clear the hips even at full stride.
Loft("mailwaist", [R(.819, .184, .12), R(.986, .176, .135), R(1.137, .156, .116)]);
for (var j = 0; j < 2; j++)
{
    var z = 1.065 - j * .056;
    var w = .186 + .013 * j;
    Loft("fauld" + j, [R(z - .049, w + .015, .16 + .009 * j), R(z - .04, w + .016, .166 + .009 * j), R(z, w, .143 + .009 * j)], 64, .016);
    Loft("goldrim" + j, [R(z - .05, w + .016, .161 + .009 * j), R(z - .045, w + .018, .166 + .009 * j)], 64, .016);
}
// Rolled breastplate border, chevrons and chased brass belt hardware.
foreach (var side in new[] { -1, 1 })
    for (var j = 0; j < 3; j++)
        Cord("goldchevron" + (side + 1) + "n" + j, [R(side * .006, .189, 1.286 - j * .022), R(side * .049, .19, 1.311 - j * .021), R(side * .102, .175, 1.343 - j * .021), R(side * .156, .141, 1.368 - j * .021)], .0026);
Cord("goldstudbuckle", [R(-.038, .17, .998), R(-.038, .17, 1.036), R(.038, .17, 1.036), R(.038, .17, .998), R(-.024, .17, .998)], .005);
Loft("leatherbelt", [R(.98, .205, .167), R(1.05, .196, .156)]);
for (var j = 0; j < 15; j++)
{
    var a = j * tau / 15;
    Ball("goldstud" + j, .201 * Sin(a), .163 * Cos(a), 1.015, .009, .009, .009);
}
// Folded wool mantle. The deep rear hem encloses the cape seam.
for (var j = 0; j < 5; j++)
{
    var rings = new List<string>();
    for (var i = 0; i < 11; i++)
    {
        var u = i / 10.0;
        var z = 1.35 + j * .035 + u * .083;
        string Fold(double a)
        {
            var wave = .012 * Sin(a * 3 + u * 1.4 - j * .49) + .004 * Cos(a * 9 + j) + .003 * Sin(a * 17 + u * 2);
            var bulge = .035 * Pow(Sin(u * PI), .66);
            var w = .195 - j * .018 + bulge;
            var front = .147 - j * .014 + bulge;
            var back = .192 + (j is 2 or 3 ? .043 : 0) + bulge;
            var d = Sin(a) > 0 ? front : back;
            return Vec(Cos(a) * (w + wave), Sin(a) * (d + wave));
        }
        rings.Add("(" + Num(z) + ",[" + Join(Range(0, 96).Select(l => Fold(tau * l / 96))) + "])");
    }
    Part("redcowl" + j, "loft([" + Join(rings) + "],exact=true)");
}
foreach (var s in new[] { -1, 1 })
{
    var k = s < 0 ? "L" : "R";
    Cord("goldvine" + k, [R(s * .024, .15, 1.14), R(s * .07, .185, 1.31), R(s * .174, .119, 1.39)], .006);
    Ball("goldclasp" + k, s * .162, .139, 1.417, .039, .019, .039);
    Ball("ruby" + k, s * .162, .156, 1.417, .025, .011, .025);
    // Padded arming doublet and flexible gussets bridge the articulated seams.
    // Continuously taper from the trapezius to the rear armhole under the steel.
    N[][] shoulder = [
        R(1.21, .027, .054, .206, .004), R(1.244, .049, .071, .213, 0),
        R(1.283, .064, .095, .218, 0), R(1.35, .078, .114, .222, -.004),
        R(1.408, .08, .108, .213, -.006), R(1.438, .071, .087, .193, -.009),
        R(1.463, .054, .071, .168, -.014), R(1.478, .038, .058, .138, -.014)];
    Loft("mailshoulder" + k, [.. shoulder.Select(p => R(p[0], p[1], p[2], s * p[3], p[4]))], 56, .016, 14);
    // Cloth yoke bridges the shoulder seam, with a diagonal fold over the clavicle.
    for (var j = 0; j < 3; j++)
    {
        var rings = new List<string>();
        for (var l = 0; l < 13; l++)
        {
            var u = l / 12.0;
            var z = 1.376 + .019 * j + .087 * u;
            string Drape(double a)
            {
                var reach = .084 + .033 * Sin(PI * u) - .012 * j;
                var x = .189 - .055 * u - .01 * j + reach * Cos(a);
                var d = (.115 + .026 * Sin(PI * u) - .006 * j) * (1 + .037 * Sin(5 * a + u * 4 + j));
                return Vec(s * x, d * Sin(a) - .01);
            }
            var ring = Range(0, 64).Select(m => Drape(tau * m / 64)).ToList();
            if (s < 0)
                ring.Reverse();
            rings.Add("(" + Num(z) + ",[" + Join(ring) + "])");
        }
        Part("redcowlbridge" + k + j, "loft([" + Join(rings) + "],exact=true)");
    }
    var x = s * .286;
    Loft("arm" + k + "mailpad", [R(1.113, .064, .067, x, 0), R(1.307, .091, .109, x, 0), R(1.425, .108, .145, x, 0), R(1.497, .086, .099, x, 0)], 36);
    Ball("wrist" + k + "strapjoint", x, 0, 1.018, .078, .074, .116);
    Ball("arm" + k + "mail", x, 0, 1.235, .093, .101, .226);
    // Sliding articulated lames under one large fluted spaulder
    for (var j = 0; j < 3; j++)
    {
        var z = 1.232 + j * .051;
        var t = .106 + j * .015;
        Loft("arm" + k + "shell" + j, [R(z, t, t * 1.18, x, 0), R(z + .013, t * 1.035, t * 1.20, x, 0), R(z + .033, t * .97, t * 1.14, x, 0), R(z + .043, t * .93, t * 1.09, x, 0)], 72, .017, 12);
        Loft("arm" + k + "gold" + j, [R(z - .002, t * 1.014, t * 1.19, x, 0), R(z + .006, t * 1.035, t * 1.21, x, 0)], 72, .017, 12);
        for (var h = 0; h < 9; h++)
        {
            var a = (h - 4) * .36;
            Ball("arm" + k + "goldboss" + j + "p" + h, x + s * t * 1.026 * Cos(a), t * 1.2 * Sin(a), z + .014, .004, .004, .004);
        }
    }
    N[][] mantle = [R(1.385, .151, .176), R(1.398, .16, .188), R(1.43, .159, .187), R(1.463, .151, .18), R(1.49, .137, .168), R(1.525, .109, .142), R(1.548, .077, .099), R(1.562, .044, .062), R(1.569, .014, .032)];
    Loft("arm" + k + "mantle", [.. mantle.Select(p => R(p[0], p[1], p[2], x, 0))], 112, .022, 16);
    for (var j = 0; j < 3; j++)
    {
        var z = 1.387 + j * .009;
        var w = new[] { .155, .161, .164 }[j];
        Loft("arm" + k + "goldrail" + j, [R(z, w, w * 1.18, x, 0), R(z + .004, w + .001, w * 1.18 + .001, x, 0)], 96, .018, 16);
    }
    for (var j = 0; j < 9; j++)
    {
        var a = (j - 4) * PI / 8;
        Cord("arm" + k + "goldrib" + j, mantle[1..].Select(p => R(x + s * p[1] * 1.024 * Cos(a), 1.024 * p[2] * Sin(a), p[0])), .0027);
    }
    // Enamel solar badges, rays and granulation
    foreach (var (j, (r, dx, tag)) in new[] { (.064, .152, "gold"), (.056, .161, "black"), (.037, .169, "gold"), (.024, .177, "ruby") }.Index())
        Ball("arm" + k + tag + "sun" + j, x + s * dx, 0, 1.458, .013, r, r);
    for (var j = 0; j < 16; j++)
    {
        var a = tau * j / 16;
        Cord("arm" + k + "goldray" + j, [R(x + s * .175, .03 * Sin(a), 1.458 + .03 * Cos(a)), R(x + s * .17, .054 * Sin(a + .14), 1.458 + .054 * Cos(a + .14))], .002);
        Ball("arm" + k + "goldpearl" + j, x + s * .163, .06 * Sin(a), 1.458 + .06 * Cos(a), .003, .003, .003);
    }
    for (var j = 0; j < 2; j++)
    {
        var z = 1.151 + .042 * j;
        Loft("arm" + k + "strap" + j, [R(z, .094, .102, x, 0), R(z + .022, .099, .105, x, 0)], 40);
        Ball("arm" + k + "goldbuckle" + j, x + s * .098, 0, z + .014, .007, .023, .012);
    }
    Ball("wrist" + k + "elbow", x, 0, 1.084, .093, .087, .069);
    Loft("wrist" + k + "bracer", [R(.786, .068, .066, x, 0), R(.93, .08, .083, x, 0), R(1.008, .084, .082, x, 0)], 48, .045);
    for (var j = 0; j < 2; j++)
    {
        var z = .949 + .047 * j;
        Loft("wrist" + k + "goldrail" + j, [R(z, .086, .085, x, 0), R(z + .006, .087, .086, x, 0)], 48, .031);
    }
    for (var j = 0; j < 4; j++)
    {
        var z = .786 + j * .026;
        Loft("wrist" + k + "goldring" + j, [R(z, .076, .071, x, 0), R(z + .01, .077, .074, x, 0)]);
    }
    Ball("wrist" + k + "mail", x, .012, .725, .06, .073, .085);
    for (var j = 0; j < 4; j++)
        Ball("wrist" + k + "finger" + j, x + s * .036, .059 - .034 * j, .69, .031, .019, .047);
    // Chased couter, knuckle scales and a hinged thumb.
    foreach (var (j, (dx, r, tag)) in new[] { (.081, .069, "guard"), (.093, .055, "goldedge"), (.098, .049, "boss"), (.106, .019, "goldstud") }.Index())
        Ball("wrist" + k + tag + j, x + s * dx, 0, 1.083, .016, r, .94 * r);
    for (var j = 0; j < 8; j++)
    {
        var a = tau * j / 8;
        Cord("wrist" + k + "goldpetal" + j, [R(x + s * .113, .013 * Cos(a), 1.083 + .013 * Sin(a)), R(x + s * .105, .051 * Cos(a + .16), 1.083 + .051 * Sin(a + .16))], .0025);
    }
    for (var j = 0; j < 3; j++)
    {
        var z = .706 + .022 * j;
        Loft("wrist" + k + "fingerplate" + j, [R(z, .041, .069, x + .026 * s, .01), R(z + .007, .044, .074, x + .026 * s, .01), R(z + .016, .039, .07, x + .026 * s, .01)], 32, .022, 6);
    }
    for (var j = 0; j < 4; j++)
    {
        var y = .059 - .034 * j;
        for (var i = 0; i < 2; i++)
        {
            var z = .676 + i * .018;
            Loft("wrist" + k + "fingerjoint" + j + "n" + i, [R(z, .017, .014, x + .055 * s, y), R(z + .004, .02, .016, x + .055 * s, y), R(z + .015, .019, .015, x + .055 * s, y)], 20);
        }
        Ball("wrist" + k + "fingergoldpin" + j, x + .072 * s, y, .702, .0034, .0034, .0034);
    }
    Ball("wrist" + k + "fingerthumb", x - .035 * s, .065, .709, .028, .042, .051);
    for (var j = 0; j < 3; j++)
    {
        var a = (j - 1) * .64;
        N[][] chase = [R(.854, .073, .074), R(.93, .083, .086), R(1.004, .088, .086)];
        Cord("wrist" + k + "goldchase" + j, chase.Select(p => R(x + s * p[1] * Cos(a), p[2] * Sin(a), p[0])), .0017);
    }
    x = s * .118;
    // Independent flared tassets, cuisses and poleyn over flexible mail.
    Loft("hip" + k + "mail", [R(.466, .073, .067, x, 0), R(.69, .091, .088, x, 0), R(.923, .097, .091, x, 0)]);
    Loft("hip" + k + "thigh", [R(.599, .081, .082, x, 0), R(.639, .089, .091, x, 0), R(.733, .095, .097, x, 0)], 48, .021);
    for (var j = 0; j < 2; j++)
    {
        var z = .741 + j * .051;
        var w = .108 - j * .003;
        Loft("hip" + k + "tasset" + j, [R(z, w, .127, x, .011), R(z + .012, w, .125, x, .011), R(z + .043, w - .007, .108, x, .003)], 64, .014);
        Loft("hip" + k + "goldwelt" + j, [R(z, w + .001, .129, x, .011), R(z + .005, w + .002, .128, x, .011)], 64, .014);
    }
    Ball("knee" + k + "mail", x, 0, .485, .081, .086, .149);
    // A ridged poleyn cups the front of the joint. The rear stays open.
    N[][] cop = [R(.416, .058, .032, .045), R(.428, .075, .043, .043), R(.451, .084, .06, .048), R(.483, .089, .072, .055), R(.495, .091, .075, .054), R(.512, .088, .062, .051), R(.552, .079, .039, .043), R(.566, .066, .03, .038)];
    Loft("knee" + k + "cop", [.. cop.Select(p => R(p[0], p[1], p[2], x, p[3]))], 48, .009, 8);
    Cord("knee" + k + "copgoldridge", cop.Select(p => R(x, p[3] + p[2] + .001, p[0])), .0028);
    foreach (var (i, p) in new[] { cop[1], cop[^2] }.Index())
        Cord("knee" + k + "copgoldedge" + i, Range(-10, 11).Select(a => R(x + p[1] * Sin(a * .16), p[3] + p[2] * Cos(a * .16), p[0])), .0028);
    Ball("knee" + k + "copgoldpin", x + .086 * s, .036, .492, .008, .016, .016);
    // Greave with a shaped calf, a narrow ankle, raised keel and rolled edges.
    N[][] calf = [R(.196, .058, .059, -.006), R(.202, .059, .062, -.004), R(.211, .058, .064, -.003), R(.222, .057, .067, -.002), R(.265, .063, .076, -.009), R(.309, .074, .09, -.013), R(.348, .078, .095, -.012), R(.377, .074, .083, -.007), R(.392, .072, .081, -.004)];
    var prefix = "knee" + k;
    Loft(prefix + "shin", [.. calf.Select(p => R(p[0], p[1], p[2], x, p[3]))], 64, .009, 8);
    foreach (var (j, p) in new[] { calf[1], calf[^2] }.Index())
    {
        (double B, double R)[] steps = [(-.005, .001), (-.002, .003), (.002, .003), (.004, .001)];
        Loft(prefix + "goldgreave" + j, [.. steps.Select(e => R(p[0] + e.B, p[1] + e.R, p[2] + e.R, x, p[3]))], 48);
    }
    foreach (var j in new[] { -1, 1 })
        Cord(prefix + "goldflute" + (j + 1), calf[1..^1].Select(p => R(x + j * p[1] * .29, p[3] + p[2] * .98, p[0])), .0019);
    foreach (var i in new[] { 3, 5, 7 })
    {
        var p = calf[i];
        Ball(prefix + "goldrivet" + i, x + s * p[1], p[3], p[0], .0038, .005, .005);
    }
    // The boot is lofted along the foot, using an asymmetric last. All rows are
    // (fore/aft station, half breadth, underside, crown, signed lateral shift).
    void Last(string name, N[][] stations, double power = .71)
    {
        var rr = new List<string>();
        foreach (var station in stations)
        {
            double w = station[1], b = station[2], h = station[3], shift = station[4];
            string Section(double a)
            {
                var dx = CopySign(Pow(Abs(Cos(a)), power), Cos(a));
                var dz = CopySign(Pow(Abs(Sin(a)), power), Sin(a));
                return Vec(x + s * shift + w * dx * (1 + .058 * dz), -(b + h) * .5 + (h - b) * .5 * dz);
            }
            rr.Add("(" + Num(station[0]) + ",[" + Join(Range(0, 40).Select(i => Section(tau * i / 40))) + "])");
        }
        Part(prefix + name, "loft([" + Join(rr) + "],exact=true) | rot(-90,0,0)");
    }
    N[][] sole = [R(-.092, .021, .017, .036, 0), R(-.088, .039, .015, .037, 0), R(-.074, .052, .015, .037, 0), R(-.048, .058, .015, .038, 0), R(-.012, .057, .015, .039, .001), R(.003, .054, .018, .042, .002), R(.027, .052, .021, .041, .003), R(.049, .054, .014, .035, .004), R(.074, .062, .005, .028, .004), R(.094, .067, .001, .024, .003), R(.121, .071, 0, .024, .002), R(.147, .071, 0, .024, 0), R(.173, .068, .002, .026, -.002), R(.192, .063, .006, .029, -.004), R(.209, .053, .012, .033, -.006), R(.221, .038, .018, .037, -.008), R(.227, .017, .024, .038, -.009)];
    Last("toesole", sole, .37);
    Last("toeheel", [R(-.089, .025, .005, .02, 0), R(-.083, .044, 0, .022, 0), R(-.068, .053, 0, .022, 0), R(-.032, .055, 0, .022, 0), R(-.013, .054, 0, .022, 0), R(-.006, .05, .002, .023, 0)], .33);
    Last("toewelt", [.. sole.Select(p => R(p[0], p[1] + .001, p[3] - .006, p[3] + .002, p[4]))], .51);
    Last("leather", [R(-.087, .019, .034, .09, 0), R(-.08, .043, .032, .116, 0), R(-.06, .053, .033, .143, 0), R(-.03, .054, .032, .16, 0), R(-.006, .054, .034, .165, 0), R(.022, .051, .036, .158, .002), R(.047, .05, .031, .142, .004), R(.068, .056, .024, .123, .004), R(.092, .061, .02, .099, .003), R(.118, .065, .019, .078, .002), R(.15, .066, .02, .067, 0), R(.187, .055, .023, .064, -.004), R(.21, .045, .027, .053, -.006), R(.222, .018, .033, .043, -.009)], .76);
    N[][] boot = [R(.089, .05, .065, -.004), R(.124, .057, .073, -.003), R(.134, .059, .071, 0), R(.14, .055, .069, .002), R(.148, .058, .074, 0), R(.161, .055, .065, 0), R(.185, .059, .062, -.001), R(.191, .056, .064, 0), R(.213, .054, .058, 0)];
    Loft(prefix + "strapboot", [.. boot.Select(p => R(p[0], p[1], p[2], x, p[3]))], 48, .019, 6);
    // Waxed leather heel counter and instep strap with edge stitching.
    Last("toecounter", [R(-.092, .018, .038, .077, 0), R(-.084, .04, .037, .097, 0), R(-.066, .055, .036, .104, 0), R(-.041, .056, .037, .099, 0), R(-.016, .055, .038, .074, .001), R(-.005, .054, .041, .061, .001)], .67);
    Last("toestrap", [R(.041, .052, .036, .148, .004), R(.045, .054, .035, .149, .004), R(.062, .058, .031, .136, .004), R(.065, .057, .03, .133, .004)], .71);
    for (var j = 0; j < 2; j++)
    {
        var y = .043 + .019 * j;
        Cord(prefix + "toethread" + j, Range(0, 19).Select(i => PI * i / 18).Select(a =>
            R(x + .004 + (.054 + j * .004) * CopySign(Pow(Abs(Cos(a)), .71), Cos(a)), y, .092 - j * .008 + (.058 - j * .004) * Pow(Sin(a), .71))), .0012);
    }
    var bx = x + .004 + s * .056;
    Cord(prefix + "toegoldbuckle", [R(bx, .039, .077), R(bx, .039, .105), R(bx, .065, .105), R(bx, .065, .077), R(bx, .047, .077)], .0028);
    Cord(prefix + "toegoldtongue", [R(bx, .038, .09), R(bx + .003 * s, .065, .09)], .0017);
    // Boot quarter seam and paired rows of waxed saddle stitches.
    for (var j = 0; j < 2; j++)
    {
        var off = .006 * j;
        N[][] seam = [R(.043, -.081, .084), R(.055, -.065, .09), R(.056, -.043, .086), R(.057, -.023, .073), R(.056, -.007, .052), R(.055, .004, .043)];
        Cord(prefix + "toethreadheel" + j, seam.Select(p => R(x + s * p[0], p[1], p[2] - off)), .00115);
    }
    N[][] cuff = [R(.151, .058, .075, -.001), R(.155, .061, .075, 0), R(.169, .061, .07, 0), R(.173, .06, .068, 0)];
    Loft(prefix + "strapcuff", [.. cuff.Select(p => R(p[0], p[1], p[2], x, p[3]))], 48);
    Ball(prefix + "goldanklepin", x + s * .06, .004, .162, .0035, .006, .006);
    // Shallow overlapping sabaton lames. Each lip rolls back down toward the welt.
    foreach (var (j, (y, w, h, b, dx)) in new[] { (.074, .061, .124, .029, .004), (.097, .066, .103, .025, .003), (.12, .068, .088, .024, .002) }.Index())
    {
        Last("toe" + j, [R(y, w, b + .003, h - .003, dx), R(y + .003, w + .002, b, h + .002, dx), R(y + .008, w + .002, b, h, dx), R(y + .022, w + .003, b, h - .014, dx), R(y + .026, w + .002, b, h - .018, dx)]);
        Ball(prefix + "toegoldstud" + j, x + dx + s * (w + .001), y + .011, b + .024, .004, .004, .004);
    }
    Last("toe3", [R(.142, .069, .025, .076, 0), R(.146, .071, .025, .078, 0), R(.163, .07, .025, .075, -.001), R(.19, .065, .028, .069, -.004), R(.21, .054, .032, .062, -.006), R(.223, .037, .036, .056, -.008), R(.228, .014, .038, .049, -.009)]);
    Cord(prefix + "toegoldrim", Range(0, 23).Select(i => PI * i / 22).Select(a =>
        R(x + .071 * CopySign(Pow(Abs(Cos(a)), .71), Cos(a)), .147, .052 + .027 * Pow(Sin(a), .71))), .0018);
}
// Long scabbard, chased crossguard, wire-wound grip
void Sword(string name, string shape) => Part(name, shape + " | rot(-48,0,0) | move(0.206,0.021,0.975)");
Sword("leathersheath", "cyl(0.03,0.715,segs=32) | scale(1,1.34,1) | move(0,0,-0.3575)");
// Chape is elliptical like the sheath, with a stepped ferrule and matching throat.
N[][] chape = [R(-.768, .008), R(-.762, .015), R(-.753, .015), R(-.727, .026), R(-.714, .032), R(-.701, .032), R(-.698, .034), R(-.694, .034), R(-.69, .031)];
Sword("goldshoe", "loft([" + Join(chape.Select(p => "(" + Num(p[0]) + ",[" + Join(Range(0, 40).Select(i =>
    Vec(p[1] * Cos(i * tau / 40), 1.34 * p[1] * Sin(i * tau / 40)))) + "])")) + "],exact=true)");
foreach (var (i, z) in new[] { -.683, -.161, -.143, -.037, -.024 }.Index())
    Sword("goldgripband" + i, "cyl(0.032,0.006,segs=36) | scale(1,1.34,1) | move" + Vec(0, 0, z));
foreach (var side in new[] { -1, 1 })
    Sword("goldgripinlay" + (side + 1), "tube([" + Join(Range(0, 39).Select(l => (l, a: side * (.31 + .22 * Sin(l * .5))))
        .Select(e => Vec(.0301 * Cos(e.a), .0403 * Sin(e.a), -.68 + e.l * .508 / 38))) + "],r=0.0014)");
Sword("leatherhandle", "cyl(0.022,0.236,segs=36) | move(0,0,0.143)");
Sword("goldguard", "tube([(0,-0.16,-0.04),(0,-0.11,0.012),(0,0,0.036),(0,0.11,0.012),(0,0.16,-0.04)],r=0.014)");
for (var j = 0; j < 13; j++)
    Sword("goldgrip" + j, "torus(0.022,0.002,segs=24) | move(0,0," + Num(.065 + .014 * j) + ")");
Sword("goldpommel", "sphere(0.042,segs=24) | scale(0.71,1,1) | move(0,0,0.282)");
Cord("leatherbaldric", [R(.14, .107, 1.032), R(.211, .075, 1.019), R(.282, .05, .963), R(.29, -.025, .932), R(.206, -.113, .996)], .019);
Save("pilgrim");

// Twisted and buttressed cedar, columnar basalt, curved broadleaf, twig
{
    var rings = new List<string>();
    for (var i = 0; i < 77; i++)
    {
        var z = Pow(i / 76.0, 1.35) * 18;
        string Pt(double a)
        {
            var r = (.89 - .044 * z + 1.07 * Exp(-z * 1.85) + .061 * Sin(1.4 * z + 3 * a) + .036 * Cos(4 * z - 7 * a))
                * (1 + (.112 + .21 * Exp(-z)) * Sin(a * 8 + z * .32) + .036 * Cos(a * 23 - z * .38) + .03 * Sin(a * 14 + z * .6));
            return Vec(r * (1 + .041 * Sin(a * 42 + z * 1.7)) * Cos(a) + .21 * Sin(z * .58), r * Sin(a) + .019 * z);
        }
        rings.Add("(" + Num(z) + ",[" + Join(Range(0, 144).Select(j => Pt(tau * j / 144))) + "])");
    }
    Part("cedar", "loft([" + Join(rings) + "],exact=true)");
}
Loft("bough", [R(0, .21, .21), R(.7, .19, .17, .06, 0), R(1.43, .141, .131, .19, .095), R(2.1, .127, .117, .1, .21), R(3, .081, .087, .3, .06), R(3.75, .043, .04, .43, .17), R(4.3, .007, .007, .74, .23)], 16, .08, 6);
Loft("root", [R(0, .34, .24), R(.36, .308, .20, .062, -.06), R(.81, .265, .19, .17, -.15), R(1.21, .21, .15, .15, -.218), R(1.76, .18, .14, .281, -.27), R(2.14, .12, .096, .478, -.34), R(2.6, .076, .08, .54, -.45), R(2.84, .058, .069, .64, -.46), R(3.4, .024, .017, .78, -.48)], 36, .093, 7);
// Cupped, recurved blade. Keep a low tessellation for the deeper canopy.
Loft("leaf", [R(0, .006, .003), R(.16, .083, .011, 0, -.009), R(.39, .165, .021, .003, -.026), R(.62, .161, .021, .008, -.04), R(.84, .09, .014, .014, -.027), R(1, .002, .001, .02, .008)], 5);
// Ribbed near leaves with a serrated margin and turned-down tip.
{
    var rings = new List<string>();
    for (var j = 0; j < 20; j++)
    {
        var u = j / 19.0;
        var w = .003 + .163 * Pow(Sin(PI * u), .82) * (1 + .072 * (j % 2 == 0 ? 1 : -1));
        var mid = .049 * Sin(u * 3.93);
        rings.Add("(" + Num(u) + ",[" + Join(Range(0, 10).Select(i => i * tau / 10).Select(a =>
            Vec(w * Cos(a) + .027 * u * u, mid + .24 * w * Abs(Cos(a)) + .004 * Sin(a) + .011 * Cos(a) * Sin(7 * u)))) + "])");
    }
    Part("sorrel", "loft([" + Join(rings) + "],exact=true)");
}
{
    var rings = new List<string>();
    for (var j = 0; j < 19; j++)
    {
        var z = j / 18.0;
        string Pt(double a)
        {
            var r = (1 - .42 * Pow(Abs(2 * z - 1), 5)) * (1 + .12 * Sin(4 * a + .7 * z) + .092 * Sin(7 * a + z) + .07 * random.Random() + .04 * Sin(35 * z + a));
            return Vec(r * Cos(a) + z * .22, r * Sin(a));
        }
        rings.Add("(" + Num(z) + ",[" + Join(Range(0, 32).Select(i => Pt(tau * i / 32))) + "])");
    }
    Part("crag", "loft([" + Join(rings) + "],exact=true)");
}
{
    var rows = new List<N[]> { R(0, .095, .095) };
    for (var i = 0; i < 10; i++)
    {
        var z = .92 + i * .48;
        var w = (1 - i * .087) * (.76 + .22 * random.Random());
        rows.AddRange([R(z, w, w * .95), R(z + .085, w * .91, w * .85), R(z + .455, w * .22, w * .2)]);
    }
    rows.Add(R(6.12, .008, .008));
    // Broken branch tiers. Small shifts in the axis keep their silhouettes asymmetric.
    var rings = new List<string>();
    foreach (var (j, p) in rows.Index())
    {
        if (j % 3 == 2)
            continue;
        double z = p[0], w = p[1], d = p[2];
        string Branch(double a)
        {
            var f = 1 + .33 * Sin(8 * a + z * 4.8) + .19 * Cos(4 * a + z * .67) + .18 * Sin(a * 11 - z);
            return Vec(f * w * Cos(a) + .115 * Sin(.81 * z), f * d * Sin(a) + .034 * z);
        }
        rings.Add("(" + Num(p[0]) + ",[" + Join(Range(0, 19).Select(i => Branch(tau * i / 19))) + "])");
    }
    Part("fir", "loft([" + Join(rings) + "],exact=true)");
}
// Open branch fans, swept upward at the tips. These break up the outer crowns.
Loft("frond", [R(0, .019, .021), R(.23, .084, .096, .009, -.043), R(.41, .149, .142, .019, -.079), R(.62, .171, .104, .039, -.097), R(.81, .094, .091, .071, -.094), R(1, .014, .007, .112, -.041)], 7, .28, 3);
Loft("shale", [R(0, .6, .56), R(.54, .96, .85), R(.78, 1, 1), R(.94, .65, .73), R(.993, .4, .52)], 9, .135, 4);
Loft("sapling", [R(0, 1.77, 1.5), R(.66, 1.11, 1.04), R(1.8, .85, .8), R(3.5, .73, .71, .13, .03), R(6, .61, .62, .24, .12), R(9, .53, .5, .15, -.27), R(16, .29, .26, .26, .16), R(19, .06, .05, .84, .61)], 29, .096, 7);
// Campanula with five scalloped lobes, a recessed throat and a curved stalk.
{
    var rings = new List<string>();
    foreach (var p in new N[][] { R(0, .009, 0, 0), R(.38, .008, .002, 0), R(.68, .007, .037, 0), R(.74, .014, .061, 0), R(.77, .041, .074, .07), R(.84, .061, .09, .09), R(.89, .067, .108, .14), R(.93, .09, .119, .24), R(.953, .106, .127, .32), R(.966, .112, .128, .44), R(.98, .096, .128, .58), R(.992, .073, .128, .74), R(1, .052, .128, .88) })
    {
        double z = p[0], w = p[1], c = p[2], pinch = p[3];
        string Lobe(double a)
        {
            var r = w * (1 - pinch * .5 * (1 + Cos(a * 5 + .12 * z)));
            return Vec(c + r * Cos(a), r * Sin(a));
        }
        rings.Add("(" + Num(p[0]) + ",[" + Join(Range(0, 40).Select(i => Lobe(i * tau / 40))) + "])");
    }
    Part("bell", "loft([" + Join(rings) + "],exact=true)");
}
// Layered, off-centre bracket fungus. Bark cuts into the narrow back.
{
    var rings = new List<string>();
    foreach (var p in new N[][] { R(0, .054, .07, 0), R(.081, .16, .12, .03), R(.14, .31, .26, .085), R(.159, .344, .281, .101), R(.173, .349, .28, .104), R(.189, .345, .276, .105), R(.202, .326, .251, .094), R(.232, .274, .2, .081), R(.256, .23, .164, .068), R(.273, .168, .108, .037), R(.282, .093, .06, .013) })
    {
        double z = p[0], w = p[1], d = p[2], c = p[3];
        string Edge(double a)
        {
            var r = 1 + .088 * Sin(3 * a + z) + .043 * Sin(9 * a + 3 * z) + .025 * Cos(19 * a - z);
            return Vec(w * r * Cos(a), d * r * Sin(a) - c);
        }
        rings.Add("(" + Num(p[0]) + ",[" + Join(Range(0, 48).Select(i => Edge(i * tau / 48))) + "])");
    }
    Part("shelf", "loft([" + Join(rings) + "],exact=true)");
}
Loft("rush", [R(0, .01, .004), R(.26, .033, .009, .003, .023), R(.59, .031, .008, .017, .098), R(.81, .024, .006, .063, .237), R(.98, .004, .003, .12, .46)], 6);
Loft("twig", [R(0, .038, .036), R(.32, .029, .028, .013, .038), R(.62, .027, .022, .031, .021), R(.85, .019, .019, .068, .08), R(1, .009, .011, .086, .07)], 7, .08, 4);
Loft("blade", [R(0, .023, .002), R(.36, .046, .004, .025, .033), R(.74, .023, .003, .033, .157), R(1, .001, .001, .037, .38)], 4);
Loft("vine", [R(0, .014, .013), R(.34, .016, .016, .04, 0), R(.71, .019, .017, -.016, .02), R(1.09, .013, .014, -.044, -.038), R(1.55, .025, .019, .041, .02), R(2, .026, .023, .008, 0)], 7);
// Two chipped rock profiles for the canyon shelves and talus.
foreach (var (name, n, levels) in new (string, int, N[])[] { ("ledge", 23, R(0, .09, .22, .29, .32, .45, .55, .67, .73, .75, .84, .95, 1)), ("rubble", 13, R(0, .21, .53, .76, .88, 1)) })
{
    var rings = new List<string>();
    foreach (var level in levels)
    {
        double z = level;
        string Corner(double a)
        {
            var r = (1 + .131 * Sin(5 * a + z * .86) + .067 * Sin(8 * a + z * 3) + .063 * random.Random()) * (1 - .26 * Pow(Abs(z * 2 - 1), 7) + .064 * Cos(z * 27));
            return Vec(r * CopySign(Pow(Abs(Cos(a)), .71), Cos(a)) + .17 * z, r * CopySign(Pow(Abs(Sin(a)), .69), Sin(a)) - .07 * z);
        }
        rings.Add("(" + Num(level) + ",[" + Join(Range(0, n).Select(i => Corner(tau * i / n))) + "])");
    }
    Part(name, "loft([" + Join(rings) + "],exact=true)");
}
Save("wild");

/// <summary>A number as the Python generator held it: an int prints without a fraction, a float as its repr.</summary>
readonly record struct N(double V, bool IsInt)
{
    public static implicit operator N(int value) => new(value, true);
    public static implicit operator N(double value) => new(value, false);
    public static implicit operator double(N value) => value.V;
}
