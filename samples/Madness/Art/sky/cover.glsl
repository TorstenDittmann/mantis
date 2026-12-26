// The snow around the eye, painted exactly like that of ground.glsl. Vertex color: how hard it is in R, and in G one less how far a storm has swept it. B: whether a track is near.
//+ snow.lib.glsl
void surface(inout Surface s, SurfaceInput i) { s.metallic = 0.; snowTrodden = i.color.b; snow(s, i, 1., i.color.r * .8); snowGlaze(s, i, min(1., (1. - i.color.g) * 1.7)); }
