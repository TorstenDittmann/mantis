"""Fetch the CC0 recordings that sources.json names into a folder, for forge.cs. Usage: python3 tapes.py FOLDER"""
import concurrent.futures, hashlib, json, os, sys, time, urllib.parse, urllib.request

folder, here = sys.argv[1], os.path.dirname(os.path.abspath(__file__))
ROWS = 'https://datasets-server.huggingface.co/rows?'


def fetch(item):
    id, tape = item
    path = os.path.join(folder, id + '.flac')
    if not os.path.exists(path):
        ask = dict(dataset='benjamin-paine/freesound-laion-640k', config='default', split=tape['split'], offset=tape['row'], length=1)
        for wait in (0, 3, 10, 30):
            time.sleep(wait)
            try:
                row = json.load(urllib.request.urlopen(ROWS + urllib.parse.urlencode(ask), timeout=90))['rows'][0]['row']
                assert row['freesound_id'] == int(id) and row['license'] == 0, 'this row is another recording, or not CC0'
                data = urllib.request.urlopen(row['audio'][0]['src'], timeout=180).read()
                break
            except OSError as e:
                error = e
        else:
            return f'{id}: {error}'
        open(path, 'wb').write(data)
    json.dump(tape, open(os.path.join(folder, id + '.json'), 'w'))
    if hashlib.sha256(open(path, 'rb').read()).hexdigest() != tape['sha256']:
        return f'{id}: is not the file it was'


os.makedirs(folder, exist_ok=True)
tapes = json.load(open(os.path.join(here, 'sources.json')))
with concurrent.futures.ThreadPoolExecutor(4) as pool:
    bad = [line for line in pool.map(fetch, tapes.items()) if line]
print('\n'.join(bad + [f'{len(tapes) - len(bad)} of {len(tapes)} recordings']))
sys.exit(bool(bad))
