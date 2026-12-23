// Blends four ground materials. The weights hold the shares of grass, rock, gravel and dirt. The alpha of sward and
// earth is the height of their detail, so grass gives way to the tips of the stones first. Stone holds pebbles in its
// color and the crags of the rock in its alpha.

// A second, turned and larger copy takes over with distance and hides that the texture repeats.
// A macro, because a function cannot take a texture on every backend.
vec2 turned(vec2 p) { return vec2(p.x * .8 - p.y * .6, p.x * .6 + p.y * .8); }
#define TILE(map, p, size) mix(texture(map, (p) / size), texture(map, turned(p) / (size * 5.3)), .3 + .5 * far)

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position;
    float far = smoothstep(12., 70., distance(p, cameraPosition()));
    vec4 share = texture(weights, i.instance.zw + p.xz * i.instance.xy);
    vec3 n = abs(i.normal);

    vec4 grass = TILE(sward, p.xz, 3.1);
    vec4 gravel = TILE(stone, p.xz, .8);
    vec4 dirt = TILE(earth, p.xz, 2.7);
    // Project rock from the sides too, because a texture from above stretches on a steep slope.
    vec3 side = n * n * n;
    side /= side.x + side.y + side.z;
    // Its layers lie flat, so the sides stretch the texture sideways.
    float crag = texture(stone, p.zy / vec2(13., 5.)).a * side.x + texture(stone, p.xz / 9.).a * side.y
        + texture(stone, p.xy / vec2(13., 5.)).a * side.z;
    // Finer layers and cracks inside the large ones.
    float split = texture(stone, p.zy / vec2(3.7, 1.3) + .37).a * side.x + texture(stone, p.xz / 2.9).a * side.y
        + texture(stone, p.xy / vec2(3.7, 1.3) + .37).a * side.z;
    crag = clamp(crag * .75 + (split - .35) * .7 + .1, 0., 1.);
    vec4 rock = vec4(mix(vec3(.075, .068, .06), vec3(.4, .37, .33), crag), crag);
    gravel.a = dot(gravel.rgb, vec3(.8));

    // Within a transition the material whose detail stands higher wins.
    vec4 rise = vec4(grass.a, rock.a, gravel.a, dirt.a) * .6 + share;
    rise *= step(.004, share);
    float top = max(max(rise.x, rise.y), max(rise.z, rise.w));
    vec4 blend = max(rise - top + mix(.18, .6, far), 0.);
    blend /= blend.x + blend.y + blend.z + blend.w;

    float patches = noise2(p.xz * .11) * .6 + noise2(p.xz * .031) * .4;
    grass.rgb *= mix(vec3(.72, .86, .7), vec3(1.3, 1.12, .82), patches);
    // The ground does not know the season. The game hands over the color that its grass has now.
    grass.rgb *= turf.rgb;
    rock.rgb *= .8 + .4 * noise2(vec2(p.y * 1.7, patches * 3.));
    gravel.rgb *= vec3(1.08, 1.03, .95);

    s.baseColor = grass.rgb * blend.x + rock.rgb * blend.y + gravel.rgb * blend.z + dirt.rgb * blend.w;
    s.occlusion *= mix(1., .55 + .45 * dot(blend, vec4(grass.a, rock.a, gravel.a, dirt.a)), 1. - far);
    s.roughness = dot(blend, vec4(.95, .86, .8, .92));
    s.metallic = 0.;
}
