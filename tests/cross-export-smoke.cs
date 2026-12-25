// Export every desktop target from one Linux machine, for a Game project and for Picket, a game-owned host, and
// check each archive's layout: executables for the right CPU, wgpu-native per runtime, the game's own native
// libraries, asset packs with valid hashes, the macOS app bundle with its icon and Info.plist, and a universal
// launcher whose two signed slices each start their own architecture's folder. With a Vulkan driver and Xvfb it
// also runs the Linux exports: the game must read its assets from the packs, and the exported Picket must accept
// its own arguments and give the checkout's command hash. Needs NuGet and GitHub access for the runtime packs and
// wgpu-native.
// Usage: dotnet run tests/cross-export-smoke.cs [-- --run]
// CI export -- --run: Export every desktop target from Linux, check the archives and run the Linux build from asset packs
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Buffers.Binary;
using System.Formats.Tar;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Mantis.Game;
using Mantis.TestSupport;

bool run = args.Contains("--run");
string[] unset = ["MANTIS_ROOT"];

return await Check.Run(() =>
{
    using var scratch = new RenderProbe.Scratch("Mantis cross export ");
    string work = scratch.Path;
    string Invoke(params object[] arguments)
    {
        var result = Command.Run("dotnet", [Repo.Cli, .. arguments], work, timeout: TimeSpan.FromMinutes(20), unset: unset);
        Check.That(result.Code == 0, (string.Join(' ', arguments), result.Code, result.Output, result.Error));
        return result.Output;
    }

    string project = Path.Combine(work, "Lantern Run");
    Invoke("new", project);
    // The title reports where the assets came from and the vertex count of a mesh in the town group.
    string game = Path.Combine(project, "Game.cs");
    File.WriteAllText(game, File.ReadAllText(game).Replace("public override string Title => \"Lantern Run\";",
        "public override string Title => Probe.Text;\n    private static class Probe { internal static readonly string Text = Read(); " +
        "static string Read() { var a = Assets.Load(typeof(ProjectGame).Assembly); return a.Source + \":\" + a.LoadGroup(\"town\").Wait().Mesh(\"hut\").Vertices.Length; } }"));
    Check.That(File.ReadAllText(game).Contains("Probe.Text"), "the template title changed");
    string assets = Path.Combine(project, "Assets");
    Directory.CreateDirectory(Path.Combine(assets, "town"));
    File.WriteAllText(Path.Combine(assets, "town", "hut.obj"), "v 0 0 0\nv 1 0 0\nv 0 1 0\nv 0 0 1\nf 1 2 3\nf 1 2 4\n");
    var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(assets, "manifest.json")))!.AsObject();
    manifest["meshes"] = new JsonObject { ["hut"] = "town/hut.obj" };
    File.WriteAllText(Path.Combine(assets, "manifest.json"), manifest.ToJsonString());
    WriteLicenses(project);
    File.WriteAllText(Path.Combine(assets, "packs.json"), """{ "groups": { "town": ["town/"] } }""");
    foreach (var (rid, file) in new[] { ("win-x64", "store_api.dll"), ("linux-x64", "libstore_api.so"),
                 ("osx-arm64", "libstore_api.dylib"), ("osx-x64", "libstore_api.dylib") })
    {
        Directory.CreateDirectory(Path.Combine(project, "Native", rid));
        File.WriteAllText(Path.Combine(project, "Native", rid, file), rid);
    }
    var pixels = new byte[256 * 256 * 4];
    pixels.AsSpan().Fill(200);
    File.WriteAllBytes(Path.Combine(project, "icon.png"), PngWriter.Encode(256, 256, pixels));
    string log = Path.Combine(work, "signed.log");
    File.WriteAllText(Path.Combine(project, "sign.sh"), $"#!/bin/sh\necho \"$MANTIS_EXPORT_TARGET $MANTIS_EXPORT_BUNDLE_ID\" >> '{log}'\n");
    if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(Path.Combine(project, "sign.sh"), (UnixFileMode)0b111_101_101);
    string csproj = Path.Combine(project, "Game.csproj");
    File.WriteAllText(csproj, File.ReadAllText(csproj).Replace("</PropertyGroup>", """
            <Product>Lantern Run</Product>
            <Version>1.2.3-beta</Version>
            <MantisDirectXCompiler>true</MantisDirectXCompiler>
            <MantisBundleId>dev.example.lantern</MantisBundleId>
            <MantisIcon>icon.png</MantisIcon>
            <MantisSignHook>sign.sh</MantisSignHook>
          </PropertyGroup>
        """));

    // The headless check loads every group from the embedded resources and labels the group's assets.
    var check = JsonNode.Parse(Invoke("check", "--project", project))!;
    Check.Equal("embedded:6", (string?)check["scenario"]);
    Check.That(check["assets"]!.AsArray().Any(a => (string?)a!["Id"] == "hut" && (string?)a["Group"] == "town"), check["assets"]);

    string output = Path.Combine(work, "out");
    var export = JsonNode.Parse(Invoke("export", "desktop", "--project", project, "--out", output, "--target", "all", "--archive"))!;
    Check.Equal("packs", (string?)export["assets"]);
    Check.Equal("1.2.3-beta", (string?)export["version"]);
    var targets = export["targets"]!.AsArray().Select(t => (string)t!["target"]!).ToArray();
    Check.Equal("win-x64,linux-x64,linux-arm64,osx-arm64,osx-x64,osx", string.Join(',', targets));
    Check.Equal(string.Join('\n', targets.Select(t => t + " dev.example.lantern")), File.ReadAllText(log).Trim());

    CheckArchives(export, output, "Lantern Run", "dev.example.lantern", "1.2.3", "Desktop", assets);

    // A game-owned host: Picket runs its own loop on LoopHost from an ordinary executable project. The same
    // export gives it the same layout, naming, icon, version, signing hook, native libraries and packs.
    string owned = Path.Combine(work, "owned");
    string picket = Path.Combine(owned, "Picket");
    CopySample(Path.Combine(Repo.Root, "samples", "Picket"), picket);
    // Outside the checkout, the sample needs the engine's build settings and absolute references.
    File.Copy(Path.Combine(Repo.Root, "Directory.Build.props"), Path.Combine(owned, "Directory.Build.props"));
    string picketProject = Path.Combine(picket, "Picket.csproj");
    File.WriteAllText(picketProject, File.ReadAllText(picketProject)
        .Replace("../../src/", Repo.Root.Replace('\\', '/') + "/src/", StringComparison.Ordinal)
        .Replace("</PropertyGroup>", """
            <Product>Picket</Product>
            <Version>0.4.0</Version>
            <MantisBundleId>dev.example.picket</MantisBundleId>
            <MantisIcon>icon.png</MantisIcon>
            <MantisSignHook>sign.sh</MantisSignHook>
          </PropertyGroup>
        """));
    string picketAssets = Path.Combine(picket, "Assets");
    Directory.CreateDirectory(Path.Combine(picketAssets, "town"));
    File.Copy(Path.Combine(assets, "town", "hut.obj"), Path.Combine(picketAssets, "town", "hut.obj"));
    WriteLicenses(picket);
    File.WriteAllText(Path.Combine(picketAssets, "packs.json"), """{ "groups": { "town": ["town/"] } }""");
    foreach (string rid in new[] { "win-x64", "linux-x64", "osx-arm64", "osx-x64" })
        CopySample(Path.Combine(project, "Native", rid), Path.Combine(picket, "Native", rid));
    File.Copy(Path.Combine(project, "icon.png"), Path.Combine(picket, "icon.png"));
    string picketLog = Path.Combine(work, "picket-signed.log");
    File.WriteAllText(Path.Combine(picket, "sign.sh"), $"#!/bin/sh\necho \"$MANTIS_EXPORT_TARGET $MANTIS_EXPORT_BUNDLE_ID\" >> '{picketLog}'\n");
    if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(Path.Combine(picket, "sign.sh"), (UnixFileMode)0b111_101_101);

    string picketOutput = Path.Combine(work, "picket-out");
    var picketExport = JsonNode.Parse(Invoke("export", "desktop", "--project", picket, "--out", picketOutput, "--target", "all", "--archive"))!;
    Check.Equal("packs", (string?)picketExport["assets"]);
    Check.Equal("Picket", (string?)picketExport["name"]);
    Check.Equal("0.4.0", (string?)picketExport["version"]);
    Check.Equal(string.Join(',', targets), string.Join(',', picketExport["targets"]!.AsArray().Select(t => (string)t!["target"]!)));
    Check.Equal(string.Join('\n', targets.Select(t => t + " dev.example.picket")), File.ReadAllText(picketLog).Trim());
    CheckArchives(picketExport, picketOutput, "Picket", "dev.example.picket", "0.4.0", "Picket", picketAssets);
    Console.WriteLine($"Exported the game-owned Picket host for {targets.Length} targets and checked each archive.");

    // Run the Linux export when a Vulkan driver is available. The game must read its assets from the packs.
    bool display = File.Exists("/usr/bin/xvfb-run") && Directory.Exists("/usr/share/vulkan/icd.d");
    if (run || display)
    {
        string exe = Path.Combine(output, "linux-x64", "Lantern Run");
        string png = Path.Combine(work, "packed.png");
        var result = Command.Run("xvfb-run", ["-a", exe, "capture", "--out", png], work, timeout: TimeSpan.FromMinutes(3));
        Check.That(result.Code == 0, result);
        Check.Equal("packs:6", (string?)JsonNode.Parse(result.Output)!["scenario"]);
        Console.WriteLine("Ran the Linux export from its asset packs.");
        RunPicket(Path.Combine(picketOutput, "linux-x64", "Picket"), work);
    }
    else Console.WriteLine("Skipped running the Linux export: no Vulkan driver or Xvfb.");
    Console.WriteLine($"Exported {targets.Length} targets from {Environment.OSVersion.Platform} and checked each archive.");
    return Task.CompletedTask;
});

