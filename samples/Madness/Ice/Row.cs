using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// Stand at the steering oar of a whaleboat and command four men. They pull and rest when you say so. Between floes the oars must come in, or they
/// break. The boat hook pushes off from ice, and strikes what puts its head over the rim.
/// </summary>
internal sealed class Row(Whaleboat boat, Sea sea) : Role
{
    public Whaleboat Boat => boat;
    /// <summary>What the player can do with the hook besides pushing off, or null. The chapter sets it, for example for a man in the water.</summary>
    public Handle? Reach { get; set; }
    /// <summary>What the one who plays by itself steers at.</summary>
    public Vector3? Course { get; set; }
    public float Share { get; private set; }
    /// <summary>Ticks since the hook was used, for the hands.</summary>
    public int Hooked { get; private set; } = 999;
    private double _last; private int _held;

    // Beside the loom of the long oar, on its left. Whoever stands there gives way to it when it swings over.
    private Vector3 Stand => new(-.24f - .22f * boat.Swung, 1.72f, 3.0f);

    public override void Begin(World world) { world.Hero.Yaw = boat.Yaw; world.Hero.Pitch = -.02; _last = boat.Yaw; world.Cut = true; Place(world); }
    private void Place(World world)
    {
        // Knees take most of the movement of the boat.
        var hero = world.Hero; var at = boat.Out(Stand); hero.Feet = boat.Out(Stand with { Y = .05f }); hero.Eye = at; hero.Speed = MathF.Abs(boat.Speed); hero.Grounded = true; var right = Rotate(Vector3.UnitX, boat.Turn); hero.Roll = -right.Y * .45f;
    }

    public override void Tick(World world, in PlayerCommand command)
    {
        var hero = world.Hero; double yaw = boat.Yaw, turned = yaw - _last; turned -= Math.Round(turned / Math.Tau) * Math.Tau; _last = yaw; if (!command.AbsoluteLook) hero.Yaw += turned; Turn(world, command, -1.1f, 1.2f);
        boat.Pull = (float)command.MoveY; boat.Steer = (float)command.MoveX; boat.Hard = (command.Held & PlayerButtons.Sprint) != 0; boat.Shipped = (command.Held & PlayerButtons.Jump) != 0; boat.Row(world); Hooked++;
        Place(world); world.Arms.Tick(world, command); bool use = (command.Held & PlayerButtons.Interact) != 0;
        if (Reach is { } handle && handle.Open(world) && Length(handle.At - hero.Eye) < handle.Reach && !Bitten(world, true))
        {
            _held = use ? _held + 1 : Math.Max(0, _held - 2); Share = handle.Hold > 0 ? Math.Min(1, _held / (handle.Hold * 60)) : use ? 1 : 0; if (use && _held % 24 == 1) world.Say("haul", handle.At, Vector3.UnitY, Share, "hero"); if (Share >= 1) { handle.Used = true; (_held, Share) = (0, 0); world.Say("use", handle.At, who: handle.Id, what: handle.Grip); handle.Use?.Invoke(world); }
        }
        else { (_held, Share) = (0, 0); if ((command.Pressed & PlayerButtons.Interact) != 0 && Hooked > 50) Hook(world); }
        _hands.Tick(world, boat, Hooked, _held > 0 && Reach is { } man ? man.At : null);
        if (boat.Full >= 1) world.Lose("sunk");
    }

    /// <summary>Thrust with the hook where the player looks: at a head, or else at ice.</summary>
    private void Hook(World world)
    {
        Hooked = 0; var hero = world.Hero; var way = hero.Forward; world.Say("swing", hero.Eye, way, .6f, "hero", "hook");
        foreach (var being in world.Beings) if (being is Orca orca && orca.Near(hero.Eye + way * 2.2f) < 2.6f) { orca.Hurt(world, new(hero.Eye, way, .5f, "axe", "hero") { At = orca.Head }); return; }
        var flat = way with { Y = 0 }; flat /= MathF.Max(.01f, Length(flat)); for (float far = 1; far < 6.5f; far += .5f) { var at = boat.At + flat * far; if (sea.Under(at) == null) continue; boat.Shove(-flat, 1.25f); world.Say("shove", at, -flat, 1, "hero", "ice"); return; }
    }

    /// <summary>Whether a whale holds an oar. With a man in reach as well, the one that the player looks at counts: the hook for the whale, the hands for the man.</summary>
    private bool Bitten(World world, bool choose)
    {
        var hero = world.Hero; foreach (var being in world.Beings) if (being is Orca { Biting: true } orca) { if (!choose || Reach is not { } man) return true; float Off(Vector3 at) => Dot(at - hero.Eye, hero.Forward) / MathF.Max(.01f, Length(at - hero.Eye)); return Off(orca.Head) > Off(man.At); }
        return false;
    }

    public override CameraPose Eyes(World world) { Place(world); return base.Eyes(world); }
    public override IEnumerable<(string, string)> Prompts(World world)
    {
        bool near = Reach is { } handle && handle.Open(world) && Length(handle.At - world.Hero.Eye) < handle.Reach;
        if (Bitten(world, near)) { yield return ("interact", "Thrust the boat hook at it"); yield break; }
        if (near) { yield return ("interact", Reach!.Text); yield break; }
        if (world.Beat.Name != "floes") yield break; if (world.Tick > 60 * 75 && !boat.Tight()) { if (MathF.Abs(boat.Speed) < .3f) yield return ("interact", "Push off with the boat hook"); yield break; }
        if (boat.Speed < .8f && world.Tick < 60 * 14) yield return ("move", "Pull, and steer"); else if (world.Tick < 60 * 24) yield return ("sprint", "Pull hard"); else if (boat.Tight() && boat.Spread > .3f) yield return ("jump", "Oars in"); else if (world.Tick > 60 * 40 && boat.Speed < .5f) yield return ("interact", "Push off with the boat hook");
    }

    public override PlayerCommand Guide(World world)
    {
        var to = Course ?? South.Ahead(boat.At, 7); var (pull, steer, ship) = boat.Pilot(to); var look = Reach is { } h && h.Open(world) ? h.At : boat.Out(new(0, 1.4f, -12)); PlayerButtons press = 0, hold = 0;
        foreach (var being in world.Beings) if (being is Orca { Biting: true } orca) { look = orca.Head; if (orca.Age > 50 && world.Tick % 30 == 0) press = PlayerButtons.Interact; }
        if (Reach is { } reach && reach.Open(world)) { float far = Length(reach.At - world.Hero.Eye); if (far < reach.Reach) { hold |= PlayerButtons.Interact; pull = 0; } else if (Course != null && Length(boat.At - reach.At) < 7) pull *= boat.Speed > 1 ? -.6f : .45f; }
        else if (MathF.Abs(boat.Speed) < .15f && world.Tick % 160 > 100) pull = -1;
        if (ship) hold |= PlayerButtons.Jump; if (world.Goal?.Text.Contains("hard", StringComparison.OrdinalIgnoreCase) == true && boat.Wind > .1f) hold |= PlayerButtons.Sprint; return Walk.Toward(world, look) with { MoveY = Math.Round(pull, 3), MoveX = Math.Round(steer, 3), Held = hold, Pressed = press };
    }
    public override void Draw(Scene scene, World world, in Sight sight) => _hands.Draw(scene, world, sight);
    private readonly Boatman _hands = new();
}
