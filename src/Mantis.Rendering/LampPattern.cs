using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>
/// Shapes the light of a lamp: a picture that it throws, such as the bars of a window or a colored slide, or how bright a
/// real lamp is in each direction. Assign to <see cref="LocalLight.Pattern"/>. Surfaces, fog and bounced light all take
/// it. Make one while loading and share it between lamps. See docs/local-lights.md#shape-the-light-of-a-lamp.
/// </summary>
public sealed class LampPattern
{
    /// <summary>Different patterns that the lamps of one scene can use in a frame.</summary>
    public const int Limit = 16;
    /// <summary>Texels across the sharpest version of a pattern. Larger pictures are scaled down.</summary>
    public const int Resolution = Side - 1;

    // A tile holds the pattern and its smaller versions. Entry i of a row keeps the texels i - 1 and i, and those below
    // them, so that a shader reads four neighbors at once. See patternLevel in lit.frag.
    internal const int Side = 256, TileWidth = Side + Side / 2, Levels = 8;

    private readonly Vector3[] _source;
    private readonly int _width, _height;
    private readonly float _scale;
    private readonly bool _profile;
    private Tile? _flat, _around;

    /// <summary>A name for reports.</summary>
    public string Name { get; }
    /// <summary>The brightest value in candela when the pattern comes from an IES file, otherwise zero.</summary>
    public float Candela { get; private init; }

    private LampPattern(string name, Vector3[] source, int width, int height, float scale, bool profile) =>
        (Name, _source, _width, _height, _scale, _profile) = (name, source, width, height, scale, profile);

    /// <summary>
    /// A picture. White passes all of the light, black none and colors tint it. A spotlight throws it along its direction,
    /// with the top of the picture toward <see cref="LocalLight.Up"/>. A point light has it all around like a lampshade: the
    /// left and right edges meet on the side away from <see cref="LocalLight.Up"/>.
    /// </summary>
    /// <param name="picture">An sRGB image. The pattern keeps a copy.</param>
    /// <param name="scale">
    /// Size in a spotlight's cone. At 1 the edges of the picture touch the cone, which cuts off the corners. At .7 all of a
    /// square picture fits, with darkness around it.
    /// </param>
    /// <param name="name">A name for reports.</param>
    public static LampPattern FromPicture(Atlas picture, float scale = 1, string name = "picture")
    {
        ArgumentNullException.ThrowIfNull(picture);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (!(scale is >= .1f and <= 1)) throw new ArgumentOutOfRangeException(nameof(scale), "Expected a picture scale in [0.1, 1].");
        if (picture.Feed != null || !picture.Complete) throw new ArgumentException("A lamp pattern needs a complete picture, not a render texture.", nameof(picture));
        Span<float> linear = stackalloc float[256];
        for (int i = 0; i < 256; i++)
        {
            float v = i / 255f;
            linear[i] = v <= .04045f ? v / 12.92f : MathF.Pow((v + .055f) / 1.055f, 2.4f);
        }
        var pixels = picture.Pixels;
        var source = new Vector3[picture.Width * picture.Height];
        for (int i = 0; i < source.Length; i++)
            source[i] = new Vector3(linear[pixels[4 * i]], linear[pixels[4 * i + 1]], linear[pixels[4 * i + 2]]) * (pixels[4 * i + 3] / 255f);
        return new(name, source, picture.Width, picture.Height, scale, profile: false);
    }

    /// <summary>How bright a lamp is in each direction, from a function.</summary>
    /// <param name="brightness">
    /// Returns a value of at least zero for the angle away from <see cref="LocalLight.Direction"/>, from 0 to pi, and the
    /// angle around it, from 0 to 2 pi, which starts at <see cref="LocalLight.Up"/>. Only the ratio between directions
    /// counts: the brightest one gets <see cref="LocalLight.Intensity"/>.
    /// </param>
    /// <param name="name">A name for reports.</param>
    public static LampPattern FromProfile(Func<float, float, float> brightness, string name = "profile") =>
        Profile(brightness, name, candela: 0);

