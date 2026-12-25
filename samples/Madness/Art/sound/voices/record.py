"""Record the voices with the open speech model VoxCPM2 (Apache 2.0), on any computer with 8 GB of memory.

    pip install voxcpm soundfile
    python record.py FOLDER cast [SEEDS=3] [VOICE...]     # auditions: every voice from its description alone, with several seeds
    python record.py FOLDER lines SCRIPT TAKES [ID...]   # takes of the lines in script.json, from Art/story/script.cs

cast.json describes every voice in words, so nobody was copied. The audition that was chosen, FOLDER/<voice>.wav, is the reference for all lines of
that voice. directions.json holds the words for the actor where those of the script are not enough. FOLDER/MODEL may be a copy of the model.
"""
import json, os, sys, time
import numpy as np, soundfile, torch
if not hasattr(torch.jit, "script"): torch.jit.script = lambda f=None, *a, **k: f
from voxcpm import VoxCPM

torch.set_num_threads(int(os.environ.get("CORES", "4")))
here = os.path.dirname(os.path.abspath(__file__)); cast = json.load(open(os.path.join(here, "cast.json"), encoding="utf-8")); out = sys.argv[1]; os.makedirs(out, exist_ok=True)
model = VoxCPM.from_pretrained(os.environ.get("VOX", cast["model"]), load_denoiser=False, optimize=False)

def record(path, how, says, seed, reference=None, steps=10):
    if os.path.exists(path): return
    torch.manual_seed(seed); np.random.seed(seed); t = time.time()
    x = np.asarray(model.generate(text=f"({how}){says}", reference_wav_path=reference, cfg_value=2.0, inference_timesteps=steps)).squeeze()
    soundfile.write(path, x, model.tts_model.sample_rate); print("rec", os.path.basename(path), round(len(x) / model.tts_model.sample_rate, 1), "s in", round(time.time() - t), flush=True)

if sys.argv[2] == "cast":
    for seed in range(1, 1 + int((sys.argv[3:] or ["3"])[0])):
        for who, v in cast["voices"].items():
            if sys.argv[4:] and who not in sys.argv[4:]: continue
            record(os.path.join(out, f"{who}.{seed}.wav"), v["how"], v["says"], seed)
else:
    script = json.load(open(sys.argv[3], encoding="utf-8")); takes = int(sys.argv[4]); only = sys.argv[5:]; path = os.path.join(here, "directions.json"); more = json.load(open(path, encoding="utf-8")) if os.path.exists(path) else {}
    for seed in range(1, takes + 1):
        for line in script:
            who = cast["same"].get(line["who"], line["who"])
            if who not in cast["voices"] or not line["text"].strip() or line["who"].startswith("shed") or only and not any(line["id"].startswith(o) for o in only): continue
            m = more.get(line["id"], {}); how = m.get("how") or more.get("who:" + line["who"], "") + (line.get("how") or "natural, low key, conversational"); says = m.get("says") or line["text"].replace("\n\n", " ... ")
            record(os.path.join(out, f"{line['id']}.{seed}.wav"), how, says, seed, os.path.join(out, f"{who}.wav"))
print("done", flush=True)
