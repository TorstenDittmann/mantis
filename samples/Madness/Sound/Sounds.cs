namespace MantisProject;

/// <summary>One recording that a cue plays.</summary>
/// <param name="Family">A family of recordings in Art/sound/ogg, or "tail" for what the room sends back.</param>
/// <param name="Volume">From 0 to 1, before the strength of the cue.</param>
/// <param name="Near">Up to how many metres it is as loud as it can be.</param>
/// <param name="Far">Where it can no longer be heard.</param>
internal sealed record Sound(string Family, float Volume = 1, float Near = 3, float Far = 60)
{
    /// <summary>How far the pitch wanders from take to take: .06 is a semitone up or down.</summary>
    public float Vary { get; init; } = .05f;
    public float Pitch { get; init; } = 1;
    /// <summary>What is left of its brightness far away, in hertz.</summary>
    public float Dull { get; init; } = 3500;
    /// <summary>Seconds that it begins later.</summary>
    public float After { get; init; }
    /// <summary>Seconds in which the same source does not make it again.</summary>
    public float Rest { get; init; }
    /// <summary>The rest counts for all who make it, not for each.</summary>
    public bool Alone { get; init; }
    public int Priority { get; init; }
    /// <summary>It is at the ear, such as the player's own hands.</summary>
    public bool Close { get; init; }
    /// <summary>It leaves no echo, because it is inside the head, or because it comes so often that its echoes would run together.</summary>
    public bool Dry { get; init; }
    /// <summary>No wall takes anything from it.</summary>
    public bool Through { get; init; }
    /// <summary>The strength of the cue does not change it.</summary>
    public bool Flat { get; init; }
    /// <summary>It does not come from where it happened, but from so many metres ahead of the player.</summary>
    public float Ahead { get; init; }
    /// <summary>It is only heard from this distance on, and only up to the other. A blast next to you and one behind the hills are two recordings.</summary>
    public float From { get; init; }
    public float Until { get; init; } = float.MaxValue;
}

/// <summary>
/// Which recordings belong to which cue. The most exact entry counts: "hurt@dog" is a dog that is hurt, "shot:revolver" a shot of a revolver, and "shot" any
/// other. After the @ stands the id of who did it, such as hero, plane or lake, or the class of that being. Whoever builds a new thing says a
/// new cue and adds a line here, or asks Sound for one.
/// </summary>
internal static class Sounds
{
    private static readonly Dictionary<string, Sound[]> Of = new(StringComparer.Ordinal);
    private static readonly Sound[] None = [];
    public static Sound[] For(in Cue cue, string? kind = null) => cue is { Name: "claw", Who: "cut", What: null } ? Of["claw@dark"] : cue.Who != null && Of.TryGetValue($"{cue.Name}@{cue.Who}", out var his) ? his : kind != null && Of.TryGetValue($"{cue.Name}@{kind}", out var own) ? own : cue.What != null && Of.TryGetValue($"{cue.Name}:{cue.What}", out var exact) ? exact : Of.GetValueOrDefault(cue.Name, None);
    /// <summary>The same in a history of the walls. What it has no sound of its own for sounds as it does elsewhere.</summary>
    public static Sound[] Carved(in Cue cue, string? kind) { var own = For(cue with { Name = "~" + cue.Name }, kind); return own.Length > 0 || Of.ContainsKey("~" + cue.Name) ? own : For(cue, kind); }
    public static bool Known(string name) => Of.ContainsKey(name);
    /// <summary>What kind of being did it.</summary>
    public static string? Kind(World world, string? who) => who == null ? null : world.Beings.Find(b => b.Id == who)?.GetType().Name.ToLowerInvariant() ?? (who.StartsWith("dog-") ? "pack" : who);
    public static void On(string cue, params Sound[] sounds) => Of[cue] = sounds;

