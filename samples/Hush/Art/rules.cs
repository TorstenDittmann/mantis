#!/usr/bin/env dotnet
// Set up one situation after the other and check what the rules promise: climbing, light, sound, fear, taking and the heart.
// Usage: dotnet run -c Release samples/Hush/Art/rules.cs [PART OF A NAME]
#:project ../Game.csproj
#:property PublishAot=false
#:property AssemblyName=pilot
using System.Diagnostics;
using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using MantisProject;

int failed = 0;
string only = args.Length > 0 ? args[0] : "";
void Check(string rule, bool holds, object? found = null)
{
    if (!holds) failed++;
    Console.WriteLine($"{(holds ? "ok  " : "FAIL")} {rule}{(found == null ? "" : $" ({found})")}");
}
void Part(string name, Action run) { if (only != "" && !name.Contains(only, StringComparison.OrdinalIgnoreCase)) return; var clock = Stopwatch.StartNew(); Console.WriteLine($"---- {name}"); run(); Console.WriteLine($"     {clock.Elapsed.TotalSeconds:F1} s"); }
ProjectGame Start(bool alone = true)
{
    var game = new ProjectGame();
    game.Reset();
    Press(game, PlayerButtons.Fire);
    if (alone) foreach (var man in game.Men) man.Arrive(new(0, 0, 40), 1 << 28);
    return game;
}
void Press(ProjectGame game, PlayerButtons pressed, double yaw = 0, double pitch = 0, double forward = 0, PlayerButtons held = 0) =>
    game.StepCommand(new(0, forward, yaw, pitch, 0, held | pressed, pressed, pressed, AbsoluteLook: true));
void Wait(ProjectGame game, int ticks, Func<bool>? until = null, double forward = 0, PlayerButtons held = 0)
{
    for (int i = 0; i < ticks && until?.Invoke() != true; i++) Press(game, 0, game.Yaw, game.Pitch, forward, held);
}
void Look(ProjectGame game, Vector3 at, PlayerButtons press = 0)
{
    // The camera moves with the eyes, so it takes a few ticks to look at something exactly.
    for (int i = 0; i < 24; i++)
    {
        var way = at - game.Camera.Eye;
        Press(game, i == 23 ? press : 0, Math.Atan2(way.X, -way.Z), Math.Atan2(way.Y, Math.Sqrt(way.X * way.X + way.Z * way.Z)));
    }
}
Man Named(ProjectGame game, string name) => game.Men.First(m => m.Who.Name == name);
Man Place(ProjectGame game, string name, Vector3 at, Vector3 ahead) { var man = Named(game, name); man.Arrive(at, 1 << 28); (man.Ahead, man.Look) = (ahead, ahead); return man; }
void Dark(ProjectGame game) { foreach (var lamp in game.Lamps) (lamp.Lit, lamp.Glow) = (false, 0); }

Part("camera turns", () =>
{
    var game = Start();
    game.Put(new(-3, 0, 5.2f), Vector3.UnitY, 0);
    Press(game, 0, Math.PI);
    var half = game.Shot(.5f);
    Check("halfway through a reversal the view is sideways", MathF.Abs(half.Target.X - half.Eye.X) > .99f);
    foreach (float t in new[] { .25f, .5f, .75f, 1f })
        Check($"the view clears the body at {t:F2}", Vector3.Distance(game.Shot(t).Eye, game.You.At) > .85f);
    foreach (float aspect in new[] { 1f, 4f / 3, 16f / 9 })
    {
        var matrix = half.ViewProjection(aspect);
        Check($"valid projection at aspect {aspect:F2}", float.IsFinite(matrix.GetDeterminant()) && Matrix4x4.Invert(matrix, out _));
    }
    Press(game, 0, Math.PI - .1);
    Press(game, 0, -Math.PI + .1);
    half = game.Shot(.5f);
    Check("crossing the heading seam takes the short arc", half.Target.Z - half.Eye.Z > .99f);
});

