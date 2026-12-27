// Ink around somebody who was hit. The body is drawn once more behind itself, see rim.vert.glsl, so only its rim is seen.
void unlit(inout Unlit u, SurfaceInput i) { u.color = vec3(.0007, .0006, .0012); u.alpha = 1.; }
