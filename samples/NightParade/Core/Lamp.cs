using System.Numerics;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>Where your lantern is.</summary>
internal enum LampAt { Hip, Hand, Thrown, Ground, Lost }

/// <summary>
/// The one lantern that you own. A tap of the key lights it or puts it out, held down it is raised. While it is raised, fire throws it and interact sets it down.
/// It costs both hands: who holds it up has no guard. In the dark a yokai sees you late, and you see little.
/// </summary>
internal sealed class HandLamp(ProjectGame game)
{
    public const PlayerButtons Key = PlayerButtons.Prone;
    public LampAt Where { get; private set; } public bool Lit = true;
    /// <summary>How far its foot is below its hook.</summary>
    public const float Hangs = .31f;
    /// <summary>Its hook, now and a tick ago. In the hand it hangs from a short stick.</summary>
    public Vector3 At, Before;
    /// <summary>How long the key is down, and how many ticks the spilled oil still burns where it broke open.</summary>
    public int Held { get; private set; } public int Burns { get; private set; }
    /// <summary>Something else is in it. Then the keys do nothing but throw.</summary>
    public bool Taken;
    /// <summary>For so many ticks the arm holds it up, whether you want it or not.</summary>
    public int Lifts;
    /// <summary>Ticks since the arm began to swing it, or 0, and how long after the last change it is.</summary>
    private bool _broke;
    public int Winds { get; private set; } public int Since => _since;
    /// <summary>When a throw leaves the hand.</summary>
    public const int Leaves = 11;
    /// <summary>The good oil of the lamp lighter is in it. One throw uses it up.</summary>
    public bool Rich => game.Fact("lamp.oil") != "";
    /// <summary>How long the oil burns that has run out, in ticks.</summary>
    public int Lasts { get; private set; } = 150;
    private void Spill() { Lasts = Rich ? 300 : 150; Burns = Lasts; game.Facts.Remove("lamp.oil"); }
    private Vector3 _go; private int _since; private bool _made;

    public bool Yours => Where is LampAt.Hip or LampAt.Hand;
    /// <summary>From how far a yokai notices you, as a share of what it is by lantern light.</summary>
    public float Seen => Lit && Yours || Hour() ? 1 : game.Hunter.Crouched ? .35f : .55f;
    private bool Hour() => game.Hour is > 6 and < 18.2f;
    public Vector3 Flame => At - new Vector3(0, Hangs * .83f, 0);

    public void Reset() { Lifts = Iced = 0; Hung = false; (Where, Lit, Taken, Held, Burns, Winds, _go, _made) = (game.Fact("lamp.lost") != "" ? LampAt.Lost : LampAt.Hip, true, false, 0, 0, 0, default, false); }
    /// <summary>It stands somewhere and burns, as the bearers dropped it.</summary>
    public void Leave(Vector3 floor) { Where = LampAt.Ground; Lit = true; At = Before = floor + new Vector3(0, Hangs, 0); _made = true; }
    /// <summary>It is broken. In the dark one sees little until somebody gives you another.</summary>
    public void Lose() { game.Facts["lamp.lost"] = "1"; Where = LampAt.Lost; Lit = Taken = false; Burns = 0; }
    public void Find() { game.Facts.Remove("lamp.lost"); Lit = true; Take(); }
    /// <summary>It hangs from something, such as the bow of a boat, because both hands are needed. <see cref="Unhook"/> gives it back.</summary>
    public void Hang(Vector3 hook) { if (!Yours || Taken) return; Hung = true; Where = LampAt.Ground; At = Before = hook; _made = true; Held = Winds = Lifts = 0; game.Cue("wood", hook, .3f); }
    public void Unhook() { if (!Hung) return; Hung = false; Take(); }
    public bool Hung { get; private set; }
    /// <summary>It walks by itself.</summary>
    public void Carry(Vector3 grip) { if (Where == LampAt.Ground) At = grip; }
    /// <summary>Somebody else lifts it up and keeps it, with what burns round it. <see cref="Dropped"/> lets it fall, and it is out.</summary>
    public void Lifted(Vector3 hook) { Where = LampAt.Ground; Taken = true; Lit = true; Burns = 0; At = hook; _since = 0; }
    public void Dropped(Vector3 floor) { if (!Taken) return; Taken = Lit = false; Iced = 780; Where = LampAt.Ground; At = Before = floor + new Vector3(0, Hangs, 0); _since = 0; game.Cue("lamp-out", At, 1); game.Cue("wood", At, .6f); }
    /// <summary>For so many ticks its wick is full of ice, and it does not catch.</summary>
    public int Iced { get; private set; }
    /// <summary>Burning oil lies within so many metres of a place.</summary>
    public bool Scorches(Vector3 at, float within) => Burns > 12 && Where == LampAt.Ground && Far(Flat(At), Flat(at)) < within;
    public void Take() { if (Yours) return; Where = LampAt.Hip; _made = false; _since = 0; game.Cue("wood", game.Hunter.Feet, .4f); }

