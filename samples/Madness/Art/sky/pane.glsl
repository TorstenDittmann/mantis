// The light behind a window of the dead city, for as long as an old lamp remembers who lived there. The uv is metres from the middle of its sill, the
// colour holds a number of its own in red and how tall it is in green. Blue is half its width, for the light
// that it throws on the stones around it, and 0 for the window itself.
float star(vec2 p, float r) { float a = atan(p.x, p.y), k = 6.2832 / 5.; a = mod(a + k * .5, k) - k * .5; return length(p) * (1. + .55 * abs(a) / (k * .5) * 1.6) - r; }
void unlit(inout Unlit u, SurfaceInput i) {
    float own = i.color.r, two = fract(own * 57.31), away = distance(i.position, cameraPosition()), tall = i.color.g; u.color = vec3(0.); u.alpha = 0.;
    float on = starlit.y * step(own, starlit.w * 1.9) * (1. - smoothstep(starlit.z * .8, starlit.z + 1., away * (.8 + .4 * two))); if (on < .002) return;
    vec2 p = i.uv; float t = i.time, beat = 1. + .10 * sin(t * (1.6 + two) + own * 60.) + .05 * sin(t * 5.3 + own * 90.);
    if (i.color.b > .01) {
        vec2 off = max(abs(p - vec2(0., tall * .5)) - vec2(i.color.b, tall * .5), vec2(0.)); float far = length(off);
        u.color = vec3(.40, 1., .58) * beat * on * .024 * exp(-far * 1.7) * smoothstep(1.7, .9, far) * (.55 + .9 * noise2(i.position.xz * 2.3 + i.position.y * 3.1)); return;
    }
    // The lamp stands deep in the room. Its light lies on the ceiling and the far wall, and dies toward the sill.
    float room = .30 + .9 * exp(-dot(p - vec2(two - .5, tall * .62), p - vec2(two - .5, tall * .62)) * 1.1); room *= .8 + .4 * noise2(p * 3. + own * 40.);
    // Behind some of them somebody stands, looks out and sways.
    if (fract(own * 131.7) < .5 && tall > 1.2) {
        vec2 q = p - vec2((two - .5) * .7 + .05 * sin(t * .8 + own * 30.), 0.); q.x -= .05 * q.y * sin(t * .8 + own * 30. + .5); float s = min(tall, 2.) / 2.;
        float body = length(vec2(q.x / (.30 * s), (q.y - .55 * s) / (.75 * s))) - 1., neck = max(abs(q.x) - .07 * s, abs(q.y - 1.35 * s) - .22 * s), head = star(q - vec2(0., 1.62 * s), .27 * s);
        room *= mix(.10, 1., smoothstep(-.02, .06, min(min(body * .3, neck), head)));
    }
    u.color = vec3(.40, 1., .58) * room * beat * on * .36; u.alpha = on * .9;
}
