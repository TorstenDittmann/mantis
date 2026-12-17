"""Draw the same shrinking and sliding voxel window on SDL GPU and .NET WebAssembly."""
import functools
import http.server
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import threading

from playwright.sync_api import sync_playwright

ROOT = Path(__file__).resolve().parents[1]
WEB = ROOT / 'src/Mantis.Web'


class QuietHandler(http.server.SimpleHTTPRequestHandler):
    def log_message(self, *args):
        pass


def build(folder, web):
    folder.mkdir()
    shutil.copy(Path(__file__).with_name('geometry-fixture.cs'), folder / 'Program.cs')
    sdk = 'Microsoft.NET.Sdk.WebAssembly' if web else 'Microsoft.NET.Sdk'
    refs = '''<ProjectReference Include="$(MantisRoot)/src/Mantis.Rendering/Mantis.Rendering.csproj" />
    <Compile Include="$(MantisRoot)/src/Mantis.Web/WebRenderer.cs" Link="WebRenderer.cs" />''' if web else (
        '<ProjectReference Include="$(MantisRoot)/src/Mantis.Sdl/Mantis.Sdl.csproj" />')
    (folder / 'Probe.csproj').write_text(f'''<Project Sdk="{sdk}">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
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
  </PropertyGroup>
  <ItemGroup>{refs}</ItemGroup>
</Project>''')
    env = dict(os.environ, XDG_RUNTIME_DIR=str(folder.parent))
    # Resolve the pinned SDK from the repository, also when the runner has newer SDKs.
    subprocess.run(['dotnet', 'publish', folder / 'Probe.csproj', '-c', 'Release', '-o', folder / 'dist',
                    f'-p:MantisRoot={ROOT}', '--nologo', '--tl:off'], cwd=ROOT,
                   check=True, env=env, timeout=240)
    if not web:
        subprocess.run(['dotnet', 'dist/Probe.dll'], cwd=folder, check=True, env=env, timeout=90)
        print('Passed SDL streamed geometry', flush=True)
        return
    site = folder / 'dist/wwwroot'
    for name in ('webgl.js', 'lighting.js'):
        shutil.copy(WEB / 'wwwroot' / name, site)
    (site / 'index.html').write_text('''<!DOCTYPE html><canvas width="128" height="80"></canvas>
<script type="module">
import {dotnet} from './_framework/dotnet.js';
import {createRenderer} from './webgl.js';
const runtime = await dotnet.create();
const {Mantis} = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
const canvas = document.querySelector('canvas');
const stats = createRenderer(canvas, runtime, {});
const gl = canvas.getContext('webgl2');
let buffers = 0, vaos = 0;
for (const kind of ['Buffer', 'VertexArray']) {
    for (const operation of ['create', 'delete']) {
        const name = operation + kind;
        const original = gl[name].bind(gl);
        gl[name] = (...args) => {
            const count = operation === 'create' ? 1 : -1;
            if (kind === 'Buffer') buffers += count;
            else vaos += count;
            return original(...args);
        };
    }
}
runtime.setModuleImports('probe', {check(frame, count, bytes, uploaded, arrays) {
    if (buffers !== count || stats.geometryBuffers !== buffers || vaos !== arrays || stats.vertexArrays !== vaos ||
        stats.geometryBytes < bytes || stats.geometryBytes > bytes * 2 || uploaded !== stats.uploadedBytes ||
        gl.getError() !== gl.NO_ERROR) {
        throw Error(JSON.stringify({frame, buffers, count, bytes, uploaded, vaos, arrays, stats}));
    }
    stats.uploadedBytes = 0;
}});
Mantis.Probe.Program.Run();
window.passed = true;
</script>''')
    handler = functools.partial(QuietHandler, directory=site)
    with http.server.ThreadingHTTPServer(('127.0.0.1', 0), handler) as server:
        threading.Thread(target=server.serve_forever, daemon=True).start()
        try:
            with sync_playwright() as pw:
                browser = pw.chromium.launch(executable_path=os.environ.get('CHROMIUM_PATH'),
                                             args=['--enable-unsafe-swiftshader', '--use-angle=swiftshader'])
                page = browser.new_page()
                page.add_init_script("""
                    window.addEventListener('error', e => window.failure = e.message);
                    window.addEventListener('unhandledrejection', e => window.failure = String(e.reason));
                """)
                page.goto(f'http://127.0.0.1:{server.server_port}/', timeout=60000)
                page.wait_for_function('window.passed || window.failure', timeout=60000)
                assert page.evaluate('window.passed'), page.evaluate('window.failure')
                browser.close()
                print('Passed WebGL streamed geometry')
        finally:
            server.shutdown()


with tempfile.TemporaryDirectory(prefix='mantis-geometry-') as temp:
    build(Path(temp) / 'native', web=False)
    build(Path(temp) / 'browser', web=True)
