namespace MantisProject.Sounds;

/// <summary>One recording that a cue plays. A blow is several of them: what the edge does, the weight behind it, what is wet, and what falls afterwards.</summary>
/// <param name="Family">A family of recordings in Art/sound/ogg.</param>
/// <param name="Volume">From 0 to 1, before the strength of the cue.</param>
/// <param name="Near">Up to how many metres it is as loud as it can be.</param>
/// <param name="Far">Where it can no longer be heard.</param>
internal sealed record Layer(string Family, float Volume = 1, float Near = 3, float Far = 50)
{
    /// <summary>How far the pitch wanders from take to take.</summary>
    public float Vary { get; init; } = .06f;
    public float Pitch { get; init; } = 1;
    /// <summary>What is left of its brightness far away, in hertz.</summary>
    public float Dull { get; init; } = 3000;
    /// <summary>Seconds that it begins later.</summary>
    public float After { get; init; }
    /// <summary>Seconds in which it is not heard again.</summary>
    public float Rest { get; init; }
    public int Priority { get; init; }
    /// <summary>In the head or the hands of the player, wherever the cue comes from.</summary>
    public bool Close { get; init; }
    /// <summary>It leaves no echo.</summary>
    public bool Dry { get; init; }
    /// <summary>Only for cues at least, or at most, this strong. A scratch and a blow to the bone are not the same recording at two volumes.</summary>
    public float Least { get; init; }
    public float Most { get; init; } = 99;
    /// <summary>Only from this distance on, and only up to the other.</summary>
    public float From { get; init; }
    public float Until { get; init; } = 9999;
    /// <summary>How much of the bed around it goes silent for a moment, so that it stands alone.</summary>
    public float Hush { get; init; }
}

/// <summary>Which recordings belong to which cue. A cue without a line here plays the family of its own name.</summary>
internal static class Layers
{
    private static readonly Dictionary<string, Layer[]> Of = new(StringComparer.Ordinal);
    public static Layer[] For(string cue) { lock (Of) return Of.TryGetValue(cue, out var all) ? all : Of[cue] = [new(cue)]; }
    private static void On(string cue, params Layer[] all) => Of[cue] = all;

