namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>
    /// The umbrella maker. Coast. Stages: umbrellas:see (whether it rains is a matter of the hour: @14.5 or @12.8), shake with the ladle in the hand, go when all of them leave, free afterwards,
    /// mine with one over your head. It is asked everywhere, because one of them goes with you.
    /// </summary>
    private static readonly Site Umbrellas = new("umbrellas")
    {
        At = () => Coast.Workshop.On(0, 0, 0), Ahead = float.PositiveInfinity, Parts = Coast.Workshop.Parts, Solids = Coast.Workshop.Solids, Tick = w => { Coast.Umbrellas.Of(w).Tick(w); Coast.Umbrellas.Of(w).Carried(w); }, Forget = w => Coast.Umbrellas.Of(w).Reset(), Handles = Coast.Umbrellas.Handles, Draw = (canvas, w) => Coast.Umbrellas.Of(w).Draw(canvas, w),
        Mouth = (w, text) => text.Contains("umbrella maker") ? Coast.Umbrellas.Of(w).Man + new System.Numerics.Vector3(0, 1.4f, 0) : null,
        Stage = (w, words) =>
        {
            w.Facts["umbrellas.stage"] = words[1]; if (words[1] is "free" or "mine") w.Facts["umbrellas"] = words[1] == "free" ? "free" : "helped"; if (words[1] == "mine") w.Facts["umbrella"] = "mine"; if (words[1] == "free") w.Facts["kasa"] = "home";
            return (words[1] == "shake" ? Coast.Workshop.On(-.6f, 0, .6f) : Coast.Workshop.On(2.2f, 0, 8.6f), 0);
        },
    };
}
