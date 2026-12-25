#!/usr/bin/env dotnet
// Hear a stretch of the game without a picture, much faster than it plays: the game goes by its goals, and the mixer of the engine writes what a player hears.
// Usage: dotnet run samples/Madness/Art/listen.cs -- OUT.wav STAGE [SECONDS=60] [--only effects,ambience,music,dialogue,ui]      STAGE is a chapter or chapter:beat
// Prepare the assets first. MAD_SOUND=log also lists what plays, and the cues that have no sound. MAD_RUN=0 stands still instead.
#:property PublishAot=false
#:property AssemblyName=listen
#:project ../Game.csproj
using Mantis.Core;
using Mantis.Game;
using MantisProject;

if (args.Length < 2) { Console.Error.WriteLine("Name a file and a stage."); return 1; }
int only = Array.IndexOf(args, "--only"); var groups = only > 0 ? args[only + 1].Split(',') : null; Environment.SetEnvironmentVariable("MAD_STAGE", args[1]); int seconds = args.Length > 2 && int.TryParse(args[2], out int s) ? s : 60;
if (File.Exists(args[0])) File.Delete(args[0]); var game = new ProjectGame { Alone = Environment.GetEnvironmentVariable("MAD_RUN") != "0" }; game.Reset(); int chapter = game.World.Chapter.Number; Stock.Fetch([.. Shelves.For(chapter)], true); if (Stock.Core.Sounds.Count == 0) Console.Error.WriteLine("There are no sounds. Run the preparation first.");
var mixer = new SoundMixer(48000) { Capture = WaveRecorder.Create(args[0], 48000) }; var player = new AudioPlayer(mixer); var block = new float[1600]; double power = 0, worst = 0; int loud = 0;
for (int tick = 0; tick < seconds * 60; tick++)
{
    game.StepCommand(default); if (game.World.Chapter.Number != chapter) Stock.Fetch([.. Shelves.For(chapter = game.World.Chapter.Number)], true); if (groups != null) foreach (var group in Enum.GetValues<AudioGroup>()) if (!groups.Contains(group.ToString().ToLowerInvariant())) game.Audio[group] = 0;
    player.Advance(game); mixer.Mix(block); foreach (float v in block) { power += v * v; worst = Math.Max(worst, Math.Abs(v)); if (Math.Abs(v) > .88f) loud++; }
}
mixer.Capture.Dispose(); Console.WriteLine($"{args[1]}: {seconds} s, mean {10 * Math.Log10(power / (seconds * 96000.0) + 1e-12):F1} dB, peak {20 * Math.Log10(worst + 1e-9):F1} dB, at the limit {loud / 96.0:F0} ms, {player.Dropped} dropped, {player.Stolen} replaced, {mixer.DecodeErrors + mixer.Faults} faults, last beat {game.World.Beat.Name}");
return 0;
