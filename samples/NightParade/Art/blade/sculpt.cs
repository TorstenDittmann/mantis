#!/usr/bin/env dotnet
// Sculpt what the hunter sees of himself: a bare hand, a sleeve of quilted indigo hemp that is laced to the arm, an iron guard for the left one, a string
// of beads for the right one, and the katana with its scabbard. Everything is made here, with the clay of Oathbreaker and the hand of Madness.
// Usage: dotnet run -c Release --file samples/NightParade/Art/blade/sculpt.cs -- [arm] [katana]     Writes arm.glb and katana.glb next to this file.
// One right arm lies along -Z with its palm down: +Y is the back of the hand, -X the side of the thumb. The game mirrors it for the left one.
// The katana stands on its pommel: +Y is the point, +Z the edge, and the right hand closes around the origin.
#:project ../../../../src/Mantis.Game/Mantis.Game.csproj
#:property PublishAot=false
#:include ../../../Oathbreaker/Art/foes/Clay.cs
#:include ../../../Oathbreaker/Art/foes/Mesher.cs
#:include ../../../Oathbreaker/Art/foes/Sheet.cs
#:include Kiln.cs
#:include Hand.cs
#:include Arm.cs
#:include Katana.cs
using System.Runtime.CompilerServices;

var here = Path.GetDirectoryName(Here())!; bool Wanted(string name) => args.Length == 0 || args.Contains(name);
if (Wanted("arm")) Arm.Fire(here); if (Wanted("katana")) Katana.Fire(here);
static string Here([CallerFilePath] string path = "") => path;
