using System.Numerics;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>What the hands do with a weapon. The rules count its ticks and <see cref="Hold"/> turns them into motion.</summary>
internal enum Act { Ready, Draw, Fire, Open, Insert, Close, Raise, Swing, Heavy, Guard, Light, Lit, Throw, Bind, Butt }

/// <summary>
/// What the player carries, aims, fires, swings and throws, and how the body answers: recoil, a dodge, a guard, a wound that bleeds until it is bound.
/// Everything counts in ticks, so a replay repeats it.
/// </summary>
internal sealed class Arms
{
    private readonly Dictionary<string, (int In, int Spare)> _rounds = [];
    public List<Weapon> Has { get; } = [];
    /// <summary>What the hands hold now, or null for empty hands.</summary>
    public Weapon? Now { get; private set; }
    public Act Act { get; private set; }
    /// <summary>Ticks since the act began, and how long it takes. Zero lasts until something ends it.</summary>
    public int Since { get; private set; }
    public int Long { get; private set; }
    public bool Aiming { get; private set; }
    /// <summary>How far the sights are up, from 0 to 1.</summary>
    public float Aimed { get; private set; }
    /// <summary>Ticks until it can fire again, and whether it is being loaded.</summary>
    public int Wait => Act is Act.Ready or Act.Guard or Act.Raise or Act.Lit ? 0 : Math.Max(1, Long - Since);
    public bool Loading => Act is Act.Open or Act.Insert or Act.Close;
    public (int In, int Spare) Rounds => Now == null ? default : _rounds.GetValueOrDefault(Now.Id);
    /// <summary>Which way the axe goes next, left or right, and shells to throw out when the weapon opens.</summary>
    public bool Left { get; private set; }
    /// <summary>Ticks for which the axe still sticks in what it hit, and whether this blow hit anything.</summary>
    public int Sticks { get; private set; }
    public bool Bit { get; private set; }
    public int Spent { get; private set; }
    /// <summary>Ticks since the match was put to the fuse or the rag.</summary>
    public int Burnt { get; private set; }
    public const int Fuse = 260;

    /// <summary>Metres per second by which a blow or a dodge moves the player.</summary>
    public Vector2 Shove { get; private set; }
    /// <summary>What recoil and blows do to the camera: pitch, yaw and roll in radians.</summary>
    public Vector3 Kick { get; private set; }
    public float Zoom => Now == null ? 1 : 1 + (Now.Zoom - 1) * Aimed * Aimed * (3 - 2 * Aimed);
    /// <summary>How fast the player loses life through a wound, from 0 to 1, and dressings that are left.</summary>
    public float Bleeding { get; private set; }
    public int Dressings { get; set; }
    /// <summary>Ticks since the last dodge.</summary>
    public int Dodged { get; private set; } = 999;
    /// <summary>A blow that comes now goes past. Whoever dodges too early or too late is hit.</summary>
    public bool Slips => Dodged < 17;
    /// <summary>What happened in this chapter: rounds fired, shots that hit, blows taken.</summary>
    public (int Fired, int Hits, int Blows) Tally { get; set; }

    private Vector3 _kickSpeed; private int _steady, _swung; private bool _struck;

    /// <summary>Take what a chapter's story gives, and nothing else.</summary>
    public void Reset()
    {
        Spared = null;
        Has.Clear(); _rounds.Clear(); (Now, Act, Since, Long, Aiming, Aimed, Left, Spent, Burnt) = (null, Act.Ready, 0, 0, false, 0, false, 0, 0);
        (Shove, Kick, _kickSpeed, Bleeding, Dressings, Dodged, Tally, _steady, _swung) = (default, default, default, 0, 2, 999, default, 0, 0);
    }
    public void Give(Weapon weapon, int rounds)
    {
        var (loaded, spare) = _rounds.GetValueOrDefault(weapon.Id); if (!Has.Contains(weapon)) { Has.Add(weapon); loaded = Math.Min(rounds, weapon.Holds); rounds -= loaded; }
        _rounds[weapon.Id] = (loaded, spare + Math.Max(0, rounds)); if (Now == null) Take(weapon);
    }
    /// <summary>All rounds of a weapon, for whoever counts them.</summary>
    public int Count(Weapon weapon) { var (loaded, spare) = _rounds.GetValueOrDefault(weapon.Id); return loaded + spare; }
    public void Take(Weapon weapon) { if (Has.Contains(weapon)) { Now = weapon; Spent = 0; Begin(Act.Draw, 24); } }
    private void Begin(Act act, int ticks = 0) => (Act, Since, Long) = (act, 0, ticks);
    private static int Ticks(float seconds) => (int)MathF.Round(seconds * 60);
    private bool Useless(Weapon weapon) => weapon.Thrown && Count(weapon) == 0;

