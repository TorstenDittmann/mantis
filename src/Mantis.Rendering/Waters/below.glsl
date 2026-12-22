// Fills the part of the screen that is under water, in front of the camera. It shows the opaque world through the
// water. The surface draws itself over this where a ray leaves the water.
void unlit(inout Unlit u, SurfaceInput i) {
    float seconds = i.time + crest.w;
    vec3 ray = normalize(i.position - camera.xyz);
    bool river = i.data.y > .5;
    float level = river ? i.data.x : crest.z;
    // Find the wave over this point of the near plane.
    vec2 rest = i.position.xz;
    Sea sea = waves(rest, seconds, .05);
    for (int k = 0; k < 3; k++) {
        rest = i.position.xz - sea.offset.xz;
        sea = waves(rest, seconds, .05);
    }
    float top = level + (river ? 0. : sea.offset.y) + rippleAt(i.position.xz, i.instance).w;
    float under = top - i.position.y;
    // A thin film clings to the lens at the waterline.
    float pixel = fwidth(under);
    u.alpha = smoothstep(-pixel, pixel, under);
    if (u.alpha <= 0.) return;
    vec2 sway = vec2(sin(i.screen.y * 17. + seconds * 1.7), cos(i.screen.x * 15. + seconds * 1.3)) * .0016;
    vec2 uv = clamp(i.screen + sway, .002, .998);
    float reach = min(sceneDistance(uv), 400.);
    vec3 hit = camera.xyz + ray * reach, absorb = emissionNormal.rgb;
    vec3 left = exp(-(absorb + finish.w) * reach);
    float start = max(level - camera.y, 0.);
    vec3 color = sceneColor(uv) * causticAt(hit, level, seconds, reach) * exp(-absorb * max(level - hit.y, 0.) * .5);
    // Shafts of sunlight between the camera and what it sees.
    float shafts = 0.;
    if (finish.z > 0. && sun.y > .05) {
        float far = min(reach, 14.), jitter = hash21(i.screen * vec2(1931., 1187.));
        for (int k = 0; k < 8; k++) {
            float at = far * (float(k) + jitter) / 8.;
            vec3 q = camera.xyz + ray * at;
            vec2 top2 = q.xz + sun.xz / max(sun.y, .3) * max(level - q.y, 0.);
            shafts += textureLod(grain, top2 * .13 + seconds * vec2(.011, .007), 3.).a * exp(-at * .12);
        }
        shafts *= finish.z / 8. * smoothstep(0., 3., far);
    }
    vec3 body = mediumColor(start, ray, reach);
    u.color = color * left + body * (1. - left) * (1. + 1.7 * shafts);
    // The film of water bends light into a dark line with a bright rim.
    float film = smoothstep(.0, pixel * 2., under) * smoothstep(pixel * 9., pixel * 2., under);
    u.color *= 1. - .55 * film;
}
