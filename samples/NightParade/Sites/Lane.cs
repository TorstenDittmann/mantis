namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>What goes on by day where people live. Folk. In the street of Momiji two who talk, and a mother with water and her daughter. On the beach of Amagaura two who talk, and one with two baskets on a pole. In Yunomori an old man with a broom, and a child.</summary>
    private static readonly Site Lane = new("street") { At = () => Homes.Momiji.On(28, 0), Reach = 260, Ahead = 200, Parts = Folk.Lane.Parts, Tick = Folk.Lane.Tick, Forget = Folk.Lane.Forget, Draw = Folk.Lane.Draw, Stage = Folk.Lane.Stage },
        Beach = new("beach") { At = () => Coast.Amagaura.On(0, 0, -32), Reach = 240, Ahead = 180, Parts = Folk.Beach.Parts, Tick = Folk.Beach.Tick, Forget = Folk.Beach.Forget, Draw = Folk.Beach.Draw, Stage = Folk.Beach.Stage },
        // The tenth basket of Tokowa, and what became of it.
        Tenth_ = new("tenth") { At = () => White.Yard.On(0, 0), Reach = 170, Ahead = 220, Parts = Folk.Baskets.Parts, Draw = Folk.Baskets.Draw },
        // What Amagaura shows of those who ask for a ladle.
        Emptied = new("bailed") { At = () => Coast.Amagaura.On(0, 0, -20), Reach = 330, Ahead = 220, Parts = Folk.Bailed.Parts, Tick = Folk.Bailed.Tick, Forget = Folk.Bailed.Forget, Draw = Folk.Bailed.Draw, Stage = Folk.Bailed.Stage },
        // What Momiji shows of the great ape, from the road on.
        Marked = new("marked") { At = () => Homes.Momiji.On(59, 0), Reach = 230, Ahead = 220, Parts = Folk.Marked.Parts, Draw = Folk.Marked.Draw, Stage = Folk.Marked.Stage },
        // What it shows of the pond, at the channel in the street, and of the light on the road to the mill.
        Waded = new("waded") { At = () => Homes.Momiji.On(40, 0), Reach = 180, Ahead = 200, Parts = Folk.Waded.Parts, Tick = Folk.Waded.Tick, Forget = Folk.Waded.Forget, Draw = Folk.Waded.Draw, Stage = Folk.Waded.Stage },
        Dimmed = new("dimmed") { At = () => Yokai.Walker.At(100), Reach = 300, Ahead = 220, Parts = Folk.Dimmed.Parts, Draw = Folk.Dimmed.Draw, Stage = Folk.Dimmed.Stage },
        // What it shows of the house to let, in the paper of its windows.
        Pasted = new("pasted") { At = () => Homes.Momiji.On(33, 0), Reach = 200, Ahead = 200, Parts = Folk.Pasted.Parts, Draw = Folk.Pasted.Draw, Stage = Folk.Pasted.Stage },
        // The yard of the monastery by day, before and after the one on the roof. LongWind draws them, this is only the place to look from.
        Argued = new("argued") { At = () => Homes.LongWind.Home.At, Stage = Folk.Argued.Stage },
        Snowed = new("snowed") { At = () => Pass.BathYard.On(12, -6), Reach = 240, Ahead = 180, Parts = Folk.Shovelled.Parts, Tick = Folk.Shovelled.Tick, Forget = Folk.Shovelled.Forget, Draw = Folk.Shovelled.Draw, Stage = Folk.Shovelled.Stage },
        // Before anybody bathes: eggs in the hot brook, and a man with a spade in the snow.
        Mornings = new("mornings") { At = () => Pass.BathYard.On(20, -15), Reach = 240, Ahead = 180, Parts = Folk.Mornings.Parts, Draw = Folk.Mornings.Draw, Tick = Folk.Mornings.Tick, Handles = Folk.Mornings.Handles, Stage = Folk.Mornings.Stage },
        // At night a man cooks noodles beside the gate of Momiji, as soon as nobody fears the ape.
        Noodles = new("noodles") { At = () => Folk.Noodles.Middle, Reach = 200, Ahead = 220, Parts = Folk.Noodles.Parts, Solids = Folk.Noodles.Solids, Tick = Folk.Noodles.Tick, Handles = Folk.Noodles.Handles, Draw = Folk.Noodles.Draw, Stage = Folk.Noodles.Stage },
        // What people do there since a great contract has come to its end.
        Bowed = new("bowed") { At = () => Great.Shrine.Middle, Reach = 110, Ahead = 180, Parts = Folk.Answers.OrchardParts, Draw = Folk.Answers.Orchard },
        Sacks = new("sacks") { At = () => Homes.Homestead.Mill.At, Reach = 130, Ahead = 180, Parts = Folk.Answers.MillParts, Draw = Folk.Answers.Mill };
}
