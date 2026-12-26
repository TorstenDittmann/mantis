using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>What the hands reach for: handles, loose things, and what they throw.</summary>
internal partial class Walk
{
    private int _hold, _strip; private readonly Arc _arc = new(); private readonly List<Vector3> _flight = []; private bool _aims; private Handle? _held; private bool _asked;

    /// <summary>What the hands would do now, or null, and how far they are with it, from 0 to 1.</summary>
    public Handle? Aimed { get; private set; }
    /// <summary>The loose thing that the hands would pick up, or null.</summary>
    public Thing? Loose { get; private set; }
    public float Share => Aimed is { Hold: > 0 } h ? Math.Clamp(_hold / (h.Hold * 60), 0, 1) : 0;

    private void Reach(World world, in PlayerCommand command)
    {
        var hero = world.Hero; var toys = world.Level.Toys; var ahead = hero.Forward; _arc.Tick(); if (hero.Carries == null) _aims = false; Aimed = null; Loose = null; float best = .80f; bool full = hero.Carries is { Sort.Heavy: true };
        foreach (var handle in world.Level.Handles)
        {
            if (!handle.Open(world)) continue; var way = handle.At - hero.Eye; float far = Length(way); if (far > handle.Reach) continue;
            float fit = far < .4f ? 1 : Dot(way, ahead) / far; if (fit > best) (best, Aimed) = (fit, handle);
        }
        if (hero.Carries == null && !hero.Slides) { best = MathF.Max(best, .9f); foreach (var thing in toys.Things) { if (thing.Gone || thing.Held || !thing.Loose || thing.Flies) continue; var way = thing.At - hero.Eye; float far = Length(way); if (far > 2.2f) continue; float fit = Dot(way, ahead) / MathF.Max(.01f, far); if (fit > best) (best, Loose, Aimed) = (fit, thing, null); } }
        bool holds = (command.Held & PlayerButtons.Interact) != 0, pressed = (command.Pressed & PlayerButtons.Interact) != 0;
        Mitts(world, command);
        if (hero.Carries is { } load)
        {
            // As long as the button is held one sees where it would go. It flies when the button is let go.
            bool aims = (command.Held & PlayerButtons.Fire) != 0, asks = (command.Pressed & PlayerButtons.Fire) != 0;
            if (aims && (asks || _aims)) { _aims = true; var (_, lands, up, ends) = toys.Aim(world, load.Sort, _flight); _arc.Show(_flight, lands, ends, up, ends == Arc.Ends.Hits ? .5f : .28f, Scale(Direction(hero.Yaw + Math.PI / 2, 0), .25f)); return; }
            if (_aims || asks) { _aims = false; var (speed, _, _, ends) = toys.Aim(world, load.Sort, _flight); hero.Feel.Push(new(0, .02f, -.05f), new(-.10f, -.05f, 0)); toys.Free(world, ends == Arc.Ends.Hits ? speed : speed + new Vector3(hero.Pace.X, 0, hero.Pace.Y), true); return; }
            if (Aimed == null && pressed) { toys.Free(world, new(hero.Pace.X, 0, hero.Pace.Y), false); return; }
        }
        else if (Loose != null && pressed) { toys.Take(world, Loose); Loose = null; return; }
        if (Aimed != _held) (_held, _hold) = (Aimed, 0); if (Aimed == null || !holds) { _hold = Math.Max(0, _hold - 2); return; }
        // Fine work waits until the mitts are off.
        if (Aimed.Fine && (!hero.Bare || _strip > 0)) { if (!hero.Bare) Strip(world, true); _asked = true; return; }
        float nimble = Aimed.Fine ? .35f + .65f * world.Needs.Nimble : 1; if (Aimed.Hold > 0 ? (_hold += nimble < 1 && world.Tick % 10 >= (int)(nimble * 10) ? 0 : 1) < Aimed.Hold * 60 : !pressed && !_asked) return;
        var done = Aimed; done.Used = true; (_hold, _held, _asked) = (0, null, false); world.Say("use", done.At, who: done.Id, what: done.Grip); done.Use?.Invoke(world);
    }

    // The mitts come off by a button or for fine work, and go on again by the button or when nobody needs the fingers.
    private int _idle;
    private void Mitts(World world, in PlayerCommand command)
    {
        var hero = world.Hero; if (_strip > 0) _strip--; if ((command.Pressed & PlayerButtons.Prone) != 0 && _strip == 0) { Strip(world, !hero.Bare); _idle = -100000; }
        bool needed = Aimed is { Fine: true } || world.Arms.Loading; _idle = needed ? 0 : _idle + 1; if (hero.Bare && _idle > 150 && _strip == 0) Strip(world, false);
    }
    private void Strip(World world, bool bare) { world.Hero.Bare = bare; _strip = bare ? 32 : 26; _idle = 0; world.Say(bare ? "mitts-off" : "mitts-on", world.Hero.Eye, default, 1, "hero"); }

    public override IEnumerable<(string, string)> Prompts(World world)
    {
        if (_friend != null) yield break; if (_pull is { Held: true, Age: < 150 } && Aimed == null) yield return ("interact", "Let go of him"); var hero = world.Hero; if (Aimed is { } a) yield return ("interact", a.Fine && !hero.Bare ? $"{a.Text}, with bare hands" : a.Text); else if (Loose is { } l) yield return ("interact", $"Pick up the {l.Sort.Name}");
        if (hero.Carries is { } load) yield return ("fire", _aims ? "Let go" : $"Throw the {load.Sort.Name}"); else if (Aimed == null && Loose == null && Rail == null && world.Level.Toys.Rail(hero.Feet + new Vector3(0, 1, 0), 1.1f) != null) yield return ("interact", "Hold on to the rope");
    }
}
