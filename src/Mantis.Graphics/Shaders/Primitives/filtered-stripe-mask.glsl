// Adapted from https://vgpu.sh/primitives/filtered-stripe-mask (MIT, see vgpu-LICENSE.txt).
// Phase and full pixel width in cycles. Ink covers [k, k + duty) in each cycle.
float vgpuStripeMask(float phase, float duty, float width) {
    if (width >= .5) return duty;
    float x = fract(phase);
    if (width <= 0. || duty <= 0. || duty >= 1.) return x < duty ? 1. : 0.;

    // Clip the current stripe and its two neighbors in pixel-local coordinates.
    float r = .5 * width;
    float here = max(0., min(r, duty - x) - max(-r, -x));
    float prev = max(0., min(r, (duty - 1.) - x) + r);
    float next = max(0., min(r, (1. - x) + duty) - (1. - x));
    float coverage = clamp((here + prev + next) / width, 0., 1.);
    return mix(coverage, duty, smoothstep(.25, .5, width));
}

#ifndef VERTEX
float vgpuStripeMask(float phase, float duty) {
    return vgpuStripeMask(phase, duty, fwidth(phase));
}
#endif