Part("climb a wall", () =>
{
    var game = Start();
    game.Put(new(-3, 0, 5.2f), Vector3.UnitY, -Math.PI / 2 + 1.2);
    var seen = new List<string>();
    int flies = 0;
    float quick = 0;
    for (int i = 0; i < 900; i++)
    {
        var up = game.You.Up;
        Wait(game, 1, forward: 1);
        quick = MathF.Max(quick, Vector3.Distance(up, game.You.Up));
        if (game.You.Flies) flies++;
        if (seen.Count == 0 || seen[^1] != game.Under) seen.Add(game.Under);
        if (only != "" && i % 30 == 0) Console.WriteLine($"     {i} {game.You.At:F2} up {game.You.Up:F2} ahead {game.You.Ahead:F2} yaw {game.Yaw:F2} speed {game.You.Speed:F1} {game.Under}{(game.You.Flies ? " flies" : "")}");
    }
    Check("Forward leads from the floor over the wall to the ceiling", seen.Contains("wall") && seen.Contains("ceiling"), string.Join(" ", seen));
    Check("It keeps its hold", flies == 0, flies);
    Check("The body turns smoothly around a corner", quick < .3f, quick);
});

Part("crawl everywhere", () =>
{
    var shell = new Shell();
    int stuck = 0, inside = 0, flies = 0, all = 0;
    var dice = new Random(5);
    var game = Start();
    for (int run = 0; run < 24; run++)
    {
        var room = House.Rooms[dice.Next(9)];
        var at = Vector3.Lerp(room.Min, room.Max, .5f) + new Vector3(dice.NextSingle() - .5f, 0, dice.NextSingle() - .5f);
        shell.Near(at, out var n);
        game.Put(at with { Y = room.Min.Y }, Vector3.UnitY, dice.NextDouble() * 6.28);
        for (int leg = 0; leg < 6; leg++)
        {
            double yaw = dice.NextDouble() * Math.Tau;
            var from = game.You.At;
            float moved = 0;
            for (int i = 0; i < 120; i++)
            {
                var was = game.You.At;
                Press(game, 0, yaw, -.2, 1);
                moved += Vector3.Distance(was, game.You.At);
                if (game.You.Flies) flies++;
                if (shell.Near(game.You.At, out _) < .1f && game.Doors.All(d => Vector3.Distance(d.Middle, game.You.At) > 2)) inside++;
                all++;
            }
            if (moved < 2) { stuck++; if (only != "") Console.WriteLine($"     stuck at {game.You.At:F2} up {game.You.Up:F2} yaw {yaw:F2} from {from:F2} moved {moved:F1}"); }
        }
    }
    Check("It never stops at a corner", stuck <= 3, $"{stuck} of 144 ways");
    Check("It never enters a wall", inside == 0, inside);
    Check("It rarely loses its hold", flies < all / 100, $"{flies} of {all}");
});

Part("leap", () =>
{
    var game = Start();
    game.Put(new(0, 0, 4.5f), Vector3.UnitY, 0);
    Look(game, new(-1.5f, House.Roof, 1), PlayerButtons.Jump);
    int t = 0;
    while (t < 200 && (game.You.Flies || t < 3)) { Wait(game, 1); t++; }
    Check("A leap reaches the ceiling of the hall", game.You.Up.Y < -.8f, $"{t} ticks, {game.You.At:F1}");
});

Part("light", () =>
{
    float Noticed(bool lit)
    {
        var game = Start();
        Dark(game);
        if (lit) foreach (var lamp in game.Lamps) lamp.Lit = true;
        game.Put(new(-9.5f, House.Ceiling, -1.2f), -Vector3.UnitY, 0);
        Wait(game, 40);
        var man = Place(game, "tom", new(-9.5f, 0, -5.6f), Vector3.UnitZ);
        man.Lit = false;
        float most = 0;
        for (int i = 0; i < 180; i++) { (man.Ahead, man.Look) = (Vector3.UnitZ, Vector3.UnitZ); Wait(game, 1); most = MathF.Max(most, man.Knows ? 1 : man.Sight); if (only != "" && i % 60 == 0) Console.WriteLine($"     exposure {game.Exposure:F2} at {game.You.At:F1} light {game.LightAt(game.You.At):F2} sees {game.Sees(man.Head, game.You.At)} {man.Mode} {man.Feet:F1} look {man.Look:F1}"); }
        return most;
    }
    float light = Noticed(true), dark = Noticed(false);
    Check("He notices what is in the light", light >= .5f, light);
    Check("He misses what is in the dark", dark < light / 3, dark);
    var game = Start();
    Dark(game);
    game.Put(new(0, 0, 1.5f), Vector3.UnitY, Math.PI);
    var man = Place(game, "wick", new(0, 0, 5), -Vector3.UnitZ);
    for (int i = 0; i < 90; i++) { (man.Ahead, man.Look) = (-Vector3.UnitZ, -Vector3.UnitZ); Wait(game, 1); }
    Check("A lantern burns", game.Health < .9f, game.Health);
    float hurt = game.Health;
    man.Arrive(new(0, 0, 40), 1 << 28);
    Wait(game, 500);
    Check("Darkness heals", game.Health > hurt + .1f, game.Health);
});