    // ---- The body

    /// <summary>What the buttons mean now. Called before the player walks.</summary>
    public PlayerCommand Filter(World world, in PlayerCommand command)
    {
        var result = command; Dodged++;
        if (world.Fray.Held != null) return result with { MoveX = 0, MoveY = 0, Pressed = result.Pressed & ~(PlayerButtons.Jump | PlayerButtons.Crouch) };
        float slow = Act switch { Act.Bind => .35f, Act.Guard or Act.Raise => .7f, Act.Swing or Act.Heavy => .8f, _ => 1 - .45f * Aimed };
        if (slow < 1) result = result with { MoveX = result.MoveX * slow, MoveY = result.MoveY * slow, Held = result.Held & ~PlayerButtons.Sprint };
        if ((command.Pressed & PlayerButtons.Jump) != 0 && Dodged > 34 && world.Needs.Breath > .12f && Math.Abs(command.MoveX) + Math.Max(0, -command.MoveY) > .3 && world.Fray.Close(9))
        {
            var (s, c) = SinCos(world.Hero.Yaw); float x = (float)command.MoveX, y = Math.Min(0, (float)command.MoveY), n = MathF.Sqrt(x * x + y * y);
            Shove = new((s * y + c * x) / n * 10.5f, (-c * y + s * x) / n * 10.5f); Dodged = 0; world.Needs.Breath -= .12f; _kickSpeed += new Vector3(-.4f, 0, x / n * 1.6f); world.Say("dodge", world.Hero.Feet, new(Shove.X, 0, Shove.Y), 1, "hero");
            result = result with { Pressed = result.Pressed & ~PlayerButtons.Jump, Held = result.Held & ~PlayerButtons.Jump };
        }
        return result;
    }

    /// <summary>A blow landed on the player. It pushes, turns the head and may open a wound.</summary>
    public void Struck(World world, float harm, Vector3 from, float push)
    {
        var hero = world.Hero; var way = hero.Eye - from; way.Y = 0; float far = Length(way); if (far > .01f) way = Scale(way, 1 / far); Tally = Tally with { Blows = Tally.Blows + 1 };
        Shove += new Vector2(way.X, way.Z) * push; var (s, c) = SinCos(hero.Yaw); float side = c * way.X + s * way.Z, ahead = s * way.X - c * way.Z; _kickSpeed += new Vector3(ahead * 3, side * 2.4f, -side * 4) * MathF.Min(1.4f, .4f + harm * 3);
        if (harm >= .16f) Bleeding = MathF.Min(1, Bleeding + harm * 1.6f); if (Act is Act.Open or Act.Insert or Act.Bind or Act.Raise) Begin(Act.Ready);
    }
    /// <summary>The blow of a foe meets the shaft of the axe. Returns 0 for no guard, 1 for a guard and 2 for one in the right moment.</summary>
    public int Guards(World world, Vector3 from)
    {
        if (Act != Act.Guard) return 0; var way = from - world.Hero.Eye; way.Y = 0; var ahead = Direction(world.Hero.Yaw, 0); if (Dot(way, ahead) < .35f * Length(way)) return 0; return Since < 18 ? 2 : world.Needs.Breath > .1f ? 1 : 0;
    }

    /// <summary>Move the player a little aside.</summary>
    public void Push(Vector3 speed) => Shove += new Vector2(speed.X, speed.Z) * .14f;

    private void Settle()
    {
        Shove *= .86f; if (Shove.LengthSquared() < .01f) Shove = default;
        // A stiff spring that swings once.
        var pull = Kick * -170 - _kickSpeed * 17; _kickSpeed += pull * World.Dt; Kick += _kickSpeed * World.Dt;
    }

    private void Bleed(World world)
    {
        if (Bleeding <= 0) return; if (world.Needs.Life > .22f) world.Needs.Wound(.02f * Bleeding * World.Dt * (world.Hero.Speed > 3 ? 2 : 1)); else world.Needs.Wound(0);
        if (world.Tick % 50 == 0) world.Say("drip", world.Hero.Feet, -Vector3.UnitY, Bleeding, "hero");
    }

