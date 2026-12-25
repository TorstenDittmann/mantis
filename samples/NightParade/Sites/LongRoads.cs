using MantisProject.Blade;
using MantisProject.Hounds;
using static MantisProject.Exact;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>What meets one on the long roads by night: see <see cref="Nights"/>. It is no place on the map, so it is always asked.</summary>
    private static readonly Site LongRoads = new("longroads")
    {
        Tick = w => Nights.Of(w).Tick(), Forget = Nights.Forget, Draw = Nights.Draw,
        // longroads:drill, :follow, :post or :fight: the armour without an army on the road to the coast. :walk stands there before it has come, and :home is with it beside the marsh.
        Stage = (w, words) =>
        {
            var at = Roadside.On(Roadside.Coast, Nights.Piece()); var along = Roadside.On(Roadside.Coast, Nights.Piece() + 5) - at; double yaw = Math.Atan2(-along.X, -along.Z); foreach (string seen in (string[])["ridge", "momiji", "mill"]) w.Facts["seen." + seen] = "1";
            if (words[1] != "walk") w.Facts["road.stage"] = words[1]; return words[1] == "home" ? (Marsh.Middle + new System.Numerics.Vector3(41, 0, 3), Math.PI / 2) : (at, yaw);
        },
    };
}
