#!/usr/bin/env python3
"""How loud each recorded line is, 25 times a second, so that the mouths open when the voice does. Run it after new recordings: python3 Art/folk/mouths.py
It reads Art/sound/said/say_*.ogg with ffmpeg and writes Folk/Spoken.cs."""
import math, os, subprocess
import numpy as np
here = os.path.dirname(os.path.abspath(__file__)); said = os.path.join(here, "../sound/said"); Rate, Each = 16000, 640
rows = []
for name in sorted(f for f in os.listdir(said) if f.startswith("say_") and f.endswith(".ogg")):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", os.path.join(said, name), "-ac", "1", "-ar", str(Rate), "-af", "highpass=f=120", "-f", "f32le", "-"], capture_output=True, check=True).stdout
    a = np.frombuffer(raw, np.float32); a = np.concatenate([a, np.zeros(-len(a) % Each, np.float32)]).reshape(-1, Each); loud = np.sqrt((a * a).mean(1) + 1e-12); top = np.percentile(loud, 95)
    # 9 is as loud as the line gets, and each step below it is four decibels.
    rows.append((name[4:-4], "".join(str(max(0, min(9, round(9 + 20 * math.log10(v / top) / 4)))) for v in loud)))
with open(os.path.join(here, "../../Folk/Spoken.cs"), "w", encoding="utf-8", newline="\n") as f:
    f.write("namespace MantisProject.Folk;\n\n/// <summary>Written by Art/folk/mouths.py: how loud each recorded line is, from 0 to 9, 25 times a second.</summary>\ninternal static class Spoken\n{\n    public const float Each = .04f;\n    public static readonly Dictionary<string, string> Lines = new()\n    {\n")
    f.write("".join(f'        ["{k}"] = "{v}",\n' for k, v in rows)); f.write("    };\n}\n")
print(len(rows), "lines")
