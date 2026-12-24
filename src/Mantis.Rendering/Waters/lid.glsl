// Closes the inside of a hull in the depth buffer and draws nothing, so that the sea around it stays out.
void unlit(inout Unlit u, SurfaceInput i) {
    u.color = vec3(0.);
    u.alpha = 0.;
}
