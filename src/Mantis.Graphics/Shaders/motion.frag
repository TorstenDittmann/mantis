#version 450
// Write the motion of this pixel in normalized device coordinates since the previous frame,
// the window depth of the surface, and one to mark covered pixels. Uncovered pixels keep zero.
// Masked cutouts discard the same pixels as the color pass, so a leaf's holes keep the motion
// of what lies behind them.
#ifdef WEB
precision highp float;
precision highp int;
precision highp sampler2D;
#define VARY(n)
#define SAMPLER(n)
#else
#define VARY(n) layout(location=n)
#define SAMPLER(n) layout(set=2, binding=n)
#endif
#ifdef MAPPED
SAMPLER(0) uniform sampler2D baseMap;
VARY(0) in vec4 albedo;
VARY(1) in vec4 coord;
VARY(2) flat in vec4 baseFactor;
VARY(3) flat in vec4 mapRegion;
#endif
VARY(4) in vec4 currentClip;
VARY(5) in vec4 previousClip;
layout(location=0) out vec4 motion;

void main() {
#ifdef MAPPED
    // Match mappedBase in lit.frag: base map presence, UV channel, culling and the mask cutoff.
    int flags = int(mapRegion.w), mode = flags & 3;
    bool back = gl_FrontFacing == ((flags & 8) != 0);
    if ((flags & 4) == 0 && back) discard;
    if (mode == 1) {
        float alpha = baseFactor.a * albedo.a;
        if ((int(mapRegion.x) & 1) != 0)
            alpha *= texture(baseMap, (int(mapRegion.y) & 1) != 0 ? coord.zw : coord.xy).a;
        if (alpha < mapRegion.z) discard;
    }
#endif
    vec2 current = currentClip.xy / currentClip.w;
    vec2 previous = previousClip.xy / max(previousClip.w, 1e-6);
    // A point that was behind the previous camera has no history. Half marks it for rejection.
    motion = previousClip.w > 1e-6 ? vec4(current - previous, gl_FragCoord.z, 1.) : vec4(0., 0., gl_FragCoord.z, .5);
}
