"""Blender 4.3: blender -b -t 2 --factory-startup --python-exit-code 1 -P create_door.py

Generate courtyard.glb and external/courtyard.gltf, then render preview.png
on the CPU. Append -- --no-preview to skip rendering. Model dimensions are
in metres, in the final glTF coordinate system (Y up, front facing +Z).
"""
from math import atan2, cos, sin, pi, tau
from pathlib import Path
import sys

import bpy
from mathutils import Vector
import numpy as np


OUTPUT = Path(__file__).resolve().parent
PIVOT = Vector((-.616, .04, .154))
SPRING = 2.38
HALF_WIDTH = 1.75


def blender(point):
    x, y, z = point
    return x, -z, y


def make_pigments():
    """Periodic value noise, stretched along growth rings on the painted oak."""
    rng = np.random.default_rng(409)
    n = 256
    y, x = np.indices((n, n)) / n

    def field(columns, rows=None, s=x, t=y):
        rows = rows or columns
        table = rng.normal(size=(rows, columns))

        def coordinate(u, size):
            scaled = u * size
            start = np.floor(scaled).astype(int)
            f = scaled - start
            return start % size, (start + 1) % size, f * f * (3 - 2 * f)

        a, b, w = coordinate(s, columns)
        c, d, h = coordinate(t, rows)
        return ((1 - w) * table[c, a] + w * table[c, b]) * (1 - h) + (
                (1 - w) * table[d, a] + w * table[d, b]) * h

    def write(name, rgb, data=False):
        image = bpy.data.images.new(name, width=n, height=n, alpha=False)
        image.colorspace_settings.name = 'Non-Color' if data else 'sRGB'
        pixels = np.ones((n, n, 4), dtype=np.float32)
        pixels[:, :, :3] = np.clip(rgb, 0, 255) / 255
        image.pixels.foreach_set(pixels.ravel())
        image.filepath_raw = str(OUTPUT / (name + ".png"))
        image.file_format = 'PNG'
        image.save()
        return image

    def shade(color, value):
        return np.array(color) + value[..., None]

    def mix(a, b, amount):
        return a + (b - a) * np.clip(amount[..., None], 0, 1)

    mottling = field(5) + .6 * field(13) + .37 * field(32) + .24 * field(73)
    grit = rng.normal(size=x.shape)
    pores = np.maximum(grit - 1.54, 0)
    vein = np.exp(-70 * np.square(field(3) + .16 * field(13) + .064 * grit))
    stone = shade([184, 162, 130], 13 * mottling + 6 * grit - 36 * pores + 12 * vein)
    plaster = shade([220, 184, 139], 10 * mottling + 3 * grit - 21 * pores)
    plaster = mix(plaster, stone - 41, (-mottling + .23 * grit - 1.76) * 3)
    grain_x = x + .009 * field(6, 3) + .002 * field(28, 5)
    grain = field(80, 6, grain_x) + .7 * field(165, 16, grain_x)
    wear = .57 * grain + .64 * mottling + .33 * grit
    paint = shade([21, 95, 103], 7 * grain + 9 * mottling + 4 * grit - 12 * pores)
    paint = mix(paint, shade([139, 105, 69], 11 * grain), (wear - 1.94) * 5)
    rough = shade([255, 124, 0], np.zeros_like(x))
    rough[:, :, 1] += 40 * mottling + 13 * grain + 8 * grit
    brass = shade([202, 136, 55], 16 * mottling + 5 * grit)
    brass = mix(brass, shade([57, 89, 76], 16 * grit), (-wear - 1.22) * 1.5)
    return dict(paint=write("peacock", paint), rough=write("varnish", rough, True),
                stone=write("limestone", stone), plaster=write("limewash", plaster),
                brass=write("patina", brass))


def material(name, base, rough=.65, metal=0, varnish=None, alpha=1):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    mat.use_backface_culling = alpha == 1
    tree = mat.node_tree
    bsdf = tree.nodes.get('Principled BSDF')

    def texture(image, second=False):
        uv = tree.nodes.new('ShaderNodeUVMap')
        uv.uv_map = 'Finish' if second else 'Grain'
        tex = tree.nodes.new('ShaderNodeTexImage')
        tex.image = image
        tex.extension = 'EXTEND' if second else 'REPEAT'
        tree.links.new(uv.outputs[0], tex.inputs['Vector'])
        return tex.outputs[0]

    if isinstance(base, tuple):
        bsdf.inputs['Base Color'].default_value = (*base, 1)
    else:
        tree.links.new(texture(base), bsdf.inputs['Base Color'])
    bsdf.inputs['Roughness'].default_value = rough
    bsdf.inputs['Metallic'].default_value = metal
    if varnish:
        split = tree.nodes.new('ShaderNodeSeparateColor')
        tree.links.new(texture(varnish, True), split.inputs[0])
        tree.links.new(split.outputs['Green'], bsdf.inputs['Roughness'])
    if alpha < 1:
        mat.surface_render_method = 'BLENDED'
        bsdf.inputs['Alpha'].default_value = alpha
    return mat


