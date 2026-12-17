"""Install a packed Mantis SDK outside the checkout and exercise the installed tool."""
import argparse
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
from xml.etree import ElementTree

ROOT = Path(__file__).resolve().parents[1]
PACKAGE = "Mantis.Cli.Local"
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("packages", type=Path, nargs="?", default=ROOT / "artifacts/packages")
parser.add_argument("--version", default="0.4.0-dev.20")
parser.add_argument("--web", action="store_true", help="also publish and check the WebAssembly bundle")
parser.add_argument("--desktop", action="store_true", help="also publish and check the native bundle")
options = parser.parse_args()
package = options.packages / f"{PACKAGE}.{options.version}.nupkg"
if not package.is_file():
    parser.error(f"Missing local tool package {package}")

env = {k: v for k, v in os.environ.items() if k.upper() not in
       {"MANTIS_ROOT", "MANTISROOT", "PWD", "OLDPWD", "DISPLAY", "WAYLAND_DISPLAY"}}
env.update(DOTNET_NOLOGO="1", DOTNET_CLI_TELEMETRY_OPTOUT="1", MSBUILDDISABLENODEREUSE="1",
           DOTNET_CLI_USE_MSBUILD_SERVER="0", UseSharedCompilation="false")


def execute(cwd, *command, environment=env):
    result = subprocess.run(command, cwd=cwd, env=environment, capture_output=True,
                            encoding="utf-8", errors="replace", timeout=600)
    if result.returncode:
        raise RuntimeError(f"{command} exited {result.returncode}\n{result.stdout}\n{result.stderr}")
    return result.stdout


