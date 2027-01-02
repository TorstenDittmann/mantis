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
    /// <summary>For something close that others do as well: from three metres on it is heard where it happens. A deer does not step in one's own sandals.</summary>
    public bool Others { get; init; }
    /// <summary>Nothing stands in its way. For a warning that one has to hear.</summary>
    public bool Clear { get; init; }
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
    /// <summary>It comes out of the throat of the foe, which has only one: whatever is weaker waits until it is done.</summary>
    public bool Throat { get; init; }
    /// <summary>How much of that voice it cuts off for a moment. A blow that lands is heard through the loudest roar.</summary>
    public float Parts { get; init; }
    /// <summary>Seconds in which nothing else is heard at all: no wind, no insects, no voice. Only what has this number itself.</summary>
    public float Alone { get; init; }
    /// <summary>Somebody plays it. It is nowhere, and never out of tune.</summary>
    public bool Tune { get; init; }
    /// <summary>It ends such a silence.</summary>
    public bool Wakes { get; init; }
}

/// <summary>Which recordings belong to which cue. A cue without a line here plays the family of its own name.</summary>
internal static class Layers
{
    private static readonly Dictionary<string, Layer[]> Of = new(StringComparer.Ordinal);
    public static Layer[] For(string cue) { lock (Of) return Of.TryGetValue(cue, out var all) ? all : Of[cue] = [cue.StartsWith("say_x", StringComparison.Ordinal) ? Talk(cue) : new(cue)]; }
    /// <summary>What people say to each other and not to you. One hears that they talk long before one understands it.</summary>
    private static Layer Talk(string cue) => new(cue, 1, 10.5f, 48) { Dull = 2600, Priority = 3, Clear = true };
    private static void On(string cue, params Layer[] all) => Of[cue] = all;

