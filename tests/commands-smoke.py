"""Exercise command recordings through the public MCP transport, without graphics."""
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile

root = Path(__file__).resolve().parents[1]
project = root / "samples/Outpost"
cli = ["dotnet", root / "src/Mantis.Cli/bin/Release/net10.0/mantis.dll"]
env = {k: v for k, v in os.environ.items() if k not in ("DISPLAY", "WAYLAND_DISPLAY")}
server = subprocess.Popen([*cli, "mcp", "--project", project], cwd=root, env=env,
                          stdin=subprocess.PIPE, stdout=subprocess.PIPE, text=True)


def request(num, method, params):
    payload = {"jsonrpc": "2.0", "method": method, "params": params}
    if num is not None:
        payload["id"] = num
    print(json.dumps(payload), file=server.stdin, flush=True)
    if num is None:
        return
    response = json.loads(server.stdout.readline())
    assert response.get("id") == num and "result" in response, response
    return response["result"]


def tool(num, name, **args):
    result = request(num, "tools/call", {"name": name, "arguments": args})
    assert not result.get("isError"), result
    return json.loads(result["content"][0]["text"])


try:
    request(1, "initialize", {"protocolVersion": "2025-06-18", "capabilities": {},
                              "clientInfo": {"name": "mantis-command-smoke", "version": "1"}})
    request(None, "notifications/initialized", {})
    info = tool(2, "check")
    assert info["format"] == "mantis.game/2" and info["replayTicks"] == 270, info
    run = tool(3, "run", segmented=True, verify=True, noBuild=True, expectComplete=True)
    assert run["verified"] and run["tick"] == 270 and run["state"]["extraction"]["complete"], run
    rid = run["runId"]
    folder = project / "artifacts/agent/runs" / (rid + ".segments")
    assert (folder / "manifest.json").is_file()
    door = tool(4, "inspect", runId=rid, objectId="door", tick=69)
    assert door["fields"]["open"] and door["input"]["pressed"] == ["interact"], door
    hop = tool(5, "step", runId=rid, tick=188, by=37)
    assert [e["event"]["kind"] for e in hop["events"]] == ["collected", "jumped"], hop
    assert hop["input"]["pressed"] == ["jump"] and "sprint" in hop["input"]["held"], hop
    assert not hop["state"]["player"]["grounded"]
    flat = tool(6, "run", noBuild=True, verify=True, expectComplete=True)
    assert tool(7, "compare", before=rid, after=flat["runId"])["equal"]

    with tempfile.TemporaryDirectory(dir=project / "artifacts") as tmp:
        replay = Path(tmp) / "commands.json"
        replay.write_text(json.dumps([
            {"tick": 1, "input": {"lookX": -.675, "lookY": -.18, "absoluteLook": True,
                                   "pressed": ["fire", "interact"]}}]))
        alternate = tool(8, "run", segmented=True, verify=True, until=1300, noBuild=True,
                         replay=replay.relative_to(project).as_posix(), expect="ice.removed=1")
        door = tool(9, "inspect", runId=alternate["runId"], objectId="door", tick=1299)
        assert door["lastRejection"]["tick"] == 1 and door["lastRejection"]["event"]["reason"] == "too-far", door
        change = tool(10, "compare", before=rid, after=alternate["runId"])["difference"]
        assert change["tick"] == 1 and change["field"] == "input", change
    if "--visual" in sys.argv:
        frames = tool(11, "sequence", runId=rid, tick=224, until=226, stride=1, width=480, height=270)
        pngs = sorted(Path(frames["path"]).glob("*.png"))
        assert len(pngs) == 3 and all(p.stat().st_size > 1000 for p in pngs), frames
        assert pngs[0].read_bytes() != pngs[-1].read_bytes()
    print("Verified Outpost movement, interaction, voxel edits and archived MCP traces.")
finally:
    server.stdin.close()
    server.wait(timeout=30)
