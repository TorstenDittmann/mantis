// Mist backlit by the nearest sign or vent. Each column has a separate
// phase, while the wind follows one continuous clock across cuts.
void surface(inout Surface s, SurfaceInput i) {
    vec2 p = vec2(i.uv.x-.5,1.-i.uv.y);
    float t = i.time*.42;
    float seed = i.instance.w;
    vec2 air = vec2(p.x*3.+seed,p.y*4.2-.68*t);
    float eddy = noise2(air+vec2(.31*t,seed));
    float billow = noise2(air*2.35+vec2(eddy,-.39*t));
    float n = .63*eddy+.27*billow+.1*noise2(air*5.+vec2(billow,.67*t));
    float x = p.x+.14*p.y-.023+(n-.5)*(.12+.52*p.y);
    float width = .055+p.y*.38;
    float plume = exp(-1.6*x*x/(width*width))*smoothstep(0.,.063,p.y);
    plume *= (1.-smoothstep(.21,.99,p.y))*(1.-smoothstep(.34,.5,abs(p.x)));
    float facing = smoothstep(.001,.32,abs(dot(i.view,i.normal)));
    float dist = distance(i.position,cameraPosition());
    s.alpha = plume*(.108+.6*smoothstep(.16,.82,n))*facing*(1.-smoothstep(130.,310.,dist));
    s.emissive = i.instance.rgb*(.31+.87*exp(-5.*p.y));
    s.baseColor = vec3(.013,.021,.036);
    s.roughness = 1.;
}
