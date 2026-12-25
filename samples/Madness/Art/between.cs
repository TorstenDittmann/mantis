#!/usr/bin/env dotnet
// A screen shows pictures between two ticks, and every other tool draws whole ticks only. This one walks through all chapters and looks between the ticks: whatever moves must be halfway there in the middle, and a tick must begin where the last one ended.
// Usage: dotnet run samples/Madness/Art/between.cs -- [CHAPTER[:BEAT]] ... [--ticks N] [--only NAME,NAME]     --only looks at things whose name has one of these words. Without a chapter it looks at every beat of all fourteen.
#:property PublishAot=false
#:property AssemblyName=between
#:project ../Game.csproj
using System.Numerics;
using Mantis.Rendering;
using MantisProject;

string[]? only = null; int ticks = 240; var stages = new List<string>(); bool failed = false;
for (int i = 0; i < args.Length; i++) if (args[i] == "--ticks") ticks = int.Parse(args[++i]); else if (args[i] == "--only") only = args[++i].Split(','); else stages.Add(args[i]);
if (stages.Count == 0) stages.AddRange(Book.All.SelectMany(c => c.Beats.Select(b => $"{c.Name}:{b.Name}")));
foreach (string stage in stages)
{
    var game = new ProjectGame(); game.Reset(); var journey = game.Journey; journey.Reset(stage); foreach (float _ in game.Loading()) { }
    // What jumps, how often, and how far at most.
    var jumps = new Dictionary<string, (int Times, float Far, string Where)>(); Dictionary<string, Vector3>? ended = null; CameraPose last = default; bool cut = true; int seen = 0;
    void Jumps(string what, float far, string where) { var was = jumps.GetValueOrDefault(what); jumps[what] = (was.Times + 1, MathF.Max(was.Far, far), far > was.Far ? where : was.Where); }
    for (int tick = 0; tick < ticks && journey.Phase == Phase.Play && game.World.Beat.Name == stage.Split(':')[^1]; tick++)
    {
        int shot = game.Shot; game.StepCommand(journey.Guide()); cut = shot != game.Shot; var (from, to) = (game.Between(0), game.Between(1));
        if (!cut && tick > 0 && Vector3.Distance(from.Eye, last.Eye) + Vector3.Distance(Way(from), Way(last)) is > .001f and var gap) Jumps("the camera", gap, $"tick {tick}"); last = to;
        // Every sixth tick the whole picture.
        if (tick < 60 || tick % 6 > 1) { ended = null; continue; }
        var (a, b, c) = (Places(game.Draw(true, 16f / 9, 0, 0)), Places(game.Draw(true, 16f / 9, 0, .5f)), Places(game.Draw(true, 16f / 9, 0, .9999f))); seen++;
        foreach (var (id, at) in b) if ((only == null || only.Any(id.Contains)) && !cut && a.TryGetValue(id, out var x) && c.TryGetValue(id, out var y))
        {
            float moved = Vector3.Distance(x, y), off = Vector3.Distance(at, (x + y) / 2), near = MathF.Max(id.StartsWith("joint of arm") ? .35f : 1, Vector3.Distance(at, to.Eye));
            // One that comes into sight takes the number of another, and then it lies exactly where that one was. That is no jump.
            string what = id[..id.LastIndexOf('#')]; if (off > .004f * near && off > moved * .2f && Vector3.Distance(at, x) > .0005f && Vector3.Distance(at, y) > .0005f) Jumps(what + " is not halfway", off, $"tick {tick}, {near:0} m away");
            if (ended != null && ended.TryGetValue(id, out var z) && Vector3.Distance(x, z) is var step && step > .004f * near && step > moved * .3f && !a.Values.Any(v => Vector3.Distance(v, z) < .0005f) && !ended.Values.Any(v => Vector3.Distance(v, x) < .0005f)) Jumps(what + " begins elsewhere", step, $"tick {tick}, {near:0} m away");
        }
        ended = c;
    }
    Console.WriteLine($"{stage,-22} {seen} pictures{(jumps.Count == 0 ? ", all between the ticks" : "")}");
    foreach (var (what, (times, far, where)) in jumps.OrderByDescending(j => j.Value.Times).Take(12)) { if (times > 2) failed = true; Console.WriteLine($"    {what}: {times} times, at most {far:0.000} m ({where})"); }
}
return failed ? 1 : 0;

static Vector3 Way(CameraPose pose) => Vector3.Normalize(pose.Target - pose.Eye);

// The place of every thing that has a name and stays one thing for all three pictures.
static Dictionary<string, Vector3> Places(Scene scene)
{
    var places = new Dictionary<string, Vector3>(); var twice = new HashSet<string>();
    // Breath, snow and smoke come and go, so the third flake of one picture is not the third of the next.
    foreach (var batch in scene.Batches) if ((batch.Passes & RenderPass.Transparent) == 0 && batch.Id is not "breath") for (int i = 0; i < Math.Min(batch.Instances.Length, 24); i++)
    {
        string id = $"{batch.Id ?? "nameless"} {batch.Mesh.Indices.Length} of {batch.Instances.Length}#{i}"; var model = batch.Instances[i].Model; if (!places.TryAdd(id, model.Translation)) twice.Add(id);
        // A corner of it as well, for what turns on the spot. A picture of two triangles always turns to the eye.
        if (batch.Mesh.Indices.Length <= 6) continue;
        string turned = id.Insert(id.LastIndexOf('#'), " turned"); if (!places.TryAdd(turned, Vector3.Transform(new Vector3(.6f, .5f, .7f), model))) twice.Add(turned);
    }
    // The joints of the player's own arms and legs, which bend while the arm itself stays where it is.
    foreach (var batch in scene.Batches) if (batch.Id is { } own && (own == "self" || own.StartsWith("arm-")) && batch.Mesh.Skin is { } skin) for (int j = 0; j < skin.Palette.Length; j++)
    {
        string id = $"joint of {own} {batch.Mesh.VertexCount}#{j}"; if (!places.TryAdd(id, Vector3.Transform(Vector3.Transform(new Vector3(0, 0, -.6f), skin.Palette[j]), batch.Instances[0].Model))) twice.Add(id);
    }
    foreach (string id in twice) places.Remove(id); return places;
}
