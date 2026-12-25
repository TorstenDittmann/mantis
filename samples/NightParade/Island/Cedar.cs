using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Island;

/// <summary>
/// Japanese cedar. A straight trunk that stands on its roots like on a spread hand, bare up to a third or half of its height, and a narrow crown of branches that fall and rise again at their ends.
/// Every level of detail is built from the same numbers, so a tree keeps its outline when it changes from one to the next.
/// </summary>
/// <param name="Radius">Of the trunk at the height of a chest. What one bumps into has the same radius.</param>
/// <param name="Bare">Where the living crown begins, as a part of the height.</param>
internal sealed record Cedar(string Name, uint Seed, float Radius, float Height, float Bare, float Crown, int Branches, int Roots)
{
    // Of the forest, thin to thick, then a young tree with branches down to the ground, and last a giant that was old when the temple was built.
    public static readonly Cedar[] All =
    [
        new("cedar-slim", 3, .25f, 17, .46f, 1.75f, 44, 5), new("cedar", 5, .35f, 20, .42f, 2.3f, 54, 6), new("cedar-old", 9, .47f, 23.5f, .36f, 3.0f, 64, 7), new("cedar-young", 14, .055f, 4.2f, .06f, 1.05f, 34, 3),
        new("cedar-giant", 22, .95f, 30, .30f, 4.6f, 84, 9)
    ];
    public bool Young => Radius < .1f;

    /// <summary>Where the middle of the trunk stands at a height. Nothing that grows is quite straight.</summary>
    private Vector3 Core(float y) { float t = y / Height; return new(.012f * Height * Sin(t * 2.6f + Seed) * t, y, .010f * Height * Sin(t * 3.4f + Seed * 2) * t); }

    private float Thick(float y, float around)
    {
        float t = Math.Clamp(y / Height, 0, 1), body = Radius * (1.04f * Pow(1 - t, .82f) + .012f), foot = Exp(-Max(y, -.25f) / (Radius * 1.15f));
        // Roots run out from the foot, no two alike, and leave shallow flutes in the trunk far above.
        float wave = around * Roots + .9f * Sin(around * 2 + Seed) + Seed, ridge = Pow(.5f + .5f * Cos(wave), 1.7f) * (.65f + .35f * Sin(around * 3 + Seed * 1.7f));
        return body * (1 + foot * (.22f + 1.25f * ridge) + .045f * Cos(wave) * Exp(-y / 5) + .018f * Sin(around * 11 + y * .4f));
    }

    public Mesh Trunk(ShaderMaterial bark, int level)
    {
        var shape = new Shape(); float r = Radius, h = Height; int sides = Young ? level == 0 ? 7 : 4 : level switch { 0 => 26, 1 => 11, _ => 6 };
        float[] rows = Young ? [-.1f, .1f, 1, 2.4f, h * .93f] : level switch
        {
            0 => [-.35f, -.08f, .04f, .14f, .26f, .42f, .65f, 1, 1.6f, 2.6f, 4.2f, 6.5f, 9.5f, 13, h * .8f, h * .985f], 1 => [-.35f, .05f, .3f, .8f, 2.2f, 6, 11, h * .8f, h * .97f], _ => [-.3f, .35f, 1.6f, h * .5f, h * .95f]
        };
        // The bark repeats a whole number of times around, and as often along the trunk as keeps its fibres in proportion.
        float turns = Max(Round(Tau * r / .9f), 1), tall = 1.8f * Tau * r / (turns * .9f);
        shape.Grid(sides, rows.Length - 1, true, (i, j) =>
        {
            float a = i % sides * Tau / sides, y = rows[j], thick = Thick(y, a), rim = Thick(y, a + .2f) + Thick(y, a - .2f); var at = Core(Max(y, 0)) with { Y = y } + new Vector3(Cos(a), 0, Sin(a)) * thick;
            float hollow = Math.Clamp(1 - (rim / 2 - thick) / r * 1.6f, .3f, 1), ground = Math.Clamp(.35f + y * 1.5f, .35f, 1);
            return (at, new Vector4(hollow * ground, Young ? 0 : Exp(-Max(y, 0) / 1.5f), Math.Clamp(y / h, 0, 1), 1), new Vector2((float)i / sides * turns, -y / tall));
        });
        if (level == 0 && !Young) Stubs(shape, tall);
        if (level <= 1) foreach (var b in Limbs()) Limb(shape, b, level);
        return shape.Done(bark);
    }

