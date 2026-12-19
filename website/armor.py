"""Export First Light with the standard Mantis web player as the embeddable armor viewer."""
from pathlib import Path
import shutil
import subprocess

root = Path(__file__).resolve().parent.parent
out = root / 'website' / 'public' / 'armor'
shutil.rmtree(out, ignore_errors=True)
subprocess.run(['dotnet', 'src/Mantis.Cli/bin/Release/net10.0/mantis.dll', 'export', 'web',
                '--project', 'samples/FirstLight', '--out', str(out)], cwd=root, check=True)
