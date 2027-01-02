using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Island;

/// <summary>
/// Japanese cedar. A straight trunk that stands on its roots like on a spread hand, bare up to a third or half of its height, and a narrow crown of branches that fall and rise again at their ends.
/// Every level of detail is built from the same numbers, so a tree keeps its outline when it changes from one to the next.
/// </summary>
/// <param name="Radius">Of the trunk at the height of a chest. What one bumps into has the same radius.</param>
/// <param name="Bare">Where the living crown begins, as a part of the height.</param>
/// <param name="Taper">How quickly the crown narrows upward: 1 for the spire of a young tree, less for the round head of an old one.</param>
/// <param name="Ragged">How much its branches differ. A storm has taken some of them.</param>
/// <param name="Broken">Where a storm broke the top off, as a part of the height.</param>
internal sealed record Cedar(string Name, uint Seed, float Radius, float Height, float Bare, float Crown, int Branches, int Roots, float Taper = .72f, float Ragged = .2f, float Broken = 1)
{
    // Of the forest, thin to thick, then a young tree with branches down to the ground, and a giant that was old when the temple was built.
    // Then those that a storm, the light or time has made different: one from the edge of the wood that is green down to its foot, one that lost its top and grew two new ones, and one that has died.
    public static readonly Cedar[] All =
    [
        new("cedar-slim", 3, .25f, 17, .40f, 2.0f, 42, 5, 1.0f, .15f), new("cedar", 5, .35f, 20, .37f, 2.8f, 52, 6, .80f, .24f), new("cedar-old", 9, .47f, 23.5f, .33f, 3.8f, 58, 7, .52f, .42f), new("cedar-young", 14, .055f, 4.2f, .06f, 1.20f, 34, 3),
        new("cedar-giant", 22, .95f, 30, .27f, 6.0f, 84, 9, .50f, .45f), new("cedar-edge", 27, .34f, 17, .035f, 3.6f, 74, 6, .92f, .22f), new("cedar-broken", 33, .45f, 22, .30f, 3.7f, 44, 7, .30f, .55f, .68f), new("cedar-dead", 38, .42f, 21, .26f, 2.7f, 26, 7, .60f, .60f, .84f)
    ];
    /// <summary>Young trees that stand between the old ones: the common one, a round one that has only just begun, and one that grew too fast in the shade.</summary>
    public static readonly Cedar[] Saplings = [All[3], new("cedar-seedling", 45, .042f, 2.5f, .02f, 1.05f, 22, 3, .50f, .40f), new("cedar-lanky", 58, .060f, 6.0f, .20f, 1.10f, 28, 3, 1.15f, .55f)];
    public const int Edge = 5, Broke = 6, Dead = 7;
    public bool Young => Radius < .1f;
    public bool Bones => Name == "cedar-dead";

    /// <summary>Where the middle of the trunk stands at a height. Nothing that grows is quite straight.</summary>
    internal Vector3 Core(float y) { float t = y / Height; return new(.020f * Height * Sin(t * 2.6f + Seed) * t, y, .016f * Height * Sin(t * 3.4f + Seed * 2) * t); }

    private float Thick(float y, float around)
    {
        float t = Math.Clamp(y / Height, 0, 1), body = Radius * (1.04f * Pow(1 - t, .82f) + .012f) * (1 + .07f * Sin(y / (Radius * 5.2f) + Seed * 1.3f)), foot = Exp(-Max(y, .12f) / (Radius * 1.45f));
        // Roots run out from the foot, no two alike, and leave shallow flutes in the trunk far above.
        float wave = around * Roots + .9f * Sin(around * 2 + Seed) + Seed, ridge = Pow(.5f + .5f * Cos(wave), 1.7f) * (.65f + .35f * Sin(around * 3 + Seed * 1.7f));
        return body * (1 + foot * (.24f + 1.70f * ridge) + .085f * Cos(wave) * Exp(-y / 7) + .018f * Sin(around * 11 + y * .4f));
    }

