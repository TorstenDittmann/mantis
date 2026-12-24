// Blends the scanned grounds. The weights hold the shares of grass, rock, gravel and dirt. The alpha of every picture is
// the height of its detail, so grass gives way to the tips of the stones first.

// A second, turned and larger copy takes over with distance and hides that the picture repeats.
// A macro, because a function cannot take a texture on every backend.
vec2 turned(vec2 p) { return vec2(p.x * .8 - p.y * .6, p.x * .6 + p.y * .8); }
#define TILE(map, p, size) mix(texture(map, (p) / size), texture(map, turned(p) / (size * 4.3)), .25 + .5 * far)
// Rock is projected from the sides, because a picture from above stretches on a steep slope.
#define SIDES(size, shift) (texture(cliff, (p.zy + shift.zy) / size) * side.x + texture(cliff, (p.xz + shift.xz) / size) * side.y + texture(cliff, (p.xy + shift.xy) / size) * side.z)

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position;
    float away = distance(p, cameraPosition()), far = smoothstep(18., 90., away);
    vec4 share = texture(weights, i.instance.zw + p.xz * i.instance.xy);
    float patches = noise2(p.xz * .11) * .6 + noise2(p.xz * .031) * .4;

    vec4 grass = TILE(sward, p.xz, 2.6);
    vec4 gravel = TILE(pebbles, p.xz, 2.4);
    vec4 dirt = TILE(earth, p.xz, 3.1);
    vec4 fallen = TILE(litter, p.xz, 2.2);
    vec3 side = i.normal * i.normal;
    side *= side;
    side /= side.x + side.y + side.z;
    vec4 rock = mix(SIDES(9., vec3(0.)), SIDES(26., vec3(3.)), .35 + .25 * far);

    // Nothing loose stays on a steep face, so the walls of the cut are rock.
    float steep = 1. - smoothstep(.55, .78, i.normal.y);
    share.y += (share.z + share.w) * steep;
    share.zw *= 1. - steep;

    // Bare soil shows where the grass is thin, and stones lie at the edge of the road.
    float bare = smoothstep(.62, .8, noise2(p.xz * .43) * .55 + noise2(p.xz * 1.7) * .45) * .5;
    share.w += share.x * bare;
    share.x *= 1. - bare;
    float tracks = smoothstep(.45, .75, noise2(p.xz * .9)) * .45;
    share.z += share.w * tracks * (1. - share.x);
    share.w *= 1. - tracks * (1. - share.x);

    // Within a transition the material whose detail stands higher wins.
    vec4 rise = vec4(grass.a, rock.a, gravel.a, dirt.a) * .6 + share;
    rise *= step(.004, share);
    float top = max(max(rise.x, rise.y), max(rise.z, rise.w));
    vec4 blend = max(rise - top + mix(.16, .6, far), 0.);
    blend /= blend.x + blend.y + blend.z + blend.w;

    grass.rgb *= mix(vec3(.66, .82, .62), vec3(1.42, 1.18, .86), patches);
    // The ground does not know the season. The game hands over the color that its grass has now.
    grass.rgb *= turf.rgb;
    // Water runs down the rock and leaves dark streaks, and lichen grows where it stays damp.
    float streaks = noise2(vec2((p.x + p.z) * .9, p.y * .07)) * .6 + noise2(vec2((p.x - p.z) * 2.3, p.y * .13)) * .4;
    rock.rgb *= mix(vec3(.55, .54, .53), vec3(1.12, 1.08, 1.), smoothstep(.25, .6, streaks));
    rock.rgb = mix(rock.rgb, rock.rgb * vec3(.72, .86, .42), smoothstep(.55, .75, noise2(p.zy * .33 + p.xy * .21)) * smoothstep(.1, .6, i.normal.y) * .8);
    gravel.rgb *= .75 + .4 * patches;
    dirt.rgb *= .8 + .45 * patches;

    vec3 color = grass.rgb * blend.x + rock.rgb * blend.y + gravel.rgb * blend.z + dirt.rgb * blend.w;
    float height = dot(blend, vec4(grass.a, rock.a, gravel.a, dirt.a));
    // Fallen leaves gather in drifts, and between the stones first.
    float drift = noise2(p.xz * .21) * .55 + noise2(p.xz * .73) * .3 + (1. - height) * .15;
    float cover = smoothstep(.95 - .75 * woods.w, 1.05 - .55 * woods.w, drift + .35 * fallen.a) * (1. - .85 * blend.y) * step(.01, woods.w);
    color = mix(color, fallen.rgb, cover);
    height = mix(height, fallen.a, cover);
    s.baseColor = color;

    // The slope of the detail height stands in for a normal map. One more sample to each side gives smoother light than the
    // difference between two pixels.
    const float e = .014;
    vec4 at = vec4(texture(sward, p.xz / 2.6).a, 0., texture(pebbles, p.xz / 2.4).a, texture(earth, p.xz / 3.1).a);
    vec4 besideX = vec4(texture(sward, (p.xz + vec2(e, 0.)) / 2.6).a, 0., texture(pebbles, (p.xz + vec2(e, 0.)) / 2.4).a, texture(earth, (p.xz + vec2(e, 0.)) / 3.1).a);
    vec4 besideZ = vec4(texture(sward, (p.xz + vec2(0., e)) / 2.6).a, 0., texture(pebbles, (p.xz + vec2(0., e)) / 2.4).a, texture(earth, (p.xz + vec2(0., e)) / 3.1).a);
    vec3 grade = vec3(dot(blend, besideX - at), 0., dot(blend, besideZ - at)) * 1.7 * (1. - cover) * (1. - far);
    // The same for rock, seen from the sides. Its cracks are wider and stay visible for longer.
    const float w = .06;
    float a = texture(cliff, p.zy / 9.).a * side.x + texture(cliff, p.xy / 9.).a * side.z;
    float along = texture(cliff, (p.zy + vec2(w, 0.)) / 9.).a * side.x + texture(cliff, (p.xy + vec2(w, 0.)) / 9.).a * side.z;
    float up = texture(cliff, (p.zy + vec2(0., w)) / 9.).a * side.x + texture(cliff, (p.xy + vec2(0., w)) / 9.).a * side.z;
    grade += vec3((along - a) * side.z, up - a, (along - a) * side.x) * blend.y * 3.4 * (1. - smoothstep(50., 160., away));
    s.normal = normalize(i.normal - grade);

    s.occlusion *= mix(1., .5 + .5 * height, 1. - .7 * far);
    s.roughness = dot(blend, vec4(.95, .84, .78, .93));
    s.metallic = 0.;
}
