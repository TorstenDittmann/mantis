using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>A place on the track: the middle of the deck, the way ahead and away from the deck, and half of its width.</summary>
internal readonly record struct Slice(Vector3 Position, Vector3 Ahead, Vector3 Up, float Half, bool Deck, bool Kerb)
{
    public Vector3 Left => Track.Cross(Up, Ahead);
    public Quaternion Rotation => Track.Facing(Left, Up, Ahead);
    public Vector3 At(float left, float above = 0) => Position + Left * left + Up * above;
}

/// <summary>
/// The course as a list of bends. It is laid with plain arithmetic. A sine or float.Lerp may differ in its last bit between
/// machines, and then the same drive would end differently in a browser.
/// </summary>
internal static class Track
{
    /// <summary>Distance between two slices, and the height of the start above the sand.</summary>
    public const float Step = .5f, Height = 60, KerbHeight = .55f;

    // Degrees of a bend are spread over its length, more in the middle, so the way in and out is gentle.
    private sealed record Bend(float Length, float Turn = 0, float Climb = 0, float Bank = 0, float Half = 5, bool Deck = true,
        bool Kerb = true, float Shift = 0, string? Name = null);

    private static readonly Bend[] Bends =
    [
        new(75, Name: "start"),
        new(38, Climb: -15), new(38, Climb: 15),
        new(92, Turn: 100, Bank: -30, Name: "sweep"),
        new(28),
        new(24, Climb: 15, Name: "kicker"),
        new(34, Climb: -29, Deck: false, Name: "gap"),
        new(44, Climb: 14, Half: 6, Name: "landing"),
        new(66, Name: "barrels"),
        new(20, Climb: -6),
        new(160, Turn: -190, Bank: 34, Name: "helix"),
        new(20, Climb: 6),
        new(45),
        new(86, Climb: 360, Half: 4.2f, Shift: -12, Name: "loop"),
        new(40),
        new(44, Turn: -42, Kerb: false, Bank: 8, Name: "chicane"), new(56, Turn: 74, Kerb: false, Bank: -12), new(40, Turn: -32, Kerb: false, Bank: 8),
        new(24),
        new(38, Climb: -20, Name: "dive"), new(16), new(44, Climb: 40, Name: "launch"),
        new(62, Climb: -40, Deck: false, Name: "leap"),
        new(64, Climb: 20, Half: 7, Name: "touchdown"),
        new(70, Half: 7, Name: "finish"),
        new(70, Half: 7, Name: "runout"),
    ];

    public static Slice[] Slices { get; }
    public static float Length => (Slices.Length - 1) * Step;
    private static readonly Dictionary<string, float> Places = [];

    /// <summary>Where a named bend begins, in units from the start of the deck.</summary>
    public static float Place(string name) => Places[name];

    public static float Finish { get; }
    public const float Start = 12;

    static Track()
    {
        const float Degree = .017453293f;
        var slices = new List<Slice>();
        var at = new Vector3(0, Height, 0);
        Vector3 ahead = Vector3.UnitZ, up = Vector3.UnitY;
        float half = Bends[0].Half;
        foreach (var bend in Bends)
        {
            if (bend.Name != null) Places[bend.Name] = slices.Count * Step;
            int count = (int)(bend.Length / Step);
            float before = half;
            for (int i = 0; i < count; i++)
            {
                float t = (i + .5f) / count;
                // A car in the air follows a parabola, which bends evenly.
                float share = (bend.Deck ? 6 * t * (1 - t) : 1) / count, turning = 1.25f * Math.Min(1, 5 * Math.Min(t, 1 - t)) / count;
                Turn(ref ahead, ref up, Vector3.UnitY, bend.Turn * Degree * turning);
                Turn(ref ahead, ref up, Cross(up, ahead), -bend.Climb * Degree * share);
                float bank = bend.Bank * Smooth(Math.Min(1, 2.4f * Math.Min(t, 1 - t)));
                half = before + (bend.Half - before) * Smooth(Math.Min(1, 2 * t));
                Vector3 leaning = up, along = ahead;
                Turn(ref along, ref leaning, ahead, bank * Degree);
                slices.Add(new(at, ahead, leaning, half, bend.Deck, bend.Kerb));
                at += ahead * Step + Cross(up, ahead) * (bend.Shift * share);
            }
        }
        slices.Add(slices[^1] with { Position = at });
        Slices = [.. slices];
        Finish = Place("runout");
    }