    private static LampPattern Profile(Func<float, float, float> brightness, string name, float candela)
    {
        ArgumentNullException.ThrowIfNull(brightness);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var source = new Vector3[Resolution * Resolution];
        float most = 0;
        for (int y = 0; y < Resolution; y++)
            for (int x = 0; x < Resolution; x++)
            {
                // The last row looks along the light.
                float value = brightness(MathF.PI * (1 - (y + .5f) / Resolution), MathF.Tau * (x + .5f) / Resolution);
                if (!float.IsFinite(value) || value < 0) throw new ArgumentException("Expected a finite brightness of at least zero in every direction.", nameof(brightness));
                source[y * Resolution + x] = new(value);
                most = MathF.Max(most, value);
            }
        if (most <= 0) throw new ArgumentException("Expected some light in at least one direction.", nameof(brightness));
        for (int i = 0; i < source.Length; i++) source[i] /= most;
        return new(name, source, Resolution, Resolution, 1, profile: true) { Candela = candela };
    }

    /// <summary>
    /// A measured lamp from the text of an IES file (ANSI/IES LM-63, type C photometry), which lamp makers publish for their
    /// products. Its vertical angle 0 follows <see cref="LocalLight.Direction"/> and its horizontal angle 0 points to
    /// <see cref="LocalLight.Up"/>. <see cref="Candela"/> gives the measured peak.
    /// </summary>
    public static LampPattern FromIes(string text, string name = "ies")
    {
        ArgumentNullException.ThrowIfNull(text);
        int tilt = text.IndexOf("TILT=", StringComparison.OrdinalIgnoreCase);
        if (tilt < 0) throw new InvalidDataException("Expected an IES file with a TILT line.");
        int end = text.IndexOf('\n', tilt);
        string kind = end < 0 ? "" : text[(tilt + 5)..end].Trim().ToUpperInvariant();
        if (kind is not ("NONE" or "INCLUDE")) throw new InvalidDataException($"Unsupported IES tilt '{kind}'. Expected NONE or INCLUDE.");
        var words = text[(end + 1)..].Split([' ', '\t', '\r', '\n', ','], StringSplitOptions.RemoveEmptyEntries);
        int at = 0;
        float Next()
        {
            if (at >= words.Length) throw new InvalidDataException("The IES file ends before its last value.");
            if (!float.TryParse(words[at++], NumberStyles.Float, CultureInfo.InvariantCulture, out float value) || !float.IsFinite(value))
                throw new InvalidDataException($"Expected a number in the IES file, not '{words[at - 1]}'.");
            return value;
        }
        int Count(string what)
        {
            float value = Next();
            return value is >= 1 and <= 4096 && value == MathF.Floor(value) ? (int)value : throw new InvalidDataException($"Invalid number of {what} in the IES file.");
        }
        float[] Angles(int count, string what)
        {
            var angles = new float[count];
            for (int i = 0; i < count; i++)
            {
                angles[i] = Next();
                if (i > 0 && !(angles[i] > angles[i - 1])) throw new InvalidDataException($"Expected rising {what} angles in the IES file.");
            }
            return angles;
        }
        if (kind == "INCLUDE")
        {
            // How the output changes as the lamp tilts. Patterns describe it upright.
            Next();
            for (int i = 2 * Count("tilt angles"); i > 0; i--) Next();
        }
        Next();
        Next();
        float multiplier = Next();
        int vertical = Count("vertical angles"), horizontal = Count("horizontal angles");
        if (Next() != 1) throw new InvalidDataException("Expected type C photometry in the IES file. Types A and B are not supported.");
        for (int i = 0; i < 4; i++) Next();
        multiplier *= Next();
        Next();
        Next();
        if (!(multiplier > 0)) throw new InvalidDataException("Expected a positive candela multiplier in the IES file.");
        float[] down = Angles(vertical, "vertical"), around = Angles(horizontal, "horizontal");
        if (down[0] < 0 || down[^1] > 180 || around[0] is not (0 or 90) || around[^1] > 360)
            throw new InvalidDataException("Invalid angles in the IES file.");
        // The last horizontal angle tells which part of the circle repeats.
        float last = around[^1];
        if (horizontal > 1 && !(around[0] == 0 ? last is 90 or 180 or 360 : last == 270))
            throw new InvalidDataException($"Unsupported horizontal angles from {around[0]} to {last} in the IES file.");
        var candela = new float[vertical * horizontal];
        for (int i = 0; i < candela.Length; i++) candela[i] = MathF.Max(0, Next()) * multiplier;

        return Profile((v, h) =>
        {
            v *= 180 / MathF.PI;
            h *= 180 / MathF.PI;
            if (v < down[0] || v > down[^1]) return 0;
            if (horizontal == 1) h = around[0];
            else if (around[0] == 90) h = h < 90 ? 180 - h : h > 270 ? 540 - h : h;
            else if (last == 180) h = h > 180 ? 360 - h : h;
            else if (last == 90)
            {
                h %= 180;
                h = h > 90 ? 180 - h : h;
            }
            var (a, s) = Between(down, v);
            var (b, t) = Between(around, h);
            int nextA = Math.Min(a + 1, vertical - 1), nextB = Math.Min(b + 1, horizontal - 1);
            return float.Lerp(float.Lerp(candela[b * vertical + a], candela[b * vertical + nextA], s),
                float.Lerp(candela[nextB * vertical + a], candela[nextB * vertical + nextA], s), t);
        }, name, candela.Max());

        static (int Index, float Part) Between(float[] angles, float angle)
        {
            int i = Array.BinarySearch(angles, angle);
            if (i >= 0) return (i, 0);
            i = Math.Clamp(~i - 1, 0, Math.Max(angles.Length - 2, 0));
            return angles.Length == 1 ? (0, 0) : (i, Math.Clamp((angle - angles[i]) / (angles[i + 1] - angles[i]), 0, 1));
        }
    }

