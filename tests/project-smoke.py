"""Exercise the built CLI from an independent project without a display or web workload."""
import json
import os
from pathlib import Path
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[1]
CLI = ["dotnet", ROOT / "src/Mantis.Cli/bin/Release/net10.0/mantis.dll"]
ENV = {k: v for k, v in os.environ.items() if k not in ("DISPLAY", "WAYLAND_DISPLAY", "MANTIS_ROOT")}


def invoke(*args, code=0):
    result = subprocess.run([*CLI, *args], cwd=work, env=ENV, capture_output=True, text=True, timeout=180)
    assert result.returncode == code, (args, result.returncode, result.stdout, result.stderr)
    return result.stderr if code == 2 else json.loads(result.stdout)


with tempfile.TemporaryDirectory(prefix="Mantis smoke ") as folder:
    work = Path(folder)
    project = work / "Duck Patrol"
    before, after = work / "before.json", work / "after.json"
    assert invoke("new", project)["title"] == project.name
    source = project / "Game.cs"
    original = source.read_text()
    invoke("new", project, "--title", "Replacement", code=2)
    assert source.read_text() == original

    # Load a real embedded resource from a nested path, independently of the working directory.
    manifest = project / "Assets/manifest.json"
    assets = json.loads(manifest.read_text())
    model = project / "Assets/models/boat badge.obj"
    model.parent.mkdir(exist_ok=True)
    model.write_text("v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3\n")
    assets.setdefault("meshes", {})["badge"] = "models/boat badge.obj"
    manifest.write_text(json.dumps(assets))
    check = invoke("check", "--project", project)
    assert "duck-1" in check["objects"]
    assert any(item.get("id", item.get("Id")) == "badge" for item in check["assets"])

    run = ["run", "--project", project, "--seed", "17", "--verify", "--expect-complete", "--save"]
    first = invoke(*run, before)
    assert first["verified"] and first["completed"] and first["tick"] == 210
    saved = before.read_bytes()
    assert "RescueRange = 1" in original
    source.write_text(original.replace("RescueRange = 1", "RescueRange = 2"))
    second = invoke(*run, after)
    assert second["verified"] and second["completed"] and second["build"] != first["build"]
    invoke(*run, before, code=2)
    assert before.read_bytes() == saved

    change = invoke("compare", before, after, code=1)["difference"]
    assert change["tick"] == 15 and change["field"] == "rescued"
    assert not invoke("inspect", before, "duck-1", "--tick", "15")["fields"]["rescued"]
    assert invoke("inspect", after, "duck-1", "--tick", "15")["fields"]["rescued"]
    frame = invoke("step", "--from", after, "--tick", "13", "--by", "2")
    assert frame["tick"] == 15 and frame["events"][0]["event"]["objectId"] == "duck-1"
    stopped = invoke("run", "--project", project, "--seed", "17", "--stop", "rescued")
    assert stopped["tick"] == 15 and stopped["state"] == frame["state"]
    review = work / "review"
    result = invoke("review", before, after, "--out", review)
    assert result["tick"] == 15 and (review / "index.html").is_file()
    assert (review / result["pinned"].split("?")[0]).is_file()

    assets["meshes"]["broken-hull"] = "models/missing.obj"
    manifest.write_text(json.dumps(assets))
    destination = work / "unpublished"
    for command in (["check"], ["export", "web", "--out", destination]):
        message = invoke(*command, "--project", project, code=2)
        assert "broken-hull" in message and "models/missing.obj" in message, message
        assert not destination.exists()
    print("Independent project passed. Verified the rescue change at tick 15 and blocked a broken export.")
