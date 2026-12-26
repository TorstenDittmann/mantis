using MantisProject.Yokai;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The woman on the rainy road, who reads footprints. Yokai. No place on the map: a pool south of the road between the thousand steps and the silk house.</summary>
    private static readonly Site WetWoman = new("wetwoman")
    {
        At = () => Yokai.WetWoman.Middle, Reach = 260, Open = Yokai.WetWoman.Opens, Bare = Yokai.WetWoman.Tended, Tick = Yokai.WetWoman.Step, Forget = Yokai.WetWoman.Forget, Handles = Yokai.WetWoman.Handles, Lid = Yokai.WetWoman.Lid, Stage = Yokai.WetWoman.Stage, Mouth = Yokai.WetWoman.Mouth, Draw = WetWomanPicture.Draw, Parts = WetWomanPicture.Parts, Ahead = 420,
    };
}
