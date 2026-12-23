namespace MantisProject;

/// <summary>
/// What the bodies do in a cutscene, as one hears it: a knee on stone, the plates of an arm, a breath. The gestures of a cutscene make no
/// sound by themselves, so this list follows them by hand. "step" is the ground under the feet.
/// </summary>
internal static class Foley
{
    internal readonly record struct Touch(string Scene, int At, string Who, string Family, float Volume, float Pitch = 1);

    public static readonly Touch[] All =
    [
        // The knight looks up at the castle.
        new("opening", 1342, "hero", "harness", .30f, .95f), new("opening", 1420, "hero", "exhale", .45f),
        // Down on a knee before the fire, and up again.
        new("rest", 40, "hero", "harness", .40f), new("rest", 64, "hero", "mail", .22f, .85f), new("rest", 86, "hero", "step", .75f, .74f), new("rest", 88, "hero", "harness", .45f, .88f), new("rest", 100, "hero", "exhale", .50f, .95f),
        new("rest", 222, "hero", "harness", .40f), new("rest", 238, "hero", "inhale", .35f), new("rest", 262, "hero", "mail", .20f, .9f), new("rest", 280, "hero", "step", .55f, .9f), new("rest", 284, "hero", "harness", .30f, 1.05f),
        // Ilie has not moved for a long time. His head comes up first, and much later the sword out of the snow.
        new("ilie", 226, "ilie", "harness", .30f, .84f), new("ilie", 238, "ilie", "inhale", .45f, .80f), new("ilie", 268, "ilie", "harness", .20f, .9f),
        new("ilie", 594, "ilie", "step_snow", .40f, 1.25f), new("ilie", 598, "ilie", "draw", .50f, .90f), new("ilie", 612, "ilie", "harness", .30f, .9f), new("ilie", 628, "ilie", "step_snow", .75f, .9f), new("ilie", 646, "ilie", "swing_light", .50f, .85f),
        new("ilie", 656, "ilie", "step_snow", .80f, .86f), new("ilie", 660, "ilie", "mail", .30f, .85f), new("ilie", 676, "ilie", "harness", .35f, .88f),
        // The lord lifts his head, leans over his sword, and stands.
        new("throne", 822, "radu", "feathers", .45f, .95f), new("throne", 868, "radu", "feathers", .70f, .88f), new("throne", 876, "radu", "step", .60f, .74f), new("throne", 884, "radu", "step", .50f, .70f), new("throne", 892, "radu", "banner", .35f, .8f),
        new("throne", 926, "radu", "feathers", .75f, .84f), new("throne", 968, "radu", "feathers", .40f, .92f),
        // His cloak folds, and then the whole bird of his shield opens behind his crown.
        new("throne", 1024, "radu", "feathers", .60f, .9f), new("throne", 1056, "radu", "cloak", 1, .84f), new("throne", 1068, "radu", "feathers", .80f, .9f), new("throne", 1074, "radu", "step", .60f, .72f),
        // The light reaches his face, and he breathes in as nobody here has done for a long time.
        new("dawn", 240, "radu", "feathers", .35f, .95f), new("dawn", 306, "radu", "inhale", .85f, .76f),
        // The blade before the face, as one greets a lord. Then over the head, and down.
        new("mercy", 206, "hero", "harness", .40f, .95f), new("mercy", 226, "hero", "draw", .20f, 1.12f), new("mercy", 296, "hero", "harness", .45f, .92f), new("mercy", 306, "hero", "inhale", .60f, .95f), new("mercy", 318, "hero", "mail", .25f, .85f),
        new("mercy", 362, "hero", "effort", .45f, .95f), new("mercy", 373, "hero", "step", .70f, .82f), new("mercy", 376, "hero", "harness", .50f, .9f), new("mercy", 448, "hero", "exhale", .60f, .9f), new("mercy", 462, "hero", "harness", .30f), new("mercy", 468, "hero", "step", .40f, .95f),
        // He kneels down beside him.
        new("sun", 186, "hero", "harness", .40f), new("sun", 206, "hero", "mail", .25f, .85f), new("sun", 224, "hero", "step", .80f, .74f), new("sun", 227, "hero", "harness", .50f, .88f), new("sun", 262, "hero", "exhale", .60f, .9f)
    ];
}
