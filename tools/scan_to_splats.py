"""Cover the surface of a textured photo scan (.glb or .gltf) with flat Gaussian splats and write them as a PLY file.

Mantis draws splats that were trained from photos. Few of those have a free license, many textured scans do. This makes
splats from such a scan: one per lattice cell of its surface, so that a wall seen at an angle still gets its share. The
result shows no more than the texture of the scan did, and nothing in it depends on the view.

Usage: python3 -I tools/scan_to_splats.py SCAN OUT.ply --spacing METRES [--crop X Y Z X Y Z] [--textured]
Needs numpy and Pillow. Lengths are in the units of the scan.
"""
import argparse
import base64
import io
import json
import os
import struct
import urllib.parse

import numpy as np
from PIL import Image

SPREAD = .62  # Deviation of a splat in lattice steps. Below .55 the wall behind shows through.


def load(path):
    data = open(path, "rb").read()
    folder = os.path.dirname(os.path.abspath(path))
    chunk = None
    if data[:4] == b"glTF":
        size = struct.unpack_from("<I", data, 12)[0]
        doc, chunk = json.loads(data[20:20 + size]), data[28 + size:]
    else:
        doc = json.loads(data)

    def fetch(uri):
        if uri.startswith("data:"):
            return base64.b64decode(uri.split(",", 1)[1])
        file = os.path.abspath(os.path.join(folder, urllib.parse.unquote(uri)))
        if os.path.commonpath([file, folder]) != folder:
            raise SystemExit(f"'{uri}' leaves the folder of the scan.")
        return open(file, "rb").read()

    buffers = [fetch(b["uri"]) if "uri" in b else chunk for b in doc["buffers"]]
    kinds = {5121: np.uint8, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
    widths = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}

    def view(index):
        v = doc["bufferViews"][index]
        start = v.get("byteOffset", 0)
        return buffers[v["buffer"]][start:start + v["byteLength"]], v.get("byteStride")

    def read(index):
        a = doc["accessors"][index]
        raw, stride = view(a["bufferView"])
        kind, width = np.dtype(kinds[a["componentType"]]), widths[a["type"]]
        rows = np.ndarray((a["count"], width), kind, raw, a.get("byteOffset", 0), (stride or kind.itemsize * width, kind.itemsize))
        out = rows.astype(np.float64 if kind.kind == "f" or a.get("normalized") else np.int64)
        return out / np.iinfo(kind).max if a.get("normalized") else out

    pictures = {}

    def picture(material):
        m = doc["materials"][material] if material is not None else {}
        old = m.get("extensions", {}).get("KHR_materials_pbrSpecularGlossiness", {})
        pbr = m.get("pbrMetallicRoughness", {})
        slot = pbr.get("baseColorTexture") or old.get("diffuseTexture") or m.get("emissiveTexture")
        # Factors are linear, texels are not.
        factor = np.array((pbr.get("baseColorFactor") or old.get("diffuseFactor") or [1, 1, 1])[:3])
        if slot is None:
            return np.full((1, 1, 3), factor ** (1 / 2.2), np.float32), 0
        source = doc["textures"][slot["index"]]["source"]
        if source not in pictures:
            image = doc["images"][source]
            raw = fetch(image["uri"]) if "uri" in image else view(image["bufferView"])[0]
            pictures[source] = np.asarray(Image.open(io.BytesIO(raw)).convert("RGB"), np.float32) / 255
        return pictures[source] * np.float32(factor ** (1 / 2.2)), slot.get("texCoord", 0)

    def local(node):
        if "matrix" in node:
            return np.array(node["matrix"], float).reshape(4, 4).T
        m = np.eye(4)
        x, y, z, w = node.get("rotation", [0, 0, 0, 1])
        m[:3, :3] = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                              [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                              [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]]) * node.get("scale", [1, 1, 1])
        m[:3, 3] = node.get("translation", [0, 0, 0])
        return m

    def walk(index, parent):
        node = doc["nodes"][index]
        world = parent @ local(node)
        if "mesh" in node:
            for part in doc["meshes"][node["mesh"]]["primitives"]:
                if part.get("mode", 4) != 4 or "indices" not in part:
                    continue  # Loose points and lines have no surface.
                at = part["attributes"]
                positions = read(at["POSITION"]) @ world[:3, :3].T + world[:3, 3]
                faces = read(part["indices"]).reshape(-1, 3)
                pixels, channel = picture(part.get("material"))
                name = f"TEXCOORD_{channel}"
                yield positions[faces], (read(at[name]) if name in at else np.zeros((len(positions), 2)))[faces], pixels
        for child in node.get("children", []):
            yield from walk(child, world)

    for root in doc["scenes"][doc.get("scene", 0)]["nodes"]:
        yield from walk(root, np.eye(4))


