"""Cut the recordings that ASSETS.md lists into the clips of the game: python3 sound.py RECORDINGS OUT

RECORDINGS holds each one as its number on Freesound with .ogg. Needs numpy, scipy and ffmpeg."""
import os, subprocess, sys
import numpy as np
from scipy.ndimage import gaussian_filter1d
from scipy.signal import butter, sosfiltfilt

RATE = 44100
source, out = sys.argv[1:3]


def load(name, start, end, low, high=15000):
    raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', f'{source}/{name}.ogg', '-ac', '1', '-ar', str(RATE), '-f', 'f32le', '-'], capture_output=True, check=True).stdout
    x = np.frombuffer(raw, np.float32).astype(float)
    x = sosfiltfilt(butter(2, [low, high], 'band', fs=RATE, output='sos'), x)
    return x[int(start * RATE):int(end * RATE)]


def loudness(x):
    return np.sqrt(np.mean(x * x))


def save(name, x, quality):
    # Nothing goes over the top, and quiet parts stay as they are.
    x = np.where(np.abs(x) > .7, np.sign(x) * (.7 + .25 * np.tanh((np.abs(x) - .7) / .25)), x)
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'f32le', '-ar', str(RATE), '-ac', '1', '-i', '-', '-map_metadata', '-1', '-fflags', '+bitexact', '-flags:a', '+bitexact', '-c:a', 'libvorbis', '-q:a', str(quality),
                    f'{out}/{name}.ogg'], input=x.astype(np.float32).tobytes(), check=True)
    print(f'{name:9} {len(x) / RATE:6.2f} s  {20 * np.log10(loudness(x)):6.1f} dB  peak {np.abs(x).max():.2f}')


def bed(name, take, level, even, fade=1.5, quality=3):
    """A loop. Its end runs on under its own start. `even` of the slow rise and fall of the take is taken out."""
    step = RATE // 50
    coarse = (take[:len(take) // step * step].reshape(-1, step) ** 2).mean(1)
    slow = np.interp(np.arange(len(take)) / step - .5, np.arange(len(coarse)), np.sqrt(gaussian_filter1d(coarse, 60))) + 1e-6
    take = take * (np.median(slow) / slow) ** even
    n = int(fade * RATE)
    t = np.linspace(0, np.pi / 2, n)
    x = take[:-n].copy()
    x[:n] = x[:n] * np.sin(t) + take[-n:] * np.cos(t)
    save(name, x * 10 ** (level / 20) / loudness(x), quality)


def cut(name, take, level, attack=.006, release=.08):
    x = take.copy()
    a, r = int(attack * RATE), int(release * RATE)
    x[:a] *= np.linspace(0, 1, a)
    x[-r:] *= np.linspace(1, 0, r) ** 2
    loudest = np.sqrt(np.convolve(x * x, np.ones(1323) / 1323, 'same').max())
    save(name, x * 10 ** (level / 20) / loudest, 4)


os.makedirs(out, exist_ok=True)
bed('wind0', load('454092', 126, 148, 45), -19, .6)
bed('wind1', load('454092', 147, 169, 45), -19, .6)
bed('whistle', load('875997', 2, 38, 160), -21, .3)
bed('coat', load('701647', .8, 12.6, 90), -21, .2, .6)
bed('flag', load('154794', 8, 26, 70), -20, .2)
for i, (a, b) in enumerate([(.27, .60), (.90, 1.22), (1.56, 1.88), (3.34, 3.64), (4.04, 4.40), (4.72, 5.08), (5.72, 6.14), (8.08, 8.52)]):
    cut(f'snow{i}', load('842553', a, b, 70), -17)
for i, a in enumerate([38.66, 39.92, 41.18, 43.44, 44.48, 47.14, 48.42, 50.66]):
    cut(f'gravel{i}', load('556002', a, a + .42, 60), -17, release=.2)
for i, (a, b) in enumerate([(.08, .36), (.45, .75), (.98, 1.36)]):
    cut(f'grip{i}', load('667283', a, b, 120, 9000), -20, .02, .14)
for i, (a, b) in enumerate([(.36, .80), (1.22, 1.75), (2.46, 2.95), (3.46, 4.0)]):
    cut(f'rope{i}', load('802697', a, b, 90), -18, .02, .16)
for i, a in enumerate([2.52, 5.02, 7.44]):
    cut(f'in{i}', load('240363', a, a + 1.02, 200, 9000), -20, .12, .25)
for i, a in enumerate([1.18, 3.70, 6.10]):
    cut(f'out{i}', load('240363', a, a + 1.12, 200, 9000), -20, .06, .45)
