// The net of the snow around the eye.
//+ cover.lib.glsl
void vertex(inout Vertex v, VertexInput i) {
    vec2 p = v.position.xz; float land, deep; vec4 what; float up = coverUp(p, i.eye, land, deep, what); v.position.y = land + up; const float e = .25;
    v.normal = normalize(vec3(coverLand(p - vec2(e, 0.)) - coverLand(p + vec2(e, 0.)), 2. * e, coverLand(p - vec2(0., e)) - coverLand(p + vec2(0., e)))); v.color = vec4(what.b, what.a, deep, 1.);
}
