"""Street furniture and advertised goods from Poly Haven's scanned models (CC0).

blender -b --python props.py -- CACHE ASSETS PICTURES

Writes one small GLB for each piece into ASSETS and a cut-out photo of each article into PICTURES, where
tools/metropolis-pictures.cs finds them for the posters.
"""
import bpy, json, math, os, struct, sys, urllib.request
from mathutils import Vector

cache, assets, pictures = sys.argv[sys.argv.index("--") + 1:][:3]
only = sys.argv[sys.argv.index("--") + 4:]
# Name, triangles that are left, picture size and which objects to keep.
PIECES = {
    "exterior_aircon_unit": (1100, 512, lambda n: "rust" not in n),
    "utility_box_01": (700, 512, None),
    "utility_box_02": (700, 512, None),
    "trashbag": (900, 512, None),
    "plastic_crate_02": (1100, 256, None),
    "cardboard_box_01": (500, 512, None),
    "potted_plant_01": (2600, 512, None),
    "potted_plant_02": (2600, 512, None),
    "standing_chalkboard_01": (420, 512, None),
    "water_manhole_cover": (900, 512, None),
    "security_camera_01": (600, 256, None),
    "bar_chair_round_01": (700, 256, None),
}
ARTICLES = ["croissant", "carrot_cake", "strawberry_chocolate_cake", "digital_wrist_watch", "Camera_01", "gamepad", "boombox", "modern_arm_chair_01", "tea_set_01",
            "food_lychee_01", "potted_plant_04", "sofa_03", "round_spectacles", "vintage_suitcase", "ceramic_vase_03", "classic_laptop"]


def fetch(url, path):
    if not os.path.exists(path):
        os.makedirs(os.path.dirname(path), exist_ok=True)
        with urllib.request.urlopen(urllib.request.Request(url, headers={"User-Agent": "Mozilla/5.0"}), timeout=90) as r:
            data = r.read()
        with open(path, "wb") as f:
            f.write(data)
    return path


def load(name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    files = json.load(open(fetch(f"https://api.polyhaven.com/files/{name}", f"{cache}/{name}/files.json")))
    kind = files["gltf"]["1k"]["gltf"]
    for part, entry in kind["include"].items():
        fetch(entry["url"], f"{cache}/{name}/{part}")
    bpy.ops.import_scene.gltf(filepath=fetch(kind["url"], f"{cache}/{name}/model.gltf"))
    return [o for o in bpy.context.scene.objects if o.type == "MESH"]


def bounds(objects):
    points = [o.matrix_world @ Vector(c) for o in objects for c in o.bound_box]
    return Vector(map(min, zip(*points))), Vector(map(max, zip(*points)))


def narrow(image):
    """The same picture with eight bits in each channel."""
    small = bpy.data.images.new(image.name + "-8", *image.size, alpha=True, float_buffer=False)
    small.colorspace_settings.name = image.colorspace_settings.name
    small.pixels[:] = image.pixels[:]
    image.user_remap(small)


def cut(path):
    """Leaves are cut out instead of blended, so that the plant can stay on the graphics card."""
    data = open(path, "rb").read()
    size = struct.unpack("<I", data[12:16])[0]
    scene = json.loads(data[20:20 + size])
    for material in scene["materials"]:
        if material.get("alphaMode") == "BLEND":
            material["alphaMode"], material["alphaCutoff"] = "MASK", .4
    text = json.dumps(scene, separators=(",", ":")).encode()
    text += b" " * (-len(text) % 4)
    rest = data[20 + size:]
    with open(path, "wb") as f:
        f.write(data[:8] + struct.pack("<II", 20 + len(text) + len(rest), len(text)) + b"JSON" + text + rest)


def piece(name):
    budget, size, keep = PIECES[name]
    objects = load(name)
    if keep and any(keep(o.name) for o in objects):
        for o in [o for o in objects if not keep(o.name)]:
            bpy.data.objects.remove(o)
        objects = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    total = sum(len(p.vertices) - 2 for o in objects for p in o.data.polygons)
    for o in objects:
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.select_all(action="DESELECT")
        o.select_set(True)
        if o.data.users > 1:
            o.data = o.data.copy()
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
        if total > budget:
            m = o.modifiers.new("less", "DECIMATE")
            m.ratio = budget / total
            bpy.ops.object.modifier_apply(modifier="less")
    for image in bpy.data.images:
        if image.size[0] > size:
            image.scale(size, size)
    for image in [i for i in bpy.data.images if i.depth > 32]:
        narrow(image)
    bpy.ops.object.select_all(action="SELECT")
    path = f"{assets}/{name}.glb"
    bpy.ops.export_scene.gltf(filepath=path, export_format="GLB", export_image_format="JPEG", export_image_quality=84, export_animations=False, export_tangents=False)
    cut(path)
    low, high = bounds(objects)
    print("PIECE", name, total, "->", sum(len(p.vertices) - 2 for o in objects for p in o.data.polygons), os.path.getsize(path) // 1024, "KB", [o.name for o in objects], [round(v, 2) for v in (*low, *high)])


def article(name):
    objects = load(name)
    low, high = bounds(objects)
    middle, reach = (low + high) / 2, (high - low).length / 2
    scene = bpy.context.scene
    camera = bpy.data.objects.new("camera", bpy.data.cameras.new("camera"))
    scene.collection.objects.link(camera)
    camera.data.lens = 85
    away = reach / math.sin(camera.data.angle / 2) * .92
    way = Vector((.55, -1, .42)).normalized()
    camera.location = middle + way * away
    camera.rotation_euler = (-way).to_track_quat("-Z", "Y").to_euler()
    camera.data.clip_start = away * .01
    scene.camera = camera
    for place, power, wide in (((-1.2, -1, 1.6), 55, 1.6), ((1.6, .3, .9), 30, .9), ((.2, 1.4, 1.5), 60, 1)):
        light = bpy.data.objects.new("light", bpy.data.lights.new("light", "AREA"))
        light.data.energy, light.data.size = power * reach * reach * 2.4, wide * reach
        light.location = middle + Vector(place) * reach * 2
        light.rotation_euler = (middle - light.location).to_track_quat("-Z", "Y").to_euler()
        scene.collection.objects.link(light)
    world = bpy.data.worlds.new("world")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (.35, .36, .4, 1)
    scene.world = world
    scene.render.engine, scene.cycles.samples, scene.cycles.use_denoising = "CYCLES", 48, True
    scene.render.resolution_x = scene.render.resolution_y = 640
    scene.render.film_transparent = True
    scene.render.image_settings.file_format, scene.render.image_settings.color_mode = "PNG", "RGBA"
    scene.view_settings.view_transform = "Standard"
    scene.render.filepath = f"{pictures}/{name}.png"
    bpy.ops.render.render(write_still=True)
    print("ARTICLE", name)


for n in PIECES:
    if not only or n in only:
        piece(n)
for n in ARTICLES:
    if not only or n in only:
        article(n)
