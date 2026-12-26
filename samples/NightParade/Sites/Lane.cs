namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>What goes on by day where people live. Folk. In the street of Momiji two who talk, and a mother with water and her daughter. On the beach of Amagaura two who talk, and one with two baskets on a pole. In Yunomori an old man with a broom, and a child.</summary>
    private static readonly Site Lane = new("street") { At = () => Homes.Momiji.On(28, 0), Reach = 260, Ahead = 200, Parts = Folk.Lane.Parts, Tick = Folk.Lane.Tick, Forget = Folk.Lane.Forget, Draw = Folk.Lane.Draw, Stage = Folk.Lane.Stage },
        Beach = new("beach") { At = () => Coast.Amagaura.On(0, 0, -32), Reach = 240, Ahead = 180, Parts = Folk.Beach.Parts, Tick = Folk.Beach.Tick, Forget = Folk.Beach.Forget, Draw = Folk.Beach.Draw, Stage = Folk.Beach.Stage },
        Snowed = new("snowed") { At = () => Pass.BathYard.On(12, -6), Reach = 240, Ahead = 180, Parts = Folk.Shovelled.Parts, Tick = Folk.Shovelled.Tick, Forget = Folk.Shovelled.Forget, Draw = Folk.Shovelled.Draw, Stage = Folk.Shovelled.Stage };
}