Part("take from above", () =>
{
    var game = Start();
    Dark(game);
    var man = Place(game, "wick", new(-9.5f, 0, -5), Vector3.UnitZ);
    var other = Place(game, "tom", new(-9.5f, 0, 5), Vector3.UnitZ);
    game.Put(new(-9.5f, House.Ceiling, -5.4f), -Vector3.UnitY, Math.PI, -.9);
    Look(game, man.Chest);
    Check("It finds the man below", game.Prey == man, game.Prey?.Who.Name);
    Press(game, PlayerButtons.Fire, game.Yaw, game.Pitch);
    Wait(game, 95);
    Check("He is gone", man.Mode == Mode.Dead, man.Mode);
    Check("It holds him, back on the ceiling", game.Carried == man && game.You.Up.Y < -.8f, game.You.At);
    Check("Next door nobody heard", other.Mode is Mode.Work or Mode.Listen && other.Fear < .4f, $"{other.Mode} {other.Fear:F2}");
    Press(game, PlayerButtons.Interact, game.Yaw, game.Pitch);
    Check("A body hangs where it was let go", man.Hung != null);
    var finder = Place(game, "finch", new(-9.5f, 0, -2), -Vector3.UnitZ);
    for (int i = 0; i < 240 && finder.Fear < .5f; i++) { if (finder.Mode == Mode.Work) (finder.Ahead, finder.Look) = (-Vector3.UnitZ, Vector3.Normalize(new(0, .35f, -1))); Wait(game, 1); }
    Check("Who finds it is afraid", finder.Fear >= .5f || finder.Mode is Mode.Flee or Mode.Cower, $"{finder.Fear:F2} {finder.Mode}");
});

Part("pounce", () =>
{
    (Mode, float) Jump(Vector3 ahead, bool lit)
    {
        var game = Start();
        Dark(game);
        game.Put(new(0, 0, 0), Vector3.UnitY, Math.PI);
        var man = Place(game, "wick", new(0, 0, 3.6f), ahead);
        man.Lit = lit;
        Look(game, man.Chest);
        if (ahead.Z < 0) man.Spot();
        (man.Ahead, man.Look) = (ahead, Vector3.Normalize(game.You.At - man.Head) * (ahead.Z < 0 ? 1 : -1));
        Press(game, PlayerButtons.Fire, game.Yaw, game.Pitch);
        if (only != "") Console.WriteLine($"     {game.Deed} {man.Mode} knows {man.Knows}");
        for (int i = 0; i < 100; i++) { Wait(game, 1); if (only != "" && i < 24 && i % 3 == 0) Console.WriteLine($"     {i} {game.Deed} {man.Mode} knows {man.Knows} exp {game.Exposure:F2} ready {man.Ready} at {game.You.At:F1} head {man.Head:F1} look {man.Look:F1} fear {man.Fear:F2}"); }
        return (man.Mode, game.Health);
    }
    Check("From behind he has no chance", Jump(Vector3.UnitZ, true).Item1 == Mode.Dead);
    var front = Jump(-Vector3.UnitZ, true);
    Check("From the front his light throws it off", front.Item1 != Mode.Dead && front.Item2 < .85f, front);
    Check("Without his light he cannot", Jump(-Vector3.UnitZ, false).Item1 == Mode.Dead);
});