    // ---- The weapon

    /// <summary>Called while the player walks.</summary>
    public void Tick(World world, in PlayerCommand command)
    {
        Settle(); Bleed(world); Since++; var hero = world.Hero; bool pressed = (command.Pressed & PlayerButtons.Fire) != 0, held = (command.Held & PlayerButtons.Fire) != 0, aims = (command.Held & PlayerButtons.Aim) != 0;
        // The hands have to bind a wound before they do anything else with it.
        bool binds = Bleeding > 0 && Dressings > 0 && (command.Held & PlayerButtons.Interact) != 0 && world.Role is not Walk { Aimed: not null } && world.Fray.Held == null;
        if (Act == Act.Bind) { if (!binds) Begin(Act.Ready); else if (Since >= 150) { Bleeding = 0; Dressings--; world.Needs.Mend(.25f); world.Say("bound", hero.Eye, who: "hero"); Begin(Act.Draw, 24); } Aim(false); return; }
        if (binds && Act is Act.Ready or Act.Guard && Bleeding > 0 && binds) { Begin(Act.Bind); world.Say("bind", hero.Eye, who: "hero"); return; }
        // Whoever is held tears at the arms. Cold and tired hands do less.
        if (world.Fray.Held != null && (command.Pressed & PlayerButtons.Interact) != 0) { world.Fray.Loosen(.085f * (.6f + .4f * world.Needs.Breath)); _kickSpeed += new Vector3(.3f, world.Tick / 8 % 2 == 0 ? .9f : -.9f, 0); world.Say("wrench", hero.Eye, who: "hero"); }
        if (Now is not { } weapon) return;
        if ((command.Pressed & PlayerButtons.Vault) != 0 && Act != Act.Lit) { Next(world); return; }
        Aim(aims && !Loading && Act is not (Act.Draw or Act.Lit or Act.Throw) && weapon.Holds > 0 && !weapon.Thrown);
        if (Act == Act.Lit) { Burn(world, weapon, held); return; }
        if (weapon.Holds == 0) { Axe(world, weapon, pressed, held, aims); return; }
        // With nothing left in the rifle the stock is still a club. It hits what stands close, and it tears an arm loose.
        if (Act == Act.Butt) { if (!_struck && Since >= 15) { _struck = true; if (world.Fray.Held != null) world.Fray.Loosen(.36f); Tally = Tally with { Fired = Tally.Fired + 1 }; if (world.Strike(new(hero.Eye - new Vector3(0, .15f, 0), hero.Forward, .55f, "axe", "hero") { Weight = 1.1f }, 2.3f) != null) { Tally = Tally with { Hits = Tally.Hits + 1 }; _kickSpeed += new Vector3(1.1f, .4f, 0); } } if (Since < Long) return; Begin(Act.Ready); }
        if (pressed && weapon.Id == "rifle" && Act == Act.Ready && Rounds is (0, 0) && world.Fray.Close(3)) { Begin(Act.Butt, 44); _struck = false; world.Needs.Breath = MathF.Max(0, world.Needs.Breath - .07f); world.Say("swing", hero.Eye, hero.Forward, 1.4f, "hero", weapon.Id); return; }
        // The bolt comes back, and the empty case flies over the right shoulder.
        if (Act == Act.Fire && weapon.Id == "rifle" && Since == (int)(Long * .54f)) { var (s, c) = SinCos(hero.Yaw); world.Say("case", hero.Eye + new Vector3(c * .10f + s * .22f, -.10f, s * .10f - c * .22f), new(c * 1.9f - s * .5f, 1.7f, s * 1.9f + c * .5f), 1, "hero", weapon.Id); }
        if (Long > 0 && Since >= Long) Turn(world, weapon, pressed);
        // Whoever is in a hurry closes the weapon with what is in it.
        if (Act == Act.Insert && pressed && Rounds.In > 0) { Begin(Act.Close, Math.Max(8, Ticks(weapon.Close))); world.Say("close", hero.Eye, who: "hero", what: weapon.Id); return; }
        if (Act != Act.Ready) return;
        bool reload = (command.Pressed & PlayerButtons.Reload) != 0 && !weapon.Thrown;
        if (reload || pressed && Rounds.In == 0) { Load(world, weapon); return; }
        if (!pressed) return;
        if (weapon.Thrown) { if (weapon.Id == "lamp") { Begin(Act.Light, 4); return; } Begin(Act.Light, 40); world.Say("match", hero.Eye, who: "hero", what: weapon.Id); return; }
        Fire(world, weapon);
    }

