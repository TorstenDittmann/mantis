#!/usr/bin/env dotnet
// Make every sound and all the music of Oathbreaker from arithmetic: struck steel, moving air, breath, strings and pipes. Only the spoken
// lines are recordings, and this puts them in their place.
// Usage: dotnet run -c Release samples/Oathbreaker/Art/sound/foundry.cs -- [NAME...]   Names are prefixes. Without any, everything is made.
// Writes Art/sound/ogg/*.ogg with ffmpeg and lists them in Art/recipes/sound.json.
#:property PublishAot=false
#:property Optimize=true
#:include Dsp.cs
#:include Steel.cs
#:include Ground.cs
#:include Air.cs
#:include Voices.cs
#:include Lines.cs
#:include Orchestra.cs
#:include Score.cs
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
book.Takes("harness", 10, (k, d) => Steel.Harness(d, k / 9.0).Low(6500), -24);
book.Takes("thud", 7, (k, d) => Steel.Thud(d, .3 + .1 * k), -6, 3);
book.Takes("crack", 8, (k, d) => Steel.Crack(d), -10, 3);
book.Takes("boom", 4, (k, d) => Steel.Boom(d), -9, 3);
book.Takes("dent", 7, (k, d) => Steel.Dent(d), -14, 3);
book.Takes("strain", 8, (k, d) => Steel.Strain(d, d.Between(.34, .56)), -25, 3);
book.Takes("tread", 7, (k, d) => Steel.Tread(d), -20, 3);
book.Takes("swing_long", 7, (k, d) => Steel.Swing(d, d.Between(.44, .56), d.Between(31, 37), 1.25, .0060, d.Between(.56, .66), 2.6), -15);
// ---------------------------------------------------------------- the ground
book.Takes("step_snow", 9, (k, d) => Ground.Snow(d, .8), -22);
book.Takes("step_stone", 9, (k, d) => Ground.Stone(d, .8), -21);
book.Takes("step_wood", 8, (k, d) => Ground.Wood(d, .8), -20);
book.Takes("step_water", 6, (k, d) => Ground.Water(d, .8), -20);
book.Takes("step_dirt", 7, (k, d) => Ground.Dirt(d, .8), -22);
book.Takes("timber", 6, (k, d) => Ground.Timber(d), -13.5);
book.Takes("dishes", 6, (k, d) => Ground.Dishes(d), -15.5);
book.Takes("bones", 8, (k, d) => Ground.Bones(d), -19);
book.Takes("rubble", 5, (k, d) => Ground.Rubble(d, d.Between(1.6, 2.4), .8, 18), -14);


