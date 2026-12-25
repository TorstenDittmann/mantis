using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>What an expedition unloads and lives with: boxes, chests, petrol tins, a wireless, tables and stools. All of it is made here, and stands on its foot at the middle of its place.</summary>
internal static class Wares
{
    private static readonly Vector3 Deal = Maker.Tone(0xb09a78), Ash = Maker.Tone(0x9a7f5c), Iron = Maker.Tone(0x3c3a3a), Steel = Maker.Tone(0xa8acb0), Brass = Maker.Tone(0xb0883c), Stencil = Maker.Tone(0x1e1c1c), Green = Maker.Tone(0x465240), Red = Maker.Tone(0x7c2a20), Black = Maker.Tone(0x181818), Bone = Maker.Tone(0xd8cfb4);
    private static float Hash(int a, int b = 0) => Maker.Hash(a, b);
    private static Matrix4x4 At(float x, float y, float z, float turn = 0, float pitch = 0, float roll = 0) => Matrix4x4.CreateFromYawPitchRoll(turn, pitch, roll) * Matrix4x4.CreateTranslation(x, y, z);

    /// <summary>A box, a chest or a flat case with half its size, as <see cref="CampGround"/> stacks them.</summary>
    public static Maker Of(string thing, Vector3 half, int seed) => thing switch { "crate" => Crate(half, seed), "chest" => Chest(half, seed), _ => Flat(half, seed) };

