using static MantisProject.Line;

namespace MantisProject;

/// <summary>What is said in chapter 3. Wonder that turns to awe. The player is Gedney.</summary>
internal static class Lines03
{
    /// <summary>From Gedney's diary. Dyer finds it in chapter 10.</summary>
    public static readonly Line Page = new("c03.page", "diary", "Jan. 22. Dyer won't come. He says it's a ripple. So Lake has four planes, twelve of us and thirty-seven dogs, and nobody to tell him no.\n\nUp at four. Bored a hole at noon, more prints, bigger grins. Now there's snow ahead and he won't turn round. I don't want him to.\n\nW. Gedney, his book. If found, please return to Arkham, Mass.");

    public static readonly Line
        Range = Of("c03.range", ("carroll", "[slowly] That's not cloud."), ("lake", "[dictating, fast] Ten-five p.m. Have spied mountain range ahead, higher than any hitherto seen."), ("lake", "All peaks black, and bare of snow."), ("gedney", "[under his breath] Nobody's going to believe this.")),
        Peaks = Of("c03.peaks", ("lake", "[dictating] Highest must go over thirty-five thousand feet. Everest out of the running."), ("carroll", "There's something square up there."), ("lake", "Weathering."), ("carroll", "With corners?")),
        Down = Of("c03.down", ("moulton", "[shouting] She's icing! Hold on to something!")) with { Loud = true },
        Landed = Of("c03.landed", ("moulton", "[groaning] Has everybody got their teeth?"), ("gedney", "You're standing on my hand, Moulton."), ("lake", "[already outside, happy] Gentlemen! Come and look up!")),
        Whistle = Of("c03.whistle", ("whistle", "[four notes, whistled by Gedney]"), ("echo", "[the same four notes, from very far up, a little too late]"), ("moulton", "Who's that?"), ("gedney", "The wind. In those caves up there."), ("moulton", "[not quite joking] Polite sort of wind.")),
        Through = Of("c03.through", ("fowler", "[over the drill] Sandstone's done. This is lime."), ("fowler", "She's dropping. Hold her! She's dropping!")),
        Hole = Of("c03.hole", ("lake", "[breathless] Hollow. There's a cave under us!"), ("lake", "Gedney. You're the smallest."), ("gedney", "[dry] Always an honor, sir.")),
        Dark = Of("c03.dark", ("gedney", "[to himself] It's a cave. You like caves.")),
        Bones = Of("c03.bones", ("gedney", "[shouting up] Professor! It's packed with bones!"), ("lake", "[from above] What kind?"), ("gedney", "[laughing] All of them!")),
        Cut = Of("c03.cut", ("gedney", "[calling] This one's been cut. Clean through."), ("lake", "[from above] By what?"), ("gedney", "That's what I'm asking you.")),
        Echo = Of("c03.echo", ("whistle", "[four notes, whistled by Gedney to keep his courage up]"), ("echo", "[the four notes, from deep in the hollow]"), ("gedney", "[slowly] That's an echo."), ("gedney", "Echoes are quicker.")),
        Star = Of("c03.star", ("gedney", "[wondering] A star. Green. Five points."), ("gedney", "There are dots on it. In rows."), ("gedney", "[very quietly] Somebody counted something.")),
        Barrel = Of("c03.barrel", ("orrendorf", "[grunting] What is it? A barrel?"), ("gedney", "Barrels don't have fingers.")),
        Roof = Of("c03.roof", ("mills", "[screaming] The roof! Out! Out!")) with { Loud = true },
        Fourteen = Of("c03.fourteen", ("mills", "[calling] There's more back here. Thirteen more."), ("lake", "[hushed with joy] Vegetable or animal, I can't say."), ("watkins", "Do we have to bring them up?"), ("lake", "All of them."));
}
