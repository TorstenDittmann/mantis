"""Builds Assets/Sounds from public-domain (CC0) recordings: layers, pitch, space, loops and the score.

    python Art/sounds.py SOURCES Assets/Sounds [name ...]

SOURCES holds clips of FSD50K, a set of Freesound recordings, named by their Freesound number. ASSETS.md lists them.
Needs numpy, scipy and ffmpeg.
"""
import os
import subprocess
import sys
import zlib

import numpy as np
from scipy import fft, signal
from scipy.io import wavfile

RATE = 48000
SOURCES, TARGET = sys.argv[1], sys.argv[2]
USED, KEPT = set(), {}

# Reading ---------------------------------------------------------------------------------------------------------------


def load(number, speed=1.0):
    """A recording as mono. Speed works like a tape: 0.5 is an octave down and twice as long."""
    USED.add(number)
    if (number, speed) not in KEPT:
        rate, data = wavfile.read(f"{SOURCES}/{number}.wav")
        data = data.astype(np.float64) / 32768
        data = data if data.ndim == 1 else data.mean(1)
        data = signal.sosfilt(signal.butter(2, 18, "high", fs=rate, output="sos"), data)
        KEPT[number, speed] = signal.resample(data, max(8, int(len(data) * RATE / (rate * speed))))
    return KEPT[number, speed]


def fade(x, rise=.004, fall=.08):
    a, b = min(len(x), int(rise * RATE)), min(len(x), int(fall * RATE))
    g = np.ones(len(x))
    g[:a] *= np.linspace(0, 1, a, False)
    if b:
        g[-b:] *= np.cos(np.linspace(0, np.pi / 2, b)) ** 2
    return x * (g if x.ndim == 1 else g[:, None])


def cut(number, start=0., length=99., speed=1.0, rise=.004, fall=.08):
    """Seconds start and length count in the recording, before speed changes them."""
    x = load(number, speed)
    a = int(start * RATE / speed)
    return peak(fade(x[a:a + int(length * RATE / speed)], rise, fall))


