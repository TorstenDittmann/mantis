"""Deploy the test authority and its players on a fresh Docker-internal bridge."""
from contextlib import ExitStack
import json
import os
from pathlib import Path
import select
import subprocess
import time
import uuid

ROOT = Path(__file__).resolve().parents[1]
PROJECT = ROOT / "samples/PrivateRelay"
APP = PROJECT / "bin/Release/net10.0"
IMAGE = "mcr.microsoft.com/dotnet/runtime@sha256:21d7f7b3d42da24365f872cf2f1ecf2eb7fa06dbe64f4734f8caccf227d9be5a"


def docker(*args):
    return subprocess.check_output(["docker", *args], text=True, timeout=90).strip()


class Node:
    """One container. Commands and test assertions stay off the transport socket."""

    def __init__(self, network, role, identity, stack):
        self.name = f"{network}-{role.lower()}"
        authority = role.startswith("server")
        self.stopped = False
        self.process = subprocess.Popen([
            "docker", "run", "--rm", "--interactive", "--name", self.name,
            "--network", network, *(["--network-alias", "relay"] if authority else []),
            "--user", f"{os.getuid()}:{os.getgid()}" if os.getuid() else "1654:1654",
            "--read-only", "--cap-drop=ALL", "--security-opt", "no-new-privileges",
            "--tmpfs", "/tmp:rw,noexec,nosuid,size=16m",
            "--env", "HOME=/tmp", "--env", "MANTIS_PRIVATE_TEST=1",
            "--env", "DOTNET_PROCESSOR_COUNT=2", "--env", "DOTNET_EnableDiagnostics=0",
            "--mount", f"type=bind,source={APP},target=/app,readonly",
            IMAGE, "dotnet", "/app/PrivateRelay.dll", "authority" if authority else "player"
        ], stdin=subprocess.PIPE, stdout=subprocess.PIPE, text=True)
        stack.callback(self.stop)
        # No keys in argv, logs, mounts, environment variables or the Docker image.
        print(json.dumps(identity), file=self.process.stdin, flush=True)
        self.ready = self.read()
        assert self.ready["status"] == "ready"

    def read(self):
        if not select.select([self.process.stdout], [], [], 60)[0]:
            raise TimeoutError(f"Control deadline exceeded in {self.name}")
        line = self.process.stdout.readline()
        if not line:
            raise RuntimeError(f"Unexpected EOF from {self.name}")
        return json.loads(line)

    def call(self, command, expected=None):
        print(command, file=self.process.stdin, flush=True)
        result = self.read()
        if expected is not None:
            assert result["status"] == expected, (command, expected, result)
        return result

    def stop(self):
        if self.stopped:
            return
        self.stopped = True
        process = self.process
        try:
            if process.poll() is None:
                print("quit", file=process.stdin, flush=True)
            code = process.wait(timeout=30)
            if code:
                raise RuntimeError(f"{self.name} exited {code}")
        finally:
            if process.poll() is None:
                docker("container", "stop", "--time", "3", self.name)
                process.wait(timeout=15)
            process.stdin.close()
            process.stdout.close()


def idle(host):
    deadline = time.monotonic() + 15
    while True:
        state = host.call("stats")
        if not state["stats"]["Connected"]:
            return state
        if time.monotonic() >= deadline:
            raise TimeoutError("The previous slot was not released.")
        time.sleep(.02)


