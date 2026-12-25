// A lamp or a small light. The vertex color is its own color and the instance says how brightly it burns.
void unlit(inout Unlit u, SurfaceInput i) {
    u.color = i.color.rgb * i.instance.rgb;
    u.alpha = 1.;
}
