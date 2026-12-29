// Adapted from https://vgpu.sh/primitives/interior-mapping (MIT, see vgpu-LICENSE.txt).
// Position in opening UV and depth units. Faces 0..4 are back, left, right, floor, ceiling.
struct VgpuInteriorHit { vec3 position; vec2 uv; int face; };

VgpuInteriorHit vgpuInteriorMapping(vec2 entry, vec2 slope, float depth) {
    // A parallel ray on a boundary still travels into the room. Ties favor back, then X.
    float x = slope.x == 0. ? depth : ((slope.x > 0. ? 1. : 0.) - entry.x) / slope.x;
    float y = slope.y == 0. ? depth : ((slope.y > 0. ? 1. : 0.) - entry.y) / slope.y;
    float z = min(depth, min(x, y));
    vec3 p = vec3(clamp(entry + z * slope, 0., 1.), z);
    if (z == depth) return VgpuInteriorHit(p, p.xy, 0);
    if (z == x) return VgpuInteriorHit(p, vec2(z / depth, p.y), slope.x > 0. ? 2 : 1);
    return VgpuInteriorHit(p, vec2(p.x, z / depth), slope.y > 0. ? 4 : 3);
}
