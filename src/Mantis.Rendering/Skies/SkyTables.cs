using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// Sky tables at fixed elevations of the light and fixed amounts of haze. The sky in between blends its neighbors, so
/// it follows from the inputs alone, whichever tables a game built before. Tables for the next elevation can be
/// built in small pieces ahead of time.
/// </summary>
internal sealed class SkyTables(Vector3 ground, int size)
{
    // Columns run from the light's azimuth to the opposite one, rows from the horizon to the zenith.
    // sky.glsl repeats the sizes.
    public const int Columns = 32, Rows = 48;
    private const int PanoramaWidth = 128, PanoramaHeight = 64, Kept = 96;
    private const float Degree = MathF.PI / 180;
    /// <summary>Below this elevation in degrees no light reaches the air above the horizon.</summary>
    public const float Darkest = -20;
    private static readonly float[] Hazes = [0, .1f, .25f, .5f, 1];
    private static readonly Dictionary<int, (EnvironmentMap.Filter, Vector3[])> Shared = [];

    /// <summary>
    /// The sky for one light of a brightness that <see cref="LogLevel"/> gives. Reflection holds its filtered
    /// environment map with the light's azimuth at +X.
    /// </summary>
    internal sealed record Node(Vector3[] Air, Vector3[] Mist, Vector3 Irradiance, float LogLevel, Vector3[] Reflection);

    private readonly Dictionary<(int Height, int Haze), Node> _nodes = [];
    private readonly Queue<(int, int)> _order = [];
    private readonly AirModel?[] _airs = new AirModel?[Hazes.Length];
    private (int, int) _ahead;
    private IEnumerator<Node?>? _work;

    private readonly EnvironmentMap.Filter _filter = Share(size).Filter;
    /// <summary>Filtered shapes of the airglow, the overcast and the ground in X, Y and Z.</summary>
    public Vector3[] Shapes { get; } = Share(size).Shapes;
    public EnvironmentMap.Filter Filter => _filter;

    // Every degree up to 10 degrees, where the colors change fast, then every other degree.
    private static float Position(float elevation) => elevation < 10 ? MathF.Max(elevation - Darkest, 0) : 30 + (elevation - 10) / 2;
    private static float Elevation(int height) => height < 30 ? height + Darkest : 10 + (height - 30) * 2;
    private const int Highest = 70;

    private static (int Low, float Share) Between(float position, int last)
    {
        int low = Math.Clamp((int)position, 0, last - 1);
        return (low, Math.Clamp(position - low, 0, 1));
    }

    private static (int Low, float Share) Haze(float haze)
    {
        int low = 0;
        while (low < Hazes.Length - 2 && haze >= Hazes[low + 1]) low++;
        return (low, (haze - Hazes[low]) / (Hazes[low + 1] - Hazes[low]));
    }

    /// <summary>The tables around an elevation in degrees and an amount of haze, with their shares.</summary>
    public (Node Node, float Share)[] Around(float elevation, float haze)
    {
        var (height, up) = Between(Position(elevation), Highest);
        var (thin, more) = Haze(haze);
        var parts = new (Node, float)[(up is 0 or 1 ? 1 : 2) * (more is 0 or 1 ? 1 : 2)];
        int at = 0;
        for (int h = 0; h < 2; h++)
            for (int e = 0; e < 2; e++)
            {
                float share = (e == 0 ? 1 - up : up) * (h == 0 ? 1 - more : more);
                if (share > 0) parts[at++] = (Get((height + e, thin + h)), share);
            }
        return parts;
    }

    // The moving light needs the exact brightness between table rebuilds. Accumulate
    // the same four terms as Around and Level without creating a new table array.
    public float LevelAt(float elevation, float haze)
    {
        var (height, up) = Between(Position(elevation), Highest);
        var (thin, more) = Haze(haze);
        float log = 0;
        for (int h = 0; h < 2; h++)
            for (int e = 0; e < 2; e++)
            {
                float share = (e == 0 ? 1 - up : up) * (h == 0 ? 1 - more : more);
                if (share > 0) log += Get((height + e, thin + h)).LogLevel * share;
            }
        return MathF.Exp(log);
    }

