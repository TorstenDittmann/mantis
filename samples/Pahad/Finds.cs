using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

internal enum Find { Balcony, Laundry, Swing, Jars, Lanterns, Shrine, Scarecrow, Yard, Rooftop, Ditch, Bank, Buffalo, Tea, Bells, Butter, Ferns }

/// <summary>
/// What happens when two pieces stand close together: each pair adds something of its own to the village. The first of
/// every kind goes into the player's book.
/// </summary>
internal static class Finds
{
    public const int Count = 16;
    private const float Close = 2.7f;

    public static string Name(Find find) => find switch
    {
        Find.Balcony => "Breakfast above the valley", Find.Laundry => "Laundry between friends", Find.Swing => "A swing for the children", Find.Jars => "Brass jars by the door",
        Find.Lanterns => "Lanterns down the lane", Find.Shrine => "A shrine on the roof", Find.Scarecrow => "A scarecrow in a topi", Find.Yard => "Goats in the yard",
        Find.Rooftop => "Flags to the rooftop", Find.Ditch => "Water finds its way", Find.Bank => "Marigolds on the bank", Find.Buffalo => "The buffalo's day off",
        Find.Tea => "Tea in the shade", Find.Bells => "Bells in the branches", Find.Butter => "A row of butter lamps", _ => "Ferns at the spring"
    };

    /// <summary>The piece that stands for a find in the book.</summary>
    public static Kind Picture(Find find) => find switch
    {
        Find.Balcony or Find.Laundry or Find.Yard => Kind.House, Find.Swing or Find.Tea or Find.Bells => Kind.Tree, Find.Jars or Find.Ferns => Kind.Tap, Find.Lanterns => Kind.Stall,
        Find.Shrine => Kind.Pagoda, Find.Rooftop or Find.Butter => Kind.Stupa, Find.Buffalo => Kind.Shed, _ => Kind.Field
    };

    private static Find? Pair(Kind a, Kind b)
    {
        if (a > b) (a, b) = (b, a);
        return (a, b) switch
        {
            (Kind.House, Kind.House) => Find.Laundry, (Kind.House, Kind.Tree) => Find.Swing, (Kind.House, Kind.Tap) => Find.Jars, (Kind.House, Kind.Stall) => Find.Lanterns,
            (Kind.House, Kind.Pagoda) => Find.Shrine, (Kind.House, Kind.Field) => Find.Scarecrow, (Kind.House, Kind.Shed) => Find.Yard, (Kind.House, Kind.Stupa) => Find.Rooftop,
            (Kind.Field, Kind.Field) => Find.Bank, (Kind.Field, Kind.Shed) => Find.Buffalo, (Kind.Tree, Kind.Stall) => Find.Tea,
            (Kind.Tree, Kind.Stupa) or (Kind.Tree, Kind.Pagoda) => Find.Bells, (Kind.Stupa, Kind.Stupa) or (Kind.Stupa, Kind.Pagoda) or (Kind.Pagoda, Kind.Pagoda) => Find.Butter,
            (Kind.Tree, Kind.Tap) => Find.Ferns, _ => null
        };
    }

    /// <summary>What a piece would start here: something new when there is a choice, and with the nearest neighbor.</summary>
    public static (Find Find, Piece? With)? Look(Kind kind, Vector2 at, int turn, IReadOnlyList<Piece> pieces, int known)
    {
        (Find, Piece?)? best = null;
        float far = float.PositiveInfinity;
        void Offer(Find find, Piece? with, float distance)
        {
            if ((known >> (int)find & 1) != 0) distance += 100;
            if (distance < far) (best, far) = ((find, with), distance);
        }
        foreach (var other in pieces)
        {
            float gap = Vector2.Distance(at, other.At) - Rules.Reach(kind) - Rules.Reach(other.Kind);
            if (gap < Close && Pair(kind, other.Kind) is { } find) Offer(find, other, gap);
        }
        if (kind == Kind.Field && Roads.Ditch(at) != null) Offer(Find.Ditch, null, 1);
        if (kind == Kind.House && Side(at, turn) != 0) Offer(Find.Balcony, null, 2);
        return best;
    }

    /// <summary>The side of a house where the ground falls away, or zero.</summary>
    public static int Side(Vector2 at, int turn)
    {
        float a = turn * PI / 4, floor = Rules.Ground(at, Rules.Reach(Kind.House)).High;
        Vector2 across = new Vector2(Cos(a), -Sin(a)) * 3.1f;
        float left = floor - Hill.Height(at - across), right = floor - Hill.Height(at + across);
        return Max(left, right) < 1.15f ? 0 : right > left ? 1 : -1;
    }

