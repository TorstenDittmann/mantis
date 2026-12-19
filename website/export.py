"""Build the site-local cinema players. Run from any directory."""
import os
from pathlib import Path
import shutil
import subprocess
import sys

os.chdir(Path(__file__).resolve().parent.parent)
base = Path("website/static/public")
cli = "src/Mantis.Cli/bin/Release/net10.0/mantis.dll"
if "--reuse" not in sys.argv:
    subprocess.run(["dotnet", "build", "src/Mantis.Cli", "-c", "Release"], check=True)
for name in ("Pelagic", "Ornithopter", "Clerestory", "FirstLight"):
    out = base / "armor" if name == "FirstLight" else base / "films" / name
    if "--reuse" not in sys.argv:
        subprocess.run(["dotnet", cli, "export", "web", "--project",
                        "samples/" + name, "--out", str(out)], check=True)
    # Signal a blocked module download immediately, before the player can start.
    page = out / "index.html"
    html = page.read_text()
    if "film-error" not in html:
        tag = '<script type="module" src="./main.js"></script>'
        if tag not in html:
            raise RuntimeError("Cinema entry point changed")
        page.write_text(html.replace(tag, """<script type="module">
    import('./main.js').catch(() => parent.postMessage('film-error', location.origin));
  </script>"""))
    player = out / "main.js"
    js = player.read_text()
    if "window.playFilm" in js:
        continue
    # Keep the upstream standalone player unchanged. Only site embeds use this API.
    start = js.index("function cinematic(")
    end = js.index("\n}", start)
    film = js[start:end]
    schedule = "requestAnimationFrame(frame);"
    if film.count(schedule) != 2:
        raise RuntimeError("Review the updated cinema playback loop before exporting.")
    film = film.replace(schedule, "pending = " + schedule, 1)
    film = film.replace("else " + schedule, """else if (window === parent) requestAnimationFrame(frame);
    else {
        window.playFilm = active => {
            cancelAnimationFrame(pending);
            previous = 0;
            if (active) pending = requestAnimationFrame(frame);
        };
        parent.postMessage('film-ready', location.origin);
    }""")
    film = film.replace("function frame(time)", "let pending = 0;\n    function frame(time)")
    js = js[:start] + film + js[end:]
    js = js.replace("function fail(error) {", """function fail(error) {
    parent.postMessage('film-error', location.origin);""")
    player.write_text(js)
shutil.copyfile("LICENSE", base / "LICENSE.txt")