def exercise(network, identities):
    with ExitStack() as stack:
        def launch(role):
            return Node(network, role, identities[role], stack)

        host = launch("serverA")
        player = launch("playerA")
        # A successful admission prevents a broken route from passing the negative checks.
        welcome = player.call("open", "open")
        assert welcome["score"] == welcome["tick"] == 0
        player.call("open", "denied")
        player.call("close", "closed")
        idle(host)

        for role in ("outsider", "expired", "playerB"):
            peer = launch(role)
            peer.call("open", "denied")
            peer.stop()
        for attempt in ("anonymous", "build", "version"):
            player.call(attempt, "denied")
        player.call("bad-input", "rejected")
        denied = idle(host)
        stats = denied["stats"]
        assert stats["Unauthorized"] == 1 and stats["BusySlot"] == 1, stats
        assert stats["AuthenticationFailed"] >= 3 and stats["ProtocolRejected"] >= 3, stats
        assert stats["Inputs"]["Invalid"] == 1, stats
        assert denied["score"] == denied["tick"] == stats["Inputs"]["Accepted"] == stats["Inputs"]["Queued"] == 0
        assert host.call("step")["score"] == 0

        # Fill the exact two-tick window. A duplicate and a future input must not displace either.
        active = player.call("open", "open")
        assert active["connection"] != welcome["connection"]
        for command, receipt in [(2, "Accepted"), (2, "Duplicate"), (3, "Accepted"), (4, "TooEarly")]:
            player.call(f"queue {command}", receipt)
        inputs = host.call("stats")["stats"]["Inputs"]
        assert inputs["Queued"] == inputs["PeakQueued"] == inputs["Capacity"] == inputs["Accepted"] == 2, inputs
        assert host.call("step")["score"] == 1
        assert host.call("step")["score"] == 2
        assert player.call("poll", "snapshot") == dict(status="snapshot", tick=3, score=2)
        player.call("rate", "closed")
        limited = idle(host)
        assert limited["stats"]["RequestLimited"] == 1 and limited["score"] == 2, limited

        # Slot rate budgets survive reconnects. Allow a complete refill before resuming.
        time.sleep(1.1)
        resumed = player.call("open", "open")
        assert resumed["connection"] != active["connection"] and resumed["score"] == 2
        player.call("queue 4", "Accepted")
        player.call("close", "closed")
        discarded = idle(host)
        assert discarded["stats"]["Inputs"]["DiscardedOnLeave"] == 1, discarded
        assert host.call("step")["score"] == 2
        player.call("open", "open")
        host.stop()
        player.call("poll", "closed")
        player.stop()

        # Replace both identities under the same CA with identical DNS and client names.
        # The old, still-valid client leaf must lose its slot even after a successful TLS handshake.
        replacement = launch("serverB")
        assert all(host.ready[k] != replacement.ready[k] for k in ("certificate", "grant"))
        old = launch("playerA")
        old.call("open", "denied")
        revoked = idle(replacement)
        assert revoked["stats"]["Unauthorized"] == 1, revoked
        assert revoked["score"] == revoked["tick"] == revoked["stats"]["Inputs"]["Accepted"] == 0
        new = launch("playerB")
        new.call("open", "open")
        new.call("queue 1", "Accepted")
        assert replacement.call("step")["score"] == 1
        assert new.call("poll", "snapshot") == dict(status="snapshot", tick=1, score=1)
        return dict(runtime=host.ready["runtime"], image=IMAGE, denied=denied, fullWindow=inputs,
                    rateLimited=limited, disconnected=discarded, revoked=revoked, replacement=replacement.call("stats"))


def main():
    if not __debug__:
        raise SystemExit("Run without Python optimization to enable assertions.")
    subprocess.run(["dotnet", "build", PROJECT, "-c", "Release", "-m:1", "--nologo", "-v:q"],
                   cwd=ROOT, check=True, timeout=300)
    if subprocess.run(["docker", "image", "inspect", IMAGE], stdout=subprocess.DEVNULL,
                      stderr=subprocess.DEVNULL, timeout=20).returncode:
        docker("pull", IMAGE)
    network = "mantis-relay-" + uuid.uuid4().hex[:12]
    # Issue only the short-lived test leaves. The CA signing key dies with this process.
    identities = json.loads(subprocess.check_output(["dotnet", APP / "PrivateRelay.dll", "issue"],
                                                   cwd=ROOT, timeout=30))
    network_id = docker("network", "create", "--driver", "bridge", "--internal", network)
    try:
        assert docker("network", "inspect", "-f", "{{.Internal}}", network_id) == "true"
        report = exercise(network, identities)
    finally:
        docker("network", "rm", network_id)
    print(json.dumps(report, separators=(",", ":")))


if __name__ == "__main__":
    main()