    private void Aim(bool aims) { Aiming = aims; Aimed = Math.Clamp(Aimed + (aims ? 1 / 11f : -1 / 9f), 0, 1); _steady = Aimed >= 1 ? _steady + 1 : 0; }

    private void Next(World world)
    {
        for (int i = 1, at = Has.IndexOf(Now!); i <= Has.Count; i++) if (Has[(at + i) % Has.Count] is var next && !Useless(next)) { if (next == Now) return; Take(next); world.Say("draw", world.Hero.Eye, who: "hero", what: next.Id); return; }
    }

    private void Load(World world, Weapon weapon)
    {
        if (Rounds.Spare > 0 && Rounds.In < weapon.Holds) { if (weapon.Open > 0) Begin(Act.Open, Ticks(weapon.Open)); else Begin(Act.Insert, Ticks(weapon.Insert)); world.Say("load", world.Hero.Eye, who: "hero", what: weapon.Id); }
        else if (Rounds.In == 0) { world.Say("empty", world.Hero.Eye, who: "hero", what: weapon.Id); Begin(Act.Fire, 14); _struck = true; }
    }

    // An act is over, and the next one follows from it.
    private void Turn(World world, Weapon weapon, bool pressed)
    {
        var eye = world.Hero.Eye; var (loaded, spare) = Rounds;
        switch (Act)
        {
            case Act.Open: if (Spent > 0) { world.Say("eject", eye, Direction(world.Hero.Yaw, .6), Spent, "hero", weapon.Id); Spent = 0; } Begin(Act.Insert, Ticks(weapon.Insert)); break;
            case Act.Insert:
                int more = Math.Min(Math.Min(weapon.Clip, weapon.Holds - loaded), spare); _rounds[weapon.Id] = (loaded + more, spare - more); world.Say("round", eye, who: "hero", what: weapon.Id);
                if (loaded + more < weapon.Holds && spare > more) Begin(Act.Insert, Ticks(weapon.Insert)); else if (weapon.Close > 0) { Begin(Act.Close, Ticks(weapon.Close)); world.Say("close", eye, who: "hero", what: weapon.Id); } else Begin(Act.Ready); break;
            case Act.Light: Begin(Act.Lit); Burnt = 0; world.Say("fuse", eye, who: "hero", what: weapon.Id); break;
            case Act.Throw: if (Useless(weapon)) Next(world); else { var left = Rounds; if (left.In == 0) _rounds[weapon.Id] = (1, left.Spare - 1); Begin(Act.Draw, 20); } break;
            default: Begin(Act.Ready); break;
        }
    }

    private void Fire(World world, Weapon weapon)
    {
        var hero = world.Hero; var dice = world.Fray.Dice; Begin(Act.Fire, Ticks(weapon.Between)); _struck = false; _rounds[weapon.Id] = Rounds with { In = Rounds.In - 1 }; if (weapon.Id != "rifle") Spent++; hero.Noise = 60; Tally = Tally with { Fired = Tally.Fired + 1 };
        // Whoever takes the time to aim, stands still and is not out of breath hits what he looks at.
        float calm = MathF.Min(1, _steady / 28f), stray = weapon.Stray * (1 - .82f * Aimed) * (1.25f - .75f * calm) + .006f * MathF.Min(1, hero.Speed / 2) + (1 - world.Needs.Breath) * .012f + (1 - world.Needs.Warmth) * .008f;
        var off = dice.InCircle() * stray; var way = Direction(hero.Yaw + off.X, hero.Pitch + off.Y); var (s, c) = SinCos(hero.Yaw); var hand = hero.Eye + new Vector3(c * .1f, -.1f, s * .1f) * (1 - Aimed) + Scale(way, .35f);
        float kick = weapon.Kick * MathF.PI / 180; _kickSpeed += new Vector3(kick * 16, dice.Range(-.35f, .35f) * kick * 12, dice.Range(-.4f, .4f) * kick * 9); hero.Pitch = Math.Min(1.45, hero.Pitch + kick * .22f); _steady = 0;
        world.Say("shot", hand, way, 1, "hero", weapon.Id); if (weapon.Kind == "bullet" || weapon.Kind == "disturb") { if (world.Strike(new(hero.Eye, way, weapon.Harm, weapon.Kind, "hero") { Weight = weapon.Weight }, weapon.Reach) != null) Tally = Tally with { Hits = Tally.Hits + 1 }; }
        else world.Fray.Shoot(hand, way, "hero");
    }

