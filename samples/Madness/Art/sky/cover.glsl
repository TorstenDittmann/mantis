// The snow around the eye. Vertex color: how hard it is in R.
//+ snow.lib.glsl
void surface(inout Surface s, SurfaceInput i) { s.metallic = 0.; snow(s, i, 1., i.color.r * .8); if (span.w > .5) snowGlaze(s, i, 1. - smoothstep(.12, .52, i.color.g)); }
