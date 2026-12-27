using MantisProject.Yokai;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The silk house once somebody has bought it, and whoever has always lived in its back room. Yokai. No place of its own on the map.</summary>
    private static readonly Site Count = new("count")
    {
        At = () => SilkHouse.Home.At, Reach = 320, Tick = CountToTen.Step, Forget = CountToTen.Forget, Handles = CountToTen.Handles_, Mouth = CountToTen.Mouth, Lid = CountToTen.Lid, Stage = CountToTen.Stage, Draw = CountPicture.Draw, Parts = CountPicture.Parts,
    };
}