    /// <summary>The part of each color that passes toward one direction of a light that has this pattern.</summary>
    internal Vector3 Toward(in LocalLight light, Vector3 ray)
    {
        var (axis, right, rise) = light.PatternAxes();
        if (light.IsSpot && !_profile)
        {
            float ahead = Vector3.Dot(ray, axis);
            if (ahead <= 1e-6f) return default;
            float reach = ahead * MathF.Tan(light.OuterAngle);
            return Of(around: false).At(.5f + .5f * Vector3.Dot(ray, right) / reach, .5f - .5f * Vector3.Dot(ray, rise) / reach);
        }
        float turn = MathF.Atan2(Vector3.Dot(ray, right), Vector3.Dot(ray, rise)) / MathF.Tau;
        return Of(around: true).At(turn - MathF.Floor(turn), MathF.Acos(Math.Clamp(-Vector3.Dot(Vector3.Normalize(ray), axis), -1, 1)) / MathF.PI);
    }

    /// <summary>The average over all the directions that a light with this pattern shines in.</summary>
    internal Vector3 Mean(in LocalLight light) => !light.IsSpot ? Of(around: true).Mean
        : _profile ? Of(around: true).MeanWithin(light.OuterCosine) : Of(around: false).Mean;

    internal Tile For(in LocalLight light) => Of(!light.IsSpot || _profile);

    private Tile Of(bool around) => around ? _around ??= new(this, true) : _flat ??= new(this, false);

    internal void AddTo(LightTracer.Hasher hash) =>
        hash.Add(new Vector4(_width, _height, _scale, _profile ? 1 : 0)).Bytes(MemoryMarshal.AsBytes(_source.AsSpan()));

    /// <summary>A pattern as shaders read it, either thrown onto a plane or wrapped around the light.</summary>
    internal sealed class Tile
    {
        public LampPattern Pattern { get; }
        public bool Around { get; }
        /// <summary>One value for all colors, kept as it is. Colors are packed, eight bits for the root of each.</summary>
        public bool Plain { get; }
        /// <summary>TileWidth x Side RGBA32F texels.</summary>
        public Vector4[] Texels { get; } = new Vector4[TileWidth * Side];
        public Vector3 Mean { get; }

        private readonly Vector3[] _sharpest;
        private float _meanCosine = float.NaN;
        private Vector3 _meanWithin;

        // Flags for the shader.
        public int Kind => (Around ? 1 : 0) + (Plain ? 2 : 0);

        public Tile(LampPattern pattern, bool around)
        {
            (Pattern, Around) = (pattern, around);
            Plain = Array.TrueForAll(pattern._source, static c => c.X == c.Y && c.Y == c.Z);
            _sharpest = Scaled(Resolution);
            for (int level = 0; level < Levels; level++)
            {
                int count = Side >> level;
                var image = level == 0 ? _sharpest : Scaled(count - 1);
                var (left, top) = level == 0 ? (0, 0) : (Side, Side - (2 * Side >> level));
                for (int y = 0; y < count; y++)
                    for (int x = 0; x < count; x++)
                        Texels[(top + y) * TileWidth + left + x] = new(Entry(image, count - 1, x - 1, y - 1), Entry(image, count - 1, x, y - 1),
                            Entry(image, count - 1, x - 1, y), Entry(image, count - 1, x, y));
            }
            Mean = Average(around ? -1 : 0);
        }

        // Past the left and right edges a wrapped picture goes on with the other side.
        private Vector3 Texel(Vector3[] image, int count, int x, int y) =>
            image[Math.Clamp(y, 0, count - 1) * count + (Around ? (x + count) % count : Math.Clamp(x, 0, count - 1))];