// The packs hold exactly the project's Assets/ files, split by group, each with its SHA-256. Each archive has the
// game's executable for its CPU, wgpu-native, native libraries, notices, and on macOS the app bundle.
static void CheckArchives(JsonNode export, string output, string name, string bundle, string shortVersion, string host, string assets)
{
    var expected = Directory.GetFiles(assets, "*", SearchOption.AllDirectories)
        .ToDictionary(f => Path.GetRelativePath(assets, f).Replace('\\', '/'), f => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(f))));
    void Packs(Func<string, byte[]> read, string where)
    {
        var core = AssetPack.ReadTable(read("assets/core.mpak"));
        var town = AssetPack.ReadTable(read("assets/town.mpak"));
        Check.Equal("town/hut.obj", string.Join(',', town.Entries.Select(e => e.Path)));
        var all = core.Entries.Concat(town.Entries).ToDictionary(e => e.Path, e => e.Hash);
        Check.That(all.Count == expected.Count && all.All(e => expected.GetValueOrDefault(e.Key) == e.Value), (where, all, expected));
    }

    void Licenses(Dictionary<string, (byte[] Data, int Mode)> archive, string root)
    {
        foreach (string file in new[] { "Assets/fonts/ui-OFL.txt", "Art/story/OFL.txt" })
            Check.Equal(file, System.Text.Encoding.UTF8.GetString(archive[root + "licenses/" + file].Data));
        Check.Equal(2, archive.Keys.Count(k => k.StartsWith(root + "licenses/A", StringComparison.Ordinal) && !k.EndsWith('/')));
    }

    var archives = export["targets"]!.AsArray().ToDictionary(t => (string)t!["target"]!, t => Path.Combine(output, (string)t!["archive"]!));
    foreach (string target in new[] { "win-x64" })
    {
        var zip = Zip(archives[target]);
        string root = name + "/";
        Check.Equal(0x8664, Pe(zip[root + name + ".exe"].Data));
        Check.Equal(0x8664, Pe(zip[root + "runtimes/win-x64/native/wgpu_native.dll"].Data));
        // Only the first game asks for Microsoft's shader compiler.
        bool compiler = host == "Desktop";
        Check.Equal(compiler, zip.ContainsKey(root + "dxcompiler.dll"));
        Check.Equal(compiler, zip.ContainsKey(root + "licenses/directx-shader-compiler.txt"));
        if (compiler) Check.Equal(0x8664, Pe(zip[root + "dxcompiler.dll"].Data));
        Check.Equal("win-x64", System.Text.Encoding.UTF8.GetString(zip[root + "store_api.dll"].Data));
        Check.That(zip.ContainsKey(root + "licenses/DOTNET.txt") && zip.ContainsKey(root + "licenses/wgpu-native.txt"), zip.Keys);
        Packs(p => zip[root + p].Data, target);
        Licenses(zip, root);
    }
    foreach (var (target, machine) in new[] { ("linux-x64", 0x3e), ("linux-arm64", 0xb7) })
    {
        var tar = Tar(archives[target]);
        string root = name + "/";
        var exe = tar[root + name];
        Check.Equal(machine, Elf(exe.Data));
        Check.That((exe.Mode & 0b001_001_001) == 0b001_001_001, $"{target} executable mode {Convert.ToString(exe.Mode, 8)}");
        Check.Equal(machine, Elf(tar[root + $"runtimes/{target}/native/libwgpu_native.so"].Data));
        Check.Equal(target == "linux-x64", tar.ContainsKey(root + "libstore_api.so"));
        Packs(p => tar[root + p].Data, target);
        Licenses(tar, root);
    }
    const int Arm = 0x0100000c, Intel = 0x01000007;
    foreach (var (target, cpu) in new[] { ("osx-arm64", Arm), ("osx-x64", Intel), ("osx", 0) })
    {
        var zip = Zip(archives[target]);
        string contents = name + ".app/Contents/";
        var plist = System.Text.Encoding.UTF8.GetString(zip[contents + "Info.plist"].Data);
        foreach (string entry in new[] { $"<key>CFBundleExecutable</key>\n  <string>{name}</string>",
                     $"<key>CFBundleIdentifier</key>\n  <string>{bundle}</string>",
                     $"<key>CFBundleShortVersionString</key>\n  <string>{shortVersion}</string>",
                     $"<key>CFBundleIconFile</key>\n  <string>{name}.icns</string>" })
            Check.That(plist.Contains(entry), (target, entry, plist));
        Check.Equal("APPL????", System.Text.Encoding.ASCII.GetString(zip[contents + "PkgInfo"].Data));
        var icon = zip[contents + $"Resources/{name}.icns"].Data;
        Check.Equal("icnsic08", System.Text.Encoding.ASCII.GetString(icon, 0, 4) + System.Text.Encoding.ASCII.GetString(icon, 8, 4));
        Check.That(zip.ContainsKey(contents + "Resources/licenses/DOTNET.txt"), zip.Keys);
        Check.That(!zip.Keys.Any(k => k.StartsWith(contents + "MacOS/", StringComparison.Ordinal) && k.Contains("/licenses/")), "notices in Contents/MacOS");
        Packs(p => zip[contents + "Resources/" + p].Data, target);
        Licenses(zip, contents + "Resources/");
        var exe = zip[contents + "MacOS/" + name];
        Check.That((exe.Mode & 0b001_001_001) == 0b001_001_001, $"{target} executable mode {Convert.ToString(exe.Mode, 8)}");
        if (target != "osx")
        {
            Check.Equal(cpu, Signed(exe.Data, target));
            Check.Equal(cpu, MachCpu(zip[contents + $"MacOS/runtimes/{target}/native/libwgpu_native.dylib"].Data));
            Check.Equal(target, System.Text.Encoding.UTF8.GetString(zip[contents + "MacOS/libstore_api.dylib"].Data));
            continue;
        }
        // Universal: one fat launcher, each slice signed and pointing at its architecture's folder.
        var slices = Fat(exe.Data);
        Check.Equal(2, slices.Count);
        foreach (var (sliceCpu, slice) in slices)
        {
            string arch = sliceCpu == Arm ? "arm64" : "x64";
            Check.Equal(sliceCpu, Signed(slice, "osx " + arch));
            Check.That(slice.AsSpan().IndexOf(System.Text.Encoding.UTF8.GetBytes($"{arch}/{host}.dll\0")) > 0, $"{arch} slice path");
            string folder = contents + $"MacOS/{arch}/";
            Check.That(zip.ContainsKey(folder + host + ".dll") && !zip.ContainsKey(folder + host), $"{arch} folder");
            Check.Equal(sliceCpu, MachCpu(zip[folder + "libcoreclr.dylib"].Data));
            Check.Equal(sliceCpu, MachCpu(zip[folder + "libhostfxr.dylib"].Data));
            Check.Equal(sliceCpu, MachCpu(zip[folder + $"runtimes/osx-{arch}/native/libwgpu_native.dylib"].Data));
            Check.Equal("osx-" + arch, System.Text.Encoding.UTF8.GetString(zip[folder + "libstore_api.dylib"].Data));
        }
        Check.Equal(2, slices.Select(s => s.Cpu).Distinct().Count());
    }
}

