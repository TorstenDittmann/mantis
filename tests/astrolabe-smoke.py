"""Verify a prepared Sculta-Pipe scene and its animated part in the browser player."""
from PIL import ImageChops
from cinematic_smoke import exercise


if __name__ == '__main__':
    ticks = (0, 240, 480, 720, 960)
    info, frames, *views = exercise('Astrolabe', 960, ['shadow', 'opaque', 'postProcess'], ticks)
    model, = info['assets']
    assert model['Id'] == 'clock' and model['Kind'] == 'scene' and model['Diagnostics'] == []
    assert (model['Nodes'], model['Primitives'], model['Materials'], model['Triangles']) == (104, 103, 8, 238344)
    assert {'Carrier', 'Meridian', 'Earth', 'Mars'} <= set(model['NodeNames'])
    assert {'Gilt brass', 'Marine enamel', 'Solar gold'} <= set(model['MaterialNames'])
    for tick, view in zip(ticks, views):
        assert frames[tick]['state']['carrier']['degrees'] == (tick % 960) * .375
        assert view.profile['passes']['color']['triangles'] >= 248000, view.profile
        assert view.profile['hdrStatus'] in ('active', 'fallback')
    for view in views[1:-1]:
        change = ImageChops.difference(views[0].image, view.image).convert('L')
        assert sum(change.histogram()[20:]) > 14000
    assert ImageChops.difference(views[0].image, views[-1].image).getbbox() is None
    print('Astrolabe completed 960 ticks in the browser. Five poses match CPU replay and the loop closes exactly.')
