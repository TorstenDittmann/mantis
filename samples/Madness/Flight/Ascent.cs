using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The way up to the pass: two minutes along the left wall of the valley, straight toward the edge that one has to clear. The wind climbs the rock and
/// carries the plane, and drifting snow shows where. Two clouds hang on the wall, and what comes out of them is frost, ice and rock. A cave that somebody
/// has built breathes across the way.
/// </summary>
internal sealed class Ascent
{
    /// <summary>The way that a good pilot takes, from the foot of the wall to the open gap, in the coordinates of the pass.</summary>
    public static readonly Vector3[] Way = [new(-700, -880, 9600), new(-1650, -770, 8200), new(-2220, -570, 6900), new(-2260, -430, 6150), new(-2080, -290, 5500), new(-1790, -110, 4750), new(-1500, 0, 4100), new(-900, 110, 3500), new(-420, 215, 3000)];
    /// <summary>The caves of this wall: where along it, how high and how large. The first one breathes at whoever passes.</summary>
    public static readonly (float Z, float Y, float Size, int Shape)[] Caves = [(6120, -480, 2.3f, 0), (5700, -190, 1.7f, 3), (4350, 10, 1.6f, 5)];
    /// <summary>The rock is left free around the caves.</summary>
    public static bool Keeps(float x, float y, float z) { foreach (var c in Caves) if (MathF.Abs(z - c.Z) < 52 * c.Size && y - c.Y > -60 * c.Size && y - c.Y < 62 * c.Size && x < -1000 && x > -3600) return true; return false; }

    /// <summary>A cloud that hangs on the wall: from where to where it lies across the way, and how far it reaches.</summary>
    private readonly record struct Cloud(Vector3 From, Vector3 To, float Wide);
    private static readonly Cloud[] Clouds = [new(new(-2190, -350, 5720), new(-1980, -240, 5260), 230), new(new(-1390, 20, 3960), new(-1190, 55, 3780), 190)];
    /// <summary>How deep a point is in a cloud, from 0 to 1.</summary>
    public static float Inside(Vector3 at)
    {
        float most = 0; foreach (var c in Clouds) { var way = c.To - c.From; float t = Math.Clamp(Exact.Dot(at - c.From, way) / Exact.Dot(way, way), 0, 1); most = MathF.Max(most, Range.Smooth(c.Wide, c.Wide * .55f, Exact.Length(at - c.From - Exact.Scale(way, t)))); }
        return most;
    }

    // Where the way is at a distance from the pass.
    private static float Middle(float z) { for (int i = 1; i < Way.Length; i++) if (z >= Way[i].Z) return Way[i].X + (Way[i - 1].X - Way[i].X) * Math.Clamp((z - Way[i].Z) / (Way[i - 1].Z - Way[i].Z), 0, 1); return Way[^1].X; }
    /// <summary>How the air moves here: up along the wall, most of all close to it, down where a buttress throws a shadow, and out of the cave.</summary>
    public Vector3 Air(int tick, Vector3 at, Vector3 wind)
    {
        // Toward the rock it gets better, and away from it there is nothing.
        float off = at.X - (Middle(at.Z) - 60), side = off > 0 ? off / 260 : off / 420, close = 1 / (1 + side * side * (1 + side * side));
        float band = Range.Smooth(8300, 7800, at.Z) * Range.Smooth(2700, 3100, at.Z), lee = Range.Smooth(8900, 8700, at.Z) * Range.Smooth(8200, 8400, at.Z) + Range.Smooth(4560, 4450, at.Z) * Range.Smooth(3950, 4060, at.Z);
        // Before the edge the wind piles up, and it lifts most whoever is low.
        float pile = Range.Smooth(4000, 3700, at.Z) * Math.Clamp(Short(at) / 22, 0, 7), up = close * ((11 + pile) * band * (1 - .9f * MathF.Min(1, lee)) - 7 * lee); var air = new Vector3(wind.X, wind.Y * .35f + up, wind.Z);
        // The cloud throws the plane about.
        float cloud = Inside(at); if (cloud > 0) air += new Vector3(7 * cloud * Aloft.Noise(tick / 53f, 9, at.Z / 300), 5 * cloud * Aloft.Noise(tick / 41f, at.Z / 260, 5), 0);
        if (_blows > 0) { float near = Range.Smooth(420, 160, MathF.Abs(at.Z - _mouth.Z)) * Range.Smooth(700, 350, at.X - _mouth.X); air += new Vector3(15 * near * _blows, -Math.Clamp((at.X - _plane.X) / 11, -1, 1) * 4.2f * near * _blows, 0); }
        return air;
    }