    // Boards nailed to battens, a lid that does not quite fit, rope for the hands, and the marks of the ship.
    private static Maker Crate(Vector3 half, int seed)
    {
        var m = new Maker(); float x = half.X, z = half.Z, h = half.Y * 2; int rows = Math.Max(2, (int)(h / .16f)); float row = (h - .03f) / rows; const float t = .02f;
        for (int i = 0; i < rows; i++)
        {
            float y = .005f + (i + .5f) * row; var tone = Deal * (.55f + .35f * Hash(seed, i));
            foreach (float s in (ReadOnlySpan<float>)[-1, 1]) { float gap = .004f + .006f * Hash(seed + i, (int)s + 5); m.Beam(Finish.Planks, new(-x + .02f, y, s * (z - t / 2 - .02f)), new(x - .02f, y, s * (z - t / 2 - .02f)), row - gap, t, tone * (.9f + .2f * Hash(seed + i, (int)s + 9)), MathF.PI / 2).Beam(Finish.Planks, new(s * (x - t / 2 - .02f), y, -z + .045f), new(s * (x - t / 2 - .02f), y, z - .045f), row - gap, t, tone * .95f, MathF.PI / 2); }
        }
        int boards = Math.Max(3, (int)(z * 2 / .15f)); float wide = z * 2 / boards; for (int i = 0; i < boards; i++) { float b = -z + (i + .5f) * wide, lift = .004f * Hash(seed, i + 20); m.Beam(Finish.Planks, new(-x + .004f, h - .012f + lift, b), new(x - .006f * Hash(seed, i + 30), h - .012f, b), wide - .005f, .022f, Deal * (.6f + .35f * Hash(seed, i + 40))); }
        foreach (float a in (ReadOnlySpan<float>)[-1, 1]) foreach (float s in (ReadOnlySpan<float>)[-1, 1])
        {
            var c = new Vector3(a * (x - .05f), 0, s * (z - .010f)); m.Beam(Finish.Timber, c + new Vector3(0, .004f, 0), c + new Vector3(0, h - .026f, 0), .07f, .02f, Deal * (.5f + .2f * Hash(seed, (int)(a * 3 + s))), 0);
            for (int i = 0; i < rows; i++) foreach (float o in (ReadOnlySpan<float>)[-.017f, .017f]) m.Add(Finish.Iron, Solid.Cylinder(.0042f, .004f, 8), Matrix4x4.CreateRotationX(MathF.PI / 2) * Matrix4x4.CreateTranslation(c.X + o, .005f + (i + .5f) * row, c.Z + s * .011f), Iron); m.Add(Finish.Iron, Solid.Cylinder(.0042f, .003f, 8), Matrix4x4.CreateTranslation(a * (x - .035f), h, s * (z * .6f)), Iron);
        }
        foreach (float a in (ReadOnlySpan<float>)[-1, 1]) { float e = a * (x - .018f); m.Add(Finish.Rope, Solid.Tube(Curve.Through([new(e, h * .68f, -.09f), new(e + a * .025f, h * .64f, -.07f), new(e + a * .034f, h * .55f, 0), new(e + a * .025f, h * .64f, .07f), new(e, h * .68f, .09f)]), .009f, sides: 8), Matrix4x4.Identity, Maker.Tone(0xb8a888)); }
        // Stencilled by somebody in a hurry: a diamond, a number and an arrow that shows where up is.
        foreach (float s in (ReadOnlySpan<float>)[-1, 1])
        {
            void Bar(float ax, float ay, float bx, float by, float thick) { var a = new Vector2(ax, ay); var b = new Vector2(bx, by); var way = Vector2.Normalize(b - a); var side = new Vector2(-way.Y, way.X) * thick; m.Sheet(Finish.Ink, (u, v) => { var q = Vector2.Lerp(a, b, u) + side * ((v - .5f) * 2 * s); return new(q.X * s, h * .5f + q.Y, s * (z - .0185f)); }, new(.1f, .01f), 2, 1, Stencil); }
            float k = h * .24f, left = -x * .42f; Bar(left - k, 0, left, k, .006f); Bar(left, k, left + k, 0, .006f); Bar(left + k, 0, left, -k, .006f); Bar(left, -k, left - k, 0, .006f); Bar(left - k * .3f, -k * .3f, left, k * .35f, .006f); Bar(left, k * .35f, left + k * .3f, -k * .3f, .006f); Digits(m, Bar, x * .12f, -h * .10f, h * .2f, (int)(Hash(seed, 3) * 900) + 100);
        }
        return m;
    }
    // Numbers cut out of tin with a chisel, so every stroke stops short of the next one.
    private static readonly string[] Shapes = ["10 01 05 16 26|26 35 31 20 10", "02 20 26", "01 10 20 31 32 05 06|06 36", "01 10 20 31 32 23 13|23 34 35 26 16 05", "26 20 04 34", "30 00 03 23 34 35 26 16 05", "31 20 10 01 05 16 26 35 34 23 13 04", "00 30 31 16", "13 02 01 10 20 31 32 23 13|13 04 05 16 26 35 34 23", "32 23 13 02 01 10 20 31 35 26 16 05"];
    private static void Digits(Maker m, Action<float, float, float, float, float> bar, float x, float y, float high, int number)
    {
        float unit = high / 6, wide = high * .17f, t = high * .052f; if (number % 100 / 10 == 0) number += 40;
        foreach (char c in number.ToString())
        {
            foreach (string stroke in Shapes[c - '0'].Split('|')) { var at = stroke.Split(' ').Select(s => new Vector2(x + (s[0] - '0') * wide, y + (6 - (s[1] - '0')) * unit)).ToArray(); for (int i = 0; i + 1 < at.Length; i++) { var way = Vector2.Normalize(at[i + 1] - at[i]); var (a, b) = (at[i] - way * t * (i == 0 ? 0 : .6f), at[i + 1] + way * t * (i + 2 == at.Length ? 0 : .6f)); if (i == at.Length / 2 && at.Length > 4) a += way * t * 2.2f; bar(a.X, a.Y, b.X, b.Y, t); } }
            x += high * .72f;
        }
    }

