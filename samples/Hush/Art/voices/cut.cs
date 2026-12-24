#!/usr/bin/env dotnet
// Trim, level and pack what record.py recorded, and write how long every line takes into Men/Lines.cs.
// Usage: dotnet run samples/Hush/Art/voices/cut.cs -- FOLDER        (from the root of the repository; needs ffmpeg)
#:property PublishAot=false
#:property JsonSerializerIsReflectionEnabledByDefault=true
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
string folder = args[0], hush = Path.GetFullPath("samples/Hush"), sounds = Path.Combine(hush, "Art/sound");
string code = Path.Combine(hush, "Men/Lines.cs"), recipe = Path.Combine(hush, "Art/prepare.json");
var recipeRoot = JsonNode.Parse(File.ReadAllText(recipe))!;
var list = recipeRoot["sounds"]!.AsObject();
foreach (string old in list.Select(s => s.Key).Where(k => k.StartsWith("sound_v_", StringComparison.Ordinal)).ToArray()) list.Remove(old);
var text = new StringBuilder();
int missing = 0, done = 0;
double total = 0;
var lines = File.ReadAllLines(code);
var found = new (string Id, string Name, float Seconds)?[lines.Length];
Parallel.For(0, lines.Length, new() { MaxDegreeOfParallelism = 3 }, i =>
{
    if (Regex.Match(lines[i], """^\s+\["([a-z.0-9]+)"\] = new\(""") is not { Success: true } match) return;
    string id = match.Groups[1].Value, wav = Path.Combine(folder, $"{id}.wav");
    if (!File.Exists(wav)) { Interlocked.Increment(ref missing); Console.WriteLine($"no recording of {id}"); return; }
    // Story lines count from 1, the rest from 0. The files all count from 0.
    var parts = id.Split('.');
    int take = int.Parse(parts[^1]) - (parts.Length == 2 ? 1 : 0);
    string name = $"v_{string.Join('_', parts[..^1])}_{take}";
    var raw = Run("ffmpeg", $"-v error -i \"{wav}\" -af highpass=f=70 -ac 1 -ar 32000 -f f32le -", null);
    var clip = new float[raw.Length / 4];
    Buffer.BlockCopy(raw, 0, clip, 0, clip.Length * 4);
    clip = Trim(clip);
    // Nobody chokes for long, and nobody sobs for half a minute.
    if (parts[1] is "choke" or "whimper") clip = Shorten(clip, parts[1] == "choke" ? 3.4f : 8);
    Level(clip, parts.Length == 2 ? .115f : parts[1] switch { "see" or "panic" or "scream" => .16f, "choke" => .14f, "body" or "call" or "search" => .12f, "whimper" or "mutter" => .075f, _ => .095f });
    var bytes = new byte[clip.Length * 4];
    Buffer.BlockCopy(clip, 0, bytes, 0, bytes.Length);
    Run("ffmpeg", $"-v error -y -f f32le -ac 1 -ar 32000 -i - -c:a libvorbis -q:a 3 -map_metadata -1 -fflags +bitexact -flags:a +bitexact \"{Path.Combine(sounds, name + ".ogg")}\"", bytes);
    found[i] = (id, name, clip.Length / 32000f);
});
for (int i = 0; i < lines.Length; i++)
{
    if (found[i] is not { } line) { text.Append(lines[i]).Append('\n'); continue; }
    list[$"sound_{line.Name}"] = $"sound/{line.Name}.ogg";
    text.Append(Regex.Replace(lines[i], """, [0-9.]+f, """, $", {line.Seconds:F2}f, ")).Append('\n');
    done++;
    total += line.Seconds;
}
File.WriteAllText(code, text.ToString());
File.WriteAllText(recipe, recipeRoot.ToJsonString(new JsonSerializerOptions { WriteIndented = true, IndentSize = 2 }) + "\n");
Console.WriteLine($"{done} lines, {total:F0} s, {missing} missing");

// Cut the silence before the first and after the last word, and leave a breath of room.
static float[] Trim(float[] clip)
{
    const int step = 320;
    int n = clip.Length / step;
    var loud = new float[n];
    for (int i = 0; i < n; i++) { float sum = 0; for (int k = 0; k < step; k++) sum += clip[i * step + k] * clip[i * step + k]; loud[i] = MathF.Sqrt(sum / step); }
    float gate = loud.Max() * .045f;
    int from = Math.Max(0, Array.FindIndex(loud, l => l > gate) - 3), to = Math.Min(n, Array.FindLastIndex(loud, l => l > gate) + 12);
    var cut = clip[(from * step)..(to * step)];
    for (int i = 0; i < 320 && i < cut.Length; i++) cut[i] *= i / 320f;
    for (int i = 0; i < 2400 && i < cut.Length; i++) cut[^(i + 1)] *= i / 2400f;
    return cut;
}

static float[] Shorten(float[] clip, float seconds)
{
    int most = (int)(seconds * 32000), fade = 16000;
    if (clip.Length <= most) return clip;
    var cut = clip[..most];
    for (int i = 0; i < fade; i++) cut[^(i + 1)] *= i / (float)fade;
    return cut;
}

// The same loudness for every throat, measured where he speaks. Peaks bend instead of breaking.
static void Level(float[] clip, float goal)
{
    double sum = 0;
    int n = 0;
    float gate = clip.Max(MathF.Abs) * .08f;
    foreach (float s in clip) if (MathF.Abs(s) > gate) { sum += s * s; n++; }
    float gain = goal * 1.35f / MathF.Max(1e-4f, (float)Math.Sqrt(sum / Math.Max(1, n)));
    for (int i = 0; i < clip.Length; i++) { float s = clip[i] * gain, a = MathF.Abs(s); clip[i] = a < .6f ? s : MathF.Sign(s) * (.6f + .36f * MathF.Tanh((a - .6f) / .36f)); }
}

static byte[] Run(string tool, string arguments, byte[]? input)
{
    using var process = Process.Start(new ProcessStartInfo(tool, arguments) { RedirectStandardInput = input != null, RedirectStandardOutput = true })!;
    var output = new MemoryStream();
    var feed = input == null ? Task.CompletedTask : Task.Run(() => { using var pipe = process.StandardInput.BaseStream; pipe.Write(input); });
    process.StandardOutput.BaseStream.CopyTo(output);
    feed.Wait();
    process.WaitForExit();
    return process.ExitCode == 0 ? output.ToArray() : throw new InvalidOperationException($"{tool} {arguments} failed.");
}
