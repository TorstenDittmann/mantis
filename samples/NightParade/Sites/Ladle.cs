using System.Numerics;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>
    /// What the contract "Lend me a ladle" puts on the coast, wherever one is. Stages: ladle:signs at the end of the pier, ladle:fight in the boat, ladle:rain when Nami has come, ladle:asks when their boat is there,
    /// and ladle:killed, bound and settled for what comes after. The hour does not matter for the night.
    /// </summary>
    private static readonly Site Ladle = new("ladle")
    {
        At = () => Island.Isle.Of("amagaura").At, Ahead = 240, Parts = Coast.Lend.Parts, Tick = w => { Coast.Lend.Bag(w); Coast.Lend.Rows(w); }, Forget = Coast.Lend.Forget, Handles = Coast.Lend.Hands_, Lid = Coast.Lend.Lid, Draw = Coast.Lend.Around,
        Mouth = (w, text) => text.Contains("says Isa") && w.Fact("ladle.asked") != "" && !Coast.Lend.Night(w) ? Coast.Neighbours.Of(w)["isa"].Feet + new Vector3(0, .85f, 0) : Coast.Lend.Night(w) && Coast.Skiff.Of(w) is { Aboard: true } boat ? text.Contains("says Isa") ? boat.To(new(-3, .9f, .4f)) : text.Contains("Nami") ? boat.To(new(0, .9f, -4)) : text.Contains("man in the bow") || text.Contains("they say") || text.Contains("one of them") ? boat.To(new(2.2f, .7f, 1.4f)) : null : null,
        Stage = (w, words) =>
        {
            string how = words[1]; (w.Facts["hunt.ape"], w.Facts["ape.name"], w.Facts["hunt.wake"], w.Facts["hunt.home"], w.Facts["hunt.mill"], w.Facts["hunt.night"], w.Facts["hunt.roads"], w.Facts["hunt.seat"], w.Facts["coast.seat"], w.Facts["coast.clap"], w.Facts["ladle.asked"], w.Facts["coast.lent"]) = ("settled", "Hihi", "none", "none", "settled", "none", "none", "none", "sat", "still", "1", "1");
            if (how != "signs") foreach (string sign in (string[])["rail", "nail", "open", "sixth"]) w.Facts["ladle.sign." + sign] = "1"; if (how != "signs") { w.Facts["ladle.name"] = "funayurei"; w.Facts["ladle.kasa"] = "1"; }
            if (how is "killed" or "bound" or "settled") { w.Facts["ladle.end"] = how; w.Facts["rest.ladle"] = "after"; } else if (how != "signs") { w.Facts["rest.ladle"] = "fight"; if (how != "fight") w.Facts["ladle.shown"] = how; }
            return (Coast.Skiff.Landing, Math.Atan2(Coast.Skiff.Landing.X - Coast.Amagaura.On(-3, 0, 60).X, Coast.Skiff.Landing.Z - Coast.Amagaura.On(-3, 0, 60).Z));
        },
    };
}
