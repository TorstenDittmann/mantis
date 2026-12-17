"""Generate Pelagic's original skinned reef manta. Python 3, standard library only."""
from math import cos, sin, pi, tau, sqrt, exp, radians
from pathlib import Path
from random import Random
from struct import pack
import json

nodes, pivots = [], []
positions, normals, colors, joints, weights, indices = [], [], [], [], [], []
views, accessors, animations, binary = [], [], [], bytearray()
rng = Random(731)

def sub(a, b):
    return tuple(x-y for x, y in zip(a, b))

def cross(a, b):
    return tuple(a[i-2]*b[i-1] - a[i-1]*b[i-2] for i in range(3))

def unit(v):
    length = sqrt(sum(a*a for a in v))
    return tuple(a/length for a in v)

def mix(a, b, t):
    return tuple(x+(y-x)*t for x, y in zip(a, b))

def smooth(t):
    t = max(0, min(1, t))
    return t*t*(3-2*t)

def linear(c):
    c /= 255
    return c/12.92 if c < .04045 else ((c+.055)/1.055)**2.4

def bone(name, pivot, parent=None):
    i = len(nodes)
    local = pivot
    if parent is not None:
        nodes[parent].setdefault("children", []).append(i)
        local = sub(pivot, pivots[parent])
    nodes.append(dict(name=name, translation=local))
    pivots.append(pivot)
    return i

body = bone("Disc", (0, 0, 0))
wings, horns, tail = {}, {}, []
for side in (-1, 1):
    prefix = "Port " if side == -1 else "Starboard "
    shoulder = bone(prefix+"root", (.45*side, 0, .18), body)
    wing = bone(prefix+"fin", (1.46*side, 0, 0), shoulder)
    tip = bone(prefix+"tip", (2.68*side, .04, -.32), wing)
    wings[side] = [body, shoulder, wing, tip]
    horns[side] = bone(prefix+"lobe", (.45*side, .02, 1.12), body)
for i in range(5):
    tail.append(bone(f"Tail {i}", (0, .02, -1-i*.7), tail[-1] if tail else body))

def vertex(p, n, c, skin):
    a, b, w = skin
    positions.append(p)
    normals.append(unit(n))
    colors.append(tuple(linear(channel) for channel in c))
    joints.append((a, b, 0, 0))
    weights.append((1-w, w, 0, 0))

def grid(rows, columns, sample):
    for i in range(rows+1):
        for j in range(columns+1):
            index = len(positions)
            vertex(*sample(i/rows, j/columns))
            if i and j:
                start = index - columns - 2
                indices.extend([start, index-1, index, start, index, start+1])

blue, indigo = (25, 85, 137), (9, 27, 64)
aqua, pearl, black = (65, 216, 232), (227, 255, 245), (5, 16, 39)
base = (body, body, 0)

def rig(x):
    chain = wings[1 if x >= 0 else -1]
    return along(chain, abs(x), [.22, 1, 2.06, 3.29])

def along(chain, d, breaks):
    for i in range(len(chain)-1):
        if d < breaks[i+1]:
            w = smooth((d-breaks[i])/(breaks[i+1]-breaks[i]))
            return chain[i], chain[i+1], w
    return chain[-1], chain[-1], 0

def disc(x, a):
    u = min(abs(x)/3.7, 1)
    v = (1-cos(a))*.5
    front = 1.39 - 1.86*u**1.18 - .13*u**7
    rear = -1.56 + .96*u**.57 + .31*sin(pi*u)
    z = front + (rear-front)*v
    arch = .09*cos(a)*(1-u) + .075*sin(a)**2 + .16*u**4
    thick = (.106+.292*exp(-18*u*u))*(1-u**8)**.6
    return x, arch+thick*sin(a), z

def surface(x, a):
    dx = sub(disc(x+.001, a), disc(x-.001, a))
    da = sub(disc(x, a+.001), disc(x, a-.001))
    return disc(x, a), unit(cross(dx, da))