    // Painted boards with iron on every corner, two straps of leather and a hasp.
    private static Maker Chest(Vector3 half, int seed)
    {
        var m = new Maker(); float x = half.X, z = half.Z, h = half.Y * 2, lid = h * .28f; var paint = Vector3.Lerp(Green, Maker.Tone(0x54493a), Hash(seed, 1)); m.Add(Finish.Enamel, Solid.RoundedBox(new(x * 2 - .02f, h - lid - .012f, z * 2 - .02f), .008f, 3), At(0, (h - lid) / 2, 0), paint).Add(Finish.Enamel, Solid.RoundedBox(new(x * 2 - .012f, lid - .006f, z * 2 - .012f), .014f, 3), At(0, h - lid / 2, 0), paint * .92f);
        foreach (float a in (ReadOnlySpan<float>)[-1, 1]) foreach (float s in (ReadOnlySpan<float>)[-1, 1]) foreach (float y in (ReadOnlySpan<float>)[.035f, h - .035f]) { m.Add(Finish.Iron, Solid.RoundedBox(new(.075f, .07f, .075f), .012f, 3), At(a * (x - .037f), y, s * (z - .037f)), Iron * 1.4f); foreach (float o in (ReadOnlySpan<float>)[-.018f, .018f]) m.Add(Finish.Iron, Solid.Sphere(.0045f, 8, 6), At(a * (x - .037f) + o, y + o * .6f, s * z), Iron * 2); }
        foreach (float a in (ReadOnlySpan<float>)[-1, 1])
        {
            float b = a * x * .52f; foreach (float s in (ReadOnlySpan<float>)[-1, 1]) m.Add(Finish.Leather, Solid.RoundedBox(new(.042f, h * .94f, .006f), .002f, 2), At(b, h * .5f, s * (z - .004f)), Maker.Tone(0x4a2e1c)); m.Add(Finish.Leather, Solid.RoundedBox(new(.042f, .006f, z * 2), .002f, 2), At(b, h + .001f, 0), Maker.Tone(0x4a2e1c)); m.Add(Finish.Brass, Solid.Torus(.026f, .0035f, 16, 6), Matrix4x4.CreateRotationX(MathF.PI / 2) * At(b, h * .58f, z + .002f), Brass);
            m.Add(Finish.Leather, Solid.Tube(Curve.Through([new(a * (x - .006f), h * .52f, -.09f), new(a * (x + .022f), h * .47f, -.05f), new(a * (x + .022f), h * .47f, .05f), new(a * (x - .006f), h * .52f, .09f)]), .011f, sides: 8), Matrix4x4.Identity, Maker.Tone(0x3c2416));
        }
        m.Add(Finish.Iron, Solid.RoundedBox(new(.05f, .11f, .006f), .002f, 2), At(0, h - lid - .005f, z - .004f), Iron * 1.6f).Add(Finish.Brass, Solid.RoundedBox(new(.045f, .04f, .016f), .005f, 3), At(0, h - lid - .055f, z + .004f), Brass); return m;
    }

    // A case for drills and rods: tin over wood, with a flat lid and clasps.
    private static Maker Flat(Vector3 half, int seed)
    {
        var m = new Maker(); float x = half.X, z = half.Z, h = half.Y * 2; var paint = Maker.Tone(0x50565a) * (.8f + .4f * Hash(seed)); m.Add(Finish.Enamel, Solid.RoundedBox(new(x * 2 - .01f, h * .7f - .004f, z * 2 - .01f), .01f, 3), At(0, h * .35f, 0), paint).Add(Finish.Enamel, Solid.RoundedBox(new(x * 2, h * .3f, z * 2), .014f, 3), At(0, h * .85f, 0), paint * 1.05f);
        for (int i = -1; i <= 1; i++) { m.Add(Finish.Steel, Solid.RoundedBox(new(.028f, .010f, z * 2 + .008f), .003f, 2), At(i * x * .7f, h, 0), Steel * .6f); m.Add(Finish.Steel, Solid.RoundedBox(new(.034f, .075f, .008f), .003f, 2), At(i * x * .7f, h * .7f, z + .001f), Steel * .8f); }
        foreach (float a in (ReadOnlySpan<float>)[-1, 1]) m.Add(Finish.Iron, Solid.Tube(Curve.Through([new(a * (x - .003f), h * .62f, -.06f), new(a * (x + .018f), h * .50f, -.055f), new(a * (x + .018f), h * .50f, .055f), new(a * (x - .003f), h * .62f, .06f)]), .005f, sides: 8), Matrix4x4.Identity, Iron); return m;
    }