def palette():
    maps = make_pigments()
    return {
        'oak': material("Peacock blue oak", maps['paint'], varnish=maps['rough']),
        'edge': material("Recessed teal", (.011, .052, .061)),
        'brass': material("Aged brass", maps['brass'], .286, .87),
        'iron': material("Forged iron", (.049, .057, .061), .43, .72),
        'lime': material("Limewash", maps['plaster'], .93),
        'stone': material("Limestone", maps['stone'], .82),
        'joint': material("Sand mortar", (.218, .16, .12), .96),
        'glass': material("Sea glass", (.11, .57, .62), .13, alpha=.43),
    }


def circle(center, radius, steps=24, start=0, end=tau):
    count = steps if end - start == tau else steps + 1
    return [(center[0] + radius * cos(a), center[1] + radius * sin(a))
            for i in range(count) for a in [start + (end - start) * i / steps]]


def band(center, inner, outer, start=0, end=pi, steps=32):
    return circle(center, outer, steps, start, end) + circle(center, inner, steps, start, end)[::-1]


def inset(points, amount):
    """Move a counterclockwise polygon inwards along its mitered edges."""
    p = [Vector(v) for v in points]
    edges = [(p[i] - p[i - 1]).normalized() for i in range(len(p))]
    for i, point in enumerate(p):
        u, v = edges[i], edges[(i + 1) % len(p)]
        offset = (u + v) * (amount / (1 + u.dot(v)))
        yield point.x - offset.y, point.y + offset.x


def node(name, mesh=None, parent=None, offset=(0, 0, 0)):
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.parent = parent
    obj.location = blender(offset)
    return obj


class Part:
    """Group many solids in one mesh and assign a slot and grain direction per face."""
    def __init__(self):
        self.vertices, self.faces, self.properties = [], [], []

    def loop(self, points):
        start = len(self.vertices)
        self.vertices.extend(points)
        return list(range(start, len(self.vertices)))

    def face(self, indices, mat, horizontal=False, smooth=False):
        self.faces.append(indices)
        self.properties.append((mat, horizontal, smooth))

    def join(self, a, b, mat, horizontal=False, smooth=False):
        for i in range(len(a)):
            self.face([a[i - 1], a[i], b[i], b[i - 1]], mat, horizontal, smooth)

    def solid(self, mat, profile, back, front, bevel=0, horizontal=False):
        inner = list(inset(profile, bevel)) if bevel else profile
        rings = [(inner, back)]
        if bevel:
            rings += [(profile, back + bevel), (profile, front - bevel)]
        rings.append((inner, front))
        previous = None
        for outline, depth in rings:
            ring = self.loop((x, y, depth) for x, y in outline)
            if previous is None:
                self.face(ring[::-1], mat, horizontal)
            else:
                self.join(previous, ring, mat, horizontal)
            previous = ring
        self.face(previous, mat, horizontal)

    def box(self, mat, x, y, w, h, back, front, bevel=0):
        self.solid(mat, [(x + w * u / 2, y + h * v / 2)
                         for u, v in [(-1, -1), (1, -1), (1, 1), (-1, 1)]],
                   back, front, bevel, w > h)

    def turn(self, mat, center, profile, steps=16, vertical=False):
        """Lathe along +Z (handles, studs) or +Y (hinges). Profile is depth, radius."""
        x, y, z = center
        prev = None
        for d, r in profile:
            ring = self.loop((x + u, y + d, z - v) if vertical else (x + u, y + v, z + d)
                             for u, v in circle((0, 0), r, steps))
            if prev is None:
                self.face(ring[::-1], mat)
            else:
                self.join(prev, ring, mat, smooth=True)
            prev = ring
        self.face(prev, mat)

    def ring(self, mat, center, radius, wire, steps=36):
        x, y, z = center
        rings = [self.loop((x + u * (radius + s), y + v * (radius + s), z + t)
                           for u, v in circle((0, 0), 1, steps))
                 for s, t in circle((0, 0), wire, 10)]
        for i in range(len(rings)):
            self.join(rings[i - 1], rings[i], mat, smooth=True)

    def stud(self, x, y, z, radius=.009):
        self.turn('brass', (x, y, z), [(-.001, radius), (.003, radius), (.006, radius * .58)], 10)

    def build(self, name, mats, origin=(0, 0, 0)):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata([blender(Vector(p) - Vector(origin)) for p in self.vertices], [], self.faces)
        mesh.update()
        slots = list(dict.fromkeys(mat for mat, _, _ in self.properties))
        for mat in slots:
            mesh.materials.append(mats[mat])
        grain = mesh.uv_layers.new(name='Grain')
        finish = mesh.uv_layers.new(name='Finish') if 'oak' in slots else None
        for face, (mat, horizontal, smooth) in zip(mesh.polygons, self.properties):
            face.material_index = slots.index(mat)
            face.use_smooth = smooth
            nx, nz, ny = map(abs, face.normal)
            pitch = {'oak': .58, 'stone': .97, 'lime': 1.73, 'brass': .19}.get(mat, 1)
            for i in face.loop_indices:
                x, y, z = self.vertices[mesh.loops[i].vertex_index]
                if nz >= max(nx, ny):
                    u, v = x, y
                elif nx >= ny:
                    u, v = z, y
                else:
                    u, v = x, z
                if horizontal:
                    u, v = v, -u
                grain.data[i].uv = (u / pitch, v / pitch)
                if finish:
                    finish.data[i].uv = (.5 + x / 1.32, y / 2.44)
        mesh.uv_layers.active_index = 0
        mesh.uv_layers[0].active_render = True
        if mesh.validate():
            raise ValueError(f"{name}: invalid generated topology")
        return mesh


