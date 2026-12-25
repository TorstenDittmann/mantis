// Export a new game with mantis export android, install it on the emulator or phone that adb sees, and play it there with
// touches: from the title into the game, a walk with the stick, away to the home screen and back.
// .github/workflows/phones.yml runs it. It replaces an app of the same ID, com.example.phonetest.
// Usage: dotnet run tests/android-smoke.cs -- [--out DIR] [--target android-x64]
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Mantis.TestSupport;

return await Check.Run(() =>
{
    string Option(string name, string fallback) => Array.IndexOf(args, name) is >= 0 and var at && at + 1 < args.Length ? args[at + 1] : fallback;
    using var scratch = new RenderProbe.Scratch("mantis-android-");
    string pictures = Directory.CreateDirectory(Path.GetFullPath(Option("--out", Path.Combine(scratch.Path, "pictures")))).FullName;
    string target = Option("--target", "android-x64");
    var environment = new Dictionary<string, string> { ["MANTIS_ROOT"] = Repo.Root, ["MantisPhoneTest"] = "true" };
    string game = Path.Combine(scratch.Path, "Phone Test"), app = Path.Combine(scratch.Path, "app");
    JsonNode Mantis(params string[] line)
    {
        var (code, output, error) = Cli.Run(TimeSpan.FromMinutes(12), environment, line);
        Check.That(code == 0, (string.Join(' ', line), error, output));
        return JsonNode.Parse(output)!;
    }
    Mantis("new", game, "--template", "first-person", "--title", "Phone Test");
    var headless = Mantis("run", "--project", game, "--json");
    var export = Mantis("export", "android", "--project", game, "--out", app, "--target", target);
    Console.WriteLine(export.ToJsonString());
    Check.That((string?)export["id"] == "com.example.phonetest" && (string?)export["signed"] == "debug", export);
    Check.That(File.Exists(Path.Combine(app, (string)export["package"]!)), "there is no bundle for the store");

    string sdk = Environment.GetEnvironmentVariable("ANDROID_HOME") ?? throw new InvalidOperationException("Set ANDROID_HOME.");
    string adb = Path.Combine(sdk, "platform-tools", OperatingSystem.IsWindows() ? "adb.exe" : "adb"), id = (string)export["id"]!;
    string Adb(params string[] line)
    {
        var (code, output, error) = Command.Run(adb, line, timeout: TimeSpan.FromMinutes(4));
        Check.That(code == 0, (string.Join(' ', line), error, output));
        return output;
    }
    Rgb Picture(string name)
    {
        string file = Path.Combine(pictures, name + ".png");
        Adb("shell", "screencap", "-p", "/data/local/tmp/mantis.png");
        Adb("pull", "/data/local/tmp/mantis.png", file);
        return Rgb.Load(file);
    }
    Command.Run(adb, ["uninstall", id]);
    Adb("install", "-r", Path.Combine(app, (string)export["entry"]!));
    Adb("logcat", "-c");
    using var reports = new PhoneReports(adb, ["logcat", "-v", "raw", "Mantis:V", "AndroidRuntime:E", "DEBUG:V", "libc:F", "DOTNET:V", "monodroid:W", "*:S"]);
    void Launch() => Adb("shell", "am", "start", "-W", "-n", id + "/mantis.app.MainActivity", "--es", "MANTIS_REPORT_FRAMES", "3",
        // An emulator without a GPU needs a second for a full picture.
        "--es", "MANTIS_RENDER_SCALE", "0.5");
    try
    {
        Launch();
        var first = reports.Until("the game draws its title", r => (string?)r["state"]?["game"]?["stage"] == "title" && (int)r["tick"]! > 60, 300);
        Console.WriteLine(first.ToJsonString());
        Check.That((string?)first["window"] == "android" && ((string)first["driver"]!).Contains("vulkan", StringComparison.OrdinalIgnoreCase), first);
        Check.That((int)first["width"]! > (int)first["height"]!, "the game does not lie on its side");
        // The game's own replay ends in the same state as on this computer, in every last digit that the state shows.
        Check.Json(headless["state"]!.ToJsonString(), first["recorded"]!["state"]);
        Check.That((int)first["recorded"]!["tick"]! == (int)headless["tick"]!, first);
        PhoneReports.HasPicture(Picture("title"), "the title");

        // adb counts pixels of the display, which lies on its side like the game.
        var size = Regex.Matches(Adb("shell", "wm", "size"), @"(\d+)x(\d+)")[^1];
        int a = int.Parse(size.Groups[1].Value), b = int.Parse(size.Groups[2].Value);
        double width = Math.Max(a, b), height = Math.Min(a, b), dp = width * (double)first["scale"]! / (int)first["width"]!;
        double[] safe = [.. first["safe"]!.AsArray().Select(v => (double)v!)];
        void Swipe(double x, double y, double toX, double toY, int milliseconds) => Adb([ "shell", "input", "touchscreen", "swipe",
            .. new[] { x, y, toX, toY, milliseconds }.Select(v => Math.Round(v).ToString(CultureInfo.InvariantCulture))]);
        // The first button, Jump, is 76 by 72 units from the corner. It takes the first line of the title: Play.
        double jumpX = width * (1 - safe[2]) - 76 * dp, jumpY = height * (1 - safe[3]) - 72 * dp;
        Swipe(jumpX, jumpY, jumpX, jumpY, 400);
        var play = reports.Until("Jump starts the game", r => (string?)r["state"]!["game"]!["stage"] == "play");
        // The thumb goes left, away from the pillar ahead, and stays there until the game says that it walked.
        void Thumb(string what, double x) => Adb("shell", "input", "touchscreen", "motionevent", what,
            Math.Round(width * x).ToString(CultureInfo.InvariantCulture), Math.Round(height * .7).ToString(CultureInfo.InvariantCulture));
        Thumb("DOWN", .3);
        Thumb("MOVE", .2);
        double Way(JsonNode r) => Math.Abs((double)r["state"]!["hero"]!["x"]! - (double)play["state"]!["hero"]!["x"]!) +
            Math.Abs((double)r["state"]!["hero"]!["z"]! - (double)play["state"]!["hero"]!["z"]!);
        var walked = reports.Until("the stick walks", r => Way(r) > .5);
        Thumb("UP", .2);
        // The device opens with the first sound.
        Check.That((int)walked["pauses"]! == 0 && (string?)walked["audio"] == "aaudio", walked);
        PhoneReports.HasPicture(Picture("play"), "the game");

        Adb("shell", "input", "keyevent", "KEYCODE_HOME");
        Thread.Sleep(3000);
        int left = (int)reports.Until("the last report", _ => true)["tick"]!;
        Thread.Sleep(4000);
        Check.That((int)reports.Until("the last report", _ => true)["tick"]! == left, "the game played on behind the home screen");
        Launch();
        var back = reports.Until("the game comes back with its menu", r => (int)r["pauses"]! == 1 && (int)r["tick"]! > left && (string?)r["state"]!["game"]!["stage"] == "pause");
        Check.That((int)back["tick"]! < left + 400, $"the game caught up from tick {left} to {back["tick"]}");
        // Android can still show black when the first frame after the return is ready.
        reports.Until("the game draws on after a pause", r => (int)r["presented"]! > (int)back["presented"]!);
        PhoneReports.HasPicture(Picture("back"), "the game after a pause");
        Swipe(jumpX, jumpY, jumpX, jumpY, 400);
        reports.Until("Jump goes on", r => (string?)r["state"]!["game"]!["stage"] == "play");
        Console.WriteLine($"Played on {Adb("shell", "getprop", "ro.product.model").Trim()} with Android {Adb("shell", "getprop", "ro.build.version.release").Trim()}: {back.ToJsonString()}");
    }
    catch
    {
        try { Picture("failed"); }
        catch (Exception) { }
        File.WriteAllText(Path.Combine(pictures, "log.txt"), Command.Run(adb, ["logcat", "-d", "-t", "3000"]).Output);
        throw;
    }
    Adb("uninstall", id);
    return Task.CompletedTask;
});
