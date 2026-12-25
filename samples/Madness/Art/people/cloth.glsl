// Everything the men wear, in one draw. The alpha of a vertex names the fabric in eighths: canvas, twill, wool, leather, hide, fur, metal, glass.
// Red is how open a place is to the sky, green where snow clings, and blue where edges wear. A sheet holds the light and dark of each weave
// around a middle grey, and the tints give the colours. The instance carries the wind in xyz and the frost in w,
// and one more for the dead.

vec3 bent(vec3 n, vec3 p, vec2 uv, vec2 slope) {
    vec3 a = dFdx(p), b = dFdy(p);
    vec2 c = dFdx(uv), d = dFdy(uv);
    vec3 u = cross(b, n) * c.x + cross(n, a) * d.x, v = cross(b, n) * c.y + cross(n, a) * d.y;
    float size = inversesqrt(max(max(dot(u, u), dot(v, v)), 1e-20));
    return normalize(n + (u * slope.x - v * slope.y) * size);
}

void surface(inout Surface s, SurfaceInput i) {
    int kind = int(clamp(i.color.a * 8., 0., 7.));
    // Repeats a metre, relief, roughness, loose fibre
    vec4 make = kind == 0 ? vec4(14.3, .8, .86, .25) : kind == 1 ? vec4(4.5, .9, .92, .6) : kind == 2 ? vec4(5., 1., .95, 1.1) : kind == 3 ? vec4(5.5, .9, .66, 0.)
        : kind == 4 ? vec4(3., .8, .78, .35) : kind == 5 ? vec4(6., 1.2, .92, 1.3) : kind == 6 ? vec4(6.2, .4, .38, 0.) : vec4(1., 0., .06, 0.);
    vec2 p = i.uv * make.x, cell = vec2(float(kind - kind / 4 * 4), float(kind / 4)), dx = dFdx(p) * vec2(.125, .25), dy = dFdy(p) * vec2(.125, .25);
    vec2 at = (cell + .25 + fract(p) * .5) * vec2(.25, .5);
    vec3 thread = textureGrad(weaves, at, dx, dy).rgb / .32, form = textureGrad(reliefs, at, dx, dy).rgb;

    float broad = noise2(i.uv * 7.) * .5 + noise2(i.uv * 19. + 3.) * .3 + noise2(i.uv * 53.) * .2, fine = noise2(i.uv * 170.) * .6 + noise2(i.uv * 410.) * .4;
    vec3 color = kind == 0 ? coat.rgb : kind == 1 ? legs.rgb : kind == 2 ? wool.rgb : kind == 3 ? vec3(.056, .023, .013) : kind == 4 ? vec3(.235, .165, .105) * (1. - legs.w) : kind == 5 ? pelt.rgb : kind == 6 ? vec3(.33, .27, .18) : vec3(.012, .016, .018);
    color *= mix(.70, 1.22, broad) * mix(vec3(1.), thread, kind < 6 ? .85 : .3) * mix(.62, 1.08, form.b);
    float worn = smoothstep(.18, .55, i.color.b + (fine - .5) * .3);
    color = mix(color, color * 1.4 + vec3(.018, .012, .008), worn * (kind == 5 ? 0. : .65));
    // Months of blubber smoke, paraffin and seal fat: dark where hands and knees go.
    float soiled = smoothstep(.40, .85, i.color.g * .55 + (broad - .5) * 1.1 + (fine - .5) * .3 + .25);
    color = mix(color, color * vec3(.50, .44, .38), soiled * coat.w * (kind < 3 || kind == 4 ? 1. : .3));
    float open = i.color.r;
    color *= mix(.42, 1., open);

    float rough = clamp(make.z + (fine - .5) * .14 - worn * .08 + (form.b - .5) * .1, .05, 1.);
    // Snow sits on shoulders, brows of folds, boots and knees, and rime grows on fur and wool.
    float grain = noise2(i.position.xz * 90. + i.position.y * 60.) * .5 + noise2(i.uv * 300.) * .5;
    // On a sleeve that hangs there is only a little in the folds.
    float up = smoothstep(.40, .92, i.normal.y);
    float lies = up * .95 + i.color.g * mix(.16, .50, up) + (1. - form.b) * .18 + (kind == 2 || kind == 5 ? .30 : 0.) + (broad - .5) * .9 + (grain - .5) * .7;
    float frost = min(i.instance.w, 1.), white = kind == 7 ? 0. : smoothstep(1.25 - 1.15 * frost, 1.75 - 1.15 * frost, lies + .35) * step(.001, frost) * mix(.4, 1., open);
    color = mix(color, vec3(.78, .82, .87) * mix(.8, 1.05, grain), white * .92);
    rough = mix(rough, .88, white);

    float facing = clamp(dot(i.normal, i.view), 0., 1.);
    color *= 1. + make.w * pow(1. - facing, 3.) * (1. - white);
    s.baseColor = color;
    s.roughness = rough;
    s.metallic = kind == 6 ? 1. - white : 0.;
    s.specular = kind == 5 || kind == 2 ? .35 : kind == 7 ? 1. : kind == 6 ? .8 : .4;
    s.occlusion = mix(.25, 1., open) * mix(.7, 1., form.b);
    s.alpha = 1.;
    s.normal = bent(i.normal, i.position, i.uv, (form.rg * 2. - 1.) * make.y * (1. - .7 * white));
}
