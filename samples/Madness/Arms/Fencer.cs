using System.Numerics;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// Somebody who plays the fights by the buttons, for tests and for measuring. He looks where a player would look, needs time to turn, aims at the head,
/// dodges a blow that he sees, and loads when he can. He is a fair player and not a perfect one.
/// </summary>
internal static class Fencer
{
    /// <summary>How good he is, from 0 for somebody who plays for the first time to 1 for a master.</summary>
    [ThreadStatic] public static float Skill;

    public static PlayerCommand? Guide(World world)
    {
        var (arms, hero, fray) = (world.Arms, world.Hero, world.Fray); if (arms.Has.Count == 0) return null; float skill = Skill == 0 ? .55f : Skill; int tick = world.Tick;
        if (fray.Held is { } holder) return Hold(world, holder);
        // Told to light the sky, he does it as soon as nobody is upon him.
        if (world.Goal?.Text == "Fire a flare into the sky" && arms.Count(Weapon.Flare) > 0 && !fray.Close(5))
        {
            var up = Walk.Toward(world, hero.Eye + Scale(Direction(hero.Yaw, .95), 10)); if (arms.Now != Weapon.Flare) return up with { Pressed = arms.Act == Act.Ready && tick % 30 == 0 ? PlayerButtons.Vault : 0 };
            return up with { Pressed = arms.Act == Act.Ready && hero.Pitch > .8 ? PlayerButtons.Fire : arms.Rounds.In == 0 && !arms.Loading ? PlayerButtons.Reload : 0 };
        }
        // Away from whatever hisses.
        foreach (var it in fray.Missiles) if (it.Kind == "dynamite" && (it.Lies || it.By != "hero") && it.Left < 80 + 160 * skill && Length(it.At - hero.Feet) < 7.5f) { var off = hero.Feet - it.At; off.Y = 0; var run = Walk.Toward(world, hero.Eye + Scale(off, 8 / MathF.Max(.2f, Length(off)))); return run with { MoveY = 1, Held = PlayerButtons.Sprint }; }
        // Who is the greatest danger: somebody who winds up, somebody who holds a friend, and then whoever is close.
        Being? foe = null; float worst = float.MinValue; float view = MathF.Min(45, fray.View * 1.1f);
        foreach (var being in world.Beings)
        {
            if (!being.Foe || being.Dead || being.Fight.Hides || being.Fight is { Beaten: true, Wish: not null }) continue; float far = hero.Flat(being.Feet); if (far > view || !world.Level.Sees(hero.Eye, being.Feet + new Vector3(0, being.Tall * .8f, 0))) continue;
            float danger = -far + (being.Fight.Phase is "windup" or "strike" ? 12 : 0) + (being.Fight.Holds != null ? 9 : 0) + (being.Fight.Open ? 3 : 0); if (danger > worst) (worst, foe) = (danger, being);
        }
        bool bleeds = arms.Bleeding > 0 && arms.Dressings > 0 && (foe == null || hero.Flat(foe.Feet) > 8);
        if (bleeds) return new(Held: PlayerButtons.Interact, MoveY: -.4);
        if (foe == null)
        {
            if (arms.Act == Act.Lit) return new(Held: 0); if (!fray.Close(60)) return arms.Now is { Holds: > 0, Thrown: false } g && arms.Rounds.In < g.Holds && arms.Rounds.Spare > 0 && !arms.Loading ? new(Pressed: PlayerButtons.Reload) : null;
            // Somebody is out there. He loads, and turns toward the last sound.
            var next = arms.Now is { Thrown: false } && arms.Rounds.In < arms.Now.Holds && arms.Rounds.Spare > 0 && !arms.Loading ? PlayerButtons.Reload : arms.Now is { } n && (n.Holds == 0 || n.Thrown || n.Holds > 0 && arms.Rounds is (0, 0)) && Best(arms, null) != n && tick % 30 == 0 ? PlayerButtons.Vault : 0;
            Being? heard = null; float close = 60; foreach (var being in world.Beings) if (being.Foe && !being.Dead && hero.Flat(being.Feet) is var d && d < close) (heard, close) = (being, d); var look = heard != null && tick / 100 % 2 == 0 ? Walk.Toward(world, heard.Feet + new Vector3(0, 1.5f, 0)) : default; return new(Pressed: next, LookX: look.LookX * .5, LookY: look.LookY * .5);
        }
        var fight = foe.Fight; float near = hero.Flat(foe.Feet);
        // With nothing left that hurts it, he runs for what lies ready.
        if (foe is Risen { Threat: < 0 } && world.Goal is { Handle: "sticks" } && arms.Act != Act.Lit) return null;
        // With only dynamite left he runs until there is room to throw it, and waits until it is near enough.
        if (foe is Risen { Threat: < 0 } && arms.Act != Act.Lit && arms.Count(Weapon.Dynamite) > 0 && arms.Count(Weapon.Rifle) + arms.Count(Weapon.Revolver) + arms.Count(Weapon.Flare) == 0)
        {
            if (near < 7.5f || near < 11 && hero.Speed > 3) { var off = hero.Feet - foe.Feet; off.Y = 0; float turn = tick / 240 % 2 == 0 ? .5f : -.5f; var (sin, cos) = SinCos(turn); off = new(off.X * cos - off.Z * sin, 0, off.X * sin + off.Z * cos); return Walk.Toward(world, hero.Eye + Scale(off, 8 / MathF.Max(.2f, Length(off)))) with { MoveY = 1, Held = PlayerButtons.Sprint }; }
            if (near > 18) return Walk.Toward(world, foe.Feet + new Vector3(0, foe.Tall, 0));
        }
        // Whoever has somewhere to go does not wait for small things far away.
        if (foe.Style.Small && near > 7 && world.Goal is { At: not null } && arms.Act != Act.Lit) return null; var aim = foe.Feet + new Vector3(0, foe.Tall * (foe.Style.Small ? .55f : .9f), 0); double sway = (1 - skill) * .05; if (foe is Risen { Tries: "head" }) aim = foe.Feet + new Vector3(0, 1.25f, 0); if (fight.Shields && skill > .3f && near < 22) aim = foe.Feet + new Vector3(0, .22f, 0); aim += new Vector3(SinCos(tick * .07).Sin, SinCos(tick * .11 + 1).Sin * .6f, SinCos(tick * .05 + 2).Sin) * (float)(sway * near);
        var command = Walk.Toward(world, aim); PlayerButtons held = 0, pressed = 0; double x = 0, y = 0; var best = Best(arms, foe, near, foe.Feet.Y - hero.Feet.Y);
        // A blow that he sees coming he dodges, or takes on the shaft. A beginner sees one of three.
        bool runs = fight.Move is "rush" or "leap" or "drop", late = foe is Risen risen ? risen.Threat > .94f : runs ? fight.Phase == "strike" && near < 2.3f : fight.Phase == "windup" && fight.Share > .84f && near < 5 || fight.Phase == "strike" && fight.Share < .3f, sees = (fight.Phase is "windup" or "strike" || foe is Risen { Threat: > 0 }) && (foe is Risen { Blows: var struck } ? struck * 37 : fight.Clock * 37 + foe.Id.Length * 7) % 100 < 20 + skill * 75;
        foreach (var it in fray.Missiles) if (it.By != "hero" && it.Kind == "block" && !it.Lies && Length(it.At - hero.Eye) < 3.2f && fight.Clock * 37 % 100 < 20 + skill * 75) { pressed |= PlayerButtons.Jump; x = 1; }
        bool guards = arms.Now == Weapon.Axe && skill > .7f && fight.Clock % 3 == 0 && !runs && fight.Move != "grasp"; if (sees && fight.Move is not ("throw" or "shoot")) { if (guards) { if (fight.Share > .7f || fight.Phase == "strike") held |= PlayerButtons.Aim; } else if (late) { pressed |= PlayerButtons.Jump; x = tick / 200 % 2 == 0 ? 1 : -1; y = -.4; } } sees &= guards || late;
        // Whoever dares strikes into the blow, early enough, and takes the arm.
        if (skill > .5f && arms.Now == Weapon.Axe && near < 2.5f && fight.Move is "lash" or "slam" or "grasp" && fight.Phase == "windup" && fight.Share < .5f && (fight.Clock * 53 + foe.Id.Length * 11) % 100 < skill * 70) { sees = false; held &= ~PlayerButtons.Aim; if (arms.Act == Act.Ready) { pressed = PlayerButtons.Fire; } }
        if (arms.Now != best && best != null && arms.Act is Act.Ready && tick % 30 == 0) pressed |= PlayerButtons.Vault;
        if (arms.Now is not { } weapon) return command;
        double wide = Math.Max(.011, foe.Girth * .5 / Math.Max(1, near)); bool on = Math.Abs(command.LookX) < wide && Math.Abs(command.LookY) < wide;
        if (weapon.Holds == 0) { if (near > 1.9f) y = 1; if (near < 2.5f && arms.Act == Act.Ready && !sees) { pressed |= PlayerButtons.Fire; held |= PlayerButtons.Fire; } else if (arms.Act == Act.Raise && arms.Since < (fight.Open ? 20 : 3)) held |= PlayerButtons.Fire; if (near < 5 && !sees && fight.Phase == "none" && near > 2.6f) y = 0; }
        else if (weapon.Thrown) { if (arms.Act == Act.Lit) { if (arms.Burnt < 8 + 110 * Math.Max(0, skill - .2) && near > 4) held |= PlayerButtons.Fire; } else if (near > 6.5f && on) { pressed |= PlayerButtons.Fire; held |= PlayerButtons.Fire; } }
        else
        {
            if (!sees && near > 1.5f) held |= PlayerButtons.Aim; if (near < 4.5f && x == 0) { y = -1; x = tick / 120 % 2 == 0 ? .5 : -.5; }
            if (arms.Rounds.In == 0 && !arms.Loading && arms.Rounds.Spare > 0) pressed |= PlayerButtons.Reload; else if (on && arms.Act == Act.Ready && (arms.Aimed >= 1 && tick % (int)(6 + 26 * (1 - skill)) == 0 || near < 3)) pressed |= PlayerButtons.Fire;
            // Whoever comes close while the weapon is open gets what is in it.
            if (arms.Act == Act.Insert && near < 6 && arms.Rounds.In > 1) pressed |= PlayerButtons.Fire;
        }
        return command with { MoveX = x, MoveY = y, Held = held, Pressed = pressed };
    }

