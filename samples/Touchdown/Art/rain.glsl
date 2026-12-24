void unlit(inout Unlit u, SurfaceInput i) {
    float away = distance(i.position, cameraPosition());
    u.color = hazecolor.rgb * 1.5 * sunward.w;
    u.alpha = .20 * soaked.z * (1. - abs(i.uv.x * 2. - 1.)) * smoothstep(.6, 2.5, away) * smoothstep(16., 9., away);
}