    // Each prop is built once around its own origin and hung on a piece, or strung between two.
    public static (Craft Solid, Craft? Cloth) Build(Piece piece)
    {
        var c = new Craft(piece.Id + 300);
        var cloth = new Craft(piece.Id + 900);
        var other = piece.With;
        var (house, partner) = other != null && other.Kind < piece.Kind ? (other, piece) : (piece, other);
        Matrix4x4 Stand(Piece p) => CreateRotationY(p.Angle) * CreateTranslation(p.At.X, p.Floor, p.At.Y);
        void String(Vector3 from, Vector3 to, Action<Vector3, int> each, float step, float sag)
        {
            c.With(Stuff.Wood, 0x4a3524);
            int count = Math.Max(3, (int)(Vector3.Distance(from, to) / step));
            Vector3 P(float t) => Vector3.Lerp(from, to, t) - new Vector3(0, 4 * sag * t * (1 - t), 0);
            for (int i = 0; i < count; i++) c.Beam(P(i / (float)count), P((i + 1f) / count), .022f, .022f, 0);
            for (int i = 1; i < count; i++) each(P(i / (float)count), i);
        }
        Vector3 Toward(Piece from, Piece to, float reach, float high)
        {
            var way = Vector2.Normalize(to.At - from.At) * reach;
            return new(from.At.X + way.X, from.Floor + high, from.At.Y + way.Y);
        }
        switch (piece.Find)
        {
            case Find.Balcony:
                using (c.Move(Stand(piece)))
                {
                    int s = Side(piece.At, piece.Turn) is var side && side == 0 ? 1 : side;
                    for (int i = 0; i < 9; i++)
                    {
                        c.With(Stuff.Wood, 0x8d6137, .15f);
                        c.Box(new(s * 3.45f, .4f, -1.7f + i * .34f), new(1.5f, .08f, .32f), .015f);
                    }
                    foreach (float z in (ReadOnlySpan<float>)[-1.8f, -.35f, 1.1f])
                    {
                        c.With(Stuff.Wood, 0x5a3622, .1f);
                        c.Beam(new(s * 4.12f, -2.6f, z), new(s * 4.12f, 1.28f, z), .13f);
                        c.Beam(new(s * 2.7f, -.9f, z), new(s * 4.1f, .3f, z), .1f);
                    }
                    c.Beam(new(s * 4.12f, 1.22f, -1.85f), new(s * 4.12f, 1.22f, 1.15f), .09f);
                    c.Beam(new(s * 4.12f, .82f, -1.85f), new(s * 4.12f, .82f, 1.15f), .06f);
                    foreach (float z in (ReadOnlySpan<float>)[-1.85f, 1.15f]) c.Beam(new(s * 2.7f, 1.22f, z), new(s * 4.12f, 1.22f, z), .08f);
                    c.With(Stuff.Wood, 0x9d6a3b);
                    c.Post(new(s * 3.5f, .44f, -.4f), .42f, .3f, 10);
                    c.With(Stuff.Gold, 0xc9c2b2);
                    c.Post(new(s * 3.42f, .86f, -.42f), .14f, .07f, 8, .05f);
                    foreach (float z in (ReadOnlySpan<float>)[-1.5f, .85f])
                    {
                        c.With(Stuff.Plaster, 0xa3532d);
                        c.Post(new(s * 3.95f, .44f, z), .22f, .1f, 8, .14f);
                        for (int i = 0; i < 9; i++)
                        {
                            c.With(Stuff.Leaf, i % 3 == 0 ? 0xffa41cu : 0x5d8a2c, .15f);
                            c.Ball(new(s * 3.95f + c.Wobble(.12f), .75f + c.Wobble(.1f), z + c.Wobble(.12f)), new(.07f), 5, 4);
                        }
                    }
                }
                break;
            case Find.Laundry:
                Models.Hanging(cloth, Toward(piece, other!, 1.9f, 3.05f), Toward(other!, piece, 1.9f, 3.05f));
                break;
            case Find.Rooftop:
                Models.Flags(cloth, Toward(partner!, house, .3f, 4.2f), Toward(house, partner!, .6f, 4.45f), .5f, .3f);
                break;
            case Find.Lanterns:
                String(Toward(house, partner!, 2.1f, 2.9f), Toward(partner!, house, 1.3f, 2.5f), (at, i) =>
                {
                    c.With(Stuff.Glow, i % 2 == 0 ? 0xff9a3cu : 0xff6a3a);
                    c.Ball(at - new Vector3(0, .2f, 0), new(.13f, .16f, .13f), 9, 6);
                    c.With(Stuff.Gold, 0xc9973a);
                    c.Ball(at - new Vector3(0, .37f, 0), new(.03f, .06f, .03f), 5, 4);
                }, .55f, .25f);
                break;
            case Find.Bells:
                String(Toward(piece, other!, .5f, piece.Kind == Kind.Tree ? 3.4f : 3.3f), Toward(other!, piece, .5f, other!.Kind == Kind.Tree ? 3.4f : 3.3f), (at, i) =>
                {
                    c.With(Stuff.Gold, 0xe0ad45);
                    using (c.Move(at.X, at.Y - .3f, at.Z)) c.Turn([new(.13f, 0), new(.1f, .06f), new(.075f, .16f), new(.03f, .22f), new(0, .24f)], 10);
                    c.Ball(at - new Vector3(0, .32f, 0), new(.03f), 5, 4);
                }, .5f, .35f);
                break;
            case Find.Shrine:
                using (c.Move(CreateTranslation(-.9f, 4.35f, -.3f) * Stand(house)))
                {
                    c.With(Stuff.Brick, 0x9d4431);
                    c.Box(new(0, .2f, 0), new(.9f, .5f, .7f), .03f);
                    c.With(Stuff.Glow, 0xffa84c);
                    c.Box(new(0, .24f, .36f), new(.26f, .3f, .02f), 0);
                    c.With(Stuff.Brick, 0xa8452c);
                    c.Turn([new(.95f, .42f), new(.98f, .48f), new(.3f, .86f), new(0, .9f)], 4, false, PI / 4);
                    c.Turn([new(.55f, .84f), new(.56f, .9f), new(.12f, 1.22f), new(0, 1.24f)], 4, false, PI / 4);
                    c.With(Stuff.Gold, 0xf0bd4f);
                    c.Turn([new(.1f, 1.2f), new(.12f, 1.3f), new(.04f, 1.42f), new(0, 1.62f)], 8);
                }
                break;
            case Find.Jars:
                using (c.Move(Stand(house)))
                    for (int i = 0; i < 5; i++)
                    {
                        c.With(Stuff.Gold, 0xd29a3e, .1f);
                        using (c.Move(.62f + i % 3 * .36f, .46f + i / 3 * .3f, 1.95f - i / 3 * .02f, 0, .17f)) c.Turn([new(.5f, 0), new(.95f, .45f), new(1, .8f), new(.5f, 1.3f), new(.45f, 1.5f), new(.66f, 1.62f), new(0, 1.55f)], 10);
                    }
                break;
            case Find.Scarecrow:
                using (c.Move(CreateTranslation(.6f, .1f, .1f) * Stand(partner!)))
                {
                    c.With(Stuff.Wood, 0x8a6238);
                    c.Post(default, 1.9f, .05f, 6);
                    c.Beam(new(-.75f, 1.35f, 0), new(.75f, 1.4f, 0), .07f);
                    c.With(Stuff.Cloth, 0x2f6fa8);
                    c.Turn([new(.34f, .78f), new(.22f, 1.35f), new(.1f, 1.55f)], 9, squash: .5f);
                    foreach (int s in (ReadOnlySpan<int>)[-1, 1]) c.Beam(new(s * .15f, 1.38f, 0), new(s * .68f, 1.36f, 0), .2f, .24f, .05f);
                    c.With(Stuff.Thatch, 0xd8b066);
                    c.Ball(new(0, 1.74f, 0), new(.17f, .19f, .17f), 9, 6);
                    c.With(Stuff.Cloth, 0xc8372d);
                    c.Turn([new(.18f, 1.8f), new(.18f, 1.93f), new(.12f, 2.02f), new(0, 2.05f)], 9);
                }
                break;
            case Find.Yard:
                Matrix4x4 Near(float turn, float reach) => CreateRotationY(turn) * CreateTranslation(Hill.On(house.Door + new Vector2(Cos(turn), Sin(turn)) * reach));
                using (c.Move(Near(piece.Id + .6f, .8f))) Models.Goat(c, 0, 0, 0, 0xe9e0cf, .85f);
                using (c.Move(Near(piece.Id + 3.4f, 1))) Models.Goat(c, 0, 0, 0, 0x6b4a33, .6f);
                break;
            case Find.Buffalo:
                using (c.Move(CreateRotationY(.7f) * CreateTranslation(-1.1f, -.12f, .4f) * Stand(house))) Models.Buffalo(c);
                break;
            case Find.Bank:
                for (int i = 0; i < 60; i++)
                {
                    // Both sides of the gap between the two terraces.
                    var way = Vector2.Normalize(other!.At - piece.At);
                    var at = (piece.At + other.At) / 2 + new Vector2(-way.Y, way.X) * c.Wobble(2.2f) + way * c.Wobble(.55f);
                    var foot = Hill.On(at);
                    float high = c.Next(.22f, .42f);
                    c.With(Stuff.Leaf, 0x4f7a2c, .2f);
                    c.Beam(foot, foot + new Vector3(c.Wobble(.05f), high, c.Wobble(.05f)), .05f);
                    c.With(Stuff.Leaf, i % 4 == 0 ? 0xe8571cu : 0xffa41c, .12f);
                    c.Ball(foot + new Vector3(0, high + .04f, 0), new(.12f, .09f, .12f), 7, 4);
                }
                break;
            case Find.Tea:
                for (int i = 0; i < 2; i++)
                {
                    var tree = house.Kind == Kind.Tree ? house : partner!;
                    float a = i * 2.2f + piece.Id;
                    var foot = Hill.On(tree.At + new Vector2(Cos(a), Sin(a)) * 1.55f);
                    using (c.Move(foot.X, foot.Y, foot.Z))
                    {
                        c.With(Stuff.Wood, 0x9d6a3b, .1f);
                        c.Post(new(0, -.2f, 0), .72f, .07f, 6);
                        c.Post(new(0, .5f, 0), .06f, .42f, 12);
                        for (int k = 0; k < 3; k++)
                        {
                            float b = k * Tau / 3 + a;
                            c.With(Stuff.Wood, 0x7a4c2b, .1f);
                            c.Post(new(Cos(b) * .72f, -.2f, Sin(b) * .72f), .5f, .15f, 8);
                            c.With(Stuff.Plaster, 0xf1e6d0);
                            c.Post(new(Cos(b) * .24f, .56f, Sin(b) * .24f), .1f, .045f, 7, .055f);
                        }
                    }
                }
                break;
            case Find.Butter:
                for (int i = 1; i < 10; i++)
                {
                    var foot = Hill.On(Vector2.Lerp(piece.Door, other!.Door, i / 10f), .02f);
                    c.With(Stuff.Stone, 0xb0a594);
                    c.Post(foot, .42f, .13f, 7, .1f);
                    c.With(Stuff.Gold, 0xd9a441);
                    c.Post(foot + new Vector3(0, .42f, 0), .08f, .06f, 8, .13f);
                    c.With(Stuff.Glow, 0xffb04c);
                    c.Ball(foot + new Vector3(0, .56f, 0), new(.045f, .09f, .045f), 6, 5);
                }
                break;
            case Find.Ferns:
                var tap = house.Kind == Kind.Tap ? house : partner!;
                using (c.Move(Stand(tap)))
                    for (int i = 0; i < 70; i++)
                    {
                        int plant = i % 7;
                        float a = c.Next(0, Tau);
                        var foot = new Vector3(plant < 4 ? -1.3f + plant * .85f : plant == 5 ? -1.45f : 1.45f, plant < 4 ? 2.02f : .1f, plant < 4 ? -.9f : -.1f);
                        c.With(Stuff.Leaf, 0x5f8f34, .22f);
                        c.Leaf(foot + new Vector3(Cos(a) * .22f, .16f + c.Wobble(.08f), Sin(a) * .22f), foot, .2f);
                    }
                break;
        }
        return (c, cloth.Triangles > 0 ? cloth : null);
    }

