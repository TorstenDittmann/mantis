"""Record the lines and the cries of Oathbreaker with the open speech model VoxCPM2 (Apache 2.0), on any computer with 8 GB of memory.

    pip install voxcpm soundfile          # and torch 2.9
    python record.py FOLDER [ID...]       # several takes of every line and cry, or of these

cast.json describes every voice in words, so nobody was copied. First each voice speaks a few sentences from its description alone. That
recording is the reference for all of its lines, and each line has its own direction. The chosen takes, the clearest and liveliest of each line, are
the .ogg files here, and foundry.cs puts them into the castle.

A cry in cries/ is a grunt, a moan or a roar. It either has a "who", and comes from that voice, or its throat is part of its direction.
"""
import json, os, sys
import numpy as np, soundfile, torch
from voxcpm import VoxCPM

here = os.path.dirname(os.path.abspath(__file__))
cast = json.load(open(os.path.join(here, "cast.json"), encoding="utf-8"))
folder, wanted = sys.argv[1], sys.argv[2:]
os.makedirs(folder, exist_ok=True)
model = VoxCPM.from_pretrained(cast["model"], load_denoiser=False, optimize=False)


def record(path, how, says, seed, reference=None):
    if os.path.exists(path):
        return
    torch.manual_seed(seed); np.random.seed(seed)
    sound = model.generate(text=f"({how}){says}", reference_wav_path=reference, cfg_value=2.0, inference_timesteps=10)
    soundfile.write(path, np.asarray(sound).squeeze(), model.tts_model.sample_rate)


for who, voice in cast["voices"].items():
    record(os.path.join(folder, f"{who}.wav"), voice["how"], voice["says"], voice["seed"])
for line in cast["lines"] + cast["cries"]:
    if wanted and line["id"] not in wanted:
        continue
    for seed in sorted({1, 2, 3, line.get("seed", 1)}):
        record(os.path.join(folder, f"{line['id']}.{seed}.wav"), line["how"], line["says"], seed, os.path.join(folder, f"{line['who']}.wav") if "who" in line else None)
