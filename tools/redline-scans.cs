#!/usr/bin/env dotnet
// Run from the repo root after building the Release CLI. Keep the hand-written
// runtime manifest for the Sculta cars and let Mantis prepare the CC0 scenes.
#:property PublishAot=false
using System.Diagnostics;
using System.Text.Json.Nodes;

const string root = "samples/Redline/";
const string project = root + "obj/Trackside";
const string source = root + "Art/Scans/";
const string installed = root + "Assets/Scans/";
bool check = args.Contains("--check");
Directory.CreateDirectory(project + "/Art");
File.Copy(root + "Game.csproj", project + "/Game.csproj", true);
File.Copy(source + "recipe.json", project + "/Art/prepare.json", true);
foreach (string path in Directory.EnumerateFiles(source, "*.glb"))
    File.Copy(path, project + "/Art/" + Path.GetFileName(path), true);
using var job = Process.Start(new ProcessStartInfo("dotnet",
    ["src/Mantis.Cli/bin/Release/net11.0/mantis.dll", "prepare", "--project", project])
    { UseShellExecute = false, RedirectStandardOutput = true })!;
string report = job.StandardOutput.ReadToEnd();
job.WaitForExit();
if (job.ExitCode != 0) throw new InvalidDataException(report);
const string prepared = project + "/Assets/";
var scenes = JsonNode.Parse(File.ReadAllText(prepared + "manifest.json"))!["scenes"]!.AsObject();
var manifest = JsonNode.Parse(File.ReadAllText(root + "Assets/manifest.json"))!["scenes"]!.AsObject();
if (!check) Directory.CreateDirectory(installed);
var current = new HashSet<string>();
foreach (var (key, path) in scenes)
{
    if (manifest[key]?.GetValue<string>() != $"Scans/{key}.glb")
        throw new InvalidDataException($"Register Scans/{key}.glb in the Redline manifest.");
    Install(prepared + path!.GetValue<string>(), key + ".glb");
}
foreach (string file in Directory.EnumerateFiles(prepared + "Prepared", "*.mtex"))
    Install(file, Path.GetFileName(file));
foreach (string file in Directory.EnumerateFiles(installed))
    if (!current.Contains(Path.GetFileName(file)))
        throw new InvalidDataException($"Review and remove superseded bake {file} before export.");
Console.WriteLine($"{scenes.Count} trackside scenes, {current.Count - scenes.Count} prepared maps.");

void Install(string path, string name)
{
    current.Add(name);
    string output = installed + name;
    if (!check) File.Copy(path, output, true);
    else if (!File.ReadAllBytes(path).AsSpan().SequenceEqual(File.ReadAllBytes(output)))
        throw new InvalidDataException($"Regenerate {output}.");
}
