using System.Numerics;
using Mantis.Core;
using MantisProject.Coast;
using MantisProject.Homes;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Sounds;

/// <summary>
/// How one knows a village with closed eyes. Amagaura: ropes that knock on their poles whenever the wind comes, flags, frames that creak under the fish, the iron
/// fish on the tower, water between stilts. Yunomori: tubs of cedar on wet stone. Momiji keeps its kitchen and its smith, the monastery
/// strikes the wooden fish, Tokowa has its one broom.
/// </summary>
internal sealed class Shores
{
    public readonly List<(string Cue, Vector3 At, float Strength)> Now = [];
    private SeededRandom _dice = new(61, 5); private int _tick, _rope, _knocks, _pole, _creak = 200, _vane = 500, _tub = 120, _row; private Vector3 _wet; private float _deep; private bool _bay, _bath, _hall; private int _beat, _beats, _drip, _tags, _clicks; private float _sutra, _hold;

    public void Reset() { Now.Clear(); _dice = new(61, 5); (_tick, _rope, _knocks, _pole, _creak, _vane, _tub, _row, _deep, _bay, _bath, _hall, _beat, _beats, _sutra, _hold, _drip, _tags, _clicks) = (0, 0, 0, 0, 200, 500, 120, 0, 0, false, false, false, 60, 0, 0, 0, 200, 300, 0); }

    private static Vector3 On(float x, float z, float up) => Ground.On(Amagaura.On(x, 0, z), up);

    public void Tick(ProjectGame w)
    {
        Now.Clear(); if (_tick++ % 60 == 0) Find(w); if (w.Rival != null) return;
        if (_bay)
        {
            // The wind comes in long pushes. In each of them one rope after another begins to knock, quickly at first and then slower.
            float gust = SeededNoise.Value(new Vector2(_tick / 340f, 2), 9); if (_rope > 0) _rope--;
            if (_knocks > 0 && _rope == 0) { var (x, z, _) = Harbour.Flags[_pole]; _knocks--; Now.Add(("flag-rope", On(x, z, 5.5f), _dice.Range(.55f, 1))); _rope = _knocks > 0 ? _dice.Next(13, 24) + (_dice.Next(0, 4) == 0 ? 22 : 0) : _dice.Next(100, 420); }
            else if (_knocks == 0 && _rope == 0) { if (gust < .45f) _rope = 30; else { _pole = _dice.Next(0, Harbour.Flags.Length); _knocks = _dice.Next(3, 9); _rope = 8; var (x, z, _) = Harbour.Flags[_pole]; Now.Add(("flag-flap", On(x, z, 7), .4f + .6f * gust)); } }
            if (--_creak <= 0) { _creak = _dice.Next(280, 760); var (x, z, _) = Harbour.Racks[_dice.Next(0, Harbour.Racks.Length)]; Now.Add(("rack-creak", On(x, z, 1.8f), _dice.Range(.5f, 1))); }
            if (--_vane <= 0) { _vane = _dice.Next(900, 1900); Now.Add(("vane", On(Harbour.Light.X, Harbour.Light.Y, 21), _dice.Range(.6f, 1))); }
        }
        Prays(w);
        // Whoever has bathed rinses the tub and sets it down, and mostly somebody else does the same a little later.
        if (_bath && w.Hour is > 6 and < 22 && --_tub <= 0) { if (_row <= 0) _row = _dice.Next(2, 5); bool last = --_row == 0; _tub = last ? _dice.Next(500, 1300) : _dice.Next(50, 170); var (s, c) = SinCos(_dice.Range(0, 6.283f)); Now.Add(("tub", Pass.BathYard.On(2.5f * s, 2.5f * c, .3f), _dice.Range(.6f, 1))); }
    }

