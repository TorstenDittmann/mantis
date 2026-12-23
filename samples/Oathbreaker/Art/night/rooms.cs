#!/usr/bin/env dotnet
// Paint what polished steel sees: one picture of everything around for the open night, the dawn and each room of the castle.
// Usage: dotnet run samples/Oathbreaker/Art/night/rooms.cs [-- --look DIR]
//   Writes skies/*.hdr beside this file. --look also writes a bright .ppm of each into DIR.
#:property PublishAot=false
#:include ../../Layout.cs
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;
using static System.MathF;
using static MantisProject.Layout;

const int Width = 512, Height = 256, Fine = 3;
string here = Path.GetDirectoryName(Here())!, folder = Path.Combine(here, "skies"); Directory.CreateDirectory(folder); int look = Array.IndexOf(args, "--look");
Vector3 candle = new(.62f, .285f, .095f), brazier = new(7.4f, 3.1f, .95f), torch = new(3.4f, 1.48f, .47f);

Save("night", Skies.Night); Save("dawn", Skies.Dawn);

// The great hall: crowns, trees and hills of candles, two rows of pillars, tall colored windows and the rose with the moon behind it.
var hall = new Room(new(-HallHalf, HallFloor, HallNorth), new(HallHalf, 21, HallSouth)) { Ambient = new(.018f, .020f, .029f), Stone = new(.29f, .28f, .28f) };
foreach (float z in PillarZ) foreach (int side in (int[])[-1, 1]) hall.Posts.Add((new(side * PillarX, z), .72f));
foreach (float z in (float[])[-52, -60, -68, -76, -84, -94]) foreach (int side in (int[])[-1, 1]) hall.Windows.Add(new(new(side * HallHalf, 11.5f, z), Vector3.UnitZ, 1.35f, 5, Seed(z, side), 1.25f));
foreach (int side in (int[])[-1, 1]) foreach (float z in (float[])[HallNorth, HallSouth]) hall.Windows.Add(new(new(side * 11.5f, 11.5f, z), Vector3.UnitX, 1.35f, 5, Seed(z, side * 3), 1.25f));
hall.Rose = (RoseWindow, 4.5f, 2.1f); hall.Boxes.Add((new(-6, HallFloor, HallNorth), new(6, DaisHeight, DaisSouth - 1)));
foreach (float z in (float[])[-60, -76]) for (int i = 0; i < 12; i++) hall.Lamps.Add((new(1.25f * Cos(i * Tau / 12), 9.6f, z + 1.25f * Sin(i * Tau / 12)), candle * 1.2f, .05f));
foreach (int side in (int[])[-1, 1])
{
    foreach (float z in (float[])[-57.35f, -73.35f, -86.65f]) for (int i = -3; i <= 3; i++) hall.Lamps.Add((new(side * 6.35f + side * i * .05f, 3.75f - .02f * i * i, z + i * .15f), candle, .05f));
    hall.Lamps.Add((new(side * 3.1f, 4.4f, -96.2f), brazier * .64f, .28f));
    foreach (var (x, y, z) in ((float, float, float)[])[(2.55f, 3, -92.55f), (4.75f, 2.7f, -91.55f), (3.4f, 3.1f, -93.4f), (5.4f, 2.8f, -94.3f), (14.6f, 2.8f, -60.6f), (14.6f, 2.8f, -75.2f)]) hall.Lamps.Add((new(side * x, y, z), candle * 3.4f, .16f));
}
Vector3 toRose = Vector3.Normalize(new(.10f, .36f, -.93f)); hall.Moon = (toRose, new(.47f, .56f, .78f)); Save("hall", hall.Around());
// The same hall when the sun has come in: the light lies on the floor and the pillars, and the candles no longer count.
hall.Moon = (ToDawn, new(5.4f, 3.7f, 2.2f)); hall.Rose = (RoseWindow, 4.5f, 6); hall.Ambient = new(.15f, .11f, .09f); hall.Windows = [.. hall.Windows.Select(w => w with { Bright = 2.4f })]; Save("hall_dawn", hall.Around());

