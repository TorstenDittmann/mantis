using System.Numerics;
using static System.MathF;

namespace MantisProject;

internal enum Kind { House, Field, Tree, Tap, Stall, Shed, Stupa, Pagoda }

/// <summary>A piece on offer. Gold cards are gifts and stay until they are used.</summary>
internal readonly record struct Card(Kind Kind, bool Gold = false);

/// <summary>One thing the player has built, with everything needed to take it back.</summary>
internal sealed class Piece
{
    public required Kind Kind { get; init; }
    public required int Id { get; init; }
    public required Vector2 At { get; init; }
    /// <summary>Eighths of a turn.</summary>
    public required int Turn { get; init; }
    public required int Tick { get; init; }
    public float Floor { get; init; }
    public int Marigolds { get; init; }
    public int People { get; init; }
    /// <summary>For a field near the stream: the line its water takes, from the stream down.</summary>
    public Vector2[]? Ditch { get; init; }
    /// <summary>The way from the door to the door of <see cref="Toward"/>, or to the old tree when that is null.</summary>
    public Vector2[] Road { get; set; } = [];
    public Piece? Toward { get; set; }

    /// <summary>What this piece and its neighbor made of each other.</summary>
    public Find? Find { get; init; }
    public Piece? With { get; init; }
    /// <summary>The first of its kind.</summary>
    public bool New { get; init; }

    // What the player had before, for taking the piece back.
    public Card[] HandBefore { get; init; } = [];
    public int KnownBefore { get; init; }
    public int GiftsBefore { get; init; }
    public int DrawnBefore { get; init; }
    public int LandsBefore { get; init; }

    public float Angle => Turn * PI / 4;
    public Vector2 Out => new(Sin(Angle), Cos(Angle));
    public Vector2 Door => At + Out * (Rules.Reach(Kind) + .35f);
}

/// <summary>Where a piece may stand and how much the village likes it there.</summary>
internal static class Rules
{
    public static float Reach(Kind kind) => kind switch { Kind.Field => 3, Kind.Tree => 1.5f, Kind.Tap => 1.8f, Kind.Stall => 1.7f, Kind.Shed => 2.4f, Kind.House => 2.5f, _ => 2.7f };

    public static string Name(Kind kind) => kind switch
    {
        Kind.House => "Hill house", Kind.Field => "Rice field", Kind.Tree => "Pipal tree", Kind.Tap => "Stone tap", Kind.Stall => "Momo stall",
        Kind.Shed => "Goat shed", Kind.Stupa => "Stupa", _ => "Temple"
    };

    public static (float Low, float High) Ground(Vector2 at, float reach)
    {
        float low = Hill.Height(at), high = low;
        for (int i = 0; i < 12; i++)
        {
            float a = i * PI / 6, h = Hill.Height(at + new Vector2(Cos(a), Sin(a)) * reach * (i % 2 == 0 ? .95f : .6f));
            (low, high) = (Min(low, h), Max(high, h));
        }
        return (low, high);
    }

    /// <summary>Why a piece cannot stand here, or null when it can.</summary>
    public static string? Refuse(Kind kind, Vector2 at, int lands, IReadOnlyList<Piece> pieces)
    {
        float reach = Reach(kind);
        if (Hill.Inside(lands, at) < reach * .55f) return "The mist still hides this";
        if (Hill.ToStream(at.X, at.Y) < reach + 1.9f) return "Too close to the water";
        if (Vector2.Distance(at, Hill.Heart) < reach + 4.3f) return "Leave room around the old tree";
        foreach (var other in pieces)
            if (Vector2.Distance(at, other.At) < (reach + Reach(other.Kind)) * .97f) return "There is no room";
        if (Vector2.Distance(at, new(Hill.StreamX(Hill.BridgeZ), Hill.BridgeZ)) < reach + 4) return "The bridge needs its way free";
        var (low, high) = Ground(at, reach);
        return high - low > 2.35f ? "Too steep here" : null;
    }

