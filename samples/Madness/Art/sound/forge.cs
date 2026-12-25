#!/usr/bin/env dotnet
// Make every sound of the game out of real CC0 recordings.
// Usage: dotnet run -c Release samples/Madness/Art/sound/forge.cs -- TAPES [NAME...]
// TAPES is a folder with the recordings, each named after its number on Freesound, such as 613849.flac. sources.json lists them with their SHA-256.
// NAMEs are the beginnings of sounds. Without any, everything is made. Writes Art/sound/ogg/*.ogg with ffmpeg and lists them in Art/recipes/sound.json.
#:property PublishAot=false
#:property Optimize=true
#:include Dsp.cs
#:include Tapes.cs
#:include Ground.cs
#:include Air.cs
#:include Guns.cs
#:include Pipes.cs
#:include Radio.cs
#:include Beasts.cs
#:include Things.cs
#:include Boats.cs
#:include Tongue.cs
#:include Night.cs
#:include Walls.cs
#:include Speech.cs
#:include Orchestra.cs
#:include Score.cs
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;

string here = Path.GetDirectoryName(Here())!, folder = Path.Combine(here, "ogg"); if (args.Length == 0) { Console.Error.WriteLine("Name the folder with the recordings."); return 1; }
Tapes.Folder = args[0]; var book = new Book(folder, args[1..]);
Ground.Make(book); Air.Make(book); Guns.Make(book); Pipes.Make(book); Beasts.Make(book); Things.Make(book); Boats.Make(book); Night.Make(book); Walls.Make(book); Score.Make(book); Tongue.Make(book); Speech.Make(book, here); Speech.Cries(book, here); book.Run(); if (args.Length == 1) Console.WriteLine($"{Tapes.Used.Count} recordings used."); 

// Everything in the folder goes into the recipe. Long ones are read while they play.
var sounds = new JsonObject();
foreach (string file in Directory.GetFiles(folder, "*.ogg").Order(StringComparer.Ordinal)) sounds[$"sound_{Path.GetFileNameWithoutExtension(file)}"] = $"sound/ogg/{Path.GetFileName(file)}";
File.WriteAllText(Path.Combine(here, "..", "recipes", "sound.json"), new JsonObject { ["sounds"] = sounds }.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");
// The credits of what was used.
string list = Path.Combine(here, "sources.json"); var known = File.Exists(list) ? JsonNode.Parse(File.ReadAllText(list))!.AsObject() : [];
foreach (int id in Tapes.Used.Keys) if (File.Exists(Path.Combine(args[0], $"{id}.json"))) { var n = JsonNode.Parse(File.ReadAllText(Path.Combine(args[0], $"{id}.json")))!; known[$"{id}"] = new JsonObject { ["title"] = (string)n["title"]!, ["by"] = (string)n["by"]!, ["license"] = "CC0-1.0", ["sha256"] = (string)n["sha"]! }; }
File.WriteAllText(list, new JsonObject(known.OrderBy(p => int.Parse(p.Key)).Select(p => KeyValuePair.Create(p.Key, p.Value?.DeepClone()))).ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }) + "\n");
// The same as a page with the address of each.
var page = new System.Text.StringBuilder("# Recordings in At the Mountains of Madness\n\nEvery recording was published on [Freesound](https://freesound.org) by its author under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). The files come from [freesound-laion-640k](https://huggingface.co/datasets/benjamin-paine/freesound-laion-640k), which names the licence of each. The credits are a courtesy. `Art/sound/forge.cs` writes this page.\n\n| Recording | Author |\n| --- | --- |\n");
foreach (var (id, n) in known.OrderBy(p => int.Parse(p.Key))) page.Append($"| [{((string)n!["title"]!).Replace("|", "/").Replace("[", "(").Replace("]", ")").TrimEnd('.')}](https://freesound.org/s/{id}/) | {((string)n["by"]!).Replace("_", "\\_")} |\n");
File.WriteAllText(Path.Combine(here, "..", "..", "Sound", "ASSETS.md"), page.ToString());
return 0;

static string Here([CallerFilePath] string path = "") => path;
