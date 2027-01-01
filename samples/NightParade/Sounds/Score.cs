using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using MantisProject.Island;
using MantisProject.Skies;

namespace MantisProject.Sounds;

/// <summary>
/// Decides when somebody plays. Mostly nobody does, and when somebody does there is a reason for it: the light goes or comes, one walks into a village, a great fight
/// is won, or the road has been long and silent. Nothing plays while something hunts you, while people speak or fall silent, or on a road where one has to count steps.
/// </summary>
internal sealed class Score
{
    /// <summary>So long nobody touches a string again, and so long the road has to be silent before it is a reason by itself.</summary>
    private const int Apart = 210 * 60, Long = 9 * 60 * 60;
    public string? Now { get; private set; }
    public string Why { get; private set; } = "";
    private int _wait, _paged, _since, _stands, _dark = -1, _won = -1; private bool _free; private string _why = "", _place = ""; private readonly Dictionary<string, int> _been = []; private int _tick;

    public void Reset() { (Now, Why, _why, _place) = (null, "", "", ""); (_wait, _paged, _since, _stands, _dark, _won, _free, _tick) = (900, 0, Apart, 0, -1, -1, false, 0); _been.Clear(); }

    /// <summary>Somebody speaks. What was said may stand for a while before anybody touches a string.</summary>
    internal void Spoken() => _wait = Math.Max(_wait, 480);

    /// <summary>A great fight is over. Somebody plays when the wind and the birds are back.</summary>
    internal void Won() => _won = 660;

    /// <summary>Which family of phrases belongs to this moment, or none.</summary>
    internal static string? Fits(ProjectGame w, string why = "")
    {
        if (w.Chapter != Chapter.Free || w.Rival != null || w.Walker.Here || w.Running is Tale.Parting || w.Mikoshi is { Here: true, High: > 2.5f } || w.Reading || w.Hunter.Seated || why != "won" && w.Hunter.Health < 40 || w.Fact("hunt.wake") == "wake") return null;
        if (w.Here?.Kind is "town" or "village") return Air.Dark(w) ? why is "won" or "dusk" ? "tune_night" : null : "tune_town";
        if (w.Hour is > 4.2f and < 8.5f) return "tune_dawn";
        return Air.Dark(w) && (why == "won" || Isle.At(w.Hunter.Feet) != Region.Dark) ? "tune_night" : why == "won" ? "tune_dawn" : null;
    }

    private void Because(string why, int stands) { if (_why == "won" && _stands > 0) return; (_why, _stands) = (why, stands); }

    public void Tick(ProjectGame w)
    {
        Now = null; _tick++; _since++; if (_wait > 0) _wait--; if (_stands > 0 && --_stands == 0) _why = "";
        // The page behind a hunt has its own piece, once, after the ink has dried.
        if (w.Chapter == Chapter.Page) { if (++_paged == 100) (Now, Why, _wait, _since, _won) = ("tune_page", "won", 3600, 0, -1); return; }
        _paged = 0; if (w.Chapter == Chapter.Free && !_free) (_free, _wait) = (true, Math.Max(_wait, 2700)); if (w.Chapter != Chapter.Free) _free = false;
        if (_won > 0 && --_won == 0) Because("won", 60 * 60);
        // The hour may jump, over a night slept or a day on the water. Then the light has changed as well.
        int dark = Air.Dark(w) ? 1 : 0; if (_dark >= 0 && dark != _dark) Because(dark == 1 ? "dusk" : "dawn", 100 * 60); _dark = dark;
        // One comes into a village when one has been outside of it for a while, and not when one only walks round the last house.
        string place = w.Here?.Kind is "town" or "village" ? w.Here.Id : ""; if (place != "") { if (place != _place && _tick - _been.GetValueOrDefault(place, -99999) > 5 * 60 * 60) Because("comes", 40 * 60); _been[place] = _tick; } _place = place;
        if (_why == "" && _since > Long) Because("road", 30 * 60);
        if (_why == "" || _wait > 0 || _since < (_why == "won" ? Apart / 3 : Apart) || w.VoiceTicks > 0 || w.Table.Held > 0) return;
        if (Fits(w, _why) is not { } family) return;
        (Now, Why, _why, _stands, _since) = (family, _why, "", 0, 0);
    }
}
