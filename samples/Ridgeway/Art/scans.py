"""Downloads the CC0 scans of Ridgeway and turns them into the files in Assets/Scans.

    python3 scans.py fetch SOURCES
    python3 scans.py pack SOURCES ../Assets/Scans

Needs Pillow, NumPy and, for the props, gltfpack 1.3 (npx gltfpack@1.3.0).
"""
import io, json, os, pathlib, subprocess, sys, urllib.request, zipfile

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

HAVEN = ["leafy_grass", "cliff_side", "ganges_river_pebbles", "dry_mud_field_001", "leaves_forest_ground", "bark_willow_02",
         "bark_brown_02", "damaged_plaster", "clay_roof_tiles_03", "grey_roof_tiles_02", "rough_wood", "old_planks_02",
         "castle_wall_varriation", "brick_wall_005", "brown_leather"]
AMBIENT = ["LeafSet001", "LeafSet010", "LeafSet019", "LeafSet024"]
MODELS = ["boulder_01", "namaqualand_boulder_05", "rock_moss_set_02", "wine_barrel_01"]


def get(url):
    return urllib.request.urlopen(urllib.request.Request(url, headers={"User-Agent": "Mozilla/5.0"}), timeout=120).read()


def fetch(out):
    for name in HAVEN:
        files = json.loads(get(f"https://api.polyhaven.com/files/{name}"))
        for key, short in [("Diffuse", "color"), ("nor_gl", "normal"), ("Rough", "rough"), ("AO", "ao"), ("Displacement", "height")]:
            to = out / f"{name}-{short}.jpg"
            if key in files and not to.exists():
                to.write_bytes(get(files[key]["1k"]["jpg"]["url"]))
        print(name, sorted(k for k in files if k[0].isupper() or k == "nor_gl"))
    for name in AMBIENT:
        to = out / name
        if not to.exists():
            zipfile.ZipFile(io.BytesIO(get(f"https://ambientcg.com/get?file={name}_1K-PNG.zip"))).extractall(to)
        print(name, [p.name for p in to.iterdir()])
    for name in MODELS:
        gltf = json.loads(get(f"https://api.polyhaven.com/files/{name}"))["gltf"]["1k"]["gltf"]
        folder = out / name
        folder.mkdir(exist_ok=True)
        if not (folder / f"{name}.gltf").exists():
            (folder / f"{name}.gltf").write_bytes(get(gltf["url"]))
            for path, file in gltf["include"].items():
                (folder / path).parent.mkdir(parents=True, exist_ok=True)
                (folder / path).write_bytes(get(file["url"]))
        print(name)


def linear(image):
    a = np.asarray(image.convert("RGB"), np.float32) / 255
    return np.where(a <= .04045, a / 12.92, ((a + .055) / 1.055) ** 2.4)


def srgb(a):
    a = np.clip(a, 0, 1)
    return Image.fromarray((np.where(a <= .0031308, a * 12.92, 1.055 * a ** (1 / 2.4) - .055) * 255 + .5).astype(np.uint8))


def tone(image, mean, keep=.6):
    """Give a picture a mean linear color and keep only a share of its own hues, so the game can tint it."""
    a = linear(image)
    grey = a.mean(2, keepdims=True)
    a = grey + (a - a.mean((0, 1)) / grey.mean() * grey) * keep
    return srgb(a / np.maximum(a.mean((0, 1)), 1e-4) * np.array(mean, np.float32))


def grade(image, saturation=1, gain=(1, 1, 1)):
    a = linear(image)
    grey = a.mean(2, keepdims=True)
    return srgb((grey + (a - grey) * saturation) * np.array(gain, np.float32))


def jpg(image, path, size=1024, quality=84):
    image.convert("RGB").resize((size, size), Image.LANCZOS).save(path, quality=quality, subsampling=0 if "normal" in path.name else 2)


CELL = 512
GLTFPACK = os.environ.get("GLTFPACK", "npx --yes gltfpack@1.3.0").split()


