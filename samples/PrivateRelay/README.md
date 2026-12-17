# PrivateRelay

PrivateRelay is a repeatable deployment test for the optional [Mantis TLS transport](../../docs/transport.md). A headless authority and native clients run in separate containers with separate network namespaces. One authorized player can add a point on each tick. The test driver controls ticks through the authority’s local standard input. Players have no network command to advance time.

## Run from the repository root

Use Linux, Python 3.10 or newer, a .NET 10 SDK and a local Docker daemon with permission to create an internal bridge. The first run pulls a pinned Microsoft .NET runtime image if it is missing. The Docker daemon must be able to bind-mount the project’s build directory. No editor, GPU, production CA, persistent player accounts or existing server is needed.

```sh
python3 -B tests/private-relay-smoke.py
```

The [driver](../../tests/private-relay-smoke.py) builds the project and prints a JSON record on the last line. It creates an isolated Docker network with a unique name. It publishes no ports. Containers run as a non-root user with capabilities dropped, a read-only application mount, a read-only root filesystem and temporary memory-backed storage. The driver stops its containers and removes its own network after the run. The downloaded runtime image can be reused.

## Identities and boundaries

A separate local process generates a temporary signing authority and short-lived participant certificates. It passes the leaf identities and public trust material through a pipe. The signing key never leaves that process. A server receives only its own leaf key, the root certificate and a public client grant. A player receives only its own leaf key and the public root. Treat the Docker host and test orchestrator as trusted. Do not log or retain the issuance stream.

Both ends negotiate TLS 1.3 and ALPN `mantis/1`. The server name is `relay`. The application handshake checks the command version, 60 Hz tick rate and build identifier. The server limits simultaneous sessions to four and admissions and per-slot requests to eight per second. The input queue holds two ticks for one authenticated slot. The four-byte snapshot is the authoritative score.

## Read the evidence

The Linux run with Docker 29.9.2 and .NET runtime 10.0.16 gave the following results. The regression asserts each transition so a disconnected service cannot pass by rejecting every client.

| Record | Observed behavior |
| --- | --- |
| `denied` | A legitimate client connected first. An expired certificate, foreign issuer and missing certificate failed authentication. An ungranted leaf and a second connection for an occupied slot failed admission. Invalid version, build, command and frame length left zero accepted inputs, zero queued inputs and score zero after stepping. |
| `fullWindow` | Two commands filled the two available ticks. The authority rejected a duplicate and an input beyond the window. |
| `rateLimited` | The player saw score 2 at tick 3. Polling beyond the request budget closed the session. Reconnecting produced a new connection identifier with score 2. |
| `disconnected` | Closing a connection discarded its one queued command. Advancing to tick 4 left the score at 2. |
| `revoked` | Stopping the first server closed a live session. A new server with a replacement certificate and grant rejected the retired client leaf even though the issuer and client name still matched. Its new game had zero accepted inputs. |
| `replacement` | The new leaf entered the same slot and scored exactly once at tick 1. |

The deployment is a single-host, private, managed-client configuration. Restart starts a fresh game. Persistent world recovery, account enrollment, Internet routing, distributed denial-of-service protection and WAN latency remain outside this test. Follow the [transport guide](../../docs/transport.md#trust-and-compatibility) before deploying to another environment.
