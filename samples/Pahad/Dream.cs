using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Type "fps" at any time. Type it again to wake up.</summary>
public sealed partial class ProjectGame
{
    private const string Word = "fps";
    private Raid? _raid;
    private int _raids, _typedTick, _hourBefore, _wokeTick = -9999;
    private string _typed = "";
    private CameraPose _wokeFrom;

    internal Raid? Raid => _raid;
    internal int Raids => _raids;

    /// <summary>Returns true while the dream has the player's hands and the village waits.</summary>
    private bool Dream(PlayerCommand input)
    {
        if (input.Text.Value != 0)
        {
            if (Tick - _typedTick > 90) _typed = "";
            // F is also the key for the next hour. The word does not mean that.
            if (_typed.Length == 0 || input.Text.Value == Word[0]) _hourBefore = _hourStep;
            _typed = (_typed + input.Text)[^Math.Min(Word.Length, _typed.Length + 1)..];
            _typedTick = Tick;
            if (_typed == Word)
            {
                _typed = "";
                if (_raid == null)
                {
                    _hourStep = _hourBefore;
                    Begin();
                }
                else Wake();
                return true;
            }
        }
        if (_raid == null) return false;
        if (_raid.Step(input, Tick)) Wake();
        return true;
    }

    private void Begin()
    {
        var from = View(1);
        _raids++;
        (_held, _spot, Refusal, Chance, _pressed, _dragging, _over, _wasOver, BookOpen, Bare) = (-1, null, null, null, false, false, false, false, false, false);
        // A few huts are no match for a rocket, so a small village dreams of a larger one.
        var pieces = _pieces.Count(p => p.Kind is not (Kind.Field or Kind.Tree)) >= 6 ? [.. _pieces] : MantisProject.Raid.Borrow(_pieces, Seed + 41, 10000 + 100 * _raids, Tick);
        _raid = new(Tick, pieces, _people, from, Emit);
        Emit(new("dream", "village"));
    }

    private void Wake()
    {
        var raid = _raid!;
        (_wokeFrom, _wokeTick) = (raid.Pose(1), Tick);
        _raid = null;
        // The village has not lost a moment.
        int gone = Tick - raid.Began;
        (_phaseTick, DealTick, BareTick, Said) = (_phaseTick + gone, DealTick + gone, BareTick + gone, (Said.Text, Said.Tick + gone));
        LandTick += gone;
        for (int i = 0; i < _told.Count; i++) _told[i] = _told[i] with { Tick = _told[i].Tick + gone };
        // The borrowed houses may have bent a path.
        Roads.Join(_pieces);
        foreach (var who in _people) who.Remember();
        Emit(new("woke", "village"));
    }
}
