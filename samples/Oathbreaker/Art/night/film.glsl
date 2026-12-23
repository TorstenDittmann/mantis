// The last touch on the picture: a cold vignette, fine grain that lives in the middle tones, and what the knight's body does
// to the eye: red at the edges when hurt, color draining away near death, and a fade that opens and closes scenes.
void screen(inout vec3 color, ScreenInput i) {
    vec2 q = (i.uv - .5) * vec2(min(i.size.x / i.size.y / 1.7778, 1.25), 1.);
    float r2 = dot(q, q);
    // Lens fringe, only far out and only on a blow.
    if (hurt.z > .001) {
        vec2 shift = (i.uv - .5) * r2 * hurt.z * .035;
        color.r = mix(color.r, screenColor(i.uv + shift).r, 1.); color.b = mix(color.b, screenColor(i.uv - shift).b, 1.);
    }
    float edge = smoothstep(.10, .62, r2);
    color *= 1. - look.y * edge;
    float luma = dot(color, vec3(.2126, .7152, .0722));
    color = mix(color, vec3(luma) * vec3(.93, .97, 1.05), hurt.y * .65);
    // Blood creeps in from the rim, uneven like breath on glass.
    float vein = noise2(i.uv * vec2(9., 6.)) * .6 + noise2(i.uv * vec2(31., 19.) + 4.) * .4;
    float wash = smoothstep(.34, 1.05, r2 * 1.7 + (vein - .5) * .35) * hurt.x;
    color = mix(color, vec3(.20, .004, .004) + color * vec3(.45, .05, .05), clamp(wash, 0., .9));
    float grain = hash21(i.pixel + fract(i.time * 7.13) * 91.7) + hash21(i.pixel * 1.3 + fract(i.time * 5.31) * 57.1) - 1.;
    color += grain * look.x * (1. - abs(2. * luma - .8) * .6);
    color = mix(color, fade.rgb, fade.a);
}
