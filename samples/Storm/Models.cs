using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>The boat, the pier's timbers and the shore, all built in code.</summary>
internal static class Models
{
    private static readonly PbrMaterial Matte = new(Vector4.One, 0, 1), Coat = new(Vector4.One, 0, .8f), Metal = new(Vector4.One, .35f, .9f);
    public static PbrMaterial Glow(Vector3 color) => new(new(.02f, .02f, .02f, 1), 0, .6f, color);

    // The boat. Its hull follows Harbour.Hull, with the deck where that hull ends.

    private static readonly Vector3 Red = new(.5f, .045f, .025f), Anti = new(.035f, .05f, .075f), White = new(.78f, .76f, .7f), Cream = new(.74f, .66f, .48f),
        Teak = new(.42f, .25f, .13f), Dark = new(.03f, .03f, .035f), Yellow = new(.85f, .5f, .03f);

    public static float Deck(float x) => x < 0 ? .85f + .05f * x * x / 20 : .85f + .65f * Pow(x / 5, 1.7f);
    private static float Half(float x) => x < 0 ? 1.56f - .27f * (x * x / 20) : 1.56f * Pow(Max(1 - Pow(x / 5.08f, 2.4f), 0), .75f) + .02f;
    private static float Keel(float x) => x < 2.4f ? -.95f + .22f * Max(-x / 4.5f, 0) : -.95f + .75f * Pow((x - 2.4f) / 2.6f, 2);

    private static Vector3 Side(float u, float t, float side, float inset = 0)
    {
        // t runs from the rail to the keel, and the stem rakes back below the water.
        float x = -4.5f + 9.55f * u, rail = Deck(x) + .46f, y = float.Lerp(rail, Keel(x), t);
        float half = Half(x) * Pow(Max(1 - Pow(t, 3.2f), 0), .72f) * (1 + .05f * (1 - t));
        float rake = x > 1 ? (x - 1) / 4 : 0;
        return new(x - .95f * t * rake * rake, y, side * Max(half - inset, 0));
    }

