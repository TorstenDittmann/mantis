#!/usr/bin/env dotnet
// Follow the orcas of a beat without a picture: where each one swims, how fast, how deep below the waves, and what no real one could do.
// Usage: dotnet run -c Release --file samples/Madness/Art/orcas.cs -- south:hunt [--ticks N] [--every TICKS]
#:property PublishAot=false
#:property AssemblyName=play
#:project ../Game.csproj
using System.Numerics;
using Mantis.Game;
using MantisProject;

var stages = new List<string>(); int ticks = 5400, every = 60; for (int i = 0; i < args.Length; i++) if (args[i] == "--ticks") ticks = int.Parse(args[++i]); else if (args[i] == "--every") every = int.Parse(args[++i]); else stages.Add(args[i]);
if (stages.Count == 0) stages.AddRange(["south:floes", "south:hunt", "south:beach"]); bool failed = false;
foreach (string stage in stages)
{
    var world = new World(); var journey = new Journey(world); journey.Reset(stage); var last = new Dictionary<string, (Vector3 At, Vector3 Move, float Yaw, float Pitch, int Blows)>(); var wrong = new Dictionary<string, (int Times, float Most, int Tick)>(); Console.WriteLine(stage);
    void Wrong(string what, float how) { var was = wrong.GetValueOrDefault(what); wrong[what] = (was.Times + 1, MathF.Max(was.Most, how), how > was.Most ? world.Tick : was.Tick); }
    for (int tick = 0; tick < ticks && journey.Phase == Phase.Play && world.Beat.Name == stage.Split(':')[^1]; tick++)
    {
        journey.Tick(journey.Guide()); var sea = world.Level.Places.OfType<Sea>().First();
        foreach (var o in world.Beings.OfType<Orca>())
        {
            var ahead = Exact.Direction(o.Yaw, o.Pitch); float deep = o.Swell - o.Feet.Y;
            if (last.TryGetValue(o.Id, out var was) && Vector3.Distance(was.At, o.Feet) < 3)
            {
                var move = (o.Feet - was.At) * 60; float turn = MathF.Abs(MathF.IEEERemainder(o.Yaw - was.Yaw, MathF.Tau)) * 60, speed = move.Length(); if (was.Move != default && (move - was.Move).Length() * 60 is > 22 and var jerk) Wrong($"{o.Id} is jerked while it does {o.Now}", jerk);
                if (turn > .5f && speed < turn * 2) Wrong($"{o.Id} turns on the spot in {o.Now}", turn); if (speed > 1.5f && Vector3.Dot(move, ahead) < speed * .6f) Wrong($"{o.Id} slides in {o.Now}", speed);
                if (tick % every == 0) Console.WriteLine($"  {tick,5} {o.Id} {o.Now,-7}{(o.Biting || o.Looking ? "*" : " ")} at {o.Feet.X,6:0.0} {o.Feet.Z,6:0.0}  to the hero {Vector3.Distance(o.Feet, world.Hero.Eye),5:0.0}  {speed,4:0.0} m/s  back {.95f - deep,5:0.0}  pitch {o.Pitch,5:0.00}  roll {o.Roll,5:0.00}  bend {o.Bend,5:0.00}  bow {o.Bow:0.0}{(o.Blows != was.Blows ? "  blew" : "")}");
                last[o.Id] = (o.Feet, move, o.Yaw, o.Pitch, tick % every == 0 ? o.Blows : was.Blows);
            }
            else last[o.Id] = (o.Feet, default, o.Yaw, o.Pitch, o.Blows);
            for (float f = -3; f <= 3; f += 1.5f) { var p = o.Feet + ahead * f; float back = p.Y + .8f; if (sea.Under(p) is { } floe && back > floe.At.Y - floe.Thick / 2 && p.Y - .8f < floe.At.Y) Wrong($"{o.Id} is inside a floe in {o.Now}", back - floe.At.Y + floe.Thick / 2); if (South.Height(p.X, p.Z) > p.Y - .4f) Wrong($"{o.Id} lies on the ground in {o.Now}", South.Height(p.X, p.Z) - p.Y + .4f); if (Berg.Stands(p.X - 1, p.Z)) Wrong($"{o.Id} is inside the berg in {o.Now}", -28 - p.X); foreach (var boat in sea.Boats) { var q = boat.In(p); if (MathF.Abs(q.X) < .8f && MathF.Abs(q.Z) < 4 && back > boat.At.Y - .4f && p.Y < boat.At.Y + .5f) Wrong($"{o.Id} is inside a boat in {o.Now}", back - boat.At.Y); } }
            foreach (var other in world.Beings.OfType<Orca>()) if (string.CompareOrdinal(o.Id, other.Id) < 0 && Vector3.Distance(o.Feet, other.Feet) < 1.8f) Wrong($"{o.Id} and {other.Id} are one", 1.8f - Vector3.Distance(o.Feet, other.Feet));
        }
    }
    foreach (var (what, (times, most, at)) in wrong.OrderByDescending(w => w.Value.Times)) { failed = true; Console.WriteLine($"  ! {what}: {times} ticks, {most:0.00} at most, tick {at}"); }
}
return failed ? 1 : 0;
