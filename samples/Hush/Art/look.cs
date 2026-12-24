#!/usr/bin/env dotnet
// Take pictures of the game while a list of keys plays it.
// Usage: dotnet run -c Release samples/Hush/Art/look.cs -- OUT [--size W H] [--every N] STEP...
//   begin           leave the title
//   @TICK           follow the recorded run up to a tick
//   W+S:60          hold keys for 60 ticks: W A S D shift space f r click
//   turn:YAW,PITCH  look somewhere, in degrees; yaw 0 is north and it turns to the right
//   put:X,Y,Z,UX,UY,UZ   cling to a place, with this way up
//   man:NAME,X,Y,Z  put a man somewhere
//   eye:X,Y,Z,YAW,PITCH | eye:off   look from another place
//   bare            the picture of the game without its words
//   around:NAME,DISTANCE,ANGLE,HEIGHT   look at a man, or at "you"
//   out:NAME        his lantern goes out
//   lamps           light every lamp
//   heart:NAME      he carries the heart
//   end:dead | end:dawn   the light wins, or the night is over
//   shot            take a picture
#:project ../Game.csproj
#:project ../../../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
#:property AssemblyName=pilot
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using Mantis.Game;
using Mantis.Native;
using Mantis.Rendering;
using MantisProject;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
string folder = args[0];
int W = 960, H = 540, every = 0, n = 0;
var steps = new List<string>();
for (int i = 1; i < args.Length; i++)
    if (args[i] == "--size") (W, H) = (int.Parse(args[++i]), int.Parse(args[++i]));
    else if (args[i] == "--every") every = int.Parse(args[++i]);
    else steps.Add(args[i]);
Directory.CreateDirectory(folder);
var clock = Stopwatch.StartNew();
var game = new ProjectGame();
game.Reset();
using var host = new NativeHost(W, H, true, "Hush", "standard");
Console.WriteLine($"ready {clock.Elapsed.TotalSeconds:F1} s");
double yaw = 0, pitch = -.2;
Func<CameraPose>? eye = null;
void Draw(string? path = null) { game.Spectator = eye?.Invoke(); host.Draw(game.Draw(true, (float)W / H, 0, 1), path); }
void Shot()
{
    string path = Path.Combine(folder, $"{n++:00}.png");
    // The light in the rooms and the smoothing over time need some frames.
    for (int k = 0; k < 4; k++) Draw(k == 3 ? path : null);
    var you = game.You;
    Console.WriteLine($"{path} tick {game.Tick} {game.Phase} at {you.At:F1} up {you.Up:F1} {(you.Flies ? "flies" : "")} {host.DrawCalls} draws, {host.Triangles / 1000}k triangles, {clock.Elapsed.TotalSeconds:F1} s");
}
void Step(PlayerCommand command)
{
    game.StepCommand(command);
    if (every > 0 && game.Tick % every == 0) Shot();
    else if (game.Tick % 90 == 0) Draw();
}
PlayerCommand Keys(string keys, bool first)
{
    double x = 0, y = 0;
    PlayerButtons held = 0;
    foreach (string key in keys.Split('+'))
        switch (key)
        {
            case "W": y += 1; break; case "S": y -= 1; break; case "A": x -= 1; break; case "D": x += 1; break;
            case "shift": held |= PlayerButtons.Sprint; break; case "space": held |= PlayerButtons.Jump; break; case "f": held |= PlayerButtons.Interact; break;
            case "r": held |= PlayerButtons.Reload; break; case "click": held |= PlayerButtons.Fire; break; case "" or "wait": break;
            default: throw new ArgumentException($"Unknown key '{key}'.");
        }
    return new(x, y, yaw, pitch, 0, held, first ? held : 0, 0, AbsoluteLook: true);
}
foreach (string step in steps)
{
    var (what, rest) = step.Split(':', 2) is { Length: 2 } two ? (two[0], two[1]) : (step, "");
    float[] Numbers(int skip = 0) => [.. rest.Split(',').Skip(skip).Select(float.Parse)];
    if (step == "shot") Shot();
    else if (step == "begin") { Step(default); Step(Keys("click", true)); (yaw, pitch) = (game.Yaw, game.Pitch); }
    else if (what.StartsWith('@')) { Draw(); foreach (var input in game.CommandReplay.Inputs) { if (input.Tick <= game.Tick) continue; if (input.Tick > int.Parse(what[1..])) break; game.StepCommand(input.Input); } Draw(); }
    else if (what == "turn") { var v = Numbers(); (yaw, pitch) = (v[0] * Math.PI / 180, v[1] * Math.PI / 180); }
    else if (what == "put") { var v = Numbers(); game.Put(new(v[0], v[1], v[2]), new(v[3], v[4], v[5]), yaw, pitch); }
    else if (what == "man") { var v = Numbers(1); var man = game.Men.First(m => m.Who.Name == rest.Split(',')[0]); man.Arrive(new(v[0], v[1], v[2]), v.Length > 3 ? (int)v[3] : 0); }
    else if (what == "out") game.Men.First(m => m.Who.Name == rest).Lit = false;
    else if (what == "heart") game.TakeHeart(game.Men.First(m => m.Who.Name == rest));
    else if (step == "end:dead") game.Perish();
    else if (step == "end:dawn") game.Finish();
    else if (step == "lamps") foreach (var lamp in game.Lamps) lamp.Lit = true;
    else if (step == "eye:off") eye = null;
    else if (step == "bare") eye = () => game.Phase == Phase.Title ? game.Idle(1) : game.Shot(1);
    else if (what == "eye") { var v = Numbers(); float a = v[3] * MathF.PI / 180, b = v[4] * MathF.PI / 180; var at = new Vector3(v[0], v[1], v[2]); eye = () => new(at, at + new Vector3(MathF.Sin(a) * MathF.Cos(b), MathF.Sin(b), -MathF.Cos(a) * MathF.Cos(b)), 1.0f); }
    else if (what == "around")
    {
        var v = Numbers(1);
        string who = rest.Split(',')[0];
        eye = () => { var at = who == "you" ? game.You.Ground : game.Men.First(m => m.Who.Name == who).Feet + new Vector3(0, 1.1f, 0); float a = v[1] * MathF.PI / 180; return new(at + new Vector3(MathF.Sin(a) * v[0], v[2], MathF.Cos(a) * v[0]), at, .8f); };
    }
    else for (int i = 0, count = int.Parse(rest); i < count; i++) Step(Keys(what, i == 0));
}