    public static (Mesh Mesh, bool Glows)[] Boat()
    {
        Shapes paint = new(), wood = new(), iron = new(), window = new();
        foreach (float side in (ReadOnlySpan<float>)[-1, 1])
        {
            paint.Sheet(40, 22, (u, t) => Side(u, t, side), (u, t) =>
            {
                float y = Side(u, t, 1).Y;
                return y < .02f ? Anti : y < .13f ? White : t < .055f ? White : Red;
            }, new(9.5f, 2.6f), flip: side < 0);
            // The inside of the bulwark.
            paint.Sheet(30, 1, (u, t) => Side(u * .985f, t * .2f, side, .07f) with { Y = float.Lerp(Side(u * .985f, 0, 1).Y, Deck(-4.5f + 9.55f * u * .985f), t) }, (_, _) => Cream, new(9.5f, .5f), flip: side > 0);
            // The rail.
            for (int i = 0; i < 24; i++) wood.Tube(Side(i / 24f, 0, side, .03f), Side((i + 1) / 24f, 0, side, .03f), .055f, .055f, Teak, 6, false);
        }
        // The transom and the deck.
        for (int i = 0; i < 12; i++)
        {
            Vector3 a = Side(0, i / 12f, 1), b = Side(0, (i + 1) / 12f, 1);
            paint.Quad(b with { Z = -b.Z }, b, a, a with { Z = -a.Z }, a.Y < .1f ? Anti : Red, new(2, .2f));
        }
        for (int i = 0; i < 24; i++)
        {
            float x0 = -4.46f + 9.3f * i / 24, x1 = -4.46f + 9.3f * (i + 1) / 24, h0 = Half(x0), h1 = Half(x1);
            wood.Quad(new(x0, Deck(x0) + .01f, h0), new(x1, Deck(x1) + .01f, h1), new(x1, Deck(x1) + .01f, -h1), new(x0, Deck(x0) + .01f, -h0), Teak * 1.15f, new(.4f, 2 * h0));
        }
        // The wheelhouse: walls up to the sills, posts between the windows and a roof with an edge.
        const float back = -2.75f, front = -.65f, half = .92f, floor = .86f, sill = 1.95f, head = 2.72f;
        void Wall(Vector3 from, Vector3 to) => paint.Box((from + to) / 2, Vector3.Abs(to - from), Cream);
        Wall(new(back, floor, -half), new(front, sill, -half + .07f));
        Wall(new(back, floor, half - .07f), new(front, sill, half));
        Wall(new(front - .07f, floor, -half), new(front, sill, half));
        Wall(new(back, floor, -half), new(back + .07f, head, -.32f));
        Wall(new(back, floor, .32f), new(back + .07f, head, half));
        foreach (float z in (ReadOnlySpan<float>)[-half + .05f, half - .05f])
            foreach (float x in (ReadOnlySpan<float>)[back + .05f, -1.72f, front - .05f]) paint.Box(new(x, (sill + head) / 2, z), new(.1f, head - sill, .1f), Cream);
        foreach (float z in (ReadOnlySpan<float>)[-.3f, .3f]) paint.Box(new(front - .04f, (sill + head) / 2, z), new(.07f, head - sill, .07f), Cream);
        paint.Box(new((back + front) / 2 + .06f, head + .07f, 0), new(2.5f, .14f, 2.16f), White);
        wood.Box(new((back + front) / 2, sill + .01f, half + .02f), new(2.15f, .06f, .06f), Teak).Box(new((back + front) / 2, sill + .01f, -half - .02f), new(2.15f, .06f, .06f), Teak);
        // The helmsman in oilskins, with a sou'wester, at the wheel.
        var stand = new Vector3(-1.62f, floor, .05f);
        paint.Tube(stand, stand + new Vector3(0, .8f, 0), .2f, .24f, Yellow * .8f).Tube(stand + new Vector3(0, .75f, 0), stand + new Vector3(.02f, 1.42f, 0), .27f, .19f, Yellow)
            .Ball(stand + new Vector3(.04f, 1.6f, 0), new(.12f, .15f, .12f), new(.5f, .29f, .2f))
            .Tube(stand + new Vector3(.02f, 1.64f, 0), stand + new Vector3(.02f, 1.67f, 0), .23f, .19f, Yellow).Ball(stand + new Vector3(.02f, 1.69f, 0), new(.15f, .11f, .15f), Yellow)
            .Tube(stand + new Vector3(.05f, 1.32f, .2f), stand + new Vector3(.5f, 1.12f, .17f), .075f, .06f, Yellow).Tube(stand + new Vector3(.05f, 1.32f, -.2f), stand + new Vector3(.5f, 1.12f, -.17f), .075f, .06f, Yellow);
        wood.Ring(stand + new Vector3(.55f, 1.08f, 0), new(1, .4f, 0), .24f, .025f, Teak);
        // Mast, stays, derrick and the lamps.
        iron.Tube(new(.35f, Deck(.35f), 0), new(.35f, 6.1f, 0), .085f, .05f, Cream).Tube(new(.35f, 1.5f, 0), new(3.4f, 3.9f, 0), .05f, .035f, Cream)
            .Tube(new(.35f, 5.9f, 0), new(4.85f, 1.95f, 0), .014f, .014f, Dark, 5).Tube(new(.35f, 5.9f, 0), new(-4.3f, 1.4f, 0), .014f, .014f, Dark, 5)
            .Tube(new(.35f, 5.9f, 0), new(-.3f, 1.3f, 1.5f), .014f, .014f, Dark, 5).Tube(new(.35f, 5.9f, 0), new(-.3f, 1.3f, -1.5f), .014f, .014f, Dark, 5)
            .Tube(new(.35f, 5.6f, 0), new(3.4f, 3.9f, 0), .012f, .012f, Dark, 5)
            .Tube(new(-2.45f, head + .1f, -.6f), new(-2.45f, head + 1.05f, -.6f), .11f, .11f, Dark).Tube(new(-1.05f, head + .1f, 0), new(-1.05f, head + .32f, 0), .05f, .05f, Dark)
            .Tube(new(-1.2f, head + .42f, 0), new(-.86f, head + .4f, 0), .11f, .17f, Dark);
        // On deck: a hatch, a winch, two crates, a lifebuoy and tyres over the side.
        wood.Box(new(1.75f, Deck(1.7f) + .14f, 0), new(1.1f, .28f, 1.1f), Teak * .8f).Box(new(-3.5f, Deck(-3.5f) + .3f, .55f), new(.75f, .56f, .62f), Teak * 1.3f)
            .Box(new(-3.55f, Deck(-3.5f) + .25f, -.45f), new(.7f, .46f, .7f), Teak, Quaternion.CreateFromAxisAngle(Vector3.UnitY, .25f));
        iron.Tube(new(.95f, 1.15f, -.42f), new(.95f, 1.15f, .42f), .15f, .15f, Dark * 2).Box(new(3.9f, Deck(3.9f) + .16f, 0), new(.16f, .4f, .16f), Dark * 2);
        paint.Ring(new(-1.25f, 1.45f, half + .05f), Vector3.UnitZ, .27f, .065f, Red * 1.2f, White).Ring(new(-1.25f, 1.45f, -half - .05f), Vector3.UnitZ, .27f, .065f, Red * 1.2f, White);
        foreach (float side in (ReadOnlySpan<float>)[-1, 1])
            foreach (float x in (ReadOnlySpan<float>)[-3.3f, -.6f, 1.9f]) iron.Ring(new(x, .62f, side * (Half(x) + .1f)), new(0, .12f * side, side), .27f, .095f, Dark);
        window.Box(new(front - .5f, floor + 1.02f, 0), new(.5f, .03f, 1.2f), Vector3.One);
        return
        [
            (paint.Build(Coat, Paint.Worn, .35f), false), (wood.Build(Matte, Paint.Wood, .9f), false), (iron.Build(Metal, Paint.Worn, .5f), false),
            (window.Build(Glow(new(.5f, .28f, .1f))), true),
        ];
    }

