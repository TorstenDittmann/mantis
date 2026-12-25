// Bent light: the picture swims to the sides in bands that climb, and stretches and shrinks between them. When it breaks, each band goes its own way.
// quake: how far it swims in metres, how far it has broken, the height that the city hangs from, how much of it is there.
void vertex(inout Vertex v, VertexInput i) {
    if (quake.x <= 0.) return; float y = v.position.y, t = i.time, band = noise2(vec2(y / 210. - t * .35, 3.)), fine = noise2(vec2(y / 55. + t * .8, 9.)), gone = quake.y * quake.y;
    v.position.x += quake.x * ((band - .5) * 2.2 + (fine - .5) * .8); v.position.y += quake.x * 2.4 * (noise2(vec2(y / 330. + t * .21, v.position.x / 5200.)) - .5);
    v.position.x += gone * 2600. * (noise2(vec2(floor(y / 170.) * 3.7, 5.)) - .5); v.position.y += gone * (500. + 900. * i.instance.x);
}
