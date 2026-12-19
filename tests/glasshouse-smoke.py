"""Check Glasshouse render dependencies, scene detail and its untinted viewfinder."""
from PIL import ImageChops

from cinematic_smoke import exercise


def pixels(image, tick):
    # At 640 x 360 each logical viewfinder unit covers one canvas pixel.
    interior = image.crop((40, 40, 600, 320))
    assert interior.getcolors(512) is None, f'Missing lit scene at tick {tick}'
    # Ivory at 86% opacity over any background. The world tint changes between
    # these two frames, but must never be applied to the HUD.
    marks = [(320, y) for y in range(18, 24)]
    for x, dx in ((18, 1), (621, -1)):
        for y, dy in ((18, 1), (341, -1)):
            marks.extend((x + dx*i, y) for i in range(1, 13))
            marks.extend((x, y + dy*i) for i in range(1, 13))
    for xy in marks:
        rgb = image.getpixel(xy)
        assert all(.86*c - 3 <= v <= .86*c + .14*255 + 3
                   for c, v in zip((255, 241, 206), rgb)), (tick, xy, rgb)
    return interior


if __name__ == '__main__':
    # Soft mist and light shafts read the camera depth of every opaque surface. They read it after
    # the opaque pass, which provides it, so the plan has no depth prepass.
    stages = ['shadow', 'opaque', 'transparent', 'postProcess', 'hud']
    info, _, first, middle = exercise('Glasshouse', 960, stages)
    nodes = info['renderGraph']['3d']
    assert {'opaqueColor', 'worldDepth', 'sceneDepth'} <= set(nodes[2]['reads']), nodes
    assert 'transparentColor' in nodes[3]['reads'] and 'gradedColor' in nodes[4]['reads'], nodes
    start, approach = pixels(first.image, 0), pixels(middle.image, 480)
    changed = sum(ImageChops.difference(start, approach).convert('L').histogram()[20:])
    assert changed > start.width * start.height // 8, f'Only {changed} scene pixels changed'
    print('Passed Glasshouse CPU replay, five render stages, browser frames, HUD and autoplay.')
