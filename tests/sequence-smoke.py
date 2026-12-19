"""Save a project replay via MCP, sample it, and check the requested native frames."""
import json
from pathlib import Path
import subprocess

from PIL import Image, ImageChops, ImageStat

root = Path(__file__).resolve().parents[1]
project = root / "samples/Crossing"
cli = ["dotnet", root / "src/Mantis.Cli/bin/Release/net11.0/mantis.dll"]
server = subprocess.Popen([*cli, "mcp", "--project", project], cwd=root, stdin=subprocess.PIPE,
                          stdout=subprocess.PIPE, text=True)


def request(num, method, params):
    payload = {"jsonrpc": "2.0", "method": method, "params": params}
    if num is not None:
        payload["id"] = num
    print(json.dumps(payload), file=server.stdin, flush=True)
    if num is None:
        return
    response = json.loads(server.stdout.readline())
    assert response["id"] == num and "result" in response, response
    return response["result"]


def tool(num, name, args):
    result = request(num, "tools/call", {"name": name, "arguments": args})
    assert not result.get("isError"), result
    return json.loads(result["content"][0]["text"])


try:
    request(1, "initialize", {"protocolVersion": "2025-06-18", "capabilities": {},
                              "clientInfo": {"name": "mantis-sequence-smoke", "version": "1"}})
    request(None, "notifications/initialized", {})
    run = tool(2, "run", {"until": 800, "verify": True})
    settings = {"runId": run["runId"], "tick": 779, "until": 790, "stride": 3, "width": 480, "height": 270}
    result = tool(3, "sequence", settings)
    folder = Path(result["path"])
    assert folder.parent == project / "artifacts/agent/sequences"
    assert json.loads((folder / "sequence.json").read_text()) == result
    assert result["start"] == 779 and result["last"] == 788 and result["frames"] == 4
    assert result["runId"] == run["runId"] and result["ticksPerSecond"] == 60
    assert sorted(p.name for p in folder.glob("*.png")) == [f"{i:06d}.png" for i in range(4)]
    before, flash = [Image.open(folder / f"{i:06d}.png").convert("RGB") for i in (0, 1)]
    assert before.size == flash.size == (480, 270)
    assert max(ImageStat.Stat(ImageChops.difference(before, flash)).mean) > 10
    print("Verified MCP frame sequence and the breach flash.")
finally:
    server.stdin.close()
    server.wait(timeout=30)