// ---------------------------------------------------------------- weather, water and fire
book.Wide("bed_gorge", d => Air.Wind(d, 34, 1, .45, 150, 1000, .9), -24, 2);
book.Wide("bed_wall", d => Air.Wind(d, 31, 1.2, 1, 210, 1500, .6), -22, 2);
book.Wide("bed_yard", d => Air.Wind(d, 29, .6, .3, 180, 700, .5), -28, 2);
book.Wide("bed_river", d => Air.River(d, 23), -28, 2);
book.Wide("bed_crypt", d => Air.Room(d, 27, [58, 87.5, 131, 196], .5, 260), -25.5, 2);
book.Wide("bed_chapel", d => Air.Room(d, 26, [73, 110, 147, 220, 330], .8, 320), -28, 2);
book.Wide("bed_hall", d => Air.Room(d, 28, [49, 73.5, 98, 147, 220], .8, 300), -25, 2);
book.Wide("bed_fallen", d => Voices.Fallen(d, 21), -28, 2);
book.Bed("fire", 3, d => Air.Fire(d, 13, 1), -22);
book.Bed("torch", 3, d => Air.Fire(d, 11, .45), -26);
book.Bed("flame", 2, d => Air.BlueFlame(d, 12), -25);
book.Bed("sear", 1, d => Air.Sear(d, 9), -20);
book.Takes("gust", 5, (k, d) => Air.Gust(d, d.Between(2.6, 4)), -21, 3);
book.Takes("ignite", 4, (k, d) => Air.Ignite(d, d.Between(.85, 1.2)), -16);
book.Takes("drip", 9, (k, d) => Air.Drip(d), -24, 3);
book.Takes("banner", 6, (k, d) => Air.Banner(d), -24, 3);
// ---------------------------------------------------------------- big and old things
book.Takes("portcullis", 1, (k, d) => Air.Portcullis(d, .733), -11, 5);
book.Takes("door", 2, (k, d) => Air.Door(d, 1.5), -14);
book.Takes("creak", 6, (k, d) => Air.Hinge(d, d.Between(.9, 1.9), d.Between(220, 460)), -26, 3);
book.Takes("chain", 4, (k, d) => Air.Chain(d, d.Between(.7, 1.3), 9, 14), -26, 3);
book.Takes("collapse", 4, (k, d) => Air.Collapse(d, d.Between(3.2, 4.2), 1 + .2 * k), -9.5, 5);
book.Takes("groan", 3, (k, d) => Air.Collapse(d, 3, .35).Low(700), -18);
book.Takes("glass", 3, (k, d) => Air.Glass(d), -13);
book.Takes("bell", 1, (k, d) => Air.Toll(d, 220, 9), -13, 5);
// ---------------------------------------------------------------- hands
book.Takes("draw", 3, (k, d) => Air.Draw(d), -17);
book.Takes("chisel", 3, (k, d) => Air.Chisel(d), -14);
book.Takes("drink", 3, (k, d) => Air.Drink(d), -20);
book.Takes("page", 5, (k, d) => Air.Paper(d), -24);
book.Takes("heart", 1, (k, d) => Air.Heart(d), -18);
// ---------------------------------------------------------------- the menu: strings of the cimbalom and paper
int[] strings = [62, 64, 65, 69, 67];
book.Takes("ui_move", 5, (k, d) => Orchestra.Hammer(strings[k] + 12, .35).Shape(t => Math.Exp(-t / .16)), -26, 3);
book.Takes("ui_turn", 4, (k, d) => Orchestra.Hammer(74 + 2 * k, .25).Shape(t => Math.Exp(-t / .07)), -27, 3);
book.Takes("ui_choose", 2, (k, d) => Dsp.New(2.4).Mix(Orchestra.Hammer(62, .7)).Mix(Orchestra.Hammer(69, .6), .012, .8).Mix(Orchestra.Hammer(74, .5), .024, .6), -21, 3);
book.Takes("ui_open", 2, (k, d) => Air.Paper(d).Level(1).Mix(Orchestra.Hammer(50, .5), .1, .6), -22, 3);
book.Takes("ui_close", 2, (k, d) => Air.Paper(d).Level(1).Mix(Orchestra.Hammer(57, .4), .02, .3), -23, 3);
// ---------------------------------------------------------------- throats
book.Takes("grab", 8, (k, d) => Steel.Grab(d), -21, 3);
book.Takes("plunge", 3, (k, d) => Voices.Plunge(d, d.Between(120, 140), 1), -15);
book.Takes("veil", 5, (k, d) => Air.Veil(d), -21);
book.Takes("wings", 3, (k, d) => Air.Wings(d), -16);
book.Takes("cloak", 4, (k, d) => Air.Cloak(d), -17);
book.Takes("feathers", 9, (k, d) => Air.Feathers(d), -24);
book.Takes("ash", 5, (k, d) => Air.Ash(d), -18);
book.Takes("tear", 5, (k, d) => Air.Tear(d), -18);
book.Takes("bat", 5, (k, d) => Air.Bat(d), -24, 3);
book.Takes("flutter", 7, (k, d) => Air.Flutter(d), -20, 3);
book.Takes("howl", 4, (k, d) => Voices.Howl(d, 1 + k % 3), -22, 3);
book.Takes("raven", 4, (k, d) => Voices.Raven(d), -23, 3);
book.Takes("moan", 9, (k, d) => Voices.Moan(d), -21);
book.Takes("lunge", 7, (k, d) => Voices.Growl(d, d.Between(.6, .9), d.Between(104, 140), .92), -17);
book.Takes("shriek", 7, (k, d) => Voices.Shriek(d, d.Between(.7, 1.2), d.Between(680, 1050)), -14);
book.Takes("yelp", 6, (k, d) => Voices.Shriek(d, d.Between(.34, .5), d.Between(430, 620)), -16);
book.Takes("hiss", 6, (k, d) => Voices.Hiss(d), -20);
book.Takes("click", 5, (k, d) => Voices.Clicks(d), -24);
book.Takes("sleeper", 4, (k, d) => Voices.Sleeper(d), -27, 3);
book.Takes("gone", 5, (k, d) => Voices.Dying(d, d.Between(120, 190), 1.02, .6, .7), -17);
book.Takes("effort", 9, (k, d) => Voices.Effort(d, 152, .3 + .08 * k, 1, .15).Behind(.25), -21);
book.Takes("hurt", 7, (k, d) => Voices.Hurt(d, 156, .45 + .08 * k, 1, .2).Behind(.25), -18);
book.Takes("dying", 5, (k, d) => Voices.Dying(d, 138, 1, .3, .2).Behind(.25), -18);
book.Takes("inhale", 5, (k, d) => Voices.Pant(d, true, k / 4.0).Behind(.25), -26, 3);
book.Takes("exhale", 5, (k, d) => Voices.Pant(d, false, k / 4.0).Behind(.25), -25, 3);
book.Takes("brother_effort", 9, (k, d) => Voices.Effort(d, 124, .45 + .06 * k, .93, .3).Behind(.25), -18);
book.Takes("brother_hurt", 6, (k, d) => Voices.Hurt(d, 128, .5 + .08 * k, .93, .3).Behind(.25), -17);
book.Takes("brother_dying", 5, (k, d) => Voices.Dying(d, 118, .93, .6, .3).Behind(.25), -17);
book.Takes("radu_effort", 8, (k, d) => Voices.Effort(d, 104, .45 + .06 * k, .9, .25).Walls(d, .1), -17);
book.Takes("radu_hurt", 6, (k, d) => Voices.Hurt(d, 110, .55 + .08 * k, .9, .3).Walls(d, .1), -15);
book.Takes("radu_roar", 4, (k, d) => Voices.Roar(d, 1.6 + .35 * k), -10.5, 5);
book.Takes("radu_burning", 4, (k, d) => Voices.Roar(d, 2.4).Mix(Voices.Shriek(d, 2.2, 540), .05, .35), -11);
// ---------------------------------------------------------------- what is said, from the recordings in voices
foreach (var (id, who) in Lines.Cast(Path.Combine(here, "voices/cast.json")))
{
    string name = id.Replace("-", ""), file = Path.Combine(here, "voices", id + ".ogg");
    // The knight tells the beginning and the end over the picture. Everything else is said in the castle.
    if (id.StartsWith("opening") || id.StartsWith("end")) { book.Said("say_" + name, d => Lines.Tell(file), -18, 3); continue; }
    book.Said("say_" + name, d => Lines.Speak(who, file), -18, 3); if (who == "radu") book.Said("wall_" + name, d => Lines.Whisper(d, file), -22, 0, 24000);
}

