using System.Numerics;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>A blow or a shot on its way.</summary>
/// <param name="Harm">How much of a man's life it takes, from 0 to 1. An Old One has the life of six men.</param>
/// <param name="Kind">"bullet", "axe", "fire", "blast", "light", "claw", "disturb" or "crush". Each kind of being answers differently.</param>
/// <param name="By">Who caused it, such as "hero".</param>
internal readonly record struct Hit(Vector3 From, Vector3 Way, float Harm, string Kind, string By)
{
    /// <summary>Where it landed.</summary>
    public Vector3 At { get; init; }
}

/// <summary>Something to fight with.</summary>
/// <param name="Holds">Rounds before it must be loaded again. Zero needs none.</param>
/// <param name="Between">Seconds from one shot to the next, and how long loading takes.</param>
internal sealed record Weapon(string Id, string Name, string Kind, float Harm, int Holds, float Between, float Load, float Reach)
{
    public static readonly Weapon
        Axe = new("axe", "Ice axe", "axe", .7f, 0, .75f, 0, 2.2f), Revolver = new("revolver", "Revolver", "bullet", .5f, 6, .38f, 2.6f, 80), Rifle = new("rifle", "Seal rifle", "bullet", 1.4f, 5, 1.15f, 3.2f, 400),
        Flare = new("flare", "Flare pistol", "fire", 1.2f, 1, .5f, 2.2f, 60), Dynamite = new("dynamite", "Dynamite", "blast", 5, 1, 1, .6f, 24), Disturber = new("disturber", "Disturbance", "disturb", 2.5f, 8, .6f, 2, 120);
    public static readonly Weapon[] All = [Axe, Revolver, Rifle, Flare, Dynamite, Disturber];
}

/// <summary>What the player carries, aims and fires. A plain first version without a body: Arms gives it weight, recoil, wounds and fear.</summary>
internal sealed class Arms
{
    private readonly Dictionary<string, (int In, int Spare)> _rounds = [];
    public List<Weapon> Has { get; } = [];
    /// <summary>What the hands hold now, or null for empty hands.</summary>
    public Weapon? Now { get; private set; }
    public bool Aiming { get; private set; }
    /// <summary>Ticks until it can fire again, and whether it is being loaded.</summary>
    public int Wait { get; private set; }
    public bool Loading { get; private set; }
    public (int In, int Spare) Rounds => Now == null ? default : _rounds.GetValueOrDefault(Now.Id);

    /// <summary>Take what a chapter's story gives, and nothing else.</summary>
    public void Reset() { Has.Clear(); _rounds.Clear(); (Now, Aiming, Wait, Loading) = (null, false, 0, false); }
    public void Give(Weapon weapon, int rounds) { var (loaded, spare) = _rounds.GetValueOrDefault(weapon.Id); if (!Has.Contains(weapon)) { Has.Add(weapon); loaded = Math.Min(rounds, weapon.Holds); rounds -= loaded; } _rounds[weapon.Id] = (loaded, spare + Math.Max(0, rounds)); Now ??= weapon; }
    public void Take(Weapon weapon) { if (Has.Contains(weapon)) (Now, Wait, Loading) = (weapon, 24, false); }

    // ---- What Walk asks. Arms fills these.

    /// <summary>What the legs may do of what the player wants, for dodges and holds.</summary>
    public PlayerCommand Filter(World world, in PlayerCommand command) => command;
    /// <summary>What a blow adds to the motion of the body, in metres per second.</summary>
    public Vector2 Shove => default;
    /// <summary>Pitch, yaw and roll that recoil and blows add to the view.</summary>
    public Vector3 Kick => default;
    public float Zoom => 1;
    /// <summary>How the one who plays by himself fights, or null when there is nobody to fight.</summary>
    public PlayerCommand? Guide(World world)
    {
        Being? foe = null; float near = 40; foreach (var being in world.Beings) if (being.Foe) { float far = Length(being.Head - world.Hero.Eye); if (far < near && world.Level.Sees(world.Hero.Eye, being.Feet + new Vector3(0, being.Tall * .6f, 0))) (foe, near) = (being, far); }
        if (foe == null || Has.Count == 0) return null; bool dry = Now is { Holds: > 0 } && Rounds is (0, 0), spare = Has.Any(w => w != Now); if (dry && spare && world.Tick % 40 == 0) return new(Pressed: PlayerButtons.Vault);
        var command = Walk.Toward(world, foe.Feet + new Vector3(0, foe.Tall * .6f, 0)); bool on = Math.Abs(command.LookX) < .03 / near && Math.Abs(command.LookY) < .05 / near; return command with { MoveY = Now!.Holds == 0 ? near > 1.6f ? 1 : 0 : near < 5 ? -1 : 0, MoveX = near < 6 ? world.Tick / 90 % 2 == 0 ? .6 : -.6 : 0, Held = PlayerButtons.Aim, Pressed = on && Wait == 0 ? PlayerButtons.Fire : 0 };
    }

    /// <summary>Called while the player walks.</summary>
    public void Tick(World world, in PlayerCommand command)
    {
        if (Has.Count == 0) return; var hero = world.Hero; if ((command.Pressed & PlayerButtons.Vault) != 0) { Take(Has[(Has.IndexOf(Now!) + 1) % Has.Count]); world.Say("draw", hero.Eye, who: "hero", what: Now!.Id); } if (Now is not { } weapon) return;
        Aiming = (command.Held & PlayerButtons.Aim) != 0 && !Loading; if (Wait > 0 && --Wait == 0 && Loading) { var (loaded, spare) = Rounds; int more = Math.Min(weapon.Holds - loaded, spare); _rounds[weapon.Id] = (loaded + more, spare - more); Loading = false; } if (Wait > 0) return;
        if ((command.Pressed & PlayerButtons.Reload) != 0 || (command.Pressed & PlayerButtons.Fire) != 0 && weapon.Holds > 0 && Rounds.In == 0) { if (Rounds.Spare > 0 && Rounds.In < weapon.Holds) { (Loading, Wait) = (true, (int)(weapon.Load * 60)); world.Say("load", hero.Eye, who: "hero", what: weapon.Id); } else if (Rounds.In == 0) world.Say("empty", hero.Eye, who: "hero", what: weapon.Id); return; }
        if ((command.Pressed & PlayerButtons.Fire) == 0) return;
        Wait = (int)(weapon.Between * 60); if (weapon.Holds > 0) { _rounds[weapon.Id] = Rounds with { In = Rounds.In - 1 }; hero.Noise = 60; }
        // Without aiming the shot goes a little astray, in a way that a replay repeats.
        float stray = Aiming || weapon.Holds == 0 ? 0 : .02f; var way = Direction(hero.Yaw + stray * ((world.Tick * 37 % 21) / 10f - 1), hero.Pitch + stray * ((world.Tick * 53 % 21) / 10f - 1)); world.Say(weapon.Holds > 0 ? "shot" : "swing", hero.Eye, way, 1, "hero", weapon.Id); world.Strike(new(hero.Eye, way, weapon.Harm, weapon.Kind, "hero"), weapon.Reach);
    }
}
