#!/usr/bin/env dotnet
// Cut the recordings of the hunt out of their sources. Needs ffmpeg.
// Usage: dotnet run samples/NightParade/Art/sound.cs -- RECORDINGS OATHBREAKER
//   RECORDINGS   a folder with the files that ASSETS.md names, as downloaded, spaces turned into underscores
//   OATHBREAKER  the folder that samples/Oathbreaker/Art/sound/foundry.cs fills
#:property PublishAot=false
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;

string home = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Here())!, "..")), samples = Path.GetFullPath(Path.Combine(home, "..")), folder = Path.Combine(home, "Assets", "Sounds");
string raw = args[0], made = args[1];
Directory.CreateDirectory(folder);
foreach (string old in Directory.GetFiles(folder, "*.ogg")) File.Delete(old);
const string Monster = "CREAMnstr_Monster_Growls", Chimp = "ANMLPrim_Chimpanzee_whimper", Scream = "ANMLPrim_Chimpanzee_Loud", Baboon = "ANMLPrim_Group", Big = "R01-06", Beast = "CREABeast", Goofy = "VOXAlien",
    Bark = "R29-51", Growl = "R11-45", Snarl = "R01-63", Whine = "R01-13", Pant = "R24-17", Cat = "CREAMnstr_Deep";

// Name, source, pitch, loudness in dB of its loudest moment, and where each take starts and how long it is.
Take("roar", Monster, .92, -9, (1.05, 3.3), (9.5, 1.3), (11.18, 2.3), (15.82, 2), (20.45, 3.2), (26.93, 3));
Take("grunt", Monster, .95, -13, (4.97, .95), (6.45, .68), (13.93, .8), (24.43, .82), (25.75, .7), (32.7, .8), (8.53, .47));
Take("pain", Chimp, .58, -13, (6.42, .88), (7.47, 1.07), (8.82, .53)); Take("pain", Baboon, .6, -13, (3.5, .85), (4.53, .93), (28.07, 1.27));
Take("scream", Scream, .56, -10, (.3, 1.6), (1.5, 1.35)); Take("scream", Chimp, .55, -10, (.23, 2.2), (2.4, 2.5));
Take("breath", Big, .85, -19, (.55, 1.05), (1.93, 1.88), (6, 1.27), (12.62, 1.85));
Take("laugh", Goofy, .5, -11, (14.18, 2.35), (16.7, 2.4), (4.12, 2.7), (36.45, 1.75));
Take("whimper", Beast, 1.15, -13, (18.82, 2.2), (.5, 3.6));
Take("asleep", Cat, 1, -24, (20.18, 4.65), (32.4, 3.3), (42.1, 5.1));
Take("bark", Bark, .96, -13, (.72, .32), (1.52, .37), (3.92, .37), (5.55, .4), (9.55, .4), (14.97, .55), (17.6, .55), (19.07, .4));
Take("growl", Growl, 1, -19, (5.92, .8), (21.2, 3), (25.88, 3.1)); Take("snarl", Snarl, 1, -14, (3.33, 1), (4.72, .65), (18.15, 1.1), (36.77, .8));
Take("whine", Whine, 1, -20, (.9, .45), (1.85, .75), (5.45, .42), (6.38, .9)); Take("yelp", Whine, 1.25, -15, (1.55, .14), (6.08, .16)); Take("pant", Pant, 1, -24, (8.15, 2.2), (19.2, 2.4), (11.85, 1.45));
Take("sniff", Pant, 1.3, -28, (14.75, .5), (16.85, .6), (24.43, .5));
Take("whistle", "WHSTHmn", 1, -20, (.15, .42), (16.07, .25)); Take("bell", "BELLHand", 1.1, -14, (.15, 2.2), (8.75, 2.2));
Take("crickets", "R01-45", 1, -30, (11, 11)); Take("stream", "WATR", 1, -26, (4, 10));