    private readonly Vector3 _mouth; private Vector3 _plane; private int _pipes = -1, _blew = -1; private float _blows;
    /// <summary>The great cave, once the chapter has set it into the wall.</summary>
    public Ascent(Level level, Plumes plumes)
    {
        _mouth = level.Places.OfType<Mouths>().FirstOrDefault()?.All.Where(m => MathF.Abs(m.At.Z - Caves[0].Z) < 30 && m.At.X < -1000).Select(m => m.At + m.Out * m.Wide * 5).DefaultIfEmpty(new(-2400, Caves[0].Y + 30, Caves[0].Z)).First() ?? default;
        // Snow that climbs the rock between the wall and the way, a curtain every few hundred metres.
        var ground = level.Ground!; foreach (var (z, strong) in ((float, float)[])[(8050, .8f), (7600, 1), (7150, 1), (6650, 1), (5000, 1), (4680, .9f), (3950, .7f), (3250, .8f)])
        {
            float x = Middle(z) - 130, low = High(z) - 330; while (x > Middle(z) - 900 && ground.Height(x, z) < low) x -= 20; plumes.Banners.Add(new(new(x + 25, MathF.Max(low, ground.Height(x + 25, z) + 8), z), new(1.2f, 13, -1.5f), 44, 38, 44, 0, _ => strong, 1.1f));
        }
        // Before anybody hears it, a thin breath hangs before the great cave. Then it comes.
        plumes.Banners.Add(new(_mouth, new(24, 3, 14), 40, 13, 40, 0, tick => _blew >= 0 && tick >= _blew && tick < _blew + 230 ? 1 : _pipes >= 0 && tick >= _pipes ? .5f : .14f, 1.5f));
    }
    private static float High(float z) { for (int i = 1; i < Way.Length; i++) if (z >= Way[i].Z) return Way[i].Y + (Way[i - 1].Y - Way[i].Y) * Math.Clamp((z - Way[i].Z) / (Way[i - 1].Z - Way[i].Z), 0, 1); return Way[^1].Y; }
    /// <summary>How far a plane is below the height that it should have here, in metres.</summary>
    public static float Short(Vector3 at) => High(at.Z) - at.Y;

    /// <summary>What the cave does while the plane comes closer: it pipes, higher and higher, and then it breathes out.</summary>
    public void Hears(World world, Vector3 plane)
    {
        _plane = plane; float left = plane.Z - _mouth.Z, far = Exact.Length(plane - _mouth); if (_pipes < 0 && left < 900) _pipes = world.Tick; if (_blew < 0 && left < 190) { _blew = world.Tick; world.Say("gust", plane + Exact.Scale(_mouth - plane, MathF.Min(1, 60 / far)), Vector3.UnitX, 1, "pass", "left"); }
        int since = world.Tick - _blew; _blows = _blew < 0 ? 0 : Math.Clamp(since / 25f, 0, 1) * Math.Clamp((190 - since) / 60f, 0, 1); if (world.Tick % 6 != 0 || _pipes < 0 || left < -500) return;
        world.Say(_blows > 0 ? "gust" : "pipe", plane + Exact.Scale(_mouth - plane, MathF.Min(1, 60 / far)), Vector3.UnitX, _blows > 0 ? _blows : .15f + .85f * Range.Smooth(900, 200, left), "pass", "left");
    }

    private readonly PuffField _puffs = new(170, new() { Erosion = .85f, Translucency = .75f, Billows = 3 });
    /// <summary>The clouds as heaps of torn mist that hang on the rock. Inside them the air of the chapter is full of it.</summary>
    public void Draw(Scene scene, in Sight sight)
    {
        if (scene.Lighting is not { } light) return; float now = light.EyeTime.W, time = sight.Seconds; var eye = sight.Eye; _puffs.Clear(); int number = 0; foreach (var c in Clouds)
        {
            number++; var way = c.To - c.From; if (eye.Z < c.To.Z - 900) continue; static float H(int i, int k) => Masonry.Hash(i, k, 7100);
            for (int i = 0; i < 80; i++)
            {
                // Torn off at the front, new at the back, and never as wide as it is long.
                float t = (H(i, number) + time * .006f) % 1, round = H(i, number + 20) * MathF.Tau, r = c.Wide * (.25f + .75f * MathF.Sqrt(H(i, number + 40))); var at = c.From + way * (t * 1.5f - .25f) + new Vector3(MathF.Cos(round) * r * 1.35f - 70 * H(i, number + 60), MathF.Sin(round) * r * .62f - 30, 0); float size = c.Wide * (.42f + .75f * H(i, number + 80)), near = Vector3.Distance(at, eye);
                float cover = .36f * MathF.Min(1, MathF.Min(t, 1 - t) * 6) * Math.Clamp((near - size * .7f) / size, 0, 1); if (cover > .01f) _puffs.Add(new(at, size, new(.86f, .90f, .96f), cover, H(i, number + 100), Wear: .3f + .3f * H(i, number + 120), Start: now - 40 - 30 * H(i, number + 140), Height: size * .6f));
            }
        }
        _puffs.Draw(scene);
    }
}
