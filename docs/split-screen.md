# Split screen

One to four people can play at the same screen. Each has their own controller or part of the keyboard, their own bindings, and a view with every effect and its own interface. They can join and leave during play. One recording holds all of it.

[![Four karts race through a vegetable garden, each seen in its own quarter of the screen](kerfuffle.jpg)](../samples/Kerfuffle)

[Kerfuffle](../samples/Kerfuffle) is a complete game for up to four players. Derive yours from `PartyGame` and add a pane for each player in `Draw`. A game for one player keeps [`CommandGame`](commands.md) or `Game` and needs no change.

## Write the rules

```csharp
public sealed class ProjectGame : PartyGame
{
    public override int MaxPlayers => 4;              // Seats, from 1 to 4.
    public override int StartingPlayers => 1;         // Seated when the game resets.
    public override bool CanJoin => !_racing;         // Whether a free controller may take an empty seat now.

    protected override void OnCommands(ReadOnlySpan<PlayerCommand> players)
    {
        for (int i = 0; i < players.Length; i++)
            if (Seats[i] == SeatState.Playing) _karts[i].Drive(players[i]);
            else if (Seats[i] == SeatState.Away) _karts[i].Coast();
    }

    protected override void OnSeat(int player, SeatState before, SeatState after)
    {
        if (before == SeatState.Empty) Place(player);
    }
    // Title, PartyReplay, OnReset, IsComplete, State and Draw as in any game.
}
```

`OnCommands` receives one [`PlayerCommand`](commands.md#define-a-command-game) for each seat, in seat order. An [online rule](online.md) receives the same span, so one method can serve friends on the sofa and friends elsewhere. Commands of empty seats and of players who are away are neutral.

| Seat | Meaning |
| --- | --- |
| `Empty` | Nobody plays here. |
| `Playing` | Someone plays here with a connected device. |
| `Away` | Someone plays here, but their controller is unplugged. Their commands are idle until they press a button on any free device. |

The game decides what an unplugged controller stops. Let one racer coast, or hold a turn-based game while anyone is away. Nothing else pauses by itself: other players keep their devices, held buttons and seats.

Call `RemovePlayer(i)` in a tick when someone chooses to leave. Their controller can join again afterwards. Seats are part of the simulation, so `Seats` changes only at the start of a tick or through this call. Keep player counts out of your own state.

`PlayerFor(event)` names the player whose controller a [rumble](playability.md) shakes. The default shakes all of them.

## Who gets which device

Both hosts follow the same rules, from [PartyControls](../src/Mantis.Game/PartyControls.cs).

- The first device that someone uses belongs to the first player.
- After that, a free controller joins with its Jump or Pause button. So does a free part of the keyboard, or a touch screen.
- Someone who lost their controller comes back with any button of a free device. Their old controller finds their old seat.
- Losing the window's focus releases every button. Everyone keeps their seat.
- Escape goes to the player at the keyboard.
- The mouse and typed text belong to the first player at the keyboard.

`BindingsFor(player)` sets the project's controls for each player. Two people can share a keyboard when their layouts have no key in common. `CommandBindings.LeftHand` has WASD and the keys around it. `CommandBindings.RightHand` has the arrow keys, Enter to jump and the keys left of it.

```csharp
public override CommandBindings BindingsFor(int player) =>
    player == 0 ? CommandBindings.LeftHand : CommandBindings.RightHand;
```

Players change their own [bindings](bindings.md) in the browser's **Controls** dialog, which has a tab for each player, or with `--player` on the desktop.

## Draw a view for each player

```csharp
// Once. A scene keeps the histories of its player's view, so give everyone their own.
private readonly Scene _frame = new();
private readonly (Scene Scene, Hud Hud)[] _views = [.. Enumerable.Range(0, 4).Select(_ => (new Scene(), new Hud(320, 180)))];

public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
{
    int[] seats = [.. Enumerable.Range(0, MaxPlayers).Where(i => Seats[i] != SeatState.Empty)];
    var areas = PaneArea.Split(Math.Max(1, seats.Length));
    _frame.Panes.Clear();
    for (int i = 0; i < seats.Length; i++)
        _frame.Panes.Add(new(View(seats[i], areas[i].Aspect(aspect)), areas[i]));
    return _frame;
}
```

A pane is a complete `Scene`: its own camera, lighting, sky, shadows, haze, ambient occlusion, reflections, HDR, bloom, temporal anti-aliasing, lens and interface. It looks exactly like the same scene drawn alone at that size. Fill each scene as you would for one player, with the aspect of its area. Add the same `Batch` and `Mesh` objects to all of them, so the world is uploaded once.

`PaneArea.Split(players, sideBySide)` gives the usual places. Two players share the screen one above the other, or next to each other. Any other rectangle works too, as fractions of the output from the top left. A later pane covers an earlier one, so a small pane can lie over a large one.

The frame's own scene fills what the panes leave free with its `ClearColor`, and its overlay batches draw over all panes. Use a `Hud` there for borders, a shared clock or a pause menu. With three players the last quarter is free for a map.

Panes are for players. Use a [camera view](camera-views.md) for a mirror or a monitor. It is cheaper, but has no interface, sky haze, ambient occlusion or reflections. A pane can contain camera views.

## Record and replay

A party game writes `mantis.game/3`. Its inputs hold a command for each player, and the seats at every tick where they change.

```json
[
  {"tick":1,"input":{"seats":["playing","playing"],"players":[{"moveY":1},{"moveY":1}]}},
  {"tick":2,"input":{"players":[{"moveY":1},{"moveX":-1,"pressed":["fire"]}]}},
  {"tick":90,"input":{"seats":["playing","away"]}}
]
```

Omitted players are neutral, and omitted seats stay as they are. Each frame of a trace also lists the seats of that tick. `run`, `step`, `inspect`, `compare`, `capture`, `review`, [checkpoints](checkpoints.md), [hot reload](hot-reload.md) and [crash reports](crash-reports.md) work as with other games. A game with [rewinds and instant replays](rewind.md) turns time for everyone. Read the players' buttons from `TimeControl.Party` in `Direct`. Whoever has a controller keeps their seat, also when play goes back to before they joined.

In code, `GameSession.StepParty` replaces one tick of a recording.

`pick` and object ID captures name the pane under the pixel, counted from 1 like the players. `draw` then counts in that pane. `audit` adds a report for each pane. `check` describes the first one.

## What it costs

Four views draw the world four times. Plan for that before you add players.

- Shared: meshes, instances, textures, compiled programs and the device. Someone who joins builds no shaders, and a mesh that several panes draw is uploaded once.
- For each pane: color, depth and history targets at its own size, shadow maps, light clusters, animated skins and the interface's glyphs. Four quarters have as many pixels as one view, but four times the shadow maps. Lower `SunShadows.Resolution` for small panes.
- Streamed meshes and textures divide their memory and upload budgets between the panes.
- Dynamic resolution uses one scale for all panes.

The [profile](render-profiling.md) has an entry for each pane under `panes`. Its totals include them.

Motion vector captures show one view, so they reject panes. A frame accepts up to 4 panes, and a pane cannot have panes of its own.

## Verify a change

`PartyTests` covers seats, devices, recordings and pane areas. `dotnet run tests/panes-smoke.cs` compares every pane with the same view drawn alone while players join and leave, on the desktop and in Chromium. `dotnet run tests/party-smoke.cs` joins with a keyboard and virtual controllers, unplugs one, and replays the live run. `dotnet run tests/kerfuffle-smoke.cs` runs a race of four players, and with `-- --web` compares every tick of it in the browser.