def masonry():
    out = Part()
    center = 0, SPRING
    # The wall continues through the arch stones. The reverse side has a reveal.
    opening = .832
    wall = [(-HALF_WIDTH, 0), (-opening, 0)] + circle(center, opening, 48, pi, 0)
    wall += [(opening, 0), (HALF_WIDTH, 0), (HALF_WIDTH, 3.62), (-HALF_WIDTH, 3.62)]
    out.solid('lime', wall, -.273, .031)
    out.box('stone', 0, 3.64, 3.50, .08, -.31, .103, .012)
    out.box('stone', 0, 3.581, 3.50, .042, -.297, .076, .006)
    out.solid('joint', band(center, .706, .946), -.257, .117)
    # Voussoirs and hood mould, with a projecting keystone.
    out.solid('stone', band(center, .943, .992, steps=52), .022, .158, .007)
    out.solid('stone', band(center, .987, 1.008, steps=52), .024, .12, .005)
    for i in range(15):
        key = i == 7
        start = i * pi / 15 + .003
        end = (i + 1) * pi / 15 - .003
        shape = band(center, .679 if key else .698, 1.061 if key else .953, start, end, 5)
        out.solid('stone', shape, -.302, .224 if key else .162 + .004 * sin(i * 2), .009)
    # Carved star on the keystone.
    for i in range(8):
        a = tau * i / 8
        petal = [(r * cos(a + b), SPRING + .878 + r * sin(a + b))
                 for r, b in [(.012, 0), (.058, -.325), (.087, 0), (.058, .325)]]
        out.solid('stone', petal, .223, .243, .003)
    out.turn('stone', (0, SPRING + .878, .22), [(0, .028), (.024, .028), (.032, .019)])
    for s in [-1, 1]:
        out.box('joint', .819 * s, SPRING / 2, .222, SPRING, -.259, .117)
        for i in range(7):
            w = .243 + (.043 if i % 2 else 0)
            y = .255 + (i + .5) * .28
            out.box('stone', s * (.698 + w / 2), y, w, .275, -.301, .159 + .007 * sin(i), .009)
        for y, w, h, z in [(.106, .326, .212, .213), (.23, .301, .048, .187),
                           (2.243, .317, .052, .195), (2.293, .341, .046, .206),
                           (2.348, .376, .064, .231)]:
            out.box('stone', s * (.69 + w / 2), y, w, h, -.312, z, .008)
        out.box('stone', 1.38 * s, .109, .74, .218, -.296, .094, .009)
        out.box('stone', 1.369 * s, .238, .762, .039, -.29, .108, .006)
    out.box('stone', 0, .018, 1.39, .036, -.318, .241, .007)
    return out


