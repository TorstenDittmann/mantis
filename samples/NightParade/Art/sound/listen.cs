#!/usr/bin/env dotnet
// Hear a stretch of the game without a picture, much faster than it plays: the pilot hunts, and the mixer of the engine writes what a player hears.
// dotnet run -c Release samples/NightParade/Art/sound/listen.cs -- OUT.wav [play|hour|title|contract:ID|walker:HOW|wake|walk:PLACE@HOUR|stand:PLACE@HOUR|stand:X,Z,DEGREES@HOUR] [FROM=0] [SECONDS=120] [--skill .8] [--seed 3] [--only effects,ambience,music,dialogue,ui] [--told]
// --walk goes straight on in a staged place. --told lists every cue with its second, and those that have no recording. Prepare the assets first.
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
// --solo coast-clap leaves only these cues, with commas between them, to measure one sound in its place.
if (Flag("--solo", "") is { Length: > 0 } solo)
{
    var of = (IDictionary<string, MantisProject.Sounds.Layer[]>)typeof(MantisProject.Sounds.Layers).GetField("Of", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!.GetValue(null)!;
    foreach (string cue in of.Keys.Where(k => !solo.Split(',').Contains(k)).ToArray()) of[cue] = [];
    // A cue that is played from outside of a tick is heard one tick later.
    if (args.Any(a => a.StartsWith("cue:"))) foreach (string cue in of.Keys.ToArray()) of[cue] = [.. of[cue].Select(l => l with { After = l.After + .02f })];
}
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
// In the middle of a place, as "place:" shows it from outside. A pond has no middle to stand in: there one stands at its edge.
static string Middle(string place) { var ask = place.Split('@'); var spot = Isle.Of(ask[0]); return ask[0] is "mill" or "fireflies" ? "place:" + place : FormattableString.Invariant($"at:{spot.At.X + 3:F1},{spot.At.Z + 3:F1},0@{ask[1]}"); }
// The title waits for a button.
var begin = new PlayerCommand(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump);
if (what == "wake") what = "contract:wake";
if (what == "title") { var game = new ProjectGame(); game.Reset(); while (game.Tick < last) { game.StepCommand(default); Hear(game); } }
// The first hour as somebody plays it who has never seen it, the same that rounds.cs measures.
else if (what == "hour") Newcomer.Record(last, int.Parse(Flag("--seed", "3")), float.Parse(Flag("--skill", ".55"), CultureInfo.InvariantCulture), (Verdict)int.Parse(Flag("--verdict", "3")), (g, _) => Hear(g));
else if (what == "play" || what.StartsWith("contract:")) Pilot.Record(last, int.Parse(Flag("--seed", "3")), float.Parse(Flag("--skill", ".8"), CultureInfo.InvariantCulture), watch: (g, _) => Hear(g), contract: what == "play" ? null : what[9..]);
else if (what.StartsWith("walker"))
{
    // Down the mill road, with somebody behind you. walker:let steps aside, walker:bow bows, walker:chased strikes.
    string how = what.Contains(':') ? what[7..] : ""; var game = new ProjectGame { Staged = "walker:" + how + "@22" }; game.Reset(); game.StepCommand(begin); var guide = new MantisProject.Yokai.WalkerGuide(how);
    while (game.Tick < last) { game.StepCommand(guide.Press(game)); Hear(game); }
}
else if (what.StartsWith("vixen:"))
{
    // Over the frozen lake with the vixen. vixen:believes breaks in, vixen:blade makes her drop the lantern.
    var game = new ProjectGame { Staged = what + "@21" }; game.Reset(); game.StepCommand(begin); var guide = new MantisProject.Hounds.KuzuhaGuide(what[6..]);
    while (game.Tick < last) { game.StepCommand(guide.Press(game)); Hear(game); }
}
else if (what.StartsWith("whiteout:"))
{
    // Behind a dog through the snowstorm on the pass. whiteout:settled goes the whole way.
    var game = new ProjectGame { Staged = what + "@21" }; game.Reset(); game.StepCommand(begin); var guide = new MantisProject.Hounds.WhiteoutGuide(what[9..]);
    while (game.Tick < last) { game.StepCommand(guide.Press(game)); Hear(game); }
}
else if (what == "litter") { var game = new ProjectGame { Staged = "litter" }; game.Reset(); game.StepCommand(begin); while (game.Tick < last) { game.StepCommand(default); Hear(game); } }
else if (what.StartsWith("mikoshi:")) { var game = new ProjectGame { Staged = what + "@7" }; game.Reset(); game.StepCommand(begin); var guide = new MantisProject.Yokai.MikoshiGuide(what[8..]); while (game.Tick < last) { game.StepCommand(guide.Press(game)); Hear(game); } }
else if (what.StartsWith("find:"))
{
    // find:x,z,yaw@hour;Words of the handle: stands there for three seconds and does it. What follows from it follows.
    var ask = what[5..].Split(';'); var game = new ProjectGame { Staged = "at:" + ask[0] }; game.Reset(); game.StepCommand(begin); foreach (string fact in ask.Skip(2)) game.Facts[fact.Split('=')[0]] = fact.Split('=')[1];
    bool done = false; while (game.Tick < last)
    {
        PlayerCommand c = default; if (!done && game.Tick > 120 && ask.Length > 1 && MantisProject.Island.Finds.Handles(game).FirstOrDefault(h => h.Text == ask[1]) is { } it)
        {
            var to = it.At - game.Hunter.Eyes; var sight = game.Hunter.Sight; double side = Math.Atan2(to.X * sight.Z - to.Z * sight.X, to.X * sight.X + to.Z * sight.Z), up = Math.Asin(to.Y / to.Length()) - Math.Asin(sight.Y);
            c = game.Offer?.Id == it.Id && game.Tick > 180 ? new(Pressed: PlayerButtons.Interact, Held: PlayerButtons.Interact) : new(LookX: -side * .1, LookY: up * .1); done = game.Offer?.Id == it.Id && game.Tick > 180;
        }
        game.StepCommand(c); Hear(game); if (game.Tick == 400 && !done) Console.WriteLine($"nobody can do that here: {game.Hunter.Feet:F1}");
    }
}
else if (what.StartsWith("once:"))
{
    // once:last-blow:watch@21 stands in a place and plays one cue after eight seconds, two metres ahead: what does the world do around it?
    var ask = what.Split(':'); var game = new ProjectGame { Staged = "place:" + ask[2] }; game.Reset(); game.StepCommand(begin);
    while (game.Tick < last) { game.StepCommand(default); if (game.Tick == 480) game.Cue(ask[1], game.Hunter.Eyes + game.Hunter.Ahead * 2); Hear(game); }
}
else if (what.StartsWith("cue:"))
{
    // cue:comes-kasa:8:180 plays one cue again and again, eight metres away and right behind one's back. cue:met-ice:1.5:0:.7 plays it with that strength.
    var ask = what.Split(':'); float off = float.Parse(ask[2]), turn = float.Parse(ask[3]) * MathF.PI / 180; var game = new ProjectGame { Staged = "place:watch@21" }; game.Reset(); game.StepCommand(begin);
    while (game.Tick < last) { game.StepCommand(default); var h = game.Hunter; var side = new System.Numerics.Vector3(-h.Ahead.Z, 0, h.Ahead.X); if (game.Tick % 120 == 60) game.Cue(ask[1], h.Eyes + h.Ahead * (MathF.Cos(turn) * off) + side * (MathF.Sin(turn) * off) - new System.Numerics.Vector3(0, 1.2f, 0), ask.Length > 4 ? float.Parse(ask[4], CultureInfo.InvariantCulture) : 1); Hear(game); }
}
else if (what.StartsWith("hunt:"))
{
    // hunt:water:fight begins a contract at a step, and the player who tests it plays on from there.
    var game = new ProjectGame { Staged = what + "@" + Flag("--hour", "21") }; game.Reset(); game.StepCommand(begin); if (what == "hunt:water:fight") (game.Facts["water.name"], game.Facts["water.sign.comb"]) = ("tsurara", "1"); var random = new Mantis.Core.SeededRandom(int.Parse(Flag("--seed", "5")), 4); float skill = float.Parse(Flag("--skill", ".8"), CultureInfo.InvariantCulture);
    while (game.Tick < last) { game.StepCommand(MantisProject.Hunt.Of(what.Split(':')[1])!.Guide(game, random, skill)); Hear(game); }
}
else if (what.StartsWith("roads:"))
{
    // Two men go home on two roads. roads:0 goes with the one who laughs, roads:1 with the one who does not hear; roads:1:marsh:called begins at that step, with that answer.
    var ask = what[6..].Split(':'); var game = new ProjectGame { Staged = "hunt:roads@6.4" }; game.Reset(); game.StepCommand(begin); var random = new Mantis.Core.SeededRandom(5, 4); int pick = int.Parse(ask[0]);
    void Step() { MantisProject.Tale.Parting.Of(game).Pick = game.Fact("roads.first") == "" ? pick : ask.ElementAtOrDefault(2) switch { "more" or "called" => 1, "silent" or "kept" => 2, _ => 0 }; game.StepCommand(MantisProject.Hunt.Of("roads")!.Guide(game, random, .5f)); }
    if (ask.Length > 1) while (game.Fact("hunt.roads") != ask[1] && game.Tick < 60 * 1500) Step(); if (ask.Length > 1) (first, last) = (first + (int)game.Tick, last + (int)game.Tick); while (game.Tick < last) { Step(); Hear(game); }
}
else if (what.StartsWith("whole:") || what.StartsWith("rest:"))
{
    // The whole game as the player of "rounds.cs -- whole" plays it: whole:shy, whole:curious, whole:hurried. OUT.wav holds FROM and SECONDS of it, and OUT.txt says of every second: when, where, what runs, how loud in dB (mean, loudest tick, highest peak),
    // what speaks, which loops play how loud, and every cue with its distance. --minutes is the length. With --only one group of sounds is measured. See whole.py.
    // rest:PLACE@HOUR writes the same of somebody who stands still there. See rest.py.
    bool rests = what.StartsWith("rest:"); var kind = rests ? default : Enum.Parse<MantisProject.Wanderer.Kind>(what[6..], true); var game = rests ? new ProjectGame { Staged = Middle(what[5..]) } : new ProjectGame { Leans = MantisProject.Wanderer.Mild(kind) }; game.Reset(); if (rests) game.StepCommand(begin);
    var guide = rests ? null : new MantisProject.Wanderer(game, int.Parse(Flag("--seed", "4")), kind); int most = rests ? last : 3600 * int.Parse(Flag("--minutes", "240"));
    using var log = new StreamWriter(Path.ChangeExtension(path, ".txt")); var cues = new List<string>(); double sum = 0, tick = 0, peak = 0; var loops = new AudioLoops(); string voice = ""; static double Db(double v) => Math.Round(10 * Math.Log10(v + 1e-12));
    while (game.Tick < most && !(game.Fact("parade.end") != "" && game.Running == null))
    {
        game.StepCommand(guide?.Think() ?? default); cues.AddRange(game.Told); if (game.VoiceTicks > 0) voice = game.Voice;
        if (only != "") foreach (var group in Enum.GetValues<AudioGroup>()) if (!only.Split(',').Contains(group.ToString().ToLowerInvariant())) game.Audio[group] = 0;
        if (game.Tick >= first && game.Tick < last) mixer.Capture ??= WaveRecorder.Create(path, 48000); else if (mixer.Capture != null) { mixer.Capture.Dispose(); mixer.Capture = null; }
        player.Advance(game); mixer.Mix(block); double now = 0; foreach (float v in block) { now += v * v; peak = Math.Max(peak, Math.Abs(v)); if (Math.Abs(v) > .88f) loud++; } sum += now; tick = Math.Max(tick, now); if (game.Tick % 60 != 0) continue;
        loops.Clear(); if (game.Stage == Stage.Play) game.Loops(loops); string beds = string.Join(' ', Enumerable.Range(0, loops.Count).Select(i => loops[i]).Select(l => $"{l.Key}:{l.Sound.Volume:F2}{(l.Sound.Position is { } at ? $"@{System.Numerics.Vector3.Distance(at, game.Hunter.Eyes):F0}" : "")}"));
        log.WriteLine(string.Join('\t', game.Tick / 60, $"{game.Hour:F1}", game.Weather, game.Here?.Id ?? "road", $"{game.Running?.Id}", $"{game.Rival?.GetType().Name}", game.Hunter.Act, Db(sum / 96000), Db(tick / 1600), Math.Round(20 * Math.Log10(peak + 1e-6)), voice.Replace('\n', ' '), beds, string.Join(';', cues)));
        (sum, tick, peak, voice) = (0, 0, 0, ""); cues.Clear();
    }
    seconds = game.Tick / 60; power = 0;
}
else if (what.StartsWith("near:"))
{
    // near:isa:amagaura:hunt.ladle=killed@11 stands two metres in front of somebody in a place, with facts, and hears what that person says of oneself.
    var ask = what[5..].Split('@'); var parts = ask[0].Split(':'); string facts = string.Concat(parts.Skip(2).Select(f => ":" + f));
    ProjectGame There(string staged) { var g = new ProjectGame { Staged = staged + facts + "@" + ask[1] }; g.Reset(); g.StepCommand(begin); return g; }
    var spot = Isle.Of(parts[1]).At; var game = There(FormattableString.Invariant($"at:{spot.X + 3:F1},{spot.Z + 3:F1},0")); for (int i = 0; i < 30; i++) game.StepCommand(default); var soul = game.Souls.FirstOrDefault(o => o.Id == parts[0]); var shore = MantisProject.Coast.Neighbours.Of(game).All.FirstOrDefault(o => o.Id == parts[0]);
    var feet = soul?.Feet ?? shore?.Feet ?? throw new ArgumentException("nobody knows where " + parts[0] + " is"); var ahead = soul?.Ahead ?? shore?.Ahead ?? new(0, 0, 1);
    var stand = feet + System.Numerics.Vector3.Normalize(new System.Numerics.Vector3(ahead.X, 0, ahead.Z)) * 2; Console.WriteLine($"{parts[0]} at {feet:F1}"); game = There(FormattableString.Invariant($"at:{stand.X:F2},{stand.Z:F2},0"));
    while (game.Tick < last) { game.StepCommand(default); Hear(game); }
}
else if (what == "armour")
{
    // The armour on the road after the last cut, three seconds after the beginning. Nobody has to win for it.
    var game = new ProjectGame { Staged = "longroads:fight@" + Flag("--hour", "22") }; game.Reset(); game.StepCommand(begin);
    while (game.Tick < last) { if (game.Tick == 180) { MantisProject.Blade.Nights.Of(game).Lost.Go(MantisProject.Blade.Alone.Falls); game.Hush(); } game.StepCommand(default); Hear(game); }
}
else if (what.StartsWith("hands:"))
{
    // What people do with their hands afterwards: hands:pier the mallet, hands:pot the supper on the beach, hands:hoe the grave, hands:shuts and hands:opens the door of Kume. --off says how many metres away one stands.
    string which = what[6..]; float off = float.Parse(Flag("--off", "4"), CultureInfo.InvariantCulture); var at = which switch { "pier" => MantisProject.Coast.Supper.Works(-.3f, -off), "pot" => MantisProject.Coast.Supper.Fire, "hoe" => MantisProject.Folk.Answers.Digger, _ => MantisProject.White.EarlyDoor.Before }; if (which is "shuts" or "opens") at += MantisProject.White.EarlyDoor.Out * off; else if (which != "pier") at.Z += off;
    var game = new ProjectGame { Staged = FormattableString.Invariant($"at:{at.X:F2},{at.Z:F2},0{(which == "pier" ? ":hunt.ladle=killed" : which == "hoe" ? ":hunt.roots=bound" : "")}@{Flag("--hour", which switch { "pier" => "10", "pot" => "18", "hoe" => "11", "shuts" => "16.9", _ => "4.6" })}") }; game.Reset(); game.StepCommand(begin);
    float was = -1; while (game.Tick < last) { game.StepCommand(default); Hear(game); if (which is "shuts" or "opens" && MantisProject.White.Tokowa.Opened(game) is var open && open != was) { if (was is 0 or 1 or -1 || open is 0 or 1 || MathF.Abs(open - was) > .2f) Console.WriteLine($"{game.Tick / 60.0,7:F2}  the door stands open {open:F2}"); was = open; } }
}
else if (what.StartsWith("meets:"))
{
    // meets:palmer@12.5 stands on the road before that person, turns to the edge and lets them go by. Ids are in Folk/Travellers.cs and Folk/Passing.cs, facts follow as in stand. --talks speaks to them.
    string id = what[6..].Split('@')[0].Split(':')[0]; var game = new ProjectGame { Staged = "travellers:" + what[6..] }; game.Reset(); foreach (string fact in args.Where(a => a.Contains('=') && !a.StartsWith("--"))) game.Facts[fact.Split('=')[0]] = fact.Split('=')[1]; game.StepCommand(begin); bool said = false;
    while (game.Tick < last)
    {
        var one = MantisProject.Folk.Travellers.Of(game, id); if (args.Contains("--talks") && !said && MantisProject.Exact.Far(one.Feet, game.Hunter.Feet) < 5.5f && MantisProject.Folk.Travellers.Handles(game).FirstOrDefault(h => h.Id == "road." + id) is { } hand) { said = true; hand.Use(game); Console.WriteLine($"{game.Tick / 60.0,7:F2}  {id} says {one.Text}"); } game.StepCommand(game.Tick < 40 ? new(MoveX: 1) : default); Hear(game);
        if (game.Tick % 180 == 0) Console.WriteLine($"{game.Tick / 60.0,7:F2}  {id} at {MantisProject.Exact.Far(one.Feet, game.Hunter.Feet):F1} m, {(one.There ? "on the road" : "not there")}, offer {game.Offer?.Text}");
    }
}
else if (what.StartsWith("binds:"))
{
    // binds:ape puts the first beast of the game on its knees in its den after two seconds, and ties the knot from the eighth on. --lets lets go of it once before that.
    var game = new ProjectGame { Staged = "ape:den" }; game.Reset(); game.StepCommand(begin); bool lets = args.Contains("--lets"); int pictures = game.Pictures;
    while (game.Tick < last)
    {
        int t = (int)game.Tick; if (t == 60) game.Ape.Go(MantisProject.Great.Mood.Stalk); if (t == 120) game.Ape.Health = 0; bool ties = game.Chapter == MantisProject.Chapter.Judge && t > 480 && !(lets && t is > 520 and < 620) && game.Pictures == pictures; game.StepCommand(ties ? new(Held: PlayerButtons.Reload) : default); Hear(game);
        if (t % 60 == 0) Console.WriteLine($"{t / 60,4}  {game.Chapter} {game.Ape.Mood} tied {game.Bound:F2} pictures {game.Pictures}");
    }
}
else if (what == "birds:rises")
{
    // All of them sit, and in the sixth second they see who stands there.
    var game = new ProjectGame { Staged = "birds:tame@" + Flag("--hour", "10") }; game.Reset(); game.StepCommand(begin); while (game.Tick < last) { if (game.Tick == 360) game.Facts.Remove("birds"); game.StepCommand(default); Hear(game); }
}
else if (what.StartsWith("three:"))
{
    // three:kill fights the three on the road who ask for the sword. three:kill:heavy holds every cut until it is a heavy one, so that they stagger.
    var ask = what.Split(':'); var game = new ProjectGame { Staged = "longroads:ask@21" }; game.Reset(); game.StepCommand(begin); var guide = new MantisProject.Blade.AskGuide(ask[1]); int holds = 0;
    while (game.Tick < last) { var press = guide.Press(game); if (ask.Length > 2 && (press.Pressed & PlayerButtons.Fire) != 0) holds = 44; if (holds-- > 0) press = press with { Held = press.Held | PlayerButtons.Fire }; game.StepCommand(press); Hear(game); }
}
else if (what.StartsWith("silk:")) { var game = new ProjectGame { Staged = "silk:guide@19.5" }; game.Reset(); game.StepCommand(begin); var guide = new MantisProject.Yokai.SilkGuide(what[5..]); while (game.Tick < last) { game.StepCommand(guide.Press(game)); Hear(game); } }
else if (what.StartsWith("beans:")) { var game = new ProjectGame { Staged = what + "@10" }; game.Reset(); game.StepCommand(begin); var guide = new MantisProject.Yokai.BeansGuide(what[6..]); while (game.Tick < last) { game.StepCommand(guide.Press(game)); Hear(game); } }
else if (what.StartsWith("coldfire:"))
{
    // At the fire that warms nobody. coldfire:truth is asked by Oyuki, coldfire:bowls by the bearer.
    var game = new ProjectGame { Staged = what + "@21" }; game.Reset(); game.StepCommand(begin); var guide = new MantisProject.Hounds.ColdfireGuide(what[9..]);
    while (game.Tick < last) { game.StepCommand(guide.Press(game)); Hear(game); }
}
else
{
    string place = what[(what.IndexOf(':') + 1)..]; var game = new ProjectGame { Staged = what.StartsWith("left:") || what.StartsWith("shoes") || what.StartsWith("street:") || what.StartsWith("beach:") || what.StartsWith("birds:") || what.StartsWith("mornings:") || what.StartsWith("noodles:") || what.StartsWith("tokowa") || what.StartsWith("nets:") || what.StartsWith("cave:") || what.StartsWith("fort:") || what.StartsWith("bees:") || what.StartsWith("well:") || what.StartsWith("dry:") || what.StartsWith("row:") || what.StartsWith("count:") || what.StartsWith("tanuki:") || what.StartsWith("salt:") || what.StartsWith("umbrellas:") || what.StartsWith("monkeys:") || what.StartsWith("travellers:") || what.StartsWith("longroads:") || what.StartsWith("nozuchi:") || what.StartsWith("temple:") || what.StartsWith("roots:") || what.StartsWith("wetwoman:") || what.StartsWith("skiff:") || what.StartsWith("ferry:") || what.StartsWith("lord:") || what.StartsWith("ladle:") || what.StartsWith("ape:") || what.StartsWith("wary:") || what.StartsWith("parade:") || what.StartsWith("seat:") || what.StartsWith("wreck:") || what.StartsWith("isa:") ? what : (place.Contains(',') ? "at:" : "place:") + place }; game.Reset(); game.StepCommand(begin);
    // well:close --press calls into the well three times and takes the first answer each time.
    if (what.StartsWith("well:") && args.Contains("--press")) while (game.Tick < last) { if (game.Tick % 400 == 100) MantisProject.Hounds.Backchat.Handles(game).FirstOrDefault(h => h.Id == "well.call")?.Use(game); game.StepCommand(game.Tick % 400 == 160 ? new PlayerCommand(Held: Mantis.Game.PlayerButtons.Interact, Pressed: Mantis.Game.PlayerButtons.Interact) : default); Hear(game); }
    while (game.Tick < last) { game.StepCommand(what.StartsWith("walk") || args.Contains("--walk") ? new PlayerCommand(MoveY: 1) : default); Hear(game); }
}
mixer.Capture?.Dispose();
Console.WriteLine($"{what}: {seconds} s, mean {10 * Math.Log10(power / (seconds * 96000.0) + 1e-12):F1} dB, peak {20 * Math.Log10(worst + 1e-9):F1} dB, at the limit {loud / 96.0:F0} ms, {player.Dropped} dropped, {player.Stolen} replaced, {mixer.DecodeErrors + mixer.Faults} faults");
return 0;
