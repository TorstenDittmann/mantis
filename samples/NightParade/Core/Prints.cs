using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using MantisProject.Hounds;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>One print in soft ground.</summary>
internal sealed class Print(long number, object who, Mark mark, Vector3 at, Vector3 ahead, bool left, float deep)
{
    /// <summary>Prints are numbered in the order in which they were made, over all who walk.</summary>
    public long Number => number; public object Who => who; public Mark Mark => mark; public Vector3 At => at; public Vector3 Ahead => ahead; public bool Left => left;
    /// <summary>How deep it was, from 0 to 1. A grown person who walks on a wet road leaves .35. Above .6 somebody carried more than they should.</summary>
    public float Deep = deep;
    /// <summary>What can still be read of it. Rain takes it away.</summary>
    public float Stays = deep;
    /// <summary>How often somebody stepped into it again.</summary>
    public int Again;
    /// <summary>A child has small feet: 1 for grown people and for beasts of the usual size.</summary>
    public float Size { get; init; } = 1;
    /// <summary>It lies under leaves and branches, where neither rain nor sun gets at it.</summary>
    public bool Lasts;
    /// <summary>Rain stands in it and holds the sky.</summary>
    public bool Floods;
    public bool Clear => Stays > Prints.Reads;
}

/// <summary>
/// Prints in wet earth: who went where, in what order, and how heavily. Whoever hunts by them asks <see cref="Next"/> again and again and goes exactly the way that somebody else has gone.
/// Stones, boards, roofed ground and streets take none. Rain washes them out, a light print in a minute and a half, a deep one in four. A step into one's own old print leaves no new one.
/// Snow has its own, see <see cref="Blade.Trodden"/> and <see cref="Snowed"/>.
/// </summary>
internal sealed class Prints
{
    /// <summary>Below this nobody can read it any more, neither eye nor tongue.</summary>
    public const float Reads = .06f;
    /// <summary>From one step to the next, in metres.</summary>
    public const float Stride = .70f, Paws = .46f;
    private const int Most = 1600; private const float Cell = 2, Same = .42f;
    /// <summary>Who has gone here before you, and is not in the game.</summary>
    public static readonly object Before = "before";

    private static readonly ConditionalWeakTable<ProjectGame, Prints> Games = [];
    public static Prints Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static void Forget(ProjectGame w) => Games.Remove(w);

    private readonly List<Print> _all = []; private readonly Dictionary<(int, int), List<Print>> _cells = []; private readonly Dictionary<object, (Vector3 At, bool Left)> _last = []; private readonly HashSet<(int, int, int)> _passed = []; private long _number; private int _day; private float _hour;
    /// <summary>All that can be read, the oldest first.</summary>
    public IReadOnlyList<Print> All => _all;
    /// <summary>Grows with every print that comes or goes, for the picture.</summary>
    public int Changes { get; private set; }

    /// <summary>How well the ground takes a print, from 0 to 1.</summary>
    public static float Soft(ProjectGame w, Vector3 at)
    {
        var sky = Skies.Air.Over(w, at); float wet = Math.Clamp((sky.Wet - .25f) / .5f, 0, 1); if (wet <= 0 || sky.White > .3f || w.Here?.Kind is "town" or "village" || at.Y > Ground.Height(at.X, at.Z) + .10f) return 0;
        return Blade.Marsh.Depth(at) > .04f || Yokai.WetWoman.Depth(at) > .04f || Blade.Slick.Covered(w, at) ? 0 : Isle.RoadOff(at.X, at.Z) < 2.4f ? wet : wet * .8f;
    }

    /// <summary>The next print of somebody after the one with this number that can still be read and is not farther away than this. Null when the trail ends there.</summary>
    public Print? Next(object who, long after, Vector3 from, float reach)
    {
        int low = 0, high = _all.Count; while (low < high) { int mid = (low + high) / 2; if (_all[mid].Number <= after) low = mid + 1; else high = mid; }
        // Whoever reads does not see the whole trail. Forty steps on it may come back here, and that is a new beginning.
        for (int i = low, seen = 0; i < _all.Count && seen < 40; i++) if (_all[i].Who == who) { seen++; if (_all[i].Clear && Far(_all[i].At, from) <= reach) return _all[i]; }
        return null;
    }
    /// <summary>The youngest print within reach of a nose, of anybody or of one alone, and never of whoever asks.</summary>
    public Print? Freshest(Vector3 from, float reach, object? who = null, object? not = null)
    {
        Print? best = null; int r = (int)MathF.Ceiling(reach / Cell), x = (int)MathF.Floor(from.X / Cell), z = (int)MathF.Floor(from.Z / Cell);
        for (int a = x - r; a <= x + r; a++) for (int b = z - r; b <= z + r; b++) if (_cells.TryGetValue((a, b), out var cell)) foreach (var p in cell) if (p.Clear && (who == null || p.Who == who) && p.Who != not && (best == null || p.Number > best.Number) && Far(p.At, from) <= reach) best = p;
        return best;
    }

    /// <summary>Somebody goes here. Call it in every tick: it makes a print for each step.</summary>
    /// <param name="weighs">How deep it is on the softest ground, from 0 to 1.</param>
    public void Treads(ProjectGame w, object who, Mark mark, Vector3 feet, float weighs, float stride = Stride, float apart = .10f)
    {
        if (!_last.TryGetValue(who, out var was) || Far(was.At, feet) > 4) { _last[who] = (feet, false); return; }
        if (Far(was.At, feet) < stride) return; var ahead = Unit(Flat(feet - was.At)); _last[who] = (feet, !was.Left);
        float soft = Soft(w, feet); if (soft <= .05f) return; var at = feet + Scale(Right(ahead), was.Left ? -apart : apart); Leave(who, mark, at, ahead, was.Left, weighs * soft);
    }

