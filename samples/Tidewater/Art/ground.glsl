// Blends grass, rock, the stones of the riverbed and sand by the shares in weights. The green of the instance data is
// not needed: how wet the sand is follows from its height above the tide, which data holds.

vec2 turned(vec2 p) { return vec2(p.x * .8 - p.y * .6, p.x * .6 + p.y * .8); }
#define TILE(map, p, size) mix(texture(map, (p) / size), texture(map, turned(p) / (size * 5.3)), .3 + .5 * far)

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position;
    float far = smoothstep(12., 70., distance(p, cameraPosition()));
    vec4 share = texture(weights, i.instance.zw + p.xz * i.instance.xy);
    vec3 side = abs(i.normal);
    side = side * side * side;
    side /= side.x + side.y + side.z;

    vec4 grass = TILE(turf, p.xz, 3.1);
    vec4 pebbles = TILE(stone, p.xz, .9);
    vec4 beach = TILE(sand, p.xz, 2.3);
    float crag = texture(stone, p.zy / vec2(11., 5.)).a * side.x + texture(stone, p.xz / 8.).a * side.y
        + texture(stone, p.xy / vec2(11., 5.)).a * side.z;
    vec4 rock = vec4(mix(vec3(.07, .062, .055), vec3(.4, .36, .31), crag), crag);
    pebbles.a = dot(pebbles.rgb, vec3(.8));

    vec4 rise = vec4(grass.a, rock.a, pebbles.a, beach.a) * .5 + share;
    rise *= step(.004, share);
    vec4 blend = max(rise - max(max(rise.x, rise.y), max(rise.z, rise.w)) + mix(.2, .6, far), 0.);
    blend /= blend.x + blend.y + blend.z + blend.w;

    float patches = noise2(p.xz * .11) * .6 + noise2(p.xz * .031) * .4;
    grass.rgb *= mix(vec3(.7, .85, .65), vec3(1.25, 1.1, .8), patches);
    beach.rgb *= mix(.9, 1.08, patches);
    s.baseColor = grass.rgb * blend.x + rock.rgb * blend.y + pebbles.rgb * blend.z + beach.rgb * blend.w;
    s.roughness = dot(blend, vec4(.95, .86, .75, .93));
    // Waves have wet the ground up to a line that wanders. Data holds the height of the tide.
    float wet = 1. - smoothstep(.12, .5, p.y - i.data.x - .3 * noise2(p.xz * .35));
    wet *= 1. - blend.x;
    s.baseColor *= mix(1., .52, wet);
    s.roughness = mix(s.roughness, .32, wet * .8);
    s.metallic = 0.;
}
