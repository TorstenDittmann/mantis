#!/usr/bin/env dotnet
// Set up one situation after the other and check what the rules promise: light, sound, doors, wardrobes, throws and the chandelier.
// Usage: dotnet run -c Release samples/Hush/Art/rules.cs
#:project ../Game.csproj
#:property PublishAot=false
#:property AssemblyName=pilot
using System.Numerics;
using Mantis.Game;
using MantisProject;

int failed = 0;
void Check(string rule, bool holds, object? found = null)
{
    if (!holds) failed++;
    Console.WriteLine($"{(holds ? "ok  " : "FAIL")} {rule}{(found == null ? "" : $" ({found})")}");
}
ProjectGame Start()
{
    var game = new ProjectGame();
    game.Reset();
    Press(game, PlayerButtons.Fire);
    game.Hunter.Put(new(11, 0, 5.5f), Vector3.UnitZ);
    return game;
}
void Press(ProjectGame game, PlayerButtons pressed, double yaw = 0, double pitch = 0, double forward = 0, PlayerButtons held = 0) =>
    game.StepCommand(new(0, forward, yaw, pitch, 0, held | pressed, pressed, pressed, AbsoluteLook: true));
void Wait(ProjectGame game, int ticks, Func<bool>? until = null, double forward = 0, PlayerButtons held = 0)
{
    for (int i = 0; i < ticks && until?.Invoke() != true; i++) Press(game, 0, game.Yaw, game.Pitch, forward, held);
}
void Look(ProjectGame game, Vector3 at)
{
    var way = at - game.Eye;
    Press(game, 0, Math.Atan2(way.X, -way.Z), Math.Atan2(way.Y, Math.Sqrt(way.X * way.X + way.Z * way.Z)));
}
Door Named(ProjectGame game, string name) => game.Doors.First(d => d.Name == name);

// Light gives away, and dark hides: the same place across the library, with its lamps lit and out.
float Noticed(bool lit)
{
    var game = Start();
    foreach (var lamp in game.Lamps) if (!lit) lamp.Lit = false;
    var library = game.Lamps.First(l => l.Plan.Name == "library").Plan.At;
    game.Put(new(-9.5f, 0, -1.6f), 0);
    Wait(game, 60);
    game.Hunter.Put(new(-9.5f, 0, -5.4f), Vector3.UnitZ);
    float most = 0;
    for (int i = 0; i < 60; i++) { Wait(game, 1); most = MathF.Max(most, game.Hunter.Doubt); }
    return most;
}
float light = Noticed(true), dark = Noticed(false);
Check("It notices who stands in the light", light >= .4f, light);
Check("It misses who stands in the dark", dark < light / 3, dark);

// Steps carry by how fast they are.
float Loudest(PlayerButtons press, PlayerButtons held)
{
    var game = Start();
    game.Put(new(2.6f, 0, 5.4f), 0);
    if (press != 0) Press(game, press);
    float most = 0;
    for (int i = 0; i < 70; i++) { Press(game, 0, 0, 0, 1, held); most = MathF.Max(most, game.Noise); }
    return most;
}
float creep = Loudest(PlayerButtons.Crouch, 0), walk = Loudest(0, 0), run = Loudest(0, PlayerButtons.Sprint);
Check("Running is louder than walking, and creeping is next to silent", creep < 1 && walk > 2 * creep && run > 2 * walk, $"{creep:F1}, {walk:F1}, {run:F1} m");