// The chapel: colored windows over dark galleries, and candles at both ends.
var chapel = new Room(new(-ChapelHalf, 0, ChapelNorth), new(ChapelHalf, ChapelTall, ChapelSouth)) { Ambient = new(.013f, .015f, .023f), Stone = new(.27f, .26f, .27f) };
foreach (float z in (float[])[-15.5f, -22.5f, -29.5f, -36.5f]) foreach (int side in (int[])[-1, 1]) { chapel.Windows.Add(new(new(side * ChapelHalf, 11.7f, z), Vector3.UnitZ, .85f, 2.1f, Seed(z, side), side > 0 ? 2.4f : .9f)); chapel.Posts.Add((new(side * 6.9f, z + 3.5f), .34f)); }
foreach (int side in (int[])[-1, 1]) { chapel.Boxes.Add((new(side < 0 ? -ChapelHalf : ChapelHalf - GalleryDeep, Gallery - .5f, ChapelNorth), new(side < 0 ? GalleryDeep - ChapelHalf : ChapelHalf, Gallery + .9f, ChapelSouth))); for (int i = 0; i < 4; i++) chapel.Lamps.Add((new(side * (3.2f + .3f * i), 1.5f + .1f * (i % 2), ChapelNorth + 2), candle * 2.4f, .09f)); foreach (float z in (float[])[-18, -26, -34]) chapel.Lamps.Add((new(side * 5.8f, 1.2f, z), candle * 3, .14f)); }
Save("chapel", chapel.Around());

// The crypt: low, long and nearly black. Candles stand by the graves, and the night looks down the stairs.
var crypt = new Room(new(VaultWest, CryptFloor, CryptNorth), new(CryptEast, CryptCeiling, StairNorth)) { Ambient = new(.007f, .009f, .013f), Stone = new(.21f, .20f, .20f), Wet = .5f };
foreach (float x in (float[])[-5, 0, 5, 10, 15]) foreach (float z in (float[])[-31, -24.5f, -18, -12]) if (x > CryptWest || z < VaultSouth) crypt.Posts.Add((new(x, z), .42f));
foreach (var (x, z) in ((float, float)[])[(18.6f, -12), (18.6f, -21), (12.5f, -26), (7.5f, -15), (2.8f, -22), (-7.8f, -23), (-7.8f, -33), (7, -34.6f), (13, -34.6f)]) crypt.Lamps.Add((new(x, CryptFloor + 1, z), candle * 4, .15f));
crypt.Windows.Add(new(new(15.5f, -3.6f, StairNorth), Vector3.UnitX, 1.5f, 2.4f, -1, 1)); Save("crypt", crypt.Around());

// The passage through the gatehouse, open to the night at both ends.
var gate = new Room(new(-GateHalf, 0, GateNorth), new(GateHalf, GateTall, GateSouth)) { Ambient = new(.010f, .012f, .017f), Stone = new(.24f, .24f, .25f) };
gate.Windows.Add(new(new(0, GateTall / 2, GateSouth), Vector3.UnitX, GateHalf, GateTall / 2, -1, 1.2f)); gate.Windows.Add(new(new(0, GateTall / 2, GateNorth), Vector3.UnitX, GateHalf, GateTall / 2, -1, 1.5f));
foreach (int side in (int[])[-1, 1]) gate.Lamps.Add((new(side * 1.9f, 2.6f, 37), torch, .2f)); Save("gate", gate.Around());

