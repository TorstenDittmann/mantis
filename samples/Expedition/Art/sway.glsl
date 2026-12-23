// The ends of the hair hang back behind the head and move in the wind. wind.xyz is where the ends go, in the world.
void vertex(inout Vertex v, VertexInput i) {
    float tip = i.uv.y * i.uv.y * step(.5, i.instance.a);
    vec2 at = i.local.xz * 31. + i.local.y * 17.;
    vec3 loose = vec3(sin(i.time * 5.3 + at.x), .5 * sin(i.time * 4.1 + at.y), sin(i.time * 3.7 + at.x - at.y));
    v.position += tip * (breeze.xyz * (.75 + .5 * sin(at.x * 3. + at.y)) + breeze.w * loose);
}