    /// <summary>Brightness of the sky for one unit of light, with the same blend as the tables.</summary>
    public static float Level((Node Node, float Share)[] parts)
    {
        float log = 0;
        foreach (var (node, share) in parts) log += node.LogLevel * share;
        return MathF.Exp(log);
    }

    /// <summary>Tables that <see cref="Prepare"/> did not finish in time.</summary>
    public int Waited { get; private set; }

    private Node Get((int, int) key)
    {
        if (_nodes.TryGetValue(key, out var node)) return node;
        Waited++;
        var work = _work != null && _ahead == key ? _work : Build(key).GetEnumerator();
        while (work.MoveNext())
            if (work.Current is { } done) node = done;
        if (ReferenceEquals(work, _work)) _work = null;
        Keep(key, node!);
        return node!;
    }

    private void Keep((int, int) key, Node node)
    {
        if (!_nodes.TryAdd(key, node)) return;
        _order.Enqueue(key);
        if (_order.Count > Kept) _nodes.Remove(_order.Dequeue());
    }

    /// <summary>
    /// Choose the tables that a light moving up or down needs next, and then those for the next amount of haze, so that
    /// neither a sunrise nor a coming rain front builds one within a frame.
    /// </summary>
    /// <param name="thicker">Change of the haze since the last sky.</param>
    public void Prepare(float elevation, bool rising, float haze, float thicker)
    {
        if (_work != null) return;
        var (height, up) = Between(Position(elevation), Highest);
        var (thin, more) = Haze(haze);
        int next = height + (rising ? 2 : -1), thick = thin + (more > 0 ? 1 : 0);
        // A light far below the horizon needs no tables until it comes near.
        if (elevation <= Darkest - 2) return;
        for (int h = thin; h <= thick; h++)
            if (Start(next, h)) return;
        // The current heights first, then the next one.
        for (int i = up > 0 ? 0 : 1; i < 3; i++)
        {
            int h = i == 0 ? height + 1 : i == 1 ? height : next;
            if (thicker >= 0 && Start(h, thick + 1)) return;
            // At rest on a level, the haze may go either way.
            if ((thicker < 0 || more is 0 or 1) && (Start(h, thin) || Start(h, thin - 1))) return;
        }
    }

    private bool Start(int height, int haze)
    {
        if (height is < 0 or > Highest || haze < 0 || haze >= Hazes.Length || _nodes.ContainsKey((height, haze))) return false;
        _ahead = (height, haze);
        _work = Build(_ahead).GetEnumerator();
        return true;
    }

    /// <summary>Continue the tables that <see cref="Prepare"/> chose.</summary>
    public void Work(int pieces)
    {
        for (int i = 0; i < pieces && _work != null; i++)
        {
            if (!_work.MoveNext()) _work = null;
            else if (_work.Current is { } node)
            {
                Keep(_ahead, node);
                _work = null;
            }
        }
    }

    // Yields null after each piece of work and the node at the end.
    private IEnumerable<Node?> Build((int Height, int Haze) key)
    {
        if (_airs[key.Haze] is not { } model)
        {
            model = new AirModel(Hazes[key.Haze], ground);
            foreach (var _ in model.Build()) yield return null;
            _airs[key.Haze] = model;
        }
        float elevation = Elevation(key.Height) * Degree;
        var (sine, cosine) = MathF.SinCos(elevation);
        float level = MathF.Max(Brightness(model.Look(.98f, 0, sine).Air + model.Look(.2f, .5f, sine).Air), 1e-12f);

        var air = new Vector3[Columns * Rows];
        var mist = new Vector3[Columns * Rows];
        Vector3 irradiance = default;
        float total = 0;
        for (int y = 0; y < Rows; y++)
        {
            float t = (float)y / (Rows - 1);
            var (up, flat) = MathF.SinCos(t * t * MathF.PI / 2);
            // The solid angle of a ring grows with the elevation it spans.
            float ring = up * flat * t;
            for (int x = 0; x < Columns; x++)
            {
                float turn = MathF.PI * x / (Columns - 1);
                var (a, m) = model.Look(up, turn, sine);
                (air[y * Columns + x], mist[y * Columns + x]) = (a, m) = (a / level, m / level);
                float weight = ring * (x is 0 or Columns - 1 ? .5f : 1);
                irradiance += weight * (a + m * Forward(flat * MathF.Cos(turn) * cosine + up * sine));
                total += weight;
            }
            yield return null;
        }

        var panorama = new Vector3[PanoramaWidth * PanoramaHeight];
        var axis = new Vector3(cosine, sine, 0);
        for (int y = 0; y < PanoramaHeight; y++)
        {
            for (int x = 0; x < PanoramaWidth; x++)
            {
                var d = Direction(x, y);
                float land = Land(d.Y);
                if (land < 1) panorama[y * PanoramaWidth + x] = (1 - land) * Scatter(air, mist, axis, Seen(d));
            }
            if (y % 4 == 3) yield return null;
        }
        var reflection = new Vector3[_filter.Texels * EnvironmentMap.Filter.Rows];
        for (int row = 0; row < EnvironmentMap.Filter.Rows; row++)
            for (int face = 0; face < 6; face++)
            {
                _filter.Face(panorama, row, face, reflection);
                yield return null;
            }
        yield return new Node(air, mist, irradiance / total, MathF.Log(level), reflection);
    }

