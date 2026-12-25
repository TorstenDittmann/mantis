"""Cut the recordings that ASSETS.md lists into the clips of the game: python3 sound.py RECORDINGS OUT

RECORDINGS holds the .wav files of the Internet Archive with their own names, without their folders. The snow, the stones,
the flag and the mountain wind come from the clips of Expedition next door. Needs numpy, scipy and ffmpeg."""
import glob, os, subprocess, sys
import numpy as np
from scipy.ndimage import gaussian_filter1d
from scipy.signal import butter, sosfiltfilt

RATE = 44100
source, out = sys.argv[1:3]
beside = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Expedition/Assets/Sound')
chance = np.random.default_rng(558)


def read(path, low, high):
    raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', 'file:' + path, '-ac', '1', '-ar', str(RATE), '-f', 'f32le', '-'], capture_output=True, check=True).stdout
    return sosfiltfilt(butter(2, [low, high], 'band', fs=RATE, output='sos'), np.frombuffer(raw, np.float32).astype(float))


def load(name, start, end, low=40, high=14000):
    path = [f for f in glob.glob(source + '/*.wav') if os.path.basename(f).replace(' ', '_').startswith(name)]
    assert len(path) == 1, (name, path)
    return read(path[0], low, high)[int(start * RATE):int(end * RATE)]


def loudness(x):
    return np.sqrt(np.mean(x * x))


def save(name, x, quality):
    # Nothing goes over the top, and quiet parts stay as they are.
    x = np.where(np.abs(x) > .7, np.sign(x) * (.7 + .25 * np.tanh((np.abs(x) - .7) / .25)), x)
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'f32le', '-ar', str(RATE), '-ac', '1', '-i', '-', '-map_metadata', '-1', '-fflags', '+bitexact', '-flags:a', '+bitexact', '-c:a', 'libvorbis', '-q:a', str(quality),
                    f'{out}/{name}.ogg'], input=x.astype(np.float32).tobytes(), check=True)
    print(f'{name:9} {len(x) / RATE:6.2f} s  {20 * np.log10(loudness(x)):6.1f} dB  peak {np.abs(x).max():.2f}')


def even(take, share, width=60):
    """Take `share` of the slow rise and fall out."""
    step = RATE // 50
    coarse = (take[:len(take) // step * step].reshape(-1, step) ** 2).mean(1)
    slow = np.interp(np.arange(len(take)) / step - .5, np.arange(len(coarse)), np.sqrt(gaussian_filter1d(coarse, width))) + 1e-6
    return take * (np.median(slow) / slow) ** share


def bed(name, take, level, share, fade=1.5, quality=3, tone=False):
    """A loop. Its end runs on under its own start. A `tone` meets itself where its beats agree."""
    take = even(take, share)
    n = int(fade * RATE)
    if tone:
        # Of all places near the end, take the one that sounds most like the start.
        head = take[:n]
        best = max(range(0, RATE // 4), key=lambda k: float(np.dot(head[::4], take[len(take) - n - k:len(take) - k][::4])))
        take = take[:len(take) - best]
        a = np.linspace(0, 1, n)
        up, down = a, 1 - a
    else:
        t = np.linspace(0, np.pi / 2, n)
        up, down = np.sin(t), np.cos(t)
    x = take[:-n].copy()
    x[:n] = x[:n] * up + take[-n:] * down
    save(name, x * 10 ** (level / 20) / loudness(x), quality)


def roll(name, takes, level, each, seconds=9, low=.75, high=1.3):
    """What a tire makes of steps: many short pieces of them, one over the other, around a loop."""
    length = int(seconds * RATE)
    x = np.zeros(length)
    for i in range(int(seconds * each)):
        take = takes[chance.integers(len(takes))]
        size = int(RATE * chance.uniform(.1, .22))
        pitch = chance.uniform(low, high)
        start = chance.uniform(0, max(1, len(take) - size * pitch - 1))
        piece = np.interp(start + np.arange(size) * pitch, np.arange(len(take)), take, right=0)
        piece *= np.sin(np.linspace(0, np.pi, size)) ** 1.5 * chance.uniform(.4, 1) / (loudness(piece) + .02)
        at = int((i + chance.uniform(0, 1)) / each * RATE)
        np.add.at(x, (at + np.arange(size)) % length, piece)
    save(name, x * 10 ** (level / 20) / loudness(x), 3)


def cut(name, take, level, attack=.006, release=.08):
    x = take.copy()
    a, r = int(attack * RATE), int(release * RATE)
    x[:a] *= np.linspace(0, 1, a)
    x[-r:] *= np.linspace(1, 0, r) ** 2
    loudest = np.sqrt(np.convolve(x * x, np.ones(1323) / 1323, 'same').max())
    save(name, x * 10 ** (level / 20) / loudest, 4)


os.makedirs(out, exist_ok=True)
bed('idle', load('R19-48', 24, 36), -20, .8, .5, tone=True)
bed('pull', load('R20-30', 29, 38), -19, .9, .5, tone=True)
bed('work', load('R03-32', 17, 29), -19, .9, .5, tone=True)
bed('rattle', load('METLMvmt_Fender', 2, 22, 90), -23, .3, 1)
bed('spin', load('VEHSkid_Car_skid_on_dirt', .35, 5.3, 60), -20, 1, .8)
bed('desert', load('WIND_Gusty_desert', .2, 21.4, 45), -20, .4)
bed('pass', read(f'{beside}/wind0.ogg', 45, 14000), -20, .3)
bed('whistle', read(f'{beside}/whistle.ogg', 160, 14000), -22, .2)
bed('scarf', read(f'{beside}/flag.ogg', 90, 14000), -21, .2)
dug = [(.62, 1.15), (3.05, 3.5), (5.55, 6.15), (7.85, 8.35), (10.05, 11.05), (12.95, 13.5), (15.3, 15.85), (17.4, 18.4), (22.6, 23.2)]
roll('sand', [load('R08-57', a, b, 70, 7000) for a, b in dug] + [load('DIRTMvmt', .8, 3.5, 70, 7000) * 4], -21, 60, low=.5, high=.95)
roll('crust', [read(f'{beside}/gravel{i}.ogg', 60, 11000) for i in range(8)], -21, 26, low=.6, high=1.1)
roll('snow', [read(f'{beside}/snow{i}.ogg', 60, 11000) for i in range(8)], -20, 34, low=.6, high=1.05)
for i, (a, b) in enumerate(dug[:4] + dug[5:7] + dug[8:]):
    cut(f'shovel{i}', load('R08-57', a, b + .1, 60), -17, release=.15)
for i, (a, b) in enumerate([(2.66, 3.3), (3.36, 4.0), (12.0, 12.7)]):
    cut(f'thud{i}', load('R28-55', a, b, 35, 6000) + .5 * load('METLMvmt_Fender', 2.2 + i * 2.1, 2.2 + i * 2.1 + b - a + .001, 90)[:int(b * RATE) - int(a * RATE)], -14, release=.25)
for i, (a, b) in enumerate([(5.2, 6.1), (7.6, 8.4), (21.25, 22.1)]):
    cut(f'lever{i}', load('VEHMisc_Car_gear', a, b, 70), -19, release=.2)
cut('out', load('R18-50', .12, 4.0, 120), -21, .03, .9)
cut('in', load('R18-50', 4.35, 8.5, 120), -21, .1, .4)
for i, (a, b) in enumerate([(.3, 1.3), (4.7, 6.7), (8.3, 9.8)]):
    cut(f'dog{i}', load('R29-56', a, b, 180, 9000), -18, .04, .3)