void Save(string name, Func<Vector3, Vector3> light)
{
    var pixels = new Vector3[Width * Height];
    Parallel.For(0, Height, y =>
    {
        for (int x = 0; x < Width; x++)
        {
            Vector3 sum = default;
            for (int j = 0; j < Fine; j++) for (int i = 0; i < Fine; i++)
            {
                float turn = ((x + (i + .5f) / Fine) / Width - .5f) * Tau, up = (.5f - (y + (j + .5f) / Fine) / Height) * PI; sum += Vector3.Max(Vector3.Zero, light(new(Cos(turn) * Cos(up), Sin(up), Sin(turn) * Cos(up))));
            }
            pixels[y * Width + x] = sum / (Fine * Fine);
        }
    });
    using var file = File.Create(Path.Combine(folder, name + ".hdr")); file.Write(Encoding.ASCII.GetBytes($"#?RADIANCE\nFORMAT=32-bit_rle_rgbe\n\n-Y {Height} +X {Width}\n"));
    var line = new byte[4 * Width];
    for (int y = 0; y < Height; y++)
    {
        for (int x = 0; x < Width; x++)
        {
            var c = pixels[y * Width + x]; float most = Max(c.X, Max(c.Y, c.Z)); int power = most > 1e-32f ? (int)Floor(Log2(most)) + 1 : 0; float scale = most > 1e-32f ? ScaleB(256, -power) : 0;
            (line[x], line[Width + x], line[2 * Width + x], line[3 * Width + x]) = ((byte)Min(255, c.X * scale), (byte)Min(255, c.Y * scale), (byte)Min(255, c.Z * scale), most > 1e-32f ? (byte)(power + 128) : (byte)0);
        }
        file.Write([2, 2, Width >> 8, Width & 255]);
        for (int channel = 0; channel < 4; channel++) for (int at = 0, end; at < Width; at = end)
        {
            // A run of equal bytes, or bytes up to the next run.
            byte value = line[channel * Width + at]; end = at; while (end < Width && end - at < 127 && line[channel * Width + end] == value) end++;
            if (end - at >= 4) { file.Write([(byte)(128 + end - at), value]); continue; }
            end = at; while (end < Width && end - at < 128 && !(end + 3 < Width && line[channel * Width + end] == line[channel * Width + end + 1] && line[channel * Width + end] == line[channel * Width + end + 2] && line[channel * Width + end] == line[channel * Width + end + 3])) end++;
            file.WriteByte((byte)(end - at)); file.Write(line, channel * Width + at, end - at);
        }
    }
    if (look >= 0)
    {
        using var picture = File.Create(Path.Combine(args[look + 1], name + ".ppm")); picture.Write(Encoding.ASCII.GetBytes($"P6 {Width} {Height} 255\n"));
        foreach (var c in pixels) foreach (float v in (float[])[c.X, c.Y, c.Z]) picture.WriteByte((byte)(255 * Pow(Min(1, v * 3 / (1 + v * 2)), 1 / 2.2f)));
    }
    // What a matt surface gets that faces each way. Two pictures with the same numbers light a stone alike, whatever polished steel sees in them.
    string All(Vector3 way) { double sum = 0; for (int y = 0; y < Height; y++) for (int x = 0; x < Width; x++) { float turn = ((x + .5f) / Width - .5f) * Tau, up = (.5f - (y + .5f) / Height) * PI; sum += pixels[y * Width + x].Y * Max(0, Vector3.Dot(way, new(Cos(turn) * Cos(up), Sin(up), Sin(turn) * Cos(up)))) * Cos(up); } return $"{sum * Tau * PI / (Width * Height):0.000}"; }
    Console.WriteLine($"{name}: {new FileInfo(Path.Combine(folder, name + ".hdr")).Length / 1024} KiB, brightest {pixels.Max(p => p.Y):0.0}, light on top {All(Vector3.UnitY)}, below {All(-Vector3.UnitY)}, north {All(-Vector3.UnitZ)}, south {All(Vector3.UnitZ)}, east {All(Vector3.UnitX)}, west {All(-Vector3.UnitX)}");
}
static int Seed(float z, int side) => (int)(-z * 4) + 50 * (side + 3);
static string Here([CallerFilePath] string path = "") => path;

/// <summary>A window or an opening in a wall. Pane is a seed for the colors of its glass, or -1 for the open night.</summary>
internal sealed record Window(Vector3 At, Vector3 Side, float Half, float Tall, int Pane, float Bright);