Part("throw", () =>
{
    var game = Start();
    var man = Place(game, "wick", new(2.5f, 0, 3.4f), new(1, 0, 0));
    if (only != "") foreach (var it in game.Items) Console.WriteLine($"     {it.Name} {it.Now.At:F2}");
    int vase = Array.FindIndex(game.Items, i => i.Plan.Model == "vase" && Vector3.Distance(i.Now.At, new(-4.75f, .9f, 5.3f)) < 1);
    game.Put(new(-3.9f, 0, 5.3f), Vector3.UnitY, -Math.PI / 2);
    Look(game, game.Items[vase].Now.At + new Vector3(0, .2f, 0));
    Check("It finds the vase", game.Aimed.Kind == Grip.Item, game.Aimed);
    Press(game, PlayerButtons.Interact, game.Yaw, game.Pitch);
    Wait(game, 20);
    Look(game, man.Chest);
    Press(game, PlayerButtons.Fire, game.Yaw, game.Pitch);
    Wait(game, 60, () => !man.Lit);
    Check("A vase puts out a lantern and stuns", !man.Lit && man.Mode == Mode.Stagger, $"{man.Mode} lit {man.Lit}");
});

Part("chandelier", () =>
{
    var game = Start();
    var man = Place(game, "barlow", new(0, 0, House.Chandelier.Z + .3f), Vector3.UnitZ);
    game.Put(House.Cleat with { Y = House.Upper, X = House.Cleat.X - .7f }, Vector3.UnitY, Math.PI / 2);
    Look(game, House.Cleat);
    Check("It finds the rope", game.Aimed.Kind == Grip.Rope, game.Aimed);
    Press(game, PlayerButtons.Interact, game.Yaw, game.Pitch);
    Wait(game, 120);
    Check("The chandelier takes who stands below", man.Mode == Mode.Dead && game.Chandelier.Down, man.Mode);
});

Part("fear", () =>
{
    var game = Start();
    var man = Place(game, "wick", new(-7, 0, -3), Vector3.UnitZ);
    man.Scare(5, game.You.At);
    Check("A broken man runs", man.Mode == Mode.Flee, man.Mode);
    game.Push(game.Front, true, .05f);
    Wait(game, 1500, () => man.Mode == Mode.Gone);
    Check("He finds the front door", man.Mode == Mode.Gone && game.Escaped == 1, $"{man.Mode} {man.Feet:F1}");
});

Part("voice", () =>
{
    var game = Start();
    Dark(game);
    var dead = Place(game, "wick", new(-9, 0, 5), Vector3.UnitZ);
    dead.Die();
    game.Stolen = dead;
    var man = Place(game, "tom", new(-6.5f, 0, -3), -Vector3.UnitZ);
    game.Put(new(-10.5f, House.Ceiling, -5.4f), -Vector3.UnitY, 0);
    Press(game, PlayerButtons.Reload, 0, 0);
    Check("A friend comes to the voice", man.Mode == Mode.Check, man.Mode);
    Wait(game, 700, () => Vector2.Distance(new(man.Feet.X, man.Feet.Z), new(game.You.At.X, game.You.At.Z)) < 1.6f);
    Check("He stands below", Vector2.Distance(new(man.Feet.X, man.Feet.Z), new(game.You.At.X, game.You.At.Z)) < 1.9f, man.Feet);
});

Part("heart", () =>
{
    var game = Start();
    var man = Place(game, "harrow", new(9, House.Upper, -2.4f), Vector3.UnitZ);
    game.Put(new(0, House.Roof, 0), -Vector3.UnitY, 0);
    man.Arrive(new(9, House.Upper, -3), 0);
    man.Plan([new("heart", new(9, House.Upper, -2.6f), Heart.Box)]);
    Wait(game, 600, () => game.Heart.Carrier != null);
    Check("The Canon takes the heart", game.Heart.Carrier == man);
    Wait(game, 60 * 70, () => game.Phase == Phase.Dead);
    Check("It burns, and that is the end", game.Phase == Phase.Dead && game.HeartBurned, $"{game.Phase} {game.Heart.Burned:F2} {man.Feet:F1} {man.Mode}");
});

Console.WriteLine(failed == 0 ? "All rules hold." : $"{failed} rules fail.");
return failed == 0 ? 0 : 1;
