using MantisProject.Yokai;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>What goes on before the miller's door, in the evening of the contract and in all evenings after it. Yokai.</summary>
    private static readonly Site MillHouse = new("millhouse")
    {
        At = () => MillPond.Middle, Reach = 170, Tick = Yokai.MillHouse.Tick, Forget = Yokai.MillHouse.Forget, Mouth = Yokai.MillHouse.Mouth, Stage = Yokai.MillHouse.Stage, Draw = MillHousePicture.Draw, Parts = MillHousePicture.Parts, Ahead = 300,
    };
}
