// The hand that paints the picture. "how": x brush in pixels of a picture 1080 high, y how much of it, z ink, w paper.
// "tone": x steps of light, y colour, z how blue the shade is, w how warm the light is. "open": x how far the dark is opened, y contrast of the middle.
float lumaOf(vec3 c) { return dot(c, vec3(.299, .587, .114)); }
vec3 around(vec2 uv, vec2 e) { return (screenColor(uv + vec2(e.x, 0.)) + screenColor(uv - vec2(e.x, 0.)) + screenColor(uv + vec2(0., e.y)) + screenColor(uv - vec2(0., e.y)) + .7 * (screenColor(uv + e * .7) + screenColor(uv - e * .7) + screenColor(uv + vec2(e.x, -e.y) * .7) + screenColor(uv - vec2(e.x, -e.y) * .7))) / 6.8; }
void screen(inout vec3 color, ScreenInput i) {
    vec2 px = 1. / i.size; float scale = i.size.y / 1080.;
    if (how.x > 0.) {
        // Four corners round the point: the calmest one gives the colour, so shapes become flat and keep their edges.
        vec3 sum = vec3(0.); float all = 0.; vec2 st = px * scale * how.x / 2.;
        // The corners share a cross in the middle, so 25 points are enough for all four.
        vec3 near[25]; for (int k = 0; k < 25; k++) near[k] = screenColor(i.uv + vec2(float(k % 5 - 2), float(k / 5 - 2)) * st);
        for (int q = 0; q < 4; q++) {
            int side = (q & 1) == 0 ? 1 : -1, down = (q & 2) == 0 ? 5 : -5; vec3 m = vec3(0.), v = vec3(0.);
            for (int y = 0; y < 3; y++) for (int x = 0; x < 3; x++) { vec3 c = near[12 + x * side + y * down]; m += c; v += c * c; }
            m /= 9.; v = abs(v / 9. - m * m); float s2 = v.x + v.y + v.z, w = 1. / (2e-5 + s2 * s2 * 60.); sum += m * w; all += w;
        }
        color = mix(color, sum / all, how.y);
    }
    // The dark is opened, and what is already bright keeps its colour instead of turning white.
    color = pow(max(color, vec3(0.)), vec3(mix(open.x, 1.35, smoothstep(.45, .95, lumaOf(color))))); color = mix(color, color * color * (3. - 2. * color), open.y);
    float l = lumaOf(color);
    if (tone.x > 0.) {
        // Light comes in a few steps with a soft border.
        float g = pow(max(l, 1e-4), .75) * tone.x, f = floor(g), to = pow((f + smoothstep(.2, .8, g - f)) / tone.x, 1. / .75);
        color *= mix(1., to / max(l, 1e-3), smoothstep(.02, .12, l)); l = lumaOf(color);
    }
    color = mix(vec3(l), color, tone.y);
    color += (1. - smoothstep(0., .5, l)) * shade.rgb * tone.z; color *= mix(vec3(1.), light.rgb, smoothstep(.3, .9, l) * tone.w);
    if (how.z > 0.) {
        vec2 e = px * scale * 1.1; vec3 gx = screenColor(i.uv + vec2(e.x, 0.)) - screenColor(i.uv - vec2(e.x, 0.)), gy = screenColor(i.uv + vec2(0., e.y)) - screenColor(i.uv - vec2(0., e.y));
        float edge = sqrt(dot(gx, gx) + dot(gy, gy)); vec3 here = screenColor(i.uv), wide = around(i.uv, px * scale * 3.);
        // The line stands on the darker side of a border.
        float dark = lumaOf(wide) - lumaOf(here); float line = smoothstep(.10, .34, edge / (.35 + lumaOf(wide))) * smoothstep(-.015, .03, dark) + smoothstep(.10, .25, dark / (lumaOf(wide) + .08)); 
        // Leaves and grass are too small for lines: where borders stand close together everywhere, there is no ink.
        float busy = 0.; vec2 f = px * scale * 5.; for (int k = 0; k < 5; k++) { float t = float(k) * 1.256637 + .3; vec2 o = vec2(cos(t), sin(t)) * f; busy += smoothstep(.10, .30, abs(lumaOf(screenColor(i.uv + o)) - lumaOf(screenColor(i.uv + o * 1.6))) / (.35 + lumaOf(wide))); }
        color = mix(color, ink.rgb, min(1., line) * how.z * (1. - smoothstep(.75, 2.2, busy)));
    }
    if (how.w > 0.) { float g = noise2(i.pixel / scale * vec2(.9, .35)) * .5 + noise2(i.pixel / scale * vec2(.12, .16)) * .5; color *= 1. - how.w * (g - .4); color *= mix(vec3(1.), vec3(1., .965, .87), min(1., how.w * 6.)); }
}
