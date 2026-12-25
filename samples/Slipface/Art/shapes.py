"""Bevelled shapes for truck.py and camp.py. Needs the bpy module of Blender 5.

Everything is given in the coordinates of the game: X right to left, Y up, +Z ahead. Vertex colors tint the pieces."""
import math
import bpy, bmesh
from mathutils import Vector, Matrix

bpy.ops.wm.read_factory_settings(use_empty=True)
parts = {}
now = ''
materials = {}


def begin(part):
    global now
    now = part
    parts.setdefault(part, [])


def B(p):
    return Vector((p[0], -p[2], p[1]))


def material(name):
    if name not in materials:
        m = bpy.data.materials.new(name)
        m.use_nodes = True
        materials[name] = m
    return materials[name]


def finish(bm, name, color, bevel=0., segments=2, smooth=True, uv=1.):
    mesh = bpy.data.meshes.new(name)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    o = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(o)
    if bevel:
        m = o.modifiers.new('b', 'BEVEL')
        m.width, m.segments, m.limit_method, m.angle_limit = bevel, segments, 'ANGLE', math.radians(35)
        m.harden_normals = True
    for f in mesh.polygons:
        f.use_smooth = smooth
    mesh.materials.append(material(name))
    dg = bpy.context.evaluated_depsgraph_get()
    done = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
    if not bevel and smooth:
        done.set_sharp_from_angle(angle=math.radians(38))
    bpy.data.objects.remove(o)
    # Box projection in meters.
    layer = done.uv_layers.new(name='uv')
    for f in done.polygons:
        n = f.normal
        a = max(range(3), key=lambda i: abs(n[i]))
        for l in f.loop_indices:
            c = done.vertices[done.loops[l].vertex_index].co
            layer.data[l].uv = ((c.y, c.z), (c.x, c.z), (c.x, c.y))[a]
    tint = done.color_attributes.new('Color', 'FLOAT_COLOR', 'CORNER')
    for d in tint.data:
        d.color = (*color, 1)
    o = bpy.data.objects.new(name, done)
    bpy.context.collection.objects.link(o)
    parts[now].append(o)
    return o


def box(name, center, size, color=(1, 1, 1), bevel=.012, turn=(0, 0, 0), segments=2):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    for v in bm.verts:
        p = Vector((v.co.x * size[0], v.co.y * size[2], v.co.z * size[1]))
        # The turn is about game X, Y and Z.
        p.rotate(Matrix.Rotation(turn[0], 3, 'X') @ Matrix.Rotation(turn[1], 3, 'Z') @ Matrix.Rotation(-turn[2], 3, 'Y'))
        v.co = p + B(center)
    return finish(bm, name, color, min(bevel, min(size) * .45), segments)


def tube(name, points, radius, color=(1, 1, 1), sides=10, closed=False):
    """A pipe along points in game coordinates."""
    ps = [B(p) for p in points]
    bm = bmesh.new()
    rings = []
    up = None
    n = len(ps)
    for i, p in enumerate(ps):
        d = (ps[(i + 1) % n] - ps[i - 1]) if closed else (ps[min(i + 1, n - 1)] - ps[max(i - 1, 0)])
        d.normalize()
        if up is None:
            up = d.orthogonal()
        up = (up - d * up.dot(d)).normalized()
        side = d.cross(up)
        rings.append([bm.verts.new(p + (up * math.cos(a) + side * math.sin(a)) * radius) for a in (math.tau * k / sides for k in range(sides))])
    for i in range(n if closed else n - 1):
        a, b = rings[i], rings[(i + 1) % n]
        for k in range(sides):
            bm.faces.new((a[k], a[(k + 1) % sides], b[(k + 1) % sides], b[k]))
    if not closed:
        bm.faces.new(rings[0][::-1])
        bm.faces.new(rings[-1])
    return finish(bm, name, color)


def lathe(name, center, axis, profile, color=(1, 1, 1), sides=32):
    """Turn (radius, along) around an axis: 0 X, 1 Y, 2 Z of the game."""
    bm = bmesh.new()
    d = B(((1, 0, 0), (0, 1, 0), (0, 0, 1))[axis])
    u = d.orthogonal().normalized()
    w = d.cross(u)
    rings = []
    for r, t in profile:
        if r < 1e-5:
            rings.append([bm.verts.new(B(center) + d * t)])
        else:
            rings.append([bm.verts.new(B(center) + d * t + (u * math.cos(a) + w * math.sin(a)) * r) for a in (math.tau * k / sides for k in range(sides))])
    for a, b in zip(rings, rings[1:]):
        for k in range(sides):
            q = [a[k % len(a)], a[(k + 1) % len(a)], b[(k + 1) % len(b)], b[k % len(b)]]
            q = list(dict.fromkeys(q))
            if len(q) > 2:
                bm.faces.new(q)
    return finish(bm, name, color)


def plate(name, outline, thickness, place, color=(1, 1, 1), bevel=.01, holes=()):
    """Extrude an outline of (a, b) by a thickness. `place` maps (a, b, depth) to game coordinates."""
    c = bpy.data.curves.new('c', 'CURVE')
    c.dimensions = '2D'
    c.fill_mode = 'BOTH'
    for ring in (outline, *holes):
        s = c.splines.new('POLY')
        s.points.add(len(ring) - 1)
        for p, q in zip(s.points, ring):
            p.co = (*q, 0, 1)
        s.use_cyclic_u = True
    c.extrude = thickness / 2
    o = bpy.data.objects.new('c', c)
    bpy.context.collection.objects.link(o)
    mesh = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    bpy.data.objects.remove(o)
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    for v in bm.verts:
        v.co = B(place(v.co.x, v.co.y, v.co.z))
    return finish(bm, name, color, bevel, 2)


def rounded(w, h, r, steps=5, cx=0., cy=0., cut=0.):
    out = []
    for sx, sy, a0 in ((1, 1, 0), (-1, 1, 90), (-1, -1, 180), (1, -1, 270)):
        for i in range(steps + 1):
            a = math.radians(a0 + 90 * i / steps)
            out.append((cx + sx * (w / 2 - r) + math.cos(a) * r, cy + sy * (h / 2 - r) + math.sin(a) * r))
    return out


def export(path):
    """Join the pieces of each part by material and write them all."""
    for name, objects in parts.items():
        by = {}
        for o in objects:
            by.setdefault(o.data.materials[0].name, []).append(o)
        for m, group in by.items():
            bpy.ops.object.select_all(action='DESELECT')
            for o in group:
                o.select_set(True)
            bpy.context.view_layer.objects.active = group[0]
            if len(group) > 1:
                bpy.ops.object.join()
            o = bpy.context.view_layer.objects.active
            o.name = o.data.name = f'{name}-{m}'
            print(o.name, len(o.data.loop_triangles) or sum(len(p.vertices) - 2 for p in o.data.polygons))
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', export_yup=True, export_vertex_color='ACTIVE', export_all_vertex_colors=False, export_materials='EXPORT', export_apply=False, export_animations=False)
