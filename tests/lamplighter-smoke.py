"""Exercise all four lantern combinations and compare pinned browser frames to the CPU run."""
from PIL import ImageChops

from cinematic_smoke import exercise

if __name__ == '__main__':
    ticks = (0, 240, 480, 720)
    stages = ['shadow', 'opaque', 'transparent', 'postProcess']
    info, frames, *views = exercise('Lamplighter', 960, stages, ticks)
    for name in ('2d', '3d'):
        assert info['hdrExposure'][name] == 0, info
        lights = info['localLights'][name]
        assert [light['kind'] for light in lights] == ['point', 'spot'], lights
        assert all(light['shadows'] and max(light['intensity']) > 0 for light in lights)
        assert 0 < lights[1]['innerAngle'] < lights[1]['outerAngle'] < 1.571, lights
    shadow = None
    for tick, view, faces in zip(ticks, views, (7, 6, 1, 0), strict=True):
        profile = view.profile
        assert profile['localShadowFaces'] == faces, (tick, profile)
        assert profile['quality'] == dict(preset='review', shadowSize=1024, samples=1)
        assert profile['hdrStatus'] in ('active', 'fallback')
        color_bytes = 8 if profile['hdrStatus'] == 'active' else 4
        atlas = 24 * 128**2 * 4 if faces else 0
        textures = profile['textures']
        # As in the desktop renderer: RGBA8 color, depth and the post color per pixel, the sun map and the local atlas.
        assert textures['targetBytes'] == 1024**2 * 4 + 640 * 360 * (4 + 4 + color_bytes) + atlas, textures
        calls = profile['passes']['shadow']['drawCalls']
        # Sun plus one copy of the caster list per active face.
        assert calls > 0 and calls % (faces + 1) == 0, (tick, calls)
        shadow = shadow or calls // (faces + 1)
        assert calls == shadow * (faces + 1), (tick, calls)
        assert view.image.getcolors(1024) is None, 'expected detailed courtyard materials'
    for before, after in zip(views, views[1:]):
        assert before.profile['viewProjection'] != after.profile['viewProjection']
        changed = ImageChops.difference(before.image, after.image).convert('L')
        assert sum(changed.histogram()[12:]) > 640 * 360 // 5
    assert frames[0]['state']['lamp']['x'] != frames[96]['state']['lamp']['x']
    print('Verified the swinging lamp, four lighting combinations, shadow draws and target memory in the browser.')