    private static (EnvironmentMap.Filter Filter, Vector3[] Shapes) Share(int size)
    {
        lock (Shared)
        {
            if (Shared.TryGetValue(size, out var known)) return known;
            var filter = new EnvironmentMap.Filter(size, 64, PanoramaWidth, PanoramaHeight);
            var panorama = new Vector3[PanoramaWidth * PanoramaHeight];
            for (int i = 0; i < panorama.Length; i++)
            {
                var d = Direction(i % PanoramaWidth, i / PanoramaWidth);
                float land = Land(d.Y), up = Seen(d).Y;
                panorama[i] = new((1 - land) * Airglow(up), (1 - land) * Overcast(up), land);
            }
            var shapes = new Vector3[filter.Texels * EnvironmentMap.Filter.Rows];
            for (int row = 0; row < EnvironmentMap.Filter.Rows; row++)
                for (int face = 0; face < 6; face++) filter.Face(panorama, row, face, shapes);
            return Shared[size] = (filter, shapes);
        }
    }

    private static Vector3 Direction(int x, int y)
    {
        var (sin, cos) = MathF.SinCos((.5f - (y + .5f) / PanoramaHeight) * MathF.PI);
        var (s, c) = MathF.SinCos(((x + .5f) / PanoramaWidth - .5f) * MathF.Tau);
        return new(cos * c, sin, cos * s);
    }

    // The parts of sky.glsl that do not depend on a light. Below the horizon, the last row of the sky fades into the
    // ground's color.
    public static Vector3 Seen(Vector3 d) => Vector3.Normalize(new Vector3(d.X, MathF.Max(d.Y, 0) + 1e-5f, d.Z));
    public static float Land(float y) => WeatherShelter.SmoothStep(0, .2f, -y);
    // Both average one over level ground's view of the sky, up to the overcast's 7/9.
    public static float Airglow(float up) => 1.6667f - up;
    public static float Overcast(float up) => (1 + 2 * up) / 3;

    // Henyey-Greenstein with g = 0.8, relative to an even spread. sky.glsl has the same.
    private static float Forward(float along)
    {
        float b = 1.64f - 1.6f * along;
        return .36f / (b * MathF.Sqrt(b));
    }

    /// <summary>Light that the tables scatter to the eye from a direction above the horizon.</summary>
    public static Vector3 Scatter(Vector3[] air, Vector3[] mist, Vector3 axis, Vector3 d)
    {
        float lengths = MathF.Sqrt((d.X * d.X + d.Z * d.Z) * (axis.X * axis.X + axis.Z * axis.Z));
        float turn = lengths > 1e-7f ? MathF.Acos(Math.Clamp((d.X * axis.X + d.Z * axis.Z) / lengths, -1, 1)) / MathF.PI : .5f;
        float up = MathF.Sqrt(MathF.Asin(Math.Clamp(d.Y, 0, 1)) / (MathF.PI / 2));
        return AirModel.Bilinear(air, Columns, Rows, turn, up)
            + AirModel.Bilinear(mist, Columns, Rows, turn, up) * Forward(Vector3.Dot(d, axis));
    }

    public static float Brightness(Vector3 c) => Vector3.Dot(c, new(.2126f, .7152f, .0722f));
}