    /// <summary>Where each of the large roots goes: its angle, how far, how it winds, and to which side it forks. The two longest come first.</summary>
    private (float Angle, float Far, float Wave, float Swing, float Side)[] Holds => field ??= ((Func<(float, float, float, float, float)[]>)(() =>
    {
        const int Around = 180; var dice = new Dice(Seed * 53 + 7); float Ridge(int k) => Thick(.05f, k * Tau / Around) / Radius;
        return [.. Enumerable.Range(0, Around).Where(k => Ridge(k) > Ridge((k + Around - 1) % Around) && Ridge(k) >= Ridge((k + 1) % Around)).OrderByDescending(Ridge).Take(5).ToArray().Select((k, n) =>
            (k * Tau / Around, Radius * (n < 2 ? dice.Between(5.2f, 7.2f) : dice.Between(3.2f, 5.0f)), dice.Next() * Tau, dice.Between(.25f, .5f), n < 2 && dice.Next() < .5f ? 1f : -1f))];
    }))();

    /// <summary>The turn in which a tree keeps its roots out of a road that runs close by, where they would hang in the air over the ruts. The nearest one to its own, from 0 to 1.</summary>
    public float Aside(float x, float z, float scale, float turn)
    {
        float reach = Holds.Max(h => h.Far) * scale; if (Ahead.Off(x, z) > MathF.Min(reach, 11.5f) || Isle.RoadOff(x, z) > reach + 2) return turn; float best = turn, least = float.MaxValue;
        for (int k = 0; k < 24; k++)
        {
            float at = turn + (k + 1) / 2 * (k % 2 == 0 ? 1 : -1) / 24f, much = 0; at -= Floor(at);
            foreach (var h in Holds) foreach (float t in (float[])[.5f, .75f, .95f]) { float way = h.Angle + h.Swing * (Sin(h.Wave + t * 4.4f) - Sin(h.Wave)) * t - at * Tau, far = h.Far * t * scale; much += MathF.Max(0, 2.1f - Isle.RoadOff(x + Cos(way) * far, z + Sin(way) * far)); }
            if (much < least - .05f) (best, least) = (at, much); if (much <= 0) break;
        }
        return best;
    }