def transom():
    wood, window = Part(), Part()
    center = 0, SPRING
    for s in [-1, 1]:
        wood.box('oak', s * .657, 1.175, .094, 2.28, -.117, .114, .005)
        wood.box('edge', s * .618, 1.156, .064, 2.238, -.035, .012, .003)
        wood.box('oak', s * .669, 1.156, .048, 2.238, .105, .139, .006)
    wood.box('edge', 0, 2.256, 1.174, .041, -.035, .012, .003)
    wood.box('oak', 0, 2.322, 1.412, .116, -.101, .129, .007)
    wood.box('edge', 0, 2.371, 1.396, .037, -.047, .151, .004)
    wood.box('brass', 0, 2.34, 1.37, .007, .129, .132, .001)
    wood.solid('oak', band(center, .61, .707, steps=52), -.115, .144, .007)
    wood.solid('edge', band(center, .598, .62, steps=52), -.026, .117, .003)
    wood.solid('brass', band(center, .635, .646, steps=52), .142, .15, .002)
    # Each outer light meets the same circle. Single two-sided glazing sheet.
    window.face(window.loop((x, y, .048) for x, y in circle(center, .611, 56, 0, pi)), 'glass')
    for r, width in [(.213, .022), (.52, .014)]:
        wood.solid('edge', band(center, r, r + width, steps=48), -.011, .095, .003)
        wood.solid('brass', band(center, r + .004, r + width - .004, steps=48), .09, .1, .001)
    for i in range(1, 8):
        a = i * pi / 8
        start = .058 if i % 2 == 0 else .214
        spar = [(r * cos(a) - d * sin(a), SPRING + r * sin(a) + d * cos(a))
                for r, d in [(start, -.011), (.609, -.011), (.609, .011), (start, .011)]]
        wood.solid('oak', spar, -.034, .108, .004)
        wood.stud(.527 * cos(a), SPRING + .527 * sin(a), .108, .012)
    wood.solid('brass', circle(center, .099, 24, 0, pi), -.012, .133, .004)
    wood.solid('edge', circle(center, .073, 20, 0, pi), .126, .14, .003)
    for i in range(7):
        a = pi * (i + .5) / 7
        wood.stud(.057 * cos(a), SPRING + .057 * sin(a), .14, .007)
    return wood, window


def timber():
    out = Part()
    out.box('edge', 0, 1.151, 1.202, 2.216, .033, .074, .003)
    # Stiles and rails, followed by four stepped, fielded panels on each face.
    for x in [-.531, 0, .531]:
        out.box('oak', x, 1.151, .146 if x else .1, 2.218, .023, .117, .004)
    for s in [-1, 1]:
        x = s * .254
        for y, h in [(.149, .214), (.937, .158), (2.187, .146)]:
            out.box('oak', x, y, .407, h, .023, .117, .004)
        for y, h in [(.557, .6), (1.565, 1.096)]:
            out.box('oak', x, y, .382, h - .025, .031, .093, .006)
            out.box('oak', x, y, .33, h - .081, .082, .117, .016)
            out.box('oak', x, y, .33, h - .081, .011, .046, .016)
            for t in [-1, 1]:
                out.box('oak', x + t * .183, y, .038, h, .012, .131, .008)
                out.box('oak', x, y + t * (h / 2 - .02), .329, .04, .012, .131, .008)
                out.box('edge', x + t * .157, y, .01, h - .07, .092, .113, .003)
                out.box('edge', x, y + t * (h / 2 - .045), .311, .01, .092, .113, .003)
    return out


def hinge():
    # Three shared leaf straps with a simple forged spear terminal.
    out = Part()
    edge = [(0, -.038), (.042, -.044), (.065, -.023), (.227, -.013),
            (.256, -.032), (.302, 0)]
    out.solid('iron', edge + [(x, -y) for x, y in edge[-2::-1]], -.037, -.024, .002)
    out.turn('iron', (0, 0, 0), [(-.074, .021), (.074, .021)], 16, True)
    for y in [-.07, -.026, .026, .07]:
        out.turn('brass', (0, y, 0), [(-.005, .022), (0, .024), (.005, .022)], 16, True)
    for x in [.035, .11, .183, .256]:
        out.stud(x, 0, -.024)
    return out


