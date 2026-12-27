using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject.Island;

/// <summary>The still water of the reed ferry, beside the road to Amagaura. Reeds higher than a man grow in it, and one way is kept open through them, from the landing to the other shore.</summary>
internal static class Lagoon
{
    public const float Level = 2.2f, Deep = 1.7f;
    /// <summary>The middle of the water, from the landing to the other shore.</summary>
    private static readonly Vector3 From = new(-147, 0, 343), To = new(-92, 0, 369);
    private const float Wide = 19;
    /// <summary>Where the way through the reeds begins and ends, and where it bends. One does not see the other shore from the landing.</summary>
    public static readonly Vector3[] Way = [new(-163.5f, 0, 337.5f), new(-146, 0, 336), new(-128, 0, 349), new(-112, 0, 366), new(-94, 0, 367), new(-76.5f, 0, 375)];

    private static bool Near(float x, float z) => x is > -200 and < -45 && z is > 295 and < 420;
    private static float Line(Vector3 p, ReadOnlySpan<Vector3> line) { float best = 99; for (int i = 0; i + 1 < line.Length; i++) best = MathF.Min(best, Ground.SegmentFar(p, line[i], line[i + 1])); return best; }
    private static float Uneven(float x, float z, float wave, uint seed) => SeededNoise.Value(new Vector2(x / wave, z / wave), seed) - .5f;
    /// <summary>Metres to the shore, less than nothing in the water.</summary>
    public static float Edge(float x, float z)
    {
        if (!Near(x, z)) return 99; var p = new Vector3(x, 0, z); float off = Line(p, [From, To]) - Wide + 13 * Uneven(x, z, 21, 611) + 4 * Uneven(x, z, 7, 612);
        // The way is always water, up to both landings.
        return MathF.Min(off, Line(p, Way) - 3.4f);
    }
    /// <summary>How far one is from the middle of the open way.</summary>
    public static float Off(float x, float z) => Near(x, z) ? Line(new(x, 0, z), Way) : 99;

    /// <summary>The land with the water in it.</summary>
    public static float Dig(float x, float z, float land)
    {
        float out_ = Edge(x, z); if (out_ > 13) return land;
        if (out_ < 0) return Level + .10f - .35f * MathF.Min(1, -out_ / 1.2f) - Easing.Smooth(MathF.Min(1, -out_ / 7)) * (.40f + (Deep - .40f) * (1 - Easing.Smooth((Off(x, z) - 1.6f) / 2.6f)));
        float bank = Level + .10f + .45f * Easing.Smooth(MathF.Min(1, out_ / 3)); return Mix(bank, land, Easing.Smooth(Math.Clamp((out_ - 2.5f) / 10.5f, 0, 1)));
    }

    /// <summary>How thick the reeds stand, from 0 to 1. They like a foot of water, wade out as far as they can, and leave dark holes.</summary>
    public static float Reeds(float x, float z)
    {
        float edge = Edge(x, z); if (edge > 2.5f) return 0; float way = Off(x, z), holes = Easing.Smooth((Uneven(x, z, 9, 613) + .36f) / .20f), deep = 1 - .15f * Easing.Smooth((-edge - 6) / 9);
        return Easing.Smooth((2.5f - edge) / 2.5f) * Easing.Smooth((way - 2.5f - 1.1f * Uneven(x, z, 4, 614)) / 1.1f) * holes * deep * Easing.Smooth((Coast.Landings.Off(x, z) - .25f) / .7f);
    }

    private static readonly WaterLook Dark = WaterLook.River with { Absorption = new(1.1f, .62f, .95f), Scatter = new(.010f, .017f, .008f), Turbidity = 1.6f, Foam = 0, Painted = true };
    private static readonly Lazy<Water> Still = new(() => new(Level, new WaterWaves(new(.6f, .4f), 4, .008f), new WaterBed(new(-200, 280), 156, Woods.Heights.At, 313).Basin(new(-128, 349), Level)) { Ripples = new(160, .25f) });
    private static WaterGeometry? _drawn; private static long _tick = -1;
    private static LiveReflection Mirror => field ??= new Func<LiveReflection>(() => { var one = LiveReflection.Floor(new(-120, Level, 356), new(52, .30f, 40), 6, 1024); one.Layers = Shades.Mirrored; one.LodError = 6; (one.Smallest, one.Every) = (8, 2); return one; })();

    /// <summary>Draws the water. The ferry lies in it.</summary>
    public static bool Pour(Canvas canvas, long tick, Coast.Ferry? ferry = null, Func<WaterLook, WaterLook>? under = null)
    {
        var eye = canvas.Eye; if (Edge(eye.X, eye.Z) > 60 && !canvas.Sees(new(-120, Level, 356), 60, 420)) return false;
        _drawn ??= new(Still.Value) { Sea = Dark, Rivers = Dark, Distance = 420, Spray = false };
        var look = eye.Y < Level + .02f && Edge(eye.X, eye.Z) < 0 && under != null ? under(Dark) : Dark; if (_drawn.Sea != look) _drawn.Sea = _drawn.Rivers = look;
        if (_tick < 0 || tick < _tick || tick > _tick + 8) _tick = tick - 1; for (; _tick < tick; _tick++) { ferry?.Wakes(Still.Value.Ripples!); Still.Value.Step(); }
        if (Edge(eye.X, eye.Z) < 45 && canvas.Scene.LiveReflections.Count == 0) canvas.Scene.LiveReflections.Add(Mirror);
        Waters.Boats(canvas.Scene, _drawn, canvas.Blend, ferry == null ? null : water => ferry.Pour(canvas, water)); return true;
    }
}
