using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// What the ship does to the sea. The waves of Sea.cs do not know her, so this field holds the difference: a grid of cells of
/// two meters that stays where the water is, while her hull moves through it. The hull pushes water out of the way at the
/// bow and when it falls into a wave, stops what runs against its side, and leaves less behind it. All of that runs away
/// over the grid as waves of its own, and it leaves foam where it breaks. Art/swell.glsl adds the field to the sea.
/// </summary>
public sealed class Swash
{
    public const int Wide = 232, Deep = 104;
    public const float Cell = 2;
    private const int Many = Wide * Deep, Stations = 55, Between = 4, First = -110, Every = 2, Longest = 14;
    private const float Step = Every / 60f;
    /// <summary>How fast water that the hull has pushed runs away, and the depth of a tank where waves are that fast.</summary>
    private const float Runs = 7.6f, Tank = Runs * Runs / Sea.Gravity;
    /// <summary>The share of the displaced water that comes up beside the hull, and of a wave that the side stops. The rest goes under the keel.</summary>
    private const float Displaced = .50f, Stopped = .42f;

    // Half of the width of the hull every eight meters from the stern, from 7.4 m below the waterline in steps of 2.5 m. The numbers come from lines() in Art/ship.py.
    private const int Lines = 27, Heights = 9;
    private const float Lowest = -7.4f, Rise = 2.5f;
    private static readonly float[] Half =
    [
        0, 0, 0, 7.3f, 12.6f, 14.7f, 14.9f, 14.9f, 14.9f, 14.9f, 14.9f, 14.9f, 14.9f, 14.9f, 14.9f, 14.9f, 14.9f, 14.9f, 14.9f, 14.6f, 13.2f, 11.5f, 9.3f, 6.4f, 3.4f, 0, 0,
        0, 0, 10.2f, 13.5f, 14.9f, 15.8f, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 15.8f, 14.7f, 13.1f, 11, 8.3f, 5, .6f, 0,
        0, 10.9f, 13.2f, 14.3f, 15.2f, 15.9f, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 15.9f, 15.1f, 13.8f, 11.9f, 9.4f, 6.1f, 1.6f, 0,
        11.1f, 12.9f, 13.8f, 14.7f, 15.4f, 15.9f, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 15.9f, 15.4f, 14.3f, 12.7f, 10.4f, 7.3f, 2.8f, 0,
        12.8f, 13.6f, 14.4f, 15, 15.6f, 15.9f, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 15.6f, 14.8f, 13.4f, 11.3f, 8.4f, 4, 0,
        13.6f, 14.3f, 14.8f, 15.3f, 15.7f, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 15.7f, 15.1f, 13.9f, 12.1f, 9.4f, 5.4f, 0,
        14.1f, 14.7f, 15.2f, 15.6f, 15.8f, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 15.8f, 15.3f, 14.3f, 12.8f, 10.4f, 6.7f, 0,
        14.3f, 14.9f, 15.4f, 15.7f, 15.9f, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 15.9f, 15.5f, 14.6f, 13.4f, 11.3f, 7.9f, .5f,
        14.3f, 14.9f, 15.4f, 15.7f, 15.9f, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 16, 15.9f, 15.5f, 14.6f, 13.4f, 11.3f, 7.9f, .9f
    ];
    /// <summary>The same up to a height, as an area of one side of a cross-section.</summary>
    private static readonly float[] Area = Sum();

    private static readonly (Vector2 K, float Speed, Vector2 Way, float Flow, float Height, float Phase)[] Long =
        [.. Sea.Waves.Take(Longest).Select(w => { float k = MathF.Sqrt(w.X * w.X + w.Y * w.Y), speed = MathF.Sqrt(Sea.Gravity * k); return (new Vector2(w.X, w.Y), speed, new Vector2(w.X, w.Y) / k, speed / k, w.Z, w.W); })];

    private float[] _high = new float[Many], _was = new float[Many], _foam = new float[Many], _foamWas = new float[Many], _spare = new float[Many];
    // The flow through the left and the upper edge of each cell.
    private float[] _along = new float[Many], _across = new float[Many];
    private readonly bool[] _hull = new bool[Many];
    private readonly Vector2[] _moved = new Vector2[Stations * 2];
    private readonly float[] _area = new float[Stations * 2], _push = new float[Stations * 2], _wide = new float[Stations * 2], _wet = new float[Stations * 2];
    private int _x, _z, _wait;
    private bool _fresh = true;
    private Vector2 _last;

    /// <summary>The place of the first cell on the map.</summary>
    public Vector2 Corner => new(_x * Cell, _z * Cell);

    /// <summary>The highest water that the ship has thrown up, for tests.</summary>
    public float Highest => _high.Max();
    public float Lowered => _high.Min();
    public float White => _foam.Sum() / Many;