def mantle(s, t):
    x, a = 7.396*(s-.5), tau*t
    u, v = abs(x)/3.7, .5-.5*cos(a)
    p, n = surface(x, a)
    # Swept ivory shoulder patches, indigo saddle and a luminous trailing edge.
    ink = mix(indigo, blue, .4 + .34*sin(6*u + 5*v))
    if t <= .5:
        stripe = exp(-((v - .16 - .065*sin(u*10))/.075)**2)
        strength = smooth((u-.04)/.18) * (.15+.85*exp(-((u-.33)/.16)**2))
        ink = mix(ink, pearl, stripe*strength)
        ink = mix(ink, aqua, .77*exp(-((v-.85+.074*sin(6*u))/.046)**2)*smooth(3*u))
        ink = mix(ink, blue, .34*exp(-((v-.50)/.23)**2))
    else:
        ink = mix(ink, (184, 232, 232), .97*smooth(-sin(a)*2.8) * (1-.75*u**3))
    ink = mix(ink, aqua, .69*smooth(1-abs(sin(a))*7))
    return p, n, ink, rig(x)

grid(84, 52, mantle)

def sphere(center, size, color, skin=base, detail=8):
    def sample(u, v):
        a, b = (u-.5)*(pi-.002), v*tau
        d = (sin(a), cos(a)*sin(b), cos(a)*cos(b))
        p = tuple(x+r*i for x, r, i in zip(center, size, d))
        return p, tuple(i/r for r, i in zip(size, d)), color, skin
    grid(detail, detail+2, sample)

def spot(x, a, radius, color):
    # Surface discs are attached to the same pairs of joints as the fin.
    p, n = surface(x, a)
    p = tuple(v+w*.009 for v, w in zip(p, n))
    e = unit(cross(n, (1, 0, 0)))
    f = cross(n, e)
    k = len(positions)
    for i in range(7):
        theta = tau*i/7
        q = tuple(b+radius*(cos(theta)*d+sin(theta)*g) for b, d, g in zip(p, e, f))
        vertex(q, n, color, rig(q[0]))
        if i >= 2:
            indices.extend([k, k+i-1, k+i])

for side in (-1, 1):
    for i in range(26):
        x = .47+i*.112
        spot(side*x, 1.88 + .29*sin(x*2), .018+.018*sin(i*.21)**2, pearl)
    for i in range(85):
        spot(side*rng.uniform(.21, 3.26), rng.uniform(.58, 2.55),
             rng.uniform(.009, .036), mix(aqua, pearl, rng.random()))
    # Dark eye sockets, amber iris and a tiny white catchlight.
    sphere((.643*side, .10, 1.068), (.175, .142, .168), indigo)
    sphere((.709*side, .11, 1.16), (.107, .097, .098), (241, 177, 81))
    sphere((.738*side, .122, 1.193), (.085, .079, .074), black)
    sphere((.764*side, .152, 1.248), (.024, .023, .022), pearl, detail=4)

    def lobe(u, v):
        # Cephalic fins roll inward at the outer end.
        a = tau*v
        r = .17*(1-u**2.5)+.006
        angle = side*(.08+u*1.68)
        dx, dy = r*cos(a), r*.52*sin(a)
        x = side*(.465+.133*sin(pi*u)) + dx*cos(angle)-dy*sin(angle)
        y = -.02+.10*u-.115*sin(u*pi) + dx*sin(angle)+dy*cos(angle)
        z = 1.068 + .965*u
        n = (cos(a)*cos(angle)-sin(a)*sin(angle), cos(a)*sin(angle)+sin(a)*cos(angle), .18)
        c = mix(blue, pearl, .85*smooth(.52-side*n[0]))
        return (x, y, z), n, c, (body, horns[side], smooth(4*u))
    grid(13, 12, lobe)
    for j in range(5):
        def gill(u, v):
            x = side*(.18+.36*u)
            a = 5.47-.18*j+.09*sin(u*pi)+.024*v
            p, n = surface(x, a)
            return (x, p[1]-.007, p[2]), n, blue, rig(x)
        grid(7, 1, gill)

sphere((0, .025, 1.306), (.545, .148, .112), pearl, detail=12)
sphere((0, .052, 1.335), (.525, .11, .112), black, detail=12)