    /// <summary>At dusk, and before it gets light, one of the nine strikes the wooden fish: slowly, faster, and then as even as a heart, until the breath of the others is at its end.</summary>
    private void Prays(ProjectGame w)
    {
        // As long as somebody on the roof likes answers, nobody here makes a sound.
        if (_hall && w.Fact("hunt.tengu") is not ("killed" or "bound" or "settled")) _hall = false;
        bool prays = w.Hour is > 17.2f and < 20.5f or > 3.8f and < 5.8f; _sutra += Math.Clamp((_hall && prays && _beats is > 0 and < 40 ? 1 : 0) - _sutra, -.006f, .003f);
        // Whoever stands between the ribs of the stranger's ship hears the ship. From outside it is only wood.
        if (_hold > .5f && --_drip <= 0) { _drip = _dice.Next(150, 420); Now.Add(("hold-drips", Stranger.In(-.5f, Stranger.Hold + .3f, -1.15f), _dice.Range(.6f, 1))); }
        // Thirteen tags of wood hang on the back wall of Isa's house, one for each boat, and the wind under the eaves goes along them.
        if (_bay && Far(w.Hunter.Feet, Coast.Isa.Home.At) < 9 && --_tags <= 0) { _clicks = _clicks > 0 ? _clicks - 1 : _dice.Next(1, 4); _tags = _clicks > 0 ? _dice.Next(7, 26) : _dice.Next(260, 700); Now.Add(("tags-click", Coast.Isa.Home.On(_dice.Range(-1.2f, 1.2f), Coast.Isa.Floor + 1.5f, -2.5f), _dice.Range(.4f, 1))); }
        bool below = Below(w); _hold += Math.Clamp((below ? 1 : 0) - _hold, -.02f, .012f);
        if (!_hall || !prays || --_beat > 0) return;
        if (_beats <= 0) _beats = 46; int done = 46 - _beats; bool last = --_beats == 0; Now.Add(("wooden-fish", LongWind.Home.On(0, 1.2f, 0), last ? 1.15f : .7f + .3f * _dice.Value())); _beat = last ? _dice.Next(500, 1100) : (int)MathF.Max(41, 96 - 6 * done);
    }

    /// <summary>In the hold of the stranger's ship.</summary>
    internal static bool Below(ProjectGame w) => Stranger.In(0, 0, 0) is var keel && MathF.Abs(w.Hunter.Feet.Z - keel.Z) < 3.4f && MathF.Abs(w.Hunter.Feet.X - keel.X) < 12 && w.Hunter.Feet.Y - keel.Y is > .2f and < 4.4f;

    private void Find(ProjectGame w)
    {
        var p = w.Hunter.Feet; _hall = Far(p, LongWind.Home.At) < 150; _bay = Far(p, Amagaura.On(0, 0, -45)) < 170; _bath = Far(p, Pass.BathYard.On(0, 0)) < 130; _deep = 0; if (!_bay) return;
        // Between which stilts the sea stands now, and which of them are nearest.
        float level = Tides.Level(w), best = 1e9f; void Post(Vector3 at) { float deep = level - Ground.Height(at.X, at.Z), far = Far(at, p); if (deep > .08f && far < best) (best, _wet, _deep) = (far, at with { Y = level }, MathF.Min(1, deep / .6f)); }
        foreach (var (x, z, _, _, _) in Harbour.Huts) Post(Amagaura.On(x, 0, z)); for (int i = -2; i <= 9; i++) for (int k = -6; k <= 6; k++) Post(Amagaura.On(k * 12, 0, i * 5));
    }

    /// <param name="at">Plays a recording at a point: name, where, volume, near, far.</param>
    public void Loops(ProjectGame w, Action<string, Vector3, float, float, float> at)
    {
        // The lamp of the tower. One hears it on the deck, and a little from the stairs.
        if (_bay && Harbour.Lit(w) is > .02f and var lit) at("bed_flame", Harbour.LampAt, .35f + .65f * lit, 3, 34);
        if (_sutra > .01f) at("bed_sutra", LongWind.Home.On(0, 1.4f, 0), .75f * _sutra, 14, 130);
        if (_bay) at("bed_isa", Coast.Isa.Home.On(0, .6f, 0), .9f, 4, 16);
        if (_hold > .01f) at("bed_hold", Stranger.In(1, Stranger.Hold + 1, 0), _hold, 9, 30);
        if (_deep > 0) at("bed_stilts", _wet, .55f + .45f * _deep, 26, 300);
    }
}
