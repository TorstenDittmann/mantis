using System.Numerics;
using Mantis.Core;
using MantisProject.Great;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>
/// A guard that holds, which the hands have from the lord of the castle (<see cref="Hands"/>). Without it a great blow, one that no blade stops, breaks every guard. With it one goes down in the knees, slides back, and stands.
/// Given: it costs a third of the breath, so that three in a row can be held. Taken: it costs more than half, but raised in the last moment it throws the great one back as any other blow. Bound: the same cost, and it only holds.
/// A dog that was shaken off takes cover behind such a guard, and when the blow has been held it springs out from there, long before it would have been ready again.
/// Whoever lets a gust come over somebody calls <see cref="Gust"/>.
/// </summary>
internal sealed partial class Hunter
{
    /// <summary>What is large enough that one must stand against it with the whole body. Not fire, not a root round the leg, and not a hand that takes hold.</summary>
    private static bool Great_(string how) => how is "slam" or "leap" or "sumo" or "boar" or "nozuchi-wheel" or "order.lands" or "gust";
    private const float Third = 30, Half = 58;
    /// <summary>Ticks since a great blow was held, and how far the knees are down for it, from 0 to 1.</summary>
    public int SinceHeld { get; private set; } = 999;
    public float Sunken => SinceHeld > 46 ? 0 : Easing.Smooth(MathF.Min(1, SinceHeld / 5f)) * (1 - Easing.Smooth(Math.Clamp((SinceHeld - 16) / 30f, 0, 1)));
    /// <summary>For the tests: how many great blows were held, how many were thrown back, and how many held for the dog.</summary>
    public int Held_, Back_, Saved;

    /// <summary>One stands against a great blow. Nothing comes back if one cannot.</summary>
    private Answer? Braces(Vector3 to, string how)
    {
        if (!Great_(how) || !Hands.Has(game, "guard")) return null; bool given = Hands.Given(game, "guard"); float costs = given ? Third : Half; if (Guard < costs) return null;
        bool back = !given && Hands.How_(game, "guard") == "taken" && _guard <= Window && how != "gust"; if (how != "gust") Learn(how); Guard -= costs; _spent = 0; SinceHeld = 0; Held_++; Caught = true; Smite(to, .4f);
        if (how != "gust" && game.Dog.Shielded()) Saved++;
        // The feet give way before the arms do.
        _push = Scale(to, how == "gust" ? -.10f : back ? -.09f : -.19f); Knock(back ? Strokes.Parry : Strokes.Block); Knock(Strokes.Block); Shake = back ? 1.2f : 1.7f; game.Cue("brace", Eyes + Scale(Ahead, .6f), 1); game.Cue("step", Feet, 1.1f);
        if (back) { Back_++; SinceParry = 0; _still = 20; _ripe = true; game.Cue("parry", Eyes + Scale(Ahead, .8f), 1.2f); game.Stop(9); return Answer.Parried; }
        game.Stop(how == "gust" ? 0 : 6); return Answer.Blocked;
    }
    /// <summary>The wind throws itself at somebody. It comes from there, and it takes everybody along who does not stand against it.</summary>
    /// <returns>Whether the hunter still stands.</returns>
    internal bool Gust(Vector3 from, float throws)
    {
        var to = Unit(Flat(from)); if (Act is Act.Down or Act.Thrown or Act.Held) return false; if (Guarding && Dot(to, Ahead) > .35f) { if (Braces(to, "gust") != null) return true; Guard = 0; _broken = 80; game.Cue("break", Eyes, .8f); }
        Throw(Scale(to, -throws), .35f, 3); return false;
    }
}
