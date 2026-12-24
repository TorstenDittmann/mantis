"""What man.py and table.py have in common at the end: colours in the points, and files with fewer triangles for further away."""
import bpy, math
from mathutils import Vector


def activate(o):
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = o
    o.select_set(True)


def ease(a, b, x):
    t = max(0, min(1, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


# ---- What a point knows about its place: red is how open it is to the sky, green is where snow and dirt cling, blue is wear on edges.
# Alpha holds the fabric, from 0 to 7 eighths, and between two of them how much the wind moves it.


def colour(parts, rig, shade={'clothes': ('mittens',)}, others=('clothes',)):
    """Each part is shaded by itself and by the parts that shade names for it, or else by others."""
    scene = bpy.context.scene
    for o in list(bpy.data.objects):
        if o.type == 'LIGHT': bpy.data.objects.remove(o)
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 32
    scene.world = scene.world or bpy.data.worlds.new('w')
    scene.world.light_settings.distance = .22
    for o in parts:
        o.data.color_attributes.active_color = o.data.color_attributes.new('Color', 'FLOAT_COLOR', 'POINT')
    for o in parts:
        # Hoods and caps never come together, so most parts do not shade each other.
        for other in parts: other.hide_render = other is not o and other.name not in shade.get(o.name, others)
        activate(o)
        bpy.ops.object.bake(type='AO', target='VERTEX_COLORS')
    for o in parts:
        me = o.data
        near = [[] for _ in me.vertices]
        for e in me.edges:
            a, b = e.vertices
            near[a].append(b); near[b].append(a)
        bump = []
        for v in me.vertices:
            c = Vector()
            for k in near[v.index]: c += me.vertices[k].co - v.co
            size = sum((me.vertices[k].co - v.co).length for k in near[v.index]) or 1
            bump.append(max(0, -c.dot(v.normal) / size))
        values = me.color_attributes['Color'].data
        made, sway = me.attributes.get('made'), me.attributes.get('sway')
        for v in me.vertices:
            x, y, z = v.co
            cling = max(1 - ease(.03, .50, z), .75 * ease(.10, .02, abs(z - .52)) * ease(.02, -.06, y), .8 * ease(.08, .0, abs(z - .74)), .5 * ease(.36, .5, abs(x)))
            worn = min(1, 2.2 * max(bump[v.index], sum(bump[k] for k in near[v.index]) / max(1, len(near[v.index]))))
            a = ((made.data[v.index].value if made else 0) + .02 + .9 * (sway.data[v.index].value if sway else 0)) / 8
            values[v.index].color = (values[v.index].color[0], cling, worn, a)
    for o in parts:
        o.hide_render = False
        for n in ('made', 'sway'):
            if n in o.data.attributes: o.data.attributes.remove(o.data.attributes[n])
        o.data.materials.clear(); o.data.materials.append(bpy.data.materials.new(o.name))
        for p in o.data.polygons: p.material_index = 0; p.use_smooth = True
        if not any(m.type == 'ARMATURE' for m in o.modifiers): o.modifiers.new('a', 'ARMATURE').object = rig
        o.parent = rig


def write(path, chosen, clips_, rig):
    bpy.ops.object.select_all(action='DESELECT')
    for o in [rig] + chosen: o.select_set(True)
    bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', use_selection=True, export_animations=clips_, export_animation_mode='NLA_TRACKS', export_vertex_color='ACTIVE', export_active_vertex_color_when_no_material=True, export_materials='EXPORT',
        export_image_format='NONE', export_tangents=False, export_morph=False, export_all_influences=False, export_force_sampling=False, export_optimize_animation_size=True, export_yup=True, export_apply=False)
    for o in chosen: print('PART', path.split('/')[-1], o.name, len(o.data.vertices), sum(len(p.vertices) - 2 for p in o.data.polygons))


def fewer(parts, ratio):
    for o in parts:
        activate(o)
        own = ratio(o)
        if own >= 1: continue
        m = o.modifiers.new('d', 'DECIMATE'); m.ratio = own; m.use_collapse_triangulate = True
        bpy.ops.object.modifier_move_to_index(modifier=m.name, index=0); bpy.ops.object.modifier_apply(modifier=m.name)


def size(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)
