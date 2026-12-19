"""Build a standalone C# rendering fixture and run its browser probe on a private server."""
import functools
import http.server
import os
from pathlib import Path
import shutil
import subprocess
import threading

from playwright.sync_api import sync_playwright

ROOT = Path(__file__).resolve().parents[1]
WEB = ROOT / 'src/Mantis.Web'


class QuietHandler(http.server.SimpleHTTPRequestHandler):
    def log_message(self, *args):
        pass


# Chromium's WebGPU falls back to SwiftShader on machines without a GPU.
SOFTWARE_WEBGL = ['--enable-unsafe-webgpu', '--enable-unsafe-swiftshader', '--use-webgpu-adapter=swiftshader']


def build(folder, name, web, game=False, sources=()):
    """Compile the fixture with any extra C# files, such as shared sample code, relative to the repository."""
    folder.mkdir()
    shutil.copy(Path(__file__).with_name(f'{name}-fixture.cs'), folder / 'Program.cs')
    for source in sources:
        shutil.copy(ROOT / source, folder / Path(source).name)
    sdk = 'Microsoft.NET.Sdk.WebAssembly' if web else 'Microsoft.NET.Sdk'
    refs = '''<ProjectReference Include="$(MantisRoot)/src/Mantis.Graphics/Mantis.Graphics.csproj" />
    <Compile Include="$(MantisRoot)/src/Mantis.Web/WebRenderer.cs" Link="WebRenderer.cs" />''' if web else (
        '<ProjectReference Include="$(MantisRoot)/src/Mantis.Native/Mantis.Native.csproj" />')
    if game:
        refs += '<ProjectReference Include="$(MantisRoot)/src/Mantis.Game/Mantis.Game.csproj" />'
    (folder / 'Probe.csproj').write_text(f'''<Project Sdk="{sdk}">
  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
    <DefineConstants>{'WEB' if web else 'NATIVE'}</DefineConstants>
    <InvariantGlobalization>true</InvariantGlobalization>
    <WasmBuildNative>false</WasmBuildNative>
    <UsingBrowserRuntimeWorkload>false</UsingBrowserRuntimeWorkload>
    <WasmFingerprintDotnetJs>false</WasmFingerprintDotnetJs>
    <CompressionEnabled>false</CompressionEnabled>
    <!-- Fixtures are thrown away after one run. Trimming them costs ~6s per publish and saves nothing. -->
    <PublishTrimmed>false</PublishTrimmed>
  </PropertyGroup>
  <ItemGroup>{refs}</ItemGroup>
</Project>''')
    env = dict(os.environ, XDG_RUNTIME_DIR=str(folder.parent))
    # Resolve the pinned SDK from the repository, also when the runner has newer SDKs.
    subprocess.run(['dotnet', 'publish', folder / 'Probe.csproj', '-c', 'Release', '-o', folder / 'dist',
                    f'-p:MantisRoot={ROOT}', '-m:1', '--nologo', '--tl:off'], cwd=ROOT,
                   check=True, env=env, timeout=240)


def webgl(folder, name, requests, args=SOFTWARE_WEBGL):
    site = folder / 'dist/wwwroot'
    shutil.copy(WEB / 'wwwroot/webgpu.js', site)
    for script in ('gpu.js', 'layout.js'):
        shutil.copy(ROOT / 'src/Mantis.Gpu/Browser' / script, site)
    shutil.copy(Path(__file__).with_name(f'{name}-probe.mjs'), site / 'probe.mjs')
    (site / 'index.html').write_text('<!doctype html><canvas></canvas>')
    handler = functools.partial(QuietHandler, directory=site)
    with http.server.ThreadingHTTPServer(('127.0.0.1', 0), handler) as server, sync_playwright() as pw:
        threading.Thread(target=server.serve_forever, daemon=True).start()
        try:
            chromium = pw.chromium.launch(executable_path=os.environ.get('CHROMIUM_PATH'),
                                          args=list(args))
            results = {}
            for key, args in requests.items():
                page = chromium.new_page()
                page.goto(f'http://127.0.0.1:{server.server_port}/')
                results[key] = page.evaluate("async args => (await import('./probe.mjs')).run(args)", args)
                page.close()
            chromium.close()
            return results
        finally:
            server.shutdown()
