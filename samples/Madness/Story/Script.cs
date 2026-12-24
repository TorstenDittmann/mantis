namespace MantisProject;

/// <summary>What the men say to each other when the chapter leaves them time, and what they shout when something happens. See <see cref="Asides"/>.</summary>
internal static class Script
{
    /// <summary>The page before each chapter.</summary>
    public static Line Page(int chapter) => chapter switch
    {
        1 => Lines01.Page, 2 => Lines02.Page, 3 => Lines03.Page, 4 => Lines04.Page, 5 => Lines05.Page, 6 => Lines06.Page, 7 => Lines07.Page,
        8 => Lines08.Page, 9 => Lines09.Page, 10 => Lines10.Page, 11 => Lines11.Page, 12 => Lines12.Page, 13 => Lines13.Page, _ => Lines14.Page,
    };

    /// <summary>
    /// Said in passing: in this beat, once it has lasted so many seconds and nobody has spoken for a while. A chapter that has a better moment for one of
    /// these says it itself with <see cref="World.Speak"/>, and it is not said a second time.
    /// </summary>
    /// <param name="Beat">The name of the chapter and the beat, such as "south:floes".</param>
    /// <param name="Goal">Only while this handle is the goal.</param>
    public sealed record Aside(string Beat, float After, Line Line, string? Goal = null);
    public static readonly Aside[] Passing =
    [
        new("south:floes", 9, Lines01.Bump), new("south:beach", 14, Lines01.Juno), new("south:beach", 40, Lines01.Load), new("south:barrier", 14, Lines01.Edge), new("south:camp", 3, Lines01.Top),
        new("print:drill", 20, Lines02.Core), new("print:drill", 3, Lines02.Charge, "charge"), new("print:ridges", 25, Lines02.Bridge), new("print:slab", 3, Lines02.Lake),
        new("cave:boring", 4, Lines03.Whistle), new("cave:bones", 3, Lines03.Dark, "shells"), new("cave:bones", 6, Lines03.Cut, "print"), new("cave:stones", 5, Lines03.Echo),
        new("night:haul", 16, Lines04.Heavy), new("night:haul", 34, Lines04.Moved), new("night:walls", 14, Lines04.Looking), new("night:storm", 4, Lines04.Fewer),
        new("silence:wireless", 10, Lines05.Signal), new("silence:northwest", 30, Lines05.Shaft), new("silence:northwest", 62, Lines05.Larsen),
        new("graves:traces", 30, Lines06.Prints), new("pass:climb", 38, Lines07.Windows), new("pass:gap", 16, Lines07.Weight), new("pass:city", 30, Lines07.River),
        new("city:down", 16, Lines08.Steps), new("city:alleys", 12, Lines08.Below), new("city:arch", 2, Lines08.Two),
        new("walls:rebellion", 4, Lines09.Graves), new("walls:map", 2, Lines09.Shunned), new("petrol:smell", 12, Lines10.Tracks), new("petrol:room", 8, Lines10.Tin),
        new("home:wake", 10, Lines11.Table), new("home:wake", 22, Lines11.Six), new("home:home", 14, Lines11.House), new("birds:vault", 9, Lines12.Birds), new("chase:run", 7, Lines13.Hurt), new("last:engine", 14, Lines14.Hurry),
    ];

    private static Line One(string id, string who, string text) => Line.Of("bark." + id, (who, text));
    /// <summary>What a friend shouts when something happens: the cue and whom it happens to, "hero" for the player and "foe" for whoever attacks.</summary>
    public static readonly (string Cue, string Who, Line[] Lines)[] Shouts =
    [
        ("wound", "hero", [One("hurt", "danforth", "[shouting] Professor!"), One("hurt2", "danforth", "[shouting] Get back! Get behind me!"), One("hurt3", "danforth", "[shouting] You're bleeding!"), One("hurt.moulton", "moulton", "[shouting] Gedney's hit!"), One("hurt.carroll", "carroll", "[shouting] Keep moving, Gedney!")]),
        ("empty", "hero", [One("empty", "danforth", "[shouting] You're empty!"), One("empty2", "danforth", "[shouting] Load! Load!"), One("empty.moulton", "moulton", "[shouting] Load, man!")]),
        ("dies", "foe", [One("dies", "danforth", "[shaking] Is it down?"), One("dies2", "danforth", "[panting] Don't go near it."), One("dies3", "danforth", "[panting] It's not moving. It's not moving.")]),
        ("engine-off", "", [One("engine", "mctighe", "[calm] That's one engine."), One("engine2", "danforth", "[tight] Engine. We've lost an engine.")]),
    ];
    /// <summary>What a friend says when the player is freezing, stands in the dark, or does nothing for a long time.</summary>
    public static readonly Line[] Cold = [One("cold", "danforth", "[worried] You're shaking. Keep moving."), One("cold.atwood", "atwood", "Get to the stove, Gedney."), One("cold.pabodie", "pabodie", "Stamp your feet, Dyer.")];
    public static readonly Line[] Dark = [One("dark", "danforth", "[whispering] Light. Please."), One("dark2", "danforth", "[whispering] I can't see you.")];
    public static readonly Line[] Idle = [One("idle", "danforth", "[whispering] Why have we stopped?"), One("idle2", "danforth", "[whispering] I don't like standing here."), One("idle.lake", "lake", "Gedney! Asleep?"), One("idle.pabodie", "pabodie", "Taking root, Dyer?"), One("idle.carroll", "carroll", "Come on, it's freezing.")];
}

/// <summary>Finds the moment for what is said in passing. It follows the ticks and the state of the world only, so a replay hears the same.</summary>
internal sealed class Asides
{
    private const int Rest = 600;
    private string _beat = ""; private int _since, _still, _bark; private System.Numerics.Vector3 _at;
    public void Reset() => (_beat, _since, _still, _bark) = ("", 0, 0, 0);

    public void Tick(World world, Talk talk)
    {
        if (world.Beat.Name != _beat) { (_beat, _since) = (world.Beat.Name, 0); talk.Enter(); }
        _since++; if (_bark > 0) _bark--; bool fight = false; foreach (var being in world.Beings) fight |= being.Foe;
        foreach (var cue in world.Cues)
        {
            if (_bark > 0) break;
            foreach (var (name, who, lines) in Script.Shouts)
                if (cue.Name == name && (who == "" || who == "hero" == (cue.Who == "hero"))) Say(lines);
        }
        if (fight) return; string here = $"{world.Chapter.Name}:{_beat}";
        if (talk.Silence > 75) foreach (var aside in Script.Passing)
            if (aside.Beat == here && _since > aside.After * 60 && (aside.Goal == null || world.Goal?.Handle == aside.Goal) && !talk.Told(aside.Line.Id) && talk.Murmur(aside.Line)) return;
        if (world.Role is not Walk || _bark > 0) return;
        _still = System.Numerics.Vector3.DistanceSquared(_at, world.Hero.Feet) > 1 ? 0 : _still + 1; if (_still == 0) _at = world.Hero.Feet;
        if (world.Needs.Warmth < .35f) Say(Script.Cold); else if (_still > 1500) { _still = 0; Say(Script.Idle); }

        // One of those who are near enough to be heard, and not the same words twice in a row.
        void Say(Line[] lines)
        {
            int from = world.Tick / 61 % lines.Length;
            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[(from + i) % lines.Length]; if (world.Find<Being>(line.Who) is not { Dead: false } friend || world.Hero.Flat(friend.Feet) > 25) continue;
                if (talk.Murmur(line)) _bark = Rest; return;
            }
        }
    }
}
