# Boules

[Online play](../../docs/online.md) · [Server](Server/Program.cs) · [Test](../../tests/online-smoke.cs) · [Assets](ASSETS.md)

[![Boules around the jack on a gravel lane in low sun, and the lane between olive trees and a stone wall](../../docs/boules.jpg)](../../docs/boules.jpg)

A round of boules on a gravel lane, alone or with up to three other people. Everybody has three boules and throws whenever they like. The closest one to the wooden jack wins, with a point for each boule that lies closer than anybody else's best.

Aim with WASD or the mouse. Hold Space or the mouse button and let go to throw. The ring shows where the boule would land. From there it rolls.

## Play alone

```sh
mantis play --project samples/Boules
```

Three companions take the other places. The recorded round knocks a rival's boule away from the jack and wins with three points.

## Play together

Export the page, serve it, and start a server for two players:

```sh
mantis export web --project samples/Boules --out artifacts/boules
dotnet run --project samples/Boules/Server -- --page http://127.0.0.1:8000/ --players 2
```

The server prints a link for each player's browser and one for `mantis play --project samples/Boules --join LINK`. The round starts when the first player arrives and ends when all boules lie still, or after three minutes. With `--rounds N` the links stay valid for the next round. Load the page again to join it.

These commands stay on one machine. To play with other people, serve the page over https and give the server a certificate for its host name:

```sh
dotnet run --project samples/Boules/Server -- --page https://play.example/boules/ --address wss://play.example:4443/ \
    --bind 0.0.0.0:4443 --certificate fullchain.pem --key privkey.pem --record rounds
```

`--record` writes every accepted input. `--replay FILE` plays such a file again and compares the final state.

## How it works

[Round.cs](Round.cs) holds the state and the rules. The game, the companions and the server share it. It uses only arithmetic that gives the same bits on the desktop and in WebAssembly. [Game.cs](Game.cs) adds events and smooths the small corrections that arrive when another player threw. [View.cs](View.cs) draws the lane.
