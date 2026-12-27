// Compare deterministic outputs from two revisions with identical seeds.
// dotnet run -c Release benchmarks/flat-digests.cs
#:project ../src/Mantis.Core/Mantis.Core.csproj
#:property PublishAot=false
using System.Numerics;
using System.Security.Cryptography;
using Mantis.Core;

var random = new Random(6742);
using var data = new MemoryStream();
using var writer = new BinaryWriter(data);
void Report(string name, int count)
{
    var bytes = data.GetBuffer().AsSpan(0, (int)data.Length);
    Console.WriteLine($"{name},{count},{bytes.Length},{Convert.ToHexString(SHA256.HashData(bytes))}");
    data.SetLength(0);
}
void Point(Vector2 v) { writer.Write(v.X); writer.Write(v.Y); }
void Hit(RayHit2D hit) { writer.Write(hit.Body); writer.Write(hit.Fraction); Point(hit.Point); Point(hit.Normal); }
Vector2 At() => new(random.NextSingle() * 96 - 48, random.NextSingle() * 80 - 40);
Rotation2D Turn() => Rotation2D.FromDegrees(random.Next(-360, 361));

Console.WriteLine("case,count,bytes,sha256");
var rules = Enumerable.Range(0, 52).Select(i => new AutoTile.Rule((TileSides)random.Next(256), i,
    i % 6 < 3 ? 0 : random.NextSingle() * 7)).ToArray();
for (int mask = 0; mask < 256; mask++)
{
    var auto = new AutoTile(rules, (TileSides)mask);
    for (int sides = 0; sides < 256; sides++)
        for (uint seed = 0; seed < 8; seed++)
            writer.Write(auto.Pick((TileSides)sides, sides - 144, mask - 127, seed));
}
Report("picks", 256 * 256 * 8);
TileShape?[] cell = [null, TileShape.Solid, TileShape.RampUp, TileShape.RampDown, TileShape.Ledge,
    TileShape.Box(.125f, .25f, .875f, .75f), TileShape.Ramp(.45f, .8f),
    TileShape.Convex([new(0, 0), new(1, 0), new(1, 1)], [new(0, 0), new(1, 1), new(0, 1)])];
TileCollider Map(int size)
{
    int[] cells = [.. Enumerable.Range(0, size * size).Select(_ => random.Next(64))];
    return new(0, 0, size, size, 4, 5, (x, y) =>
    {
        int value = cells[x + y * size];
        return cell[value % 8]?.Flipped((TileFlip)(value >> 3));
    });
}
for (int m = 0; m < 128; m++)
{
    var map = Map(16);
    writer.Write(map.Edges.Length);
    foreach (var e in map.Edges) { Point(e.A); Point(e.B); Point(e.Normal); writer.Write(e.Ledge); }
}
Report("outlines", 128);
Shape2D[] shapes = [Shape2D.Circle(.5f), Shape2D.Circle(3), Shape2D.Box(2, 1),
    Shape2D.Capsule(new(-2, -1), new(1, 2), 1), Shape2D.Convex([new(-2, -2), new(3, -1), new(1, 4)]),
    Shape2D.Convex([new(-3, -1), new(-1, -3), new(1, -3), new(3, -1), new(3, 1), new(1, 3), new(-1, 3), new(-3, 1)])];
var world = new World2D(Vector2.Zero);
for (int i = 0; i < 128; i++)
{
    var a = shapes[i % shapes.Length];
    var b = Shape2D.Circle(1.5f, new(3, 0));
    if (i % 32 == 7) world.AddTiles(Map(8), At(), layer: i % 5);
    else if (i % 9 == 0) world.AddTrigger([a, b], At(), Turn(), layer: i % 5);
    else if (i % 13 == 0) world.Add(RigidMotion.Static, Shape2D.Ledge(new(-4, 0), new(4, 0)), At());
    else world.Add(i % 3 == 0 ? RigidMotion.Static : i % 3 == 1 ? RigidMotion.Kinematic : RigidMotion.Dynamic,
        [a, b], At(), Turn(), layer: i % 5);
    if (i % 19 == 0) world.Remove(i);
    else if (i % 11 == 0) world.SetEnabled(i, false);
}
var save = world.Save();
var ids = new List<int>();
for (int i = 0; i < 12000; i++)
{
    if (i == 4000) world.AddTiles(Map(6), new(-12, -10));
    if (i == 8000) world.Restore(save);
    var a = shapes[i % shapes.Length];
    var from = At();
    var to = i % 17 == 0 ? from : At();
    var rotation = Turn();
    var filter = new RigidFilter { Layers = (uint)random.Next(32), Except = random.Next(-1, 128),
        Static = i % 4 != 1, Kinematic = i % 4 != 2, Dynamic = i % 4 != 3, Triggers = i % 3 == 0 };
    int count = world.Overlap(a, from, ids, rotation, filter);
    bool any = world.Overlaps(a, from, rotation, filter);
    if (any != (count > 0) || count != ids.Count || !ids.SequenceEqual(ids.Distinct().Order())) throw new Exception("Overlap mismatch");
    writer.Write(any);
    writer.Write(count);
    foreach (int id in ids) writer.Write(id);
    writer.Write(world.CastShape(a, from, to, out var hit, rotation, filter));
    Hit(hit);
    writer.Write(world.CastRay(from, to, out hit, filter));
    Hit(hit);
}
Report("query-groups", 12000);
var moving = new World2D();
moving.Add(RigidMotion.Static, Shape2D.Box(150, 4), new(0, 50));
int platform = moving.Add(RigidMotion.Kinematic, Shape2D.Box(6, 2), new(0, 15));
moving.AddTrigger([Shape2D.Circle(28)], new(0, 20));
for (int i = 0; i < 48; i++)
    moving.Add(RigidMotion.Dynamic, shapes[i % shapes.Length], new(8 * (i % 8) - 28, -8 * (i / 8)));
var initial = moving.Save();
for (int tick = 0; tick < 1200; tick++)
{
    if (tick == 300 || tick == 700)
        for (int i = 3; i < moving.Count; i++) moving.SetEnabled(i, false);
    if (tick == 340 || tick == 740) moving.Restore(initial);
    if (tick % 15 == 0) moving.MoveTo(platform, new(tick % 40 - 20, 16));
    moving.Step();
    writer.Write(moving.Digest());
    foreach (var e in moving.TriggerEvents) { writer.Write(e.Trigger); writer.Write(e.Body); writer.Write(e.Entered); }
    if (tick % 10 == 0) writer.Write(moving.Save());
}
Report("simulation", 1200);