// Run the exported Picket with its own arguments, headless and in a lockstep window, and compare both with the
// sample built in the checkout, as picket-smoke does. The window run must read its assets from the packs.
static void RunPicket(string exe, string work)
{
    var build = Command.Run("dotnet", ["build", Path.Combine(Repo.Root, "samples", "Picket"), "-c", "Release", "--nologo", "-v:q"],
        timeout: TimeSpan.FromMinutes(4));
    Check.That(build.Code == 0, build.Output + build.Error);
    string dll = Path.Combine(Repo.Root, "samples", "Picket", "bin", "Release", Repo.TargetFramework, "Picket.dll");
    var events = new JsonArray();
    void Add(int frame, JsonObject entry) { entry["frame"] = frame; events.Add(entry); }
    Add(0, new JsonObject { ["key"] = "W", ["down"] = true });
    Add(30, new JsonObject { ["key"] = "W", ["down"] = false });
    Add(31, new JsonObject { ["motion"] = new JsonArray(40, 0) });
    Add(32, new JsonObject { ["key"] = "Space", ["down"] = true });
    Add(33, new JsonObject { ["key"] = "Space", ["down"] = false });
    Add(34, new JsonObject { ["mouse"] = "Left", ["down"] = true });
    Add(35, new JsonObject { ["mouse"] = "Left", ["down"] = false });
    Add(36, new JsonObject { ["key"] = "Alpha3", ["down"] = true });
    Add(37, new JsonObject { ["key"] = "Alpha3", ["down"] = false });
    string script = Path.Combine(work, "picket-script.json");
    File.WriteAllText(script, events.ToJsonString());
    const int frames = 48;
    string icd = Environment.GetEnvironmentVariable("VK_DRIVER_FILES") is { Length: > 0 } set ? set
        : Directory.EnumerateFiles("/usr/share/vulkan/icd.d", "lvp_icd*.json").First();
    var environment = new Dictionary<string, string>
    {
        ["VK_DRIVER_FILES"] = icd, ["MANTIS_VIDEO_DRIVER"] = "x11", ["MANTIS_AUDIO_DRIVER"] = "none", ["XDG_RUNTIME_DIR"] = work
    };
    JsonNode Run(string file, params object[] args)
    {
        var result = Command.Run(file, args, work, environment, timeout: TimeSpan.FromMinutes(3));
        Check.That(result.Code == 0, (file, args, result.Output, result.Error));
        return JsonNode.Parse(result.Output.Trim().Split('\n')[^1])!;
    }
    var reference = Run("dotnet", dll, "headless", "--frames", frames, "--script", script);
    var headless = Run(exe, "headless", "--frames", frames, "--script", script);
    var window = Run("xvfb-run", "-a", exe, "play", "--lockstep", "--frames", frames, "--script", script, "--width", 320, "--height", 180);
    Check.That((int)reference["state"]!["presses"]!["jump"]! == 1 && (int)reference["state"]!["weapon"]! == 3, reference);
    foreach (var run in new[] { headless, window })
    {
        Check.Equal((string)reference["commandHash"]!, (string)run["commandHash"]!);
        Check.Json(reference["state"]!.ToJsonString(), run["state"]);
    }
    Check.Equal("packs", (string?)window["host"]!["assets"]);
    Check.Equal(frames, (int)window["host"]!["frames"]!);
    Console.WriteLine($"Ran the exported Picket from its asset packs with command hash {reference["commandHash"]}.");
}

