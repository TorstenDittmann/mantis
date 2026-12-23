// Hair trails behind the body. sway.xyz is how far a tip hangs back, and sway.w strengthens the breeze.
void vertex(inout Vertex v, VertexInput i) {
    // Strands store their place from root to tip in V. Fur stores 4^-level in the alpha of its color.
    float tip = i.color.a < 1. ? -.5 * log2(i.color.a) * .35 : i.uv.y * i.uv.y * step(.5, i.instance.a);
    vec2 at = i.local.xz * 34. + i.local.y * 21.;
    vec3 breeze = vec3(sin(i.time * 2.1 + at.x), .4 * sin(i.time * 1.7 + at.y), sin(i.time * 1.3 + at.x + at.y));
    v.position += tip * (sway.xyz + .0022 * sway.w * breeze);
}
