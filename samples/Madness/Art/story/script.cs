#!/usr/bin/env dotnet
// Write everything that is said, chapter by chapter, for whoever records or translates it, and check it: every id once, every aside in a beat that exists.
// Usage: dotnet run samples/Madness/Art/story/script.cs -- OUT.md [OUT.json]
#:property PublishAot=false
#:property AssemblyName=script
#:project ../../Game.csproj
using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Path = System.IO.Path;
using MantisProject;

var text = new StringBuilder("# At the Mountains of Madness: everything that is said\n\nWritten by `samples/Madness/Art/story/script.cs` from `Story/Lines`. The id is the name of the recording. How it is said stands in square brackets.\n");
var list = new JsonArray(); var ids = new HashSet<string>(); bool wrong = false; int words = 0;
void Bad(string what) { Console.Error.WriteLine(what); wrong = true; }
void One(string name, Line first)
{
    text.Append($"\n**{name}**\n\n| Id | Who | What |\n| --- | --- | --- |\n");
    foreach (var line in first.All)
    {
        if (!ids.Add(line.Id)) Bad($"{line.Id} is there twice."); words += line.Text.Split(' ').Length;
        text.Append($"| {line.Id} | {line.Who} | {(line.How == "" ? "" : $"[{line.How}] ")}{line.Text.Replace("\n\n", " / ")} |\n");
        list.Add(new JsonObject { ["id"] = line.Id, ["who"] = line.Who, ["how"] = line.How, ["text"] = line.Text, ["loud"] = line.Loud });
    }
    if (first.Or is { } or) One($"{name}, if {or.Fact}", or.Line);
}
foreach (var chapter in Book.All)
{
    text.Append($"\n## {chapter.Number}. {chapter.Title}\n");
    foreach (var field in typeof(Book).Assembly.GetType($"MantisProject.Lines{chapter.Number:00}")!.GetFields(BindingFlags.Public | BindingFlags.Static)) if (field.GetValue(null) is Line line) One(field.Name, line); else if (field.GetValue(null) is Line[] some) foreach (var each in some) if (!ids.Contains(each.Id)) One(field.Name, each);
}
text.Append("\n## In the air\n");
foreach (var field in typeof(LinesFly).GetFields(BindingFlags.Public | BindingFlags.Static)) if (field.GetValue(null) is Line line) One(field.Name, line);
text.Append("\n## Whenever it happens\n");
foreach (var (cue, who, lines) in Script.Shouts) foreach (var line in lines) One($"{cue} {who}", line);
foreach (var line in (Line[])[.. Script.Cold, .. Script.Dark, .. Script.Idle]) One("In passing", line);
var beats = Book.All.SelectMany(c => c.Beats.Select(b => $"{c.Name}:{b.Name}")).ToHashSet();
foreach (var aside in Script.Passing) if (!beats.Contains(aside.Beat)) Bad($"{aside.Line.Id} waits for the beat {aside.Beat}, which does not exist.");
if (args.Length > 0) File.WriteAllText(args[0], text.ToString());
if (args.Length > 1) File.WriteAllText(args[1], list.ToJsonString(new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
Console.WriteLine($"{ids.Count} lines, {words} words"); return wrong ? 1 : 0;
