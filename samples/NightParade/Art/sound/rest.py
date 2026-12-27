#!/usr/bin/env python3
"""What one hears who stands still at a place. Reads the lists that "listen.cs -- X.wav rest:PLACE@HOUR 10 60" writes beside each X.wav.
Usage: rest.py X.txt [Y.txt ...]
Prints for each place its backgrounds and what happens in it, and then which places sound alike: 1 means that nobody could tell them apart."""
import collections, math, os, sys
from whole import load
OWN = ('foot', 'breath', 'cloth', 'bell', 'sniff', 'pant', 'paws')
def sums(rows):
    beds, cues = collections.Counter(), collections.Counter(); hour = len(rows)
    for r in rows:
        for k, (v, d) in r['beds'].items(): beds[k] += v * (1 if d is None else min(1, 6 / max(d, 1))) / hour
        for name, strength, d in r['cues']:
            if not name.startswith(OWN): cues[name] += 1
    return beds, cues
def alike(a, b):
    def vector(x): return {**{k: v for k, v in x[0].items() if v > .03}, **{k: min(.5, .16 * math.sqrt(n)) for k, n in x[1].items()}}
    a, b = vector(a), vector(b); dot = sum(a[k] * b[k] for k in a if k in b); return dot / (math.sqrt(sum(v * v for v in a.values()) * sum(v * v for v in b.values())) + 1e-9)
if __name__ == '__main__':
    all_ = {os.path.basename(p)[:-4]: sums(load(p)[9:70]) for p in sys.argv[1:]}
    for p in sys.argv[1:]:
        name = os.path.basename(p)[:-4]; rows = load(p)[9:70]; beds, cues = all_[name]; mean = 10 * math.log10(sum(10 ** (r['mean'] / 10) for r in rows) / len(rows))
        print(f'{name:18} {mean:4.0f} dB |', ' '.join(f'{k[4:] if k.startswith("bed_") else k}:{v:.2f}' for k, v in beds.most_common(6) if v > .02), '|', ' '.join(f'{k}*{n}' for k, n in cues.most_common(9)))
    pairs = sorted(((alike(all_[a], all_[b]), a, b) for i, a in enumerate(all_) for b in list(all_)[i + 1:]), reverse=True); print('\nalike:')
    for v, a, b in pairs[:25]: print(f'{v:.2f}  {a}  {b}')
