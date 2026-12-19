"""Check the Undercroft decal film: its replay, breach events and browser frames before and after the breach."""
from PIL import ImageChops

from cinematic_smoke import exercise


if __name__ == '__main__':
    stages = ['shadow', 'opaque', 'transparent', 'postProcess']
    info, frames, chipped, breached = exercise('Undercroft', 720, stages, ticks=(300, 480))
    assert [(f['tick'], e['kind'], e['objectId']) for f in frames for e in f['events']] == [
        (420, 'breached', 'panel'), (540, 'rebuilt', 'panel')]
    states = [frames[t]['state'] for t in (0, 300, 480, 600, 720)]
    assert states[0] == states[-1] == dict(panel='standing', steps=0, chips=0, puddles=0), states
    assert states[1] == dict(panel='standing', steps=20, chips=5, puddles=2), states
    assert states[2] == dict(panel='breached', steps=22, chips=0, puddles=3), states
    assert states[3]['chips'] == 1, states
    for view, tick in ((chipped, 300), (breached, 480)):
        interior = view.image.crop((40, 40, 600, 320))
        assert interior.getcolors(512) is None, f'Missing lit scene at tick {tick}'
        assert view.profile['triangles'] > 0 and view.profile['drawCalls'] > 0, view.profile
    # The breach removes the panel and its chips. The decals add geometry that leaves with them.
    assert chipped.profile['triangles'] > breached.profile['triangles'], (chipped.profile, breached.profile)
    changed = sum(ImageChops.difference(chipped.image, breached.image).convert('L').histogram()[20:])
    assert changed > 640 * 360 // 10, f'Only {changed} pixels changed'
    print('Passed Undercroft CPU replay, breach events and browser decal frames.')
