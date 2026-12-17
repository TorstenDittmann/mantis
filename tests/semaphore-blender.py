"""Generate an original railway semaphore and its animated paddle in Blender."""
import sys
from math import radians
from pathlib import Path

import bpy
from mathutils import Quaternion, Vector


def identify(item, name):
    item.name = name
    item['mantis_id'] = name.lower()
    return item


def material(name, rgba):
    paint = identify(bpy.data.materials.new(name), name)
    paint.use_nodes = True
    paint.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = rgba
    return paint


def box(name, dimensions, paint):
    bpy.ops.mesh.primitive_cube_add(size=1)
    part = identify(bpy.context.object, name)
    part.data.name = name + 'Mesh'
    for vertex in part.data.vertices:
        vertex.co = [v * d for v, d in zip(vertex.co, dimensions)]
    part.data.materials.append(paint)
    return part


def scene():
    bpy.ops.object.empty_add()
    root = identify(bpy.context.object, 'Signal')
    enamel = material('Enamel', (.07, .24, .19, 1))
    foot = box('Foot', (.6, .6, .2), enamel)
    foot.parent = root
    foot.location.z = .1
    post = box('Post', (.12, .12, 2), enamel)
    post.parent = root
    post.location.z = 1
    bpy.ops.object.empty_add()
    socket = identify(bpy.context.object, 'PivotSocket')
    socket.parent = post
    socket.location.z = 1
    save('scene')

    for vertex in foot.data.vertices:
        vertex.co.x *= 1.5
    save('scene-edited')
    socket.name = 'PivotHook'
    save('scene-renamed')
    socket.name = 'PivotSocket'
    bpy.data.objects.remove(foot, do_unlink=True)
    save('scene-removed')


def rig():
    scene = bpy.context.scene
    scene.render.fps = 24
    scene.frame_start, scene.frame_end = 0, 24
    bpy.ops.object.armature_add(enter_editmode=True)
    arm = identify(bpy.context.object, 'Semaphore')
    arm.data.name = 'SignalRig'
    bones = arm.data.edit_bones
    base = bones[0]
    base.name, base.head, base.tail = 'Base', (0, 0, -.15), (0, 0, 0)
    hinge = bones.new('Hinge')
    hinge.parent, hinge.head, hinge.tail = base, base.tail, (1, 0, 0)
    socket = bones.new('LampSocket')
    socket.parent, socket.head, socket.tail = hinge, hinge.tail, (1.1, 0, 0)
    bpy.ops.object.mode_set(mode='OBJECT')
    for bone in arm.data.bones:
        identify(bone, bone.name)

    paddle = box('Paddle', (1, .07, .15), material('Scarlet', (.85, .04, .01, 1)))
    for vertex in paddle.data.vertices:
        vertex.co.x += .5
    paddle.parent = arm
    paddle.vertex_groups.new(name='Hinge').add(list(range(8)), 1, 'REPLACE')
    paddle.modifiers.new('Armature', 'ARMATURE').object = arm
    # Rotate the lamp up about the world -Y axis, expressed in the bone's local frame.
    pose = arm.pose.bones['Hinge']
    local_axis = pose.bone.matrix_local.to_3x3().inverted() @ Vector((0, -1, 0))
    for frame, angle in ((0, 0), (24, 60)):
        pose.rotation_quaternion = Quaternion(local_axis, radians(angle))
        pose.keyframe_insert('rotation_quaternion', frame=frame)
    clip = identify(arm.animation_data.action, 'Raise')
    scene.frame_set(0)
    save('rig')

    for vertex in paddle.data.vertices:
        vertex.co.z *= 1.5
    save('rig-edited')
    arm.data.bones['Hinge'].name = 'Fulcrum'
    clip.name = 'Lift'
    save('rig-renamed')
    arm.data.bones['Fulcrum'].name = 'Hinge'
    clip.name = 'Raise'
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode='EDIT')
    bones = arm.data.edit_bones
    bones.remove(bones['LampSocket'])
    bpy.ops.object.mode_set(mode='OBJECT')
    save('rig-removed')


def save(name):
    bpy.ops.wm.save_as_mainfile(filepath=str(folder / f'{name}.blend'), copy=True)


folder = Path(sys.argv[sys.argv.index('--') + 1]).resolve()
folder.mkdir(parents=True, exist_ok=True)
for build in scene, rig:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.context.scene.unit_settings.system = 'METRIC'
    build()
