// Make the assets of At the Mountains of Madness, which stay out of Git, and check the whole game on the CPU: its replay,
// a start from every type, all fourteen chapters from start to end, what the hosts rehearse behind the title, and a save at every beat.
// Usage: dotnet run tests/madness-prepared.cs
// CI motion (Madness): Prepare At the Mountains of Madness, verify its replay and play all fourteen chapters
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using Mantis.TestSupport;

return await Check.Run(() =>
{
    var mantis = $"dotnet {Path.GetRelativePath(Repo.Root, Repo.Cli)}";
    Command.Steps(
        "dotnet run samples/Madness/Art/recipes.cs",
        $"{mantis} prepare --project samples/Madness",
        "dotnet run samples/Madness/Art/recipes.cs -- packs",
        "dotnet build samples/Madness -c Release -v q",
        // Builds the headless host, which the replay below only finds and does not make.
        $"{mantis} run --project samples/Madness --until 1");
    // These need nothing from each other.
    Parallel.Invoke(
        () => Command.Steps($"{mantis} run --project samples/Madness --verify --no-build"),
        () => Command.Steps("dotnet run -c Release samples/Madness/Art/starts.cs"),
        () => Command.Steps("dotnet run -c Release samples/Madness/Art/play.cs"));
    // Each of these fills the memory of a small machine.
    Command.Steps("dotnet run -c Release samples/Madness/Art/rehearse.cs", "dotnet run -c Release samples/Madness/Art/story/saves.cs");
    return Task.CompletedTask;
});
