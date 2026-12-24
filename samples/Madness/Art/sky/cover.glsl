// The snow around the eye. Vertex color: how hard it is in R.
//+ snow.lib.glsl
void surface(inout Surface s, SurfaceInput i) { s.metallic = 0.; snow(s, i, 1., i.color.r * .8); }
