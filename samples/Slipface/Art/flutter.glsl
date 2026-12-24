// The scarves stream away along +Z. Waves run down them and grow towards the free end.
void vertex(inout Vertex v, VertexInput i) {
    float t = i.color.r, len = i.color.b * 1.25, k = i.color.g * 31. + i.origin.x;
    float gust = .7 + .3 * noise2(vec2(i.time * .7 + i.origin.z, k));
    float a = t * 7. - i.time * 9.5 * gust + k, b = t * 11. - i.time * 14. + k * 2.;
    float swing = t * (.10 * sin(a) + .05 * sin(b)), lift = t * (.05 * cos(a * .8) + .03 * sin(b * 1.3)) + t * t * len * (.28 * gust - .10);
    v.position += vec3(swing + t * len * .16 * sin(i.time * .9 + k), lift, 0.);
    v.normal = normalize(vec3(1., 0., -.7 * cos(a) - .4 * cos(b)));
}
