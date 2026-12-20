// The roar propagates across the adjacent blocks once. Navigation lamps,
// bridge edge markers and the trains run on independent circuits.
void surface(inout Surface s, SurfaceInput i) {
    vec3 p=i.position;
    // Lower, indirect spill from the sign cabinets breaks up the long roof strips.
    float circuit=hash21(floor(p.xz/24.));
    float band=1.-.34*smoothstep(.39,.56,circuit);
    float wave=i.time-36.25-distance(p,vec3(144.,27.,0.))/193.;
    float down=smoothstep(.035,.18,wave)*(1.-smoothstep(3.1,3.75,wave-circuit*.72));
    float front=smoothstep(-.075,.01,wave)*(1.-smoothstep(.01,.145,wave));
    vec3 bulb=s.emissive;
    s.emissive=bulb*band*(1.-.963*down)+vec3(1.2,4.3,6.8)*front;
}
