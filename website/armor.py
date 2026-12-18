"""Package the native browser sample as a standalone, embeddable scene."""
from pathlib import Path
from shutil import copytree
root = Path(__file__).resolve().parent
out = root/'public'/'armor'
copytree(root.parent/'samples/FirstLight/Web/bin/site',out, dirs_exist_ok=True)
js = next(out.glob('scene-*.js'))
source = js.read_text()
assert 'let time=0,boot=false' in source and 'function tick(now){' in source
source = source.replace('let time=0,boot=false','let time=13.43,boot=false').replace('zoom=0,seek=false;', 'zoom=0,seek=true;')
source = source.replace('function tick(now){', """let onscreen = true;
addEventListener('message', event => {
 if (event.source === parent && typeof event.data?.mantisVisible === 'boolean') {
   onscreen = event.data.mantisVisible;
   last = 0;
 }
});
function tick(now){
 if (!onscreen || document.hidden) {last=0;requestAnimationFrame(tick);return}""")
js.write_text(source)
