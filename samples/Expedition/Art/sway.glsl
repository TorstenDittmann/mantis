// Loose locks hang back behind the head and move in the wind. breeze.xyz is where their ends go, in the world. The rest of the
// hair is tied, and its green is zero.
void vertex(inout Vertex v, VertexInput i) {
    float tip = i.uv.y * i.uv.y * i.color.g * step(.5, i.instance.a);
    vec2 at = i.local.xz * 31. + i.local.y * 17.;
    vec3 loose = vec3(sin(i.time * 5.3 + at.x), .5 * sin(i.time * 4.1 + at.y), sin(i.time * 3.7 + at.x - at.y));
    v.position += tip * (breeze.xyz * (.75 + .5 * sin(at.x * 3. + at.y)) + breeze.w * loose);
}
