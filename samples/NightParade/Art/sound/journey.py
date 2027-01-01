#!/usr/bin/env python3
"""The mix over a whole journey, from the lists that "listen.cs -- X.wav whole:hurried" writes with and without --only: does a blow stand out, is there ever only wind, when does music start, and does anything jump.
Usage: journey.py X   (reads X.txt, X-effects.txt, X-ambience.txt, X-music.txt; --all prints every finding)"""
import collections, math, sys
from whole import OWN, at, load, runs, where

name, every = sys.argv[1], '--all' in sys.argv; whole, fx, air, tune = (load(f'{name}{g}.txt') for g in ('', '-effects', '-ambience', '-music')); N = min(map(len, (whole, fx, air, tune))); most = 999 if every else 12
add = lambda *d: 10 * math.log10(sum(10 ** (x / 10) for x in d) + 1e-12)
print(f'{at(N)} long')

# A strike, a warning or a blow taken is a cue at less than 25 m while a foe is there. Its loudest sixtieth is held against everything that lies under it in that second.
WARNS = ('whistle', 'snarl', 'roar', 'whoosh', 'armour-hit', 'met-', 'heavy-', 'parry', 'guard', 'hurt', 'slam', 'swing', 'scream', 'growl', 'abbot', 'last-blow', 'ice-crack', 'ice-burst', 'stab', 'seized')
print('\n== fights: how far blows and warnings stand above loops, weather and music (dB)'); fights = []
for a, b in runs(whole[:N], lambda r: bool(r['rival'])):
    if b - a < 8: continue
    # A call needs a moment to swell, so it may be loudest in the second after.
    late = lambda i: i + 1 < N and any(c[0].startswith(('abbot-caw', 'roar', 'growl', 'whistle', 'scream')) for c in whole[i]['cues'])
    d = [(max(fx[i]['tick'], fx[i + 1]['tick'] if late(i) else -99) - add(air[i]['mean'], tune[i]['mean']), i, [c[0] for c in whole[i]['cues'] if c[0].startswith(WARNS) and c[2] < 25]) for i in range(a, b)]; d = [x for x in d if x[2]]
    if d: m = sorted(x[0] for x in d); fights.append((m[len(m) // 10], m[len(m) // 2], a, b, d))
for low, mid, a, b, d in sorted(fights)[:most]: w = min(d); print(f'{at(a)} {b - a:4} s  lowest tenth {low:4.0f}, middle {mid:4.0f}  under it {sorted(add(air[i]["mean"], tune[i]["mean"]) for i in range(a, b))[(b - a) // 2]:.0f}  {where(whole[a])} | worst {w[0]:.0f} at {at(w[1])}: {" ".join(w[2][:5])}')
bad = collections.Counter(c for *_, d in fights for m, i, cs in d if m < 6 for c in set(cs)); print(f'{len(fights)} fights, {sum(len(d) for *_, d in fights)} seconds with a strike or a warning, {sum(m < 6 for *_, d in fights for m, _, _ in d)} of them less than 6 dB above the rest:', dict(bad.most_common(12)))

WIND = ('bed_wind', 'bed_frost'); print('\n== only wind, longer than a minute (loops above .12, and not even a cue of one\'s own counts)')
alone = lambda i: not whole[i]['voice'] and tune[i]['mean'] < -70 and not any(not k.startswith(WIND) and v * min(1, 6 / (d or 1)) > .10 for k, (v, d) in whole[i]['beds'].items()) and all(OWN.match(c[0]) for c in whole[i]['cues'])
flags = [dict(x=alone(i)) for i in range(N)]; found = sorted(((b - a, a) for a, b in runs(flags, lambda r: r['x'])), reverse=True); print(f'{sum(n > 60 for n, _ in found)} stretches, longest {found[0][0]} s, {sum(n > 30 for n, _ in found)} longer than 30 s')
for n, a in found[:most]: print(f'{at(a)} {n:4} s  {where(whole[a])}')

print('\n== music: when it starts, how long after the last, and what had just happened'); last = -9999; gaps = []
WHY = {int(l.split(chr(9), 1)[0]): l.split('plays because: ')[1].split(';')[0].strip() for l in open(f'{name}.txt', encoding='utf-8') if 'plays because: ' in l}; first = whole[0]['sec']; WHY = {k - first: v for k, v in WHY.items()}
for i in range(N):
    for c in whole[i]['cues']:
        if c[0].startswith('tune'):
            p = whole[max(0, i - 60)]; r = whole[i]; gaps.append(i - last); print(f'{at(i)}  {c[0]:11} {WHY.get(i, ""):6} after {i - last if last >= 0 else 0:5} s  {where(r)}' + (f', a minute before in {p["place"]}' if p['place'] != r['place'] else '') + (f', a minute before {p["act"]}' if p['act'] != r['act'] else '') + ('' if p['weather'] == r['weather'] else f', {p["weather"]} before')); last = i
print('shortest pauses:', sorted(gaps)[:6])

print('\n== jumps: the loops and the weather, two seconds against the two after (more than 7 dB)'); J = []
for i in range(3, N - 3):
    a, b = add(air[i - 1]['mean'], air[i - 2]['mean']) - 3, add(air[i + 1]['mean'], air[i + 2]['mean']) - 3
    if abs(b - a) > 7 and max(a, b) > -50: J.append((abs(b - a), i, a, b))
keep = []
for j in sorted(J, reverse=True):
    if all(abs(j[1] - k[1]) > 5 for k in keep): keep.append(j)
print(len(keep), 'places')
for d, i, a, b in keep[:most * 3]: A, B = whole[i - 2]['beds'], whole[i + 2]['beds']; ch = sorted(((B.get(k, (0, 0))[0] - A.get(k, (0, 0))[0], k) for k in set(A) | set(B)), key=lambda x: -abs(x[0]))[:3]; print(f'{at(i)}  {a:.0f} to {b:.0f}  {where(whole[i])}  {" ".join(f"{k}{v:+.2f}" for v, k in ch)}  | {" ".join(c[0] for c in whole[i]["cues"])[:60]}')
