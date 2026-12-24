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
        var stream = new River(Bed(Valley.Ledge - .2f, Valley.Sink), 1.5f, .5f, [new(18.5f, Valley.Stream(18.5f) + 1, .35f), new(9, Valley.Stream(9) - .8f, .4f), new(38, Valley.Stream(38) + .3f, .6f)]) { Margin = .5f };
        _water = new(Isle.Sea, new WaterWaves(new(.5f, 1), 15, .4f), bed, upper, stream);
        // Whoever looks down the stream has the south at the left hand.
        _water.PourInto(_water, new(ledge, high, z + 1.9f), new(ledge, high, z - 1.9f));
        _shown = new(_water) { Distance = 3000, Rivers = new(new(.75f, .42f, .55f), new(.018f, .024f, .012f), .02f, .8f, .8f) };
    }

    public void Append(Scene scene, long tick, float blend)
    {
        // It only has to move on, not to know everything that happened.
        if (tick < _tick || tick > _tick + 8) _tick = tick - 1; for (; _tick < tick; _tick++) _water.Step();
        _shown.Append(scene, blend);
    }
}