def leaves(folder, picks=None):
    """Cut every leaf out of an ambientCG set. They all hang from their stem at the lower end after a turn."""
    name = folder.name
    color = Image.open(folder / f"{name}_1K-PNG_Color.png").convert("RGB")
    alpha = Image.open(folder / f"{name}_1K-PNG_Opacity.png").convert("L").resize(color.size)
    mask = np.asarray(alpha) > 100
    # Flood regions on a smaller copy.
    small = mask[::4, ::4]
    seen, boxes = np.zeros_like(small, int), []
    for y, x in zip(*np.nonzero(small)):
        if seen[y, x]:
            continue
        stack, cells = [(y, x)], []
        seen[y, x] = len(boxes) + 1
        while stack:
            a, b = stack.pop()
            cells.append((a, b))
            for c, d in ((a + 1, b), (a - 1, b), (a, b + 1), (a, b - 1)):
                if 0 <= c < small.shape[0] and 0 <= d < small.shape[1] and small[c, d] and not seen[c, d]:
                    seen[c, d] = len(boxes) + 1
                    stack.append((c, d))
        cells = np.array(cells)
        boxes.append((len(cells), cells.min(0) * 4, cells.max(0) * 4 + 4))
    boxes = sorted([b for b in boxes if b[0] > 300], key=lambda b: (b[1][0] // 200, b[1][1]))
    out = []
    for _, (top, left), (bottom, right) in boxes:
        piece = color.crop((left, top, right, bottom)).convert("RGBA")
        piece.putalpha(alpha.crop((left, top, right, bottom)))
        out.append(piece)
    return [out[i] for i in picks] if picks else out


def stamp(cell, leaf, at, turn, length, shade=1.):
    """Paste a leaf that grows from a point. Its stem is at the lower middle of its picture."""
    scale = length / leaf.height
    leaf = leaf.resize((max(2, int(leaf.width * scale)), max(2, int(length))), Image.LANCZOS)
    pad = Image.new("RGBA", (2 * int(length) + 40,) * 2)
    middle = pad.width // 2
    pad.paste(leaf, (middle - leaf.width // 2, middle - leaf.height))
    pad = pad.rotate(-turn, Image.BICUBIC)
    if shade != 1:
        r, g, b, a = pad.split()
        pad = Image.merge("RGBA", [c.point(lambda v: min(255, int(v * shade))) for c in (r, g, b)] + [a])
    whole = Image.new("RGBA", cell.size)
    whole.paste(pad, (int(at[0]) - middle, int(at[1]) - middle))
    # A soft dark rim below each leaf separates it from the ones behind.
    under = whole.getchannel("A").filter(ImageFilter.GaussianBlur(5)).point(lambda v: v // 2)
    dark = Image.new("RGBA", cell.size, (0, 0, 0, 255))
    dark.putalpha(Image.fromarray(np.minimum(np.asarray(under), np.asarray(cell.getchannel("A")))))
    cell.alpha_composite(dark)
    cell.alpha_composite(whole)


def spray(set_of_leaves, count, length, seed, twig=(74, 58, 44), spread=62):
    """A twig that leaves the lower middle of the cell, with leaves on both sides."""
    rng = np.random.default_rng(seed)
    cell = Image.new("RGBA", (CELL, CELL))
    draw = ImageDraw.Draw(cell)
    lean = rng.uniform(-50, 50)
    way = lambda t: (CELL / 2 + lean * np.sin(t * 2.6), CELL - 12 - t * (CELL - 40 - length * .95))
    for k in range(40):
        draw.line([way(k / 40), way((k + 1) / 40)], fill=(*twig, 255), width=int(8 - 5 * k / 40))
    for k in range(count):
        t = .16 + .84 * k / (count - 1)
        side = 0 if k == count - 1 else 1 if k % 2 else -1
        at = way(t)
        stamp(cell, set_of_leaves[int(rng.integers(len(set_of_leaves)))], at, side * (spread * (1.15 - .4 * t) + rng.uniform(-14, 14)) - lean * .1,
              length * rng.uniform(.8, 1.1) * (1 if t > .3 else .85), rng.uniform(.78, 1.12))
    return cell


def blossom(seed):
    """Five notched petals with stamens, many of them on a twig. Drawn here, like the birch bark."""
    rng = np.random.default_rng(seed)
    flower = Image.new("RGBA", (256, 256))
    for k in range(5):
        petal = Image.new("RGBA", (256, 256))
        d = ImageDraw.Draw(petal)
        for r in range(40):
            f = r / 40
            shade = int(205 + 45 * f)
            d.ellipse((94 + 34 * f, 22 + 40 * f, 162 - 34 * f, 118 - 14 * f), fill=(248, shade, int(214 + 30 * f), 255))
        d.polygon([(128, 34), (119, 14), (137, 14)], fill=(0, 0, 0, 0))
        for v in range(-3, 4):
            d.line([(128, 118), (128 + v * 9, 44)], fill=(236, 176, 194, 255), width=1)
        flower.alpha_composite(petal.rotate(72 * k + rng.uniform(-6, 6), Image.BICUBIC))
    d = ImageDraw.Draw(flower)
    for k in range(14):
        a, r = rng.uniform(0, 6.28), rng.uniform(14, 34)
        d.line([(128, 128), (128 + r * np.cos(a), 128 + r * np.sin(a))], fill=(214, 120, 140, 255), width=2)
        d.ellipse((125 + r * np.cos(a), 125 + r * np.sin(a), 131 + r * np.cos(a), 131 + r * np.sin(a)), fill=(226, 182, 70, 255))
    cell = Image.new("RGBA", (CELL, CELL))
    draw = ImageDraw.Draw(cell)
    draw.line([(256, 500), (240, 330), (266, 170), (256, 60)], fill=(70, 46, 40, 255), width=7, joint="curve")
    for k in range(26):
        size = int(rng.uniform(80, 128))
        t = rng.uniform(0, 1)
        x, y = 250 + rng.normal(0, 85), 70 + 380 * t
        one = flower.resize((size, max(20, int(size * rng.uniform(.55, 1)))), Image.LANCZOS).rotate(rng.uniform(0, 360), Image.BICUBIC, expand=True)
        dim = rng.uniform(.82, 1)
        one = Image.merge("RGBA", [c.point(lambda v: int(v * dim)) for c in one.split()[:3]] + [one.getchannel("A")])
        x, y = np.clip(x, 70, 442) - one.width / 2, np.clip(y, 70, 452) - one.height / 2
        cell.alpha_composite(one, (int(max(0, x)), int(max(0, y))))
    return cell, flower.resize((400, 400), Image.LANCZOS)


def bleed(cell):
    """Fill the empty part with the color of the nearest leaves, so that smaller images have no dark rims."""
    a = np.asarray(cell.convert("RGBA"), np.float32)
    color, weight = a[..., :3] * (a[..., 3:] / 255), a[..., 3:] / 255
    result = color / np.maximum(weight, 1e-3)
    known = weight[..., 0] > .5
    for radius in (3, 9, 27, 81, 200):
        blur = lambda m: np.asarray(Image.fromarray(np.clip(m, 0, 255).astype(np.uint8)).filter(ImageFilter.BoxBlur(radius)), np.float32)
        w = blur(np.repeat(known[..., None], 3, 2) * 255.)
        c = blur(np.where(known[..., None], result, 0))
        fill = (w[..., 0] > 3) & ~known
        result[fill] = (c / np.maximum(w, 1) * 255)[fill]
        known |= fill
    return np.clip(result, 0, 255)


def foliage(sources, out):
    """Sixteen cells. Rows: maple, birch, cherry and pine sprays; the last column holds single leaves to fall."""
    maple, birch, cherry = leaves(sources / "LeafSet010"), leaves(sources / "LeafSet024"), leaves(sources / "LeafSet001")
    needles = [n.rotate(-90, expand=True) for n in leaves(sources / "LeafSet019")]
    print("leaves", len(maple), len(birch), len(cherry), len(needles), [n.size for n in needles])
    cells = []
    for kind, (set_, count, length) in enumerate([(maple, 8, 190), (birch, 12, 98), (cherry, 11, 138)]):
        cells += [spray(set_, count, length, 10 * kind + k) for k in range(3)]
        one = Image.new("RGBA", (CELL, CELL))
        stamp(one, set_[0], (256, 480), 0, 440)
        cells.append(one)
    for n in needles[-2:]:
        one = Image.new("RGBA", (CELL, CELL))
        n = n.resize((int(n.width * 490 / n.height), 490), Image.LANCZOS)
        one.alpha_composite(n.crop((max(0, n.width // 2 - 250), 0, n.width // 2 + 250, 490)), (max(0, 256 - n.width // 2), 14))
        cells.append(one)
    many, single = blossom(5)
    cells.append(many)
    one = Image.new("RGBA", (CELL, CELL))
    one.alpha_composite(single, (56, 56))
    cells.append(one)
    color, alpha = Image.new("RGB", (4 * CELL, 4 * CELL)), Image.new("L", (4 * CELL, 4 * CELL))
    # The mean linear color of each row. The game multiplies it by the color of the kind and of the season.
    for i, cell in enumerate(cells):
        a = np.asarray(cell.getchannel("A"), np.float32) / 255
        rgb = linear(Image.fromarray(bleed(cell).astype(np.uint8)))
        if i < 14:
            mean = (rgb * a[..., None]).sum((0, 1)) / a.sum()
            grey, tint = rgb.mean(2, keepdims=True), mean / mean.mean()
            # Keep blemishes, but not the green of the scan.
            rgb = (grey + (rgb - grey * tint) * .7) / mean.mean() * .42
        color.paste(srgb(rgb), (i % 4 * CELL, i // 4 * CELL))
        alpha.paste(cell.getchannel("A"), (i % 4 * CELL, i // 4 * CELL))
    color.save(out / "foliage.jpg", quality=86)
    alpha.save(out / "foliage-alpha.jpg", quality=80)


def birch_bark(sources, out):
    """White paper with dark lenticels over the relief of a scanned bark."""
    rng = np.random.default_rng(4)
    relief = np.asarray(Image.open(sources / "bark_willow_02-height.jpg").convert("L").resize((1024, 1024)), np.float32) / 255
    relief -= np.asarray(Image.fromarray((relief * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(30)), np.float32) / 255
    noise = lambda n, m: np.asarray(Image.fromarray((rng.random((n, m)) * 255).astype(np.uint8)).resize((1024, 1024), Image.BICUBIC), np.float32) / 255
    base = .62 + .16 * (noise(64, 5) - .5) + .12 * (noise(9, 7) - .5) + .2 * relief
    marks = Image.new("L", (1024, 1024))
    d = ImageDraw.Draw(marks)
    for _ in range(210):
        x, y, w, h = rng.uniform(0, 1024), rng.uniform(0, 1024), rng.uniform(14, 120), rng.uniform(1, 5)
        for dx in (-1024, 0, 1024):
            d.ellipse((x + dx - w, y - h, x + dx + w, y + h), fill=int(rng.uniform(110, 230)))
    for _ in range(5):
        # Scars of old branches.
        x, y = rng.uniform(100, 924), rng.uniform(80, 944)
        for k in range(120):
            a, r = rng.uniform(0, 6.28), rng.uniform(0, 1) ** .7
            px, py = x + 120 * r * np.cos(a), y + 34 * r * np.sin(a) + 26 * (r * np.cos(a)) ** 2
            d.ellipse((px - 14, py - 5, px + 14, py + 5), fill=235)
    marks = np.asarray(marks.filter(ImageFilter.GaussianBlur(1.6)), np.float32) / 255
    marks *= .55 + .9 * noise(200, 200)
    rgb = base[..., None] * np.array([1, .955, .87]) + (noise(5, 3)[..., None] - .5) * np.array([.1, .02, -.04])
    rgb = rgb * (1 - np.clip(marks, 0, 1)[..., None] * .86)
    jpg(srgb(rgb), out / "birch.jpg")
    height = base - marks * .5
    gy, gx = np.roll(height, -1, 0) - np.roll(height, 1, 0), np.roll(height, -1, 1) - np.roll(height, 1, 1)
    n = np.stack([-gx * 2, gy * 2, np.ones_like(gx)], 2)
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    jpg(Image.fromarray(((n * .5 + .5) * 255).astype(np.uint8)), out / "birch-normal.jpg", 512)


def props(sources, path):
    """Reduce the scanned stones and the barrel and put them into one file, one mesh per part and level."""
    import struct
    import tempfile
    binary, g = bytearray(), {"asset": {"version": "2.0"}, "scene": 0, "scenes": [{"nodes": []}], "nodes": [], "meshes": [], "materials": [],
                              "textures": [], "images": [], "samplers": [{"magFilter": 9729, "minFilter": 9987, "wrapS": 10497, "wrapT": 10497}],
                              "accessors": [], "bufferViews": []}

    def view(data):
        while len(binary) % 4:
            binary.append(0)
        g["bufferViews"].append({"buffer": 0, "byteOffset": len(binary), "byteLength": len(data)})
        binary.extend(data)
        return len(g["bufferViews"]) - 1

    for name, model, ratios, size in [("boulder", "boulder_01", (.035, .027), 1024), ("rock", "namaqualand_boulder_05", (.025, .006), 1024),
                                      ("stone", "rock_moss_set_02", (.12, .035), 1024), ("barrel", "wine_barrel_01", (.3,), 512)]:
        materials = {}
        for level, ratio in enumerate(ratios):
            with tempfile.TemporaryDirectory() as temporary:
                file = pathlib.Path(temporary) / "a.glb"
                subprocess.run([*GLTFPACK, "-i", str(sources / model / f"{model}.gltf"), "-o", str(file), "-si", str(ratio), "-se", "1", "-sa", "-noq", "-kn", "-km"],
                               check=True, stdout=subprocess.DEVNULL)
                data = file.read_bytes()
            length = struct.unpack("<I", data[12:16])[0]
            source, body = json.loads(data[20:20 + length]), data[28 + length:]

            def read(index):
                a = source["accessors"][index]
                v = source["bufferViews"][a["bufferView"]]
                kind = {5126: np.float32, 5123: np.uint16, 5125: np.uint32}[a["componentType"]]
                wide = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]
                row = np.dtype(kind).itemsize * wide
                step, start = v.get("byteStride", row), v.get("byteOffset", 0) + a.get("byteOffset", 0)
                raw = np.frombuffer(body, np.uint8, (a["count"] - 1) * step + row, start)
                return np.lib.stride_tricks.as_strided(raw, (a["count"], row), (step, 1)).copy().view(kind)

            def picture(info, kind):
                image = source["images"][source["textures"][info["index"]]["source"]]
                v = source["bufferViews"][image["bufferView"]]
                small, packed = Image.open(io.BytesIO(body[v.get("byteOffset", 0):v.get("byteOffset", 0) + v["byteLength"]])).convert("RGB"), io.BytesIO()
                small.resize((size, size) if kind != "orm" else (size // 2,) * 2, Image.LANCZOS).save(packed, "JPEG", quality=82)
                g["images"].append({"mimeType": "image/jpeg", "bufferView": view(packed.getvalue())})
                g["textures"].append({"source": len(g["images"]) - 1, "sampler": 0})
                return {"index": len(g["textures"]) - 1}

            part = 0
            for node in source["nodes"]:
                for p in source["meshes"][node["mesh"]]["primitives"] if "mesh" in node else []:
                    if p["material"] not in materials:
                        m = source["materials"][p["material"]]
                        f = m["pbrMetallicRoughness"]
                        orm = picture(f["metallicRoughnessTexture"], "orm")
                        g["materials"].append({"name": f"{name}-{len(materials)}", "pbrMetallicRoughness": {"baseColorTexture": picture(f["baseColorTexture"], "color"), "metallicRoughnessTexture": orm},
                                               "normalTexture": picture(m["normalTexture"], "normal"), "occlusionTexture": orm, **({"doubleSided": True} if m.get("doubleSided") else {})})
                        materials[p["material"]] = len(g["materials"]) - 1
                    at = read(p["attributes"]["POSITION"])
                    if name in ("boulder", "rock", "stone"):
                        # Around the middle, with a third below the ground.
                        low, high = at.min(0), at.max(0)
                        at = at - np.array([(low[0] + high[0]) / 2, low[1] + (high[1] - low[1]) * .22, (low[2] + high[2]) / 2], np.float32)
                    attributes = {}
                    for key, value, kind in [("POSITION", at, "VEC3"), ("NORMAL", read(p["attributes"]["NORMAL"]), "VEC3"), ("TEXCOORD_0", read(p["attributes"]["TEXCOORD_0"]), "VEC2")]:
                        g["accessors"].append({"bufferView": view(value.astype(np.float32).tobytes()), "componentType": 5126, "count": len(value), "type": kind,
                                               **({"min": value.min(0).tolist(), "max": value.max(0).tolist()} if key == "POSITION" else {})})
                        attributes[key] = len(g["accessors"]) - 1
                    indices = read(p["indices"]).astype(np.uint32)
                    g["accessors"].append({"bufferView": view(indices.tobytes()), "componentType": 5125, "count": len(indices), "type": "SCALAR"})
                    title = f"{name}{part}-{level}"
                    print(title, len(indices) // 3, "triangles", (at.max(0) - at.min(0)).round(2))
                    g["meshes"].append({"name": title, "primitives": [{"attributes": attributes, "indices": len(g["accessors"]) - 1, "material": materials[p["material"]]}]})
                    g["nodes"].append({"name": title, "mesh": len(g["meshes"]) - 1})
                    g["scenes"][0]["nodes"].append(len(g["nodes"]) - 1)
                    part += 1
    while len(binary) % 4:
        binary.append(0)
    g["buffers"] = [{"byteLength": len(binary)}]
    text = json.dumps(g, separators=(",", ":")).encode()
    text += b" " * (-len(text) % 4)
    path.write_bytes(struct.pack("<III", 0x46546C67, 2, 28 + len(text) + len(binary)) + struct.pack("<II", len(text), 0x4E4F534A) + text
                     + struct.pack("<II", len(binary), 0x004E4942) + bytes(binary))


def pack(sources, out):
    out.mkdir(parents=True, exist_ok=True)
    read = lambda name: Image.open(sources / f"{name}.jpg")
    # The ground: color, and the height of the detail for blending.
    for name, source, change in [
        ("sward", "leafy_grass", lambda i: tone(i, (.108, .145, .05), .8)),
        ("cliff", "cliff_side", lambda i: grade(i, .28, (2.5, 2.5, 2.6))),
        ("pebbles", "ganges_river_pebbles", lambda i: grade(i, .8, (1.5, 1.45, 1.35))),
        ("earth", "dry_mud_field_001", lambda i: grade(i, 1.1, (1.35, 1.05, .8))),
        ("litter", "leaves_forest_ground", lambda i: grade(i, 1.15, (1.7, 1.45, 1.2))),
    ]:
        jpg(change(read(f"{source}-color")), out / f"{name}.jpg")
        height = np.asarray(read(f"{source}-height").convert("L").resize((512, 512), Image.LANCZOS), np.float32)
        low, high = np.percentile(height, [1, 99])
        jpg(Image.fromarray((np.clip((height - low) / (high - low), 0, 1) * 255).astype(np.uint8)), out / f"{name}-height.jpg", 512)
    # Solid things: color, normal, and occlusion with roughness.
    for name, source, change in [
        ("bark", "bark_willow_02", lambda i: grade(i, .8, (1.1, 1, .92))),
        ("plaster", "damaged_plaster", lambda i: grade(i, .75, (1.35, 1.25, 1.08))),
        ("tiles", "clay_roof_tiles_03", lambda i: grade(i, .85)),
        ("slates", "grey_roof_tiles_02", lambda i: grade(i, 1, (1.15, 1.2, 1.3))),
        ("timber", "rough_wood", lambda i: i),
        ("planks", "old_planks_02", lambda i: i),
        ("rubble", "castle_wall_varriation", lambda i: grade(i, .85, (1.25, 1.2, 1.15))),
        ("brick", "brick_wall_005", lambda i: i),
        ("leather", "brown_leather", lambda i: i),
    ]:
        size = 512 if name in ("leather", "timber") else 1024
        jpg(change(read(f"{source}-color")), out / f"{name}.jpg", size)
        jpg(read(f"{source}-normal"), out / f"{name}-normal.jpg", size, 80)
        flat = lambda kind: read(f"{source}-{kind}").convert("L").resize((512, 512), Image.LANCZOS)
        jpg(Image.merge("RGB", [flat("ao"), flat("rough"), Image.new("L", (512, 512))]), out / f"{name}-orm.jpg", 512, 80)
    birch_bark(sources, out)
    foliage(sources, out)
    props(sources, out / "props.glb")


if __name__ == "__main__":
    if sys.argv[1] == "fetch":
        sources = pathlib.Path(sys.argv[2])
        sources.mkdir(parents=True, exist_ok=True)
        fetch(sources)
    else:
        pack(pathlib.Path(sys.argv[2]), pathlib.Path(sys.argv[3]))
