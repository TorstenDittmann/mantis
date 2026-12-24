// Hair bends with the wind that the instance carries, more towards its tip, and never settles. Blue says how soft it is.
void vertex(inout Vertex v, VertexInput i) {
    vec3 wind = i.instance.xyz; float force = length(wind), tip = i.uv.y * i.uv.y * i.color.b; if (force < .05 || tip < .001) return;
    vec2 at = i.local.xz * 37. + i.local.y * 23.;
    vec3 loose = vec3(sin(i.time * 7.3 + at.x), .6 * sin(i.time * 6.1 + at.y), sin(i.time * 8.7 + at.x - at.y));
    float reach = min(force * .0021, .034);
    v.position += tip * (wind / force * reach * (.75 + .45 * sin(i.time * 4.3 + at.x * .35 + at.y * .2)) + loose * reach * .28);
}