    static Layers()
    {
        // ---- The litter
        On("bar-knock", new Layer("bar_knock", .8f, 1.6f, 30), new Layer("bar_give", .7f, 1.2f, 20) { After = .05f }, new Layer("bar_hand", .45f, 1, 12) { After = .16f });
        On("bar-behind", new Layer("bar_give", 1, 4, 40) { Clear = true, Priority = 5, Hush = .5f }, new Layer("bar_hand", .8f, 4, 40) { After = .22f, Clear = true, Priority = 5 }); On("bar-grip", new Layer("bar_give", .55f, 1.2f, 20), new Layer("bar_hand", .4f, 1, 12));
        On("bar-break", new Layer("bar_snap", 1, 2, 60) { Priority = 4, Hush = .9f }, new Layer("splinters", .5f, 1.5f, 20) { After = .1f });
        On("litter-jerk", new Layer("litter_jerk", 1, 3, 70) { Priority = 4 }, new Layer("sub", .4f, 3, 40) { Priority = 4, Dry = true });
        On("litter", new Layer("litter_burst", 1, 4, 120) { Priority = 5, Vary = .03f, Hush = 1, Parts = .8f }, new Layer("sub", 1, 4, 60) { Priority = 5, Dry = true }, new Layer("splinters", .7f, 2, 40) { After = .22f, Priority = 2 }, new Layer("litter_rain", .6f, 2, 40) { After = .45f, Priority = 2 });

        // ---- The beast: a chest as large as a barrel
        On("breath", new Layer("ape_breath", .9f, 1.3f, 26) { Throat = true, Priority = 3 });
        // And a person, who has only the lungs of a person.
        On("sigh", new Layer("breath_let", .85f, 1.3f, 14) { Priority = 3, Vary = .06f });
        // The dog has the same word for it, and a much smaller nose.
        On("dog-sneeze", new Layer("dog_sneeze", 1, 3.2f, 40) { Vary = .05f }); On("dog-rolls", new Layer("dog_rolls", 1, 3.2f, 34) { Vary = .04f, Dull = 3600 });
        On("sniff", new Layer("ape_sniff", .8f, 1.4f, 22) { Priority = 3, Least = 1 }, new Layer("sniff", .5f, 1.2f, 12) { Most = .99f });
        On("dodge", new Layer("ape_grunt", .6f, 3, 50) { Throat = true }, new Layer("leaves", .8f, 2, 30));
        On("roar", new Layer("ape_roar", .92f, 6, 170) { Rest = 9, Throat = true, Priority = 4, Hush = .6f });
        On("scream", new Layer("ape_scream", 1, 7, 190) { Wakes = true, Throat = true, Priority = 5, Hush = .8f });
        On("pain", new Layer("ape_pain", .95f, 5, 90) { Throat = true, Priority = 3 });
        On("grunt", new Layer("ape_grunt", .75f, 4, 70) { Throat = true, Priority = 3 });
        // Behind a ridge there is no throat in it any more, only something large. Which of the three it is one cannot tell from here.
        On("ape-before", new Layer("ape_roar", 1, 80, 460) { Dull = 1500, Pitch = .84f, Priority = 5, Clear = true, Hush = .6f }, new Layer("ape_roar", .5f, 80, 460) { Dull = 900, Pitch = .80f, After = .42f, Priority = 4, Clear = true });
        On("quarry-breaks", new Layer("trunk", 1, 60, 340) { Dull = 2200, Pitch = .74f, Priority = 4, Clear = true }, new Layer("splinters", .9f, 50, 300) { Dull = 2400, Pitch = .8f, After = .3f, Clear = true }, new Layer("ape_fall", .7f, 50, 300) { Dull = 1000, After = .7f, Clear = true });
        On("quarry-tread", new Layer("ape_step", 1, 44, 300) { Dull = 1100, Pitch = .86f, Vary = .06f, Priority = 4, Clear = true });
        On("laugh", new Layer("ape_laugh", 1, 40, 320) { From = 25, Dull = 1900, Hush = .5f }, new Layer("ape_laugh", .95f, 6, 60) { Until = 24.99f, Throat = true, Priority = 3 });
        On("whimper", new Layer("ape_whimper", .8f, 4, 60) { Throat = true, Priority = 3 });
        On("tread", new Layer("ape_step", .8f, 2.6f, 45), new Layer("leaves", .4f, 1.8f, 26) { After = .02f });
        On("slam", new Layer("slam_hit", 1, 5, 120) { Priority = 4, Hush = .5f, Parts = .6f }, new Layer("sub", .85f, 4, 50) { Priority = 4, Dry = true }, new Layer("slam_dirt", .6f, 3, 40) { After = .1f });
        On("leap", new Layer("ape_grunt", .8f, 4, 70) { Throat = true }, new Layer("slam_dirt", .5f, 2, 30));
        On("fall", new Layer("ape_fall", 1, 4, 80) { Priority = 3 }, new Layer("sub", .6f, 3, 40) { Dry = true }, new Layer("leaves", .8f, 2, 30) { After = .06f });
        On("swing", new Layer("arm_swing", 1, 3.5f, 32) { Priority = 4, Hush = .25f });
        On("bite", new Layer("cut_wet", .8f, 2, 20), new Layer("ape_grunt", .8f, 3, 50) { Throat = true });

        // ---- Steel. A cut that lands is heard in the arms first: the edge, the weight that stops it, then what is wet, then what falls.
        On("flesh", new Layer("cut_edge", .9f, 3, 40) { Priority = 5, Parts = .8f }, new Layer("cut_weight", 1, 3.5f, 50) { Priority = 5, Dry = true, Close = true, Hush = .7f }, new Layer("cut_bone", .7f, 2.5f, 30) { Priority = 4, Least = .95f, After = .012f }, new Layer("cut_wet", .75f, 2, 24) { After = .05f, Priority = 3 }, new Layer("spill", .4f, 1.5f, 14) { After = .3f, Least = .8f });
        // The hunter's own cuts. A light one is edge and a short stop. A heavy one is the same with a whole body behind it: lower, longer, and the ground hears it too.
        On("met-flesh", new Layer("cut_edge", .62f, 3, 40) { Priority = 5, Parts = .6f }, new Layer("cut_weight", .42f, 3.5f, 50) { Priority = 5, Dry = true, Close = true, Hush = .4f }, new Layer("cut_wet", .55f, 2, 24) { After = .05f, Priority = 3 });
        On("heavy-flesh", new Layer("cut_edge", .8f, 3, 40) { Priority = 5, Parts = .9f, Pitch = .84f }, new Layer("cut_weight", 1, 3.5f, 50) { Priority = 5, Dry = true, Close = true, Hush = .8f, Pitch = .84f }, new Layer("cut_bone", 1, 2.5f, 30) { Priority = 4, After = .012f, Pitch = .85f }, new Layer("sub", .36f) { Close = true, Dry = true, Priority = 4 }, new Layer("cut_wet", 1, 2, 24) { After = .06f, Priority = 3, Pitch = .8f }, new Layer("spill", .5f, 1.5f, 14) { After = .34f });
        foreach (string what in (string[])["straw", "wood", "ice", "water", "shell", "cloth", "paper", "feather", "plate", "bone", "hair"])
        {
            string family = what switch { "bone" => "cut_bone", "hair" => "hair_cut", _ => "met_" + what };
            On("met-" + what, new Layer(family, .95f, 3, 40) { Priority = 5, Vary = .05f, Parts = .6f }, new Layer("cut_weight", .28f) { Priority = 4, Dry = true, Close = true, Hush = .3f });
            On("heavy-" + what, new Layer(family, 1, 3, 50) { Priority = 5, Vary = .04f, Parts = .9f, Pitch = .72f }, new Layer(family, 1, 3, 50) { Priority = 5, After = .012f, Pitch = .9f }, new Layer(family, .6f, 3, 40) { Priority = 4, After = .09f, Pitch = .62f }, new Layer("cut_weight", .84f) { Priority = 5, Dry = true, Close = true, Hush = .8f, Pitch = .84f }, new Layer("sub", .34f) { Close = true, Dry = true, Priority = 4 });
        }
                // The one after which it is over. For a second there is nothing at all, then the wind, then what lives.
        On("last-blow", new Layer("cut_weight", 1) { Priority = 6, Dry = true, Close = true, Hush = 1, Alone = 1.35f, Pitch = .62f }, new Layer("sub", 1) { Priority = 6, Dry = true, Close = true, Alone = 1.35f, Pitch = .85f }, new Layer("slam_hit", .8f) { Priority = 6, Dry = true, Close = true, Alone = 1.35f, Pitch = .8f }, new Layer("heart", .5f) { Close = true, Dry = true, Priority = 5, After = .75f, Alone = .1f });
        // The mane alone: the edge hisses through and nothing stops it. And the bone right under the skin: it stops at once, dry and high, and the arms feel it.
        On("hair", new Layer("hair_cut", 1, 2.2f, 26) { Priority = 5, Vary = .05f }, new Layer("hair_cut", 1, 2.2f, 26) { Priority = 5, Vary = .05f, Pitch = .86f, After = .014f });
        On("stem", new Layer("stem_cut", 1, 2.6f, 40) { Priority = 5, Vary = .04f }, new Layer("stem_cut", 1, 2.6f, 40) { Priority = 4, Vary = .04f, Pitch = .9f }, new Layer("leaves", .8f, 2, 26) { After = .22f }, new Layer("stem_falls", .8f, 2.6f, 36) { After = .45f, Vary = .05f }, new Layer("leaves", .6f, 2, 26) { After = .95f, Pitch = .9f });
        On("bone", new Layer("cut_bone", 1.15f, 3.5f, 45) { Priority = 5, Close = true, Parts = .85f }, new Layer("cut_edge", .6f, 2.5f, 30) { Priority = 4, Pitch = 1.1f }, new Layer("cut_weight", .8f, 3, 40) { Priority = 4, Dry = true, Close = true, Pitch = 1.25f, Hush = .8f }, new Layer("cut_wet", .3f, 1.6f, 18) { After = .07f, Priority = 3 });
        // The last blow of a hunt: the weight of it, one beat of one's own heart, and else nothing for a second.
        On("stab", new Layer("stab_in", 1, 2, 30) { Priority = 5, Close = true, Alone = .85f }, new Layer("stab_weight", 1, 3, 40) { Priority = 5, Close = true, Alone = .85f }, new Layer("heart", .5f) { After = .36f, Close = true, Alone = .1f });
        // ---- Behind a door in the town, where one stands and does not go in.
        On("door", new Layer("door", .8f, 2, 30));
        On("knock", new Layer("bar_knock", .7f, 2, 40), new Layer("bar_knock", .55f, 2, 40) { After = .34f }, new Layer("bar_knock", .75f, 2, 40) { After = .72f });
        On("cloth", new Layer("cloth", .7f, 1.5f, 10));
        On("old-laugh", new Layer("old_laugh", .8f, 2, 18) { Dull = 1200, Vary = .02f, Hush = .5f });
        On("drawer", new Layer("drawer", .55f, 1.6f, 14) { Dull = 1400 });
        On("page", new Layer("page", .8f, 1.5f, 12) { Dull = 3500, Least = .95f }, new Layer("page", .8f, 1.5f, 12) { Dull = 3500, Pitch = .86f, Least = .85f, Most = .949f }, new Layer("page", .8f, 1.5f, 12) { Dull = 3500, Pitch = .72f, Most = .849f });
        On("whoosh", new Layer("blade_swing", .34f, 3, 30) { Close = true, Others = true, Parts = .85f });
        On("whoosh-big", new Layer("blade_swing", 1) { Close = true, Pitch = .8f, Priority = 4, Hush = .3f }, new Layer("arm_swing", .35f) { Close = true });
        On("parry", new Layer("steel_parry", 1, 3, 90) { Priority = 5, Hush = .7f, Parts = .85f }, new Layer("cut_weight", .55f, 3, 40) { Dry = true, Priority = 4 });
        On("block", new Layer("steel_block", .9f, 3, 60) { Priority = 4 }, new Layer("cut_weight", .7f, 3, 40) { Dry = true, Priority = 4 });
        On("saddle-gathers", new Layer("harp_wind", 1, 9, 90) { Vary = .04f, Pitch = .74f, Priority = 4, Clear = true }); On("saddle-gust", new Layer("her_wind", 1, 6, 70) { Vary = .05f, Pitch = .70f, Priority = 5, Clear = true }, new Layer("sub", .7f, 3, 40) { Dry = true }); On("saddle-board", new Layer("bast_creak", 1, 5, 60) { Pitch = .7f }); On("saddle-sinks", new Layer("roof_slides", .8f, 5, 60) { Pitch = .85f }, new Layer("snow_gives", .7f, 4, 60) { After = .5f });
        // The half second before a blow. Given: a string that is touched, from there. Otherwise a heart that misses a beat.
        On("half-heard", new Layer("still_fingers", 1, 4, 30) { Priority = 6, Vary = 0, Clear = true, Hush = .5f }, new Layer("harp_c", .55f, 4, 30) { Priority = 5, Vary = 0, Pitch = 1.5f, Clear = true }); On("half-seen", new Layer("heart", 1, 3, 20) { Dry = true, Priority = 6, Vary = 0, Hush = .6f }, new Layer("ear_hum", .4f, 3, 20) { Dry = true, Priority = 4 });
        On("still-comes", new Layer("leaves", .5f, 2, 24) { Vary = .06f }); On("still-goes", new Layer("leaves", 1, 4, 50) { Vary = .06f }, new Layer("cloth", .6f, 2, 24));
        On("brace", new Layer("steel_block", 1, 3, 70) { Priority = 5, Pitch = .72f, Hush = .6f }, new Layer("sub", .8f, 3, 50) { Dry = true, Priority = 4 }, new Layer("roof_slides", .5f, 2, 30) { From = 4, Vary = .06f });
        On("break", new Layer("steel_block", 1, 3, 60) { Priority = 4, Pitch = .8f }, new Layer("sub", .7f, 3, 40) { Dry = true });
        On("ready", new Layer("steel_ready", .4f) { Close = true });
        // Blades without an edge, which the wind moves against each other.
        On("blades-touch", new Layer("steel_parry", .30f, 3, 42) { Pitch = 1.32f, Vary = .12f, Dull = 4200 });
        On("steel", new Layer("steel_sheathe", .7f) { Close = true });
        On("thud", new Layer("back_down", 1) { Close = true, Priority = 5, Hush = .9f, Alone = .45f }, new Layer("sub", .5f) { Close = true, Alone = .45f, Priority = 4 }, new Layer("leaves", .5f) { Close = true, After = .03f, Alone = .45f }, new Layer("hurt", .75f) { Close = true, After = .05f, Pitch = .94f, Alone = .45f });
        On("string", new Layer("string", .8f) { Close = true, Priority = 4, Vary = .03f }); On("bow-draw", new Layer("bow_draw", .7f) { Close = true });
        On("arrow", new Layer("arrow_flesh", 1, 9, 90) { Priority = 5, Parts = .6f, Hush = .3f, Vary = .04f }); On("arrow-wood", new Layer("arrow_wood", 1, 6, 110) { Priority = 3, Vary = .04f, Dull = 3600 }); On("wade", new Layer("wade", .9f, 2, 40) { Vary = .06f });
        On("click", new Layer("steel_click", .6f) { Close = true });

        // ---- The hunter
        On("foot", new Layer("foot_leaves", .4f) { Close = true, Vary = .1f });
        On("foot-snow", new Layer("foot_snow", .6f) { Close = true, Vary = .1f, Pitch = .82f }); On("foot-packed", new Layer("foot_snow", .42f) { Close = true, Vary = .1f, Pitch = 1.12f });
        On("foot-dirt", new Layer("foot_dirt", .42f, 3, 28) { Close = true, Others = true, Vary = .1f }); On("foot-board", new Layer("foot_board", .5f) { Close = true, Vary = .08f }); On("foot-wet", new Layer("foot_wet", .6f, 3, 34) { Close = true, Others = true, Vary = .1f });
        // Something heavy that cannot stop on wet ground.
        On("slides", new Layer("foot_wet", 1, 3.5f, 50) { Pitch = .42f, Vary = .05f, Priority = 4 }, new Layer("slam_dirt", .7f, 3, 40) { Pitch = .7f, After = .05f }, new Layer("foot_wet", .8f, 3, 40) { Pitch = .5f, After = .22f, Vary = .08f });
        On("slide", new Layer("foot_wet", .8f) { Close = true, Pitch = .72f }, new Layer("foot_dirt", .7f) { Close = true, Pitch = .6f, After = .04f });
        On("step", new Layer("foot_leaves", .8f) { Close = true, Pitch = .85f }, new Layer("cloth", .6f) { Close = true });
        On("brush", new Layer("cloth", .6f, 1.5f, 12) { Close = true, Others = true });
        // The dog of heaven is heard long after it has gone, and from the whole sky.
        On("sky-dog", new Layer("sky_dog", .9f) { Close = true, Dry = true, Vary = .03f, Priority = 3, Hush = .35f });
        // A load of snow lets go on a roof, and lands.
        On("roof-slide", new Layer("roof_slides", .8f, 5, 70) { Vary = .05f }); On("roof-snow", new Layer("roof_lands", .95f, 6, 90) { Vary = .06f });
        On("hurt", new Layer("hurt", .9f) { Close = true, Priority = 4 }, new Layer("sub", .6f, 3, 30) { Dry = true, Close = true });
        // Sarugami holds you: much cloth, very near, a long breath, and then your own bones.
        On("embrace", new Layer("cloth", 1) { Close = true }, new Layer("cloth_breathes", .8f) { Close = true }, new Layer("breath_let", .7f, 10) { Close = true });
        On("embrace-press", new Layer("bast_creak", .9f) { Close = true, Vary = .06f }, new Layer("sub", .5f, 3, 30) { Dry = true, Close = true }, new Layer("heart", .8f, 6) { Dry = true, Close = true });
        On("seized", new Layer("cut_weight", .8f, 3, 30) { Dry = true }, new Layer("cloth", 1) { Close = true }, new Layer("ape_grunt", 1, 3, 50) { Throat = true });

        // ---- The dog
        // What lies under the bell of the drowned temple. Its breath in is the only warning that it gives, so everything else steps back for it.
        On("lid-draw", new Layer("lid_draw", 1, 9, 90) { Priority = 6, Clear = true, Hush = .5f, Vary = .02f }); On("lid-lunge", new Layer("lid_lunge", .7f, 5, 70) { Priority = 4 });
        On("lid-snap", new Layer("lid_snap", 1, 7, 110) { Priority = 5 }); On("lid-snap-bell", new Layer("lid_snap_bell", 1, 8, 130) { Priority = 5 }); On("lid-swallows", new Layer("lid_swallows", .9f, 7, 90) { Priority = 5, Clear = true });
        On("lid-tail-up", new Layer("lid_tail_up", .9f, 6, 80) { Priority = 4 }); On("lid-tail", new Layer("lid_tail", 1, 10, 150) { Priority = 5 }); On("lid-rolls", new Layer("lid_rolls", .8f, 6, 80) { Priority = 4 });
        On("lid-shakes", new Layer("lid_shakes", .8f, 6, 90) { Priority = 4, Vary = .04f }); On("lid-rings", new Layer("lid_rings", .8f, 5, 110) { Priority = 4 }); On("lid-bell-falls", new Layer("lid_bell_falls", 1, 9, 150) { Priority = 5 });
        On("lid-breath", new Layer("lid_breath", .7f, 6, 70) { Priority = 3 });
        On("whistle-far", new Layer("whistle_far", 1, 60, 900) { Clear = true, Priority = 4, Hush = .3f, Vary = .01f });
        On("shake", new Layer("dog_shake", 1, 3, 45));
        On("bark", new Layer("bark", .5f, 4, 120) { Rest = 1.1f, Priority = 2, Dull = 1800 });
        On("growl", new Layer("growl", 1, 6, 60) { Priority = 4, Hush = .4f }, new Layer("growl", .8f, 5, 40) { Pitch = .8f, Priority = 2 }); On("snarl", new Layer("snarl", .85f, 5, 50) { Priority = 4, Hush = .3f });
        // Through the wind of a snowstorm: just loud enough that whoever listens learns which dog has no bell.
        On("pant-storm", new Layer("pant", 1, 4, 18) { Rest = 1.35f, Priority = 3, Clear = true }); On("bell-storm", new Layer("bell", .9f, 15, 90) { Priority = 4, Clear = true });
        On("whine", new Layer("whine", .7f, 3, 40)); On("yelp", new Layer("yelp", .8f, 3, 40) { Priority = 2 }); On("pant", new Layer("pant", 1, 1.8f, 16) { Rest = 1.35f });
        On("whistle", new Layer("whistle", .85f) { Close = true, Priority = 4, Hush = .5f }); On("bell", new Layer("bell", .9f, 5, 90) { Priority = 2 });
        On("paper", new Layer("paper", .7f, 1.5f, 14)); On("wood", new Layer("wood_tap", .8f, 2, 30)); On("cup", new Layer("cup", .8f, 2.5f, 26)); On("blow-hands", new Layer("blow_hands", .7f) { Close = true, Vary = .04f }); On("meow", new Layer("meow", .75f, 2, 40) { Vary = .04f }); On("hiss", new Layer("hiss", .8f, 1.8f, 24) { Priority = 1, Rest = .8f }); On("purr", new Layer("purr", .7f, .6f, 5) { Rest = 3.45f });
        On("claws", new Layer("claws", .75f, 1.6f, 22) { Vary = .05f }); On("claws-bark", new Layer("claws_bark", .85f, 3, 45) { Vary = .06f, Dull = 3000 }); On("cup-break", new Layer("cup_break", .95f, 2.5f, 40) { Priority = 4, Vary = .02f }); On("tray", new Layer("tray", .75f, 2.2f, 26));

        // ---- The night, see Night
        // The red forest by day. See Day.
        On("crow", new Layer("crow", 1, 26, 300) { Vary = .025f, Dull = 3200 }); On("woodpecker", new Layer("woodpecker", 1, 26, 190) { Vary = .02f, Dull = 3600 }); On("kite", new Layer("kite", 1, 46, 340) { Vary = .03f, Dull = 5000 });
        On("tit", new Layer("tit", .8f, 9, 70) { Vary = .03f }); On("bulbul", new Layer("bulbul", .85f, 13, 120) { Vary = .03f, Dull = 5000 }); On("acorn", new Layer("acorn", .7f, 3, 24) { Vary = .12f });
        On("owl", new Layer("owl", .55f, 30, 240) { Vary = .02f }); On("stag", new Layer("stag", .7f, 60, 420) { Vary = .03f, Dull = 5000 });
        On("trunk", new Layer("trunk", .4f, 6, 60) { Dull = 1600 }); On("twig", new Layer("twig", .6f, 4, 34) { Vary = .15f });
        On("litter-up", new Layer("curtain", .9f) { Close = true, Priority = 4 }, new Layer("pole", .95f, 2, 20) { After = .26f, Priority = 4 }, new Layer("cloth", .4f) { Close = true, After = .3f });
        On("heave", new Layer("heave", .7f, 2, 20)); On("carry", new Layer("foot_leaves", .9f, 2.2f, 30) { Pitch = .84f, Vary = .1f }); On("pole", new Layer("pole", .55f, 2, 20) { Vary = .08f });
        On("litter-creak", new Layer("litter_creak", .55f, 1, 8));
// It is heard over nothing, with an edge that says from where. See Winds in Hearing.
        // Something heavy leaves a tree: wood that springs back, then what falls out of it. For a second nothing, and then it is somewhere else.
        On("leaves", new Layer("trunk", .5f, 5, 60) { Pitch = 1.15f }, new Layer("leaves", .9f, 4, 46) { After = .05f, Vary = .12f }, new Layer("leaves", .5f, 3, 34) { After = .55f, Pitch = 1.25f });
        On("branch", new Layer("bough", 1, 26, 90) { Priority = 5, Vary = .04f, Dry = true, Clear = true, Dull = 9000 });
        On("foot-small", new Layer("foot_small", .8f, 1.8f, 16) { Vary = .05f }); On("stair", new Layer("stair", .9f, 2, 22) { Vary = .03f }); On("lap", new Layer("lap", .8f, 1.6f, 14) { Vary = .03f });
        On("parade-far", new Layer("parade_far", .9f, 40, 600) { Vary = 0, Priority = 4, Hush = .5f });
        On("blow", new Layer("blow", .7f, 1.2f, 14)); On("kindle", new Layer("blow", .7f) { Close = true }, new Layer("embers", .6f, 1.5f, 16) { After = .25f });
        // ---- The lantern
        On("ring-flap", new Layer("ring_flap", .8f, 2.5f, 34) { Rest = .28f }); On("ring-stretch", new Layer("ring_stretch", .9f, 3, 40)); On("ring-laugh", new Layer("ring_laugh", 1, 5, 80) { Vary = .1f, Hush = .4f, Priority = 3 });
        On("ring-snap", new Layer("ring_snap", 1, 3, 50) { Priority = 4 }, new Layer("arm_swing", .4f, 2, 24)); On("ring-fall", new Layer("ring_fall", 1, 3, 40) { Priority = 3, Hush = .5f });
        On("gasp", new Layer("walker_gasp", .8f, 2, 22) { Pitch = .92f, Vary = .12f });
        // ---- A town by day
        On("anvil", new Layer("anvil", 1, 48, 320) { Dull = 4200, Vary = .015f }); On("broom", new Layer("broom", .5f, 7, 60)); On("broom-tokowa", new Layer("broom", 1, 11, 90) { Clear = true }); On("drip", new Layer("drip", 1, 5, 24) { Vary = .03f, Clear = true }); On("chop", new Layer("chop", .9f, 24, 190)); On("hen", new Layer("hen", .7f, 7, 80)); On("cock", new Layer("cock", .9f, 14, 260) { Dull = 2200 });
        On("last-broom", new Layer("last_broom", 1, 14, 130) { Vary = 0, Priority = 3, Hush = .5f }); On("bench", new Layer("bench", .8f, 3, 45) { Vary = .08f });
        // ---- The mill. The knock of the wood goes further than the water, and further than one can see.
        // The wheel the wrong way round, the pond that comes over its bank, and the wedge that ends both.
        // Four men who run away. See Bearers.
        On("litter-down", new Layer("litter_down", 1, 3, 40) { Priority = 4, Clear = true }, new Layer("sub", .45f, 3, 30) { Dry = true }); On("run", new Layer("foot_leaves", 1, 4.5f, 60) { Vary = .12f, Dull = 3800 }, new Layer("foot_dirt", .7f, 3.5f, 50) { Vary = .1f }); On("run-bare", new Layer("foot_leaves", .6f, 4, 50) { Vary = .12f, Pitch = 1.1f, Dull = 3400 });
        On("sandal", new Layer("straw_step", 1, 9, 60) { Vary = .07f });
        // ---- What one knows a village by from its road.
        On("flag-rope", new Layer("flag_rope", 1, 50, 320) { Vary = .05f, Dull = 5200 }); On("flag-flap", new Layer("flag_flap", .8f, 30, 260) { Vary = .06f, Dull = 2600 }); On("rack-creak", new Layer("bast_creak", .9f, 18, 160) { Pitch = 1.25f, Vary = .1f, Dull = 3000 });
        On("vane", new Layer("wheel_axle", .6f, 10, 120) { Pitch = 1.7f, Vary = .08f, Dull = 3200 }); On("wooden-fish", new Layer("wooden_fish", 1, 34, 280) { Vary = .008f, Dull = 3600 }); On("tub", new Layer("tub", 1, 34, 260) { Vary = .05f, Dull = 3600 });
        // The tower of Amagaura, with one's own hands, and the bay that answers.
        On("tower-rung", new Layer("stair", .7f) { Close = true, Vary = .06f, Pitch = 1.12f }, new Layer("bar_hand", .5f) { Close = true, After = .12f }); On("tower-deck", new Layer("foot_board", .8f) { Close = true, Vary = .08f, Pitch = .86f }, new Layer("bast_creak", .3f) { Close = true, Vary = .1f });
        On("tower-oil", new Layer("tower_oil", 1, 1.5f, 16) { Priority = 4 }); On("tower-strike", new Layer("strike", 1, 1.5f, 24) { Priority = 4, Vary = .05f }); On("tower-catches", new Layer("blow", .5f, 1.5f, 14), new Layer("burn", .75f, 2, 24) { After = .3f, Pitch = .85f, Priority = 4 });
        On("tower-shutter", new Layer("tower_shutter", .95f, 2, 40) { Priority = 4, Vary = .04f }); On("tower-shuts", new Layer("tower_shuts", 1, 2.5f, 60) { Priority = 4 }, new Layer("sub", .3f, 2, 20) { Dry = true });
        // The light has no sound. But the flame draws a long breath, and then for a moment the whole bay looks up.
        On("tower-shines", new Layer("burn", .6f, 2, 24) { Pitch = .6f, Hush = .9f, Priority = 4 });
        // A swordsman who was hit hard: he catches himself, and the breath goes out of him. At the second heavy blow his blade drops its line, and for half a second he stands open. The world steps back to let one hear it.
        On("stagger", new Layer("stagger", .9f, 5, 60) { Priority = 4, Vary = .05f }, new Layer("cloth", .6f, 3, 30) { After = .09f }, new Layer("pressed", .8f, 4, 50) { Priority = 4, After = .05f, Vary = .04f, Throat = true });
        On("steel-drops", new Layer("steel_drops", 1.4f, 7, 90) { Priority = 5, Clear = true, Vary = .04f, After = .07f });
        On("opening", new Layer("pressed", 1, 6, 70) { Priority = 6, Pitch = .84f, Clear = true, Hush = .9f }, new Layer("sub", .24f, 5, 40) { Priority = 5, Pitch = 1.1f }, new Layer("arm_swing", .6f, 5, 40) { Pitch = .6f, After = .05f });
        // A word is given, and the brush has written it. And an old woman takes the arm that is held out to her, and comes down one step.
        On("contract-taken", new Layer("contract_taken", .5f) { Close = true, Dry = true, Vary = 0, Priority = 5, After = .35f });
        On("arm-out", new Layer("cloth", .9f, 2.5f, 20) { Pitch = .9f }, new Layer("geta", .35f, 3, 25) { After = .75f, Pitch = .92f }, new Layer("geta", .45f, 3, 25) { After = 1.35f, Pitch = .88f });
        On("scroll-open", new Layer("scroll_open", 1.1f, 3.5f, 40) { Vary = .03f, Priority = 4 }, new Layer("wood_tap", .3f, 2.5f, 20) { Pitch = 1.3f, Vary = .08f, After = .43f }); On("scroll-knot", new Layer("scroll_knot", 1, 3.5f, 30) { Vary = .02f, Priority = 4 });
        On("scroll-ink", new Layer("scroll_ink", 1.2f, 5, 60) { Priority = 4, Hush = .4f }, new Layer("sub", .17f, 3, 30) { Dry = true, Pitch = .8f }); On("scroll-close", new Layer("scroll_close", .65f, 3.5f, 40) { Vary = .03f, Priority = 4 }, new Layer("wood_tap", .22f, 2.5f, 20) { Pitch = 1.5f, Vary = .08f, After = .42f });
        On("staff-rings", new Layer("staff_bell", .95f, 9, 130) { Vary = .012f, Dull = 5200 }); On("pole-creaks", new Layer("pole_creak", .65f, 4, 45) { Vary = .06f }); On("tub-knocks", new Layer("wood_tap", .5f, 4, 45) { Pitch = .58f, Vary = .07f });
        On("frame-creaks", new Layer("frame_creak", .85f, 3.5f, 30) { Vary = .07f }); On("goat-bleats", new Layer("goat_bleat", .9f, 9, 130) { Vary = .05f, Dull = 3400 }); On("goat-rips", new Layer("goat_rip", .7f, 3, 22) { Vary = .08f });
        On("argue-high", new Layer("argue_high", .8f, 5, 70) { Vary = .05f, Dull = 2200, Dry = true }); On("argue-low", new Layer("argue_low", .8f, 5, 70) { Vary = .05f, Dull = 2200, Dry = true }); On("monk-whisper", new Layer("monk_whisper", .55f, 3.5f, 30) { Vary = .05f, Clear = true });
        On("pump-stroke", new Layer("pump_stroke", 1, 4, 45) { Vary = .04f, Priority = 4 }); On("tags-click", new Layer("wood_tap", .5f, 2.2f, 16) { Pitch = 1.7f, Vary = .2f, Clear = true }, new Layer("wood_tap", .35f, 2.2f, 16) { Pitch = 1.9f, Vary = .2f, After = .11f });
        On("hold-drips", new Layer("drip", .9f, 6, 30) { Pitch = .74f, Vary = .08f, Clear = true });
        On("tower-lands", new Layer("hull_knock", .9f, 12, 140) { Priority = 4 }, new Layer("slam_dirt", .6f, 4, 60) { Pitch = .7f, After = .1f }, new Layer("call_child", 1, 16, 160) { Priority = 5, After = 1.1f }, new Layer("call_father", .9f, 16, 160) { Priority = 5, After = 2.6f });
        On("tower-answers", new Layer("coast_conch", 1, 60, 700) { Clear = true, Priority = 5, Vary = .02f, Pitch = .94f }, new Layer("coast_conch", .7f, 60, 700) { Clear = true, Priority = 5, After = 5.2f, Pitch = .88f }, new Layer("call_father", .9f, 34, 420) { Clear = true, Priority = 5, After = 6.4f }, new Layer("call_child", .85f, 34, 420) { Clear = true, Priority = 5, After = 8.3f }, new Layer("oars", .8f, 24, 260) { Clear = true, After = 10.4f }, new Layer("oars", .8f, 24, 260) { Clear = true, After = 12 });
        // What puts its head out of the water beside them is large and smooth. First the water runs off it, then it breathes, and it has no hurry.
        On("tower-head", new Layer("boat_rises", .8f, 30, 260) { Pitch = .7f, Priority = 4, Clear = true }, new Layer("whale_breath_small", .55f, 30, 260) { Pitch = .62f, After = 1.1f, Priority = 4, Clear = true }); On("tower-sinks", new Layer("boat_sinks", .8f, 30, 260) { Pitch = .74f, Priority = 4, Clear = true }, new Layer("gulp", .7f, 26, 200) { Pitch = .5f, After = .9f, Clear = true });
        // A gust that goes for a small flame.
        On("wind-gust", new Layer("her_wind", .55f, 3, 40) { Close = true, Pitch = 1.12f, Vary = .06f, Priority = 4 }, new Layer("flag_flap", .4f, 6, 60) { After = .2f, Pitch = 1.2f });
        // ---- Amagaura. The noise is meant to be heard on the whole shore, and the knocks only where one no longer hears the noise.
        // Hands that clap against the silence: Isa and the children inside, and old Tome outside beside the drum.
        On("coast-clap", new Layer("coast_clap", 1, 4.5f, 60) { Vary = .02f, Dull = 2200, Priority = 2 }); On("coast-clap-child", new Layer("coast_clap_child", 1, 4, 50) { Vary = .03f, Dull = 2400, Priority = 2 }); On("coast-clap-old", new Layer("coast_clap_old", 1, 9, 80) { Vary = .025f, Dull = 2200, Priority = 2 });
        On("coast-conch", new Layer("coast_conch", 1, 16, 420) { Vary = .01f, Dull = 1500, Priority = 3 }); On("coast-conch-try", new Layer("coast_conch_try", .9f, 6, 90) { Vary = .02f, Dull = 2000, Priority = 3 });
        On("coast-pot", new Layer("coast_pot", .7f, 9, 110) { Vary = .03f, Dull = 2400 }); On("coast-drum", new Layer("coast_drum", .95f, 12, 150) { Vary = .015f, Dull = 1500, Priority = 2 });
        // The marsh. One drum for a whole army, and what they have waited for.
        On("marsh-drum", new Layer("coast_drum", 1, 12, 190) { Pitch = .66f, Vary = .01f, Dull = 1300, Priority = 5 }, new Layer("sub", .35f, 8, 60)); On("marsh-gong", new Layer("marsh_gong", 1, 16, 420) { Vary = .01f, Dull = 2600, Priority = 5, Hush = .4f, Clear = true }); On("marsh-dull", new Layer("marsh_dull", .8f, 4, 40) { Vary = .04f, Dull = 1500, Priority = 3 });
        // A cart wheel of oak and iron on frozen ground, with fire on it. It is heard round two bends before it is seen.
        /* Its rolling is a loop in Night.cs. With every beat it also throws a few sparks on the road. */ On("wheel-rolls", new Layer("embers", .5f, 4, 40) { Vary = .15f, Priority = 2 }); On("wheel-comes", new Layer("wheel_axle", .6f, 12, 260) { Pitch = .55f, Vary = .03f, Dull = 1600, Priority = 5 });
        On("wheel-turn", new Layer("wheel_back", .9f, 6, 60) { Pitch = .8f, Vary = .05f, Priority = 4 }); On("wheel-rings", new Layer("anvil", .8f, 5, 80) { Pitch = .72f, Vary = .05f, Priority = 5 }, new Layer("steel_block", .7f, 3, 40) { Vary = .06f }); On("wheel-falls", new Layer("trunk", 1, 7, 90) { Pitch = .7f, Vary = .06f, Priority = 5 }, new Layer("anvil", .35f, 5, 60) { Pitch = .5f, Vary = .06f, Priority = 4 });
        // One armour alone on a road. The foot of its spear on hard ground is heard from far away, and its step beside your own.
        On("spear-foot", new Layer("spear_foot", 1, 7, 110) { Vary = .008f, Dull = 2400, Priority = 4 }); On("spear-step", new Layer("foot_dirt", .7f, 3, 34) { Vary = .10f, Priority = 2 }, new Layer("wood_tap", .22f, 2, 24) { Pitch = 1.5f, Vary = .12f });
        // Steel that leaves a scabbard slowly, because somebody means to be polite about it.
        On("sheath", new Layer("steel_ready", .7f, 2.5f, 26) { Pitch = .86f, Priority = 3 }, new Layer("cloth", .5f, 1.5f, 10));
        // He hums into the net on his knees. One hears him only when one passes his house.
        for (int line = 1; line <= 4; line++) On("coast-hum" + line, new Layer("coast_hum" + line, .8f, 3, 32) { Vary = 0, Dull = 1100, Priority = 2 });
        On("hull-knock", new Layer("hull_knock", 1, 38, 170) { Vary = .02f, Dull = 2600, Priority = 5, Hush = .5f, Clear = true });
        On("gulp", new Layer("gulp", 1, 14, 70) { Vary = .06f, Dull = 2200 }); On("rub", new Layer("rub", .7f, 1.5f, 10) { Vary = .08f });
        // The signs of a place at rest, all from recordings that something louder uses as well.
        On("fan-stirs", new Layer("tall_fan", .62f, 7, 70) { Pitch = .74f, Vary = .08f, Dull = 2600 }); On("eaves-stirs", new Layer("eaves_bell", .30f, 20, 130) { Vary = .01f, Clear = true });
        On("drift-knocks", new Layer("hull_knock", .5f, 7, 60) { Pitch = 1.45f, Vary = .14f, Dull = 2600 }); On("wheel-drips", new Layer("drip", .9f, 16, 80) { Pitch = .8f, Vary = .12f, Clear = true }); On("wheel-stands", new Layer("wheel_axle", .35f, 16, 90) { Pitch = .8f, Vary = .06f, Dull = 1700 });
        On("ice-drips", new Layer("drip", 1, 12, 60) { Pitch = 1.1f, Vary = .16f, Clear = true }); On("stalks-rub", new Layer("bast_creak", .75f, 5, 40) { Pitch = .7f, Vary = .14f, Dull = 2600 }); On("embers-far", new Layer("embers", 1, 7, 40) { Vary = .1f });
        On("ice-tightens", new Layer("ice_swell", .6f, 9, 90) { Pitch = .7f, Vary = .12f, Clear = true });
        On("inn-cup", new Layer("cup", .6f, 7, 50) { Dull = 2000, Vary = .08f }); On("inn-door", new Layer("shoji", .55f, 7, 50) { Dull = 1600, Vary = .06f }); On("inn-laughs", new Layer("old_laugh", .5f, 7, 50) { Dull = 1100, Vary = .05f });
        // What a village does at night: a beam gives, somebody sleeps behind the wall, a dog answers another one.
        On("night-beam", new Layer("litter_creak", 1, 7, 60) { Pitch = .62f, Vary = .12f, Dull = 2400 }); On("night-snore", new Layer("wake_snore", .5f, 4, 32) { Vary = .05f, Dull = 1500 }); On("night-snow", new Layer("roof_slides", .7f, 5, 70) { Vary = .05f }, new Layer("roof_lands", .8f, 6, 90) { After = 1.1f, Vary = .06f }); On("night-dog", new Layer("bark_far", .8f, 20, 200) { Vary = .06f });
        On("frog", new Layer("frog", .8f, 5, 46) { Until = 16, Vary = .03f, Dull = 5000 }, new Layer("frog", .7f, 5, 46) { From = 16, Rest = .55f, Vary = .03f, Dull = 5000 }); On("monkey", new Layer("monkey_says", 1, 3.5f, 44) { Vary = .06f, Throat = true }); On("monkey-cry", new Layer("monkeys_cry", .95f, 6, 110) { Throat = true, Priority = 4, Hush = .3f }); On("comb", new Layer("hair_comb", .8f, 1, 9) { Vary = .05f, Dry = true }); On("chew", new Layer("chew", .8f, 1.6f, 16) { Vary = .06f });
        On("wheel-back", new Layer("wheel_back", 1, 14, 150) { Vary = .05f, Dull = 2600, Priority = 4 }); On("flood", new Layer("flood", 1, 9, 140) { Priority = 5 });
        On("wedge", new Layer("wedge", 1, 6, 120) { Priority = 5, Vary = .03f, Hush = .5f, Clear = true }, new Layer("sub", .35f, 3, 30) { Dry = true }); On("wheel-jam", new Layer("wheel_jam", 1, 12, 170) { Priority = 5, Hush = .35f, Clear = true, After = .04f }, new Layer("sub", .6f, 4, 50) { Dry = true });
        On("wheel-blade", new Layer("wheel_blade", 1, 42, 240) { Vary = .02f, Dull = 2200, Priority = 2 }); On("wheel-axle", new Layer("wheel_axle", .9f, 24, 180) { Vary = .03f, Dull = 1700 }); On("wheel-water", new Layer("wheel_water", .7f, 7, 90) { Vary = .06f, Dull = 2600 });
        // ---- Music
        foreach (string tune in new[] { "tune_dawn", "tune_town", "tune_page" }) On(tune, new Layer(tune, tune == "tune_page" ? .8f : .42f) { Close = true, Dry = true, Tune = true, Vary = 0, Priority = 4 });
        // The line that says what to do: the same strings as the music, so that they never rub.
        foreach (string asks in new[] { "goal-new", "goal-done", "goal-plain" }) On(asks, new Layer(asks.Replace('-', '_'), asks == "goal-plain" ? .34f : .42f) { Close = true, Dry = true, Vary = 0, Priority = 4 });
        On("tune_night", new Layer("tune_night", .55f) { Close = true, Dry = true, Tune = true, Vary = 0, Priority = 4 });
        // The abbot of the long wind: wings of seven metres that push the air away, a crow with the chest of a man, and the ground, which he does not like.
        On("abbot-beat", new Layer("abbot_wings", .85f, 9, 130) { Vary = .05f, Priority = 4, Hush = .3f }, new Layer("arm_swing", 1, 9, 110) { Pitch = .55f, Vary = .06f }, new Layer("sub", .16f, 5, 40) { Pitch = 1.3f });
        On("abbot-dives", new Layer("arm_swing", 1, 8, 130) { Pitch = .42f, Priority = 5, Clear = true, Hush = .5f }, new Layer("abbot_wings", 1, 12, 130) { Pitch = 1.25f }, new Layer("blade_swing", .6f, 6, 90) { Pitch = .5f, After = .12f });
        On("abbot-caw", new Layer("caw", 1, 14, 260) { Pitch = .52f, Vary = .05f, Dull = 3600, Priority = 5, Clear = true, Hush = .6f }, new Layer("caw", .9f, 14, 200) { Pitch = .78f, Vary = .05f, Dull = 3000, Priority = 5, Clear = true }, new Layer("ape_breath", .45f, 4, 60) { Pitch = 1.25f });
        On("abbot-falls", new Layer("trunk", .9f, 7, 110) { Pitch = .9f, Priority = 5, Hush = .4f }, new Layer("wings", 1, 7, 90) { Pitch = .5f }, new Layer("leaves", 1, 5, 60) { After = .06f }, new Layer("leaves", .6f, 4, 50) { After = .5f, Pitch = 1.2f }, new Layer("sub", .55f, 4, 40));
        On("nightingale", new Layer("nightingale", .9f, 14, 160) { Vary = .02f, Dull = 5000 }); On("caw", new Layer("caw", .9f, 9, 220) { Vary = .05f, Dull = 2600 }); On("wings", new Layer("wings", .8f, 4, 50) { Vary = .08f });

        // ---- Stone, fire, paper that means something
        On("stone", new Layer("stone", .9f, 3, 70) { Priority = 2 }, new Layer("sub", .4f, 3, 30) { Dry = true, Least = 1.2f });
        On("burn", new Layer("burn", .9f, 3, 50) { Priority = 3 });
        // Until Sound has a recording of its own for it: a fire that draws, deep and close.
        // What the island does for one in the great fights. Each of them says where it is and that it still holds: the kiln breathes over itself, the bell rings only for the abbot.
        On("kiln-roars", new Layer("kiln_roars", 1, 14, 120) { Priority = 4, Vary = .02f, Clear = true }); On("moss-out", new Layer("roots_step", .5f, 2, 20) { Pitch = 1.5f, Vary = .06f }, new Layer("leaves", .7f, 2, 20) { Pitch = .7f }); On("mirror-cloth", new Layer("mirror_cloth", 1, 3, 40) { Priority = 4, Vary = .03f });
        On("eaves-bell", new Layer("eaves_bell", 1, 24, 160) { Priority = 4, Vary = .01f, Clear = true }); On("incense", new Layer("incense", 1, 2.4f, 18) { Priority = 3, Vary = .03f });
        On("bound", new Layer("bound", 1, 4, 80) { Priority = 4, Hush = .6f }, new Layer("sub", .6f, 3, 40) { Dry = true });
        On("cut", new Layer("cut_edge", .5f, 2, 20)); On("clash", new Layer("steel_block", .8f, 3, 60) { Priority = 3 });

        // ---- The water, the kappa, and somebody on the mill road
        // The lake warns three times, each time nearer. Then it opens, and for as long as one is under it there is no world.
        On("ice-crack", new Layer("ice_sing", 1, 12, 160) { Priority = 4, Vary = .08f, Clear = true, Hush = .7f }, new Layer("ice_crack", 1, 6, 60) { Priority = 5, After = .05f, Vary = .1f, Clear = true }, new Layer("ice_crack", .8f, 6, 60) { Priority = 5, Least = .8f, After = .34f, Pitch = .82f }, new Layer("sub", .35f) { Close = true, Dry = true, Least = 1, Priority = 4, After = .05f });
        On("ice-break", new Layer("ice_break", .72f) { Close = true, Hush = 1, Dry = true, Priority = 5, Alone = .9f }, new Layer("under", 1) { Close = true, Dry = true, Priority = 5, After = .16f, Alone = .9f }, new Layer("sub", .5f) { Close = true, Dry = true, Priority = 5, Alone = .9f }, new Layer("splash", .7f) { Close = true, After = .9f, Pitch = 1.1f, Wakes = true });
        // The woman of ice. Her wind and her burst are the only loud things in that night, and both are announced.
        On("ice-swell", new Layer("ice_swell", 1, 8, 70) { Priority = 5, Clear = true }); On("ice-burst", new Layer("ice_burst", .8f, 6, 130) { Priority = 5, Hush = .8f, Vary = .04f, Clear = true }, new Layer("sub", .8f, 4, 40) { Dry = true, Priority = 4 }); On("ice-grow", new Layer("ice_grow", 1, 5, 60) { Vary = .06f, Priority = 4 });
        On("ice-chip", new Layer("ice_chip", 1, 3, 50) { Vary = .06f, Priority = 4, Hush = .3f }); On("ice-touch", new Layer("ice_grow", .7f) { Close = true, Priority = 5, Hush = .6f, Pitch = .8f }, new Layer("ice_chip", .7f) { Close = true, Priority = 5, Pitch = .7f }, new Layer("sub", .5f) { Close = true, Dry = true });
        On("snow-through", new Layer("her_glide", 1, 3, 30) { Pitch = 1.3f, Vary = .06f, Priority = 3 }, new Layer("blade_swing", .4f, 2, 20) { Pitch = .85f });
        On("her-glide", new Layer("her_glide", 1, 9, 90) { Vary = .05f, Priority = 4, Clear = true }); On("her-draw", new Layer("her_draw", 1, 8, 60) { Priority = 5, Clear = true, Hush = .5f }); On("her-wind", new Layer("her_wind", 1, 7, 90) { Priority = 5, Hush = .7f, Clear = true });
        On("freeze-run", new Layer("freeze_run", 1, 17, 200) { Vary = .06f, Priority = 4, Clear = true }, new Layer("ice_sing", .5f, 10, 160) { Priority = 3, Rest = 2.2f, Vary = .08f });
        On("knock-gate", new Layer("bar_knock", 1, 9, 80) { Priority = 5, Clear = true, Hush = .8f, Pitch = .8f }, new Layer("bar_knock", .85f, 9, 80) { After = .62f, Priority = 5, Clear = true, Pitch = .8f }, new Layer("bar_knock", 1, 9, 80) { After = 1.3f, Priority = 5, Clear = true, Pitch = .8f });
        On("cord-bells", new Layer("cord_bells", 1, 3.5f, 90) { Vary = .02f, Priority = 4, Clear = true, Hush = .5f });
        On("bar-frees", new Layer("bar_frees", 1, 8, 80) { Priority = 4, Hush = .5f }); On("gate-opens", new Layer("gate_opens", 1, 11, 140) { Priority = 4, Hush = .4f, Dull = 2200 });
        On("breath-hold", new Layer("breath_hold", 1) { Close = true, Dry = true, Hush = .4f, Priority = 3 }); On("breath-let", new Layer("breath_let", 1) { Close = true, Dry = true, Priority = 3, Vary = .04f }); On("breath-burst", new Layer("breath_burst", 1) { Close = true, Dry = true, Hush = .5f, Priority = 4 });
        // Below the water, for whoever has learnt the long breath. The heart is the clock down there.
        On("rope-throw", new Layer("bast_throw", 1) { Close = true, Vary = .05f }); On("rope-lands", new Layer("bast_lands", 1.1f, 4, 60) { Vary = .05f }); On("rope-taut", new Layer("bast_taut", 1, 4, 60) { Vary = .05f }); On("rope-creak", new Layer("bast_creak", .9f, 4, 50) { Vary = .07f }); On("rope-grip", new Layer("bast_grip", .9f) { Close = true, Vary = .07f }); On("rope-slides", new Layer("bast_slides", .9f) { Close = true, Vary = .06f });
        On("dive", new Layer("dive", 1) { Close = true, Dry = true, Priority = 5, Hush = .4f, Alone = .9f }); On("swim", new Layer("swim", 1) { Close = true, Dry = true, Vary = .05f }); On("own-heart", new Layer("heart", 1) { Close = true, Dry = true, Priority = 5, Alone = .85f });
        On("monk-laugh", new Layer("monk_laugh", 1, 13, 160) { After = .35f, Dull = 3200, Priority = 6, Clear = true, Hush = .7f, Alone = .25f }); On("beans-fall", new Layer("beans_fall", 1, 3.5f, 34) { Dull = 4200, Priority = 4, Hush = .3f });
        // Off the roads: see Island/Finds.
        On("sand-bell", new Layer("sand_bell", 1, 6, 160) { Priority = 5, Hush = .6f, Dull = 2600 }); On("sea-bell", new Layer("sea_bell", 1, 22, 240) { Priority = 5, Clear = true, Hush = .8f, Dull = 1800 });
        On("little-knock", new Layer("little_knock", .9f, 1.6f, 14), new Layer("walker_gasp", .7f, 1.8f, 12) { After = .75f, Pitch = 1.75f }, new Layer("lamp_out", .9f, 2, 12) { After = 1.15f, Pitch = 1.6f }); On("straw-turn", new Layer("straw_turn", 1, 6, 55) { Vary = .06f, Hush = .3f }); On("straw", new Layer("straw", .8f, 1.5f, 16) { Close = true, Others = true, Vary = .06f });
        // It is heard down in Momiji. Only its hum comes that far.
        On("lone-bell", new Layer("lone_bell", 1, 34, 620) { Priority = 6, Clear = true, Hush = .3f, Dull = 1500 }); On("scratch-bronze", new Layer("scratch_bronze", 1, 2, 14));
        On("chime", new Layer("chime", .8f, 3, 70) { Vary = .03f, Dull = 5200 });
        On("rope-down", new Layer("rope_down", .9f, 2, 20), new Layer("pole", .5f, 4, 24) { Pitch = .75f, After = .1f }); On("stone-feet", new Layer("stone_feet", 1, 24, 90) { Clear = true, Hush = .8f, Dull = 2200, Priority = 5 });
        On("bowl-far", new Layer("bowl_far", .9f, 11, 70) { Vary = .02f, Dull = 3000, Priority = 4, Clear = true, Hush = .35f });
        On("beans", new Layer("beans", .9f, 4.5f, 42) { Vary = .05f, Dull = 4200, Priority = 3, Clear = true }, new Layer("beans_near", .9f, 1.2f, 7) { Vary = .05f, Until = 7, Priority = 3 });
        On("monk-grows", new Layer("grows", .9f, 6, 80) { Vary = .06f, Dull = 2200, Priority = 3, Hush = .4f }, new Layer("sub", .5f, 5, 40) { Dry = true, Least = 1, After = .3f });
        On("howl", new Layer("howl", 1, 110, 800) { Vary = .02f, Dull = 2200, Priority = 4, Clear = true, Hush = .35f }); On("howl-answer", new Layer("howl_answer", 1, 110, 800) { From = 60, Vary = .01f, Dull = 1800, Priority = 4, Clear = true }, new Layer("howl_near", 1, 34, 220) { Until = 60, Vary = .01f, Priority = 4, Hush = .35f }); On("howl-dog", new Layer("howl_dog", .9f, 3.5f, 60) { Vary = .02f, Priority = 3 });
        On("bark-far", new Layer("bark_far", .8f, 30, 260) { Vary = .03f, Dull = 2200, Priority = 4, Clear = true }); On("snow-gives", new Layer("snow_gives", 1, 4, 60) { Priority = 5, Hush = .6f, Vary = .05f }, new Layer("sub", .45f, 3, 30) { Dry = true, After = .04f });
        // ---- The silk house. Work, quiet and steady, so that everybody notices when it stops.
        On("silk-reel", new Layer("reel_turn", .72f, 2.2f, 34) { Vary = .02f }); On("silk-worms", new Layer("silkworms", .9f, 2.2f, 13) { Vary = .05f });
        On("silk-feet", new Layer("silk_feet", 1, 6, 40) { Vary = .10f, Priority = 4 }); On("silk-lays", new Layer("thread_lays", .6f, 1, 8) { Vary = .10f }); On("silk-tightens", new Layer("thread_tightens", .95f, 2f, 18) { Vary = .06f, Priority = 3 });
        On("go-stone", new Layer("wood_tap", .55f, 1.4f, 16) { Pitch = 1.7f, Vary = .05f }, new Layer("cup", .25f, 1.4f, 16) { Pitch = .8f, Vary = .05f }); On("paper-tears", new Layer("silk_opens", .8f, 1.6f, 22) { Pitch = 1.25f, Vary = .07f }, new Layer("paper", .9f, 1.6f, 20));
        On("silk-snaps", new Layer("thread_snaps", 1, 3, 40) { Priority = 4, Vary = .05f }); On("silk-opens", new Layer("silk_opens", .7f, 1.4f, 14) { Vary = .06f });
        On("silk-takes", new Layer("silk_takes", .9f, 2, 16) { Priority = 5, Hush = .8f }, new Layer("sub", .6f, 3, 20) { After = 2.1f, Dry = true }); On("silk-stops", new Layer("reel_stops", 1, 5, 40) { Priority = 4, Hush = .5f });
        On("lamp-out", new Layer("lamp_out", 1, 4, 40) { Priority = 4, Hush = .5f, Vary = .04f });
        // The harp of ice on the pass: ten strings from E upwards, the one of hair, and the end of all of them. Then the sticks of the last watchman.
        for (int i = 0; i < 10; i++) On("harp-" + i, new Layer("harp_" + (char)('a' + i), 1, 7, 110) { Vary = 0, Hush = .4f, Clear = true, Priority = 3 }); On("harp-10", new Layer("harp_hair", 1, 7, 90) { Vary = 0, Hush = .5f, Clear = true, Priority = 3 });
        // The lord of the castle: a hundred small plates on silk, with ice between them. He is heavy, and the boards say so.
        On("armour", new Layer("plates_move", 1, 4.4f, 40) { Vary = .05f, Priority = 3 }, new Layer("cloth", .6f, 2.4f, 20) { Pitch = .65f });
        // The guard of the frozen lord: eight spears come down, eight feet come down, and a head turns in its ice.
        On("guard-spears", new Layer("ice_chip", .9f, 7, 60) { Vary = .10f, Priority = 5, Clear = true }, new Layer("plates_step", .8f, 7, 60) { After = .04f, Pitch = 1.12f }, new Layer("ice_chip", .7f, 7, 60) { After = .11f, Vary = .12f, Pitch = .86f });
        On("guard-step", new Layer("plates_step", 1, 8, 70) { Priority = 5, Hush = .6f, Clear = true }, new Layer("plates_step", .8f, 8, 70) { After = .05f, Pitch = .88f }, new Layer("ape_step", .7f, 8, 60) { Pitch = .8f }, new Layer("sub", .5f, 4, 40) { Dry = true });
        On("guard-sees", new Layer("ice_crack", .9f, 5, 60) { Priority = 5, Clear = true, Pitch = 1.1f, Hush = .5f }, new Layer("plates_step", .6f, 4, 40) { After = .08f, Pitch = 1.2f });
        On("armour-hit", new Layer("plates_hit", 1, 3, 50) { Vary = .04f, Priority = 5, Parts = .8f }, new Layer("cut_weight", .8f, 3, 40) { Dry = true, Close = true, Priority = 4, Hush = .5f }, new Layer("ice_chip", .5f, 2.4f, 26) { After = .14f, Vary = .1f });
        On("armour-step", new Layer("plates_step", 1, 3.6f, 50) { Vary = .04f, Priority = 4 }, new Layer("ape_step", .45f, 2.8f, 40) { Pitch = .9f });
        On("ice-breath", new Layer("ice_breath", 1, 11, 80) { Vary = .02f, Priority = 4, Clear = true, Hush = .5f });
        // She moves only while nobody sees her. The beat stops, that is her turn, and from there on one has only these steps.
        On("roots-step", new Layer("roots_step", 1, 3.2f, 40) { Vary = .05f, Priority = 5, Clear = true }); On("roots-tear", new Layer("roots_tear", 1, 6, 90) { Priority = 5, Clear = true, Hush = .5f }, new Layer("sub", .7f, 6, 40) { After = 1.5f, Dry = true, Priority = 4 }); On("dig", new Layer("spade", 1, 2.5f, 50) { Vary = .05f, Priority = 4 }); On("paws", new Layer("paws_dig", 1, 4, 40) { Vary = .06f });
        // She hums while she brings something to eat. One has to listen how near it is.
        On("nurse-hums", new Layer("coast_hum3", 1, 3.4f, 40) { Pitch = 1.62f, Vary = 0, Dull = 2600, Priority = 5, Clear = true, Hush = .3f });
        On("sap-stops", new Layer("sap_stops", 1) { Close = true, Priority = 5, Hush = .8f }); On("sap-beats", new Layer("sap_beats", 1) { Close = true, Priority = 5 });
        // A tree full of bees. Nothing of it goes into the echo of the wood, because the moment in which it stops is the one that counts.
        On("bees", new Layer("bees", 1, 2.2f, 34) { Dry = true, Vary = .01f, Dull = 2600, Priority = 4 }); On("bees-angry", new Layer("bees_angry", 1, 1.6f, 26) { Dry = true, Vary = .03f, Priority = 5 }); On("sting", new Layer("sting", .9f) { Close = true, Dry = true, Vary = .08f, Priority = 5 }); On("strike", new Layer("strike", .9f, 1.6f, 34) { Vary = .05f });
        // The narrows by day. A gull is far, and one looks up for it. The oar speaks once for every stroke, and the wet rope for every pull.
        // The mornings of Tokowa and Yunomori. The axe is the only thing of the village without colors that carries as far as the gate.
        On("axe-splits", new Layer("axe_split", 1.5f, 13, 200) { Vary = .03f, Clear = true }); On("rake-draws", new Layer("rake_sand", 1, 5, 50) { Vary = .05f, Clear = true }); On("snow-dug", new Layer("snow_shovel", 1.3f, 6, 80) { Vary = .05f }); On("snow-lands", new Layer("snow_lands", 1, 4.5f, 50) { Vary = .06f }); On("snow-hisses", new Layer("snow_hisses", 1.5f, 6, 60) { Vary = .05f }); On("net-lifted", new Layer("hands_pour", .7f, 2, 20) { Pitch = 1.15f, Vary = .06f });
        On("birds-rise", new Layer("colony_up", 1.25f, 15, 320) { Vary = .03f, Priority = 4 });
        On("gull", new Layer("gull", .8f, 26, 330) { Vary = .05f, Dull = 5200 }); On("scull", new Layer("scull", 1, 2, 24) { Vary = .05f }); On("rope-wet", new Layer("rope_wet", .9f, 2, 45) { Vary = .06f });
        // In a small boat at night. Everything that pours is close and on one side, so that one knows where the ladles are without looking.
        On("ladle-dips", new Layer("ladle_dips", .55f, 1.8f, 26) { Vary = .06f }); On("ladle-pours", new Layer("ladle_pours", 1, 2.4f, 40) { Vary = .05f, Priority = 4, Clear = true }); On("hands-pour", new Layer("hands_pour", .8f, 1.8f, 30) { Vary = .06f, Priority = 3 });
        On("ladle-wrested", new Layer("ladle_wrested", 1, 3, 40) { Vary = .04f, Priority = 5, Hush = .4f }); On("hand-slips", new Layer("hand_slips", 1, 2.4f, 36) { Vary = .05f, Priority = 4 }); On("water-stirs", new Layer("hand_slips", .9f, 5, 60) { Pitch = .72f, Vary = .05f, Priority = 4, Clear = true });
        On("bail-fills", new Layer("bail_fills", .7f) { Close = true, Vary = .05f }); On("bail-throws", new Layer("bail_throws", .8f, 2.4f, 30) { Vary = .05f }); On("hull-creaks", new Layer("hull_creaks", .8f, 2, 24) { Vary = .08f }); On("oars", new Layer("oars", 1, 5, 90) { Vary = .05f, Priority = 4, Clear = true });
        On("rail-under", new Layer("rail_under", 1, 2, 30) { Priority = 5, Vary = .04f }); On("boat-sinks", new Layer("boat_sinks", 1) { Close = true, Priority = 5, Hush = 1 }); On("boat-rises", new Layer("boat_rises", 1, 5, 80) { Priority = 5, Clear = true });
        // The end of his winter: everything that has hung in the castle comes down at once.
        On("icefall", new Layer("icefall", 1, 12, 160) { Priority = 5, Clear = true, Hush = .8f }, new Layer("sub", .7f, 8, 60) { After = .62f, Dry = true, Priority = 4 });
        // The court of the castle: one takes things out of a moment that has stood still.
        On("still-arrow", new Layer("still_lets_go", .8f, 1.5f, 24) { Vary = .06f, Priority = 4 }); On("still-fingers", new Layer("still_fingers", .8f, 1.5f, 24) { Priority = 4 }); On("still-stone", new Layer("still_stone", .95f, 2, 40) { Priority = 4 }); On("stone-lands", new Layer("stone_lands", 1, 3, 60) { Priority = 5 }, new Layer("sub", .45f, 3, 24) { Dry = true });
        // The temple that drowned: one voice after the other falls out of the choir, a wooden fish, and what breathes below the bell.
        On("temple-voice", new Layer("temple_voice", .8f, 6, 90) { Clear = true, Priority = 4, Vary = .02f }); On("temple-breath", new Layer("temple_breath", 1, 7, 110) { Priority = 5, Clear = true, Hush = .35f });
        On("temple-drum", new Layer("temple_drum", .85f, 3, 60) { Vary = .02f, Priority = 4 }); On("temple-drum-under", new Layer("temple_drum_under", .9f, 5, 80) { Vary = .02f, Priority = 4 });
        // Under the hill of roots: what grows while one looks away, a cut into something alive, and the beat in the ground.
        // One finds it by ear alone: the wood that stretches says how near, and the crack in it says where.
        On("roots-grow", new Layer("roots_grow", 1, 3.2f, 36) { Vary = .06f, Priority = 4, Clear = true }, new Layer("twig", 1, 3.2f, 36) { After = .38f, Pitch = .62f, Vary = .08f, Priority = 4, Clear = true }, new Layer("twig", .7f, 3.2f, 36) { After = 1.05f, Pitch = .74f, Vary = .08f, Priority = 3, Clear = true }); On("roots-cut", new Layer("roots_cut", 1, 3, 30) { Vary = .02f, Priority = 4, Hush = .5f }); On("roots-beat", new Layer("roots_beat", .8f, 3, 40) { Dry = true, Vary = .02f, Priority = 3 });
        // The woman on the rainy road.
        On("lick", new Layer("lick", .9f, 1.8f, 18) { Vary = .08f }); On("stone-low", new Layer("stone", .7f, 2, 30) { Pitch = .55f, Vary = .02f, Dull = 1800 }, new Layer("sub", .3f, 2, 20)); On("water", new Layer("splash", .55f, 3, 50) { Pitch = .75f, Vary = .06f });
        // Water in a hall in which one speaks low, and a wet rope that is untied.
        On("scoop", new Layer("scoop", .9f, 1.8f, 20) { Vary = .04f }); On("pour", new Layer("pour", .9f, 1.8f, 24) { Vary = .03f }); On("rope", new Layer("salt_straps", .9f, 2, 20) { Pitch = .8f, Vary = .06f }, new Layer("temple_lift", .5f, 2, 20) { Pitch = 1.3f });
        On("wet-drag", new Layer("wet_drag", 1, 2.5f, 34) { Vary = .06f, Priority = 4 }); On("cloth-breathes", new Layer("cloth_breathes", .9f, 1.2f, 10) { Vary = .02f, Priority = 5, Clear = true, Hush = .6f, After = .1f });
        // Somebody walks behind one in the snow, in shoes that are lighter than one's own. One is never quite sure.
        On("step-behind", new Layer("foot_snow", .42f, 1.6f, 16) { Pitch = 1.14f, Vary = .05f, Dull = 2600 });
        // By day. Two cranes that answer each other over the water, a sow that warns once before she comes, and a hind that tells all the others.
        On("crane", new Layer("crane_call", .8f, 16, 340) { Vary = .02f, Dull = 5200, Priority = 3 }, new Layer("crane_call", .5f, 16, 340) { Pitch = 1.09f, Vary = .02f, Dull = 4600, After = .82f });
        On("ice", new Layer("ice_grow", 1, 2, 24) { Vary = .05f }, new Layer("ice_chip", .3f, 2, 20) { After = .16f, Pitch = 1.3f }); On("mud-pull", new Layer("mud_holds", 1, 2.5f, 20) { Priority = 4 }); On("mud-yields", new Layer("mud_yields", 1, 2.5f, 24) { Priority = 4 }); On("boar-huff", new Layer("boar_huff", 1, 5, 60) { Priority = 4, Vary = .05f, Hush = .4f }); On("boar-squeal", new Layer("boar_squeal", 1.1f, 5, 90) { Priority = 3, Vary = .06f }); On("boar-hoof", new Layer("boar_hoof", .85f, 3.5f, 45) { Vary = .06f });
        On("hind-bark", new Layer("hind_bark", .8f, 14, 220) { Priority = 3, Vary = .04f, Dull = 5000 });
        // Who comes in the dark. Each has a rhythm of its own and a place of its own between low and high, so that one knows it before one sees it, also behind one's back.
        // One wooden foot and an umbrella that shivers after it. A dead soldier in iron: low, then a ring. Wet cloth that is dragged, and drips.
        On("comes-kasa", new Layer("geta", 1, 3.5f, 50) { Vary = .03f, Priority = 4, Clear = true }, new Layer("ring_flap", .8f, 3.5f, 40) { After = .10f, Pitch = 1.25f, Priority = 3, Clear = true });
        On("comes-iron", new Layer("spear_foot", 1, 3.5f, 50) { Vary = .03f, Priority = 4, Clear = true }, new Layer("steel_click", .9f, 3.5f, 40) { After = .13f, Pitch = .82f, Priority = 3, Clear = true }, new Layer("steel_click", .6f, 3.5f, 40) { After = .27f, Pitch = 1.05f, Priority = 3, Clear = true });
        On("comes-wet", new Layer("wet_drag", 1, 3.5f, 50) { Vary = .05f, Priority = 4, Clear = true }, new Layer("drip", .9f, 3.5f, 40) { After = .34f, Priority = 3, Clear = true }, new Layer("drip", .6f, 3.5f, 40) { After = .52f, Pitch = .85f, Priority = 3, Clear = true });
        // Straw, a long rustle. A doll: three quick feet that weigh nothing. Paper with a fire in it. And two flat wet feet, with a breath.
        On("comes-straw", new Layer("straw_turn", 1, 4, 50) { Pitch = 1.3f, Vary = .05f, Priority = 4, Clear = true }, new Layer("straw", 1, 4, 40) { Priority = 3, Clear = true });
        On("comes-doll", new Layer("foot_small", 1, 5, 50) { Pitch = 1.7f, Priority = 4, Clear = true }, new Layer("foot_small", 1, 5, 50) { After = .11f, Pitch = 1.85f, Priority = 4, Clear = true }, new Layer("foot_small", 1, 5, 50) { After = .21f, Pitch = 1.75f, Priority = 4, Clear = true }, new Layer("wood_tap", .5f, 5, 40) { After = .30f, Pitch = 2.2f, Priority = 3, Clear = true });
        On("comes-lamp", new Layer("embers", 1, 5, 50) { Pitch = 1.3f, Vary = .05f, Priority = 4, Clear = true }, new Layer("embers", 1, 5, 50) { After = .03f, Pitch = 1.1f, Priority = 4, Clear = true }, new Layer("paper", 1, 5, 40) { After = .05f, Pitch = .85f, Priority = 4, Clear = true }, new Layer("burn", .16f, 5, 40) { Pitch = 1.7f, Priority = 3, Clear = true });
        On("comes-kappa", new Layer("kappa_foot", 1, 4, 50) { Pitch = .72f, Vary = .04f, Priority = 4, Clear = true }, new Layer("kappa_foot", .85f, 4, 50) { After = .24f, Pitch = .66f, Priority = 4, Clear = true }, new Layer("kappa_breath", .5f, 4, 30) { After = .46f, Priority = 3, Clear = true });
        // From inside, on a gate as thick as a hand.
        On("knock-gate", new Layer("gate_knock", 1, 4, 46) { Priority = 4, Vary = .03f, Dull = 2600 });
        On("tall-fan", new Layer("tall_fan", .8f, 3, 50) { Vary = .03f, Priority = 3 });
        // On the roads by day: steps in straw, the runner whom one hears before one sees him, and what carries two sacks of salt.
        On("road-foot", new Layer("foot_dirt", .7f, 2.2f, 18) { Vary = .12f }); On("runner-foot", new Layer("foot_dirt", .9f, 2.6f, 44) { Vary = .1f, Pitch = .9f }); On("runner-bell", new Layer("runner_bell", 1, 8, 110) { Vary = .02f, Clear = true }); On("salt-straps", new Layer("salt_straps", .5f, 1.2f, 14) { Vary = .06f });
        On("temple-lift", new Layer("temple_lift", .6f, 2.5f, 40) { Vary = .02f, Priority = 3 });
        // The one that listens, on the inland road. One reads it by ear, so each of these is plain from where it matters: the breath from twenty metres, the roll from the top of the slope.
        On("nozuchi-open", new Layer("noz_open", .9f, 3, 36) { Vary = .05f, Priority = 4 }); On("nozuchi-sniff", new Layer("noz_sniff", 1, 4, 44) { Vary = .04f, Priority = 5, Clear = true }); On("nozuchi-roar", new Layer("noz_roar", 1, 5, 90) { Vary = .05f, Priority = 5, Hush = .5f }, new Layer("sub", .4f, 4, 30) { Dry = true });
        On("nozuchi-curl", new Layer("noz_curl", .9f, 3, 36) { Vary = .05f, Priority = 4 }); On("nozuchi-roll", new Layer("noz_roll", 1, 5, 90) { Vary = .06f, Priority = 5 }); On("nozuchi-crash", new Layer("noz_crash", 1, 7, 140) { Priority = 5, Hush = .7f }, new Layer("sub", .8f, 5, 50) { Dry = true, Priority = 5 });
        On("nozuchi-moan", new Layer("noz_moan", .9f, 4, 50) { Vary = .03f, Priority = 4 }); On("nozuchi-crawl", new Layer("noz_crawl", .9f, 3, 32) { Vary = .06f }); On("nozuchi-sleep", new Layer("noz_sleep", .8f, 2.5f, 26) { Vary = .03f }); On("nozuchi-knock", new Layer("noz_knock", 1, 6, 120) { Vary = .01f, Clear = true, Priority = 4 });
        // The whale of Amagaura. Her breath goes over the whole bay, her call through the rock one stands on.
        On("whale-breath", new Layer("whale_breath", 1, 42, 620) { Dull = 1900, Vary = .03f, Priority = 4, Clear = true }); On("whale-breath-small", new Layer("whale_breath_small", 1, 34, 480) { Dull = 2300, Vary = .04f, Priority = 4, Clear = true }); On("whale-bones", new Layer("whale_bones", 1, 7, 90) { Vary = .05f });
        On("whale-call", new Layer("whale_call", 1, 34, 420) { Vary = .02f, Priority = 4, Clear = true, Hush = .45f }); On("whale-answer", new Layer("whale_answer", 1, 34, 420) { Vary = .02f, Priority = 4, Clear = true, Hush = .5f }); On("ear-hum", new Layer("ear_hum", 1, 1.6f, 14) { Vary = 0, Clear = true });
        On("harp-wind", new Layer("harp_wind", 1, 12, 110) { Vary = 0, Clear = true }); On("harp-falls", new Layer("harp_falls", 1, 14, 260) { Priority = 4, Hush = .5f }); On("watch-clap", new Layer("clappers", 1, 18, 320) { Vary = .012f, Dull = 5200, Priority = 3 });
        On("splash", new Layer("splash", .9f, 3, 70) { Priority = 2, Vary = .1f });
        On("kappa-breath", new Layer("kappa_breath", .8f, 1.6f, 24) { Throat = true }); On("kappa-cry", new Layer("kappa_cry", .9f, 5, 110) { Throat = true, Priority = 3 }); On("kappa-scream", new Layer("kappa_scream", .95f, 5, 130) { Throat = true, Priority = 4, Hush = .4f });
        On("kappa-foot", new Layer("kappa_foot", .75f, 2.2f, 30) { Vary = .08f, Rest = .17f }); On("dish", new Layer("dish", .7f, 1.8f, 20) { Vary = .06f, Rest = .55f }); On("kappa-drag", new Layer("kappa_drag", .7f, 2, 28)); On("kappa-fill", new Layer("kappa_fill", .9f, 2.5f, 40) { Priority = 2 });
        foreach (string blow in new[] { "swipe", "reach", "leap", "sumo" }) On("kappa-" + blow, new Layer("kappa_" + blow, 1, 3.4f, 40) { Dry = true, Priority = 4, Vary = .03f, Hush = .3f });
        // The tanuki: a belly that is a small drum, two knocks close together, a puff of smoke, and a voice too small for somebody so round.
        On("pon", new Layer("tanuki_pon", 1, 6, 100) { Vary = .03f, Priority = 4, Clear = true });
        On("knock-twice", new Layer("bar_knock", .6f, 2, 34) { Pitch = 1.3f, Priority = 3 }, new Layer("bar_knock", .66f, 2, 34) { After = .24f, Pitch = 1.32f, Priority = 3 }); On("pon-puff", new Layer("tanuki_puff", .8f, 4, 45) { Priority = 3 }, new Layer("leaves", .5f, 3, 34) { Pitch = 1.3f, After = .12f });
        // The child in the silk house. It laughs in another room, and one must know in which.
        On("child-laughs", new Layer("child_laugh", 1, 5, 46) { Throat = true, Priority = 5, Vary = .02f, Clear = true }); On("child-cries", new Layer("child_cry", .8f, 3, 40) { Throat = true, Priority = 4, Vary = .02f });
        On("shoji", new Layer("shoji", .8f, 3, 40) { Vary = .04f });
        // An armour in which nobody is comes down piece by piece. The hat is the last that moves, and the spear the last that falls.
        On("sleeve-falls", new Layer("sleeve_falls", .8f, 3, 30) { Vary = .05f }); On("plates-fall", new Layer("plates_fall", 1, 5, 60) { Priority = 4, Vary = .03f }); On("hat-rolls", new Layer("hat_rolls", 1, 4.5f, 60) { Priority = 4, Vary = .02f, Clear = true }); On("spear-falls", new Layer("spear_falls", 1, 5, 60) { Priority = 4, Vary = .03f });
        On("hat-struck", new Layer("hat_struck", 1, 5, 70) { Priority = 4, Vary = .04f }); On("hat-water", new Layer("hat_water", 1, 5, 50) { Priority = 3, Vary = .05f });
        // What people do with their hands afterwards. Wood on wood carries over the water, a hoe does not carry over a field.
        On("mallet", new Layer("mallet_board", 1, 9, 130) { Vary = .03f, Dull = 3200 }); On("hoe", new Layer("hoe", .8f, 4, 46) { Vary = .05f }); On("door-shuts", new Layer("door_shuts", .9f, 5, 60) { Vary = .02f, Clear = true }); On("door-opens", new Layer("door_opens", .8f, 5, 60) { Vary = .02f, Clear = true });
        On("patter", new Layer("foot_small", 1, 5, 36) { Vary = .08f, Priority = 3 }); On("patter-earth", new Layer("foot_small", 1, 4, 30) { Pitch = .85f, Dull = 900, Vary = .08f, Priority = 3 }); On("ball", new Layer("silk_ball", .7f, 2.5f, 30) { Vary = .05f });
        On("yip", new Layer("tanuki_yip", 1, 6, 80) { Throat = true, Priority = 3 });
        On("kappa-whine", new Layer("kappa_whine", .8f, 3, 50) { Throat = true }); On("kappa-step", new Layer("splash", .3f, 2, 24) { Pitch = 1.25f }, new Layer("ape_step", .4f, 2, 24) { Pitch = 1.4f });
        On("kappa-fall", new Layer("slam_hit", .7f, 3, 60) { Pitch = 1.25f, Priority = 3 }, new Layer("splash", .5f, 3, 40) { After = .03f });
        // It walks on the hour of the night when nothing else walks. One must be able to count its steps.
        On("geta", new Layer("geta", .95f, 4, 46) { Vary = .035f, Priority = 3, Dull = 3600 }); On("walker-gasp", new Layer("walker_gasp", .8f, 3, 40) { Priority = 3 });
    }
}