    /// <summary>Takes from the buttons what belongs to the lantern, and gives back the rest for the sword.</summary>
    public PlayerCommand Tick(PlayerCommand input)
    {
        Before = At; _since++; if (Burns > 0) Burns--; if (Iced > 0) Iced--; var h = game.Hunter;
        if (game.Chapter == Chapter.Litter || h.Act is Act.Down) return input;
        if (Yours && !(game.Chapter == Chapter.Den && game.Carried > 0))
        {
            if (Lifts > 0 && --Lifts > 0) Held = Math.Max(Held, 12);
            bool down = !h.Bow.Out && h.Bow.Change == 0 && ((input.Held & Key) != 0 || Winds > 0 || Lifts > 0) && h.Act is Act.Ready or Act.Recover; int was = Held; Held = down ? Held + 1 : 0;
            if (!down && was is > 0 and <= 12 && !Taken) { bool ices = !Lit && Iced > 0; Lit = !Lit && !ices; if (ices) game.Once("Its wick is full of ice. It needs a while.", 150); game.Cue(Lit ? "paper" : "breath", h.Eyes, .6f); }
            Where = Held > 12 ? LampAt.Hand : LampAt.Hip;
            if (Where != LampAt.Hand) Winds = 0;
            if (Where == LampAt.Hand)
            {
                if (Winds > 0) Winds++; else if ((input.Pressed & PlayerButtons.Fire) != 0) Winds = 1;
                // The arm swings back first. It flies where you look when it leaves the hand.
                if (Winds >= Leaves) { Where = LampAt.Thrown; _broke = false; _since = 0; Held = Winds = 0; _go = Scale(h.Sight, 9.5f / 60) + new Vector3(0, 2.4f / 60, 0); game.Cue("cut", h.Eyes, .5f); }
                else if (Winds == 0 && (input.Pressed & PlayerButtons.Interact) != 0) { Leave(Ground.On(h.Feet + Scale(h.Ahead, .7f))); Held = 0; _since = 0; game.Cue("wood", At, .5f); }
                const PlayerButtons busy = PlayerButtons.Fire | PlayerButtons.Aim | PlayerButtons.Interact | Key; input = input with { Held = input.Held & ~busy, Pressed = input.Pressed & ~busy };
            }
        }
        // Left behind, it does not stay lost.
        if (Where == LampAt.Ground && !Taken && game.Chapter != Chapter.Clearing && Far(At, h.Feet) > 34 && game.Dog.Mood != Dogs.Away) { Take(); game.Tell("The dog has brought your lantern. Its handle is wet."); }
        if (Yours) { var to = Rest(); At = _made ? Mix(At, to, Winds > 6 ? .62f : Where == LampAt.Hand ? .30f : .45f) : to; if (!_made) Before = At; _made = true; }
        else if (Where == LampAt.Thrown) Fall();
        return input;
    }

    // At the left hip, or before you at the end of the stick that the left hand holds low.
    private Vector3 Rest()
    {
        var h = game.Hunter; var left = Scale(Right(h.Ahead), -1); float back = Winds == 0 ? 0 : Winds <= 6 ? 1 : -.55f; return Where == LampAt.Hand ? h.Eyes + Scale(h.Sight, .84f - .40f * back) + Scale(left, (Lifts > 0 ? .20f : .30f) + .06f * back) + new Vector3(0, (Lifts > 0 ? .07f : -.13f) + (back > 0 ? .30f : -.30f) * back, 0) : h.Feet + Scale(left, .42f) - Scale(h.Ahead, .16f) + new Vector3(0, .95f - (h.Crouched ? .25f : 0), 0);
    }

    private void Fall()
    {
        _go -= new Vector3(0, 9.81f / 3600, 0); At += _go; float floor = Ground.Height(At.X, At.Z) + Hangs; bool hit = At.Y <= floor;
        foreach (var foe in game.Foes)
        {
            if (!foe.Here || hit) continue; for (int i = 0; i < foe.Body.Length; i++) { var (_, _, d) = Closest(Before, Flame, foe.Body[i].A, foe.Body[i].B); if (d > foe.Body[i].Radius + .16f) continue; // It breaks on a body once. What runs down it afterwards is the same oil.
                if (Lit && !_broke) { _broke = true; var way = _go; foe.Wound(i, Rich ? 28 : 14, Flame, "fire"); game.Hunter.Touches(foe, i, Flame, way, Rich ? 28 : 14, true, Blade.Tool.Fire); } hit = true; _go = default; break; }
            if (hit) break;
        }
        if (Yokai.MillPond.Depth(At, 0) > .05f && At.Y <= Yokai.MillPond.Level + .3f) { Lit = false; At = At with { Y = Yokai.MillPond.Level + .3f }; Where = LampAt.Ground; game.Cue("splash", At, .7f); return; }
        if (!hit) return; bool on = At.Y <= floor + .02f; if (!on) { _go = new(0, -.02f, 0); if (Burns == 0 && Lit) Spill(); return; }
        At = At with { Y = floor }; Where = LampAt.Ground; _since = 0; if (Lit) if (Burns == 0) Spill(); else Burns = Lasts; game.Cue("paper", At, 1); game.Cue("wood", At, .8f);
    }

    /// <summary>It lies there, and you are close enough to take it up.</summary>
    public bool Near => Where == LampAt.Ground && !Hung && _since > 30 && !Taken && game.Chapter != Chapter.Litter && Far(At, game.Hunter.Feet) < 1.6f;
}