    private static float[] Sum()
    {
        var sum = new float[Half.Length];
        for (int x = 0; x < Lines; x++)
        {
            sum[x] = Half[x] * 1.6f;
            for (int y = 1; y < Heights; y++) sum[y * Lines + x] = sum[(y - 1) * Lines + x] + (Half[(y - 1) * Lines + x] + Half[y * Lines + x]) / 2 * Rise;
        }
        return sum;
    }

    /// <summary>float.Lerp rounds once on machines that multiply and add in one step, and twice in browsers. This is the same everywhere.</summary>
    private static float Mix(float a, float b, float part) => a + (b - a) * part;

    private static float Read(float[] table, float x, float y)
    {
        x = Math.Clamp((x + 104) / 8, 0, Lines - 1.001f);
        y = Math.Clamp((y - Lowest) / Rise, 0, Heights - 1.001f);
        int i = (int)x, k = (int)y * Lines;
        x -= i;
        y -= (int)y;
        return Mix(Mix(table[k + i], table[k + i + 1], x), Mix(table[k + Lines + i], table[k + Lines + i + 1], x), y);
    }

    public void Forget() => _fresh = true;

    /// <summary>Moves the water on by one tick. The field itself moves every second tick.</summary>
    public void Advance(in Ship ship, in SeaState sea)
    {
        if (Vector2.DistanceSquared(ship.Place, _last) > 2500) _fresh = true;
        _last = ship.Place;
        if (!_fresh && ++_wait < Every) return;
        _wait = 0;
        Follow(ship);
        Press(ship, sea);
        Spread(ship);
        _fresh = false;
    }

    /// <summary>The grid goes along with the ship in whole cells, so the water in it stays where it is.</summary>
    private void Follow(in Ship ship)
    {
        var middle = ship.Place - ship.Way * 62;
        int x = (int)MathF.Floor(middle.X / Cell) - Wide / 2, z = (int)MathF.Floor(middle.Y / Cell) - Deep / 2;
        if (_fresh)
        {
            foreach (var field in new[] { _high, _was, _foam, _foamWas, _along, _across }) Array.Clear(field);
            Array.Clear(_moved);
            (_x, _z) = (x, z);
        }
        else
        {
            Array.Copy(_high, _was, Many);
            Array.Copy(_foam, _foamWas, Many);
            if (x != _x || z != _z)
            {
                Shift(ref _high, x - _x, z - _z);
                Shift(ref _was, x - _x, z - _z);
                Shift(ref _foam, x - _x, z - _z);
                Shift(ref _foamWas, x - _x, z - _z);
                Shift(ref _along, x - _x, z - _z);
                Shift(ref _across, x - _x, z - _z);
                (_x, _z) = (x, z);
            }
        }
    }

    private void Shift(ref float[] field, int x, int z)
    {
        Array.Clear(_spare);
        int from = Math.Max(0, x), to = Math.Min(Wide, Wide + x);
        if (to > from)
            for (int k = Math.Max(0, -z); k < Math.Min(Deep, Deep - z); k++) Array.Copy(field, (k + z) * Wide + from, _spare, k * Wide + from - x, to - from);
        (field, _spare) = (_spare, field);
    }

    /// <summary>How much water each part of the hull pushes away now, on both sides.</summary>
    private void Press(in Ship ship, in SeaState sea)
    {
        Vector2 way = ship.Way, beam = ship.Beam;
        float bow = Sea.Sin(ship.BowUp), heel = Sea.Sin(ship.Heel), calm = sea.Strength * Mix(1, sea.Lee, Sea.Smooth(Sea.ShelterFrom, Sea.ShelterTo, ship.Place.X));
        Span<float> before = stackalloc float[Stations * 2];
        _area.CopyTo(before);
        Span<Vector2> flow = stackalloc Vector2[Stations * 2];
        for (int n = 0; n < Stations * 2; n++)
        {
            float x = First + Between * (n >> 1), s = (n & 1) * 2 - 1, z = s * (_fresh ? 15 : _wide[n]);
            var at = ship.Place + way * x + beam * z;
            var (high, moved, runs) = Under(at - _moved[n], sea, calm);
            _moved[n] = moved;
            flow[n] = new(Vector2.Dot(runs, way), Vector2.Dot(runs, beam));
            float y = high - ship.Height - bow * x + heel * z;
            _wide[n] = Read(Half, x, y);
            _area[n] = Read(Area, x, y);
            _wet[n] = Math.Clamp((y + 10) / 8, 0, 1);
        }
        for (int n = 0; n < Stations * 2; n++)
        {
            int aft = Math.Max(n - 2, n & 1), fore = Math.Min(n + 2, Stations * 2 - 2 + (n & 1));
            float s = (n & 1) * 2 - 1, over = (fore - aft) / 2 * Between, widens = (_wide[fore] - _wide[aft]) / over, grows = (_area[fore] - _area[aft]) / over;
            // Behind the ship the water does not close at once. It boils in her wake.
            float astern = grows > 0 ? .45f : 1;
            float push = Displaced * ((_fresh ? 0 : (_area[n] - before[n]) / Step) - ship.Ahead * grows * astern) + Stopped * _wet[n] * (flow[n].X * widens - s * flow[n].Y);
            _push[n] = push / (1 + MathF.Abs(push) / 110);
        }
    }

