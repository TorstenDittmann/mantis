// The air between the camera and the world: the condensation funnel, the debris cloud at its foot, rain and haze.
// One box around the camera draws it. Each ray walks through the funnel's cylinder up to the nearest solid surface.
const float PI2 = 6.2831853;

vec2 axisAt(float y) {
    // The funnel leans with height and sways, like the vortex of the simulation (Storm.Axis).
    float k = y / storm.w;
    return vortex.xy + vortex.zw * k * k + storm.w * .027 * k * vec2(sin(windclock.x * .31 + y * .009), cos(windclock.x * .27 + y * .011));
}

float funnelRadius(float y) {
    float k = clamp(y / storm.w, 0., 1.4);
    return storm.x * (.44 + .34 * k + .52 * k * k) + storm.y * 1.05 * pow(k, 6.);
}

// Gas carried around the axis. Two copies start half a period apart and fade over each other, so the shear
// winds the noise into bands without ever tearing it.
vec4 carried(vec2 q, float y, float size, float seconds, float spin, float shift) {
    float r = length(q), a = -spin * seconds + y * .0035;
    float s = sin(a), c = cos(a);
    vec3 p = vec3(mat2(c, s, -s, c) * q, y - seconds * 16.).xzy;
    return textureLod(gas, p / size + shift, 0.);
}

vec4 gasAt(vec2 q, float y, float size) {
    float r = length(q);
    // Solid turning inside the core, slower outside: the same profile as the wind.
    float spin = storm.z * 2. * storm.x / (r * r + storm.x * storm.x);
    float period = 5. * storm.x / storm.z, t = windclock.x / period;
    float a = fract(t), b = fract(t + .5);
    float wa = 1. - abs(2. * a - 1.);
    return mix(carried(q, y, size, (b - .5) * period, spin, .37), carried(q, y, size, (a - .5) * period, spin, 0.), wa);
}

// x: cloud droplets, y: dust. The rough form without detail is enough for the light.
vec2 massAt(vec3 p, bool fine, bool near) {
    vec2 q = p.xz - axisAt(p.y);
    float r = length(q), y = max(p.y, 0.);
    float f = funnelRadius(y), foot = storm.x;
    vec4 n = gasAt(q, y, clamp(storm.x * 3.6, 74., 310.));
    float body = n.r;
    float grain = .5;
    if (fine) {
        vec4 m = gasAt(q, y, clamp(storm.x * 1.15, 24., 92.));
        grain = m.g * .56 + m.b * .44;
        if (near) { vec4 w = gasAt(q, y, clamp(storm.x * .36, 7.5, 30.)); grain += (w.g - .5) * .42 + (w.r - .5) * .2; }
    }
    // Bands that climb around the wall, wound up by the shear.
    float angle = atan(q.y, q.x);
    float band = sin(angle * 2. + y * 1.6 / storm.x - windclock.x * storm.z / storm.x * 1.1 + (body - .5) * 7.);
    float edge = r / f + (body - .5) * .62 + (grain - .5) * .30 + band * .055;
    float cloud = smoothstep(1.10, .72, edge) * smoothstep(.0, .16, y / storm.w + .06);
    // High up the wall cloud frays into the base above it instead of ending in a rim.
    float lift = y / storm.w, rimward = r / (storm.x * 1.3 + storm.y * 1.05);
    cloud *= mix(1., smoothstep(1.02, .34, rimward + (body - .5) * .75 + (grain - .5) * .4), smoothstep(.62, 1., lift));
    // Scud torn off the wall cloud.
    float scud = smoothstep(.62, .86, body + .28 * (grain - .5)) * smoothstep(1.9, 1.1, r / f) * smoothstep(.35, .9, y / storm.w) * .35;
    // The foot: dust drawn in along the ground, thrown up in a ring and falling back outside.
    float ring = r / foot, h = dust.x * (.55 + 1.1 * body) * (1. + .9 * exp(-pow(ring - 1.25, 2.) * 2.2));
    float rim = smoothstep(2.6, .9, ring + (body - .5) * 1.9 + (grain - .5) * .5);
    float puff = smoothstep(.34, .84, body * .60 + grain * .55 + .20 * rim - .10);
    float dirt = rim * exp(-pow(y / h, 1.6)) * puff * 1.25;
    // Dirt climbs inside the wall too.
    dirt += .30 * smoothstep(1.15, .8, edge) * exp(-y / (dust.x * 1.8));
    return vec2((cloud + scud) * 7. / storm.x, dirt * dust.y * 2.4 / storm.x);
}

