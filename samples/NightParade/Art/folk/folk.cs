#!/usr/bin/env dotnet
// Make the people of Night Parade. Usage: dotnet run -c Release samples/NightParade/Art/folk/folk.cs -- look OUT.png [face|eyes|mouth|turn]
#:property PublishAot=false
#:property AllowUnsafeBlocks=true
#:include Clay.cs
#:include Who.cs
#:include Mesher.cs
#:include Through.cs
#:include Head.cs
#:include Bones.cs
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
#:include Bare.cs
#:include Bold.cs
using System.Numerics;
using System.Runtime.CompilerServices;

// The first word may be a name.
bool named = args.Length > 0 && Who.All.Contains(args[0]); if (named) { Who.Is = Who.Of(args[0]); args = args[1..]; }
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
else if (args is ["wear", var which, var shown, ..])
{
    Kimono.Is = Dress.Shared.First(w => w.Name == which); var parts = Dress.Seat(out var pose); Kimono.Picture(shown, parts.Select(p => (p.Hide.At, p.Hide.Normal, (IReadOnlyList<int>)p.Hide.Index, p.Name switch { "silk" => new Vector3(.62f, .56f, .45f), "belt" or "knot" => new(.07f, .08f, .13f), "cord" => new(.4f, .08f, .06f), "sock" or "shirt" => new(.8f), _ => new Vector3(.62f, .42f, .32f) })), [(0, 8), (40, 15), (180, 10)], new(0, Kimono.Is.Kneel > .5f ? .36f : .62f, .04f), Kimono.Is.Kneel > .5f ? .82f : 1.4f, 420, 620); if (!Kimono.Is.Man) parts.Add(Dress.Tail(parts, pose)); Dress.Write(Path.Combine(Path.GetDirectoryName(Here())!, "wear_" + which), pose.Joints, parts);
}
else if (args is ["bath", var whose, var bathing, ..])
{
    var build = Bare.All.First(b => b.Name == whose); var file_ = Path.GetDirectoryName(Here())!; Bare.Write(file_, build);
    if (bathing != "-") { var near = Bare.Last!; Kimono.Picture(bathing, [(near.Hide.At, near.Hide.Normal, near.Hide.Index, new Vector3(.62f, .42f, .32f))], [(0, 8), (40, 15), (180, 10), (0, 60)], new(0, 1.12f, 0), build.Way == Bare.Way.Rests ? .75f : .42f, build.Way == Bare.Way.Rests ? 900 : 560, build.Way == Bare.Way.Rests ? 460 : 460); }
}
else if (args is ["seat", var seen, ..])
{
    var parts = Dress.Seat(out var pose); Dress.Write(Path.Combine(Path.GetDirectoryName(Here())!, Who.Is.Name + "_seat"), pose.Joints, parts); Glb.Write(Path.Combine(Path.GetDirectoryName(Here())!, Who.Is.Name + "_tail.glb"), pose.Joints, [Dress.Tail(parts, pose)]); if (seen != "-") foreach (var (paper, view, at, high) in new[] { (seen, new (float, float)[] { (0, 8), (35, 15), (180, 10) }, new Vector3(0, .36f, .08f), .82f), (seen.Replace(".png", "-hands.png"), [(0, 35), (0, 10), (60, 60)], (pose["hand.L"] + pose["hand.R"]) / 2 + new Vector3(0, .01f, .02f), .26f) })
        Kimono.Picture(paper, parts.Select(p => (p.Hide.At, p.Hide.Normal, (IReadOnlyList<int>)p.Hide.Index, p.Name switch { "silk" => new Vector3(.62f, .56f, .45f), "belt" or "knot" => new(.07f, .08f, .13f), "cord" => new(.4f, .08f, .06f), "comb" => new(.55f, .33f, .13f), "sock" or "shirt" => new(.8f), _ => new Vector3(.62f, .42f, .32f) })), view, at, high, 600, 620);
}
else if (args is ["drape", var sheet, ..])
{
    float Number(int i, float or) => args.Length > i ? float.Parse(args[i], System.Globalization.CultureInfo.InvariantCulture) : or; var (cloth, pose) = Kimono.Drape(Number(2, 1), Number(3, 0)); var body = Mesher.Cast(pose.Body(), .004f, 30000); body.Index = [.. body.Index.Chunk(3).Where(t => { var m = (body.At[t[0]] + body.At[t[1]] + body.At[t[2]]) / 3; float skin(string j) => Vector3.Distance(m, pose[j]); return m.Y > pose["neck"].Y - .06f && MathF.Abs(m.X) < .06f || skin("hand.L") < .11f || skin("hand.R") < .11f || skin("foot.L") < .14f || skin("foot.R") < .14f; }).SelectMany(t => t)]; float y = Number(2, 1) > .5f ? .40f : .66f;
    Kimono.Picture(sheet, [(body.At, body.Normal, body.Index, new(.62f, .42f, .32f)), (cloth.At, cloth.Normals(), cloth.Index, new(.78f, .74f, .66f))], [(0, 8), (40, 15), (90, 5), (180, 8)], new(0, y, .08f), Number(2, 1) > .5f ? 1.0f : 1.45f, 480, 560);
}
else
{
    // Everybody, or one who was named, and of them everything or only what is named: head, hair, seat, skin, bath, small (skin at half size, for a first look).
    var here = Path.GetDirectoryName(Here())!; bool all = args.Length == 0 && !named; string[] whom = all ? Who.All : [Who.Is.Name]; bool Wanted(string part) => args.Length == 0 || args.Contains(part);
    // What was made once from these very sources is kept, where MANTIS_FOUNDRY_CACHE says.
    string? store = all && Environment.GetEnvironmentVariable("MANTIS_FOUNDRY_CACHE") is { Length: > 0 } kept_ ? kept_ : null; if (store != null) { var sources = File.ReadLines(Here()).Where(l => l.StartsWith("#:include ")).Select(l => Path.Combine(here, l[10..].Trim())).Append(Here()); store = Path.Combine(store, "folk-" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData([.. sources.SelectMany(File.ReadAllBytes)]))[..16]); }
    // A copy counts as made now, since recipes.cs keeps what is newer than its start.
    static void Fetch(string from, string to) { File.Copy(from, to, true); File.SetLastWriteTimeUtc(to, DateTime.UtcNow); }
    // Clothes that several people wear.
    foreach (var wear in Dress.Shared) if (all || args.Contains(wear.Name)) 
    {
        string name = "wear_" + wear.Name; string[] files = [name + ".glb", name + "_mid.glb", name + "_far.glb"]; if (store != null && files.All(f => File.Exists(Path.Combine(store, f)))) { foreach (string f in files) Fetch(Path.Combine(store, f), Path.Combine(here, f)); continue; }
        Kimono.Is = wear; var made = Dress.Seat(out var stands); if (!wear.Man) made.Add(Dress.Tail(made, stands)); Dress.Write(Path.Combine(here, name), stands.Joints, made);
        if (store != null) try { Directory.CreateDirectory(store); foreach (string f in files) { string kept = Path.Combine(store, f); File.Copy(Path.Combine(here, f), kept + ".part", true); File.Move(kept + ".part", kept, true); } } catch (IOException) { }
    }
    Kimono.Is = new("oyuki");
    foreach (string one in whom)
    {
        Who.Is = Who.Of(one); if (store != null && File.Exists(Path.Combine(store, one + ".done"))) { foreach (string f in Directory.GetFiles(store, one + "_*")) Fetch(f, Path.Combine(here, Path.GetFileName(f))); continue; }
        var clay = Head.Sculpt(); bool first = one == "oyuki"; int wide = Who.Is.Painted ? 512 : 1024;
        if (Wanted("head")) Oven.Head_(here, clay, Frame.Joints, Frame.Head, Frame.Bone("head"), Frame.Bone("neck"), Frame.Bone("chest"));
        if (Wanted("hair")) Oven.Hair(here, clay, Frame.Joints, Frame.Head, Frame.Bone("head"));
        if (Wanted("seat") && first) { var worn = Dress.Seat(out var pose); Dress.Write(Path.Combine(here, one + "_seat"), pose.Joints, worn); Glb.Write(Path.Combine(here, one + "_tail.glb"), pose.Joints, [Dress.Tail(worn, pose)]); }
        if (Wanted("skin")) Oven.Pictures(here, one + "_face", clay, wide, wide); else if (args.Contains("small")) Oven.Pictures(here, one + "_face", clay, 512, 512);
        if (store != null) try { Directory.CreateDirectory(store); foreach (string f in Directory.GetFiles(here, one + "_*").Where(f => !f.EndsWith(".stamp"))) { string to = Path.Combine(store, Path.GetFileName(f)); File.Copy(f, to + ".part", true); File.Move(to + ".part", to, true); } File.WriteAllText(Path.Combine(store, one + ".done"), ""); } catch (IOException e) { Console.WriteLine($"  not kept: {e.Message}"); }
    }
    if (all || args.Contains("bath")) foreach (var build in Bare.All) if (all || named && build.Face == whom[0]) Bare.Write(here, build);
    // Whoever lives in the winter comes later than the village, and brings his own face.
    Oven.Card(here, "looks", [.. Who.All.Except(Who.Winter).Select(n => n + "_face")]); Oven.Card(here, "winter", [.. Who.Winter.Select(n => n + "_face")]);
}
static string Here([CallerFilePath] string path = "") => path;
