using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The place where the player spends half an hour: a small warm room behind frosted glass. Everything in it that moves shows something true. The dials read the
/// plane, the levers its engines, the frost on the glass its ice, and the gloves do what the hands do.
/// </summary>
internal sealed class Cockpit
{
    /// <summary>One dial: its middle on the board, how large it is, its face, and how its needle stands, in turns to the right from straight up.</summary>
    private readonly record struct Dial(float X, float Y, float Size, int Face, string Name, string Numbers, Func<Plane, float> Needle, Func<Plane, float>? Second = null);
    private const float Board = -5.115f;
    private static float Sweep(float share) => -.375f + .75f * Math.Clamp(share, -.02f, 1.02f);
    private static readonly Dial[] Dials =
    [
        new(-.88f, .150f, .078f, 0, "AIR SPEED", "0 20 40 60 80 100", p => Sweep(p.Speed * MathF.Sqrt(p.Thick) / 80)), new(-.46f, .150f, .078f, 1, "ALTITUDE", "0 1 2 3 4 5 6 7 8 9", p => (float)(p.Air.Above(p.At.Y) / .3048 / 1000 % 10 / 10), p => (float)(p.Air.Above(p.At.Y) / .3048 / 10000 % 10 / 10)),
        new(-.88f, -.030f, .062f, 2, "CLIMB", "", p => -.25f + Math.Clamp(p.Velocity.Y / 40, -.45f, .45f)), new(-.46f, -.030f, .062f, 3, "TURN", "", p => Math.Clamp((float)-p.Spin.Y * .6f, -.2f, .2f)),
        new(-.10f, .160f, .058f, 4, "LEFT", "", p => Sweep(p.Engines[1].Rate / 34)), new(.045f, .160f, .058f, 4, "NOSE", "", p => Sweep(p.Engines[0].Rate / 34)), new(.19f, .160f, .058f, 4, "RIGHT", "", p => Sweep(p.Engines[2].Rate / 34)),
        new(-.10f, .020f, .050f, 5, "OIL", "", p => Sweep(p.Engines[1].Heat)), new(.045f, .020f, .050f, 5, "OIL", "", p => Sweep(p.Engines[0].Heat)), new(.19f, .020f, .050f, 5, "OIL", "", p => Sweep(p.Engines[2].Heat)), new(.045f, -.115f, .058f, 6, "FUEL", "", p => Sweep(p.Fuel)),
        new(.46f, .150f, .078f, 0, "AIR SPEED", "0 20 40 60 80 100", p => Sweep(p.Speed * MathF.Sqrt(p.Thick) / 80)), new(.88f, .150f, .078f, 1, "ALTITUDE", "0 1 2 3 4 5 6 7 8 9", p => (float)(p.Air.Above(p.At.Y) / .3048 / 1000 % 10 / 10), p => (float)(p.Air.Above(p.At.Y) / .3048 / 10000 % 10 / 10)),
    ];
    private static readonly Vector3 Horizon = new(-.67f, .150f, Board), Compass = new(0, .345f, -5.16f), Foot = new(0, -.56f, -4.86f), Pump = new(-.16f, -.34f, -4.28f), Charm = new(-.13f, 1.045f, -4.62f);
    private static Mesh? _needle, _lever, _card, _ball, _pedal, _bubble, _pane, _charm; private static ShaderMaterial? _skin;
    private static Piece? _room, _wheel, _column, _pump;

    // Leather, wood and cloth come from the foundry, metal and paint from the skin of the plane.
    /// <summary>What a chapter names in its Packs when somebody sits in here.</summary>
    public static string[] Packs => [Matter.Pack("leather"), Matter.Pack("walnut"), Matter.Pack("pine"), Matter.Pack("canvas"), Matter.Pack("gabardine"), Matter.Pack("paint")];
    private sealed record Piece(Mesh Rest, List<(string Name, Mesh Shape)> Dressed);
    private static readonly Dictionary<string, (Assets Of, ShaderMaterial Look)> Looks = Stock.Passing(new Dictionary<string, (Assets Of, ShaderMaterial Look)>());
    private static ShaderMaterial Look(string name)
    {
        var from = Stock.Of(Matter.Pack(name)); if (Looks.TryGetValue(name, out var had) && had.Of == from) return had.Look;
        var wear = name switch
        {
            "leather" => new Wear(.30f, .55f, .04f) { Tint = new(.62f, .66f, .60f, 1), Uneven = .25f }, "walnut" => new(.35f, .85f, .05f), "pine" => new(.60f, .80f, .10f) { Tint = new(.62f, .60f, .54f, 1) },
            "canvas" => new(.50f, .30f, .08f) { Tint = new(.50f, .50f, .40f, 1), Uneven = .9f }, "gabardine" => new(.35f, .45f, .10f) { Tint = new(.55f, .47f, .38f, 1) }, _ => new Wear(.55f, .85f, .10f) { Tint = new(.23f, .28f, .20f, 1), Uneven = .8f },
        };
        var look = Matter.Of(name, wear); Looks[name] = (from, look); return look;
    }

    // ---- What does not move