    /// <summary>The marigolds a piece would earn, and the best reason for them.</summary>
    public static (int Marigolds, string Why) Judge(Kind kind, Vector2 at, IReadOnlyList<Piece> pieces)
    {
        int Near(Kind other, float within) => pieces.Count(p => p.Kind == other && Vector2.Distance(p.At, at) < within);
        int points = 1;
        string why = "Something new";
        void Add(int more, string because)
        {
            if (more <= 0) return;
            points += more;
            why = because;
        }
        float water = Hill.ToStream(at.X, at.Y), heart = Vector2.Distance(at, Hill.Heart);
        switch (kind)
        {
            case Kind.House:
                why = "A home with room around it";
                Add(heart < 11 ? 1 : 0, "In the shade of the old tree");
                Add(Math.Min(Near(Kind.House, 9.5f), 2), "Good neighbors");
                Add(Near(Kind.Tap, 11) > 0 ? 1 : 0, "Water is close by");
                break;
            case Kind.Field:
                why = "Dry rice for the hungry months";
                Add(Math.Min(Near(Kind.Field, 9), 2), "Terrace beside terrace");
                Add(water < 15 ? 2 : 0, "The stream will fill it");
                break;
            case Kind.Tree:
                why = "Shade for whoever rests here";
                Add(Math.Min(Near(Kind.House, 9), 2), "Shade for the neighbors");
                Add(Near(Kind.Stupa, 9) + Near(Kind.Pagoda, 9) > 0 ? 2 : 0, "Every temple wants its tree");
                break;
            case Kind.Tap:
                why = "Cold water from the hill";
                Add(water < 11 ? 1 : 0, "The spring runs strong here");
                Add(Math.Min(Near(Kind.House, 11), 2), "No more carrying water");
                break;
            case Kind.Stall:
                why = "Steam on a quiet corner";
                Add(heart < 11 ? 1 : 0, "Everybody passes the old tree");
                Add(Math.Min(Near(Kind.House, 11), 3), "Hungry neighbors");
                break;
            case Kind.Shed:
                why = "The goats like the view";
                Add(Near(Kind.House, 9) > 0 ? 1 : 0, "Milk before breakfast");
                Add(Math.Min(Near(Kind.Field, 10), 2), "Good for the fields");
                break;
            case Kind.Stupa:
                (points, why) = (2, "The eyes look over the valley");
                Add(Near(Kind.Tree, 9) > 0 ? 1 : 0, "Flags between the leaves");
                Add(Hill.Height(at) > 9 ? 2 : 0, "The wind carries its prayers");
                break;
            default:
                (points, why) = (2, "Bells in the morning");
                Add(Math.Min(Near(Kind.House, 12), 2), "The whole lane comes to pray");
                Add(Hill.Height(at) > 9 ? 2 : 0, "High above the roofs");
                break;
        }
        return (Math.Min(points, 5), why);
    }

    public static int People(Kind kind, int id) => kind switch { Kind.House => 3 + id % 3, Kind.Stall or Kind.Shed => 1, _ => 0 };
}

/// <summary>Finds footpaths that go around houses and cross the stream by the bridge.</summary>
internal static class Roads
{
    public static readonly Vector2 Seat = Hill.Heart + new Vector2(0, 4.9f);
    private static readonly Vector2 Middle = new(Hill.StreamX(Hill.BridgeZ), Hill.BridgeZ), West = Middle - new Vector2(3.7f, 0), East = Middle + new Vector2(3.7f, 0);
    public static readonly Vector3 Deck = new(Middle.X, Max(Hill.Height(Middle - new Vector2(3, 0)), Hill.Height(Middle + new Vector2(3, 0))) + .06f, Middle.Y);

    /// <summary>The height a foot stands on, bridge included.</summary>
    public static float Foot(Vector2 at)
    {
        float ground = Hill.Height(at), along = at.X - Deck.X;
        return Abs(at.Y - Deck.Z) < 1 && Abs(along) < 3.2f ? Max(ground, Deck.Y + .15f + .32f * Sin(PI * (along + 3.1f) / 6.2f)) : ground;
    }

    /// <summary>Lay every path again, because a new house can stand on an old one.</summary>
    public static void Join(IReadOnlyList<Piece> pieces)
    {
        foreach (var piece in pieces) Connect(piece, pieces);
    }

    /// <summary>The path a piece would get here.</summary>
    public static Vector2[] Preview(Kind kind, Vector2 at, int turn, IReadOnlyList<Piece> pieces)
    {
        var piece = new Piece { Kind = kind, Id = int.MaxValue, At = at, Turn = turn, Tick = 0 };
        Connect(piece, pieces);
        return piece.Road;
    }

    private static void Connect(Piece piece, IReadOnlyList<Piece> others)
    {
        // Join the nearest door, but never lead a neighbour in a circle: older pieces come first.
        Piece? toward = null;
        float best = Length(piece.Door, Seat) * .8f;
        foreach (var other in others)
            if (other.Id < piece.Id && other.Kind is not (Kind.Field or Kind.Tree) && Length(piece.Door, other.Door) is var far && far < best) (best, toward) = (far, other);
        piece.Toward = toward;
        piece.Road = Find(piece.Door, toward?.Door ?? Seat, others, piece);
    }

    private static bool Beyond(Vector2 at) => at.X > Hill.StreamX(at.Y);
    private static float Length(Vector2 a, Vector2 b) => Beyond(a) == Beyond(b) ? Vector2.Distance(a, b)
        : Beyond(a) ? Vector2.Distance(a, East) + 7.4f + Vector2.Distance(West, b) : Vector2.Distance(a, West) + 7.4f + Vector2.Distance(East, b);

