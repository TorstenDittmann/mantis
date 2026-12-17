"""Replay every Starfall outcome via stdio MCP. Restart a cold pilot using only memory."""
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
from xml.sax.saxutils import escape

ROOT = Path(__file__).resolve().parents[1]
GAME = ROOT / "samples/Starfall"
CLI = ROOT / "src/Mantis.Cli/bin/Release/net10.0/mantis.dll"


def agent(server, folder):
    request_id = 0

    def request(method, params, notification=False):
        nonlocal request_id
        message = {"jsonrpc": "2.0", "method": method, "params": params}
        if not notification:
            request_id += 1
            message["id"] = request_id
        print(json.dumps(message), file=server.stdin, flush=True)
        if not notification:
            response = json.loads(server.stdout.readline())
            assert response.get("id") == request_id and "result" in response, response
            return response["result"]

    def tool(name, **arguments):
        result = request("tools/call", {"name": name, "arguments": arguments})
        assert not result.get("isError"), result
        return json.loads(result["content"][0]["text"])

    def run(**options):
        result = tool("run", noBuild=True, verify=True, **options)
        assert result["verified"] and not result["state"]["profile"]["enabled"], result
        assert not result["state"]["profile"]["saved"], result
        return result

    def recording(name, controls):
        path = folder / name
        path.write_text(json.dumps(controls))
        return path.relative_to(GAME).as_posix()

    def frames(result):
        path = GAME / "artifacts/agent/runs" / (result["runId"] + ".json")
        return json.loads(path.read_text())["frames"]

    request("initialize", {"protocolVersion": "2025-06-18", "capabilities": {},
                           "clientInfo": {"name": "starfall-agent", "version": "1"}})
    request("notifications/initialized", {}, notification=True)
    assert "profile" in tool("check")["objects"]
    win = run(expectComplete=True, expect="profile.wins=1")
    assert win["tick"] == 1290 and win["succeeded"], win
    promoted = tool("inspect", runId=win["runId"], objectId="profile", tick=1290)
    assert promoted["fields"]["rank"] == "ace" and promoted["fields"]["best"] == 11150, promoted
    original = frames(win)
    assert [e["kind"] for e in original[-1]["events"]][-2:] == ["victory", "promoted"]

    loss = run(replay=recording("idle.json", []), until=2000, stop="defeat", expect="player.hull=0")
    assert loss["completed"] and not loss["succeeded"] and loss["tick"] == 1834, loss
    assert loss["state"]["profile"]["rank"] == "pilot"

    # An interruption at flight tick 500 lasts 60 host ticks including both input edges.
    def shifted(frame, extra=0):
        return {"tick": frame["tick"] + extra, "input": frame["input"]}

    prefix = [shifted(f) for f in original[:501] if f["input"] != "none"]
    prefix.append({"tick": 501, "input": "south"})
    dock = run(replay=recording("dock.json", prefix), until=559, expect="mission.docked=true")
    assert not dock["completed"] and dock["state"]["mission"]["flightTick"] == 500
    parked = tool("step", runId=dock["runId"], tick=500, by=59)
    assert [e["event"]["kind"] for e in parked["events"]] == ["docked"], parked
    assert frames(dock)[501]["state"] == dock["state"]

    suffix = [shifted(f, 60) for f in original[501:] if f["input"] != "none"]
    controls = prefix + [{"tick": 560, "input": "use"}] + suffix
    resumed = run(replay=recording("resume.json", controls), until=1350, expectComplete=True)
    assert resumed["tick"] == 1350 and resumed["state"] == win["state"]
    replay = frames(resumed)
    assert replay[560]["events"][0]["kind"] == "resumed" and replay[560]["state"] == original[500]["state"]
    for before, after in zip(original[501:], replay[561:], strict=True):
        assert before["state"] == after["state"] and before["events"] == after["events"], before["tick"]
    print("Verified MCP victory, defeat, interruption, resume and promotion.", flush=True)


def main():
    if not __debug__:
        raise SystemExit("Enable Python assertions to run this test.")
    with tempfile.TemporaryDirectory(prefix="mantis-flight-") as temp:
        work = Path(temp)
        local = work / "local"
        profiles = local / "Mantis/Profiles"
        profiles.mkdir(parents=True)
        # A real version-one record in an isolated directory catches accidental host attachment.
        body = b'{"format":"mantis.save/1","slot":"starfall","version":1,"data":{"score":81234}}'
        sentinel = hashlib.sha256(body).digest() + body
        slot = profiles / "mantis-starfall.sav"
        slot.write_bytes(sentinel)
        env = dict(os.environ, XDG_DATA_HOME=str(local))
        for display in ("DISPLAY", "WAYLAND_DISPLAY"):
            env.pop(display, None)
        (GAME / "artifacts").mkdir(exist_ok=True)
        with tempfile.TemporaryDirectory(dir=GAME / "artifacts") as folder:
            with subprocess.Popen(["dotnet", CLI, "mcp", "--project", GAME], stdin=subprocess.PIPE,
                                  stdout=subprocess.PIPE, cwd=ROOT, text=True, env=env) as server:
                try:
                    agent(server, Path(folder))
                finally:
                    server.stdin.close()
                    server.wait(timeout=30)
        assert list(profiles.iterdir()) == [slot] and slot.read_bytes() == sentinel

        # Use the same profile hooks as the browser host, backed by a dictionary.
        shutil.copyfile(ROOT / "tests/game-loop-profile.cs", work / "Program.cs")
        project = work / "Probe.csproj"
        project.write_text(f"""<Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>net10.0</TargetFramework><OutputType>Exe</OutputType>
            <Nullable>enable</Nullable><ImplicitUsings>enable</ImplicitUsings>
          </PropertyGroup>
          <ItemGroup><ProjectReference Include="{escape(str(GAME / 'Game.csproj'))}" /></ItemGroup>
        </Project>""")
        subprocess.run(["dotnet", "run", "-c", "Release", "--project", project],
                       cwd=ROOT, timeout=240, check=True, env=env)
        assert list(profiles.iterdir()) == [slot] and slot.read_bytes() == sentinel


if __name__ == "__main__":
    main()
