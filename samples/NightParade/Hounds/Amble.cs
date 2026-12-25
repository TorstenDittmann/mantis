using System.Numerics;
using Mantis.Core;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// How the dog goes along with somebody on the road. It keeps to your way and not to your eyes, so it stays where it is while you only look around. After some steps in the open
/// it goes its own way: it runs ahead, stays to smell at something, falls behind and catches up. It changes sides only in front of you, never through your feet.
/// </summary>
internal sealed class Amble(ProjectGame game)
{
    private bool _comes; private Vector3 _way, _spot; private int _walks, _left, _turn; private float _along = 1.5f, _side = 1.25f, _toAlong = 1.5f, _toSide = 1.25f;
    private IReadOnlyList<Vector3>? _bed;
    /// <summary>Whether it has its nose at something beside the road.</summary>
    public bool Smells { get; private set; }
    public Vector3 Spot => _spot;

    public (Vector3 Goal, float Want) Tick(Vector3 feet, float pace)
    {
        var h = game.Hunter; var step = Flat(h.Feet - h.FeetBefore); float gone = Length(step);
        if (_way == default || Far(feet, h.Feet) > 25) { _way = h.Ahead; _walks = 0; }
        if (gone is > .012f and < 1) { _way = Turn(_way, Unit(step), .06f); _walks = Math.Min(_walks + 1, 600); } else _walks = Math.Max(0, _walks - 4);
        if (game.Chapter != Chapter.Free || game.Rival != null || _walks < 240) { Smells = false; _left = 0; (_toAlong, _toSide) = (1.5f + MathF.Min(1.6f, pace * .4f), _side < 0 ? -1.25f : 1.25f); }
        else if (--_left <= 0) Next(feet);
        else if (Smells && Dot(h.Feet - _spot, _way) > 6) { Smells = false; _left = 200; }
        _along = Mix(_along, _toAlong, .03f); _side = Mix(_side, _toSide, .03f);
        if (Smells) { float to = Far(feet, _spot); return (_spot, to > .45f ? MathF.Min(4, 1.2f + to * 1.4f) : 0); }
        var goal = h.Feet + Scale(Right(_way), _side) + Scale(_way, _along);
        if (_bed != null && _along > 2.2f && Onward.On(_bed, h.Feet) is var (s, off) && off < 6)
        {
            // Far ahead it runs along the road, round the bend, and not straight on into the bushes. Who walks across the road is not on the way along it.
            var here = Onward.Point(_bed, s); var on = Flat(Onward.Point(_bed, s + 1) - here); float sign = Dot(on, _way) < 0 ? -1 : 1; var there = Onward.Point(_bed, s + sign * _along); var way = Unit(Flat(there - Onward.Point(_bed, s + sign * (_along - 1))));
            goal = Mix(goal, there + Scale(Right(way), _side * .7f), MathF.Min(1, (_along - 2.2f) / 2) * Math.Clamp((MathF.Abs(Dot(Unit(on), _way)) - .4f) / .4f, 0, 1));
        }
        // Beside somebody who walks it aims at a point before its place and only goes faster or slower, so it never turns round or stops for one step.
        if (pace > .8f && Far(goal, feet) < 9) { float want = Math.Clamp(pace + 1.3f * Dot(goal - feet, _way), 0, 8.6f); var aim = Unit(Flat(goal - feet) + Scale(_way, 3)); return (feet + Scale(aim, 3), want < .4f ? 0 : want); }
        float f = Far(goal, feet); _comes = f > (_comes ? .8f : 2.4f); return (goal, _comes ? MathF.Min(8.6f, 1.5f + f * 1.6f) : 0);
    }

    private void Next(Vector3 feet)
    {
        _bed = Isle.Beds.MinBy(b => Onward.On(b, game.Hunter.Feet).Off); _turn++; float Dice(int k) => SeededNoise.At(_turn, k, 0, 411); float what = Dice(0), side = _side < 0 ? -1 : 1; bool smelt = Smells; Smells = false; _left = 260 + (int)(300 * Dice(1));
        if (what < .30f && !smelt) { Smells = true; _spot = Ground.On(feet + Scale(_way, 1.6f) + Scale(Right(_way), side * (.8f + Dice(2)))); _left = 100 + (int)(90 * Dice(1)); }
        else if (what < .62f) (_toAlong, _toSide) = (5.2f + 2.4f * Dice(2), (Dice(3) < .5f ? -1 : 1) * (.9f + Dice(4)));
        else if (what < .82f) (_toAlong, _toSide) = (2.1f, side * 1.3f);
        else (_toAlong, _toSide) = (-1.7f, side * 1.5f);
    }
}