def hit(number, length=3., speed=1.0, nth=0, before=.008, fall=.4, gap=.25):
    """The nth loud onset of a recording and what follows it."""
    x = load(number, speed)
    size = int(.005 * RATE)
    level = np.abs(x[:len(x) // size * size]).reshape(-1, size).max(1)
    loud, starts, last = level.max() * .42, [], -9.
    for i, v in enumerate(level):
        at = i * size / RATE
        if v > loud and (i == 0 or level[i - 1] < v * .7) and at - last > gap / speed:
            starts.append(at)
        if v > loud:
            last = at
    at = starts[nth % len(starts)] if starts else level.argmax() * size / RATE
    a = max(0, int((at - before) * RATE))
    return peak(fade(x[a:a + int(length * RATE)], .002, min(length, len(x[a:]) / RATE) * fall))


# Shaping ---------------------------------------------------------------------------------------------------------------


def peak(x, to=1.0):
    return x * (to / max(np.abs(x).max(), 1e-9))


def level(x, rms=.1):
    return x * (rms / max(np.sqrt(np.mean(x ** 2)), 1e-9))


def low(x, hz, order=2):
    return signal.sosfilt(signal.butter(order, hz, "low", fs=RATE, output="sos"), x, axis=0)


def high(x, hz, order=2):
    return signal.sosfilt(signal.butter(order, hz, "high", fs=RATE, output="sos"), x, axis=0)


def tone(x, *points):
    """Gain in decibels at some frequencies, with straight lines between them on a scale of octaves."""
    n = fft.next_fast_len(len(x) + 4096)
    f = np.maximum(np.fft.rfftfreq(n, 1 / RATE), 1)
    gain = 10 ** (np.interp(np.log2(f), [np.log2(p[0]) for p in points], [p[1] for p in points]) / 20)
    return np.fft.irfft(np.fft.rfft(x, n, axis=0) * (gain if x.ndim == 1 else gain[:, None]), n, axis=0)[:len(x)]


def clean(x, quiet, amount=1.6):
    """Takes steady rain and hiss out, with a stretch of seconds that holds nothing else as the pattern."""
    f, t, z = signal.stft(x, RATE, nperseg=2048, noverlap=1536)
    a, b = (int(q * RATE / 512) for q in quiet)
    floor = np.sqrt(np.mean(np.abs(z[:, a:max(b, a + 4)]) ** 2, 1, keepdims=True)) * amount
    keep = np.clip(1 - (floor / np.maximum(np.abs(z), 1e-9)) ** 2, .02, 1)
    keep = signal.convolve2d(keep, np.ones((5, 5)) / 25, "same", "symm")
    return signal.istft(z * keep, RATE, nperseg=2048, noverlap=1536)[1][:len(x)]


def shape(x, *points):
    """Volume over time, from (second, gain) points."""
    g = np.interp(np.arange(len(x)) / RATE, [p[0] for p in points], [p[1] for p in points])
    return x * (g if x.ndim == 1 else g[:, None])


def falls(x, *points):
    """The same in decibels. Loudness that falls soon after a blow makes room for the next one."""
    g = 10 ** (np.interp(np.arange(len(x)) / RATE, [p[0] for p in points], [p[1] for p in points]) / 20)
    return x * (g if x.ndim == 1 else g[:, None])


def die(x, seconds, rise=0.):
    """Falls by 60 dB in this time after a rise."""
    t = np.arange(len(x)) / RATE
    g = np.exp(-6.9 * t / seconds) * (np.minimum(1, t / rise) if rise else 1)
    return x * (g if x.ndim == 1 else g[:, None])


def warm(x, drive=1.0):
    """Rounds the peaks like tape, so that the body gets louder."""
    return np.tanh(x * drive) / np.tanh(drive)


def sub(seconds, start, end, decay, bend=9.):
    """The part of a heavy blow that is felt more than heard. No recording at hand goes this low."""
    t = np.arange(int(seconds * RATE)) / RATE
    phase = np.cumsum(end + (start - end) * np.exp(-t * bend)) / RATE
    return fade(np.sin(2 * np.pi * phase) * np.exp(-t * decay) * np.minimum(1, t * 260), 0, .1)


def seeded(name):
    return np.random.default_rng(zlib.crc32(name.encode()))


def spread(x, seed, width=1.0, start=.0):
    """Two ears from one recording: all but the lowest tones and the first moment reach them with other phases."""
    rng = np.random.default_rng(seed)
    n = fft.next_fast_len(len(x) + RATE // 4)
    f = np.fft.rfftfreq(n, 1 / RATE)
    z = np.fft.rfft(x, n)
    ears = []
    knots = np.geomspace(90, 20000, 260)
    for ear in range(2):
        delay = np.cumsum(rng.uniform(-1, 1, len(knots))) * .9
        delay -= np.linspace(delay[0], delay[-1], len(knots))
        phase = np.interp(np.log(np.maximum(f, 1)), np.log(knots), delay * 1.0) * width * np.clip((f - 90) / 260, 0, 1)
        ears.append(np.fft.irfft(z * np.exp(1j * phase), n)[:len(x)])
    out = np.stack(ears, 1)
    if start:
        k = np.clip(np.arange(len(x)) / (start * RATE), 0, 1)[:, None]
        out = out * np.sqrt(k) + x[:, None] * np.sqrt(1 - k)
    return out


class Mix:
    """Two channels that sounds are laid into."""

    def __init__(self, seconds, wrap=False):
        self.x, self.wrap = np.zeros((int(seconds * RATE), 2)), wrap

    def add(self, x, at=0., gain=1., pan=0.):
        if x.ndim == 1:
            angle = (pan + 1) * np.pi / 4
            x = np.stack([x * np.cos(angle), x * np.sin(angle)], 1) * 1.2
        a = int(at * RATE)
        if self.wrap:
            for i in range(0, len(x), len(self.x)):
                part = x[i:i + len(self.x)]
                where = (a + i + np.arange(len(part))) % len(self.x)
                np.add.at(self.x, where, part * gain)
        else:
            x = x[:max(0, len(self.x) - a)]
            self.x[a:a + len(x)] += x * gain
        return self

    def room(self, kind, wet):
        """Adds the echo of a place."""
        seconds, bright, early, hump = {"bridge": (.38, 4200, .004, 0), "sea": (1.5, 2200, .05, 0), "hold": (2.1, 700, .02, 1), "hall": (3.4, 5200, .025, 0)}[kind]
        rng = np.random.default_rng(len(kind) * 7 + 3)
        n = int(seconds * RATE)
        t = np.arange(n) / RATE
        echo, common = np.zeros((n, 2)), low(rng.standard_normal(n), 160)
        phases = rng.uniform(0, 6, 5)
        for ear in range(2):
            noise = high(rng.standard_normal(n), 160) + common
            bands = [(low(noise, bright * .18), 1.), (high(low(noise, bright * .6), bright * .18), .72), (high(low(noise, bright), bright * .6), .45)]
            echo[:, ear] = sum(b * np.exp(-6.9 * t / (seconds * k)) for b, k in bands) * np.minimum(1, t / early)
            if hump:
                for hz, phase in zip((71, 96, 143, 188, 266), phases):
                    echo[:, ear] += .4 * np.sin(2 * np.pi * hz * (1 + .002 * ear) * t + phase) * np.exp(-t * 4.2)
        echo = high(echo, 40 if hump else 110)
        echo /= np.sqrt((echo ** 2).sum(0, keepdims=True))
        size = len(self.x) + n
        wide = np.fft.irfft(np.fft.rfft(self.x, size, axis=0) * np.fft.rfft(echo, size, axis=0), size, axis=0)
        if self.wrap:
            back = np.zeros_like(self.x)
            for i in range(0, size, len(self.x)):
                part = wide[i:i + len(self.x)]
                back[:len(part)] += part
            self.x += back * wet
        else:
            self.x += wide[:len(self.x)] * wet
        return self


def cloth(name, parts, seconds, grain=4., speed=1.0, wander=0.):
    """A loop without a seam or a rhythm: long overlapping pieces from good stretches of recordings, for one ear."""
    rng, n = seeded(name), int(seconds * RATE)
    count = max(2, round(seconds / grain * 2))
    hop = n // count
    size = hop * 2
    out = np.zeros(n)
    pool = []
    for number, a, b, gain, *rest in parts:
        x = load(number, speed * (rest[0] if rest else 1))
        k = 1 / (speed * (rest[0] if rest else 1))
        pool.append((level(x[int(a * k * RATE):int(b * k * RATE)], .1) * gain, gain))
    weights = np.array([g for _, g in pool])
    window = np.sin(np.pi * (np.arange(size) + .5) / size)
    order = []
    for g in range(count):
        choice = rng.choice(len(pool), p=weights / weights.sum()) if g % 2 else g // 2 % len(pool)
        order.append(choice)
    for g, choice in enumerate(order):
        x = pool[choice][0]
        if len(x) < size:
            # Short stretches run on backwards and forwards, which noise does not mind.
            x = np.tile(np.concatenate([x, x[::-1]]), size // (2 * len(x)) + 2)
        a = rng.integers(0, max(1, len(x) - size))
        where = (g * hop + np.arange(size)) % n
        out[where] += x[a:a + size] * window * (1 + wander * rng.uniform(-1, 1))
    return out


def bed(name, parts, seconds, grain=4., speed=1.0, wander=.0, center=150):
    """A loop for both ears. Low tones are the same in both, the rest is not."""
    a, b = cloth(name + "l", parts, seconds, grain, speed, wander), cloth(name + "r", parts, seconds, grain, speed, wander)
    def split(x):
        z = np.fft.rfft(x)
        f = np.fft.rfftfreq(len(x), 1 / RATE)
        k = 1 / (1 + (f / center) ** 4)
        return np.fft.irfft(z * k, len(x)), np.fft.irfft(z * (1 - k), len(x))
    (la, ha), (lb, hb) = split(a), split(b)
    both = (la + lb) * .7071
    return np.stack([both + ha, both + hb], 1)


def loop_tone(x, *points):
    """The same as tone for a loop, without an edge."""
    f = np.maximum(np.fft.rfftfreq(len(x), 1 / RATE), 1)
    gain = 10 ** (np.interp(np.log2(f), [np.log2(p[0]) for p in points], [p[1] for p in points]) / 20)
    return np.fft.irfft(np.fft.rfft(x, axis=0) * (gain if x.ndim == 1 else gain[:, None]), len(x), axis=0)


def swell(x, name, depth, slowest=2):
    """Gusts: slow waves of volume that fit the loop."""
    rng, t = seeded(name + "swell"), np.arange(len(x)) / len(x)
    g = sum(np.sin(2 * np.pi * (k * t + rng.uniform())) / (k - slowest + 1.5) for k in range(slowest, slowest + 5))
    g = np.exp(g / np.abs(g).max() * depth)
    return x * (g if x.ndim == 1 else g[:, None])


SOUNDS = {}


def sound(*names, mono=False, quality=4):
    def note(make):
        for i, name in enumerate(names):
            SOUNDS[name] = (make, i, mono, quality)
        return make
    return note


# The storm -------------------------------------------------------------------------------------------------------------


@sound("gale")
def gale(_):
    """The wind on deck: a weight that shoves, a roar, and edges that hiss."""
    n = 26
    body = loop_tone(bed("gale", [(162252, 0, 16, 1), (417998, 4, 13, .7), (256862, 2, 22, .8)], n, 5), (20, -7), (50, 0), (150, 2), (400, 3), (1200, 0), (8000, -6))
    roar = loop_tone(bed("roar", [(162415, .2, 7.6, 1, .8), (27738, 2, 6.4, .8, .8), (352421, 6, 15, .9)], n, 3.6), (60, -8), (200, 0), (900, 1), (3000, 0), (9000, -4))
    edge = loop_tone(bed("edge", [(240333, 1, 14, 1), (395105, 1, 18, .6)], n, 4), (300, -30), (1500, -8), (4000, 0), (12000, -3))
    m = Mix(n, True).add(swell(body, "a", .35), gain=1.2).add(swell(roar, "b", .65, 3), gain=.95).add(swell(edge, "c", .8, 3), gain=.20)
    return level(warm(m.x * 2.2), .14)


@sound("whistle")
def whistle(_):
    """Wind that sings in the wires and at the edges of the house."""
    n = 30
    a = loop_tone(bed("whistle", [(204347, .2, 14, 1), (182912, .5, 14, .8), (182900, 1, 8, .7), (327771, 3, 18, .8)], n, 5.5), (90, -30), (250, -8), (500, 0), (6000, 0))
    b = loop_tone(bed("wire", [(45642, .5, 10.5, 1, .8), (113173, .5, 10.5, .8, .7), (361414, .5, 18, .6, .7)], n, 6), (90, -30), (220, -6), (450, 0), (5000, -4))
    m = Mix(n, True).add(swell(a, "w", .7), gain=1).add(swell(b, "x", 1.1, 2), gain=.55).room("sea", .3)
    return level(m.x, .10)


@sound("windows")
def windows(_):
    """The storm as the bridge hears it: a gale that leans on the panes, recorded behind windows in a gale."""
    n = 32
    parts = [(182908, 0, 10, 1), (182900, 0, 8, 1), (182912, 0, 15, .8), (182905, 0, 5.2, 1), (182910, 0, 11, .8), (182923, 0, 4.4, 1), (182898, 0, 4.8, 1), (182907, 0, 4.8, .8)]
    a = bed("panes", parts, n, 4.5, .92)
    b = bed("weight", [(162252, 0, 16, 1, .8), (417998, 4, 13, .7, .8)], n, 6)
    m = Mix(n, True).add(swell(loop_tone(a, (22, -4), (60, 0), (200, 0), (900, 1), (5000, 2)), "p", .35), gain=1).add(loop_tone(b, (20, -6), (45, 0), (140, 0), (500, -14), (2000, -40)), gain=.8)
    return level(warm(m.x * 2), .13)


@sound("rain")
def rain(_):
    """Rain that the wind throws at the panes."""
    n = 22
    a = loop_tone(bed("rain", [(243774, 1, 19, 1), (420469, 2, 24, .8)], n, 4), (40, -18), (150, -8), (600, 4), (2500, 9), (9000, 9))
    b = loop_tone(bed("hail", [(178571, 2, 25, 1)], n, 4), (100, -40), (500, -10), (2500, 0), (12000, 0))
    m = Mix(n, True).add(swell(a, "r", .5, 3), gain=1).add(swell(b, "h", .9, 3), gain=.7)
    return level(m.x, .10)


@sound("sea")
def sea(_):
    """Water that breaks all around: surf on rocks after a storm, slowed down until the waves weigh enough."""
    n = 34
    a = bed("surf", [(222468, 0, 15, 1, .72), (82270, 0, 28, .9, .72), (380646, 0, 16.5, 1, .75)], n, 6.5, 1, .3)
    b = bed("break", [(376799, 0, 23, 1, .6), (418366, 0, 11, .7, .7), (399652, 0, 26, .9, .62)], n, 7, 1, .4)
    m = Mix(n, True).add(loop_tone(a, (25, -3), (60, 1), (300, 0), (2000, 1), (9000, 2)), gain=1).add(loop_tone(b, (25, 0), (3000, 2), (9000, 3)), gain=.8)
    return level(warm(m.x * 1.8), .13)


@sound("wall", mono=True)
def wall(_):
    """A mountain of water or a waterspout: a fall that never lands."""
    n = 16
    a = cloth("wall", [(379905, 1, 26, 1, .62), (44880, .5, 9.5, .8, .6)], n, 5)
    b = cloth("wallwind", [(151853, 1.5, 6.5, 1, .8), (162252, 0, 16, .8, .6)], n, 5)
    x = loop_tone(a, (22, 0), (50, 3), (150, 1), (700, 0), (4000, -2)) + .7 * loop_tone(b, (20, -4), (45, 3), (300, 0), (1000, -20))
    return level(warm(swell(x, "wall", .25) * 2), .15)


def tear(m, name, gain, seconds=.42):
    """The first moment of a close strike: the air rips open in many snaps that run into each other."""
    rng = seeded(name)
    for j in range(22):
        t = 0 if j == 0 else seconds * rng.random() ** 1.6
        x = die(high(hit([336005, 186907, 268552][j % 3], .9, rng.uniform(.75, 1.5)), 700 if j else 260), .55 if j == 0 else rng.uniform(.10, .35))
        m.add(x, t, gain * (1 if j == 0 else rng.uniform(.3, .85) * (1 - .5 * t / seconds)), 0 if j == 0 else rng.uniform(-.8, .8))


@sound("crack-1", "crack-2", "crack-3", "crack-4", "crack-5")
def crack(i):
    """A strike close by. It tears first, then it hits, then the whole sky rolls."""
    first, second = [((22033, .85, 9, 1), (128343, 0, 11, .9)), ((186907, 5.2, 11, 1), (195738, .3, 7, .9)), ((2689, .45, 11, 1), (253953, .8, 11, .9)),
                     ((243778, .95, 12, 1), (424136, .1, 11, .9)), ((336314, 1.9, 9, .92), (361772, 8.1, 10, .9))][i]
    m = Mix(9.5)
    def strike(number, start, length, speed):
        return cut(number, start, length, speed, .002, 3)
    front = strike(*first)
    m.add(spread(tone(front, (30, 2), (80, 3), (400, 0), (2500, 5), (9000, 8)), 11 + i, 1, .25), 0, .85)
    m.add(spread(tone(strike(*second), (30, 4), (120, 3), (1000, 0), (6000, 2)), 31 + i, 1.2, .3), .035, .62)
    tear(m, f"tear{i}", .95, [.42, .30, .55, .38, .48][i])
    m.add(low(hit(187767, 4, .5), 130), .05, .62).add(sub(2.6, 58, 27, 1.9, 5), .06, .45)
    m.room("sea", .30)
    return warm(peak(falls(tone(fade(m.x, .001, 3.2), (120, -1), (400, 0), (1500, 4), (6000, 8)), (0, 0), (.9, -2), (2, -7), (4, -13), (9.5, -26))) * 1.35)


@sound("crash-1", "crash-2", "crash-3", "crash-4")
def crash(i):
    """A strike a kilometer away: the crack is dull, and the rest arrives from many sides."""
    number, start, length, second, at = [(191992, 1.5, 15, 38244, 1), (328391, 7.3, 14, 37299, .2), (242048, .5, 13, 325503, .2), (332543, 4.8, 12, 17057, 2.9)][i]
    m = Mix(11)
    m.add(spread(tone(cut(number, start, length, .92, .01, 4), (30, 4), (100, 3), (700, 0), (3000, -2), (9000, -5)), 51 + i, 1.3, .2), 0, .9)
    m.add(spread(tone(cut(second, at, 14, .85, .05, 4), (30, 3), (500, 0), (4000, -6)), 71 + i, 1.5), .35, .5)
    m.add(low(hit(187767, 4, .42), 100), .02, .5).add(sub(3, 44, 26, 1.5, 4), .02, .35).room("sea", .35)
    return warm(peak(falls(fade(m.x, .004, 4), (0, 0), (1.5, -2), (3.5, -9), (6, -15), (11, -28))) * 1.6)


@sound("roll-1", "roll-2", "roll-3", "roll-4")
def roll(i):
    """Thunder far away behind the rain. It has no beginning."""
    number, start, length, second, at = [(242015, 0, 17, 414064, .3), (194849, 2, 13, 243779, 2), (346275, .5, 18, 414064, 4.5), (38248, 3, 14, 243780, 1)][i]
    m = Mix(12)
    m.add(spread(tone(cut(number, start, length, .85, .5, 5), (28, 5), (90, 4), (300, 0), (900, -8), (3000, -24)), 91 + i, 1.6), 0, .9)
    m.add(spread(tone(cut(second, at, 14, .8, .8, 5), (28, 5), (120, 2), (500, -8), (2000, -30)), 111 + i, 1.6), .8, .7).room("sea", .3)
    return warm(peak(falls(fade(m.x, .3, 5), (0, 0), (3.5, 0), (6, -7), (12, -24))) * 1.4)


# Water against the ship ------------------------------------------------------------------------------------------------


def rush(name, seconds, *points, speed=.85, bright=0.):
    """Tons of water on the move, for both ears."""
    parts = [(379905, 1, 26, 1, speed), (44880, .3, 9.7, .8, speed), (45522, .1, 2.8, .6, speed)]
    x = bed(name, parts, seconds, 1.6)
    return shape(tone(x, (25, 1), (200, 0), (1500, 1 + bright), (5000, 4 + bright), (14000, 5 + bright)), *points) * 3.2


def rains(m, name, start, seconds, gain, count, speed=(.5, .9), thin=0.):
    """The water that went up comes down again in heaps, more and more scattered."""
    rng = seeded(name)
    for _ in range(count):
        t = start + seconds * rng.random() ** 1.3
        number, nth = [(417992, 0), (418417, 0), (417992, 1), (190092, 0), (250317, 0), (243519, 0), (9508, 0)][rng.integers(7)]
        k = rng.uniform(*speed)
        x = tone(hit(number, 2.2, k, nth, fall=.7), (40, -2), (150, 0), (3000, 2), (9000, 3))
        m.add(high(x, 60 + 700 * thin), t, gain * rng.uniform(.35, 1) * (1 - .6 * (t - start) / seconds), rng.uniform(-.9, .9))


@sound("slam-1", "slam-2", "slam-3", "slam-4")
def slam(i):
    """The bow falls into a wave, heard in the open: a blow, a wall of water that bursts, and tons that come down on deck."""
    n = 7.5
    m, name = Mix(n), f"slam{i}"
    k = [.62, .55, .70, .58][i]
    m.add(warm(low(hit(187767, 1.6, k * .9), 320), 2.5), 0, .95).add(sub(1.4, 62, 30, 3.4), 0, .55)
    m.add(warm(low(hit(400866, 2.4, k * .7, i), 700), 2), .0, .70).add(low(hit(209772, 2, k * .7), 1100), .02, .42)
    # The burst comes a moment after the blow, and the recording of a real one leads it.
    wave = [(376799, .2, 5), (376799, 18.6, 5), (399652, 14.3, 5), (399652, 1.6, 5)][i]
    lead = peak(tone(cut(*wave, .68, .03, 3), (30, 0), (100, 3), (1000, 2), (6000, 5)))
    m.add(spread(shape(lead, (0, .3), (.12, 1), (.9, .8), (2.5, .3), (n, .1)), 131 + i, 1.4), .06, 1.0)
    m.add(rush(name + "r", n, (0, 0), (.06, .2), (.20, 1), (.55, .55), (1.2, .22), (2.6, .08), (5, .02), (n, 0)), 0, .60)
    # What went up comes down in heaps.
    rains(m, name, .9, 2.8, .62, 17, (.45, .8))
    rains(m, name + "s", 1.5, 4.2, .30, 22, (.8, 1.25), 1)
    m.add(rush(name + "h", n, (0, 0), (.6, 0), (1.3, .22), (2, .14), (2.5, .20), (3.8, .07), (n, 0), speed=1.25, bright=5), 0, .24)
    m.room("sea", .22)
    return warm(peak(falls(fade(m.x, .001, 2.4), (0, 0), (1, -1), (2, -5), (4, -11), (7.5, -20))) * 1.25)


@sound("under-1", "under-2", "under-3", "under-4")
def under(i):
    """The same blow in the bridge: the whole hull booms, everything rattles, and she shivers."""
    n = 7.5
    m, name = Mix(n), f"under{i}"
    k = [.50, .44, .56, .47][i]
    # Drums of steel. Bent peaks give small speakers something to play.
    m.add(warm(low(hit(400866, 3, k, i + 1), 420), 3), 0, .85).add(warm(low(hit(209772, 2.1, k * 1.1), 620), 2), .015, .62).add(warm(low(hit(187767, 3, k), 190), 3), 0, .55)
    m.add(low(hit(48980, 1.4, .5, fall=.8), 900), .01, .34, .2).add(sub(1.8, 54, 28, 2.6), 0, .36)
    m.room("hold", .42)
    m.add(tone(low(rush(name, n, (0, 0), (.10, .5), (.45, 1), (1.4, .42), (3, .12), (n, 0), speed=.8), 900), (40, -8), (150, 0)), .1, .55)
    # The hull shivers from end to end, and what hangs on the walls answers.
    m.add(tone(cut(73257, [6.6, 9.1, 13.8, 16.4][i], 2.6, .46, .3, 1.5), (60, -12), (150, 0), (700, 3), (2500, -4)), .6, .44, [-.4, .5, .2, -.6][i])
    m.add(die(high(cut(189223, [2, 4.5, 6, 8][i], 2.2, .8, .03, 1), 300), 2.4), .04, .24, .5).add(die(high(cut(272421, [.2, 1.4, 2.4, 3.2][i], 1.5, .8, .01, .8), 700), 1.6), .07, .15, -.5)
    m.room("bridge", .22)
    return warm(peak(falls(tone(fade(m.x, .001, 2.4), (90, -4), (250, 0), (700, 8), (4000, 12)), (0, 0), (.35, -1), (1, -6), (2, -13), (4, -22), (7.5, -32))) * 1.35)


@sound("pane-1", "pane-2", "pane-3")
def pane(i):
    """Tons of spray hit the windows of the bridge and run down."""
    n = 5
    m, rng = Mix(n), seeded(f"pane{i}")
    m.add(warm(low(hit(400866, 1.2, .8, i), 600), 2), 0, .42).add(low(hit(334683, 1.2, .6), 700), .01, .25)
    for j in range(16):
        x = tone(hit([417992, 418417, 243519, 250317][j % 4], 1.8, rng.uniform(.62, 1.1), j // 4, fall=.7), (80, -10), (300, 0), (4000, 0), (12000, -4))
        t = 0 if j < 3 else 1.6 * rng.random() ** 1.7
        m.add(x, t, 1 if j < 3 else rng.uniform(.25, .7) * (1 - t / 2.4), [-.6, .1, .7][j] if j < 3 else rng.uniform(-.9, .9))
    m.add(shape(rush(f"pane{i}r", n, (0, 0), (.03, 1), (.35, .5), (1.2, .12), (2.4, 0), (n, 0), speed=1.3, bright=2), (0, 1), (n, 1)), 0, .42)
    m.add(shape(tone(bed(f"pane{i}", [(243774, 1, 19, 1), (178571, 2, 25, 1)], n, 1.2), (100, -16), (500, 0), (6000, 3)), (0, 0), (.05, 1), (.6, .8), (2, .35), (n, 0)), 0, 1.3)
    return warm(peak(fade(m.room("bridge", .2).x, .001, 2)) * 1.2)


@sound("slap-1", "slap-2", "slap-3", "slap-4")
def slap(i):
    """A wave runs into the side of the ship and climbs it."""
    n = 4
    m, name = Mix(n), f"slap{i}"
    wave = [(376799, 5.0, 3.5), (399652, 1.6, 3.5), (376799, 12.0, 3), (399652, 20.6, 4)][i]
    m.add(warm(low(hit(400866, 1.2, [.8, .7, .9, .75][i], i), 420), 2), 0, .55).add(low(cut(100400, [2, 7, 13, 20][i], 1.5, .6, .01, .8), 900), 0, .25)
    m.add(spread(tone(cut(*wave, .85, .03, 1.5), (40, 0), (120, 3), (6000, 4)), 191 + i, 1.2), .02, .9)
    m.add(rush(name, n, (0, 0), (.08, .8), (.4, .45), (1.2, .12), (n, 0), speed=1.1, bright=2), 0, .42)
    rains(m, name, .5, 1.8, .34, 9, (.7, 1.1), .4)
    return warm(peak(falls(fade(m.room("sea", .2).x, .001, 1.4), (0, 0), (.6, -1), (1.4, -6), (4, -18))) * 1.15)


@sound("sweep-1", "sweep-2")
def sweep(i):
    """A wave comes over the rail and over the captain: it hits, it covers the ears, and it runs off."""
    n = 7
    m, name = Mix(n), f"sweep{i}"
    m.add(low(hit(187767, 3, .7), 170), 0, .9).add(sub(1.3, 66, 30, 3), 0, .7).add(low(hit(400866, 2, .7, i), 500), 0, .5)
    m.add(spread(tone(cut(*[(376799, .2, 4.6), (399652, 14.3, 4.6)][i], .75, .02, 2), (30, 5), (400, 2), (6000, 4)), 151 + i, 1.4), 0, .9)
    m.add(rush(name, n, (0, 0), (.03, .9), (.25, .6), (1.3, .35), (1.45, .7), (2, .32), (3, .16), (5, .05), (n, 0), bright=2), 0, .85)
    rains(m, name, .1, 1.6, .7, 16, (.45, .8))
    # Under water for a moment: everything above goes, and bubbles stay.
    dull, k = low(m.x, 420), np.interp(np.arange(len(m.x)) / RATE, [0, .10, .22, .95, 1.35], [0, .2, 1, 1, 0])[:, None]
    m.x = m.x * (1 - k) + dull * k * 1.25
    m.add(shape(spread(level(cut(322314, 1, 3, .5, .1, .5), .2), 161, 1.5), (0, 0), (.2, 1), (1, .8), (1.6, 0)), .12, .7)
    rains(m, name + "b", 1.2, 3.6, .40, 26, (.7, 1.2), .6)
    m.add(shape(tone(bed(name + "d", [(395105, 1, 18, 1), (79873, .5, 6, .7)], n, 2), (100, -20), (500, 0), (9000, 2)), (0, 0), (1.2, 0), (2.2, 1), (4.5, .5), (n, 0)), 0, .9)
    return warm(peak(fade(m.x, .001, 2)) * 1.3)


@sound("splash-1", "splash-2", "splash-3")
def splash(i):
    """Thirty tons of steel fall into the sea."""
    n = 5
    m, name = Mix(n), f"splash{i}"
    k = [.42, .36, .48][i]
    m.add(low(hit(187767, 3, k * 1.2), 200), 0, .8).add(low(hit(209772, 2, k), 700), 0, .45).add(sub(1.1, 64, 31, 3.4), 0, .5)
    m.add(spread(tone(hit([9508, 190092, 250317][i], 4, k, fall=.6), (40, 4), (300, 2), (5000, 5)), 171 + i, 1.2), .01, .95)
    m.add(rush(name, n, (0, 0), (.08, .9), (.5, .8), (1.5, .32), (3, .08), (n, 0), speed=1, bright=2), 0, .62)
    rains(m, name, .6, 2.4, .45, 16, (.5, .9))
    return warm(peak(fade(m.room("sea", .2).x, .001, 1.8)) * 1.25)


# Steel and the ship ----------------------------------------------------------------------------------------------------


@sound("groan")
def groan(_):
    """Two hundred meters of steel that bend: a ship that groans in a harbour, a bow on a bass, a rubbed kettledrum, a tram in a curve, all slowed."""
    n = 44
    m, rng = Mix(n, True), seeded("groan")
    voices = [(73257, 6.4, 1.9, .50), (73257, 9.0, 1.6, .44), (73257, 13.6, 2.2, .52), (73257, 16.4, 2.0, .42), (47429, 1.2, 3, .40), (47429, 11, 2.5, .34), (47429, 17.6, 3, .38), (47429, 23, 2.5, .30),
              (24800, .1, 7, .50), (24800, 5.5, 4, .42), (417658, .2, 2, .22), (417658, 12, 5, .20), (172407, .3, 5, .16), (399453, .1, 3.2, .24)]
    t = 0.
    order = rng.permutation(len(voices))
    for j, v in enumerate(order):
        number, start, length, speed = voices[v]
        x = tone(cut(number, start, length, speed, .5, 1.4), (35, -22), (70, -8), (180, 0), (500, 5), (1500, 4), (3500, -8), (7000, -24))
        m.add(spread(level(x, .1), 181 + j, .9), t, rng.uniform(.6, 1.1))
        t += n / len(voices) * rng.uniform(.8, 1.2)
    m.room("hold", .30)
    return level(m.x, .08)


@sound("creak")
def creak(_):
    """Panels, frames and doors in the bridge that rub on each other when she leans."""
    n = 38
    m, rng = Mix(n, True), seeded("creak")
    voices = [(159645, .6, 1.4, .55), (159645, 1.9, .9, .5), (159645, 3.2, 1.3, .48), (159645, 4.3, 1.1, .6), (159645, 5.2, 1.5, .5), (265754, 1, 2, .6), (265754, 5, 2, .55), (265754, 9, 2, .6),
              (394673, 0, 1.6, .42), (394673, 4.6, 2, .36), (274085, .5, 1.1, .5), (274085, .5, 1.1, .38), (429130, .5, 1.5, .5), (429130, 3, 2, .45), (433749, 0, .8, .22), (109828, 0, .8, .22), (109831, 0, .7, .2)]
    t = 0.
    for j, v in enumerate(rng.permutation(np.repeat(np.arange(len(voices)), 2))):
        number, start, length, speed = voices[v]
        x = tone(cut(number, start, length, speed * rng.uniform(.88, 1.1), .03, .3), (90, -18), (220, 0), (1200, 0), (3500, -5), (9000, -14))
        m.add(level(x, .1), t, rng.uniform(.3, 1), rng.uniform(-.9, .9))
        t += n / (2 * len(voices)) * rng.uniform(.3, 1.7)
    m.room("bridge", .5)
    return level(m.x, .055)


@sound("rigging")
def rigging(_):
    """Lashing rods, chains and wires that beat on the containers."""
    n = 24
    m, rng = Mix(n, True), seeded("rigging")
    ropes = loop_tone(bed("slap", [(179906, 0, 9.9, 1, .8), (179900, 0, 11.5, .8, .8), (179904, 0, 10.4, .7, .8)], n, 4), (100, -30), (400, -8), (1500, 0), (9000, 0))
    m.add(np.tanh(level(ropes, .1) * 2.5) / 2.5, 0, .6)
    for j in range(34):
        number, nth = [(340493, j), (431156, 0), (189223, 0), (340583, j)][rng.integers(4)]
        x = tone(hit(number, 1.3, rng.uniform(.5, .85), nth, fall=.8), (100, -12), (500, 0), (3000, 0), (9000, -6))
        m.add(x, rng.uniform(0, n), rng.uniform(.03, .12), rng.uniform(-1, 1))
    return level(warm(m.room("sea", .3).x * 1.5), .06)


@sound("heli", mono=True)
def heli(_):
    """The helicopter of the coast guard: blades that beat the air, with the engine above them."""
    n = 12
    x = cloth("heli", [(187678, .1, 5.6, 1, .92), (187681, .1, 6.1, .8, .92)], n, 4)
    y = cloth("blades", [(184412, .1, 5.8, 1, .88)], n, 5.5)
    x = loop_tone(x, (25, 2), (60, 5), (200, 2), (1500, 0), (6000, 2)) + 1.1 * loop_tone(y, (25, 4), (80, 6), (300, 0), (3000, -3))
    t = np.arange(len(x)) / RATE
    # Four blades, eighteen times a second.
    return level(warm(x * (1 + .30 * np.sin(2 * np.pi * 18 * t)) * 2), .15)


@sound("hold")
def hold(_):
    """Water that runs from wall to wall in a steel hall, and drums that knock on each other."""
    n = 28
    m, rng = Mix(n, True), seeded("hold")
    for j in range(26):
        number, start, length = [(388014, 1.2, 2.4), (388014, 4.0, 2.6), (388014, 8.2, 3), (388014, 12.6, 2.4), (199444, .6, 1.6), (199444, 7.4, 1.8), (199443, .1, 1.4), (194914, 0, 1.2)][rng.integers(8)]
        x = tone(cut(number, start, length, rng.uniform(.36, .62), .15, .9), (40, 2), (150, 3), (900, 0), (4000, -2), (9000, -8))
        m.add(spread(level(x, .1), 301 + j, 1.2), j * n / 26 + rng.uniform(-.3, .3), rng.uniform(.5, 1.1))
    m.add(loop_tone(bed("drain", [(388014, 1, 13, 1, .5), (45522, .1, 2.8, .4, .5)], n, 3), (60, -6), (300, 0), (3000, 0), (9000, -10)), 0, .32)
    for t in (1.7, 6.2, 9.9, 13.1, 18.6, 22.4, 25.8):
        m.add(low(hit([400866, 209772, 197955][rng.integers(3)], 1.6, rng.uniform(.6, .95), int(t)), 1300), t, rng.uniform(.10, .26), rng.uniform(-.8, .8))
    m.room("hold", .75)
    return level(warm(m.x * 1.8), .11)


@sound("surge-1", "surge-2")
def surge(i):
    """A heap of water runs through the hold and breaks on a column."""
    n = 5
    m, name = Mix(n), f"surge{i}"
    m.add(low(hit(187767, 2.4, .8), 240), 0, .7).add(low(hit(400866, 1.6, .7, i), 520), 0, .5)
    m.add(spread(tone(cut(*[(376799, 5.0, 3.5), (399652, 1.6, 3.5)][i], .8, .02, 1.6), (40, 4), (300, 2), (6000, 0)), 321 + i, 1.3), 0, .9)
    m.add(rush(name, n, (0, .3), (.08, 1), (.5, .5), (1.6, .18), (n, 0), speed=.95), 0, .6)
    rains(m, name, .3, 2, .5, 14, (.5, .9))
    return warm(peak(fade(m.room("hold", .6).x, .001, 1.8)) * 1.3)


@sound("wade-1", "wade-2", "wade-3", "wade-4")
def wade(i):
    """One step through water that stands above the knees."""
    m = Mix(1.1)
    m.add(tone(cut(382649, [.1, 1.9, 4.2, 6.1][i], .9, .72, .03, .4), (90, 0), (400, 2), (3000, -3), (9000, -10)), 0, .8, [-.15, .15][i % 2])
    m.add(low(cut(388014, [1.4, 5.5, 9.2, 12.8][i], .8, .7, .05, .4), 1500), .02, .5)
    return peak(fade(m.room("hold", .3).x, .004, .4), .8)


@sound("scrape", mono=True)
def scrape(_):
    """Tons of steel that slide on steel."""
    n = 14
    a = cloth("scrape", [(73257, 6.4, 8.4, 1, .55), (73257, 13.6, 15.8, 1, .55), (399453, .1, 3.3, .8, .5), (24800, .3, 8, .7, .7)], n, 1.6)
    b = cloth("grind", [(417658, .2, 12, 1, .4), (172407, .3, 5, .8, .4)], n, 1.2)
    x = loop_tone(a, (40, 0), (120, 4), (700, 2), (3000, 0), (8000, -10)) + .7 * loop_tone(b, (60, 2), (400, 0), (3000, -4), (8000, -14))
    return level(warm(swell(x, "scrape", .4, 5) * 2.2), .14)


@sound("slide-1", "slide-2")
def slide(i):
    """A container breaks away from the kerb: a jerk, and a long cry of steel."""
    m = Mix(3.2)
    m.add(low(hit(48980, 1.2, .6, fall=.8), 1400), 0, .9).add(low(hit(209772, 1.4, .6), 700), 0, .5)
    m.add(tone(cut(73257, [9.0, 16.4][i], 1.7, .62, .06, 1.2), (80, -4), (400, 2), (2500, 0), (7000, -12)), .08, .7).add(tone(cut(429130, [.5, 3.2][i], 1.6, .6, .05, .8), (150, 0), (3000, 0), (8000, -10)), .15, .35)
    return warm(peak(fade(m.room("sea", .25).x, .001, 1.4)) * 1.2)


@sound("hatch")
def hatch(_):
    """The bolts of the watertight door go back, and the water throws it against the wall."""
    m = Mix(5)
    m.add(tone(hit(369924, 1.4, .72, 0), (60, 4), (900, 2), (7000, -6)), 0, .8).add(tone(cut(429130, .4, 2.2, .52, .1, .8), (120, 0), (1500, 2), (6000, -10)), .30, .55)
    m.add(low(hit(48980, 1.2, .5, fall=.8), 1200), 1.22, 1).add(low(hit(400866, 2.4, .5, 1), 500), 1.22, .8).add(sub(1.2, 60, 32, 3.5), 1.22, .5)
    m.add(rush("hatch", 5, (0, 0), (.4, .1), (1.2, .6), (2.2, .3), (5, 0), speed=.9), 0, .45)
    return warm(peak(fade(m.room("hold", .6).x, .001, 2)) * 1.25)


@sound("engine")
def engine(_):
    """The main engine far below: big slow diesels from three ferries."""
    n = 14
    a = bed("engine", [(234238, 1, 13.5, 1, .8), (328616, 1, 27, .8, .85)], n, 5, center=260)
    b = bed("engine2", [(253606, 1, 25, 1, .8), (55025, 0, 4, .6, .8), (328615, 1, 20, .8)], n, 5, center=260)
    m = Mix(n, True).add(loop_tone(a, (22, -2), (45, 3), (110, 2), (400, -4), (1500, -14), (5000, -30)), gain=1).add(loop_tone(b, (30, -10), (90, 0), (400, 0), (1200, -8), (5000, -24)), gain=.55)
    return level(m.x, .13)


@sound("fire", mono=True)
def fire(_):
    """An oil fire: a low flutter and a roar like a burner, with cracks."""
    n = 18
    a = cloth("fire", [(186924, .2, 11.8, 1, .8), (363092, 1, 20, .8, .9)], n, 4)
    b = cloth("burner", [(244230, 2, 14.5, 1, .7), (176724, 1, 6.5, .8, .7)], n, 4)
    x = loop_tone(a, (25, 0), (60, 2), (900, 4), (5000, 10), (12000, 8)) + .55 * loop_tone(b, (40, 0), (900, 0), (5000, -3))
    return level(warm(x * 2.4), .13)


@sound("bell", mono=True)
def bell(_):
    """The bell of a buoy that the sea rings."""
    m, rng = Mix(13, True), seeded("bell")
    for t, g in ((.2, 1), (1.5, .55), (3.9, .9), (4.8, .4), (7.1, 1), (9.4, .7), (10.2, .45), (11.7, .85)):
        m.add(hit(353233, 4, .52 * rng.uniform(.995, 1.005), fall=.8), t, g).add(low(hit(270587, 4, .36, fall=.8), 1800), t, .25 * g)
    return level(m.room("sea", .5).x.mean(1), .10)


@sound("alarm")
def alarm(_):
    """The bell that a tall ship rings in need, in the room."""
    m = Mix(9.4, True)
    for t in (0, 4.7):
        m.add(cut(418705, 0, 4.7, .82, .005, .3), t, .7, .25)
    return level(m.room("bridge", .6).x, .08)


@sound("rattle-1", "rattle-2", "rattle-3")
def rattle(i):
    """Panes and frames that shake after a close strike."""
    m = Mix(2.4)
    m.add(die(high(cut(189223, [1.6, 3.4, 7.2][i], 1.8, .9, .01, .8), 250), 2.2, .04), 0, .8, -.3)
    m.add(die(high(cut(84526, .1, 2.6, .62, .01, 1), 500), 3), .05, .5, .4).add(die(cut(272421, [.2, 1.6, 2.9][i], 1.2, .7, .01, .6), 1.5), .02, .22, .1)
    m.add(low(hit(334683, 1.5, .6), 400), 0, .5).add(die(cut(399449, 1, 1.2, .5, .02, .6), 2), .1, .2, -.6)
    return peak(fade(m.room("bridge", .35).x, .002, .8), .9)


@sound("clink-1", "clink-2", "tap-1", "tap-2", "clank-1", "clank-2")
def small(i):
    """What rolls about on the bridge and hits the end of its way."""
    m = Mix(1.6)
    if i < 2:
        m.add(hit(135039, 1, [.72, .8][i], fall=.8), 0, .8).add(hit(135039, .8, [.75, .77][i], fall=.8), [.13, .09][i], .3).add(low(hit(414848, .5, 1.4), 1200), 0, .25)
    elif i < 4:
        m.add(low(hit(54850, .5, [1.3, 1.6][i - 2], i), 2600), 0, .7).add(hit(334683, .5, 1.4, 1), .015, .2)
    else:
        m.add(tone(hit(197955, 1.4, [.8, .7][i - 4], i, fall=.8), (100, 0), (5000, -4)), 0, .8).add(low(hit(414848, 1, .8), 900), 0, .5).add(hit(197955, 1, .82, i + 2, fall=.8), .21, .3)
    return peak(fade(m.room("bridge", .4).x, .001, .5), .85)


@sound("winch-1", "winch-2", "winch-3")
def winch(i):
    """One throw of the ratchet that tightens a lashing: two teeth of thick steel, and the strap that creaks behind them."""
    m = Mix(.9)
    for k, at in enumerate((0, .105 + .012 * i)):
        m.add(tone(hit(340577, .19, [.66, .72, .62][i], (i + k) % 3, .003, .85), (60, 6), (250, 5), (1500, 1), (5000, 0), (12000, -4)), at, .85 - .2 * k, -.1 + .2 * k)
        m.add(tone(hit(249159, .16, .6, 2 + i * 3 + k, .003, .8, .12), (200, 0), (2000, 4), (9000, 0)), at + .008, .32, .25)
        m.add(low(hit(400866, .4, 1.5, i), 420), at, .30)
    m.add(tone(cut(399449, [.6, 1.7, 2.8][i], .45, .62, .05, .3), (120, -10), (500, 2), (3000, -4)), .03, .22, -.3)
    return warm(peak(fade(m.room("sea", .12).x, .001, .35)) * 1.1)


@sound("latch-1", "latch-2")
def latch(i):
    """The lashing is tight: the lever snaps home, and the chain takes up the load."""
    m = Mix(1.6)
    m.add(tone(hit(340583, 1.2, [1.25, 1.12][i], i, .003, .7), (60, 5), (300, 3), (3000, 0), (9000, -3)), 0, .75)
    m.add(tone(hit(340577, .26, .5, i, .003, .85), (80, 6), (600, 3), (6000, 0)), .012, .7, .15).add(low(hit(187767, 1.2, 1.2), 240), 0, .55)
    m.add(die(high(hit(340493, 1.2, [1.1, 1.25][i], i, fall=.8), 400), 1), .05, .25, -.35).add(tone(cut(399449, [.3, 1.3][i], .7, .5, .06, .5), (120, -8), (500, 2), (3000, -5)), .10, .26, .3)
    return warm(peak(fade(m.room("sea", .20).x, .001, .6)) * 1.15)


@sound("jet")
def jet(_):
    """The extinguisher: powder under pressure, with the shove of a hose behind it."""
    n = 7
    a = loop_tone(bed("jet", [(155516, .5, 3.2, 1), (155516, 4.6, 6.4, .9), (155516, 8.4, 10.6, 1)], n, 1.4), (150, 0), (500, 4), (1500, 5), (4000, 2), (9000, -1), (15000, -7))
    b = loop_tone(bed("hose", [(371839, 5, 6.3, 1, .7), (371839, 9.6, 11.2, 1, .7)], n, 1.2), (60, 0), (200, 5), (800, 0), (4000, -8))
    m = Mix(n, True).add(swell(a, "j", .25, 4), gain=1).add(swell(b, "k", .35, 4), gain=.7)
    return level(warm(m.x * 1.8), .12)


@sound("hiss-1", "hiss-2")
def hiss(i):
    """Sea water on burning oil: a slap, a sharp hiss, and steam that dies away."""
    m = Mix(2.8)
    m.add(tone(die(cut(155516, [.5, 4.6][i], 1.9, [.62, .70][i], .03, .5), 1.1, .02), (200, -4), (900, 2), (2500, 5), (6000, 3), (12000, -5)), .06, 1.0)
    m.add(tone(die(cut(155516, [8.4, 9.0][i], 2.0, .42, .15, .9), 1.7, .1), (100, 0), (500, 3), (1800, 2), (6000, -6)), .12, .7, .2)
    m.add(low(hit(187767, 1.2, .8), 220), 0, .35)
    return warm(peak(fade(m.room("sea", .16).x, .002, .9)) * 1.1)


@sound("flare-1", "flare-2")
def flare(i):
    """Something burning comes down on the deck: a thud of steel and a rush of flame."""
    m = Mix(3.2)
    m.add(hit(209772, 1.8, [.7, .82][i]), 0, .7).add(low(hit(187767, 2.4, .6), 160), 0, .7)
    m.add(tone(hit([340632, 340566][i], 1.4, .6, i, fall=.7), (60, 2), (3000, 0), (9000, -6)), .02, .45, .25)
    m.add(tone(die(cut(328391, [7.4, 11.2][i], 2.6, .62, .12, 1.4), 3.4, .1), (50, 4), (200, 6), (900, 2), (5000, -4)), .04, 1.0, -.1)
    return warm(peak(fade(m.room("sea", .25).x, .002, 1.2)) * 1.3)


@sound("snap-1", "snap-2", "snap-3")
def snap(i):
    """A lashing breaks: a shot, and steel that whips over steel."""
    m = Mix(2.6)
    m.add(tone(hit([336005, 431825, 336011 if os.path.exists(f"{SOURCES}/336011.wav") else 336005][i], 1.2, [.8, .75, .7][i]), (60, 3), (300, 0), (6000, 5)), 0, .9)
    m.add(die(hit(340566, 1.2, [.75, .62, .85][i], fall=.7), .8), .01, .55, .2).add(low(hit(187767, 1.5, .9), 260), 0, .6)
    m.add(die(high(hit(340493, 1.6, [.7, .55, .8][i], i + 2, fall=.8), 300), 1.6), .06, .45, -.4).add(die(cut(392055, [1.5, 6, 12][i], 1.4, .6, .02, .7), 1.4), .08, .5, .5)
    return warm(peak(fade(m.room("sea", .3).x, .001, 1)) * 1.15)


@sound("bang-1", "bang-2", "bang-3", "bang-4")
def bang(i):
    """Containers that hit each other or the deck: big hollow boxes of sheet steel."""
    m = Mix(3.6)
    k = [.52, .44, .60, .48][i]
    m.add(hit(209772, 2.1, k), 0, .8).add(tone(hit(400866, 2, k * 1.1, i, fall=.7), (40, 3), (300, 0), (3000, -3)), .008, .8)
    m.add(tone(hit([340632, 48980, 340494, 340566][i], 1.8, k, fall=.7), (60, 2), (3000, 0), (9000, -5)), .012, .6, .2).add(tone(hit(340583, 2.4, k, i, fall=.8), (100, 0), (4000, -4)), .03, .35, -.3)
    m.add(die(cut(78484, [.3, 1.4, 2.4, 3.3][i], 1.2, .5, .01, .8), 2.2), .05, .28, .4).add(low(hit(187767, 3, .7), 180), 0, .6)
    # It scrapes on.
    m.add(tone(cut(417658, [6, 9, 14, 17][i], 1.4, .45, .1, 1.4), (100, -6), (400, 0), (3000, -6)), .25, .22, -.2)
    return warm(peak(fade(m.room("sea", .28).x, .001, 1.4)) * 1.2)


@sound("hull-1", "hull-2")
def hull(i):
    """Something as heavy as a truck hits the side of the ship, and she rings."""
    m = Mix(6)
    m.add(hit(209772, 2.1, [.36, .32][i]), 0, .9).add(low(hit(400866, 3, [.42, .36][i], i + 2, fall=.7), 700), 0, .9).add(low(hit(187767, 4, .5), 140), 0, .9).add(sub(2, 50, 26, 2.2), 0, .7)
    m.add(tone(hit(340632, 1.7, .42, fall=.7), (60, 0), (2000, -6)), .01, .5, .3)
    m.add(tone(cut(73257, [13.6, 9][i], 2.2, .32, .15, 2), (60, -8), (200, 0), (900, 0), (3000, -10)), .25, .42, -.2)
    return warm(peak(fade(m.room("hold", .8).x, .001, 2)) * 1.4)


@sound("door")
def door(_):
    """A heavy steel door: the lever, the storm that comes in, the slam."""
    m = Mix(3)
    m.add(hit(214232, .8, .8, 0, fall=.7), 0, .6).add(tone(cut(336888, .3, 3.2, 1, .05, .5), (60, 0), (3000, -3), (9000, -8)), .15, .35)
    m.add(tone(cut(352421, 11, 1.6, 1, .3, .6), (60, 0), (3000, 3)), .35, .5).add(hit(48980, 1.2, .7, fall=.7), 1.55, .9).add(low(hit(214232, 2, .55, 1, fall=.7), 1500), 1.56, .7).add(sub(.6, 70, 38, 6), 1.55, .5)
    return warm(peak(fade(m.room("bridge", .4).x, .003, .8)) * 1.15)


@sound("deck-1", "deck-2", "deck-3", "deck-4", "floor-1", "floor-2", "floor-3", "floor-4")
def step(i):
    """Boots: on wet steel plates, and on the floor of the bridge."""
    m = Mix(.7)
    if i < 4:
        k = [.86, .94, .8, .9][i]
        m.add(hit([421134, 421147][i % 2], .4, k), 0, .8).add(low(hit(400866, .5, 1.3, i), 500), 0, .25).add(tone(cut(249911, [1.2, 3.1, 5, 7][i], .35, .9, .01, .2), (200, -10), (2000, 0)), .02, .30)
        return peak(fade(m.room("sea", .1).x, .001, .3), .85)
    x = hit(154663, .45, .8, i - 4, fall=.7)
    m.add(tone(x, (60, 3), (200, 2), (2000, -4), (6000, -10)), 0, .8).add(low(hit(54850, .3, 1.8, i), 500), 0, .15)
    return peak(fade(m.room("bridge", .25).x, .002, .3), .8)


# One of a kind ---------------------------------------------------------------------------------------------------------


@sound("strike")
def strike(_):
    """Lightning goes into the mast above the captain's head."""
    m = Mix(11)
    tear(m, "mast", 1.9, .5)
    m.add(hit(336005, 1, .9), 0, 1.4).add(hit(268552, 2, .8), .004, .8, .4)
    m.add(spread(tone(cut(22033, .85, 9, .9, .002, 3), (30, 3), (100, 3), (2000, 5), (8000, 9)), 201, 1, .2), .01, 1.0)
    m.add(spread(tone(cut(128343, 0, 12, .85, .002, 4), (30, 5), (500, 0), (6000, 2)), 202, 1.3, .3), .03, .8)
    m.add(low(hit(187767, 5, .42), 120), .05, .7).add(sub(3.2, 62, 25, 1.5, 5), .05, .55).add(hit(209772, 2, .5), .02, .5)
    # Glass and sparks, and the ship rings.
    m.add(high(hit(321143, 2.5, 1.1), 900), .05, .8, -.5).add(high(cut(348766 if os.path.exists(f"{SOURCES}/348766.wav") else 186924, .2, 2, 1.2, .01, 1), 2500), .1, .5, .5)
    m.add(tone(cut(73257, 16.4, 2, .28, .3, 2), (60, -6), (300, 0), (2500, -10)), .9, .35).room("hold", .14)
    # The generators run down.
    m.add(tone(shape(cut(182328, .1, 5, .8, .02, 1), (0, .7), (2, 1), (6, 0)), (60, 0), (800, -3), (4000, -14)), .5, .42, -.2)
    return warm(peak(falls(tone(fade(m.x, .001, 3.5), (120, -2), (400, 0), (1500, 7), (6000, 12)), (0, 0), (1.5, -1), (3.5, -8), (6, -14), (11, -26))) * 2.6)


@sound("blast")
def blast(_):
    """The tanker goes up."""
    m = Mix(12)
    m.add(spread(tone(hit(383220, 6.9, .8, fall=.7), (25, 4), (80, 3), (400, 0), (3000, 8)), 211, 1.2, .15), 0, 1.0)
    m.add(spread(hit(353928, 6, .7, fall=.7), 212, 1.2, .1), .01, .8).add(spread(tone(hit(186932, 4.3, .55, fall=.8), (30, 3), (3000, 3)), 213, 1.4, .1), .05, .9)
    m.add(hit(187767, 6, .5), 0, .8).add(sub(3.8, 52, 22, 1.2, 4), 0, 1.0)
    m.add(spread(tone(cut(328391, 7.3, 13, .7, .02, 5), (30, 5), (300, 0), (3000, -8)), 214, 1.5), .5, .8)
    rng = seeded("wreckage")
    for j in range(14):
        m.add(low(hit([340566, 340632, 340494, 209772, 78484][j % 5], 2, rng.uniform(.35, .6), j), 3000), 1 + 4 * rng.random() ** 1.4, rng.uniform(.08, .25), rng.uniform(-.8, .8))
    return warm(peak(falls(tone(fade(m.room("sea", .35).x, .001, 4), (300, 0), (1500, 4), (6000, 7)), (0, 0), (2, 0), (5, -8), (12, -20))) * 2.4)


@sound("horn")
def horn(_):
    """The horn of the ship, from her own bridge, and its echo from the town."""
    m = Mix(10)
    x = tone(cut(420716, .25, 5.4, .74, .06, .7), (50, 4), (150, 2), (3000, 0))
    m.add(spread(x, 221, .8), 0, .9).add(spread(low(x, 900), 222, 1.6), 1.5, .16)
    m.add(spread(tone(cut(252865, 2, 6, .8, .1, 2), (60, 0), (3000, -6)), 223, 1.2), .05, .25)
    return warm(peak(fade(m.room("sea", .5).x, .01, 2.5)) * 1.4)


@sound("warning")
def warning(_):
    """Two short blasts from the bridge: a wave is coming."""
    m = Mix(3.2)
    x = tone(cut(420716, .5, .62, .92, .03, .12), (80, 2), (3000, 2))
    return warm(peak(fade(m.add(x, 0, .8).add(x, .92, .8).room("sea", .5).x, .005, 1)) * 1.4)


@sound("squelch-1", "squelch-2")
def squelch(i):
    """The radio opens. Made of noise, because that is what it is."""
    rng, n = seeded(f"squelch{i}"), int(.55 * RATE)
    t = np.arange(n) / RATE
    x = high(low(rng.standard_normal(n), 2900, 4), 420, 4)
    x *= np.exp(-t * 30) * .9 + np.exp(-np.abs(t - [.21, .16][i]) * 70) * .5 + .10 * (t < .2)
    x += .6 * np.sin(2 * np.pi * 90 * t) * np.exp(-t * 60) + fade(np.pad(tone(hit(249931, .1, 1.1), (300, 0), (3000, 0)), (0, n))[:n]) * .5
    m = Mix(.8).add(warm(x * 2), 0, .5)
    return peak(m.room("bridge", .15).x, .7)


# The score -------------------------------------------------------------------------------------------------------------

NOTES = {n: i for i, n in enumerate(("c", "cs", "d", "ds", "e", "f", "fs", "g", "gs", "a", "as", "b"))}
STRINGS = {"trem": [372860, 372858, 372862, 372853, 372854, 372857, 372852, 372855, 374600, 374606, 374614, 374609], "sus": [372821, 372833, 372824, 374457, 374462, 374443],
           "spic": [372778, 372782, 372776, 372806, 372771, 372775, 372805, 372783], "spic2": [372791, 372808, 372802, 372767, 372771, 372801, 372766, 372770],
           "brass": [375035, 375058, 374969, 374953, 374986, 375002, 375042, 374978, 375026], "horn": [373244, 373269, 373261], "tuba": [374265, 374261, 374270, 374266, 374269],
           "buzz": [374725, 374729, 374709, 374717, 374722], "harp": [373564, 373569, 373555, 373562, 373567, 373572, 373565, 373570, 373556], "timp": [373914, 373919, 373920, 373921, 373922], "roll": [373943, 373944, 373945]}
PITCH = {}


def hertz(name):
    return 440 * 2 ** ((NOTES[name[:-1]] + 12 * int(name[-1]) - 57) / 12)


def pitch(number):
    """The fundamental of a note: the spacing that explains its overtones best."""
    if number not in PITCH:
        x = load(number)
        a = int(np.argmax(np.abs(x) > .3 * np.abs(x).max()))
        x = x[a:a + RATE * 2]
        n = 1 << 18
        z = np.abs(np.fft.rfft(x * np.hanning(len(x)), n))
        hz = np.geomspace(30, 1400, 6000)
        score = np.zeros(len(hz))
        for h in range(1, 7):
            score += np.log(np.interp(hz * h, np.fft.rfftfreq(n, 1 / RATE), signal.fftconvolve(z, np.ones(5) / 5, "same")) + z.max() * 1e-4)
        PITCH[number] = hz[score.argmax()]
    return PITCH[number]


def note(kind, name, length, attack=.02, release=.3, start=0.):
    """The nearest recorded note of an instrument, bent to the pitch asked for."""
    want = hertz(name)
    number = min(STRINGS[kind], key=lambda n: abs(np.log2(pitch(n) / want)))
    x = load(number, want / pitch(number))
    a = int(np.argmax(np.abs(x) > .05 * np.abs(x).max())) + int(start * RATE)
    x = x[max(0, a - 200):]
    need = int(length * RATE)
    if len(x) < need:
        # Long notes run on through their steady middle.
        p, q = int(len(x) * .35), int(len(x) * .8)
        body, blend = x[p:q], int(.25 * RATE)
        out = x[:q].copy()
        while len(out) < need + blend and len(body) > 2 * blend:
            k = np.linspace(0, 1, blend)
            out[-blend:] = out[-blend:] * np.cos(k * np.pi / 2) + body[:blend] * np.sin(k * np.pi / 2)
            out = np.concatenate([out, body[blend:]])
        x = out
    return level(fade(x[:need], attack, release), .1)


BEAT = 60 / 84
BAR = 4 * BEAT


@sound("score-dark", quality=5)
def dark(_):
    """Low strings that tremble, brass that breathes. D minor, and the half step above it that hurts."""
    m = Mix(16 * BAR, True)
    chords = [("d2", "d3", "f3", "a3"), ("d2", "ds3", "g3", "as3"), ("d2", "d3", "f3", "gs3"), ("cs2", "e3", "g3", "as3")]
    for b in range(16):
        c = chords[b // 4]
        at = b * BAR
        if b % 2 == 0:
            m.add(note("tuba", c[0], 2 * BAR + 1, .9, 1.2), at, .75, .1).add(note("brass", c[0], 2 * BAR + .5, 1.2, 1.4), at + .2, .30, -.2)
            for j, n in enumerate(c[1:]):
                x = note("trem", n, 2 * BAR + 1.2, 1.2, 1.4)
                grow = [(0, .4), (BAR, 1), (2 * BAR, .5)] if b % 4 else [(0, .3), (2 * BAR, .8)]
                m.add(shape(x, *grow), at, .42, -.5 + .5 * j)
        if b % 4 == 2:
            m.add(note("horn", c[2], 1.6 * BAR, .5, 1.2), at, .34, .4).add(note("horn", c[1], 1.6 * BAR, .5, 1.2), at + BEAT, .22, .2)
        if b % 4 == 3:
            m.add(shape(note("roll", "d2", BAR + .6, .4, .6), (0, .1), (BAR, 1), (BAR + .6, 0)), at, .5)
        if b % 4 == 0:
            m.add(low(peak(cut(375532, 0, 14, .5, .01, 5)), 700), at, .30).add(note("timp", "d2", 2, .001, 1), at, .7).add(low(hit(187767, 4, .42), 110), at, .45)
    m.add(spread(high(low(cut(375551, 0, 6, .5, .5, 2), 2500), 120), 231, 1.4), 5 * BAR, .16).add(spread(high(low(cut(375550, 0, 6, .4, .5, 2), 2200), 120), 232, 1.4), 13 * BAR, .16)
    m.room("hall", .55)
    return level(warm(m.x * 1.4), .12)


@sound("score-pulse", quality=5)
def pulse(_):
    """The engine of the fear: cellos that hack, drums, and brass that falls on the bar."""
    m, rng = Mix(8 * BAR, True), seeded("pulse")
    line = ["d2", "d2", "d3", "d2", "f2", "d2", "ds2", "d2", "d2", "d2", "gs2", "d2", "g2", "d2", "f2", "ds2"]
    for b in range(8):
        for s in range(16):
            n = line[s] if b % 4 < 3 else {"f2": "as2", "gs2": "cs3", "g2": "a2"}.get(line[s], line[s])
            g = (1. if s % 4 == 0 else .72 if s % 2 == 0 else .5) * rng.uniform(.9, 1.08)
            t = b * BAR + s * BEAT / 4 + rng.uniform(-.004, .004)
            x = note("spic" if (s + b) % 2 else "spic2", n, .42, .001, .2)
            m.add(peak(x), t, .34 * g, -.35).add(peak(note("spic2" if (s + b) % 2 else "spic", n, .42, .001, .2)), t + .006, .26 * g, .4)
        for t, g in ((0, 1), (.75, .6), (1.5, .5), (2, .85), (2.75, .6), (3.5, .7)):
            at = b * BAR + t * BEAT
            m.add(low(hit(400866, 1.4, .62, int(t * 4) + b, fall=.8), 300), at, .72 * g).add(peak(note("timp", "d2" if t != 2 else "a2", 1.2, .001, .7)), at, .34 * g).add(sub(.7, 74, 42, 6), at, .30 * g)
        if b % 2 == 0:
            for j, n in enumerate(("d2", "a2", "d3") if b % 4 == 0 else ("ds2", "as2", "ds3")):
                m.add(shape(peak(note("brass", n, 1.6 * BAR, .03, 1.2)), (0, 1), (.5, .55), (1.6 * BAR, .12)), b * BAR, .34, -.4 + .4 * j)
            m.add(shape(peak(note("buzz", "d2", 1.2 * BAR, .02, 1)), (0, 1), (1.2 * BAR, .1)), b * BAR, .22).add(low(hit(187767, 4, .5), 130), b * BAR, .7)
        else:
            m.add(shape(note("trem", "a3", BAR, .3, .1), (0, .2), (BAR, 1.2)), b * BAR, .34, .3).add(shape(note("trem", "gs4", BAR, .3, .1), (0, .1), (BAR, 1)), b * BAR, .22, -.3)
    m.room("hall", .30)
    return level(warm(m.x * 1.7), .13)


@sound("score-hope", quality=5)
def hope(_):
    """The lights of the town: the same strings, open now, with horns and a harp."""
    m = Mix(12 * BAR, True)
    chords = [("d2", "a2", "fs3", "a3", "d4"), ("b2", "fs3", "b3", "d4", "fs4"), ("g2", "d3", "b3", "d4", "g4"), ("a2", "e3", "a3", "cs4", "e4"), ("d2", "a2", "a3", "d4", "fs4"), ("g2", "d3", "g3", "b3", "d4")]
    tune = [("a3", 0, 1.5), ("d4", 1.5, .5), ("fs4", 2, 2), ("e4", 4, 1.5), ("d4", 5.5, .5), ("b3", 6, 2), ("d4", 8, 1.5), ("e4", 9.5, .5), ("g4", 10, 2), ("fs4", 12, 1.5), ("e4", 13.5, .5), ("cs4", 14, 2),
            ("d4", 16, 1.5), ("fs4", 17.5, .5), ("a4", 18, 2), ("g4", 20, 1), ("fs4", 21, 1), ("d4", 22, 2)]
    for b, c in enumerate(chords):
        at = 2 * b * BAR
        m.add(note("sus", c[0], 2 * BAR + .8, .5, .9), at, .72, .1).add(note("tuba", c[0], 2 * BAR + .4, .6, .9), at, .30)
        for j, n in enumerate(c[1:]):
            m.add(note("sus", n, 2 * BAR + .8, .6, .9), at + .03 * j, .46, -.6 + .4 * j).add(note("trem", n, 2 * BAR + .8, .9, .9), at, .10, .6 - .4 * j)
        for s in range(8):
            n = (c + c[::-1])[s % 9]
            m.add(peak(note("harp", n, 2.4, .001, 1.5)), at + s * BEAT, .13, .5 * np.sin(s))
        if b in (0, 3):
            m.add(note("timp", "d2" if b == 0 else "a2", 2, .001, 1), at, .5)
    for n, t, d in tune:
        m.add(note("horn", n, d * 2 * BEAT / 1 * .5 * 2 + .5, .08, .5), t * 2 * BEAT, .50, .15)
    m.room("hall", .60)
    return level(warm(m.x * 1.3), .12)


# Writing ---------------------------------------------------------------------------------------------------------------


def main():
    os.makedirs(TARGET, exist_ok=True)
    for name in sys.argv[3:] or SOUNDS:
        make, i, mono, quality = SOUNDS[name]
        x = make(i)
        if mono and x.ndim == 2:
            x = x.mean(1)
        top = np.abs(x).max()
        if top > .985:
            x = x * (.985 / top)
        pcm = (np.clip(x, -1, 1) * 32767).astype("<i2").tobytes()
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-f", "s16le", "-ar", str(RATE), "-ac", "1" if x.ndim == 1 else "2", "-i", "-", "-map_metadata", "-1", "-fflags", "+bitexact", "-flags:a", "+bitexact",
                        "-c:a", "libvorbis", "-q:a", str(quality), f"{TARGET}/{name}.ogg"], input=pcm, check=True)
        print(f"{name:14} {len(x) / RATE:5.1f} s  peak {20 * np.log10(top + 1e-9):5.1f}  rms {20 * np.log10(np.sqrt(np.mean(x ** 2)) + 1e-9):5.1f}  {os.path.getsize(f'{TARGET}/{name}.ogg') // 1024} KB", flush=True)
    print("Recordings used:", *sorted(USED))


main()
