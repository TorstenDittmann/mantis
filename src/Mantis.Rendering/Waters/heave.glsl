// Moves the grid of the sea with its waves and ripples. The color passes on where the water rests.
void vertex(inout Vertex v, VertexInput i) {
    vec2 rest = v.position.xz;
#ifdef MATERIAL_RIVER
    v.position.y += rippleAt(rest, i.instance).w;
#else
    // The grid has about 48 quads to the distance from the eye. Every tile must agree, so the size of its own quads does not count.
    float quad = distance(vec3(rest.x, crest.z, rest.y), i.eye) / 48.;
    Sea sea = waves(rest, i.time + crest.w, max(quad, .01));
    v.position = vec3(rest.x, crest.z, rest.y) + sea.offset;
    v.position.y += rippleAt(v.position.xz, i.instance).w;
#ifndef MATERIAL_BOIL
    v.normal = vec3(0., 1., 0.);
#endif
    v.color = vec4(rest, sea.offset.y, 1.);
#ifdef MATERIAL_BOIL
    // The grid of the sea differs from this one, so the foam comes a little toward the eye.
    vec3 toEye = i.eye - v.position;
    v.position += toEye * (.004 + .02 / max(length(toEye), .1));
#endif
#endif
}