    // Branches that died in the shade of the crown and broke off.
    private void Stubs(Shape shape, float tall)
    {
        var dice = new Dice(Seed * 31);
        for (int k = 0; k < 9; k++)
        {
            float y = Height * dice.Between(.13f, Bare + .02f), a = k * 2.4f + dice.Next(), thick = Thick(y, a), l = dice.Between(.12f, .75f), w = dice.Between(.014f, .028f); var way = Vector3.Normalize(new(Cos(a), dice.Between(-.25f, .2f), Sin(a))); var from = Core(y) + new Vector3(Cos(a), 0, Sin(a)) * thick * .9f;
            Tube(shape, [from, from + way * l * .55f, from + way * l + new Vector3(0, -.06f * l, 0)], [w * 1.7f, w, w * .5f], 4, new(.8f, .1f, .4f, 1), tall);
        }
    }

    private readonly record struct Branch(Vector3 Root, Vector3 Way, float Length, float Rise, float Fall, float High, uint Seed)
    {
        /// <summary>A place along the branch: out and up, down under its own weight, and up again at the end.</summary>
        public Vector3 At(float s) => Root + Way * (Length * s) + new Vector3(0, Length * (Rise * s - Fall * s * s + .42f * Fall * s * s * s * s), 0);
    }

    private IEnumerable<Branch> Limbs()
    {
        var dice = new Dice(Seed * 7 + 1);
        for (int k = 0; k < Branches; k++)
        {
            float u = (k + .5f) / Branches, t = Bare + (.975f - Bare) * Pow(u, .92f), y = t * Height, up = (t - Bare) / (1 - Bare), a = k * 2.39996f + .5f * dice.Around();
            float full = Pow(1 - up, .72f) * Math.Clamp(.55f + up * 3.2f, 0, 1), l = Crown * (full * dice.Between(.74f, 1.12f) + .10f); var way = new Vector3(Cos(a), 0, Sin(a));
            yield return new(Core(y) + way * Thick(y, a) * .55f, way, l, float.Lerp(.12f, 1.15f, up * up) + .12f * dice.Around(), float.Lerp(.72f, .30f, up), up, Seed * 100 + (uint)k);
        }
    }

    private static void Limb(Shape shape, Branch b, int level)
    {
        float w = .012f + .011f * b.Length; Vector4 c = new(.55f, 0, .6f, 1);
        if (level == 0) Tube(shape, [b.At(0), b.At(.3f), b.At(.62f), b.At(.95f)], [w, w * .8f, w * .5f, w * .15f], 3, c, 1.8f); else Tube(shape, [b.At(0), b.At(.7f)], [w, w * .4f], 3, c, 1.8f);
    }

