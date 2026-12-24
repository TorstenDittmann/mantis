// Leaves and bark from scans. Wet leaves shine; the storm shows their pale undersides.
void surface(inout Surface s, SurfaceInput i) {
    float tone = .75 + .5 * hash21(floor(i.data.xy * 91.));
    s.baseColor *= i.instance.rgb * tone;
    s.roughness = mix(s.roughness, .42, soaked.x * .6);
    s.baseColor *= 1.25;
    s.translucency *= .9;
}