{
    // Something thrown across the hall calls it to where it lands.
    var game = Start();
    foreach (var lamp in game.Lamps) lamp.Lit = false;
    game.Put(new(-2.8f, 0, 5.6f), 0);
    game.Held = game.Items.First(i => i.Title == "vase");
    Wait(game, 20);
    game.Hunter.Put(new(3.9f, 0, -5), -Vector3.UnitZ);
    Press(game, PlayerButtons.Fire, 1.2, .2);
    Wait(game, 200, () => game.Hunter.Mood == Mood.Seek);
    var broken = game.Items.FirstOrDefault(i => i.Broken);
    Check("A vase breaks where it lands", broken != null);
    Check("The noise calls it", game.Hunter.Mood == Mood.Seek, game.Hunter.Mood);
    float closest = 99;
    for (int i = 0; i < 400 && broken != null; i++) { Wait(game, 1); closest = MathF.Min(closest, Vector3.Distance(game.Hunter.Feet, broken.Now.At)); if (game.Phase != Phase.Play) break; }
    Check("It looks where the vase broke, not where it came from", closest < 2.5f, closest);
}
{
    // A bolted door takes three blows.
    var game = Start();
    var door = Named(game, "dining");
    game.Put(new(-6.2f, 0, 3.6f), Math.PI / 2);
    Look(game, door.Middle);
    Check("The player reaches the door", game.Aimed.Kind == Grip.Door, game.Aimed);
    Press(game, PlayerButtons.Reload, game.Yaw, game.Pitch);
    Check("R bolts it", door.Bolted);
    game.Hunter.Put(new(-2.4f, 0, 3.6f), -Vector3.UnitX);
    game.Hunter.Hear(game.Feet, 40, true);
    int at = game.Tick;
    Wait(game, 60 * 12, () => door.Broken);
    Check("It breaks a bolted door, but not at once", door.Broken && game.Tick - at > 150, $"{(game.Tick - at) / 60f:F1} s");
}
{
    // It does not search a wardrobe that nobody was seen to enter.
    var game = Start();
    int which = 0;
    var closet = Furnishing.Closets[which];
    game.Put(closet.Inside + closet.Out * 1.25f, 0);
    foreach (var door in game.Doors) if (!door.Front) { door.Need = -1; }
    Look(game, closet.Box.Center);
    Press(game, PlayerButtons.Interact, game.Yaw, game.Pitch);
    Check("F opens the wardrobe", game.Closet == which, game.Aimed);
    game.Hunter.Put(closet.Inside + closet.Out * 2.5f, -closet.Out);
    Wait(game, 60 * 10);
    Check("It stands in front of the wardrobe and finds nobody", game.Phase == Phase.Play && !game.Hunter.Knows && game.Hunter.Doubt < .3f, game.Hunter.Doubt);
}
{
    // The first grip only wounds, the second kills, and something in the hand counts for one.
    var game = Start();
    game.Put(new(0, 0, 4), 0);
    game.Held = game.Items.First(i => i.Title == "vase");
    Wait(game, 10);
    var outcomes = new List<string>();
    for (int i = 0; i < 3; i++)
    {
        game.Hunter.Put(game.Feet + new Vector3(0, 0, -1.3f), Vector3.UnitZ, Mood.Seize);
        Wait(game, 40, () => game.Hunter.Mood is Mood.Reel or Mood.Kill);
        outcomes.Add(game.Phase == Phase.Caught ? "caught" : game.Held == null && game.Wounds == 0 ? "struck" : "torn loose");
        Wait(game, 30);
    }
    Check("The vase, then a sleeve, then the end", outcomes is ["struck", "torn loose", "caught"], string.Join(", ", outcomes));
    Wait(game, 400, () => game.Phase == Phase.Dead);
    Wait(game, 70);
    Press(game, PlayerButtons.Fire);
    Check("After that the player stands on the doormat again", game.Phase == Phase.Play && Vector3.Distance(game.Feet, ProjectGame.Start) < .1f);
}
{
    // The chandelier pins whatever stands under it.
    var game = Start();
    game.Put(new(-4.2f, House.Upper, 3.3f), Math.PI / 2);
    Look(game, House.Cleat);
    Check("The player reaches the rope", game.Aimed.Kind == Grip.Rope, game.Aimed);
    game.Hunter.Put(House.Chandelier with { Y = 0 }, -Vector3.UnitZ);
    Press(game, PlayerButtons.Interact, game.Yaw, game.Pitch);
    Wait(game, 120, () => game.Hunter.Mood == Mood.Pinned);
    Check("The chandelier pins it", game.Hunter.Mood == Mood.Pinned, game.Hunter.Mood);
    Wait(game, 60 * 20);
    Check("It stays there for more than twenty seconds", game.Hunter.Mood == Mood.Pinned, game.Hunter.Mood);
}
{
    // A chase from across the hall can be won on foot for a few seconds.
    var game = Start();
    game.Put(new(-3.6f, 0, 3.6f), 0);
    game.Hunter.Put(new(-3.6f, 0, 5.9f), -Vector3.UnitZ);
    Wait(game, 1);
    game.Hunter.Put(new(-3.6f, 0, 6.2f), -Vector3.UnitZ, Mood.Chase);
    int at = game.Tick;
    Wait(game, 110, () => game.Hunter.Mood == Mood.Seize, 1, PlayerButtons.Sprint);
    Check("It does not catch a runner at once", game.Tick - at > 60 && game.Phase == Phase.Play, $"{(game.Tick - at) / 60f:F1} s");
}
Console.WriteLine(failed == 0 ? "All rules hold." : $"{failed} rules broken.");
return failed;
