#!/usr/bin/env dotnet
// Carve the stones and furniture of the castle's inside, then pack them for the game.
// Usage: dotnet run samples/Oathbreaker/Art/inside/quarry.cs -- hall|rubble|fittings|crypt|leavings|chapel|ante|woodwork|cloth|mural|feast|wreck [--draft] [--look NAME...] [--render DIR]
//   --draft cuts everything twice as coarse. --look only cuts the pieces whose names start so and draws them in clay.
#:project ../../../../src/Mantis.Game/Mantis.Game.csproj
#:package SkiaSharp@3.119.1
#:package SkiaSharp.NativeAssets.Linux.NoDependencies@3.119.1
#:property PublishAot=false
#:property NoWarn=CA2266
#:property ServerGarbageCollection=true
#:include Field.cs
#:include Solid.cs
#:include Reducer.cs
#:include Pack.cs
#:include Preview.cs
#:include Mould.cs
#:include Yard.cs
#:include HallStone.cs
#:include HallVault.cs
#:include Tracery.cs
#:include HallWall.cs
#:include Hall.cs
#:include Fittings.cs
#:include Bones.cs
#:include Crypt.cs
#:include Chapel.cs
#:include Woodwork.cs
#:include Cloth.cs
#:include Feast.cs
#:include ../../Inside/HallPlan.cs
#:include ../../Inside/Wicks.cs
#:include ../../Inside/CryptPlan.cs
#:include ../../Inside/ChapelPlan.cs
using System.Runtime.CompilerServices;

string[] After(string flag) => [.. args.SkipWhile(a => a != flag).Skip(1).TakeWhile(a => !a.StartsWith("--"))];
var yard = new Yard(Path.GetDirectoryName(Here())!, args.Contains("--draft"), After("--look"), After("--render").FirstOrDefault() ?? "/tmp/quarry");
foreach (string job in args.TakeWhile(a => !a.StartsWith("--")))
    switch (job)
    {
        case "hall": Hall.Carve(yard); break;
        case "rubble": Hall.Rubble(yard); break;
        case "fittings": Fittings.Carve(yard); break;
        case "crypt": Crypt.Stones(yard); break;
        case "chapel": Chapel.Stones(yard); break;
        case "ante": Chapel.Stairs(yard); break;
        case "woodwork": Woodwork.Carve(yard); break;
        case "wreck": Woodwork.Break(yard); break;
        case "cloth": Cloth.Hang(yard); break;
        case "feast": Feast.Make(yard); break;
        case "mural": Chapel.Plaster(yard); break;
        case "leavings": Crypt.Leavings(yard); break;
        default: Console.Error.WriteLine($"Unknown: {job}"); return 1;
    }
return 0;

static string Here([CallerFilePath] string path = "") => path;
