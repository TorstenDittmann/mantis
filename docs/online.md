# Online play

Several people can play one game from their browsers and from the desktop. One program, the authority, runs the game and decides what happened. Every player predicts the next moments locally, so their own input shows at once, and corrects the picture when the authority answers. Games without this need no server and open no connection.

[Boules](../samples/Boules) is a complete example with its own server.

## Make a game that plays online

Reference `Mantis.Transport` next to `Mantis.Game` in `Game.csproj` and derive `ProjectGame` from [`OnlineGame<T>`](../src/Mantis.Transport/OnlineGame.cs), where `T` is an immutable value with everything the rules need.

```xml
<ProjectReference Include="$(MantisRoot)/src/Mantis.Transport/Mantis.Transport.csproj" />
```

```csharp
public sealed class ProjectGame : OnlineGame<Round>
{
    public override int Slots => 4;
    public override TransportPolicy Policy => Rules.Terms;   // The build ID and limits, shared with the server.
    public override IStateCodec<Round> Codec { get; } = new RoundCodec();
    public override Round Start(int seed) => Rules.Start(seed, players: 4);
    public override Round Rule(Round state, int tick, ReadOnlySpan<PlayerCommand> inputs) => Rules.Step(state, tick, inputs);
    public override bool Finished(in Round state) => state.Ended != 0;
}
```

