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
        ("heard-wrong", ["music_wrong"], [2, 3, 4, 6, 10, 11, 13]), ("heard-wonder", ["music_wonder"], [3, 8, 9, 10, 11]), ("heard-dread", ["music_dread"], [4, 6, 8, 9, 10, 12, 13]),
        ("heard-fight", ["music_fight"], [4, 6, 8, 10, 11, 12, 13, 14]), ("heard-grief", ["music_grief"], [6, 7, 9, 10, 11, 13, 14]), ("heard-city", ["music_city"], [7, 8, 10, 11, 14]),
        ("heard-elder", ["music_elder"], [9, 11]), ("heard-shoggoth", ["music_shoggoth"], [9, 11, 12, 13]),
        ("heard-boats", ["oar_", "oars", "orca_", "ship_horn", "inland_horn"], [1]), ("heard-histories", ["wall_"], [9]), ("heard-ways", ["wall_falls", "it_crumbs"], [2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14]),
        ("heard-old", ["elder_", "top_", "piping", "shed_", "squeeze"], [4, 6, 8, 9, 10, 11, 12, 13, 14]), ("heard-it", ["it_", "piping_it"], [9, 10, 11, 12, 13, 14]),
        ("heard-deep", ["bed_deep", "bed_cave", "bed_chimney", "stone_", "roof_falls"], [2, 3, 4, 8, 9, 10, 11, 12, 13, 14]),
    ];

    /// <summary>The groups of a chapter.</summary>
    public static IEnumerable<string> For(int chapter) => All.Where(s => s.Chapters.Contains(chapter)).Select(s => s.Name);
    /// <summary>The group in which a recording lies, or null when it is always there.</summary>
    public static string? Of(string family) => All.SelectMany(s => s.Begins.Select(b => (s.Name, Begin: b))).Where(b => family.StartsWith(b.Begin, StringComparison.Ordinal)).OrderByDescending(b => b.Begin.Length).Select(b => b.Name).FirstOrDefault();
}