    /// <summary>A square tin of petrol, four gallons, pressed out of thin sheet and dented.</summary>
    public static Maker Tin(int seed)
    {
        var m = new Maker(); const float w = .235f, h = .345f; var paint = Hash(seed) < .5f ? Red : Green; m.Add(Finish.Enamel, Solid.RoundedBox(new(w, h, w), .010f, 3), At(0, h / 2, 0), paint);
        foreach (float y in (ReadOnlySpan<float>)[.006f, h - .004f]) foreach (float s in (ReadOnlySpan<float>)[-1, 1]) m.Add(Finish.Enamel, Solid.RoundedBox(new(w + .008f, .010f, .008f), .003f, 2), At(0, y, s * w / 2), paint).Add(Finish.Enamel, Solid.RoundedBox(new(.008f, .010f, w + .008f), .003f, 2), At(s * w / 2, y, 0), paint);
        // The cross that is pressed into each side keeps it stiff.
        for (int k = 0; k < 4; k++) foreach (float d in (ReadOnlySpan<float>)[-1, 1]) m.Add(Finish.Enamel, Solid.Tube(Curve.Line(new(-.085f, h / 2 - d * .13f, w / 2), new(.085f, h / 2 + d * .13f, w / 2)), .005f, sides: 6), Matrix4x4.CreateRotationY(k * MathF.PI / 2), paint * 1.05f);
        m.Add(Finish.Brass, Solid.Cylinder(.024f, .022f, 24), At(.07f, h + .010f, .07f), Brass * .7f).Add(Finish.Steel, Solid.Tube(Curve.Through([new(-.075f, h, -.03f), new(-.06f, h + .035f, -.03f), new(.03f, h + .035f, -.03f), new(.045f, h, -.03f)]), .0045f, sides: 8), Matrix4x4.Identity, Steel * .7f); return m;
    }

