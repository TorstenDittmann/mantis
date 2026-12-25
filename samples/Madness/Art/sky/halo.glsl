// What a storm leaves of a lamp far away: a dim spot in the snow that flies between. instance: its colour, and how strong it still is against the grey around it.
void unlit(inout Unlit u, SurfaceInput i) {
    float r = length(i.uv), core = exp(-r * r * 60.), veil = exp(-r * 5.) * smoothstep(1., .5, r);
    float torn = .72 + .56 * noise2(i.uv * 2.6 - breeze.xy * i.time * 2.3), grey = dot(skylight.rgb, vec3(.33));
    u.color = i.instance.rgb * (core * 2.2 + veil * torn) * i.instance.a * (grey + .002); u.alpha = 0.;
}