static void CopySample(string source, string target)
{
    Directory.CreateDirectory(target);
    foreach (string file in Directory.GetFiles(source))
        File.Copy(file, Path.Combine(target, Path.GetFileName(file)));
    foreach (string directory in Directory.GetDirectories(source))
        if (Path.GetFileName(directory) is not ("bin" or "obj"))
            CopySample(directory, Path.Combine(target, Path.GetFileName(directory)));
}

// License texts ship from anywhere in Assets/, and from Art/ when they lie beside a font.
static void WriteLicenses(string project)
{
    foreach (string file in new[] { "Assets/fonts/ui-OFL.txt", "Assets/fonts/notes.txt", "Art/story/OFL.txt", "Art/story/title.woff2", "Art/pack/LICENSE.txt" })
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(project, file))!);
        File.WriteAllText(Path.Combine(project, file), file);
    }
}

static Dictionary<string, (byte[] Data, int Mode)> Zip(string path)
{
    using var archive = ZipFile.OpenRead(path);
    return archive.Entries.ToDictionary(e => e.FullName, e =>
    {
        using var stream = e.Open();
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return (copy.ToArray(), (e.ExternalAttributes >> 16) & 0xfff);
    });
}

static Dictionary<string, (byte[] Data, int Mode)> Tar(string path)
{
    var result = new Dictionary<string, (byte[], int)>();
    using var gzip = new GZipStream(File.OpenRead(path), CompressionMode.Decompress);
    using var reader = new TarReader(gzip);
    while (reader.GetNextEntry() is { } entry)
    {
        using var copy = new MemoryStream();
        entry.DataStream?.CopyTo(copy);
        result[entry.Name] = (copy.ToArray(), (int)entry.Mode);
    }
    return result;
}