    public static float Smooth(float t) => t * t * (3 - 2 * t);
    public static float Dot(Vector3 a, Vector3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
    public static Vector3 Cross(Vector3 a, Vector3 b) => new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
    public static Vector3 Unit(Vector3 v) => v / MathF.Sqrt(Math.Max(Dot(v, v), 1e-12f));

    public static Vector3 Rotate(Quaternion q, Vector3 v)
    {
        var u = new Vector3(q.X, q.Y, q.Z);
        var t = Cross(u, v) * 2;
        return v + t * q.W + Cross(u, t);
    }

    // A small turn about an axis. Second order is enough for steps of a few degrees.
    private static void Turn(ref Vector3 ahead, ref Vector3 up, Vector3 axis, float angle)
    {
        for (int i = 0; i < 8; i++)
        {
            float a = angle / 8;
            ahead += Cross(axis, ahead) * a - ahead * (a * a / 2) + axis * (Dot(axis, ahead) * a * a / 2);
            up += Cross(axis, up) * a - up * (a * a / 2) + axis * (Dot(axis, up) * a * a / 2);
        }
        ahead = Unit(ahead);
        up = Unit(up - ahead * Dot(up, ahead));
    }

    /// <summary>The turn that takes X, Y and Z to three perpendicular directions.</summary>
    public static Quaternion Facing(Vector3 x, Vector3 y, Vector3 z)
    {
        float trace = x.X + y.Y + z.Z;
        Quaternion q;
        if (trace > 0) q = new(y.Z - z.Y, z.X - x.Z, x.Y - y.X, 1 + trace);
        else if (x.X > y.Y && x.X > z.Z) q = new(1 + x.X - y.Y - z.Z, x.Y + y.X, z.X + x.Z, y.Z - z.Y);
        else if (y.Y > z.Z) q = new(x.Y + y.X, 1 - x.X + y.Y - z.Z, y.Z + z.Y, z.X - x.Z);
        else q = new(z.X + x.Z, y.Z + z.Y, 1 - x.X - y.Y + z.Z, x.Y - y.X);
        float length = MathF.Sqrt(q.X * q.X + q.Y * q.Y + q.Z * q.Z + q.W * q.W);
        return new(q.X / length, q.Y / length, q.Z / length, q.W / length);
    }

    public static Slice At(float along) => Slices[Math.Clamp((int)(along / Step), 0, Slices.Length - 1)];

    /// <summary>The nearest place, looking only a little way back and ahead, so that the loop's two ends stay apart.</summary>
    public static float Nearest(Vector3 point, float around)
    {
        int middle = (int)(around / Step), best = middle;
        float least = float.PositiveInfinity;
        for (int i = Math.Max(0, middle - 12); i <= Math.Min(Slices.Length - 1, middle + 16); i++)
        {
            var d = point - Slices[i].Position;
            if (Dot(d, d) is var distance && distance < least) (least, best) = (distance, i);
        }
        return Math.Clamp(best * Step + Dot(point - Slices[best].Position, Slices[best].Ahead), 0, Length);
    }

    /// <summary>The deck that wheels roll on, and the low walls at its sides, which are smoother so that wheels do not climb them.</summary>
    public static (TriangleMesh Deck, TriangleMesh Kerbs) Surfaces()
    {
        var deck = new Strips();
        var kerbs = new Strips();
        for (int i = 0; i + 1 < Slices.Length; i++)
        {
            Slice a = Slices[i], b = Slices[i + 1];
            if (!a.Deck || !b.Deck) continue;
            deck.Add(a.At(a.Half), a.At(-a.Half), b.At(b.Half), b.At(-b.Half));
            if (!a.Kerb || !b.Kerb) continue;
            kerbs.Add(a.At(a.Half + .06f, KerbHeight), a.At(a.Half), b.At(b.Half + .06f, KerbHeight), b.At(b.Half));
            kerbs.Add(a.At(-a.Half), a.At(-a.Half - .06f, KerbHeight), b.At(-b.Half), b.At(-b.Half - .06f, KerbHeight));
        }
        return (deck.Mesh, kerbs.Mesh);
    }

    private sealed class Strips
    {
        private readonly List<Vector3> _points = [];
        private readonly List<int> _corners = [];

        public void Add(Vector3 nearLeft, Vector3 nearRight, Vector3 farLeft, Vector3 farRight)
        {
            int first = _points.Count;
            _points.AddRange([nearLeft, nearRight, farLeft, farRight]);
            _corners.AddRange([first, first + 1, first + 2, first + 1, first + 3, first + 2]);
        }

        public TriangleMesh Mesh => new([.. _points], [.. _corners]);
    }
}
