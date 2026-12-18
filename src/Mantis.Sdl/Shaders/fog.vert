#version 450
#ifdef WEB
precision highp float;
#define VERTEX gl_VertexID
#else
#define VERTEX gl_VertexIndex
#endif

void main() {
    // One oversized triangle covering the viewport. The fragment shader works from gl_FragCoord.
    vec2 p = vec2(VERTEX & 2, (VERTEX << 1) & 2);
    gl_Position = vec4(p * 2. - 1., 0., 1.);
}