/// <summary>A room as steel sees it: stone boxes and posts under lamps, windows, and the moon on the floor.</summary>
internal sealed class Room(Vector3 low, Vector3 high)
{
    public Vector3 Ambient, Stone; public float Wet;
    public List<Window> Windows = []; public readonly List<(Vector3 Low, Vector3 High)> Boxes = []; public readonly List<(Vector2 At, float Radius)> Posts = []; public readonly List<(Vector3 At, Vector3 Light, float Radius)> Lamps = [];
    public (Vector3 At, float Radius, float Bright) Rose; public (Vector3 To, Vector3 Light) Moon;

    /// <summary>The light that comes to the middle of the room, by direction.</summary>
    public Func<Vector3, Vector3> Around() { var eye = (low + high) / 2; return d => See(eye, d); }

    private Vector3 See(Vector3 eye, Vector3 d)
    {
        // The walls from inside, then whatever stands before them.
        float far = float.MaxValue; var n = Vector3.Zero;
        for (int axis = 0; axis < 3; axis++) { float way = d[axis]; if (Abs(way) < 1e-6f) continue; float t = ((way > 0 ? high[axis] : low[axis]) - eye[axis]) / way; if (t < far) { far = t; n = Vector3.Zero; n[axis] = -Sign(way); } }
        var wall = far; bool post = false;
        foreach (var (at, r) in Posts)
        {
            var o = new Vector2(eye.X, eye.Z) - at; var w = new Vector2(d.X, d.Z); float a = w.LengthSquared(), b = Vector2.Dot(o, w), c = o.LengthSquared() - r * r, e = b * b - a * c; if (e <= 0 || a < 1e-9f) continue; float t = (-b - Sqrt(e)) / a;
            if (t > 0 && t < far) { far = t; post = true; var q = o + w * t; n = Vector3.Normalize(new(q.X, 0, q.Y)); }
        }
        foreach (var (l, h) in Boxes)
        {
            float near = 0, end = far; var m = Vector3.Zero; for (int axis = 0; axis < 3; axis++) { float a = (l[axis] - eye[axis]) / d[axis], b = (h[axis] - eye[axis]) / d[axis]; if (a > b) (a, b) = (b, a); if (a > near) { near = a; m = Vector3.Zero; m[axis] = -Sign(d[axis]); } end = Min(end, b); }
            if (near > 0 && near < end) { far = near; n = m; post = true; }
        }
        var p = eye + d * far; Vector3 flames = default;
        foreach (var (at, light, radius) in Lamps)
        {
            // A flame is far smaller than a point of the picture, so it is spread out. The lamps of the game add the hard glint themselves.
            float along = Vector3.Dot(at - eye, d); if (along <= 0 || along > far + .5f) continue; float off = Vector3.Distance(eye + d * along, at), r = Max(radius, along * .016f), k = 1 - off * off / (r * r); if (k > 0) flames += Vector3.Lerp(light, new(light.Y * 1.6f), .3f) * (k * Min(.65f / (r * r), 7 / light.X));
        }
        if (far == wall && !post)
        {
            if (Rose.Radius > 0 && Abs(p.Z - Rose.At.Z) < .01f && Glass(new Vector2(p.X - Rose.At.X, p.Y - Rose.At.Y) / Rose.Radius) is { } rose) return rose * Rose.Bright + flames;
            foreach (var w in Windows)
            {
                var from = p - w.At; float side = Vector3.Dot(from, w.Side) / w.Half; if (Abs(Vector3.Dot(from, Vector3.Cross(w.Side, Vector3.UnitY))) > .01f || Abs(side) > 1 || Abs(from.Y) > w.Tall) continue;
                // Pointed at the top, with a post of stone in the middle.
                float top = w.Tall - w.Half * 1.5f; if (w.Pane >= 0 && from.Y > top && Abs(side) > Sqrt(Max(0, 1 - Pow((from.Y - top) / (w.Half * 1.5f), 2)))) continue; if (w.Pane >= 0 && Abs(side) < .06f) continue;
                return (w.Pane < 0 ? Vector3.Lerp(new(.055f, .070f, .105f), new(.15f, .19f, .29f), .5f + .5f * from.Y / w.Tall) : Pane(side, from.Y, w.Pane)) * w.Bright + flames;
            }
        }
        return Lit(p, n) + flames;
    }

