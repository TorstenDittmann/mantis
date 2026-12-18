"""Assemble the WebGL programs and stage a static site from the AOT publish."""
import hashlib
import json
from pathlib import Path
import re
import shutil
import subprocess
import tempfile


def programs():
    def read(name):
        return (Path("Shaders") / name).read_text()

    common = read("common.glsl")
    geometry = common + read("geometry.vert")
    material = common + read("geometry.frag")
    shadow = common + "#define SHADOW\n" + read("geometry.vert")
    depth = read("cast.frag")
    shaders = {
        "geometry": [geometry, material],
        "liquid": [common + read("liquid.vert"), common + read("liquid.frag")],
        "cast": [shadow, depth],
        "motes": [geometry, common + "#define MOTES\n" + read("geometry.frag")],
    }
    for name, base in (("leaves", "geometry"), ("leafCast", "cast")):
        shaders[name] = [s.replace("uniform float k;", "const float k=3.;") for s in shaders[base]]
    quad = read("fullscreen.vert")
    for name in ("fog", "light", "bright", "blur", "grade", "lattice"):
        source = read(name + ".frag")
        if name in ("fog", "light"):
            source = read("atmosphere.glsl") + source
            shaders[name + "Dry"] = [quad, common + "#define DRY\n" + source]
        shaders[name] = [quad, common + source]
    return shaders


def stage(site):
    for asset in ("packed.bin", "basin.bin", "spray.bin", "pano.bin", *(f"{i}.webp" for i in range(28))):
        shutil.copyfile(Path("obj") / asset, site / asset)
    shutil.copyfile("forest.webp", site / "forest.webp")
    shutil.copyfile("../../../LICENSE", site / "LICENSE.txt")
    credits = Path("../CREDITS.md").read_text().replace("the 2K color", "the 1K color")
    (site / "credits.txt").write_text(credits)

    sdk = subprocess.check_output(["dotnet", "--version"], text=True).strip()
    sdks = subprocess.check_output(["dotnet", "--list-sdks"], text=True).splitlines()
    root = Path(next(line.split("[", 1)[1][:-1] for line in sdks if line.startswith(sdk + " "))).parent
    packs = root / "packs/Microsoft.NETCore.App.Runtime.Mono.browser-wasm"
    runtime = max(packs.glob("10.0.*"), key=lambda p: int(p.name.split(".")[-1]))
    shutil.copyfile(runtime / "LICENSE.TXT", site / "DOTNET.txt")
    shutil.copyfile(runtime / "THIRD-PARTY-NOTICES.TXT", site / "THIRD-PARTY-NOTICES.txt")
    framework = Path("obj/runtime/wwwroot/_framework")
    for path in framework.iterdir():
        if path.suffix in (".js", ".wasm"):
            shutil.copyfile(path, site / path.name)
    for path in site.glob("dotnet.native.*.js"):
        path.write_text(re.sub(r"(// (?:end )?include: )/.*?/native/src/", r"\1/dotnet/src/", path.read_text()))

    def fingerprint(name):
        path = site / name
        digest = hashlib.sha256(path.read_bytes()).hexdigest()[:12]
        return path.rename(site / f"{path.stem}-{digest}{path.suffix}").name

    (site / "shaders.json").write_text(json.dumps(programs(), separators=(",", ":")))
    js = Path("scene.js").read_text().replace("'shaders.json'", repr(fingerprint("shaders.json")))
    js = js.replace("'./dotnet.js'", repr("./" + fingerprint("dotnet.js")))
    (site / "scene.js").write_text(js)
    (site / "index.html").write_text(Path("index.html").read_text().replace("scene.js", fingerprint("scene.js")))


if __name__ == "__main__":
    out = Path("bin/site")
    out.parent.mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory(dir="bin") as temp:
        stage(Path(temp))
        if out.exists():
            shutil.rmtree(out)
        Path(temp).rename(out)
    print(f"Site ready in {out}")
