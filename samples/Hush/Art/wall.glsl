// Wallpaper over old plaster. The pattern of a woven fabric tells where the paper is glossy, seams run every half meter, and
// where damp came through the paper hangs in rags. UV is in meters, with V down from the floor of the storey.
//   ink     rgb of the pattern against the ground, and the length of its repeat in meters
//   ruin    how much paper is gone, how dirty it is, 1 for bare plaster, and a number of its own for each room
//   heights the wall's top above the floor, 1 if the pattern is the blue of its picture
// The vertex color is the ground of the paper.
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
    float up = -uv.y, seed = ruin.w * 17.3;
    float near = 1. - smoothstep(4., 8., distance(p, cameraPosition()));

    // Damp comes from the ceiling and from a few places in the wall, and the paper lets go there.
    float top = heights.x - up, damp = smoothstep(.42, .8, cloud(uv * vec2(.55, .4) + seed) * .8 + .45 * exp(-top / .35) - .06);
    float hold = cloud(uv * vec2(1.7, 1.2) + seed + 5.) + .28 * (noise2(uv * vec2(9., 6.)) - .5) + .07 * (noise2(uv * 41.) - .5) - .24 * damp + .2 - ruin.x;
    float seam = abs(fract(uv.x / .53 + .25) - .5) * .53;
    hold -= .16 * exp(-seam / .03) * smoothstep(.35, .75, noise2(vec2(floor(uv.x / .53 + .75) * 3.7 + seed, uv.y * .8)));
    float film = ruin.z > .5 ? 0. : smoothstep(.300, .306, hold), lift = film * (1. - smoothstep(.306, .345, hold)), edge = smoothstep(.27, .30, hold) * (1. - film);

    vec4 b = texture(plaster, uv / 1.9 + seed), db = texture(plasterdata, uv / 1.9 + seed);
    vec2 cell = uv.yx / ink.w;
    vec4 a = texture(paper, cell), da = texture(paperdata, cell);
    float figure = heights.y > .5 ? smoothstep(.24, .4, a.b) : smoothstep(.25, .35, dot(a.rgb, vec3(.333)));

    // The paper: silk on a matte ground, faded where the sun reached it and brown from smoke.
    vec3 ground = s.baseColor * (.82 + .3 * a.a), color = mix(ground, ink.rgb * (.8 + .35 * a.a), figure * .6);
    float fade = cloud(uv * .7 + seed + 30.);
    color = mix(color, color * vec3(.62, .52, .4), smoothstep(.3, .8, fade) * ruin.y);
    float ring = abs(cloud(uv * vec2(1.1, .8) + seed) - .53);
    color *= 1. - .38 * damp - .3 * damp * smoothstep(.05, .0, ring);
    float run = smoothstep(.62, .85, noise2(vec2(uv.x * 6., seed)) * .8 + .25 * noise2(uv * vec2(28., 1.4))) * smoothstep(1.6, .1, top);
    color *= 1. - .35 * run;
    color *= 1. - .45 * exp(-seam / .0012) * near;
    float rough = mix(.82, .5, figure) + .15 * fade;
    vec2 bump = (da.yx * 2. - 1.) * .32;

    vec3 bare = ruin.z > .5 ? s.baseColor * b.rgb * 1.3 : vec3(.52, .47, .39) * b.rgb * 1.2;
    bare *= (1. - .45 * damp) * (.8 + .35 * cloud(uv * 3.));
    // A crack wanders through the plaster.
    float crack = abs(cloud(uv * vec2(1.3, 1.) + seed * 2.) - .5);
    bare *= 1. - .55 * smoothstep(.006, .001, crack) * near;
    color = mix(bare, color * (1. + .5 * lift), film);
    color *= 1. - .5 * edge;
    rough = mix(.92, rough, film);
    bump = mix((db.xy * 2. - 1.) * .9, bump, film);
    // The torn edge curls toward the room.
    vec2 slope = vec2(dFdx(hold), dFdy(hold));
    vec3 curl = normalize(cross(dFdy(p), to[2])) * slope.x + normalize(cross(to[2], dFdx(p))) * slope.y;

    s.baseColor = color;
    s.normal = normalize(to * vec3(bump.x, -bump.y, 1.) + clamp(curl * lift * 9., -.5, .5));
    s.occlusion *= mix(db.w, .7 + .3 * da.w, film) * (1. - .5 * edge) * mix(1., .75, exp(-top / .12)) * mix(1., .7, exp(-up / .1));
    s.roughness = clamp(rough - .3 * damp * smoothstep(.55, .8, fade), .3, 1.);
    // The vertex keeps its wear there, and a solid surface leaves no hole in a saved picture.
    s.alpha = 1.;
}
