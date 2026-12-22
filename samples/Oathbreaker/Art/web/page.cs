#!/usr/bin/env dotnet
#:property PublishAot=false
// Export the game for the browser and hang its own curtain in front of it.
//   dotnet run --file samples/Oathbreaker/Art/web/page.cs -- <out folder> [further options of mantis export web]
using System.Diagnostics;
using System.Runtime.CompilerServices;

static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;
string web = Here(), project = Path.GetFullPath(Path.Combine(web, "../..")), root = Path.GetFullPath(Path.Combine(project, "../.."));
if (args.Length == 0) { Console.Error.WriteLine("Expected a folder for the site."); return 1; }
string site = Path.GetFullPath(args[0]);

var export = new ProcessStartInfo("dotnet") { WorkingDirectory = root };
foreach (string word in (string[])["run", "-c", "Release", "--project", "src/Mantis.Cli", "--", "export", "web", "--project", project, "--out", site, .. args[1..]]) export.ArgumentList.Add(word);
using (var run = Process.Start(export)!) { await run.WaitForExitAsync(); if (run.ExitCode != 0) return run.ExitCode; }

foreach (string font in (string[])["fell", "fell-capitals"]) File.Copy(Path.Combine(project, "Art/story", font + ".woff2"), Path.Combine(site, font + ".woff2"), true);
File.Copy(Path.Combine(web, "curtain.jpg"), Path.Combine(site, "curtain.jpg"), true); File.Copy(Path.Combine(web, "page.css"), Path.Combine(site, "page.css"), true);
string index = Path.Combine(site, "index.html"), page = File.ReadAllText(index), style = "<link rel=\"stylesheet\" href=\"./style.css\">";
if (!page.Contains(style, StringComparison.Ordinal)) { Console.Error.WriteLine("The exported page has no style.css to follow."); return 1; }
page = page.Replace(style, style + "\n  <link rel=\"preload\" as=\"image\" href=\"./curtain.jpg\">\n  <link rel=\"stylesheet\" href=\"./page.css\">\n  <meta name=\"description\" content=\"A knight who broke his oath climbs to the castle of the lord he swore it to. Made with the Mantis game engine.\">", StringComparison.Ordinal);
File.WriteAllText(index, page);
Console.WriteLine($"{Directory.EnumerateFiles(site, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length) / 1e6:F0} MB in {site}");
return 0;
