// Export a new game with mantis export ios, for a phone and for the simulator, and run it in the simulator: the title, the
// recorded run, away to another app and back. Apple's tools send no touches, so tests/phone-smoke.cs tests those.
// .github/workflows/phones.yml runs it on a Mac with Xcode. It creates a simulator of its own and deletes it again.
// Usage: dotnet run tests/ios-smoke.cs -- [--out DIR] [--skip-device | --skip-simulator]
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Mantis.TestSupport;

return await Check.Run(() =>
{
    Check.That(OperatingSystem.IsMacOS(), "iOS apps need a Mac with Xcode");
    int at = Array.IndexOf(args, "--out");
    using var scratch = new RenderProbe.Scratch("mantis-ios-");
    string pictures = Directory.CreateDirectory(Path.GetFullPath(at >= 0 ? args[at + 1] : Path.Combine(scratch.Path, "pictures"))).FullName;
    var environment = new Dictionary<string, string> { ["MANTIS_ROOT"] = Repo.Root };
    string game = Path.Combine(scratch.Path, "Phone Test");
    JsonNode Mantis(params string[] line)
    {
        var (code, output, error) = Cli.Run(TimeSpan.FromMinutes(20), environment, line);
        Check.That(code == 0, (string.Join(' ', line), error, output));
        return JsonNode.Parse(output)!;
    }
    string Run(string file, params string[] line)
    {
        var (code, output, error) = Command.Run(file, line, timeout: TimeSpan.FromMinutes(6));
        Check.That(code == 0, (file, string.Join(' ', line), error, output));
        return output.Trim();
    }
    Mantis("new", game, "--template", "first-person", "--title", "Phone Test");
    // Nothing can touch the simulator, so here the title starts the game by itself after a while.
    string menu = Path.Combine(game, "Menu.cs"), source = File.ReadAllText(menu);
    const string turn = "        if (Stage != Stage.Play) Navigate(input);";
    Check.That(source.Contains(turn), "the menu of the template changed");
    File.WriteAllText(menu, source.Replace(turn, "        if (Stage == Stage.Title && ++_waited == 900) Navigate(new(Pressed: PlayerButtons.Jump));\n        else" + turn[7..])
        .Replace("    private int _focus,", "    private int _waited, _focus,"));
    if (!args.Contains("--skip-device"))
    {
        var device = Mantis("export", "ios", "--project", game, "--out", Path.Combine(scratch.Path, "device"));
        Console.WriteLine(device.ToJsonString());
        Large("device");
        string binary = Path.Combine(scratch.Path, "device", (string)device["entry"]!, "MantisApp");
        Check.That(Run("xcrun", "vtool", "-show-build", binary).Contains("platform IOS\n"), "the app is not for a phone");
        Check.That((string?)device["signed"] == "none", device);
    }
    if (args.Contains("--skip-simulator")) return Task.CompletedTask;

    var headless = Mantis("run", "--project", game, "--json");
    string target = RuntimeInformation.OSArchitecture == Architecture.Arm64 ? "iossimulator-arm64" : "iossimulator-x64";
    var export = Mantis("export", "ios", "--project", game, "--out", Path.Combine(scratch.Path, "app"), "--target", target);
    Console.WriteLine(export.ToJsonString());
    Check.That((string?)export["id"] == "com.example.phonetest" && (string?)export["signed"] == "none", export);
    Large("app");
    string app = Path.Combine(scratch.Path, "app", (string)export["entry"]!), id = (string)export["id"]!;

    string phone = Run("xcrun", ["simctl", "create", "Mantis test", .. Phone()]);
    try
    {
        Run("xcrun", "simctl", "bootstatus", phone, "-b");
        Run("xcrun", "simctl", "install", phone, app);
        using var reports = new PhoneReports("xcrun", ["simctl", "launch", "--console-pty", phone, id],
            new Dictionary<string, string> { ["SIMCTL_CHILD_MANTIS_REPORT_FRAMES"] = "10" });
        void Picture(string name)
        {
            string file = Path.Combine(pictures, name + ".png");
            Run("xcrun", "simctl", "io", phone, "screenshot", file);
            PhoneReports.HasPicture(Rgb.Load(file), name);
        }
        try
        {
            var first = reports.Until("the game draws its title", r => (string?)r["state"]?["game"]?["stage"] == "title" && (int)r["tick"]! > 60, 300);
            Console.WriteLine(first.ToJsonString());
            Check.That((string?)first["window"] == "ios" && ((string)first["driver"]!).Contains("metal", StringComparison.OrdinalIgnoreCase), first);
            Check.That((int)first["width"]! > (int)first["height"]!, "the game does not lie on its side");
            Check.Json(headless["state"]!.ToJsonString(), first["recorded"]!["state"]);
            Picture("title");
            // The device opens with the first sound, which is the one of the menu.
            var play = reports.Until("the game starts", r => (string?)r["state"]!["game"]!["stage"] == "play");
            Check.That((int)play["pauses"]! == 0 && (string?)play["audio"] == "coreaudio", play);
            Picture("play");

            Run("xcrun", "simctl", "launch", phone, "com.apple.Preferences");
            Thread.Sleep(3000);
            int left = (int)reports.Until("the last report", _ => true)["tick"]!;
            Thread.Sleep(4000);
            Check.That((int)reports.Until("the last report", _ => true)["tick"]! == left, "the game played on behind another app");
            // An app that runs comes to the front again.
            Run("xcrun", "simctl", "launch", phone, id);
            var back = reports.Until("the game comes back with its menu", r => (int)r["pauses"]! == 1 && (int)r["tick"]! > left && (string?)r["state"]!["game"]!["stage"] == "pause");
            Check.That((int)back["tick"]! < left + 400, $"the game caught up from tick {left} to {back["tick"]}");
            Check.That((string?)back["audio"] == "coreaudio", back);
            Picture("back");
            Console.WriteLine($"Played in the simulator: {back.ToJsonString()}");
        }
        catch
        {
            Command.Run("xcrun", ["simctl", "io", phone, "screenshot", Path.Combine(pictures, "failed.png")]);
            File.WriteAllText(Path.Combine(pictures, "log.txt"), reports.Log + "\n" + Command.Run("xcrun",
                ["simctl", "spawn", phone, "log", "show", "--last", "5m", "--predicate", "process == \"MantisApp\""]).Output);
            throw;
        }
    }
    finally
    {
        Command.Run("xcrun", ["simctl", "shutdown", phone]);
        Command.Run("xcrun", ["simctl", "delete", phone]);
    }

    return Task.CompletedTask;

    // What makes the app as large as it is.
    void Large(string folder)
    {
        foreach (var file in new DirectoryInfo(Path.Combine(scratch.Path, folder)).EnumerateFiles("*", SearchOption.AllDirectories).OrderByDescending(f => f.Length).Take(8))
            Console.WriteLine($"{file.Length / 1e6,8:0.0} MB {file.Name}");
    }

    // An iPhone that the newest installed iOS runs on, and that iOS. One that folds has two screens, and simctl would ask which.
    string[] Phone()
    {
        var runtime = JsonNode.Parse(Run("xcrun", "simctl", "list", "runtimes", "-j"))!["runtimes"]!.AsArray()
            .Where(r => (bool)r!["isAvailable"]! && ((string)r["name"]!).StartsWith("iOS", StringComparison.Ordinal) && Phones(r).Any())
            .MaxBy(r => Version.Parse((string)r!["version"]!))!;
        return [(string)Phones(runtime).First()!["identifier"]!, (string)runtime["identifier"]!];

        static IEnumerable<JsonNode?> Phones(JsonNode runtime) => (runtime["supportedDeviceTypes"]?.AsArray() ?? [])
            .Where(type => Regex.IsMatch((string?)type!["name"] ?? "", @"^iPhone \d+( Pro)?$"));
    }
});