    private static float Any(float a, float b = 0) { float s = Sin(a * 127.1f + b * 311.7f) * 43758.547f; return s - Floor(s); }
    // Blue and red glass with a pale border, as in the windows of the hall.
    private static Vector3 Pane(float side, float up, int seed)
    {
        float cell = Any(Floor(side * 3), Floor(up * 1.6f) + seed); if (Abs(side) > .82f) return new(.34f, .36f, .42f); return cell < .42f ? new(.05f, .10f, .62f) : cell < .72f ? new(.60f, .05f, .09f) : cell < .86f ? new(.62f, .42f, .12f) : new(.42f, .46f, .55f);
    }
    // Twelve petals around an eye.
    private static Vector3? Glass(Vector2 q)
    {
        float r = q.Length(); if (r > 1) return null; if (r < .22f) return new(.85f, .55f, .62f); if (r < .30f) return null; float turn = Atan2(q.Y, q.X) / Tau * 12, leaf = Abs(turn - Floor(turn) - .5f) * 2; if (leaf > .80f || r > .93f) return null;
        return r < .62f ? new(.95f, .22f, .34f) : Any(Floor(turn)) < .5f ? new(.80f, .12f, .26f) : new(.30f, .24f, .85f);
    }

    private Vector3 Lit(Vector3 p, Vector3 n)
    {
        // Courses of stone, each block a little different, with dark joints.
        float u = Abs(n.Y) > .5f ? p.X / 1.1f : (Abs(n.X) > .5f ? p.Z : p.X) / .9f, v = Abs(n.Y) > .5f ? p.Z / 1.1f : p.Y / .45f; float row = Floor(v); u += .5f * (row % 2); float block = Any(Floor(u), row + 7 * n.X + 3 * n.Z);
        var stone = Stone * (.62f + .7f * block) * (u - Floor(u) < .04f || v - row < .07f ? .4f : 1); if (n.Y > .5f) stone *= 1 - .4f * Wet; var light = Ambient;
        foreach (var (at, flame, _) in Lamps) { var to = at - p; float far = to.LengthSquared(); light += Vector3.Lerp(flame, new(flame.Y * 1.5f), .72f) * (.6f * Max(0, Vector3.Dot(n, to)) / (Sqrt(far) * Max(.12f, far))); }
        if (Rose.Radius > 0 && Vector3.Dot(n, Moon.To) is > 0 and var facing && Moon.To.Z < 0)
        {
            var hit = p + Moon.To * ((Rose.At.Z - p.Z) / Moon.To.Z); if (Glass(new Vector2(hit.X - Rose.At.X, hit.Y - Rose.At.Y) / Rose.Radius) is { } tint) light += Moon.Light * facing * (tint * 1.4f + new Vector3(.1f));
        }
        // Nothing shades here, so the vault would come out too bright.
        return stone * light * (n.Y < -.5f ? .45f : 1);
    }
}

/// <summary>The open sky as it lights bodies.</summary>
internal static class Skies
{
    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    private static float Soft(Vector3 d, Vector3 to, float wide) { float away = Vector3.Distance(d, to) / wide; return Exp(-away * away); }

    // Value noise in space, and four layers of it, from 0 to 1.
    private static float Lump(Vector3 p)
    {
        Vector3 c = new(Floor(p.X), Floor(p.Y), Floor(p.Z)), f = p - c; f = f * f * (new Vector3(3) - 2 * f); float sum = 0;
        for (int k = 0; k < 8; k++) { Vector3 o = new(k & 1, k >> 1 & 1, k >> 2), w = Vector3.One - o + (2 * o - Vector3.One) * f, q = c + o; float n = Sin(q.X * 127.1f + q.Y * 311.7f + q.Z * 74.7f) * 43758.547f; sum += w.X * w.Y * w.Z * (n - Floor(n)); }
        return sum;
    }
    private static float Rough(Vector3 p) => .52f * Lump(p) + .26f * Lump(p * 2.1f + new Vector3(17)) + .14f * Lump(p * 4.3f + new Vector3(5)) + .08f * Lump(p * 8.9f + new Vector3(41));

