#version 450
// Leave out the pixels of an impostor's card that its mesh does not cover, for the camera depth and, with MOTION,
// for the motion vectors in motion.frag's layout. impostor.glsl follows this file.
layout(set=1, binding=0, std140) uniform Card {
#ifdef MOTION
    vec4 motionData[18];
#else
    vec4 cameraData[20];
#endif
    vec4 impostorCenter;
    vec4 impostorShape;
    vec4 impostorTile;
    vec4 impostorSway;
};
layout(set=2, binding=0) uniform sampler2D impostorColor;
layout(set=2, binding=1) uniform sampler2D impostorSurface;
#ifdef MOTION
layout(location=4) in vec4 currentClip;
layout(location=5) in vec4 previousClip;
layout(location=0) out vec4 motion;
#endif
float impostorAt(out vec3 color, out vec3 normal, out vec4 material, out vec3 point);

void main() {
    vec3 color, normal, point;
    vec4 material;
    if (impostorAt(color, normal, material, point) < .5) discard;
#ifdef MOTION
    vec2 current = currentClip.xy / currentClip.w, previous = previousClip.xy / max(previousClip.w, 1e-6);
    motion = previousClip.w > 1e-6 ? vec4(current - previous, gl_FragCoord.z, 1.) : vec4(0., 0., gl_FragCoord.z, .5);
#endif
}
