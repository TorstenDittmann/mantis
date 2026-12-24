#!/usr/bin/env dotnet
// Sculpt the arms that the player sees: a sleeve of windproof cloth, a knitted cuff, a mitten with a finger of its own for a trigger, a bare hand, and
// the torch, a lamp and an ice axe. Everything is made here, with the clay of Oathbreaker.
// Usage: dotnet run -c Release samples/Madness/Art/hands/sculpt.cs -- [arm] [torch] [lantern] [axe]     Writes arm.glb, torch.glb, lantern.glb and axe.glb next to this file.
// One right arm lies along -Z with its palm down: +Y is the back of the hand, -X the side of the thumb. The game mirrors it for the left one.
#:project ../../../../src/Mantis.Game/Mantis.Game.csproj
#:property PublishAot=false
#:include ../../../Oathbreaker/Art/foes/Clay.cs
#:include ../../../Oathbreaker/Art/foes/Mesher.cs
#:include ../../../Oathbreaker/Art/foes/Sheet.cs
#:include Kiln.cs
#:include Arm.cs
#:include Torch.cs
#:include Lantern.cs
#:include Axe.cs
using System.Runtime.CompilerServices;

var here = Path.GetDirectoryName(Here())!; bool Wanted(string name) => args.Length == 0 || args.Contains(name);
if (Wanted("arm")) Arm.Fire(here); if (Wanted("torch")) Torch.Fire(here); if (Wanted("lantern")) Lantern.Fire(here); if (Wanted("axe")) Axe.Fire(here);
static string Here([CallerFilePath] string path = "") => path;
