// Usage: dotnet run tests/emitter-cap-smoke.cs
// CI input: Compare capped bursts between headless audio and the native mixer
#:project ../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.Game;
using Mantis.Native;

Environment.SetEnvironmentVariable("MANTIS_AUDIO_DRIVER", "dummy");
var work = Directory.CreateTempSubdirectory("mantis-voices-");
try
{
    var headless = Burst(true);
    var native = Burst(false);
    if (!JsonNode.DeepEquals(headless, native)) throw new Exception("The two voice command streams differ.");
    Console.WriteLine("Headless and native commands matched. Three starts, 98 capped impacts, no stolen voices.");
}
finally { work.Delete(true); }

JsonNode Burst(bool headless)
{
    string path = Path.Combine(work.FullName, $"{headless}.json");
    using (var audio = new LoopAudio(new LoopOptions { AudioTrace = path }, headless))
    {
        audio.Mixer.VoiceLimit = 3;
        var clip = new SoundClip(new float[2400]);
        audio.Play(new(clip, Group: AudioGroup.Dialogue));
        for (int i = 0; i < 100; i++) audio.Play(new(clip) { Emitter = 7, EmitterLimit = 2 });
        audio.EndTick();
        var report = audio.Report();
        if (audio.EmitterDrops != 98 || audio.Stolen != 0 || (int)report["starts"]! != 3 ||
            !headless && (audio.Driver != "dummy" || (int)report["clipsQueued"]! != 3 || audio.Faults != 0))
            throw new Exception(report.ToJsonString());
    }
    return JsonNode.Parse(File.ReadAllText(path))!["log"]!;
}