    /// <summary>Lamps on the boat: place, color and size.</summary>
    public static readonly (Vector3 At, Vector3 Color, float Size)[] Lamps =
    [
        (new(.35f, 6.18f, 0), new(1, .86f, .6f), .1f), (new(-1.1f, 2.5f, 0), new(1, .62f, .28f), .09f),
        (new(-.75f, 2.98f, -1.02f), new(1, .05f, .02f), .07f), (new(-.75f, 2.98f, 1.02f), new(.03f, 1, .25f), .07f),
    ];

    // The pier

    private static Vector3 Tone(Harbour.Part part) => part switch
    {
        Harbour.Part.Pile => new(.2f, .16f, .12f), Harbour.Part.Beam => new(.29f, .22f, .16f), Harbour.Part.Deck => new(.38f, .31f, .24f),
        Harbour.Part.Wall => new(.36f, .13f, .08f), Harbour.Part.Roof => new(.12f, .13f, .15f), _ => new(.3f, .2f, .06f),
    };

    /// <summary>One mesh for each size of timber, with the pieces that use it.</summary>
    public static (Mesh Mesh, int[] Pieces)[] Pier()
    {
        var groups = new List<(Mesh, int[])>();
        foreach (var group in Enumerable.Range(0, Harbour.Pier.Pieces.Count).GroupBy(p =>
        {
            var low = new Vector3(float.PositiveInfinity);
            foreach (var point in Harbour.Pier.Pieces[p].Hull.Points) low = Vector3.Min(low, point);
            return (Harbour.Parts[p], Size: new Vector3(Round(-low.X, 3), Round(-low.Y, 3), Round(-low.Z, 3)) * 2);
        }))
        {
            var (part, size) = group.Key;
            var shape = new Shapes();
            if (part == Harbour.Part.Iron)
            {
                // Lattice instead of a solid block: four corner bars and diagonals.
                int longest = size.X > size.Y && size.X > size.Z ? 0 : size.Y > size.Z ? 1 : 2, a = (longest + 1) % 3, b = (longest + 2) % 3;
                Vector3 At(float along, float u, float v)
                {
                    var p = Vector3.Zero;
                    (p[longest], p[a], p[b]) = (along * size[longest] / 2, u * (size[a] / 2 - .04f), v * (size[b] / 2 - .04f));
                    return p;
                }
                int steps = Max(2, (int)Round(size[longest] / .8f));
                Span<(float, float)> corner = [(-1, -1), (1, -1), (1, 1), (-1, 1)];
                for (int c = 0; c < 4; c++)
                {
                    var (u, v) = corner[c];
                    var (s, t) = corner[(c + 1) % 4];
                    shape.Tube(At(-1, u, v), At(1, u, v), .055f, .055f, Tone(part), 6);
                    for (int k = 0; k < steps; k++)
                    {
                        float from = -1 + 2f * k / steps, to = -1 + 2f * (k + 1) / steps;
                        shape.Tube(k % 2 == 0 ? At(from, u, v) : At(from, s, t), k % 2 == 0 ? At(to, s, t) : At(to, u, v), .03f, .03f, Tone(part), 5, false);
                        shape.Tube(At(from, u, v), At(from, s, t), .03f, .03f, Tone(part), 5, false);
                    }
                }
            }
            else if (part == Harbour.Part.Pile) shape.Tube(new(0, -size.Y / 2, 0), new(0, size.Y / 2, 0), .3f, .28f, Tone(part), 12);
            else if (part == Harbour.Part.Deck)
            {
                // Loose planks across the deck.
                for (int k = 0; k < 5; k++)
                    shape.Box(new(size.X * ((k + .5f) / 5 - .5f), .012f * (k % 3 - 1), .05f * (k * 7 % 3 - 1)), new(size.X / 5 - .025f, size.Y, size.Z), Tone(part) * (.85f + .1f * (k * 3 % 4)));
            }
            else shape.Box(default, size, Tone(part));
            var mesh = part == Harbour.Part.Iron ? shape.Build(Metal, Paint.Worn, .6f) : shape.Build(Matte, Paint.Wood, part == Harbour.Part.Wall ? .55f : .7f);
            groups.Add((mesh, [.. group]));
        }
        return [.. groups];

        static int Max(int a, int b) => a > b ? a : b;
    }

