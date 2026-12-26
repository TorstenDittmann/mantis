namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>Smoke by day and a fire by night, which one sees from the roads round Momiji.</summary>
    private static readonly Site Beacons = new("beacons") { At = () => Homes.Beacons.First, Draw = Homes.Beacons.Draw, Parts = Homes.Beacons.Parts, Ahead = 9999, Solids = Homes.Beacons.Solids, Open = Homes.Beacons.Open, Bare = p => Homes.Beacons.Stands(p, 0), Stage = Homes.Beacons.Stage };
}
