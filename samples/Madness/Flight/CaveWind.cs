using System.Numerics;

namespace MantisProject;

/// <summary>
/// The gusts of the pass. The rock on both sides is full of caves, and before the wind comes out of one wall, the mouths there begin to pipe and snow
/// leaves them. Then it hits, lifts the wing on that side and pushes the plane to the other wall. Who listens leans into it before it arrives. No two
/// flights meet the same gusts, and every try makes them a little weaker.
/// </summary>
internal sealed class CaveWind
{
    /// <param name="At">The tick at which it hits.</param>
    /// <param name="Side">The wall it comes from: -1 left, 1 right.</param>
    private readonly record struct Gust(int At, int Long, int Side, float Hard);
    /// <summary>How many ticks the mouths pipe before the gust arrives.</summary>
    public const int Warning = 165;
    private readonly List<Gust> _all = []; private readonly Vector3[][] _mouths; private readonly Vector3 _lip;
    /// <summary>How the wind lets off, from 1 at the first try.</summary>
    public float Ease { get; private set; } = 1;
    /// <summary>The gust that nobody but Danforth hears.</summary>
    public int Lie { get; private set; } = -1;

    /// <param name="lip">The middle of the pass.</param>
    public CaveWind(Vector3 lip)
    {
        _lip = lip; var range = Flights.Middle; _mouths = [Side(-1), Side(1)];
        Vector3[] Side(int side) => [.. Enumerable.Range(0, 7).Select(i =>
        {
            float z = 1900 - i * 430, high = 150 + 70 * (i * 5 % 3), x = side * 60; while (MathF.Abs(x) < 1900 && Range.Height(lip.X + x + range.X, lip.Z + z + range.Z) - range.Y < lip.Y + high) x += side * 20; float face = side * 60; while (MathF.Abs(face) < MathF.Abs(x) && !Cliffs.Within(lip + new Vector3(face, high, z))) face += side * 6; return lip + new Vector3(MathF.Abs(face) < MathF.Abs(x) ? face : x - side * 25, high, z);
        })];
    }

    private static uint Dice(int a, int b) { uint h = (uint)(a * 374761393 + b * 668265263); h = (h ^ h >> 13) * 1274126177; return h ^ h >> 16; }
    private static float Share(int a, int b) => (Dice(a, b) & 0xffff) / 65536f;

    /// <summary>Think of new gusts, from now on.</summary>
    /// <param name="round">How many tries there have been, crashes too. The third one lets everybody through who holds on.</param>
    public void Begin(int tick, int round)
    {
        _all.Clear(); Ease = round switch { 0 => 1, 1 => .78f, 2 => .38f, _ => .15f }; int seed = tick * 31 + round * 7907 + 11, at = tick + 40 + (int)(200 * Share(seed, 1)) + Warning, lie = 1 + (int)(3 * Share(seed, 2)), side = Share(seed, 0) < .5f ? -1 : 1; Lie = -1;
        for (int i = 1; i < 40; i++)
        {
            int long1 = 130 + (int)(90 * Share(seed, i * 4)); _all.Add(new(at, long1, side, .78f + .32f * Share(seed, i * 4 + 1))); int calm = 60 + (int)(210 * Share(seed, i * 4 + 2)); if (i == lie) { calm += 170; Lie = at + long1 + 70; }
            at += long1 + calm + Warning; if (Share(seed, i * 4 + 3) < .5f || i > 1 && _all[^2].Side == side) side = -side; // Never three times from the same wall.
        }
    }

    /// <summary>The gust that pipes or blows now: from which wall, how loud its mouths are and how hard it blows, each from 0 to 1. Zero as the side means that the pass is calm.</summary>
    public (int Side, float Pipes, float Blows, int In) Now(int tick)
    {
        foreach (var g in _all)
        {
            int to = g.At - tick; if (to > Warning) break; if (tick > g.At + g.Long) continue; float up = Math.Clamp(-to / 22f, 0, 1), down = Math.Clamp((g.At + g.Long - tick) / 45f, 0, 1), near = Math.Clamp(1 - to / (float)Warning, 0, 1);
            return (g.Side, to > 0 ? .15f + .85f * near * near : down, to > 0 ? 0 : g.Hard * MathF.Min(up * up * (3 - 2 * up), down), Math.Max(0, to));
        }
        return default;
    }

    /// <summary>What a gust does to the air at a place. The wing on the side of the wall rises first.</summary>
    public Vector3 Push(int tick, Vector3 at, Vector3 plane)
    {
        var (side, _, blows, _) = Now(tick); if (blows <= 0) return default; var to = at - _lip; float along = Math.Clamp((2500 - to.Z) / 400, 0, 1) * Math.Clamp((to.Z + 900) / 300, 0, 1), hard = blows * Ease * along;
        return new(-side * 17 * hard, side * Math.Clamp((at.X - plane.X) / 11, -1, 1) * 4.6f * hard, 0);
    }

    /// <summary>The mouths, from which snow goes into the air as soon as they pipe.</summary>
    public void Show(Plumes plumes)
    {
        for (int s = 0; s < 2; s++)
        {
            int side = s * 2 - 1; for (int i = 0; i < _mouths[s].Length; i++)
            {
                int late = i * 9; float reach = MathF.Abs(_mouths[s][i].X - _lip.X); plumes.Banners.Add(new(_mouths[s][i], new(-side * (30 + reach * .02f), 2 + reach * .004f, 7), 34 + reach * .075f, 9, 26, 0, tick => { var now = Now(tick - late); return now.Side == side ? MathF.Max(now.Pipes * .8f, now.Blows) * MathF.Min(1, Ease + .2f) : 0; }, 1.5f));
                // The right wall is far away. Its snow is on the way across the pass before the mouths are heard, and arrives together with the wind.
                if (side > 0) plumes.Banners.Add(new(_lip + new Vector3(250, 150 + 60 * (i * 3 % 4 - 1), _mouths[s][i].Z - _lip.Z), new(-110, -4, 6), 70, 6.5f, 34, 0, tick => { var now = Now(tick + 130); return now.Side > 0 && now.Blows < .3f ? .9f * MathF.Min(1, Ease + .2f) : 0; }, 2.1f));
            }
        }
    }

    /// <summary>Let the mouths next to the plane pipe. Their pitch rises until the gust is there.</summary>
    public void Pipe(World world, Vector3 plane)
    {
        if (world.Tick % 6 != 0 || Now(world.Tick) is not { Side: not 0 } now) return; Vector3 best = default; float far = float.MaxValue; foreach (var m in _mouths[now.Side < 0 ? 0 : 1]) { float d = Exact.Length(m - plane); if (d < far) (best, far) = (m, d); }
        // Close enough to be heard over three engines, from the side it is on.
        world.Say(now.Blows > 0 ? "gust" : "pipe", plane + Exact.Scale(best - plane, MathF.Min(1, 60 / far)), new(-now.Side, 0, 0), now.Blows > 0 ? now.Blows : now.Pipes, "pass", now.Side < 0 ? "left" : "right");
    }
}
