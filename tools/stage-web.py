"""Stage an exported site under a unique path for CDNs that share caches across domains."""
import argparse
import hashlib
from pathlib import Path
import tempfile


def stage(source, output):
    if source.is_symlink() or not source.is_dir():
        raise ValueError('Expected a directory created by mantis export web.')
    if output.exists() or output.is_symlink() or output.resolve().is_relative_to(source.resolve()):
        raise ValueError('Choose a new directory outside the export.')
    entries = []
    digest = hashlib.sha256()
    # Only include known public files from an export, even if the directory has other neighbors.
    assets = ['index.html', 'main.js', 'style.css', 'webgpu.js', 'gpu.js', 'layout.js', 'commands.js',
              'MIT.txt', 'DOTNET.txt', 'THIRD-PARTY-NOTICES.txt']
    framework = source / '_framework'
    if framework.is_symlink() or not (framework / 'dotnet.js').is_file():
        raise ValueError('Missing .NET WebAssembly runtime.')
    assets.extend('_framework/' + f.name for f in sorted(framework.iterdir())
                  if f.suffix in {'.js', '.wasm', '.dat', '.json'})
    for name in assets:
        file = source / name
        if file.is_symlink() or not file.is_file():
            raise ValueError(f'Expected regular export file {name}')
        data = file.read_bytes()
        digest.update(name.encode() + b'\0' + hashlib.sha256(data).digest())
        entries.append((name, data))
    prefix = 'build-' + digest.hexdigest()[:24]
    html = entries[0][1].decode()
    if 'content="Mantis.Web"' not in html or 'src="./main.js"' not in html or 'href="./style.css"' not in html:
        raise ValueError('Unexpected Mantis entry page.')
    # Keep links, query strings and browser history at the root. ES module imports
    # resolve relative to their versioned parent, including the .NET boot manifest.
    html = html.replace('src="./main.js"', f'src="./{prefix}/main.js"')
    html = html.replace('href="./style.css"', f'href="./{prefix}/style.css"')
    output.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=output.parent) as tmp:
        site = Path(tmp) / 'site'
        (site / prefix / '_framework').mkdir(parents=True)
        (site / 'index.html').write_bytes(html.encode())
        for name, data in entries[1:]:
            (site / prefix / name).write_bytes(data)
        site.rename(output)
    print(output, prefix)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('source', type=Path)
    parser.add_argument('output', type=Path)
    args = parser.parse_args()
    stage(args.source, args.output)