    static Layers()
    {
        // ---- The litter
        On("wood", new Layer("bar_knock", .8f, 1.6f, 30), new Layer("bar_give", .7f, 1.2f, 20) { After = .05f }, new Layer("bar_hand", .45f, 1, 12) { After = .16f });
        On("bar-grip", new Layer("bar_give", .55f, 1.2f, 20), new Layer("bar_hand", .4f, 1, 12));
        On("bar-break", new Layer("bar_snap", 1, 2, 60) { Priority = 4, Hush = .9f }, new Layer("splinters", .5f, 1.5f, 20) { After = .1f });
        On("litter-jerk", new Layer("litter_jerk", 1, 3, 70) { Priority = 4 }, new Layer("sub", .8f, 3, 40) { Priority = 4, Dry = true });
        On("litter", new Layer("litter_burst", 1, 4, 120) { Priority = 5, Vary = .03f, Hush = 1 }, new Layer("sub", 1, 4, 60) { Priority = 5, Dry = true }, new Layer("splinters", .7f, 2, 40) { After = .22f, Priority = 2 }, new Layer("litter_rain", .6f, 2, 40) { After = .45f, Priority = 2 });

        // ---- The beast: a chest as large as a barrel
        On("breath", new Layer("ape_breath", .9f, 1.3f, 26) { Priority = 3 });
        On("sniff", new Layer("ape_sniff", .8f, 1.4f, 22) { Priority = 3 });
        On("roar", new Layer("ape_roar", 1, 6, 170) { Priority = 4, Hush = .6f });
        On("scream", new Layer("ape_scream", 1, 7, 190) { Priority = 5, Hush = .8f });
        On("pain", new Layer("ape_pain", .95f, 5, 90) { Priority = 3 });
        On("grunt", new Layer("ape_grunt", .9f, 4, 70) { Priority = 3 });
        On("laugh", new Layer("ape_laugh", .95f, 6, 150) { Priority = 3 });
        On("whimper", new Layer("ape_whimper", .8f, 4, 60) { Priority = 3 });
        On("tread", new Layer("ape_step", .8f, 2.6f, 45), new Layer("leaves", .4f, 1.8f, 26) { After = .02f });
        On("slam", new Layer("slam_hit", 1, 5, 120) { Priority = 4, Hush = .5f }, new Layer("sub", .85f, 4, 50) { Priority = 4, Dry = true }, new Layer("slam_dirt", .6f, 3, 40) { After = .1f });
        On("leap", new Layer("ape_grunt", .8f, 4, 70), new Layer("slam_dirt", .5f, 2, 30));
        On("fall", new Layer("ape_fall", 1, 4, 80) { Priority = 3 }, new Layer("sub", .6f, 3, 40) { Dry = true }, new Layer("leaves", .8f, 2, 30) { After = .06f });
        On("swing", new Layer("arm_swing", .8f, 2.2f, 26) { Priority = 2 });
        On("bite", new Layer("cut_wet", .8f, 2, 20), new Layer("ape_grunt", .8f, 3, 50));

        // ---- Steel. A cut that lands is heard in the arms first: the edge, the weight that stops it, then what is wet, then what falls.
        On("flesh", new Layer("cut_edge", .9f, 3, 40) { Priority = 5 }, new Layer("cut_weight", 1, 3.5f, 50) { Priority = 5, Dry = true, Hush = .45f }, new Layer("cut_bone", .7f, 2.5f, 30) { Priority = 4, Least = .95f, After = .012f }, new Layer("cut_wet", .75f, 2, 24) { After = .05f, Priority = 3 }, new Layer("spill", .4f, 1.5f, 14) { After = .3f, Least = .8f });
        On("stab", new Layer("stab_in", 1, 2, 30) { Priority = 5 }, new Layer("cut_weight", .8f, 3, 40) { Priority = 5, Dry = true, Hush = 1 }, new Layer("stab_grip", .6f, 1.5f, 16) { After = .2f });
        On("whoosh", new Layer("blade_swing", .6f) { Close = true });
        On("whoosh-big", new Layer("blade_swing", .85f) { Close = true, Pitch = .8f }, new Layer("arm_swing", .35f) { Close = true });
        On("parry", new Layer("steel_parry", 1, 3, 90) { Priority = 5, Hush = .7f }, new Layer("cut_weight", .55f, 3, 40) { Dry = true, Priority = 4 });
        On("block", new Layer("steel_block", .9f, 3, 60) { Priority = 4 }, new Layer("cut_weight", .7f, 3, 40) { Dry = true, Priority = 4 });
        On("break", new Layer("steel_block", 1, 3, 60) { Priority = 4, Pitch = .8f }, new Layer("sub", .7f, 3, 40) { Dry = true });
        On("ready", new Layer("steel_ready", .4f) { Close = true });
        On("steel", new Layer("steel_sheathe", .7f) { Close = true });
        On("click", new Layer("steel_click", .6f) { Close = true });

        // ---- The hunter
        On("foot", new Layer("foot_leaves", .55f) { Close = true, Vary = .1f });
        On("step", new Layer("foot_leaves", .8f) { Close = true, Pitch = .85f }, new Layer("cloth", .6f) { Close = true });
        On("brush", new Layer("cloth", .6f) { Close = true });
        On("hurt", new Layer("hurt", .9f) { Close = true, Priority = 4 }, new Layer("sub", .6f, 3, 30) { Dry = true, Close = true });
        On("seized", new Layer("cut_weight", .8f, 3, 30) { Dry = true }, new Layer("cloth", 1) { Close = true }, new Layer("ape_grunt", 1, 3, 50));

        // ---- The dog
        On("bark", new Layer("bark", .9f, 5, 120) { Priority = 2, Dull = 1800 });
        On("growl", new Layer("growl", .7f, 3, 40) { Priority = 2 }); On("snarl", new Layer("snarl", .8f, 3, 40) { Priority = 2 });
        On("whine", new Layer("whine", .7f, 3, 40)); On("yelp", new Layer("yelp", .8f, 3, 40) { Priority = 2 }); On("pant", new Layer("pant", .6f, 1.5f, 14));
        On("whistle", new Layer("whistle", .6f) { Close = true }); On("bell", new Layer("bell", .9f, 5, 90) { Priority = 2 });
        On("stone", new Layer("stone", .9f, 3, 60)); On("paper", new Layer("paper", .6f) { Close = true });
    }
}
