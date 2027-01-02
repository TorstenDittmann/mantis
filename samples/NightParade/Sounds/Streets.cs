using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Sounds;

/// <summary>
/// What people do in a town when nobody watches them: iron, a broom, a knife on a board, hens, children two streets away. Each has a place, so one
/// can walk to it. In the evening one after the other stops.
/// </summary>
internal sealed class Streets
{
    private const int Pause = 90 * 60;
    public readonly List<(string Cue, Vector3 At, float Strength)> Now = [];
    private bool _wake; private int _still; private SeededRandom _dice = new(29, 1); private int _tick, _iron, _left, _sweep, _sweeps, _hen, _chop, _chops, _cock; private Place? _town; private Vector3 _smith, _broom, _yard, _kitchen, _play;

    public void Reset() { Now.Clear(); _dice = new(29, 1); (_tick, _iron, _left, _sweep, _sweeps, _hen, _chop, _chops, _cock) = (0, 200, 0, 90, 0, 400, 500, 0, 300); _town = null; (_wake, _still) = (false, 0); }

    /// <summary>People work from first light until they light the lamps.</summary>
    private static bool Works(float hour, float from, float to) => hour > from && hour < to;

    public void Tick(ProjectGame w)
    {
        Now.Clear(); if (_tick++ % 60 == 0) Find(w); if (_town == null || w.Rival != null) return;
        // In Tokowa nobody has died for forty years, and nobody was born. No hen, no cock, no iron: only a broom, from the first light until the lamps, that never quite stops.
        if (_town.Id == "tokowa")
        {
            // Kume holds that broom, so it is heard where it touches the ground, and when. A stroke begins with every whole beat.
            var kume = White.Tokowa.Where(w, "kume"); if (kume.Does == Folk.Work.Sweeps && (int)(w.Tick / 60f * .42f) != (int)((w.Tick - 1) / 60f * .42f)) Now.Add(("broom-tokowa", kume.Feet + kume.Ahead * .8f, _dice.Range(.7f, 1)));
            // The axe falls where Kyubei lets it fall, and the sand sounds as often as Denzo draws the rake through it.
            if (White.Tokowa.Where(w, "kyubei") is { Deed: White.Days.Deed.Chops } chops && White.Days.Turn(w, 0) >= White.Days.Hit && White.Days.Turn(w, -1) < White.Days.Hit) Now.Add(("axe-splits", chops.Feet + chops.Ahead * .9f + new Vector3(0, .4f, 0), _dice.Range(.8f, 1)));
            if (White.Tokowa.Where(w, "denzo") is { Does: Folk.Work.Rakes } rakes && (int)White.Days.Strokes(w, 0) != (int)White.Days.Strokes(w, -1)) Now.Add(("rake-draws", rakes.Feet + rakes.Ahead * 1.2f, _dice.Range(.7f, 1)));
            return;
        }
        float h = w.Hour; bool wake = w.Fact("hunt.wake") == "wake";
        // When they have all gone home somebody sweeps, once. Then nobody begins with anything for a minute and a half, not even a hen.
        if (w.Told.Any(t => t.StartsWith("last-broom"))) _still = Pause; else if (_wake && !wake && _still == 0) { _still = Pause; Now.Add(("last-broom", Homes.Momiji.On(Homes.Street.Wake, 0) + new Vector3(0, .5f, 0), 1)); }
        _wake = wake; if (_still > 0) _still--; bool quiet = wake || _still > 0 || w.StreetQuiet;
        // Nine strokes and a pause, in which the iron goes back into the coals. Only one town has a smith.
        if (!quiet && _town.Id == "momiji" && Works(h, 7, 19.2f) && --_iron <= 0) { if (_left <= 0) _left = _dice.Next(5, 11); bool last = --_left == 0; _iron = last ? _dice.Next(600, 1500) : _dice.Next(36, 41); Now.Add(("anvil", _smith, last ? .5f : _dice.Range(.75f, 1))); }
        if (!quiet && Works(h, 5.5f, 9.5f) && --_sweep <= 0) { if (_sweeps <= 0) _sweeps = _dice.Next(7, 16); bool last = --_sweeps == 0; _sweep = last ? _dice.Next(300, 900) : _dice.Next(62, 84); Now.Add(("broom", _broom, _dice.Range(.7f, 1))); }
        // Only in Momiji is there so much to cook that one hears it on the road.
        if (!quiet && _town.Id == "momiji" && (Works(h, 10, 12) || Works(h, 16, 19)) && --_chop <= 0) { if (_chops <= 0) _chops = _dice.Next(12, 30); bool last = --_chops == 0; _chop = last ? _dice.Next(400, 1200) : _dice.Next(11, 15); Now.Add(("chop", _kitchen, _dice.Range(.6f, 1))); }
        if (!quiet && Works(h, 5.5f, 18) && --_hen <= 0) { _hen = _dice.Next(240, 900); Now.Add(("hen", _yard + new Vector3(_dice.Range(-2, 2), 0, _dice.Range(-2, 2)), _dice.Range(.6f, 1))); }
        if (!quiet && Works(h, 4, 7) && --_cock <= 0) { _cock = _dice.Next(900, 2100); Now.Add(("cock", _yard, 1)); }
    }

    public void Loops(ProjectGame w, Action<string, Vector3, float, float, float> at)
    {
        if (_town == null || _town.Id == "tokowa" || w.Rival != null || w.Fact("hunt.wake") == "wake" || _still > 0 || w.StreetQuiet || !Works(w.Hour, 9, 17.5f)) return; at("bed_children", _play, .5f, 10, 90);
    }

    private void Find(ProjectGame w)
    {
        _town = Isle.Places.FirstOrDefault(p => p.Kind is "town" or "village" && Far(p.At, w.Hunter.Feet) < p.Radius + 60); if (_town is not { } town) return;
        // A village at the sea has half of its circle in the water, where nobody keeps hens.
        Vector3 At(float angle, float share) { for (int i = 0; i < 12; i++, angle += .5f) { var (x, z) = SinCos(angle); if (Ground.Height(town.At.X + x * town.Radius * share, town.At.Z + z * town.Radius * share) > Isle.Sea + .4f) break; } var (s, c) = SinCos(angle); return Ground.On(town.At + new Vector3(s, 0, c) * (town.Radius * share), 1); }
        (_smith, _broom, _yard, _kitchen, _play) = (town.Id == "momiji" ? Tale.Town.Smith + new Vector3(0, .8f, 0) : At(1, .5f), At(2.4f, .3f), At(4, .7f), At(5.3f, .4f), At(3.1f, 1.1f));
    }
}