    /// <summary>The wireless: an open rack of black panels with dials, two valves that glow, coils, a key and a pair of headphones.</summary>
    public static Maker Wireless()
    {
        var m = new Maker(); m.Add(Finish.Planks, Solid.RoundedBox(new(.62f, .025f, .32f), .004f, 2), At(0, .0125f, 0), Ash * .6f).Add(Finish.Enamel, Solid.RoundedBox(new(.58f, .34f, .012f), .004f, 2), At(0, .20f, .07f), Black); foreach (float s in (ReadOnlySpan<float>)[-1, 1]) m.Add(Finish.Planks, Solid.RoundedBox(new(.018f, .36f, .24f), .003f, 2), At(s * .30f, .205f, -.04f), Ash * .55f); m.Add(Finish.Planks, Solid.RoundedBox(new(.62f, .018f, .26f), .003f, 2), At(0, .392f, -.035f), Ash * .6f);
        foreach (var (x, y, r) in (ReadOnlySpan<(float, float, float)>)[(-.19f, .25f, .062f), (0, .25f, .062f), (.19f, .25f, .062f)])
        {
            m.Add(Finish.Brass, Solid.Cylinder(r + .006f, .008f, 40), Matrix4x4.CreateRotationX(MathF.PI / 2) * At(x, y, .078f), Brass).Add(Finish.Paper, Solid.Cylinder(r, .004f, 40), Matrix4x4.CreateRotationX(MathF.PI / 2) * At(x, y, .083f), Bone); for (int i = 0; i < 25; i++) { float a = -2.3f + i * 4.6f / 24; m.Add(Finish.Ink, Solid.Box(new(.0014f, i % 6 == 0 ? .013f : .007f, .0006f)), Matrix4x4.CreateTranslation(0, r * .86f, 0) * Matrix4x4.CreateRotationZ(-a) * At(x, y, .0854f), Stencil); }
            m.Add(Finish.Ink, Solid.Box(new(.002f, r * .8f, .001f)), Matrix4x4.CreateTranslation(0, r * .35f, 0) * Matrix4x4.CreateRotationZ(x * 6 + .4f) * At(x, y, .087f), Stencil).Add(Finish.Enamel, Solid.Turned([new(.001f, 0), new(.021f, 0), new(.022f, .004f), new(.018f, .022f), new(.001f, .024f)], 20), Matrix4x4.CreateRotationX(MathF.PI / 2) * At(x, .12f, .076f), Black);
        }
        foreach (float x in (ReadOnlySpan<float>)[-.12f, .10f]) m.Add(Finish.Glass, Solid.Turned([new(.002f, .115f), new(.018f, .108f), new(.030f, .085f), new(.030f, .05f), new(.018f, .02f), new(.017f, 0), new(.002f, 0)], 24), At(x, .435f, -.05f), Vector3.One).Add(Finish.Brass, Solid.Cylinder(.019f, .035f, 24), At(x, .418f, -.05f), Brass).Add(Finish.Flame, Solid.Tube(Curve.Through([new(-.006f, .03f, 0), new(-.004f, .07f, 0), new(.004f, .07f, 0), new(.006f, .03f, 0)]), .0009f, sides: 5), At(x, .435f, -.05f), Vector3.One * .25f);
        for (int i = 0; i < 16; i++) m.Add(Finish.Brass, Solid.Torus(.036f, .0028f, 28, 6), Matrix4x4.CreateRotationZ(MathF.PI / 2) * At(-.245f + i * .0065f + (i > 7 ? .33f : 0), .445f, -.05f), Brass * .9f);
        // The key, and the headphones where he has put them down.
        m.Add(Finish.Timber, Solid.RoundedBox(new(.07f, .014f, .13f), .003f, 2), At(.38f, .007f, .10f), Ash * .5f).Add(Finish.Brass, Solid.RoundedBox(new(.012f, .007f, .11f), .002f, 2), At(.38f, .034f, .10f, 0, .05f), Brass).Add(Finish.Enamel, Solid.Cylinder(.017f, .010f, 20), At(.38f, .044f, .155f), Black); foreach (float z in (ReadOnlySpan<float>)[.075f, .125f]) m.Add(Finish.Brass, Solid.Cylinder(.005f, .03f, 10), At(.38f, .02f, z), Brass);
        foreach (float s in (ReadOnlySpan<float>)[-1, 1]) m.Add(Finish.Enamel, Solid.Turned([new(.001f, 0), new(.034f, 0), new(.036f, .006f), new(.030f, .024f), new(.001f, .028f)], 28), At(-.44f + s * .055f, 0, .12f), Black); var band = new List<Vector3>(); for (int i = 0; i <= 14; i++) { float a = i / 14f * MathF.PI; band.Add(new(-.44f - MathF.Cos(a) * .062f, .018f + .012f * MathF.Sin(a), .12f - MathF.Sin(a) * .13f)); } m.Add(Finish.Steel, Solid.Tube(Curve.Through([.. band]), .0035f, sides: 6), Matrix4x4.Identity, Steel); return m;
    }

