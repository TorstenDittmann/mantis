"""Compare CPU geometry reports through the project CLI and MCP without a display or GPU."""
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile


ROOT = Path(__file__).resolve().parents[1]
CLI = ROOT / 'src/Mantis.Cli/bin/Release/net11.0/mantis.dll'
GAME = """
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

public sealed class ProjectGame : Game
{
    private int _copies;
    public override string Title => "Triangle Study";
    public override Replay<GameInput> Replay { get; } = new([new(5, GameInput.Use)]);
    public override bool IsComplete => Tick >= 5;
    public override JsonObject State => new() { ["mesh"] = new JsonObject { ["copies"] = _copies } };
    protected override void OnReset() => _copies = Seed == 17 ? 2 : 1;
    protected override void OnTick(GameInput input) { if (input == GameInput.East) _copies++; }

    public override Scene Draw(bool is3D, float aspect, float yaw)
    {
        var scene = new Scene();
        Vertex V(float x, float y) => new(new(x, y, .5f), Vector3.UnitZ, Vector4.One, default);
        Vertex[] vertices = [V(-.5f, -.5f), V(.5f, -.5f), V(-.5f, .5f)];
        var single = new Instance(Matrix4x4.Identity, Vector4.One);
        var triangle = new Mesh(vertices, [0, 1, 2]);
        if (is3D && Tick == 1)
            scene.Add(new Mesh(vertices, [0, 0, 0]), [single]);
        else if (is3D && Tick == 2)
        {
            scene.Lighting = new Lighting();
            vertices[0] = vertices[0] with { Normal = new(float.NaN, 0, 0) };
            scene.Add(new Mesh(vertices, [0, 0, 0, 0, 1, 7])
            {
                Material = new(Vector4.One, 0, .5f),
                Maps = new SurfaceMaps(BaseColor: new TextureMap(null!)),
                Uv1 = new Vector2[3]
            }, [single]);
        }
        else if (is3D && Tick == 3)
            _copies++; // Deliberate violation of the read-only Draw contract.
        else if (is3D && Tick == 4)
            scene.Add(new Mesh(vertices, new uint[30_000]), Enumerable.Repeat(single, 2048).ToArray());
        else if (is3D && Tick == 5)
        {
            var small = single with { Model = Matrix4x4.CreateScale(1f/512) };
            scene.Add(triangle, Enumerable.Repeat(small, 40).ToArray());
            scene.Add(triangle, Enumerable.Repeat(small, 64).ToArray());
        }
        else
            scene.Add(triangle, Enumerable.Repeat(single, _copies).ToArray());
        return scene;
    }
}
"""


