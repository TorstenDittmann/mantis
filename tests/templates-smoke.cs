// Create a project from every template with a menu. Its recorded run must finish, pause must hold the world still, and a player who comes back must continue where they left.
// Usage: dotnet run tests/templates-smoke.cs -- [TEMPLATE...]
// CI headless: Create, run, pause and continue a project from every template
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using System.Xml.Linq;
using Mantis.TestSupport;

string[] templates = args.Length > 0 ? args : ["first-person", "third-person", "platformer", "top-down", "driving"];
return await Check.Run(() =>
{
    using var scratch = new RenderProbe.Scratch("mantis-templates-");
    foreach (string template in templates)
    {
        var project = new GameProject(Path.Combine(scratch.Path, template));
        const string title = "A \"quoted\" {title}";
        var created = project.Json("new", project.Folder, "--template", template, "--title", title);
        Check.Equal(title, (string?)created["title"]);
        Check.Equal(template, (string?)created["template"]);
        foreach (string file in (string[])["AGENTS.md", "README.md", "Game.csproj", ".gitignore", ".mcp.json", ".codex/config.toml", "Assets/manifest.json"])
            Check.That(File.Exists(Path.Combine(project.Folder, file)), $"{template} has no {file}");
        Check.That(Directory.EnumerateFiles(Path.Combine(project.Folder, "Assets"), "*", SearchOption.AllDirectories).Count() == 1, "Templates come without asset files");
        Check.That(!File.Exists(Path.Combine(project.Folder, "kit.txt")), "The list of shared files belongs to the engine");
        string readme = File.ReadAllText(Path.Combine(project.Folder, "README.md"));
        Check.That(readme.Contains("## Try it"), $"{template}: agents look for \"Try it\" in the README");

        var result = project.Json("run", "--verify", "--expect-complete");
        Check.That((bool)result["succeeded"]! && (bool)result["verified"]!, result);
        Check.That(readme.Contains($"tick {result["tick"]}"), $"{template}: the README names another length than tick {result["tick"]}");

        // Play it as a host does, with a profile in memory.
        string probe = Directory.CreateDirectory(Path.Combine(scratch.Path, template + "-probe")).FullName;
        new XElement("Project", new XAttribute("Sdk", "Microsoft.NET.Sdk"),
            new XElement("PropertyGroup", new XElement("OutputType", "Exe"), new XElement("TargetFramework", Repo.TargetFramework), new XElement("ImplicitUsings", "enable"), new XElement("Nullable", "enable"),
                // Desktop and web hosts run without reflection in the serializer.
                new XElement("JsonSerializerIsReflectionEnabledByDefault", "false")),
            new XElement("ItemGroup", new XElement("ProjectReference", new XAttribute("Include", Path.Combine(project.Folder, "Game.csproj")))))
            .Save(Path.Combine(probe, "Probe.csproj"));
        File.WriteAllText(Path.Combine(probe, "Program.cs"), Probe);
        var played = Command.Run("dotnet", ["run", "-c", "Release", "--project", probe], probe, new Dictionary<string, string> { ["MANTIS_ROOT"] = Repo.Root }, timeout: TimeSpan.FromMinutes(4));
        Check.That(played.Code == 0, $"{template}\n{played.Output}\n{played.Error}");
        Console.WriteLine($"{template}: {played.Output.Trim()}");
    }
    return Task.CompletedTask;
});

partial class Program
{
    private const string Probe = """
        using MantisProject;
        using Mantis.Game;

        var store = new System.Collections.Concurrent.ConcurrentDictionary<string, string>();
        ProjectGame Open()
        {
            var game = new ProjectGame();
            game.Profile.OpenBrowser(key => store.GetValueOrDefault(key), (key, value) => store[key] = value);
            game.Reset();
            return game;
        }
        static string Object(ProjectGame game) => game.State.First().Value!.ToJsonString();
        static void Must(bool holds, string what) { if (!holds) throw new Exception(what); }

        // Play the recorded run as a host does, up to its pause.
        var game = Open();
        string start = Object(game);
        int sounds = 0;
        foreach (var entry in game.CommandReplay.Inputs)
        {
            while (game.Tick < entry.Tick - 1) game.StepCommand(default);
            game.StepCommand(entry.Input);
            foreach (var item in game.Events) if (game.SpatialSoundFor(item) != null) sounds++;
            game.Loops(new AudioLoops());
            if (game.Stage == Stage.Pause) break;
        }
        Must(sounds > 0, "No sound played");
        string paused = Object(game);
        Must(paused != start, "The recorded run does not move anything");
        for (int i = 0; i < 60; i++) game.StepCommand(default);
        Must(Object(game) == paused, "The world moves while the game is paused");
        game.StepCommand(new(Pressed: PlayerButtons.Crouch));
        Must(game.Stage == Stage.Play, "Back does not go on");

        // Somebody who comes back finds Continue as the first line.
        // Another thread writes the profile.
        Must(SpinWait.SpinUntil(() => store.Count > 0, 10000), "Pause does not save");
        var back = Open();
        back.StepCommand(new(Pressed: PlayerButtons.Jump));
        Must(back.Stage == Stage.Play && Object(back) != start, "Continue starts from the beginning");
        Must(game.State.First().Value is System.Text.Json.Nodes.JsonObject a && back.State.First().Value is System.Text.Json.Nodes.JsonObject b
            && Math.Abs((double)a["x"]! - (double)b["x"]!) < .1, "Continue starts somewhere else");
        Console.WriteLine($"{sounds} sounds, continued at {Object(back)}");
        """;
}
