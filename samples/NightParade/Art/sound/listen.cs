#!/usr/bin/env dotnet
// Hear a stretch of the game without a picture, much faster than it plays: the pilot hunts, and the mixer of the engine writes what a player hears.
// dotnet run -c Release samples/NightParade/Art/sound/listen.cs -- OUT.wav [play|contract:ID|walker:HOW|wake|walk:PLACE@HOUR|stand:PLACE@HOUR] [FROM=0] [SECONDS=120] [--skill .8] [--seed 3] [--only effects,ambience,music,dialogue,ui] [--told]
// --told lists every cue with its second, and those that have no recording. Prepare the assets first.
#:project ../../Game.csproj
#:property PublishAot=false
#:property AssemblyName=listen
using System.Globalization;
using Mantis.Core;
using Mantis.Game;
using MantisProject;
using MantisProject.Island;

string Flag(string name, string other) { int i = Array.IndexOf(args, name); return i > 0 && i + 1 < args.Length ? args[i + 1] : other; }
var plain = args.TakeWhile(a => !a.StartsWith("--")).ToArray();
string path = plain[0], what = plain.Length > 1 ? plain[1] : "play"; double from = plain.Length > 2 ? double.Parse(plain[2], CultureInfo.InvariantCulture) : 0, seconds = plain.Length > 3 ? double.Parse(plain[3], CultureInfo.InvariantCulture) : 120;
var only = Flag("--only", ""); bool told = args.Contains("--told"); if (File.Exists(path)) File.Delete(path);
var mixer = new SoundMixer(48000); var player = new AudioPlayer(mixer); var block = new float[1600]; double power = 0, worst = 0; int loud = 0, first = (int)(from * 60), last = first + (int)(seconds * 60); string chapter = "";
void Hear(ProjectGame game)
{
    if (only != "") foreach (var group in Enum.GetValues<AudioGroup>()) if (!only.Split(',').Contains(group.ToString().ToLowerInvariant())) game.Audio[group] = 0;
    if (told && game.Chapter.ToString() != chapter) Console.WriteLine($"{game.Tick / 60.0,7:F2}  == {chapter = game.Chapter.ToString()}");
    if (told && game.Tick >= first && game.Tick < last) foreach (string line in game.Told) Console.WriteLine($"{game.Tick / 60.0,7:F2}  {line}");
    // A second before the beginning, so that the beds are there when it starts.
    if (game.Tick < first - 60 || game.Tick >= last) return;
    if (game.Tick >= first) mixer.Capture ??= WaveRecorder.Create(path, 48000);
    player.Advance(game); mixer.Mix(block); if (game.Tick < first) return;
    foreach (float v in block) { power += v * v; worst = Math.Max(worst, Math.Abs(v)); if (Math.Abs(v) > .88f) loud++; }
}
// The title waits for a button.
var begin = new PlayerCommand(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump);
if (what == "play" || what.StartsWith("contract:")) Pilot.Record(last, int.Parse(Flag("--seed", "3")), float.Parse(Flag("--skill", ".8"), CultureInfo.InvariantCulture), watch: (g, _) => Hear(g), contract: what == "play" ? null : what[9..]);
else if (what.StartsWith("walker"))
{
    // Down the mill road, with somebody behind you. walker:let steps aside, walker:bow bows, walker:chased strikes.
    string how = what.Contains(':') ? what[7..] : ""; var game = new ProjectGame { Staged = "walker:" + how + "@22" }; game.Reset(); game.StepCommand(begin); var guide = new MantisProject.Yokai.WalkerGuide(how);
    while (game.Tick < last) { game.StepCommand(guide.Press(game)); Hear(game); }
}
else if (what == "wake")
{
    // Into Momiji on the first morning, to the long table that stands in the street. One after the other sees who has come in.
    var town = Isle.Of("momiji").At; float Far(System.Numerics.Vector3 a, System.Numerics.Vector3 b) => MathF.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));
    var road = Isle.Beds.First(); var table = road.Skip(1).MinBy(p => MathF.Abs(Far(p, town) - 25)); var start = road.Where(p => Far(p, table) < 60).MaxBy(p => Far(p, town)); int near = 0;
    var game = new ProjectGame { Staged = FormattableString.Invariant($"at:{start.X:F1},{start.Z:F1},0@6.4") }; game.Reset(); game.StepCommand(begin);
    while (game.Tick < last)
    {
        var me = game.Hunter.Feet; float far = Far(me, table); var to = road.Where(p => Far(p, table) < Far(me, table) - 2).Append(table).MinBy(p => Far(p, me)) - me; if (far < 9) near++; float Left(int from) => Math.Clamp(5 - MathF.Floor((near - from) / 38f), 0, 5) / 5;
        game.Table.Talk(Ground.On(table + new System.Numerics.Vector3(-2.4f, 0, 0), 1), Left(100), Ground.On(table + new System.Numerics.Vector3(2.4f, 0, 0), 1), Left(170), Ground.On(table + new System.Numerics.Vector3(-1.4f, 0, 3), .8f));
        double turn = Math.IEEERemainder(Math.Atan2(-to.X, -to.Z) - game.Hunter.Yaw, Math.Tau); game.StepCommand(new(MoveY: far > 4 ? .6 : 0, LookX: -Math.Clamp(turn * .2, -.1, .1))); Hear(game);
        if (told && game.Tick % 300 == 0) Console.WriteLine($"{game.Tick / 60.0,7:F2}  {far:F0} m from the table");
    }
}
else
{
    string place = what[(what.IndexOf(':') + 1)..]; var game = new ProjectGame { Staged = "place:" + place }; game.Reset(); game.StepCommand(begin);
    while (game.Tick < last) { game.StepCommand(what.StartsWith("walk") ? new PlayerCommand(MoveY: 1) : default); Hear(game); }
}
mixer.Capture?.Dispose();
Console.WriteLine($"{what}: {seconds} s, mean {10 * Math.Log10(power / (seconds * 96000.0) + 1e-12):F1} dB, peak {20 * Math.Log10(worst + 1e-9):F1} dB, at the limit {loud / 96.0:F0} ms, {player.Dropped} dropped, {player.Stolen} replaced, {mixer.DecodeErrors + mixer.Faults} faults");
return 0;
