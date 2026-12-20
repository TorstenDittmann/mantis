// Pool standing water only on asphalt. The rider has its own baked droplets.
void surface(inout Surface s, SurfaceInput i) {
    vec2 p = i.position.xz;
    vec2 q = p*.4;
    float low = .62*noise2(q)+.26*noise2(q*2.7+3.1)+.12*noise2(q*7.3+1.7);
    float water = (1.-smoothstep(.22,.37,low))*smoothstep(.9,.97,i.normal.y);
    vec2 cell = p*3.1;
    float seed = hash21(floor(cell));
    vec2 d = fract(cell)-.25-.5*vec2(seed,hash21(floor(cell)+5.7));
    float age = fract(i.time*1.1+seed*7.3);
    float ring = length(d)-.45*age;
    vec2 wave = .18*d*sin(ring*42.)*exp(-ring*ring*160.)*(1.-age);
    s.normal = normalize(mix(s.normal,vec3(wave.x,1.,wave.y),water));
    s.baseColor *= vec3(.456,.54,.66)*(.93-.37*water);
    s.roughness = mix(s.roughness*.69,.061,water);
}
