"""Rebuild Threshold's original doorway, compare both exports in Blender, then test Mantis."""
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[1]
SAMPLE = ROOT / 'samples/Threshold'


def blender(script, *args):
    return subprocess.check_output(['blender', '-b', '-t', '2', '--factory-startup', '--python-exit-code', '1',
                                    '-P', script, '--', *args], cwd=script.parent, timeout=180,
                                   env=dict(os.environ, OPENBLAS_NUM_THREADS='1'), text=True)


with tempfile.TemporaryDirectory(prefix='mantis-blender-') as directory:
    target = Path(directory)
    script = target / 'create_door.py'
    shutil.copyfile(SAMPLE / 'Art' / script.name, script)
    blender(script, '--no-preview')
    logs = blender(ROOT / 'tests/courtyard-reference.py', target)
    actual, = [json.loads(line) for line in logs.splitlines() if line.startswith('{')]
    expected = json.loads((ROOT / 'tests/courtyard-reference.json').read_text())
    if actual != expected:
        raise SystemExit('Blender output differs from the reviewed reference. Compare the transforms, slots and images.')
    if (target / 'courtyard.glb').read_bytes() != (SAMPLE / 'Assets/courtyard.glb').read_bytes():
        raise SystemExit('Reference data agrees but GLB bytes differ. Use Blender 4.3.2 and glTF I/O 4.3.47.')
    subprocess.run(['dotnet', 'test', 'tests/Mantis.Tests', '-c', 'Release', '-m:1', '--filter',
                    'FullyQualifiedName~CourtyardTests'], cwd=ROOT, check=True, timeout=300,
                   env=dict(os.environ, MANTIS_BLENDER_EXPORT=directory))
    print('Matched both exports in Blender and Mantis, including all decoded pixels and the open pose.')