    private static void Disc(Smith smith, Vector3 at, float size, int face) => smith.Sheet(Metal.Dial, [0, 1], Smith.Steps(0, 1, 28), (r, a) => at + new Vector3(MathF.Sin(a * MathF.Tau), MathF.Cos(a * MathF.Tau), 0) * r * size, (r, a) => new Vector2(MathF.Sin(a * MathF.Tau), MathF.Cos(a * MathF.Tau)) * r, _ => Vector3.UnitZ, 0, face / 8f);
    private static float Wall(float z) => z < -4.86f ? .94f + (z + 5.34f) / .48f * .06f : z < -4.2f ? 1.0f + (z + 4.86f) / .66f * .035f : 1.035f + (z + 4.2f) / 1.28f * .015f;
    private static void Room(Smith s, Font font)
    {
        void Words(string text, float size, float x, float y, float tone = 0) => s.Letters(Metal.Chalk, text, font, size, .0008f, Matrix4x4.CreateTranslation(x, y, Board + .0082f), 0, tone);
        // The board, its padded brow, and what is screwed onto it.
        s.Box(Metal.Enamel, new(-1.02f, -.20f, Board - .03f), new(1.02f, .245f, Board), .006f, .35f); s.Pipe(Metal.Leather, [new(-1.0f, .262f, Board + .012f), new(-.5f, .268f, Board + .02f), new(.0f, .270f, Board + .024f), new(.5f, .268f, Board + .02f), new(1.0f, .262f, Board + .012f)], .030f, 14, .55f);
        s.Sheet(Metal.Leather, Smith.Steps(-1, 1, 12), [-5.52f, -5.3f, Board], (x, z) => new(x * .99f, .268f - .01f * x * x, z), (x, z) => new(x, z), _ => Vector3.UnitY, .2f, .75f);
        foreach (var d in Dials)
        {
            var at = new Vector3(d.X, d.Y, Board); s.Lathe(d.X > .3f || d.Size > .07f ? Metal.Brass : Metal.Enamel, at, Vector3.UnitZ, [new(d.Size * 1.13f, 0), new(d.Size * 1.13f, .011f), new(d.Size * 1.05f, .021f), new(d.Size * .97f, .021f), new(d.Size * .95f, .003f)], 28, .65f); Disc(s, at + new Vector3(0, 0, .0035f), d.Size, d.Face == 5 || d.Face == 6 ? 4 : d.Face);
            for (int k = 0; k < 4; k++) { float a = (k + .5f) * MathF.PI / 2; s.Lathe(Metal.Iron, at + new Vector3(MathF.Sin(a), MathF.Cos(a), 0) * d.Size * 1.23f, Vector3.UnitZ, [new(.0045f, 0), new(.0045f, .002f), new(0, .003f)], 8, .7f); }
            var numbers = d.Numbers.Split(' ', StringSplitOptions.RemoveEmptyEntries); for (int k = 0; k < numbers.Length; k++) { float turn = d.Face == 1 ? k / 10f : Sweep(k / 4f * .8f / .8f * 4 / 5 * 1.0f), a = (d.Face == 1 ? turn : Sweep(k * 20 / 80f * .8f)) * MathF.Tau; if (d.Face == 0 && k > 5) continue; s.Letters(Metal.Chalk, numbers[k], font, d.Size * .24f, .0006f, Matrix4x4.CreateTranslation(d.X + MathF.Sin(a) * d.Size * .60f, d.Y + MathF.Cos(a) * d.Size * .60f - d.Size * .07f, Board + .0078f)); }
            s.Letters(Metal.Chalk, d.Name, font, d.Size * (d.Name.Length > 5 ? .125f : .2f), .0006f, Matrix4x4.CreateTranslation(d.X, d.Y - d.Size * (d.Face is 3 ? -.28f : d.Name.Length > 5 ? .30f : .46f), Board + .0078f));
        }
        s.Lathe(Metal.Brass, Horizon, Vector3.UnitZ, [new(.088f, 0), new(.088f, .010f), new(.080f, .018f), new(.072f, .018f), new(.071f, -.02f)], 32, .6f); s.Box(Metal.Chalk, Horizon + new Vector3(-.03f, -.0014f, .011f), Horizon + new Vector3(.03f, .0014f, .014f), .0005f, 0); s.Box(Metal.Chalk, Horizon + new Vector3(-.0014f, -.014f, .011f), Horizon + new Vector3(.0014f, 0, .014f), .0005f, 0);
        // Switches, a clock without hands to spare, plates and a photograph.
        for (int k = 0; k < 6; k++) { var at = new Vector3(.345f + (k % 2) * .035f - .02f, .19f - k / 2 * .06f, Board); s.Lathe(Metal.Brass, at, Vector3.UnitZ, [new(.010f, 0), new(.010f, .005f), new(.006f, .008f)], 12, .7f); s.Rod(Metal.Brass, at + new Vector3(0, 0, .004f), at + new Vector3(0, k is 1 or 4 ? -.012f : .012f, .024f), .0035f, 8, .9f); }
        Words("MAGNETOS", .013f, .342f, .222f); Words("LANDING", .011f, .342f, .038f); s.Box(Metal.Brass, new(-.72f, -.115f, Board), new(-.62f, -.075f, Board + .002f), .001f, .8f); Words("No. 3", .024f, -.67f, -.104f, 1);
        s.Quad(Metal.Photo, new(-.330f, .035f, Board + .006f), new(-.262f, .046f, Board + .008f), new(-.278f, .150f, Board + .012f), new(-.346f, .139f, Board + .009f), Vector3.UnitZ, 0, 0, true); s.Lathe(Metal.Brass, new(-.312f, .142f, Board + .006f), Vector3.UnitZ, [new(.005f, 0), new(.004f, .004f), new(0, .005f)], 10, .8f);
        // Floor, walls with hoops and cables, the tunnel for the feet.
        for (int k = 0; k < 9; k++) s.Box(Metal.Wood, new(-1.02f + k * .2275f, -.625f, -5.35f), new(-1.02f + k * .2275f + .222f, -.60f, -2.92f), .004f, .55f, .3f); s.Quad(Metal.Enamel, new(-1.03f, -.62f, -5.34f), new(1.03f, -.62f, -5.34f), new(1.03f, .24f, -5.34f), new(-1.03f, .24f, -5.34f), Vector3.UnitZ, .1f, .1f);
        foreach (float e in (float[])[-1, 1])
        {
            s.Sheet(Metal.Enamel, [-5.34f, -4.86f, -4.2f, -2.92f], [-.62f, .235f], (z, y) => new(e * Wall(z), y, z), (z, y) => new(z, y), _ => new(-e, 0, 0), .1f, .85f); 
            // A pad against the cold: horsehair under leather, sewn down in pipes, with a welt around it and a tack at each end of a seam.
            float Pad(float z, float y) { float u = (z + 4.75f) / 1.55f * 11, across = MathF.Abs(u - MathF.Round(u)) * 2, high = MathF.Min(1, MathF.Min(y + .125f, .165f - y) / .035f); float worn = .82f + .18f * MathF.Sin(MathF.Floor(u) * 2.7f + 1); return .006f + .024f * worn * MathF.Sqrt(MathF.Max(0, across * (2 - across))) * MathF.Sqrt(MathF.Max(0, high * (2 - high))); }
            s.Sheet(Metal.Leather, Smith.Steps(-4.75f, -3.2f, 132), Smith.Steps(-.125f, .165f, 18), (z, y) => new(e * (Wall(z) - Pad(z, y)), y, z), (z, y) => new(z, y), _ => new(-e, 0, 0), .4f, .2f);
            foreach (float y in (float[])[-.125f, .165f]) { s.Pipe(Metal.Leather, [.. Smith.Steps(-4.75f, -3.2f, 8).Select(z => new Vector3(e * (Wall(z) - .009f), y, z))], .0065f, 8, .7f, .5f); for (int k = 0; k <= 11; k++) { float z = -4.75f + 1.55f * k / 11; s.Lathe(Metal.Brass, new(e * (Wall(z) - .015f), y, z), new(-e, 0, 0), [new(.0060f, 0), new(.0052f, .0022f), new(.0030f, .0036f), new(0, .0040f)], 10, .7f); } }
            foreach (float z in (float[])[-4.75f, -3.2f]) s.Pipe(Metal.Leather, [new(e * (Wall(z) - .009f), -.125f, z), new(e * (Wall(z) - .009f), .165f, z)], .0065f, 8, .7f, .5f);
            foreach (float z in (float[])[-4.86f, -4.02f, -3.1f]) s.Box(Metal.Smooth, new(MathF.Min(e * 1.0f, e * 1.05f), -.61f, z - .016f), new(MathF.Max(e * 1.0f, e * 1.05f), .235f, z + .016f), .005f, .4f, 2); s.Box(Metal.Leather, new(MathF.Min(e * .985f, e * 1.06f), .225f, -5.05f), new(MathF.Max(e * .985f, e * 1.06f), .262f, -2.95f), .014f, .75f);
            foreach (float y in (float[])[-.30f, -.335f, -.37f]) s.Rod(Metal.Iron, new(e * 1.012f, y, -5.3f), new(e * 1.02f, y + .03f, -2.95f), .0035f, 5, .8f); s.Pipe(Metal.Brass, [new(e * 1.01f, -.2f, -5.1f), new(e * 1.01f, -.21f, -4.6f), new(e * 1.0f, -.48f, -4.4f), new(e * 1.01f, -.5f, -3.4f)], .008f, 8, .5f);
            // Seats: iron, and leather that has gone soft.
            float x = e * .56f; s.Add(Metal.Leather, Solid.RoundedBox(new(.47f, .12f, .47f), .055f, 5), Matrix4x4.CreateRotationX(.09f) * Matrix4x4.CreateTranslation(x, -.31f, -3.93f), .5f, 0); foreach (int k in (int[])[-1, 0, 1]) s.Add(Metal.Leather, Solid.RoundedBox(new(.155f, .62f, .10f), .048f, 5), Matrix4x4.CreateRotationX(-.20f) * Matrix4x4.CreateTranslation(x + k * .15f, .04f, -3.66f), .45f, .05f);
            foreach (float t in (float[])[-1, 1]) { s.Pipe(Metal.Iron, [new(x + t * .25f, -.60f, -4.10f), new(x + t * .25f, -.36f, -4.12f), new(x + t * .255f, -.33f, -3.72f), new(x + t * .245f, .22f, -3.60f), new(x + t * .235f, .26f, -3.60f)], .014f, 8, .6f); s.Rod(Metal.Iron, new(x + t * .25f, -.6f, -3.76f), new(x + t * .25f, -.34f, -3.74f), .014f, 8, .6f); }
            foreach (float t in (float[])[-1, 1]) s.Pipe(Metal.Web, [new(x + t * .2f, -.26f, -3.72f), new(x + t * .27f, -.22f, -3.9f), new(x + t * .31f, -.45f, -4.05f)], .012f, 6);
            s.Quad(Metal.Enamel, new(e * .36f, -.61f, -2.925f), new(e * 1.06f, -.61f, -2.925f), new(e * 1.06f, 1.08f, -2.925f), new(e * .36f, 1.08f, -2.925f), -Vector3.UnitZ, .1f, .85f); s.Box(Metal.Smooth, new(MathF.Min(e * .34f, e * .375f), -.61f, -2.945f), new(MathF.Max(e * .34f, e * .375f), 1.0f, -2.90f), .006f, .5f, 2);
        }
        s.Box(Metal.Smooth, new(-.375f, .98f, -2.945f), new(.375f, 1.10f, -2.90f), .006f, .4f, 2);
        // Between the seats: levers for the engines, a pump, the wheel for the trim. Behind the pilot's shoulder a bag.
        s.Box(Metal.Enamel, new(-.115f, -.60f, -4.98f), new(.205f, -.13f, -4.56f), .014f, .22f, .1f); foreach (float x in (float[])[-.045f, .045f, .135f]) s.Box(Metal.Brass, new(x - .006f, -.134f, -4.93f), new(x + .006f, -.128f, -4.61f), .001f, .8f); s.Lathe(Metal.Iron, new(.215f, -.36f, -4.78f), Vector3.UnitX, [new(.13f, 0), new(.14f, .008f), new(.14f, .018f), new(.13f, .026f), new(.10f, .013f), new(.02f, .013f), new(.02f, .03f), new(0, .03f)], 28, .8f);
        s.Lathe(Metal.Brass, Pump + new Vector3(0, -.27f, 0), Vector3.UnitY, [new(.05f, 0), new(.05f, .015f), new(.034f, .02f), new(.034f, .19f), new(.042f, .20f), new(.042f, .22f), new(.012f, .23f), new(.012f, .25f)], 18, .7f); s.Pipe(Metal.Brass, [Pump + new Vector3(.03f, -.22f, 0), Pump + new Vector3(.10f, -.24f, -.08f), Pump + new Vector3(.12f, -.24f, -.4f)], .008f, 8, .5f);
        s.Add(Metal.Leather, Solid.RoundedBox(new(.12f, .26f, .34f), .035f, 4), Matrix4x4.CreateRotationZ(.08f) * Matrix4x4.CreateTranslation(-.955f, -.47f, -3.45f), .8f, .25f);
        // Overhead: a lamp with a wire cage, cocks for the tanks, and pencil marks where somebody counted hours.
        foreach (float x in (float[])[-.16f, 0, .16f]) { s.Lathe(Metal.Brass, new(x, 1.075f, -4.2f), -Vector3.UnitY, [new(.035f, 0), new(.035f, .012f), new(.014f, .018f), new(.014f, .04f)], 18, .6f); s.Rod(Metal.Iron, new(x - .035f, 1.03f, -4.2f), new(x + .035f, 1.03f, -4.2f), .007f, 8, .8f); } s.Lathe(Metal.Brass, new(0, 1.085f, -3.45f), -Vector3.UnitY, [new(.05f, 0), new(.05f, .015f), new(.03f, .02f), new(.026f, .05f), new(0, .06f)], 18, .5f);
        s.Box(Metal.Wood, new(-.03f, 1.02f, -4.80f), new(.03f, 1.075f, -2.95f), .01f, .5f, .4f); foreach (float z in (float[])[-4.4f, -3.7f, -3.1f]) s.Pipe(Metal.Smooth, [new(-1.0f, .98f, z), new(-.6f, 1.065f, z), new(0, 1.085f, z), new(.6f, 1.065f, z), new(1.0f, .98f, z)], .013f, 8, .3f, 2);
        Windows(s);
        // The bowl of the compass on the brow.
        s.Lathe(Metal.Enamel, Compass + new Vector3(0, -.075f, 0), Vector3.UnitY, [new(.045f, 0), new(.045f, .010f), new(.030f, .016f), new(.034f, .028f), new(.052f, .040f), new(.056f, .048f)], 24, .5f); s.Lathe(Metal.Brass, Compass + new Vector3(0, .040f, 0), Vector3.UnitY, [new(.056f, 0), new(.056f, .010f), new(.030f, .024f), new(0, .028f)], 24, .5f); foreach (float a in (float[])[.6f, 2.54f, 3.74f, 5.68f]) s.Rod(Metal.Brass, Compass + new Vector3(MathF.Sin(a) * .054f, -.03f, MathF.Cos(a) * .054f), Compass + new Vector3(MathF.Sin(a) * .054f, .042f, MathF.Cos(a) * .054f), .003f, 6, .8f);
        // The cabin behind: felt, hoops, a plank floor, canvas seats along one side.
        Airframe.Body(s, Metal.Felt, .055f, 0, .3f); s.Box(Metal.Wood, new(-1.03f, -.985f, -2.9f), new(1.03f, -.95f, 3.6f), .006f, .6f, .35f); s.Quad(Metal.Felt, new(-1.05f, -.95f, 3.58f), new(1.05f, -.95f, 3.58f), new(1.05f, 1.08f, 3.58f), new(-1.05f, 1.08f, 3.58f), -Vector3.UnitZ, 0, .6f); s.Quad(Metal.Enamel, new(-1.03f, -.95f, -2.895f), new(1.03f, -.95f, -2.895f), new(1.03f, -.6f, -2.895f), new(-1.03f, -.6f, -2.895f), Vector3.UnitZ, .2f, .85f);
        foreach (float e in (float[])[-1, 1]) s.Quad(Metal.Enamel, new(e * .36f, -.61f, -2.895f), new(e * 1.06f, -.61f, -2.895f), new(e * 1.06f, 1.08f, -2.895f), new(e * .36f, 1.08f, -2.895f), Vector3.UnitZ, .1f, .85f);
        foreach (float z in (float[])[-2.6f, -1.25f, .05f, 1.4f, 3.0f]) foreach (float e in (float[])[-1, 1]) if (z < 1.3f || z > 2.9f || e > 0) s.Pipe(Metal.Smooth, [new(e * 1.035f, -.94f, z), new(e * 1.035f, .5f, z), new(e * 1.02f, .88f, z), new(e * .84f, 1.05f, z), new(0, 1.09f, z)], .018f, 8, .4f, 2);
        s.Box(Metal.Web, new(.62f, -.53f, -2.3f), new(1.0f, -.50f, 1.1f), .01f); s.Rod(Metal.Iron, new(.62f, -.51f, -2.35f), new(.62f, -.51f, 1.15f), .016f, 10, .6f); foreach (float z in (float[])[-2.3f, -1.1f, .0f, 1.1f]) s.Rod(Metal.Iron, new(.62f, -.95f, z), new(.62f, -.5f, z), .013f, 8, .6f); s.Rod(Metal.Iron, new(-.9f, .95f, -2.8f), new(-.9f, .95f, 3.5f), .008f, 6, .7f);
    }