    // The match is at the fuse. It burns down in the hand until the hand lets go.
    private void Burn(World world, Weapon weapon, bool held)
    {
        Burnt++; var hero = world.Hero; if (Burnt % 12 == 0) world.Say("fizz", hero.Eye + Scale(hero.Forward, .4f), Vector3.UnitY, Burnt / (float)Fuse, "hero", weapon.Id);
        if (Burnt >= Fuse) { Spend(weapon); Begin(Act.Throw, 40); world.Fray.Burst(world, weapon.Throws!, hero.Eye + Scale(hero.Forward, .4f), "hero"); return; }
        if (held && Since < 600) return; if (Burnt < 8) return;
        var way = Direction(hero.Yaw, Math.Min(1.2, hero.Pitch + .22)); Spend(weapon); Begin(Act.Throw, 40); world.Say("throw", hero.Eye, way, 1, "hero", weapon.Id); world.Fray.Send(weapon.Throws!, hero.Eye + Scale(way, .4f), Scale(way, 14.5f), "hero", Fuse - Burnt);
        _kickSpeed += new Vector3(-1.1f, 0, .5f);
    }
    private void Spend(Weapon weapon) => _rounds[weapon.Id] = Rounds with { In = 0 };

    private const int Hits = 11, HeavyHits = 19;
    private void Axe(World world, Weapon weapon, bool pressed, bool held, bool aims)
    {
        var hero = world.Hero; if (_swung > 0) _swung--;
        if (Act is Act.Swing or Act.Heavy)
        {
            // Steel in frozen hide does not come out at once.
            if (Sticks > 0) { Sticks--; Since--; return; }
            bool heavy = Act == Act.Heavy; if (!_struck && Since >= (heavy ? HeavyHits : Hits)) { _struck = true; Chop(world, weapon, heavy); }
            if (Since >= Long) Begin(Act.Ready); else return;
        }
        if (Act == Act.Raise) { if (held && Since < 90) return; bool heavy = Since >= 16 && world.Needs.Breath > .1f; Begin(heavy ? Act.Heavy : Act.Swing, heavy ? 46 : 30); _struck = Bit = false; Left = !Left; if (heavy) world.Needs.Breath -= .1f; world.Say("swing", hero.Eye, hero.Forward, heavy ? 1.5f : 1, "hero", weapon.Id); return; }
        if (Act == Act.Draw && Since < Long) return; if (Act == Act.Draw) Begin(Act.Ready);
        if (pressed) { Begin(Act.Raise); return; }
        if (aims && Act == Act.Ready) { Begin(Act.Guard); world.Say("guard", hero.Eye, hero.Forward, 1, "hero", weapon.Id); } else if (!aims && Act == Act.Guard) Begin(Act.Ready);
    }
    private void Chop(World world, Weapon weapon, bool heavy)
    {
        var hero = world.Hero; float harm = weapon.Harm * (heavy ? 1.9f : 1); Tally = Tally with { Fired = Tally.Fired + 1 };
        var met = world.Strike(new(hero.Eye - new Vector3(0, .15f, 0), hero.Forward, harm, "axe", "hero") { Weight = heavy ? 1.2f : weapon.Weight }, weapon.Reach); Bit = met != null || world.Cues.Count > 0 && world.Cues[^1].Name == "impact"; if (Bit) Sticks = heavy ? 8 : 5; if (met != null) { Tally = Tally with { Hits = Tally.Hits + 1 }; _kickSpeed += new Vector3(.8f, Left ? .5f : -.5f, 0); }
    }

    /// <summary>What somebody who can fight would press now, or null while there is nobody to fight.</summary>
    public PlayerCommand? Guide(World world) => Fencer.Guide(world);
    /// <summary>Where a dead man lies whom no gun may point at. It hangs beside the leg while the player stands over him in peace.</summary>
    public Vector3? Spared { get; set; }
    /// <summary>Where the weapon and both hands are, in the space of the eyes. Null without a weapon.</summary>
    public Hold? Hold => Now == null ? null : field ??= new(this);
}