def hardware():
    out = Part()
    # Brass keeper, small keyhole and turned lever, repeated inside.
    lock_x = .534
    escutcheon = [(-.037, -.104), (0, -.13), (.037, -.104), (.027, -.038),
                  (.043, .042), (.032, .103), (0, .125), (-.032, .103), (-.043, .042),
                  (-.027, -.038)]
    out.solid('brass', [(lock_x + x, .958 + y) for x, y in escutcheon], .014, .134, .004)
    for y in [.862, 1.052]:
        out.stud(lock_x, y, .134, .005)
    out.turn('iron', (lock_x, .92, .133), [(0, .01), (.002, .01)], 12)
    out.box('iron', lock_x, .905, .01, .023, .133, .136)
    for s, z in [(1, .134), (-1, .014)]:
        handle = [(0, .03), (.01, .031), (.014, .019), (.042, .018), (.05, .025), (.073, .022), (.077, .018)]
        out.turn('brass', (lock_x, .99, z), sorted((s * d, r) for d, r in handle), 24)
        grip = [(.386, .978), (.396, .972), (.489, .98), (.533, .975), (.533, 1.005),
                (.49, 1.002), (.395, 1.008), (.386, 1.002)]
        out.solid('brass', grip, z + .063 * s - .012, z + .063 * s + .012, .005)
    # Concentric knocker plate and strike pad.
    out.turn('iron', (0, 1.616, .109), [(0, .099), (.014, .096), (.025, .083)], 36)
    out.ring('brass', (0, 1.616, .134), .074, .007)
    for i in range(10):
        a = i * tau / 10
        out.stud(.053 * cos(a), 1.616 + .053 * sin(a), .134, .007)
    out.turn('brass', (0, 1.616, .132), [(0, .043), (.012, .038), (.026, .023),
                                        (.064, .026), (.078, .038), (.091, .021)], 24)
    out.ring('brass', (0, 1.524, .186), .096, .014, 44)
    out.turn('brass', (0, 1.428, .115), [(0, .031), (.012, .033), (.021, .026), (.056, .02)], 18)
    return out


def assemble():
    mats = palette()
    root = node('Courtyard')
    node('Surround', masonry().build('Masonry', mats), root)
    frame, fan = transom()
    node('Casing', frame.build('Transom', mats), root)
    node('Fanlight', fan.build('Glazing', mats), root)
    pivot = node('LeafPivot', parent=root, offset=PIVOT)
    node('Door', timber().build('Timber', mats, PIVOT), pivot)
    node('Handle', hardware().build('Lockset', mats, PIVOT), pivot)
    strap = hinge().build('Strap', mats)
    for name, height in [('Lower', .149), ('Middle', .937), ('Upper', 2.187)]:
        node('Hinge' + name, strap, pivot, (0, height - PIVOT.y, 0))


def export():
    external = OUTPUT / 'external'
    external.mkdir(exist_ok=True)
    for path, fmt in [(external / 'courtyard.gltf', 'GLTF_SEPARATE'), (OUTPUT / 'courtyard.glb', 'GLB')]:
        bpy.ops.export_scene.gltf(filepath=str(path), export_format=fmt, export_image_format='AUTO',
                                  export_yup=True, export_animations=False, export_extras=False,
                                  export_skins=False, export_morph=False, export_cameras=False,
                                  export_lights=False, export_tangents=False)


def preview():
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 12
    scene.cycles.max_bounces = 4
    scene.cycles.use_denoising = False
    scene.render.resolution_x = 720
    scene.render.resolution_y = 792
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = 'PNG'
    scene.render.filepath = str(OUTPUT / 'preview.png')
    scene.world = bpy.data.worlds.new('Studio')
    scene.world.color = (.36, .41, .48)

    def place(obj, position):
        obj.location = blender(position)
        obj.rotation_euler = (Vector((0, 0, 1.82)) - obj.location).to_track_quat('-Z', 'Y').to_euler()

    def light(pos, color, power, width):
        bpy.ops.object.light_add(type='AREA')
        obj = bpy.context.object
        obj.data.energy, obj.data.color, obj.data.size = power, color, width
        place(obj, pos)

    light((-3, 4.6, 2.65), (1, .81, .59), 510, 1.25)
    light((2.78, 2.8, 2.2), (.56, .76, 1), 105, 2)
    light((0, 2.2, -2.55), (1, .69, .38), 260, 1.3)
    bpy.ops.mesh.primitive_plane_add(size=30)
    bpy.context.object.data.materials.append(material("Studio floor", (.16, .145, .115)))
    bpy.ops.object.camera_add()
    cam = scene.camera = bpy.context.object
    cam.data.lens = 66
    place(cam, (1.39, 2.1, 7.48))
    bpy.ops.render.render(write_still=True)


if __name__ == '__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = 'METRIC'
    assemble()
    export()
    if '--no-preview' not in sys.argv:
        preview()