    // The posts between the panes: a strap with a row of screws holds the rubber on the glass, and cast knuckles join them.
    private static void Windows(Smith s)
    {
        var middle = new Vector3(0, .58f, -4.1f); var joints = new Dictionary<Vector3, List<(Vector3 To, float Thick)>>();
        foreach (var (a0, b0, r) in Airframe.Frame) foreach (float e in (float[])[-1, 1])
        {
            if (a0.X == 0 && b0.X == 0 && e < 0) continue; Vector3 a = a0 with { X = a0.X * e }, b = b0 with { X = b0.X * e }, way = Vector3.Normalize(b - a), into = middle - (a + b) / 2; into = Vector3.Normalize(into - way * Vector3.Dot(into, way)); var side = Vector3.Cross(way, into); float length = Vector3.Distance(a, b);
            foreach (var (from, to) in new[] { (a, b), (b, a) }) { if (!joints.TryGetValue(from, out var list)) joints[from] = list = []; list.Add((to, r)); }
            var turn = Quaternion.CreateFromRotationMatrix(new(side.X, side.Y, side.Z, 0, way.X, way.Y, way.Z, 0, into.X, into.Y, into.Z, 0, 0, 0, 0, 1)); var face = (a + b) / 2 + into * (r + .003f);
            s.Slab(Metal.Smooth, face, new(.044f, length - .07f, .007f), turn, .0022f, .10f, 2); foreach (float k in (float[])[-1, 1]) s.Rod(Metal.Rubber, a + side * k * .0265f + into * (r - .004f), b + side * k * .0265f + into * (r - .004f), .0075f, 10);
            int many = (int)((length - .16f) / .088f); for (int k = 0; k <= many; k++)
            {
                var at = a + way * (.08f + (length - .16f) * k / Math.Max(1, many)) + into * (r + .0065f); s.Lathe(Metal.Iron, at, into, [new(.0062f, 0), new(.0058f, .0016f), new(.0034f, .0030f), new(0, .0034f)], 12, .85f); float cut = k * 2.4f + length * 9; s.Slab(Metal.Rubber, at + into * .0030f, new(.0088f, .0012f, .0012f), turn * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, cut), .0002f);
            }
        }
        foreach (var (at, arms) in joints)
        {
            var into = Vector3.Normalize(middle - at) * .006f; var cast = Sculpture.Union(.020f, [.. arms.Select(x => Sculpture.Capsule(into, into + Vector3.Normalize(x.To - at) * .062f, x.Thick + .011f, x.Thick + .006f))]).Rough(.0008f, .01f); s.Add(Metal.Iron, Solid.Sculpted(cast, 44), Matrix4x4.CreateTranslation(at), .45f);
            foreach (var x in arms) { var way = Vector3.Normalize(x.To - at); var up = Vector3.Normalize(middle - at); up = Vector3.Normalize(up - way * Vector3.Dot(up, way)); s.Lathe(Metal.Iron, at + into + way * .052f + up * (x.Thick + .0065f), up, [new(.0095f, 0), new(.0095f, .005f), new(.0080f, .0065f), new(0, .0065f)], 6, .9f); }
        }
        // The brow is sewn: a welt along its front, and stitches that a sailmaker has mended with other thread.
        Vector3 Brow(float x, float around) { float y = .262f + .008f * (1 - x * x), z = Board + .012f + .012f * (1 - x * x); return new(x * .99f, y + MathF.Sin(around) * .0306f, z + MathF.Cos(around) * .0306f); }
        s.Pipe(Metal.Leather, [.. Smith.Steps(-1, 1, 14).Select(x => Brow(x, -.62f))], .0042f, 8, .7f, .5f); for (int k = 0; k < 150; k++) { float x = -.985f + k * 1.97f / 149; if (k is > 61 and < 70) continue; s.Rod(Metal.Web, Brow(x - .0036f, .10f), Brow(x + .0036f, .13f), .0011f, 5); } for (int k = 0; k < 7; k++) { float x = -.165f + k * .017f; s.Rod(Metal.Chalk, Brow(x - .003f, -.12f), Brow(x + .004f, .34f), .0013f, 5); }
    }

    // ---- What moves

    private static void Wheel(Smith s)
    {
        // Three quarters of a ring, open above, so that the board can be read.
        var ring = new Vector3[17]; for (int k = 0; k < 17; k++) { float a = MathF.PI * (.20f + 1.60f * k / 16); ring[k] = new Vector3(MathF.Sin(a) * .185f, MathF.Cos(a) * .165f, 0); } s.Pipe(Metal.Wood, ring, .0145f, 12, .55f, .2f);
        foreach (int k in (int[])[0, 16]) s.Lathe(Metal.Brass, ring[k], ring[k == 0 ? 0 : 16] - ring[k == 0 ? 1 : 15], [new(.017f, -.012f), new(.017f, .006f), new(.010f, .012f), new(0, .013f)], 14, .7f);
        foreach (var (from, to) in (ReadOnlySpan<(int, int)>)[(1, 4), (12, 15)]) s.Pipe(Metal.Leather, ring[from..(to + 1)], .0185f, 12, .8f, .2f);
        foreach (int k in (int[])[3, 8, 13]) s.Pipe(Metal.Iron, [Vector3.Zero, ring[k] * .5f + new Vector3(0, 0, -.006f), ring[k]], .008f, 8, .7f); s.Lathe(Metal.Iron, new(0, 0, -.022f), Vector3.UnitZ, [new(.030f, 0), new(.034f, .004f), new(.034f, .018f), new(.030f, .022f), new(.0225f, .023f)], 30, .6f); s.Lathe(Metal.Brass, new(0, 0, .0006f), Vector3.UnitZ, [new(.0228f, 0), new(.0228f, .003f), new(.0205f, .0052f), new(.0175f, .0044f), new(.0165f, .0030f), new(0, .0036f)], 30, .55f);
        s.Lathe(Metal.Iron, new(0, 0, .003f), Vector3.UnitZ, [new(.0082f, 0), new(.0082f, .0060f), new(.0066f, .0074f), new(.0030f, .0074f), new(.0030f, .0060f), new(0, .0060f)], 6, .9f);
    }
    private static void Column(Smith s) { s.Pipe(Metal.Iron, [new(0, 0, 0), new(0, .3f, .02f), new(0, .70f, .035f), new(0, .755f, .09f)], .021f, 14, .4f); s.Lathe(Metal.Leather, new(0, -.03f, 0), Vector3.UnitY, [new(.075f, 0), new(.070f, .03f), new(.045f, .07f), new(.026f, .12f)], 18, .5f, .5f); 
        // The gear box: cast iron in two halves with bolts around the joint, an oiler on top and the chain that goes down to the cables.
        s.Lathe(Metal.Iron, new(0, .755f, -.045f), Vector3.UnitZ, [new(0, 0), new(.020f, 0), new(.034f, .006f), new(.040f, .016f), new(.040f, .040f), new(.050f, .042f), new(.050f, .052f), new(.040f, .054f), new(.038f, .078f), new(.028f, .088f), new(.022f, .090f), new(.022f, .104f)], 28, .55f);
        for (int k = 0; k < 8; k++) { float a = (k + .5f) * MathF.Tau / 8; foreach (float e in (float[])[-1, 1]) s.Lathe(Metal.Iron, new(MathF.Sin(a) * .0452f, .755f + MathF.Cos(a) * .0452f, .002f + (e > 0 ? .0052f : -.0052f)), new(0, 0, e), [new(.0050f, 0), new(.0050f, .0036f), new(.0040f, .0046f), new(0, .0046f)], 6, .9f); }
        s.Lathe(Metal.Brass, new(0, .794f, .002f), Vector3.UnitY, [new(.0050f, 0), new(.0050f, .010f), new(.0090f, .012f), new(.0090f, .022f), new(.0070f, .025f), new(0, .025f)], 14, .7f); foreach (float x in (float[])[-.026f, .026f]) for (int k = 0; k < 34; k++) { var at = new Vector3(x, .722f - k * .0125f, -.004f); if (k % 2 == 0) s.Box(Metal.Iron, at - new Vector3(.0032f, .0085f, .0028f), at + new Vector3(.0032f, .0085f, .0028f), .001f, .8f); else s.Rod(Metal.Iron, at - new Vector3(.0055f, 0, 0), at + new Vector3(.0055f, 0, 0), .0034f, 8, .8f); }
        }
    private static void Lever(Smith s) { s.Rod(Metal.Iron, new(0, -.02f, 0), new(0, .13f, 0), .006f, 8, .7f); s.Lathe(Metal.Brass, new(0, .125f, 0), Vector3.UnitY, [new(.008f, 0), new(.017f, .008f), new(.021f, .02f), new(.017f, .034f), new(0, .041f)], 16, .85f); }
    private static void Card(Smith s, Font font)
    {
        s.Lathe(Metal.Dial, new(0, -.020f, 0), Vector3.UnitY, [new(.034f, 0), new(.040f, .002f), new(.040f, .040f), new(.02f, .044f)], 36, 0, 1); for (int k = 0; k < 24; k++) { float a = k * MathF.Tau / 24; s.At = Matrix4x4.CreateTranslation(0, 0, .0405f) * Matrix4x4.CreateRotationY(-a); if (k % 6 == 0) s.Letters(Metal.Chalk, "NESW"[k / 6].ToString(), font, .026f, .0006f, Matrix4x4.CreateRotationY(0) * Matrix4x4.CreateTranslation(0, -.004f, 0)); s.Box(Metal.Chalk, new(-.0006f, -.018f, 0), new(.0006f, k % 6 == 0 ? -.010f : k % 2 == 0 ? -.006f : -.012f, .0006f), .0001f); }
        s.At = Matrix4x4.Identity;
    }
    private static Piece Split(Smith smith)
    {
        var (rest, dressed) = smith.Split(_skin!, (metal, tone) => metal switch { Metal.Leather => "leather", Metal.Wood => tone > .25f ? "pine" : "walnut", Metal.Felt or Metal.Web => "canvas", Metal.Wool when tone < .5f => "gabardine", Metal.Enamel when tone > .5f => "paint", _ => null }, true); return new(rest.Drawn(), dressed);
    }

    private static void Build() { foreach (float _ in Load()) { } }
    /// <summary>Makes the room of the pilots behind the page, one part after the other.</summary>
    public static IEnumerable<float> Load()
    {
        if (_room != null) yield break; var font = Stock.Core.Font("story_text"); _skin = Planes.Skin(new(.05f, 0, 0, .35f), new(.3f, .95f, 0, 0)); Mesh Make(Action<Smith> what) { var smith = new Smith(); what(smith); return smith.Done(_skin!).Drawn(); } Piece Dressed(Action<Smith> what) { var smith = new Smith(); what(smith); return Split(smith); }
        _needle = Make(s => { s.Sheet(Metal.Chalk, [-1, 0, 1], [-.22f, 0, .80f, .92f], (x, y) => new(x * (y < 0 ? .055f : y < .81f ? .040f : 0), y, x == 0 ? .02f : 0), (x, y) => new(x, y), _ => Vector3.UnitZ); s.Lathe(Metal.Iron, default, Vector3.UnitZ, [new(.09f, 0), new(.09f, .03f), new(0, .05f)], 14, .4f); });
        yield return .08f; _wheel = Dressed(Wheel); yield return .16f; _column = Dressed(Column); yield return .24f; _lever = Make(Lever); yield return .32f; _card = Make(s => Card(s, font)); yield return .40f; _pump = Dressed(s => { s.Rod(Metal.Iron, default, new(0, .05f, .02f), .008f, 8, .7f); s.Rod(Metal.Wood, new(-.075f, .055f, .02f), new(.075f, .055f, .02f), .015f, 12, .8f); }); yield return .48f; _pedal = Make(s => { s.Slab(Metal.Smooth, default, new(.10f, .16f, .018f), Quaternion.CreateFromAxisAngle(Vector3.UnitX, .5f), .006f, .9f, .5f); s.Rod(Metal.Iron, new(0, -.02f, -.01f), new(0, -.16f, -.12f), .012f, 8, .5f); });
        yield return .56f; _ball = Make(s => { foreach (var (from, metal, tone) in (ReadOnlySpan<(float, Metal, float)>)[(0, Metal.Rubber, 0f), (.5f, Metal.Smooth, .4f)]) s.Sheet(metal, [0, 1], Smith.Steps(from + .25f, from + .75f, 18), (r, a) => new Vector3(MathF.Sin(a * MathF.Tau), MathF.Cos(a * MathF.Tau), 0) * r * .0745f, (r, a) => new(r * .1f, a), _ => Vector3.UnitZ, 0, tone); s.Box(Metal.Chalk, new(-.075f, -.0016f, 0), new(.075f, .0016f, .0015f), .0004f); }); yield return .64f; _bubble = Make(s => s.Lathe(Metal.Iron, default, Vector3.UnitZ, [new(.0075f, 0), new(.006f, .004f), new(0, .006f)], 12, 1));
        yield return .72f; _charm = Make(s => { s.Pipe(Metal.Leather, [new(-.004f, 0, 0), new(-.0035f, -.09f, .001f), new(0, -.170f, 0), new(.0035f, -.09f, -.001f), new(.004f, 0, 0)], .0014f, 6, .3f, .4f); s.Pipe(Metal.Iron, [.. Enumerable.Range(0, 10).Select(k => new Vector3(.011f * MathF.Sin(k * MathF.Tau / 10), -.181f + .013f * MathF.Cos(k * MathF.Tau / 10), 0))], .0026f, 8, .8f, 0, true); s.Rod(Metal.Iron, new(0, -.193f, 0), new(0, -.246f, 0), .0030f, 10, .8f); s.Box(Metal.Iron, new(0, -.243f, -.0013f), new(.014f, -.231f, .0013f), .0005f, .8f); s.Box(Metal.Iron, new(.004f, -.2385f, -.0020f), new(.0085f, -.2355f, .0020f), .0003f, .2f); s.Lathe(Metal.Iron, new(0, -.193f, 0), -Vector3.UnitY, [new(.003f, 0), new(.0052f, .002f), new(.0052f, .004f), new(.003f, .006f)], 12, .9f); });
        yield return .80f; // Two seconds of carving, so it is done beside the page where there is a second thread.
        var walls = Work.Run(() => { var smith = new Smith(); Room(smith, font); return smith; }); while (!walls.Wait(5)) yield return .85f; _room = Split(walls.Result); if (Work.Light) Smith.Forget();
    }

    // ---- Every tick, only for the picture

    private float _card1, _spin, _reach, _shove, _lay, _lean; private int _far, _holds; private Vector3 _arm; private Vector3 _right = new(0, 0, 0); private bool _begun; private float _throttle; private int _since;
    /// <summary>The needle of the compass has little left to hold to so close to the pole. Here it swings, and elsewhere it turns and turns.</summary>
    public float Lost { get; set; } = .5f;
    private Body? _mate; private string? _act; private int _acts, _rest; private float _scar, _before; private Line? _line;
    // What the man in the other seat does: he looks ahead and now and then at the player, starts when a gust hits or rock tears the wing, points at what he shouts about, and in the end goes for the wheel.
    private void Beside(World world, Fly fly)
    {
        if (_mate == null) return; var p = fly.Plane; float scar = p.Scars[0] + p.Scars[1], hit = MathF.Abs(p.Load.Y - _before) + MathF.Abs(p.Load.X) * .5f; _before += (p.Load.Y - _before) * .08f; var line = world.Talk.Now is { } now && now.Who == fly.Mate ? now : null; bool points = line != null && line != _line && line.Id is "c07.left" or "c07.right" or "c07.lift.2" or "c07.land"; _line = line;
        void Do(string act, int ticks) { (_act, _acts) = (act, 0); _rest = ticks; }
        if (fly.Grab > 0) { if (_act != "fly-grab" || _acts > 175) Do("fly-grab", 175); } else if (points) Do("fly-point", 132); else if ((hit > .85f || scar > _scar + .015f) && _rest <= -90) Do("fly-flinch", 45); _scar = scar; _acts++; if (--_rest <= 0 && fly.Grab <= 0) _act = null;
        // In the space of his rig the player sits at his left hand, on +X.
        float side = fly.Pilot ? 1 : -1, t = world.Tick * World.Dt; var player = new Vector3(side * 1.12f, 1.15f, .15f); // Behind the pass he whispers to nobody, and looks ahead or at his hands. When he answers, he turns politely and is too calm.
        string said = line?.Id ?? ""; if (said is "c14.pit" or "c14.rim" or "c14.wings" or "c14.eyes" or "c14.undying") _far = 240; else if (line != null || _far > 0) _far = line != null ? 0 : _far - 1; bool calm = said is "c14.rim.3" or "c14.promise.2" or "c14.promise.honest.2" or "c14.dont";
        if (said == "c14.dont") _holds = 150; else if (_holds > 0) _holds--; _lay += ((_holds > 0 ? 1 : 0) - _lay) * .07f; bool sees = line != null || _holds > 0 || Aloft.Noise(t * .23f, 41, 0) > .28f; var look = fly.Grab > 0 ? new Vector3(side * 7, 2.0f, 3.5f) /* Past the player, at what only he sees. */ : _act == "fly-point" ? new Vector3(line?.Id == "c07.left" ? 9 : -9, 1.4f, 9) : _far > 0 ? said is "c14.rim" or "c14.eyes" ? new Vector3(.1f, .75f, .7f) : new Vector3(-.4f, 1.3f, 9) : sees ? player : new Vector3(1.5f * Aloft.Noise(t * .4f, 43, 0), 1.0f + .3f * Aloft.Noise(t * .3f, 44, 0), 6);
        _mate.Tick(new(default, MathF.PI, 0, _act ?? "fly", _acts, look, default, fly.Grab > 0 ? 0 : calm ? 1 : p.Soft > .3f || p.Shudder > .4f ? .3f : .7f, 0, null, 0, 0, line, line == null ? 0 : world.Talk.Since, .25f * p.Ice, false));
    }
    public void Tick(World world, Fly fly)
    {
        Beside(world, fly);
        var p = fly.Plane; if (!_begun) { _begun = true; _throttle = p.Throttle; _card1 = (float)p.Heading; } float t = world.Tick * World.Dt, wander = Lost * (1.6f * Aloft.Noise(t * .13f, 2, 0) + .9f * Aloft.Noise(t * .5f, 7, 0)); if (Lost > .9f) wander = t * .55f + .8f * MathF.Sin(t * .7f);
        Feel(p, t); float off = (float)p.Heading + wander - _card1; if (Lost <= .9f) off -= MathF.Round(off / MathF.Tau) * MathF.Tau; _spin += (off * 2.2f - _spin * 1.1f) * World.Dt * 2; _card1 += _spin * World.Dt;
        _since = MathF.Abs(p.Throttle - _throttle) > .002f ? 0 : _since + 1; _throttle = p.Throttle; float To(float x, bool on, float pace) => x + ((on ? 1 : 0) - x) * pace; _shove = To(_shove, fly.Shoves, .16f); _lean = To(_lean, fly.Grab > 0, .08f); bool rubs = fly.Rubs > .01f, pumps = fly.Prime > 0 && !fly.Shoves && !rubs; _pumps += Math.Clamp((pumps ? 1 : 0) - _pumps, -.07f, .07f); _reach = To(_reach, _since < 30 && !pumps && !rubs && !fly.Shoves, .12f);
        for (int k = 0; k < 3; k++) { var e = p.Engines[Order[k]]; float to = -.55f + 1.1f * p.Throttle * (e.Runs ? 1 : .5f); _levers[k] = _now == null ? to : _levers[k] + Math.Clamp(to - _levers[k], -.05f, .05f); }
        _was = _now; _now = Stands(world, fly); _was ??= _now;
    }

    // ---- What a picture shows between two ticks

    private static readonly int[] Order = [1, 0, 2]; private readonly float[] _levers = new float[3]; private float _pumps; private Stance? _was, _now;
    /// <summary>Everything in here that moves, after a tick. A picture lies between two of them.</summary>
    private sealed record Stance(float[] Needles, float[] Levers, Vector3 Bob, float Slides, float Nose, float Roll, float Lean, float Turn, float Bank, float Ice, float Near, float Shove, float Lay, float Reach, float Pumps, float Rubs, float Card)
    {
        // Hands of a clock and the ball of the horizon go the short way around.
        private static float Round(float a, float b, float t, float whole) { float by = b - a; return a + (by - MathF.Round(by / whole) * whole) * t; }
        public static Stance Mix(Stance a, Stance b, float t)
        {
            float L(float x, float y) => x + (y - x) * t; return new([.. a.Needles.Select((n, i) => Round(n, b.Needles[i], t, 1))], [.. a.Levers.Select((n, i) => L(n, b.Levers[i]))], Vector3.Normalize(Vector3.Lerp(a.Bob, b.Bob, t)), L(a.Slides, b.Slides), L(a.Nose, b.Nose), Round(a.Roll, b.Roll, t, MathF.Tau),
                L(a.Lean, b.Lean), L(a.Turn, b.Turn), L(a.Bank, b.Bank), L(a.Ice, b.Ice), L(a.Near, b.Near), L(a.Shove, b.Shove), L(a.Lay, b.Lay), L(a.Reach, b.Reach), L(a.Pumps, b.Pumps), L(a.Rubs, b.Rubs), L(a.Card, b.Card));
        }
    }
    private Stance Stands(World world, Fly fly)
    {
        // Needles tremble with the engines.
        var p = fly.Plane; var needles = new float[Dials.Length * 2]; for (int n = 0; n < Dials.Length; n++) { float shiver = _thrown[n] + .0022f * p.Give * MathF.Sin(world.Tick * (1.9f + n * .13f)); needles[n * 2] = Dials[n].Needle(p) + shiver; needles[n * 2 + 1] = (Dials[n].Second?.Invoke(p) ?? 0) + shiver; }
        return new(needles, [.. _levers], _bob, Math.Clamp(p.Load.X, -.35f, .35f), p.Nose, p.Roll, -.14f * p.Pull + _jolt, -p.Bank * 1.15f + _kick, p.Bank, p.Ice, _lean, _shove, _lay, _reach, _pumps, fly.Rubs, _card1);
    }

    // The air twists the ailerons, and the cables bring it into the wheel: a short hard turn that the arms catch. A push from below jerks the column.
    private readonly float[] _thrown = new float[Dials.Length], _throws = new float[Dials.Length]; private float _kick, _kicks, _jolt, _jolts; private Vector3 _bob = new(0, -1, 0), _bobs;
    private void Feel(Plane p, float t)
    {
        const float dt = World.Dt; float hard = MathF.Min(1, p.Speed / 45), snow = p.Grounded ? MathF.Min(1, p.Speed / 25) : 0;
        float turn = Math.Clamp(p.Twist * .085f, -.42f, .42f) * hard + (p.Shudder * .10f + snow * .05f) * Aloft.Noise(t * 9, 31, 0); _kicks += ((turn - _kick) * 260 - _kicks * 11) * dt; _kick += _kicks * dt;
        float pull = Math.Clamp((p.Load.Y - 1) * .045f, -.05f, .05f) * hard + (p.Shudder * .012f + snow * .006f) * Aloft.Noise(t * 11, 37, 0); _jolts += ((pull - _jolt) * 220 - _jolts * 13) * dt; _jolt += _jolts * dt;
        // Every needle hangs on a spring of its own: the engines make it tremble, a gust throws it, and it swings out.
        for (int k = 0; k < _thrown.Length; k++) { float own = 11 + k * 7 % 13, weight = .6f + k * 5 % 7 * .12f, push = ((p.Load.Y - 1) * (k % 2 == 0 ? 1 : -.7f) + p.Load.X * .8f) * .035f * hard + (p.Shudder * .030f + snow * .020f + p.Give * .0035f) * Aloft.Noise(t * (13 + k % 5 * 2), 50 + k * 3, 0); _throws[k] += ((Math.Clamp(push, -.06f, .06f) * weight - _thrown[k]) * own * own - _throws[k] * 3.2f) * dt; _thrown[k] += _throws[k] * dt; }
        // What hangs from the roof knows best where down is.
        _bobs += (-p.Load * 9.8f / .20f - _bobs * 1.1f) * dt; _bobs -= _bob * Vector3.Dot(_bobs, _bob); _bob = Vector3.Normalize(_bob + _bobs * dt); if (_bob.Y > -.2f) _bob = Vector3.Normalize(_bob with { Y = -.2f });
    }

    private readonly PuffField _breath = new(40, new() { Erosion = .8f, Translucency = .9f, Billows = 2 });
    /// <summary>Draw the inside of the plane, under the transform of the plane.</summary>
    public void Draw(Scene scene, World world, Fly fly, Matrix4x4 at, in Sight sight)
    {
        Build(); var p = fly.Plane; float time1 = world.Tick - 1 + sight.Blend; var at1 = Stance.Mix(_was ??= Stands(world, fly), _now ??= _was, sight.Blend); void One(Mesh mesh, params Instance[] all) => scene.Batches.Add(new(mesh, all) { Id = "cockpit" }); void Whole(Piece piece, params Instance[] all) { One(piece.Rest, all); for (int k = 0; k < piece.Dressed.Count; k++) { var (name, shape) = piece.Dressed[k]; var look = Look(name); if (shape.Shading != look) piece.Dressed[k] = (name, shape = new Mesh(shape.Vertices, shape.Indices) { Shading = look }); One(shape, all); } } Instance I(Matrix4x4 m) => new(m * at, Vector4.One);
        Whole(_room!, I(Matrix4x4.Identity));
        var needles = new List<Instance>(); for (int n = 0; n < Dials.Length; n++) { var d = Dials[n]; void Hand(float turn, float size) => needles.Add(I(Matrix4x4.CreateScale(size, size, .06f) * Matrix4x4.CreateRotationZ(-turn * MathF.Tau) * Matrix4x4.CreateTranslation(d.X, d.Y, Board + .0118f + (size < d.Size ? .0036f : 0)))); Hand(at1.Needles[n * 2], d.Size); if (d.Second != null) Hand(at1.Needles[n * 2 + 1], d.Size * .62f); }
        fly.Mirror.Draw(scene, at, p, sight);
        // A key on a boot lace, for a door in Arkham.
        { var bob = at1.Bob; var side = Vector3.Normalize(Vector3.Cross(bob, Vector3.UnitZ)); var front = Vector3.Cross(side, bob); One(_charm!, I(new Matrix4x4(side.X, side.Y, side.Z, 0, -bob.X, -bob.Y, -bob.Z, 0, front.X, front.Y, front.Z, 0, Charm.X, Charm.Y, Charm.Z, 1))); }
        One(_needle!, [.. needles]); One(_bubble!, I(Matrix4x4.CreateTranslation(-.46f + at1.Slides * -.10f, -.066f, Board + .0112f)));
        // The ball of the horizon stays level behind its ring.
        One(_ball!, I(Matrix4x4.CreateTranslation(0, Math.Clamp(-at1.Nose * .11f, -.045f, .045f), 0) * Matrix4x4.CreateRotationZ(at1.Roll) * Matrix4x4.CreateTranslation(Horizon + new Vector3(0, 0, .0035f)))); One(_card!, I(Matrix4x4.CreateRotationY(MathF.PI + at1.Card + MathF.PI) * Matrix4x4.CreateTranslation(Compass)));
        // Column, wheels, levers and pedals.
        float lean = at1.Lean, roll = at1.Turn; var columns = new List<Instance>(); var wheels = new List<Instance>(); var pedals = new List<Instance>(); var hub = new Matrix4x4[2]; for (int k = 0; k < 2; k++) { float x = k == 0 ? -.56f : .56f; var tilt = Matrix4x4.CreateRotationX(-lean) * Matrix4x4.CreateTranslation(Foot + new Vector3(x, 0, 0)); columns.Add(I(tilt)); hub[k] = Matrix4x4.CreateRotationZ(roll) * Matrix4x4.CreateRotationX(-.18f) * Matrix4x4.CreateTranslation(0, .755f, .10f) * tilt; wheels.Add(I(hub[k])); foreach (float e in (float[])[-1, 1]) pedals.Add(I(Matrix4x4.CreateTranslation(x + e * .11f, -.44f, -5.13f + e * at1.Bank * .035f))); }
        Whole(_column!, [.. columns]); Whole(_wheel!, [.. wheels]); One(_pedal!, [.. pedals]); var levers = new Vector3[3]; var lever = new List<Instance>(); for (int k = 0; k < 3; k++) { var m = Matrix4x4.CreateRotationX(-at1.Levers[k]) * Matrix4x4.CreateTranslation(-.045f + k * .09f, -.155f, -4.77f); lever.Add(I(m)); levers[k] = Vector3.Transform(new(0, .145f, 0), m); } One(_lever!, [.. lever]);
        float stroke = at1.Pumps * (.5f + .5f * MathF.Sin(time1 * .35f)); var pump = Pump + new Vector3(0, .02f + .11f * stroke, 0); Whole(_pump!, I(Matrix4x4.CreateTranslation(pump)));
        // Hands. The left one stays on the wheel. The right one goes to what it works. The other man has his on the second wheel.
        float mine = fly.Pilot ? -1 : 1, rime = .10f + .5f * at1.Ice; if (fly.Pilot) Hands(scene, time1 / 60, at, hub[0], levers, pump, at1, rime); else if (fly.Helps) Guest(scene, time1 / 60, at, hub[1], pump, at1, rime);
        // The other man: his rig looks along +Z and has its feet at zero.
        var seat = Matrix4x4.CreateScale(Outfit.Of(fly.Mate).Tall) * Matrix4x4.CreateRotationY(MathF.PI) * Matrix4x4.CreateRotationX(-.05f) * Matrix4x4.CreateTranslation(-mine * (.56f - MathF.Max(.28f * at1.Near - .06f * at1.Shove, .20f * at1.Lay)), -.61f + .10f * at1.Near, -4.02f - .04f * at1.Near); bool comes = _mate == null; var mate = _mate ??= new(fly.Mate); if (Matrix4x4.Invert(seat, out var into)) { var wheel = hub[fly.Pilot ? 1 : 0]; // "Don't, sir." His hand lies on the arm of the player.
            var near = Grip(-1, wheel); if (at1.Near > .01f && fly.Pilot) near = Between(near, Grip(1, hub[0], .75f), at1.Near); mate.Hauls = at1.Near > .3f && !fly.Shoves; if (at1.Lay > .01f && fly.Pilot) near = Between(near, new Matrix4x4(0, 0, -1, 0, 0, 1, 0, 0, 1, 0, 0, 0, _arm.X, _arm.Y, _arm.Z, 1), at1.Lay * at1.Lay * (3 - 2 * at1.Lay)); mate.Reach = (near * into, Grip(1, wheel) * into); if (comes) for (int k = 0; k < 40; k++) Beside(world, fly); int since = scene.Batches.Count; mate.Draw(scene, seat * at, sight.Blend, Vector3.Distance(sight.Eye, Vector3.Transform(new(-mine * .56f, .5f, -3.9f), at))); if (at1.Near < .01f && at1.Lay < .01f) { var body = Vector3.Transform(new(-mine * .60f, .2f, -4.0f), at); Outlook.Hide(scene, since, body - new Vector3(.40f, .9f, .40f), body + new Vector3(.40f, .9f, .40f)); } }
        // Breath, and what it leaves on the glass.
        _breath.Clear(); if (scene.Lighting is { } light) { float time = time1 / 60; foreach (var (mouth, beat, off) in (ReadOnlySpan<(Vector3, float, float)>)[(new(mine * .56f, .50f, -4.30f), 3.4f, 0), (new(-mine * .48f, .44f, -4.10f), 2.9f, 1.3f)]) for (int k = 0; k < 9; k++) { float since = (time + off) % beat - k * .09f; if (since is < 0 or > 1.6f) continue; float share = since / 1.6f; var where = mouth + new Vector3(.03f * MathF.Sin(k * 2.1f) * (1 + share), -.03f + .10f * share, -.10f - .32f * MathF.Sqrt(share)); _breath.Add(new(Vector3.Transform(where, at), .07f + .26f * share, new(.80f, .84f, .90f), .055f * (1 - share), k * .11f, Wear: .4f + .5f * share, Start: light.EyeTime.W - since - .3f)); } _breath.Draw(scene); }
        float mist = .35f + .25f * MathF.Sin(time1 / 60 / 3.4f * MathF.Tau); _pane ??= Airframe.Glass(Planes.Glass(default)); var pane = Planes.Glass(new(Math.Clamp(.22f + .40f * p.Ice + .62f * fly.Rime, 0, 1), mist * (1 - fly.Rubs), 1, fly.Pilot ? fly.Hole : -fly.Hole)); scene.Batches.Add(new(new Mesh(_pane.Vertices, _pane.Indices) { Shading = pane }, [new(at, Vector4.One)]) { Passes = RenderPass.Transparent, Id = "panes" });
    }
    private readonly Mitts[] _mine = [new(true), new(false)];
    // Where a hand is on the ring, on its left (-1) or right side: its bar runs along the ring there.
    private static Matrix4x4 Grip(float side, Matrix4x4 hub, float from = 1.72f) { float a = side * from; return Matrix4x4.CreateRotationZ(-a) * Matrix4x4.CreateRotationZ(MathF.PI / 2 * side) * Matrix4x4.CreateTranslation(MathF.Sin(a) * .185f, MathF.Cos(a) * .165f, 0) * hub; }
    private static Matrix4x4 Between(Matrix4x4 a, Matrix4x4 b, float w) { Matrix4x4.Decompose(a, out _, out var qa, out var pa); Matrix4x4.Decompose(b, out _, out var qb, out var pb); return Matrix4x4.CreateFromQuaternion(Quaternion.Slerp(qa, qb, w)) * Matrix4x4.CreateTranslation(Vector3.Lerp(pa, pb, w)); }
    // The left hand stays on the wheel. The right one goes to what it works: a lever, the pump, the glass, a man. From one to the next it goes straight, and the fingers open on the way.
    private void Hands(Scene scene, float t, Matrix4x4 at, Matrix4x4 hub, Vector3[] levers, Vector3 pump, Stance now, float rime)
    {
        var left = Grip(-1, hub); var right = Grip(1, hub); string pose = "bar"; float w = 0, next = 0; var elbow = new Vector3(-.26f, -.08f, -4.02f);
        void Go(Vector3 place, Quaternion turn, string to, float share, Vector3 bend) { if (share <= .0005f) return; float s = share * share * (3 - 2 * share); if (s >= w) (pose, next, w) = (to, w, s); else next = MathF.Max(next, s); right = Between(right, Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(place), s) * Matrix4x4.CreateTranslation(0, .05f * MathF.Sin(s * MathF.PI), .03f * MathF.Sin(s * MathF.PI)); elbow = Vector3.Lerp(elbow, bend, s); }
        Go(levers[1], Quaternion.CreateFromAxisAngle(Vector3.UnitX, .30f), "knob", now.Reach, new(-.22f, -.05f, -4.02f));
        Go(pump + new Vector3(0, .06f, .02f), Quaternion.CreateFromAxisAngle(Vector3.UnitX, .25f), "bar", now.Pumps, new(-.22f, -.05f, -3.95f));
        Go(Airframe.Pane(.60f + .13f * MathF.Sin(t * 9), .44f + .10f * MathF.Sin(t * 4.5f + .6f)) + new Vector3(0, 0, .035f), Quaternion.CreateFromYawPitchRoll(.12f + .25f * MathF.Sin(t * 9), 1.05f, .15f * MathF.Sin(t * 9)), "push", now.Rubs, new(-.30f, .22f, -4.50f));
        Go(new(.16f, .30f, -4.36f), Quaternion.CreateFromYawPitchRoll(-1.2f, 1.2f, 0), "push", now.Shove, new(-.26f, .02f, -4.05f));
        _arm = Vector3.Lerp(right.Translation, elbow, .42f) + new Vector3(-.13f, .25f, .03f); _mine[0].Draw(scene, left * at, Vector3.Transform(new(-.86f, -.08f, -4.02f), at), frost: rime); _mine[1].Draw(scene, right * at, Vector3.Transform(elbow, at), "bar", pose, w - next, rime);
    }
    // The guest holds on to the second wheel, and his left hand does the work: it is the mirror of the pilot's right one.
    private void Guest(Scene scene, float t, Matrix4x4 at, Matrix4x4 hub, Vector3 pump, Stance now, float rime)
    {
        var left = Grip(-1, hub); var elbow = new Vector3(.26f, -.08f, -4.02f); string pose = "bar"; float w = 0, next = 0;
        void Go(Vector3 place, Quaternion turn, string to, float share, Vector3 bend) { if (share <= .0005f) return; float s = share * share * (3 - 2 * share); if (s >= w) (pose, next, w) = (to, w, s); else next = MathF.Max(next, s); left = Between(left, Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(place), s) * Matrix4x4.CreateTranslation(0, .05f * MathF.Sin(s * MathF.PI), .03f * MathF.Sin(s * MathF.PI)); elbow = Vector3.Lerp(elbow, bend, s); }
        Go(pump + new Vector3(0, .06f, .02f), Quaternion.CreateFromAxisAngle(Vector3.UnitX, .25f), "bar", now.Pumps, new(.20f, -.05f, -3.95f));
        var glass = Airframe.Pane(.60f + .13f * MathF.Sin(t * 9), .44f + .10f * MathF.Sin(t * 4.5f + .6f)); Go(glass with { X = -glass.X, Z = glass.Z + .035f }, Quaternion.CreateFromYawPitchRoll(-.12f - .25f * MathF.Sin(t * 9), 1.05f, -.15f * MathF.Sin(t * 9)), "push", now.Rubs, new(.30f, .22f, -4.50f));
        _mine[0].Draw(scene, left * at, Vector3.Transform(elbow, at), "bar", pose, w - next, rime); _mine[1].Draw(scene, Grip(1, hub) * at, Vector3.Transform(new(.86f, -.08f, -4.02f), at), frost: rime);
    }
    private static (World World, Fly Fly)? _sample; private static int _shown;
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Shows() { foreach (string act in (string[])["", "-flinch", "-point", "-grab", "-hand"]) Show.Add("cockpit" + act, (scene, tick) => Sample(scene, tick, act), 2.4f); }
    private static void Sample(Scene scene, float tick, string act)
    {
        if (_sample == null) { var world = new World(); var journey = new Journey(world); journey.Reset("pass:gap"); for (int i = 0; i < 400; i++) journey.Tick(journey.Guide()); _sample = (world, (Fly)world.Role); }
        var (w, fly) = _sample.Value; var at = Matrix4x4.CreateTranslation(0, 2.35f, 0); Planes.Draw(scene, at, PlaneLook.Flown, panes: false); if (act != "") { var man = fly.Cockpit; if (man._mate == null) { if (act == "-grab") man._shove = 1; if (act == "-hand") man._lay = 1; man.Draw(new Scene(), w, fly, at, new Sight(new(-.56f, 2.97f, -4.15f), -Vector3.UnitZ, 0, 1, [])); (man._act, man._acts, man._rest, _shown) = (act == "-hand" ? "fly" : "fly" + act, 0, 999, 0); if (act == "-hand") man._holds = 999; } for (; _shown < tick; _shown++) man.Beside(w, fly); }
        fly.Cockpit.Draw(scene, w, fly, at, new Sight(new(-.56f, 2.97f, -4.15f), -Vector3.UnitZ, tick, 1, []));
    }
}
