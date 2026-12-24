// Fur stirs a little, clings when it is wet, and stands up along the back of an angry dog (instance.w).
void vertex(inout Vertex v, VertexInput i) {
#ifdef MATERIAL_SHELL
    float tip = clamp(-.5 * log2(max(i.color.a, .0625)), 0., 1.);
#else
    float tip = i.uv.y;
#endif
    float ridge = smoothstep(.45, .95, v.normal.y) + .35 * smoothstep(.1, .5, v.normal.y);
    v.position.y += tip * tip * i.instance.w * .030 * min(ridge, 1.);
    vec2 at = v.position.xz * 31. + v.position.y * 19.;
    v.position += tip * tip * .0011 * (1. - i.instance.y) * vec3(sin(i.time * 2.1 + at.x), .4 * sin(i.time * 1.7 + at.y), sin(i.time * 1.3 + at.x + at.y));
}