    /// <summary>The swing that hangs from a tree beside a house, with a child on it.</summary>
    public static Craft Swing()
    {
        var c = new Craft(1500);
        foreach (int s in (ReadOnlySpan<int>)[-1, 1])
        {
            c.With(Stuff.Thatch, 0xc9a768);
            c.Beam(new(s * .3f, 0, 0), new(s * .26f, -2.7f, 0), .035f);
        }
        c.With(Stuff.Wood, 0x7a4c2b);
        c.Box(new(0, -2.72f, 0), new(.72f, .06f, .26f), .015f);
        c.With(Stuff.Cloth, 0xd9447a);
        c.Turn([new(.17f, -2.68f), new(.15f, -2.4f), new(.1f, -2.22f), new(0, -2.2f)], 9, squash: .8f);
        foreach (int s in (ReadOnlySpan<int>)[-1, 1])
        {
            c.With(Stuff.Cloth, 0x39506b);
            c.Beam(new(s * .08f, -2.62f, .05f), new(s * .09f, -2.6f, .36f), .1f);
            c.Beam(new(s * .09f, -2.6f, .36f), new(s * .09f, -2.86f, .5f), .085f);
            c.With(Stuff.Skin, 0x9a6440);
            c.Beam(new(s * .13f, -2.3f, 0), new(s * .27f, -2.08f, .02f), .055f);
        }
        c.Ball(new(0, -2.07f, 0), new(.095f, .115f, .1f), 9, 6);
        c.With(Stuff.Skin, 0x1d1512);
        c.Ball(new(0, -2.02f, -.03f), new(.105f, .1f, .108f), 9, 6);
        return c;
    }
}