    private static PlayerCommand Hold(World world, Fighter holder)
    {
        var arms = world.Arms; var command = Walk.Toward(world, holder.Me.Head); if (arms.Act == Act.Raise) return command; return command with { Pressed = arms.Wait == 0 && world.Tick % 8 == 0 ? PlayerButtons.Fire | PlayerButtons.Interact : world.Tick % 9 == 0 ? PlayerButtons.Interact : 0 };
    }
    // What a shoggoth sheds minds fire and little else.
    private static Weapon? Best(Arms arms, Being? foe, float near = 0, float high = 0) => arms.Has.Where(w => w.Holds == 0 || arms.Count(w) > 0).OrderByDescending(w => w.Id switch { "disturber" => 9, "dynamite" when foe is Risen { Up: true } && near is > 6.5f and < 20 => 9, "flare" when foe?.Style == Style.Shed => 8, "bottle" when foe?.Style == Style.Shed && near > 6.5f => 8, "axe" when foe?.Style == Style.Shed => 7, "dynamite" when foe?.Style == Style.Elder && !foe.Fight.Duel && near is > 6.5f and < 15 && foe.Fight.Move is not ("climb" or "lurk") && high < 2 => 7, "rifle" => 6, "revolver" => 5, "flare" => 4, "axe" => 3, "bottle" => 2, _ => 1 }).FirstOrDefault();
}
