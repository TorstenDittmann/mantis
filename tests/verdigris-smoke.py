"""Check that one surface shader draws polished and weathered copper in the Verdigris export."""
from PIL import ImageStat

from cinematic_smoke import exercise


def instances(info):
    shaded = info['shaderMaterials']['3d']
    assert shaded['count'] == 2 and not shaded['truncated'], shaded
    polished, weathered = shaded['materials']
    assert polished['surface'] == weathered['surface'] == 'copper', shaded
    assert polished['factors'] == weathered['factors'], shaded
    assert polished['parameters']['patina'][0] == 0 and weathered['parameters']['patina'][0] == 1, shaded
    assert polished['parameters']['grain'] == weathered['parameters']['grain'], shaded
    surface = next(a for a in info['assets'] if a['Kind'] == 'surface')
    assert surface['Id'] == 'copper' and surface['Parameters'] == ['patina', 'grain'], surface


def green(image, x, y, radius=12):
    """Ratio of mean green to mean red in a patch at 640 x 360."""
    r, g, _ = ImageStat.Stat(image.crop((x - radius, y - radius, x + radius, y + radius))).mean
    return g / max(r, 1)


def check(view, label):
    image = view.image
    # Large vessels on the pedestals: bare and fully weathered instances of the same mesh.
    bare, weathered = green(image, 212, 105), green(image, 428, 105)
    assert bare < .95 and weathered > 1.2, (label, bare, weathered)
    # The lower row is one batch. Instance.Color.X scales the coverage from 0 to 1.
    row = [green(image, x, 304, 8) for x in (134, 227, 320, 413, 506)]
    assert row[0] < .95 and row[4] > 1.2 and row[0] < row[2] < row[4], (label, row)
    assert abs(row[0] - bare) < .12, (label, row, bare)
    print(f'{label}: bare {bare:.2f}, weathered {weathered:.2f}, row {[round(r, 2) for r in row]}', flush=True)


if __name__ == '__main__':
    info, frames, opening, reversed_light = exercise('Verdigris', 720, ['shadow', 'opaque', 'postProcess'])
    instances(info)
    assert [(f['tick'], e['kind'], e['objectId']) for f in frames for e in f['events']] == [
        (360, 'reversed', 'light'), (720, 'reversed', 'light')]
    check(opening, 'tick 0')
    check(reversed_light, 'tick 360')
    assert opening.profile['drawCalls'] == reversed_light.profile['drawCalls'], (opening.profile, reversed_light.profile)
    print('Passed Verdigris CPU replay, shader material instances and browser patina coverage.')
