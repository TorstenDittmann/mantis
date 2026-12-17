"""Check Clerestory's HDR stained glass against the shadowed library at two camera poses."""
from math import isclose

from PIL import ImageChops, ImageStat

from cinematic_smoke import exercise


def check_scene(info, frames):
    first, middle = (frames[t]['state'] for t in (0, 480))
    assert first['camera'] != middle['camera'], (first, middle)
    assert isclose(first['exposure']['stops'], .35, abs_tol=.0001), first
    assert isclose(middle['exposure']['stops'], -1.65, abs_tol=.0001), middle
    for view in ('2d', '3d'):
        assert isclose(info['hdrExposure'][view], first['exposure']['stops'], abs_tol=.0001), info['hdrExposure']
    materials = info['pbr']['3d']['materials']
    assert any(m['region'] is not None and max(m['emissive']) > 1 for m in materials), materials
    assert any(max(m['emissive']) == 0 for m in materials), materials


def check_target(view):
    data = view.profile
    assert data['quality'] == dict(preset='review', shadowSize=1024, samples=1), data
    assert data['textures']['atlasBytes'] > 4 and data['geometryBytes'] > 0, data
    for name in ('shadow', 'color', 'transparent', 'postProcess'):
        stage = data['passes'][name]
        assert stage['drawCalls'] > 0 and stage['triangles'] > 0, stage

    # Query the actual WebGL context independently. A regression to RGBA8 on a
    # machine with float color attachments must fail even if the frame looks lit.
    supported = {'EXT_color_buffer_float', 'EXT_color_buffer_half_float'}.intersection(view.extensions)
    if supported:
        assert data['hdrStatus'] == 'active' and data['worldFormat'] == 'rgba16f', data
        assert data['hdrReason'] is None, data
    else:
        assert data['hdrStatus'] == 'fallback' and data['worldFormat'] == 'rgba8', data
        assert data['hdrReason'], data
        print('WebGL HDR fallback on', data['driver'], data['hdrReason'])
    # Single-sample shadow depth, world depth and the resolved color texture.
    color_bytes = 8 if supported else 4
    assert data['textures']['targetBytes'] == 1024**2 * 4 + 640 * 360 * (4 + color_bytes), data
    return data['worldFormat']


def check_detail(view):
    # Use regions wide enough to contain the rose and the flanking bookcases at both poses.
    image, tick = view.image, view.profile['tick']
    rose = image.crop((210, 24, 430, 206))
    highlights = rose.convert('L').histogram()
    detailed, white = sum(highlights[160:250]), sum(highlights[250:])
    assert detailed > max(1000, white), (tick, 'missing or clipped window', detailed, white)
    # Retain both warm and cool glass details within the bright region.
    colors = rose.getcolors(rose.width * rose.height)
    warm = sum(n for n, (r, g, b) in colors if r >= 150 and r - b >= 25)
    cool = sum(n for n, (r, g, b) in colors if b >= 150 and b - r >= 25)
    assert min(warm, cool) > 700, (tick, 'missing colored panes', warm, cool)

    medians = []
    for x in (20, 480):
        shelf = image.crop((x, 150, x + 140, 320)).convert('L')
        levels = shelf.histogram()
        # Require both darkness and variation above black in each bookcase.
        assert sum(levels[5:100]) > shelf.width * shelf.height // 3, (tick, x, 'missing shadows')
        assert sum(n >= 10 for n in levels[5:100]) > 35, (tick, x, 'flat shadows')
        medians.append(ImageStat.Stat(shelf).median[0])
    return medians


if __name__ == '__main__':
    stages = ['shadow', 'opaque', 'transparent', 'postProcess']
    info, frames, first, middle = exercise('Clerestory', 960, stages)
    check_scene(info, frames)
    world_format = check_target(first)
    assert check_target(middle) == world_format
    assert first.profile['viewProjection'] != middle.profile['viewProjection']
    before, dimmed = check_detail(first), check_detail(middle)
    if world_format == 'rgba16f':
        assert all(a - b > 15 for a, b in zip(before, dimmed)), (before, dimmed)
    changed = sum(ImageChops.difference(first.image, middle.image).convert('L').histogram()[16:])
    assert changed > first.image.width * first.image.height // 3, f'Only {changed} scene pixels changed'
    print(f'Passed Clerestory replay, {world_format} WebGL profiles, stained glass, interior and moving camera.')
