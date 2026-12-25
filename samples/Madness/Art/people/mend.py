"""Mends the clothes in the files that finish.py, table.py and pack.py have written, once after each of them: blender -b --python mend.py -- FILE.glb ...

Seams: unwrap() of tailor.py cuts a coat into thousands of small islands, each somewhere else on the sheet. The weave repeats, so nobody sees that, but stains and
the way of the threads jumped from one island to the next, and a fold looked like flat triangles. Here each island is turned and moved until its edge lies on the
edge of its neighbour, the longest common edges first. Islands may lie over each other afterwards.

Shade: what lay below a mitten, a pocket or a hood while the shade was measured was black, and it shows on a man with gloves. Cloth is never quite dark now.

Skirt: the skirt of the coat had so few triangles that the sun drew each of them. Close by it gets four for one, bent the way its normals say."""
import json, struct, sys
import numpy as np

WORN = ('clothes', 'gloves', 'mittens', 'wool', 'cap', 'helmet', 'hood_up', 'hood_down', 'pack', 'sweater', 'collar', 'apron', 'lower')


def view(j, start, data, index, width, kind):
    a = j['accessors'][index]; b = j['bufferViews'][a['bufferView']]
    assert not b.get('byteStride') or b['byteStride'] == width * np.dtype(kind).itemsize
    return np.frombuffer(data, kind, a['count'] * width, start + b.get('byteOffset', 0) + a.get('byteOffset', 0)).reshape(-1, width)


def sew(at, uv, faces):
    """New places on the sheet for each point, with how many islands there were and how many are left."""
    n = len(at); _, spot = np.unique(np.round(at, 6), axis=0, return_inverse=True); spot = spot.reshape(-1)
    root = np.arange(n)

    def top(i):
        while root[i] != i: root[i] = root[root[i]]; i = root[i]
        return i
    # What shares a place in space and on the sheet hangs together, although its normal may differ.
    _, same = np.unique(np.column_stack([spot, np.round(uv, 6)]), axis=0, return_inverse=True); same = same.reshape(-1); first = {}
    for i in range(n):
        k = first.setdefault(same[i], i)
        if k != i: root[top(i)] = top(k)
    for a, b, c in faces: root[top(b)] = top(a); root[top(c)] = top(a)
    island = np.array([top(i) for i in range(n)]); names = np.unique(island); members = {k: [] for k in names}
    for i in range(n): members[island[i]].append(i)
    members = {k: np.array(v) for k, v in members.items()}; began = len(members)
    sides = {}
    for f in faces:
        for k in range(3):
            a, b = f[k], f[(k + 1) % 3]; key = (min(spot[a], spot[b]), max(spot[a], spot[b])); sides.setdefault(key, []).append((a, b) if spot[a] < spot[b] else (b, a))
    shared = {}
    for pair in sides.values():
        if len(pair) != 2: continue
        (a, b), (c, d) = pair; p, q = island[a], island[c]
        if p == q: continue
        if p > q: p, q, a, b, c, d = q, p, c, d, a, b
        shared.setdefault((p, q), []).append((a, b, c, d))
    long = lambda e: sum(np.linalg.norm(at[a] - at[b]) for a, b, _, _ in e)
    home = {k: k for k in names}

    def house(k):
        while home[k] != k: k = home[k]
        return k
    uv = uv.astype(np.float64).copy()
    for (p, q), edges in sorted(shared.items(), key=lambda e: (-long(e[1]), e[0])):
        one, two = house(p), house(q)
        if one == two: continue
        still = np.array([i for a, b, _, _ in edges for i in (a, b)]); moved = np.array([i for _, _, c, d in edges for i in (c, d)])
        if len(members[one]) < len(members[two]): one, two, still, moved = two, one, moved, still
        a, b = uv[still], uv[moved]; ma, mb = a.mean(0), b.mean(0); a, b = (a - ma) @ [1, 1j], (b - mb) @ [1, 1j]; turn = np.vdot(b, a); turn = turn / abs(turn) if abs(turn) > 1e-12 else 1
        own = members[two]; z = ((uv[own] - mb) @ [1, 1j]) * turn; uv[own] = np.column_stack([z.real, z.imag]) + ma
        members[one] = np.concatenate([members[one], own]); del members[two]; home[two] = one
    # In whole metres back to the middle of the sheet, where numbers are fine.
    for own in members.values(): uv[own] -= np.round(uv[own].mean(0))
    return uv, began, len(members)


def width(a): return {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}[a['type']]


