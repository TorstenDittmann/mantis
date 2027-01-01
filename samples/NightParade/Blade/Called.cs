using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>
/// Whoever was bound can be let out of the scroll again, once in a fight and for one blow. Both hands are at the paper until it stands there, so one needs room for it.
/// The ape falls on somebody with all its old weight, the kappa goes for the legs, and the lantern spits fire, which does to a foe whatever fire does to it.
/// It is ink and nobody can hit it. Here are only the rules. What one sees of it belongs to <see cref="Great.Binding"/>, which asks <see cref="Of"/>.
/// </summary>
internal sealed class Called
{
    /// <summary>In how many ticks it stands there, its blow lands, and it is back in the paper.</summary>
    public const int Stands = 40, Lands_ = 70, Back = 130;
    private static readonly ConditionalWeakTable<ProjectGame, Called> All = [];
    public static Called Of(ProjectGame w) => All.GetValue(w, _ => new()); public static void Forget(ProjectGame w) => All.Remove(w);

    /// <summary>"ape", "kappa" or "lantern", and for how many ticks it is out, or -1.</summary>
    public string Who { get; private set; } = ""; public int Ticks { get; private set; } = -1;
    /// <summary>Where it comes out, where it stands now and a tick ago, and where it looks.</summary>
    public Vector3 From { get; private set; } public Vector3 At { get; private set; } public Vector3 Before { get; private set; } public Vector3 Ahead { get; private set; } = new(0, 0, 1);
    /// <summary>It has met somebody.</summary>
    public bool Met { get; private set; } public Foe? Foe { get; private set; }
    /// <summary>For the tests: how often it came and how often it met somebody.</summary>
    public int Times, Meets; private bool _spent; private int _quiet;

    /// <summary>Who is in the scroll and can be called.</summary>
    public static IEnumerable<string> Inside(ProjectGame w) { if (w.Fact("hunt.ape") == "bound") yield return "ape"; if (w.Fact("hunt.mill") == "bound") yield return "kappa"; if (w.Fact("hunt.lantern") == "bound") yield return "lantern"; }
    /// <summary>Who comes next: always another one than the last time, if there are more. Empty if nobody can come now.</summary>
    public string Next(ProjectGame w) { if (_spent || Ticks >= 0 || w.Chapter != Chapter.Free || w.Rival is not { Hostile: true } foe || Far(foe.Feet, w.Hunter.Feet) > 5.6f || !foe.Cuttable && !foe.Open) return ""; // From farther away it would only fall into the grass.
         var all = Inside(w).ToArray(); return all.Length == 0 ? "" : all[(Array.IndexOf(all, Who) + 1) % all.Length]; }

    /// <summary>Takes the guard together with the scroll from the buttons, and while the hands are at the paper also the sword.</summary>
    public PlayerCommand Tick(ProjectGame w, PlayerCommand input)
    {
        var h = w.Hunter; Before = At; if (w.Rival is { Hostile: true }) _quiet = 0; else if (++_quiet > 480) _spent = false; var scroll = h.Bow.Owned ? PlayerButtons.Reload : PlayerButtons.Reload | PlayerButtons.Inventory;
        if (Ticks < 0)
        {
            if ((input.Held & PlayerButtons.Aim) == 0 || (input.Pressed & scroll) == 0 || h.Act is not (Act.Ready or Act.Recover) || h.Bow.Out || h.Lamp.Where == LampAt.Hand || Next(w) is not { Length: > 0 } who) return input;
            (Who, Ticks, Met, Foe, _spent) = (who, 0, false, w.Rival, true); Times++; Ahead = Unit(Flat(Foe!.Feet - h.Feet)); From = At = Before = Ground.On(h.Feet + Scale(Ahead, 1.6f) - Scale(Right(Ahead), .5f)); w.Cue("scroll-open", h.Eyes, 1); return input with { Held = input.Held & ~(scroll | PlayerButtons.Aim), Pressed = input.Pressed & ~(scroll | PlayerButtons.Aim) };
        }
        Ticks++; if (h.Act is Act.Down || Foe is not { Here: true } && Ticks < Lands_) Ticks = Math.Max(Ticks, Lands_ + 1);
        if (Ticks == 14) w.Cue("scroll-ink", From, 1); if (Foe is { } foe && Ticks <= Lands_)
        {
            // It turns with its foe until it leaps, and it reaches no farther than four steps.
            var to = Flat(foe.Feet - From); if (Length(to) > .1f && Ticks < Lands_ - 12) Ahead = Unit(to); float far = Math.Clamp(Length(to) - .9f, 0, 3.4f), t = Math.Clamp((Ticks - Stands - 8) / (float)(Lands_ - Stands - 8), 0, 1); At = Ground.On(From + Scale(Ahead, far * t * t));
            if (Ticks == Stands) w.Cue(Who switch { "ape" => "roar", "kappa" => "kappa-cry", _ => "breath" }, At, .9f); if (Ticks == Lands_ && Far(At, foe.Feet) < 1.8f) Strikes(w, foe);
        }
        if (Ticks == Back - 26) w.Cue("scroll-close", h.Eyes, 1); if (Ticks > Back) Ticks = -1;
        var hands = PlayerButtons.Fire | PlayerButtons.Aim | PlayerButtons.Use | scroll; return Ticks is >= 0 and < Stands ? input with { Held = input.Held & ~hands, Pressed = input.Pressed & ~hands } : input;
    }

    private void Strikes(ProjectGame w, Foe foe)
    {
        // The ape from above, the kappa from below, and the fire against the middle.
        var goal = Who switch { "ape" => foe.Head, "kappa" => foe.Feet + new Vector3(0, .35f, 0), _ => foe.Heart }; int part = 0; float best = 99; Vector3 on = goal; for (int i = 0; i < foe.Body.Length; i++) { var (s, _, d) = Closest(foe.Body[i].A, foe.Body[i].B, goal, goal); if (d - foe.Body[i].Radius < best) (best, part, on) = (d - foe.Body[i].Radius, i, Mix(foe.Body[i].A, foe.Body[i].B, s)); }
        on += Scale(Unit(From + new Vector3(0, 1, 0) - on), foe.Body[part].Radius); float force = Who switch { "ape" => 18, "kappa" => 12, _ => 14 }; Met = true; Meets++; float cost = foe.Wound(part, force, on, Who == "lantern" ? "fire" : "picture");
        if (cost > 0) w.Hunter.Touches(foe, part, on, Who == "ape" ? Ahead + new Vector3(0, -1, 0) : Who == "kappa" ? Scale(Ahead, -1) : Ahead, force, true, Who == "lantern" ? Tool.Fire : Tool.Ink); foe.Startles(At); w.Stop(Who == "ape" ? 6 : 4); if (Who == "ape") { w.Cue("slam", foe.Feet, 1.2f); w.Quake(foe.Feet, 1); } else w.Cue(Who == "kappa" ? "snarl" : "burn", on, 1);
    }

    public static string Name(string who) => who switch { "ape" => "the ape", "kappa" => "the kappa", _ => "the lantern" };
}
