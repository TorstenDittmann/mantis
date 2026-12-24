using static MantisProject.Line;

namespace MantisProject;

/// <summary>What is said in chapter 10. Someone lives here.</summary>
internal static class Lines10
{
    public static readonly Line Page = new("c10.page", "book", "By eight that evening we knew who had built the city, and what had built it for them, and that they had all gone down to a black sea under the hills when the ice came.\n\nOne of their tunnels lay a quarter of a mile away. We had light for four hours.\n\nWe could have gone home.");

    public static readonly Line
        Smell = Of("c10.smell", ("danforth", "Do you smell that?"), ("dyer", "No."), ("danforth", "Petrol."), ("dyer", "[after a pause] Put out your torch.")),
        Tracks = Of("c10.tracks", ("danforth", "[whispering] Something's been dragged here."), ("danforth", "Two lines. Like runners.")),
        Tin = Of("c10.tin", ("danforth", "[a breath] What was that?"), ("dyer", "A tin."), ("danforth", "Who kicked it?")),
        Camp = Of("c10.camp", ("dyer", "Tins. Matches. A burnt patch."), ("danforth", "They got lost too."), ("danforth", "They sat here and got lost, like us.")),
        Sketch = Of("c10.sketch", ("dyer", "It's our paper."), ("danforth", "Gedney couldn't draw a cat."), ("danforth", "[in spite of himself] This is beautiful.")),
        /// <summary>What Gedney had in his pockets lies in a row, see <see cref="Finds"/>.</summary>
        Pockets = Of("c10.pockets", ("dyer", "Somebody's turned out his pockets."), ("danforth", "[very quietly] Longest first.")),
        Tower = Of("c10.tower", ("dyer", "A round place. One way up, one down.")),
        Sledges = Of("c10.sledges", ("danforth", "The three sledges."), ("dyer", "Look at the knots. Better than ours.")),
        Gedney = Of("c10.gedney", ("dyer", "Don't look, Danforth."), ("danforth", "[dully] And Juno."), ("dyer", "They put plaster on his neck."), ("danforth", "Why would they do that?"), ("dyer", "[very quietly] So he would keep.")),
        Diary = Of("c10.diary", ("dyer", "His diary."), ("dyer", "Somebody's put it back in his pocket.")),
        Ramp = Of("c10.ramp", ("danforth", "[shouting] On the ramp! Two of them!")) with { Loud = true },
        Down = Of("c10.down", ("danforth", "That's four."), ("dyer", "I asked you not to count."), ("danforth", "Eight got up. Where are the other four?"));
}
