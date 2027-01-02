# High scores that a server checks

A player can send any number to a server, but not the inputs that lead to it. So the game sends its run, which is the seed and every input. A checker plays the run again without a picture and accepts only the score that comes out.

[Keep a high score](recipes.md#keep-a-high-score) shows how to store the best score on the player's own computer, which needs no server.

## Give the game a score

Add `IScoredGame` to the `ProjectGame` class:

```csharp
public sealed class ProjectGame : CommandGame, IScoredGame
{
    private static readonly HttpClient Server = new();

    public long Score => _score;
    public void RunEnded(ScoredRun run) => _ = Server.PostAsync("https://scores.example/run", new ByteArrayContent(run.ToBytes()));
}
```

The desktop, phone and browser hosts call `RunEnded` once, on the tick that completes the game. They leave out runs that followed a recording, online rooms and runs of more than an hour. Tools and tests never call it, so they send nothing. An upload can fail, so keep the bytes if you want to try again later.

A game that returns to its menu and never completes says itself when the score is final:

```csharp
public bool RunOver => _stage == Stage.GameOver;
```

The run then begins when the game started and includes the menu and earlier tries.

Without a server you can already check the game's own replay. This fails for a score that depends on the clock or a static field:

```sh
mantis score
mantis score --save run.json
mantis score run.json
```

MCP has the same as the tool `score`.

## Run the checker on a server

```sh
mantis export checker --out artifacts/checker --target linux-x64
```

The folder holds one program, `checker`, which needs no .NET. It reads a run from standard input, or from a file that you name, and prints one line:

```json
{"accepted":true,"problem":null,"message":null,"score":1240,"claimed":1240,"seed":0,"ticks":5310,"fingerprint":"9f2c…"}
```

It returns 0 for an accepted run and 1 for a refused one. Any other exit code, such as after a stack overflow, also means that the run is not accepted. This is a whole server with Node:

```js
import { createServer } from 'node:http'
import { spawn } from 'node:child_process'

createServer((request, response) => {
    const checker = spawn('./checker/checker', ['--max-ticks', '36000'], { stdio: ['pipe', 'pipe', 'ignore'] })
    let answer = ''
    checker.stdout.on('data', part => answer += part)
    checker.stdin.on('error', () => {})
    checker.on('close', code => {
        if (code === 0) save(JSON.parse(answer))   // Your database. Store score and fingerprint.
        response.writeHead(code === 0 ? 204 : 400, { 'Access-Control-Allow-Origin': '*' }).end()
    })
    request.pipe(checker.stdin)
}).listen(8080)
```

- Store `score`, and never a score from anywhere else in the request.
- Store `fingerprint` and refuse a second run with the same one. Otherwise somebody who gets hold of a run can hand it in as their own. One changed input gives another fingerprint, so do not publish the runs either.
- `message` can quote the run. Treat it as text from a stranger when you show it.
- Run only a few checkers at the same time and limit how often one player may send. Each check takes as much processor time as the ticks of the run.

A C# server can call `RunChecker.Check(() => new ProjectGame(), bytes, policy)` from `Mantis.Game` itself. It cannot stop a tick that never ends or survive a stack overflow, so prefer the program for a public server.

## Limits

| Option | `RunPolicy` | Default | What it does |
| --- | --- | --- | --- |
| `--seed N` or `any` | `Seed` | 0 | The seed that a run must have. Players start with 0. With `any`, a cheater can look for an easy seed |
| `--seconds N` | `MaxTime` | 30 | Time for one check, including the upload. The program ends after it, even inside an endless tick |
| `--max-ticks N` | `MaxTicks` | 216,000 | The longest run, 60 ticks for each second. Set it to the longest one that makes sense |
| | `MaxBytes` | 32 MiB | The size of a run, sent and unpacked |

Memory has no limit of its own. Give the process one, for example with a container.

## Why a run is refused

| `problem` | Meaning |
| --- | --- |
| `wrongScore` | The inputs give another score. `score` has the one they give |
| `notOver`, `goesOn` | The inputs stop before the end of the game, or go on after it |
| `wrongSeed`, `tooLong`, `tooLarge`, `tooSlow` | Over one of the limits |
| `otherGame`, `otherVersion` | The title or the `Version` in the project file differs |
| `invalid` | Damaged or made up |
| `crashed` | The game threw an exception. `message` names it |

Raise `Version` in `Game.csproj` with every change to the rules, and keep the checker of the old version as long as you accept its runs.

## When honest runs are refused

**The browser and the server round differently.** Use [the functions that give the same bits everywhere](projects.md#keep-ticks-the-same-on-every-machine). Play a few runs in the browser and check them before you publish.

**The game started with something from the player's profile.** The checker has no profile. A best score that is only drawn does no harm, but the look speed of the `Menu.cs` template changes the ticks. Send such values along:

```csharp
private int? _sentLook;
public JsonObject? RunSettings => new() { ["look"] = _look };
public void UseRunSettings(JsonObject settings) =>
    _sentLook = (int?)settings["look"] is >= 1 and <= 10 and var look ? look : throw new InvalidDataException("No such speed.");
```

Hosts read `RunSettings` after the reset. The checker calls `UseRunSettings` before it, so use `_sentLook` in `OnReset` when it is there. A cheater can write anything into the settings, so accept only what your menu offers. Never send progress such as health, money or unlocked items.

A run also holds the text that the player typed, if the game [asks for text](playability.md).

## What this does not stop

The checker proves that the inputs lead to the score under the rules of the game. It cannot tell who made the inputs. A bot, a run played in slow motion or one put together from many tries passes. So does a mistake in the game that gives too many points.

## Check it

`dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~RunChecker` covers forged, damaged and hostile runs, rewinds and several players. `dotnet run tests/high-scores-smoke.cs` plays a game with rigid bodies in Chromium, sends the run to a server and checks it there with the exported program. It also sends a tick that never ends, endless recursion, a zip bomb and an upload that stops in the middle.
