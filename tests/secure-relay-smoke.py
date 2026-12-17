"""Exercise TLS 1.3 with temporary test certificates and loopback-only peers."""
import json
from pathlib import Path
import subprocess

ROOT = Path(__file__).resolve().parents[1]
PROJECT = ROOT / 'samples/SecureRelay'


def main():
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    subprocess.run(['dotnet', 'build', PROJECT, '-c', 'Release', '-m:1', '--nologo'], check=True, timeout=300)
    relay = PROJECT / 'bin/Release/net10.0/SecureRelay.dll'
    result = json.loads(subprocess.check_output(['dotnet', relay], cwd=ROOT, timeout=150))
    assert set(result['rejected']) == {
        'anonymous', 'foreign-ca', 'not-granted', 'occupied-slot', 'server-name',
        'alpn', 'version', 'build', 'snapshot-budget', 'session-limit'
    }, result
    denied = result['denied']['Inputs']
    assert denied['Accepted'] == denied['Queued'] == 0, result
    assert denied['TooEarly'] == denied['Invalid'] == denied['WrongPeer'] == 1, result
    inputs = result['final']['Inputs']
    assert inputs['Accepted'] == inputs['Duplicate'] == inputs['PeakQueued'] == inputs['Capacity'] == 4, result
    assert inputs['Queued'] == 0 and result['score'] == 4 and result['tick'] == 3, result
    for field in ('sessionLimit', 'admissionLimit', 'rateLimit', 'handshakeTimeout', 'frameTimeout', 'lifetimeLimit'):
        assert result[field] > 0, result
    print('SecureRelay passed. Invalid and unauthorized requests queued no input. Four valid commands scored four.')


if __name__ == '__main__':
    main()
