"""Compare the imported doorway, garden and return trip against the CPU replay."""
from PIL import ImageChops
from cinematic_smoke import exercise


if __name__ == '__main__':
    stages = ['shadow', 'opaque', 'transparent', 'postProcess']
    info, frames, closed, moving, garden, returning = exercise('Threshold', 960, stages, (0, 160, 480, 800))
    asset, = [item for item in info['assets'] if item['Id'] == 'courtyard']
    assert (asset['Kind'], asset['Id'], asset['Nodes'], asset['Primitives'], asset['Materials'],
            asset['Triangles'], asset['Diagnostics']) == ('scene', 'courtyard', 10, 17, 8, 18151, [])
    report = info['mappedMaterials']['3d']
    assert report == info['mappedMaterials']['2d'] and report['count'] == 16 and not report['truncated']
    # Eight courtyard materials plus eight props dressed in the baked 1K web finishes on UV1.
    finished = [m for m in report['materials'] if m['baseColor'] and m['baseColor']['prepared']]
    courtyard = [m for m in report['materials'] if m not in finished]
    assert len(courtyard) == 8 and len(finished) == 8
    assert all(m['baseColor']['texCoord'] == m['normal']['texCoord'] == 1 and m['baseColor']['width'] == 1024
               and m['normal']['prepared']['role'] == 'normal' for m in finished)
    glass, = [m for m in courtyard if m['alpha'] == 'blend']
    assert glass['doubleSided'] and abs(glass['factors']['baseColor'][3] - .43) < .0001
    # The sample makes the imported fanlight refract the garden behind it.
    assert (glass['transmission'], glass['ior'], glass['thickness']) == (.85, 1.52, .03), glass
    door, = [m for m in courtyard if m['metallicRoughness']]
    assert (door['baseColor']['texCoord'], door['baseColor']['wrapS'], door['baseColor']['srgb']) == (0, 10497, True)
    varnish = door['metallicRoughness']
    assert (varnish['texCoord'], varnish['wrapT'], varnish['srgb']) == (1, 33071, False)
    assert door['baseColor']['image'] != varnish['image']
    assert frames[0]['state']['door']['angle'] == 0
    assert frames[160]['state']['door'] == frames[800]['state']['door']
    assert -1.5708 < frames[160]['state']['door']['angle'] < 0
    assert frames[480]['state']['door']['angle'] == -1.5708 and frames[480]['state']['camera']['z'] < 0
    for view in (closed, moving, garden, returning):
        p = view.profile
        assert p['hdrStatus'] in ('active', 'fallback') and p['passes']['color']['triangles'] > 18151, p
        # The five courtyard images keep their 256 x 256 RGBA8 mip chains. The finishes add compressed 1K chains.
        assert p['textures']['materialBytes'] > 5 * 4 * sum(4**i for i in range(9)), p['textures']
    for view in (moving, garden, returning):
        delta = ImageChops.difference(view.image, closed.image).convert('L')
        assert sum(delta.histogram()[20:]) > 640 * 360 // 5
    print('Verified the Threshold doorway, five courtyard mip chains, 1K finishes and a 960-tick loop at four camera positions.')
