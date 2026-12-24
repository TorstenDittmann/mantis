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
    public int Priority { get; init; }
    /// <summary>It is at the ear, such as the player's own hands.</summary>
    public bool Close { get; init; }
    /// <summary>It leaves no echo, because it is inside the head.</summary>
    public bool Dry { get; init; }
    /// <summary>No wall takes anything from it.</summary>
    public bool Through { get; init; }
    /// <summary>The strength of the cue does not change it.</summary>
    public bool Flat { get; init; }
}

/// <summary>
/// Which recordings belong to which cue. The most exact entry counts: "shot:revolver" before "shot". Whoever builds a new thing says a new cue and adds
/// a line here, or asks Sound for one.
/// </summary>
internal static class Sounds
{
    private static readonly Dictionary<string, Sound[]> Of = new(StringComparer.Ordinal);
    private static readonly Sound[] None = [];
    public static Sound[] For(in Cue cue) => cue.What != null && Of.TryGetValue($"{cue.Name}:{cue.What}", out var exact) ? exact : Of.GetValueOrDefault(cue.Name, None);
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
    }
}