    static Sounds()
    {
        foreach (string stuff in Enum.GetNames<Stuff>().Select(s => s.ToLowerInvariant()))
        {
            On($"step:{stuff}", new Sound($"step_{stuff}", .8f, 2.2f, 34) { Dull = 2600 });
            On($"land:{stuff}", new Sound($"land_{stuff}", .8f, 3, 40) { Priority = 2 });
        }
        On("step", new Sound("step_stone", .8f, 2.2f, 34)); On("land", new Sound("land_stone", .8f, 3, 40));

        // Weapons. The crack is at the ear, the tail comes from everywhere.
        var tail = new Sound("tail", .55f, 12, 900) { Close = true, Dry = true, Flat = true, Priority = 8 }; var far = new Sound("tail_far", .5f, 40, 2500) { Close = true, Dry = true, Flat = true, After = .28f, Priority = 5 };
        On("shot:revolver", new Sound("shot_revolver", .95f, 9, 700) { Priority = 12, Vary = .03f }, tail);
        On("shot:rifle", new Sound("shot_rifle", 1, 14, 1400) { Priority = 12, Vary = .03f }, tail with { Volume = .8f }, far, new Sound("bolt", .6f) { After = .55f, Priority = 9 });
        On("shot:flare", new Sound("shot_flare", .9f, 8, 600) { Priority = 12 }); On("shot", new Sound("shot_revolver", .95f, 9, 700) { Priority = 12, Vary = .03f }, tail);
        On("empty", new Sound("empty_revolver", .7f) { Close = true, Priority = 9, Flat = true });
        On("load:revolver", new Sound("load_revolver", .7f) { Close = true, Priority = 9, Flat = true, Vary = 0 }); On("load:rifle", new Sound("load_rifle", .7f) { Close = true, Priority = 9, Flat = true, Vary = 0 }); On("load", new Sound("bolt", .6f) { Close = true, Priority = 9 });
        On("draw", new Sound("draw", .6f) { Close = true, Priority = 6 });
        // The parts of loading that Arms tells one by one.
        On("round", new Sound("bolt", .35f) { Close = true, Priority = 7, Pitch = 1.7f }); On("close", new Sound("drum", .7f) { Close = true, Priority = 9 }); On("eject", new Sound("drum", .6f) { Close = true, Priority = 7 });
        On("swing", new Sound("swing", .8f) { Close = true, Priority = 9 }); On("guard", new Sound("touch", .9f) { Close = true, Priority = 6 }); On("parry", new Sound("guard", .95f) { Close = true, Priority = 12, Flat = true });
        On("match", new Sound("match", .8f) { Close = true, Priority = 9 }); On("fuse", new Sound("match", .7f) { Close = true, Priority = 9 }); On("throw", new Sound("swing", .6f) { Close = true, Priority = 6, Pitch = .85f });
        On("bounce", new Sound("hit_wood", .4f, 3, 50)); On("ignite", new Sound("ignites", 1, 8, 160) { Priority = 12 }); On("shatter:glass", new Sound("glass", .9f, 5, 90) { Priority = 8 }); On("shatter", new Sound("hit_ice", .9f, 5, 90) { Priority = 8 }); On("fizzle", new Sound("wipe", .5f));

        // What is hit.
        foreach (string stuff in Enum.GetNames<Stuff>().Select(s => s.ToLowerInvariant())) On($"impact:{stuff}", new Sound("hit_" + Under(stuff), .8f, 5, 120) { Priority = 7 });
        foreach (string stuff in new[] { "rock", "stone", "polished", "metal" }) On($"impact:{stuff}", [.. Of[$"impact:{stuff}"], new Sound("ricochet", .3f, 5, 160) { Rest = .5f }]);
        On("impact", new Sound("hit_stone", .8f, 5, 120) { Priority = 7 }); var flesh = new Sound("hit_flesh", .85f, 4, 70) { Priority = 9 }; var slime = new Sound("hit_slime", .9f, 4, 80) { Priority = 9 };
        On("hurt", flesh); On("sever", new Sound("hit_slime", 1, 5, 90) { Priority = 12, Pitch = .8f }, new Sound("tear", .5f, 4, 50) { Pitch = .7f, Priority = 9 }, new Sound("body_falls", .4f, 3, 30) { After = .75f, Pitch = 1.4f }); On("dies", flesh, new Sound("body_falls", .8f, 4, 60) { After = .5f }); On("down", new Sound("body_falls", .8f, 4, 60) { Priority = 6 }); On("fall", new Sound("body_falls", .8f, 4, 60) { Priority = 6 }); On("splash", slime);

        // Who fights. Each kind says that it has heard you, that it comes, that it is about to strike and that it has lost you. Those four go before all
        // else, and no wall hides the third.
        void Foe(string kind, string voice, float far, Sound[] strikes, Sound[] hurt, Sound[] dies, params string[] names)
        {
            var hears = new Sound(voice + "_hears", .75f, 7, far) { Priority = 15, Flat = true }; var comes = new Sound(voice + "_comes", .85f, 7, far) { Priority = 16, Flat = true, Rest = .8f };
            var draws = new Sound(voice + "_draws", .95f, 6, far * .7f) { Priority = 18, Through = true, Flat = true, Vary = .02f }; var lost = new Sound(voice + "_lost", .7f, 7, far) { Priority = 14, Flat = true };
            On($"hears@{kind}", hears); On($"piping@{kind}", hears); foreach (string name in names) On($"piping:{name}", hears); On($"behind@{kind}", comes); On($"comes@{kind}", comes); On($"windup@{kind}", draws); On($"lost@{kind}", lost); On($"flees@{kind}", lost); On($"gone@{kind}", lost);
            On($"claw@{kind}", strikes); On($"hurt@{kind}", hurt); On($"dies@{kind}", dies); On($"stagger@{kind}", hurt[^1]); On($"shield@{kind}", strikes[0] with { Volume = .5f });
        }
        Sound lash = new("elder_lash", .95f, 5, 60) { Priority = 14, Flat = true }, wings = new("elder_wings", .7f, 5, 80) { Priority = 6 };
        Foe("oldone", "elder", 110, [lash, wings with { After = .05f }], [flesh, new("elder_hurt", .9f, 6, 120) { Priority = 13, Flat = true }], [flesh, new("elder_dies", .9f, 7, 140) { Priority = 14, Flat = true }, new("body_falls", 1, 5, 80) { After = 1.1f, Pitch = .75f }]);
        // The heap at the plane: a lump, but with the weight of eight. Its arm is a whip as long as a man, and it lands on snow.
        Foe("risen", "shed", 90, [new("it_lash", .95f, 5, 70) { Priority = 14, Flat = true, Pitch = 1.1f }], [slime with { Rest = .9f }, new("shed_hurt", .9f, 5, 80) { Priority = 12, Flat = true, Pitch = .72f, Rest = 1.4f }], [new("it_bursts", 1, 6, 110) { Priority = 14 }, new("shed_dies", 1, 6, 110) { Priority = 13, Flat = true, Pitch = .65f }]);
        On("slam@risen", new Sound("it_thud", 1, 6, 110) { Priority = 13 }, new Sound("hit_snow", .9f, 5, 70) { Pitch = .65f }, new Sound("hit_slime", .8f, 4, 60) { Pitch = .7f }); On("creak@risen", new Sound("it_feels", .9f, 6, 80) { Priority = 12, Vary = .1f }); On("scrape@risen"); On("tries@risen", new Sound("shed_comes", .8f, 6, 90) { Priority = 14, Flat = true, Pitch = .78f, Vary = .08f });
        // It catches fire. "alight" alone is an Old One that lands.
        foreach (string kind in (string[])["risen", "shed"]) On($"alight@{kind}", new Sound("ignites", .7f, 5, 70) { Priority = 9, Rest = 1 }); On("fuse:bottle", new Sound("ignites", .4f) { Close = true, Priority = 9, Pitch = 1.25f });
        Foe("shed", "shed", 45, [new("shed_strikes", .9f, 4, 45) { Priority = 13, Flat = true }], [slime, new("shed_hurt", .8f, 4, 50) { Priority = 11, Flat = true }], [slime, new("shed_dies", .8f, 4, 50) { Priority = 11, Flat = true }]);
        On("hears@dog", new Sound("dog_growls", .8f, 5, 60) { Priority = 14, Flat = true }); On("piping@dog", Of["hears@dog"]); On("windup@dog", new Sound("dog_draws", .95f, 5, 50) { Priority = 17, Through = true, Flat = true }); On("behind@dog", new Sound("dog_barks", .9f, 7, 200) { Priority = 15, Flat = true }); On("claw@dog", new Sound("dog_barks", .8f, 5, 90) { Priority = 12, Flat = true, Pitch = .9f });
        On("hurt@dog", flesh with { Volume = .6f }, new Sound("dog_hurt", .8f, 6, 120) { Priority = 12, Flat = true }); On("dies@dog", flesh, new Sound("dog_hurt", .9f, 6, 120) { Priority = 12, Flat = true, Pitch = .85f }); On("lost@dog", new Sound("dog_whines", .6f, 5, 50)); On("flees@dog", Of["lost@dog"]); On("gone@dog", Of["lost@dog"]);
        var man = new Sound("man_hurt", .8f, 5, 80) { Priority = 12, Flat = true }; On("hurt@person", flesh, man); On("dies@person", flesh, man with { Pitch = .9f }, new Sound("body_falls", .9f, 4, 60) { After = .55f }); On("down@person", man, new Sound("body_falls", .8f, 4, 60) { After = .4f });
        On("claw", lash); On("rush", new Sound("elder_step", .9f, 4, 50) { Pitch = .85f }); On("slam", new Sound("rubble", .9f, 7, 140) { Priority = 12 }, new Sound("hit_snow", 1, 6, 90) { Pitch = .7f }); On("hurl", lash with { Pitch = .8f }); On("alight", new Sound("land_snow", 1, 5, 80) { Pitch = .7f }, wings);
        On("grab", new Sound("grabs", .95f) { Close = true, Priority = 15, Flat = true }); On("taken", new Sound("grabs", .9f, 5, 70) { Priority = 12, Flat = true }); On("freed", new Sound("touch", .9f, 4, 50)); On("free", new Sound("grabs", .6f) { Close = true, Priority = 10, Pitch = 1.3f, Flat = true });
        On("wound", new Sound("wound", 1) { Close = true, Dry = true, Priority = 17 }, new Sound("man_hurt", .6f) { Close = true, Priority = 10, Rest = 1.2f, After = .06f, Flat = true }); On("dodge", new Sound("touch", 1) { Close = true, Priority = 5, Pitch = .8f }, new Sound("step_packed", .8f) { Close = true });
        On("bind", new Sound("tear", .4f) { Close = true, Pitch = 1.4f }); On("bound", new Sound("pull", .5f) { Close = true }); On("drip", new Sound("drip", .25f) { Close = true, Rest = 1.5f });

        // The call of four notes.
        On("piping", new Sound("piping", .8f, 8, 60) { Until = 40, Priority = 14, Vary = .015f }, new Sound("piping_far", .8f, 60, 900) { From = 40, Priority = 14, Vary = .015f, Through = true });
        foreach (string it in new[] { "it", "shoggoth", "other" }) On($"piping@{it}", new Sound("piping_it", 1, 14, 120) { Until = 60, Priority = 18, Vary = .02f, Through = true, Flat = true }, new Sound("piping_it_far", .95f, 90, 900) { From = 60, Priority = 18, Vary = .02f, Through = true, Flat = true });
        foreach (string elder in new[] { "kin-0", "kin-1", "kin-2" }) On($"talks@{elder}", new Sound("elder_talks", .6f, 5, 45)); On("talks", new Sound("elder_talks", .6f, 5, 45));

        // The shoggoth.
        On("lash", new Sound("it_lash", 1, 7, 90) { Priority = 15, Flat = true }); On("reach", new Sound("it_draws", 1, 7, 90) { Priority = 17, Through = true, Flat = true }); On("rear", new Sound("it_draws", 1, 9, 120) { Priority = 17, Through = true, Flat = true }); On("recoil", new Sound("it_hurt", 1, 9, 140) { Priority = 16, Flat = true });
        On("sear", new Sound("it_hurt", .7f, 9, 120) { Rest = 2.3f, Vary = .12f }); On("burst", new Sound("it_bursts", .9f, 7, 110) { Priority = 13 }); On("burst-open", new Sound("it_roars", 1, 12, 300) { Priority = 18 }, new Sound("it_bursts", 1, 9, 150)); On("whimper", new Sound("it_whimpers", .8f, 6, 60)); On("eye", new Sound("it_eye", .5f, 5, 40));
        On("crush", new Sound("it_crushes", 1, 10, 260) { Priority = 14 }); On("swallow", new Sound("it_bursts", .7f, 6, 80) { Pitch = .8f }); On("divide", new Sound("it_bursts", 1, 10, 200) { Pitch = .75f }, new Sound("it_roars", .9f, 12, 300)); On("obey", new Sound("it_whimpers", .9f, 9, 120) { Pitch = .7f }); On("banish", new Sound("it_hurt", 1, 12, 200) { Pitch = .8f });
        On("drown", new Sound("it_wet", .9f, 9, 160), new Sound("it_throats", .8f, 9, 160)); On("hurt@shoggoth", slime, new Sound("it_hurt", .8f, 9, 140) { Rest = 1.2f, Priority = 12 }); On("dies@shoggoth", new Sound("it_roars", 1, 12, 400));

        // The chase. How near it is, one hears without looking round: far away the rock hands on a thud, then the hands become wet, then stones fall, and at last it breathes.
        var hold = new Sound[] { new("it_thud", 1, 16, 110) { Priority = 14, Through = true, Dull = 900, Vary = .07f, Dry = true }, new("it_grip", 1, 7, 60) { Priority = 16, Through = true, Dull = 1500, Vary = .07f, Dry = true }, new("it_crumbs", .8f, 5, 40) { After = .16f, Until = 16, Rest = .55f }, new("it_answers", .7f, 9, 60) { Ahead = 11, After = .3f, Rest = 1.6f, Through = true, Dry = true } };
        foreach (string it in new[] { "it", "other", "shoggoth" }) { On($"grip@{it}", hold); On($"release@{it}", new Sound("it_lets_go", 1, 7, 70) { Priority = 15, Flat = true }); On($"miss@{it}", new Sound("it_misses", 1, 4, 40) { Priority = 16, Flat = true, Dry = true }); On($"breath@{it}", new Sound("it_pants", 1, 5, 40) { Until = 9, Priority = 15, Through = true, Flat = true }, new Sound("it_breathes", .9f, 9, 120) { From = 9, Priority = 13, Through = true }); }
        // An arm bars the way: low ones are deep and high ones high, so that the ear knows first whether to jump or to duck.
        foreach (var (kind, tone) in new[] { ("low", .78f), ("high", 1.28f), ("left", 1f), ("right", 1f) })
        {
            On($"reach:{kind}", new Sound("it_draws", 1, 8, 90) { Priority = 17, Through = true, Flat = true, Pitch = tone, Vary = .02f }, new Sound("it_crumbs", .7f, 5, 40) { After = .1f }); On($"lash:{kind}", new Sound("it_lash", 1, 7, 90) { Priority = 15, Flat = true, Pitch = MathF.Sqrt(tone) }, new Sound("it_grip", .8f, 6, 60) { After = .12f, Flat = true, Pitch = MathF.Sqrt(tone) });
        }
        // An arch: the charge, one second of nothing, and then all of it. What it buries complains when it is over.
        On("blast@charge", new Sound("charge", 1, 14, 300) { Priority = 20, Dry = true }); On("shove@it", new Sound("it_thud", .8f, 10, 90) { Priority = 14, Through = true }, new Sound("it_crumbs", .9f, 6, 60) { After = .05f }); foreach (string arch in new[] { "arch-0", "arch-1", "arch-2" }) { On($"collapse@{arch}", new Sound("it_crumbs", .6f, 5, 40) { After = .5f }, new Sound("roof_falls", 1, 14, 400) { After = 1.05f, Priority = 20 }); On($"shove@{arch}", new Sound("it_thud", 1, 14, 120) { Priority = 18, Through = true, Pitch = .8f }, new Sound("it_crumbs", .8f, 6, 50) { After = .08f }); }
        foreach (string it in new[] { "it", "shoggoth" }) { On($"flinch@{it}", new Sound("it_flinches", 1, 9, 140) { Priority = 17, Flat = true, Vary = .05f }); On($"shut@{it}", new Sound("it_shuts", 1, 12, 160) { Priority = 18, Flat = true, Vary = .03f }); }
        On("recoil:blast", new Sound("it_hurt", 1, 9, 140) { After = 1.3f, Priority = 16, Through = true, Flat = true }); On("recoil:rock", new Sound("it_roars", .8f, 12, 200) { After = 2.6f, Priority = 15, Through = true, Pitch = .8f, Dull = 700 });
        On("fall@danforth", new Sound("body_falls", .9f, 5, 60) { Priority = 13 }, new Sound("winded", 1, 6, 60) { After = .06f, Priority = 14, Flat = true }, new Sound("torch_rolls", .8f, 5, 40) { After = .3f, Priority = 8 });
        // What begins with a line. The wind says it in the pass before anybody speaks of it.
        On("mist"); On("rise", new Sound("load_creaks", .6f, 3, 30)); On("beaten"); On("case"); On("smear", new Sound("shed_crawls", .5f, 2, 24) { Pitch = .8f }); On("rub", new Sound("wipe", .5f) { Close = true, Rest = .3f }); foreach (string by in new[] { "it", "other", "shoggoth" }) { On($"hears@{by}"); On($"lost@{by}"); } On("lost@reach"); On("hears@reach"); On("stops"); On("says"); foreach (string line in new[] { "c07.windows.2", "c07.piping" }) On($"says:{line}", new Sound("wind_calls", 1) { Close = true, Dry = true, Flat = true, Vary = 0, Priority = 12 });

        // Animals.
        On("squawk", new Sound("penguin_calls", .85f, 6, 110) { Priority = 8 }); On("howl", new Sound("dogs_howl", 1, 24, 900) { Priority = 12, Through = true }); On("bark", new Sound("dog_barks", .8f, 7, 250) { Rest = 2.4f }); On("orca", new Sound("orca_breathes", 1, 9, 160) { Priority = 12 });

        // Hands.
        foreach (string grip in new[] { "touch", "take", "pull", "wipe", "write" }) On($"use:{grip}", new Sound(grip, .8f, 2.5f, 25) { Priority = 7 }); On("use", new Sound("touch", .8f, 2.5f, 25)); On("click", new Sound("click", .7f) { Close = true, Priority = 7 }); On("fact", new Sound("write", .45f) { Close = true, After = .4f, Rest = 4 });
        On("page", new Sound("page", .7f) { Close = true }); On("leaf", new Sound("page", .9f, 2, 26)); On("plate", new Sound("camera", .9f) { Close = true, Priority = 8 }); On("tear", new Sound("tear", 1, 8, 90) { Priority = 12 }); On("cut", new Sound("tear", .4f, 3, 30) { Pitch = 1.3f }); On("rope", new Sound("rope", .7f, 3, 30)); On("tin", new Sound("tin_rolls", .8f, 5, 60) { Priority = 13 });
        On("haul", new Sound("rope", .7f, 3, 30), new Sound("wipe", .6f, 3, 30) { Pitch = .8f }); On("chip", new Sound("chip", .9f, 3, 40) { Priority = 7 }); On("chip:snow", new Sound("spade_in", 1.4f, 3, 40) { Priority = 7 }); On("shovel", new Sound("spade_out", .8f, 3, 40) { Priority = 7 }, new Sound("land_snow", .55f, 3, 40) { After = .5f, Pitch = 1.15f }); On("heave@men", new Sound("gedney_heaves", .9f, 7, 90) { Pitch = .86f, Priority = 9 }); On("jam:drill", new Sound("scrape_metal", 1, 5, 70) { Pitch = .7f, Priority = 9 }, new Sound("hit_metal", 1, 5, 70) { Pitch = .6f, Priority = 9 }); On("creak@hunter", new Sound("load_creaks", .7f, 6, 60) { Pitch = 1.35f, Priority = 11 }, new Sound("snow_falls", .35f, 5, 40) { Pitch = 1.3f, After = .3f });
        On("bolt", new Sound("bolt", .8f, 4, 60) { Priority = 8 }); On("cloth", new Sound("tarpaulin", .3f, 3, 25) { Pitch = 1.25f }); On("pull", new Sound("pull", .6f, 3, 25), new Sound("grabs", .5f, 3, 25) { After = .1f }); On("lamp-out", new Sound("lamp_out", .8f, 4, 40)); On("mitts-on", new Sound("touch", .9f) { Close = true, Pitch = .85f }); On("claw:boat", new Sound("hull_slams", 1, 6, 80) { Priority = 13 }, new Sound("hull_creaks", .8f, 5, 60) { After = .2f });
        On("looms", new Sound("it_looms", 1, 16, 260) { Through = true, Priority = 15, Vary = .05f });
        On("chug-starts", new Sound("chug_starts", 1, 5, 120) { Priority = 12 }); On("chug-dies", new Sound("chug_dies", 1, 5, 120) { Priority = 12 });
        On("bump@drill", new Sound("pan", .5f, 4, 50) { Pitch = .6f, Rest = .08f, Priority = 9 }, new Sound("oar_knocks", .7f, 4, 50) { Pitch = .8f, Rest = .08f });
        // Somebody still carves, far down, and nobody is sure of it.
        // A child of the Old Ones had a top, and it knows the word.
        On("top-spins", new Sound("top_spins", .8f, 2.5f, 40) { Priority = 14, Vary = 0, Flat = true });
        On("chip@fresh", new Sound("chisel", .9f, 7, 110) { Priority = 14, Through = true, Vary = .05f });
        // The ship says good-bye. Something inland says it after her.
        On("horn", new Sound("ship_horn", 1, 120, 6000) { Priority = 18, Through = true, Vary = .01f }); On("horn@inland", new Sound("inland_horn", 1, 120, 6000) { Priority = 18, Through = true, Vary = .02f });
        // Gedney whistles for Juno. The gully gives it back a little flat, and the hole much deeper.
        On("whistle", new Sound("dog_whistle", .8f, 6, 120) { Priority = 13, Vary = .01f }); On("whistle@gully", new Sound("dog_whistle", .5f, 30, 300) { Pitch = .965f, Dull = 2200, Priority = 13, Through = true, Vary = .005f }); On("whistle@hole", new Sound("dog_whistle", .6f, 20, 200) { Pitch = .62f, Dull = 1300, Priority = 15, Through = true, Vary = .005f });
        On("sift", new Sound("snow_falls", .9f, 7, 90) { Priority = 12 }); On("creak@bridge", new Sound("stone_grinds", .8f, 7, 90) { Pitch = .7f, Priority = 14, Through = true }, new Sound("stone_far", .9f, 7, 90) { Pitch = .7f, After = .4f, Priority = 13, Through = true });
        On("whine", new Sound("dog_whines", .8f, 4, 60) { Priority = 9 }); On("snowfall", new Sound("snow_falls", .9f, 6, 80) { Priority = 8 }); On("creak:ice", new Sound("chip", .5f, 3, 40) { Pitch = .7f, Rest = .3f }, new Sound("ice_far", .5f, 4, 60) { Pitch = 1.5f, Rest = .6f, Through = true });
        On("whizz", new Sound("whizz", 1) { Close = true, Dry = true, Priority = 15 }); On("snow", new Sound("wipe", .8f, 3, 30)); On("splash@hero", new Sound("splash", .8f) { Close = true });

        // Ice, stone and dynamite.
        On("blast", new Sound("blast", 1, 16, 500) { Until = 220, Priority = 20 }, new Sound("blast_far", 1, 160, 9000) { From = 45, Priority = 14, Through = true }, new Sound("rubble", .7f, 10, 150) { After = .7f }); On("crack", new Sound("crack", 1, 14, 700) { Priority = 15 }); On("crack@runner", new Sound("crack", .55f, 5, 80) { Pitch = 1.7f, Rest = .3f, Vary = .2f, Priority = 9 });
        // The four notes: the player for his dog, the same from the gully, a little too late and a little too low, and once more out of a hole in the ice.
        On("horn@arkham", new Sound("wind_calls", 1, 260, 5000) { Pitch = .7f, Vary = 0, Through = true, Priority = 16 }); On("horn@inland", new Sound("wind_calls", 1, 300, 5000) { Pitch = .5f, Vary = 0, Through = true, Priority = 18 });
        On("whistle", new Sound("say_c01.juno.2", .8f) { Close = true, Flat = true, Vary = 0, Priority = 14 }); On("whistle@gully", new Sound("say_c01.juno.2", .8f, 60, 900) { Flat = true, Vary = 0, Pitch = .94f, Dull = 1500, Through = true, Priority = 14 }); On("whistle@hole", new Sound("say_c01.juno.2", 1, 16, 200) { Flat = true, Vary = 0, Pitch = .80f, Dull = 1800, Through = true, Priority = 16 });
        // Sixty metres of ice go into the sea.
        On("calve:sea", new Sound("berg_falls", 1, 420, 9000) { Priority = 18, Through = true, Vary = .02f }, new Sound("ice_far", 1, 260, 5000) { Pitch = .6f, After = 4.5f, Priority = 14, Through = true });
        On("calve", new Sound("blast_far", 1, 260, 9000) { Pitch = .55f, Priority = 16, Through = true }, new Sound("rubble", 1, 220, 5000) { Pitch = .6f, After = .2f, Priority = 16, Through = true }, new Sound("ice_far", 1, 260, 5000) { Pitch = .6f, After = 1.4f, Priority = 14, Through = true });
        // Ice under one's feet: it groans from below before anything is to be seen, then it splits.
        On("strain", new Sound("ice_far", 1, 7, 160) { Pitch = .72f, Priority = 12, Through = true }, new Sound("load_creaks", .35f, 3, 40) { Pitch = .6f, After = .15f }); On("split", new Sound("chip", .8f, 5, 60) { Pitch = .6f, Priority = 12 }, new Sound("ice_far", .8f, 7, 160) { Pitch = 1.25f, Priority = 12, Through = true });
        On("collapse", new Sound("collapse", 1, 14, 600) { Priority = 18 }); On("gate", new Sound("stone_door", .9f, 7, 160) { Priority = 12 }); On("keystone", new Sound("rubble", 1, 8, 160)); On("cling", new Sound("rubble", .5f, 5, 60)); On("avalanche", new Sound("snow_falls", 1, 20, 900)); On("ice-off", new Sound("hit_ice", .7f) { Close = true });

        // Planes.
        On("engine-start", new Sound("engine_starts", .9f, 10, 500) { Priority = 13, Vary = .02f }); On("engine-cough", new Sound("engine_coughs", .9f, 9, 300) { Priority = 13 }); On("engine-fail", new Sound("engine_dies", 1, 10, 500) { Priority = 15, Vary = .02f }, new Sound("engine_coughs", .9f, 9, 300)); On("engine-off", new Sound("engine_dies", .7f, 12, 500) { Vary = .02f });
        On("shudder", new Sound("shudders", .8f) { Close = true, Rest = .7f }); On("stall", new Sound("shudders", 1) { Close = true, Rest = 1.2f, Pitch = .8f }); On("ski", new Sound("crack", .8f) { Close = true, Priority = 14, Pitch = .8f }, new Sound("shudders", 1) { Close = true, Pitch = .7f }); On("touch", new Sound("shudders", 1) { Close = true }, new Sound("land_packed", 1) { Close = true, Pitch = .6f }); On("crash", new Sound("crash", 1) { Close = true, Priority = 20 });
        On("glide", new Sound("elder_wings", .6f) { Close = true }); On("swoop", new Sound("elder_wings", 1) { Close = true, Priority = 9 }, new Sound("swing", .7f) { Close = true, Pitch = .6f }); On("wings", new Sound("elder_wings", .8f) { Close = true, Priority = 6 }); On("slide", new Sound("wipe", 1) { Close = true, Pitch = .75f, Rest = .3f }); On("slide:polished", new Sound("wipe", .3f) { Close = true, Pitch = .6f, Rest = .7f }); On("stumble", new Sound("body_falls", .7f) { Close = true, Flat = true }); On("fallen", new Sound("body_falls", 1) { Close = true, Flat = true });
        On("static", new Sound("static", .6f, 3, 30)); On("remember", new Sound("piping_far", .5f) { Close = true, Dry = true, Pitch = .5f, Flat = true }); On("disturb", new Sound("disturb", .6f) { Close = true, Priority = 14, Vary = .02f, Flat = true }); On("empty:disturber", new Sound("elder_step", .8f) { Close = true });
        On("call@hero", new Sound("elder_talks", .8f) { Close = true, Rest = 1.6f, Priority = 10, Flat = true }); On("call@likeness", new Sound("elder_talks", .8f, 8, 90) { Pitch = .82f, Priority = 12 }); foreach (string friend in new[] { "friend-0", "friend-1", "friend" }) On($"call@{friend}", new Sound("elder_talks", .8f, 8, 90) { Priority = 12 });
        On("headless", new Sound("it_bursts", .8f, 7, 90) { Pitch = 1.3f }, new Sound("elder_dies", .8f, 7, 120)); foreach (string silent in new[] { "goal", "beat", "line", "history", "remember-end", "engine", "drill", "hush", "call" }) On(silent);
        On("lamp-wakes", new Sound("disturb", .35f, 4, 40) { Pitch = .5f, Vary = .02f, Flat = true }, new Sound("piping_far", .5f, 6, 60) { Pitch = .7f, After = .6f, Flat = true });
        // The hollow. A pillar that carries nothing rings, and one that carries the roof is dull and lets grains fall.
        On("knock:rings", new Sound("pan", .8f, 3, 30) { Pitch = 1.5f, Vary = .03f, Priority = 12 }, new Sound("chip", .35f, 3, 30) { Pitch = 1.5f }); On("knock:dull", new Sound("hit_stone", .8f, 3, 30) { Pitch = .7f, Priority = 12 }, new Sound("it_crumbs", .25f, 3, 20) { After = .25f }); On("knock:far", new Sound("pan", .7f, 14, 90) { Pitch = 1.42f, Vary = 0, Priority = 16, Through = true, Dull = 1400 });
        On("strike:rings", new Sound("pan", 1, 4, 50) { Pitch = 1.3f, Priority = 13 }, new Sound("chip", 1, 4, 50)); On("strike:dull", new Sound("hit_stone", 1, 4, 50) { Pitch = .6f, Priority = 13 }, new Sound("rubble", .35f, 4, 50) { After = .2f }); On("creak@roof", new Sound("load_creaks", 1, 6, 80) { Pitch = .5f, Priority = 16 }); On("trickle", new Sound("it_crumbs", .5f, 4, 30) { Priority = 11 }); On("rubble", new Sound("rubble", 1, 6, 120) { Priority = 13 });
        Night(); Walls();
        // The last page, when nobody plays any more. Dry, because the room that it is in is the room of whoever sits before the screen.
        On("shut@page", new Sound("book_shut", 1) { Close = true, Dry = true, Flat = true, Vary = 0 }); On("lamp-out@page", new Sound("lamp_out", 1) { Close = true, Dry = true, Flat = true, Vary = 0 }); On("frost@page", new Sound("frost_wind", 1) { Close = true, Dry = true, Flat = true, Vary = 0 }); On("drill-far@page", new Sound("drill_far", 1) { Close = true, Dry = true, Flat = true, Vary = 0 });
    }

