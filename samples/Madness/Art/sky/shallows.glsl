// Light under water: bright threads that wander over whatever lies on the ground, shafts that sway with the waves, and the surface from below, bright above the
// eye and dark towards the sides. sea: height of the surface, seconds, how strong the light is, how much the water hides on a metre. hue: colour of the light, and 1 to
// draw the threads like cut lines. Where the ground lies follows from the picture itself.
// Two nets of cells that drift against each other. Where the borders of both meet the light gathers.
vec2 cellAt(vec2 g, float t) { vec2 h = fract(sin(vec2(dot(g, vec2(127.1, 311.7)), dot(g, vec2(269.5, 183.3)))) * 43758.547); return .5 + .42 * sin(t + 6.2831 * h); }
float net(vec2 p, float t) {
    vec2 g = floor(p), f = fract(p); float a = 8., b = 8.;
    for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { vec2 o = vec2(float(x), float(y)); vec2 r = o + cellAt(g + o, t) - f; float d = dot(r, r); if (d < a) { b = a; a = d; } else b = min(b, d); }
    return sqrt(b) - sqrt(a);
}
float caustic(vec2 p, float t, float carved, float blur) {
    vec2 bend = vec2(noise2(p * .35 + t * .11), noise2(p * .35 + 9. - t * .09)) * 1.6; float a = net(p * .42 + bend, t * .8), b = net(p * .60 - bend + 3.7, t * 1.1 + 2.);
    float soft = exp(-a * mix(9., 2.5, blur)) * .9 + exp(-b * mix(11., 3., blur)) * .6; soft = soft * soft; float cut = smoothstep(.13, .07, a) + .55 * smoothstep(.10, .05, b); return mix(soft, max(cut, soft * .35), carved * (1. - blur));
}
// Swell and small waves from three sides, so that no direction of the noise shows.
float swell(vec2 q, float t) { return noise2(mat2(.80, .60, -.60, .80) * q * .24 + t * vec2(.30, .12)) * 1.5 + noise2(mat2(.31, -.95, .95, .31) * q * .57 - t * vec2(.20, .42)) * .7 + noise2(mat2(.96, .28, -.28, .96) * q * vec2(1.25, 1.7) + t * vec2(-.5, .6)) * .28; }
void unlit(inout Unlit u, SurfaceInput i) {
    vec3 from = cameraPosition(), way = -i.view; float all = sceneDistance(i.screen), top = sea.x, t = sea.y, hides = sea.w; vec3 sun = normalize(vec3(.32, 1., .22)), light = vec3(0.); u.color = vec3(0.); u.alpha = 0.; if (from.y >= top) return;
    float roof = way.y > 1e-3 ? (top - from.y) / way.y : 1e5; bool above = roof < all; float end = min(min(all, roof), 90.), clear = exp(-hides * end);
    if (!above && all < 200.) {
        // What faces up catches the threads. They get softer with the depth.
        vec3 p = from + way * all, n = normalize(cross(dFdx(p), dFdy(p))); if (dot(n, way) > 0.) n = -n; float deep = top - p.y, face = smoothstep(-.1, .8, dot(n, sun)); vec2 q = p.xz + sun.xz / sun.y * deep; float far = smoothstep(18., 70., all);
        light += hue.rgb * caustic(q, t, hue.w, far) * face * exp(-deep * .035) * clear * .9;
    } else if (above) {
        // The surface: waves bend the bright sky into a window, and beyond it one sees only dark water.
        vec2 q = from.xz + way.xz * roof; float e = .25, h = swell(q, t), hx = swell(q + vec2(e, 0.), t), hz = swell(q + vec2(0., e), t);
        vec3 n = normalize(vec3((h - hx) * .42 / e, 1., (h - hz) * .42 / e)); float open = smoothstep(.52, .84, dot(way, n)), spark = pow(max(dot(normalize(way + n * -.25), sun), 0.), 60.); light += hue.rgb * (open * .75 + spark * 5. + .06) * clear; u.alpha = clear;
    }
    // Shafts, where the threads fall through the haze.
    float jump = fract(52.9829189 * fract(dot(gl_FragCoord.xy, vec2(.06711056, .00583715))) + fract(i.time * 7.77)), reach = min(end, 40.), l = reach / 14., sum = 0.;
    for (int k = 0; k < 14; k++) { float s = (float(k) + jump) * l; vec3 p = from + way * s; float deep = max(top - p.y, 0.); vec2 q = p.xz + sun.xz / sun.y * deep; float a = noise2(mat2(.80, .60, -.60, .80) * q * .33 + t * .16), b = noise2(q * .95 - t * .2); sum += smoothstep(.50, .86, a * .66 + b * .34) * exp(-deep * .05 - s * hides) * l; }
    light += hue.rgb * sum * .055 * (.5 + 1.2 * pow(max(dot(way, sun), 0.), 3.)); u.color = light * sea.z;
}
