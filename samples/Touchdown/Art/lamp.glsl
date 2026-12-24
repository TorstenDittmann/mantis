// Lenses that shine: head lamps, signals, bulbs. instance: colour, a: brightness, negative on the town's power.
void surface(inout Surface s, SurfaceInput i) {
    s.baseColor = i.instance.rgb * .25 + .02;
    s.emissive = i.instance.rgb * (i.instance.a < 0. ? -i.instance.a * soaked.w : i.instance.a);
    s.roughness = .15;
}