    // The histories of chapter 9. Stone that hits stone is large here, so it carries far.
    private static void Walls()
    {
        On("~glide", new Sound("elder_wings", .17f) { Close = true, Dry = true, Vary = .12f }); On("~wings", new Sound("elder_wings", .3f) { Close = true, Dry = true, Vary = .1f }); On("~disturb", new Sound("disturb", .36f) { Close = true, Dry = true, Priority = 14, Vary = .02f, Flat = true }); On("~stir", new Sound("wall_stirs", .9f, 4, 40) { Priority = 12, Flat = true }); On("~wall-opens", new Sound("wall_opens", 1) { Close = true, Priority = 18 }); On("~wall-closes", new Sound("wall_closes", 1) { Close = true, Priority = 18 });
        // The player is one of them, and has no voice of a man. It is stone that is hit.
        On("~wound", new Sound("wound", .7f) { Close = true, Dry = true, Priority = 17 }, new Sound("wall_slab", .7f) { Close = true, Priority = 14, Flat = true }, new Sound("elder_hurt", .6f) { Close = true, Priority = 12, Rest = 1.2f, After = .1f, Flat = true }); On("~fallen", new Sound("wall_headless", 1) { Close = true, Priority = 16, Flat = true }, new Sound("elder_dies", .5f) { Close = true, After = .15f, Flat = true });
        On("~headless", new Sound("wall_headless", .9f, 9, 160) { Priority = 14, Flat = true }, new Sound("elder_dies", .6f, 8, 140) { After = .1f, Flat = true }); On("~impact", new Sound("wall_slab", .8f, 7, 140) { Priority = 12, Rest = .45f }); On("~call@hero", new Sound("elder_talks", .55f) { Close = true, Rest = 1.6f, Priority = 10, Flat = true }); On("~join", new Sound("elder_talks", .7f, 9, 120)); On("~caught", new Sound("grabs", .6f) { Close = true }, new Sound("elder_talks", .8f) { Close = true, After = .4f });
        On("~taken", new Sound("wall_taken", 1, 10, 200) { Priority = 15, Flat = true, Vary = .03f }); On("~freed", new Sound("elder_talks", .9f, 9, 160) { Priority = 12, Pitch = 1.06f }); On("~gone", new Sound("wall_taken", .5f, 14, 260) { Pitch = .7f, Flat = true });

        // The wars.
        On("~spawn", new Sound("wall_arrives", .7f, 30, 300) { Priority = 16, Flat = true, Through = true }); On("~curl", new Sound("wall_curls", .8f, 10, 120) { Priority = 16, Through = true, Vary = .02f }); On("~lash@spawn", new Sound("wall_lashes", 1, 12, 200) { Priority = 15 });
        On("~cut", new Sound("wall_cuts", .8f, 10, 200) { Priority = 14 }); On("~regrow", new Sound("wall_regrows", .8f, 9, 120)); On("~swallow", new Sound("wall_closes_over", 1, 14, 160) { Flat = true }); On("~tear", new Sound("wall_tears", 1, 30, 300) { Rest = 2.4f, Priority = 11, Flat = true });
        for (int n = 1; n <= 5; n++) On($"~point:{n}", new Sound($"wall_point{n}", .8f, 14, 160) { Priority = 15, Vary = 0, Flat = true, Through = true }); On("~star", new Sound("wall_star", .7f) { Close = true, Priority = 18, Flat = true, Vary = .01f });
        On("~banish@spawn", new Sound("wall_banished", .7f, 16, 400) { Priority = 16, Flat = true, Pitch = .85f }); On("~banish@winged", new Sound("wall_banished", .6f, 14, 260) { Priority = 14, Flat = true, Pitch = 1.25f }); On("~through", new Sound("wall_through", .9f, 14, 200) { Priority = 11, Flat = true });
        On("~buzz", new Sound("wall_swarm", .8f, 30, 300) { Priority = 13, Flat = true, Through = true }); On("~dive", new Sound("wall_dives", .7f, 12, 200) { Priority = 14, Flat = true }); On("~fail", new Sound("wall_slips", .8f) { Close = true, Priority = 15 }, new Sound("elder_hurt", .6f) { Close = true, After = .3f });
        On("~afraid", new Sound("wall_afraid", 1, 14, 220) { Priority = 14, Flat = true, Vary = .02f }); On("~stand", new Sound("elder_talks", .6f, 6, 70) { Pitch = .85f, Flat = true }); On("~shy", new Sound("wall_closes_over", .8f, 9, 120) { Flat = true }); On("~crawl", new Sound("wall_slips", .8f, 20, 260) { Rest = 1.6f, Pitch = .6f, Through = true }); On("~shut", new Sound("wall_shut", 1, 40, 600) { Priority = 20, Flat = true, Through = true, Dry = true, Vary = .02f }); On("~knock", new Sound("wall_knock", 1, 12, 160) { Priority = 18, Through = true, Dry = true, Vary = .03f });

        // The coming.
        On("~burn", new Sound("wall_burns", .9f) { Close = true, Rest = 1.4f, Priority = 11, Flat = true }); On("~blaze", new Sound("wall_burns", .8f) { Close = true, Rest = 1.7f, Pitch = .8f }); On("~fall-back", new Sound("elder_talks", .7f, 9, 160) { Pitch = .85f }, new Sound("wall_stroke", .5f, 9, 160) { Pitch = .5f });
        foreach (string rock in new[] { "~meteor", "~whoosh" }) On(rock, new Sound("wall_rock_passes", 1, 22, 320) { Priority = 13, Rest = .35f }); On("~shatter", new Sound("wall_shatters", 1, 90, 700) { Priority = 14, Through = true }); On("~quake", new Sound("wall_tears", 1, 40, 500) { Priority = 15, Flat = true, Through = true }, new Sound("roof_falls", .8f, 30, 400) { After = .6f, Through = true, Flat = true });
        On("~grip:matter", new Sound("wall_kneads", .8f, 5, 60) { Priority = 9 }); On("~knead", new Sound("wall_kneads", .8f, 5, 60) { Rest = .55f }); On("~shaped", new Sound("wall_shaped", .9f, 10, 120) { Flat = true, Vary = .01f }); On("~wedge", new Sound("wall_slips", .5f, 8, 120) { Rest = 1.1f, Flat = true }); On("~work", new Sound("wall_cuts", .25f, 6, 80) { Rest = .5f, Pitch = 1.35f, Flat = true });
        On("~placed", new Sound("wall_sets", 1, 14, 260) { Priority = 13, Flat = true }); On("~slip", new Sound("wall_slips", 1, 12, 200) { Priority = 13 }); On("~spring", new Sound("wall_boils", .8f, 14, 240) { Pitch = .8f }); On("~boil", new Sound("wall_boils", 1, 12, 200) { Priority = 14 }); On("~crush@stone", new Sound("wall_shut", 1) { Close = true, Dry = true, Priority = 20 });

        // The rebellion. What rises there was never stone, so it keeps its own voice, and only what it strikes is carved.
        On("~burst", new Sound("it_bursts", .6f, 6, 110) { Priority = 13 }); On("~eye", new Sound("it_eye", .3f, 5, 40)); foreach (string it in new[] { "it", "other", "shoggoth" }) On($"~swallow@{it}", new Sound("wall_closes_over", .6f, 7, 90) { Flat = true });
        On("~gate", new Sound("wall_sets", .75f, 9, 200) { Priority = 13 }, new Sound("stone_door", .45f, 7, 160)); foreach (string it in new[] { "it", "other", "shoggoth" }) On($"~lash@{it}", new Sound("it_lash", 1, 7, 90) { Priority = 15, Flat = true }, new Sound("wall_lashes", .6f, 8, 120) { Priority = 13 });
        On("~lash", new Sound("wall_lashes", 1, 10, 160) { Priority = 15 }); On("~keystone", new Sound("wall_shatters", 1, 10, 220) { Priority = 14, Flat = true }, new Sound("roof_falls", .7f, 12, 260) { After = .1f, Flat = true }); On("~raised", new Sound("wall_opens", .7f, 10, 160) { Flat = true });

        // The cold.
        On("~roar", new Sound("wall_gust", 1, 24, 300) { Priority = 13, Flat = true, Through = true, Dry = true }); On("~snuff", new Sound("wall_snuffs", .9f, 5, 60) { Priority = 10 }); On("~kindle", new Sound("wall_kindles", .9f, 5, 70) { Priority = 9 }); On("~freeze", new Sound("wall_headless", .7f) { Close = true, Pitch = .8f }, new Sound("elder_dies", .5f) { Close = true, Pitch = .8f, After = .3f });
        On("~collapse", new Sound("wall_lies", 1, 7, 70) { Priority = 10, Flat = true }); On("~wake", new Sound("elder_talks", .5f, 5, 50) { Flat = true }); On("~safe", new Sound("elder_talks", .5f, 6, 70) { Rest = 1.5f, Alone = true, Flat = true }); On("~dread", new Sound("wall_dread", 1, 14, 200) { Priority = 15, Through = true }); On("~breath", new Sound("it_breathes", .8f, 5, 50) { Pitch = .8f }); On("~shriek", new Sound("it_hurt", .9f, 8, 140) { Priority = 15, Pitch = 1.2f });
        On("~shore", new Sound("splash", .5f) { Close = true, Pitch = .7f }); foreach (string silent in new[] { "~goal", "~history", "~remember-end", "~gate@stone" }) On(silent);
    }