    private static Vector2[] Find(Vector2 a, Vector2 b, IReadOnlyList<Piece> pieces, Piece own)
    {
        if (Beyond(a) == Beyond(b)) return Bend(a, b, pieces, own);
        var (here, there) = Beyond(a) ? (East, West) : (West, East);
        return [.. Bend(a, here, pieces, own), .. Line(here, there), .. Bend(there, b, pieces, own)];
    }

    private static Vector2[] Line(Vector2 a, Vector2 b)
    {
        int count = Math.Max(2, (int)Ceiling(Vector2.Distance(a, b) / .45f) + 1);
        var points = new Vector2[count];
        for (int i = 0; i < count; i++) points[i] = Vector2.Lerp(a, b, i / (count - 1f));
        return points;
    }

    private static Vector2[] Bend(Vector2 a, Vector2 b, IReadOnlyList<Piece> pieces, Piece own)
    {
        var line = Line(a, b);
        for (int pass = 0; pass < 60; pass++)
        {
            for (int i = 1; i < line.Length - 1; i++) line[i] = Vector2.Lerp(line[i], (line[i - 1] + line[i + 1]) / 2, .45f);
            for (int i = 1; i < line.Length - 1; i++)
            {
                ref var p = ref line[i];
                foreach (var piece in pieces) Push(ref p, piece.At, Rules.Reach(piece.Kind) + .2f);
                Push(ref p, own.At, Rules.Reach(own.Kind) + .2f);
                Push(ref p, Hill.Heart, 4.4f);
                float middle = Hill.StreamX(p.Y), side = p.X - middle;
                if (Abs(side) < 3) p.X = middle + CopySign(3, side);
            }
        }
        return line;

        static void Push(ref Vector2 p, Vector2 from, float radius)
        {
            var away = p - from;
            float far = away.Length();
            if (far < radius) p = from + (far < .01f ? Vector2.UnitX : away / far) * radius;
        }
    }

    /// <summary>The way between two doors along the footpaths.</summary>
    public static Vector2[] Between(Piece? from, Piece? to)
    {
        List<Piece> up = [], down = [];
        for (var p = from; p != null; p = p.Toward) up.Add(p);
        for (var p = to; p != null; p = p.Toward) down.Add(p);
        while (up.Count > 0 && down.Count > 0 && up[^1] == down[^1])
        {
            up.RemoveAt(up.Count - 1);
            down.RemoveAt(down.Count - 1);
        }
        List<Vector2> way = [];
        foreach (var p in up) way.AddRange(p.Road);
        for (int i = down.Count - 1; i >= 0; i--) way.AddRange(down[i].Road.Reverse());
        return [.. way];
    }

    /// <summary>The line of a ditch: from the stream above a field down to its bank.</summary>
    public static Vector2[]? Ditch(Vector2 field)
    {
        if (Hill.ToStream(field.X, field.Y) > 15) return null;
        float side = Sign(field.X - Hill.StreamX(field.Y));
        var goal = field + new Vector2(-side * (Models.FieldWide - .2f), -.6f);
        // Water needs a place upstream that lies higher than the field.
        float z = field.Y - 2;
        while (z > -44 && Hill.Height(Hill.StreamX(z) + side * 2.6f, z) < Hill.Height(goal) + .05f) z -= .5f;
        var start = new Vector2(Hill.StreamX(z) + side * 1.1f, z);
        var line = Line(start, goal);
        for (int i = 0; i < line.Length; i++)
        {
            float t = i / (line.Length - 1f);
            line[i] += new Vector2(0, .16f * Sin(t * 9) * Sin(PI * t));
        }
        return line;
    }
}

/// <summary>Somebody who lives here. People walk between doors on the footpaths, rest, and dance on the evening of lights.</summary>
internal sealed class Villager
{
    public required Piece Home { get; init; }
    public required int Seed { get; init; }
    public Vector2 At, Last;
    public float Facing, LastFacing, Stride, LastStride;
    /// <summary>One while walking and zero at rest, with a smooth change.</summary>
    public float Pace, LastPace;
    public bool Dancing, Marching;
    /// <summary>Height over the ground and the turn of a somersault, for somebody whom a blast has thrown.</summary>
    public float Up, LastUp, Spin, LastSpin;
    public Vector2 Thrown;
    public float Rise;
    /// <summary>Ticks of running that are left.</summary>
    public int Scared;
    private Vector2[] _way = [];
    private Piece? _place;
    private int _next, _rest;

    public void Remember() => (Last, LastFacing, LastStride, LastPace, LastUp, LastSpin) = (At, Facing, Stride, Pace, Up, Spin);

