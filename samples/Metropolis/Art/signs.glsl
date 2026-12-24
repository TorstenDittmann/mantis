// Signs, posters and screens from one sheet. color.r is an eighth of the power, color.g the kind and color.b a seed.
void surface(inout Surface s, SurfaceInput i) {
    float power = i.color.r * 8., kind = floor(i.color.g * 4.), seed = i.color.b;
    vec3 ink = texture(sheet, i.uv).rgb;
    s.baseColor = ink * .55;
    s.metallic = 0.;
    s.roughness = .42;
    if (kind == 2.) {
        s.roughness = .7;
        s.emissive = ink * power * .4 * dusk.w * (.4 + .6 * dusk.x);
        return;
    }
    float top = max(ink.r, max(ink.g, ink.b));
    // Bright tubes on dark boards shine more than paper with a lamp behind it.
    float tube = smoothstep(.25, .9, top) * (1. - smoothstep(.0, .5, textureLod(sheet, i.uv, 6.).g));
    vec3 light = ink * power * (1. + 2.2 * tube);
    if (kind == 1.) {
        // A wall of diodes: a slow sweep of light, and dots when one stands close.
        float dist = distance(i.position, cameraPosition()), sweep = fract(i.uv.x * 4. + i.uv.y * 2. - i.time * .13 + seed);
        vec2 dot2 = fract(i.uv * vec2(4096., 4096.) * .55) - .5;
        float grain = mix(smoothstep(.62, .1, length(dot2)) * 1.6, 1., smoothstep(6., 22., dist));
        light *= grain * (.92 + .5 * smoothstep(.93, 1., sweep) + .06 * sin(i.time * 2.3 + seed * 9.));
        s.baseColor = vec3(.02);
    } else {
        // One in fifteen has a tube that is about to die.
        float weak = step(.935, seed), flick = step(.35, fract(sin(floor(i.time * 13.) * 12.99 + seed * 78.) * 4375.5));
        light *= mix(1., .3 + .7 * flick, weak);
    }
    s.emissive = light * dusk.w * (.62 + .38 * dusk.x);
}
