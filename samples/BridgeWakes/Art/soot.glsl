// A rotating puff carries its own turbulent density as it leaves the joint.
// Instance data gives the age, noise phase, heat and opacity of each puff.
void surface(inout Surface s, SurfaceInput i) {
    vec2 q = i.uv - .5;
    float a = i.instance.x;
    float seed = i.instance.y;
    vec2 p = 3.5*q + vec2(seed, .74*a);
    float curl = noise2(p + vec2(.32*a, .17*seed));
    vec2 warp = vec2(curl, noise2(2.1*p.yx + vec2(-a, .2*seed)));
    float eddy = noise2(2.35*p + 1.88*warp);
    float billow = .39*curl + .32*eddy + .19*noise2(4.61*p - vec2(eddy,a)) +
        .10*noise2(10.9*p + 2.*warp);
    float edge = 1. - smoothstep(.29,.5,length(q));
    float density = smoothstep(.16,.56,billow + .271 - 1.13*length(q));
    float light = smoothstep(.35,.84,billow - .38*q.y);
    float ember = i.instance.z*exp(-4.8*a)*smoothstep(.48,.81,billow);
    s.baseColor = mix(vec3(.011,.008,.009),vec3(.112,.143,.19),light);
    s.roughness = 1.;
    s.emissive = vec3(.127,.175,.239)*light + vec3(.014,.017,.021) + vec3(1.97,.31,.047)*ember;
    s.alpha = density * edge * i.instance.w;
}
