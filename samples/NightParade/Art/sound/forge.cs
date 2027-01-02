#!/usr/bin/env dotnet
// Make the sounds of the game out of real CC0 recordings.
// Usage: dotnet run -c Release samples/NightParade/Art/sound/forge.cs -- TAPES [NAME...]
// TAPES is a folder with the recordings, each named after its number on Freesound, such as 611286.flac, which tapes.py fetches. sources.json lists them with their SHA-256.
// NAMEs are the beginnings of sounds. Without any, everything is made. Writes Art/sound/made/*.ogg with ffmpeg, and lists them together with ogg/ in Art/recipes/sound.json.
#:property PublishAot=false
#:property Optimize=true
#:include Dsp.cs
#:include Tapes.cs
#:include Wild.cs
#:include Timber.cs
#:include Steel.cs
#:include Valley.cs
#:include Island.cs
#:include Folks.cs
#:include Seasons.cs
#:include Mill.cs
#:include Yuki.cs
#:include Silk.cs
#:include Temple.cs
#:include Nozuchi.cs
#:include Roads.cs
#:include Hollow.cs
#:include Armour.cs
#:include Thaw.cs
#:include Under.cs
#:include Bast.cs
#:include Boats.cs
#:include Narrows.cs
#:include Hands.cs
#:include Pieces.cs
#:include Met.cs
#:include Harbour.cs
#:include Company.cs
#:include Favours.cs
#:include Bees.cs
#:include Nurse.cs
#:include Dog.cs
#:include Tanuki.cs
#:include Child.cs
#:include Lid.cs
#:include Monkeys.cs
#:include Meadow.cs
#:include Coast.cs
#:include Bow.cs
#:include Bells.cs
#:include Music.cs
#:include Said.cs
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;

string here = Path.GetDirectoryName(Here())!, folder = Path.Combine(here, "made"); if (args.Length == 0) { Console.Error.WriteLine("Name the folder with the recordings."); return 1; }
Tapes.Folder = args[0];
// forge.cs FOLDER voices TAKES: only what people say, from the takes that were chosen in voices/.
if (args.Length > 2 && args[1] == "voices") { Directory.CreateDirectory(Path.Combine(here, "said")); var said = new Book(Path.Combine(here, "said"), []); Said.Make(said, args[2], Path.Combine(here, "voices", "script.json")); said.Run(); args = [args[0], "voices"]; }
var book = new Book(folder, args[1..]); Wild.Make(book); Timber.Make(book); Steel.Make(book); Valley.Make(book); Island.Make(book); Folks.Make(book); Seasons.Make(book); Mill.Make(book); Coast.Make(book); Yuki.Make(book); Under.Make(book); Bast.Make(book); Silk.Make(book); Temple.Make(book); Nozuchi.Make(book); Roads.Make(book); Hollow.Make(book); Armour.Make(book); Thaw.Make(book); Boats.Make(book); Narrows.Make(book); Hands.Make(book); Pieces.Make(book); Met.Make(book); Bay.Make(book); Company.Make(book); Favours.Make(book); Bees.Make(book); Nurse.Make(book); Dog.Make(book); Tanuki.Make(book); Child.Make(book); Lid.Make(book); Monkeys.Make(book); Meadow.Make(book); Bow.Make(book); Bells.Make(book); Music.Make(book); book.Run(); var plain = new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
if (args.Length == 1) foreach (string old in Directory.GetFiles(folder, "*.ogg")) if (!book.Lines.ContainsKey(Path.GetFileNameWithoutExtension(old))) File.Delete(old);
// What lasts longer than a second and a half is decoded while it plays. Otherwise a sentence that one hears once could stop the picture for a moment, and stay in memory until the end.
static double Lasts(string file) { var all = File.ReadAllBytes(file); int last = all.AsSpan().LastIndexOf("OggS"u8), head = all.AsSpan().IndexOf("\u0001vorbis"u8); return BitConverter.ToInt64(all, last + 6) / (double)BitConverter.ToInt32(all, head + 12); }
var sounds = new JsonObject(); foreach (string file in new[] { "ogg", "made", "said" }.Where(f => Directory.Exists(Path.Combine(here, f))).SelectMany(f => Directory.GetFiles(Path.Combine(here, f), "*.ogg")).OrderBy(Path.GetFileName, StringComparer.Ordinal)) 
{
    string at = $"sound/{Path.GetFileName(Path.GetDirectoryName(file))}/{Path.GetFileName(file)}"; sounds[Path.GetFileNameWithoutExtension(file)] = Lasts(file) > 1.5 ? new JsonObject { ["path"] = at, ["stream"] = true } : at;
}
File.WriteAllText(Path.Combine(here, "..", "recipes", "sound.json"), new JsonObject { ["sounds"] = sounds }.ToJsonString(plain) + "\n");
string list = Path.Combine(here, "sources.json"); var known = args.Length > 1 && File.Exists(list) ? JsonNode.Parse(File.ReadAllText(list))!.AsObject() : [];
foreach (int id in Tapes.Used.Keys) known[$"{id}"] = JsonNode.Parse(File.ReadAllText(Path.Combine(args[0], $"{id}.json")));
File.WriteAllText(list, new JsonObject(known.OrderBy(p => int.Parse(p.Key)).Select(p => KeyValuePair.Create(p.Key, p.Value?.DeepClone()))).ToJsonString(plain) + "\n");
Console.WriteLine($"{sounds.Count} sounds, {Directory.GetFiles(folder).Sum(f => new FileInfo(f).Length) / 1024} KB made, {known.Count} recordings"); return 0;

static string Here([CallerFilePath] string path = "") => path;
