using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>
/// The firefly marsh, the land of it. Two armies met here in the fog, one from the north and one from the south, and both lost. A dike runs between them from the road to a mound in the west,
/// and the water beside it is as deep as an ankle. Whoever stands on the road looks along both lines.
/// </summary>
internal static class Marsh
{
    /// <summary>The middle, how high the water stands, and half of how long and wide it is.</summary>
    public static readonly Vector3 Middle = new(-281, 0, 440);
    public const float Level = -1.9f, Long = 38, Wide = 25;
    /// <summary>How far from the dike the front of each army stands, and where its frame for the gong is.</summary>
    public const float Front = 8.5f, Behind = 19.5f;
    /// <summary>Where the dike ends, and where each general threw his gong: behind his own people, where nobody saw it.</summary>
    public static readonly Vector3 Mound = Middle + new Vector3(-32, 0, 0);
    public static Vector3 Frame(int side) => Middle + new Vector3(-6 * side, 0, side * Behind);
    public static Vector3 Hole(int side) => Middle + new Vector3(17 * side - 3, 0, side * (Behind - 1.5f));

    private static bool Near(float x, float z) => MathF.Abs(x - Middle.X) < Long + 32 && MathF.Abs(z - Middle.Z) < Wide + 32;
    private static float Uneven(float x, float z, float wave, uint seed) => SeededNoise.Value(new Vector2(x / wave, z / wave), seed) - .5f;
    private static float Ease(float a, float b, float t) => Easing.Smooth(Math.Clamp((t - a) / (b - a), 0, 1));

    /// <summary>Metres to the shore, less than nothing in the marsh.</summary>
    public static float Edge(float x, float z)
    {
        if (!Near(x, z)) return 99; const float round = 15; float dx = MathF.Abs(x - Middle.X) - Long + round, dz = MathF.Abs(z - Middle.Z) - Wide + round;
        float off = MathF.Sqrt(MathF.Max(dx, 0) * MathF.Max(dx, 0) + MathF.Max(dz, 0) * MathF.Max(dz, 0)) + MathF.Min(0, MathF.Max(dx, dz)) - round + 7 * Uneven(x, z, 17, 621) + 2.4f * Uneven(x, z, 5, 622);
        return off < 14 ? MathF.Max(off, 5.2f - Isle.RoadOff(x, z)) : off;
    }
    /// <summary>How far the dike is, from the road to the mound.</summary>
    public static float Dike(float x, float z) => MathF.Sqrt(MathF.Pow(MathF.Max(0, Mound.X - x), 2) + MathF.Pow(z - Line(x), 2));
    /// <summary>The dike bends a little, as dikes do that were made by hand.</summary>
    public static float Line(float x) => Middle.Z + 1.5f * MathF.Sin((x - Middle.X) * .11f) * Ease(-Long - 4, -Long + 12, x - Middle.X - 2 * Long) + .9f * MathF.Sin((x - Middle.X) * .23f);

    /// <summary>The land with the marsh in it.</summary>
    public static float Dig(float x, float z, float land)
    {
        float out_ = Edge(x, z); if (out_ > 14) return land; var p = new Vector3(x, 0, z);
        float bed = Level - Ease(0, 2.5f, -out_) * (.12f + .20f * Ease(-.15f, .35f, Uneven(x, z, 6, 623)));
        // Tussocks that stand just out of the water, and none where the lines go against each other.
        float open = Ease(3, 6, MathF.Abs(z - Middle.Z)) * (1 - Ease(11, 14, MathF.Abs(z - Middle.Z))); bed = Mix(bed, Level + .10f, Ease(.17f, .30f, Uneven(x, z, 4.2f, 624)) * (1 - open) * .9f);
        for (int s = -1; s <= 1; s += 2) { bed = Mix(Level + .16f, bed, Ease(1.7f, 3.4f, Far(p, Frame(s)))); bed = Mix(Level - .40f, bed, Ease(.8f, 3, Far(p, Hole(s)))); }
        if (out_ < 0) return Mix(Level + .75f, Mix(Level + .34f, bed, Ease(1.0f, 2.3f, Dike(x, z))), Ease(2.4f, 6, Far(p, Mound)));
        float bank = Level + .05f + .45f * Ease(0, 3, out_); return Mix(bank, land, Ease(2, 14, out_));
    }