void unlit(inout Unlit u, SurfaceInput i) {
    vec3 eye = cameraPosition(), d = normalize(i.position - eye);
    float far = min(sceneDistance(i.screen), 9000.);
    bool open = far > 8999.;
    vec3 sun = normalize(sunward.xyz);
    float toSun = dot(d, sun);
    float phase = .55 + .9 * pow(max(.5 + .5 * toSun, 0.), 6.);
    vec3 light = vec3(0.);
    float through = 1.;

    // The part of the ray that may meet the storm.
    float reach = max(storm.x * 4.1, funnelRadius(storm.w) * 1.4);
    vec2 o = eye.xz - vortex.xy - vortex.zw * .35, v = d.xz;
    float A = dot(v, v), B = dot(o, v), C = dot(o, o) - reach * reach, D = B * B - A * C;
    if (D > 0. && A > 1e-7) {
        float root = sqrt(D), t0 = max((-B - root) / A, 0.), t1 = min((-B + root) / A, far);
        float top = storm.w * 1.25;
        if (d.y > 1e-4) t1 = min(t1, (top - eye.y) / d.y);
        float jitter = fract(52.9829189 * fract(dot(gl_FragCoord.xy, vec2(.06711056, .00583715))) + windclock.y * .618034);
        float t = t0, stepAt = max((t1 - t0) / 72., .7);
        t += stepAt * jitter;
        for (int k = 0; k < 84; k++) {
            if (t >= t1 || through < .012) break;
            vec3 p = eye + d * t;
            vec2 q = p.xz - axisAt(p.y);
            float r = length(q);
            // Skip the clear air outside both forms.
            float gap = min(r - funnelRadius(p.y) * 1.95, max(r - storm.x * 4.1, p.y - dust.x * 4.));
            if (gap > stepAt) { t += max(gap * .8, stepAt); continue; }
            vec2 mass = massAt(p, true, t < 420.);
            float sigma = mass.x + mass.y;
            if (sigma > 1e-5) {
                float shade = 0.;
                vec2 s1 = massAt(p + sun * storm.x * .16, true, false), s2 = massAt(p + sun * storm.x * .5, false, false);
                shade = (s1.x + s1.y) * storm.x * .26 + (s2.x + s2.y) * storm.x * .55;
                float lit = exp(-shade * .8) * .85 + .15 * exp(-shade * .15);
                float heightlight = clamp(p.y / storm.w, 0., 1.);
                // Cloud base above is dark, the horizon is bright: ambient light comes from the sides.
                vec3 ambient = hazecolor.rgb * mix(.50, .15, heightlight);
                float inner = exp(-max(1. - r / (funnelRadius(p.y) * 1.05), 0.) * 1.6);
                vec3 white = vec3(.40, .46, .50), brown = dustcolor.rgb;
                vec3 albedo = mix(white, brown, mass.y / sigma);
                vec3 glow = suncolor.rgb * lit * phase + ambient * (.35 + .65 * inner);
                vec3 strikes = vec3(.6, .74, 1.) * bolt.w * exp(-distance(p, vec3(bolt.x, p.y, bolt.y)) / 420.);
                float absorb = exp(-sigma * stepAt);
                light += through * (1. - absorb) * albedo * (glow + strikes) * mix(.72, 1.18, smoothstep(.0, .06, sigma));
                through *= absorb;
            }
            // Longer steps deep inside, where nothing shows any more.
            t += stepAt * (sigma > 1e-5 ? 1. : 1.35);
        }
    }

    // Rain and haze fill all of the ray: part of them hangs before the storm, the rest behind it.
    float range = open ? 5200. : far, near = D > 0. ? clamp((-B - sqrt(max(D, 0.))) / max(A, 1e-6) + storm.x * 2.4, 0., range) : range;
    float clearing = open ? exp(-max(d.y, 0.) * 9.) : 1.;
    float before = exp(-near * hazecolor.w), whole = mix(1., exp(-range * hazecolor.w), clearing);
    before = max(before, whole);
    vec3 mist = hazecolor.rgb * (.72 + .5 * pow(.5 + .5 * toSun, 3.));
    light = light * before + mist * ((1. - before) + through * (before - whole));
    through *= whole;
    u.color = light * sunward.w;
    u.alpha = 1. - through;
}
