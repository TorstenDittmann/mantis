using MantisProject.Yokai;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The house to let behind the gardens of Momiji, and what looks out of its paper doors. Yokai. No place of its own on the map.</summary>
    private static readonly Site PaperHouse = new("let")
    {
        At = () => Yokai.PaperHouse.Home.At, Reach = 320, Open = Yokai.PaperHouse.Clear, Bare = Yokai.PaperHouse.Trodden, Tick = PaperEyes.Step, Forget = PaperEyes.Forget, Handles = PaperEyes.Handles_, Lid = PaperEyes.Lid, Stage = PaperEyes.Stage, Draw = PaperPicture.Draw, Parts = PaperPicture.Parts,
    };
}