def exercise(work):
    game = work / 'Triangle Study'
    assets = game / 'Assets'
    assets.mkdir(parents=True)
    shutil.copyfile(ROOT / 'global.json', work / 'global.json')
    shutil.copyfile(ROOT / 'templates/game/Game.csproj', game / 'Game.csproj')
    (game / 'Game.cs').write_text(GAME, encoding='utf-8')
    manifest = assets / 'manifest.json'
    manifest.write_text('{}', encoding='utf-8')
    env = {k: v for k, v in os.environ.items() if k.upper() not in
           {'DISPLAY', 'WAYLAND_DISPLAY', 'MANTIS_ROOT', 'MANTISROOT', 'VK_DRIVER_FILES', 'VK_ICD_FILENAMES'}}
    env.update(MANTIS_ROOT=str(ROOT), DOTNET_NOLOGO='1', DOTNET_CLI_TELEMETRY_OPTOUT='1')

    def cli(command, *args, code=0, stdin=None):
        result = subprocess.run(['dotnet', CLI, command, '--project', game, *args], input=stdin,
                                cwd=work, env=env, text=True, capture_output=True, timeout=600)
        assert result.returncode == code, (command, args, result.returncode, result.stdout, result.stderr)
        if code == 2:
            assert not result.stdout.strip() and result.stderr.strip(), result
            return result.stderr
        return result.stdout

    def mcp(name='audit', *, error=False, **args):
        requests = [
            dict(id=1, method='initialize', params=dict(protocolVersion='2025-06-18', capabilities={},
                                                       clientInfo=dict(name='audit-smoke', version='1'))),
            dict(method='notifications/initialized', params={}),
            dict(id=2, method='tools/list'),
            dict(id=3, method='tools/call', params=dict(name=name, arguments=dict(noBuild=True, **args))),
        ]
        text = ''.join(json.dumps(dict(jsonrpc='2.0', **p)) + '\n' for p in requests)
        replies = [json.loads(line) for line in cli('mcp', stdin=text).splitlines()]
        assert [p['id'] for p in replies] == [1, 2, 3] and all('result' in p for p in replies), replies
        tool, = (t for t in replies[1]['result']['tools'] if t['name'] == 'audit')
        spec = tool['inputSchema']
        assert {'view', 'tick', 'seed', 'width', 'height', 'runId', 'noBuild'} <= spec['properties'].keys()
        assert not spec['required'] and not spec['additionalProperties']
        result = replies[2]['result']
        assert result['isError'] is error, result
        content = result['content'][0]['text']
        if error:
            return content
        assert result['structuredContent'] == json.loads(content), result
        return result['structuredContent']

    def audit(*args, code=0):
        result = cli('audit', '--no-build', *args, code=code)
        return result if code == 2 else json.loads(result)

    first = json.loads(cli('audit'))
    assert mcp() == first
    assert first['scenario'] == 'Triangle Study' and first['build'] and first['runId'] is None
    assert (first['tick'], first['seed'], first['view'], first['width'], first['height']) == (0, 0, '3d', 1280, 720)
    report = first['audit']
    assert report['width'] == 1280 and report['height'] == 720
    assert report['batchCount'] == report['inspectedDraws'] == report['triangles'] == report['fullyVisibleTriangles'] == 1
    assert report['bytes'] == 3 * 48 + 3 * 4 + 80 and report['projectedPixels'] == 1280 * 720 / 8
    assert not (report['issues'] or report['subpixelTriangles'] or report['truncated'] or report['incomplete'])
    assert not (game / 'obj/mantis/desktop').exists()

    def issues(tick, code, expected):
        result = audit('--tick', str(tick), code=code)
        other = mcp(tick=tick, error=code == 1)
        assert result == (json.loads(other) if code == 1 else other), result
        report = result['audit']
        assert {(i['code'], i['severity'], i['draw'], i['index']) for i in report['issues']} == expected, report
        assert all(i['message'].strip() and i['fix'].strip() for i in report['issues'])
        assert report['errors'] == sum(item[1] == 'error' for item in expected)
        assert report['warnings'] == len(expected) - report['errors']
        return report

    warning = ('degenerateTriangle', 'warning', 0, 0)
    assert not issues(1, 0, {warning})['incomplete']
    issues(2, 1, {warning, ('invalidTexture', 'error', 0, 0), ('invalidNormal', 'error', 0, 0),
                  ('invalidIndex', 'error', 0, 5)})
    assert issues(4, 1, {('scanLimit', 'warning', 0, None)})['incomplete']
    dense = issues(5, 0, set())
    assert dense['triangles'] == dense['subpixelTriangles'] == 104
    assert [row['draw'] for row in dense['candidates']] == [1, 0]
    assert all(row['fix'] for row in dense['candidates'])
    assert dense['bytes'] == 3 * 48 + 3 * 4 + 104 * 80
    assert not mcp(tick=5, width=2048, height=2048)['audit']['candidates']

    # The seed selects two copies. Only the recorded east input adds the third.
    options = dict(view='2d', tick=2, width=640, height=360)
    flags = ['--view', '2d', '--tick', '2', '--width', '640', '--height', '360']
    seeded = mcp(seed=17, **options)
    assert seeded == audit(*flags, '--seed', '17') and seeded['audit']['triangles'] == 2
    (game / 'east.json').write_text('[{"tick":2,"input":"east"}]', encoding='utf-8')
    for segmented in (False, True):
        run = mcp('run', seed=17, replay='east.json', verify=True, until=5, expectComplete=True, segmented=segmented)
        rid = run['runId']
        assert run['verified'] and run['build'] == first['build']
        trace = game / 'artifacts/agent/runs' / (rid + ('.segments' if segmented else '.json'))
        recorded = mcp(runId=rid, **options)
        assert recorded == audit(*flags, '--from', trace)
        assert recorded['runId'] == rid and recorded['seed'] == 17 and recorded['build'] == first['build']
        assert all(recorded[key] == value for key, value in options.items())
        assert recorded['audit']['draws'][0]['instances'] == 3
        assert recorded['audit']['projectedPixels'] == 3 * 640 * 360 / 8
        if not segmented:
            assert 'seed' in mcp(runId=rid, seed=17, error=True)
            assert 'tick 5' in mcp(runId=rid, tick=6, error=True)
            # A corrupt later tick must fail even when auditing an earlier frame.
            data = json.loads(trace.read_bytes())
            data['frames'][3]['state']['mesh']['copies'] = 99
            bad = work / 'tampered.json'
            bad.write_text(json.dumps(data), encoding='utf-8')
            assert 'tick 3' in audit(*flags, '--from', bad, code=2)

    for flag, value in [('--tick', '-1'), ('--view', 'vr'), ('--width', '319'), ('--height', '4097')]:
        assert flag in audit(flag, value, code=2)
    assert 'tick 5' in audit('--tick', '6', code=2)
    assert 'Draw changed' in audit('--tick', '3', code=2)
    assert 'Draw changed' in mcp(tick=3, error=True)
    assert 'identifier' in mcp(runId='../east.json', error=True)
    manifest.write_text('{"atlas":"missing.png"}', encoding='utf-8')
    assert 'missing.png' in cli('audit', code=2)
    assert 'missing.png' in mcp(error=True)
    print('Verified headless CLI/MCP geometry reports, diagnostic severity, seeded frames and both trace formats.')


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Enable Python assertions to run the audit smoke test.')
    with tempfile.TemporaryDirectory(prefix='mantis audit ') as tmp:
        exercise(Path(tmp).resolve())
