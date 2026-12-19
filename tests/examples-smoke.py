"""Check the authored games using their real C# projects, with no graphics device."""
import json
import os
from pathlib import Path
import subprocess
import tempfile


ROOT = Path(__file__).resolve().parents[1]
CLI = ["dotnet", ROOT / "src/Mantis.Cli/bin/Release/net11.0/mantis.dll"]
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
    trace = Path(tmp) / "crossing.json"
    end = run("Crossing", "--verify", "--expect-complete", "--expect", "courier.arrived=true", "--save", trace)
    assert end["verified"] and end["succeeded"] and end["tick"] == 1920
    frames = json.loads(trace.read_text())["frames"]
    assert [e["kind"] for f in frames for e in f["events"]] == [
        "jumped", "vaulted", "breached", "crossed", "arrived"]
    runner = frames[450]["state"]["courier"]
    assert not runner["grounded"] and runner["y"] > 1 and abs(runner["z"] - 6) < .1
    assert frames[481]["state"]["courier"]["grounded"]
    assert not frames[779]["state"]["wall"]["open"]
    assert frames[780]["state"]["wall"]["movingBlocks"] == 144
    assert frames[820]["state"]["wall"]["fragmentY"] > 3
    assert end["state"]["wall"]["movingBlocks"] == 0
    assert end["state"]["wall"]["crossed"] and end["state"]["courier"]["z"] == -34

    trace = Path(tmp) / "pelagic.json"
    end = run("Pelagic", "--verify", "--expect-complete", "--save", trace)
    assert end["verified"] and end["succeeded"] and end["tick"] == 1440
    frames = json.loads(trace.read_text())["frames"]
    assert frames[0]["state"] == frames[-1]["state"]
    assert frames[120]["state"]["manta"]["phase"] == 2
    assert [(f["tick"], e["kind"]) for f in frames for e in f["events"]] == [
        *[(t, "wingbeat") for t in range(240, 1441, 240)], (1440, "returned")]
    trace = Path(tmp) / "glasshouse.json"
    end = run("Glasshouse", "--verify", "--expect-complete", "--save", trace)
    assert end["verified"] and end["succeeded"] and end["tick"] == 960
    frames = json.loads(trace.read_text())["frames"]
    assert frames[0]["state"] == frames[-1]["state"] != frames[480]["state"]
    assert [(f["tick"], e["kind"]) for f in frames for e in f["events"]] == [
        (480, "approached"), (960, "returned")]
    trace = Path(tmp) / "foundry.json"
    end = run("Foundry", "--verify", "--expect-complete", "--save", trace)
    assert end["verified"] and end["succeeded"] and end["tick"] == 720
    frames = json.loads(trace.read_text())["frames"]
    assert frames[0]["state"] == frames[-1]["state"] != frames[360]["state"]
    assert [(f["tick"], e["kind"]) for f in frames for e in f["events"]] == [
        (360, "reversed"), (720, "reversed")]
    trace = Path(tmp) / "clerestory.json"
    end = run("Clerestory", "--verify", "--expect-complete", "--save", trace)
    assert end["verified"] and end["succeeded"] and end["tick"] == 960
    frames = json.loads(trace.read_text())["frames"]
    assert frames[0]["state"] == frames[-1]["state"] != frames[480]["state"]
    assert [frames[t]["state"]["exposure"]["stops"] for t in (0, 480, 960)] == [.35, -1.65, .35]
    assert [(f["tick"], e["kind"]) for f in frames for e in f["events"]] == [
        (480, "dimmed"), (960, "returned")]
    trace = Path(tmp) / "lamplighter.json"
    end = run("Lamplighter", "--verify", "--expect-complete", "--save", trace)
    assert end["verified"] and end["succeeded"] and end["tick"] == 960
    frames = json.loads(trace.read_text())["frames"]
    assert frames[0]["state"] == frames[-1]["state"] != frames[480]["state"]
    assert [(f["state"]["lamp"]["power"], f["state"]["arch"]["power"]) for f in frames[::240]] == [
        (1, 1), (1, 0), (0, 1), (0, 0), (1, 1)]
    assert frames[0]["state"]["lamp"]["x"] != frames[96]["state"]["lamp"]["x"]
    assert frames[0]["state"]["lamp"] == frames[192]["state"]["lamp"]
    trace = Path(tmp) / "ornithopter.json"
    end = run("Ornithopter", "--verify", "--expect-complete", "--save", trace)
    assert end["verified"] and end["succeeded"] and end["tick"] == 960
    frames = json.loads(trace.read_text())["frames"]
    first, moving, half, last = [frames[i]["state"] for i in (0, 60, 480, 960)]
    assert first == last and first["studio"] != half["studio"]
    assert first["crank"] == half["crank"] != moving["crank"]
    assert first["camera"] == half["camera"] != moving["camera"]
    assert sum(e["kind"] == "revolution" for f in frames for e in f["events"]) == 8
    trace = Path(tmp) / "threshold.json"
    end = run("Threshold", "--verify", "--expect-complete", "--save", trace)
    assert end["verified"] and end["succeeded"] and end["tick"] == 960
    frames = json.loads(trace.read_text())["frames"]
    assert frames[0]["state"] == frames[-1]["state"]
    assert frames[0]["state"]["camera"]["z"] > 0 > frames[480]["state"]["camera"]["z"]
    assert [(f["tick"], e["kind"]) for f in frames for e in f["events"]] == [
        (219, "opened"), (888, "closed"), (960, "returned")]
    trace = Path(tmp) / "verdigris.json"
    end = run("Verdigris", "--verify", "--expect-complete", "--save", trace)
    assert end["verified"] and end["succeeded"] and end["tick"] == 720
    frames = json.loads(trace.read_text())["frames"]
    assert frames[0]["state"] == frames[-1]["state"] != frames[360]["state"]
    assert [(f["tick"], e["kind"]) for f in frames for e in f["events"]] == [
        (360, "reversed"), (720, "reversed")]
    trace = Path(tmp) / "meridian.json"
    end = run("Meridian", "--verify", "--expect-complete", "--save", trace)
    assert end["verified"] and end["succeeded"] and end["tick"] == 960
    frames = json.loads(trace.read_text())["frames"]
    # The second walk repeats the camera path under the sunset light.
    assert frames[0]["state"] == frames[-1]["state"] and frames[240]["state"]["sun"] == "noon"
    assert frames[720]["state"] == dict(frames[240]["state"], sun="sunset")
    assert [(f["tick"], e["objectId"]) for f in frames for e in f["events"]] == [(480, "sunset"), (960, "noon")]
    trace = Path(tmp) / "gaslight.json"
    end = run("Gaslight", "--verify", "--expect-complete", "--save", trace)
    assert end["verified"] and end["succeeded"] and end["tick"] == 1200
    frames = json.loads(trace.read_text())["frames"]
    # The dark garland moves one step every half second.
    assert [frames[t]["state"]["darkGarland"] for t in (0, 30, 60, 300)] == [0, 9, 8, 0]
    assert frames[0]["state"]["camera"]["z"] > 0 > frames[600]["state"]["camera"]["z"]
    assert [(f["tick"], e["kind"]) for f in frames for e in f["events"]] == [(600, "crane"), (900, "overview")]
    trace = Path(tmp) / "undercroft.json"
    end = run("Undercroft", "--verify", "--expect-complete", "--save", trace)
    assert end["verified"] and end["succeeded"] and end["tick"] == 720
    frames = json.loads(trace.read_text())["frames"]
    assert frames[0]["state"] == frames[-1]["state"] and frames[480]["state"]["panel"] == "breached"
    assert [(f["tick"], e["kind"]) for f in frames for e in f["events"]] == [(420, "breached"), (540, "rebuilt")]
    # The generators for these films previously collapsed whole rows of triangles.
    for name in ("Pelagic", "Glasshouse", "Foundry", "Clerestory", "Lamplighter", "Ornithopter", "Threshold", "Verdigris",
                 "Meridian", "Gaslight", "Undercroft"):
        frame = subprocess.run([*CLI, "audit", "--project", ROOT / "samples" / name, "--no-build", "--tick", "60"],
                               capture_output=True, text=True, env=ENV, timeout=60, check=True)
        report = json.loads(frame.stdout)["audit"]
        assert not report["warnings"] and not report["incomplete"], (name, report["issues"])
    print("Verified harbor extraction, Crown, village crossing, Pelagic, Glasshouse, Foundry, Clerestory, Lamplighter, Ornithopter, Threshold, Verdigris, Meridian, Gaslight and Undercroft.")
