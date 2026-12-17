"""Check both authored games using their real C# projects, with no graphics device."""
import json
import os
from pathlib import Path
import subprocess
import tempfile


ROOT = Path(__file__).resolve().parents[1]
CLI = ["dotnet", ROOT / "src/Mantis.Cli/bin/Release/net10.0/mantis.dll"]
ENV = {k: v for k, v in os.environ.items() if k not in ("DISPLAY", "WAYLAND_DISPLAY")}


def run(project, *args, expected=0):
    result = subprocess.run([*CLI, "run", "--project", ROOT / "samples" / project, *args],
                            capture_output=True, cwd=ROOT, text=True, env=ENV, timeout=180)
    assert result.returncode == expected, (result.stdout, result.stderr)
    return json.loads(result.stdout)


with tempfile.TemporaryDirectory() as tmp:
    trace = Path(tmp) / "harbor.json"
    end = run("Breakwater", "--verify", "--expect-complete", "--expect", "mission.extracted=true", "--save", trace)
    assert end["verified"] and end["succeeded"] and end["tick"] == 729
    frames = json.loads(trace.read_text())["frames"]
    assert frames[102]["events"][0]["reason"] == "barricade"
    assert frames[120]["state"]["barricade"]["solid"]
    assert not frames[121]["state"]["barricade"]["solid"]
    assert frames[140]["state"]["player"]["x"] == 8
    assert [e["objectId"] for e in frames[178]["events"] if e["kind"] == "stunned"] == ["sentry", "warden"]
    assert frames[387]["state"]["mission"]["hasIntel"]
    assert frames[729]["events"][-1]["kind"] == "extracted"
    failed = run("Breakwater", "--no-build", "--until", "120", "--expect", "barricade.solid=false", expected=1)
    assert failed["failure"]["actual"] and not failed["failure"]["expected"]

    trace = Path(tmp) / "flight.json"
    end = run("Starfall", "--verify", "--expect-complete", "--expect", "mission.victory=true", "--save", trace)
    assert end["verified"] and end["succeeded"] and end["tick"] == 1290
    events = [e["kind"] for f in json.loads(trace.read_text())["frames"] for e in f["events"]]
    assert events.count("wave-cleared") == 2 and events.count("boss-arrived") == 1
    assert "overdrive" in events and "pulse" in events and "victory" in events
    assert end["state"]["mission"]["kills"] == 19
    print("Verified the harbor extraction and the Crown boss fight.")
