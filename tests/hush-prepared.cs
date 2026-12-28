// Make Hush's assets, which stay out of Git, and check the whole game on the CPU: its recorded night, its rules, its
// motion between ticks and a start from every place.
// Usage: dotnet run tests/hush-prepared.cs
// CI adventures (Hush): Prepare Hush, play its recorded night, check its rules and start it in any order
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using Mantis.TestSupport;

return await Check.Run(() =>
{
    var mantis = $"dotnet {Path.GetRelativePath(Repo.Root, Repo.Cli)}";
    Command.Steps(
        "dotnet run samples/Hush/Art/forge.cs -- samples/Hush/Art",
        $"{mantis} prepare --project samples/Hush",
        "dotnet run tests/hush-smoke.cs -- --headless",
        "dotnet run tests/smooth-motion-smoke.cs -- Hush",
        "dotnet run -c Release samples/Hush/Art/starts.cs");
    return Task.CompletedTask;
});
