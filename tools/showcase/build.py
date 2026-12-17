"""Export the Mantis examples and their shared arcade into one static site."""

import argparse
from pathlib import Path
import shutil
import subprocess
import tempfile


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]


def build(out, cli, games):
    if out.exists() or out.is_symlink():
        raise SystemExit(f"Choose a new --out directory. {out} already exists.")
    if not cli.is_file():
        raise SystemExit("Build the CLI first with dotnet build src/Mantis.Cli -c Release")
    for slug in games:
        poster = ROOT / "docs" / f"{slug}.png"
        if not poster.is_file():
            raise SystemExit(f"Missing screenshot: {poster}")

    out.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=out.parent) as staging:
        site = Path(staging) / "site"
        site.mkdir()
        for slug, project in games.items():
            print(f"Exporting {project or 'The Locked Gate'}…", flush=True)
            command = ["dotnet", str(cli), "export", "web", "--out", str(site / slug)]
            if project:
                command.extend(["--project", str(ROOT / "samples" / project)])
            subprocess.run(command, cwd=ROOT, check=True, stdout=subprocess.DEVNULL)
            if not (site / slug / "index.html").is_file():
                raise SystemExit(f"No web entry point for {slug}.")
            shutil.copyfile(ROOT / "docs" / f"{slug}.png", site / f"{slug}.png")

        template = (HERE / "index.html").read_text(encoding="utf-8")
        (site / "index.html").write_text(template.replace("{games}", " ".join(games)), encoding="utf-8")
        for asset in ["arcade.css", "arcade.js"]:
            shutil.copyfile(HERE / asset, site / asset)
        site.rename(out)
    print(f"Arcade ready in {out}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out", type=Path, default=ROOT / "artifacts/showcase", help="New directory for the site")
    parser.add_argument("--cli", type=Path, default=ROOT / "src/Mantis.Cli/bin/Release/net10.0/mantis.dll")
    parser.add_argument("--without-gate", action="store_true", help="Include only Breakwater and Starfall")
    args = parser.parse_args()
    games = {"breakwater": "Breakwater", "starfall": "Starfall"}
    if not args.without_gate:
        games["locked-gate"] = None
    build(args.out.absolute(), args.cli.absolute(), games)