def whip(u, v):
    r = .077*(1-u)**2 + .012
    a = tau*v
    p = (r*cos(a), .012 + r*sin(a), -.97 - 3.41*u)
    return p, (cos(a), sin(a), 0), mix(blue, indigo, u), along([body]+tail, 3.41*u, [0, .35, 1, 1.7, 2.4, 3.2])

grid(42, 6, whip)
for side in (-1, 1):
    def dorsal(u, v):
        x = side*.074*(1-v)
        z = -.66-.83*u-.18*v
        y = -.01+(.23+.26*v)*sin(u*pi)**.75
        return (x, y, z), (side,.13,0), mix(indigo, blue, v), base
    grid(9, 1, dorsal)

# Pack glTF accessors with four-byte aligned buffer views.
def data(items, kind, code="f", bounds=False):
    while len(binary) % 4:
        binary.append(0)
    start = len(binary)
    for item in items:
        binary.extend(pack("<"+code*len(item), *item))
    info = dict(bufferView=len(views), componentType={"f":5126, "H":5123, "B":5121}[code], count=len(items), type=kind)
    if bounds:
        info.update(min=list(map(min, zip(*items))), max=list(map(max, zip(*items))))
    views.append(dict(buffer=0, byteOffset=start, byteLength=len(binary)-start))
    accessors.append(info)
    return len(accessors)-1

attributes = {
    "POSITION": data(positions, "VEC3", bounds=True),
    "NORMAL": data(normals, "VEC3"),
    "COLOR_0": data(colors, "VEC3"),
    "JOINTS_0": data(joints, "VEC4", "B"),
    "WEIGHTS_0": data(weights, "VEC4")
}
primitive = dict(attributes=attributes, indices=data([(i,) for i in indices], "SCALAR", "H"))
bind = data([(1,0,0,0, 0,1,0,0, 0,0,1,0, -x,-y,-z,1) for x,y,z in pivots], "MAT4")

times = data([(i/8,) for i in range(33)], "SCALAR", bounds=True)
for name, effort in (("glide",.23), ("stroke",1)):
    samplers, channels = [], []
    def rotate(joint, angles):
        values = []
        for i in range(33):
            a, b = [radians(v)*.5 for v in angles(i/32*tau)]
            values.append((sin(a)*cos(b), -sin(a)*sin(b), cos(a)*sin(b), cos(a)*cos(b)))
        channels.append(dict(sampler=len(samplers), target=dict(node=joint,path="rotation")))
        samplers.append(dict(input=times, output=data(values, "VEC4"), interpolation="LINEAR"))
    for side in (-1, 1):
        # The wave travels from the shoulder through the outer wing.
        for i, joint in enumerate(wings[side][1:]):
            rotate(joint, lambda a: (3*effort*sin(a+.64*i),
                side*(2+effort*(12,21,29)[i]*cos(a+.38-.53*i))))
        rotate(horns[side], lambda a: (6*sin(a+.74), side*6*effort*cos(a)))
    for i, joint in enumerate(tail):
        rotate(joint, lambda a: (4*sin(a-.71*i), 0))
    animations.append(dict(name=name,channels=channels,samplers=samplers))

nodes.append(dict(name="Reef manta", skin=0, mesh=0))
scene = dict(asset=dict(version="2.0", generator="Mantis Pelagic"), scene=0,
             scenes=[dict(nodes=[0,len(nodes)-1])], nodes=nodes, meshes=[dict(primitives=[primitive])],
             skins=[dict(inverseBindMatrices=bind, skeleton=0, joints=list(range(len(pivots))))],
             animations=animations, buffers=[dict(byteLength=len(binary))], bufferViews=views, accessors=accessors)
def chunk(tag, body, pad):
    body += pad*(-len(body) % 4)
    return pack("<I4s", len(body), tag) + body

content = chunk(b"JSON", json.dumps(scene, separators=(",",":")).encode(), b" ") + chunk(b"BIN\0", binary, b"\0")
out = Path(__file__).parent / "Assets" / "manta.glb"
out.write_bytes(pack("<4sII", b"glTF", 2, 12+len(content))+content)
print(f"{len(positions)} vertices, {len(indices)//3} triangles, {len(pivots)} bones, {len(content)+12} bytes")
