using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject.Island;

/// <summary>The sea round the island and the stream of the first valley, as one sees them. Nobody floats, so the rules need only <see cref="Valley.Level"/> and <see cref="Isle.Sea"/>.</summary>
internal sealed class Waters
{
    private readonly Water _water;
    private readonly WaterGeometry _shown;
    private long _tick = -1;
    // Between the hills of the bay no wind reaches the water. Whoever is there cannot see the waves of the open sea, so all of it lies still for him, and rises as he comes out.
    private Water? _still; private WaterGeometry? _calm;

    public Waters()
    {
        var bed = new WaterBed(new(Isle.Middle.X - 1400, Isle.Middle.Z - 1400), 2800, Woods.Heights.At, 513);
        // The bed of the path is the bank. The water stands half a metre below it.
        static TerrainPath Bed(float from, float to)
        {
            int steps = (int)((from - to) / 2); var line = Enumerable.Range(0, steps + 1).Select(i => float.Lerp(from, to, (float)i / steps)).Select(x => new Vector3(x, Valley.Level(x) + .5f, Valley.Stream(x))).ToArray();
            return new(line, line.Select(p => 4.4f + 2 * Valley.Wide(p.X)).ToArray(), 1.5f, .9f);
        }
        const float ledge = Valley.Ledge + .05f; float z = Valley.Stream(ledge), high = Valley.Level(ledge) - .22f;
        var upper = new River(Bed(Valley.Spring, ledge), 1.6f, .5f) { Margin = .5f };
        var stream = new River(Bed(Valley.Ledge - .2f, Valley.Sink), 1.5f, .5f, [.. Valley.Rocks().Select(r => new Vector3(r.At.X, r.At.Z, r.Radius))]) { Margin = .5f };
        _water = new(Isle.Sea, new WaterWaves(new(.5f, 1), 15, .4f), bed, upper, stream, White.Brook.Water()) { Ripples = new(128, .125f) { Fade = 1.3f, WaveSpeed = 1.3f } };
        // Whoever looks down the stream has the south at the left hand.
        _water.PourInto(_water, new(ledge, high, z + 1.9f), new(ledge, high, z - 1.9f));
        _shown = new(_water) { Distance = 3000, HiddenByGround = true, Rivers = new(new(.75f, .42f, .55f), new(.018f, .024f, .012f), .02f, .5f, .8f, Painted: true), Sea = WaterLook.Sea with { Painted = true } };
    }

    /// <summary>Draws a water with boats in it. What closes a boat has to be drawn before the water around it.</summary>
    public static void Boats(Scene scene, WaterGeometry water, float blend, Action<WaterGeometry>? hulls)
    {
        int from = scene.Batches.Count; water.Append(scene, blend); if (hulls == null) return; int all = scene.Batches.Count; hulls(water); if (scene.Batches.Count == all) return;
        var sorted = scene.Batches.GetRange(from, scene.Batches.Count - from).OrderBy(b => b.Mesh.Shading?.State.Order ?? 0).ToArray(); scene.Batches.RemoveRange(from, sorted.Length); scene.Batches.AddRange(sorted);
    }

    /// <summary>
    /// A mirror draws the whole world once more, also where its water lies behind a bank. So one walks outward over the land on every side that the picture shows, and a mirror of which one meets no water is left out.
    /// Trees and houses do not count, only the land. A mirror that does not lie over low land, such as a wet floor, stays.
    /// </summary>
    public static void Mirrors(Scene scene, Vector3 eye) { if (scene.LiveReflections.Count > 0) scene.LiveReflections.RemoveAll(one => one.IsFloor && !Shown(one, eye, scene.ViewProjection)); }
    internal static bool Shown(LiveReflection one, Vector3 eye, in Matrix4x4 view)
    {
        // In a cave or a cellar the land says nothing.
        const int Sides = 160, Steps = 30; float level = one.Center.Y, drop = level - eye.Y; if (drop >= 0 || Woods.Heights.At(eye.X, eye.Z) > eye.Y) return true;
        float over = Vector2.Distance(Vector2.Abs(new(eye.X - one.Center.X, eye.Z - one.Center.Z)), new(-one.Extents.X, -one.Extents.Z)), grows = MathF.Pow(MathF.Max(over, 2), 1f / Steps);
        // A little more than the picture, because what comes into it has to be there already.
        static bool In(Vector4 c) => c.W > 0 && MathF.Abs(c.X) < 1.1f * c.W + .5f && MathF.Abs(c.Y) < 1.1f * c.W + .5f;
        for (int i = 0; i < Sides; i++)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.Tau / Sides); if (!In(Vector4.Transform(new Vector3(eye.X + cos * over, level, eye.Z + sin * over), view)) && !In(Vector4.Transform(new Vector3(eye.X + cos * 6, level, eye.Z + sin * 6), view))) continue;
            float rise = float.NegativeInfinity, far = 1; for (int k = 0; k <= Steps; k++, far *= grows)
            {
                var at = new Vector3(eye.X + cos * far, level, eye.Z + sin * far); float land = Woods.Heights.At(at.X, at.Z);
                if (land < level && drop / far > rise && MathF.Abs(at.X - one.Center.X) < one.Extents.X && MathF.Abs(at.Z - one.Center.Z) < one.Extents.Z && In(Vector4.Transform(at, view))) return true; rise = MathF.Max(rise, (land - eye.Y) / far);
            }
        }
        for (int j = -4; j <= 4; j++) for (int i = -4; i <= 4; i++) if (Woods.Heights.At(one.Center.X + one.Extents.X * i / 4.5f, one.Center.Z + one.Extents.Z * j / 4.5f) < level) return false; return true;
    }

    /// <summary>The sea stands at another height. After a jump, such as a night of sleep, it is there at once.</summary>
    private static void Falls(Water water, float to) { bool jump = MathF.Abs(water.Level - to) > .02f; water.Level = to; if (jump) water.Step(); }

    public void Append(Scene scene, long tick, float blend, float? calm = null, Action<WaterGeometry>? hulls = null, Action<WaterRipples>? stirs = null, float? level = null)
    {
        if (level is { } high) { Falls(_water, high); if (_still != null) Falls(_still, high); }
        if (calm is { } swell)
        {
            _still ??= new(level ?? Isle.Sea, Coast.Tides.Waves(0), new WaterBed(new(-470, 440), 860, Woods.Heights.At, 861)) { Ripples = new(128, .125f) { Fade = 1.5f, WaveSpeed = 1.3f } }; _calm ??= new(_still) { Distance = 3000, HiddenByGround = true, Sea = new(new(.75f, .34f, .40f), new(.010f, .026f, .020f), .22f, .30f, .25f, Painted: true) };
            _still.Waves = Coast.Tides.Waves(swell); if (tick < _tick || tick > _tick + 8) _tick = tick - 1; if (_still.Tick != _tick) _still.Tick = _water.Tick = _tick; stirs?.Invoke(_still.Ripples!); for (; _tick < tick; _tick++) { _still.Step(); _water.Step(); } Boats(scene, _calm, blend, hulls); return;
        }
        // It only has to move on, not to know everything that happened.
        if (tick < _tick || tick > _tick + 8) _tick = tick - 1; if (_water.Tick != _tick) _water.Tick = _tick; stirs?.Invoke(_water.Ripples!); for (; _tick < tick; _tick++) _water.Step();
        _shown.Append(scene, blend);
    }
}
