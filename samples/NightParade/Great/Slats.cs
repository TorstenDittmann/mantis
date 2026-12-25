using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using MantisProject.Great;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// The first minute. It comes out of the wood and goes round the litter, and its fist tries one bar after another. One of them breaks, on the side where
/// you look, and its face comes down into the gap and stops. For one second there is nothing but its eyes. Then you may stab.
/// </summary>
public sealed partial class ProjectGame
{
    internal enum Nose { Comes, Tries, Turns, Breaks, Looks }

    internal Nose Smell;
    internal int SmellTicks, Stared;
    /// <summary>The wall of the litter with the broken bar, from 0 to 3 as they are built, or -1. The bar is the first one right of the middle, seen from outside.</summary>
    internal int Gap = -1;
    /// <summary>Where on a wall the gap is, and where the walls stand.</summary>
    internal const float GapAt = .165f, Wall = .62f;
    /// <summary>One full second with both eyes, before which the blade stays where it is.</summary>
    internal const int Stare = 60;
    /// <summary>One breath out in this many ticks, how long ago the last one began, and how long ago the first.</summary>
    internal const int Breathes = 76;
    internal int BreathsFrom => Since - 330;
    internal int SinceBreath => BreathsFrom < 0 ? 0 : BreathsFrom % Breathes;
    internal bool MayStab => Smell == Nose.Looks && Stared >= Stare;
    /// <summary>From the middle of the litter out through the gap.</summary>
    internal Vector3 Through { get { var n = Out(Gap); return Unit(Scale(n, Wall) + Scale(new Vector3(n.Z, 0, -n.X), GapAt)); } }
    private static Vector3 Out(int wall) => wall switch { 0 => new(0, 0, 1), 1 => new(1, 0, 0), 2 => new(0, 0, -1), _ => new(-1, 0, 0) };

    private void Settle() => (Smell, SmellTicks, Stared, Gap) = (Nose.Comes, 0, 0, -1);
    private void On(Nose next) => (Smell, SmellTicks) = (next, 0);

    private void Prowl()
    {
        if (Deep >= 0) { Pierced(); return; }
        SmellTicks++;
        var now = Unit(Flat(Ape.Feet)); float far = Length(Flat(Ape.Feet)); var old = Ape.Feet;
        // Not from where you expect it, and not the same way round in the next hunt.
        float turn = SeededNoise.Hash(Hunt, Falls, 5) % 2 == 0 ? 1 : -1; var way = now; float want = 2.35f;
        switch (Smell)
        {
            case Nose.Comes:
                var (s, c) = SinCos(-1.0 * turn); way = Turn(now, new(s, 0, -c), .016f);
                if (Since == 300) Tell("Hold still.", 200);
                if (far < 2.45f && SmellTicks > 330) On(Nose.Tries);
                break;
            case Nose.Tries:
                // Past the front, with a fist that knocks on the bars.
                way = Turn(now, Right(now) * -turn, SmellTicks % 58 < 34 ? .012f : 0);
                if (SmellTicks % 58 == 40) { Cue("bar-knock", Ape.Hand(true)); Jolt(Hard, .12f); }
                if (SmellTicks % 116 == 52) Cue("sniff", Ape.Head, 1.2f);
                if (SmellTicks >= 232)
                {
                    int best = 0; for (int i = 1; i < 4; i++) if (Dot(Out(i), Hunter.Ahead) > Dot(Out(best), Hunter.Ahead)) best = i;
                    Gap = best; On(Nose.Turns);
                }
                break;
            case Nose.Turns:
                way = Turn(now, Through, .022f); if (SmellTicks == 12) Cue("bar-grip", Out(Gap) + new Vector3(0, 1, 0));
                if (Dot(way, Through) > .9995f && SmellTicks > 40) { On(Nose.Breaks); Cue("bar-break", Out(Gap) + new Vector3(0, 1, 0)); Jolt(Hard, .5f); }
                break;
            case Nose.Breaks:
                way = Through; if (SmellTicks >= 84) On(Nose.Looks);
                break;
            case Nose.Looks:
                way = Through;
                // The second only counts while you look back. It has time.
                bool seen = Dot(Unit(Ape.Head - Hunter.Eyes), Hunter.Sight) > .80f;
                if (seen || SmellTicks > 240) Stared++;
                if (Stared == Stare) Tell("[fire] Now", 200);
                if (Stared > Stare && (Stared - Stare) % 74 == 20) Cue("sniff", Ape.Head, 1.2f);
                break;
        }
        far = far > 2.8f ? far - (Since > 90 ? .058f : 0) : Mix(far, want, .06f);
        Ape.Feet = Ground.On(Scale(way, far)); Ape.Tick(); Ape.Ahead = Scale(way, -1);
        if (Far(old, Ape.Feet) > .012f && Since % 24 == 0) Cue("tread", Ape.Feet, .8f);
        if (BreathsFrom >= 0 && SinceBreath == 0) Cue("breath", Ape.Head, Smell >= Nose.Breaks ? 1.4f : 1);
        // A blade through the slats that finds nothing tells it enough.
        if (Hunter.Act == Act.Recover && Hunter.Ticks == 2 && !Stabbed) { Cue("roar", Ape.Head); Tear(false); }
        else if (Stared > Stare + 420) { Hunter.Health -= 15; Cue("roar", Ape.Head, 1.2f); Tear(false); }
    }

    /// <summary>In the litter the sword stays down until it looks at you.</summary>
    private PlayerCommand Still(PlayerCommand input)
    {
        if (Chapter != Chapter.Litter) return input;
        if (MayStab) { if ((input.Pressed & PlayerButtons.Fire) != 0) LineTicks = 0; return input; }
        if ((input.Pressed & PlayerButtons.Fire) != 0 && Since > 300) Tell("Not yet.", 90);
        return input with { Pressed = input.Pressed & ~PlayerButtons.Fire, Held = input.Held & ~PlayerButtons.Fire };
    }
}