def filtered(pixels, footprint):
    """The picture averaged over the texels that one splat covers."""
    size = int(round(footprint))
    if size <= 1 or min(pixels.shape[:2]) < size:
        return pixels
    padded = np.pad(pixels, ((size, size), (size, size), (0, 0)), "edge").cumsum(0, np.float64).cumsum(1)
    lo, hi = size - size // 2 - 1, size - size // 2 - 1 + size
    h, w = pixels.shape[:2]
    box = padded[hi:hi + h, hi:hi + w] - padded[lo:lo + h, hi:hi + w] - padded[hi:hi + h, lo:lo + w] + padded[lo:lo + h, lo:lo + w]
    return (box / size ** 2).astype(np.float32)


def sample(pixels, uv):
    h, w = pixels.shape[:2]
    x, y = uv[:, 0] % 1 * w - .5, uv[:, 1] % 1 * h - .5
    ix, iy = np.floor(x).astype(int), np.floor(y).astype(int)
    fx, fy = (x - ix)[:, None], (y - iy)[:, None]
    row = lambda dy: pixels[(iy + dy) % h, ix % w] * (1 - fx) + pixels[(iy + dy) % h, (ix + 1) % w] * fx
    return row(0) * (1 - fy) + row(1) * fy


def cover(triangles, uvs, pixels, step):
    """One point for every line of a lattice, along the axis that a triangle faces most, that passes through it."""
    a, b, c = triangles[:, 0], triangles[:, 1], triangles[:, 2]
    cross = np.cross(b - a, c - a)
    area = np.linalg.norm(cross, axis=1)
    keep = area > 0
    triangles, uvs, cross, area = triangles[keep], uvs[keep], cross[keep], area[keep]
    chart = np.abs(np.cross(np.c_[uvs[:, 1] - uvs[:, 0], np.zeros(len(uvs))], np.c_[uvs[:, 2] - uvs[:, 0], np.zeros(len(uvs))])[:, 2])
    pixels = filtered(pixels, step * np.sqrt(chart.sum() * pixels.shape[0] * pixels.shape[1] / area.sum()))
    normals = cross / area[:, None]
    facing = np.abs(normals).argmax(1)
    for axis in range(3):
        u, v = (axis + 1) % 3, (axis + 2) % 3
        t = triangles[facing == axis]
        if len(t) == 0:
            continue
        n, coords = normals[facing == axis], uvs[facing == axis]
        # A shift that no scan has, so that no line hits an edge exactly.
        flat = t[:, :, [u, v]] / step + [.31830989, .57721567]
        low, high = np.ceil(flat.min(1)).astype(int), np.floor(flat.max(1)).astype(int)
        wide = np.maximum(high - low + 1, 0)
        each = wide[:, 0] * wide[:, 1]
        for some in np.array_split(np.arange(len(t)), max(1, int(each.sum()) // 4_000_000 + 1)):
            who = np.repeat(some, each[some])
            if len(who) == 0:
                continue
            nth = np.arange(len(who)) - np.repeat(np.cumsum(each[some]) - each[some], each[some])
            cell = low[who] + np.c_[nth % wide[who, 0], nth // wide[who, 0]]
            p, q, r = flat[who, 0], flat[who, 1], flat[who, 2]
            turn = lambda s, e, o: (e[:, 0] - s[:, 0]) * (o[:, 1] - s[:, 1]) - (e[:, 1] - s[:, 1]) * (o[:, 0] - s[:, 0])
            whole = turn(p, q, r)
            wp, wq = turn(q, r, cell) / whole, turn(r, p, cell) / whole
            hit = (wp >= 0) & (wq >= 0) & (wp + wq < 1)
            who, cell, weights = who[hit], cell[hit], np.c_[wp[hit], wq[hit], 1 - wp[hit] - wq[hit]][:, :, None]
            at = (t[who] * weights).sum(1)
            yield axis, cell, at, n[who], sample(pixels, (coords[who] * weights).sum(1))


def neighbours(axis, cell, depth, step):
    """For each point and each of the eight lattice lines around it, the closest point there or -1."""
    low, span = cell.min(0) - 1, np.ptp(cell, axis=0) + 3
    line = lambda c: ((axis * span[0] + c[:, 0] - low[0]) * span[1] + c[:, 1] - low[1])
    reach = np.ptp(depth) + 4 * step
    near = (depth - depth.min() + step) / reach
    key = line(cell) + near
    order = np.argsort(key)
    ranked = key[order]
    for dx in (-1, 0, 1):
        for dy in (-1, 0, 1):
            if dx or dy:
                wanted = line(cell + [dx, dy]) + near
                after = np.searchsorted(ranked, wanted).clip(1, len(ranked) - 1)
                best = np.where(wanted - ranked[after - 1] < ranked[after] - wanted, after - 1, after)
                found = np.abs(ranked[best] - wanted) * reach < 2 * step
                yield np.where(found, order[best], -1)


def quaternions(x, y, z):
    """Rotations (w, x, y, z) whose axes are the given columns."""
    m = np.stack([x, y, z], 2)
    q = np.empty((len(m), 4))
    trace = np.stack([m[:, 0, 0] + m[:, 1, 1] + m[:, 2, 2], m[:, 0, 0] - m[:, 1, 1] - m[:, 2, 2],
                      m[:, 1, 1] - m[:, 0, 0] - m[:, 2, 2], m[:, 2, 2] - m[:, 0, 0] - m[:, 1, 1]], 1)
    case = trace.argmax(1)
    skew = [m[:, 2, 1] - m[:, 1, 2], m[:, 0, 2] - m[:, 2, 0], m[:, 1, 0] - m[:, 0, 1]]
    pair = lambda i, j: m[:, i, j] + m[:, j, i]
    rows = {0: [None, *skew], 1: [skew[0], None, pair(0, 1), pair(0, 2)], 2: [skew[1], pair(0, 1), None, pair(1, 2)], 3: [skew[2], pair(0, 2), pair(1, 2), None]}
    for k, row in rows.items():
        s = case == k
        large = np.sqrt(np.maximum(1 + trace[s, k], 1e-12)) / 2
        for i, value in enumerate(row):
            q[s, i] = large if value is None else value[s] / (4 * large)
    return q / np.linalg.norm(q, axis=1, keepdims=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("scan")
    parser.add_argument("out")
    parser.add_argument("--spacing", type=float, required=True, help="distance between splats, in units of the scan")
    parser.add_argument("--crop", type=float, nargs=6, metavar=("X", "Y", "Z", "X2", "Y2", "Z2"))
    parser.add_argument("--textured", action="store_true", help="leave out parts without a texture, such as a pedestal")
    o = parser.parse_args()
    if not o.spacing > 0:
        parser.error("--spacing must be positive")

    found = []
    for triangles, uvs, pixels in load(o.scan):
        if o.textured and pixels.size == 3:
            continue
        if o.crop:
            inside = ((triangles.max(1) >= o.crop[:3]) & (triangles.min(1) <= o.crop[3:])).all(1)
            triangles, uvs = triangles[inside], uvs[inside]
        if len(triangles):
            found += cover(triangles, uvs, pixels, o.spacing)
    if not found:
        raise SystemExit("Nothing of the scan is left.")
    axis = np.concatenate([np.full(len(f[1]), f[0]) for f in found])
    cell, at, normal, color = (np.concatenate([f[k] for f in found]) for k in (1, 2, 3, 4))
    if o.crop:
        inside = ((at >= o.crop[:3]) & (at <= o.crop[3:])).all(1)
        axis, cell, at, normal, color = axis[inside], cell[inside], at[inside], normal[inside], color[inside]

    depth = at[np.arange(len(at)), axis]
    around = list(neighbours(axis, cell, depth, o.spacing))
    # Long slivers between parts that do not belong together are common in scans. They would draw dotted lines.
    keep = sum((n >= 0).astype(int) for n in around) > 2
    if not keep.any():
        raise SystemExit("The spacing is too large for this scan.")
    axis, cell, at, normal, color = axis[keep], cell[keep], at[keep], normal[keep], color[keep]
    around = list(neighbours(axis, cell, depth[keep], o.spacing))
    # A splat covers more than one triangle of a dense scan, so it faces the way its surroundings do.
    smooth = normal.copy()
    for n in around:
        same = (n >= 0) & ((normal * normal[n]).sum(1) > .3)
        smooth[same] += normal[n[same]]
    normal = smooth / np.linalg.norm(smooth, axis=1, keepdims=True)

    # The lattice step on the surface: one along each of the two other axes. Its ellipse has the axes of the splat.
    row = np.arange(len(at))
    steep = np.where(np.abs(normal[row, axis]) < .4, np.copysign(.4, normal[row, axis]), normal[row, axis])
    first, second = np.zeros_like(at), np.zeros_like(at)
    u, v = (axis + 1) % 3, (axis + 2) % 3
    first[row, u] = second[row, v] = 1
    first[row, axis], second[row, axis] = -normal[row, u] / steep, -normal[row, v] / steep
    xx, xy, yy = (first * first).sum(1), (first * second).sum(1), (second * second).sum(1)
    angle = .5 * np.arctan2(2 * xy, xx - yy)
    cos, sin = np.cos(angle)[:, None], np.sin(angle)[:, None]
    one, two = first * cos + second * sin, second * cos - first * sin
    # The covariance sum of the two steps has these axes only if they are orthogonal, which the angle makes them.
    long, short = np.linalg.norm(one, axis=1), np.linalg.norm(two, axis=1)
    one, two = one / long[:, None], two / short[:, None]
    scales = np.stack([long, short, np.full(len(at), .12)], 1) * o.spacing * SPREAD
    rotation = quaternions(one, two, np.cross(one, two))

    # Splats blur into their neighbours. Push each color until the blurred ones show the picture.
    target = color.astype(np.float64)
    shown = target.copy()
    pull = []
    for n in around:
        away = at[n] - at
        distance = (away * one).sum(1) ** 2 / scales[:, 0] ** 2 + (away * two).sum(1) ** 2 / scales[:, 1] ** 2
        pull.append((n, np.where(n >= 0, np.exp(-.5 * distance), 0)[:, None]))
    total = 1 + sum(w for _, w in pull)
    for _ in range(4):
        shown += target - (shown + sum(w * shown[n] for n, w in pull)) / total
        shown = shown.clip(0, 1)

    names = ["x", "y", "z", "f_dc_0", "f_dc_1", "f_dc_2", "opacity", "scale_0", "scale_1", "scale_2", "rot_0", "rot_1", "rot_2", "rot_3"]
    rows = np.concatenate([at, (shown - .5) / .28209479177387814, np.full((len(at), 1), 4.6), np.log(scales), rotation], 1).astype("<f4")
    with open(o.out, "wb") as file:
        file.write(("ply\nformat binary_little_endian 1.0\nelement vertex %d\n%send_header\n" % (len(rows), "".join(f"property float {n}\n" for n in names))).encode())
        file.write(rows.tobytes())
    print(json.dumps({"splats": len(rows), "min": at.min(0).round(3).tolist(), "max": at.max(0).round(3).tolist()}))


if __name__ == "__main__":
    main()
