// Adapted from https://vgpu.sh/primitives/stepped-gradient (MIT, see vgpu-LICENSE.txt).
float vgpuSteppedGradient(float value, int levels, float width) {
    float n = float(clamp(levels, 2, 256) - 1);
    // One cut at most. Compare directly to keep subpixel widths at exact midpoints.
    if (width * n <= 1.) {
        float lower = min(floor(clamp(value, 0., 1.) * n), n - 1.);
        float d = value - (lower + .5) / n;
        float coverage = width > 0. ? clamp(.5 + d / width, 0., 1.) : step(0., d);
        return (lower + coverage) / n;
    }

    // The thresholds crossed by a pixel are equally spaced. Their mean gives the
    // average coverage of the jumps, in constant time for any number of levels.
    vec2 ends = floor(clamp(value + vec2(-.5, .5) * width, 0., 1.) * n + .5);
    if (ends.x == ends.y) return ends.x / n;
    float center = (ends.x + ends.y) * .5 / n;
    return mix(ends.x, ends.y, clamp(.5 + (value - center) / width, 0., 1.)) / n;
}

#ifndef VERTEX
float vgpuSteppedGradient(float value, int levels) {
    return vgpuSteppedGradient(value, levels, fwidth(value));
}
#endif
