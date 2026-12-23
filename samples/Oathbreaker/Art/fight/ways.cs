#!/usr/bin/env dotnet
// Put the knight on many spots around each foe, in the real rooms and without a picture, and count how long the foe needs to reach
// him and strike. Finds graves, pews and tables that somebody gets stuck on.
// Usage: dotnet run samples/Oathbreaker/Art/fight/ways.cs -- [FOE...] [--spots 24] [--far 12] [--all]    --all prints every spot, not only the bad ones.
#:project ../../Game.csproj
#:property PublishAot=false
#:property AssemblyName=bout
using System.Numerics;
using MantisProject;

string Option(string name, string fallback) => args.SkipWhile(a => a != "--" + name).Skip(1).FirstOrDefault() ?? fallback;
int spots = int.Parse(Option("spots", "24")); float far = float.Parse(Option("far", "12")); bool all = args.Contains("--all"); var names = args.TakeWhile(a => !a.StartsWith("--")).ToArray();
var world = new World(); var start = Layout.Stages[0]; void Fresh() { world.Reset(new(start.Name, start.Feet, start.Yaw)); foreach (var foe in world.Foes) world.Facts.Add(foe.Id + "-met"); world.Facts.Add("radu-risen"); }
Fresh(); if (names.Length == 0) names = [.. world.Foes.Where(f => f.Mind is Mind).Select(f => f.Id)]; Console.WriteLine($"{names.Length} foes: {string.Join(' ', names)}");
foreach (string name in names)
{
    Fresh(); var first = world.Foes.Find(f => f.Id == name)!; var mind = (Mind)first.Mind!; var post = first.Feet; var random = new Random(7); var pack = Pack.Of(world); var map = pack.Map; var room = mind.Post.Room; var tests = new List<(Vector3 At, float Way)>();
    if (!map.Nearest(post, 3, out var stands)) { Console.WriteLine($"{name}: stands nowhere"); continue; }
    for (int n = 0; n < 4000 && tests.Count < spots; n++)
    {
        var at = post + new Vector3(random.NextSingle() * 2 - 1, 0, random.NextSingle() * 2 - 1) * far; if (room is { } r && (at.X < r.Min.X || at.X > r.Max.X || at.Z < r.Min.Z || at.Z > r.Max.Z)) continue;
        if (!map.Nearest(at, 1.5f, out at) || MathF.Abs(at.Y - post.Y) > 1.5f || Vector3.Distance(at, post) < 2.5f || tests.Any(t => Vector3.Distance(t.At, at) < 1)) continue;
        if (map.FindPath(stands, at) is not { Complete: true } path) continue; float length = 0; for (int i = 1; i < path.Points.Count; i++) length += Vector3.Distance(path.Points[i - 1], path.Points[i]); if (length < far * 1.8f) tests.Add((at, length));
    }
    int bad = 0, never = 0, fell = 0; float worst = 0, sum = 0;
    foreach (var (at, way) in tests)
    {
        Fresh(); world.Foes.RemoveAll(f => f.Id != name); var foe = world.Foes[0]; var hero = world.Hero; hero.Place(at, MathF.Atan2(post.X - at.X, post.Z - at.Z)); for (int t = 0; t < 40; t++) world.Advance(default); if (MathF.Abs(hero.Feet.Y - at.Y) > .4f) { fell++; continue; }
        foe.Knock(world, Heft.Light, Vector3.UnitZ * .01f, Vector3.UnitX); int near = -1, struck = -1; float still = 0, longest = 0; Vector3 stood = foe.Feet; var log = ""; int t0 = 0;
        for (int t = 0; t < 60 * 15 && struck < 0; t++)
        {
            hero.Untouchable = true; world.Advance(default); float apart = Vector3.Distance(foe.Feet, hero.Feet); if (near < 0 && apart < 3) near = t; if (foe.Motion is { Cuts.Length: > 0 }) { struck = t; if (near < 0) near = t; } if (near < 0 && foe.Knows()) { if (Vector3.Distance(foe.Feet, stood) > .5f) (stood, still) = (foe.Feet, 0); else if (++still > longest) { longest = still; log = $"{foe.Feet:0.0} {foe.Doing}"; } }
            if (t % 60 == 0) t0++;
        }
        float ideal = way / (foe.Kind.Run * foe.Kind.Scale) * 60 + 40; sum += near < 0 ? 900 : near; bool slow = near < 0 || near > ideal * 1.6f + 60 || struck < 0 || longest > 180; if (near < 0 || struck < 0) never++; if (slow) bad++; worst = MathF.Max(worst, near < 0 ? 900 : near / ideal);
        if (slow || all) Console.WriteLine($"  {name} from {post:0.0} to {at:0.0}, way {way:0.0} m: near after {near} (could be {ideal:0}), strikes after {struck}, longest stop {longest} at {log}, ends {foe.Feet:0.0} {foe.Doing} {(foe.Mind as Mind)!.Doing}");
    }
    Console.WriteLine($"{name,-10} {tests.Count} spots, {bad} bad, {never} never reached, mean {sum / Math.Max(1, tests.Count - fell):0} ticks{(fell > 0 ? $", {fell} spots where nobody can stand" : "")}");
}

static class More { public static bool Knows(this Fighter foe) => foe.Mind is Mind { Knows: true }; }
