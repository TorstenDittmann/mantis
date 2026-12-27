using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using MantisProject.Island;
using MantisProject.Skies;

namespace MantisProject.Sounds;

/// <summary>
/// Decides when somebody plays. Mostly nobody does: a phrase of a few notes, then some minutes of island. Nothing plays while something hunts you,
/// while people speak or fall silent, or on a road where one has to count steps.
/// </summary>
internal sealed class Score
{
    public string? Now { get; private set; }
    private SeededRandom _dice = new(23, 7); private int _wait, _paged; private bool _free;

    public void Reset() => (Now, _dice, _wait, _paged, _free) = (null, new(23, 7), 900, 0, false);

    /// <summary>Somebody speaks. What was said may stand for a while before anybody touches a string.</summary>
    internal void Spoken() => _wait = Math.Max(_wait, 480);

    /// <summary>Which family of phrases belongs to this moment, or none.</summary>
    internal static string? Fits(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free || w.Rival != null || w.Walker.Here || w.Running is Tale.Parting || w.Mikoshi is { Here: true, High: > 2.5f } || w.Reading || w.Hunter.Seated || w.Hunter.Health < 40 || w.Fact("hunt.wake") == "wake") return null;
        if (w.Here?.Kind is "town" or "village") return Air.Dark(w) ? null : "tune_town";
        if (w.Hour is > 4.2f and < 8.5f) return "tune_dawn";
        return Air.Dark(w) && Isle.At(w.Hunter.Feet) != Region.Dark ? "tune_night" : null;
    }

    public void Tick(ProjectGame w)
    {
        Now = null; if (_wait > 0) _wait--;
        // The page behind a hunt has its own piece, once, after the ink has dried.
        if (w.Chapter == Chapter.Page) { if (++_paged == 100) (Now, _wait) = ("tune_page", 3600); return; }
        _paged = 0; if (w.Chapter == Chapter.Free && !_free) (_free, _wait) = (true, Math.Max(_wait, 2700)); if (w.Chapter != Chapter.Free) _free = false;
        if (_wait > 0 || w.VoiceTicks > 0 || w.Table.Held > 0) return;
        if (Fits(w) is not { } family) { _wait = 120; return; }
        Now = family; _wait = _dice.Next(5400, 12600);
    }
}