def rounder(P, N, T, C, J, W, F, piece):
    """Four triangles for each one of a piece. The new points in the middle of the edges lie on the curve that the normals of both ends describe."""
    P, N, T, C, J, W = [list(x) for x in (P, N, T, C, J, W)]; made = {}; faces = []

    def middle(a, b):
        a, b = min(a, b, key=lambda i: tuple(P[i]) + (i,)), max(a, b, key=lambda i: tuple(P[i]) + (i,))
        if (a, b) in made: return made[a, b]
        m = (P[a] + P[b]) / 2; m = m - .5 * .75 * (N[a] * np.dot(m - P[a], N[a]) + N[b] * np.dot(m - P[b], N[b])); n = N[a] + N[b]; n = n / max(np.linalg.norm(n), 1e-9)
        pull = {}
        for i in (a, b):
            for k, w in zip(J[i], W[i]): pull[int(k)] = pull.get(int(k), 0) + float(w) / 2
        best = sorted(pull.items(), key=lambda e: (-e[1], e[0]))[:4]; best += [(0, 0)] * (4 - len(best)); total = sum(w for _, w in best)
        for store, value in ((P, m), (N, n), (T, (T[a] + T[b]) / 2), (C, (C[a] + C[b]) / 2), (J, np.array([k for k, _ in best])), (W, np.array([w / total for _, w in best]))): store.append(value)
        made[a, b] = len(P) - 1; return made[a, b]
    for (a, b, c), mine in zip(F, piece):
        if not mine: faces.append((a, b, c)); continue
        x, y, z = middle(a, b), middle(b, c), middle(c, a); faces += [(a, x, z), (x, b, y), (z, y, c), (x, y, z)]
    return [np.array(x) for x in (P, N, T, C, J, W)] + [np.array(faces)]


def pieces(P, F):
    _, s = np.unique(np.round(P, 6), axis=0, return_inverse=True); s = s.reshape(-1); root = np.arange(s.max() + 1)

    def top(i):
        while root[i] != i: root[i] = root[root[i]]; i = root[i]
        return i
    for a, b, c in s[F]: root[top(b)] = top(a); root[top(c)] = top(a)
    return np.array([top(i) for i in s])


for path in sys.argv[sys.argv.index('--') + 1:]:
    data = open(path, 'rb').read(); size = struct.unpack('<I', data[12:16])[0]; j = json.loads(data[20:20 + size]); start = 28 + size; body = bytearray(data[start:]); near = path.endswith('/man.glb')

    def put(index, values):
        """New numbers for an accessor, at the end of the file when there are more of them."""
        a = j['accessors'][index]; raw = values.tobytes(); b = j['bufferViews'][a['bufferView']]
        if len(values) == a['count']: at = b.get('byteOffset', 0) + a.get('byteOffset', 0); body[at:at + len(raw)] = raw; return
        while len(body) % 4: body.append(0)
        b['byteOffset'], b['byteLength'] = len(body), len(raw); a.pop('byteOffset', None); a['count'] = len(values); body.extend(raw)
        if 'min' in a: a['min'], a['max'] = values.reshape(-1, width(a)).min(0).tolist(), values.reshape(-1, width(a)).max(0).tolist()
    for m in j['meshes']:
        name = m['name'].split('.')[0]
        if name not in WORN: continue
        for p in m['primitives']:
            t = p['attributes']; ids = [t[k] for k in ('POSITION', 'NORMAL', 'TEXCOORD_0', 'COLOR_0', 'JOINTS_0', 'WEIGHTS_0')] + [p['indices']]; types = [{5126: '<f4', 5123: '<u2', 5121: 'u1', 5125: '<u4'}[j['accessors'][i]['componentType']] for i in ids]
            P, N, T, C, J, W, F = [view(j, 0, bytes(body), i, width(j['accessors'][i]), k).copy() for i, k in zip(ids, types)]; F = F.reshape(-1, 3).astype(int); full = 1 if types[3] == '<f4' else np.iinfo(types[3]).max
            T, began, left = sew(P, T, F.tolist()); canvas = C[:, 3] / full * 8 < 1; metal = (C[:, 3] / full * 8 >= 6) & (C[:, 3] / full * 8 < 7); C[canvas, 0] = np.maximum(C[canvas, 0], .55 * full); C[metal, 0] = np.maximum(C[metal, 0], .7 * full)
            if name == 'clothes' and 'man' in path.split('/')[-1]:
                part = pieces(P, F); low = P[:, 1]
                for k in np.unique(part[canvas]):
                    own = part == k; y = low[own]
                    if y.max() < 1.04 and y.min() > .8 or y.min() > 1.1 and y.max() < 1.3: C[own, 0] = np.maximum(C[own, 0], .85 * full)  # A pocket
                    if y.min() < .75 and y.max() > 1.05:
                        out = own & (N[:, 0] * P[:, 0] + N[:, 2] * (P[:, 2] - .03) > 0) & (P[:, 1] < .74) & (N[:, 1] < -.2); N[out, 1] = -.1; N[out] /= np.linalg.norm(N[out], axis=1, keepdims=True)
                        if near and own.sum() < 4000: P, N, T, C, J, W, F = rounder(P, N, T, C.astype(float), J, W, F, own[F[:, 0]]); print('SKIRT', len(P), 'points', len(F), 'triangles')
            for i, k, x in zip(ids, types, (P, N, T, C, J, W, F.reshape(-1))): put(i, (np.round(x) if k != '<f4' else x).astype(k))
            print('SEAMS', path.split('/')[-1], m['name'], began, 'islands, now', left)
    while len(body) % 4: body.append(0)
    j['buffers'][0]['byteLength'] = len(body); text = json.dumps(j, separators=(',', ':')).encode(); text += b' ' * (-len(text) % 4)
    open(path, 'wb').write(struct.pack('<4sII', b'glTF', 2, 28 + len(text) + len(body)) + struct.pack('<I4s', len(text), b'JSON') + text + struct.pack('<I4s', len(body), b'BIN\0') + body)
