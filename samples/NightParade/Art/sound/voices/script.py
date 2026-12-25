"""Collect what people say from the code of the game: script.json holds one entry for each line on the screen, with who says it and only the words between the quotation marks.

    python script.py        # in this folder; prints lines whose speaker nobody has named yet

The number of a line is made from its whole text, as in Sounds/Voices.cs. If somebody changes a line, its old recording is no longer found, and
the line is silent until it is recorded again.
"""
import glob, json, os, re

here = os.path.dirname(os.path.abspath(__file__)); root = os.path.join(here, "..", "..", ".."); old = {}
path = os.path.join(here, "script.json")
if os.path.exists(path): old = {l["id"]: l for l in json.load(open(path, encoding="utf-8"))}
names = [("Oyuki", "oyuki"), ("oldest bride", "oyuki"), ("Granny Suma", "suma"), ("headman", "headman"), ("Chiyo", "chiyo"), ("Otama", "otama"), ("woman with the jug", "otama"), ("Kichi", "kichi"), ("Jinbei", "jinbei"), ("bearer", "jinbei"), ("the smith", "smith")]

def number(text):
    h = 2166136261
    for c in text: h = (h ^ ord(c)) * 16777619 & 0xffffffff
    return f"{h:08x}"

script, missing = [], []
for file in sorted(glob.glob(os.path.join(root, "**", "*.cs"), recursive=True)):
    if re.search(r"(^|/)(obj|bin|Art)/", os.path.relpath(file, root)): continue
    code = open(file, encoding="utf-8").read()
    for m in re.finditer(r'"((?:[^"\\\n]|\\.)*“(?:[^"\\\n]|\\.)*)"', code):
        text = m[1]; says = [s.strip() for s in re.findall("“([^”]*)”", text)]
        if not says or len(says[0]) < 3: continue
        id = number(text); who = old.get(id, {}).get("who") or next((w for n, w in names if n in re.sub("“[^”]*”", "", text)), None)
        if any(l["id"] == id for l in script): continue
        line = {"id": id, "who": who or "?", "says": " ".join(says), "text": text}
        if "parts" in old.get(id, {}): line["parts"] = old[id]["parts"]
        if "how" in old.get(id, {}): line["how"] = old[id]["how"]
        script.append(line)
        if not who: missing.append(f'{id} {os.path.basename(file)[:-3]} {text}')
json.dump(script, open(path, "w", encoding="utf-8"), indent=1, ensure_ascii=False); print(len(script), "lines"); print("\n".join(missing))
