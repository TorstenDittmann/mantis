void unlit(inout Unlit u, SurfaceInput i) {
    u.color = vec3(.52, .69, 1.) * exposure.x;
    u.alpha = (.025 + .24 * i.instance.z) * (1. - abs(i.uv.y * 2. - 1.));
}
