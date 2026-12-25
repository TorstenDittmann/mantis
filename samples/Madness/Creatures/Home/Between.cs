using System.Numerics;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// The moment of chapter 4 when the white lifts and something stands between Gedney and the lamps, seen by the one who stands there. He comes toward the
/// light and does not see who is before it. Whoever reaches for him opens the arms that he saw then.
/// </summary>
/// <param name="man">He, with his rifle.</param>
/// <param name="door">Where he wants to go.</param>
internal sealed class Between(Person man, Vector3 door) : Elder
{
    private int _tick, _reached, _gone; private Vector3 _on, _way;
    /// <summary>He has gone by.</summary>
    public bool Over { get; private set; }

    public override void Begin(World world)
    {
        base.Begin(world); _on = world.Hero.Feet; var from = _on - door; from.Y = 0; _way = Scale(from, 1 / Length(from)); man.Stop(); man.Led = false; man.Put(world.Level.On(13, -11), -1.57f); man.Go(1.15f, Before(world)); man.Act("aim");
        Gale.Strike(world, world.Hero.Eye, 3.2f, 3.6f, 1, new(-_way.Z, 0, _way.X)); world.Say("wind", man.Head, default, 1);
    }
    // He stops eight metres before it, as he did then.
    private Vector3 Before(World world) { var at = _on + Scale(_way, 8); return world.Level.On(at.X, at.Z); }

    public override void Tick(World world, in PlayerCommand command)
    {
        // It stands. Only its head and its arms move.
        base.Tick(world, command with { MoveX = 0, MoveY = 0, Pressed = command.Pressed & PlayerButtons.Interact }); _tick++; var hero = world.Hero; var side = new Vector3(-_way.Z, 0, _way.X);
        if (_tick == 130) world.Say("gust", hero.Eye, side, 1); if (_tick == 60 * 8) { man.Stop(); man.Act("aim"); man.Look(Scale(_way, -1) + new Vector3(0, .25f, 0)); }
        if (_tick == 60 * 8 && _gone == 0) world.Level.Add(new("reach", man.Head, "Reach for it") { Hold = 1.6f, Reach = 14, Grip = "touch" });
        // The arms are open, or it only stood and looked. Then the wind comes back, and takes the lamps with it.
        if (_gone == 0 && _tick > 60 * 8 && (world.Level.Handle("reach") is { Used: true } || _tick > 60 * 17)) { _reached = _tick; _gone = 1; world.Level.Handles.RemoveAll(h => h.Id == "reach"); Gale.Strike(world, hero.Eye, 1.1f, 4.6f, 1, side); world.Say("hush", hero.Eye, strength: 1.2f); }
        if (_gone == 0) return; int since = _tick - _reached; if (since == 40) world.Say("gust", hero.Eye, side, 1); if (since == 75) Lamps(world, false);
        // He comes by so close that it could touch him, with his eyes on the place where the light was.
        if (since == 100) { var by = _on + Scale(side, 1.35f); man.Go(1.5f, world.Level.On(by.X, by.Z), world.Level.On(-14, -13)); }
        if (since == 60 * 9) { Lamps(world, true); world.Say("light", hero.Eye, who: "lamp"); } if (since > 60 * 10.5f) Over = true;
    }
    public override void End(World world) { Lamps(world, true); world.Level.Handles.RemoveAll(h => h.Id == "reach"); man.Stop(); man.Act(null); man.Led = true; base.End(world); }
    private static void Lamps(World world, bool on) { var camp = CampGround.Of(world); camp.Glow = on ? 1 : 0; foreach (string tent in (string[])["mess", "wireless"]) if (on) camp.Out.Remove(tent); else camp.Out.Add(tent); }
    public override PlayerCommand Guide(World world) => Toward(world, man.Head - new Vector3(0, .2f, 0)) with { MoveX = 0, MoveY = 0, Pressed = 0, Held = _tick > 60 * 10 && _gone == 0 ? PlayerButtons.Interact : 0 };
}