    /// <summary>
    /// The roots that grip the ground round the foot, each a large one that starts at a ridge of the trunk, winds, forks once and dives. They lie on the slope, while the tree itself stands upright, so they are a plant of their own at the same place.
    /// </summary>
    public Mesh Grip(ShaderMaterial bark, int level)
    {
        var shape = new Shape(); int bits = level switch { 0 => 10, 1 => 5, _ => 3 }, sides = level switch { 0 => 10, 1 => 5, _ => 3 };
        for (int n = 0; n < Math.Min(Holds.Length, level < 2 ? 5 : 3); n++)
        {
            var (a, far, wave, swing, fork) = Holds[n]; float from = Radius * .8f, thick = Radius * (n < 2 ? .56f : .42f);
            Vector3 At(float t) { float way = a + swing * (Sin(wave + t * 4.4f) - Sin(wave)) * t, out_ = from + (far - from) * t; return new(Cos(way) * out_, thick * (.85f * Exp(-t * 4) + .42f + .28f * Sin(wave + t * 7) * t) - thick * 2.3f * Easing.Smooth((t - .62f) / .38f), Sin(way) * out_); }
            void Root(Func<float, Vector3> at, float wide) { var line = new Vector3[bits + 1]; var w = new float[bits + 1]; for (int j = 0; j <= bits; j++) { float t = (float)j / bits; line[j] = at(t); w[j] = wide * (1.12f - 1.02f * t) * (level == 0 ? 1 + .13f * Sin(t * 17 + wave) * (1 - t) : 1); } if (level > 0) { Cedar.Tube(shape, line, w, sides, new(.95f, .50f, .1f, 1), 1.8f); return; }
                // Near by it has ribs like the trunk that it comes from, dark flanks where it lies in the earth, and moss on its back.
                float run = 0; var runs = line.Select((p, i) => run += i == 0 ? 0 : Vector3.Distance(p, line[i - 1])).ToArray();
                shape.Grid(sides, bits, true, (i, j) =>
                {
                    var way = Vector3.Normalize(line[Math.Min(j + 1, bits)] - line[Math.Max(j - 1, 0)]); var side = Vector3.Normalize(Vector3.Cross(way, Abs(way.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var up = Vector3.Cross(side, way); float turn = (i % sides) * Tau / sides, top = Sin(turn), rib = 1 + .17f * Cos(turn * 3 + wave + runs[j] * .55f);
                    return (line[j] - up * (w[j] * .22f) + (side * Cos(turn) * .92f + up * top * 1.12f) * w[j] * rib, new Vector4(Math.Clamp(.62f + .45f * top, .30f, 1) * (.72f + .28f * (rib > 1 ? 1 : 0)), .42f + .42f * Max(0, top), .1f, 1), new Vector2((float)i / sides * .72f, runs[j] / 1.1f));
                });
            }
            Root(At, thick); if (level < 2 && n < 2) { Vector3 start = At(.42f), end = At(.95f); var aside = new Vector3(-Sin(a), 0, Cos(a)) * (far * .34f * fork); Root(t => Vector3.Lerp(start, end, t) + aside * t * (1.3f - .3f * t), thick * .55f); }
        }
        return shape.Done(bark);
    }

    public Mesh Trunk(ShaderMaterial bark, int level)
    {
        var shape = new Shape(); float r = Radius, h = Height; int sides = Young ? level == 0 ? 5 : 3 : level switch { 0 => 2 * Roots, 1 => 7, _ => 4 };
        // Near by every edge runs along the back of a root or the groove between two, so few sides show all of them.
        var edges = new float[sides]; for (int i = 0; i < sides; i++) { edges[i] = i * Tau / sides; if (level > 0 || Young) continue; float low = -1.5f, high = Tau + 1.5f; for (int k = 0; k < 24; k++) { float a = (low + high) / 2; if (a * Roots + .9f * Sin(a * 2 + Seed) < i * PI) low = a; else high = a; } edges[i] = low; }
        float[] rows = Young ? [-.1f, .1f, h * .24f, h * .57f, h * .93f] : level switch
        {
            0 => [-1.3f, .02f, .18f, .42f, .85f, 1.7f, 3.4f, 6.2f, 10, h * .72f, h * .985f], 1 => [-1.3f, .15f, .8f, 3, 8, h * .97f], _ => [-.3f, 1.2f, h * .5f, h * .95f]
        };
        if (Broken < 1) { rows = [.. rows.Where(y => y < h * Broken - 1), h * Broken - .7f, h * Broken]; }
        // The bark repeats a whole number of times around, and as often along the trunk as keeps its fibres in proportion.
        float turns = Max(Round(Tau * r / .9f), 1), tall = 1.8f * Tau * r / (turns * .9f);
        shape.Grid(sides, rows.Length - 1, true, (i, j) =>
        {
            float a = edges[i % sides], y = rows[j]; bool torn = Broken < 1 && j == rows.Length - 1; if (torn) y += .9f * (.5f + .5f * Sin(a * 2 + Seed)) * (.6f + .4f * Sin(a * 5 + Seed)); float thick = Thick(y, a) * (torn ? .55f : 1), rim = Thick(y, a + .2f) + Thick(y, a - .2f); var at = Core(Max(y, 0)) with { Y = y } + new Vector3(Cos(a), 0, Sin(a)) * thick;
            float hollow = Math.Clamp(1 - (rim / 2 - thick) / r * 1.6f, .3f, 1), ground = Math.Clamp(.35f + y * 1.5f, .35f, 1);
            return (at, new Vector4(hollow * ground, Young ? 0 : Exp(-Max(y, 0) / 1.5f), Math.Clamp(y / h, 0, 1), 1), new Vector2((edges[i % sides] + (i == sides ? Tau : 0)) / Tau * turns, -y / tall));
        });
        if (level <= 1 && !Young) Stubs(shape, tall, level);
        // Higher up the leaves hide the wood of the branches.
        if (level <= 1 || Bones) foreach (var b in Limbs()) if (Bones || Young ? level == 0 || b.Seed % 2 == 0 : b.High < (level == 0 ? .55f : .22f)) Limb(shape, b, Bones ? level : 1);
        return shape.Done(bark);
    }

    // Branches that died in the shade of the crown. They hang, long and thin, most of them just below the green, and some have broken off short.
    private void Stubs(Shape shape, float tall, int level)
    {
        var dice = new Dice(Seed * 31); int many = Bare < .1f ? 0 : 6 + (int)(Radius * 11);
        for (int k = 0; k < many; k++)
        {
            float up = Pow(dice.Next(), .6f), y = Height * float.Lerp(.10f, Bare + .03f, up), a = k * 2.4f + dice.Next(), thick = Thick(y, a), l = (dice.Next() < .3f ? dice.Between(.10f, .35f) : dice.Between(.5f, 1.05f) * Crown * .62f * (.45f + .55f * up)), w = .014f + .015f * l; var way = Vector3.Normalize(new(Cos(a), dice.Between(-.10f, .22f), Sin(a))); var from = Core(y) + new Vector3(Cos(a), 0, Sin(a)) * thick * .9f;
            Vector3 At(float s) => from + way * l * s - new Vector3(0, l * .42f * s * s, 0); Vector4 grey = new(.85f, 0, .4f, 1); float fork = dice.Around();
            if (level == 1) { if (l > .5f) Tube(shape, [At(0), At(1)], [w * 1.5f, w * .5f], 3, grey, tall); continue; }
            Tube(shape, [At(0), At(1)], [w * 1.7f, w * .4f], 3, grey, tall); if (l < .9f) continue; var aside = new Vector3(-way.Z, -.35f, way.X) * (fork < 0 ? -1 : 1);
            Tube(shape, [At(.48f), At(.62f) + aside * l * .30f], [w * .8f, w * .25f], 3, grey, tall);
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
        float tip = .975f * Min(Broken, 1);
        for (int k = 0; k < Branches; k++)
        {
            float u = (k + .5f) / Branches, t = Bare + (tip - Bare) * Pow(u, .92f), y = t * Height, up = (t - Bare) / (1 - Bare), a = k * 2.39996f + .5f * dice.Around();
            // The lowest are shaded and short, except where light comes in from the side.
            float full = Pow(1 - up, Taper) * (Bare < .1f ? 1 : Math.Clamp(.50f + up * 3.2f, 0, 1)), l = Crown * (full * dice.Between(1 - .7f * Ragged - .12f, 1.06f + .5f * Ragged) + .10f); if (dice.Next() < Ragged * .30f) l *= .45f; var way = new Vector3(Cos(a), 0, Sin(a));
            yield return new(Core(y) + way * Thick(y, a) * .55f, way, l, float.Lerp(.12f, 1.15f, up * up) + .12f * dice.Around(), float.Lerp(.72f, .30f, up), up, Seed * 100 + (uint)k);
        }
        // Where the top broke off, the two branches below it have turned upward and want to be the top.
        if (Broken < 1 && !Bones) for (int k = 0; k < 7; k++)
        {
            bool first = k < 4; float a = (first ? .4f : 3.3f) + .28f * (k % 4 - 1.5f), y = Height * (Broken - .045f) - .5f * (first ? 0 : 1) + .3f * (k % 4); var way = new Vector3(Cos(a), 0, Sin(a)); float l = k is 0 or 4 ? 1.5f : 1.1f;
            yield return new(Core(y) + way * Thick(y, a) * .5f, way, l, (k is 0 or 4 ? 2.9f : 1.6f) * (first ? 1 : .72f), -.5f, 1, Seed * 100 + 900 + (uint)k);
        }
    }

    private static void Limb(Shape shape, Branch b, int level)
    {
        float w = .012f + .011f * b.Length; Vector4 c = new(.55f, 0, .6f, 1);
        if (level == 0) Tube(shape, [b.At(0), b.At(.42f), b.At(.92f)], [w, w * .7f, w * .15f], 3, c, 1.8f); else Tube(shape, [b.At(0), b.At(.7f)], [w, w * .4f], 3, c, 1.8f);
    }

    internal static void Tube(Shape shape, Vector3[] line, float[] wide, int sides, Vector4 color, float tall, float round = .12f)
    {
        float run = 0; var runs = line.Select((p, i) => run += i == 0 ? 0 : Vector3.Distance(p, line[i - 1])).ToArray();
        shape.Grid(sides, line.Length - 1, true, (i, j) =>
        {
            var way = Vector3.Normalize(line[Math.Min(j + 1, line.Length - 1)] - line[Math.Max(j - 1, 0)]); var side = Vector3.Normalize(Vector3.Cross(way, Abs(way.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var up = Vector3.Cross(side, way); float a = (i % sides) * Tau / sides;
            return (line[j] + (side * Cos(a) + up * Sin(a)) * wide[j], color, new Vector2((float)i / sides * round, runs[j] / tall));
        });
    }

    /// <summary>
    /// What the sun and the moon see: a thin trunk and two wedges for each branch, with gaps between them, so that light falls through the crown. Few triangles, because every tree in the light is drawn into several maps.
    /// </summary>
    /// <param name="close">Near the eye a wedge has too straight an edge. There each branch throws a row of twigs to both sides, longest in the middle.</param>
    public Mesh Shade(bool close = false)
    {
        var shape = new Shape(); shape.Grid(3, 1, true, (i, j) => { float a = i % 3 * Tau / 3, y = j == 0 ? -.3f : Height * .97f * Broken; return (Core(Max(y, 0)) with { Y = y } + new Vector3(Cos(a), 0, Sin(a)) * Radius * (j == 0 ? 1.15f : .08f), Vector4.One, default); });
        int k = 0; foreach (var b in Limbs())
        {
            float wide = Bones ? .10f : b.Length * .46f + .20f;
            if (close && !Bones)
            {
                var dice = new Dice(b.Seed); var side = new Vector3(-b.Way.Z, 0, b.Way.X); const int Twigs = 7;
                for (int n = 0; n < Twigs; n++)
                {
                    float t = .16f + .78f * n / Twigs, reach = wide * (.45f + .75f * Sin((.15f + .75f * n / Twigs) * PI)) * dice.Between(.65f, 1.1f); Vector3 from = b.At(t), to = b.At(Min(t + dice.Between(.13f, .22f), 1.03f)), tip = b.At(Min(t + .24f, 1.06f)) + side * (n % 2 == 0 ? reach : -reach) - new Vector3(0, reach * dice.Between(.05f, .35f), 0);
                    uint P(Vector3 p) => shape.Point(p, Vector3.UnitY, Vector4.One, default); uint a = P(from), c = P(tip), d = P(to); if (n % 2 == 0) shape.Face(a, d, c); else shape.Face(a, c, d);
                }
                continue;
            }
            Wedge(shape, b.At(.14f), b.At(1.03f), new Vector3(-b.Way.Z, 0, b.Way.X) * (k++ % 2 == 0 ? wide : -wide));
        }
        return shape.Plain();
    }

    /// <summary>A triangle that leans forward from a branch, seen from both sides.</summary>
    internal static void Wedge(Shape shape, Vector3 from, Vector3 to, Vector3 aside)
    {
        uint a = shape.Point(from, Vector3.UnitY, Vector4.One, default), b = shape.Point(to, Vector3.UnitY, Vector4.One, default), c = shape.Point(Vector3.Lerp(from, to, .8f) + aside, Vector3.UnitY, Vector4.One, default); if (Vector3.Cross(to - from, aside).Y > 0) shape.Face(a, b, c); else shape.Face(a, c, b);
    }

    // The boughs on their own sheet: left, right, top and root of the two seen from above, and of the two that hang, whose limb runs at a fifth of the width.
    private static readonly Vector4[] Flats = [new(.057f, .435f, .009f, .490f), new(.577f, .940f, .005f, .490f)], Hangs = [new(.044f, .381f, .509f, .990f), new(.543f, .897f, .509f, .990f)];

    /// <summary>A crown of whole boughs. Every branch carries one that hangs from it like a curtain, which is what one sees from the side, and some that lie on it, which is what the sky sees.</summary>
    public Mesh Leaves(ShaderMaterial leaf, SurfaceMaps maps, int level)
    {
        var shape = new Shape(); (Vector3, float) Light(Vector3 p, float high) { var core = Core(p.Y); float far = Vector3.Distance(p, core) / (Crown * 1.05f); return (Vector3.Normalize(p - core + new Vector3(0, .35f, 0)), Math.Clamp(.24f + .66f * far + .24f * high, .18f, 1)); }
        foreach (var b in Limbs())
        {
            var dice = new Dice(b.Seed); float least = Young ? .22f : .55f, l = Max(b.Length, least), wide = Young ? .8f : 1; if (level == 2 && b.Seed % 2 == 1) continue; int curtains = 1; if (level == 2) l *= 1.45f;
            for (int q = 0; q < curtains; q++)
            {
                var cut = Hangs[(int)(dice.Next() * 1.99f)]; var side = new Vector3(-b.Way.Z, 0, b.Way.X); float tilt = (q == 0 ? 1 : -1) * dice.Between(.10f, .55f), long_ = Max(1.14f, least / b.Length) * dice.Between(.92f, 1.10f), w = l * long_ * (cut.Y - cut.X) / (cut.W - cut.Z) * wide * 1.30f * (1 - .35f * b.High); var down = Vector3.Normalize(new Vector3(0, -Cos(tilt), 0) + side * Sin(tilt));
                // The curtain follows its branch, and is cut close to the needles: six corners near by, four further away.
                var ring = level == 0 ? Cuts.Of[cut].Six : Cuts.Of[cut].Four; uint first = (uint)shape.Points;
                foreach (var uv in ring)
                {
                    float s = float.Lerp(.02f, long_, (cut.W - uv.Y) / (cut.W - cut.Z)); var p = b.At(Math.Clamp(s, 0, 1)) + b.Way * (s - Math.Clamp(s, 0, 1)) * b.Length + down * w * ((uv.X - cut.X) / (cut.Y - cut.X) - .20f);
                    var (outward, open) = Light(p, b.High); shape.Point(p, Vector3.Normalize(outward + side * .35f * Sign(tilt)), new(open, open, open, 1), uv);
                }
                for (uint k = 2; k < ring.Length; k++) shape.Face(first, first + k, first + k - 1);
            }
            int count = level == 0 ? 3 : 1;
            for (int q = 0; q < count; q++)
            {
                bool last = q == count - 1; float s = last ? level > 0 ? .10f : .42f : .24f + .24f * q; int side = q % 2 == 0 ? 1 : -1; Vector3 at = b.At(s), ahead = Vector3.Normalize(b.At(s + .04f) - at), right = Vector3.Normalize(Vector3.Cross(ahead, Vector3.UnitY)), up = Vector3.Cross(right, ahead);
                float fan = last ? .12f * dice.Around() : side * dice.Between(.50f, .95f), hang = last ? -.04f : -dice.Between(.10f, .40f) * (1 - .7f * b.High), roll = dice.Around() * .55f; var way = Vector3.Normalize(ahead * Cos(fan) + right * Sin(fan) + up * hang); var flat = Vector3.Normalize(Vector3.Cross(way, up)); var face = Vector3.Cross(flat, way);
                float size = l * (level > 0 ? 1.1f : last ? .80f : dice.Between(.70f, .95f)) + (Young ? .06f : .16f); Card(shape, at - way * size * .06f, way, flat * Cos(roll) + face * Sin(roll), size, Flats[(int)(dice.Next() * 1.99f)], 1, .16f * size, p => Light(p, b.High), level == 0);
            }
        }
        // The leader at the very top.
        if (Broken >= 1) for (int q = 0; q < 3; q++) { float a = q * 2.1f + Seed, size = Young ? .55f : .7f + .22f * Crown; Card(shape, Core(Height * .985f - size * .8f), Vector3.Normalize(new(.10f * Cos(a), 1, .10f * Sin(a))), new Vector3(Cos(a), 0, Sin(a)) * .62f, size, Flats[q % 2], 1, 0, p => (Vector3.Normalize(new(Cos(a), .7f, Sin(a))), 1)); }
        return shape.Done(leaf, maps);
    }

    /// <summary>A card that is cut close to its spray, so that few empty pixels are drawn, and that bends under its weight.</summary>
    /// <param name="close">Six corners instead of four for a card that does not bend: two triangles more, and a fifth less to look at.</param>
    internal static void Card(Shape shape, Vector3 root, Vector3 way, Vector3 across, float length, Vector4 cut, int parts, float droop, Func<Vector3, (Vector3 Out, float Open)> light, bool close = false)
    {
        float ratio = (cut.Y - cut.X) / (cut.W - cut.Z), wide = length * ratio, middle = (cut.X + cut.Y) / 2, half = (cut.Y - cut.X) / 2; var normal = Vector3.Normalize(Vector3.Cross(way, across)); uint a = 0, b = 0;
        if (parts < 3 && Cuts.Of.TryGetValue(cut, out var trim))
        {
            // The light is asked at the same points as along a whole card, and lies between them in a line.
            Span<(Vector3 Normal, float Open)> lit = stackalloc (Vector3, float)[parts + 1]; for (int j = 0; j <= parts; j++) { float t = (float)j / parts; var (outward, open) = light(root + way * length * t - new Vector3(0, droop * t * t, 0)); lit[j] = (Vector3.Normalize(outward + normal * (Vector3.Dot(normal, outward) < 0 ? -.55f : .55f)), open * (.62f + .38f * t)); }
            var ring = parts == 2 || close ? trim.Six : trim.Four; uint first = (uint)shape.Points;
            foreach (var uv in ring)
            {
                float t = (cut.W - uv.Y) / (cut.W - cut.Z), on = Math.Clamp(t, 0, 1) * parts; int j = Math.Min((int)on, parts - 1); float o = float.Lerp(lit[j].Open, lit[j + 1].Open, on - j), sags = parts == 1 ? t : t * t;
                shape.Point(root + way * length * t + across * (wide * .5f * (uv.X - middle) / half) - new Vector3(0, droop * sags, 0), Vector3.Normalize(Vector3.Lerp(lit[j].Normal, lit[j + 1].Normal, on - j)), new(o, o, o, 1), uv);
            }
            shape.Face(first, first + 2, first + 1); shape.Face(first, first + 3, first + 2); if (ring.Length == 6) { shape.Face(first, first + 5, first + 3); shape.Face(first + 3, first + 5, first + 4); }
            return;
        }
        for (int j = 0; j <= parts; j++)
        {
            float t = (float)j / parts, w = parts == 1 ? 1 : j == 0 ? .42f : j == parts ? .86f : 1; var at = root + way * length * t - new Vector3(0, droop * t * t, 0); Vector3 l = at - across * wide * .5f * w, r = at + across * wide * .5f * w; float v = float.Lerp(cut.W, cut.Z, t);
            var (outward, open) = light(at); var n = Vector3.Normalize(outward + normal * (Vector3.Dot(normal, outward) < 0 ? -.55f : .55f)); float o = open * (.62f + .38f * t); Vector4 c = new(o, o, o, 1);
            uint p = shape.Point(l, n, c, new(middle - half * w, v)), q = shape.Point(r, n, c, new(middle + half * w, v)); if (j > 0) { shape.Face(a, b, p); shape.Face(b, q, p); } (a, b) = (p, q);
        }
    }
}