    public static Mesh Drum() => new Shapes().Tube(new(0, -.6f, 0), new(0, .6f, 0), .42f, .42f, new(.45f, .09f, .04f), 18)
        .Ring(new(0, .2f, 0), Vector3.UnitY, .42f, .022f, new(.4f, .08f, .04f)).Ring(new(0, -.2f, 0), Vector3.UnitY, .42f, .022f, new(.4f, .08f, .04f))
        .Ring(new(0, .59f, 0), Vector3.UnitY, .41f, .022f, new(.4f, .08f, .04f)).Build(Metal, Paint.Worn, .8f);

    public static Mesh Buoy(bool red)
    {
        var color = red ? new Vector3(.5f, .03f, .02f) : new(.02f, .25f, .09f);
        var shape = new Shapes().Tube(new(0, -.45f, 0), new(0, .45f, 0), .75f, .72f, color, 18).Tube(new(0, -1.4f, 0), new(0, -.4f, 0), .2f, .3f, color * .5f);
        for (int i = 0; i < 4; i++)
        {
            float a = i * PI / 2;
            shape.Tube(new(.5f * Cos(a), .4f, .5f * Sin(a)), new(.14f * Cos(a), 2.05f, .14f * Sin(a)), .035f, .035f, color, 6);
        }
        return shape.Ring(new(0, 1.3f, 0), Vector3.UnitY, .3f, .03f, color).Tube(new(0, 2.02f, 0), new(0, 2.1f, 0), .22f, .22f, color).Build(Metal, Paint.Worn, .6f);
    }

    // The shore

