// The net of the snow around the eye. Its normals are those of the land, which knows one for each of its points, and of the drifts on it.
//+ cover.lib.glsl
void vertex(inout Vertex v, VertexInput i) {
    vec2 p = v.position.xz; float land, deep; vec4 what; float up = coverUp(p, i.eye, land, deep, what); v.position.y = land + up; float e = plot.w; const float d = .35;
    vec2 lean = vec2(coverLand(p - vec2(e, 0.)) - coverLand(p + vec2(e, 0.)), coverLand(p - vec2(0., e)) - coverLand(p + vec2(0., e))) / (2. * e) + vec2(coverDrift(p - vec2(d, 0.)) - coverDrift(p + vec2(d, 0.)), coverDrift(p - vec2(0., d)) - coverDrift(p + vec2(0., d))) / (2. * d);
    v.normal = normalize(vec3(lean.x, 1., lean.y)); v.color = vec4(what.rgb, 1.);
}
