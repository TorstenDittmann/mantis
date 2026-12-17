"""Record one simulated hour with no graphics. Inspect a moving and a quiet object."""
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import time

root = Path(__file__).resolve().parents[1]
cli = ["dotnet", root / "src/Mantis.Cli/bin/Release/net10.0/mantis.dll"]
env = {k: v for k, v in os.environ.items() if k not in ("DISPLAY", "WAYLAND_DISPLAY")}


def invoke(*args):
    return json.loads(subprocess.check_output([*cli, *args], cwd=root, env=env, timeout=180))


with tempfile.TemporaryDirectory(prefix="Mantis endurance ") as folder:
    work = Path(folder)
    project = work / "endurance"
    archive = work / "run"
    project.mkdir()
    shutil.copyfile(root / "templates/game/Game.csproj", project / "Game.csproj")
    shutil.copytree(root / "templates/game/Assets", project / "Assets")
    shutil.copyfile(root / "tests/trace-soak-fixture.cs", project / "Game.cs")
    assert invoke("check", "--project", project)["replayTicks"] == 216000
    start = time.monotonic()
    run = invoke("run", "--project", project, "--no-build", "--verify", "--expect-complete", "--segments", archive)
    elapsed = time.monotonic() - start
    assert run["verified"] and run["tick"] == 216000 and run["state"]["agent"]["pulses"] == 900, run
    assert len(list(archive.glob("0*.json"))) == 361
    start = time.monotonic()
    data = invoke("inspect", archive, "agent", "--tick", "215999")
    assert data["fields"]["pulses"] == 899 and data["lastChange"]["tick"] == 215999, data
    assert data["input"]["lookX"] == .0123
    marker = invoke("inspect", archive, "marker", "--tick", "215999")
    assert marker["lastChange"] == {"tick": 240, "previous": {"active": False}}, marker
    print(json.dumps(dict(ticks=run["tick"], recordAndVerifySeconds=round(elapsed, 3),
                          inspectBothSeconds=round(time.monotonic() - start, 3),
                          bytes=sum(f.stat().st_size for f in archive.iterdir()))))