    /// <summary>Boards on crossed legs. Half its length and half its width, and how high.</summary>
    public static Maker Table(float x, float z, float high)
    {
        var m = new Maker(); int n = Math.Max(3, (int)MathF.Round(z * 2 / .16f)); float w = z * 2 / n; for (int i = 0; i < n; i++) m.Beam(Finish.Planks, new(-x - .01f * Hash(i, 5), high - .015f, -z + (i + .5f) * w), new(x + .012f * Hash(i, 6), high - .015f, -z + (i + .5f) * w), w - .005f, .03f, Deal * (.55f + .25f * Hash(i, 7)));
        foreach (float a in (ReadOnlySpan<float>)[-1, 1]) { float b = a * x * .78f; m.Beam(Finish.Timber, new(b, 0, -z * .9f), new(b, high - .05f, z * .8f), .055f, .032f, Ash * .7f).Beam(Finish.Timber, new(b + a * .035f, 0, z * .9f), new(b + a * .035f, high - .05f, -z * .8f), .055f, .032f, Ash * .75f).Beam(Finish.Timber, new(b, high - .05f, -z * .92f), new(b, high - .05f, z * .92f), .05f, .04f, Ash * .7f); } m.Beam(Finish.Timber, new(-x * .78f, high * .48f, 0), new(x * .78f, high * .48f, 0), .05f, .03f, Ash * .7f); return m;
    }
    public static Maker Stool()
    {
        var m = new Maker(); m.Add(Finish.Planks, Solid.RoundedBox(new(.36f, .03f, .30f), .008f, 3), At(0, .45f, 0), Deal * .7f); foreach (float a in (ReadOnlySpan<float>)[-1, 1]) foreach (float b in (ReadOnlySpan<float>)[-1, 1]) m.Beam(Finish.Timber, new(a * .19f, 0, b * .16f), new(a * .13f, .44f, b * .10f), .035f, .035f, Ash * .75f); foreach (float b in (ReadOnlySpan<float>)[-1, 1]) m.Beam(Finish.Timber, new(-.165f, .17f, b * .137f), new(.165f, .17f, b * .137f), .028f, .02f, Ash * .7f); return m;
    }
    /// <summary>A mug of tin, white with a blue rim, and what is left in it.</summary>
    public static Maker Mug()
    {
        var m = new Maker(); m.Add(Finish.Enamel, Solid.Turned([new(.002f, .004f), new(.036f, .004f), new(.039f, .008f), new(.041f, .078f), new(.043f, .081f), new(.040f, .083f), new(.037f, .078f), new(.036f, .012f), new(.002f, .010f)], 32), Matrix4x4.Identity, Maker.Tone(0xdedcd2)).Add(Finish.Enamel, Solid.Torus(.0415f, .0022f, 32, 6), At(0, .082f, 0), Maker.Tone(0x20304e)).Add(Finish.Enamel, Solid.Tube(Curve.Through([new(.040f, .066f, 0), new(.066f, .062f, 0), new(.068f, .034f, 0), new(.040f, .022f, 0)]), .0042f, sides: 8), Matrix4x4.Identity, Maker.Tone(0xdedcd2)).Add(Finish.Wet, Solid.Cylinder(.0365f, .003f, 28), At(0, .045f, 0), Maker.Tone(0x1c0e06)); return m;
    }
    /// <summary>A shovel for snow, lying with its blade along X.</summary>
    public static Maker Spade()
    {
        var m = new Maker(); m.Add(Finish.Timber, Solid.Tube(Curve.Through([new(-.52f, .035f, 0), new(0, .042f, 0), new(.24f, .035f, 0)]), .0155f, sides: 12), Matrix4x4.Identity, Ash * .9f).Beam(Finish.Timber, new(-.53f, .035f, -.06f), new(-.53f, .035f, .06f), .03f, .028f, Ash * .8f);
        m.Sheet(Finish.Steel, (u, v) => { float b = (v - .5f) * 2, w = .115f * (1 - .25f * MathF.Pow(u, 4)); return new(.20f + u * .32f, .012f + .022f * b * b + .022f * (1 - u), b * w); }, new(.32f, .23f), 14, 10, Steel * .8f); m.Add(Finish.Steel, Solid.Cylinder(.019f, .13f, 16), Matrix4x4.CreateRotationZ(MathF.PI / 2) * At(.17f, .037f, 0), Steel * .6f); return m;
    }
}
