"""Collect what people say from the code of the game: script.json holds one entry for each line on the screen, with who says it and only the words between the quotation marks.

    python script.py        # in this folder; prints lines whose speaker nobody has named yet

The number of a line is made from its whole text, as in Sounds/Voices.cs. If somebody changes a line, its old recording is no longer found, and
the line is silent until it is recorded again.
"""
import glob, json, os, re

here = os.path.dirname(os.path.abspath(__file__)); root = os.path.join(here, "..", "..", ".."); old = {}
path = os.path.join(here, "script.json")
if os.path.exists(path): old = {l["id"]: l for l in json.load(open(path, encoding="utf-8"))}
names = [("Oyuki", "oyuki"), ("oldest bride", "oyuki"), ("Granny Suma", "suma"), ("headman", "headman"), ("Chiyo", "chiyo"), ("Otama", "otama"), ("woman with the jug", "otama"), ("Kichi", "kichi"), ("Jinbei", "jinbei"), ("bearer", "jinbei"), ("the smith", "smith"), ("Tokuji", "tokuji"), ("always this hot", "tokuji"), ("Toyo", "toyo"), ("Kume", "kume"), ("Gosuke", "woodman"), ("Kanbei", "kanbei"), ("Roku", "roku"), ("Genpachi", "genpachi"), ("old man with the net", "genpachi")]

def joined(says):
    """A comma in front of "she says" is a full stop, unless the sentence goes on in small letters."""
    return " ".join(s[:-1] + "." if s.endswith(",") and (i + 1 == len(says) or says[i + 1][0].isupper()) else s for i, s in enumerate(says))

def number(text):
    h = 2166136261
    for c in text: h = (h ^ ord(c)) * 16777619 & 0xffffffff
    return f"{h:08x}"

def counted(text):
    """Where the code puts a number from one to ten into a line, each of the ten is a line."""
    word = re.search(r"\{(Said|Word)\((?:[^{}])*\)\}", text)
    if not word: return [] if "{" in text else [text]
    return [text[:word.start()] + n + ("!" if word[1] == "Said" else "") + text[word.end():] for n in ("One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine", "Ten")]

script, missing = [], []
for file in sorted(glob.glob(os.path.join(root, "**", "*.cs"), recursive=True)):
    if re.search(r"(^|/)(obj|bin|Art)/", os.path.relpath(file, root)): continue
    code = open(file, encoding="utf-8").read()
    for text in [t for m in re.finditer(r'"((?:[^"\\\n]|\\.)*“(?:[^"\\\n]|\\.)*)"', code) for t in counted(m[1])]:
        says = [s.strip() for s in re.findall("“([^”]*)”", text)]
        if not says or len(says[0]) < 3 or "IndexOf" in text: continue
        id = number(text); who = old.get(id, {}).get("who") or next((w for n, w in names if n in re.sub("“[^”]*”", "", text)), None)
        if any(l["id"] == id for l in script): continue
        # A note on the map, a board on a post, a paper on a wall and what the hunter picks: words that are read.
        if who in (None, "?") or id not in old:
            if re.search(r"”\\n[^“]*$", text) or text.startswith(("Take it: “", "Below it stands")) or file.endswith("Guidepost.cs"): who = "-"
        line = {"id": id, "who": who or "?", "says": joined(says), "text": text}
        if "parts" in old.get(id, {}): line["parts"] = old[id]["parts"]
        for more in ("how", "gap"):
            if more in old.get(id, {}): line[more] = old[id][more]
        script.append(line)
        # The vixen speaks with the voice of the one whose face she wears. Sounds/Voices.cs puts the name in front of the line when it is the bearer.
        if file.endswith("Coldfire.cs") and line["who"] != "-":
            worn = "jinbei: " + text; more = old.get(number(worn), {}); script.append({**line, "id": number(worn), "who": "jinbei", "text": worn, **{k: more[k] for k in ("how",) if k in more}})
        # What those who pass by know of the hunter is said by whoever is met first, each in their own voice. Sounds/Voices.cs puts the name in front.
        if re.search(r'\["passing\.[^"]+"\] = "' + re.escape(text), code):
            line["who"] = who = "-"
            for one in ("woodman", "palmer", "goatgirl", "oilman", "midwife", "burner"):
                own = f"{one}: {text}"; more = old.get(number(own), {}); script.append({**line, "id": number(own), "who": one, "text": own, **{k: more[k] for k in ("how",) if k in more}})
        if not who: missing.append(f'{id} {os.path.basename(file)[:-3]} {text}')
json.dump(script, open(path, "w", encoding="utf-8"), indent=1, ensure_ascii=False); print(len(script), "lines"); print("\n".join(missing))