    internal static void Tube(Shape shape, Vector3[] line, float[] wide, int sides, Vector4 color, float tall)
    {
        float run = 0; var runs = line.Select((p, i) => run += i == 0 ? 0 : Vector3.Distance(p, line[i - 1])).ToArray();
        shape.Grid(sides, line.Length - 1, true, (i, j) =>
        {
            var way = Vector3.Normalize(line[Math.Min(j + 1, line.Length - 1)] - line[Math.Max(j - 1, 0)]); var side = Vector3.Normalize(Vector3.Cross(way, Abs(way.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var up = Vector3.Cross(side, way); float a = -(i % sides) * Tau / sides;
            return (line[j] + (side * Cos(a) + up * Sin(a)) * wide[j], color, new Vector2((float)i / sides * .12f, runs[j] / tall));
        });
    }

    /// <summary>
    /// What the sun and the moon see: a thin trunk and two wedges for each branch, with gaps between them, so that light falls through the crown. Few triangles, because every tree in the light is drawn into several maps.
    /// </summary>
    public Mesh Shade()
    {
        var shape = new Shape(); shape.Grid(3, 1, true, (i, j) => { float a = i % 3 * Tau / 3, y = j == 0 ? -.3f : Height * .97f; return (Core(Max(y, 0)) with { Y = y } + new Vector3(Cos(a), 0, Sin(a)) * Radius * (j == 0 ? 1.15f : .08f), Vector4.One, default); });
        foreach (var b in Limbs()) { var side = new Vector3(-b.Way.Z, 0, b.Way.X); float wide = b.Length * .42f + .12f; Wedge(shape, b.At(.12f), b.At(.62f), side * wide); Wedge(shape, b.At(.48f), b.At(1.04f), side * -wide * .85f); }
        return shape.Plain();
    }

    /// <summary>A triangle that leans forward from a branch, seen from both sides.</summary>
    internal static void Wedge(Shape shape, Vector3 from, Vector3 to, Vector3 aside)
    {
        uint a = shape.Point(from, Vector3.UnitY, Vector4.One, default), b = shape.Point(to, Vector3.UnitY, Vector4.One, default), c = shape.Point(Vector3.Lerp(from, to, .8f) + aside, Vector3.UnitY, Vector4.One, default); if (Vector3.Cross(to - from, aside).Y > 0) shape.Face(a, b, c); else shape.Face(a, c, b);
    }

    // The two sprays of cedar on the sheet of leaves: their left, right, top and root.
    private static readonly Vector4[] Sprays = [new(.115f, .375f, .035f, .485f), new(.625f, .86f, .015f, .485f)];

    public Mesh Leaves(ShaderMaterial leaf, SurfaceMaps maps, int level)
    {
        var shape = new Shape(); int each = level switch { 0 => 10, 1 => 6, _ => 3 }; float size = (Young ? .62f : 1) * level switch { 0 => .95f, 1 => 1.18f, _ => 1.6f };
        foreach (var b in Limbs())
        {
            var dice = new Dice(b.Seed); int count = Math.Max((int)Round(each * Math.Clamp(b.Length / Crown * 1.25f, .45f, 1.15f)), 1);
            for (int q = 0; q < count; q++)
            {
                float s = count == 1 ? .55f : float.Lerp(level == 0 ? .30f : .42f, .93f, (float)q / (count - 1)); int side = q % 2 == 0 ? 1 : -1; bool last = q == count - 1;
                Vector3 at = b.At(s), ahead = Vector3.Normalize(b.At(s + .04f) - at), right = Vector3.Normalize(Vector3.Cross(ahead, Vector3.UnitY)), up = Vector3.Cross(right, ahead);
                // Sprays fan out to both sides and hang, only the last one goes on with the branch and points up a little.
                float fan = last ? .12f * dice.Around() : side * dice.Between(.55f, 1.0f), hang = last ? -.05f : -dice.Between(.15f, .55f) * (1 - .7f * b.High); var way = Vector3.Normalize(ahead * Cos(fan) + right * Sin(fan) + up * hang);
                float roll = dice.Around() * .75f + (last ? 0 : side * .35f), l = size * dice.Between(.72f, 1.1f) * (.68f + .32f * Min(b.Length / Crown, 1)) * (Young ? .8f : 1); var flat = Vector3.Normalize(Vector3.Cross(way, up)); var face = Vector3.Cross(flat, way); var across = flat * Cos(roll) + face * Sin(roll);
                Card(shape, at - way * l * .12f, way, across, l, Sprays[(int)(dice.Next() * 1.99f)], level == 0 ? 2 : 1, .16f * l, p =>
                {
                    var core = Core(p.Y); float far = Vector3.Distance(p, core) / (Crown * 1.05f); var outward = Vector3.Normalize(p - core + new Vector3(0, .35f, 0)); return (outward, Math.Clamp(.28f + .62f * far + .22f * b.High, .2f, 1));
                });
            }
        }
        // The leader at the very top.
        for (int q = 0; q < 3; q++) { float a = q * 2.1f + Seed; Card(shape, Core(Height * .955f), Vector3.Normalize(new(.10f * Cos(a), 1, .10f * Sin(a))), new(Cos(a), 0, Sin(a)), size * .95f, Sprays[q % 2], 1, 0, p => (Vector3.Normalize(new(Cos(a), .7f, Sin(a))), 1)); }
        return shape.Done(leaf, maps);
    }

    /// <summary>A card that is cut close to its spray, so that few empty pixels are drawn, and that bends under its weight.</summary>
    internal static void Card(Shape shape, Vector3 root, Vector3 way, Vector3 across, float length, Vector4 cut, int parts, float droop, Func<Vector3, (Vector3 Out, float Open)> light)
    {
        float ratio = (cut.Y - cut.X) / (cut.W - cut.Z), wide = length * ratio, middle = (cut.X + cut.Y) / 2, half = (cut.Y - cut.X) / 2; var normal = Vector3.Normalize(Vector3.Cross(way, across)); uint a = 0, b = 0;
        for (int j = 0; j <= parts; j++)
        {
            float t = (float)j / parts, w = parts == 1 ? 1 : j == 0 ? .42f : j == parts ? .86f : 1; var at = root + way * length * t - new Vector3(0, droop * t * t, 0); Vector3 l = at - across * wide * .5f * w, r = at + across * wide * .5f * w; float v = float.Lerp(cut.W, cut.Z, t);
            var (outward, open) = light(at); var n = Vector3.Normalize(outward + normal * (Vector3.Dot(normal, outward) < 0 ? -.55f : .55f)); float o = open * (.62f + .38f * t); Vector4 c = new(o, o, o, 1);
            uint p = shape.Point(l, n, c, new(middle - half * w, v)), q = shape.Point(r, n, c, new(middle + half * w, v)); if (j > 0) { shape.Face(a, b, p); shape.Face(b, q, p); } (a, b) = (p, q);
        }
    }
}