static int Pe(byte[] data)
{
    Check.That(data[0] == 'M' && data[1] == 'Z', "not a PE file");
    int header = BitConverter.ToInt32(data, 0x3c);
    return BitConverter.ToUInt16(data, header + 4);
}

static int Elf(byte[] data)
{
    Check.That(data.AsSpan(0, 4).SequenceEqual((byte[])[0x7f, (byte)'E', (byte)'L', (byte)'F']), "not an ELF file");
    return BitConverter.ToUInt16(data, 18);
}

static int MachCpu(byte[] data)
{
    Check.Equal(0xfeedfacfu, BitConverter.ToUInt32(data, 0));
    return BitConverter.ToInt32(data, 4);
}

static List<(int Cpu, byte[] Data)> Fat(byte[] data)
{
    Check.Equal(0xcafebabeu, BinaryPrimitives.ReadUInt32BigEndian(data));
    int count = (int)BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(4));
    var slices = new List<(int, byte[])>();
    for (int i = 0; i < count; i++)
    {
        int at = 8 + 20 * i;
        int cpu = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(at));
        int offset = (int)BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(at + 8));
        int size = (int)BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(at + 12));
        Check.That(offset % 16384 == 0, "slice alignment");
        slices.Add((cpu, data.AsSpan(offset, size).ToArray()));
    }
    return slices;
}

