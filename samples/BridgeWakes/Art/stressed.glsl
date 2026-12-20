// Oblique slivers of bare metal catch the arc around the inlet.
void surface(inout Surface s, SurfaceInput i) {
    float edge=pow(1.-abs(dot(i.normal,i.view)),3.);
    float glow=1.-smoothstep(2.,12.,length(i.position-mix(sourcePoint.xyz,sinkPoint.xyz,
        smoothstep(sourcePoint.w,sinkPoint.w,i.time))));
    float load=smoothstep(sourcePoint.w,sourcePoint.w+.82,i.time);
    s.emissive=s.emissive*(1.+load*4.6)+vec3(.16,.72,1.)*edge*(glow+.21*load);
}
