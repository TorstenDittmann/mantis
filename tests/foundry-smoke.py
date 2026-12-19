"""Check the Foundry material grid as the light moves across a fixed camera."""
from collections import defaultdict

from PIL import ImageStat

from cinematic_smoke import exercise


def materials(info):
    pbr = info['pbr']['3d']
    assert not pbr['truncated'] and pbr['count'] == len(pbr['materials']) >= 9, pbr
    # Ignore the stand's untextured materials. Each sphere row shares one set of maps.
    rows = defaultdict(list)
    for material in pbr['materials']:
        if material['region'] is not None:
            rows[tuple(material['region'])].append(material)
    assert len(rows) == 3, rows
    assert sorted(row[0]['metallic'] for row in rows.values()) == [0, 0, 1], rows
    for row in rows.values():
        assert len({m['metallic'] for m in row}) == 1, row
        assert sorted(m['roughness'] for m in row) == [.20, .46, .80], row


def profile(data):
    assert (data['width'], data['height']) == (640, 360)
    assert data['quality'] == dict(preset='review', shadowSize=1024, samples=1), data
    assert data['driver'] and data['geometryBytes'] > 0 and data['textures']['atlasBytes'] > 4, data
    for name in ('shadow', 'color'):
        stage = data['passes'][name]
        assert stage['drawCalls'] >= 9 and stage['triangles'] > 0 and stage['cpuMs'] >= 0, data
    for field in ('triangles', 'drawCalls'):
        assert data[field] == sum(data['passes'][name][field] for name in ('shadow', 'color')), data


def check_light(left, right):
    assert left.profile['viewProjection'] == right.profile['viewProjection']
    a, b = left.image.convert('L'), right.image.convert('L')

    def luminance(image, x, y):
        return ImageStat.Stat(image.crop((x, y - 20, x + 24, y + 17))).mean[0]

    # The fixed 8.12-unit vertical span projects each unit sphere to a 44 px radius.
    # Sample well inside it and exclude the stand. Compare the same patch across
    # frames so grain, veins and the emissive strips cannot mimic moving light.
    for name, y in [('copper', 68), ('marble', 180), ('walnut', 292)]:
        for column, x in enumerate((170, 320, 470)):
            west = luminance(a, x - 28, y) - luminance(b, x - 28, y)
            east = luminance(b, x + 4, y) - luminance(a, x + 4, y)
            assert min(west, east) > 12, (name, column, west, east)


if __name__ == '__main__':
    info, frames, left, right = exercise('Foundry', 720, ['shadow', 'opaque'])
    materials(info)
    sun = frames[0]['state']['sun']
    assert sun['x'] < 0 and frames[360]['state']['sun'] == dict(sun, x=-sun['x']), sun
    assert [(f['tick'], e['kind'], e['objectId']) for f in frames for e in f['events']] == [
        (360, 'reversed', 'sun'), (720, 'reversed', 'sun')]
    profile(left.profile)
    profile(right.profile)
    check_light(left, right)
    print('Passed Foundry CPU replay, PBR materials, browser profiles and lighting on nine spheres.')
