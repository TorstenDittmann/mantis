// The cliff. Its mesh already has every form down to three centimeters. The photographs that the forms came from lie on it
// exactly, and their finest slopes are added here. The uv are meters across and up. Vertex colors carry how open a place is
// and the share of the second scan. Faces that the photographs saw only from the side take the grain of another rock.

vec3 bent(vec3 n, vec3 p, vec2 uv, vec2 slope) {
    vec3 a = dFdx(p), b = dFdy(p);
    vec2 c = dFdx(uv), d = dFdy(uv);
    vec3 u = cross(b, n) * c.x + cross(n, a) * d.x, v = cross(b, n) * c.y + cross(n, a) * d.y;
    float size = inversesqrt(max(max(dot(u, u), dot(v, v)), 1e-20));
    return normalize(n - (u * slope.x + v * slope.y) * size);
}

vec4 around(vec3 p, vec3 w) { return texture(grain, p.zy) * w.x + texture(grain, p.xz) * w.y + texture(grain, p.xy) * w.z; }

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position;
    float away = distance(p, cameraPosition()), close = 1. - smoothstep(2.5, 9., away);
    vec2 at = vec2(i.uv.x, -i.uv.y);
    vec2 one = at / 8.14 + vec2(.36, .10), two = at / 5.75 + vec2(.2, .55);
    float share = smoothstep(.2, .8, i.color.g);
    vec3 color = mix(texture(blocks, one).rgb, texture(slabs, two).rgb, share);
    vec3 form = mix(texture(blocksrelief, one).rgb, texture(slabsrelief, two).rgb, share);
    vec2 slope = (form.rg * 2. - 1.) * 3.;

    // How much a photograph is stretched: the area of the surface over that of the picture.
    vec2 c = dFdx(i.uv), d = dFdy(i.uv);
    float stretch = length(cross(dFdx(p), dFdy(p))) / max(abs(c.x * d.y - c.y * d.x), 1e-12);
    float side = smoothstep(1.7, 3.2, stretch);
    vec3 w = i.normal * i.normal;
    w *= w;
    w /= w.x + w.y + w.z;
    vec4 rough = around(p / 1.35, w);
    // The grain goes on where the photograph ends.
    vec4 fine = around(p / .41 + .3, w);
    float broad = noise2(p.xy * .33 + p.z * .2) * .6 + noise2(p.xy * .9 + 7.) * .4;
    vec3 other = rough.rgb * mix(vec3(.80, .84, .90), vec3(1.04, 1., .94), broad) * 1.05;
    color = mix(color, other, side * .85);
    slope *= 1. - side;
    float grit = dot(fine.rgb, vec3(.33)) / .19;
    color *= mix(1., clamp(grit, .45, 1.7), .45 * close);

    // Weather: rust where water leaves the cracks, dark streaks below ledges, and lichen on what faces the light.
    float fleck = noise2(p.xy * 5.3 + p.z * 3.) * .55 + noise2(p.zy * 17. + p.x * 11.) * .45;
    float streak = smoothstep(.55, .8, noise2(vec2(p.x * 2.1 + p.z, p.y * .22)) * .75 + broad * .3);
    color *= mix(vec3(1.), vec3(.50, .52, .56), streak * .75);
    float rust = smoothstep(.58, .78, noise2(vec2(p.x * 1.1 - 5., p.y * .3)) * .7 + fleck * .3);
    color *= mix(vec3(1.), vec3(1.30, 1., .72), rust * .55);
    float lichen = smoothstep(.62, .70, fleck * .6 + broad * .4) * smoothstep(.3, .9, i.color.r);
    color = mix(color, vec3(.33, .34, .22) * (.6 + .8 * rough.a), lichen * .4);

    float open = i.color.r;
    s.normal = bent(i.normal, p, i.uv, slope);
    // The relief of the grain, from how it changes across the screen.
    vec3 px = dFdx(p), py = dFdy(p), rx = cross(py, i.normal), ry = cross(i.normal, px);
    float area = dot(px, rx), high = (fine.a * .0035 + rough.a * .012 * side) * smoothstep(9., 2., away);
    vec3 tilt = sign(area) * (dFdx(high) * rx + dFdy(high) * ry);
    s.normal = normalize(abs(area) * s.normal - clamp(tilt, -abs(area), abs(area)));
    s.roughness = clamp(mix(form.b, .85, side) + .12 - streak * .25, .35, 1.);

    // Blown snow holds on ledges and in cracks that face up.
    float up = s.normal.y * .35 + i.normal.y * .65;
    float hold = up - 1.02 + tone.y * (1. - .35 * broad) + (fleck - .5) * .30 + (rough.a - .5) * .15;
    float snow = smoothstep(0., .07, hold) * smoothstep(.10, .32, open);
    // A thin crust of rime on the windward grain.
    float rime = smoothstep(.55, .85, fine.a * .5 + fleck * .4 + up * .25) * .22 * tone.z;
    color = mix(color, vec3(.72, .77, .85), max(snow, rime));
    s.normal = normalize(mix(s.normal, i.normal, snow * .65));
    s.roughness = mix(s.roughness, .78, snow);
    s.occlusion = mix(open * mix(1., .55 + .45 * rough.a, .5), mix(open, 1., .5), snow);
    // Clefts let in little light from anywhere.
    s.baseColor = color * mix(.45, 1., smoothstep(.1, .6, open));
    s.metallic = 0.;
}