void Made(string name, string from, double loud = -14, double pitch = 1)
{
    int k = 0;
    foreach (string file in Directory.GetFiles(made, from + "_*.ogg").Where(f => int.TryParse(Path.GetFileNameWithoutExtension(f)[(from.Length + 1)..], out _)).Order().Take(7)) Cut(name, file, 0, 60, pitch, loud, k++);
}
Made("swing", "swing_great", -15, .8); Made("whoosh", "swing_light", -19); Made("whoosh-big", "swing_heavy", -16); Made("parry", "parry", -9); Made("block", "clash", -13); Made("break", "break", -11);
Made("flesh", "flesh", -13); Made("slam", "boom", -10); Made("tread", "thud", -20, .8); Made("fall", "fall", -13, .8); Made("stone", "rubble", -14); Made("wood", "crack", -15); Made("litter", "timber", -9);
Made("paper", "page", -22); Made("burn", "ignite", -14); Made("bound", "veil", -13); Made("step", "cloak", -20); Made("seized", "grab", -12); Made("ready", "draw", -24, 1.2);
void Ours(string name, string from, double loud, double pitch = 1)
{
    string full = Path.Combine(samples, from);
    int k = 0;
    foreach (string file in Directory.GetFiles(Path.GetDirectoryName(full)!, Path.GetFileName(full) + "*.ogg").Order().Take(8)) Cut(name, file, 0, 60, pitch, loud, k++);
}
Ours("foot", "Hush/Art/sound/step_dirt_", -24); Ours("hurt", "Hush/Art/sound/hurt_", -15); Ours("brush", "Expedition/Assets/Sound/grip", -24); Ours("night", "Expedition/Assets/Sound/wind0", -34); Ours("camp", "Storm/Assets/Sounds/fire", -28); Ours("gasp", "Hush/Art/sound/inhale_", -20);

var sounds = new JsonObject();
foreach (string file in Directory.GetFiles(folder, "*.ogg").Order(StringComparer.Ordinal)) sounds[Path.GetFileNameWithoutExtension(file)] = "Sounds/" + Path.GetFileName(file);
File.WriteAllText(Path.Combine(home, "Assets", "manifest.json"), new JsonObject { ["fonts"] = new JsonObject { ["ui"] = "ui.ttf", ["text"] = "fell.woff2", ["voice"] = "fell-italic.woff2" }, ["sounds"] = sounds }.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");
Console.WriteLine($"{sounds.Count} takes, {Directory.GetFiles(folder).Sum(f => new FileInfo(f).Length) / 1024} KB");


void Take(string name, string source, double pitch, double loud, params (double At, double Long)[] parts)
{
    string file = Directory.GetFiles(raw, source + "*").Order(StringComparer.Ordinal).First();
    int k = Directory.GetFiles(folder, name + "_*.ogg").Length;
    foreach (var (at, length) in parts) Cut(name, file, at, length, pitch, loud, k++);
}

// One take: mono, at its pitch, its loudest twentieth of a second at the wanted level, with short fades.
void Cut(string name, string file, double at, double length, double pitch, double loud, int k)
{
    string chain = FormattableString.Invariant($"aresample=48000,asetrate={48000 * pitch:F0},aresample=24000,highpass=f=35");
    byte[] bytes = Run(["-v", "error", "-ss", Text(at), "-t", Text(length), "-i", file, "-ac", "1", "-af", chain, "-f", "f32le", "-"], null);
    var samples = new float[bytes.Length / 4];
    Buffer.BlockCopy(bytes, 0, samples, 0, samples.Length * 4);
    double most = 1e-6;
    for (int i = 0; i + 1200 <= samples.Length; i += 600) { double sum = 0; for (int j = 0; j < 1200; j++) sum += samples[i + j] * samples[i + j]; most = Math.Max(most, Math.Sqrt(sum / 1200)); }
    double gain = Math.Pow(10, loud / 20) / most;
    int soft = Math.Min(240, samples.Length / 4), last = Math.Min(1400, samples.Length / 3);
    for (int i = 0; i < samples.Length; i++)
    {
        double x = samples[i] * gain * Math.Min(1, i / (double)soft) * Math.Min(1, (samples.Length - 1 - i) / (double)last);
        samples[i] = (float)(Math.Abs(x) < .7 ? x : Math.Sign(x) * (.7 + .28 * Math.Tanh((Math.Abs(x) - .7) / .28)));
    }
    Buffer.BlockCopy(samples, 0, bytes, 0, samples.Length * 4);
    Run(["-v", "error", "-y", "-f", "f32le", "-ar", "24000", "-ac", "1", "-i", "-", "-map_metadata", "-1", "-fflags", "+bitexact", "-c:a", "libvorbis", "-q:a", "4", Path.Combine(folder, $"{name}_{k}.ogg")], bytes);
}

static string Text(double x) => x.ToString(System.Globalization.CultureInfo.InvariantCulture);

static byte[] Run(string[] args, byte[]? input)
{
    var start = new ProcessStartInfo("ffmpeg", args) { RedirectStandardInput = true, RedirectStandardOutput = true };
    using var process = Process.Start(start)!;
    var output = new MemoryStream();
    var reading = process.StandardOutput.BaseStream.CopyToAsync(output);
    if (input != null) process.StandardInput.BaseStream.Write(input);
    process.StandardInput.Close();
    reading.Wait(); process.WaitForExit();
    if (process.ExitCode != 0) throw new InvalidOperationException("ffmpeg failed: " + string.Join(' ', args));
    return output.ToArray();
}

static string Here([CallerFilePath] string path = "") => path;