    // Chapter 4: the load, the table, the walls and the line. A dog that is only heard, behind the storm, belongs to the pack.
    private static void Night()
    {
        On("slide@sledge", new Sound("load_creaks", .55f, 3, 40) { Rest = 2.7f }); On("creak@tent", new Sound("load_creaks", .6f, 3, 30) { Rest = 2 }); On("creak@load", new Sound("load_shifts", 1, 4, 50) { Priority = 10, Flat = true }); On("slam@sledge", new Sound("sledge_slams", .9f, 4, 60) { Priority = 9 }); On("tumble@sledge", new Sound("sledge_tips", 1, 4, 70) { Priority = 10 });
        On("land@sledge", new Sound("sledge_slams", .9f, 4, 60) { Pitch = .85f, Priority = 9 }); On("heave@hero", new Sound("gedney_heaves", .7f) { Close = true, Rest = 1.4f, Flat = true }, new Sound("load_creaks", .5f, 3, 40)); On("knot", new Sound("knot", .8f, 3, 30) { Priority = 7 }); On("tug", new Sound("tug", .8f, 4, 40) { Priority = 8 }, new Sound("dog_growls", .5f, 4, 40) { Rest = 2.2f });
        On("growl", new Sound("dog_growls", .8f, 5, 60) { Priority = 12, Flat = true, Rest = 1.5f }); On("yelp", new Sound("dog_hurt", .8f, 6, 120) { Priority = 12, Flat = true }); On("shout"); On("star", new Sound("ignites", .9f, 20, 600) { Pitch = .8f }); On("land-flare", new Sound("ignites", .5f, 6, 90) { Pitch = 1.3f });
        On("cut@lake", new Sound("knife", 1, 3, 14) { Rest = 1.9f, Priority = 8, Vary = .07f });
        // In the dark of the tent: the arm, and behind it the wall of the tent. Lake has no time to say anything.
        On("claw@dark", new Sound("elder_lash", 1, 5, 60) { Priority = 14, Flat = true }, new Sound("winded", .7f, 5, 40) { After = .12f, Priority = 13, Pitch = .9f }, new Sound("tear", 1, 6, 60) { After = .55f, Priority = 13 }, new Sound("body_falls", .7f, 4, 40) { After = .8f });
        // The end on the table. Whoever cuts puts his steel down in four places, and the lamp follows it.
        On("tap@cutter", new Sound("steel", .6f, 2, 14) { Priority = 7 }, new Sound("handle", .7f, 2, 14) { After = .5f, Priority = 7 }, new Sound("handle", .45f, 2, 14) { After = 1.9f, Priority = 6 }); On("cut@cutter", new Sound("knife", .6f, 2, 14) { Rest = 1.7f, Priority = 8, Vary = .07f, Pitch = .92f });
        On("drip@cut", new Sound("pan", .8f, 3, 14) { Vary = .06f, Priority = 9 }); On("dark", new Sound("snuffed", 1) { Close = true, Priority = 12, Flat = true }); On("light", new Sound("match", .5f) { Close = true, Priority = 7, Pitch = .7f }); On("tap@lake", new Sound("steel", .7f, 2, 14) { Priority = 7 }); On("stir", new Sound("stir", 1, 3, 16) { Priority = 15, Flat = true, Vary = .08f }); On("seen", new Sound("flinches", 1, 2.5f, 18) { Priority = 16, Flat = true }, new Sound("gedney_gasps", .6f) { Close = true, After = .25f, Flat = true });
        On("pump", new Sound("pump", .7f) { Close = true, Priority = 7 }); On("gutter", new Sound("gutter", .8f) { Close = true, Priority = 6 });
        // Between the floes. One hears the stroke, the floe at the hull and the oar that breaks before one looks for them.
        On("oar:in", new Sound("oar_in", .85f, 4, 70) { Priority = 7 }); On("oar:out", new Sound("oar_out", 1, 4, 40) { Priority = 4 }); On("knock:oar", new Sound("oar_knocks", 1, 4, 60) { Priority = 9 }); On("snap:oar", new Sound("oar_snaps", 1, 6, 90) { Priority = 13 });
        On("bump:ice", new Sound("hull_bumps", 1, 6, 80) { Priority = 11, Rest = .3f }); On("slam:hull", new Sound("hull_slams", 1, 8, 140) { Priority = 15 }); On("shove:ice", new Sound("chip", .8f, 4, 40), new Sound("hull_creaks", .8f, 4, 40) { After = .1f });
        On("blow", new Sound("orca_breathes", 1, 9, 160) { Priority = 12 }); On("breach", new Sound("orca_bursts", 1, 14, 260) { Priority = 16, Flat = true }); On("breach:bite", new Sound("orca_bites", 1, 9, 140) { Priority = 17, Flat = true });
        On("flee:seals", new Sound("seals_flee", 1, 18, 220) { Priority = 13 }); On("snort", new Sound("seal_snorts", .8f, 4, 50)); On("wave", new Sound("wave_hits", 1, 20, 400) { Priority = 17, Flat = true }); On("deep", new Sound("deep_below", 1, 20, 200) { Priority = 14, Flat = true, Vary = 0 });
        On("catch", new Sound("grabs", .5f, 4, 40), new Sound("load_shifts", .6f, 4, 40) { After = .08f }); foreach (string where in new[] { "beach", "ice", "sledge" }) On($"drop@{where}", new Sound("hit_snow", .9f, 4, 50), new Sound("load_shifts", .6f, 4, 40) { After = .04f }); On("drop", new Sound("load_shifts", .7f, 4, 40));
        // On the snow: the whip over the dogs, a sledge that goes over, and the ice that comes behind.
        On("whip", new Sound("whip", 1, 5, 120) { Priority = 11 }); On("tangle", new Sound("dog_whines", .9f, 5, 80), new Sound("dog_barks", .8f, 6, 120) { After = .35f }); On("tip", new Sound("sledge_tips", 1, 5, 80) { Priority = 13 }); On("lift@sledge", new Sound("sledge_slams", .7f, 4, 50), new Sound("load_shifts", .7f, 4, 40) { After = .12f }); On("lift", new Sound("wipe", .6f) { Close = true }, new Sound("hit_snow", .4f) { Close = true, After = .1f }); On("runners"); On("rumble", new Sound("ice_comes", 1, 16, 220) { Priority = 12, Vary = .08f });
        On("bite", new Sound("axe_bites", 1, 3, 40) { Priority = 9 }); On("smash:ice", new Sound("hit_ice", 1, 5, 70) { Priority = 10, Pitch = .8f }, new Sound("chip", .8f, 4, 50) { After = .06f }); On("smash:lump of ice", new Sound("hit_ice", .8f, 5, 70)); On("smash:snowball", new Sound("hit_snow", .5f)); On("smash", new Sound("glass", .8f, 5, 80) { Priority = 9 });
        // What hands do, and what falls out of them.
        On("clatter:tin", new Sound("pan", .8f, 3, 50) { Vary = .1f }); On("clatter:bottle", new Sound("handle", .8f, 3, 40) { Pitch = 1.3f }); On("clatter:stone", new Sound("hit_stone", .6f, 3, 50)); On("clatter:bone", new Sound("hit_wood", .4f, 3, 40) { Pitch = 1.5f }); foreach (string soft in new[] { "snowball", "block of snow" }) On($"clatter:{soft}", new Sound("hit_snow", .5f, 3, 30)); On("clatter:petrol can", new Sound("hit_metal", .6f, 4, 60) { Pitch = .8f }); On("clatter", new Sound("hit_wood", .5f, 3, 50)); On("mark");
        On("grind", new Sound("stone_grinds", 1, 5, 80) { Priority = 8, Rest = .5f }); On("thud", new Sound("hit_stone", 1, 6, 90) { Pitch = .6f, Priority = 11 }, new Sound("rubble", .5f, 5, 70) { After = .06f }); On("squeeze", new Sound("wipe", .8f) { Close = true, Pitch = .7f }, new Sound("touch", .8f) { Close = true, After = .2f }); On("jump", new Sound("touch", .8f) { Close = true }, new Sound("swing", .3f) { Close = true, Pitch = .8f }); On("runs", new Sound("rope_runs", .7f) { Close = true });
        On("begin"); On("lamp"); On("help"); On("fizz"); On("cable"); On("done", new Sound("latch", .7f, 3, 30)); On("found", new Sound("click", .8f) { Close = true }); On("tick", new Sound("click", .6f) { Close = true, Pitch = 1.4f }); On("set", new Sound("block", .7f, 3, 30)); On("pat", new Sound("hit_snow", .35f) { Close = true, Pitch = 1.3f }); On("wrap", new Sound("take", .8f) { Close = true }); On("mitts-off", new Sound("touch", .9f) { Close = true }); On("prime", new Sound("pump", .7f) { Close = true }); On("let-go", new Sound("touch", .9f, 2, 20));
        On("read", new Sound("page", .7f) { Close = true }); On("pencil", new Sound("write", .7f) { Close = true, Dry = true }); On("whoosh", new Sound("whoosh", 1, 4, 50) { Priority = 12 }); On("meteor", new Sound("whoosh", 1, 40, 900) { Pitch = .5f, Priority = 12 }, new Sound("blast_far", .8f, 60, 2000) { After = .9f }); On("slide-leap", new Sound("swing", .6f) { Close = true, Pitch = .7f });
        // Those who climb, stare, scream and snap.
        On("climb", new Sound("elder_step", .8f, 4, 50) { Pitch = 1.2f }, new Sound("chip", .5f, 4, 40) { After = .1f }); On("falls", new Sound("elder_hurt", .9f, 7, 110) { Priority = 12 }, new Sound("elder_wings", .8f, 6, 90)); On("stare", new Sound("elder_draws", .35f, 5, 60) { Pitch = .7f, Rest = 6 }); On("gasp", new Sound("winded", .7f, 4, 50) { Priority = 12, Pitch = 1.1f }); On("scream", new Sound("man_hurt", 1, 8, 140) { Priority = 15 });
        On("anger", new Sound("penguin_fears", 1, 6, 110) { Priority = 12 }); On("snap", new Sound("oar_knocks", .5f, 3, 30) { Pitch = 1.6f }, new Sound("penguin_calls", .6f, 4, 60)); On("engulf", new Sound("it_crushes", 1) { Close = true, Priority = 20, Flat = true });
        foreach (string it in new[] { "it", "shoggoth" }) On($"catch@{it}", new Sound("it_roars", 1, 10, 160) { Priority = 18 });
        // The siege. A lamp goes out in its own tent, and one hears from which side the dark comes. One that is torn off takes its hook and its glass along.
        On("dark@lamp", new Sound("tear", .7f, 6, 90) { Priority = 13 }, new Sound("snuffed", 1, 6, 70) { After = .35f, Priority = 14, Flat = true }, new Sound("glass", .35f, 5, 60) { After = .5f }); On("tear:lamp", new Sound("steel", .8f, 5, 60) { Pitch = .7f, Priority = 13 }, new Sound("glass", .6f, 5, 80) { After = .12f, Priority = 12 }, new Sound("tear", .6f, 6, 80) { After = .05f });
        On("scratch", new Sound("write", .6f) { Close = true, Dry = true, Pitch = 1.2f, Vary = .1f }); On("names", new Sound("page", .7f) { Close = true });
        On("passes"); On("feel", new Sound("it_feels", 1) { Close = true, Dry = true, Flat = true, Vary = 0, Priority = 18 }); On("tap@book", new Sound("write", .45f) { Close = true, Dry = true, Pitch = 1.35f }); On("whiff", new Sound("swing", .7f, 3, 30) { Pitch = .8f }); On("write@page", new Sound("write", .5f) { Close = true, Dry = true });
        On("take:lamp", new Sound("handle", .9f) { Close = true, Priority = 9 }, new Sound("gutter", .6f) { Close = true, After = .15f }); On("take", new Sound("touch", .6f) { Close = true }); On("wrench", new Sound("pull", .8f) { Close = true, Priority = 12, Vary = .1f }, new Sound("touch", .7f) { Close = true, After = .06f, Pitch = .8f }); On("print");
        On("saw:snow", new Sound("saw_snow", .8f, 3, 40) { Priority = 7 }); On("block", new Sound("block", .9f, 3, 50) { Priority = 6 }); On("course", new Sound("course", .8f, 3, 50)); On("collapse:snow", new Sound("wall_falls", 1, 9, 140) { Priority = 14 }); On("flap:cloth", new Sound("tarpaulin", 1, 7, 90) { Priority = 9 }); On("cloth:cloth", new Sound("tarpaulin", .5f, 3, 30) { Pitch = .85f }, new Sound("block", .6f, 3, 30) { After = .5f });
        On("crawl", new Sound("wipe", .7f) { Close = true, Rest = .5f }, new Sound("touch", .6f) { Close = true, Rest = .7f }); On("mantle", new Sound("grip", .7f) { Close = true }, new Sound("breath_hard", .7f) { Close = true, After = .2f }); On("jink", new Sound("elder_wings", .7f, 5, 60) { Pitch = 1.2f }, new Sound("elder_step", .8f, 4, 50) { After = .2f });
        On("gust@pass"); On("sings"); On("squeezes"); On("squeezed", new Sound("squeeze_out", 1) { Close = true, Priority = 14 }, new Sound("elder_draws", .9f) { Close = true, Priority = 12, After = 1.1f }); On("pipe"); On("chug"); On("creak", new Sound("load_creaks", .8f, 5, 70)); On("heave", new Sound("pull", .8f, 3, 30)); On("bores"); On("scrape"); On("drawing", new Sound("drawing", .9f) { Close = true, Dry = true, Flat = true, Vary = 0, Priority = 12 });
        // Between the pressure ridges the wind comes out of one lane, and one hears which.
        On("gust@ridge", new Sound("gust", .75f, 7, 70) { Rest = 4.5f, Vary = .2f, Pitch = 1.1f });
        On("gust", new Sound("gust", .8f) { Close = true, Priority = 10, Vary = .14f });
        On("rope@hero", new Sound("rope", .5f, 3, 30) { Rest = 1.5f }); On("torn", new Sound("rope_burns", 1) { Close = true, Priority = 14 }); On("release", new Sound("touch", .7f) { Close = true }); On("grip", new Sound("grip", .9f) { Close = true, Priority = 10 }); 
        // First only the rope moves: a pull that runs along it from the dark into the hand. After that, one hears how far away the other hands are.
        On("thrum", new Sound("thrum", 1, 7, 90) { From = 1, Rest = 1, Priority = 17, Through = true, Vary = .02f }, new Sound("rope_runs", .7f, 6, 60) { Until = 1, Ahead = 11, Priority = 16 }, new Sound("rope_runs", .8f, 5, 60) { Until = 1, Ahead = 6, After = .22f, Priority = 16 }, new Sound("rope_runs", .9f, 4, 60) { Until = 1, Ahead = 2.5f, After = .4f, Priority = 16 }, new Sound("grip", .9f) { Until = 1, Close = true, After = .55f, Priority = 17, Pitch = .8f }, new Sound("thrum", .9f) { Until = 1, Close = true, After = .57f, Priority = 17 });
       
        On("bark@pack", new Sound("pack_barks", 1, 26, 200) { Through = true, Vary = .03f }); On("howl@pack", new Sound("dogs_howl", .6f, 24, 300) { Through = true, Rest = 11, Alone = true }); On("yelp@pack", new Sound("pack_ends", 1, 26, 200) { Through = true, Priority = 13, Vary = .02f }); On("hush@pack"); On("silence"); On("first", new Sound("first_step", .6f, 5, 90) { Through = true, Priority = 16, Flat = true });
    }
    /// <summary>What a blow meets.</summary>
    public static string Under(string stuff) => stuff switch { "snow" or "packed" => "snow", "ice" => "ice", "wood" => "wood", "metal" => "metal", "cloth" => "cloth", "water" => "water", "slime" => "slime", _ => "stone" };
}
