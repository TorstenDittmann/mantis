"""Fetch the exact Poly Haven maps listed in CREDITS.md for the Metal viewer."""
from hashlib import sha256
import json
from pathlib import Path
import subprocess
import tempfile


def matches(path, digest):
    return path.is_file() and sha256(path.read_bytes()).hexdigest() == digest


def main():
    root = Path(__file__).resolve().parent
    maps = json.loads((root / "maps.json").read_text(encoding="utf-8"))
    folder = root / "Textures"
    folder.mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory(dir=folder) as staging:
        for name, (digest, url) in maps.items():
            if Path(name).name != name or not url.startswith("https://dl.polyhaven.org/file/ph-assets/"):
                raise SystemExit(f"Invalid map entry {name}")
            target = folder / name
            if matches(target, digest):
                continue
            if target.exists():
                raise SystemExit(f"Unexpected checksum for {name}. Move the local file aside before downloading.")
            print(f"Fetching {name}", flush=True)
            temp = Path(staging) / name
            subprocess.run(["curl", "--fail", "--location", "--proto", "=https", "--silent", "--show-error",
                            "--retry", "3", "--max-time", "120", "--user-agent", "Mantis-FirstLight/1.0",
                            "--output", str(temp), url], check=True)
            if not matches(temp, digest):
                raise SystemExit(f"Checksum failed for {name}")
            temp.replace(target)
    print(f"Verified {len(maps)} maps")


if __name__ == "__main__":
    main()
