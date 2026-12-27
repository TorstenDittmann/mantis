#!/usr/bin/env python3
"""What the sound of a whole game is like, read from the list that "listen.cs -- X.wav whole:shy" writes beside X.wav.
Usage: whole.py X.txt [X-music.txt X-ambience.txt X-effects.txt]  (the last three from the same game with --only)
Prints the longest empty stretches, what one hears most often (what a layer lets pass unheard does not count), the loudest moments, music against voices and music against music, and which beds lie over each other."""
import collections, re, sys

HEAD = 'sec hour weather place runs rival act mean tick peak voice beds cues'.split()
def load(path):
    rows = []
    for line in open(path, encoding='utf-8'):
        r = dict(zip(HEAD, line.rstrip('\n').split('\t'))); r.update(sec=int(r['sec']), mean=float(r['mean']), tick=float(r['tick']), peak=float(r['peak']))
        r['beds'] = {k: (float(v), int(d) if d else None) for k, v, d in re.findall(r'(\S+?):([\d.]+)(?:@(\d+))?(?= |$)', r['beds'])}
        r['cues'] = [(m[1], float(m[2]), float(m[3])) for m in (re.match(r'(.+?) ([\d.]+) at ([\d.]+) m', c) for c in r['cues'].split(';') if '(not heard)' not in c) if m]; rows.append(r)
    return rows
def at(s): return f'{s // 3600}:{s // 60 % 60:02}:{s % 60:02}'
def where(r): return f"{r['place']}{'/' + r['runs'] if r['runs'] else ''} {r['hour']} h {r['weather']} {r['act']}{' ' + r['rival'] if r['rival'] else ''}"
def runs(rows, test):
    begin = None
    for i, r in enumerate(rows + [None]):
        good = r is not None and test(r)
        if good and begin is None: begin = i
        if not good and begin is not None: yield begin, i; begin = None

OWN = re.compile(r'^(foot|step|brush|bell$|breath|foot-|cloth|paws|sniff|pant)')
if __name__ == '__main__':
    rows = load(sys.argv[1]); parts = {p.rsplit('-', 1)[1][:-4]: load(p) for p in sys.argv[2:]}; minutes = len(rows) / 60
    print(f'{at(len(rows))} long')
    print('\n== empty: no voice, no music, and nothing but one\'s own feet, own clothes and the dog')
    tune = lambda r: any(c[0].startswith('tune') for c in r['cues']) or any(k.startswith('tune') for k in r['beds'])
    empty = lambda r: not r['voice'] and not tune(r) and all(OWN.match(c[0]) for c in r['cues'])
    for a, b in sorted(runs(rows, empty), key=lambda x: x[0] - x[1])[:14]: print(f'{at(rows[a]["sec"])}  {b - a:4} s  {where(rows[a])}  beds {" ".join(rows[(a + b) // 2]["beds"])}')
    print('\n== heard most often: cues a minute, longest minute')
    count = collections.Counter(c[0] for r in rows for c in r['cues']); per = collections.defaultdict(collections.Counter)
    for r in rows:
        for c in r['cues']: per[c[0]][r['sec'] // 60] += 1
    for name, n in count.most_common(45): m, most = per[name].most_common(1)[0]; print(f'{name:20} {n:6}  {n / minutes:6.1f} a minute, {most:4} in minute {m // 60}:{m % 60:02}, in {len(per[name])} minutes')
    print('\n== loudest seconds (mean dB), one in ten seconds'); last = []
    for r in sorted(rows, key=lambda r: -r['mean']):
        if all(abs(r['sec'] - s) > 10 for s in last): last.append(r['sec']); print(f'{at(r["sec"])}  {r["mean"]:.0f} dB, peak {r["peak"]:.0f}  {where(r)}  {", ".join(c[0] for c in r["cues"])[:140]}')
        if len(last) == 25: break
    means = sorted(r['mean'] for r in rows); print('\nmean of a second: ' + ', '.join(f'{int(q * 100)}%: {means[int(q * (len(means) - 1))]:.0f}' for q in (.02, .1, .25, .5, .75, .9, .98)))
    print('\n== quietest stretches (mean below -58 dB)')
    for a, b in sorted(runs(rows, lambda r: r['mean'] < -58), key=lambda x: x[0] - x[1])[:10]: print(f'{at(rows[a]["sec"])}  {b - a} s  {where(rows[a])}')
    print('\n== most loops at once'); print(collections.Counter(len(r['beds']) for r in rows).most_common(12)); full = max(rows, key=lambda r: len(r['beds'])); print(at(full['sec']), where(full), full['beds'])
    pairs = collections.Counter()
    for r in rows:
        loud = sorted(k for k, (v, d) in r['beds'].items() if v * min(1, 4 / (d or 1)) > .12)
        for i, a in enumerate(loud):
            for b in loud[i + 1:]: pairs[a, b] += 1
    print('\n== loops that are both loud, in seconds'); print('\n'.join(f'{n:6}  {a} + {b}' for (a, b), n in pairs.most_common(40)))
    print('\n== music'); tunes = [(i, next(c[0] for c in r['cues'] if c[0].startswith('tune'))) for i, r in enumerate(rows) if any(c[0].startswith('tune') for c in r['cues'])]
    print(collections.Counter(name for _, name in tunes), f'{len(tunes) / minutes * 60:.0f} an hour')
    over = [(sum(bool(r['voice']) for r in rows[i:i + 16]), i, name) for i, name in tunes]; print(f'{sum(n > 3 for n, _, _ in over)} of {len(tunes)} have more than 3 s of a voice over them'); fights = [i for i, _ in tunes if any(r['rival'] for r in rows[i:i + 16])]
    for n, i, name in sorted(over, reverse=True)[:12]: print(at(i), n, 's', name, where(rows[i]), next((r['voice'] for r in rows[i:i + 16] if r['voice']), '')[:70])
    print('into a fight:', [at(i) for i in fights]); print('other loops with a tune:', collections.Counter(k for i, _ in tunes for k in {k for r in rows[i:i + 16] for k in r['beds'] if 'drum' in k or 'choir' in k or 'tune' in k}))
    print('\n== poorest minutes: how many different things are heard besides oneself, and which minutes follow each other with fewer than five')
    kinds = [len({c[0] for r in rows[m:m + 60] for c in r['cues'] if not OWN.match(c[0])}) + len({r['voice'] for r in rows[m:m + 60] if r['voice']}) for m in range(0, len(rows), 60)]; print(' '.join(map(str, kinds)))
    for a, b in sorted(runs([dict(n=n) for n in kinds], lambda r: r['n'] < 5), key=lambda x: x[0] - x[1])[:10]: print(at(a * 60), b - a, 'minutes', where(rows[a * 60]), '|', ' '.join(sorted({k for r in rows[a * 60:b * 60] for k in r['beds']})))
    if parts:
        print('\n== shares: how many dB each group lies below the whole, middle of all seconds')
        for name, p in parts.items(): d = sorted(b['mean'] - a['mean'] for a, b in zip(rows, p)); print(f'{name:9} {d[len(d) // 2]:.0f}  (10%: {d[len(d) // 10]:.0f}, 90%: {d[len(d) * 9 // 10]:.0f})')
