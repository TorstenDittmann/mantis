"""Record the voices with the open speech model VoxCPM2 (Apache 2.0), on any computer with 8 GB of memory.

    pip install voxcpm soundfile
    python record.py FOLDER cast [SEEDS=3] [VOICE...]    # auditions: every voice from its description alone, with several seeds
    python record.py FOLDER lines TAKES [ID or VOICE...]  # takes of the lines in script.json

cast.json describes every voice in words, so nobody was copied. The audition that was chosen, FOLDER/<voice>.wav, is the reference for all lines of
that voice. FOLDER/MODEL may be a copy of the model.
"""
import json, os, re, sys, time
import numpy as np, soundfile, torch
if not hasattr(torch.jit, "script"): torch.jit.script = lambda f=None, *a, **k: f
from voxcpm import VoxCPM

torch.set_num_threads(int(os.environ.get("CORES", "4")))
here = os.path.dirname(os.path.abspath(__file__)); cast = json.load(open(os.path.join(here, "cast.json"), encoding="utf-8")); out = sys.argv[1]; os.makedirs(out, exist_ok=True)
model = VoxCPM.from_pretrained(os.environ.get("VOX", cast["model"]), load_denoiser=False, optimize=False)

# Words that the model would swallow or read as others.
spoken = {r"\bmon\b": "mohn"}

def record(path, how, says, seed, reference=None, steps=10):
    if os.path.exists(path): return
    for word, sound in spoken.items(): says = re.sub(word, sound, says)
    torch.manual_seed(seed); np.random.seed(seed); t = time.time()
    x = np.asarray(model.generate(text=f"({how}){says}", reference_wav_path=reference, cfg_value=2.0, inference_timesteps=steps)).squeeze()
    soundfile.write(path, x, model.tts_model.sample_rate); print("rec", os.path.basename(path), round(len(x) / model.tts_model.sample_rate, 1), "s in", round(time.time() - t), flush=True)

if sys.argv[2] == "cast":
    for seed in range(1, 1 + int((sys.argv[3:] or ["3"])[0])):
        for who, v in cast["voices"].items():
            if sys.argv[4:] and who not in sys.argv[4:]: continue
            record(os.path.join(out, f"{who}.{seed}.wav"), v["how"], v["says"], seed)
else:
    takes = int(sys.argv[3]); only = sys.argv[4:]
    for seed in range(1, takes + 1):
        for line in json.load(open(os.path.join(here, "script.json"), encoding="utf-8")):
            if line["who"] in "-?" or only and line["id"] not in only and line["who"] not in only: continue
            for k, (who, says) in enumerate(line.get("parts") or [[line["who"], line["says"]]]):
                if os.path.exists(os.path.join(out, f"{who}.wav")): record(os.path.join(out, f"{line['id']}{'ab'[k] if 'parts' in line else ''}.{seed}.wav"), line.get("how") or "natural, low key, speaking quietly and close", says, seed, os.path.join(out, f"{who}.wav"))
print("done", flush=True)
