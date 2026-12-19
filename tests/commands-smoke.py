"""Exercise command recordings through the public MCP transport, without graphics."""
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile

root = Path(__file__).resolve().parents[1]
project = root / "samples/Outpost"
cli = ["dotnet", root / "src/Mantis.Cli/bin/Release/net11.0/mantis.dll"]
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
    assert info["hdrExposure"] == {"2d": None, "3d": None}
    assert info["mappedMaterials"]["3d"] == {"count": 0, "materials": [], "truncated": False}
    assert info["pbr"]["3d"] == {"count": 0, "materials": [], "truncated": False}
    assert [node["stage"] for node in info["renderGraph"]["3d"]] == ["shadow", "opaque", "hud"], info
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
        frames = tool(11, "sequence", runId=rid, tick=224, until=226, stride=1, width=480, height=270,
                      quality="standard")
        assert frames["quality"] == dict(preset="standard", shadowSize=2048, samples=1) and frames["litFrames"] == 3
        pngs = sorted(Path(frames["path"]).glob("*.png"))
        assert len(pngs) == 3 and all(p.stat().st_size > 1000 for p in pngs), frames
        assert pngs[0].read_bytes() != pngs[-1].read_bytes()
        profile = tool(12, "profile", runId=rid, tick=66, frames=3, width=480, height=270, quality="review")
        assert profile["quality"] == dict(preset="review", shadowSize=1024, samples=1), profile
        assert profile["tick"] == 69 and profile["state"]["door"]["open"], profile
        m = profile["measurements"]
        # Timestamp queries calibrate over half a second of frames, so a short profile may have no GPU times yet.
        assert m["frames"] == m["litFrames"] == 3 and m["gpuStatus"] in ("unsupported", "calibrating", "timestamps"), m
        assert (m["gpuReason"] is None) == (m["gpuStatus"] == "timestamps"), m
        timed = m["gpuStatus"] == "timestamps"
        assert 0 <= m["medianMs"] <= m["p95Ms"] <= m["worstMs"] and m["peakWorkingSetBytes"] > 0, m
        assert all(m[k] >= 0 for k in ("simulationMs", "sceneMs", "submissionMs", "waitMs", "uploadMs")), m
        assert m["simulationMs"] + m["sceneMs"] + m["submissionMs"] + m["waitMs"] <= m["worstMs"] + 1e-5
        for name in ("shadow", "color", "overlay"):
            timing = m["passes"][name]
            assert timing["frames"] == 3 and (timing["gpuMs"] is None or timed and timing["gpuMs"] >= 0), m
            assert 0 <= timing["cpuMs"] <= m["submissionMs"], m
        frame = m["lastFrame"]
        assert frame["tick"] == profile["tick"] and frame["view"] == "3d" and len(frame["viewProjection"]) == 16, frame
        assert frame["stages"] == profile["stages"] == ["shadow", "opaque", "hud"], frame
        assert frame["width"] == 480 and frame["height"] == 270
        assert frame["textures"]["targetCount"] == profile["targetCount"] == 3
        assert frame["textures"]["targetBytes"] == 4 * (1024**2 + 2 * 480 * 270)
        assert frame["textures"]["atlasBytes"] > 0 and frame["geometryBytes"] > 0
        assert frame["localShadowFaces"] == profile["localShadowFaces"] == 0
        assert frame["hdrStatus"] == "off" and frame["hdrReason"] is None and frame["worldFormat"] == "rgba8"
        assert frame["gpuStatus"] == m["gpuStatus"] and 0 <= frame["uploadedBytes"] <= m["totalUploadBytes"]
        assert all(frame[k] >= 0 for k in ("simulationMs", "sceneMs", "submissionMs", "waitMs", "uploadMs"))
        assert frame["passes"]["transparent"] is frame["passes"]["postProcess"] is None
        active = [v for v in frame["passes"].values() if v]
        assert sum(p["triangles"] for p in active) == frame["triangles"] > 0
        assert sum(p["drawCalls"] for p in active) == frame["drawCalls"] == m["drawCalls"] > 0
        assert all(0 <= p["cpuMs"] <= frame["submissionMs"] and (p["gpuMs"] is None or p["gpuMs"] >= 0) for p in active)
        single = tool(14, "profile", runId=rid, tick=68, frames=1, width=480, height=270, quality="review")
        assert single["measurements"]["frames"] == 1 and single["tick"] == 69
        exact = single["measurements"]["lastFrame"]
        assert exact["viewProjection"] == frame["viewProjection"] and exact["triangles"] == frame["triangles"]
        assert exact["submissionMs"] == single["measurements"]["submissionMs"]
        capture = tool(13, "capture", runId=rid, tick=69, quality="cinematic")
        quality = capture["quality"]
        assert quality["preset"] == "cinematic" and quality["shadowSize"] == 2048 and quality["samples"] in (1, 2, 4)
        assert capture["state"] == profile["state"] and capture["runId"] == profile["runId"] == rid
        assert json.loads(Path(capture["path"] + ".json").read_text())["quality"] == quality
        print("Verified native review, standard and cinematic quality, pass times and replay identity.")
    print("Verified Outpost movement, interaction, voxel edits and archived MCP traces.")
finally:
    server.stdin.close()
    server.wait(timeout=30)
