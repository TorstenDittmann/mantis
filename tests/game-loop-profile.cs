// Compile against the actual Starfall project in game-loop-smoke.py. Every profile lives in memory.
using System.Text.Json.Nodes;
using Mantis.Game;
using MantisProject;

const string Key = "mantis.profile.starfall";
var old = new SaveStore(1);
old.Save("starfall", new JsonObject { ["score"] = 420 });
string original = Convert.ToBase64String(old.Export("starfall")!.Current!);
var storage = new Dictionary<string, string> { [Key] = original };
int writes = 0;

GameSession Open(int seed = 0)
{
    var game = new ProjectGame();
    game.Profile.OpenBrowser(key => storage.GetValueOrDefault(key),
        (key, text) => { storage[key] = text; writes++; });
    return new GameSession(game, seed);
}

static void Require(bool condition, string what)
{
    if (!condition) throw new InvalidOperationException(what);
}

static JsonObject Flight(GameSession session)
{
    var state = session.Game.State;
    state.Remove("profile");
    return state;
}

var live = Open();
var profile = ((ProjectGame)live.Game).Profile;
Require(profile.Current!.StoredVersion == 1 && live.Game.State["profile"]!["best"]!.GetValue<int>() == 420,
    "Load must migrate the old score.");
Require(writes == 0, "Load must leave storage untouched.");

var reference = new GameSession(new ProjectGame());
for (int tick = 1; tick <= 500; tick++)
{
    reference.Step();
    live.Step(reference.LastInput);
}
live.Step(GameInput.South);
Require(profile.Current!.StoredVersion == 2 && storage[Key + ".bak"] == original, "Dock must persist v2 with a v1 backup.");
var docked = live.Game.State;
Require(docked["mission"]!["docked"]!.GetValue<bool>() && docked["profile"]!["saved"]!.GetValue<bool>(), "Dock failed.");
int saved = writes;

// Simulate closing the game and opening it with a different launch seed.
var resumed = Open(71);
Require(resumed.Game.Tick == 0 && resumed.Game.Events.IsEmpty && JsonNode.DeepEquals(docked, resumed.Game.State),
    "Cold restore must reproduce every flight field and suppress old events.");
for (int i = 0; i < 100; i++) resumed.Step(GameInput.None);
Require(JsonNode.DeepEquals(docked, resumed.Game.State), "A parked flight continued running.");
resumed.Step(GameInput.Use);
Require(writes == saved && JsonNode.DeepEquals(Flight(reference), Flight(resumed)), "Resume spent a cooldown or changed state.");
while (reference.Step())
{
    Require(resumed.Step(reference.LastInput) && JsonNode.DeepEquals(Flight(reference), Flight(resumed))
        && reference.Game.Events.SequenceEqual(resumed.Game.Events), $"Cold flight diverged at {reference.Game.Tick}.");
}
Require(reference.Game.Tick == 1290 && resumed.Game.Succeeded, "Resumed game failed to clear the Crown.");
var winner = Open();
var fresh = winner.Game.State;
var pilot = fresh["profile"]!;
Require(pilot["rank"]!.GetValue<string>() == "ace" && pilot["wins"]!.GetValue<int>() == 1
    && pilot["best"]!.GetValue<int>() == 11150 && !winner.Game.State["mission"]!["docked"]!.GetValue<bool>(),
    "Ace promotion or the score was lost on restart.");

// Lose a resumed flight and verify a saved promotion is permanent.
winner.Step(GameInput.North);
winner.Step(GameInput.South);
Require(!winner.Game.State["mission"]!["docked"]!.GetValue<bool>(), "Normal descent docked early.");
winner.Step(GameInput.South);
var lost = Open();
lost.Step(GameInput.Use);
while (lost.Game.Tick < 2000 && lost.Step(GameInput.None)) { }
Require(lost.Game.IsComplete && !lost.Game.Succeeded, "A defeated pilot was marked successful.");
var retry = Open();
Require(JsonNode.DeepEquals(retry.Game.State, fresh), "Defeat retained the dock or cleared the Ace record.");

retry.Step(GameInput.South);
retry.Step(GameInput.North);
Require(!Open().Game.State["mission"]!["docked"]!.GetValue<bool>(), "Abandon left a pending dock.");
saved = writes;
((ProjectGame)retry.Game).Profile.Close();
retry.Seek(0);
while (retry.Step()) { }
Require(retry.Game.Succeeded && writes == saved, "Replay touched a live profile after detaching.");
Console.WriteLine("Verified score migration, cold resume, promotion, defeat, new flight and detached replay.");
