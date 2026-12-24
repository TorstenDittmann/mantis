#!/usr/bin/env dotnet
// Make the people of Night Parade. Usage: dotnet run -c Release samples/NightParade/Art/folk/folk.cs -- look OUT.png [face|eyes|mouth|turn]
// Round 1. Only this file decides whether everything is made again, so raise the number when another file here has changed.
#:property PublishAot=false
#:property AllowUnsafeBlocks=true
#:include Clay.cs
#:include Mesher.cs
#:include Through.cs
#:include Head.cs
#:include Skin.cs
#:include Look.cs
#:include Glb.cs
#:include Moves.cs
#:include Mouth.cs
#:include Frame.cs
#:include Mane.cs
#:include Oven.cs
using System.Numerics;
using System.Runtime.CompilerServices;

if (args is ["look", var file, ..])
{
    var head = Head.Sculpt(); string what = args.Length > 2 ? args[2] : "turn"; bool grey = args.Contains("grey"); var face = Head.Mm(0, -18, -20); var skin = grey ? null : new Skin(head, p => head.At(p));
    Look.View[] views = what switch
    {
        "face" => [new(0, 0, face, .24f), new(35, 5, face, .24f, -50)],
        "eyes" => [new(0, 0, Head.Mm(0, -2, 0), .075f), new(45, 0, Head.Mm(30, 0, -8), .06f)],
        "mouth" => [new(0, 0, Head.Mm(0, -55, 0), .085f), new(50, -10, Head.Mm(5, -55, 0), .085f), new(90, 0, Head.Mm(0, -45, 0), .1f), new(0, -40, Head.Mm(0, -48, 0), .085f)],
        _ => [new(0, 0, face, .27f), new(38, 0, face, .27f), new(90, 0, Head.Mm(0, -18, -78), .27f), new(0, 0, face, .27f, -70), new(-30, -28, face, .27f), new(150, 10, Head.Mm(0, -18, -78), .27f)]
    };
    var (w, h, columns) = what switch { "face" => (620, 760, 2), "eyes" => (700, 450, 1), "mouth" => (540, 480, 2), _ => (420, 520, 3) };
    Look.Sheet(file, head, views, w, h, columns, skin == null ? null : skin.Shade);
}
else
{
    // Everything, or only what is named: head, skin, small (skin at half size, for a first look).
    var here = Path.GetDirectoryName(Here())!; bool Wanted(string name) => args.Length == 0 || args.Contains(name); var clay = Head.Sculpt();
    if (Wanted("head")) Oven.Head_(here, clay, Frame.Joints, Frame.Head, Frame.Bone("head"), Frame.Bone("neck"), Frame.Bone("chest"));
    if (Wanted("hair")) Oven.Hair(here, clay, Frame.Joints, Frame.Head, Frame.Bone("head"));
    if (Wanted("skin")) Oven.Pictures(here, "oyuki_face", clay, 4096, 4096); else if (args.Contains("small")) Oven.Pictures(here, "oyuki_face", clay, 2048, 2048); Oven.Card(here, "oyuki_face");
}
static string Here([CallerFilePath] string path = "") => path;