    /// <summary>One print, wherever it comes from.</summary>
    public Print Leave(object who, Mark mark, Vector3 at, Vector3 ahead, bool left, float deep, float size = 1)
    {
        at = Ground.On(at); var key = Key(at);
        // Into one's own old print: that one gets deeper, and nobody can tell the way back.
        if (who != Before) for (int a = key.X - 1; a <= key.X + 1; a++) for (int b = key.Z - 1; b <= key.Z + 1; b++) if (_cells.TryGetValue((a, b), out var near)) foreach (var p in near)
            if (p.Who == who && p.Number < _number - 3 && p.Clear && Far(p.At, at) < Same) { p.Deep = MathF.Min(1, MathF.Max(p.Deep, deep) + .08f); p.Stays = MathF.Max(p.Stays, p.Deep * .9f); p.Again++; Changes++; return p; }
        if (_all.Count >= Most) Lose(0); var print = new Print(++_number, who, mark, at, Unit(Flat(ahead)), left, Math.Clamp(deep, 0, 1)) { Size = size }; _all.Add(print); if (!_cells.TryGetValue(key, out var cell)) _cells[key] = cell = []; cell.Add(print); Changes++; return print;
    }
    private static (int X, int Z) Key(Vector3 p) => ((int)MathF.Floor(p.X / Cell), (int)MathF.Floor(p.Z / Cell));
    private void Lose(int i) { var p = _all[i]; _all.RemoveAt(i); if (_cells.TryGetValue(Key(p.At), out var cell)) { cell.Remove(p); if (cell.Count == 0) _cells.Remove(Key(p.At)); } Changes++; }

    public void Tick(ProjectGame w)
    {
        var h = w.Hunter;
        if (h.Seated) _last.Remove(h); else Treads(w, h, Mark.Sandal, h.Feet, (h.Crouched ? .28f : .35f) + .10f * Math.Clamp((Far(h.Feet, h.FeetBefore) - .06f) / .03f, 0, 1) + .55f * h.Load);
        if (w.Dog.Mood != Dogs.Away) Treads(w, w.Dog, Mark.Paw, w.Dog.Feet, .30f, Paws, .05f);
        foreach (var foe in w.Foes) if (foe.Here && foe.Steps is { } own) Treads(w, foe, own.Mark, foe.Feet, own.Weighs, own.Stride);
        if (w.Tick % 30 != 0) return; if (w.Hour < _hour - 12) _day++; _hour = w.Hour;
        // Half a second of rain. Where it only is wet they last for twenty minutes.
        float rain = Skies.Air.Over(w, h.Feet).Rain, goes = .5f * (.0003f + .0052f * rain); for (int i = _all.Count - 1; i >= 0; i--) { var p = _all[i]; if (!p.Lasts) p.Stays -= goes; if (p.Stays <= Reads * .5f || Far(p.At, h.Feet) > 260) Lose(i); }
        Passed(w, h.Feet, rain);
    }

    // People and beasts have gone here before. A piece of road takes the prints of one of them a day, laid down before one is near enough to see it.
    private void Passed(ProjectGame w, Vector3 near, float rain)
    {
        const int piece = 6; int bed = 0;
        foreach (var road in Isle.Beds)
        {
            bed++; for (int i = 0; i + piece < road.Count; i += piece)
            {
                float far = Far(road[i + piece / 2], near); if (far is > 74 or < 34 || !_passed.Add((bed, i, _day))) continue; int seed = bed * 977 + i * 31 + _day * 7919; float Dice(int k) => SeededNoise.At(k, seed, 5);
                if (Soft(w, Ground.On(road[i + piece / 2])) < .3f || Dice(0) > (rain > .2f ? .3f : .6f)) continue;
                var (mark, stride, deep, apart) = Dice(1) switch { < .45f => (Mark.Sandal, .66f, .34f, .09f), < .62f => (Mark.Geta, .58f, .42f, .08f), < .74f => (Mark.Bare, .46f, .24f, .06f), < .88f => (Mark.Hoof, .55f, .36f, .05f), _ => (Mark.Paw, .40f, .26f, .05f) };
                // Beasts cross the road, people follow it.
                if (mark is Mark.Hoof or Mark.Paw)
                {
                    Vector3 a = road[i + piece / 2], on = Unit(Flat(road[i + piece / 2 + 1] - a)), way = Unit(Right(on) + Scale(on, Dice(2) - .5f)); int n = 0; for (float s = -13; s < 13; s += stride, n++) Put(a + Scale(way, s) + Scale(on, 1.6f * MathF.Sin(s * .3f)), way); continue;
                    void Put(Vector3 p, Vector3 to) { p = Ground.On(p); if (Soft(w, p) > .3f) Leave(Before, mark, p + Scale(Right(to), n % 2 == 0 ? -apart : apart), to, n % 2 == 0, deep * (.6f + .4f * Dice(9 + n))); }
                }
                float side = Dice(3) * 2.4f - 1.2f; bool back = Dice(4) > .5f; float into = 0; int step = 0;
                for (int k = 0; k < piece; k++)
                {
                    int q = back ? i + piece - k : i + k; Vector3 a = road[q], b = road[back ? q - 1 : q + 1], on = Unit(Flat(b - a)); float length = Far(a, b);
                    for (; into < length; into += stride, step++)
                    {
                        var p = Ground.On(a + Scale(on, into) + Scale(Right(on), (back ? -side : side) + .35f * MathF.Sin(step * .21f) + (step % 2 == 0 ? -apart : apart))); if (Soft(w, p) > .3f) Leave(Before, mark, p, on, step % 2 == 0, deep * (.55f + .45f * Dice(20 + step)));
                    }
                    into -= length;
                }
            }
        }
    }
}