    public static IEnumerable<Batch> Shore()
    {
        Batch Still(Mesh mesh) => new(mesh, [new(Matrix4x4.Identity, Vector4.One)]) { StaticTransforms = true };
        // The headland. Grass lies on what is nearly level.
        const float x0 = -90, x1 = 330, z0 = -150, z1 = -6;
        yield return Still(new Shapes().Sheet(210, 72, (u, v) =>
        {
            float x = float.Lerp(x0, x1, u), z = float.Lerp(z0, z1, v);
            return new(x, Harbour.Ground(x, z), z);
        }, (u, v) =>
        {
            float x = float.Lerp(x0, x1, u), z = float.Lerp(z0, z1, v), y = Harbour.Ground(x, z);
            float steep = Abs(Harbour.Ground(x, z + 1) - Harbour.Ground(x, z - 1)) + Abs(Harbour.Ground(x + 1, z) - Harbour.Ground(x - 1, z));
            var rock = new Vector3(.34f, .32f, .3f) * (.7f + .5f * Harbour.Noise(x * .2f, z * .2f));
            return y < 1.6f ? rock * .55f : Vector3.Lerp(new Vector3(.2f, .23f, .1f), rock, Math.Clamp(steep * .7f - .3f, 0, 1));
        }, new(x1 - x0, 2.2f * (z1 - z0))).Build(Matte, Paint.Rock, .11f));
        // Far off, the seabed goes on.
        yield return Still(new Shapes().Quad(new(-900, Harbour.SeaBed - .02f, 700), new(1100, Harbour.SeaBed - .02f, 700), new(1100, Harbour.SeaBed - .02f, -700), new(-900, Harbour.SeaBed - .02f, -700), new(.2f, .18f, .14f), new(2000, 1400)).Build(Matte));

        var stone = new Shapes();
        foreach (var mole in Harbour.Moles)
        {
            stone.Box(mole.Center, mole.HalfSize * 2, new(.5f, .48f, .45f));
            stone.Box(mole.Center with { Y = 2.95f, X = mole.Center.X + 3.6f }, new(.6f, .8f, mole.HalfSize.Z * 2), new(.52f, .5f, .47f));
        }
        yield return Still(stone.Build(Matte, Paint.Stone, .3f));
        for (int i = 0; i < Harbour.Rocks.Length; i++)
        {
            var rock = Harbour.Rocks[i];
            int seed = i * 17;
            var mesh = new Shapes().Sheet(36, 22, (u, v) =>
            {
                // Two views of the same noise keep the seam and the poles closed.
                var way = new Vector3(Cos(u * Tau) * Sin(v * PI), Cos(v * PI), Sin(u * Tau) * Sin(v * PI));
                float bumps = Harbour.Noise(way.X * 1.6f + seed, way.Z * 1.6f + way.Y * 1.3f) * .5f + Harbour.Noise(way.X * 4 + seed, way.Z * 4 - way.Y * 4) * .22f + Harbour.Noise(way.X * 10 + seed, way.Z * 10 + way.Y * 9) * .08f;
                return way * (rock.Z * (.62f + .75f * bumps)) * new Vector3(1.15f, .95f, 1);
            }, (_, v) => new Vector3(.25f, .24f, .225f) * (1.25f - .7f * v), new(6 * rock.Z, 3 * rock.Z)).Build(Matte, Paint.Rock, .22f);
            yield return new(mesh, [new(Matrix4x4.CreateTranslation(rock.X, -.3f, rock.Y), Vector4.One)]) { StaticTransforms = true };
        }
        // Armour stones at the feet of the moles.
        var armour = Geometry.Hull(Harbour.Rock(1.5f, 60), Matte);
        armour = new([.. armour.Vertices.Select(v => v with { UV = v.UV * .25f, Color = new(.3f, .29f, .27f, 1) })], armour.Indices) { Material = Matte, Maps = Paint.Rock, Uv1 = new Vector2[armour.Vertices.Length] };
        var stones = new List<Instance>();
        for (int i = 0; i < 46; i++)
        {
            bool south = i % 4 != 0;
            float along = i * 1.05f, z = south ? Harbour.SouthLight + 1.5f + along : Harbour.NorthLight - 1 - along * .3f;
            stones.Add(new(Matrix4x4.CreateScale(.7f + .5f * Harbour.Chance(i, 1)) * Matrix4x4.CreateFromYawPitchRoll(i * 1.9f, i * 2.7f, i) *
                Matrix4x4.CreateTranslation(Harbour.Mouth - 5.8f - 1.6f * Harbour.Chance(i, 2), -.2f + .7f * Harbour.Chance(i, 3), z), Vector4.One));
        }
        yield return new(armour, [.. stones]) { StaticTransforms = true };

        // The lighthouse on the north mole, and a small light on the south one.
        var tower = new Shapes();
        var foot = Light(0) with { Y = 2.6f };
        for (int i = 0; i < 5; i++)
            tower.Tube(foot + new Vector3(0, 2 * i, 0), foot + new Vector3(0, 2 * i + 2, 0), 1.75f - .16f * i, 1.59f - .16f * i, i % 2 == 0 ? White : Red, 24);
        tower.Tube(foot + new Vector3(0, 10, 0), foot + new Vector3(0, 10.25f, 0), 1.5f, 1.5f, Dark * 2, 24).Tube(foot + new Vector3(0, 11.9f, 0), foot + new Vector3(0, 12.8f, 0), 1.05f, .1f, Red, 24)
            .Ring(foot + new Vector3(0, 11, 0), Vector3.UnitY, 1.42f, .03f, Dark * 2);
        for (int i = 0; i < 8; i++)
        {
            var out1 = new Vector3(Cos(i * PI / 4), 0, Sin(i * PI / 4));
            tower.Tube(foot + out1 * .85f + new Vector3(0, 10.2f, 0), foot + out1 * .85f + new Vector3(0, 11.95f, 0), .04f, .04f, Dark * 2, 6)
                .Tube(foot + out1 * 1.42f + new Vector3(0, 10.2f, 0), foot + out1 * 1.42f + new Vector3(0, 11, 0), .025f, .025f, Dark * 2, 5);
        }
        var small = Light(1) with { Y = 2.6f };
        tower.Tube(small, small + new Vector3(0, 4.2f, 0), .7f, .5f, new(.03f, .3f, .1f), 16).Tube(small + new Vector3(0, 4.9f, 0), small + new Vector3(0, 5.3f, 0), .55f, .05f, new(.03f, .3f, .1f), 16);
        yield return Still(tower.Build(Coat, Paint.Worn, .3f));

        // Houses above the harbour, with lit windows.
        Shapes walls = new(), lit = new();
        for (int i = 0; i < 16; i++)
        {
            float x = 150 + 9.5f * i + 5 * Harbour.Chance(i, 11), z = -30 - 26 * Harbour.Chance(i, 12), y = Harbour.Ground(x, z) - .6f, turn = .5f * (Harbour.Chance(i, 13) - .5f);
            var q = Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn);
            Vector3 At(float a, float b, float c) => new Vector3(x, y, z) + Vector3.Transform(new(a, b, c), q);
            float tall = 4.4f + 1.6f * Harbour.Chance(i, 14);
            var color = new Vector3(.42f, .4f, .36f) * (.7f + .5f * Harbour.Chance(i, 15));
            walls.Box(At(0, tall / 2, 0), new(6.4f, tall, 5), color, q);
            foreach (float s in (ReadOnlySpan<float>)[-1, 1])
                walls.Box(At(0, tall + 1.15f, s * 1.45f), new(7, .2f, 3.9f), new(.1f, .1f, .12f), q * Quaternion.CreateFromAxisAngle(Vector3.UnitX, s * .68f));
            for (int k = 0; k < 4; k++)
                if (Harbour.Chance(i, 20 + k) > .35f) lit.Box(At(-1.7f + 3.4f * (k % 2), 1.6f + 2.1f * (k / 2), 2.52f), new(.8f, 1, .06f), Vector3.One, q);
        }
        yield return Still(walls.Build(Matte));
        yield return Still(lit.Build(Glow(new(1.5f, .78f, .28f))));
    }

    /// <summary>The lamps of the harbour mouth: north, then south.</summary>
    public static Vector3 Light(int index) => index == 0 ? new(Harbour.Mouth - 1.4f, 13.6f, Harbour.NorthLight - 2.6f) : new(Harbour.Mouth - 1.4f, 7.2f, Harbour.SouthLight + 2);
}
