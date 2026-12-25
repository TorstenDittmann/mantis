#!/usr/bin/env dotnet
// Make the people of Night Parade. Usage: dotnet run -c Release samples/NightParade/Art/folk/folk.cs -- look OUT.png [face|eyes|mouth|turn]
#:property PublishAot=false
#:property AllowUnsafeBlocks=true
#:include Clay.cs
#:include Who.cs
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
#:include Pose.cs
#:include Cloth.cs
#:include Kimono.cs
#:include Palm.cs
#:include Dress.cs
using System.Numerics;
using System.Runtime.CompilerServices;

// The first word may be a name.
if (args.Length > 0 && Who.Of(args[0]).Name == args[0]) { Who.Is = Who.Of(args[0]); args = args[1..]; }
if (args is ["look", var file, ..])
{
    var head = Head.Sculpt(); string what = args.Length > 2 ? args[2] : "turn"; bool grey = args.Contains("grey"); var face = Head.Mm(0, -18, -20); var skin = grey ? null : new Skin(head, p => head.At(p));
    Look.View[] views = what switch
    {
        "face" => [new(0, 0, face, .24f), new(35, 5, face, .24f, -50)],
        "eyes" => [new(0, 0, Head.Mm(0, -2, 0), .075f), new(45, 0, Head.Mm(30, 0, -8), .06f)],
        "mouth" => [new(0, 0, Head.Mm(0, -55, 0), .085f), new(50, -10, Head.Mm(5, -55, 0), .085f), new(90, 0, Head.Mm(0, -45, 0), .1f), new(0, -40, Head.Mm(0, -48, 0), .085f)],
        "one" => [new(25, 3, face, .26f)],
        _ => [new(0, 0, face, .27f), new(38, 0, face, .27f), new(90, 0, Head.Mm(0, -18, -78), .27f), new(0, 0, face, .27f, -70), new(-30, -28, face, .27f), new(150, 10, Head.Mm(0, -18, -78), .27f)]
    };
    var (w, h, columns) = what switch { "face" => (620, 760, 2), "eyes" => (700, 450, 1), "mouth" => (540, 480, 2), "one" => (380, 470, 1), _ => (420, 520, 3) };
    Look.Sheet(file, head, views, w, h, columns, skin == null ? null : skin.Shade);
}
else if (args is ["seat", var seen, ..])
{
    var parts = Dress.Seat(out var pose); Glb.Write(Path.Combine(Path.GetDirectoryName(Here())!, "oyuki_seat.glb"), pose.Joints, parts); Glb.Write(Path.Combine(Path.GetDirectoryName(Here())!, "oyuki_tail.glb"), pose.Joints, [Dress.Tail(parts, pose)]); if (seen != "-") foreach (var (paper, view, at, high) in new[] { (seen, new (float, float)[] { (0, 8), (35, 15), (180, 10) }, new Vector3(0, .36f, .08f), .82f), (seen.Replace(".png", "-hands.png"), [(0, 35), (0, 10), (60, 60)], (pose["hand.L"] + pose["hand.R"]) / 2 + new Vector3(0, .01f, .02f), .26f) })
        Kimono.Picture(paper, parts.Select(p => (p.Hide.At, p.Hide.Normal, (IReadOnlyList<int>)p.Hide.Index, p.Name switch { "silk" => new Vector3(.62f, .56f, .45f), "belt" or "knot" => new(.07f, .08f, .13f), "cord" => new(.4f, .08f, .06f), "comb" => new(.55f, .33f, .13f), "sock" or "shirt" => new(.8f), _ => new Vector3(.62f, .42f, .32f) })), view, at, high, 600, 620);
}
else if (args is ["drape", var sheet, ..])
{
    float Number(int i, float or) => args.Length > i ? float.Parse(args[i], System.Globalization.CultureInfo.InvariantCulture) : or; var (cloth, pose) = Kimono.Drape(Number(2, 1), Number(3, 0)); var body = Mesher.Cast(pose.Body(), .004f, 30000); body.Index = [.. body.Index.Chunk(3).Where(t => { var m = (body.At[t[0]] + body.At[t[1]] + body.At[t[2]]) / 3; float skin(string j) => Vector3.Distance(m, pose[j]); return m.Y > pose["neck"].Y - .06f && MathF.Abs(m.X) < .06f || skin("hand.L") < .11f || skin("hand.R") < .11f || skin("foot.L") < .14f || skin("foot.R") < .14f; }).SelectMany(t => t)]; float y = Number(2, 1) > .5f ? .40f : .66f;
    Kimono.Picture(sheet, [(body.At, body.Normal, body.Index, new(.62f, .42f, .32f)), (cloth.At, cloth.Normals(), cloth.Index, new(.78f, .74f, .66f))], [(0, 8), (40, 15), (90, 5), (180, 8)], new(0, y, .08f), Number(2, 1) > .5f ? 1.0f : 1.45f, 480, 560);
}
else
{
    // Everything, or only what is named: head, skin, small (skin at half size, for a first look).
    var here = Path.GetDirectoryName(Here())!; bool Wanted(string name) => args.Length == 0 || args.Contains(name); var clay = Head.Sculpt();
    if (Wanted("head")) Oven.Head_(here, clay, Frame.Joints, Frame.Head, Frame.Bone("head"), Frame.Bone("neck"), Frame.Bone("chest"));
    if (Wanted("hair")) Oven.Hair(here, clay, Frame.Joints, Frame.Head, Frame.Bone("head"));
    if (Wanted("seat")) { var worn = Dress.Seat(out var pose); Glb.Write(Path.Combine(here, "oyuki_seat.glb"), pose.Joints, worn); Glb.Write(Path.Combine(here, "oyuki_tail.glb"), pose.Joints, [Dress.Tail(worn, pose)]); }
    if (Wanted("skin")) Oven.Pictures(here, "oyuki_face", clay, 4096, 4096); else if (args.Contains("small")) Oven.Pictures(here, "oyuki_face", clay, 2048, 2048); Oven.Card(here, "oyuki_face");
}
static string Here([CallerFilePath] string path = "") => path;
