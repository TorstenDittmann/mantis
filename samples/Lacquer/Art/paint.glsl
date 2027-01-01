// Car paint. paint.rgb is its color and paint.w how much lacquer covers it. Coupe.cs gives each vertex its distance in meters
// to the edges of the parts: i.color.x side glass, i.color.y other glass, i.color.z holes, i.color.w the sill, i.uv.x doors
// and i.uv.y lids. Distances change evenly over a triangle, so the edges stay sharp at any distance.

float cover(float away) {
    return clamp(away / max(fwidth(away), 1e-5) + .5, 0., 1.);
}

// A seam this wide, as dark as the part of the pixel that it fills.
float seam(float away, float wide) {
    float pixel = max(fwidth(away), 1e-5);
    return clamp((.5 * wide - abs(away)) / pixel + .5, 0., 1.) * min(1., wide / pixel);
}

// Flat metal flakes that lie in the paint, each tilted its own way. One layer of cells seen along an axis.
vec3 flakes(vec2 p) {
    vec2 cell = floor(p), part = fract(p) - .5;
    vec2 tilt = vec2(hash21(cell + 3.7), hash21(cell + 91.3)) - .5;
    float size = .25 + .35 * hash21(cell + 17.1);
    return vec3(tilt, step(length(part + tilt * .4), size));
}

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal);
    // Flakes of .9 mm. Farther away than they can be told apart, many of them blur into a rougher surface.
    vec3 side = abs(n);
    vec2 flat2 = side.x > side.y && side.x > side.z ? p.yz : side.y > side.z ? p.xz : p.xy;
    vec3 flake = flakes(flat2 * 1100.);
    float pixel = length(fwidth(flat2)) * 1100.;
    float seen = 1. - smoothstep(.5, 1.6, pixel);
    vec3 tangent = normalize(abs(n.y) < .9 ? cross(n, vec3(0., 1., 0.)) : cross(n, vec3(1., 0., 0.)));
    vec3 bitangent = cross(n, tangent);
    s.normal = normalize(n + (tangent * flake.x + bitangent * flake.y) * (.55 * seen * flake.z));
    // Pigment looks deeper at a slant, where light takes a longer way through it.
    float facing = clamp(dot(n, i.view), 0., 1.);
    s.baseColor = paint.rgb * mix(.45, 1.25, facing * facing) * mix(1., mix(.7, 1.9, flake.z), seen);
    s.metallic = .82;
    s.roughness = mix(.46, .3, seen);
    s.clearCoat = paint.w;
    s.clearCoatRoughness = .05;

    // Gaps of 4 mm around the doors and lids, a rubber strip above the sill, and everything that is not paint.
    float dark = max(seam(i.uv.x, .005), seam(i.uv.y, .005));
    float glass = max(cover(i.color.x), cover(i.color.y));
    float trim = max(seam(i.color.x + .007, .012), seam(i.color.y + .007, .01)) * (1. - glass);
    float hole = max(cover(i.color.z - .012), cover(i.color.w - .0));
    float bare = max(max(dark, glass), max(trim, hole));
    s.clearCoat *= 1. - bare;
    if (bare > 0.) s.normal = normalize(mix(s.normal, n, bare));
    s.baseColor = mix(s.baseColor, vec3(.004, .005, .006), glass);
    s.metallic = mix(s.metallic, 0., bare);
    s.roughness = mix(s.roughness, .045, glass);
    s.baseColor = mix(s.baseColor, vec3(.55, .55, .56), trim);
    s.metallic = mix(s.metallic, 1., trim);
    s.roughness = mix(s.roughness, .16, trim);
    s.baseColor = mix(s.baseColor, vec3(.006), max(dark, hole));
    s.roughness = mix(s.roughness, .8, max(dark, hole));
    s.specular = mix(s.specular, .2, max(dark, hole));
    // The fourth part of the vertex color is no opacity here.
    s.alpha = 1.;
}
