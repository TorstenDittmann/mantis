// Make Oathbreaker's assets, which stay out of Git, and check the whole game on the CPU: its replay, its motion between
// ticks, a start from every place, and a player's way from the title to both endings.
// Usage: dotnet run tests/oathbreaker-prepared.cs
// CI motion (Oathbreaker): Prepare Oathbreaker, verify its replay and play it from the title to both endings
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using Mantis.TestSupport;

return await Check.Run(() =>
{
    var mantis = $"dotnet {Path.GetRelativePath(Repo.Root, Repo.Cli)}";
    Command.Steps(
        "dotnet run samples/Oathbreaker/Art/recipes.cs",
        $"{mantis} prepare --project samples/Oathbreaker",
        $"{mantis} run --project samples/Oathbreaker --verify",
        "dotnet run tests/smooth-motion-smoke.cs -- Oathbreaker",
        "dotnet run -c Release samples/Oathbreaker/Art/starts.cs",
        "dotnet run -c Release samples/Oathbreaker/Art/fight/arms.cs -- --check",
        "dotnet run -c Release samples/Oathbreaker/Art/foes/ears.cs",
        "dotnet run -c Release samples/Oathbreaker/Art/story/walk.cs -- down-brisk",
        "dotnet run -c Release samples/Oathbreaker/Art/story/walk.cs -- up-brisk .95 3");
    return Task.CompletedTask;
});