        private float Entry(Vector3[] image, int count, int x, int y)
        {
            var c = Texel(image, count, x, y);
            if (Plain) return c.X;
            static int Byte(float v) => (int)(255 * MathF.Sqrt(Math.Clamp(v, 0, 1)) + .5f);
            return 65536 * Byte(c.X) + 256 * Byte(c.Y) + Byte(c.Z);
        }

        /// <summary>The value at a place from 0 to 1, as the shader finds it without a smaller version.</summary>
        public Vector3 At(float u, float v)
        {
            float x = Math.Clamp(u, 0, 1) * Resolution - .5f, y = Math.Clamp(v, 0, 1) * Resolution - .5f;
            int x0 = (int)MathF.Floor(x), y0 = (int)MathF.Floor(y);
            return Vector3.Lerp(Vector3.Lerp(Texel(_sharpest, Resolution, x0, y0), Texel(_sharpest, Resolution, x0 + 1, y0), x - x0),
                Vector3.Lerp(Texel(_sharpest, Resolution, x0, y0 + 1), Texel(_sharpest, Resolution, x0 + 1, y0 + 1), x - x0), y - y0);
        }

        // Within a cone around the light's direction, which the last row looks along.
        public Vector3 MeanWithin(float cosine)
        {
            if (_meanCosine != cosine) (_meanCosine, _meanWithin) = (cosine, Average(cosine));
            return _meanWithin;
        }

        private Vector3 Average(float cosine)
        {
            Vector3 sum = default;
            float total = 0;
            for (int y = 0; y < Resolution; y++)
                for (int x = 0; x < Resolution; x++)
                {
                    float weight;
                    if (Around)
                    {
                        var (sin, cos) = MathF.SinCos(MathF.PI * (y + .5f) / Resolution);
                        weight = -cos >= cosine ? sin : 0;
                    }
                    else
                    {
                        float dx = 2 * (x + .5f) / Resolution - 1, dy = 2 * (y + .5f) / Resolution - 1;
                        weight = dx * dx + dy * dy <= 1 ? 1 : 0;
                    }
                    sum += weight * _sharpest[y * Resolution + x];
                    total += weight;
                }
            return total > 0 ? sum / total : default;
        }

        // The mean of the source under each texel.
        private Vector3[] Scaled(int count)
        {
            var (source, width, height) = (Pattern._source, Pattern._width, Pattern._height);
            if (count == width && count == height && Pattern._scale == 1 && Pattern._profile) return source;
            // A picture around the light has its middle where the angle starts.
            float scale = Around ? 1 : Pattern._scale, shift = Around && !Pattern._profile ? .5f : 0;
            var columns = Parts(count, width, scale, shift);
            var rows = Parts(count, height, scale, 0);
            var narrow = new Vector3[count * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < count; x++)
                    foreach (var (index, weight) in columns[x]) narrow[y * count + x] += weight * source[y * width + index];
            var image = new Vector3[count * count];
            for (int y = 0; y < count; y++)
                foreach (var (index, weight) in rows[y])
                    for (int x = 0; x < count; x++) image[y * count + x] += weight * narrow[index * count + x];
            return image;
        }

        // Which source texels one line of texels covers, and how much of it each fills.
        private static (int Index, float Weight)[][] Parts(int count, int length, float scale, float shift)
        {
            var parts = new (int, float)[count][];
            for (int i = 0; i < count; i++)
            {
                double from = ((double)i / count - .5) / scale + .5 + shift, wide = 1 / (count * (double)scale);
                double start = from * length, end = (from + wide) * length;
                var line = new List<(int, float)>();
                if (end - start < 1)
                {
                    // Blend between neighbors where the picture grows.
                    double middle = .5 * (start + end) - .5;
                    int first = (int)Math.Floor(middle);
                    float part = (float)(middle - first);
                    Add(first, 1 - part);
                    Add(first + 1, part);
                }
                else
                    for (int k = (int)Math.Floor(start); k < end; k++)
                        Add(k, (float)((Math.Min(k + 1, end) - Math.Max(k, start)) / (end - start)));
                parts[i] = [.. line];

                void Add(int index, float weight)
                {
                    if (weight <= 1e-7f) return;
                    if (shift != 0) index = (index % length + length) % length;
                    else if (scale == 1) index = Math.Clamp(index, 0, length - 1);
                    // Around a smaller picture it is dark.
                    else if (index < 0 || index >= length) return;
                    line.Add((index, weight));
                }
            }
            return parts;
        }
    }
}
