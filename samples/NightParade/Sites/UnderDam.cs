using MantisProject.Yokai;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The house of the kappa under the hill behind the mill pond, and what comes to the miller's door for the sandals. Yokai. No place of its own on the map.</summary>
    private static readonly Site UnderDam = new("underdam")
    {
        At = () => MillPond.Middle, Reach = 110, Tick = Yokai.UnderDam.Tick, Forget = Yokai.UnderDam.Forget, Handles = Yokai.UnderDam.Handles, Asks = Yokai.UnderDam.Asks, Choices = Yokai.UnderDam.Choices, Hands = Yokai.UnderDam.Hands, Lid = Yokai.UnderDam.Lid, Water = Yokai.UnderDam.Water, Dives = Yokai.UnderDam.Dives,
        Mouth = Yokai.UnderDam.Mouth, Stage = Yokai.UnderDam.Stage, Draw = UnderDamPicture.Outside, Parts = UnderDamPicture.Parts, Ahead = 200,
    };
}
