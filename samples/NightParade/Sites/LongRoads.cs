using MantisProject.Blade;
using MantisProject.Hounds;
using static MantisProject.Exact;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>What meets one on the long roads by night: see <see cref="Nights"/>. It is no place on the map, so it is always asked.</summary>
    private static readonly Site LongRoads = new("longroads")
    {
        // The head in the hub is made beside the game as soon as it begins, wherever one is.
        At = () => Roadside.On(Roadside.Pass, 0), Ahead = 1e6f, Parts = () => Folk.Likeness.Ahead("wheel", default, false).Concat(AskersShape.Ahead()),
        Tick = w => Nights.Of(w).Tick(), Forget = Nights.Forget, Draw = Nights.Draw, Handles = w => Nights.Of(w).Wheel.Handles().Concat(Nights.Of(w).Three.Handles()).Concat(Nights.Of(w).Moku.Handles()), Mouth = (w, text) => text == Askers.Sold ? Nights.Of(w).Moku.Head : Blade.Wheel.Said(text) ? Nights.Of(w).Wheel.Pose.Hub : Askers.By(text) is >= 0 and var who && Nights.Of(w).Three.Mood != Blade.Asks.Away ? Nights.Of(w).Three.Men[who].Head : null,
        // longroads:drill, :follow, :post or :fight: the armour without an army on the road to the coast. :walk stands there before it has come, and :home is with it beside the marsh. :wheel comes down the pass road, and :wheel-lies has fallen over. :ask are the three who would like the sword, and :ask-fight, -dark, -beaten, -mourn and -rice are what may come of it. :sold is one of them by day at the salt pans, and :sold-dead is the same after a death.
        Stage = (w, words) =>
        {
            if (words[1].StartsWith("sold")) { w.Facts["road.three"] = words[1] == "sold" ? "rice" : "dead"; var from = Coast.SaltYard.On(.9f, 0, 9.4f); var on = Sold.Seat(1) - from; return (from, Math.Atan2(-on.X, -on.Z)); }
            bool wheel = words[1].StartsWith("wheel"); int road = wheel ? Roadside.Pass : Roadside.Coast; float s = wheel ? Nights.Steep() : Nights.Piece(); var at = Roadside.On(road, s); var along = Roadside.On(road, s + 5) - at; double yaw = Math.Atan2(-along.X, -along.Z); foreach (string seen in (string[])["ridge", "momiji", "mill"]) w.Facts["seen." + seen] = "1";
            if (words[1] != "walk") w.Facts["road.stage"] = words[1]; return words[1] == "home" ? (Marsh.Middle + new System.Numerics.Vector3(41, 0, 3), Math.PI / 2) : (at, yaw);
        },
    };
}