    /// <summary>The height of the long waves over a resting place, where that water is now, and how much of it runs which way.</summary>
    private static (float High, Vector2 Moved, Vector2 Runs) Under(Vector2 at, in SeaState sea, float calm)
    {
        float high = 0;
        Vector2 moved = default, runs = default;
        foreach (ref readonly var wave in Long.AsSpan())
        {
            var (s, c) = Sea.SinCos(Vector2.Dot(wave.K, at) - wave.Speed * sea.Time + wave.Phase);
            float a = wave.Height * calm;
            high += a * c;
            moved -= wave.Way * (a * s);
            runs += wave.Way * (a * c * wave.Flow);
        }
        for (int i = 0; i < 2; i++)
        {
            var wall = i == 0 ? sea.First : sea.Second;
            if (wall.Height <= 0) continue;
            var from = Sea.Wall(wall, at, calm);
            high += from.Y;
            moved += new Vector2(from.X, from.Z);
            runs += wall.Way * (from.Y * wall.Speed);
        }
        return (high, moved, runs);
    }

    private void Spread(in Ship ship)
    {
        Vector2 way = ship.Way, beam = ship.Beam, corner = Corner + new Vector2(Cell / 2) - ship.Place;
        const float Down = Sea.Gravity * Step / Cell, Up = Tank * Step / Cell;
        // The hull and the water that it pushes, in the cells along it.
        Array.Clear(_hull);
        // The box on the grid that holds the ship and her wake.
        var middle = (way * -9 - corner) / Cell;
        float longer = (MathF.Abs(way.X) * 115 + MathF.Abs(beam.X) * 22) / Cell, wider = (MathF.Abs(way.Y) * 115 + MathF.Abs(beam.Y) * 22) / Cell;
        int left = Math.Max(1, (int)(middle.X - longer)), right = Math.Min(Wide - 2, (int)(middle.X + longer) + 1), top = Math.Max(1, (int)(middle.Y - wider)), bottom = Math.Min(Deep - 2, (int)(middle.Y + wider) + 1);
        for (int k = top; k <= bottom; k++)
            for (int i = left; i <= right; i++)
            {
                var off = corner + new Vector2(i, k) * Cell;
                float x = Vector2.Dot(off, way), z = Vector2.Dot(off, beam), beside = MathF.Abs(z);
                if (x is < -124 or > 106 || beside > 22) continue;
                int n = k * Wide + i, side = z < 0 ? 0 : 1;
                float at = Math.Clamp((x - First) / Between, 0, Stations - 1.001f);
                int station = (int)at;
                at -= station;
                float wide = Mix(_wide[station * 2 + side], _wide[station * 2 + 2 + side], at), push = Mix(_push[station * 2 + side], _push[station * 2 + 2 + side], at);
                float away = beside - wide;
                if (x > -105 && x < 104 && away < 0) _hull[n] = true;
                else if (x > First)
                {
                    float share = MathF.Max(0, 1 - MathF.Abs(away - 2) / 2) / 2;
                    if (share > 0)
                    {
                        _high[n] += push * share * Step;
                        // Water that is thrown aside is white.
                        _foam[n] += (MathF.Max(push, 0) * .085f + MathF.Abs(push) * .012f) * share * 2 * Step;
                    }
                }
                // The screw leaves a boiling wake.
                if (x < -104 && beside < 11) _foam[n] = MathF.Max(_foam[n], .78f * Sea.Smooth(11, 6, beside) * Sea.Smooth(-104, -109, x));
            }
        for (int k = 1; k < Deep; k++)
        {
            int n = k * Wide + 1;
            for (int i = 1; i < Wide; i++, n++)
            {
                _along[n] = _hull[n] || _hull[n - 1] ? 0 : _along[n] - Down * (_high[n] - _high[n - 1]);
                _across[n] = _hull[n] || _hull[n - Wide] ? 0 : _across[n] - Down * (_high[n] - _high[n - Wide]);
            }
        }
        const float Keep = 1 - .16f * Step, Fades = 1 - Step / 9;
        for (int k = 1; k < Deep - 1; k++)
        {
            int n = k * Wide + 1;
            // Nothing comes back from the edges of the grid.
            float rim = MathF.Min(k, Deep - 1 - k), soak = rim < 8 ? 1 - (8 - rim) * .012f : 1;
            for (int i = 1; i < Wide - 1; i++, n++)
            {
                float round = _high[n - 1] + _high[n + 1] + _high[n - Wide] + _high[n + Wide] - 4 * _high[n];
                // Inside the hull the field only reaches in from the edge, so that nothing dips where the water meets the plates.
                _spare[n] = _hull[n] ? _high[n] + round * .22f : (_high[n] - Up * (_along[n + 1] - _along[n] + _across[n + Wide] - _across[n]) + round * .012f) * Keep * soak;
            }
        }
        Edge(_spare);
        (_high, _spare) = (_spare, _high);
        // Foam drifts with the water, and more of it appears where the surface gets too steep.
        for (int k = 1; k < Deep - 1; k++)
        {
            int n = k * Wide + 1;
            for (int i = 1; i < Wide - 1; i++, n++)
            {
                if (_foam[n] < .002f && _foam[n - 1] + _foam[n + 1] + _foam[n - Wide] + _foam[n + Wide] < .008f && MathF.Abs(_high[n]) < .3f)
                {
                    _spare[n] = 0;
                    continue;
                }
                float x = i - (_along[n] + _along[n + 1]) * (.5f * Step / Cell), z = k - (_across[n] + _across[n + Wide]) * (.5f * Step / Cell);
                x = Math.Clamp(x, 0, Wide - 1.001f);
                z = Math.Clamp(z, 0, Deep - 1.001f);
                int a = (int)x, b = (int)z, m = b * Wide + a;
                (x, z) = (x - a, z - b);
                float foam = Mix(Mix(_foam[m], _foam[m + 1], x), Mix(_foam[m + Wide], _foam[m + Wide + 1], x), z);
                float dx = (_high[n + 1] - _high[n - 1]) / (2 * Cell), dz = (_high[n + Wide] - _high[n - Wide]) / (2 * Cell), steep = dx * dx + dz * dz;
                if (steep > .09f && !_hull[n]) foam += MathF.Min((steep - .09f) * 8, 3) * Step;
                // Fresh foam falls together fast. What is left lies on the water for long.
                _spare[n] = MathF.Min(foam * Fades - Step * .55f * MathF.Max(foam - .42f, 0), 1.2f);
            }
        }
        Edge(_spare);
        (_foam, _spare) = (_spare, _foam);
    }

