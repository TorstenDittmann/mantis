// Drops of water in flight: they show the bright sky.
void unlit(inout Unlit u, SurfaceInput i) {
    u.color = (hazecolor.rgb * 2.1 + suncolor.rgb * .5) * sunward.w;
    u.alpha = .75 * i.instance.a * (1. - abs(i.uv.x * 2. - 1.));
}
