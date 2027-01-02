# Recipes for common needs

Some things that almost every game needs are not systems of the engine, because each game wants them a little different. They are a few lines of plain C# in the game. The [arena example](../examples/arena.cs) is a small game with all of these parts, and every piece of code below is taken from it. Run it with `mantis docs example-arena`.

| You need | Look at |
| --- | --- |
| Shots, bullets, projectiles | [Shoot a bullet](#shoot-a-bullet) |
| Health, damage, a health bar | [Health and damage](#health-and-damage), [Show a health bar and points](#show-a-health-bar-and-points) |
| Game over and another try | [Restart after death](#restart-after-death) |
| Tell the player what to do | [Say what to do now](#say-what-to-do-now) |
| A win screen | [Show that the player has won](#show-that-the-player-has-won) |
| Items, coins, an inventory | [Pick up items and keep an inventory](#pick-up-items-and-keep-an-inventory) |
| Doors that need a key | [A locked door and a key](#a-locked-door-and-a-key) |
| More and more enemies | [Spawn enemies in waves](#spawn-enemies-in-waves) |
| Timers and cooldowns | [Timers and cooldowns](#timers-and-cooldowns) |
| A best score that stays | [Keep a high score](#keep-a-high-score) |
| A title, a pause menu, settings | The template: `mantis new Game --template third-person` writes `Menu.cs` |
| Enemies that see and find a way | [Characters that think](ai.md), [Navigation](navigation.md) |

All of it runs in the tick, so the same inputs give the same game. Everything that makes a sound or an effect calls `Emit`, and everything that you want to check later is in `State`.

## Shoot a bullet

Keep the shots in a list. In each tick a ray covers the whole way that a shot flies, so a fast one cannot pass through a thin wall. `hit.Body` is the body that it struck. Leave the shooter out with `Except`.

```csharp
private record struct Shot(Vector3 Before, Vector3 At, Vector3 Way, int Left);
```

```csharp
private void MoveShots()
{
    for (int i = _shots.Count - 1; i >= 0; i--)
    {
        var shot = _shots[i];
        bool struck = _world.CastRay(shot.At, shot.At + shot.Way, out var hit, new() { Except = _hero.Body });
        if (struck && _monsters.Find(m => m.Body.Body == hit.Body) is { } monster) Hurt(monster);
        if (struck || shot.Left == 0) _shots.RemoveAt(i);
        else _shots[i] = shot with { Before = shot.At, At = shot.At + shot.Way, Left = shot.Left - 1 };
    }
}
```

For a hit without flight time, such as a rifle, cast one long ray at the moment of the shot. For a grenade or an arrow that bounces, use [`ProjectileStep.Sweep`](../src/Mantis.Core/ProjectileStep.cs), or a real body as in the [physics example](../examples/physics.cs). A character is only found by rays if it has a body.

```csharp
private CharacterCapsule Walker(Vector3 feet)
{
    int body = _world.Add(RigidMotion.Kinematic, [RigidShape.Capsule(Person.Height / 2 - Person.Radius, Person.Radius)], feet + new Vector3(0, Person.Height / 2, 0), layer: 1);
    return new(_world, feet, Person) { Body = body };
}
```

## Health and damage

Health is a number. The part that is easy to forget is a short time after each hit in which nothing hurts. Without it, a touch costs a point 60 times a second.

```csharp
// After a hit the hero is safe for a moment. Without that a touch would take all health within a few ticks.
if (far > 1.1f || _safe > 0) continue;
_safe = SafeTicks;
_health--;
Emit(new("hurt", "hero"));
if (_health == 0) { End(Phase.Dead, "died"); return; }
```

Show the hit: blink while `_safe` runs, play a sound, shake the camera. [Game feel](game-feel.md) has the parts.

## Restart after death

Put everything that a new try needs into one method, and call it from `OnReset` and after a death. Do not call `Reset`: it starts the recording and the tick count again. Forget no list, or something of the last try stays.

```csharp
protected override void OnReset()
{
    _best = (int?)Profile.Current?.Data["best"] ?? 0;
    Begin();
}

// One place that sets everything. The first try and every later one start here, so nothing is left over from the last.
private void Begin()
{
    _world = new();
    _random = new(Seed);
    foreach (var (center, size) in Walls) _world.Add(RigidMotion.Static, [RigidShape.Box(size / 2)], center);
    _door = _world.Add(RigidMotion.Static, [RigidShape.Box(DoorSize / 2)], DoorAt);
    _hero = Walker(Start);
    (_before, _facing) = (_hero.Feet, new(0, 0, -1));
    (_health, _safe, _wait, _score, _wave, _nextId) = (MaxHealth, 0, 0, 0, 0, 0);
    _monsters.Clear();
    _shots.Clear();
    _bag.Clear();
    _items.Clear();
    _items.Add(new("potion", new(-6, 0, 4)));
    Enter(Phase.Playing);
}
```

A phase says what the game does now. Wait a moment before a button counts, because the player still holds one from the fight.

```csharp
protected override void OnCommand(PlayerCommand input)
{
    _phaseTicks++;
    if (_phase == Phase.Playing) Play(input);
    // A short wait, so that a button that was still held in the fight does not skip the message.
    else if (_phase == Phase.Dead && _phaseTicks > 30 && (input.Pressed & (Jump | Fire)) != 0)
    {
        Begin();
        Emit(new("restarted", "hero"));
    }
}
```

For a checkpoint in the middle of a level, keep what `Begin` needs, such as the place and the bag, at that point and give it to `Begin`. To keep progress after the game closes, see [saves](saves.md).

## Show that the player has won

`IsComplete` ends the game: the desktop window closes, and the replay is over. So reaching the goal must not set it at once. Enter a phase for it, show the message, and let `IsComplete` come a little later.

```csharp
public override bool IsComplete => _phase == Phase.Won && _phaseTicks == 60;
```

For a screen that stays until the player chooses, let only the choice to quit complete the game, and say with `Succeeded` whether the player had won.

## Say what to do now

Return the goal of the moment from `CurrentGoal`, and draw the line and the marker from it. Then there is one place that knows it, and the picture and the rules cannot disagree. A place is only right if the picture shows it, and a button only if the player can read it. Count in the line, so that progress shows.

```csharp
public override PlayerGoal? CurrentGoal => _phase switch
{
    Phase.Won => null,
    Phase.Dead => new("Jump to try again", Press: Jump),
    _ when _door < 0 => new("Leave through the door", DoorAt with { Y = 0, Z = DoorAt.Z - 2 }, Reach: .5f),
    _ when _bag.ContainsKey("key") => new("Open the door", DoorAt with { Y = 0 }, Interact, 1.8f),
    _ when _items.Find(i => i.Kind == "key") is { } key => new("Take the key", key.At, Reach: .5f),
    _ when _monsters.MinBy(m => Vector3.DistanceSquared(m.Body.Feet, _hero.Feet)) is { } near =>
        new($"Shoot them, wave {_wave} of {LastWave}: {_monsters.Count} left", near.Body.Feet, Fire, 6),
    _ => null
};
```

`mantis playtest` sends [players who know nothing else](playtest.md#players-who-see-the-game-for-the-first-time) through the game and tells you where they get lost. The menu of the templates has `Goal` for the same purpose.

## Pick up items and keep an inventory

An inventory is a dictionary from a name to a count. Use a sorted one, so that it is always listed in the same order.

```csharp
private void PickUp()
{
    for (int i = _items.Count - 1; i >= 0; i--)
    {
        if (Vector3.DistanceSquared(_items[i].At, _hero.Feet) > 1) continue;
        string kind = _items[i].Kind;
        _bag[kind] = _bag.GetValueOrDefault(kind) + 1;
        _items.RemoveAt(i);
        Emit(new("picked-up", kind));
    }
}
```

```csharp
private bool Spend(string kind)
{
    if (_bag.GetValueOrDefault(kind) == 0) return false;
    if (--_bag[kind] == 0) _bag.Remove(kind);
    return true;
}
```

For a screen with a grid and dragging, build it with [the interface widgets](ui.md). `PlayerButtons.Inventory` is the button for it.

## A locked door and a key

The door is a static body. Opening removes it, and the way is free. Tell the player when the key is missing.

```csharp
private void Unlock()
{
    if (_door < 0 || Vector3.Distance(_hero.Feet, DoorAt with { Y = 0 }) > 2) return;
    if (!Spend("key")) { Emit(new("locked", "door")); return; }
    _world.Remove(_door);
    _door = -1;
    Emit(new("opened", "door"));
}
```

For a door that swings, see `AddHinge` in [physics](physics.md#joints).

## Spawn enemies in waves

The next wave comes when nobody of the last one is left. Take random places from a `SeededRandom` that is made in `Begin`, never from `Random`.

```csharp
private void NextWave()
{
    if (_monsters.Count > 0 || _wave == LastWave) return;
    _wave++;
    for (int i = 0; i < _wave + 1; i++)
    {
        // Along the far wall, one next to the other, so that they never start inside each other or the hero.
        var at = new Vector3(-6 + 3 * i + _random.Range(-.5f, .5f), 0, -6);
        _monsters.Add(new(_nextId++, Walker(at)));
    }
    Emit(new("wave", "game"));
}
```

These monsters walk straight at the hero, which is enough for an open floor. The [enemy example](../examples/enemy.cs) has one that sees, hears and finds its way around walls.

## Timers and cooldowns

A timer is a whole number of ticks, 60 for each second. Count it down in the tick, and check for zero. `_wait` keeps shots apart, and `_safe` is the time after a hit. To time a lap or a run, count up. Never use the clock.

```csharp
_wait = Math.Max(0, _wait - 1);
_safe = Math.Max(0, _safe - 1);
```

## Show a health bar and points

A `Hud` has its own units, here 640 by 360, and stretches with the window. `Meter` draws a bar.

```csharp
_hud.Begin(aspect);
_hud.Meter(new(16, 16, 120, 12), (float)_health / MaxHealth, back, new(.75f, .15f, .12f, 1));
_hud.Text(16, 36, string.Join("  ", _bag.Select(b => $"{b.Value} {b.Key}")), white, 2);
_hud.Text(_hud.Width - 16, 16, $"{_score}  best {_best}", white, 2, TextAlign.Right);
```

Call `_hud.AppendTo(scene)` at the end of `Draw`. For real fonts see [fonts](fonts.md).

## Keep a high score

The game implements `IProfileGame` and gives its profile a name that no other game has. The host opens it before the first `OnReset`. It is off in recorded runs, so a test never depends on an old score.

```csharp
public GameProfile Profile { get; } = new("example-arena", version: 1);
```

Read it in `OnReset` with `Profile.Current?.Data`, and write it at the end of a try.

```csharp
if (Profile.Enabled) Profile.SaveInBackground(new() { ["best"] = _best });
```

For a list that all players share, [let a server check each score](high-scores.md).

## Make the replay

A replay has to get to the end of the game, so it changes whenever the game does. Let the tool find the way instead of writing inputs by hand. See [play the game as an agent](agent-play.md).