    private static void Edge(float[] field)
    {
        for (int i = 0; i < Wide; i++) field[i] = field[(Deep - 1) * Wide + i] = 0;
        for (int k = 0; k < Deep; k++) field[k * Wide] = field[k * Wide + Wide - 1] = 0;
    }

    /// <summary>What the ship adds to the height of the sea at a place on the map.</summary>
    public float Height(Vector2 at, float blend = 1)
    {
        at = at / Cell - new Vector2(_x + .5f, _z + .5f);
        if (at.X < 0 || at.Y < 0 || at.X >= Wide - 1 || at.Y >= Deep - 1) return 0;
        int a = (int)at.X, b = (int)at.Y, n = b * Wide + a;
        float x = at.X - a, z = at.Y - b;
        float part = Part(blend);
        return Mix(Mix(One(n), One(n + 1), x), Mix(One(n + Wide), One(n + Wide + 1), x), z);

        float One(int n) => Shown(_was[n] + (_high[n] - _was[n]) * part);
    }

    /// <summary>The field moves every second tick, and the picture between its last two steps.</summary>
    private float Part(float blend) => Math.Clamp((_wait + blend) / Every, 0, 1);

    /// <summary>Water that is pushed too high falls apart.</summary>
    private static float Shown(float high) => high > 0 ? high / (1 + high * .055f) : high / (1 - high * .16f);

    /// <summary>Writes the field between the last two steps into a picture: the height in red and green, and the foam in blue.</summary>
    public void Draw(Atlas picture, float blend)
    {
        var pixels = picture.Pixels;
        float part = Part(blend);
        for (int n = 0; n < Many; n++)
        {
            int high = Math.Clamp((int)((Shown(_was[n] + (_high[n] - _was[n]) * part) + 16) * 2048), 0, 65535);
            pixels[n * 4] = (byte)(high >> 8);
            pixels[n * 4 + 1] = (byte)high;
            pixels[n * 4 + 2] = (byte)Math.Clamp((_foamWas[n] + (_foam[n] - _foamWas[n]) * part) * 212, 0, 255);
            pixels[n * 4 + 3] = 255;
        }
        picture.MarkPixelsChanged();
    }
}
