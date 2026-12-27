namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>Hot water in the snow above Yunomori, with nine monkeys in it. Hounds. Stages monkeys:close, :sits, :has with your purse, :pool with coins in the water.</summary>
    private static readonly Site Monkeys = new("monkeys")
    {
        At = () => Hounds.Astray.Monkeys.To, Reach = 290, Tick = Hounds.Monkeys.Tick, Handles = Hounds.Monkeys.Handles, Forget = Hounds.Monkeys.Forget, Draw = Hounds.Monkeys.Draw, Parts = Hounds.Monkeys.Parts, Stage = Hounds.Monkeys.Stage, Dig = Hounds.Monkeys.Dig, Warm = Hounds.Monkeys.Warm,
    };
}