with tempfile.TemporaryDirectory(prefix="mantis-sdk-") as folder:
    work = Path(folder).resolve()
    assert ROOT not in work.parents, "Use a system temp directory outside the Mantis checkout"
    # CI images may also contain a newer SDK. Pin the same .NET 10 family for the host and clients.
    shutil.copyfile(ROOT / "global.json", work / "global.json")
    tools = work / "tools"
    project = work / "Duck Patrol"
    # Isolate this install from cached packages of the same version. Game builds
    # can still reuse normal .NET runtime packs and third-party dependencies.
    with tempfile.TemporaryDirectory(dir=work) as feed:
        shutil.copyfile(package, Path(feed) / package.name)
        execute(work, "dotnet", "tool", "install", PACKAGE, "--tool-path", tools,
                "--version", options.version, "--source", feed,
                environment={**env, "NUGET_PACKAGES": str(work / "packages")})

    tool = tools / ("mantis.exe" if os.name == "nt" else "mantis")

    def mantis(*args, cwd=project):
        return json.loads(execute(cwd, tool, *args))

    created = mantis("new", project, cwd=work)
    assert created["title"] == project.name, created
    props = ElementTree.parse(project / "Mantis.local.props")
    sdk = Path(props.findtext(".//MantisRoot")).resolve(strict=True)
    assert work in sdk.parents, f"Unexpected SDK location {sdk}"
    game_ref = sdk / "src/Mantis.Game/Mantis.Game.csproj"
    assert game_ref.is_file(), game_ref
    for script in ("mantis_blender.py", "mantis_reimport.py"):
        assert (sdk / "tools" / script).is_file(), script
    for required in ("Mantis.Game/Assets.cs", "Mantis.Game/Assets.Scene.cs",
                     "Mantis.Game/Assets.SceneMaterials.cs", "Mantis.Game/ModelScene.cs", "Mantis.Game/ModelPose.cs",
                     "Mantis.Rendering/DynamicInstances.cs", "Mantis.Rendering/SurfaceMaps.cs", "Mantis.Rendering/EnvironmentMap.cs", "Mantis.Rendering/LocalLight.cs", "Mantis.Game/Prefab.cs", "Mantis.Game/Assets.Prefabs.cs",
                     "Mantis.Rendering/MeshDetailSet.cs", "Mantis.Rendering/MeshTangents.cs",
                     "Mantis.Rendering/MeshCollider.cs", "Mantis.Rendering/LodGroup.cs",
                     "Mantis.Rendering/GeometryAudit.cs", "Mantis.Headless/GeometryCommand.cs",
                     "Mantis.Rendering/PbrAtlas.cs", "Mantis.Rendering/PbrMaterial.cs",
                     "Mantis.Rendering/RenderGraph.cs", "Mantis.Sdl/FrameTargets.cs", "Mantis.Sdl/MaterialImages.cs",
                     "Mantis.Sdl/Shaders/mapped.frag.spv", "Mantis.Sdl/Shaders/cutout.frag.metal",
                     "Mantis.Sdl/Shaders/post.vert.spv", "Mantis.Sdl/Shaders/post.frag.spv",
                     "Mantis.Sdl/Shaders/post.vert.metal", "Mantis.Sdl/Shaders/post.frag.metal"):
        assert (sdk / "src" / required).is_file(), required
    # The server-side assembly ships as source and stays out of client dependency graphs.
    transport = sdk / "src/Mantis.Transport"
    assert (transport / "Mantis.Transport.csproj").is_file() and (transport / "TlsAuthority.cs").is_file()
    check = mantis("check")
    assert "duck-1" in check["objects"], check
    report = mantis("audit", "--no-build", "--view", "3d", "--tick", "15")
    assert report["tick"] == 15 and report["audit"]["triangles"] > 0 and not report["audit"]["errors"], report
    assets = json.loads((project / "obj/project.assets.json").read_text(encoding="utf-8-sig"))
    frameworks = assets["project"]["restore"]["frameworks"].values()
    references = {Path(path).resolve() for f in frameworks for path in f["projectReferences"]}
    assert game_ref in references, references
    assert not any(transport in ref.parents for ref in references)

    def verify(name, rescued):
        trace = work / f"{name}.json"
        result = mantis("run", "--seed", "17", "--verify", "--expect-complete", "--save", trace)
        assert result["verified"] and result["completed"] and result["tick"] == 210, result
        duck = mantis("inspect", trace, "duck-1", "--tick", "15")
        assert duck["fields"]["rescued"] is rescued, duck
        return result["build"]

    before = verify("before", False)
    # A cleaned project must recover its generated SDK from the installed tool, with the feed gone.
    sdk.rename(work / "previous-sdk")
    source = project / "Game.cs"
    original = source.read_text(encoding="utf-8")
    assert "RescueRange = 1" in original
    source.write_text(original.replace("RescueRange = 1", "RescueRange = 2"), encoding="utf-8")
    after = verify("after", True)
    assert game_ref.is_file(), game_ref
    for script in ("mantis_blender.py", "mantis_reimport.py"):
        assert (sdk / "tools" / script).is_file(), script
    for required in ("Mantis.Game/Assets.cs", "Mantis.Game/Assets.Scene.cs",
                     "Mantis.Game/Assets.SceneMaterials.cs", "Mantis.Game/ModelScene.cs", "Mantis.Game/ModelPose.cs",
                     "Mantis.Rendering/DynamicInstances.cs", "Mantis.Rendering/SurfaceMaps.cs", "Mantis.Rendering/EnvironmentMap.cs", "Mantis.Rendering/LocalLight.cs", "Mantis.Game/Prefab.cs", "Mantis.Game/Assets.Prefabs.cs",
                     "Mantis.Rendering/MeshDetailSet.cs", "Mantis.Rendering/MeshTangents.cs",
                     "Mantis.Rendering/MeshCollider.cs", "Mantis.Rendering/LodGroup.cs",
                     "Mantis.Rendering/GeometryAudit.cs", "Mantis.Headless/GeometryCommand.cs",
                     "Mantis.Rendering/PbrAtlas.cs", "Mantis.Rendering/PbrMaterial.cs",
                     "Mantis.Rendering/RenderGraph.cs", "Mantis.Sdl/FrameTargets.cs", "Mantis.Sdl/MaterialImages.cs",
                     "Mantis.Sdl/Shaders/mapped.frag.spv", "Mantis.Sdl/Shaders/cutout.frag.metal",
                     "Mantis.Sdl/Shaders/post.vert.spv", "Mantis.Sdl/Shaders/post.frag.spv",
                     "Mantis.Sdl/Shaders/post.vert.metal", "Mantis.Sdl/Shaders/post.frag.metal"):
        assert (sdk / "src" / required).is_file(), required
    assert (transport / "TlsAuthority.cs").is_file()
    assert before != after, "The installed SDK reused the old game build"
    print(f"{PACKAGE} {options.version} verified both builds and the rescue change at tick 15.")

    for target in ("web", "desktop"):
        if not getattr(options, target):
            continue
        output = work / target
        bundle = mantis("export", target, "--out", output)
        assert output.samefile(bundle["directory"]) and bundle["bytes"] > 0, bundle
        if target == "web":
            entry, notices, license_file = "index.html", output, "MIT.txt"
            modules = list((output / "_framework").glob("*.wasm"))
            assert modules, bundle
            for module in modules:
                assert str(work).encode() not in module.read_bytes(), f"Build path exposed in {module.name}"
        else:
            entry = "Desktop.exe" if os.name == "nt" else "Desktop"
            notices, license_file = output / "licenses", "Mantis.txt"
            assert os.access(output / entry, os.X_OK), bundle
            for name in ("SDL.txt", "SDL3-CS.txt"):
                assert (notices / name).stat().st_size > 0, name
        assert bundle["entry"] == entry and (output / entry).stat().st_size > 0, bundle
        assert (notices / license_file).read_bytes() == (sdk / "LICENSE").read_bytes()
        for name in ("DOTNET.txt", "THIRD-PARTY-NOTICES.txt"):
            assert (notices / name).stat().st_size > 0, name
        print(f"Verified {target} export and license notices.")
