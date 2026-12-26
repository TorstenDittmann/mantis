using System.Numerics;
using Mantis.Core;
using MantisProject.Skies;
using static MantisProject.Exact;

namespace MantisProject.Coast;

/// <summary>
/// What one hears in Amagaura when the rain stops at night. Somebody hits a pot, and at once everybody makes noise: pots, lids, the drum of the shrine. Whoever walks
/// out of it to the end of the pier hears why. Far out wood knocks on wood, three times, and a pause, and three times. Each time it is a little closer.
/// </summary>
internal sealed class Calm
{
    /// <summary>The share of rain below which it has stopped, and above which it has begun again.</summary>
    private const float Dry = .05f, Falls = .16f;
    public const int First = 7 * 60;
    public readonly List<(string Cue, Vector3 At, float Strength)> Now = [];
    private readonly (int Due, int Left)[] _pots = new (int, int)[Houses.Length]; private SeededRandom _dice = new(57, 6); private int _since = -1, _drum, _beat, _knock, _count, _calls, _line, _mute, _struck, _hit; private bool _wet, _began;
    /// <summary>Where they stand and beat, in the numbers of the pier: under the eaves, all on the side of the land.</summary>
    private static readonly (float X, float Z)[] Houses = [(9, -38), (-4, -47), (14, -52), (-15, -58), (8, -37)];

    /// <summary>Ticks since the rain stopped, or -1 while it falls.</summary>
    public int Since => _since;
    public void Reset() { Now.Clear(); Array.Clear(_pots); _dice = new(57, 6); (_since, _drum, _beat, _knock, _count, _calls, _line, _mute, _wet, _began) = (-1, 0, 0, 0, 0, 0, 0, 0, false, false); }

    /// <summary>How still it is, from 0 to 1, for whoever stands on the shore of the bay: no wave, no wind, no frog.</summary>
    public float Still { get; private set; }

    public void Tick(ProjectGame w)
    {
        Now.Clear(); var feet = w.Hunter.Feet; if (Far(feet, Bay.Village) > 190) { if (_began) Reset(); Still = 0; return; }
        float rain = Air.Over(w, Bay.Village).Rain; bool night = w.Hour is > 18.6f or < 4.6f;
        // Who comes while it is dry comes into the middle of it.
        if (!_began) { _began = true; _wet = rain > Dry; _since = _wet || !night ? -1 : First; _knock = 120; _drum = 0; }
        if (_wet && rain < Dry && night) { _wet = false; _since = 0; _calls = 0; _knock = First; _drum = 170; for (int i = 0; i < _pots.Length; i++) _pots[i] = (i == 0 ? 80 : 150 + 16 * i, 0); }
        if (rain > Falls || !night || Lend.Done(w) != "") { _wet = rain > Dry; _since = -1; }
        Still += Math.Clamp((_since < 0 ? 0 : 1) - Still, -.004f, .008f); var all = Neighbours.Of(w); if (w.Rival == null) Now.AddRange(all.Heard); all.Heard.Clear(); if (_since < 0 || w.Rival != null) return; _since++;

        // The pier is long. At its end the noise is only something behind one's back.
        var end = Amagaura.On(0, 0, 0); float out_ = Easing.Smooth(1 - (Far(feet, end) - 5) / 26), loud = 1 - .86f * out_;
        bool stands = all["haru"].Settled && all["heita"].Settled;
        for (int i = 0; i < _pots.Length; i++)
        {
            // What one sees and what one hears is the same: Heita has the first pot, and Haru the drum.
            if (i is 1 or 4 || i == 0 && !stands) continue; var (due, left) = _pots[i]; if (--due > 0) { _pots[i] = (due, left); continue; }
            // Nobody keeps time, but each one keeps his own for a while.
            if (left <= 0) left = _dice.Next(7, 19); left--; _pots[i] = (left == 0 ? _dice.Next(50, 190) : 17 + 5 * i + _dice.Next(0, 5), left); Now.Add(("coast-pot", Mouth(i), loud * _dice.Range(.55f, 1))); if (i == 0) _struck++;
        }
        if (stands && --_drum <= 0) { _hit++; _beat = (_beat + 1) % 4; _drum = _beat == 3 ? 27 : 54; Now.Add(("coast-drum", Mouth(4), loud * (_beat == 0 ? 1 : .7f)));
            if (all["tome"].Settled) Now.Add(("coast-clap-old", all["tome"].Feet + new Vector3(0, 1.0f, 0), loud * _dice.Range(.8f, 1)));
            // One old man takes no pot. He hums the song that the rowers had, four lines and a rest, and breaks off when it knocks.
            if (_beat == 0 && _mute <= 0) { _line = (_line + 1) % 6; if (_line < 4) Now.Add(("coast-hum" + (_line + 1), Mouth(1), 1)); }
        }
        all.Hits("heita", _struck, _pots[0].Due, 17); all.Hits("haru", _hit, _drum, 27); if (stands) all.Hits("tome", _hit, _drum, 40); if (_mute > 0) _mute--;

        if (Lend.Night(w) || --_knock > 0) return;
        // Three knocks, as evenly as one bails.
        if (_count == 0 && out_ < .35f) { _knock = 60; return; }
        var from = Amagaura.On(-7 + 3 * MathF.Sin(_calls * 1.9f), -Pier.High + .2f, MathF.Max(34, 78 - 7 * _calls)); Now.Add(("hull-knock", from, 1)); (_mute, _line) = (9 * 60, 5);
        if (_count == 0 && _calls == 0 && w.Dog.Mood != Dogs.Away) Now.Add(("whine", w.Dog.Feet + new Vector3(0, .5f, 0), .8f));
        _count = (_count + 1) % 3; if (_count > 0) { _knock = 41; return; } _calls++; _knock = _dice.Next(13 * 60, 19 * 60);
    }
    private static Vector3 Mouth(int house) { var at = Amagaura.On(Houses[house].X, 0, Houses[house].Z); return Ground.On(at, 1.2f); }
}
