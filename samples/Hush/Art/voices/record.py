"""Record everything the men say with the open speech model VoxCPM2 (Apache 2.0), on any computer with 8 GB of memory.

    pip install voxcpm soundfile          # and torch 2.9
    python record.py FOLDER [START]       # every line of cast.py once

cast.py describes every voice in words, so nobody was copied. First each voice speaks a few sentences from its description alone. That
recording is the reference for all of its lines. cut.cs trims, levels and packs them.
"""
import os, sys, time
import numpy as np, soundfile, torch
from voxcpm import VoxCPM
import cast

folder = sys.argv[1]; seed = int(sys.argv[2]) if len(sys.argv) > 2 else 1
os.makedirs(folder, exist_ok=True)
model = VoxCPM.from_pretrained("openbmb/VoxCPM2", load_denoiser=False, optimize=False)

def record(id, how, says, reference=None):
    path = os.path.join(folder, f"{id}.wav")
    if os.path.exists(path): return
    torch.manual_seed(seed); np.random.seed(seed); began = time.time()
    sound = np.asarray(model.generate(text=f"({how}){says}", reference_wav_path=reference, cfg_value=2.0, inference_timesteps=10)).squeeze()
    soundfile.write(path, sound, model.tts_model.sample_rate)
    print(f"{id}: {len(sound) / model.tts_model.sample_rate:.1f} s in {time.time() - began:.0f} s", flush=True)

for who, (how, says) in cast.VOICES.items(): record(who, how, says)
for id, who, how, says in cast.everything(): record(id, how, says, os.path.join(folder, f"{who}.wav"))