// ---------------------------------------------------------------- the music
Score.Write(book);

book.Run();

// List every sound that exists, also those that were not made this time. What is longer than a second and a half is read while it plays.
// Otherwise the game would stop for a moment to unpack a whole line of speech when somebody opens his mouth. Many fires burn at once, so
// they are unpacked and share it.
var sounds = new JsonObject();
foreach (string file in Directory.GetFiles(folder, "*.ogg").Order(StringComparer.Ordinal))
{
    string path = "sound/ogg/" + Path.GetFileName(file);
    bool burns = Path.GetFileName(file).Split('_')[0] is "fire" or "torch" or "flame";
    sounds["sound_" + Path.GetFileNameWithoutExtension(file)] = !burns && Seconds(File.ReadAllBytes(file)) > 1.5 ? new JsonObject { ["path"] = path, ["stream"] = true } : path;
}
File.WriteAllText(Path.Combine(here, "../recipes/sound.json"), new JsonObject { ["sounds"] = sounds }.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");
Console.WriteLine($"{sounds.Count} sounds, {new DirectoryInfo(folder).GetFiles("*.ogg").Sum(f => f.Length) / 1e6:F1} MB");

// The last page of an Ogg file says how many samples came before its end.
static double Seconds(byte[] ogg) => BitConverter.ToInt64(ogg, ogg.AsSpan().LastIndexOf("OggS"u8) + 6) / (double)Dsp.Rate;

static string Here([CallerFilePath] string path = "") => path;
