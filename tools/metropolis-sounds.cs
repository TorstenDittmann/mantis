#:property PublishAot=false
// Makes the town's sounds from CC0 recordings on Freesound: cuts them, closes the loops and brings them to one level.
//   dotnet run tools/metropolis-sounds.cs -- CACHE
// CACHE keeps the downloads. A page must still say CC0 when its recording is fetched. Needs ffmpeg on PATH.
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

string cache = Directory.CreateDirectory(args[0]).FullName, target = Directory.CreateDirectory(Path.Combine(Path.GetDirectoryName(Here())!, "..", "samples", "Metropolis", "Assets", "Sounds")).FullName;
using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(4) };
http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0");

// Beds in stereo. The end of each fades into its start.
await Bed("street", 451734, 1, 40, 3, "highpass=f=90,acompressor=threshold=-38dB:ratio=4:attack=5:release=200", -22);
await Bed("voices", 867051, 1, 16, 2, "highpass=f=110,acompressor=threshold=-34dB:ratio=3:attack=5:release=200", -22);
await Bed("crossing", 364901, 7, 26, 2.5, "highpass=f=45,lowpass=f=12000:poles=2", -22);
await Bed("avenue", 875636, 4, 60, 4, "highpass=f=40", -22);
await Bed("pier", 838025, 12, 50, 4, "highpass=f=60,acompressor=threshold=-34dB:ratio=3:attack=10:release=400", -22);
await Bed("wind", 454092, 30, 24, 3, "highpass=f=50,acompressor=threshold=-26dB:ratio=3:attack=50:release=600", -22);
await Bed("scooter", 747916, .2, 7, 1, "highpass=f=35", -20, mono: true);
// Single sounds in mono, with their loudest sample at the given level.
for (int i = 0; i < 6; i++) await Hit($"step{i}", 784301, i + .05, .34, "highpass=f=60", -6);
await Hit("start", 591372, 0, 2.6, "highpass=f=40", -6, .7);
await Hit("cuckoo", 98154, 1.74, .66, "highpass=f=800:poles=2,highpass=f=800:poles=2,lowpass=f=5000", -6, .2);
await Hit("chirp", 349395, 14.14, .28, "highpass=f=1700:poles=2,highpass=f=1700:poles=2,lowpass=f=9000", -6, .12);
await Hit("horn", 208714, 3, 5.6, "highpass=f=110", -6, 1.2);

async Task Bed(string name, int id, double from, double length, double fade, string filter, double loudness, bool mono = false)
{
    var source = await Fetch(id);
    var graph = F($"[0:a]atrim={from}:{from + length + fade},asetpts=N/SR/TB,aresample=48000,aformat=channel_layouts={(mono ? "mono" : "stereo")},{filter},asplit=3[a][b][c];") +
        F($"[a]atrim={length}:{length + fade},asetpts=N/SR/TB,afade=t=out:d={fade}:curve=qsin[tail];[b]atrim=0:{fade},asetpts=N/SR/TB,afade=t=in:d={fade}:curve=qsin[head];[c]atrim={fade}:{length},asetpts=N/SR/TB[body];") +
        F($"[tail][head]amix=inputs=2:normalize=0[seam];[seam][body]concat=n=2:v=0:a=1");
    var measured = Run("-i", source, "-filter_complex", graph + ",ebur128", "-f", "null", "-");
    double now = double.Parse(Regex.Matches(measured, @"I:\s+(-?[\d.]+) LUFS")[^1].Groups[1].Value, CultureInfo.InvariantCulture);
    Write(name, source, graph + F($",volume={loudness - now}dB,alimiter=limit=0.7:level=0"));
}

async Task Hit(string name, int id, double from, double length, string filter, double peak, double fade = .06)
{
    var source = await Fetch(id);
    var graph = F($"[0:a]atrim={from}:{from + length},asetpts=N/SR/TB,aresample=48000,aformat=channel_layouts=mono,{filter},afade=t=in:d=0.004,afade=t=out:st={length - fade}:d={fade}");
    var measured = Run("-i", source, "-filter_complex", graph + ",volumedetect", "-f", "null", "-");
    double now = double.Parse(Regex.Match(measured, @"max_volume: (-?[\d.]+) dB").Groups[1].Value, CultureInfo.InvariantCulture);
    Write(name, source, graph + F($",volume={peak - now}dB"));
}

void Write(string name, string source, string graph)
{
    var file = Path.Combine(target, name + ".ogg");
    Run("-y", "-i", source, "-filter_complex", graph, "-c:a", "libvorbis", "-q:a", "3", "-map_metadata", "-1", "-fflags", "+bitexact", "-flags:a", "+bitexact", file);
    Console.WriteLine($"{name}: {new FileInfo(file).Length / 1000} kB");
}

async Task<string> Fetch(int id)
{
    var file = Path.Combine(cache, id + ".ogg");
    if (File.Exists(file)) return file;
    var page = await http.GetStringAsync($"https://freesound.org/s/{id}/");
    if (!page.Contains("creativecommons.org/publicdomain/zero/1.0")) throw new InvalidOperationException($"Recording {id} is not CC0.");
    var address = Regex.Match(page, $@"https://cdn\.freesound\.org/previews/\d+/{id}_\d+-lq\.ogg").Value.Replace("-lq.", "-hq.");
    await File.WriteAllBytesAsync(file, await http.GetByteArrayAsync(address));
    return file;
}

string Run(params string[] options)
{
    var start = new ProcessStartInfo("ffmpeg") { RedirectStandardError = true };
    foreach (var option in (string[])["-hide_banner", "-nostats", .. options]) start.ArgumentList.Add(option);
    using var process = Process.Start(start)!;
    var text = process.StandardError.ReadToEnd();
    process.WaitForExit();
    return process.ExitCode == 0 ? text : throw new InvalidOperationException(text);
}

static string F(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
static string Here([CallerFilePath] string path = "") => path;
