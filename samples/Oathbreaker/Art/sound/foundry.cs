#!/usr/bin/env dotnet
// Make every sound and all the music of Oathbreaker from arithmetic: struck steel, moving air, voices, strings and pipes.
// Usage: dotnet run -c Release samples/Oathbreaker/Art/sound/foundry.cs -- [NAME...]   Names are prefixes. Without any, everything is made.
// Writes Art/sound/ogg/*.ogg with ffmpeg and lists them in Art/recipes/sound.json.
#:property PublishAot=false
#:property Optimize=true
#:include Dsp.cs
#:include Steel.cs
#:include Ground.cs
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;

string here = Path.GetDirectoryName(Here())!, folder = Path.Combine(here, "ogg");
var book = new Book(folder, args);

// ---------------------------------------------------------------- the sword
book.Takes("swing_light", 7, (k, d) => Steel.Swing(d, d.Between(.24, .30), d.Between(27, 34), .95, .0032, d.Between(.42, .56), .8), -19);
book.Takes("swing_heavy", 6, (k, d) => Steel.Swing(d, d.Between(.36, .46), d.Between(30, 36), 1.0, .0046, d.Between(.5, .62), 1.5), -16);
book.Takes("swing_great", 6, (k, d) => Steel.Swing(d, d.Between(.5, .64), d.Between(34, 40), 1.6, .0080, d.Between(.52, .64), 2.4), -14);
book.Takes("swing_claw", 6, (k, d) => Steel.Swing(d, d.Between(.16, .22), d.Between(20, 26), .7, .0042, d.Between(.4, .5), .9), -20);
book.Takes("swing_shield", 5, (k, d) => Steel.Gust(d, d.Between(.24, .32), 90, 900, .55), -18);
book.Takes("clash", 9, (k, d) => Steel.Clash(d, .5, k % 3 == 2), -14);
book.Takes("clash_heavy", 6, (k, d) => Steel.Clash(d, 1, k % 2 == 1), -11.5);
book.Takes("shield", 7, (k, d) => Steel.Shield(d, .6), -13);
int[] oath = [86, 88, 89, 93, 91];
book.Takes("parry", 5, (k, d) => Steel.Parry(d, oath[k]), -10.5, 5);
book.Takes("break", 4, (k, d) => Steel.Break(d), -10.5);
book.Takes("flesh", 8, (k, d) => Steel.Flesh(d, .6), -13.5);
book.Takes("mail", 8, (k, d) => Steel.Mail(d, .6), -13);
book.Takes("fall", 5, (k, d) => Steel.Fall(d), -13);
book.Takes("harness", 10, (k, d) => Steel.Harness(d, k / 9.0), -24);
// ---------------------------------------------------------------- the ground
book.Takes("step_snow", 9, (k, d) => Ground.Snow(d, .8), -22);
book.Takes("step_stone", 9, (k, d) => Ground.Stone(d, .8), -21);
book.Takes("step_wood", 8, (k, d) => Ground.Wood(d, .8), -20);
book.Takes("step_water", 6, (k, d) => Ground.Water(d, .8), -20);
book.Takes("step_dirt", 7, (k, d) => Ground.Dirt(d, .8), -22);
book.Takes("rubble", 5, (k, d) => Ground.Rubble(d, d.Between(1.6, 2.4), .8, 18), -14);

book.Run();

// List every sound that exists, also those that were not made this time.
var sounds = new JsonObject();
foreach (string file in Directory.GetFiles(folder, "*.ogg").Order(StringComparer.Ordinal)) sounds["sound_" + Path.GetFileNameWithoutExtension(file)] = "sound/ogg/" + Path.GetFileName(file);
File.WriteAllText(Path.Combine(here, "../recipes/sound.json"), new JsonObject { ["sounds"] = sounds }.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");
Console.WriteLine($"{sounds.Count} sounds, {new DirectoryInfo(folder).GetFiles("*.ogg").Sum(f => f.Length) / 1e6:F1} MB");

static string Here([CallerFilePath] string path = "") => path;
