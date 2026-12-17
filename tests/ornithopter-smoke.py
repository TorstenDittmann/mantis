"""Hold the mechanism and camera fixed for a half turn of the HDR light field."""
from math import isclose, pi
from PIL import ImageChops
from cinematic_smoke import exercise


if __name__ == '__main__':
    stages = ['shadow', 'opaque', 'postProcess']
    info, frames, first, raised, back = exercise('Ornithopter', 960, stages, (0, 60, 480))
    env = info['environment']['3d']
    assert env == info['environment']['2d'] and env['intensity'] > 0
    assert env['width'] == 6 * (env['size'] + 2) and env['height'] == 8 * (env['size'] + 2)
    assert env['bytes'] == 8 * env['width'] * env['height']
    a, b, c = (frames[t]['state'] for t in (0, 60, 480))
    assert a['camera'] == c['camera'] != b['camera']
    assert a['crank'] == c['crank'] != b['crank']
    assert isclose(c['studio']['rotation'] - a['studio']['rotation'], pi, abs_tol=.0001)
    assert first.profile['viewProjection'] == back.profile['viewProjection']
    assert first.profile['viewProjection'] != raised.profile['viewProjection']
    for view in (first, raised, back):
        p = view.profile
        assert p['textures']['environmentBytes'] == env['bytes'], p
        assert p['hdrStatus'] in ('active', 'fallback') and p['localShadowFaces'] == 0
        assert p['passes']['color']['triangles'] > 1000
    # The wings and the chrome eyes reflect moving light at the exact same pose.
    delta = ImageChops.difference(first.image, back.image).convert('L')
    count = sum(delta.histogram()[12:])
    assert count > 640 * 360 // 20, count
    for bounds in ((46, 32, 258, 113), (382, 32, 594, 113), (279, 48, 361, 93)):
        assert sum(delta.crop(bounds).histogram()[12:]) > 160, bounds
    print('Verified the mechanical wing poses and a half-turn of environment lighting,', count, 'pixels changed.')
