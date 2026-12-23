// Play keys in the practice yard without a picture and print how the body moves, to check climbs, falls and landings.
// With --moves knight,ilie it goes through all moves of these kinds instead and tells where a step comes too late.
// Usage: dotnet run samples/Oathbreaker/Art/fight/climb.cs -- --at 2,-6.5 --play "0-200:n,14:j" [--stage yard] [--ticks 120] [--quiet]
#:project ../../Game.csproj
#:property PublishAot=false
#:property AssemblyName=bout
using System.Numerics;
using MantisProject;

string Option(string name, string fallback) => args.SkipWhile(a => a != "--" + name).Skip(1).FirstOrDefault() ?? fallback;
Environment.SetEnvironmentVariable("OATH_STAGE", Option("stage", "yard")); Environment.SetEnvironmentVariable("OATH_AT", Option("at", "2,-6.5")); if (Environment.GetEnvironmentVariable("OATH_BOT") == null) Environment.SetEnvironmentVariable("OATH_PLAY", Option("play", "0-200:n,14:j"));
var world = new World(); var from = Layout.Stages.FirstOrDefault(s => s.Name == Option("stage", ""), ("yard", default, MathF.PI)); world.Reset(new(from.Name, from.Feet, from.Yaw)); var hero = world.Hero; bool quiet = args.Contains("--quiet"); int ticks = int.Parse(Option("ticks", "120"));
(int Bone, string Name, float Limit)[] joints = [(Rig.Hips, "hips", .03f), (Rig.Head, "head", .05f), (Rig.HandR, "hand.R", .09f), (Rig.HandL, "hand.L", .09f), (Rig.ForeR, "elbow.R", .10f), (Rig.ForeL, "elbow.L", .10f), (Rig.ShinL, "knee.L", .09f), (Rig.ShinR, "knee.R", .09f), (Rig.FootL, "foot.L", .10f), (Rig.FootR, "foot.R", .10f)];
if (args.Contains("--moves"))
{
    // Every move of a kind from a stand: how far the legs hold the hips back, because a step comes too late, and the hardest jolt of hips and head.
    foreach (string who in Option("moves", "knight").Split(',')) foreach (var move in Sheet.Kinds[who]().Moves.Values)
    {
        var level = new Level([new Bare()]); level.Reset(); var place = new World(level); var self = place.Hero = new("hero", default, 0, Sheet.Kinds[who]()) { Ready = true }; for (int t = 0; t < 30; t++) self.Step(place, default);
        (float Far, float At) strain = default, hips = default, head = default; Vector3 a = self.Joint(Rig.Hips).Position, b = self.Joint(Rig.Head).Position, va = default, vb = default; Vector3 Tip() => self.Joint(Rig.Sword).Position + Vector3.Transform(Vector3.UnitZ * .9f, self.Joint(Rig.Sword).Rotation); var tip = Tip(); int seen = 0; self.Start(move);
        for (int t = 1; t < move.Length + 12; t++)
        {
            place.Advance(default); if (seen == 0 && Vector3.Distance(tip, Tip()) > .06f) seen = t; if (self.Strain.Length() > strain.Far) strain = (self.Strain.Length(), self.Doing == Doing.Moving ? self.At : -t); Jolt(Rig.Hips, ref a, ref va, ref hips); Jolt(Rig.Head, ref b, ref vb, ref head);
            void Jolt(int bone, ref Vector3 old, ref Vector3 v, ref (float Far, float At) most) { var at = self.Joint(bone).Position; var now = at - old; if ((now - v).Length() > most.Far) most = ((now - v).Length(), self.Doing == Doing.Moving ? self.At : -t); (old, v) = (at, now); }
        }
        Console.WriteLine($"{who,-12} {move.Name,-12} held {strain.Far * 100,5:0.0} cm at {strain.At,5:0.0}   hips {hips.Far * 100,5:0.0} at {hips.At,5:0.0}   head {head.Far * 100,5:0.0} at {head.At,5:0.0}   seen after {seen} ticks{(move.Cuts.Length > 0 ? $", cuts {move.Cuts[0].From}-{move.Cuts[^1].To}, next {move.Next}, stops {move.Cuts[0].Stop}, goes {Vector3.Distance(self.Feet, default):0.00} m" : "")}{(strain.Far > .06f ? "   <- step" : "")}");
    }
    return;
}
foreach (var foe in world.Foes) world.Facts.Add(foe.Id + "-met"); var was = new Vector3[Rig.Count]; var speed = new Vector3[Rig.Count];
for (int t = 0; t < ticks; t++)
{
    world.Advance(Spar.Play(world) ?? default); var pops = "";
    foreach (var (bone, name, limit) in joints) { var at = hero.Joint(bone).Position; var v = at - was[bone]; float jump = (v - speed[bone]).Length() / limit; was[bone] = at; speed[bone] = v; if (t > 3 && jump > 1) pops += $" {name} x{jump:0.0}"; }
    string cues = string.Join(" ", world.Cues.Select(c => $"{c.Name}:{c.Strength:0.0}")) + string.Concat(world.Foes.Where(f => Option("foe", "") is var id && (id == "" ? f == world.Foes[0] : f.Id == id)).Select(f => $" | foe {f.Doing} {f.Health:0} {f.Stance:0} at {f.Feet:0.0} yaw {f.Yaw * 180 / MathF.PI:0}{(f.Guarding ? " guards" : "")} {f.Motion?.Name}"));
    if (world.Tick >= int.Parse(Option("from", "0")) && (!quiet || pops != "" || cues != "")) Console.WriteLine($"{world.Tick,4} {hero.Doing,-8} {hero.Climb?.Now,-6} {hero.Feet:0.00} drawn {hero.PlacementAt(1).Translation.Y:0.00} {hero.PlacementAt(1).Translation.Z:0.00} soles {hero.Soles.Left.At.Y:0.00} {hero.Soles.Right.At.Y:0.00} |{pops} | {cues}");
}

sealed class Bare : Place
{
    public override void Lay(Level level) => level.Box(-40, 40, -1, 0, -40, 40);
    public override void Draw(Mantis.Rendering.Scene scene, World world, in Sight sight) { }
}