// Check an embedded ad-hoc signature: every page hash in the code directory matches the file.
static int Signed(byte[] macho, string what)
{
    int cpu = MachCpu(macho);
    int commands = BitConverter.ToInt32(macho, 16);
    int at = 32, signature = -1, signatureSize = 0;
    for (int i = 0; i < commands; i++)
    {
        int command = BitConverter.ToInt32(macho, at), size = BitConverter.ToInt32(macho, at + 4);
        if (command == 0x1d) (signature, signatureSize) = (BitConverter.ToInt32(macho, at + 8), BitConverter.ToInt32(macho, at + 12));
        at += size;
    }
    Check.That(signature > 0, $"{what} has no code signature");
    var blob = macho.AsSpan(signature, signatureSize);
    Check.Equal(0xfade0cc0u, BinaryPrimitives.ReadUInt32BigEndian(blob));
    int blobs = (int)BinaryPrimitives.ReadUInt32BigEndian(blob[8..]);
    for (int i = 0; i < blobs; i++)
    {
        if (BinaryPrimitives.ReadUInt32BigEndian(blob[(12 + 8 * i)..]) != 0) continue;
        var directory = blob[(int)BinaryPrimitives.ReadUInt32BigEndian(blob[(16 + 8 * i)..])..];
        Check.Equal(0xfade0c02u, BinaryPrimitives.ReadUInt32BigEndian(directory));
        int hashes = (int)BinaryPrimitives.ReadUInt32BigEndian(directory[16..]);
        int pages = (int)BinaryPrimitives.ReadUInt32BigEndian(directory[28..]);
        int limit = (int)BinaryPrimitives.ReadUInt32BigEndian(directory[32..]);
        int hashSize = directory[36], hashType = directory[37], pageShift = directory[39];
        Check.That(hashType == 2 && hashSize == 32 && limit == signature, $"{what} code directory");
        int page = 1 << pageShift;
        for (int p = 0; p < pages; p++)
        {
            var actual = SHA256.HashData(macho.AsSpan(p * page, Math.Min(page, limit - p * page)));
            Check.That(actual.AsSpan().SequenceEqual(directory.Slice(hashes + p * 32, 32)), $"{what} page {p} hash");
        }
        return cpu;
    }
    throw new InvalidDataException($"{what} has no code directory");
}