    /// <summary>In the procession: keep up with a place in the line.</summary>
    public void March(Vector2 to)
    {
        Remember();
        (_way, _place, Marching, Dancing) = ([], null, true, false);
        var gap = to - At;
        float far = gap.Length(), step = Min(far, .075f);
        if (far > .02f)
        {
            At += gap / far * step;
            Turn(gap);
        }
        Stride += step * 4.6f;
        Pace += (Min(1, step / .04f) - Pace) * .15f;
    }

    public void Step(Random random, IReadOnlyList<Piece> pieces, bool feast, int index, int count, int tick)
    {
        Remember();
        if (Marching) (Marching, Dancing) = (false, feast);
        if (_place != null && !pieces.Contains(_place)) (_place, _way, At) = (Home, [], Home.Door);
        if (feast && !Dancing && _way.Length == 0 && _place == null) Dancing = true;
        if (Dancing)
        {
            if (!feast)
            {
                Dancing = false;
                return;
            }
            // A ring around the old tree, turning slowly.
            float a = Tau * index / count + tick * .0035f;
            var spot = Hill.Heart + new Vector2(Sin(a), Cos(a)) * (index % 2 == 0 ? 5.3f : 6.3f);
            var gap = spot - At;
            float far = gap.Length();
            At += gap * Min(1, .045f / Max(far, .001f));
            Turn(far > .4f ? gap : new Vector2(Cos(a), -Sin(a)) + (Hill.Heart - At) * .12f);
            Stride += .16f;
            Pace += (1 - Pace) * .1f;
            return;
        }
        if (_way.Length > 0)
        {
            float left = .021f + Seed % 7 * .0012f;
            if (feast) left *= 1.7f;
            Stride += left * 5.2f;
            while (left > 0 && _next < _way.Length)
            {
                var gap = _way[_next] - At;
                float far = gap.Length();
                if (far <= left)
                {
                    At = _way[_next++];
                    left -= far;
                }
                else
                {
                    At += gap / far * left;
                    Turn(gap);
                    left = 0;
                }
            }
            Pace += (1 - Pace) * .15f;
            if (_next >= _way.Length)
            {
                _way = [];
                _rest = 90 + random.Next(300);
            }
            return;
        }
        Pace *= .85f;
        if (--_rest > 0 && !feast) return;
        var from = _place ?? (At == default ? Home : null);
        if (At == default) At = Last = Home.Door;
        // Home every other time, otherwise somewhere that is worth the walk.
        var goal = feast ? null : from != Home && random.Next(2) == 0 ? Home : random.Next(4) == 0 ? null : pieces[random.Next(pieces.Count)];
        if (goal == from)
        {
            _rest = 60;
            return;
        }
        (_way, _next, _place) = (Roads.Between(from, goal), 0, goal);
        if (_way.Length == 0) _rest = 60;
    }

    /// <summary>Away from the noise, around whatever stands in the way.</summary>
    public void Flee(Vector2 from, IReadOnlyList<Piece> pieces)
    {
        Remember();
        (_way, _place, Dancing, Marching) = ([], Home, false, false);
        if (Up > 0 || Rise > 0)
        {
            Rise -= .0055f;
            Up = Max(0, Up + Rise);
            Spin += .16f;
            if (Up == 0) (Rise, Spin, LastSpin) = (0, 0, 0);
            Keep(At + Thrown, pieces);
            return;
        }
        Scared--;
        var away = At - from;
        float a = Atan2(away.X, away.Y) + .7f * Sin(Seed + Scared * .021f), speed = .07f + Seed % 6 * .006f;
        var before = At;
        Vector2 way = new(Sin(a), Cos(a));
        Keep(At + way * speed, pieces);
        // Whoever runs into something slides along it.
        if (Vector2.Distance(before, At) < speed * .4f) Keep(At + new Vector2(way.Y, -way.X) * speed * (Seed % 2 * 2 - 1), pieces);
        Turn(At - before);
        Stride += speed * 4.8f;
        Pace += (1 - Pace) * .2f;
    }

    private void Keep(Vector2 to, IReadOnlyList<Piece> pieces)
    {
        foreach (var p in pieces)
        {
            var gap = to - p.At;
            float far = gap.Length(), reach = Rules.Reach(p.Kind) * .9f;
            if (p.Kind is not Kind.Field && far < reach && far > .01f) to = p.At + gap / far * reach;
        }
        float middle = Hill.StreamX(to.Y);
        bool bridge = Abs(to.Y - Hill.BridgeZ) < .8f;
        if (!bridge && Abs(to.X - middle) < 2.2f) to.X = middle + CopySign(2.2f, At.X - middle);
        if (Hill.Inside(Hill.Lands, to) > 1) At = to;
    }

    private void Turn(Vector2 way)
    {
        float want = Atan2(way.X, way.Y), gap = IEEERemainder(want - Facing, Tau);
        Facing += gap * .18f;
    }
}
