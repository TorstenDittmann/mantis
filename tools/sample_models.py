"""Check or regenerate the original Sculta props shipped with the samples."""
import argparse
import json
from pathlib import Path
import shutil
import subprocess
import tempfile


ROOT = Path(__file__).resolve().parents[1]
COMPILER = ROOT / "tools/sculta/node_modules/sculta-3d/bin/sculta.mjs"


def sculta_export(file):
    # GLB starts with a 12-byte header and the JSON chunk's length and type.
    with file.open("rb") as stream:
        header = stream.read(20)
        if header[:4] != b"glTF" or header[16:] != b"JSON":
            raise SystemExit(f"Invalid GLB: {file.relative_to(ROOT)}")
        meta = json.loads(stream.read(int.from_bytes(header[12:16], "little")))
    return meta["asset"].get("generator", "").startswith("sculta-core ")


def models(sample):
    assets = sample / "Assets"
    manifest = json.loads((assets / "manifest.json").read_text(encoding="utf-8"))
    registered = {name for kind in ("meshes", "scenes") for name in manifest.get(kind, {}).values()
                  if isinstance(name, str)}
    for file in sorted(assets.glob("*.glb")):
        if not (sample / "Art" / file.with_suffix(".sculta").name).is_file() and sculta_export(file):
            raise SystemExit(f"Missing Sculta source for {file.relative_to(ROOT)}")
    for source in sorted((sample / "Art").glob("*.sculta")):
        target = assets / source.with_suffix(".glb").name
        if target.name not in registered:
            raise SystemExit(f"{sample.name}: missing {target.name} in Assets/manifest.json")
        yield source, target


def compile_model(source, output):
    command = ["bun", COMPILER, "eval", "--strict", "--scene", "--json", "--out", output, source]
    result = subprocess.run(command, capture_output=True, cwd=ROOT, text=True, timeout=90)
    if result.returncode or not output.is_file():
        raise SystemExit(f"{source.relative_to(ROOT)} failed\n{result.stderr}\n{result.stdout}")


def main():
    # Astrolabe uses the content-addressed prepare workflow and has its own CI job.
    projects = {sample.name: sample for sample in sorted((ROOT / "samples").iterdir())
                if (sample / "Assets/manifest.json").is_file() and not (sample / "Art/prepare.json").exists()}
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--project", choices=projects, action="append", help="Sample directory name. Repeat to select several.")
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--check", action="store_true", help="Compare against committed GLBs (default).")
    mode.add_argument("--write", action="store_true", help="Replace changed GLBs after compiling the selection.")
    args = parser.parse_args()
    if not COMPILER.is_file() or not shutil.which("bun"):
        parser.error("Install Bun (mise install) and run bun install --cwd tools/sculta --frozen-lockfile")
    selected = dict.fromkeys(args.project or projects)
    if not selected:
        parser.error("No sample models found")
    count = 0
    changed = []
    with tempfile.TemporaryDirectory() as folder:
        for name in selected:
            directory = Path(folder) / name
            directory.mkdir()
            for source, target in models(projects[name]):
                compiled = directory / target.name
                compile_model(source, compiled)
                count += 1
                if not target.is_file() or compiled.read_bytes() != target.read_bytes():
                    changed.append((compiled, target))
            print(f"Compiled {name}", flush=True)
        if not count:
            raise SystemExit("No Sculta sources found")
        for compiled, target in changed:
            print(f"{'Updating' if args.write else 'Stale or missing'} {target.relative_to(ROOT)}")
            if args.write:
                shutil.copyfile(compiled, target)
        if changed and not args.write:
            raise SystemExit("Run python3 tools/sample_models.py --write and review the changed assets.")
    print(f"Checked {count} models in {len(selected)} samples, {len(changed)} changed.")


if __name__ == "__main__":
    main()