    /// <summary>
    /// The light the open night throws on things. It is painted for the bodies rather than copied from the sky: the moon stands
    /// in front of the player all game long, so a broad cold light on the clouds behind the player keeps faces and armour readable.
    /// Steel shows the rest: torn clouds, dark rock with snow on its ledges, the icy cliff in the west and drifts on the ground.
    /// </summary>
    public static Vector3 Night(Vector3 d)
    {
        var level = Vector3.Normalize(new(d.X, 0, d.Z + 1e-5f)); float h = d.Y, north = .5f - .5f * level.Z, west = Smooth(.25f, .85f, -level.X);
        var air = Vector3.Lerp(new(.030f, .040f, .066f), new(.012f, .017f, .034f), Smooth(0, .8f, h));
        // Clouds in the south that face the moon, high and wide, with a colder patch on the west for shape.
        var clouds = new Vector3(.110f, .140f, .205f) * (Soft(d, new(.35f, .55f, .76f), .62f) + .55f * Soft(d, new(-.85f, .35f, .30f), .38f)) + new Vector3(.10f, .13f, .19f) * Soft(d, ToMoon, .45f) + new Vector3(.070f, .086f, .120f) * Soft(d, new(.10f, .12f, .98f), .85f);
        air += clouds * (.26f + 2.15f * Smooth(.36f, .66f, Rough(new(d.X * 2.6f, h * 8, d.Z * 2.6f)))) + new Vector3(.9f, .9f, .85f) * Soft(d, ToMoon, .10f);
        air += new Vector3(.13f, .012f, .010f) * (Exp(-7 * Abs(h - .10f)) * Smooth(.45f, .98f, north));
        // The slopes of the valley. Those in the south lie in full moonlight and lift every wall that the player walks toward.
        float ridge = .05f + .13f * Rough(level * 2.7f) + west * (.30f + .28f * Rough(level * 5 + new Vector3(9))), lies = Smooth(.44f, .58f, Rough(new(d.X * 5 + 3, h * 13, d.Z * 5))), hangs = west * Smooth(.50f, .66f, Rough(new(level.X * 14, h * 2.2f, level.Z * 14)));
        var hill = Vector3.Lerp(new(.007f, .009f, .015f), new Vector3(.040f, .050f, .072f) + new Vector3(.34f, .42f, .57f) * Soft(d, new(.10f, .12f, .98f), .95f), Max(lies, hangs));
        air = Vector3.Lerp(hill, air, Smooth(ridge - .014f, ridge + .014f, h));
        // Snow below gives a little of it back, less from under one's own feet.
        var ground = new Vector3(.050f, .062f, .091f) * ((.50f + 1.35f * Smooth(-.75f, -.03f, h)) * (.45f + 1.05f * Smooth(.34f, .62f, Rough(new Vector3(d.X, 0, d.Z) * (1.3f / (.16f + Max(0, -h)))))));
        return Vector3.Lerp(ground, air, Smooth(-.02f, .015f, h));
    }

    /// <summary>First light from the north-east, warm and wide.</summary>
    public static Vector3 Dawn(Vector3 d)
    {
        var level = Vector3.Normalize(new(d.X, 0, d.Z)); float east = Max(0, Vector3.Dot(level, Vector3.Normalize(new(ToDawn.X, 0, ToDawn.Z))));
        var air = Vector3.Lerp(new(1.1f, .42f, .16f), new(.16f, .19f, .28f), Smooth(0, .5f, d.Y)) * (.3f + .7f * Pow(east, 2)) + new Vector3(3, 1.6f, .7f) * Soft(d, ToDawn, .22f);
        return Vector3.Lerp(new(.12f, .085f, .07f), air, Smooth(-.06f, .05f, d.Y));
    }
}
