"""Cut the recordings of Deepglow into its sounds. Every source is CC0, see ../ASSETS.md.

  python3 sounds.py SOURCES

downloads the missing recordings from freesound.org into SOURCES and writes Sounds/*.ogg. Needs ffmpeg and numpy.
"""
import pathlib, re, subprocess, sys
import numpy as np

RATE = 44100
HERE = pathlib.Path(__file__).resolve().parent

# Name, recording, (start, length) of each take in seconds, loudest sample in dB, fade at the end, high-pass in Hz.
SHOTS = [
    ("pick", 855629, [(2.29, .5), (4.24, .5), (8.28, .5), (10.29, .5), (15.28, .5), (16.70, .5), (22.23, .5), (26.30, .5)], -3, .2, 90),
    ("pickhall", 202103, [(.43, 1.2), (1.83, 1.2), (3.13, 1.2), (4.43, 1.2), (5.77, .8)], -4, .5, 60),
    ("crumble", 179341, [(5.20, .95), (7.32, .85), (9.67, .9), (11.53, .75), (2.55, .6)], -5, .3, 80),
    ("pebbles", 569745, [(.34, 1.4), (1.13, 1.3)], -6, .5, 120),
    ("slide", 550342, [(.14, 2.6), (4.87, 2.4), (15.21, 2.7), (25.0, 2.4)], -4, .9, 50),
    ("stone", 675741, [(.19, 1.1), (2.62, 1.1), (4.52, .6), (6.64, 1.2), (8.50, 1.1)], -4, .4, 40),
    ("debris", 703248, [(0, 3.9)], -3, 1.5, 30),
    ("step", 854495, [(.24, .32), (.80, .34), (1.44, .36), (2.27, .3), (2.70, .34), (3.32, .36), (4.59, .36), (11.02, .4), (11.68, .4)], -6, .12, 100),
    ("splash", 861369, [(.72, .5), (1.27, .5), (1.81, .5), (4.77, .4)], -5, .2, 120),
    ("drop", 792932, [(0, .33)], -4, .1, 150),
    ("bell", 614832, [(0, 1.48)], -4, .4, 200),
    ("chime", 326368, [(.31, 3.6)], -4, 1.6, 100),
    ("glass", 609186, [(1.50, .55), (2.60, .55), (5.27, .55), (8.72, .55)], -4, .3, 200),
    ("shatter", 221528, [(.31, 1.5)], -3, .6, 150),
    ("shatter", 554566, [(0, 1.6)], -4, .6, 150),
    ("shatter", 320167, [(.33, 1.2)], -4, .4, 150),
    ("swing", 463763, [(.30, .42), (1.20, .42), (2.88, .42), (3.76, .42), (4.61, .42), (7.05, .42)], -8, .12, 60),
    ("cloth", 850705, [(2.2, .9), (3.3, .9)], -9, .4, 120),
    ("land", 540272, [(0, .3)], -4, .08, 40),
    ("blast", 621003, [(0, 3.05)], -1, 1.2, 0),
    ("boom", 745549, [(8.0, 4.0)], -1, 1.8, 0),
    ("clank", 833566, [(0, 3.2)], -4, 1.6, 40),
    ("latch", 767058, [(3.55, .5), (4.16, .7)], -4, .2, 60),
    ("lurch", 841263, [(73.4, 2.4)], -4, .9, 30),
]
# Name, recording, start, length, the crossfade that joins the ends, loudness as RMS in dB, high-pass, channels, quality.
LOOPS = [
    ("cave", 177958, .8, 80, 4, -34, 40, 2, 3),
    ("song", 256950, 2, 22, 3, -26, 200, 1, 4),
    ("fuse", 675767, 5, 9.5, .5, -24, 200, 1, 3),
    ("motor", 841263, 95, 15, 2, -26, 30, 1, 4),
    ("music", 808032, 28, 158, 8, -26, 30, 2, 3),
]


def fetch(folder, sound):
    path = folder / f"{sound}.ogg"
    if not path.exists():
        page = subprocess.run(["curl", "-sfL", f"https://freesound.org/s/{sound}/"], capture_output=True, text=True, check=True).stdout
        if "creativecommons.org/publicdomain/zero" not in page: sys.exit(f"{sound} is not CC0")
        url = re.search(r'data-ogg="([^"]+)"', page)[1].replace("-lq.ogg", "-hq.ogg")
        subprocess.run(["curl", "-sfL", url, "-o", path], check=True)
    return path


def read(path, start, length, channels):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-ss", str(start), "-t", str(length), "-i", path, "-ac", str(channels), "-ar", str(RATE), "-f", "f32le", "-"],
                         capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).reshape(-1, channels).astype(np.float64)


def highpass(x, hertz):
    if not hertz: return x
    spectrum = np.fft.rfft(x, axis=0)
    f = np.fft.rfftfreq(len(x), 1 / RATE)[:, None]
    return np.fft.irfft(spectrum * (f ** 4 / (f ** 4 + hertz ** 4)), len(x), axis=0)


def write(name, x, quality):
    out = HERE / "Sounds" / f"{name}.ogg"
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(RATE), "-ac", str(x.shape[1]), "-i", "-", "-c:a", "libvorbis", "-q:a", str(quality),
                    "-map_metadata", "-1", "-fflags", "+bitexact", "-flags:a", "+bitexact", out], input=x.astype(np.float32).tobytes(), check=True)


sources = pathlib.Path(sys.argv[1]) if len(sys.argv) == 2 else sys.exit(__doc__)
sources.mkdir(parents=True, exist_ok=True)
(HERE / "Sounds").mkdir(exist_ok=True)
count = {}
for name, sound, takes, loud, fade, low in SHOTS:
    path = fetch(sources, sound)
    for start, length in takes:
        x = highpass(read(path, start, length, 1), low)
        rise, fall = int(.002 * RATE), int(fade * RATE)
        x[:rise] *= np.linspace(0, 1, rise)[:, None]
        x[-fall:] *= (np.cos(np.linspace(0, np.pi, fall)) * .5 + .5)[:, None]
        k = count[name] = count.get(name, -1) + 1
        write(f"{name}_{k}", x * 10 ** (loud / 20) / np.abs(x).max(), 4)
for name, sound, start, length, join, loud, low, channels, quality in LOOPS:
    x = highpass(read(fetch(sources, sound), start, length, channels), low)
    n = int(join * RATE)
    t = np.linspace(0, np.pi / 2, n)[:, None]
    x = np.concatenate([x[-n:] * np.cos(t) + x[:n] * np.sin(t), x[n:-n]])
    x *= 10 ** (loud / 20) / np.sqrt((x ** 2).mean())
    write(name, x * min(1, .97 / np.abs(x).max()), quality)
print(sum(count.values()) + len(count), "sounds and", len(LOOPS), "loops")