    /// <summary>How thick the reeds stand, from 0 to 1. They stand round the marsh and behind both armies, and leave the side of the road open.</summary>
    public static float Reeds(float x, float z)
    {
        float edge = Edge(x, z); if (edge > 2.2f) return 0; float seen = Ease(16, 24, x - Middle.X) * (1 - Ease(13, 18, MathF.Abs(z - Middle.Z)));
        float rim = Ease(-8.5f - 3 * Uneven(x, z, 5, 625), -5, edge) * Ease(2.2f, .4f, edge), holes = Ease(-.34f, -.12f, Uneven(x, z, 7, 626)); var p = new Vector3(x, 0, z);
        return rim * holes * (1 - seen) * Ease(1.4f, 2.8f, Dike(x, z)) * Ease(5, 7, Far(p, Mound)) * MathF.Min(Ease(2.2f, 3.6f, Far(p, Frame(1))), Ease(2.2f, 3.6f, Far(p, Frame(-1)))) * MathF.Min(Ease(1.2f, 2.4f, Far(p, Hole(1))), Ease(1.2f, 2.4f, Far(p, Hole(-1))));
    }
    /// <summary>Sedge on what stands out of the water, and thinly in it.</summary>
    public static float Sedge(float x, float z)
    {
        if (Edge(x, z) > .5f) return 0; float dike = Dike(x, z), high = Ground.Height(x, z) - Level; return high < -.22f ? 0 : dike < .55f ? .04f : Math.Clamp(.10f + .9f * Ease(-.08f, .10f, high), 0, 1) * Ease(1.2f, 2.5f, Far(new(x, 0, z), Mound));
    }

    /// <summary>How much of the ground is bare mud, from 0 to 1: all that the water covers, and the middle of the dike where one walks.</summary>
    public static float Mud(float x, float z)
    {
        float edge = Edge(x, z); if (edge > 1.6f) return 0; float high = Ground.Height(x, z) - Level; return Ease(1.6f, .2f, edge + 2 * Uneven(x, z, 2.3f, 627)) * MathF.Max(Ease(.08f, -.04f, high), 1 - Ease(.35f, .8f, Dike(x, z)));
    }

    /// <summary>How deep the water is where somebody stands.</summary>
    public static float Depth(Vector3 p) => Edge(p.X, p.Z) > 0 ? 0 : MathF.Max(0, Level - p.Y);

    // ---------------------------------------------------------------- the water

    private static readonly WaterLook Dark = WaterLook.River with { Absorption = new(1.5f, 1.0f, 1.5f), Scatter = new(.010f, .012f, .006f), Turbidity = 2.4f, Foam = 0, Painted = true };
    private static readonly Lazy<Water> Still = new(() => new(Level, new WaterWaves(new(.6f, .4f), 2.5f, .004f), new WaterBed(new(Middle.X - 50, Middle.Z - 50), 100, static (x, z) => Edge(x, z) > 1.5f ? Level + 3 : Woods.Heights.At(x, z), 201)) { Ripples = new(256, .2f) });
    private static WaterGeometry? _drawn; private static long _tick = -1;
    private static LiveReflection Mirror => field ??= new Func<LiveReflection>(() => { var one = LiveReflection.Floor(Middle with { Y = Level }, new(Long + 8, .30f, Wide + 8), 6, 1024); one.Layers = Shades.Mirrored; one.LodError = 6; (one.Smallest, one.Every) = (8, 2); return one; })();
    public static void Pour(Canvas canvas, long tick)
    {
        var eye = canvas.Eye; float off = Edge(eye.X, eye.Z); if (off > 40 && !canvas.Sees(Middle with { Y = Level }, 50, 300)) return;
        _drawn ??= new(Still.Value) { Sea = Dark, Rivers = Dark, Distance = 300, Spray = false };
        Still.Value.Ripples!.Focus = new(eye.X, eye.Z); if (_tick < 0 || tick < _tick || tick > _tick + 8) _tick = tick - 1; for (; _tick < tick; _tick++) Still.Value.Step();
        if (off < 40 && canvas.Scene.LiveReflections.Count == 0) canvas.Scene.LiveReflections.Add(Mirror);
        Waters.Boats(canvas.Scene, _drawn, canvas.Blend, null);
    }
    public static void Splash(Vector3 at, float radius, float deep) { if (Still.IsValueCreated) Still.Value.Ripples!.Splash(new(at.X, at.Z), radius, deep); }
}
