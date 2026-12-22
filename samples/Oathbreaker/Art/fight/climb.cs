// Play keys in the practice yard without a picture and print how the body moves, to check climbs, falls and landings.
// Usage: dotnet run samples/Oathbreaker/Art/fight/climb.cs -- --at 2,-6.5 --play "0-200:n,14:j" [--stage yard] [--ticks 120] [--quiet]
#:project ../../Game.csproj
#:property PublishAot=false
#:property AssemblyName=bout
using System.Numerics;
using MantisProject;

string Option(string name, string fallback) => args.SkipWhile(a => a != "--" + name).Skip(1).FirstOrDefault() ?? fallback;
Environment.SetEnvironmentVariable("OATH_STAGE", Option("stage", "yard")); Environment.SetEnvironmentVariable("OATH_AT", Option("at", "2,-6.5")); Environment.SetEnvironmentVariable("OATH_PLAY", Option("play", "0-200:n,14:j"));
var world = new World(); var from = Layout.Stages.FirstOrDefault(s => s.Name == Option("stage", ""), ("yard", default, MathF.PI)); world.Reset(new(from.Name, from.Feet, from.Yaw)); var hero = world.Hero; bool quiet = args.Contains("--quiet"); int ticks = int.Parse(Option("ticks", "120"));
(int Bone, string Name, float Limit)[] joints = [(Rig.Hips, "hips", .03f), (Rig.Head, "head", .05f), (Rig.HandR, "hand.R", .09f), (Rig.HandL, "hand.L", .09f), (Rig.ForeR, "elbow.R", .10f), (Rig.ForeL, "elbow.L", .10f), (Rig.ShinL, "knee.L", .09f), (Rig.ShinR, "knee.R", .09f), (Rig.FootL, "foot.L", .10f), (Rig.FootR, "foot.R", .10f)];
var was = new Vector3[Rig.Count]; var speed = new Vector3[Rig.Count];
for (int t = 0; t < ticks; t++)
{
    world.Advance(Spar.Play(world) ?? default); var pops = "";
    foreach (var (bone, name, limit) in joints) { var at = hero.Joint(bone).Position; var v = at - was[bone]; float jump = (v - speed[bone]).Length() / limit; was[bone] = at; speed[bone] = v; if (t > 3 && jump > 1) pops += $" {name} x{jump:0.0}"; }
    string cues = string.Join(" ", world.Cues.Select(c => $"{c.Name}:{c.Strength:0.0}"));
    if (world.Tick >= int.Parse(Option("from", "0")) && (!quiet || pops != "" || cues != "")) Console.WriteLine($"{world.Tick,4} {hero.Doing,-8} {hero.Climb?.Now,-6} {hero.Feet:0.00} drawn {hero.PlacementAt(1).Translation.Y:0.00} {hero.PlacementAt(1).Translation.Z:0.00} soles {hero.Soles.Left.At.Y:0.00} {hero.Soles.Right.At.Y:0.00} |{pops} | {cues}");
}
