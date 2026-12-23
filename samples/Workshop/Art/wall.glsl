// Old brickwork under broken plaster. The pictures hold height in the alpha of the color, and in the second one the
// normal, roughness and occlusion. UV is in meters.
#define BRICK 2.
#define PLASTER 1.85

// The directions on the surface in which the picture runs right and down, from the change between two pixels.
mat3 frame(vec3 n, vec3 p, vec2 uv) {
    vec3 px = dFdx(p), py = dFdy(p), a = cross(py, n), b = cross(n, px);
    vec2 ux = dFdx(uv), uy = dFdy(uv);
    float turn = dot(px, a) < 0. ? -1. : 1.;
    vec3 t = a * ux.x + b * uy.x, d = a * ux.y + b * uy.y;
    float size = turn * inversesqrt(max(max(dot(t, t), dot(d, d)), 1e-20));
    return mat3(t * size, d * size, n);
}

float cloud(vec2 p) { return .55 * noise2(p) + .3 * noise2(p * 2.13 + 7.1) + .15 * noise2(p * 4.37 + 2.3); }

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position;
    vec2 uv = i.uv, dx = dFdx(uv), dy = dFdy(uv);
    mat3 to = frame(normalize(i.normal), p, uv);
    float away = distance(p, cameraPosition()), near = 1. - smoothstep(3.5, 7., away);
    bool yard = wall.x > .5;

    // Plaster holds longest at half height. Damp and knocks took it off lower down.
    float cover = cloud(uv * vec2(.8, 1.05) + wall.y) * .75 + noise2(uv * 5.3 + 3.) * .16 + noise2(uv * 17.) * .06;
    cover += (yard ? -.16 : .05) - .2 * exp(-max(p.y, 0.) / .28);

    // Walk along the view into the relief, 24 millimeters deep.
    vec3 v = vec3(dot(i.view, to[0]), dot(i.view, to[1]), max(dot(i.view, to[2]), .25));
    const float steps = 14.;
    vec2 slide = -v.xy / v.z * .024 * near / steps;
    float level = 1., before = 1., high = 0., last = 0., k = 0.;
    vec2 at = uv;
    for (float n = 0.; n <= steps; n++) {
        float ha = textureGrad(brick, at / BRICK, dx / BRICK, dy / BRICK).a, hb = textureGrad(plaster, at / PLASTER + .37, dx / PLASTER, dy / PLASTER).a;
        k = smoothstep(.36, .42, cover + (hb - .7) * .16);
        last = high;
        high = mix(ha * .55, .52 + .48 * hb, k);
        if (high >= level || near <= 0.) break;
        before = level;
        level -= 1. / steps;
        at += slide;
    }
    if (near > 0. && level < 1.) {
        float over = high - level, under = before - last;
        at -= slide * clamp(over / max(over + under, 1e-3), 0., 1.);
    }

    vec4 a = textureGrad(brick, at / BRICK, dx / BRICK, dy / BRICK), b = textureGrad(plaster, at / PLASTER + .37, dx / PLASTER, dy / PLASTER);
    vec4 da = textureGrad(brickdata, at / BRICK, dx / BRICK, dy / BRICK), db = textureGrad(plasterdata, at / PLASTER + .37, dx / PLASTER, dy / PLASTER);
    // Whitewash stays in the joints and wears off the faces of the bricks.
    a.rgb = mix(a.rgb, a.rgb * vec3(.86, .56, .42), smoothstep(.42, .7, cloud(uv * 2.7 + 21.)) * .75);
    vec3 color = mix(a.rgb, b.rgb, k);
    vec4 data = mix(da, db, k);
    vec2 bump = (data.xy * 2. - 1.) * 1.25;

    // The broken edge of the plaster stands in its own shadow.
    float rim = 4. * k * (1. - k);
    color *= 1. - .45 * rim;

    // Damp climbs from the floor to a tide line, water ran down in places and smoke darkened the top.
    float tide = .34 + .3 * cloud(vec2(uv.x * 1.3, 4.)) - p.y - (yard ? .1 : 0.), damp = smoothstep(0., .12, tide);
    float line = exp(-pow(tide / .018, 2.));
    color = mix(color, color * vec3(.62, .55, .46), damp * .75);
    color = mix(color, vec3(.72, .69, .62), line * .22);
    float run = smoothstep(.62, .85, noise2(vec2(uv.x * 7., uv.x * 2.1 + 3.)) * .8 + .25 * noise2(uv * vec2(30., 1.5))) * smoothstep(.4, 2.6, p.y);
    color *= 1. - .3 * run;
    if (yard) {
        float moss = smoothstep(.5, .85, .8 * cloud(uv * 3.1 + 70.) + .55 * exp(-max(p.y + .1, 0.) / .22) - .12 + .45 * (.6 - high));
        color = mix(color, vec3(.05, .06, .025) * (.6 + data.w), moss * .7);
        data.z = mix(data.z, 1., moss);
    } else {
        // Smoke of the lamp and forty winters over the bench.
        float soot = exp(-pow((p.z + .45) / .75, 2.)) * smoothstep(1.7, 2.8, p.y) * smoothstep(-2.6, -3., p.x) + .45 * smoothstep(2.35, 2.85, p.y);
        color *= 1. - .5 * soot * (.7 + .6 * cloud(uv * 3.));
    }

    s.baseColor = s.baseColor * color * 1.25;
    s.normal = normalize(to * vec3(bump.x, -bump.y, 1.));
    s.occlusion *= data.w * mix(1., .55 + .45 * smoothstep(.1, .6, high), near) * (1. - .4 * rim);
    s.roughness = clamp(data.z - .3 * damp * smoothstep(.5, .8, cloud(uv * 4.)), .35, 1.);
}
