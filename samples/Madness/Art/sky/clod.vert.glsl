// A lump of snow that lies on the net, half sunk. The instance says where on X and Z, and how large.
//+ cover.lib.glsl
void vertex(inout Vertex v, VertexInput i) { float land, deep; vec4 what; float up = coverUp(i.origin.xz, i.eye, land, deep, what), large = length(i.transform[1].xyz) * smoothstep(.1, .4, what.a); v.position = i.origin + (v.position - i.origin) * smoothstep(.1, .4, what.a); v.position.y += land + up + large * .30; }