| Member | Purpose |
| --- | --- |
| `World` | The predicted state. Draw this |
| `Confirmed` | What the authority sent last. Judge wins and losses by it |
| `OnConfirmed(before, after)` | Emit events and sounds here, so that a prediction that turns out wrong makes no noise |
| `Slot`, `Online`, `Room` | Which player this is, and how the connection is doing |
| `View` | What each player may know. See [below](#hide-what-a-player-may-not-know) |
| `Companion(state, tick, slot)` | Input for the other slots while the game is played alone |
| `Guess(state, tick, slot)` | What another player probably does next. Repeating what they hold down looks better than neutral input |

The rules must give the same result on every machine. Use `+`, `-`, `*`, `/` and square roots, and avoid `MathF.Sin` and similar functions, whose last bits differ between platforms. `float.Lerp`, `Vector3.Lerp` and `Vector3.Transform` with a matrix also round differently in WebAssembly than on many desktop processors, so use [`PortableMath`](projects.md#keep-ticks-the-same-on-every-machine) for them. `Vector3.Dot`, `Cross`, `Length` and `Normalize` give the same bits. Return a finished state unchanged. Change the build ID in the policy with every change to the rules or the codec, and older clients are turned away with a message.

Alone, the same class is an ordinary game with replays, captures and reviews. An online session depends on when messages arrive, so it cannot be replayed from the player's side. Record the inputs on the authority instead, as Boules does.

## Hide what a player may not know

Without a view every player receives the whole state. A changed client can then show enemies behind walls or the cards in other hands, whatever the game draws. A view removes what a player may not know before the state leaves the authority.

```csharp
// In Rules, shared with the server.
public static Round View(in Round state, int tick, int slot)
{
    if (state.Ended != 0) return state;        // Show everything once it is over.
    var seen = state with { Random = 0 };      // The next random numbers are a secret too.
    for (int i = 0; i < 4; i++)
        if (i != slot && !CanSee(state, slot, i)) seen = seen.WithoutPlayer(i);
    return seen;
}

// In ProjectGame.
public override NetworkView<Round>? View => Rules.View;

// On the server.
new WebAuthority<Round>(..., view: Rules.View);
```

The authority still runs the rules on everything. Only what it sends changes, including the first state after a player joins or returns.

- **Blank everything that gives a secret away.** That includes a random generator, a deck, a seed, a count of hidden things, a target that points at a hidden player and the time of a sound. Overwrite values instead of setting a flag beside them, because a changed client ignores the flag. If the codec writes a variable number of bytes, it must count only what the view left.
- **The rules must accept a view.** Clients predict from it, so the rules run with blank values there. A card drawn from a blank deck is wrong until the next state from the authority. Show such a result from `Confirmed`.
- **Show players a little early.** The news that somebody steps around a corner takes up to 50 ms plus the trip to the player. Let `CanSee` look slightly ahead, such as from where both will be in a few ticks. A cheater gains that moment.
- **Keep it short.** It runs between two ticks, for each player and each state sent. It must depend on its arguments only.
- **`OnConfirmed` compares two views.** An enemy who comes into view appears there from nothing. Do not play the sound of a new player for that.
- **Keep the result visible.** `Finished` runs on the view, so a view that hides the end leaves the players waiting.

Alone, `World` and `Confirmed` show what slot 0 may know, and `Companion` gets what its own slot may know. A test without a server therefore shows the same as online play. A game with a `View` refuses an authority that was started without one and says so, so a forgotten `view:` cannot leak anything unnoticed.

Test a view with two states that differ only in what slot 0 may not know. `Hash(View(a, tick, 0))` and `Hash(View(b, tick, 0))` must be equal.

`room.State` and the inputs in `Stepped` contain every secret. Do not publish a recording while its round goes on. A view does not stop a program that aims or plays with what its player may know.

## Run the authority

[`WebAuthority<T>`](../src/Mantis.Transport/WebAuthority.cs) listens for WebSockets over TLS 1.3. Browsers and desktop players use the same one.

```csharp
string ticket = Invitation.NewTicket();
await using var room = new WebAuthority<Round>(
    bind, Rules.Terms, certificate, origins: ["https://play.example"],
    [new TicketGrant(ticket, Slot: 0)], Rules.Start(seed, 4), slots: 4, Rules.Step, new RoundCodec());
Console.WriteLine(new Invitation(new Uri("wss://play.example:4443/"), ticket).Link);
await room.RunAsync(stop);   // 60 ticks per second. Or call room.Step() from your own clock.
```

- **Certificate.** Browsers accept only a certificate they trust for the host name in the invitation, such as one from Let's Encrypt. Without a certificate the authority listens on loopback only, for development or behind a TLS proxy on the same machine. A page served over https cannot open an unencrypted connection to another machine.
- **Origins.** List the sites that serve the game. A page on any other site is refused before it can send anything. Desktop players send no origin.
- **Recording.** `Stepped` receives the inputs that each tick applied. Starting from the same state, they give the same result.

## Invite players

An invitation is an address and a ticket: `wss://play.example:4443/#ticket`. The ticket is 32 random bytes and opens one slot, so treat it like a password and give each player their own. The authority keeps only its SHA-256 hash.

- **Browser.** Open the exported page with `#join=` and the invitation, escaped with `Uri.EscapeDataString`. Browsers never send the part behind `#` to a web server.
- **Desktop.** `mantis play --project DIR --join INVITATION`. An exported desktop game takes `play --join INVITATION`. Other users of the same computer can see a program's arguments while it runs.

The page and the window show the state of the connection. Pausing, rewinding and restarting are off, because the room goes on without the player. In a page, `window.mantisRoom()` returns the state for tests: `status`, `slot`, `tick`, `confirmedTick`, `joins`, `hash` and `problem`. The desktop prints the same as `room` when it closes. Every player who saw the end has the hash of the authority's final state. With a [view](#hide-what-a-player-may-not-know) that still hides something then, it is the hash of `room.ViewFor(slot)`.

## What happens on a bad connection

A WebSocket runs over TCP, which resends what gets lost. A lost packet therefore never leaves a hole. It delays everything behind it.

- The client sends each input a few ticks before the authority needs it. The authority reports how much time was left, and the client moves closer or further ahead to match. When an input arrives too late, its movement and held buttons are dropped, and other players see that player let go for a moment. Its button presses, releases and mouse movement still count, a few ticks later.
- The authority sends the whole state, or the player's view of it, 20 times per second. A slow player gets fewer states, never a growing queue.
- After a broken connection the client tries again up to eight times with growing pauses and returns to its slot with the same ticket. A wrong ticket or another build is final.
- A browser stops ticking a page in the background. After `FrameMs` the authority frees its slot, and the page joins again when it is back in front.

`window`, 64 ticks by default, is how early an input may arrive and how far a client predicts. It must cover the round trip.

## Limits

The [transport limits](transport.md#limits-and-operations) apply here too: sessions, admissions per second, messages per second per slot, state size and deadlines. A message holds up to 16 commands. A slot serves one connection at a time. The upgrade request may have 8 KB of headers and must name the `mantis.1` subprotocol. Compression is off. Messages that break the format close the connection.

A room decides the score itself. For games that are played alone, [a server can check high scores](high-scores.md).

An authority knows its players by their tickets. It has no accounts, no matchmaking and no protection against a flood of traffic beyond these limits. Put it behind a firewall or proxy that has some before you publish an address.

## Keep cheaters out

The authority decides everything, so a changed client can only send commands. It refuses commands with the wrong player, a tick twice, and numbers out of range. Everything else is up to `Rule`: how often a weapon fires, how near a player must be to a door, and what happens when all buttons go down at once. Run [`mantis playtest`](playtest.md#a-player-who-cheats). A cheating player tries such commands and reports what your rules let through.

## Check it

`dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~WebRoom` covers refusals, hostile messages, pacing, delay, loss and rejoining on loopback. `--filter FullyQualifiedName~NetworkViewTests` compares the bytes that two rooms send to a player when they differ only in what is hidden.

`dotnet run tests/online-smoke.cs` plays a round with two Chromium pages and a desktop window over TLS. Each player's line has a delay of 45 to 75 ms one way and loses 2 to 4% of its pieces. One player is cut off and returns, and a made-up ticket and a page on another site stay out. All three must end with the authority's hash, and the recorded inputs must lead to it again. The same export then plays alone with the server gone. It needs `xvfb-run`, `xdotool` and Vulkan on Linux.

These run on one machine. Play over the Internet, many rooms on one server, and browsers other than Chromium are untested.
