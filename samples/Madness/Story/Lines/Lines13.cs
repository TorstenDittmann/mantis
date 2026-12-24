using static MantisProject.Line;

namespace MantisProject;

/// <summary>What is said in chapter 13. Panic.</summary>
internal static class Lines13
{
    public static readonly Line Page = new("c13.page", "book", "Eight had got up from the snow at Lake's camp. Two men had accounted for four of them, and I have told nobody until now.\n\nI had been listening for the others all evening. I want it written down what I was afraid of, one hour before I knew better.");

    public static readonly Line
        Four = Of("c13.four", ("danforth", "[slowly] There they are. The other four."), ("danforth", "Like on the wall. No heads."), ("dyer", "[a long breath] They only wanted to go home."), ("dyer", "Whatever they were, Danforth, they were men.")),
        Slime = Of("c13.slime", ("danforth", "It's still wet."), ("danforth", "[rising] It's written something. It's written something on the wall!"), ("dyer", "Quietly."), ("danforth", "[a scream that breaks out of him]")),
        Voice = Of("c13.voice", ("shoggoth", "[piping over a wide range] Tekeli-li! Tekeli-li!"), ("danforth", "One's alive! One of them's alive!"), ("dyer", "Run.")) with { Loud = true },
        Hurt = Of("c13.hurt", ("danforth", "[running] It's slow! It must be hurt!"), ("dyer", "[running] Then why are the birds screaming?")),
        Birds = Of("c13.birds", ("dyer", "[hissing] Into the birds! Light down!")) with { Loud = true },
        Roof = Of("c13.roof", ("dyer", "[shouting] The roof! Bring it down!")) with { Loud = true },
        Torches = Of("c13.torches", ("dyer", "[shouting] Both torches! In its eyes!")) with { Loud = true },
        Look = Of("c13.look", ("danforth", "[no voice left] That's not..."), ("dyer", "Don't look at it! Run!")) with { Loud = true },
        Subway = Of("c13.subway", ("danforth", "[chanting, light, not himself] South Station Under. Washington Under."), ("danforth", "[chanting] Park Street Under. Kendall."), ("danforth", "[chanting] Central. Harvard."));
}
