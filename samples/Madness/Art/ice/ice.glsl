// Snow and old ice: floes, the barrier, the walls of a crevasse. The texture coordinates are metres, on walls the second one goes up.
//   color.r  1 where wind-packed snow lies, 0 on bare ice      color.g  how deep the light has gone, which makes ice blue      color.a  shade
//   shade  colour of the snow, and how much it glitters
//   deep   colour of ice that light has crossed, and how much of it there is
//   years  strength and number per metre of the yearly layers, height of the relief, metres that the coarse pattern covers
vec3 raised(vec3 n, vec3 p, float across, float down) {
    vec3 dx = dFdx(p), dy = dFdy(p), a = cross(dy, n), b = cross(n, dx);
    float det = dot(dx, a);
    return normalize(abs(det) * n - sign(det) * (across * a + down * b));
}

#define FINE 2.5
#define RELIEF(p, snow) mix(texture(grain, (p) / years.w).a * .16 + texture(grain, (p) / FINE).a * .05, texture(crust, (p) / years.w).b * .16 + texture(crust, (p) / FINE).b * .035, snow)

void surface(inout Surface s, SurfaceInput i) {
    vec2 uv = i.uv, across = dFdx(uv), down = dFdy(uv);
    float pixel = max(length(across), length(down)), near = 1. - smoothstep(.02, .25, pixel);
    vec4 coarse = texture(grain, uv / years.w), fine = texture(grain, uv / FINE), clear = texture(within, uv / 2.7);
    float patchy = noise2(uv * .23) * .6 + noise2(uv * .9) * .4;
    float snow = smoothstep(.35, .62, i.color.r + (coarse.a - .5) * .3 * i.color.r + (patchy - .5) * .35 * step(.02, i.color.r));

    float here = RELIEF(uv, snow);
    vec3 n = raised(i.normal, i.position, (RELIEF(uv + across, snow) - here) * years.z, (RELIEF(uv + down, snow) - here) * years.z);

    // Each year left one bright and one dark band.
    float bend = uv.y + 1.6 * noise2(uv * vec2(.031, .05)) + .35 * noise2(uv * vec2(.21, .3));
    float year = noise2(vec2(bend * years.y, uv.x * .013)) * .65 + noise2(vec2(bend * years.y * 3.7, uv.x * .05)) * .35;
    float band = smoothstep(.35, .7, year);
    float blue = clamp(i.color.g + (.33 - coarse.a) * .5 + (.5 - band) * years.x, 0., 1.) * deep.a;
    vec3 bare = mix(vec3(.70, .82, .88), deep.rgb, blue);
    bare = mix(bare, vec3(.86, .92, .94), (clear.r * .8 + clear.a * .3) * near);
    bare *= .86 + .22 * band;

    vec3 white = shade.rgb * (.93 + .09 * patchy) * mix(1., .9 + .12 * texture(crust, uv).b, near);
    s.baseColor = mix(bare, white, snow);
    s.roughness = mix(mix(.42, .16, blue * near), .82, snow);
    // Single crystals that happen to face the sun.
    vec2 cell = floor(uv * 260.);
    float spark = step(.9975, hash21(cell)) * snow * shade.a * (1. - smoothstep(.0015, .006, pixel));
    n = normalize(n + spark * (vec3(hash21(cell + 7.), hash21(cell + 19.), hash21(cell + 31.)) - .5) * 1.4);
    s.roughness = mix(s.roughness, .12, spark);
    s.normal = n;
    // Snow and ice hand light on, so their hollows are never black.
    s.occlusion *= mix(1., i.color.a, .85) * mix(1., .82 + .18 * coarse.a, near);
    s.metallic = 0.;
    s.alpha = 1.; // The last part of the vertex color is shade here, the engine takes it for transparency.
}
