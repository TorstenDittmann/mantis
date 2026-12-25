// Exercise the built CLI from an independent project without a display or web workload.
// Usage: dotnet run tests/project-smoke.cs
// CI headless: Create and edit a game outside the engine
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

string[] unset = ["DISPLAY", "WAYLAND_DISPLAY", "MANTIS_ROOT"];

return await Check.Run(() =>
{
    using var scratch = new RenderProbe.Scratch("Mantis smoke ");
    var work = scratch.Path;
    string Invoke(int code, params object[] args)
    {
        var result = Command.Run("dotnet", [Repo.Cli, .. args], work, timeout: TimeSpan.FromSeconds(180), unset: unset);
        Check.That(result.Code == code, (string.Join(' ', args), result.Code, result.Output, result.Error));
        return code == 2 ? result.Error : result.Output;
    }
    JsonNode Json(params object[] args) => JsonNode.Parse(Invoke(0, args))!;
    JsonNode Different(params object[] args) => JsonNode.Parse(Invoke(1, args))!;
    string Refused(params object[] args) => Invoke(2, args);

    var project = Path.Combine(work, "Duck Patrol");
    string before = Path.Combine(work, "before.json"), after = Path.Combine(work, "after.json");
    Check.Equal("Duck Patrol", (string?)Json("new", project)["title"]);
    var source = Path.Combine(project, "Game.cs");
    var original = File.ReadAllText(source);
    Refused("new", project, "--title", "Replacement");
    Check.That(Refused("new", project + " 2", "--template", "chess").Contains("third-person"), "The refusal names the templates");
    Refused("new", project + " 2", "--template");
    Check.Equal(original, File.ReadAllText(source));

    // Load a real embedded resource from a nested path, independently of the working directory.
    var manifest = Path.Combine(project, "Assets", "manifest.json");
    var assets = JsonNode.Parse(File.ReadAllText(manifest))!.AsObject();
    var model = Path.Combine(project, "Assets", "models", "boat badge.obj");
    Directory.CreateDirectory(Path.GetDirectoryName(model)!);
    File.WriteAllText(model, "v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3\n");
    if (assets["meshes"] is null)
        assets["meshes"] = new JsonObject();
    assets["meshes"]!["badge"] = "models/boat badge.obj";
    File.WriteAllText(manifest, assets.ToJsonString());
    var check = Json("check", "--project", project);
    Check.That(check["objects"]!.AsArray().Any(o => (string?)o == "duck-1"), check["objects"]);
    Check.That(check["assets"]!.AsArray().Any(a => (string?)(a!["id"] ?? a["Id"]) == "badge"), check["assets"]);

    object[] run = ["run", "--project", project, "--seed", 17, "--verify", "--expect-complete", "--save"];
    var first = Json([.. run, before]);
    Check.That((bool)first["verified"]! && (bool)first["completed"]! && (int)first["tick"]! == 210, first);
    var saved = File.ReadAllBytes(before);
    Check.That(original.Contains("RescueRange = 1"), "the template changed");
    File.WriteAllText(source, original.Replace("RescueRange = 1", "RescueRange = 2"));
    var second = Json([.. run, after]);
    Check.That((bool)second["verified"]! && (bool)second["completed"]! && !JsonNode.DeepEquals(second["build"], first["build"]), second);
    Refused([.. run, before]);
    Check.That(File.ReadAllBytes(before).AsSpan().SequenceEqual(saved), "a refused save changed the trace");

    var change = Different("compare", before, after)["difference"]!;
    Check.That((int)change["tick"]! == 15 && (string?)change["field"] == "rescued", change);
    Check.That(!(bool)Json("inspect", before, "duck-1", "--tick", 15)["fields"]!["rescued"]!, "rescued before the edit");
    Check.That((bool)Json("inspect", after, "duck-1", "--tick", 15)["fields"]!["rescued"]!, "not rescued after the edit");
    var frame = Json("step", "--from", after, "--tick", 13, "--by", 2);
    Check.That((int)frame["tick"]! == 15 && (string?)frame["events"]![0]!["event"]!["objectId"] == "duck-1", frame);
    var stopped = Json("run", "--project", project, "--seed", 17, "--stop", "rescued");
    Check.That((int)stopped["tick"]! == 15 && JsonNode.DeepEquals(stopped["state"], frame["state"]), stopped);
    var review = Path.Combine(work, "review");
    var result = Json("review", before, after, "--out", review);
    Check.That((int)result["tick"]! == 15 && File.Exists(Path.Combine(review, "index.html")), result);
    Check.That(File.Exists(Path.Combine(review, ((string)result["pinned"]!).Split('?')[0])), result["pinned"]);

    // The hosts compile against the game. A game may use the names of types that they need.
    File.WriteAllText(Path.Combine(project, "Names.cs"), "namespace MantisProject;\npublic enum Task { Fetch, Climb }\npublic sealed class Path;\npublic sealed class Settings;\n");
    Check.That((int)Json("export", "web", "--no-aot", "--out", Path.Combine(work, "names"), "--project", project)["files"]! > 0, "export with taken names");

    assets["meshes"]!["broken-hull"] = "models/missing.obj";
    File.WriteAllText(manifest, assets.ToJsonString());
    var destination = Path.Combine(work, "unpublished");
    foreach (var command in new object[][] { ["check"], ["export", "web", "--out", destination] })
    {
        var message = Refused([.. command, "--project", project]);
        Check.That(message.Contains("broken-hull") && message.Contains("models/missing.obj"), message);
        Check.That(!Path.Exists(destination), "a refused export wrote files");
    }
    Console.WriteLine("Independent project passed. Verified the rescue change at tick 15 and blocked a broken export.");
    return Task.CompletedTask;
});
