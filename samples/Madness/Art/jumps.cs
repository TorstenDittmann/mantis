#!/usr/bin/env dotnet
// Plays the game and finds every moment in which the eyes are suddenly somewhere else or look another way, while the picture is not dark. A player must never be thrown about.
// Usage: dotnet run -c Release samples/Madness/Art/jumps.cs -- [CHAPTER[:BEAT]] [--until CHAPTER]
#:property PublishAot=false
#:property AssemblyName=between
#:project ../Game.csproj
using System.Numerics;
using Mantis.Rendering;
using MantisProject;

string? stage = null; int until = Book.Count; for (int i = 0; i < args.Length; i++) if (args[i] == "--until") until = int.Parse(args[++i]); else stage = args[i];
var game = new ProjectGame { Alone = true }; game.Reset(); if (stage != null) game.Journey.Reset(stage); var world = game.World; CameraPose last = default, before = default; int still = 0, found = 0; string role = "", beat = "";
while (game.Journey.Phase != Phase.Over && world.Chapter.Number <= until)
{
    game.StepCommand(default); if (game.Journey.Phase != Phase.Play) { still = 0; continue; }
    var now = game.Between(1); string who = world.Role.GetType().Name, where = $"{world.Chapter.Number}:{world.Beat.Name}";
    // What moves goes on moving. A jump is what no speed explains.
    if (world.Seamless) still = 1; if (Environment.GetEnvironmentVariable("MAD_ROLES") != null && role != who) Console.WriteLine($"{where,-16} tick {world.Tick,6}  {role} -> {who}");
    if (++still > 2 && game.Shade < .97f)
    {
        float went = Vector3.Distance(now.Eye, last.Eye), jump = Vector3.Distance(now.Eye, last.Eye + (last.Eye - before.Eye)), turn = MathF.Acos(Math.Clamp(Vector3.Dot(Way(now), Way(last)), -1, 1)) * 180 / MathF.PI, roll = MathF.Abs(now.Roll - last.Roll) * 180 / MathF.PI, wide = MathF.Abs(now.FieldOfView - last.FieldOfView) * 180 / MathF.PI;
        if (jump > .30f || turn > 14 || roll > 5 || wide > 4) { found++; Console.WriteLine($"{where,-16} tick {world.Tick,6}  {(jump > .3f ? $"{went,7:0.00} m" : "         ")} {(turn > 14 ? $"{turn,4:0}°" : "     ")} {(roll > 5 ? $"roll {roll:0}° " : "")}{(wide > 4 ? $"field {wide:0}° " : "")} {(role != who ? $"{role} -> {who}" : who)}{(beat != where ? ", a new beat" : "")}"); }
    }
    (before, last, role, beat) = (last, now, who, where);
}
Console.WriteLine($"{found} jumps"); return found > 0 ? 1 : 0;
static Vector3 Way(CameraPose pose) => Vector3.Normalize(pose.Target - pose.Eye);
