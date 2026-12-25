namespace MantisProject;

/// <summary>
/// Which recordings a chapter needs. Those that lie in a group are only in memory while a chapter that names it is played, and all others always. Art/sound/forge.cs
/// writes the groups into the recipe from this table, so there is only one list. A theme that still fades when the next chapter begins belongs to both. Something that is heard elsewhere after all is fetched when it is first asked for.
/// </summary>
internal static class Shelves
{
    /// <summary>The name of the group, the beginnings of its recordings, and the chapters.</summary>
    public static readonly (string Name, string[] Begins, int[] Chapters)[] All =
    [
        .. Enumerable.Range(1, 14).Select(n => ($"heard-c{n:00}", new[] { $"say_c{n:00}." }, new[] { n })),
        ("heard-awe", ["music_awe"], [1, 2, 3, 5, 6, 7, 9]), ("heard-danger", ["music_danger"], [1, 2, 3, 5, 7, 8, 9, 14]), ("heard-departure", ["music_departure"], [1, 14]),
        ("heard-wrong", ["music_wrong"], [2, 3, 4, 6, 10, 11, 13]), ("heard-wonder", ["music_wonder"], [3, 8, 9, 10, 11]), ("heard-dread", ["music_dread"], [4, 6, 8, 9, 10, 12, 13, 14]),
        ("heard-fight", ["music_fight"], [4, 6, 8, 10, 11, 12, 13, 14]), ("heard-grief", ["music_grief"], [6, 7, 9, 10, 11, 13, 14]), ("heard-city", ["music_city"], [7, 8, 10, 11, 14]),
        ("heard-elder", ["music_elder"], [9, 11]), ("heard-shoggoth", ["music_shoggoth"], [9, 11, 12, 13]),
        ("heard-boats", ["oar_", "oars", "ship_horn", "inland_horn"], [1]), ("heard-orcas", ["orca_"], [1]), ("heard-histories", ["wall_"], [9]), ("heard-ways", ["wall_falls", "it_crumbs"], [2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14]),
        ("heard-old", ["elder_", "top_", "piping", "shed_", "squeeze"], [4, 6, 8, 9, 10, 11, 12, 13, 14]), ("heard-it", ["it_", "piping_it"], [9, 10, 11, 12, 13, 14]),
        ("heard-deep", ["bed_deep", "bed_cave", "bed_chimney", "stone_", "roof_falls"], [2, 3, 4, 8, 9, 10, 11, 12, 13, 14]),
        // What chapter 1 needs on the ship lies in no group or in the first of these. Everything that is heard for the first time after it is on the last shelf.
        ("heard-ship", ["berg_falls", "blast_far", "deep_below", "hull_", "seals_flee", "wave_hits"], [1]),
        // Chapter 1 is what everybody waits for, so what it needs only on the ice or on shore lies apart from the rest. It loads while the title stands.
        ("heard-shore", [.. ((string[])["song", "seals", "orcas", "overboard", "bite", "saved", "gone", "deep", "calving", "home", "landing", "shelf", "juno", "sunk", "load", "barrier", "gully", "edge", "top", "mast"]).Select(l => "say_c01." + l)], [1]),
        ("heard-gale", ["bed_whistle", "bed_wind_gale"], [1, 2, 3, 4, 5, 6, 7, 8, 11, 14]),
        ("heard-ashore", ["breath_hard", "breath_runs", "crack", "dog_barks", "dog_whines", "drip", "gedney_heaves", "grabs", "heart", "hit_flesh", "hit_ice", "hit_water", "ice_comes", "ice_far", "land_gravel", "land_snow", "land_water", "load_creaks", "load_shifts", "man_hurt", "pull", "rope", "rubble", "say_call", "splash", "step_gravel", "step_snow", "step_water", "tear", "whip", "wipe", "wound"], [.. Enumerable.Range(1, 14)]),
        ("heard-drill", ["axe_bites", "bore", "chug", "drill", "sledge_"], [2]),
        ("heard-dogs", ["breath_ends", "course", "dogs", "drawing", "first_step", "flinches", "gedney_gasps", "gutter", "hit_cloth", "knot", "lamp", "pack_", "rope_runs", "saw_snow", "stir", "stove", "thrum", "tug"], [4]),
        ("heard-tents", ["bed_tent", "canvas", "flap", "dog_growls", "handle", "knife", "snuffed", "steel", "tarpaulin"], [4, 6, 11, 14]),
        ("heard-engines", ["engine_", "rock_back", "shudders", "wing_wind", "wire", "pump", "gust_frame", "wind_calls"], [2, 3, 4, 5, 7, 14]),
        // The flare that says good-bye to the ship in chapter 1 is the only shot there.
        ("heard-knocks", ["oar_knocks"], [1, 2]),
        ("heard-hands", ["grip", "touch", "chip"], [.. Enumerable.Range(1, 14)]), ("heard-storm", ["bed_wind_storm"], [.. Enumerable.Range(1, 14)]),
        ("heard-flares", ["shot_flare", "flare_burns", "ignites", "bolt", "drum"], [1, 4, 6, 8, 10, 11, 12, 13, 14]),
        ("heard-arms", ["blast", "shot_", "tail_", "draw", "load_revolver", "load_rifle", "empty_", "lamp_out", "body_falls", "fizz", "drill_far"], [4, 6, 8, 10, 11, 12, 13, 14]),
        ("heard-below", ["pipes", "cave_pipes", "step_polished", "land_polished", "step_slime", "land_slime", "torch_rolls", "disturb", "penguin_fears"], [7, 8, 9, 10, 11, 12, 13, 14]),
        ("heard-inland", ["bed_walls", "block", "book_shut", "camera", "charge", "click", "collapse", "crash", "dog_draws", "dog_hurt", "frost_wind", "gedney_hurt", "glass", "guard", "gust", "hit_metal", "hit_snow", "hit_stone", "hit_wood", "land_ice", "land_metal", "land_packed", "land_rock", "latch", "match", "page", "pan", "ricochet", "rope_burns", "scrape_metal", "snow_falls", "spade_in", "spade_out", "static", "step_ice", "step_metal", "step_packed", "step_rock", "tin_rolls", "whizz", "winded", "say_bark"], [2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14]),
    ];
    // What is not asked for in the first minute of these chapters. It loads while one plays and is there long before it is needed. Whoever goes on in the middle of a chapter waits for it.
    private static readonly (string Name, int[] Chapters)[] Late =
    [
        ("heard-orcas", [1]), ("heard-ship", [1]), ("heard-shore", [1]), ("heard-gale", [1]), ("heard-ashore", [1]), ("heard-awe", [1]), ("heard-danger", [1, 2, 5, 7, 9, 14]), ("heard-departure", [14]), ("heard-dread", [4, 6, 9, 14]), ("heard-fight", [4, 6, 8, 10, 12, 14]), ("heard-city", [7, 10, 11]),
        ("heard-grief", [9, 10, 11, 13, 14]), ("heard-shoggoth", [9, 11, 12]), ("heard-wonder", [3, 8, 11]), ("heard-wrong", [2, 3, 4, 6, 10, 11]),
    ];

    /// <summary>The groups that a chapter needs before it begins.</summary>
    public static IEnumerable<string> For(int chapter) => All.Where(s => s.Chapters.Contains(chapter)).Select(s => s.Name).Except(Later(chapter));
    /// <summary>What a chapter needs only after its first minute. It loads while one plays.</summary>
    public static IEnumerable<string> Later(int chapter) => Late.Where(s => s.Chapters.Contains(chapter)).Select(s => s.Name);
    /// <summary>The group in which a recording lies, or null when it is always there.</summary>
    public static string? Of(string family) => All.SelectMany(s => s.Begins.Select(b => (s.Name, Begin: b))).Where(b => family.StartsWith(b.Begin, StringComparison.Ordinal)).OrderByDescending(b => b.Begin.Length).Select(b => b.Name).FirstOrDefault();
}
